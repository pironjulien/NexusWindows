using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Fixes of 3.20.20, from the audit of 18/12/2026, both reproduced first in the WindowsAgentArena lab VM (lab.ps1).
[Collection("Engine")]
public class WaaAuditFixesTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);
    [DllImport("user32.dll")] static extern int GetMessageW(out Msg msg, nint hwnd, uint min, uint max);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref Msg msg);
    [DllImport("user32.dll")] static extern nint DispatchMessageW(ref Msg msg);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint msg, nint w, nint l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint W, L; public uint Time; public int X, Y; }

    // VLC (Qt), lab of 18/12/2026: a type that adds to a field clicks its middle first, and the text went where the click
    // put the caret: « ...\monday » + « \clip.mp4 » gave « ...\mond\clip.mp4ay ». End now goes first, sent and handled
    // before any character is posted; a set (clearCount) and a type without that click are unchanged.
    [Fact]
    public void Only_a_type_after_the_focus_click_of_a_field_goes_to_its_end_first()
    {
        var point = new JsonObject { ["x"] = 300, ["y"] = 260 };
        Assert.True(McpServer.AppendsAfterFocusClick(new JsonObject { ["kind"] = "typeText", ["focusPoint"] = point.DeepClone() }));
        Assert.True(McpServer.AppendsAfterFocusClick(new JsonObject { ["kind"] = "typeText", ["focusPoint"] = point.DeepClone(), ["clearCount"] = 0 }));
        Assert.False(McpServer.AppendsAfterFocusClick(new JsonObject { ["kind"] = "typeText", ["focusPoint"] = point.DeepClone(), ["clearCount"] = 7 }));
        Assert.False(McpServer.AppendsAfterFocusClick(new JsonObject { ["kind"] = "typeText", ["text"] = "x" }));
    }

    // A real hidden edit control on its own thread with its own message loop, as a field of another application: caret
    // at the start, End placed, then the characters posted as FocusedText posts them. Without the End (no focus click)
    // the same characters land at the caret.
    [Theory]
    [InlineData(true, @"C:\Videos\monday\clip.mp4")]
    [InlineData(false, @"\clip.mp4C:\Videos\monday")]
    public void Posted_text_lands_at_the_end_once_end_is_placed(bool focusClick, string expected)
    {
        nint edit = 0; uint thread = 0;
        using var ready = new ManualResetEventSlim();
        var loop = new Thread(() =>
        {
            var root = CreateWindowExW(0, "STATIC", "NexusWindows hidden edit test", 0, 0, 0, 300, 200, 0, 0, 0, 0);
            edit = CreateWindowExW(0, "EDIT", "", 0x40000000u | 0x80u /* WS_CHILD | ES_AUTOHSCROLL */, 0, 0, 280, 30, root, 0, 0, 0);
            thread = GetCurrentThreadId();
            ready.Set();
            while (GetMessageW(out var m, 0, 0, 0) > 0) { TranslateMessage(ref m); DispatchMessageW(ref m); }
            DestroyWindow(root);
        }) { IsBackground = true };
        loop.Start();
        Assert.True(ready.Wait(5000, TestContext.Current.CancellationToken));
        try
        {
            Assert.NotEqual(0, edit);
            Assert.NotNull(Win32.SendText(edit, 0x000C /* WM_SETTEXT */, 0, @"C:\Videos\monday"));
            Assert.NotNull(Win32.Send(edit, Win32.EM_SETSEL, 0, 0));
            var step = new JsonObject { ["kind"] = "typeText", ["text"] = @"\clip.mp4" };
            if (focusClick) step["focusPoint"] = new JsonObject { ["x"] = 10, ["y"] = 10 };
            McpServer.PlaceFocusedTextAtEnd(edit, step);
            foreach (var unit in McpServer.FocusedTextUnits(@"\clip.mp4")) Win32.Post(edit, 0x0102 /* WM_CHAR */, unit, 1);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (Win32.WindowText(edit) != expected && clock.ElapsedMilliseconds < 5000) Thread.Sleep(20);
            Assert.Equal(expected, Win32.WindowText(edit));
        }
        finally { PostThreadMessageW(thread, 0x0012 /* WM_QUIT */, 0, 0); loop.Join(5000); }
    }

    // LibreOffice (VCL), lab of 18/12/2026: « Edit > Redo » (greyed) left the Edit menu open, and the next menu call took
    // that menu for its own. The walk now closes what it leaves open, closes a menu already showing before it starts, and
    // never takes a menu shown before its first click for the one its click opens.
    [Fact]
    public void A_menu_shown_before_the_walk_is_never_taken_for_the_new_one()
    {
        Assert.Equal((nint)0, DrawnMenu.NewPopup([11, 12], [11, 12]));
        Assert.Equal((nint)13, DrawnMenu.NewPopup([11, 13, 12], [11, 12]));
        Assert.Equal((nint)0, DrawnMenu.NewPopup([], []));
    }

    // Usage log of 18/12/2026: « ActionRefusedException: within » (cut at the colon of « within: element absent from
    // current observation; look again »). An engine message that starts with its parameter keeps it and what follows; a
    // quoted value is still masked, and the cut still applies after the label.
    [Theory]
    [InlineData("within: element absent from current observation; look again", "within: element absent from current observation; look again")]
    [InlineData("logs: since is an ISO date or date-time (2026-12-01)", "logs: since is an ISO date or date-time")]
    [InlineData("within: \"Secret name\" absent", "within: … absent")]
    [InlineData("Unknown key: ctrlx", "Unknown key")]
    public void A_message_that_starts_with_its_parameter_is_journaled_past_the_colon(string message, string journaled)
    {
        Assert.Equal(journaled, Journal.CleanError(message));
        Assert.Equal(journaled, McpServer.DebugDiagnostic(message, McpServer.DiagnosticMode.Fresh));
    }

    // The give-back that runs after the reply (Program.WatchOpenedDialog) is journaled as its own line: restored is a ✓,
    // a window the user kept or another window an observation (~), a failure a ✗.
    [Theory]
    [InlineData("restored", "verified")]
    [InlineData("kept-by-user", "observed")]
    [InlineData("other-window", "observed")]
    [InlineData("failed", "failed")]
    public void The_foreground_watch_outcome_has_a_journal_status(string result, string status) => Assert.Equal(status, McpServer.JournalWatchStatus(result));
}
