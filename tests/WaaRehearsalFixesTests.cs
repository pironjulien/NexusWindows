using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// The general causes found by the WindowsAgentArena rehearsals of 16/12/2026 (bench/waa-agent/failures.md, A1 to A7),
// reproduced offline or on hidden windows: no window is shown and no input reaches the user's desktop.
[Collection("Engine")]
public class WaaRehearsalFixesTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);

    static JsonObject Canvas() => JsonNode.Parse("""
    {"frame":{"left":0,"top":0,"width":800,"height":600},"elements":[
      {"index":1,"role":"window","name":"Untitled 1 — LibreOffice Calc","runtimeId":[42,1],"ancestors":[],"bounds":[0,0,800,600]},
      {"index":2,"role":"titlebar","name":"","runtimeId":[42,2],"ancestors":[1],"bounds":[0,0,800,30]},
      {"index":3,"role":"button","name":"Play","ancestors":[1],"bounds":[100,500,40,30]}
    ]}
    """)!.AsObject();

    // A1: LibreOffice and VLC expose no text field; a type step was refused while single keys went through.
    [Fact]
    public void A1_text_without_a_field_goes_to_the_keyboard_focus_and_a_set_still_needs_a_field()
    {
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:soffice.bin", "Calc", 2) };
        var step = McpServer.NormalizeStep(state, Canvas(), JsonNode.Parse("""{"kind":"typeText","text":"=TEXT(41;\"0.00\")"}""")!.AsObject());
        Assert.True(step["focusedText"]!.GetValue<bool>());
        Assert.Null(step["focus"]);
        var set = Assert.Throws<InvalidOperationException>(() => McpServer.NormalizeStep(state, Canvas(), JsonNode.Parse("""{"kind":"setValue","value":"x"}""")!.AsObject()));
        Assert.Contains("named field", set.Message);
        // The flag is the engine's own: a caller cannot send it on a step that names a field.
        var forged = McpServer.NormalizeStep(state, Canvas(), JsonNode.Parse("""{"kind":"typeText","text":"a","focusedText":false}""")!.AsObject());
        Assert.True(forged["focusedText"]!.GetValue<bool>());
        Assert.Equal(['a', '\r', 'b', '\r', 'c', '"'], McpServer.FocusedTextUnits("a\r\nb\nc\"").ToArray());
    }

    // A2: a click on an image point (never verifiable) ended the act, so the keys after it cost one more agent step.
    [Fact]
    public void A2_keys_and_text_follow_a_point_click_or_a_focused_text()
    {
        var sent = new JsonObject { ["status"] = "sent-unconfirmed", ["effect"] = "sent", ["technique"] = "background:messages" };
        var pointClick = new JsonObject { ["kind"] = "click", ["point"] = new JsonObject { ["x"] = 200, ["y"] = 250 } };
        Assert.True(McpServer.KeyFollowsDeliveredKey(pointClick, sent, JsonNode.Parse("""{"kind":"key","key":"ctrl+v"}""")));
        Assert.True(McpServer.KeyFollowsDeliveredKey(pointClick, sent, JsonNode.Parse("""{"kind":"typeText","text":"hello","focusedText":true}""")));
        var focusedText = new JsonObject { ["kind"] = "typeText", ["text"] = "=1+41", ["focusedText"] = true };
        Assert.True(McpServer.KeyFollowsDeliveredKey(focusedText, sent, JsonNode.Parse("""{"kind":"key","key":"enter"}""")));
        // Not after a gesture that sent nothing, nor after a click on a named button (its effect decides what has the focus).
        Assert.False(McpServer.KeyFollowsDeliveredKey(pointClick, new JsonObject { ["status"] = "failed" }, JsonNode.Parse("""{"kind":"key","key":"ctrl+v"}""")));
        var buttonClick = new JsonObject { ["kind"] = "click", ["selector"] = new JsonObject { ["role"] = "button", ["name"] = "OK" } };
        Assert.False(McpServer.KeyFollowsDeliveredKey(buttonClick, sent, JsonNode.Parse("""{"kind":"key","key":"enter"}""")));
    }

    // A3: LibreOffice's untitled message box was missing from windows; it is listed under its first text, never under its
    // owner's title (a look at « Calc » would then match two windows).
    [Fact]
    public void A3_an_untitled_dialog_is_named_by_its_first_text()
    {
        var root = CreateWindowExW(0, "STATIC", "", 0, 0, 0, 300, 120, 0, 0, 0, 0);
        Assert.NotEqual(0, root);
        try
        {
            Assert.Equal(Program.UntitledDialog, Program.UntitledDialogTitle(root));
            var label = CreateWindowExW(0, "STATIC", "LibreOffice Calc found an error in the formula entered.", 0x40000000u, 0, 0, 280, 20, root, 0, 0, 0);
            Assert.NotEqual(0, label);
            var title = Program.UntitledDialogTitle(root);
            Assert.StartsWith(Program.UntitledDialog + " LibreOffice Calc found an error", title);
            Assert.True(title.Length <= Program.UntitledDialog.Length + 62);
            Assert.False(Program.UntitledDialogShown(root)); // hidden: never listed
        }
        finally { DestroyWindow(root); }
    }

    // A4 (Edge's address bar, set then Enter, refused while the page rewrote itself): NativeObservationTests,
    // A_batch_on_one_control_is_bound_like_a_single_step.

    // An act refused because its look went stale answers with the fresh observation (Calculator, VS Code, Edge lost 1 to
    // 5 agent steps to a separate look); any other refusal stays a plain refusal.
    [Theory]
    [InlineData("Interface structure changed in the observed target/context; observe again before input", true)]
    [InlineData("The observed target/context changed since look; no input sent", true)]
    [InlineData("The observed target changed since look; no input sent", true)]
    [InlineData("Observation already consumed or replaced; look again", true)]
    [InlineData("Observation expired after 60 seconds; look again", true)]
    [InlineData("Look at the named window before acting", false)]
    [InlineData("Irreversible action \"Delete\": nothing sent; confirm:true requires the user's explicit order", false)]
    [InlineData("Needs the foreground: drag and drop follows the real mouse in this interface", false)]
    public void A_stale_look_refusal_is_recognized(string message, bool stale) => Assert.Equal(stale, McpServer.StaleObservationRefusal(message));

    // A5: a click in LibreOffice's « Confirm File Format » box (its tree holds only the window) was refused as an
    // irreversible action because of the window's title; a button that says one is still guarded. (That box formats no disk:
    // its own buttons are free since 3.23.1.)
    [Fact]
    public void A5_a_dialog_title_is_no_trigger_but_a_button_still_is()
    {
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:soffice.bin", "Confirm File Format", 2) };
        var observation = JsonNode.Parse("""
        {"elements":[
          {"index":1,"role":"window","name":"Confirm File Format","runtimeId":[9,1],"ancestors":[]},
          {"index":2,"role":"button","name":"Format disk","runtimeId":[9,2],"ancestors":[1]}
        ]}
        """)!.AsObject();
        var click = new JsonObject { ["kind"] = "click" };
        McpServer.CheckGestureForTest(state, click, observation, observation["elements"]![0]!.AsObject(), "Confirm File Format");
        Assert.ThrowsAny<InvalidOperationException>(() => McpServer.CheckGestureForTest(state, click, observation, observation["elements"]![1]!.AsObject(), "Confirm File Format"));
    }

    // A7: VLC's Qt buttons carry no runtime identity; a plain click by index goes to their visible center.
    [Fact]
    public void A7_a_plain_click_on_an_index_without_identity_goes_to_its_center()
    {
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:vlc.exe", "VLC media player", 2) };
        var snapshot = Canvas();
        var memory = McpServer.LookMemory(state, 1, snapshot); memory.Shown.UnionWith([1, 2, 3]);
        var step = McpServer.NormalizeStep(state, snapshot, JsonNode.Parse("""{"kind":"click","target":"[3]"}""")!.AsObject());
        Assert.True(step["placeOnly"]!.GetValue<bool>());
        Assert.Equal(120, step["x"]!.GetValue<int>());
        Assert.Equal(515, step["y"]!.GetValue<int>());
        Assert.Null(step["observedIdentity"]);
        // A double or right click, or a text, still needs an identity.
        Assert.Throws<ActionRefusedException>(() => McpServer.NormalizeStep(state, snapshot, JsonNode.Parse("""{"kind":"double_click","target":"[3]"}""")!.AsObject()));
    }
}
