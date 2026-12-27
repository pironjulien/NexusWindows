// A click or a drag at a point of a window that publishes nothing there is judged on the text drawn at that point (audit of
// 23/12/2026: « Send » clicked by its coordinates in a self-drawn window went out without the user's yes).
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class PointTextTests
{
    static PointTextTests() => GardeFous.EnsureDefaultPolicy();

    static JsonObject Element(int index, string role, string name, double x = 0, double y = 0, double w = 500, double h = 400) => new()
    {
        ["index"] = index, ["role"] = role, ["name"] = name, ["visible"] = true, ["bounds"] = new JsonArray(x, y, w, h), ["ancestors"] = index == 0 ? [] : new JsonArray(0), ["depth"] = index == 0 ? 0 : 1,
    };
    // An element inside others, from the outermost (the window is implied); a row and a tab can be selected, a box ticked.
    static JsonObject In(JsonObject element, params int[] containers)
    {
        element["ancestors"] = new JsonArray([0, .. containers.Select(i => (JsonNode)i)]); element["depth"] = containers.Length + 1;
        return element;
    }
    static JsonObject With(JsonObject element, string field, bool value) { element[field] = value; return element; }
    static JsonObject Window(params JsonObject[] more) => new() { ["frame"] = new JsonObject { ["left"] = 0, ["top"] = 0, ["width"] = 500, ["height"] = 400 }, ["elements"] = new JsonArray([Element(0, "window", "App"), .. more.Select(e => e.DeepClone())]) };
    // A line of OCR: its words, (text, left, width), at a height of 14.
    static JsonObject Line(int top, params (string Text, int Left, int Width)[] words) => new()
    {
        ["text"] = string.Join(" ", words.Select(w => w.Text)), ["left"] = words[0].Left, ["top"] = top, ["width"] = words[^1].Left + words[^1].Width - words[0].Left, ["height"] = 14,
        ["words"] = new JsonArray([.. words.Select(w => (JsonNode)new JsonObject { ["text"] = w.Text, ["left"] = w.Left, ["top"] = top, ["width"] = w.Width, ["height"] = 14 })]),
    };
    // Whether the gesture needed a reading of the window; throws when it is held. An element aimed at gets the click at its center.
    static bool Judge(JsonObject window, JsonArray lines, int x, int y, string kind = "click", bool confirm = false, JsonObject? target = null)
    {
        var step = new JsonObject { ["kind"] = kind, ["confirm"] = confirm }; var read = false;
        McpServer.JudgePressed(step, window, target, x, y, () => { read = true; return lines; });
        McpServer.CheckGestureForTest(new McpServer.SessionState("claude") { BoundWindow = (0, "", "", 0) }, step, window, target ?? McpServer.HitsAt(window, x, y).OrderByDescending(e => e["depth"]!.GetValue<int>()).First(), "App");
        return read;
    }
    static void Held(JsonObject window, JsonArray lines, int x, int y, string kind = "click", bool confirm = false, JsonObject? target = null) =>
        Assert.Throws<McpServer.NativeConfirmationException>(() => Judge(window, lines, x, y, kind, confirm, target));

    // One line of OCR over two buttons, a title above.
    static JsonArray Buttons(string left, string right) => [Line(20, ("Draft", 20, 40), ("ready", 64, 40)), Line(200, (left, 100, 50), (right, 300, 40))];

    [Fact]
    public void The_text_drawn_at_the_point_is_judged_like_a_button()
    {
        foreach (var kind in new[] { "click", "drag" }) Held(Window(), Buttons("Cancel", "Send"), 320, 207, kind);
        Held(Window(), Buttons("Annuler", "Payer"), 285, 190); // in the button's padding
        Held(Window(), Buttons("Cancel", "Send"), 320, 207, confirm: true); // an outward action also needs its accord
        Held(Window(), Buttons("Cancel", "Uninstall"), 320, 207);
        Judge(Window(), Buttons("Cancel", "Uninstall"), 320, 207, confirm: true);
        Judge(Window(), Buttons("Cancel", "Send"), 125, 207); // the other button of the same OCR line
        Judge(Window(), Buttons("Cancel", "Send"), 320, 320); // a drawing far from any text
    }

    // A capture may catch a window half repainted: « Slide to pay » read as no text and the gesture went out.
    [Fact]
    public void A_label_missing_from_the_first_reading_is_looked_for_in_a_second_one()
    {
        var reads = 0;
        void Judged(string kind, JsonObject? pressed, params JsonArray[] readings)
        {
            reads = 0;
            var window = pressed == null ? Window() : Window(pressed);
            var step = new JsonObject { ["kind"] = kind }; if (kind == "key") step["key"] = "end";
            var target = kind == "key" ? null : pressed;
            JsonArray Next() => (JsonArray)readings[Math.Min(reads++, readings.Length - 1)].DeepClone();
            if (kind == "key") McpServer.JudgeReceivers(step, window, null, null, Next);
            else McpServer.JudgePressed(step, window, target, 320, 207, Next);
            McpServer.CheckGestureForTest(new McpServer.SessionState("claude") { BoundWindow = (0, "", "", 0) }, step, window, target ?? window["elements"]!.AsArray()[^1]!.AsObject(), "App");
        }
        var slider = With(Element(1, "slider", "", 280, 190, 160, 40), "focused", true);
        var button = Element(1, "button", "", 280, 190, 160, 40);
        JsonArray Drawn(string first, string second) => [Line(203, (first, 290, 60), (second, 354, 60))];
        foreach (var (kind, pressed) in new (string, JsonObject?)[] { ("drag", slider), ("setValue", slider), ("click", slider), ("key", slider), ("click", button), ("drag", null), ("click", null) })
        {
            var (first, second) = pressed == slider ? ("Slide to", "pay") : ("Pay", "now");
            Assert.True(Record.Exception(() => Judged(kind, pressed, [], Drawn(first, second))) is McpServer.NativeConfirmationException, $"{kind} on {pressed?["role"]}");
            Assert.Equal(2, reads);
            Judged(kind, pressed, Drawn("Volume", "level")); // a text at once: one reading, no wait
            Assert.Equal(1, reads);
            Judged(kind, pressed, new JsonArray()); // an icon or a drawing: a second reading, no more
            Assert.Equal(2, reads);
        }
        Judged("click", Element(1, "button", "Close", 280, 190, 160, 40), Drawn("Pay", "now")); // its name tells: no reading
        Assert.Equal(0, reads);
    }

    [Fact]
    public void A_yes_drawn_under_a_question_is_judged_on_it_even_when_its_own_text_cannot_be_read()
    {
        JsonArray Asks(string first, string second) => [Line(20, (first, 20, 200)), Line(40, (second, 20, 200)), Line(200, ("Yes", 100, 30), ("No", 300, 30))];
        foreach (var asks in new[] { Asks("Permanently delete", "this file?"), Asks("Send this message", "to everyone?") })
        {
            Held(Window(), asks, 115, 207);
            Judge(Window(), asks, 315, 207);
            Held(Window(), asks, 210, 320);
        }
        Judge(Window(), Asks("Save this file", "before closing?"), 210, 320);
    }

    [Fact]
    public void Only_a_point_nothing_published_explains_is_read()
    {
        foreach (var role in new[] { "window", "pane", "group", "custom", "image", "list", "unknown", "tab" }) Assert.False(McpServer.TellsWhatItIs(Element(1, role, "Canvas")), role);
        foreach (var role in new[] { "button", "link", "menuitem", "listitem", "text", "checkbox" })
        {
            Assert.True(McpServer.TellsWhatItIs(Element(1, role, "Save")), role);
            Assert.False(McpServer.TellsWhatItIs(Element(1, role, "")), role); // an unnamed button tells nothing
        }
        Assert.True(McpServer.TellsWhatItIs(Element(1, "edit", "")));
        // A page without an id of its own (Firefox) or a PDF is a surface; only a text proven editable is an editor.
        var page = Element(1, "document", "Board"); Assert.False(McpServer.TellsWhatItIs(page));
        page["editable"] = true; Assert.True(McpServer.TellsWhatItIs(page));
        page["automationId"] = "RootWebArea"; Assert.False(McpServer.TellsWhatItIs(page));
        var hidden = Element(1, "button", "Save"); hidden["visible"] = false; Assert.False(McpServer.TellsWhatItIs(hidden));
        // The text of a published button beside the point is that button's.
        Judge(Window(Element(1, "button", "Send", 290, 190, 60, 34)), Buttons("Cancel", "Send"), 280, 207);
    }

    // What is pressed is the deepest control at the point or aimed at, and only its own label counts: its name, else the
    // published text it contains, else the text drawn in it. The three tests below were red before that rule (23/12/2026).
    [Theory, InlineData("button"), InlineData("splitbutton"), InlineData("link"), InlineData("menuitem"), InlineData("custom")]
    public void A_control_without_a_name_is_judged_on_the_published_text_it_contains_wherever_the_point_falls_in_it(string role)
    {
        JsonObject Tile(string text) => Window(With(Element(1, role, "", 100, 100, 160, 120), "invoke", true), In(Element(2, "image", "", 150, 110, 40, 40), 1), In(Element(3, "text", text, 160, 195, 40, 14), 1));
        foreach (var (x, y) in new[] { (170, 130), (105, 105), (180, 200) }) Held(Tile("Send"), Buttons("", ""), x, y); // its icon, its margin, its text
        Held(Tile("Send"), [], 0, 0, target: Tile("Send")["elements"]![1]!.AsObject()); // by its number
        Assert.False(Judge(Tile("Open"), [], 170, 130));
        // Under « Permanently delete this file? », its text answers: « Cancel » goes, « Yes » does not.
        JsonObject Asks(string text) { var window = Tile(text); foreach (var more in new[] { Element(4, "text", "Permanently delete this file?", 20, 20, 300, 14), Element(5, "button", "Help", 400, 300, 60, 30) }) window["elements"]!.AsArray().Add(more); return window; }
        if (role != "button") return;
        Held(Asks("Yes"), [], 170, 130);
        Judge(Asks("Cancel"), [], 170, 130);
    }

    [Theory, InlineData("tab"), InlineData("listitem"), InlineData("treeitem"), InlineData("dataitem"), InlineData("group"), InlineData("custom")]
    public void The_name_of_a_container_never_explains_the_unnamed_control_it_holds(string container)
    {
        // Its rectangle around the button (a row), or elsewhere (a WPF tab, whose rectangle is its header).
        foreach (var bounds in new[] { (X: 0, Y: 150, W: 500, H: 100), (X: 0, Y: 0, W: 60, H: 20) })
        {
            var box = With(Element(1, container, "General", bounds.X, bounds.Y, bounds.W, bounds.H), "selected", true);
            var send = In(Element(2, "button", "", 290, 190, 60, 34), 1); var window = Window(box, send);
            Held(window, Buttons("Cancel", "Send"), 295, 195);
            Held(window, Buttons("Cancel", "Send"), 0, 0, target: send);
            Assert.True(Judge(window, Buttons("Send", "Open"), 295, 195)); // the neighbour's text is not its own
            Held(Window(box, send, In(Element(3, "text", "Send", 300, 200, 40, 14), 1, 2)), [], 295, 195);
        }
    }

    // The check of 23/12/2026: a dialog drawn in the same window lies over a deeper page, and the tree does not say which is on top.
    [Fact]
    public void A_button_laid_over_deeper_content_is_judged_too()
    {
        var send = Element(1, "button", "Send", 100, 100, 80, 30);
        foreach (var (role, name) in new[] { ("text", "Hello"), ("group", ""), ("button", "News"), ("link", "News") })
        {
            JsonObject Over(JsonObject top) => Window(top, Element(2, "pane", ""), In(Element(3, "pane", ""), 2), In(Element(4, role, name, 90, 90, 200, 60), 2, 3));
            Held(Over(send), [], 110, 110);
            Judge(Over(Element(1, "button", "Close", 100, 100, 80, 30)), [], 110, 110);
            Judge(Over(send), [], 250, 140); // beside the button
        }
    }

    // A clickable group (a web page's « div ») is the button, not the row that holds it.
    [Theory, InlineData("listitem"), InlineData("dataitem"), InlineData("treeitem")]
    public void A_group_shaped_like_a_button_is_judged_before_the_row_that_holds_it(string row)
    {
        JsonObject Row(string label) => Window(With(Element(1, row, "Bob", 0, 150, 500, 100), "selected", false),
            With(In(Element(2, "group", "", 290, 190, 90, 34), 1), "invoke", true), In(Element(3, "text", label, 315, 200, 40, 14), 1, 2));
        Held(Row("Send"), [], 295, 195);
        Held(Row("Send"), [], 0, 0, target: Row("Send")["elements"]![2]!.AsObject());
        Assert.False(Judge(Row("Open"), [], 295, 195));
        Assert.False(Judge(Row("How to send the photos of the trip to everyone"), [], 295, 195)); // a sentence, not a command
        Assert.False(Judge(Row("Send"), [], 20, 160)); // the row itself
    }

    [Fact]
    public void An_element_that_is_no_control_is_judged_on_the_one_its_center_presses()
    {
        var group = Element(1, "group", "", 100, 100, 200, 60);
        Held(Window(group, In(Element(2, "button", "Send", 150, 110, 100, 40), 1)), [], 0, 0, target: group);
        Held(Window(group, In(Element(2, "text", "Send", 180, 120, 40, 14), 1)), [], 0, 0, target: group);
        Assert.False(Judge(Window(group, In(Element(2, "button", "Save", 150, 110, 100, 40), 1)), [], 0, 0, target: group));
        Judge(Window(group, In(Element(2, "button", "Send", 101, 101, 30, 20), 1)), Buttons("", ""), 0, 0, target: group); // not at its center
        // A clickable group shaped like a button is one; a page's large clickable wrapper is not.
        With(group, "invoke", true); group["bounds"] = new JsonArray(100.0, 100.0, 200.0, 30.0);
        Held(Window(group, In(Element(2, "text", "Send", 180, 108, 40, 14), 1)), [], 105, 105);
        group["bounds"] = new JsonArray(0.0, 0.0, 500.0, 400.0);
        Judge(Window(group, In(Element(2, "text", "Send", 180, 108, 40, 14), 1)), [], 175, 105);
    }

    [Fact]
    public void A_key_on_an_unnamed_button_is_judged_on_the_published_text_it_contains()
    {
        static void Press(string key, string text, string focused, bool dialog = false)
        {
            var window = Window(With(With(Element(1, "button", "", 100, 100, 160, 50), "focused", focused == "button"), "isDefault", true), In(Element(2, "text", text, 160, 118, 40, 14), 1),
                With(Element(3, "edit", "Title", 100, 200, 160, 20), "focused", focused == "field"));
            if (dialog) foreach (var more in new[] { Element(4, "text", "Send this message to everyone?", 20, 20, 300, 14), Element(5, "button", "Help", 400, 300, 60, 30) }) window["elements"]!.AsArray().Add(more);
            McpServer.CheckGestureForTest(new McpServer.SessionState("claude") { BoundWindow = (0, "", "", 0) }, new JsonObject { ["kind"] = "key", ["key"] = key }, window, "App");
        }
        foreach (var (key, focused) in new[] { ("enter", "button"), ("space", "button"), ("enter", "field") })
        {
            Assert.Throws<McpServer.NativeConfirmationException>(() => Press(key, "Send", focused));
            Assert.Throws<McpServer.NativeConfirmationException>(() => Press(key, "Yes", focused, dialog: true));
            Press(key, "Open", focused); Press(key, "Cancel", focused, dialog: true);
        }
        Press("space", "Send", "field"); // a space typed in the field
    }

    // The everyday gestures: neither a reading by OCR, nor a refusal.
    [Fact]
    public void An_ordinary_gesture_costs_no_reading()
    {
        var row = With(Element(1, "listitem", "Bob: please send me the file", 0, 100, 500, 40), "selected", false);
        var window = Window(row, In(Element(2, "text", "Bob", 10, 110, 40, 14), 1), In(Element(3, "button", "", 460, 105, 30, 30), 1), In(Element(4, "button", "Archive", 400, 105, 50, 30), 1),
            Element(5, "button", "Save", 10, 200, 90, 30), In(Element(6, "image", "", 15, 205, 20, 20), 5), In(Element(7, "text", "Save", 40, 208, 40, 14), 5),
            With(Element(8, "checkbox", "Send usage data", 10, 250, 200, 20), "checked", false),
            With(Element(9, "tab", "Send", 10, 10, 60, 20), "selected", false), In(Element(10, "image", "", 12, 12, 10, 10), 9),
            Element(11, "scrollbar", "", 480, 200, 20, 200), In(Element(12, "button", "", 480, 200, 20, 20), 11), Element(13, "edit", "", 200, 300, 100, 20),
            With(Element(14, "listitem", "", 0, 330, 400, 40), "selected", false), In(Element(15, "text", "Bob", 10, 335, 40, 14), 14), In(Element(16, "text", "Call 12:30, see you there", 200, 335, 150, 14), 14));
        // A named row outside its buttons, its text, its named button; the icon, the text and the margin of a named button; a box;
        // a tab icon; the arrow of a scroll bar; a field; a row that publishes only its texts.
        foreach (var (x, y) in new[] { (200, 120), (20, 115), (420, 120), (20, 215), (50, 212), (95, 225), (100, 260), (490, 210), (250, 310), (100, 360) })
            Assert.False(Judge(window, Buttons("Send", "Send"), x, y), $"{x},{y}");
        foreach (var index in new[] { 1, 2, 4, 5, 6, 7, 8, 12, 13, 14 }) Assert.False(Judge(window, Buttons("Send", "Send"), 0, 0, target: window["elements"]![index]!.AsObject()), $"[{index}]");
        Assert.True(Judge(window, Buttons("", ""), 475, 120)); // the unnamed button of that row, the only one that needs it
    }

    [Fact]
    public void A_box_is_a_setting_and_a_text_the_look_read_is_not_read_again()
    {
        static bool Reads(JsonObject step, JsonObject target)
        {
            var read = false; McpServer.JudgePressed(step, Window(target), target, 0, 0, () => { read = true; return []; });
            return read;
        }
        var unnamed = Element(1, "button", "");
        Assert.True(Reads(new JsonObject { ["kind"] = "click" }, unnamed));
        Assert.True(Reads(new JsonObject { ["kind"] = "click" }, Element(1, "button", "\uE724"))); // the glyph of an icon font says nothing
        Assert.False(Reads(new JsonObject { ["kind"] = "typeText" }, unnamed));
        Assert.False(Reads(new JsonObject { ["kind"] = "click", ["ocrTarget"] = new JsonObject() }, unnamed));
        var box = With(Element(1, "checkbox", ""), "checked", false);
        Assert.True(Reads(new JsonObject { ["kind"] = "click" }, box));
        Assert.False(Reads(new JsonObject { ["kind"] = "click", ["expect"] = new JsonObject { ["field"] = "checked", ["equals"] = true } }, box));
    }

    [Fact]
    public void An_unnamed_button_is_judged_on_the_text_inside_it()
    {
        var send = Element(1, "button", "", 290, 190, 60, 34); var wide = Element(1, "button", "", 290, 190, 400, 34); var icon = Element(1, "button", "", 350, 190, 34, 34);
        Held(Window(send), Buttons("Cancel", "Send"), 320, 207, target: send);
        Held(Window(wide), Buttons("Cancel", "Send"), 490, 207, target: wide); // its text far on the left
        Judge(Window(icon), Buttons("Cancel", "Send"), 367, 207, target: icon); // the neighbour's text is not its own
        Held(Window(wide, Element(2, "text", "Send", 300, 200, 40, 14)), Buttons("Cancel", "Send"), 480, 207); // a text laid over it is
        // All of it, in reading order, as its name would be: a line far from the point counts in a tall button.
        var tall = Element(1, "button", "", 90, 10, 300, 220);
        Held(Window(tall), Buttons("Cancel", "Send"), 110, 120);
    }

    [Fact]
    public void A_sentence_drawn_at_the_point_is_not_a_button()
    {
        JsonArray Row(string text) => [Line(200, [.. text.Split(' ').Select((word, i) => (word, 20 + 50 * i, 45))])];
        Judge(Window(), Row("Bob asked me to send him the file before noon"), 60, 207);
        Judge(Window(), Row("How to send a file"), 60, 207);
        foreach (var held in new[] { "Send", "Review and send", "Yes, send it", "Pay $49.99 now and start your subscription for one year" }) Held(Window(), Row(held), 60, 207);
    }

    [Fact]
    public void A_point_without_text_says_that_nothing_was_judged()
    {
        var step = new JsonObject { ["kind"] = "click" }; var result = new JsonObject { ["status"] = "sent-unconfirmed", ["message"] = "Input sent." };
        McpServer.JudgePressed(step, Window(), null, 320, 320, () => Buttons("Cancel", "Send"));
        McpServer.NoteUnjudgedPoint(result, step);
        Assert.Equal("Input sent. " + McpServer.UnjudgedPointNote, result["message"]!.GetValue<string>());
        result["message"] = "Input sent."; McpServer.JudgePressed(step, Window(), null, 125, 207, () => Buttons("Cancel", "Send"));
        McpServer.NoteUnjudgedPoint(result, step);
        Assert.Equal("Input sent.", result["message"]!.GetValue<string>());
    }

    // Its windows are off-screen and never activated.
    sealed class Lab : IDisposable
    {
        readonly Process process;
        readonly List<string> received = [];
        public readonly long Main, Published, Wpf, Asks;
        public readonly McpStdioTests.Server Server;
        public Lab()
        {
            Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live window and OCR: run on a desktop (test.ps1).");
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "drawn_dialog_lab.ps1") }) start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            try
            {
                var ready = process.StandardOutput.ReadLineAsync();
                Assert.True(ready.Wait(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken) && ready.Result is not null, "Drawn dialog lab did not start");
                var windows = JsonNode.Parse(ready.Result!)!; Main = windows["main"]!.GetValue<long>(); Published = windows["published"]!.GetValue<long>(); Wpf = windows["wpf"]!.GetValue<long>(); Asks = windows["asks"]!.GetValue<long>();
                new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (received) received.Add(line); }) { IsBackground = true }.Start();
                Server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
                Server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "point-text-test", version = "1" } });
            }
            catch { process.Kill(true); process.Dispose(); throw; }
        }
        public int Received() { Thread.Sleep(400); lock (received) return received.Count; }
        public JsonObject Look(long window) => SelfTest.Data(Server.Rpc("tools/call", new { name = "look", arguments = new { window, show = "both", format = "json", detail = "full" } }));
        public JsonObject Act(long window, JsonObject look, string kind, string target) => SelfTest.Data(Server.Rpc("tools/call", new { name = "act",
            arguments = new { window, observation = look["observation"]!.GetValue<string>(), then = "none", steps = new object[] { new { kind, target, fallback = false } } } }));
        public void Dispose() { Server.Dispose(); try { process.Kill(true); } catch (InvalidOperationException) { } process.Dispose(); }
    }

    // The whole path, on a real window that paints its buttons itself.
    [Fact]
    public void A_drawn_send_button_clicked_by_its_coordinates_waits_for_the_user()
    {
        Assert.SkipWhen(DisplayState.IsOff(), "Screens asleep: the lab's drawing has no pixels to read back by OCR; run while the screens are on.");
        using var lab = new Lab();
        JsonObject Act(string at, string kind = "click")
        {
            var look = lab.Look(lab.Main);
            Assert.SkipWhen(look["ocr"]?["missing"]?.GetValue<bool>() == true, "No OCR language in this Windows.");
            Assert.DoesNotContain(look["elements"]!.AsArray(), e => e!["name"]?.GetValue<string>() == "Send" && e["ocr"]?.GetValue<bool>() != true);
            // The middle of each drawing, in the lab's own 500 x 360 window, which has no border.
            var (x, y) = at switch { "Send" => (340, 145), "Cancel" => (140, 145), _ => (440, 320) };
            var image = look["capture"]!; double wide = image["width"]!.GetValue<double>(), high = image["height"]!.GetValue<double>();
            return lab.Act(lab.Main, look, kind, FormattableString.Invariant($"{x * wide / 500},{y * high / 360}"));
        }
        foreach (var kind in new[] { "click", "double_click", "right_click" })
        {
            var held = Act("Send", kind);
            Assert.Contains("Send", held.ToJsonString(), StringComparison.Ordinal);
            Assert.Contains("accord", held.ToJsonString(), StringComparison.Ordinal);
        }
        Assert.Equal(0, lab.Received());
        Assert.DoesNotContain("accord", Act("Cancel").ToJsonString(), StringComparison.Ordinal);
        Assert.Equal(1, lab.Received());
        Assert.Contains(McpServer.UnjudgedPointNote, Act("nothing").ToJsonString(), StringComparison.Ordinal);
        Assert.Equal(2, lab.Received());
    }

    // A published button without a name, « Send » painted on it, aimed at by its number.
    [Fact]
    public void An_unnamed_button_clicked_by_its_number_waits_for_the_user_and_only_an_editable_document_is_an_editor()
    {
        using var lab = new Lab();
        var look = lab.Look(lab.Published);
        var elements = look["elements"]!.AsArray().OfType<JsonObject>().ToList();
        var button = Assert.Single(elements, e => e["role"]?.GetValue<string>() == "button");
        Assert.Equal("", button["name"]?.GetValue<string>() ?? "");
        var documents = elements.Where(e => e["role"]?.GetValue<string>() == "document").ToList();
        Assert.Equal([true, false], documents.OrderBy(e => e["bounds"]![1]!.GetValue<double>()).Select(e => e["editable"]?.GetValue<bool>() == true));
        Assert.SkipWhen(look["ocr"]?["missing"]?.GetValue<bool>() == true, "No OCR language in this Windows.");
        var held = lab.Act(lab.Published, look, "click", button["index"]!.ToString()).ToJsonString();
        Assert.Contains("accord", held, StringComparison.Ordinal);
        Assert.Contains("Send", held, StringComparison.Ordinal);
        Assert.Equal(0, lab.Received());
    }

    [System.Runtime.InteropServices.DllImport("wtsapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "WTSQuerySessionInformationW")]
    private static extern bool WtsQuery(nint server, int session, int info, out nint buffer, out int bytes);
    [System.Runtime.InteropServices.DllImport("wtsapi32.dll", EntryPoint = "WTSFreeMemory")]
    private static extern void WtsFree(nint memory);
    private static bool SessionDisconnected()
    {
        const int current = -1, connectState = 8, disconnected = 4;
        if (!WtsQuery(0, current, connectState, out var buffer, out _)) return false;
        try { return System.Runtime.InteropServices.Marshal.ReadInt32(buffer) == disconnected; }
        finally { WtsFree(buffer); }
    }

    // WPF, where a tab is the parent of all its content and a row that of its buttons: the point on the icon of « Send », then the
    // number of a button whose text only its template draws.
    [Fact]
    public void A_wpf_button_without_a_name_is_judged_on_its_own_label_in_a_named_tab_or_row()
    {
        Assert.SkipWhen(DisplayState.IsOff(), "Screens asleep: the lab's drawing has no pixels to read back by OCR; run while the screens are on.");
        using var lab = new Lab();
        JsonObject Act(long window, string id, bool byPoint, double across = 0.08)
        {
            var look = lab.Look(window);
            // WPF stops drawing while nobody is connected to the Windows session (a remote desktop left open): the image is blank.
            if (look["elements"] is null) Assert.SkipWhen(SessionDisconnected() && look.ToJsonString().Contains("blank image", StringComparison.Ordinal), "WPF draws nothing in a disconnected Windows session.");
            var elements = look["elements"]!.AsArray().OfType<JsonObject>().ToList();
            if (id.EndsWith("rawn", StringComparison.Ordinal)) Assert.SkipWhen(look["ocr"]?["missing"]?.GetValue<bool>() == true, "No OCR language in this Windows.");
            var button = Assert.Single(elements, e => e["automationId"]?.GetValue<string>() == id);
            if (id != "row") Assert.Equal("", button["name"]?.GetValue<string>() ?? "");
            if (id != "cancel" && id != "yes") Assert.Contains(elements, e => e["role"]?.GetValue<string>() == "tab" && e["name"]?.GetValue<string>() == "General" && button["ancestors"]!.AsArray().Any(i => i!.GetValue<int>() == e["index"]!.GetValue<int>()));
            var image = look["capture"]!; var frame = look["frame"]!; var bounds = button["bounds"]!.AsArray().Select(v => v!.GetValue<double>()).ToArray();
            double Scale(string side) => image[side]!.GetValue<double>() / frame[side]!.GetValue<double>();
            return lab.Act(window, look, "click", byPoint ? FormattableString.Invariant($"{(bounds[0] + bounds[2] * across - frame["left"]!.GetValue<double>()) * Scale("width"):0},{(bounds[1] + bounds[3] / 2 - frame["top"]!.GetValue<double>()) * Scale("height"):0}") : button["index"]!.ToString());
        }
        foreach (var id in new[] { "icon", "drawn", "rowDrawn" })
            foreach (var byPoint in new[] { true, false })
            {
                var held = Act(lab.Wpf, id, byPoint).ToJsonString();
                Assert.True(held.Contains("accord", StringComparison.Ordinal) && held.Contains("Send", StringComparison.Ordinal), $"{id}, by point: {byPoint}: {held}");
            }
        foreach (var byPoint in new[] { true, false }) Assert.Contains("deletes for good", Act(lab.Asks, "yes", byPoint).ToJsonString(), StringComparison.Ordinal);
        Assert.Equal(0, lab.Received());
        foreach (var byPoint in new[] { true, false }) Assert.DoesNotContain("nothing sent", Act(lab.Asks, "cancel", byPoint).ToJsonString(), StringComparison.Ordinal);
        Assert.DoesNotContain("nothing sent", Act(lab.Asks, "cancel", true, 0.6).ToJsonString(), StringComparison.Ordinal); // on its text
        Assert.Equal(3, lab.Received());
        Assert.DoesNotContain(McpServer.UnjudgedPointNote, Act(lab.Wpf, "row", true).ToJsonString(), StringComparison.Ordinal);
    }
}
