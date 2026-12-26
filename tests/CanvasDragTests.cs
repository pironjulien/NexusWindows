// A drag in the background on Paint's drawing canvas (WindowsAgentArena's VM, Paint 11.2302, 26/12/2026: refused until then
// although the canvas follows posted moves), and what else kept a Paint task from ending: a split button published as a
// radio button, lit but not chosen; the keypad's keys; a slider that no step could set. The drag and the slider run on real
// windows of this test host, started under Paint's name on a desktop of its own: nothing shows on the user's.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

public unsafe partial class CanvasDragTests
{
    const string ChildVariable = "NEXUS_TEST_CANVAS_DRAG";

    [Fact]
    public void A_drag_draws_on_paints_canvas_and_a_classic_slider_tells_its_parent()
    {
        var answer = OtherDesktop.Run(typeof(CanvasDragTests), nameof(Child_on_the_other_desktop), ChildVariable, processName: "mspaint");
        var log = answer.ToJsonString();
        var drawn = answer["drag"]!;
        Assert.True((string?)drawn["effect"] == "applied", log);
        Assert.EndsWith(Pointer.DragReadBack, (string)drawn["mechanism"]!);
        Assert.Equal(1, (int)drawn["downs"]!);
        Assert.Equal(1, (int)drawn["ups"]!);
        Assert.True((int)drawn["heldMoves"]! >= 8, log);
        Assert.Equal("none", (string?)answer["deaf"]!["effect"]); // a canvas that draws nothing is never announced as drawn
        Assert.Equal(1, (int)answer["deaf"]!["ups"]!); // the button is released all the same
        // What blinks by itself, a caret or a selection's outline, is no drawing; a stroke among it still is.
        foreach (var blinking in answer["blinking"]!.AsArray()) Assert.True((string?)blinking!["effect"] == "none", log);
        Assert.True((string?)answer["drawnWhileBlinking"]!["effect"] == "applied", log);
        Assert.Contains("Paint's drawing canvas is not under both points", (string)answer["outside"]!["error"]!);
        Assert.Equal(0, (int)answer["outside"]!["downs"]!);
        Assert.Equal("applied", (string?)answer["slider"]!["effect"]);
        Assert.Equal(37, (int)answer["slider"]!["position"]!);
        Assert.Equal([4, 8], answer["slider"]!["told"]!.AsArray().Select(n => (int)n!)); // TB_THUMBPOSITION, TB_ENDTRACK
        Assert.Contains("from 10 to 60", (string)answer["sliderOutside"]!["error"]!);
        Assert.Equal(37, (int)answer["sliderOutside"]!["position"]!);
        // Paint's ribbon: refused before anything is sent, with the advice that fits the click.
        Assert.Contains("aim at the element itself", (string)answer["ribbon"]!["error"]!);
        Assert.Contains("right or double click", (string)answer["ribbonRight"]!["error"]!);
        Assert.Contains("right or double click", (string)answer["ribbonDouble"]!["error"]!);
        foreach (var click in new[] { "ribbon", "ribbonRight", "ribbonDouble" }) Assert.Equal(0, (int)answer[click]!["downs"]!);
        // The same surface in another application was not measured: posted, as before.
        Assert.Equal("sent", (string?)answer["elsewhere"]!["effect"]);
        Assert.Equal(1, (int)answer["elsewhere"]!["downs"]!);
    }

    [Theory]
    [InlineData("Afx:00007FF63FA30000:8", "MSPaintView", true)]
    [InlineData("Afx:00007FF63FA30000:8", "MSPaintApp", false)]
    [InlineData("Microsoft.UI.Content.DesktopChildSiteBridge", "MSPaintApp", false)] // Paint 11.2609: ignores posted input
    [InlineData("Windows.UI.Composition.DesktopWindowContentBridge", "MSPaintApp", false)] // the ribbon
    public void Only_paints_own_canvas_takes_a_posted_drag(string window, string parent, bool canvas) => Assert.Equal(canvas, Pointer.IsDrawingCanvas(window, parent));

