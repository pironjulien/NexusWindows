using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Bench of 13/12/2026: every Win32 click and menu command, and every UI Automation menu command, was reported "~"
// (unconfirmed) although it had happened. A command is now proved only by the application itself: its window returned
// from the WM_COMMAND (sent as a real button sends it), or the menu item raised Invoked. Hidden windows only.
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
        (Outcome)typeof(Program).GetMethod("ButtonClick", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [button])!;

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
    [InlineData("menu", Program.CommandHandled, true)]
    [InlineData("menu", ComWorker.InvokedMechanism, true)]
    [InlineData("menu", "WM_COMMAND", false)]
    [InlineData("menu", "Invoke (menu path)", false)]
    [InlineData("menu", "Toggle", false)]
    [InlineData("click", Program.CommandHandled, true)]
    [InlineData("click", "BN_CLICKED", false)]
    [InlineData("click", "Toggle", true)]
    public void Only_the_applications_own_answer_proves_a_command(string kind, string mechanism, bool proved)
    {
        var step = new JsonObject { ["kind"] = kind };
        Assert.Equal(proved, McpServer.SelfProvedClick(step, new JsonObject { ["effect"] = "applied", ["mechanism"] = mechanism }));
        Assert.False(McpServer.SelfProvedClick(step, new JsonObject { ["effect"] = "sent", ["mechanism"] = mechanism }));
    }
}
