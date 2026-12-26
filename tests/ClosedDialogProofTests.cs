using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Bench of 15/12/2026: a click on a dialog's OK that closed the dialog was reported "~ Window no longer exists" (the read
// after the click found no window). The closure is now read back itself: the handle the gesture was sent to is destroyed.
// Never a success without it, never for a gesture other than a click or a menu command, and a postcondition that needs
// the closed window stays "~". Hidden windows only, on a thread of their own with a message loop, as a dialog's thread is.
[Collection("Engine")]
public class ClosedDialogProofTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);
    [DllImport("user32.dll")] static extern bool IsWindow(nint window);
    [DllImport("user32.dll")] static extern int GetMessageW(out Msg msg, nint window, uint min, uint max);
    [DllImport("user32.dll")] static extern nint DispatchMessageW(in Msg msg);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint message, nint wParam, nint lParam);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(nint window, SubclassProc proc, nuint id, nuint data);
    [DllImport("comctl32.dll")] static extern nint DefSubclassProc(nint window, uint message, nint wParam, nint lParam);
    delegate nint SubclassProc(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data);
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public int X, Y; }

    // The dialog's own procedure: OK (IDOK) destroys it, as EndDialog does for a modal dialog box.
    static readonly SubclassProc OkCloses = (window, message, wParam, lParam, _, _) =>
    {
        if (message == 0x0111 /* WM_COMMAND */ && (wParam & 0xFFFF) == 1) { DestroyWindow(window); return 0; }
        return DefSubclassProc(window, message, wParam, lParam);
    };

    sealed class Dialog : IDisposable
    {
        public nint Root, Ok;
        readonly Thread thread; uint threadId; readonly ManualResetEventSlim ready = new();
        public Dialog()
        {
            thread = new Thread(() =>
            {
                threadId = GetCurrentThreadId();
                Root = CreateWindowExW(0, "#32770", "NexusWindows hidden closing dialog test", 0, 0, 0, 240, 120, 0, 0, 0, 0);
                Ok = CreateWindowExW(0, "BUTTON", "OK", 0x40000000u, 10, 10, 80, 26, Root, 1 /* IDOK */, 0, 0);
                SetWindowSubclass(Root, OkCloses, 1, 0);
                ready.Set();
                while (GetMessageW(out var msg, 0, 0, 0) > 0) DispatchMessageW(msg);
                if (IsWindow(Root)) DestroyWindow(Root);
            }) { IsBackground = true };
            thread.Start();
            Assert.True(ready.Wait(5000));
            Assert.NotEqual(0, Root); Assert.NotEqual(0, Ok);
        }
        public void Dispose() { PostThreadMessageW(threadId, 0x0012 /* WM_QUIT */, 0, 0); thread.Join(5000); }
    }

    static JsonObject Click(nint button)
    {
        var outcome = (Outcome)typeof(Program).GetMethod("ButtonClick", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [button, null])!;
        return new JsonObject { ["technique"] = outcome.Technique, ["mechanism"] = outcome.Mechanism, ["effect"] = outcome.Effect };
    }

    [Fact]
    public void An_ok_click_that_closes_its_dialog_is_verified_by_the_destroyed_handle()
    {
        using var dialog = new Dialog();
        var outcome = Click(dialog.Ok);
        Assert.False(IsWindow(dialog.Root));
        var result = McpServer.ClosedWindowProof(new JsonObject { ["kind"] = "click" }, outcome, dialog.Root)!;
        Assert.Equal("verified", result["status"]!.GetValue<string>());
        Assert.Equal("✓", result["mark"]!.GetValue<string>());
        Assert.Equal(McpServer.ClosedProof, result["message"]!.GetValue<string>());
    }

    [Fact]
    public void A_window_still_open_or_another_gesture_is_never_proved_by_closure()
    {
        using var dialog = new Dialog();
        var applied = new JsonObject { ["technique"] = "background:messages", ["mechanism"] = Program.CommandHandled, ["effect"] = "applied" };
        // Still open: the usual read-back judges the step.
        Assert.Null(McpServer.ClosedWindowProof(new JsonObject { ["kind"] = "click" }, applied, dialog.Root));
        var gone = CreateWindowExW(0, "STATIC", "NexusWindows hidden gone window", 0, 0, 0, 10, 10, 0, 0, 0, 0);
        Assert.True(DestroyWindow(gone));
        // Text typed, a key, a scroll: a window that vanished afterwards says nothing about them.
        foreach (var kind in new[] { "typeText", "setValue", "key", "scroll", "wait" })
            Assert.Null(McpServer.ClosedWindowProof(new JsonObject { ["kind"] = kind }, applied, gone));
        // No outcome (the gesture itself failed after input) or a state read back unchanged: no closure proof.
        Assert.Null(McpServer.ClosedWindowProof(new JsonObject { ["kind"] = "click" }, null, gone));
        Assert.Null(McpServer.ClosedWindowProof(new JsonObject { ["kind"] = "click" }, new JsonObject { ["effect"] = "none" }, gone));
        // A click and a menu command whose window closed are.
        Assert.Equal("verified", McpServer.ClosedWindowProof(new JsonObject { ["kind"] = "menu" }, applied, gone)!["status"]!.GetValue<string>());
    }

    [Fact]
    public void A_postcondition_on_the_closed_window_stays_uncertain_and_one_that_needs_no_window_is_judged()
    {
        var gone = CreateWindowExW(0, "STATIC", "NexusWindows hidden gone window", 0, 0, 0, 10, 10, 0, 0, 0, 0);
        Assert.True(DestroyWindow(gone));
        var applied = new JsonObject { ["effect"] = "applied", ["mechanism"] = Program.CommandHandled };
        JsonObject Step(JsonObject expect) => new() { ["kind"] = "click", ["expect"] = expect, ["timeoutMs"] = 200 };

        var value = McpServer.ClosedWindowProof(Step(new JsonObject { ["selector"] = new JsonObject { ["name"] = "Hidden" }, ["field"] = "checked", ["equals"] = true }), applied, gone)!;
        Assert.Equal("unknown", value["status"]!.GetValue<string>());
        Assert.Equal("~", value["mark"]!.GetValue<string>());
        Assert.False(value["success"]!.GetValue<bool>());
        Assert.Equal("unknown", McpServer.ClosedWindowProof(Step(new JsonObject { ["title"] = "Options" }), applied, gone)!["status"]!.GetValue<string>());
        Assert.Equal("unknown", McpServer.ClosedWindowProof(Step(new JsonObject { ["text"] = "Done" }), applied, gone)!["status"]!.GetValue<string>());
        // One part needs the window: the whole stays uncertain.
        Assert.Equal("unknown", McpServer.ClosedWindowProof(Step(new JsonObject { ["all"] = new JsonArray(
            new JsonObject { ["text"] = "Options", ["gone"] = true }, new JsonObject { ["text"] = "Done" }) }), applied, gone)!["status"]!.GetValue<string>());

        // What a destroyed window can no longer show holds.
        Assert.Equal("verified", McpServer.ClosedWindowProof(Step(new JsonObject { ["text"] = "Options", ["gone"] = true }), applied, gone)!["status"]!.GetValue<string>());
        Assert.Equal("verified", McpServer.ClosedWindowProof(Step(new JsonObject { ["selector"] = new JsonObject { ["name"] = "OK" }, ["exists"] = false }), applied, gone)!["status"]!.GetValue<string>());

        // A file on disk is read: missing, the step is unmet; written after the gesture, verified.
        var folder = Directory.CreateTempSubdirectory("nexuswindows-closed-");
        try
        {
            var path = Path.Combine(folder.FullName, "saved.txt");
            var missing = new JsonObject { ["file"] = path }; FileExpectation.Stamp(missing);
            Assert.Equal("unmet", McpServer.ClosedWindowProof(Step(missing), applied, gone)!["status"]!.GetValue<string>());
            var written = new JsonObject { ["file"] = path }; FileExpectation.Stamp(written);
            File.WriteAllText(path, "saved");
            var saved = Step(written); saved["timeoutMs"] = 3000;
            Assert.Equal("verified", McpServer.ClosedWindowProof(saved, applied, gone)!["status"]!.GetValue<string>());
        }
        finally { folder.Delete(true); }
    }
}
