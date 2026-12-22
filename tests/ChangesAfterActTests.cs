// An act answers with what changed in the window (3.22.0): each element with what it was, an element its application renames
// followed, the windows opened or closed, nothing lost between two answers. And what the usage logs of December 2026
// showed: File Explorer's two focused elements, the cause of a refused key.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ChangesAfterActTests
{
    static McpServer.ElementFact Fact(string role, string name, string id = "", string corner = "", string states = "") => new(role, id, corner, name, states);

    [Fact]
    public void A_renamed_element_is_followed_by_its_id_else_by_its_place()
    {
        var before = new Dictionary<int, McpServer.ElementFact> { [1] = Fact("text", "0", "Display"), [2] = Fact("text", "ready", "", "10,20"), [3] = Fact("listitem", "a", "", "0,0"), [4] = Fact("button", "Go", "go") };
        var after = new Dictionary<int, McpServer.ElementFact> { [4] = before[4], [5] = Fact("text", "56", "Display"), [6] = Fact("text", "done", "", "10,20"), [7] = Fact("listitem", "b", "", "0,40") };
        Assert.Equal([(5, 1), (6, 2)], McpServer.Renamed(before, after).Select(p => (p.Key, p.Value)).Order());
        // Two candidates on a side: nothing is guessed.
        after[8] = Fact("text", "57", "Display", "1,1");
        Assert.DoesNotContain(5, McpServer.Renamed(before, after).Keys);
    }

    // File Explorer numbers its files by position: « a » deleted from a, b, c.
    [Fact]
    public void A_file_deleted_from_a_list_is_never_told_as_its_neighbour_renamed()
    {
        McpServer.ElementFact Item(string name, int position, string runtime) => new("listitem", position.ToString(System.Globalization.CultureInfo.InvariantCulture), $"0,{position * 20}", name, "", runtime);
        var before = new Dictionary<int, McpServer.ElementFact> { [1] = Item("a", 0, "[1]"), [2] = Item("b", 1, "[2]"), [3] = Item("c", 2, "[3]") };
        Assert.Equal([(4, 2), (5, 3)], McpServer.Renamed(before, new Dictionary<int, McpServer.ElementFact> { [4] = Item("b", 0, "[2]"), [5] = Item("c", 1, "[3]") }).Select(p => (p.Key, p.Value)).Order());
        // Without a live identity, added and removed.
        Assert.Empty(McpServer.Renamed(before, new Dictionary<int, McpServer.ElementFact> { [4] = Item("b", 0, ""), [5] = Item("c", 1, "") }));
    }

    [Fact]
    public void The_next_step_says_what_the_steps_changed_and_names_an_image_only_when_there_is_one()
    {
        Assert.StartsWith("The window changed after these steps (below", McpServer.NextAfter(true, true, false));
        Assert.Contains("older", McpServer.NextAfter(false, true, false));
        Assert.DoesNotContain("image", McpServer.NextAfter(false, true, false));
        Assert.Contains("see the image", McpServer.NextAfter(false, false, true));
        // A Tab moves the focus and nothing else: said, never « nothing changed ».
        Assert.StartsWith("Only the keyboard focus moved", McpServer.NextAfter(false, true, false, focusOnly: true));
        Assert.DoesNotContain("below", McpServer.NextAfter(true, false, false));
    }

    [Fact]
    public void A_dialog_drawn_in_the_window_after_the_look_is_seen()
    {
        JsonObject Window(params string[] dialogs)
        {
            var elements = new JsonArray(new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Notes", ["runtimeId"] = new JsonArray(1), ["ancestors"] = new JsonArray() });
            foreach (var name in dialogs) elements.Add((JsonNode)new JsonObject { ["index"] = elements.Count, ["role"] = "window", ["name"] = name, ["runtimeId"] = new JsonArray(10 + name.Length), ["ancestors"] = new JsonArray(0) });
            return new JsonObject { ["elements"] = elements };
        }
        Assert.Null(McpServer.OpenedDialog(Window(), Window()));
        Assert.Null(McpServer.OpenedDialog(Window("Tips"), Window("Tips")));
        Assert.Equal("Delete?", McpServer.OpenedDialog(Window("Tips"), Window("Tips", "Delete?")));
    }

    [Fact]
    public void Both_installers_wait_out_an_antivirus_the_same_way()
    {
        static string Function(string file)
        {
            var text = File.ReadAllText(Path.Combine(TestEnvironment.RepositoryRoot, file)).ReplaceLineEndings("\n");
            var start = text.IndexOf("function Invoke-PastScannerHold", StringComparison.Ordinal);
            return text[start..text.IndexOf("\n}\n", start, StringComparison.Ordinal)];
        }
        Assert.Equal(Function("get.ps1"), Function(Path.Combine("commun", "native-runtime.ps1")));
    }

    [Fact]
    public void What_an_element_was_is_said_only_when_its_name_or_state_changed()
    {
        Assert.Equal(" (was \"0\")", McpServer.Was(Fact("text", "0"), Fact("text", "56")));
        Assert.Equal(" (was checked=false)", McpServer.Was(Fact("checkbox", "A", states: " checked=false"), Fact("checkbox", "A", states: " checked=true")));
        Assert.Equal("", McpServer.Was(Fact("text", "0", corner: "1,1"), Fact("text", "0", corner: "2,2")));
        var password = JsonNode.Parse("""{"index":1,"role":"edit","name":"Secret","value":"hunter2","password":true}""")!.AsObject();
        Assert.DoesNotContain("hunter2", McpServer.FactOf(password, null).States);
    }

    // LibreOffice publishes its frame alone, and so does the box it opens: only the image shows what it draws.
    [Fact]
    public void A_window_that_publishes_only_its_frame_has_no_content()
    {
        var frame = JsonNode.Parse("""
            {"elements":[
              {"index":1,"role":"window","name":"Sheet.xlsx - LibreOffice Calc","ancestors":[]},
              {"index":2,"role":"titlebar","name":"","ancestors":[1]},
              {"index":3,"role":"menubar","name":"System","ancestors":[1,2]},
              {"index":4,"role":"menuitem","name":"System","ancestors":[1,2,3]},
              {"index":5,"role":"button","name":"Minimize","ancestors":[1,2]},
              {"index":6,"role":"button","name":"Maximize","ancestors":[1,2]},
              {"index":7,"role":"button","name":"Close","ancestors":[1,2]},
              {"index":8,"role":"window","name":"Confirm File Format","ancestors":[1]},
              {"index":9,"role":"titlebar","name":"","ancestors":[1,8]},
              {"index":10,"role":"button","name":"Close","ancestors":[1,8,9]}]}
            """)!.AsObject();
        Assert.Equal(0, McpServer.ContentCount(frame));
        for (var i = 0; i < 4; i++) frame["elements"]!.AsArray().Add((JsonNode)new JsonObject { ["index"] = 20 + i, ["role"] = "pane", ["name"] = "", ["ancestors"] = new JsonArray(1) });
        Assert.Equal(0, McpServer.ContentCount(frame)); // nameless panes (Tk) tell nothing
        // A message box that publishes its text and its buttons does tell what changed.
        foreach (var (role, name) in new[] { ("text", "Save changes?"), ("button", "Yes"), ("button", "No") })
            frame["elements"]!.AsArray().Add((JsonNode)new JsonObject { ["index"] = 30 + frame["elements"]!.AsArray().Count, ["role"] = role, ["name"] = name, ["ancestors"] = new JsonArray(1, 8) });
        Assert.Equal(3, McpServer.ContentCount(frame));
    }

    [Fact]
    public void Windows_opened_and_closed_are_named_apart()
    {
        (long, string, string, long, long, string) Window(long id, string title, long owner = 0) => (id, "process:app.exe", title, 1, owner, "");
        var data = new JsonObject();
        McpServer.ReportWindows(data, [Window(1, "Main"), Window(2, "Old")], [Window(1, "Main"), Window(3, "Save as", 1)]);
        SelfTest.Same("""[{"window":3,"title":"Save as","app":"process:app.exe","dialogOf":1}]""", data["windowsOpened"]);
        SelfTest.Same("""[{"window":2,"title":"Old","app":"process:app.exe"}]""", data["windowsClosed"]);
        var quiet = new JsonObject();
        McpServer.ReportWindows(quiet, [Window(1, "Main")], [Window(1, "Main")]);
        McpServer.ReportWindows(quiet, null, [Window(1, "Main")]);
        Assert.Empty(quiet);
    }

    static JsonObject Explorer(string paneName = "") => JsonNode.Parse($$"""
        {"elements":[
          {"index":0,"role":"window","name":"Documents","runtimeId":[1],"nativeWindow":100,"ancestors":[]},
          {"index":1,"role":"listitem","name":"alpha","automationId":"0","focused":true,"runtimeId":[2],"ancestors":[0]},
          {"index":2,"role":"pane","name":"{{paneName}}","focused":true,"runtimeId":[3],"ancestors":[0]}]}
        """)!.AsObject();

    [Fact]
    public void A_key_in_file_explorer_goes_to_the_selected_file()
    {
        Assert.Equal("alpha", McpServer.FocusedKeyLeaf(Explorer(), null)!["name"]!.GetValue<string>());
        Assert.Throws<ActionRefusedException>(() => McpServer.FocusedKeyLeaf(Explorer("Preview"), null)); // a named one may be meant
        // In a browser the unnamed block of the page may be what takes the key: refused, and every surface is guarded.
        var page = JsonNode.Parse("""
            {"elements":[
              {"index":0,"role":"window","name":"Chrome","runtimeId":[1],"nativeWindow":100,"ancestors":[]},
              {"index":1,"role":"edit","name":"Address","focused":true,"runtimeId":[2],"ancestors":[0]},
              {"index":2,"role":"document","name":"Mail","automationId":"RootWebArea","runtimeId":[3],"ancestors":[0]},
              {"index":3,"role":"group","name":"","focused":true,"runtimeId":[4],"ancestors":[0,2]}]}
            """)!.AsObject();
        Assert.Throws<ActionRefusedException>(() => McpServer.FocusedKeyLeaf(page, null));
        Assert.Null(McpServer.KeySurface(page, new JsonObject { ["kind"] = "key", ["key"] = "enter" }, null));
    }

    [Fact]
    public void The_cause_of_a_refused_key_reaches_the_logs()
    {
        const string message = "0 earlier combination(s) delivered. Current combination not sent: Keyboard focus is ambiguous; no key sent";
        Assert.StartsWith("Keyboard focus is ambiguous", Journal.CleanError(message));
        Assert.StartsWith("Keyboard focus is ambiguous", McpServer.DebugDiagnostic(message, McpServer.DiagnosticMode.Fresh));
        Assert.Equal("Target missing", Journal.Cause("Target missing"));
        // The label of a guarded button is the screen's text: never logged.
        const string guarded = "0 earlier combination(s) delivered. Current combination not sent: Irreversible action \"Supprimer \"Contrat Dupont\"\": nothing sent";
        Assert.DoesNotContain("Dupont", Journal.CleanError(guarded));
        Assert.DoesNotContain("Dupont", McpServer.DebugDiagnostic(guarded, McpServer.DiagnosticMode.Fresh));
    }

    [Fact]
    public void A_second_step_on_an_item_its_first_step_selected_is_not_refused()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        using var lab = new ListBoxTests.ListBoxLab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "same-item-test", version = "1" } });
        var window = lab.Windows["wpf"]!.GetValue<long>();
        server.Rpc("tools/call", new { name = "look", arguments = new { window } });
        var reply = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window, steps = new[] { new { kind = "click", target = "listitem:Item 2", fallback = false }, new { kind = "right_click", target = "listitem:Item 2", fallback = false } } } }));
        Assert.DoesNotContain("changed since look", reply.ToJsonString());
        Assert.Equal(2, reply["steps"]!.AsArray().Count);
    }

    // The WPF lab of ThreeProfilesBehaviorTests: a click changes the pixels only, a type changes a field.
    [Fact]
    public void An_act_answers_with_what_changed_on_a_real_window()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live WPF window: run on a desktop (test.ps1).");
        using var lab = new ThreeProfilesBehaviorTests.WpfLab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "changes-test", version = "1" } });
        string Text(JsonNode reply) => string.Join("\n", reply["result"]!["content"]!.AsArray().Where(c => c!["type"].S() == "text").Select(c => c!["text"].S()));
        object Type(string text) => new { window = lab.Window, steps = new[] { new { kind = "typeText", target = "edit:Nom", text } } };
        // Never listed: the whole window.
        var first = Text(server.Rpc("tools/call", new { name = "act", arguments = Type("a") }));
        Assert.Contains("] button \"Valider\"", first);
        var second = Text(server.Rpc("tools/call", new { name = "act", arguments = Type("b") }));
        Assert.DoesNotContain("] button \"Valider\"", second);
        Assert.Matches("~ \\[\\d+\\] edit \"Nom\" = \"ab\".*\\(was value=\"a\"\\)", second);
        // A look of another part does not swallow a change it did not show.
        server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, then = "none", steps = new[] { new { kind = "typeText", target = "edit:Nom", text = "c" } } } });
        server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window, query = "Valider" } });
        Assert.Contains("(was value=\"ab\")", Text(server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window, show = "changes" } })));
        // An element told earlier keeps its number after an image or a table, and a dead click says so with the image.
        var valider = System.Text.RegularExpressions.Regex.Match(first, "\\[(\\d+)\\] button \"Valider\"").Groups[1].Value;
        server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window, show = "image" } });
        var dead = server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, steps = new[] { new { kind = "click", target = $"[{valider}]", fallback = false } } } });
        Assert.Contains("Nothing changed in the window's elements after these steps", Text(dead));
        // The whole list on request.
        Assert.Contains("] button \"Valider\"", Text(server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, then = "elements", steps = new[] { new { kind = "typeText", target = "edit:Nom", text = "d" } } } })));
    }
}
