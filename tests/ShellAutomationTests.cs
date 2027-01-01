// The shell's automation objects (Shell.Application, ShellWindows, the Start menu's AppsFolder) reached through the
// source-generated IDispatch of ShellDispatch instead of the C# dynamic binder: real objects, read only, nothing is
// launched or navigated. The Start menu enumeration briefly sets the process error mode to 0x1: see NoErrorBoxes.
using System.Runtime.InteropServices;

namespace NexusWindows.Tests;

[Collection(NoErrorBoxes.ShellCollection)]
public unsafe partial class ShellAutomationTests
{
    [LibraryImport("user32.dll")] private static partial nint GetShellWindow();
    [LibraryImport("user32.dll")] private static partial nint GetDesktopWindow();

    [Fact]
    public void The_start_menu_applications_are_read_by_name_through_the_generated_dispatch_interface()
    {
        var apps = McpServer.ClaudeStartApps();
        Assert.NotEmpty(apps);
        Assert.All(apps, app => { Assert.False(string.IsNullOrWhiteSpace(app.Name)); Assert.False(string.IsNullOrWhiteSpace(app.Id)); });
        // ExtendedProperty(System.AppUserModel.ID) answers for packaged applications: their ids carry the "!App" form.
        Assert.Contains(apps, app => app.Id.Contains('!', StringComparison.Ordinal));
    }

    // NexusWindows#14: on a desktop with no Explorer shell the missing taskbar threw, and `windows` and every window
    // named by its id failed with it. A missing surface is simply absent; a name that is no surface stays a window name.
    [Fact]
    public void A_desktop_without_an_explorer_shell_has_no_shell_surface_instead_of_an_error()
    {
        Assert.Null(McpServer.ShellWindow("taskbar", _ => 0));
        Assert.Null(McpServer.ShellWindow("desktop", _ => 0));
        var asked = new List<string>();
        Assert.Null(McpServer.ShellWindow("notepad", cls => { asked.Add(cls); return 0; }));
        Assert.Empty(asked);
        Assert.Equal("Shell_TrayWnd", McpServer.ShellClass("taskbar"));
        Assert.Equal("Progman", McpServer.ShellClass("desktop"));
    }

    // NexusWindows#14: without Explorer, launch said "The interactive Explorer launch broker is unavailable" and started
    // nothing. A program is now started directly; a link, document, folder or shortcut needs Explorer and says why.
    [Fact]
    public void Without_explorer_only_a_program_is_launched_directly()
    {
        var system = Environment.SystemDirectory;
        Assert.Equal(Path.Combine(system, "rundll32.exe"), UserApplication.DirectProgram(Path.Combine(system, "rundll32.exe")), ignoreCase: true);
        Assert.Equal(Path.Combine(system, "rundll32.exe"), UserApplication.DirectProgram("rundll32"), ignoreCase: true);
        Assert.Null(UserApplication.DirectProgram("https://example.com"));
        Assert.Null(UserApplication.DirectProgram(@"shell:AppsFolder\Microsoft.WindowsNotepad_8wekyb3d8bbwe!App"));
        Assert.Null(UserApplication.DirectProgram(Environment.GetFolderPath(Environment.SpecialFolder.Windows)));
        Assert.Null(UserApplication.DirectProgram(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "win.ini")));
        Assert.Null(UserApplication.DirectProgram("nexus-absent-" + Guid.NewGuid().ToString("N")[..8]));