    [Theory]
    [InlineData("Windows.UI.Composition.DesktopWindowContentBridge", true)]
    [InlineData("Microsoft.UI.Content.DesktopChildSiteBridge", true)]
    [InlineData("Afx:00007FF63FA30000:8", false)]
    [InlineData("Chrome_RenderWidgetHostHWND", false)]
    [InlineData("DirectUIHWND", false)]
    public void A_xaml_surface_in_a_classic_window_ignores_posted_clicks(string window, bool ignored) => Assert.Equal(ignored, Pointer.XamlSurface(window));

    // Changed pixels prove a drag only when they reach over it, and only where nothing moved by itself before it.
    [Fact]
    public void The_canvas_proves_a_drag_only_where_it_changed_along_it()
    {
        const int width = 100, height = 80;
        (byte[] Pixels, Win32.Rect Area) Picture(params (int X, int Y)[] marks)
        {
            var pixels = new byte[width * height * 4];
            foreach (var (x, y) in marks) pixels[(y * width + x) * 4] = 255;
            return (pixels, new Win32.Rect { Left = 500, Top = 300, Right = 500 + width, Bottom = 300 + height });
        }
        var blank = Picture();
        (bool, bool) Along((byte[] Pixels, Win32.Rect Area) still, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, int x, int y, int toX, int toY)
        {
            var moving = new bool[width * height];
            Pointer.MarkMoving(moving, still.Pixels, before.Pixels);
            return Pointer.DrawnAlong(moving, before, after, x, y, toX, toY);
        }
        var line = Picture([.. Enumerable.Range(0, 41).Select(i => (10 + i, 10 + i))]);
        Assert.Equal((true, true), Along(blank, blank, line, 510, 310, 550, 350));
        Assert.Equal((true, true), Along(blank, blank, line, 550, 350, 510, 310)); // the other way
        Assert.Equal((false, false), Along(blank, blank, blank, 510, 310, 550, 350));
        Assert.Equal((true, false), Along(blank, blank, Picture((10, 10), (11, 11)), 510, 310, 550, 350)); // a dot
        Assert.Equal((false, false), Along(blank, blank, Picture((90, 70)), 510, 310, 550, 350)); // elsewhere
        Assert.Equal((false, false), Along(line, blank, line, 510, 310, 550, 350)); // blinking before the drag
        // A window read half repainted, back as it was at the next read, is no drawing; one that stays is.
        Assert.Equal((false, false), Pointer.Stays(new bool[width * height], blank, line, blank, 510, 310, 550, 350));
        Assert.Equal((true, true), Pointer.Stays(new bool[width * height], blank, line, line, 510, 310, 550, 350));
        var moved = blank; moved.Area.Left++;
        Assert.Equal((false, false), Along(blank, blank, moved, 510, 310, 550, 350));
    }

    [Fact]
    public void A_drag_read_back_is_verified_and_an_unchanged_canvas_says_so()
    {
        var step = new JsonObject { ["kind"] = "drag" };
        JsonObject Judged(string mechanism, string effect) => McpServer.NativeResultWithoutProofRead(step, new JsonObject { ["mechanism"] = mechanism, ["effect"] = effect }, null)!;
        Assert.Equal("verified", (string?)Judged("posted left button drag, " + Pointer.DragReadBack, "applied")["status"]);
        var unchanged = Judged("posted left button drag, " + Pointer.DragUnchanged, "none");
        Assert.Equal("sent-unconfirmed", (string?)unchanged["status"]);
        Assert.Contains("did not change", (string)unchanged["message"]!);
        Assert.Equal("sent-unconfirmed", (string?)Judged("posted left button drag, part of the canvas changed", "sent")["status"]);
        // A postcondition given by the caller is always read.
        Assert.Null(McpServer.NativeResultWithoutProofRead(new JsonObject { ["kind"] = "drag", ["expect"] = new JsonObject() },
            new JsonObject { ["mechanism"] = Pointer.DragReadBack, ["effect"] = "applied" }, null));
    }

