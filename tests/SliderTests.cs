// setValue on a slider (review of 26/12/2026): a vertical Windows Forms slider was set and read upside down with a ✓, a
// slider « Slide to pay » paid without the user's agreement, one that cannot be set asked for the user's mouse, and one that
// publishes a text beside its number was set and reported as not. On real windows, on a desktop of their own (OtherDesktop).
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class SliderTests
{
    const string ChildVariable = "NEXUS_TEST_SLIDERS";
    static SliderTests() => GardeFous.EnsureDefaultPolicy();

    [Fact]
    public void A_slider_is_set_and_read_in_the_applications_own_unit_or_refused_for_good()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(SliderTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = answer.ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        string Mark(string step) => answer[step]!["mark"]!.GetValue<string>();
        string Message(string step) => answer[step]!["message"]?.GetValue<string>() ?? "";
        var told = answer["told"]!.Strings();

        Assert.Equal("0", answer["first"]!["Upright"].S());
        Assert.Equal("10", answer["first"]!["Offset"].S());
        foreach (var (name, value) in new[] { ("Across", "40"), ("Upright", "25"), ("Offset", "20"), ("Backwards", "30"), ("Volume", "62.5"), ("Zoom", "80") })
        {
            Assert.True(Mark(name) == "✓", name + ": " + all);
            Assert.True(answer["last"]![name].S() == value, name + ": " + all);
            Assert.True(told.Contains(name + "=" + value), name + ": " + all); // what the application itself holds
        }
        Assert.Contains("from 10 to 60", Message("tooFar"));
        Assert.Contains("80 percent", answer["zoomText"].S()); // the text stays readable
        // The number, however it is written.
        Assert.True(Mark("again") == "=", all);
        Assert.True(Mark("spelled") == "✓", all);
        // Neither ever asks for the user's mouse.
        foreach (var name in new[] { "Locked", "Fixed" })
        {
            Assert.True(Mark(name) == "✗", all);
            Assert.DoesNotContain("foreground", Message(name));
        }
        Assert.True(Mark("pay") == "✗" && Message("pay").Contains("accord", StringComparison.Ordinal), all);
        // The same with a key on the focused slider, named or labelled only by the text drawn on it.
        foreach (var name in new[] { "keyPay", "keyDrawn", "setDrawn" })
            Assert.True(Mark(name) == "✗" && Message(name).Contains("accord", StringComparison.Ordinal), name + ": " + all);
        Assert.DoesNotContain(told, line => line.StartsWith("Pay=", StringComparison.Ordinal) || line.StartsWith("Drawn=", StringComparison.Ordinal));
        Assert.True(Mark("keyAcross") != "✗" && told.Contains("Across=100"), all); // a free one still moves
        Assert.DoesNotContain(told, line => line.StartsWith("Slide to pay", StringComparison.Ordinal) || line.StartsWith("Locked", StringComparison.Ordinal) || line.StartsWith("Fixed", StringComparison.Ordinal));
    }

    static JsonObject Element(int index, string role, string name, params int[] ancestors) => new()
    {
        ["index"] = index, ["role"] = role, ["name"] = name, ["visible"] = true, ["focused"] = role == "slider", ["bounds"] = new JsonArray(0d, 0d, 200d, 30d),
        ["depth"] = ancestors.Length, ["ancestors"] = new JsonArray([.. ancestors.Select(i => (JsonNode)i)]),
    };
    static JsonObject Window(params JsonObject[] elements) => new() { ["frame"] = new JsonObject { ["left"] = 0, ["top"] = 0, ["width"] = 500, ["height"] = 400 }, ["elements"] = new JsonArray([Element(0, "window", "App"), .. elements]) };
    static bool Held(JsonObject step, JsonObject window, int target, string title = "App", string drawn = "")
    {
        var element = window["elements"]![target]!.AsObject();
        var line = new JsonObject { ["text"] = drawn, ["left"] = 40, ["top"] = 8, ["width"] = 100, ["height"] = 14 };
        try
        {
            McpServer.JudgePressed(step, window, element, 0, 0, () => drawn.Length > 0 ? [line] : []);
            McpServer.CheckGestureForTest(new McpServer.SessionState("claude"), step, window, element, title);
            return false;
        }
        catch (McpServer.NativeConfirmationException) { return true; }
    }
    // A key as the engine sends it: no target, the focused element is judged.
    static bool KeyHeld(string key, JsonObject window, string drawn = "", string title = "App", long focusWindow = 0)
    {
        var state = new McpServer.SessionState("claude");
        var step = new JsonObject { ["kind"] = "key", ["key"] = key, ["focusWindow"] = focusWindow };
        var line = new JsonObject { ["text"] = drawn, ["left"] = 40, ["top"] = 8, ["width"] = 100, ["height"] = 14 };
        try
        {
            McpServer.JudgeReceivers(step, window, null, null, () => drawn.Length > 0 ? [line] : []);
            McpServer.CheckGestureForTest(state, step, window, title);
            return false;
        }
        catch (McpServer.NativeConfirmationException) { return true; }
    }
    static JsonObject With(JsonObject element, string field, JsonNode value) { element[field] = value; return element; }

    [Theory]
    [InlineData("end")]
    [InlineData("home")]
    [InlineData("right")]
    [InlineData("fin")]
    [InlineData("shift+up")]
    [InlineData("ctrl+page_down")]
    [InlineData("pgup")]
    [InlineData("add")]
    [InlineData("+")]
    [InlineData("numpad9")]
    [InlineData("9")]
    public void Every_key_that_moves_a_slider_is_judged_on_all_that_says_what_it_does(string key)
    {
        const string pay = "Slide to pay 49.99 EUR";
        JsonObject Bar(string name = "") => Element(1, "slider", name, 0);
        Assert.True(KeyHeld(key, Window(Bar(pay))), "name");
        Assert.True(KeyHeld(key, Window(With(Bar(), "description", pay))), "description");
        Assert.True(KeyHeld(key, Window(With(Bar(), "description", pay)), drawn: "100 %"), "description beside a drawn text");
        Assert.True(KeyHeld(key, Window(Bar(), Element(2, "text", pay, 0, 1))), "published text inside");
        Assert.True(KeyHeld(key, Window(Bar(), Element(2, "text", "Slide to confirm", 0, 1)), title: "Payment"), "confirm");
        Assert.True(KeyHeld(key, Window(Bar()), drawn: pay), "drawn text");
        Assert.True(KeyHeld(key, Window(Bar(), Element(2, "thumb", "Position", 0, 1), With(Element(3, "button", "Page right", 0, 1), "bounds", new JsonArray(10d, 0d, 190d, 30d))), drawn: pay), "drawn text of a Windows slider");
        // The focus on its thumb, or on two elements at once.
        Assert.True(KeyHeld(key, Window(With(Bar(pay), "focused", false), With(Element(2, "thumb", "", 0, 1), "focused", true))), "thumb");
        Assert.True(KeyHeld(key, Window(Bar(pay), With(Element(2, "list", "Files", 0), "focused", true))), "two focused");
        // A window in the background reports no focused element: the control that holds its thread's focus, else any slider.
        JsonObject Quiet(string role, int index, string name, long window) => With(With(Element(index, role, name, 0), "focused", false), "nativeWindow", window);
        Assert.True(KeyHeld(key, Window(Quiet("slider", 1, pay, 11), Quiet("slider", 2, "Volume", 12)), focusWindow: 11), "native focus");
        Assert.False(KeyHeld(key, Window(Quiet("slider", 1, pay, 11), Quiet("slider", 2, "Volume", 12)), focusWindow: 12), "native focus on Volume");
        Assert.False(KeyHeld(key, Window(Quiet("slider", 1, pay, 11), Quiet("edit", 2, "Name", 12)), focusWindow: 12), "native focus in a field");
        Assert.True(KeyHeld(key, Window(Quiet("slider", 1, pay, 0), Quiet("slider", 2, "Volume", 0)), focusWindow: 13), "focus unknown");
        // A setting stays free, and so does a key that goes elsewhere.
        Assert.False(KeyHeld(key, Window(Bar("Volume"))), "Volume");
        Assert.False(KeyHeld(key, Window(Bar(), Element(2, "text", "Volume", 0, 1))), "Volume inside");
        Assert.False(KeyHeld(key, Window(Bar()), drawn: "Volume"), "Volume drawn");
        Assert.False(KeyHeld(key, Window(With(Bar(pay), "focused", false), With(Element(2, "edit", "Name", 0), "focused", true))), "elsewhere");
    }
    [Fact]
    public void A_key_that_leaves_a_slider_where_it_is_stays_free()
    {
        foreach (var key in new[] { "tab", "shift+tab", "escape", "ctrl+1" }) Assert.False(KeyHeld(key, Window(Element(1, "slider", "Slide to pay", 0))), key);
    }

    static JsonObject Step(string kind) => new() { ["kind"] = kind, ["value"] = "100", ["key"] = "end" };

    // Moving such a slider is the command its label names, whatever the gesture that moves it.
    [Theory]
    [InlineData("Slide to pay 49.99 EUR", true)]
    [InlineData("Slide to send", true)]
    [InlineData("Glisser pour payer", true)]
    [InlineData("Volume", false)]
    [InlineData("Zoom", false)]
    [InlineData("Brightness", false)]
    public void A_slider_that_pays_or_sends_needs_the_users_agreement(string name, bool held)
    {
        foreach (var kind in new[] { "setValue", "drag", "click", "key" })
        {
            Assert.True(held == Held(Step(kind), Window(Element(1, "slider", name, 0)), 1), kind);
            if (held) { var confirmed = Step(kind); confirmed["confirm"] = true; Assert.True(Held(confirmed, Window(Element(1, "slider", name, 0)), 1), kind); } // the accord too
        }
        // By its thumb, or the part of its track under the point.
        Assert.Equal(held, Held(Step("drag"), Window(Element(1, "slider", name, 0), Element(2, "thumb", "", 0, 1)), 2));
        Assert.Equal(held, Held(Step("drag"), Window(Element(1, "slider", name, 0), Element(2, "button", "", 0, 1)), 2));
        // Unnamed: the text drawn on it.
        Assert.Equal(held, Held(Step("setValue"), Window(Element(1, "slider", "", 0)), 1, drawn: name));
        // Its description, where its published text goes.
        var described = Element(1, "slider", "Slider", 0); described["description"] = name;
        Assert.Equal(held, Held(Step("setValue"), Window(described), 1));
        // The text published inside one that has a name of its own.
        foreach (var kind in new[] { "setValue", "drag", "click", "key" }) Assert.True(held == Held(Step(kind), Window(Element(1, "slider", "Slider", 0), Element(2, "text", name, 0, 1)), 1), kind + ", text inside");
    }

    [Fact]
    public void Slide_to_confirm_is_the_confirm_button_of_its_window()
    {
        Assert.True(Held(Step("setValue"), Window(Element(1, "slider", "Slide to confirm", 0)), 1, "Payment"));
        Assert.True(Held(Step("setValue"), Window(Element(1, "slider", "Slide to delete permanently", 0)), 1));
        Assert.False(Held(Step("setValue"), Window(Element(1, "slider", "Slide to confirm", 0)), 1, "Settings"));
        Assert.False(Held(Step("setValue"), Window(Element(1, "edit", "Send to", 0)), 1)); // filling a field is still free
    }

    // Does nothing in a normal run: only the first test starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new SliderLab();
        var (windows, told) = (lab.Windows, lab.Told);
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "slider-test", version = "1" } });
        JsonObject Look(string window) => SelfTest.Data(server.Rpc("tools/call", new { name = "look", arguments = new { window = windows[window]!.GetValue<long>(), detail = "full", format = "json" } }));
        JsonObject Step(string window, object step) =>
            SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window = windows[window]!.GetValue<long>(), observation = Look(window)["observation"].S(), steps = new[] { step } } })) is var data && data["steps"] is JsonArray { Count: > 0 } steps ? steps[0]!.DeepClone().AsObject() : new JsonObject { ["mark"] = "✗", ["message"] = data.ToJsonString() };
        JsonNode Set(string window, string slider, string value) => Step(window, new { kind = "setValue", target = "slider:" + slider, value });
        // The application gives its slider the focus, then the key goes to it, without a target.
        JsonObject Key(string slider, string key) { Step("forms", new { kind = "click", target = "button:Focus " + slider }); return Step("forms", new { kind = "key", key }); }
        List<JsonObject> Sliders() => [.. new[] { "forms", "wpf" }.SelectMany(w => Look(w)["elements"]!.AsArray().OfType<JsonObject>()).Where(e => e["role"].S() == "slider")];
        JsonObject Values() { var values = new JsonObject(); foreach (var slider in Sliders()) values[slider["name"].S()] = slider["value"]?.DeepClone(); return values; }
        var answer = new JsonObject
        {
            ["first"] = Values(),
            ["Across"] = Set("forms", "Across", "40"), ["Upright"] = Set("forms", "Upright", "25"), ["Offset"] = Set("forms", "Offset", "20"), ["Backwards"] = Set("forms", "Backwards", "30"),
            ["tooFar"] = Set("forms", "Offset", "61"),
            ["spelled"] = Set("wpf", "Volume", "40.0"), ["Volume"] = Set("wpf", "Volume", "62.5"), ["again"] = Set("wpf", "Volume", "62.50"), ["Zoom"] = Set("wpf", "Zoom", "80"),
            ["Locked"] = Set("wpf", "Locked", "50"), ["Fixed"] = Set("wpf", "Fixed", "50"), ["pay"] = Set("wpf", "Slide to pay 49.99 EUR", "100"),
            ["keyPay"] = Key("Pay", "end"), ["keyDrawn"] = Key("Drawn", "end"),
            ["setDrawn"] = Step("forms", new { kind = "setValue", target = "[" + Sliders().Single(e => e["name"].S().Length == 0 && e["role"].S() == "slider")["index"] + "]", value = "50" }),
            ["last"] = Values(), ["keyAcross"] = Key("Across", "end"),
            ["zoomText"] = Sliders().Single(e => e["name"].S() == "Zoom")["description"]?.DeepClone() ?? "",
        };
        Thread.Sleep(300);
        lock (told) answer["told"] = new JsonArray([.. told.Select(line => (JsonNode)line)]);
        OtherDesktop.WriteReport(report, answer);
    }

    sealed class SliderLab : IDisposable
    {
        readonly Process process;
        public readonly JsonNode Windows;
        public readonly List<string> Told = []; // what the application received
        public SliderLab()
        {
            var start = new ProcessStartInfo("powershell.exe") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = new System.Text.UTF8Encoding(false) };
            foreach (var argument in new[] { "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(TestEnvironment.RepositoryRoot, "tests", "fixtures", "slider_lab.ps1") })
                start.ArgumentList.Add(argument);
            process = Process.Start(start)!;
            try
            {
                var ready = process.StandardOutput.ReadLineAsync();
                Assert.True(ready.Wait(TimeSpan.FromSeconds(60)) && ready.Result is not null, "Slider lab did not start");
                Windows = JsonNode.Parse(ready.Result!)!;
            }
            catch { Dispose(); throw; } // never leave the lab process behind
            new Thread(() => { while (process.StandardOutput.ReadLine() is { } line) lock (Told) Told.Add(line); }) { IsBackground = true }.Start();
        }
        public void Dispose() { try { process.Kill(true); process.WaitForExit(5000); } catch (InvalidOperationException) { } process.Dispose(); }
    }
}
