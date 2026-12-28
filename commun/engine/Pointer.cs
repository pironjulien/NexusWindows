using System.Runtime.InteropServices;

// Click, double click, right click and wheel in the background at a point of a NATIVE capture (shared bench of the three
// NexusWindows profiles, 21/10/2026, Codex's plan step 5): messages posted to the deepest child under the point,
// foreground and cursor untouched. The DWM frame noted at the capture is read again just before the input: a moved or
// resized window = refused (observe again). Win32 and WinForms; Chromium: posted click, wheel through DevTools if the
// target has a debugging port (Cdp.cs; a posted wheel is ignored, measured); WPF: wheel through UI Automation semantic
// scrolling (ComWorker scrollAt); Tk: click sent with the button simulated for its thread, list scrolled through its
// native bar (TkInput.cs). UWP and the rest of WPF: not applicable (posted mouse ignored). Hover (26/10, parity with
// Windows-MCP): a single WM_MOUSEMOVE posted to the control under the point (Win32, WinForms; sent to Tk), cursor
// untouched; elsewhere not applicable (the helper's real mouse as a fallback). Point of a selector: without a capture
// frame, the point (center read in a fresh tree) only has to be inside the window.
static partial class Pointer
{
    [LibraryImport("user32.dll")] private static partial nint ChildWindowFromPointEx(nint parent, Win32.Point point, uint flags);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ScreenToClient(nint hwnd, ref Win32.Point point);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int GetClassNameW(nint hwnd, [Out] char[] name, int max);
    [LibraryImport("dwmapi.dll")] private static partial int DwmGetWindowAttribute(nint hwnd, int attribute, out Win32.Rect rect, int size);
    [LibraryImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] private static partial int DwmGetWindowAttributeInt(nint hwnd, int attribute, out int value, int size);
    [LibraryImport("user32.dll")] private static partial nint WindowFromPoint(Win32.Point point);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [StructLayout(LayoutKind.Sequential)] struct GuiThreadInfo
    {
        public int Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public Win32.Rect CaretRect;
    }

    // Trace of the last posted click (shared bench: WinForms double click without effect, Codex's plan of 22/10): targeted
    // window (HWND, class, thread), client point, posted messages, the window really under the point (WinForms raises
    // Click and DoubleClick only if WindowFromPoint of the release point is the control itself: Control.WmMouseUp) and the
    // thread's state after sending (capture, focus). Receipt of posted messages cannot be observed without a hook in the
    // target process: it is inferred from that state, never asserted.
    [ThreadStatic] public static object? LastTrace;

    internal static void InRecipientContext(Func<nint> enter, Action send, Action<nint> restore)
    {
        var previous = enter();
        if (previous == 0) throw new ActionRefusedException("Recipient DPI context unavailable; no pointer message sent");
        try { send(); }
        finally { restore(previous); }
    }

    const uint WM_MOUSEMOVE = 0x0200, WM_MOUSEWHEEL = 0x020A, WM_MOUSEHWHEEL = 0x020E;
    static readonly Dictionary<string, (uint Down, uint Up, int Mk, uint Dbl)> Buttons = new()
    {
        ["left"] = (0x0201, 0x0202, 0x0001, 0x0203),
        ["right"] = (0x0204, 0x0205, 0x0002, 0x0206),
        ["middle"] = (0x0207, 0x0208, 0x0010, 0x0209),
    };

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetScrollInfo(nint hwnd, int bar, ref ScrollInfo info);
    [StructLayout(LayoutKind.Sequential)] struct ScrollInfo { public uint Size, Mask; public int Min, Max; public uint Page; public int Pos, TrackPos; }
    internal const string WheelReadBack = "scroll position read back";

    // Window whose own scroll bar on that axis a posted wheel moves: the control under the point, else its nearest
    // ancestor up to the top-level window with that bar (DefWindowProc passes a wheel it does not use to the parent).
    internal static nint WheelScroller(nint under, nint top, bool vertical)
    {
        for (var current = under; current != 0; current = current == top ? 0 : Win32.GetParent(current))
            if ((Win32.Style(current) & (vertical ? 0x00200000 /* WS_VSCROLL */ : 0x00100000 /* WS_HSCROLL */)) != 0 && ScrollPosition(current, vertical) != null)
                return current;
        return 0;
    }
    internal static int? ScrollPosition(nint window, bool vertical)
    {
        var info = new ScrollInfo { Size = (uint)Marshal.SizeOf<ScrollInfo>(), Mask = 0x4 /* SIF_POS */ };
        return GetScrollInfo(window, vertical ? 1 /* SB_VERT */ : 0 /* SB_HORZ */, ref info) ? info.Pos : null;
    }

    static string ClassOf(nint hwnd) { var b = new char[256]; var n = GetClassNameW(hwnd, b, b.Length); return new string(b, 0, Math.Max(0, n)); }
    static nint Lparam(int x, int y) => (nint)(((y & 0xFFFF) << 16) | (x & 0xFFFF));

    static nint DeepestChild(nint top, int x, int y)
    {
        var current = top;
        for (var i = 0; i < 32; i++)
        {
            var p = new Win32.Point { X = x, Y = y };
            ScreenToClient(current, ref p);
            var child = ChildWindowFromPointEx(current, p, 0x0001 | 0x0002 | 0x0004); // CWP_SKIPINVISIBLE | SKIPDISABLED | SKIPTRANSPARENT
            if (child == 0 || child == current) break;
            current = child;
        }
        return current;
    }