    // Paint's Brushes and Select: ✓ « checked » while Eraser stayed the tool, and every stroke after it drew nothing.
    [Theory]
    [InlineData("radio", "XAML", true, true, true)]
    [InlineData("radio", "XAML", true, false, false)] // a plain radio button is chosen
    [InlineData("radio", "XAML", false, true, false)]
    [InlineData("listitem", "XAML", true, true, false)]
    [InlineData("radio", "Win32", true, true, false)]
    [InlineData("radio", "Chrome", true, true, false)]
    public void A_split_button_published_as_a_radio_button_is_invoked(string role, string framework, bool invoke, bool expandable, bool split) =>
        Assert.Equal(split, Program.SplitRadio(new Node
        {
            Role = role, Name = "Brushes", AutomationId = "", Description = "", RuntimeId = [1], Ancestors = [], Bounds = [0, 0, 10, 10],
            FrameworkId = framework, HasInvoke = invoke, Expanded = expandable ? false : null,
        }));

    [Theory]
    [InlineData("ctrl+add", "ctrl+add", 0x6B)]
    [InlineData("ctrl+numpadadd", "ctrl+add", 0x6B)]
    [InlineData("ctrl+numpad_plus", "ctrl+add", 0x6B)]
    [InlineData("KP_Subtract", "subtract", 0x6D)]
    [InlineData("numpad5", "numpad5", 0x65)]
    [InlineData("num0", "numpad0", 0x60)]
    [InlineData("divide", "divide", 0x6F)]
    [InlineData("ctrl+plus", "ctrl+plus", 0xBB)] // the main keyboard's, unchanged
    [InlineData("numlock", "numlock", 0x90)]
    public void The_keypads_keys_have_their_usual_names(string spec, string canonical, int key)
    {
        Assert.Equal(canonical, McpServer.NormalizeKeyChord(spec));
        Assert.Equal(key, Keys.ParseCore(spec, false, _ => -1).Vk);
        Assert.Equal(key, Cdp.ParseDomKey(canonical).Vk);
    }

    // The keypad's Enter is judged like Enter: it submits.
    [Theory]
    [InlineData("numpadenter")]
    [InlineData("kp_enter")]
    public void The_keypads_enter_stays_guarded(string spec)
    {
        Assert.Equal("enter", McpServer.NormalizeKeyChord(spec));
        Assert.Equal(["submit"], GardeFous.KeyKinds(McpServer.NormalizeKeyChord(spec)));
    }

