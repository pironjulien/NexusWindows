using System.Diagnostics;
using System.Runtime.InteropServices;

sealed class UserApplicationUnavailableException(string message, Exception? inner = null) : InvalidOperationException(message, inner);
sealed class UserApplicationPendingException(string message) : InvalidOperationException(message);

// User applications belong to the interactive Windows shell, not to the MCP worker's process tree/job.
// This is the documented Explorer desktop-view -> IShellDispatch2 broker. A local Shell.Application object or
// Process.Start(UseShellExecute=true) still creates an inherited child: neither is a lifetime boundary.
// https://devblogs.microsoft.com/oldnewthing/20131118-00/?p=2643
// No fallback to an inherited process after an unavailable broker, and no retry after ShellExecute was entered.
// A desktop with no Explorer shell at all (kiosk, custom shell, Server Core, a desktop made with CreateDesktop) has no
// broker to ask: there a program (.exe) is started directly, out of every job of the engine, or through Windows'
// process service (WMI) when the AI app keeps what the engine starts, and anything else is refused with the reason
// (NexusWindows#14).
static unsafe partial class UserApplication
{
    [LibraryImport("user32.dll")] internal static partial nint GetShellWindow();
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    static nint* Table(nint value) => *(nint**)value;
    static void Check(int result) { if (result < 0) Marshal.ThrowExceptionForHR(result); }
    static void Release(nint value) { if (value != 0) Marshal.Release(value); }

    // Startup preparation performs no launch. Callers set their unknown-outcome marker only at `started`.
    // Returns the route that started it: "explorer" (the shell's broker), "direct" (created on the engine's desktop
    // without Explorer) or "wmi" (created by Windows' process service, without Explorer, out of an AI app that keeps
    // what the engine starts).
    public static string Start(ProcessStartInfo info, Action started, int show = 1 /* SW_SHOWNORMAL */) => Start(info, started, show, GetShellWindow() != 0);

    internal static string Start(ProcessStartInfo info, Action started, int show, bool explorer, Func<ShellDispatch>? desktop = null, int preparationMs = PendingMs)
    {
        if (string.IsNullOrWhiteSpace(info.FileName)) throw new UserApplicationUnavailableException("An application target is required; nothing was launched");
        if (info.ArgumentList.Count != 0 || info.RedirectStandardInput || info.RedirectStandardOutput || info.RedirectStandardError)
            throw new UserApplicationUnavailableException("The user-application broker takes an argument string and no redirected protocol handles; nothing was launched");
        if (!explorer)
        {
            var (process, route) = StartWithoutExplorer(info, started, show);
            process.Dispose();
            return route;
        }
        var target = RealPath(info.FileName); var directory = RealPath(info.WorkingDirectory);
        // Explorer's ShellExecute is synchronous: an error box it shows (file not found, no associated application,
        // access denied...) blocks the call until someone answers it, and a launch held the shared foreground token
        // with it. The call runs on its own thread; the caller watches for a box of Explorer titled with the target.
        ShellDispatch? application = null; Exception? failure = null;
        // Not disposed here: the broker's thread may outlive this call, and still uses them.
        var ready = new ManualResetEventSlim(); var go = new ManualResetEventSlim(); var done = new ManualResetEventSlim();
        var dispatched = false;
        var broker = new Thread(() =>
        {
            try
            {
                try { application = (desktop ?? DesktopApplication)(); }
                catch (Exception error) { failure = new UserApplicationUnavailableException("The interactive Explorer launch broker is unavailable; nothing was launched", error); return; }
                finally { ready.Set(); }
                go.Wait();
                if (!dispatched) return;
                try { application.Call("ShellExecute", target, info.Arguments, directory, "open", show); }
                catch (Exception error) { failure = error; }
            }
            finally { application?.Dispose(); done.Set(); }
        }) { IsBackground = true, Name = "Explorer launch broker" };
        broker.Start();
        // The preparation asks Explorer's desktop thread: frozen, it never answers. Past the delay the broker is let go,
        // launches nothing and ends by itself.
        var waited = Stopwatch.StartNew();
        try
        {
            while (!ready.Wait(50))
            {
                EmergencyStop.ThrowIfStopped();
                if (waited.ElapsedMilliseconds >= preparationMs) throw new UserApplicationUnavailableException("Windows Explorer does not respond; nothing was launched");
            }
        }
        catch { go.Set(); throw; }
        if (failure != null) throw failure;
        GetWindowThreadProcessId(GetShellWindow(), out var shellPid);
        var boxes = ExplorerBoxes(shellPid, target);
        var since = DateTime.Now;
        try { started(); dispatched = true; }
        finally { go.Set(); }
        var clock = Stopwatch.StartNew();
        while (!done.Wait(50))
        {
            if (ExplorerBoxes(shellPid, target).FirstOrDefault(box => !boxes.Contains(box)) is var box and not 0)
            {
                var message = BoxText(box);
                PostMessage(box, 0x0010 /* WM_CLOSE */, 0, 0);
                done.Wait(PendingMs);
                throw new ActionRefusedException("Windows refused to open it: \"" + message + "\". Its message box was closed; nothing was launched.");
            }
            // No associated application (document, unknown link): Explorer may wait on its "choose an application" window.
            ThrowIfChooser(since, () => done.Wait(PendingMs));
            if (clock.ElapsedMilliseconds >= PendingMs)
                throw new UserApplicationPendingException("Launch dispatched once; Windows is still waiting for a decision in another window (administrator consent, SmartScreen, choice of application). The outcome is unknown: do not replay; run windows to see what opened.");
        }
        if (failure != null) throw failure;
        return "explorer";
    }

