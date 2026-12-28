// What made a two-line task slow on 05/11/2026 (an « OK » asked of Codex and Antigravity hidden in the notification
// area: 64 s and 14 calls), reproduced offline: no window is shown and no input is sent.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class AgentPaceTests
{
    static JsonObject CodexSnapshot(bool secondShown)
    {
        var flags = secondShown ? "[]" : "[\"offscreen\"]";
        return JsonNode.Parse($$"""
        {"elements":[
          {"index":0,"role":"window","name":"ChatGPT","runtimeId":[1],"ancestors":[]},
          {"index":294,"role":"button","name":"Nouveau chat","runtimeId":[2],"ancestors":[0]},
          {"index":320,"role":"button","name":"Nouveau chat","runtimeId":[3],"ancestors":[0],"flags":{{flags}}}
        ]}
        """)!.AsObject();
    }

    [Theory]
    [InlineData("click", true)]
    [InlineData("double_click", false)]
    [InlineData("right_click", false)]
    public void Only_a_plain_click_is_proven_by_the_selection_of_its_item(string action, bool inferred)
    {
        // A double or right click on a list item already selected was answered "=" (already true, nothing sent): the
        // file never opened, the menu never showed.
        var snapshot = JsonNode.Parse("""
        {"elements":[
          {"index":0,"role":"window","name":"Files","runtimeId":[1],"ancestors":[]},
          {"index":1,"role":"listitem","name":"rapport.docx","runtimeId":[2],"ancestors":[0],"selected":true}
        ]}
        """)!.AsObject();
        var step = McpServer.NormalizeStep(new McpServer.SessionState("claude"), snapshot, new JsonObject { ["do"] = action, ["target"] = "rapport.docx" });
        Assert.Equal(inferred, step["expect"] != null);
    }

    [Fact]
    public void Two_buttons_with_the_same_name_resolve_to_the_one_on_screen()
    {
        var state = new McpServer.SessionState("claude");
        // Before 3.16.20: refused, "Ambiguous target \"Nouveau chat\": #294 button, #320 button".
        var step = McpServer.NormalizeStep(state, CodexSnapshot(secondShown: false), JsonNode.Parse("""{"do":"click","target":"Nouveau chat"}""")!.AsObject());
        Assert.NotNull(step["selector"]);
        // Both on screen: still refused, never a guess.
        var refused = Assert.Throws<ActionRefusedException>(() => McpServer.NormalizeStep(state, CodexSnapshot(secondShown: true), JsonNode.Parse("""{"do":"click","target":"Nouveau chat"}""")!.AsObject()));
        Assert.Contains("Ambiguous", refused.Message);
    }

    [Fact]
    public void A_step_naming_its_own_target_may_follow_an_unconfirmed_one()
    {
        Assert.True(McpServer.NamesOwnTarget(JsonNode.Parse("""{"do":"key","target":"Message input","keys":"Enter"}""")));
        Assert.True(McpServer.NamesOwnTarget(JsonNode.Parse("""{"kind":"click","selector":{"name":"OK"}}""")));
        // A key without target goes to whatever has the focus: the batch still stops before it.
        Assert.False(McpServer.NamesOwnTarget(JsonNode.Parse("""{"do":"key","keys":"Enter"}""")));
        Assert.False(McpServer.NamesOwnTarget(null));
    }

    static Node Element(string role, bool text) => new() { Role = role, Name = "Message input", AutomationId = "", Description = "",
        HasText = text, RuntimeId = [1], Ancestors = [], Bounds = [0, 0, 10, 10] };

    [Fact]
    public void An_editable_combobox_takes_text_and_a_select_does_not()
    {
        // Antigravity's « Message input » is a contenteditable with role combobox: before 3.16.21, "needs a native Edit control".
        Assert.True(ChromiumInput.TextTarget(Element("combobox", text: true)));
        Assert.False(ChromiumInput.TextTarget(Element("combobox", text: false)));
        Assert.True(ChromiumInput.TextTarget(Element("edit", text: false)));
        // An empty field that shows its placeholder as its value is empty.
        Assert.Equal("", ChromiumInput.WithoutPlaceholder("Travaillez avec Codex\n", "Travaillez avec Codex"));
        Assert.Equal("Bonjour", ChromiumInput.WithoutPlaceholder("Bonjour", "Travaillez avec Codex"));
    }

    // Antigravity's message field ignores UI Automation's SetValue: setValue types there, when typing can go.
    [Theory]
    [InlineData("combobox", true, true, true, true)]
    [InlineData("combobox", true, true, false, false)] // the typing would be refused: SetValue, which needs no activation
    [InlineData("combobox", true, false, true, false)] // the browser's own address bar
    [InlineData("combobox", false, true, true, false)] // a <select>
    [InlineData("edit", true, true, true, false)]
    [InlineData("document", true, true, true, false)]
    public void SetValue_types_in_a_pages_rich_editor_only(string role, bool text, bool inPage, bool canType, bool typed) =>
        Assert.Equal(typed, ChromiumInput.SetByTyping(Element(role, text), inPage, () => canType));

    [Fact]
    public void Editing_keys_leave_the_background_and_command_keys_stay()
    {
        Assert.True(ChromiumInput.EditingKey([], 0x08));          // Backspace
        Assert.True(ChromiumInput.EditingKey([], 0x2E));          // Delete
        Assert.True(ChromiumInput.EditingKey([], 0x24));          // Home
        Assert.True(ChromiumInput.EditingKey([0x11], 'A'));       // Ctrl+A
        Assert.True(ChromiumInput.EditingKey([0x11, 0x10], 'Z')); // Ctrl+Shift+Z
        Assert.False(ChromiumInput.EditingKey([], 0x0D));         // Enter: Codex sends in the background
        Assert.False(ChromiumInput.EditingKey([0x11], 'K'));      // Ctrl+K
        Assert.False(ChromiumInput.EditingKey([0x12], 0x25));     // Alt+Left: a command
    }

    [Fact]
    public void Message_text_goes_in_packets_of_64_characters()
    {
        var units = ChromiumInput.SimulatedWriteUnits("Test du NexusPad : réponds seulement OK, sans aucun outil.");
        Assert.Single(units);
        Assert.Equal(2, ChromiumInput.SimulatedWriteUnits(new string('a', ChromiumInput.TextUnit + 1)).Count);
    }
}