        var called = false;
        var refused = Assert.Throws<UserApplicationUnavailableException>(() => UserApplication.Start(new System.Diagnostics.ProcessStartInfo("https://example.com"), () => called = true, 4, explorer: false));
        Assert.False(called);
        Assert.Contains("no Explorer shell", refused.Message);
        Assert.Contains("Nothing was launched", refused.Message);
    }

    // The program runs outside every job (it outlives the session): directly, or through Windows' process service when a
    // job keeps what the engine starts (a packaged AI app such as Claude Desktop, where these tests may run). An elevated
    // test host (the CI runner) is refused first, and nothing runs.
    [Fact]
    public void Without_explorer_a_program_starts_out_of_every_job_or_not_at_all()
    {
        // rundll32 without arguments shows nothing and exits at once: SW_HIDE, no window on the user's desktop.
        var called = false;
        Microsoft.Win32.SafeHandles.SafeProcessHandle process; string route;
        try { (process, route) = UserApplication.StartWithoutExplorer(new System.Diagnostics.ProcessStartInfo("rundll32"), () => called = true, 0); }
        catch (UserApplicationUnavailableException refused)
        {
            Assert.False(called);
            Assert.Contains("Nothing was launched", refused.Message);
            Assert.True(Environment.IsPrivilegedProcess, refused.Message);
            Assert.Contains("runs as administrator", refused.Message);
            return;
        }
        using (process)
        {
            Assert.True(called);
            Assert.Contains(route, new[] { "direct", "wmi" });
            Assert.True(IsProcessInJob(process.DangerousGetHandle(), 0, out var inJob));
            Assert.False(inJob);
            Assert.Equal(0u, WaitForSingleObject(process.DangerousGetHandle(), 10_000));
        }
    }

    // The lock of a packaged AI app (Claude Desktop, Codex), simulated without them: this test host runs itself as a
    // child in a job that allows no breakaway and ends its processes when closed, as the app does when it quits. There,
    // without Explorer, a program is refused on a desktop made with CreateDesktop (WMI would open it on the interactive
    // desktop instead) and started through WMI on the interactive one; it then outlives the closed job, in no job, in the
    // user's session, under the user's own account (not SYSTEM) and not elevated.
    [Fact]
    public void Without_explorer_a_program_kept_by_a_job_starts_through_wmi_and_outlives_it_as_the_user()
    {
        Assert.SkipWhen(Environment.IsPrivilegedProcess, "An elevated host is refused before any job check (see above).");
        Assert.SkipUnless(UserApplication.OnInteractiveDesktop(), "Windows' process service starts programs on the interactive desktop only.");
        var host = Path.ChangeExtension(typeof(ShellAutomationTests).Assembly.Location, ".exe");
        Assert.SkipUnless(File.Exists(host), "No test host executable to run as the job's child.");
        var report = Path.Combine(Path.GetTempPath(), "nexuswindows-wmi-" + Guid.NewGuid().ToString("N") + ".txt");
        using var job = CreateJobObjectW(0, 0);
        Assert.False(job.IsInvalid);
        var limits = new JobLimits { LimitFlags = 0x2000 /* KILL_ON_JOB_CLOSE, and no BREAKAWAY_OK */ };
        Assert.True(SetInformationJobObject(job, 9 /* JobObjectExtendedLimitInformation */, &limits, (uint)sizeof(JobLimits)));
        var environment = string.Concat(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => (string)entry.Key).Where(key => key != ChildVariable).Order(StringComparer.OrdinalIgnoreCase)
            .Select(key => key + "=" + Environment.GetEnvironmentVariable(key) + "\0")) + ChildVariable + "=" + report + "\0\0";
        var line = "\"" + host + "\" -method \"" + typeof(ShellAutomationTests).FullName + "." + nameof(Without_explorer_child_in_a_job_that_keeps_its_processes) + "\"";
        var command = (line + "\0").ToCharArray();
        var startup = new ChildStartup { Size = (uint)sizeof(ChildStartup) };
        ChildProcess child;
        bool created;
        fixed (char* text = command) fixed (char* block = environment)
            created = CreateProcessW(host, text, 0, 0, false, 0x4 /* SUSPENDED */ | 0x08000000 /* NO_WINDOW */ | 0x400 /* UNICODE_ENVIRONMENT */, block, Path.GetDirectoryName(host), &startup, &child);
        Assert.True(created, "The test host could not start its child: " + Marshal.GetLastPInvokeError());
        nint started = 0;
        try
        {
            Assert.True(AssignProcessToJobObject(job, child.Process));
            Assert.NotEqual(uint.MaxValue, ResumeThread(child.Thread));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (!File.Exists(report) && clock.Elapsed.TotalSeconds < 120 && WaitForSingleObject(child.Process, 200) != 0) { }
            Assert.True(File.Exists(report), "The child wrote no report.");
            var rows = File.ReadAllLines(report).Select(row => row.Split('\t')).ToDictionary(row => row[0], row => row[1..]);

            // On a desktop made with CreateDesktop: refused, nothing ran.
            Assert.Equal("False", rows["other-desktop"][0]);
            Assert.Contains(@"WinSta0\Default", rows["other-desktop"][1]);
            Assert.Contains("Nothing was launched", rows["other-desktop"][1]);
            // On the interactive desktop: through WMI.
            Assert.Equal("wmi", rows["interactive"][0]);
            Assert.Equal("True", rows["interactive"][1]);
            var pid = uint.Parse(rows["interactive"][2], System.Globalization.CultureInfo.InvariantCulture);
            started = OpenProcess(0x1000 /* QUERY_LIMITED_INFORMATION */ | 0x0001 /* TERMINATE */ | 0x00100000 /* SYNCHRONIZE */, false, pid);
            Assert.NotEqual(0, started);

            // The AI app quits: its job is closed and everything in it ends.
            job.Dispose();
            Assert.Equal(0u, WaitForSingleObject(child.Process, 10_000));
            Assert.Equal(0x102u /* WAIT_TIMEOUT: still running */, WaitForSingleObject(started, 1_000));
            using var check = new Microsoft.Win32.SafeHandles.SafeProcessHandle(started, false);
            Assert.Null(WmiProcess.Refusal(check, pid, Path.Combine(Environment.SystemDirectory, "PING.EXE")));
            Assert.NotEqual("S-1-5-18", UserOf(started));
            Assert.Equal(UserOf(-1), UserOf(started));
        }
        finally
        {
            if (started != 0) { TerminateProcess(started, 0); CloseHandle(started); }
            TerminateProcess(child.Process, 0); CloseHandle(child.Thread); CloseHandle(child.Process);
            File.Delete(report);
        }
    }

    const string ChildVariable = "NEXUS_TEST_WMI_CHILD";

    // Runs only as the child of the test above (its report path in the environment); otherwise it does nothing.
    [Fact]
    public void Without_explorer_child_in_a_job_that_keeps_its_processes()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        // ping, hidden: a console program that stays a minute without any window, to be seen alive after the job closed.
        var ping = new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "PING.EXE")) { Arguments = "-n 60 127.0.0.1" };
        var rows = new List<string>();
        var otherCalled = false; var otherOutcome = "";
        var other = new Thread(() =>
        {
            var desktop = CreateDesktopW("NexusWindowsTest-" + Guid.NewGuid().ToString("N")[..8], 0, 0, 0, 0x10000000 /* GENERIC_ALL */, 0);
            if (desktop == 0 || !SetThreadDesktop(desktop)) { otherOutcome = "no test desktop: " + Marshal.GetLastPInvokeError(); return; }
            try { using var _ = UserApplication.StartWithoutExplorer(ping, () => otherCalled = true, 0).Process; otherOutcome = "started"; }
            catch (Exception error) { otherOutcome = error.GetType().Name + ": " + error.Message; }
        });
        other.Start(); other.Join();
        rows.Add("other-desktop\t" + otherCalled + "\t" + otherOutcome);
        var called = false;
        try
        {
            var (process, route) = UserApplication.StartWithoutExplorer(ping, () => called = true, 0);
            using (process) rows.Add("interactive\t" + route + "\t" + called + "\t" + GetProcessId(process.DangerousGetHandle()).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception error) { rows.Add("interactive\t" + error.GetType().Name + ": " + error.Message + "\t" + called + "\t0"); }
        File.WriteAllLines(report + ".partial", rows);
        File.Move(report + ".partial", report);
        // Stays in the job until the parent closes it, as an AI app's process stays until the app quits.
        Thread.Sleep(60_000);
    }

    static string UserOf(nint process)
    {
        Assert.True(OpenProcessToken(process, 0x0008 /* TOKEN_QUERY */, out var token));
        try
        {
            var buffer = stackalloc byte[256];
            Assert.True(GetTokenInformation(token, 1 /* TokenUser */, buffer, 256, out _));
            Assert.True(ConvertSidToStringSidW(*(nint*)buffer, out var text));
            try { return Marshal.PtrToStringUni(text)!; } finally { LocalFree(text); }
        }
        finally { CloseHandle(token); }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JobLimits
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit; public uint LimitFlags; public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit; public nuint Affinity; public uint PriorityClass, SchedulingClass;
        public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes;
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ChildStartup
    {
        public uint Size; public nint Reserved, Desktop, Title;
        public uint X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public ushort ShowWindow, Reserved2Size; public nint Reserved2, StdInput, StdOutput, StdError;
    }
    [StructLayout(LayoutKind.Sequential)] struct ChildProcess { public nint Process, Thread; public uint ProcessId, ThreadId; }
    [LibraryImport("kernel32.dll", SetLastError = true)] private static partial Microsoft.Win32.SafeHandles.SafeFileHandle CreateJobObjectW(nint attributes, nint name);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(Microsoft.Win32.SafeHandles.SafeFileHandle job, int kind, void* information, uint length);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(Microsoft.Win32.SafeHandles.SafeFileHandle job, nint process);
    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateProcessW(string application, char* commandLine, nint processAttributes, nint threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, char* environment, string? directory, ChildStartup* startup, ChildProcess* information);
    [LibraryImport("kernel32.dll")] private static partial uint ResumeThread(nint thread);
    [LibraryImport("kernel32.dll")] private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid);
    [LibraryImport("kernel32.dll")] private static partial uint GetProcessId(nint process);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateProcess(nint process, uint exitCode);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("kernel32.dll")] private static partial nint LocalFree(nint memory);
    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateDesktopW(string name, nint device, nint mode, uint flags, uint access, nint attributes);
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetThreadDesktop(nint desktop);
    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint process, uint access, out nint token);
    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(nint token, int kind, void* information, uint length, out uint needed);
    [LibraryImport("advapi32.dll", EntryPoint = "ConvertSidToStringSidW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ConvertSidToStringSidW(nint sid, out nint text);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessInJob(nint process, nint job, [MarshalAs(UnmanagedType.Bool)] out bool result);
    [LibraryImport("kernel32.dll")] private static partial uint WaitForSingleObject(nint handle, uint milliseconds);

    [Fact]
    public void The_shell_window_inventory_is_read_and_a_window_without_a_folder_view_is_not_a_tab()
    {
        Assert.SkipWhen(GetShellWindow() == 0, "No interactive Explorer shell in this session.");
        // Windows(), Count, Item(i) and each view's HWND are read; the desktop window holds no shell folder view.
        Assert.Throws<BackgroundNotApplicableException>(() => Explorer.SingleTab(GetDesktopWindow()));
        Assert.False(Explorer.Shows(GetDesktopWindow(), (0, 0, 0)));
    }

    [Fact]
    public void The_desktop_broker_finds_the_interactive_shell_dispatch_by_reference_arguments()
    {
        Assert.SkipWhen(GetShellWindow() == 0, "No interactive Explorer shell in this session.");
        // FindWindowSW(ref CSIDL_DESKTOP, ref missing, SWC_DESKTOP, out hwnd, SWFO_NEEDDISPATCH), then the view's
        // Application: the IShellDispatch2 that launches user applications, here only read.
        using var application = UserApplication.DesktopApplication();
        using var windows = application.CallObject("Windows");
        Assert.NotNull(windows);
        Assert.IsType<int>(windows.Get("Count"));
    }

    // The list is kept for ten minutes: an application installed since was refused as unknown, or taken for another one of
    // the old list that only shares its first word.
    [Fact]
    public void An_application_installed_since_the_start_menu_was_read_is_found()
    {
        var real = McpServer.ReadStartMenu; var reads = 0;
        var before = new McpServer.ClaudeStartApp("Nexus Test Old", "NexusTest.Old_1!App");
        List<McpServer.ClaudeStartApp> menu = [before];
        McpServer.claudeApps = null;
        McpServer.ReadStartMenu = () => { reads++; return [.. menu]; };
        static string Target(string name) => McpServer.PlanClaudeLaunch(name, "", false, false).Target;
        try
        {
            // A list read by this very call is not read again before the refusal.
            Assert.Throws<ActionRefusedException>(() => Target("Nexuslonetest"));
            Assert.Equal(1, reads);
            menu.Add(new("Nexuslonetest", "NexusTest.Lone_1!App"));
            Assert.Equal("NexusTest.Lone_1!App", Target("Nexuslonetest"));
            Assert.Equal(2, reads);
            menu.Add(new("Nexus Test New", "NexusTest.New_1!App"));
            Assert.Equal("NexusTest.New_1!App", Target("Nexus Test New"));
            Assert.Equal(3, reads);
            // A name of the kept list costs no reading; one that exists nowhere costs one, then the refusal.
            Assert.Equal(before.Id, Target("Nexus Test Old"));
            Assert.Equal(3, reads);
            Assert.Throws<ActionRefusedException>(() => Target("Nexusmissingtest"));
            Assert.Equal(4, reads);
            // Part of a longer name of the kept list: the application of that very name, installed since, comes first.
            menu.Add(new("Nexus Test", "NexusTest_1!App"));
            Assert.Equal("NexusTest_1!App", Target("Nexus Test"));
            Assert.Equal(5, reads);
            // Still part of a name only, after the new reading: the longer name is taken, as before.
            Assert.Equal("NexusTest.Lone_1!App", Target("Nexuslone"));
            Assert.Equal(6, reads);
        }
        finally { McpServer.ReadStartMenu = real; McpServer.claudeApps = null; }
    }
}
