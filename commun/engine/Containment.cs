using System.Runtime.InteropServices;
using System.Text;

// Agent sandboxes (14/12/2026). An AI app may start programs inside a sandbox that cuts them off from the user's
// desktop: Codex's Windows sandbox runs commands under a restricted token or a dedicated account in a job object that
// forbids handles to other processes' windows (measured on this PC: 0 visible windows instead of 15), and Windows'
// agent containment (MXC) runs contained servers in a separate, non-interactive session. NexusWindows started there
// would see no window and act on nothing; it says so plainly at every tool call instead, with the fix. Started the
// normal way (an MCP server of the AI app, Codex's app-server included), none of these holds and nothing changes.
static partial class Containment
{
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ProcessIdToSessionId(uint pid, out uint session);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessInJob(nint process, nint job, [MarshalAs(UnmanagedType.Bool)] out bool inJob);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryInformationJobObject(nint job, int infoClass, void* info, int length, out int returned);
    [LibraryImport("kernel32.dll")] private static partial nint GetCurrentProcess();
    [LibraryImport("wtsapi32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSQuerySessionInformationW(nint server, uint session, int infoClass, out nint buffer, out int bytes);
    [LibraryImport("wtsapi32.dll")] private static partial void WTSFreeMemory(nint memory);

    const int JobObjectBasicUIRestrictions = 4, WTSUserName = 5, WTSDomainName = 7;
    const uint UiLimitHandles = 0x1;

    static string? reason;
    static bool known;
    // Test seam.
    internal static Func<string?> Probe { get; set; } = Read;

    // Null when NexusWindows can reach the user's desktop; otherwise what cuts it off and how to start it properly.
    internal static string? Reason()
    {
        if (!known) { reason = Probe(); known = true; }
        return reason;
    }
    internal static void Reset() { known = false; reason = null; }

    internal static string Message(string why) =>
        "NexusWindows is running inside an agent sandbox (" + why + "): Windows hides the user's windows and input from it, so nothing can be seen or done. " +
        "Start it as an MCP server of the AI app (its MCP configuration, as installed), never through a sandboxed shell command; in Codex keep it under [mcp_servers], which the app-server starts outside the command sandbox. Nothing was sent";

    static unsafe string? Read()
    {
        if (!ProcessIdToSessionId((uint)Environment.ProcessId, out var session)) return null;
        // Session 0 (services, CI runners) has no signed-in user to compare with and no window of the user's: left alone.
        if (session == 0) return null;
        // A job that forbids handles to other processes' windows (JOB_OBJECT_UILIMIT_HANDLES): every window but its own
        // is invisible to it.
        if (IsProcessInJob(GetCurrentProcess(), 0, out var inJob) && inJob)
        {
            uint limits;
            if (QueryInformationJobObject(0, JobObjectBasicUIRestrictions, &limits, sizeof(uint), out _) && (limits & UiLimitHandles) != 0)
                return Message("a job object that forbids handles to other programs' windows");
        }
        // A private desktop with nobody else's window on it (Codex's "CodexSandboxDesktop-…", measured 14/12/2026): the
        // user's windows are on another desktop. A desktop the user made and works on (NexusWindows#14) has their windows.
        var desktop = DesktopName();
        if (desktop.Length > 0 && !desktop.Equals("Default", StringComparison.OrdinalIgnoreCase) && !OthersWindowShown())
            return Message("the private desktop " + desktop + ", where none of the user's windows are");
        // Another account than the one signed in to this session (a sandbox account such as CodexSandboxOffline).
        var sessionUser = SessionAccount(session);
        var self = global::System.Security.Principal.WindowsIdentity.GetCurrent().Name;
        if (sessionUser != null && !sessionUser.Equals(self, StringComparison.OrdinalIgnoreCase))
            return Message("account " + self + ", not " + sessionUser + " who is signed in to this session");
        return null;
    }

    [LibraryImport("user32.dll")] private static partial nint GetThreadDesktop(uint thread);
    [LibraryImport("kernel32.dll")] private static partial uint GetCurrentThreadId();
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetUserObjectInformationW(nint handle, int index, char* buffer, int length, out int needed);
    static unsafe string DesktopName()
    {
        var buffer = stackalloc char[256];
        return GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), 2 /* UOI_NAME */, buffer, 512, out _) ? new string(buffer) : "";
    }
    static bool OthersWindowShown()
    {
        var shown = false; var self = (uint)Environment.ProcessId;
        Win32.EnumWindows((hwnd, _) => { if (Win32.IsWindowVisible(hwnd) && Win32.ProcessOf(hwnd) != self) { shown = true; return false; } return true; }, 0);
        return shown;
    }
    static string? SessionAccount(uint session)
    {
        string? Query(int info)
        {
            if (!WTSQuerySessionInformationW(0, session, info, out var buffer, out _) || buffer == 0) return null;
            try { return Marshal.PtrToStringUni(buffer); } finally { WTSFreeMemory(buffer); }
        }
        var user = Query(WTSUserName); var domain = Query(WTSDomainName);
        return string.IsNullOrEmpty(user) ? null : string.IsNullOrEmpty(domain) ? user : domain + "\\" + user;
    }

    // --containment: prints the verdict (support and the bench).
    internal static int Command()
    {
        Console.WriteLine(Reason() ?? "not contained: the user's desktop is reachable");
        return Reason() == null ? 0 : 1;
    }
}
