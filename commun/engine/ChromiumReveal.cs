using System.Diagnostics;
using System.Runtime.InteropServices;

// A Chromium window covered by the user's windows does not render a page it loaded while covered: Chrome marks its
// contents hidden (native window occlusion) and the page publishes no accessibility document until the window is
// shown again (05/11, chrome://extensions and the Chrome Web Store dashboard: « publication: no-document » until a pass
// in front). Measured on Chrome 156 and Edge: neither a foreground nor a raise without activation brings it back, but a
// minimize then a restore without activation does, the window staying where it was in the z-order (covered) and a
// maximized window staying maximized (measured).
// A window created behind the user's windows never rendered at all, even with a strip left visible (bench, 05/11): the
// reveal is done whenever the page published nothing; covered, nothing changes on screen, a visible strip blinks once.
// Its minimize/restore animation disabled, under the shared foreground token; Chrome may activate itself on the restore while the user has been
// idle past the foreground lock timeout: the foreground is given back at once, as after a launch. Since 3.20.4 (the
// user's decision of 14/12/2026) the reveal, like the read in front, happens only after the user's yes (foreground:true).
static partial class ChromiumReveal
{
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint hwnd, int command);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsZoomed(nint hwnd);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
    [LibraryImport("dwmapi.dll")] private static partial int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
    [StructLayout(LayoutKind.Sequential)]
    struct Placement { public int Length, Flags, ShowCommand; public Win32.Point Min, Max; public Win32.Rect Normal; }
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowPlacement(nint hwnd, ref Placement placement);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPlacement(nint hwnd, ref Placement placement);
    const int WPF_RESTORETOMAXIMIZED = 2;
    const int SW_SHOWMINNOACTIVE = 7, SW_SHOWNOACTIVATE = 4, DWMWA_TRANSITIONS_FORCEDISABLED = 3;
    const uint GW_HWNDPREV = 3, SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
    internal const int GuardMs = 600;

    // Why the window is left alone (null: it may be revealed).
    internal static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase) { "chrome", "msedge", "brave", "vivaldi", "opera", "chromium" };
    internal static string? Refusal(bool visible, bool minimized, bool foreground, bool cloaked, bool covered, bool browser = true) =>
        !browser ? "not a browser window with pages (an app may hide to the tray on a minimize; a dialog is owned)" : !visible ? "hidden window" : minimized ? "minimized by the user" : foreground && !covered ? "already in front and visible" : cloaked ? "cloaked (another virtual desktop)" : null;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLayeredWindowAttributes(nint hwnd, out uint key, out byte alpha, out uint flags);
    [LibraryImport("user32.dll")] private static partial int GetWindowRgnBox(nint hwnd, out Win32.Rect rect);
    const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000;
    internal const uint LWA_COLORKEY = 0x1, LWA_ALPHA = 0x2;

    // Whether an exstyle and its layered attributes make a window opaque the way Chrome's occlusion tracker counts it
    // (native_window_occlusion_tracker_win.cc): not click-through, not a tool window, layered only at full alpha without a
    // colour key. Electron and Chrome windows (layered at 255, no redirection bitmap) cover; a shell overlay does not.
    internal static bool Occludes(int exStyle, bool layeredRead, uint layeredFlags, byte alpha) =>
        (exStyle & (WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW)) == 0 &&
        ((exStyle & WS_EX_LAYERED) == 0 || layeredRead && (layeredFlags & LWA_COLORKEY) == 0 && ((layeredFlags & LWA_ALPHA) == 0 || alpha == 255));

    // No pixel of the window is visible: the windows above it that Chrome counts as opaque cover its whole frame (a
    // maximized cover has no rounded corners; any other keeps its DWM corner margin, as for the Tk wheel).
    internal static bool Covered(nint hwnd)
    {
        var covers = new List<(Win32.Rect, int)>();
        for (var above = Win32.GetWindow(hwnd, GW_HWNDPREV); above != 0; above = Win32.GetWindow(above, GW_HWNDPREV))
        {
            if (!Win32.IsWindowVisible(above) || Win32.IsIconic(above) || Win32.IsCloaked(above) || GetWindowRgnBox(above, out _) != 0) continue;
            var ex = Win32.ExStyle(above);
            var read = GetLayeredWindowAttributes(above, out _, out var alpha, out var flags);
            if (!Occludes(ex, read, flags, alpha)) continue;
            covers.Add((TkWheel.Frame(above), IsZoomed(above) ? 0 : Math.Max(TkWheel.Corner(above), 1)));
        }
        return TkWheel.Covered(TkWheel.Frame(hwnd), covers);
    }

    // A browser window that hosts pages: top level (a dialog of Chrome, owned by its window, is never minimized) with a page
    // host child (Chrome_RenderWidgetHostHWND).
    // Edge 159 has no Chrome_RenderWidgetHostHWND child any more, only its "Intermediate D3D Window" (Edge accessibility
    // probe of 14/12/2026: the reveal had stopped applying to Edge).
    static bool BrowserWindow(nint hwnd) => Win32.GetWindow(hwnd, Win32.GW_OWNER) == 0 &&
        (Win32.FindWindowExW(hwnd, 0, "Chrome_RenderWidgetHostHWND", null) != 0 || Win32.FindWindowExW(hwnd, 0, "Intermediate D3D Window", null) != 0);

    // True when the window went through a minimize and a restore; the caller reads the document again.
    // Edge activates itself when it is restored (the guard below gave the foreground back each time; WindowsAgentArena
    // bench of 14/12/2026): a reveal is a passage in front too, so it is part of the read the user agreed to
    // (look with foreground:true), never done on the engine's own initiative.
    public static bool TryReveal(nint hwnd)
    {
        if (!frontReadAllowed) return false;
        var refusal = Refusal(Win32.IsWindowVisible(hwnd), Win32.IsIconic(hwnd), Win32.GetForegroundWindow() == hwnd,
            Win32.IsCloaked(hwnd), Covered(hwnd), Browsers.Contains(Program.ProcessName(Win32.ProcessOf(hwnd))) && BrowserWindow(hwnd));
        if (refusal != null) return false;
        ForegroundToken token;
        try { token = ForegroundToken.Acquire("Chromium page reveal (covered window)"); }
        catch (TimeoutException) { return false; }
        using (token)
        {
            EmergencyStop.ThrowIfStopped();
            if (Win32.IsIconic(hwnd)) return false; // minimized by the user while the token was waited for: never restored
            var noted = Win32.GetForegroundWindow();
            var input = Win32.Probe().LastInput;
            var previous = Win32.GetWindow(hwnd, GW_HWNDPREV);
            int on = 1, off = 0;
            DwmSetWindowAttribute(hwnd, DWMWA_TRANSITIONS_FORCEDISABLED, ref on, sizeof(int));
            try
            {
                var maximized = IsZoomed(hwnd);
                ShowWindow(hwnd, SW_SHOWMINNOACTIVE);
                // A maximized window comes back maximized (measured); said again to Windows in case its placement forgot it.
                var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
                if (maximized && GetWindowPlacement(hwnd, ref placement) && (placement.Flags & WPF_RESTORETOMAXIMIZED) == 0)
                {
                    placement.Flags |= WPF_RESTORETOMAXIMIZED; placement.ShowCommand = SW_SHOWMINNOACTIVE; SetWindowPlacement(hwnd, ref placement);
                }
                ShowWindow(hwnd, SW_SHOWNOACTIVATE);
                var timer = Stopwatch.StartNew();
                while (timer.ElapsedMilliseconds < GuardMs)
                {
                    var now = Win32.GetForegroundWindow();
                    if (now != noted && now != 0 && Win32.ProcessOf(now) == Win32.ProcessOf(hwnd)) ForegroundReturn.GiveBack(noted, hwnd, input);
                    Thread.Sleep(10);
                }
                // Back under the same window as before (the restore can raise it).
                if (previous != 0 && Win32.IsWindow(previous) && Win32.GetWindow(hwnd, GW_HWNDPREV) != previous)
                    SetWindowPos(hwnd, previous, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            }
            finally { DwmSetWindowAttribute(hwnd, DWMWA_TRANSITIONS_FORCEDISABLED, ref off, sizeof(int)); }
            return true;
        }
    }

    // Edge 159 (and Chromium with it) builds its pages' accessibility only once a UI Automation client asks while the
    // browser is the foreground window: a covered Edge opened by the user published its toolbar and never its page, to
    // every tool, whatever was asked of it in the background (MSAA, IAccessible2, UIA events, the window uncovered,
    // even SPI_SETSCREENREADER; Edge accessibility probe of 14/12/2026). In front for the length of one UIA request
    // (130 to 190 ms measured), the page came, and stayed readable in the background for the rest of the browser's life.
    // 3.20.2 did that by itself; the user's decision of 14/12/2026 is that the foreground is never taken without asking,
    // even briefly: the look says the page is not readable in the background and gives the hand-off sentence
    // (HandOff.Browser), and the read in front happens only when the AI asks for it again with foreground:true after the
    // user's yes. Then the engine waits for the user's hands to be off, brings the window in front under the shared
    // foreground token, reads until the page shows (600 ms at most) and gives the user's window back at once.
    [ThreadStatic] static bool frontReadAllowed;
    internal const int ActivationMs = 600, ActivationQuietMs = 1618, ActivationWaitMs = 8000;
    internal static bool ActivationDue(bool allowed, bool browser, bool foreground, bool minimized, bool cloaked) =>
        allowed && browser && !foreground && !minimized && !cloaked;

    /// <summary>The read in front the user agreed to, for the calls made inside the scope (look with foreground:true).</summary>
    internal static IDisposable AllowFrontRead() { var was = frontReadAllowed; frontReadAllowed = true; return new Restore(() => frontReadAllowed = was); }
    sealed class Restore(Action undo) : IDisposable { public void Dispose() => undo(); }

    /// <summary>A browser's top-level window (Chrome, Edge...).</summary>
    internal static bool IsBrowserWindow(nint hwnd) => Browsers.Contains(Program.ProcessName(Win32.ProcessOf(hwnd))) && BrowserWindow(hwnd);

    /// <summary>NexusBrowser installed: its native messaging host declared to Chrome for the user (the key its installer
    /// writes, HKCU\Software\Google\Chrome\NativeMessagingHosts\com.nexus.browser_auth) and the manifest it names on disk.
    /// NexusBrowser drives Chrome only.</summary>
    internal static bool NexusBrowserInstalled()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Google\Chrome\NativeMessagingHosts\com.nexus.browser_auth");
            return key?.GetValue(null) is string manifest && manifest.Length > 0 && File.Exists(manifest);
        }
        catch (Exception error) when (error is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return false; }
    }

    public static bool TryActivateAccessibility(nint hwnd, Func<bool> pageShows)
    {
        var pid = Win32.ProcessOf(hwnd);
        if (!ActivationDue(frontReadAllowed, IsBrowserWindow(hwnd), Win32.GetForegroundWindow() == hwnd, Win32.IsIconic(hwnd), Win32.IsCloaked(hwnd))) return false;
        frontReadAllowed = false; // one read in front per agreement, whatever the look reads again after it
        // The user said yes: their hands off first (as the standard hand-off), never in the middle of their typing.
        var wait = Stopwatch.StartNew();
        while ((uint)Environment.TickCount - Win32.Probe().LastInput < ActivationQuietMs)
        {
            EmergencyStop.ThrowIfStopped();
            if (wait.ElapsedMilliseconds >= ActivationWaitMs) throw new JulienActiveException("Read in front deferred: the user is typing or moving the mouse; look again with foreground:true when their hands are off");
            Thread.Sleep(50);
        }
        ForegroundToken token;
        try { token = ForegroundToken.Acquire("Chromium page accessibility (one UIA request in front, agreed by the user)"); }
        catch (TimeoutException) { return false; }
        using (token)
        {
            EmergencyStop.ThrowIfStopped();
            var noted = Win32.GetForegroundWindow();
            var input = Win32.Probe().LastInput;
            if (noted == 0 || noted == hwnd || Win32.ProcessOf(noted) == pid) return false;
            var shown = false;
            var own = Win32.GetCurrentThreadId();
            var thread = Win32.GetWindowThreadProcessId(noted, out _);
            var attached = thread != 0 && thread != own && Win32.AttachThreadInput(own, thread, true);
            try { Win32.BringWindowToTop(hwnd); Win32.SetForegroundWindow(hwnd); }
            finally { if (attached) Win32.AttachThreadInput(own, thread, false); }
            try
            {
                var timer = Stopwatch.StartNew();
                while (timer.ElapsedMilliseconds < ActivationMs && Win32.Probe().LastInput == input)
                {
                    if (pageShows()) { shown = true; break; }
                    Thread.Sleep(30);
                }
            }
            finally { ForegroundReturn.GiveBack(noted, hwnd, input); }
            return shown;
        }
    }
}