    // The broker returns once the process is created (well under a second); beyond this, Windows awaits the user.
    const int PendingMs = 6180;
    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint hwnd, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint hwnd);
    [LibraryImport("user32.dll")] private static partial int GetClassNameW(nint hwnd, char* name, int count);
    [LibraryImport("user32.dll")] private static partial int GetWindowTextW(nint hwnd, char* text, int count);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumWindows(delegate* unmanaged[Stdcall]<nint, nint, int> callback, nint state);

    // Windows' application chooser opened by this launch: closed, and the launch refused (nothing was launched).
    internal static void ThrowIfChooser(DateTime since, Action? closed = null)
    {
        if (ChooserOpenedSince(since) is not var (chooser, title)) return;
        PostMessage(chooser, 0x0010 /* WM_CLOSE */, 0, 0);
        closed?.Invoke();
        throw new ActionRefusedException("No application is associated with it: Windows asked to choose one (\"" + title + "\"). That window was closed; nothing was launched. Name the application to open it with.");
    }
    // Windows' application chooser (System32\OpenWith.exe) started since the dispatch.
    static (nint Window, string Title)? ChooserOpenedSince(DateTime since)
    {
        foreach (var process in Process.GetProcessesByName("OpenWith"))
            using (process)
            {
                try
                {
                    if (process.StartTime < since.AddMilliseconds(-500) || process.MainWindowHandle == 0 || !IsWindowVisible(process.MainWindowHandle)) continue;
                    if (!string.Equals(process.MainModule?.FileName, Path.Combine(Environment.SystemDirectory, "OpenWith.exe"), StringComparison.OrdinalIgnoreCase)) continue;
                    return (process.MainWindowHandle, process.MainWindowTitle);
                }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
        return null;
    }

    // Explorer's message boxes (#32770) titled with this launch's target, as Explorer titles a ShellExecute error
    // (it raises them on a thread of its own): never the user's other Explorer dialogs (file copies, properties).
    static HashSet<nint> ExplorerBoxes(uint shellPid, string target)
    {
        var found = new List<nint>();
        if (shellPid == 0) return [];
        var handle = GCHandle.Alloc(found);
        try { EnumWindows(&CollectBox, GCHandle.ToIntPtr(handle)); }
        finally { handle.Free(); }
        var name = Path.GetFileName(target.TrimEnd('\\'));
        return found.Where(box => GetWindowThreadProcessId(box, out var pid) != 0 && pid == shellPid && Title(box) is var title
            && (title.Equals(target, StringComparison.OrdinalIgnoreCase) || name.Length > 0 && title.Contains(name, StringComparison.OrdinalIgnoreCase))).ToHashSet();
    }
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    static int CollectBox(nint hwnd, nint state)
    {
        var name = stackalloc char[16];
        if (IsWindowVisible(hwnd) && new string(name, 0, GetClassNameW(hwnd, name, 16)) == "#32770") ((List<nint>)GCHandle.FromIntPtr(state).Target!).Add(hwnd);
        return 1;
    }
    static string Title(nint hwnd)
    {
        var text = stackalloc char[512];
        return new string(text, 0, GetWindowTextW(hwnd, text, 512));
    }
    // The box's own words (a task dialog draws them without child windows: read through UI Automation).
    static string BoxText(nint box)
    {
        try
        {
            using var tree = ComUia.Shared.ReadTree(box, withPopups: false);
            var words = string.Join(" ", tree.Nodes.Where(n => n.Role == "text" && n.Name.Trim().Length > 0).Select(n => n.Name.Trim()));
            if (words.Length > 0) return words;
        }
        catch (Exception error) when (error is COMException or InvalidOperationException) { }
        return Title(box);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct StartupInfo
    {
        public uint Size; public nint Reserved, Desktop, Title;
        public uint X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public ushort ShowWindow, Reserved2Size; public nint Reserved2, StdInput, StdOutput, StdError;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInformation { public nint Process, Thread; public uint ProcessId, ThreadId; }
    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateProcessW(string? application, char* commandLine, nint processAttributes, nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, nint environment, string? directory, StartupInfo* startup, ProcessInformation* information);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessInJob(nint process, nint job, [MarshalAs(UnmanagedType.Bool)] out bool result);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    // The program a target names when it is one: an existing .exe by its absolute path, or a bare program name found the
    // way Windows' Run box finds it (App Paths, then PATH). Links, documents, folders and shell: names are no program.
    internal static string? DirectProgram(string target)
    {
        target = target.Trim().Trim('"');
        if (target.Length == 0 || target.Contains(':') && !Path.IsPathFullyQualified(target)) return null;
        if (Path.IsPathFullyQualified(target))
            return target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(target) ? Path.GetFullPath(target) : null;
        return target.IndexOfAny(['\\', '/']) < 0 ? Program.ResolveApp(target) : null;
    }

    // Without Explorer: the program is created on the engine's own desktop, with the user's token, and out of every job
    // of the engine (the launcher's, the AI app's), so that it outlives the session as an application the user started.
    // Where a job keeps its processes (no breakaway allowed: a packaged AI app such as Claude Desktop or Codex keeps its
    // whole process tree), the program is created instead by Windows' process service (WMI, Win32_Process.Create), born
    // under that service with the user's token, out of the AI app's container: only on the interactive desktop
    // (WinSta0\Default), the one where that service creates it; elsewhere nothing is started and the reason is given.
    // An engine running as administrator never starts a program directly (Explorer would not elevate it).
    internal static (Microsoft.Win32.SafeHandles.SafeProcessHandle Process, string Route) StartWithoutExplorer(ProcessStartInfo info, Action started, int show)
    {
        const string Context = "This desktop has no Explorer shell (kiosk, custom shell, Server Core or a desktop made with CreateDesktop)";
        var program = DirectProgram(info.FileName)
            ?? throw new UserApplicationUnavailableException(Context + ": without it only a program (.exe) can be launched, not a link, a document, a folder or a Start menu shortcut. Nothing was launched: name the program's executable, with the file as its argument.");
        if (Environment.IsPrivilegedProcess)
            throw new UserApplicationUnavailableException(Context + " and the engine runs as administrator: a program it started would run as administrator too. Nothing was launched.");
        if (!IsProcessInJob(-1 /* the current process */, 0, out var inJob)) throw new System.ComponentModel.Win32Exception();
        var directory = info.WorkingDirectory is { Length: > 0 } given ? given : Path.GetDirectoryName(program);
        var line = "\"" + program + "\"" + (string.IsNullOrWhiteSpace(info.Arguments) ? "" : " " + info.Arguments);
        var command = new char[line.Length + 1]; line.CopyTo(command);
        var startup = new StartupInfo { Size = (uint)sizeof(StartupInfo), Flags = 1 /* STARTF_USESHOWWINDOW */, ShowWindow = (ushort)show };
        // Created suspended: a job that still holds it despite the breakaway (a packaged AI app such as Claude Desktop
        // keeps its whole process tree) is seen before the program runs any code, and it is then ended unstarted.
        var flags = 0x4u /* CREATE_SUSPENDED */ | 0x10 /* CREATE_NEW_CONSOLE */ | 0x04000000 /* CREATE_DEFAULT_ERROR_MODE */ | (inJob ? 0x01000000u /* CREATE_BREAKAWAY_FROM_JOB */ : 0);
        ProcessInformation created;
        bool ok;
        fixed (char* text = command) ok = CreateProcessW(program, text, 0, 0, false, flags, 0, directory, &startup, &created);
        if (!ok)
        {
            var error = Marshal.GetLastPInvokeError();
            if (error == 5 /* ERROR_ACCESS_DENIED */ && inJob) return (StartHeld(program, line, directory, show, started), "wmi");
            throw new System.ComponentModel.Win32Exception(error);
        }
        var process = new Microsoft.Win32.SafeHandles.SafeProcessHandle(created.Process, true);
        try
        {
            if (IsProcessInJob(created.Process, 0, out var held) && !held)
            {
                started();
                if (ResumeThread(created.Thread) == uint.MaxValue)
                {
                    var error = new System.ComponentModel.Win32Exception();
                    TerminateProcess(created.Process, 1);
                    throw error;
                }
                return (process, "direct");
            }
            // Still held by a job: the suspended program never ran a single instruction and is ended before WMI.
            TerminateProcess(created.Process, 1);
        }
        catch { process.Dispose(); throw; }
        finally { CloseHandle(created.Thread); }
        process.Dispose();
        return (StartHeld(program, line, directory, show, started), "wmi");
    }

    // A job keeps what the engine starts. Windows' process service creates the program out of it, on the interactive
    // desktop only: on another desktop (one made with CreateDesktop) it would open where the user is not looking.
    static Microsoft.Win32.SafeHandles.SafeProcessHandle StartHeld(string program, string line, string? directory, int show, Action started)
    {
        const string Kept = "This desktop has no Explorer shell (kiosk, custom shell, Server Core or a desktop made with CreateDesktop), and the AI app keeps every program the engine starts with it: the program would close with this session.";
        if (!OnInteractiveDesktop())
            throw new UserApplicationUnavailableException(Kept + " Windows' process service (WMI), which starts it out of the AI app, only starts it on the interactive desktop (WinSta0\\Default), not on this one. Nothing was launched: start it from the desktop's own shell.");
        try { return WmiProcess.Start(program, line, directory, show, started); }
        catch (WmiProcess.NotStartedException refused)
        {
            throw new UserApplicationUnavailableException(Kept + " Windows' process service (WMI) did not start it either: " + refused.Message + " Nothing was launched: start it from the desktop's own shell.");
        }
    }

    // The engine's thread is on the interactive window station's default desktop, where Windows' process service
    // creates the programs it starts for a local caller.
    internal static bool OnInteractiveDesktop() =>
        ObjectName(GetProcessWindowStation()) is { } station && station.Equals("WinSta0", StringComparison.OrdinalIgnoreCase)
        && ObjectName(GetThreadDesktop(GetCurrentThreadId())) is { } desktop && desktop.Equals("Default", StringComparison.OrdinalIgnoreCase);
    static string? ObjectName(nint handle)
    {
        if (handle == 0) return null;
        var name = stackalloc char[256];
        return GetUserObjectInformationW(handle, 2 /* UOI_NAME */, name, 256 * sizeof(char), out var length) && length >= sizeof(char)
            ? new string(name, 0, (int)(length / sizeof(char)) - 1) : null;
    }
    [LibraryImport("user32.dll")] private static partial nint GetProcessWindowStation();
    [LibraryImport("user32.dll")] private static partial nint GetThreadDesktop(uint thread);
    [LibraryImport("kernel32.dll")] private static partial uint GetCurrentThreadId();
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetUserObjectInformationW(nint handle, int index, void* information, uint length, out uint needed);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateProcess(nint process, uint exitCode);
    [LibraryImport("kernel32.dll", SetLastError = true)] private static partial uint ResumeThread(nint thread);

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    [LibraryImport("kernel32.dll")] private static partial uint GetFinalPathNameByHandleW(Microsoft.Win32.SafeHandles.SafeFileHandle file, char* buffer, uint length, uint flags);

    // The path as Explorer sees it. A worker started by a packaged app (Claude Desktop is MSIX) sees its package's
    // virtualized AppData under the ordinary %LOCALAPPDATA% path; Explorer does not, answers "Windows cannot find"
    // in a modal box and the synchronous ShellExecute never returns. The file system names the backing file.
    // Anything else (URI, shell: name, bare program name, missing path) is passed unchanged.
    internal static string RealPath(string path)
    {
        if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path) && !Directory.Exists(path)) return path;
        // No access right: only the name is read. FILE_FLAG_BACKUP_SEMANTICS opens a directory as well.
        using var handle = CreateFileW(path, 0, 7 /* read | write | delete */, 0, 3 /* OPEN_EXISTING */, 0x02000000, 0);
        if (handle.IsInvalid) return path;
        var buffer = stackalloc char[32768];
        var length = GetFinalPathNameByHandleW(handle, buffer, 32768, 0);
        if (length == 0 || length >= 32768) return path;
        var final = new string(buffer, 0, (int)length);
        return final.StartsWith(@"\\?\UNC\", StringComparison.Ordinal) ? @"\\" + final[8..] : final.StartsWith(@"\\?\", StringComparison.Ordinal) ? final[4..] : final;
    }

    internal static ShellDispatch DesktopApplication()
    {
        ShellDispatch? windows = null, desktop = null, folder = null;
        nint provider = 0, browser = 0, view = 0, dispatch = 0;
        try
        {
            var shell = GetShellWindow();
            if (shell == 0 || GetWindowThreadProcessId(shell, out var shellPid) == 0 || shellPid == 0)
                throw new InvalidOperationException("There is no interactive desktop shell");
            windows = ShellDispatch.CreateShellWindows();
            var hwnd = new ShellDispatch.Reference(0, integer: true);
            desktop = windows.CallObject("FindWindowSW", new ShellDispatch.Reference(0 /* CSIDL_DESKTOP */), new ShellDispatch.Reference(null), 8 /* SWC_DESKTOP */, hwnd, 1 /* SWFO_NEEDDISPATCH */);
            if (desktop == null || GetWindowThreadProcessId((nint)(uint)(int)hwnd.Value!, out var desktopPid) == 0 || desktopPid != shellPid)
                throw new InvalidOperationException("The desktop automation object is not owned by the interactive shell");
            provider = desktop.Query(new Guid("6D5140C1-7436-11CE-8034-00AA006009FA")); // IServiceProvider
            var topBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
            var browserInterface = new Guid("000214E2-0000-0000-C000-000000000046");
            // IServiceProvider::QueryService, then IShellBrowser::QueryActiveShellView.
            Check(((delegate* unmanaged[Stdcall]<nint, Guid*, Guid*, nint*, int>)Table(provider)[3])(provider, &topBrowser, &browserInterface, &browser));
            Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Table(browser)[15])(browser, &view));
            var dispatchInterface = new Guid("00020400-0000-0000-C000-000000000046");
            // IShellView::GetItemObject(SVGIO_BACKGROUND, IID_IDispatch).
            Check(((delegate* unmanaged[Stdcall]<nint, uint, Guid*, nint*, int>)Table(view)[15])(view, 0, &dispatchInterface, &dispatch));
            folder = ShellDispatch.FromUnknown(dispatch);
            return folder.GetObject("Application") ?? throw new InvalidOperationException("The desktop has no Shell dispatch");
        }
        finally
        {
            folder?.Dispose(); Release(dispatch); Release(view); Release(browser); Release(provider);
            desktop?.Dispose(); windows?.Dispose();
        }
    }
}
