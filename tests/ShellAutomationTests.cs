// The shell's automation objects (Shell.Application, ShellWindows, the Start menu's AppsFolder) reached through the
// source-generated IDispatch of ShellDispatch instead of the C# dynamic binder: real objects, read only, nothing is
// launched or navigated. The Start menu enumeration briefly sets the process error mode to 0x1: see NoErrorBoxes.
using System.Runtime.InteropServices;

namespace NexusWindows.Tests;

[Collection(NoErrorBoxes.ShellCollection)]
public partial class ShellAutomationTests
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

    // Either the program runs outside every job (it outlives the session), or a job keeps it despite the breakaway (a
    // packaged AI app such as Claude Desktop, where these tests may run): then it never ran and the refusal says why.
    [Fact]
    public void Without_explorer_a_program_starts_out_of_every_job_or_not_at_all()
    {
        // rundll32 without arguments shows nothing and exits at once: SW_HIDE, no window on the user's desktop.
        var called = false;
        Microsoft.Win32.SafeHandles.SafeProcessHandle process;
        try { process = UserApplication.StartWithoutExplorer(new System.Diagnostics.ProcessStartInfo("rundll32"), () => called = true, 0); }
        catch (UserApplicationUnavailableException refused)
        {
            Assert.False(called);
            Assert.Contains("Nothing was launched", refused.Message);
            // An elevated test host (the CI runner) is refused first: a program it started would be elevated too.
            if (Environment.IsPrivilegedProcess) { Assert.Contains("runs as administrator", refused.Message); return; }
            Assert.True(IsProcessInJob(-1, 0, out var testInJob) && testInJob);
            Assert.Contains("would close with this session", refused.Message);
            return;
        }
        using (process)
        {
            Assert.True(called);
            Assert.True(IsProcessInJob(process.DangerousGetHandle(), 0, out var inJob));
            Assert.False(inJob);
            Assert.Equal(0u, WaitForSingleObject(process.DangerousGetHandle(), 10_000));
        }
    }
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
}
