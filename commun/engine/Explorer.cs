using System.IO;
using System.Runtime.InteropServices;

// Navigation of a File Explorer window to a folder, in the background, through the Windows shell (ShellWindows,
// Navigate2): neither keyboard nor foreground. Pass 2 of 22/10: Ctrl+L had no focus in the background, and a foreground
// given back between two reads lost the address bar input.
// Guards (Codex's review of 23/10): a COMPLETE inventory of the shell views (one unreadable view: refused, uniqueness
// would not be proven); a window with ONE tab only (otherwise the targeted tab would be guessed, and it may be the
// user's); view/HWND binding read again just before sending and at each arrival read; folders compared by their identity
// on disk (volume + file id), never by a normalized case (case-sensitive directories).
static partial class Explorer
{
    public static object Navigate(nint hwnd, string path, Action inputStarted)
    {
        if (!Path.IsPathFullyQualified(path) || !Directory.Exists(path))
            throw new ActionRefusedException("The folder must be an existing absolute path; nothing was sent");
        var wanted = Identity(path) ?? throw new ActionRefusedException("The folder identity cannot be read; nothing was sent");
        using var tab = SingleTab(hwnd);
        if (Current(tab) is { } before && Identity(before) == wanted)
        {
            // Binding read again AFTER the reads: the success really concerns the bound window (Codex's review).
            if (!Attached(tab, hwnd)) throw new ActionRefusedException("The Explorer view changed while reading it; nothing was sent");
            return new ExplorerNavigateJson(ok: true, technique: "background:shell", mechanism: "Navigate2", effect: "already", path: (string?)before, note: (string?)null);
        }
        // Binding read again just before sending: same view, still the only view of THIS window; then STOP read LAST,
        // as the COM inventory may wait (Codex's review).
        using (var again = SingleTab(hwnd))
            if (!again.SameObject(tab)) throw new ActionRefusedException("The Explorer view changed before input; nothing was sent");
        // The inventory may have waited after reading this HWND: the view's binding is read again last (Codex's review).
        if (!Attached(tab, hwnd)) throw new ActionRefusedException("The Explorer view changed before input; nothing was sent");
        EmergencyStop.ThrowIfStopped();
        inputStarted();
        tab.Call("Navigate2", path);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 4000)
        {
            var shown = Current(tab);
            var arrived = shown is not null && Identity(shown) == wanted;
            // Binding read again AFTER the reads the success rests on: lost, unknown outcome, never replayed.
            if (!Attached(tab, hwnd))
                return new ExplorerNavigateJson(ok: true, technique: "background:shell", mechanism: "Navigate2", effect: "sent", path: (string?)null, note: (string?)"view no longer attached to the bound window");
            if (arrived)
                return new ExplorerNavigateJson(ok: true, technique: "background:shell", mechanism: "Navigate2", effect: "verified", path: shown, note: (string?)null);
            Thread.Sleep(50);
        }
        return new ExplorerNavigateJson(ok: true, technique: "background:shell", mechanism: "Navigate2", effect: "sent", path: Current(tab), note: (string?)null);
    }

    // Does the window (a single tab, bound to it) show this folder? Proof of a folder launch (Program.Launch), read only;
    // an unreadable view, several tabs or an unreadable folder: no (never an assumed proof).
    internal static bool Shows(nint hwnd, (ulong Volume, ulong Low, ulong High) wanted)
    {
        try
        {
            using var tab = SingleTab(hwnd);
            return Current(tab) is { } shown && Identity(shown) == wanted && Attached(tab, hwnd);
        }
        catch (Exception) { return false; }
    }

    // Every view of the shell (Shell.Application.Windows()), read by index; the caller owns the returned tab.
    internal static ShellDispatch SingleTab(nint hwnd)
    {
        using var shell = ShellDispatch.CreateShellApplication();
        using var windows = shell.CallObject("Windows") ?? throw new InvalidOperationException("Shell.Application has no window list");
        var tabs = new List<ShellDispatch>();
        try
        {
            var count = Convert.ToInt32(windows.Get("Count"), System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < count; i++)
            {
                ShellDispatch? view = null;
                try { view = windows.CallObject("Item", i); } catch (Exception error) when (error is COMException or InvalidCastException) { }
                var handle = (view is null ? null : HwndOf(view)) ?? throw new ActionRefusedException("A shell view could not be read: the tabs of this window cannot be counted; nothing was sent");
                if (handle == (long)hwnd) { tabs.Add(view!); view = null; }
                view?.Dispose();
            }
            if (tabs.Count == 0) throw new BackgroundNotApplicableException("This window is not a shell folder window");
            if (tabs.Count > 1) throw new ActionRefusedException($"This Explorer window holds {tabs.Count} tabs: the tab to navigate would be guessed; nothing was sent");
            var single = tabs[0]; tabs.Clear();
            return single;
        }
        finally { foreach (var tab in tabs) tab.Dispose(); }
    }

    static bool Attached(ShellDispatch view, nint hwnd) => HwndOf(view) == (long)hwnd;

    static long? HwndOf(ShellDispatch view)
    {
        try { return view.Get("HWND") switch { long value => value, int value => value, uint value => value, _ => null }; } catch { return null; }
    }

    static string? Current(ShellDispatch tab)
    {
        try
        {
            using var document = tab.GetObject("Document");
            using var folder = document?.GetObject("Folder");
            using var self = folder?.GetObject("Self");
            return self?.Get("Path") as string;
        }
        catch { return null; }
    }

    // Identity of a folder on disk: FILE_ID_INFO (64-bit volume + 128-bit file id), unique even on ReFS, where the 64-bit
    // index of BY_HANDLE_FILE_INFORMATION is not (Codex's review). Unreadable: null, and the caller refuses (fails
    // closed).
    internal static (ulong Volume, ulong Low, ulong High)? Identity(string path)
    {
        using var handle = CreateFile(path, 0, 7, 0, 3, 0x02000000, 0); // OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS
        if (handle.IsInvalid || !GetFileInformationByHandleEx(handle, 18, out var info, (uint)Marshal.SizeOf<FileIdInfo>())) return null; // FileIdInfo
        return (info.VolumeSerialNumber, info.IdLow, info.IdHigh);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct FileIdInfo
    {
        public ulong VolumeSerialNumber;
        public ulong IdLow, IdHigh; // FILE_ID_128
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetFileInformationByHandleEx(Microsoft.Win32.SafeHandles.SafeFileHandle handle, int infoClass, out FileIdInfo info, uint size);

    // File Explorer's Paste, by the shell's own file operation (WindowsAgentArena suite of 14/12/2026): the command bar's
    // Paste invoked through UI Automation made File Explorer bring itself and its progress window in front of the user's
    // window; the same copy or move done by SHFileOperation, without its user interface, keeps the user's window in front
    // (foreground probe, bench -Suite fgprobe). The button is the shell's own Paste (its label, shell32 string 31380, is in
    // the display language), the clipboard holds files, the window shows one folder in one tab, and no name would
    // collide; otherwise File Explorer's own Paste runs as before (it asks about conflicts itself).
    const int PasteLabelId = 31380;
    static string? pasteLabel;
    [LibraryImport("kernel32.dll", EntryPoint = "LoadLibraryExW", StringMarshalling = StringMarshalling.Utf16)] private static partial nint LoadLibraryEx(string file, nint reserved, uint flags);
    [LibraryImport("user32.dll", EntryPoint = "LoadStringW")] private static unsafe partial int LoadString(nint module, uint id, char* buffer, int length);
    [LibraryImport("shell32.dll", EntryPoint = "SHFileOperationW")] private static unsafe partial int SHFileOperation(FileOp* operation);
    [StructLayout(LayoutKind.Sequential)] unsafe struct FileOp { public nint Hwnd; public uint Func; public char* From; public char* To; public ushort Flags; public int Aborted; public nint Mappings; public char* Title; }

    internal static unsafe string PasteLabel()
    {
        if (pasteLabel != null) return pasteLabel;
        var module = LoadLibraryEx(Path.Combine(Environment.SystemDirectory, "shell32.dll"), 0, 0x22); // LOAD_LIBRARY_AS_DATAFILE | AS_IMAGE_RESOURCE
        var buffer = stackalloc char[128];
        var length = module == 0 ? 0 : LoadString(module, PasteLabelId, buffer, 128);
        return pasteLabel = length > 0 ? new string(buffer, 0, length).Replace("&", "", StringComparison.Ordinal) : "";
    }

    internal static bool PasteDue(string windowClass, string role, string name, string label) =>
        windowClass == "CabinetWClass" && role == "button" && label.Length > 0 && name == label;

    internal static Outcome? TryPaste(nint window, string role, string name, Action inputStarted)
    {
        if (!PasteDue(Win32.ClassName(window), role, name, PasteLabel())) return null;
        var drop = Clipboard.FileDrop();
        if (drop is not { } clip) return null;
        string? folder;
        try { using var tab = SingleTab(window); folder = Current(tab); }
        catch (Exception error) when (error is ActionRefusedException or BackgroundNotApplicableException or InvalidOperationException or COMException) { return null; }
        if (folder is null || !Directory.Exists(folder)) return null;
        var targets = new List<(string From, string To)>();
        foreach (var file in clip.Files)
        {
            if (!File.Exists(file) && !Directory.Exists(file)) return null;
            var to = Path.Combine(folder, Path.GetFileName(file.TrimEnd('\\')));
            // A name already there, the same folder, or a folder pasted into itself: File Explorer decides (it asks).
            if (File.Exists(to) || Directory.Exists(to) || string.Equals(Path.GetDirectoryName(file), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                || folder.StartsWith(file.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return null;
            targets.Add((file, to));
        }
        inputStarted();
        return ShellPaste(targets, folder, clip.Cut);
    }

    internal static unsafe Outcome ShellPaste(List<(string From, string To)> targets, string folder, bool cut)
    {
        var from = string.Concat(targets.Select(p => p.From + "\0")) + "\0";
        var into = folder + "\0\0";
        bool aborted;
        int result;
        fixed (char* f = from) fixed (char* t = into)
        {
            var operation = new FileOp { Func = cut ? 1u : 2u, From = f, To = t, Flags = 0x0004 | 0x0010 | 0x0040 | 0x0200 | 0x0400 }; // FO_MOVE/FO_COPY; SILENT, NOCONFIRMATION, ALLOWUNDO, NOCONFIRMMKDIR, NOERRORUI
            result = SHFileOperation(&operation);
            aborted = operation.Aborted != 0;
        }
        var arrived = targets.All(p => File.Exists(p.To) || Directory.Exists(p.To)) && (!cut || targets.All(p => !File.Exists(p.From) && !Directory.Exists(p.From)));
        // A folder copied in part is there too (its first locked file stops the copy): its presence never hides a failure.
        if (result != 0 || aborted) throw new InvalidOperationException($"The shell's file operation failed ({result}{(aborted ? ", aborted" : "")}); it may be partial: compare the source and the destination before anything else; outcome unknown");
        return new Outcome("background:shell", $"SHFileOperation {(cut ? "move" : "copy")} of {targets.Count} item(s) into the folder shown (Paste)", arrived ? "applied" : "sent");
    }

    // A folder of the list opened (double click) by the shell: invoked through UI Automation, File Explorer brought
    // itself in front (WindowsAgentArena suite of 14/12/2026). The item is found by the name the window shows among the
    // folder's own items (« Bureau » is the Desktop folder), and only a folder on disk is opened this way.
    internal static Outcome? TryOpenFolder(nint window, string role, string name, Action inputStarted)
    {
        if (Win32.ClassName(window) != "CabinetWClass" || role != "listitem" || name.Length == 0) return null;
        string? path = null;
        try
        {
            using var tab = SingleTab(window);
            using var document = tab.GetObject("Document");
            using var folder = document?.GetObject("Folder");
            using var items = folder?.CallObject("Items");
            if (items is null) return null;
            var count = Convert.ToInt32(items.Get("Count"), System.Globalization.CultureInfo.InvariantCulture);
            for (var i = 0; i < count && i < 5000; i++)
            {
                using var item = items.CallObject("Item", i);
                if (item is null || item.Get("Name") as string != name) continue;
                if (path != null) return null; // two items show that name: File Explorer decides
                path = item.Get("Path") as string;
            }
        }
        catch (Exception error) when (error is ActionRefusedException or BackgroundNotApplicableException or InvalidOperationException or COMException or InvalidCastException or FormatException) { return null; }
        if (path is null || !Path.IsPathFullyQualified(path) || !Directory.Exists(path)) return null;
        var opened = Navigate(window, path, inputStarted) as ExplorerNavigateJson;
        return new Outcome("background:shell", "Navigate2 into the folder (double click: open)", opened?.effect == "verified" ? "applied" : opened?.effect ?? "sent");
    }
}