    // The visible pop-up the window owns (Chrome's extension menu or bubble, a WinForms or Qt drop-down) that lies under
    // the point: it is drawn above its owner, so a click at that pixel belongs to it, not to the owner. 19/12/2026: the
    // click on « Pas de filtrage » in uBlock Origin Lite's menu was posted to Chrome's main window under it, which closed
    // the menu. On screen, the window Windows itself finds at that pixel decides (it skips click-through windows: a
    // tooltip, Chrome's hover card or status bubble). Off screen or under another application's window, the owned pop-ups
    // are read from the top of the Z order (EnumWindows), never a click-through, cloaked, tooltip or shadow window, and
    // within their visible frame (DWM bounds, without the drawn shadow).
    internal static nint OwnedPopupAt(nint window, int x, int y)
    {
        var pid = Win32.ProcessOf(window);
        var hit = WindowFromPoint(new Win32.Point { X = x, Y = y });
        var hitRoot = hit == 0 ? 0 : Win32.GetAncestor(hit, Win32.GA_ROOT);
        if (hitRoot != 0 && Win32.ProcessOf(hitRoot) == pid)
            return hitRoot != window && Win32.OwnedBy(hitRoot, window) && Clickable(hitRoot) ? hitRoot : 0;
        nint found = 0;
        Win32.EnumWindows((h, _) =>
        {
            if (h == window || Win32.ProcessOf(h) != pid || !Win32.OwnedBy(h, window) || !Clickable(h)) return true;
            if (DwmGetWindowAttribute(h, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out var r, 16) != 0 && !Win32.GetWindowRect(h, out r)) return true;
            if (x < r.Left || y < r.Top || x >= r.Right || y >= r.Bottom) return true;
            found = h;
            return false;
        }, 0);
        return found;
    }
    static bool Clickable(nint popup)
    {
        if (!Win32.IsWindowVisible(popup) || Win32.IsIconic(popup) || (Win32.GetWindowLongW(popup, -20) & 0x20 /* WS_EX_TRANSPARENT */) != 0) return false;
        if (DwmGetWindowAttributeInt(popup, 14 /* DWMWA_CLOAKED */, out var cloaked, 4) == 0 && cloaked != 0) return false;
        var cls = ClassOf(popup);
        return !cls.Contains("tooltip", StringComparison.OrdinalIgnoreCase) && !Program.ShadowClass(cls);
    }

    static PointerThreadStateJson? ThreadState(uint thread)
    {
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        return GetGUIThreadInfo(thread, ref info) ? new PointerThreadStateJson(capture: (long)info.Capture, focus: (long)info.Focus, active: (long)info.Active) : null;
    }

    // Interfaces where a posted click has no effect (WPF, UWP/WinUI, Firefox; measured): a click at a point there is either
    // the UIA gesture of the single actionable element under it (McpSession) or the brief foreground input.
    internal static bool IgnoresPostedClick(nint window)
    {
        var cls = ClassOf(window);
        return cls.StartsWith("HwndWrapper", StringComparison.Ordinal) || cls == "ApplicationFrameWindow" || cls.StartsWith("Windows.UI.", StringComparison.Ordinal) || cls.StartsWith("Mozilla", StringComparison.Ordinal);
    }

    // Windows 11's XAML surfaces inside a classic window (Paint's ribbon and canvas): the host window at the point drops
    // posted mouse messages as well (Paint 11.2302 and 11.2609, 26/12/2026: tools, colours, menus and canvas, no effect).
    // Same routes as a whole WinUI window: the element's own gesture, or a refusal. In Paint only: other applications with
    // the same hosts (Explorer, Notepad, Terminal) were not measured and keep the posted click.
    internal static bool XamlSurface(string windowClass) => windowClass is "Windows.UI.Composition.DesktopWindowContentBridge" or "Microsoft.UI.Content.DesktopChildSiteBridge";
    internal static bool IgnoresPostedClickAt(nint window, int x, int y)
    {
        if (IgnoresPostedClick(window)) return true;
        var previous = Win32.SetThreadDpiAwarenessContext(-4); // PER_MONITOR_AWARE_V2, like the point
        try { return IsPaint(window) && OwnedPopupAt(window, x, y) == 0 && XamlSurface(ClassOf(DeepestChild(window, x, y))); }
        finally { if (previous != 0) Win32.SetThreadDpiAwarenessContext(previous); }
    }
    // Whether a XAML surface is what a wheel at this point reaches.
    internal static bool XamlAt(nint window, int x, int y)
    {
        var previous = Win32.SetThreadDpiAwarenessContext(-4); // PER_MONITOR_AWARE_V2, like the point
        try { return XamlSurface(ClassOf(DeepestChild(window, x, y))); }
        finally { if (previous != 0) Win32.SetThreadDpiAwarenessContext(previous); }
    }

    public static Outcome Act(nint window, string action, int x, int y, int[] frame, string button, int count, int deltaY, int deltaX, Action started, int toX = 0, int toY = 0)
    {
        // Real pixels of each screen, like the capture (Capture.cs): point, frame and client origin in the same space.
        var previous = Win32.SetThreadDpiAwarenessContext(-4); // PER_MONITOR_AWARE_V2
        try { return ActPhysicalPixels(window, action, x, y, frame, button, count, deltaY, deltaX, started, toX, toY); }
        finally { if (previous != 0) Win32.SetThreadDpiAwarenessContext(previous); }
    }

