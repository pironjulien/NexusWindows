// Windows made by the test itself, never shown to the user: what the engine refuses, reads and reports about them.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ForegroundAndCaptureFixesTests
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WndClass
    {
        public uint Style; public nint WndProc; public int ClsExtra, WndExtra; public nint Instance, Icon, Cursor, Background;
        public string? MenuName; public string ClassName;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WndClass wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool UnregisterClassW(string cls, nint instance);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern nint GetModuleHandleW(string? name);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, BestFitMapping = false)] static extern nint GetProcAddress(nint module, [MarshalAs(UnmanagedType.LPStr)] string name);

    const uint WS_VISIBLE = 0x10000000, WS_MINIMIZE = 0x20000000, WS_OVERLAPPEDWINDOW = 0x00CF0000, WS_POPUP = 0x80000000;

    // Told it is active, a minimized Chromium window restores itself in front of the user (Antigravity, 26-27/12/2026).
    [Fact]
    public void No_simulated_activation_goes_to_a_minimized_chromium_window()
    {
        const string cls = "Chrome_WidgetWin_NexusMinimized";
        var instance = GetModuleHandleW(null);
        var wc = new WndClass { WndProc = GetProcAddress(GetModuleHandleW("user32.dll"), "DefWindowProcW"), Instance = instance, ClassName = cls };
        RegisterClassW(ref wc);
        var window = CreateWindowExW(0, cls, "NexusWindows hidden minimized test", WS_OVERLAPPEDWINDOW | WS_MINIMIZE, 0, 0, 300, 200, 0, 0, instance, 0);
        try
        {
            Assert.NotEqual(0, window);
            Assert.True(Win32.IsIconic(window));
            using var delegated = ForegroundToken.Delegate(); // the PC's shared token is not taken
            var field = new Node { Role = "edit", Name = "Message", AutomationId = "", Description = "", FrameworkId = "Chrome", RuntimeId = [42, 1], Ancestors = [], Bounds = [0, 0, 10, 10] };
            var started = false;
            void Started() => started = true;
            foreach (var act in new Action[]
            {
                () => ChromiumInput.Type(window, field, "Hello", null, Started), () => ChromiumInput.SendKeys(window, "ctrl+k", null, Started),
                () => ChromiumInput.Focus(window, field, null, Started), () => ChromiumInput.Select(window, field, "Blue", null, Started),
            })
            {
                // Exactly this refusal: a « not applicable » one would go on to the real keyboard, which restores the window.
                var refusal = Assert.Throws<ActionRefusedException>(act);
                Assert.Contains("minimized", refusal.Message);
                Assert.Contains("window(action=restore)", refusal.Message);
            }
            Assert.False(started);
            Assert.Equal("minimized", ChromiumInput.PrimeAgreed(window, null));
            Assert.False(ChromiumInput.CanTypeNow(window));
        }
        finally { DestroyWindow(window); UnregisterClassW(cls, instance); }
    }

    [Fact]
    public void A_gesture_that_fails_after_its_window_came_in_front_says_so()
    {
        try
        {
            ChromiumInput.LastTaken = false; ChromiumInput.LastGiveBack = null;
            Assert.False(McpServer.NoteForegroundOfFailure(McpServer.StepResult("unknown", "~", null, false, "stopped"))["foregroundTaken"].B());
            var result = McpServer.ExecuteKeySequence(["ctrl+k"], _ =>
            {
                ChromiumInput.LastTaken = true; ChromiumInput.LastGiveBack = "restored";
                throw new AfterInputException("The window came to the foreground", new InvalidOperationException());
            }, () => true, () => new JsonObject());
            Assert.Equal("unknown", result["status"].S());
            Assert.True(result["foregroundTaken"].B());
            Assert.Equal("restored", result["foregroundReturned"].S());
        }
        finally { ChromiumInput.LastTaken = false; ChromiumInput.LastGiveBack = null; }
    }

    const string ChildVariable = "NEXUS_FOREGROUND_CAPTURE_REPORT";

    // The windows of the next checks have to be shown: on a desktop of their own, never the user's.
    [Fact]
    public void Menu_reads_and_minimized_windows_on_another_desktop()
    {
        var report = OtherDesktop.Run(typeof(ForegroundAndCaptureFixesTests), nameof(Child_on_the_other_desktop), ChildVariable);
        // A menu read leaves no image of the document, and an unpainted menu is never read as the window read before it.
        Assert.True(report["documentRead"].B());
        Assert.False(report["unpaintedPrint"].B());
        Assert.False(report["unpaintedText"].B());
        Assert.False(report["unpaintedRow"].B());
        Assert.Equal(0, report["images"].I());
        // A password manager minimized to the taskbar has no pixel in a full-screen capture, and no longer refuses it.
        Assert.True(report["shown"].B());
        Assert.True(report["minimizedVisible"].B());
        Assert.False(report["minimized"].B());
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        var folder = Path.Combine(Path.GetTempPath(), "NexusWindows", "drawn-menu");
        int Images() => Directory.Exists(folder) ? Directory.GetFiles(folder).Length : 0;
        var before = Images();
        var document = CreateWindowExW(0, "BUTTON", "Private document text", WS_POPUP | WS_VISIBLE, 0, 0, 320, 120, 0, 0, 0, 0);
        var unpainted = CreateWindowExW(0, "STATIC", "", WS_POPUP | WS_VISIBLE, 0, 200, 320, 120, 0, 0, 0, 0);
        var minimized = CreateWindowExW(0, "STATIC", "minimized", WS_OVERLAPPEDWINDOW | WS_VISIBLE | WS_MINIMIZE, 0, 0, 100, 100, 0, 0, 0, 0);
        try
        {
            OtherDesktop.WriteReport(report, new JsonObject
            {
                ["documentRead"] = Capture.Fingerprint(document) != null, ["unpaintedPrint"] = Capture.Fingerprint(unpainted) != null,
                ["unpaintedText"] = Capture.ReadText(unpainted) != null, ["unpaintedRow"] = Capture.RowHighlighted(unpainted, 260), ["images"] = Images() - before,
                ["shown"] = Capture.MayShow(document), ["minimizedVisible"] = Win32.IsWindowVisible(minimized), ["minimized"] = Capture.MayShow(minimized),
            });
        }
        finally { DestroyWindow(document); DestroyWindow(unpainted); DestroyWindow(minimized); }
    }
}
