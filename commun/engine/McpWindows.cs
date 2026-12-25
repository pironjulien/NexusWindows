using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;

static partial class McpServer
{
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsZoomed(nint hwnd);
    [LibraryImport("user32.dll")] private static partial nint MonitorFromWindow(nint hwnd, uint flags);
    [StructLayout(LayoutKind.Sequential)] struct MonitorBox { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MonitorDetails { public int Size; public MonitorBox Monitor, Work; public uint Flags; }
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfoW(nint monitor, ref MonitorDetails info);

    // Maximized over more than its monitor (05/11: Antigravity brought back from the notification area by its own second
    // instance, maximized 5138 px wide across both screens).
    internal static bool MaximizedAcrossMonitors(nint hwnd)
    {
        if (!IsZoomed(hwnd) || !Win32.GetWindowRect(hwnd, out var rect)) return false;
        var info = new MonitorDetails { Size = Marshal.SizeOf<MonitorDetails>() };
        if (!GetMonitorInfoW(MonitorFromWindow(hwnd, 2 /* MONITOR_DEFAULTTONEAREST */), ref info)) return false;
        return rect.Width > info.Monitor.Right - info.Monitor.Left + 64 || rect.Height > info.Monitor.Bottom - info.Monitor.Top + 64;
    }

    // A window the app hid in the notification area (closed to the tray, process still running) is brought back behind the
    // user's windows, without activation, at its own place (window placement): the three agents can then see it and act
    // in it while the user keeps working. Same boundary as the window tool (token, pause, identity).
    internal static string BringBackHidden(SessionState state, (long Id, string App, string Title, long Pid) target)
    {
        var left = Program.InputLeft; // showing the window is not the gesture asked for: the journal does not count it
        try { return Str(ObjectOf(ExecuteWindowTool(state, target, "restore", new JsonObject())), "status"); }
        finally { Program.InputLeft = left; }
    }
    internal static string ShellClass(string name) => name == "taskbar" ? "Shell_TrayWnd" : name == "desktop" ? "Progman" : "";
    // Explorer's taskbar or desktop, null when this desktop has none: a desktop without an Explorer shell (kiosk, custom
    // shell, a desktop made with CreateDesktop) still has ordinary windows to list and act in. Until 3.18.2 the missing
    // surface threw, and `windows` and every window named by its id failed with it (NexusWindows#14).
    internal static (long Id, string App, string Title, long Pid)? ShellWindow(string name, Func<string, nint>? find = null)
    {
        var cls = ShellClass(name);
        if (cls.Length == 0) return null;
        var hwnd = find != null ? find(cls) : Win32.FindWindowExW(0, 0, cls, null);
        if (hwnd == 0) return null;
        var pid = (int)Win32.ProcessOf(hwnd);
        // The image path with limited rights (MainModule reads the process's memory: refused for an elevated process).
        return ((long)hwnd, "process:" + (Program.ImagePath(pid) ?? throw new InvalidOperationException("Process path unavailable")), name, pid);
    }
    // UI family of a top-level window. A WinUI 3 app (Photos, Notepad, Feedback Hub) or a XAML Islands one (Terminal) has a
    // Win32 frame class of its own and draws its content in a content bridge child: until 3.18.10 they were all "Win32".
    // Explorer hosts a bridge for its header only, so the visible bridge must cover most of the window to name it.
    internal static readonly string[] ContentBridgeClasses = ["Microsoft.UI.Content.DesktopChildSiteBridge", "Windows.UI.Composition.DesktopWindowContentBridge"];
    internal static string FrameworkOf(string cls, Func<double> bridgeShare) =>
        cls.StartsWith("HwndWrapper", StringComparison.Ordinal) ? "WPF"
        : cls.StartsWith("Chrome_", StringComparison.Ordinal) ? "Chromium"
        : cls.StartsWith("Windows.UI.", StringComparison.Ordinal) || cls == "ApplicationFrameWindow" ? "UWP"
        : cls == "WinUIDesktopWin32WindowClass" || bridgeShare() >= 0.5 ? "WinUI"
        : "Win32";
    static double ContentBridgeShare(nint window, double area)
    {
        if (area <= 0) return 0;
        double largest = 0;
        Win32.EnumChildWindows(window, (child, _) =>
        {
            if (Array.IndexOf(ContentBridgeClasses, Win32.ClassName(child)) >= 0 && Win32.IsWindowVisible(child) && Win32.GetWindowRect(child, out var box))
                largest = Math.Max(largest, box.Width * (double)box.Height);
            return true;
        }, 0);
        return largest / area;
    }
    // Process, framework, size and state of each listed window, for the three profiles.
    static void AddWindowFields(JsonObject row, long id, string app)
    {
        var hwnd = (nint)id; var cls = Win32.ClassName(hwnd);
        Win32.GetWindowRect(hwnd, out var rect);
        row["process"] = app.StartsWith("process:", StringComparison.Ordinal) ? System.IO.Path.GetFileName(app[8..]) : app;
        row["framework"] = FrameworkOf(cls, () => ContentBridgeShare(hwnd, rect.Width * (double)rect.Height));
        row["width"] = rect.Width; row["height"] = rect.Height;
        row["minimized"] = Win32.IsIconic(hwnd); row["maximized"] = IsZoomed(hwnd);
        row["foreground"] = Win32.GetForegroundWindow() == hwnd; row["hidden"] = !Win32.IsWindowVisible(hwnd) || Win32.IsCloaked(hwnd);
        row["owner"] ??= 0; row["surface"] = cls == "Shell_TrayWnd" ? "taskbar" : cls is "Progman" or "WorkerW" ? "desktop" : "";
    }
    internal readonly record struct WindowToolIdentity(long Window, long Pid, string Birth, long Owner, string Class);
    internal static bool SameWindowToolIdentity(WindowToolIdentity expected, WindowToolIdentity actual) => expected == actual;
    static WindowToolIdentity ReadWindowToolIdentity((long Id, string App, string Title, long Pid) target)
    {
        var window = (nint)target.Id;
        if (!Win32.IsWindow(window) || Win32.ProcessOf(window) != target.Pid)
            throw new ActionRefusedException("Window identity changed before window management; nothing was sent");
        using var process = Process.GetProcessById((int)target.Pid);
        var birth = Program.ProcessStartedUtc((uint)target.Pid);
        if (string.IsNullOrEmpty(birth)) throw new ActionRefusedException("Window process birth unavailable; nothing was sent");
        var cls = Win32.ClassName(window);
        if (GardeFous.BlockReason(process.ProcessName, cls) is { } blocked) throw new GuardRailException(blocked);
        // ApplicationFrameHost is attested against the content application's AppId by Program.Execute.
        if (!process.ProcessName.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase)
            && !Program.AppId(process).Equals(target.App, StringComparison.OrdinalIgnoreCase))
            throw new ActionRefusedException("Window application identity changed; nothing was sent");
        var identity = new WindowToolIdentity(target.Id, target.Pid, birth, (long)Win32.GetWindow(window, Win32.GW_OWNER), cls);
        if (!Win32.IsWindow(window) || Win32.ProcessOf(window) != target.Pid || process.HasExited)
            throw new ActionRefusedException("Window identity changed while reading its owner; nothing was sent");
        return identity;
    }
    // A window command whose outcome is unknown keeps its real cause (03/12: "front" on a sleeping screen only said "may
    // have been sent", and the AI could not tell why).
    internal static JsonObject WindowCommandUnconfirmed(string action, Exception error) => new()
    {
        ["ok"] = false, ["action"] = action, ["status"] = "sent-unconfirmed", ["verified"] = false,
        ["performed"] = true, ["state"] = "unknown", ["technique"] = "background:win32", ["error_type"] = NativeAttemptError(error), ["cause"] = error.Message,
        ["message"] = $"Window command may have been sent, then failed: {error.Message.TrimEnd('.')}. Inspect its current state before deciding anything else. No automatic replay.",
    };
    static JsonElement ExecuteWindowTool(SessionState state, (long Id, string App, string Title, long Pid) target, string action, JsonObject args)
    {
        Program.InputStarted = false;
        if (state.Interaction != null) throw new ActionRefusedException("End the foreground interaction before managing a window; nothing was sent");
        var identity = ReadWindowToolIdentity(target);
        var request = new JsonObject { ["operation"] = action == "close" ? "close" : "manageWindow", ["windowId"] = target.Id,
            ["app"] = target.App, ["expectedPid"] = identity.Pid, ["expectedProcessStartedUtc"] = identity.Birth, ["expectedOwner"] = identity.Owner };
        if (action != "close")
        {
            request["action"] = action;
            foreach (var key in new[] { "x", "y", "width", "height", "foreground" }) if (args[key] != null) request[key] = args[key]!.DeepClone();
            WindowManagement.Prepare(EngineJson.SerializeToElement(request)); // Reject malformed commands before waiting or taking a token.
        }
        void CheckIdentity()
        {
            EmergencyStop.ThrowIfStopped();
            if (!SameWindowToolIdentity(identity, ReadWindowToolIdentity(target)))
                throw new ActionRefusedException("Window identity changed while waiting to manage it; nothing was sent");
        }
        if (action == "close") { CheckIdentity(); return ExecuteInternal(request); }
        // ShowWindow and placement can activate an application, even for a background command.
        // This is the same presence/token boundary as the legacy Node manageWindow implementation.
        NativeMcpGuard.WaitForPause();
        using var token = ForegroundToken.Acquire("Native MCP window management");
        NativeMcpGuard.RequirePause(); CheckIdentity();
        using var presence = NativeMcpGuard.PhysicalScope();
        var noted = Win32.GetForegroundWindow();
        var returned = "none";
        JsonObject outcome;
        try
        {
            NativeMcpGuard.CheckInterruption(); CheckIdentity();
            outcome = ObjectOf(ExecuteInternal(request));
        }
        catch (Exception error) when (Program.InputStarted) { outcome = WindowCommandUnconfirmed(action, error); }
        finally
        {
            returned = NativeMcpGuard.UserResumed ? "kept-by-user" : action == "front" ? "kept-requested"
                : ForegroundReturn.GiveBack(noted, (nint)target.Id);
        }
        outcome["foregroundReturned"] = returned;
        return EngineJson.SerializeToElement(outcome);
    }
}