    static Outcome ActPhysicalPixels(nint window, string action, int x, int y, int[] frame, string button, int count, int deltaY, int deltaX, Action started, int toX = 0, int toY = 0)
    {
        var cls = ClassOf(window);
        var chromium = cls.StartsWith("Chrome_WidgetWin_", StringComparison.Ordinal);
        var wpf = cls.StartsWith("HwndWrapper", StringComparison.Ordinal);
        var tk = cls == "TkTopLevel";
        var classic = !chromium && !wpf && cls != "ApplicationFrameWindow" && !cls.StartsWith("Windows.UI.", StringComparison.Ordinal) &&
            cls != "TkTopLevel" && !cls.StartsWith("Mozilla", StringComparison.Ordinal);
        if (action is not ("click" or "wheel" or "hover" or "drag")) throw new InvalidOperationException("Unknown pointer action");
        // Drag and drop (01/11): a Chromium or CEF page with a proven DevTools port receives it in the background, and Paint's
        // own drawing canvas takes the posted button, moves and release (CanvasDrag, 26/12/2026). Elsewhere Windows' drag loop
        // (OLE DoDragDrop) reads the real mouse: posted messages would make it drop what it carries under the user's real
        // cursor. Never posted: real mouse only, with foreground:true.
        var canvasDrag = action == "drag" && classic && IsPaint(window);
        if (action == "drag" && !canvasDrag && !((chromium || ChromiumInput.IsCefHost(window)) && Cdp.HasPort(window)))
            throw new BackgroundNotApplicableException(DragFollowsMouse);
        if (!classic && !(chromium && action is "click" or "wheel" or "drag") && !(wpf && action == "wheel") && !(tk && action is "click" or "wheel" or "hover"))
            throw new BackgroundNotApplicableException("This interface ignores posted mouse input (measured): no background technique");
        if (!Win32.IsWindowEnabled(window)) throw new ActionRefusedException("Window is disabled (a modal dialog may be open)");
        if (Win32.IsIconic(window)) throw new ActionRefusedException("Window is minimized: observe again");
        // Geometry read again: the image's point targets the same pixel only if the frame has not moved since the capture.
        if (DwmGetWindowAttribute(window, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out var now, 16) != 0 ||
            (frame.Length != 4 && !(action == "hover" && frame.Length == 0)) ||
            (frame.Length == 4 && (now.Left != frame[0] || now.Top != frame[1] || now.Width != frame[2] || now.Height != frame[3])))
            throw new ActionRefusedException("Window moved or resized since the native capture: observe again");
        if (x < now.Left || y < now.Top || x >= now.Right || y >= now.Bottom) throw new ActionRefusedException("Point is outside the window");
        if (action == "drag")
        {
            if (toX < now.Left || toY < now.Top || toX >= now.Right || toY >= now.Bottom) throw new ActionRefusedException("Drop point is outside the window");
            return canvasDrag ? CanvasDrag(window, x, y, toX, toY, started) : Cdp.Drag(window, x, y, toX, toY, started);
        }
        // A single technique per gesture: the interface's, never a second one after a send (shared bench of 21/10).
        // Chromium without a DevTools port (the user's own browser, a long web page): the posted wheel is ignored, so the
        // page's UI Automation ScrollPattern under the point scrolls it, read back like WPF (Chrome Web Store, 31/10).
        if (action == "wheel" && (wpf || chromium && !Cdp.HasPort(window)))
        {
            EmergencyStop.ThrowIfStopped();
            // Potential input from this call on: a failure afterwards is an unknown outcome (never "nothing was sent"),
            // and the foreground watch under the token applies (Codex's review, 21/10). The COM process raises "not
            // applicable" only before the first step.
            started();
            return ComBridge.Call(new PointerActPhysicalPixelsJson(op: "scrollAt", windowId: (long)window, runtimeId: Array.Empty<int>(), x: x, y: y, deltaY: deltaY, deltaX: deltaX));
        }
        // Hosted CEF (Steam SDL): the same strict CDP proof as Chromium. Without an attributable port/PID/page/surface,
        // Cdp refuses BEFORE sending; never a posted wheel silently in its place. Click/hover keep their path.
        if (action == "wheel" && (chromium || ChromiumInput.IsCefHost(window))) return Cdp.Wheel(window, x, y, deltaY, deltaX, started);
        // Click and hover only: a wheel keeps the window's own scrolling route (its scroll bar read back, Tk's).
        var popup = action is "click" or "hover" ? OwnedPopupAt(window, x, y) : 0;
        if (popup != 0 && !Win32.IsWindowEnabled(popup)) throw new ActionRefusedException("The pop-up under the point is disabled");
        var target = DeepestChild(popup != 0 ? popup : window, x, y);
        if (action == "click" && popup == 0 && XamlSurface(ClassOf(target)) && IsPaint(window))
            throw new BackgroundNotApplicableException("This part of Paint ignores posted mouse input (measured): " +
                (button == "left" && count <= 1 ? "aim at the element itself (its number or name)" : "a right or double click there has no background technique"));
        // Tk: native bar attached to the widget first; without it, a FULLY covered window moved off screen for the time
        // of the wheel (TkWheel.cs, recipe of NexusWindows Claude 3.7.0 of 27/10).
        if (tk && action == "wheel")
            return TkInput.HasBar(target, deltaY != 0) ? TkInput.Scroll(target, deltaY, deltaX, started) : TkWheel.Wheel(window, x, y, deltaY, deltaX, DeepestChild, started);
        // Tk button (Button, Checkbutton, Radiobutton): a window of class BUTTON but driven by Tk's ButtonProc
        // (tkWinButton.c, DefWindowProc); the simulated mouse does not take there (real check of 27/10: a click at the OCR
        // point of "Valider" without effect) and a WM_COMMAND posted to the parent comes back to the button without
        // invoking it (tkWinX.c, unchanged reflection; Codex's review of 27/10). Tk invokes only on BN_CLICKED (= 0)
        // received BY the button with a non-zero parameter: that is its own invoke (command, the checkbox's variable),
        // posted, in the background.
        if (tk && action == "click" && button == "left" && count == 1 && Win32.BaseClass(target) == "button")
            return TkInput.Invoke(target, started);
        if (tk)
        {
            var at = new Win32.Point { X = x, Y = y };
            ScreenToClient(target, ref at);
            var ratio = Capture.Scale(target);
            if (ratio != 1.0) at = new Win32.Point { X = (int)Math.Round(at.X / ratio), Y = (int)Math.Round(at.Y / ratio) };
            return action == "hover" ? TkInput.Hover(target, Lparam(at.X, at.Y), started) : TkInput.Click(target, Lparam(at.X, at.Y), button, count, started);
        }
        // WinForms raises DoubleClick only if the window at the point (hit-test) is the control itself: a covered point,
        // a posted double click without effect (shared bench of 22/10, the three tools); nothing is sent, physical input
        // (a brief foreground) handles it if it is allowed.
        if (count >= 2 && action == "click" && ClassOf(target).StartsWith("WindowsForms10.", StringComparison.Ordinal) &&
            WindowFromPoint(new Win32.Point { X = x, Y = y }) != target)
            throw new BackgroundNotApplicableException("WinForms double click at a covered point has no effect by messages: nothing was sent");
        EmergencyStop.ThrowIfStopped();
        var sent = 0;
        void Post(uint msg, nint wparam, nint lparam)
        {
            if (sent == 0) started(); // past this, any error follows an input: unknown result, never replayed
            try { Win32.Post(target, msg, wparam, lparam); }
            catch (Exception error) when (sent > 0) { throw new InvalidOperationException($"Partial pointer input ({sent} messages posted); outcome unknown", error); }
            sent++;
        }
        if (action == "wheel")
        {
            // Position of the scroll bar the wheel moves, read before and after (#14: a ListBox scrolled by the wheel was
            // reported "sent" without proof, so the caller fell back to another gesture). One axis only; the same single
            // post either way, read back for 1 s at most: moved = "applied", unchanged or unreadable = "sent".
            var vertical = deltaY != 0;
            var scroller = (deltaY == 0) != (deltaX == 0) ? WheelScroller(target, window, vertical) : 0;
            var before = scroller != 0 ? ScrollPosition(scroller, vertical) : null;
            foreach (var part in ScrollPlan.Messages(deltaY)) Post(WM_MOUSEWHEEL, (nint)((part & 0xFFFF) << 16), Lparam(x, y));
            foreach (var part in ScrollPlan.Messages(deltaX)) Post(WM_MOUSEHWHEEL, (nint)((part & 0xFFFF) << 16), Lparam(x, y));
            var message = vertical ? "WM_MOUSEWHEEL" : "WM_MOUSEHWHEEL";
            if (before is not { } from) return new("background:messages", message + " (screen point)", "sent");
            var after = from;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 1000)
            {
                after = ScrollPosition(scroller, vertical) ?? from;
                if (after != from) break;
                Thread.Sleep(50);
            }
            return after != from
                ? new("background:messages", $"{message} (screen point), {WheelReadBack} {from} -> {after}", "applied")
                : new("background:messages", message + " (screen point)", "sent");
        }
        if (!Buttons.TryGetValue(button, out var b)) throw new InvalidOperationException("Invalid mouse button");
        var client = new Win32.Point { X = x, Y = y };
        var moveOnly = action == "hover";
        ScreenToClient(target, ref client);
        // Frame in which the target READS the message: logical pixels for a window that is not DPI aware (or system DPI);
        // the point is already converted: posting in the recipient's exact context avoids a second conversion on
        // receipt (OCR canvas proof: 544,200 became 435,160 at 125 %).
        var scale = Capture.Scale(target);
        if (scale != 1.0) client = new Win32.Point { X = (int)Math.Round(client.X / scale), Y = (int)Math.Round(client.Y / scale) };
        var lp = Lparam(client.X, client.Y);
        var hit = WindowFromPoint(new Win32.Point { X = x, Y = y });
        var thread = Win32.GetWindowThreadProcessId(target, out _);
        var posted = new List<string>();
        void Trace(string state) => LastTrace = new PointerActPhysicalPixelsJson2(
            target: (long)target, className: ClassOf(target), thread: thread, client: new[] { client.X, client.Y }, screen: new[] { x, y },
            posted: posted.ToArray(), state: state, hitWindow: (long)hit, hitClass: hit == 0 ? "" : ClassOf(hit), hitIsTarget: hit == target,
            threadAfter: ThreadState(thread)
        );
        try
        {
            var recipientContext = Win32.GetWindowDpiAwarenessContext(target);
            if (recipientContext == 0) throw new ActionRefusedException("Recipient DPI identity unavailable; no pointer message sent");
            InRecipientContext(() => Win32.SetThreadDpiAwarenessContext(recipientContext), () =>
            {
                Post(WM_MOUSEMOVE, 0, lp); posted.Add("WM_MOUSEMOVE");
                for (var i = 0; !moveOnly && i < Math.Clamp(count, 1, 2); i++)
                {
                    Post(i == 1 ? b.Dbl : b.Down, b.Mk, lp);
                    posted.Add($"0x{(i == 1 ? b.Dbl : b.Down):X4}");
                    Post(b.Up, 0, lp); posted.Add($"0x{b.Up:X4}");
                }
            }, previous =>
            {
                if (Win32.SetThreadDpiAwarenessContext(previous) == 0) throw new InvalidOperationException("Pointer DPI context could not be restored");
            });
        }
        catch { Trace("partial"); throw; }
        Trace("posted");
        var where = popup != 0 ? " to the owned pop-up under the point" : "";
        if (moveOnly) return new("background:messages", "posted WM_MOUSEMOVE (hover)" + where, "sent");
        return new("background:messages", (count == 2 ? "posted double click" : $"posted {button} click") + where, "sent");
    }

    // What works in the background where a drag cannot: said in the refusal, so that no yes is asked for a gesture that has
    // another way.
    internal const string DragFollowsMouse = "drag and drop follows the real mouse in this interface (Windows drag loop). Without the mouse: setValue on a slider, " +
        "cut or copy then paste for a file or a text, scroll for a scroll bar, the application's own menu or keyboard command to move or resize";
    internal const string PaintCanvasIgnoresMessages = "Paint's drawing canvas is not under both points, or this version of Paint draws only with the real mouse " +
        "(its canvas is a WinUI surface that ignores posted input). Without the mouse: draw the picture in a file and open it in Paint";

    static bool IsPaint(nint window) => ClassOf(window) == "MSPaintApp" && Program.ProcessName(Win32.ProcessOf(window)).Equals("mspaint", StringComparison.OrdinalIgnoreCase);
    // Paint's canvas up to its WinUI versions: an MFC window made at run time (« Afx:... ») in the « MSPaintView » frame. It
    // follows the points of the messages it receives, never the real pointer, and starts no Windows drag loop
    // (WindowsAgentArena's VM, Paint 11.2302, Notepad in front, 26/12/2026: brush, pencil, shapes, selection, eraser).
    internal static bool IsDrawingCanvas(string windowClass, string parentClass) =>
        windowClass.StartsWith("Afx:", StringComparison.Ordinal) && parentClass == "MSPaintView";

    // One stroke, shape or selection on Paint's canvas: button down, moves with the button held, button up, all posted to the
    // canvas at once. Windows hands a thread its posted messages before the mouse's own, so a move of the real pointer over the
    // canvas waits for the release. With 5 ms between the moves it came in between, and the line went to the real pointer and back
    // (Paint 11.2302, 27/12/2026, pointer moving over the canvas: 10 strokes in 10, none since).
    // Read back on its pixels: « applied » only when they changed all along the drag, and for a stroke nowhere else, or when
    // what left its place is found again at the drag's distance (a selection or a shape moved).
    static Outcome CanvasDrag(nint window, int x, int y, int toX, int toY, Action started)
    {
        if (OwnedPopupAt(window, x, y) != 0 || OwnedPopupAt(window, toX, toY) != 0)
            throw new ActionRefusedException("A menu or pop-up of the application covers the drag: close it first (Escape); nothing was sent");
        var canvas = DeepestChild(window, x, y);
        if (canvas != DeepestChild(window, toX, toY) || !IsDrawingCanvas(ClassOf(canvas), ClassOf(Win32.GetParent(canvas))))
            throw new BackgroundNotApplicableException(PaintCanvasIgnoresMessages);
        // Read before the gesture, for longer than a blink; then the window must still be where the points were taken.
        var area = Capture.Area(window);
        var still = ReadStill(window);
        if (Capture.Area(window) is not { } here || area is not { } there || here.Left != there.Left || here.Top != there.Top || here.Width != there.Width || here.Height != there.Height || DeepestChild(window, x, y) != canvas)
            throw new ActionRefusedException("Window moved or changed while its canvas was read: observe again; nothing was sent");
        // In front, the user's own moves over the canvas would mix with the stroke (same rule as the posted keys, Keys.cs).
        var front = Win32.GetForegroundWindow();
        if (front != 0 && Win32.ProcessOf(front) == Win32.ProcessOf(window) && !Keys.UserIdleFor(Keys.ForegroundKeyIdleMs))
            throw new BackgroundNotApplicableException("The application is in front and the user is active: posted drag refused");
        var scale = Capture.Scale(canvas);
        nint At(double px, double py)
        {
            var p = new Win32.Point { X = (int)Math.Round(px), Y = (int)Math.Round(py) };
            ScreenToClient(canvas, ref p);
            return scale == 1.0 ? Lparam(p.X, p.Y) : Lparam((int)Math.Round(p.X / scale), (int)Math.Round(p.Y / scale));
        }
        double length = Math.Max(Math.Abs(toX - x), Math.Abs(toY - y));
        var steps = (int)Math.Clamp(length / 8, 8, 80);
        // The points are converted before the recipient's DPI context is entered (see the click above).
        var path = Enumerable.Range(0, steps + 1).Select(i => At(x + (toX - x) * (double)i / steps, y + (toY - y) * (double)i / steps)).ToArray();
        var recipientContext = Win32.GetWindowDpiAwarenessContext(canvas);
        if (recipientContext == 0) throw new ActionRefusedException("Recipient DPI identity unavailable; no pointer message sent");
        EmergencyStop.ThrowIfStopped();
        InRecipientContext(() => Win32.SetThreadDpiAwarenessContext(recipientContext), () =>
        {
            started(); // past this, any error follows an input: unknown result, never replayed
            var (self, priority) = (Thread.CurrentThread, Thread.CurrentThread.Priority);
            self.Priority = ThreadPriority.Highest; // for these few posts: the canvas must not run out of them midway
            try
            {
                Win32.Post(canvas, WM_MOUSEMOVE, 0, path[0]);
                Win32.Post(canvas, 0x0201, 0x0001, path[0]);
                var last = path[0];
                try
                {
                    foreach (var point in path.Skip(1))
                    {
                        Win32.Post(canvas, WM_MOUSEMOVE, 0x0001, point);
                        last = point;
                    }
                }
                finally { Win32.Post(canvas, 0x0202, 0, last); } // the button is never left down
            }
            finally { self.Priority = priority; }
        }, previous =>
        {
            if (Win32.SetThreadDpiAwarenessContext(previous) == 0) throw new InvalidOperationException("Pointer DPI context could not be restored");
        });
        const string posted = "posted left button drag";
        if (still is not { } reference || !Win32.GetWindowRect(canvas, out var sheet)) return new("background:messages", posted + ", the canvas could not be read", "sent");
        var thread = Win32.GetWindowThreadProcessId(canvas, out _);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var (read, seen, along, strayed) = (false, false, false, false);
        while (true)
        {
            Thread.Sleep(80);
            (read, seen, along, strayed) = (false, false, false, false); // the latest reading alone answers
            // The canvas holds the mouse until it has handled the release: before that, the stroke may not be whole.
            if (!Holds(thread, canvas) && Capture.Pixels(window) is { } now && SameFrame(reference.Before, now))
            {
                read = true;
                // The tip of the brush, which Paint shows under the real pointer, is no effect of the drag.
                List<Win32.Point> pointers = [.. reference.Pointers, .. RealPointer()];
                var (any, _) = DrawnAlong(reference.Moving, reference.Before, now, x, y, toX, toY);
                if (any || Marked(reference.Moving, reference.Before, now, sheet, [])) // the pointer's mark too: a shape around it may have moved
                {
                    // A drawing stays: a window captured half repainted (background erased, an older stroke not drawn again yet)
                    // passed for one, a ✓ on a canvas that drew nothing (26/12/2026, 1 in 22 under load).
                    Thread.Sleep(80);
                    read = false;
                    if (Capture.Pixels(window) is { } again && SameFrame(reference.Before, again))
                    {
                        read = true;
                        pointers.AddRange(RealPointer());
                        var unsteady = Unsteady(reference.Moving, now, again);
                        var moved = Moved(unsteady, reference.Before, again, sheet, toX - x, toY - y);
                        var marked = Marked(unsteady, reference.Before, again, sheet, pointers);
                        // Something as small as a brush's tip and around the pointer: seen, but the tip itself may have followed the mouse.
                        if (moved && marked) return new("background:messages", $"{posted}, {DragMoved}", "applied");
                        (any, along) = DrawnAlong(unsteady, reference.Before, again, x, y, toX, toY);
                        strayed = along && Strayed(reference.Moving, reference.Before, again, sheet, x, y, toX, toY);
                        // A line astray stays too: seen once only, it may be a window half repainted, read again.
                        along &= !strayed || Strayed(reference.Moving, reference.Before, now, sheet, x, y, toX, toY);
                        seen = any || moved || marked;
                    }
                }
                if (along) break;
            }
            if (clock.ElapsedMilliseconds >= 1000) { along = false; break; }
        }
        if (strayed) return new("background:messages", $"{posted}, {DragStrayed}", "sent");
        if (along) return new("background:messages", $"{posted}, {DragReadBack}", "applied");
        if (!read) return new("background:messages", posted + ", the canvas could not be read", "sent");
        return seen ? new("background:messages", $"{posted}, {DragPartly}", "sent") : new("background:messages", $"{posted}, {DragUnchanged}", "none");
    }
    internal const string DragReadBack = "canvas read back changed along the drag";
    internal const string DragMoved = "canvas read back with what the drag held moved by it";
    internal const string DragStrayed = "canvas read back changed along the drag and away from it";
    internal const string DragPartly = "canvas read back changed, not all along the drag";
    internal const string DragUnchanged = "canvas read back unchanged";

    // A window moved or resized since the first reading cannot be compared with it: not read, rather than « unchanged ».
    static bool SameFrame((byte[] Pixels, Win32.Rect Area) one, (byte[] Pixels, Win32.Rect Area) other) =>
        one.Pixels.Length == other.Pixels.Length && one.Area.Left == other.Area.Left && one.Area.Top == other.Area.Top && one.Area.Width == other.Area.Width;
    static Win32.Point[] RealPointer() => Win32.GetCursorPos(out var at) ? [at] : [];

    static bool Holds(uint thread, nint window)
    {
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        return GetGUIThreadInfo(thread, ref info) && info.Capture == window;
    }

    // The window before the gesture, and its pixels that move by themselves (a blinking caret, the marching outline of a
    // selection), which prove nothing: read over more than half a blink, the time a caret stays shown or hidden (530 ms
    // unless the user changed it, 1200 at most). Two reads in a row missed it (26/12/2026: ✓ on a canvas that drew nothing).
    static ((byte[] Pixels, Win32.Rect Area) Before, bool[] Moving, Win32.Point[] Pointers)? ReadStill(nint window)
    {
        var pointer = RealPointer();
        if (Capture.Pixels(window) is not { } last) return null;
        var blink = GetCaretBlinkTime() is > 0 and <= 1200 and var half ? (int)half : 530;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var reading = new StillReading(last.Pixels, clock.ElapsedMilliseconds, blink / 2);
        // One reading more when the last one differed: alone, it does not say whether it is the window or a passing state.
        while (clock.ElapsedMilliseconds < Math.Max(700, blink + 200) || reading.Doubtful)
        {
            EmergencyStop.ThrowIfStopped();
            Thread.Sleep(60);
            if (Capture.Pixels(window) is not { } now || now.Pixels.Length != last.Pixels.Length) return null;
            reading.Add(now.Pixels, clock.ElapsedMilliseconds);
            last = now;
        }
        return ((reading.Last, last.Area), reading.Moving, [.. pointer, .. RealPointer()]);
    }

    // The readings of a window at rest, one after the other, and its pixels that move by themselves. A window captured half
    // repainted, once, then the same as before, moves nothing by itself: its whole shape was set aside for the drag, and a shape
    // moved as asked was said « not all along the drag » (28/12/2026, 1 in 372 under load). Passed over once only, and only when
    // shorter than any blink: what comes back is a caret or a selection's outline.
    internal sealed class StillReading(byte[] first, long at, int shortest)
    {
        byte[]? odd; // the last reading, when it differs from the one before it: judged by the next one
        long lastAt = at;
        bool passed;
        public byte[] Last { get; private set; } = first;
        public bool[] Moving { get; } = new bool[first.Length / 4];
        public bool Doubtful => odd is not null;

        public void Add(byte[] now, long at)
        {
            if (odd is null)
            {
                if (Same(Last, now)) (Last, lastAt) = (now, at);
                else odd = now;
                return;
            }
            if (!passed && at - lastAt <= shortest && Same(Last, now)) passed = true;
            else
            {
                MarkMoving(Moving, Last, odd);
                MarkMoving(Moving, odd, now);
            }
            (odd, Last, lastAt) = (null, now, at);
        }

        bool Same(byte[] one, byte[] other)
        {
            for (var pixel = 0; pixel < Moving.Length; pixel++) if (!Moving[pixel] && !SamePixel(one, other, pixel * 4)) return false;
            return true;
        }
    }
    [LibraryImport("user32.dll")] private static partial uint GetCaretBlinkTime();
    // Marks the pixels that differ between two reads.
    internal static void MarkMoving(bool[] moving, byte[] one, byte[] other)
    {
        for (var pixel = 0; pixel < moving.Length; pixel++) if (!SamePixel(one, other, pixel * 4)) moving[pixel] = true;
    }
    static bool SamePixel(byte[] one, byte[] other, int i) => one[i] == other[i] && one[i + 1] == other[i + 1] && one[i + 2] == other[i + 2];

    // The pixels that moved by themselves before the gesture, and those that differ between two reads made after it, one after
    // the other: for these two reads only, a stroke still being drawn is steady at the next ones.
    internal static bool[] Unsteady(bool[] moving, (byte[] Pixels, Win32.Rect Area) one, (byte[] Pixels, Win32.Rect Area) other)
    {
        var unsteady = (bool[])moving.Clone();
        MarkMoving(unsteady, one.Pixels, other.Pixels);
        return unsteady;
    }

    // The pixels of the canvas (sheet, on the screen) that changed, by their place in the window's image.
    static HashSet<int> ChangedPixels(bool[] moving, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, Win32.Rect zone)
    {
        var changed = new HashSet<int>();
        var frame = before.Area;
        if (moving.Length * 4 != before.Pixels.Length || !SameFrame(before, after)) return changed;
        for (var row = zone.Top - frame.Top; row < zone.Bottom - frame.Top; row++)
            for (var column = zone.Left - frame.Left; column < zone.Right - frame.Left; column++)
                if (row * frame.Width + column is var pixel && !moving[pixel] && !SamePixel(after.Pixels, before.Pixels, pixel * 4)) changed.Add(pixel);
        return changed;
    }

    // Takes one group of touching pixels out of a set, and says how far it reaches.
    static (int Left, int Top, int Right, int Bottom) TakeMark(HashSet<int> pixels, int first, int width)
    {
        pixels.Remove(first);
        var next = new Stack<int>([first]);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = 0, maxY = 0;
        while (next.TryPop(out var pixel))
        {
            var (row, column) = Math.DivRem(pixel, width);
            (minX, maxX, minY, maxY) = (Math.Min(minX, column), Math.Max(maxX, column), Math.Min(minY, row), Math.Max(maxY, row));
            for (var down = -1; down <= 1; down++)
                for (var across = -1; across <= 1; across++)
                    if (column + across >= 0 && column + across < width && pixels.Remove(pixel + down * width + across)) next.Push(pixel + down * width + across);
        }
        return (minX, minY, maxX, maxY);
    }

    // Whether anything changed on the canvas, wherever it is: a hollow shape moved a short way by its empty inside changes
    // nothing along the drag, and « the canvas did not change » was false (Paint 11.2302, 27/12/2026). Left out: a mark
    // around a place of the real pointer, the brush's tip that Paint shows there, no larger than a tip: a hollow shape moved
    // around the pointer passed for one (Paint 11.2302, 27/12/2026).
    const int LargestTip = 64;
    internal static bool Marked(bool[] moving, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, Win32.Rect sheet, IReadOnlyCollection<Win32.Point> pointers)
    {
        var changed = ChangedPixels(moving, before, after, sheet.Intersect(before.Area));
        while (changed.Count > 0)
        {
            var (left, top, right, bottom) = TakeMark(changed, changed.First(), before.Area.Width);
            double middleX = before.Area.Left + (left + right) / 2.0, middleY = before.Area.Top + (top + bottom) / 2.0;
            if (Math.Max(right - left, bottom - top) >= LargestTip || !pointers.Any(at => Math.Abs(at.X - middleX) <= 6 + (right - left) / 4.0 && Math.Abs(at.Y - middleY) <= 6 + (bottom - top) / 4.0)) return true;
        }
        return false;
    }

    // Whether the drag moved a selection, a shape or one of its edges (a handle pulled): at least half of what changed left a
    // place and is found again, the same, at the drag's distance (two pixels more or less, for a zoomed canvas). A stroke or an
    // eraser has nothing of the kind. Measured in Paint 11.2302 (27/12/2026): 4 % at most on 304 strokes, erasures and new
    // shapes, 61 % at least on 58 moves of a shape or a drawing, 28 to 100 % on 27 moves of an empty selection, whose dashes
    // stay in step with the screen instead of moving with it. A shape drawn from the corner of an equal one still selected
    // looks like a move of its frame (42 %), but the first one's drawing stays behind.
    internal static bool Moved(bool[] moving, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, Win32.Rect sheet, int byX, int byY)
    {
        var frame = before.Area;
        var zone = sheet.Intersect(frame);
        if (zone.Empty) return false;
        var changed = ChangedPixels(moving, before, after, zone);
        if (changed.Count < 20) return false;
        int Colour(byte[] pixels, int pixel) => pixels[pixel * 4] | pixels[pixel * 4 + 1] << 8 | pixels[pixel * 4 + 2] << 16;
        bool Inside(int column, int row) => column >= zone.Left - frame.Left && column < zone.Right - frame.Left && row >= zone.Top - frame.Top && row < zone.Bottom - frame.Top;
        var differs = new bool[moving.Length];
        foreach (var pixel in changed) differs[pixel] = true;
        foreach (var (offX, offY) in Enumerable.Range(0, 25).Select(i => (X: i % 5 - 2, Y: i / 5 - 2)).OrderBy(off => Math.Abs(off.X) + Math.Abs(off.Y)))
        {
            int stepX = byX + offX, stepY = byY + offY;
            if (stepX == 0 && stepY == 0) continue;
            var left = new List<int>();
            foreach (var pixel in changed)
            {
                var (row, column) = Math.DivRem(pixel, frame.Width);
                var there = (row + stepY) * frame.Width + column + stepX;
                if (!Inside(column + stepX, row + stepY) || !differs[there] || Colour(before.Pixels, pixel) != Colour(after.Pixels, there)) continue;
                left.Add(pixel);
            }
            if (2 * left.Count < 0.5 * changed.Count) continue;
            if (left.Concat(left.Select(pixel => pixel + stepY * frame.Width + stepX)).Distinct().Count() < 0.5 * changed.Count) continue;
            // What stayed behind in the place that was left, though nothing the same could have come there.
            var ground = left.CountBy(pixel => Colour(after.Pixels, pixel)).MaxBy(c => c.Value).Key;
            int minX = left.Min(p => p % frame.Width), maxX = left.Max(p => p % frame.Width), minY = left.Min(p => p / frame.Width), maxY = left.Max(p => p / frame.Width);
            var stayed = 0;
            for (var row = minY; row <= maxY; row++)
                for (var column = minX; column <= maxX; column++)
                {
                    var pixel = row * frame.Width + column;
                    if (moving[pixel] || differs[pixel] || Colour(before.Pixels, pixel) is var colour && colour == ground) continue;
                    if (!Inside(column - stepX, row - stepY) || Colour(before.Pixels, pixel - stepY * frame.Width - stepX) != colour) stayed++;
                }
            if (stayed <= 0.1 * left.Count) return true;
        }
        return false;
    }

    // Whether pixels that were still before the gesture changed in the drag's rectangle (a stroke's thickness around it), and
    // whether they reach over at least 80 % of its width and of its height: a mark under the first point is no drag.
    internal static (bool Any, bool Along) DrawnAlong(bool[] moving, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, int x, int y, int toX, int toY)
    {
        var frame = before.Area;
        if (moving.Length * 4 != before.Pixels.Length || !SameFrame(before, after)) return (false, false);
        const int around = 6;
        int left = Math.Max(0, Math.Min(x, toX) - around - frame.Left), right = Math.Min(frame.Width - 1, Math.Max(x, toX) + around - frame.Left);
        int top = Math.Max(0, Math.Min(y, toY) - around - frame.Top), bottom = Math.Min(frame.Height - 1, Math.Max(y, toY) + around - frame.Top);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        for (var row = top; row <= bottom; row++)
            for (var column = left; column <= right; column++)
            {
                var pixel = row * frame.Width + column;
                if (moving[pixel] || SamePixel(after.Pixels, before.Pixels, pixel * 4)) continue;
                minX = Math.Min(minX, column); maxX = Math.Max(maxX, column); minY = Math.Min(minY, row); maxY = Math.Max(maxY, row);
            }
        if (maxX < 0) return (false, false);
        return (true, maxX - minX + 1 >= 0.8 * Math.Abs(toX - x) && maxY - minY + 1 >= 0.8 * Math.Abs(toY - y));
    }

    // Whether a stroke left its path: the canvas (sheet, on the screen) changed all along the straight line asked, and farther
    // from it than the stroke is thick. Its thickness is the median, along the line, of how far the change reaches on each side,
    // so a thick brush, a filled shape or a filled area is wide and not astray. A shape's or a selection's outline does not
    // follow the line between its two corners: it is no stroke, and nothing is said of it. A right triangle's long side does,
    // so what lies on the edges of the drag's rectangle is never astray. Nor are small marks: the tip of the
    // brush or the eraser, which Paint shows on the canvas under the real pointer, no larger than the stroke is thick, and the
    // frame and handles around the shape drawn before, which leave with this drag even where they touch it: a point that takes
    // the colour of an unchanged one beside it is something gone, not ink. The airbrush shows no tip, and pulled away it leaves
    // a few specks and no line: for a stroke made of specks, any mark counts.
    internal static bool Strayed(bool[] moving, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, Win32.Rect sheet, int x, int y, int toX, int toY)
    {
        var frame = before.Area;
        if (moving.Length * 4 != before.Pixels.Length || after.Pixels.Length != before.Pixels.Length || after.Area.Width != frame.Width) return false;
        var zone = sheet.Intersect(frame);
        double length = Math.Sqrt(Math.Pow(toX - x, 2) + Math.Pow(toY - y, 2));
        if (zone.Empty || length < 1) return false;
        int Pixel(int column, int row) => (row - frame.Top) * frame.Width + column - frame.Left;
        bool Changed(int column, int row) => Pixel(column, row) is var pixel && !moving[pixel] && !SamePixel(after.Pixels, before.Pixels, pixel * 4);
        int Colour(int column, int row) => Pixel(column, row) * 4 is var i ? after.Pixels[i] | after.Pixels[i + 1] << 8 | after.Pixels[i + 2] << 16 : 0;
        bool Inside(int column, int row) => column >= zone.Left && column < zone.Right && row >= zone.Top && row < zone.Bottom;

        const int near = 8; // a dotted or a dry brush leaves holes
        double alongX = (toX - x) / length, alongY = (toY - y) / length;
        var reaches = new List<int>();
        var bare = new List<(double At, int Colour)>(); // the points of the line where nothing changed on either side, and their colour now
        var changed = new List<double>(); // the others
        var colours = new Dictionary<int, int>();
        for (var at = 0.0; at <= length; at += 2)
        {
            var reach = -1;
            foreach (var side in new[] { 1, -1 })
                for (int away = 0, last = 0; away - last <= near; away++)
                {
                    int column = (int)Math.Round(x + at * alongX - side * away * alongY), row = (int)Math.Round(y + at * alongY + side * away * alongX);
                    if (!Inside(column, row)) break;
                    if (!Changed(column, row)) continue;
                    (last, reach) = (away, Math.Max(reach, away));
                    if (away <= near) { var colour = Colour(column, row); colours[colour] = colours.GetValueOrDefault(colour) + 1; }
                }
            var (atX, atY) = ((int)Math.Round(x + at * alongX), (int)Math.Round(y + at * alongY));
            if (reach >= 0) { reaches.Add(reach); changed.Add(at); }
            else if (Inside(atX, atY)) bare.Add((at, Colour(atX, atY)));
        }
        if (reaches.Count == 0) return false;
        // Drawn over a line of its own colour, a stroke changes nothing there.
        var ink = colours.MaxBy(c => c.Value).Key;
        double points = reaches.Count + bare.Count, covered = reaches.Count + bare.Count(point => point.Colour == ink || changed.Exists(at => Math.Abs(at - point.At) <= near));
        if (covered < 0.9 * points || reaches.Count < 0.3 * points) return false;

        reaches.Sort();
        var reached = reaches[reaches.Count / 2];
        var thick = 2 * reached + 6;
        int left = Math.Min(x, toX), right = Math.Max(x, toX), top = Math.Min(y, toY), bottom = Math.Max(y, toY);
        bool Gone(int column, int row)
        {
            for (var down = -1; down <= 1; down++)
                for (var across = -1; across <= 1; across++)
                    if (Inside(column + across, row + down) && !Changed(column + across, row + down) && Colour(column + across, row + down) == Colour(column, row)) return true;
            return false;
        }
        var off = new HashSet<int>();
        var drawn = 0;
        for (var row = zone.Top; row < zone.Bottom; row++)
            for (var column = zone.Left; column < zone.Right; column++)
            {
                if (!Changed(column, row)) continue;
                var at = Math.Clamp((column - x) * alongX + (row - y) * alongY, 0, length);
                var away = Math.Pow(column - x - at * alongX, 2) + Math.Pow(row - y - at * alongY, 2);
                if (away <= reached * reached) drawn++;
                if (away <= thick * thick) continue;
                if (column >= left - thick && column <= right + thick && row >= top - thick && row <= bottom + thick &&
                    (Math.Abs(column - left) <= thick || Math.Abs(column - right) <= thick || Math.Abs(row - top) <= thick || Math.Abs(row - bottom) <= thick)) continue;
                if (!Gone(column, row)) off.Add(Pixel(column, row));
            }
        if (reaches.Count < 0.75 * points && drawn < 0.25 * length * (2 * reached + 1)) return off.Count > 3; // specks (a flat shape is hollow too, but whole)
        foreach (var first in off.ToArray())
        {
            if (!off.Contains(first)) continue; // part of a mark already seen
            var (minX, minY, maxX, maxY) = TakeMark(off, first, frame.Width);
            if (Math.Max(maxX - minX, maxY - minY) > thick) return true;
        }
        return false;
    }
}
