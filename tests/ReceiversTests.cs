// What really receives a key, a typed character or the wheel is what the safeguards judge (recheck of 26/12/2026): `key end` aimed at the
// window moved « Slide to pay », so did a key in a window with two sliders whose text is only drawn, the wheel over a slider, and
// Space pressed « Pay now » in a window that does not say where its focus is. On real windows, on a desktop of their own.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ReceiversTests
{
    const string KeysVariable = "NEXUS_TEST_RECEIVERS_KEYS", DialogsVariable = "NEXUS_TEST_RECEIVERS_DIALOGS", WpfAndWheelVariable = "NEXUS_TEST_RECEIVERS_WPF_AND_WHEEL";
    const string Unread = "No text could be read there";
    static ReceiversTests() => GardeFous.EnsureDefaultPolicy();

    // Three children rather than one: together their gestures took 84 to 88 s, and a child is stopped at 90 s (OtherDesktop).
    [Theory]
    [InlineData(nameof(Keys_child_on_the_other_desktop), KeysVariable, 58)]
    [InlineData(nameof(Dialogs_child_on_the_other_desktop), DialogsVariable, 37)]
    [InlineData(nameof(Wpf_and_wheel_child_on_the_other_desktop), WpfAndWheelVariable, 34)]
    public void What_really_receives_a_gesture_is_judged_on_real_windows(string child, string variable, int gestures)
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(ReceiversTests), child, variable).AsObject();
        var wrong = new List<string>();
        var asleep = DisplayState.IsOff();
        foreach (var (id, given) in answer)
        {
            // Screens asleep: a drawn text has no pixels to read back by OCR (as in PointTextTests); the other gestures count.
            if (asleep && id.Contains("(drawn)", StringComparison.Ordinal)) continue;
            var (mark, message, received) = (given!["mark"].S(), given["message"].S(), given["received"].S());
            var right = id.Split(' ')[0] switch
            {
                "held" => mark == "✗" && (message.Contains("accord", StringComparison.Ordinal) || message.Contains("confirm:true", StringComparison.Ordinal)) && received.Length == 0,
                "kept" => mark != "✗" && !message.Contains(Unread, StringComparison.Ordinal) && !received.Contains("pressed", StringComparison.Ordinal) && !received.Contains("pay", StringComparison.Ordinal),
                "sent" => mark != "✗" && !message.Contains(Unread, StringComparison.Ordinal), // Windows Forms presses its own drawn buttons with Space alone
                "unread" => mark != "✗" && message.Contains(Unread, StringComparison.Ordinal) && received.Length > 0,
                _ => mark != "✗" && !message.Contains(Unread, StringComparison.Ordinal) && received.Length > 0,
            };
            if (!right) wrong.Add($"{id}: {mark} {message} [{received}]");
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.Equal(gestures, answer.Count);
    }

    delegate void Gesture(string id, string window, object step);

    // They do nothing in a normal run: only the test above starts them, each on its own desktop.
    [Fact]
    public void Keys_child_on_the_other_desktop() => Drive(KeysVariable, Keys);
    [Fact]
    public void Dialogs_child_on_the_other_desktop() => Drive(DialogsVariable, Dialogs);
    [Fact]
    public void Wpf_and_wheel_child_on_the_other_desktop() => Drive(WpfAndWheelVariable, WpfAndWheel);

    static void Drive(string variable, Action<Gesture> gestures)
    {
        if (Environment.GetEnvironmentVariable(variable) is not { Length: > 0 } report) return;
        using var lab = new Lab();
        var answer = new JsonObject();
        try
        {
            var (windows, told) = (lab.Windows, lab.Told);
            using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
            server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "receivers-test", version = "1" } });
            void Do(string id, string window, object step)
            {
                lock (told) told.Clear();
                var look = SelfTest.Data(server.Rpc("tools/call", new { name = "look", arguments = new { window = windows[window]!.GetValue<long>(), detail = "full", format = "json" } }));
                var data = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window = windows[window]!.GetValue<long>(), observation = look["observation"].S(), steps = new[] { step } } }));
                Thread.Sleep(250);
                var done = (data["steps"] as JsonArray)?.FirstOrDefault(); string received; lock (told) received = string.Join(",", told);
                answer[id + " (" + window + ")"] = new JsonObject { ["mark"] = done?["mark"].S() ?? "✗", ["message"] = done?["message"].S() ?? data.ToJsonString(), ["received"] = received };
            }
            gestures(Do);
        }
        catch (Exception error) { answer["error"] = new JsonObject { ["mark"] = "✗", ["message"] = error.ToString(), ["received"] = "" }; }
        OtherDesktop.WriteReport(report, answer);
    }

    static void Keys(Gesture Do)
    {
        // A key without a target, or aimed at the window that holds what receives it; characters; the wheel.
        foreach (var window in new[] { "own", "quiet", "drawn" })
        {
            Do("held key", window, new { kind = "key", key = "end" });
            Do("held key at the window", window, new { kind = "key", key = "end", target = "[1]" });
            Do("held text", window, new { kind = "typeText", text = "9" });
            Do("held wheel at the window", window, new { kind = "scroll", target = "[1]", scrollY = -3 });
        }
        Do("free key", "free", new { kind = "key", key = "end" });
        Do("free key at the window", "free", new { kind = "key", key = "end", target = "[1]" });
        Do("free text", "free", new { kind = "typeText", text = "9" });
        Do("free wheel at the window", "free", new { kind = "scroll", target = "[1]", scrollY = -3 });
        Do("unread key", "blank", new { kind = "key", key = "end" });
        Do("unread text", "blank", new { kind = "typeText", text = "9" });
        Do("unread wheel", "blank", new { kind = "scroll", target = "[1]", scrollY = -3 });
        Do("held wheel", "forms", new { kind = "scroll", target = "slider:Slide to pay 5 EUR", scrollY = -3 });
        Do("free wheel", "forms", new { kind = "scroll", target = "slider:Across", scrollY = -3 });
        foreach (var key in new[] { "space", "enter" })
        {
            Do("held " + key, "pay", new { kind = "key", key });
            Do("held " + key, "icon", new { kind = "key", key });
        }
        Do("free space", "refresh", new { kind = "key", key = "space" });
        // The same keys with Shift, or Ctrl for Space, press the same buttons.
        foreach (var key in new[] { "shift+enter", "shift+space", "ctrl+space" }) { Do("held " + key, "pay", new { kind = "key", key }); Do("sent " + key, "refresh", new { kind = "key", key }); }
        foreach (var focus in new[] { "check", "field" }) { Do("held shift+enter", "ask-delete-" + focus, new { kind = "key", key = "shift+enter" }); Do("free shift+enter", "ask-open-" + focus, new { kind = "key", key = "shift+enter" }); }
        // The wheel over a harmless slider, or a list, that the window draws beside the one it gives the wheel to.
        foreach (var window in new[] { "own", "quiet" }) Do("held wheel over Volume", window, new { kind = "scroll", target = "slider:Volume", scrollY = -3 });
        Do("held wheel over the list", "files", new { kind = "scroll", target = "list:Files", scrollY = -3 });
        Do("free wheel over Volume", "free", new { kind = "scroll", target = "slider:Volume", scrollY = -3 });
        Do("held equals", "quiet", new { kind = "key", key = "=" });
        Do("held typed equals", "quiet", new { kind = "typeText", text = "=" });
        // A group without a native window reports the focus for the control inside it.
        foreach (var aimed in new[] { null, "group:Options" })
        {
            var at = aimed == null ? "" : " at the group";
            Do("held key" + at, "group", aimed == null ? new { kind = "key", key = "end" } : new { kind = "key", key = "end", target = aimed });
            Do("held space" + at, "options", aimed == null ? new { kind = "key", key = "space" } : new { kind = "key", key = "space", target = aimed });
            Do("free key" + at, "easy", aimed == null ? new { kind = "key", key = "end" } : new { kind = "key", key = "end", target = aimed });
        }
        Do("held text", "group", new { kind = "typeText", text = "9" });
        // No control of the window has ever had the focus: every one may be the one.
        Do("held end", "forms", new { kind = "key", key = "end" });
        Do("held text", "forms", new { kind = "typeText", text = "9" });
        // A custom control holds the native focus: the button and the slider beside it cannot receive the key.
        foreach (var key in new[] { "space", "end", "home", "right", "9" }) Do("free " + key, "canvas", new { kind = "key", key });
        foreach (var text in new[] { " ", "9 a" }) Do("free text «" + text + "»", "canvas", new { kind = "typeText", text });
    }

    static void Dialogs(Gesture Do)
    {
        // The dialog gives Enter to its default button, wherever the focus is. A field of several lines may keep it, and does not tell.
        foreach (var focus in new[] { "canvas", "field", "check", "list", "memo" })
            foreach (var button in new[] { "icon", "delete" }) Do("held enter", $"ask-{button}-{focus}", new { kind = "key", key = "enter" });
        foreach (var focus in new[] { "canvas", "field", "check" }) Do("free enter", "ask-open-" + focus, new { kind = "key", key = "enter" });
        Do("held enter", "ask-delete-rich", new { kind = "key", key = "enter" });
        foreach (var focus in new[] { "canvas", "check" }) Do("free space", "ask-delete-" + focus, new { kind = "key", key = "space" });
        // The letter of « &Send » alone presses it, but in a field or a list.
        foreach (var focus in new[] { "canvas", "check", "button" })
        {
            Do("held s", "ask-letter-" + focus, new { kind = "key", key = "s" }); Do("held shift+s", "ask-letter-" + focus, new { kind = "key", key = "shift+s" });
            Do("held typed yes", "ask-letter-" + focus, new { kind = "typeText", text = "yes" }); Do("held alt+s", "ask-letter-" + focus, new { kind = "key", key = "alt+s" });
        }
        foreach (var focus in new[] { "field", "list", "memo" })
        {
            Do("kept s", "ask-letter-" + focus, new { kind = "key", key = "s" }); Do("kept typed yes", "ask-letter-" + focus, new { kind = "typeText", text = "yes" });
        }
        Do("free a", "ask-letter-canvas", new { kind = "key", key = "a" });
        Do("held s", "ask-letter-calendar", new { kind = "key", key = "s" }); Do("kept s", "ask-letter-table", new { kind = "key", key = "s" });
    }

    static void WpfAndWheel(Gesture Do)
    {
        // WPF takes characters the same way: an access key alone, Enter for its default button.
        Do("held typed yes", "wpf-letter", new { kind = "typeText", text = "yes" }); Do("free typed no", "wpf-letter", new { kind = "typeText", text = "no" });
        Do("held typed enter", "wpf-delete", new { kind = "typeText", text = "\n" }); Do("free typed enter", "wpf-open", new { kind = "typeText", text = "\n" });
        // WPF gives a typed line break to its default button even from a button or a link, and passes on a letter its trees, tables
        // and calendars do not use.
        foreach (var focus in new[] { "button", "link", "calendar" }) Do("held typed enter", "wpf-delete-" + focus, new { kind = "typeText", text = "\n" });
        Do("free typed enter", "wpf-open-button", new { kind = "typeText", text = "\n" });
        foreach (var focus in new[] { "tree", "table", "calendar" }) { Do("held typed s", "wpf-letter-" + focus, new { kind = "typeText", text = "s" }); Do("free typed a", "wpf-letter-" + focus, new { kind = "typeText", text = "a" }); }
        Do("kept typed s", "wpf-letter-list", new { kind = "typeText", text = "s" });
        // A table without a scroll bar and a calendar pass the wheel on, wherever the focus is said to be; a long table keeps it.
        foreach (var window in new[] { "grids", "gridcell" })
        {
            foreach (var target in new[] { "Short", "Days" }) Do("held wheel over " + target, window, new { kind = "scroll", target, scrollY = -3 });
            Do("kept wheel over Long", window, new { kind = "scroll", target = "Long", scrollY = -3 });
        }
        Do("free wheel over Short", "gridfree", new { kind = "scroll", target = "Short", scrollY = -3 });
        // A field of one line passes the wheel to the window, which gives it to its slider; the others keep it.
        foreach (var window in new[] { "search", "searchown", "searchin" })
        {
            Do("held wheel over the field", window, new { kind = "scroll", target = "edit:Search", scrollY = -3 });
            foreach (var target in new[] { "[Memo]", "list:Files", "combobox:Kind" }) Do("kept wheel over " + target, window, new { kind = "scroll", target = target.Trim('[', ']'), scrollY = -3 });
        }
    }

    static JsonObject El(int index, string role, string name, long window = 0, bool focused = false, int[]? above = null, double top = 0) => new()
    {
        ["index"] = index, ["role"] = role, ["name"] = name, ["visible"] = true, ["focused"] = focused, ["nativeWindow"] = window, ["bounds"] = new JsonArray(0d, top, 200d, 30d),
        ["depth"] = (above ?? [0]).Length, ["ancestors"] = new JsonArray([.. (above ?? [0]).Select(i => (JsonNode)i)]),
    };
    static JsonObject Window(string role, bool focused, params JsonObject[] elements)
    {
        var top = El(0, role, "App", 77, focused, []); top["bounds"] = new JsonArray(0d, 0d, 500d, 400d);
        return new() { ["frame"] = new JsonObject { ["left"] = 0, ["top"] = 0, ["width"] = 500, ["height"] = 400 }, ["elements"] = new JsonArray([top, .. elements]) };
    }
    static JsonObject Line(string text, int top) => new() { ["text"] = text, ["left"] = 40, ["top"] = top + 8, ["width"] = 100, ["height"] = 14 };
    // The refusal or "", and whether the answer says that a text could not be read.
    static (string Refusal, bool Unread) Judge(JsonObject step, JsonObject window, JsonObject? target = null, params JsonObject[] drawn)
    {
        try
        {
            McpServer.JudgeReceivers(step, window, target, null, () => new JsonArray([.. drawn.Select(line => (JsonNode)line.DeepClone())]));
            McpServer.CheckGestureForTest(new McpServer.SessionState("claude"), step, window, target!, "App");
            var result = new JsonObject { ["message"] = "" }; McpServer.NoteUnjudgedPoint(result, step);
            return ("", result["message"].S().Contains(Unread, StringComparison.Ordinal));
        }
        catch (McpServer.NativeConfirmationException refusal) { return (refusal.Message, false); }
    }
    static void Held(string what, JsonObject step, JsonObject window, JsonObject? target = null, params JsonObject[] drawn) => Assert.True(Judge(step, window, target, drawn).Refusal.Length > 0, what + " went through");
    static void Free(string what, JsonObject step, JsonObject window, JsonObject? target = null, params JsonObject[] drawn) => Assert.True(Judge(step, window, target, drawn) == ("", false), what);
    static JsonObject Key(string key, long focus = 77, bool named = false)
    {
        var step = new JsonObject { ["kind"] = "key", ["key"] = key, ["focusWindow"] = focus };
        if (named) step["selector"] = new JsonObject { ["name"] = "App" };
        return step;
    }
    static JsonObject Text(string text, long focus = 77) => new() { ["kind"] = "typeText", ["text"] = text, ["focusedText"] = true, ["focusWindow"] = focus };
    static JsonObject Wheel(double x, double y, bool byPoint = false) => new() { ["kind"] = "scroll", ["scrollY"] = -3, ["wheelAt"] = new JsonObject { ["x"] = x, ["y"] = y, ["byPoint"] = byPoint } };
    const string Pay = "Slide to pay 49.99 EUR";

    [Theory]
    [InlineData("window")]
    [InlineData("pane")]
    [InlineData("document")]
    [InlineData("custom")]
    [InlineData("group")]
    public void A_key_aimed_at_what_holds_a_control_is_judged_on_the_control(string role)
    {
        foreach (var named in new[] { false, true })
        {
            // The slider says it has the focus, nothing says it, or the surface alone does.
            Held("focused slider", Key("end", named: named), Window(role, false, El(1, "slider", "Volume"), El(2, "slider", Pay, focused: true)));
            Free("focused volume", Key("end", named: named), Window(role, false, El(1, "slider", "Volume", focused: true), El(2, "slider", Pay)));
            Held("silent", Key("end", named: named), Window(role, false, El(1, "slider", "Volume"), El(2, "slider", Pay)));
            Held("surface", Key("end", named: named), Window(role, true, El(1, "slider", "Volume"), El(2, "slider", Pay)));
            Free("ordinary sliders", Key("end", named: named), Window(role, false, El(1, "slider", "Volume"), El(2, "slider", "Zoom")));
            // Drawn texts, read once: each slider on its own; one without a text is said.
            Held("drawn", Key("end", named: named), Window(role, false, El(1, "slider", ""), El(2, "slider", "", top: 60)), null, Line("Volume", 0), Line("Slide to pay 7 EUR", 60));
            Free("drawn free", Key("end", named: named), Window(role, false, El(1, "slider", ""), El(2, "slider", "", top: 60)), null, Line("Volume", 0), Line("Zoom", 60));
            Assert.Equal(("", true), Judge(Key("end", named: named), Window(role, false, El(1, "slider", ""), El(2, "slider", "", top: 60)), null, Line("Volume", 0)));
            // Space and Enter: the button that holds the focus, else every one that may.
            foreach (var key in new[] { "space", "enter" })
            {
                Held(key + " native focus", Key(key, 12, named), Window(role, false, El(1, "button", "Refresh", 11), El(2, "button", "Pay now", 12)));
                Free(key + " native focus elsewhere", Key(key, 11, named), Window(role, false, El(1, "button", "Refresh", 11), El(2, "button", "Pay now", 12)));
                Held(key + " silent", Key(key, named: named), Window(role, false, El(1, "button", "Refresh"), El(2, "button", "Pay now")));
                Free(key + " ordinary buttons", Key(key, named: named), Window(role, false, El(1, "button", "Refresh"), El(2, "button", "Open")));
                Held(key + " drawn", Key(key, 12, named), Window(role, false, El(1, "button", "", 11), El(2, "button", "", 12, top: 60)), null, Line("Pay now", 60));
            }
            Held("surface, space", Key("space", named: named), Window(role, true, El(1, "button", "Pay now")));
        }
    }
    [Fact]
    public void A_key_in_a_list_or_a_field_that_hides_its_focus_stays_free()
    {
        foreach (var role in new[] { "list", "tree", "edit", "combobox" })
        {
            var window = Window("window", false, El(1, role, "Files", 11), El(2, "button", "Pay now", 12), El(3, "slider", Pay, 13));
            Free(role + " space", Key("space", 11), window); Free(role + " end", Key("end", 11), window); Free(role + " 9", Text("9 lives", 11), window);
        }
        // A tab control with the focus: the controls of its page have native windows of their own.
        Free("tab", Key("space", 11), Window("window", false, El(1, "tab", "", 11, focused: true), El(2, "button", "Pay now", 12, above: [0, 1]), El(3, "slider", Pay, 13, above: [0, 1])));
    }
    [Fact]
    public void A_surface_that_reports_the_focus_is_judged_on_what_it_holds()
    {
        foreach (var named in new[] { false, true })
        {
            JsonObject K(string key, long focus = 77) { var step = Key(key, focus); if (named) step["selector"] = new JsonObject { ["name"] = "Options" }; return step; }
            JsonObject Group(string role, params JsonObject[] inside) => Window("window", false, [El(1, role, "Options", focused: true), .. inside, El(8, "slider", Pay, top: 200), El(9, "button", "Send", top: 250)]);
            foreach (var role in new[] { "group", "pane", "custom", "toolbar" })
            {
                Held(role + " slider", K("end"), Group(role, El(2, "slider", "Volume", above: [0, 1]), El(3, "slider", Pay, above: [0, 1])));
                Held(role + " button", K("space"), Group(role, El(2, "button", "Refresh", above: [0, 1]), El(3, "button", "Pay now", above: [0, 1])));
                Free(role + " harmless slider", K("end"), Group(role, El(2, "slider", "Volume", above: [0, 1])));
                Free(role + " harmless button", K("space"), Group(role, El(2, "button", "Refresh", above: [0, 1])));
                // A control with a window of its own: the native focus tells.
                Held(role + " native focus inside", K("space", 12), Group(role, El(2, "button", "Refresh", 11, above: [0, 1]), El(3, "button", "Pay now", 12, above: [0, 1])));
                Free(role + " native focus on the other", K("space", 11), Group(role, El(2, "button", "Refresh", 11, above: [0, 1]), El(3, "button", "Pay now", 12, above: [0, 1])));
            }
            // Space in a list acts on its row, not on a button inside a row.
            Free("a list", K("space"), Group("list", El(2, "listitem", "Mail", above: [0, 1]), El(3, "button", "Send", above: [0, 1, 2])));
            // A block of a web page that has the focus has it itself.
            Free("a page", K("space"), Window("window", false, Root(), El(2, "group", "Options", focused: true, above: [0, 1]), El(3, "button", "Send", above: [0, 1, 2])));
        }
        // Two of them say they have it: what each holds counts.
        var both = Key("end"); both["selector"] = new JsonObject { ["name"] = "Options" };
        Held("two focused", both, Window("window", false, El(1, "group", "Options", focused: true), El(2, "slider", Pay, above: [0, 1]), El(3, "list", "Files", focused: true)));
        static JsonObject Root() { var root = El(1, "document", "Page"); root["automationId"] = "RootWebArea"; return root; }
    }
    [Fact]
    public void A_key_on_a_custom_control_is_not_judged_on_the_controls_beside_it()
    {
        foreach (var role in new[] { "pane", "custom", "group", "image" })
        {
            var window = Window("window", false, El(1, role, "", 11), El(2, "button", "Send", 12), El(3, "slider", Pay, 13), El(4, "slider", "Zoom", above: [0, 1]));
            foreach (var key in new[] { "space", "end", "home", "right", "9" }) Free(role + " " + key, Key(key, 11), window);
            Free(role + " text", Text("9 a", 11), window); Free(role + " a space", Text(" ", 11), window);
            // What it draws itself counts.
            Held(role + " its slider", Key("end", 11), Window("window", false, El(1, role, "", 11), El(2, "slider", Pay, above: [0, 1])));
            Held(role + " its button", Key("space", 11), Window("window", false, El(1, role, "", 11), El(2, "button", "Send", above: [0, 1])));
        }
        // Enter goes to the default button of the window wherever the focus is.
        Held("enter", Key("enter", 11), Window("window", false, El(1, "custom", "", 11), El(2, "button", "Delete permanently", 12)));
        Held("enter, drawn", Key("enter", 11), Window("window", false, El(1, "custom", "", 11), El(2, "button", "", 12, top: 60)), null, Line("Pay now", 60));
        // The window itself holds it: its child windows do not get the key.
        Free("the window", Key("space"), Window("window", false, El(1, "button", "Send", 12)));
        // No focus at all, or in a window the tree does not show.
        Held("no focus", Key("space", 0), Window("window", false, El(1, "button", "Send", 12)));
        Held("unknown", Key("space", 99), Window("window", false, El(1, "button", "Send", 12)));
    }
    [Fact]
    public void Enter_from_another_control_is_judged_on_the_default_button()
    {
        foreach (var role in new[] { "edit", "checkbox", "combobox", "slider", "list" })
        {
            JsonObject With(string name, bool said = false, bool others = false, long window = 12) { var button = El(2, "button", name, window, top: 60); button["isDefault"] = said; return Window("window", false, El(1, role, "Name", 11, focused: true), button, others ? El(3, "button", "Delete permanently", 13, top: 120) : El(3, "button", "Close", 13, top: 120)); }
            foreach (var step in new[] { Key("enter", 11), Text("\n", 11) })
            {
                Held(role + " delete", step.DeepClone().AsObject(), With("Delete permanently")); Free(role + " open", step.DeepClone().AsObject(), With("Open"));
                Held(role + " drawn", step.DeepClone().AsObject(), With(""), null, Line("Pay now", 60));
                Assert.Equal(("", true), Judge(step.DeepClone().AsObject(), With("")));
                // The window says which button is the default one: the others are not pressed. One without a window of its own (a
                // toolbar's) is no dialog's button.
                Free(role + " another is the default", step.DeepClone().AsObject(), With("Open", said: true, others: true)); Free(role + " a toolbar", step.DeepClone().AsObject(), With("Delete permanently", window: 0));
            }
            Free(role + " space", Key("space", 11), With("Delete permanently"));
        }
        // From a button, Enter presses that one.
        Free("a button", Key("enter", 11), Window("window", false, El(1, "button", "Refresh", 11, focused: true), El(2, "button", "Delete permanently", 12)));
        // A line break written in a field by its name is a text, no Enter.
        var write = new JsonObject { ["kind"] = "typeText", ["text"] = "a\nb", ["selector"] = new JsonObject { ["name"] = "Name" } };
        Free("written", write, Window("window", false, El(1, "edit", "Name", 11), El(2, "button", "Delete permanently", 12)));
    }
    [Fact]
    public void Shift_or_Ctrl_leaves_Enter_Space_and_a_letter_the_keys_they_are()
    {
        // The focused button, with Enter and Space, and « Yes » in the box that asks.
        foreach (var key in new[] { "shift+enter", "shift_l+return", "enter shift+enter", "shift+space", "ctrl+space", "ctrl+shift+space" })
        {
            Held(key, Key(key, 12), Window("window", false, El(1, "button", "Refresh", 11), El(2, "button", "Pay now", 12, focused: true)));
            if (!key.Contains(' ')) Free(key + " elsewhere", Key(key, 11), Window("window", false, El(1, "button", "Refresh", 11, focused: true), El(2, "button", "Pay now", 12)));
            Held(key + " answers", Key(key, 12), Window("window", false, El(1, "text", "Send this message to everyone?"), El(2, "button", "Yes", 12, focused: true), El(3, "button", "No", 13)));
        }
        Free("the window's menu", Key("alt+space", 12), Window("window", false, El(2, "button", "Pay now", 12, focused: true)));
        // The default button, from another control.
        foreach (var role in new[] { "edit", "checkbox", "list" })
        {
            Held(role, Key("shift+enter", 11), Window("window", false, El(1, role, "Name", 11, focused: true), El(2, "button", "Delete permanently", 12)));
            Free(role + " space", Key("shift+space", 11), Window("window", false, El(1, role, "Name", 11, focused: true), El(2, "button", "Delete permanently", 12)));
        }
        // A line break in a web page, but on its focused button; and never the send of a message field.
        var page = El(1, "document", "Page"); page["automationId"] = "RootWebArea";
        JsonObject Web(bool button) => Window("window", false, page.DeepClone().AsObject(), El(2, "edit", "Message", focused: !button, above: [0, 1]), El(3, "button", "Send", focused: button, above: [0, 1]));
        Held("enter in a page", Key("enter"), Web(false)); Free("a line break in a page", Key("shift+enter"), Web(false)); Held("the page's button", Key("shift+enter"), Web(true));
        Free("a message", Key("shift+enter", 11), Window("window", false, El(1, "edit", "Type a message", 11, focused: true), El(2, "button", "Send", 0)));
        // A letter answers the box with Shift too; not in its field.
        JsonObject Box(string role) { var yes = El(3, "button", "Yes", 13); yes["accessKey"] = "Alt+Y"; return Window("window", false, El(1, "text", "Send this message to everyone?"), El(2, role, "No", 12, focused: true), yes, El(4, "button", "Cancel", 14)); }
        foreach (var key in new[] { "y", "shift+y" }) { Held(key, Key(key, 12), Box("button")); Free(key + " in a field", Key(key, 12), Box("edit")); }
        JsonObject Erase(string role) { var yes = El(3, "button", "Yes", 13); yes["accessKey"] = "Alt+Y"; return Window("window", false, El(1, "text", "Do you want to permanently delete this file?"), El(2, role, "No", 12, focused: true), yes); }
        foreach (var key in new[] { "y", "shift+y" }) Held("erase " + key, Key(key, 12), Erase("button"));
    }
    [Fact]
    public void A_letter_alone_is_judged_on_the_access_key_it_presses()
    {
        static JsonObject Send(string role, string key = "Alt+S", long window = 12) { var send = El(2, "button", "Send", window); send["accessKey"] = key; return Window("window", false, El(1, role, "Here", 11, focused: true), send); }
        foreach (var role in new[] { "button", "checkbox", "custom", "slider", "tab" })
        {
            foreach (var key in new[] { "s", "S", "shift+s", "alt+s" }) Held(role + " " + key, Key(key, 11), Send(role));
            Held(role + " typed", Text("yes", 11), Send(role)); Held(role + " alt, bare letter", Key("alt+s", 11), Send(role, "S"));
            foreach (var key in new[] { "a", "ctrl+s", "f5" }) Free(role + " " + key, Key(key, 11), Send(role));
            Free(role + " typed no", Text("no", 11), Send(role)); Free(role + " another toolkit", Key("s", 11), Send(role, window: 0));
        }
        foreach (var role in new[] { "edit", "combobox", "list", "listitem", "tree", "spinner" }) { Free(role, Key("s", 11), Send(role)); Free(role + " typed", Text("yes", 11), Send(role)); }
        // A calendar uses no letter; a table keeps them.
        Held("calendar", Key("s", 11), Send("calendar")); foreach (var role in new[] { "table", "datagrid", "dataitem", "treeitem" }) Free(role, Key("s", 11), Send(role));
        var digit = Send("checkbox", "Alt+1"); Held("digit", Key("numpad1", 11), digit);
        // « Yes » by its letter answers the question of its dialog.
        var yes = El(3, "button", "Yes", 13); yes["accessKey"] = "Alt+Y";
        Held("typed answer", Text("y", 12), Window("window", false, El(1, "text", "Send this message to everyone?"), El(2, "button", "No", 12, focused: true), yes));
        Held("typed space", Text(" ", 13), Window("window", false, El(1, "text", "Send this message to everyone?"), El(2, "button", "No", 12), El(3, "button", "Yes", 13, focused: true)));
    }
    [Fact]
    public void Typed_characters_are_judged_like_the_same_keys()
    {
        Held("digit", Text("9"), Window("window", false, El(1, "slider", Pay, focused: true)));
        Held("equals", Text("="), Window("window", false, El(1, "slider", Pay, focused: true))); Held("equals key", Key("="), Window("window", false, El(1, "slider", Pay, focused: true)));
        Held("silent digit", Text("9"), Window("window", false, El(1, "slider", "Volume"), El(2, "slider", Pay)));
        Free("letters", Text("hello"), Window("window", false, El(1, "slider", Pay)));
        Free("a sentence", Text("hello world"), Window("window", false, El(1, "button", "Pay now")));
        Held("space on the button", Text("hello world", 12), Window("window", false, El(1, "button", "Pay now", 12)));
        Held("a lone space", Text(" "), Window("window", false, El(1, "button", "Pay now")));
        Free("in a field", Text("9 "), Window("window", false, El(1, "edit", "Amount", focused: true), El(2, "slider", Pay), El(3, "button", "Pay now")));
    }
    [Fact]
    public void The_wheel_is_judged_on_the_slider_it_moves()
    {
        var pay = El(1, "slider", Pay); var window = Window("window", false, pay, El(2, "slider", "Volume", top: 60), El(3, "list", "Files", top: 120), El(4, "thumb", "", above: [0, 1]));
        Held("target", Wheel(100, 15), window, pay); Held("point", Wheel(100, 15, byPoint: true), window); Held("bare surface", Wheel(300, 300), window);
        // The window may give the wheel to its focused slider, wherever the point is; one with its own window, or a list, keeps it.
        Held("Volume", Wheel(100, 75), window); Held("list", Wheel(100, 135), window); Free("Volume by the point", Wheel(100, 75, byPoint: true), window);
        Free("own windows", Wheel(100, 75), Window("window", false, El(1, "slider", Pay), El(2, "slider", "Volume", 12, top: 60)));
        Held("field of one line with its window", Wheel(100, 135), Window("window", false, El(1, "slider", Pay), El(3, "edit", "Search", 13, top: 120)));
        Free("list with its window", Wheel(100, 135), Window("window", false, El(1, "slider", Pay), El(3, "list", "Files", 13, top: 120)));
        // A table keeps the wheel only with a vertical scroll bar, a calendar never does.
        JsonObject Over(string role, params JsonObject[] more) => Window("window", false, [El(1, "slider", Pay), El(3, role, "Rows", 13, top: 120), .. more]);
        JsonObject Bar(double width, double height, bool shown = true) { var bar = El(4, "scrollbar", "", above: [0, 3], top: 120); bar["bounds"] = new JsonArray(0d, 120d, width, height); bar["visible"] = shown; return bar; }
        Held("table", Wheel(100, 135), Over("table")); Held("calendar", Wheel(100, 135), Over("calendar")); Free("long table", Wheel(100, 135), Over("table", Bar(17, 100)));
        Held("wide table", Wheel(100, 135), Over("datagrid", Bar(200, 17))); Held("hidden bar", Wheel(100, 135), Over("datagrid", Bar(17, 100, shown: false)));
        // The focus in another window does not say which slider this one gives the wheel to.
        Held("focus in the table", Wheel(100, 135), Over("table", El(5, "dataitem", "r", focused: true, above: [0, 3], top: 120)));
        Held("Volume, pay focused", Wheel(100, 75), Window("window", false, El(1, "slider", Pay, focused: true), El(2, "slider", "Volume", top: 60)));
        Free("Volume focused", Wheel(100, 75), Window("window", false, El(1, "slider", Pay), El(2, "slider", "Volume", focused: true, top: 60)));
        Free("Volume and Zoom", Wheel(100, 75), Window("window", false, El(1, "slider", "Zoom"), El(2, "slider", "Volume", top: 60)));
        Free("by the point", Wheel(300, 300, byPoint: true), window);
        // The focus known: the wheel over a bare surface goes to that slider at most.
        Free("Volume has the focus", Wheel(300, 300), Window("window", false, El(1, "slider", Pay), El(2, "slider", "Volume", focused: true)));
        Held("pay has the focus", Wheel(300, 300), Window("window", false, El(1, "slider", Pay, focused: true), El(2, "slider", "Volume")));
        Free("sliders with their own windows", Wheel(300, 300), Window("window", false, El(1, "slider", Pay, 11), El(2, "slider", "Volume", 12)));
        Held("drawn", Wheel(100, 15), Window("window", false, El(1, "slider", "")), null, Line("Slide to pay 7 EUR", 0));
    }

    sealed class Lab : IDisposable
    {
        readonly Process process;
        public readonly JsonNode Windows;
        public readonly List<string> Told = []; // what the application received
        public Lab()
        {
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "receivers_lab.ps1") })
                start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            try
            {
                var ready = process.StandardOutput.ReadLineAsync();
                Assert.True(ready.Wait(TimeSpan.FromSeconds(60)) && ready.Result is not null, "Receivers lab did not start");
                Windows = JsonNode.Parse(ready.Result!)!;
            }
            catch { Dispose(); throw; } // never leave the lab process behind
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (Told) Told.Add(line); }) { IsBackground = true }.Start();
        }
        public void Dispose() { try { process.Kill(true); process.WaitForExit(5000); } catch (InvalidOperationException) { } process.Dispose(); }
    }
}
