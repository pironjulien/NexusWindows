// File Explorer's Paste made by the shell, the launch's foreground watch, and keys posted to windows of the test itself,
// never shown.
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class PasteAndPostedKeyTests
{
    // The copy of a folder stops at its first locked file: the folder is there, not all of it.
    [Fact]
    public void A_folder_pasted_in_part_is_never_reported_as_done()
    {
        var root = Directory.CreateDirectory(Path.Combine(TestEnvironment.SharedHome, "paste-" + Guid.NewGuid().ToString("N"))).FullName;
        var source = Directory.CreateDirectory(Path.Combine(root, "source")).FullName;
        var into = Directory.CreateDirectory(Path.Combine(root, "into")).FullName;
        foreach (var name in new[] { "a.txt", "b.txt", "c.txt" }) File.WriteAllText(Path.Combine(source, name), name);
        var target = Path.Combine(into, "source");
        using (new FileStream(Path.Combine(source, "b.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var error = Assert.Throws<InvalidOperationException>(() => Explorer.ShellPaste([(source, target)], into, cut: false));
            Assert.True(Directory.Exists(target));
            Assert.Contains("may be partial", error.Message);
        }
        Directory.Delete(target, true);
        Assert.Equal("applied", Explorer.ShellPaste([(source, target)], into, cut: false).Effect);
        Assert.Equal(3, Directory.GetFiles(target).Length);
    }

    [Fact]
    public void A_launch_reports_its_last_take_of_the_foreground_and_says_each_result_once()
    {
        const nint launched = 0x7FFF0001; // no such window: only its number counts
        var watch = new LaunchForegroundWatch(0x7FFF0002, 0);
        string[] Events() => [.. watch.Report()["events"]!.AsArray().Select(e => e!["event"].S())];
        watch.Taken(launched); watch.GaveBack("restored");
        Assert.Equal("restored", watch.Returned);
        for (var look = 0; look < 80; look++) { watch.Taken(launched); watch.GaveBack("refused"); }
        Assert.Equal("refused", watch.Returned);
        Assert.Equal(["taken", "give back: restored", "taken", "give back: refused"], Events());
        // Taken again and given back again: both are said again.
        watch.GaveBack("restored"); watch.Taken(launched); watch.GaveBack("restored");
        Assert.Equal("restored", watch.Returned);
        Assert.Equal(["give back: restored", "taken", "give back: restored"], Events()[^3..]);
    }

    delegate nint WndProc(nint window, uint message, nint wParam, nint lParam);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WndClass
    {
        public uint Style; public nint WndProc; public int ClsExtra, WndExtra; public nint Instance, Icon, Cursor, Background;
        public string? MenuName; public string ClassName;
    }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public int X, Y; public uint Private; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WndClass wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool UnregisterClassW(string cls, nint instance);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);
    [DllImport("user32.dll")] static extern nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);
    [DllImport("user32.dll")] static extern bool PeekMessageW(out Msg message, nint window, uint min, uint max, uint remove);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern nint GetModuleHandleW(string? name);

    // A hidden window of that class, whose activation and focus messages are answered and go no further.
    static void WithWindow(string cls, Action<nint, Func<int>> test)
    {
        WndProc proc = (window, message, w, l) => message is 0x0006 or 0x0007 or 0x0008 or 0x0086 ? 1 : DefWindowProcW(window, message, w, l);
        var instance = GetModuleHandleW(null);
        var wc = new WndClass { WndProc = Marshal.GetFunctionPointerForDelegate(proc), Instance = instance, ClassName = cls };
        RegisterClassW(ref wc);
        var window = CreateWindowExW(0, cls, "NexusWindows hidden key test", 0, 0, 0, 300, 200, 0, 0, instance, 0);
        try
        {
            Assert.NotEqual(0, window);
            test(window, () => { var count = 0; while (PeekMessageW(out _, window, 0x0100, 0x0100 /* WM_KEYDOWN */, 1)) count++; return count; });
        }
        finally { DestroyWindow(window); UnregisterClassW(cls, instance); GC.KeepAlive(proc); }
    }

    // The agreement for a key is asked after the simulated activation, which had already counted as input: the answer said
    // the key may have been sent, and never that an agreement was enough.
    [Fact]
    public void An_agreement_asked_before_a_chromium_key_is_a_refusal_not_an_unknown_outcome() => WithWindow("Chrome_WidgetWin_NexusAgreement", (window, keys) =>
    {
        using var delegated = ForegroundToken.Delegate(); // the PC's shared token is not taken
        LaunchRight.StartedWithout((uint)Environment.ProcessId);
        var started = false;
        var result = McpServer.ExecuteKeySequence(["enter"], key =>
        {
            using var entry = new McpServer.NativeKeyEntryScope(() => throw new McpServer.NativeConfirmationException("Send: agreement required"));
            ChromiumInput.SendKeys(window, key, null, () => started = true);
            return new JsonObject();
        }, () => started, () => new JsonObject());
        Assert.True(started);
        Assert.Equal(0, keys());
        Assert.True(result["status"].S() == "confirmation-required" && result["authorizationRequired"].B(), result.ToJsonString());
    });

    // In front with nobody at the keyboard, a Tk window takes the posted key like any other; with the user there, none.
    [Theory]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 0)] // came in front, the user active, between the two checks
    public void A_key_goes_to_a_tk_window_in_front_only_when_nobody_is_at_the_keyboard(bool idle, bool late, int sent) => WithWindow("TkTopLevel", (window, keys) =>
    {
        var (front, user) = (Keys.InFront, Keys.UserIdleFor);
        try
        {
            var looks = 0;
            Keys.InFront = _ => !late || looks++ > 0;
            Keys.UserIdleFor = _ => idle;
            var error = Record.Exception(() => Keys.Send(window, "f5", () => { }));
            Assert.True(sent == 1 ? error is null : error is BackgroundNotApplicableException, error?.ToString());
            Assert.Equal(sent, keys());
        }
        finally { (Keys.InFront, Keys.UserIdleFor) = (front, user); }
    });
}