    // Does nothing in a normal run: only the first test starts it, under Paint's name and on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        nint root = 0, canvas = 0, slider = 0, other = 0;
        uint thread = 0;
        using var ready = new ManualResetEventSlim();
        var owner = new Thread(() =>
        {
            thread = GetCurrentThreadId();
            InitCommonControls();
            foreach (var name in new[] { "MSPaintApp", "MSPaintView", "Afx:Nexus:8", "NexusOtherApp", "Microsoft.UI.Content.DesktopChildSiteBridge" })
                fixed (char* text = name)
                {
                    var cls = new WindowClass { Procedure = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint>)&Procedure, Instance = GetModuleHandleW(0), Name = (nint)text, Background = 6 };
                    _ = RegisterClassW(&cls);
                }
            var instance = GetModuleHandleW(0);
            root = CreateWindowExW(0, "MSPaintApp", "Untitled - Paint", 0x00CF0000u, 100, 100, 500, 400, 0, 0, instance, 0);
            var view = CreateWindowExW(0, "MSPaintView", "", 0x50000000u, 0, 60, 480, 300, root, 1, instance, 0);
            canvas = CreateWindowExW(0, "Afx:Nexus:8", "", 0x50000000u, 0, 0, 480, 300, view, 2, instance, 0);
            slider = CreateWindowExW(0, "msctls_trackbar32", "", 0x50000000u, 0, 0, 200, 40, root, 3, instance, 0);
            _ = SendMessageW(slider, 0x0406 /* TBM_SETRANGE */, 1, 60 << 16 | 10);
            _ = CreateWindowExW(0, "Microsoft.UI.Content.DesktopChildSiteBridge", "", 0x50000000u, 240, 0, 240, 50, root, 4, instance, 0);
            other = CreateWindowExW(0, "NexusOtherApp", "Other", 0x00CF0000u, 700, 100, 500, 400, 0, 0, instance, 0);
            _ = CreateWindowExW(0, "Microsoft.UI.Content.DesktopChildSiteBridge", "", 0x50000000u, 0, 0, 480, 360, other, 1, instance, 0);
            _ = SetTimer(canvas, 1, 500, 0);
            _ = ShowWindow(root, 4 /* SW_SHOWNOACTIVATE */);
            _ = ShowWindow(other, 4);
            ready.Set();
            while (GetMessageW(out var message, 0, 0, 0) > 0) _ = DispatchMessageW(ref message);
            _ = DestroyWindow(root);
            _ = DestroyWindow(other);
        });
        owner.Start();
        ready.Wait(TestContext.Current.CancellationToken);
        Thread.Sleep(300);
        JsonObject Attempt(Func<Outcome> act)
        {
            downs = ups = heldMoves = 0;
            var result = new JsonObject();
            try { var outcome = act(); result["effect"] = outcome.Effect; result["mechanism"] = outcome.Mechanism; }
            catch (Exception error) { result["error"] = error.Message; }
            Thread.Sleep(100);
            result["downs"] = downs; result["ups"] = ups; result["heldMoves"] = heldMoves;
            return result;
        }
        var frame = Capture.Area(root)!.Value;
        int[] bounds = [frame.Left, frame.Top, frame.Width, frame.Height];
        // Fractions of the window, whatever the screen's scale.
        int X(double part) => frame.Left + (int)(frame.Width * part);
        int Y(double part) => frame.Top + (int)(frame.Height * part);
        JsonObject Drag(double x, double y, double toX, double toY) =>
            Attempt(() => Pointer.Act(root, "drag", X(x), Y(y), bounds, "left", 1, 0, 0, () => { }, X(toX), Y(toY)));
        var answer = new JsonObject { ["drag"] = Drag(0.2, 0.45, 0.6, 0.75) };
        deaf = true;
        answer["deaf"] = Drag(0.6, 0.45, 0.8, 0.6);
        blinks = true;
        answer["blinking"] = new JsonArray([.. Enumerable.Range(0, 3).Select(_ => (JsonNode)Drag(0.2, 0.45, 0.6, 0.75))]);
        deaf = false;
        answer["drawnWhileBlinking"] = Drag(0.6, 0.45, 0.2, 0.75);
        blinks = false;
        JsonObject Click(nint window, double x, double y, string button, int count)
        {
            var area = Capture.Area(window)!.Value;
            return Attempt(() => Pointer.Act(window, "click", area.Left + (int)(area.Width * x), area.Top + (int)(area.Height * y), [area.Left, area.Top, area.Width, area.Height], button, count, 0, 0, () => { }));
        }
        answer["ribbon"] = Click(root, 0.7, 0.13, "left", 1);
        answer["ribbonRight"] = Click(root, 0.7, 0.13, "right", 1);
        answer["ribbonDouble"] = Click(root, 0.7, 0.13, "left", 2);
        answer["elsewhere"] = Click(other, 0.5, 0.5, "left", 1);
        answer["outside"] = Drag(0.6, 0.2, 0.8, 0.6); // starts above the canvas
        JsonObject Slide(string value)
        {
            told.Clear();
            var result = Attempt(() => Program.TrackbarSet(slider, value));
            result["position"] = Program.TrackbarPosition(slider);
            result["told"] = new JsonArray([.. told.Select(code => (JsonNode)code)]);
            return result;
        }
        answer["slider"] = Slide("37");
        answer["sliderOutside"] = Slide("99");
        _ = PostThreadMessageW(thread, 0x0012 /* WM_QUIT */, 0, 0);
        owner.Join();
        OtherDesktop.WriteReport(report, answer);
    }

    // The canvas of the child process: draws the line of its held moves, kept and painted again like a real one.
    static volatile bool deaf, blinks, lit;
    static volatile int downs, ups, heldMoves;
    static readonly List<(int X, int Y)> Stroke = [];
    static readonly List<int> told = [];

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    static nint Procedure(nint window, uint message, nint wParam, nint lParam)
    {
        var (x, y) = ((int)(short)(lParam & 0xFFFF), (int)(short)(lParam >> 16 & 0xFFFF));
        switch (message)
        {
            case 0x0201: downs++; if (!deaf) { Stroke.Clear(); Stroke.Add((x, y)); } return 0;
            case 0x0200 when wParam == 1: heldMoves++; if (!deaf) { Stroke.Add((x, y)); _ = InvalidateRect(window, 0, false); } return 0;
            case 0x0202: ups++; return 0;
            case 0x0114: told.Add((int)(wParam & 0xFFFF)); return 0;
            case 0x0113 when blinks || lit: lit = blinks && !lit; _ = InvalidateRect(window, 0, true); return 0;
            case 0x000F when Stroke.Count > 1 || lit:
                Paint paint;
                var dc = BeginPaint(window, &paint);
                for (var column = 0; lit && column < 1000; column += 10) { _ = MoveToEx(dc, column, 0, 0); _ = LineTo(dc, column, 1000); }
                if (Stroke.Count > 0) _ = MoveToEx(dc, Stroke[0].X, Stroke[0].Y, 0);
                foreach (var (toX, toY) in Stroke) _ = LineTo(dc, toX, toY);
                _ = EndPaint(window, &paint);
                return 0;
        }
        return DefWindowProcW(window, message, wParam, lParam);
    }

    [StructLayout(LayoutKind.Sequential)] struct WindowClass { public uint Style; public nint Procedure; public int ClassExtra, WindowExtra; public nint Instance, Icon, Cursor, Background, Menu, Name; }
    [StructLayout(LayoutKind.Sequential)] struct Paint { public nint Dc; public int Erase, Left, Top, Right, Bottom, Restore, Update; public fixed byte Reserved[32]; }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public int X, Y; }
    [LibraryImport("comctl32.dll")] private static partial void InitCommonControls();
    [LibraryImport("kernel32.dll")] private static partial nint GetModuleHandleW(nint name);
    [LibraryImport("kernel32.dll")] private static partial uint GetCurrentThreadId();
    [LibraryImport("user32.dll")] private static partial ushort RegisterClassW(WindowClass* cls);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32.dll")] private static partial int DestroyWindow(nint window);
    [LibraryImport("user32.dll")] private static partial int ShowWindow(nint window, int command);
    [LibraryImport("user32.dll")] private static partial nint SendMessageW(nint window, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] private static partial nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] private static partial int GetMessageW(out Msg message, nint window, uint min, uint max);
    [LibraryImport("user32.dll")] private static partial nint DispatchMessageW(ref Msg message);
    [LibraryImport("user32.dll")] private static partial int PostThreadMessageW(uint thread, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] private static partial int InvalidateRect(nint window, nint rect, [MarshalAs(UnmanagedType.Bool)] bool erase);
    [LibraryImport("user32.dll")] private static partial nint SetTimer(nint window, nint id, uint milliseconds, nint procedure);
    [LibraryImport("user32.dll")] private static partial nint BeginPaint(nint window, Paint* paint);
    [LibraryImport("user32.dll")] private static partial int EndPaint(nint window, Paint* paint);
    [LibraryImport("gdi32.dll")] private static partial int MoveToEx(nint dc, int x, int y, nint previous);
    [LibraryImport("gdi32.dll")] private static partial int LineTo(nint dc, int x, int y);
}
