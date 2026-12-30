using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Bench of 13/12/2026: every Win32 click and menu command, and every UI Automation menu command, was reported "~"
// (unconfirmed) although it had happened. A command's delivery is acknowledged by the application itself: its window
// returned from the WM_COMMAND (sent as a real button sends it), or the menu item raised Invoked. Since 16/12/2026 that
// acknowledgement stays « ~ » (the effect is not read back); only a read-back state or an expect makes ✓. Hidden windows only.
[Collection("Engine")]
public class CommandProofTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint message, nint wParam, nint lParam);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    static Outcome ButtonClick(nint button) =>
        (Outcome)typeof(Program).GetMethod("ButtonClick", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [button, null])!;

    [Fact]
    public void A_push_button_click_handled_by_its_window_is_proved()
    {
        var root = CreateWindowExW(0, "STATIC", "NexusWindows hidden command test", 0, 0, 0, 200, 100, 0, 0, 0, 0);
        Assert.NotEqual(0, root);
        try
        {
            var button = CreateWindowExW(0, "BUTTON", "Validate", 0x40000000u, 0, 0, 120, 30, root, 7, 0, 0);
            Assert.NotEqual(0, button);
            var result = ButtonClick(button);
            Assert.Equal(Program.CommandHandled, result.Mechanism);
            Assert.Equal("applied", result.Effect);
        }
        finally { DestroyWindow(root); }
    }

    [Fact]
    public void A_click_whose_window_does_not_answer_in_time_stays_unproved()
    {
        // The parent lives on a thread that stops pumping (a handler busy or a modal loop elsewhere): never "applied".
        nint root = 0, button = 0;
        uint thread = 0;
        using var created = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var owner = new Thread(() =>
        {
            thread = GetCurrentThreadId();
            root = CreateWindowExW(0, "STATIC", "NexusWindows busy parent test", 0, 0, 0, 200, 100, 0, 0, 0, 0);
            button = CreateWindowExW(0, "BUTTON", "Validate", 0x40000000u, 0, 0, 120, 30, root, 7, 0, 0);
            created.Set();
            release.Wait(); // no message pumped meanwhile
            DestroyWindow(root);
        });
        owner.Start();
        created.Wait(TestContext.Current.CancellationToken);
        try
        {
            Assert.NotEqual(0, button);
            var result = ButtonClick(button);
            Assert.Equal("BN_CLICKED", result.Mechanism);
            Assert.Equal("sent", result.Effect);
        }
        finally
        {
            release.Set();
            owner.Join();
            _ = PostThreadMessageW(thread, 0x0012, 0, 0);
        }
    }

    [Theory]
    [InlineData(0, 1, 3, "applied", ComWorker.OpensPopup)]
    [InlineData(0, 2, 3, "applied", ComWorker.OpensPopup)]
    [InlineData(0, 0, 3, "sent", ComWorker.OpensPopup)]
    [InlineData(1, 0, 4, "applied", ComWorker.ClosesPopup)]
    [InlineData(1, 1, 4, "sent", ComWorker.ClosesPopup)]
    public void A_button_with_a_popup_is_clicked_once_to_its_other_state(int before, int after, int slot, string effect, string kind)
    {
        var calls = new List<int>(); var reads = 0;
        // The new state shows on the third read after the call only.
        var outcome = ComWorker.ClickExpandable(() => calls.Count > 0 && ++reads >= 3 ? after : before, calls.Add);
        Assert.Equal([slot], calls);
        Assert.Equal(effect, outcome.Effect);
        Assert.EndsWith(kind, outcome.Mechanism);
    }

    // 16/12/2026 (WindowsAgentArena rehearsals): an Invoked event or a handled command says the control received the click,
    // not what the click did (Clock's search suggestion: ✓ « Invoked », no city added). They are « ~ » with their own
    // message; only a state read back (Toggle, SelectionItem) proves a click without expect.
    [Theory]
    [InlineData("menu", Program.CommandHandled, false, true)]
    [InlineData("menu", ComWorker.InvokedMechanism, false, true)]
    [InlineData("menu", "WM_COMMAND", false, false)]
    [InlineData("menu", "Invoke (menu path)", false, false)]
    [InlineData("menu", "Toggle", false, false)]
    [InlineData("click", Program.CommandHandled, false, true)]
    [InlineData("click", ComWorker.InvokedMechanism, false, true)]
    [InlineData("click", "BN_CLICKED", false, false)]
    [InlineData("click", "Toggle", true, false)]
    [InlineData("click", "SelectionItem.Select", true, false)]
    public void Only_a_state_read_back_proves_a_click(string kind, string mechanism, bool proved, bool acknowledged)
    {
        var step = new JsonObject { ["kind"] = kind };
        var outcome = new JsonObject { ["effect"] = "applied", ["mechanism"] = mechanism };
        Assert.Equal(proved, McpServer.SelfProvedClick(step, outcome));
        Assert.Equal(acknowledged, McpServer.AcknowledgedOnly(step, outcome));
        Assert.False(McpServer.SelfProvedClick(step, new JsonObject { ["effect"] = "sent", ["mechanism"] = mechanism }));
        // Proved and acknowledged clicks are both read once after the gesture (a closed dialog proves them); only the
        // proved one is then ✓.
        var unread = McpServer.NativeResultWithoutProofRead(step, outcome, null);
        if (proved || acknowledged) Assert.Null(unread);
        else Assert.Equal("~", unread!["mark"]!.GetValue<string>());
        var after = McpServer.AcknowledgedResult(step, outcome);
        if (!acknowledged) Assert.Null(after);
        else
        {
            Assert.Equal("~", after!["mark"]!.GetValue<string>());
            Assert.Equal("sent-unconfirmed", after["status"]!.GetValue<string>());
            Assert.Contains("its effect was not read back", after["message"]!.GetValue<string>());
        }
    }
}
