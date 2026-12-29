// Names that look like numbers, what a routine may save, the real mouse of a left-handed user, and applications that no longer
// answer. No window is shown to the user.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class TargetsRoutinesAndFrozenAppsTests
{
    static JsonObject Step(string json) => JsonNode.Parse(json)!.AsObject();

    [Fact]
    public void A_button_named_plus_ten_is_never_the_tenth_element()
    {
        var window = Step("""
        {"elements":[
          {"index":0,"role":"window","name":"Timer","runtimeId":[1],"ancestors":[]},
          {"index":4,"role":"button","name":"+10","runtimeId":[1,4],"ancestors":[0]},
          {"index":10,"role":"button","name":"Delete the line","runtimeId":[1,10],"ancestors":[0]}
        ]}
        """);
        Assert.Equal("+10", McpServer.ResolveTarget(window, "+10")["name"].S());
        Assert.Equal("Delete the line", McpServer.ResolveTarget(window, "#10")["name"].S());
        Assert.Equal("Delete the line", McpServer.ResolveTarget(window, "[10]")["name"].S());
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:timer.exe", "Timer", 2) };
        var step = McpServer.NormalizeStep(state, window, Step("""{"kind":"click","target":"+10"}"""));
        Assert.Equal("+10", step["selector"]!["name"].S());
        Assert.Null(step["observedIdentity"]);
    }

    [Fact]
    public void A_text_after_a_tab_no_longer_belongs_to_the_field_typed_before()
    {
        var window = Step("""
        {"elements":[
          {"index":0,"role":"window","name":"Form","runtimeId":[1],"ancestors":[]},
          {"index":1,"role":"edit","name":"First","value":"","runtimeId":[1,1],"nativeWindow":11,"ancestors":[0]},
          {"index":2,"role":"edit","name":"Last","value":"","runtimeId":[1,2],"nativeWindow":12,"ancestors":[0]}
        ]}
        """);
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:form.exe", "Form", 2) };
        JsonObject Normal(string json) => McpServer.NormalizeStep(state, window, Step(json));
        Assert.Equal("First", Normal("""{"kind":"typeText","target":"First","text":"Anna"}""")["focus"]!["name"].S());
        Normal("""{"kind":"key","key":"enter"}""");
        Assert.Equal("First", Normal("""{"kind":"typeText","text":"again"}""")["focus"]!["name"].S()); // a chat: text, Enter, text
        Normal("""{"kind":"key","key":"shift+tab"}""");
        var after = Normal("""{"kind":"typeText","text":"Martin"}""");
        Assert.True(after["focus"] is null && after["afterTab"].B(), after.ToJsonString());
        Assert.Equal("Last", Normal("""{"kind":"typeText","target":"Last","text":"x"}""")["focus"]!["name"].S());
        Assert.Equal("Last", Normal("""{"kind":"typeText","text":"y"}""")["focus"]!["name"].S());
        // The field that holds the focus: by the element that says so, else by its window; none when that is only assumed.
        Assert.Equal("Last", McpServer.FocusedField(window, Step("""{"element":{"runtimeId":[1,2]}}"""))?["name"].S());
        Assert.Equal("Last", McpServer.FocusedField(window, Step("""{"nativeWindow":12,"element":null}"""))?["name"].S());
        Assert.Null(McpServer.FocusedField(window, Step("""{"nativeWindow":12,"element":null,"assumed":true}""")));
    }

    [Fact]
    public void A_text_added_with_the_real_keyboard_goes_to_the_end_of_its_field()
    {
        Assert.Equal("ctrl+a", McpServer.KeyBeforePhysicalText("replaceText", "edit"));
        Assert.Equal("ctrl+end", McpServer.KeyBeforePhysicalText("type", "edit"));
        Assert.Equal("ctrl+end", McpServer.KeyBeforePhysicalText("type", "document"));
        Assert.Null(McpServer.KeyBeforePhysicalText("type", "combobox")); // End picks its last item
    }

    [Fact]
    public void Swapped_mouse_buttons_are_swapped_back_before_windows_does()
    {
        Assert.Equal((0x2u, 0x4u), Physical.Button("left", false));
        Assert.Equal((0x8u, 0x10u), Physical.Button("right", false));
        Assert.Equal((0x8u, 0x10u), Physical.Button("left", true));
        Assert.Equal((0x2u, 0x4u), Physical.Button("right", true));
        Assert.Equal((0x20u, 0x40u), Physical.Button("middle", true));
        Assert.Null(Physical.Button("fourth", false));
    }

    [Fact]
    public void A_routine_parameter_may_carry_an_accent()
    {
        var steps = new JsonArray(Step("""{"kind":"setValue","selector":{"role":"edit","name":"Prénom"},"value":"{{prénom}}"}"""));
        Assert.Equal("Zoé", Routines.ExpandRoutine(steps, new Dictionary<string, string> { ["prénom"] = "Zoé" })[0]!["value"].S());
        Assert.Contains("missing prénom", Assert.Throws<InvalidOperationException>(() => Routines.ExpandRoutine(steps)).Message);
        var elsewhere = new JsonArray(Step("""{"kind":"select","selector":{"role":"combobox","name":"City"},"option":"{{ville_visitée}}"}"""));
        Assert.Contains("only in typed text", Assert.Throws<InvalidOperationException>(() => Routines.PrepareRoutineSteps(elsewhere)).Message);
    }

    [Fact]
    public void A_routine_saves_check_uncheck_and_select_by_name_with_what_they_mean()
    {
        var window = Step("""
        {"elements":[
          {"index":0,"role":"window","name":"Options","runtimeId":[1],"ancestors":[]},
          {"index":1,"role":"checkbox","name":"Wrap","checked":false,"runtimeId":[1,1],"ancestors":[0]},
          {"index":2,"role":"combobox","name":"City","value":"Rome","runtimeId":[1,2],"ancestors":[0]},
          {"index":3,"role":"edit","name":"Note","value":"","runtimeId":[1,3],"ancestors":[0]}
        ]}
        """);
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:options.exe", "Options", 2) };
        var steps = new JsonArray();
        foreach (var json in new[] { """{"do":"check","target":"Wrap"}""", """{"do":"uncheck","target":"Wrap"}""", """{"kind":"select","target":"City","option":"Oslo"}""", """{"kind":"typeText","target":"Note","text":"{{note}}"}""" })
            steps.Add(EngineJson.Node(McpServer.NormalizeStep(state, window, Step(json))));
        var saved = Routines.PrepareRoutineSteps(steps);
        var replayed = Routines.ExpandRoutine(saved, new Dictionary<string, string> { ["note"] = "hello" });
        Assert.True(McpServer.CheckWanted(replayed[0]!.AsObject(), null));
        Assert.False(McpServer.CheckWanted(replayed[1]!.AsObject(), null));
        Assert.Equal("select", replayed[2]!["futureIntent"].S());
        Assert.Equal("hello", replayed[3]!["expect"]!["equals"].S());
    }

    // Two texts added to the same field: the second one was judged on its own text alone, at the learning and at each replay.
    [Fact]
    public void A_routine_keeps_what_its_added_texts_expect()
    {
        JsonObject Window(string held) => Step("""
        {"elements":[
          {"index":0,"role":"window","name":"Form","runtimeId":[1],"ancestors":[]},
          {"index":1,"role":"edit","name":"Note","runtimeId":[1,1],"ancestors":[0]}
        ]}
        """) is var window && (window["elements"]![1]!["value"] = held) != null ? window : window;
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:form.exe", "Form", 2) };
        JsonObject Normal(string json, string held) => McpServer.NormalizeStep(state, Window(held), Step(json));
        // What the field held at the learning is not saved.
        var saved = Routines.PrepareRoutineSteps(new JsonArray(Normal("""{"kind":"typeText","target":"Note","text":"{{a}}"}""", "private"), Normal("""{"kind":"typeText","target":"Note","text":"{{b}}"}""", "private")));
        Assert.DoesNotContain("private", saved.ToJsonString());
        var replayed = Routines.ExpandRoutine(Routines.PrepareRoutineSteps(saved), new Dictionary<string, string> { ["a"] = "A", ["b"] = "B" });
        Assert.Equal("A", McpServer.CurrentExpectation(replayed[0]!.AsObject(), Window("")["elements"]![1]!.AsObject())!["equals"].S());
        Assert.Equal("AB", McpServer.CurrentExpectation(replayed[1]!.AsObject(), Window("A")["elements"]![1]!.AsObject())!["equals"].S());
        // An expect given by the AI stays exact.
        var own = Routines.PrepareRoutineSteps(new JsonArray(Normal("""{"kind":"typeText","target":"Note","text":"{{b}}","expect":{"selector":{"role":"edit","name":"Note"},"field":"value","equals":"{{a}}{{b}}"}}""", "")));
        Assert.Null(own[0]!["appends"]);
        Assert.Equal("AB", McpServer.CurrentExpectation(Routines.ExpandRoutine(own, new Dictionary<string, string> { ["a"] = "A", ["b"] = "B" })[0]!.AsObject(), Window("other")["elements"]![1]!.AsObject())!["equals"].S());
        // A mark that is not the engine's own never makes an exact check follow the field.
        own[0]!["appends"] = true; own[0]!["replace"] = true;
        Assert.Throws<InvalidOperationException>(() => Routines.PrepareRoutineSteps(own));
    }

    [Fact]
    public void Only_a_tab_that_was_sent_leaves_the_field()
    {
        var step = Step("""{"kind":"key","key":"right tab"}""");
        JsonObject Send(int refusedAt) { var sent = 0; return McpServer.ExecuteKeySequence(["right", "tab"], _ => sent++ == refusedAt ? throw new ActionRefusedException("refused") : new JsonObject { ["ok"] = true, ["effect"] = "sent", ["technique"] = "background:messages" }, () => false, () => McpServer.StepResult("unknown", "~", null, false, "sent")); }
        var stopped = Send(1);
        Assert.Equal(1, stopped["keySequence"]!["delivered"].I());
        Assert.False(McpServer.SentTab(step, stopped));
        Assert.False(McpServer.SentTab(step, Send(0)));
        Assert.True(McpServer.SentTab(step, Send(-1)));
    }

    // Explorer's desktop thread frozen: its automation never answers, and the launch waited for it without end.
    [Fact]
    public void A_launch_gives_up_on_an_explorer_that_does_not_answer_and_launches_nothing_later()
    {
        using var thaw = new ManualResetEventSlim(); using var answered = new ManualResetEventSlim();
        var called = false; Thread? broker = null;
        var clock = Stopwatch.StartNew();
        var error = Assert.Throws<UserApplicationUnavailableException>(() => UserApplication.Start(new ProcessStartInfo("nexus-absent.exe"), () => called = true, 4, explorer: true, desktop: () =>
        {
            broker = Thread.CurrentThread; thaw.Wait(); answered.Set();
            return ShellDispatch.CreateShellApplication();
        }, preparationMs: 200));
        Assert.True(clock.ElapsedMilliseconds < 3000, clock.ElapsedMilliseconds + " ms");
        Assert.Contains("nothing was launched", error.Message);
        thaw.Set();
        Assert.True(answered.Wait(5000, TestContext.Current.CancellationToken) && broker!.Join(10_000)); // an exception there would end the process
        Assert.False(called);
    }

    const string FrozenVariable = "NEXUS_TEST_FROZEN_WINDOW";
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);

    [Fact]
    public void A_frozen_window_never_holds_a_window_command()
    {
        var report = OtherDesktop.Run(typeof(TargetsRoutinesAndFrozenAppsTests), nameof(Frozen_windows_on_the_other_desktop), FrozenVariable);
        foreach (var action in new[] { "move", "resize", "bottom", "restore" })
            Assert.True(report[action]?["status"].S() == "sent-unconfirmed" && report[action]!["ms"]!.GetValue<long>() < 5000, report.ToJsonString());
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Frozen_windows_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(FrozenVariable) is not { Length: > 0 } report) return;
        var result = new JsonObject();
        JsonObject Manage(string request)
        {
            nint window = 0; using var created = new ManualResetEventSlim();
            var owner = new Thread(() =>
            {
                window = CreateWindowExW(0, "STATIC", "frozen", 0x80000000 /* WS_POPUP, hidden */, 0, 0, 200, 100, 0, 0, 0, 0);
                created.Set();
                Thread.Sleep(9000); // reads no message
                DestroyWindow(window);
            }) { IsBackground = true };
            owner.Start(); created.Wait();
            var clock = Stopwatch.StartNew();
            var answer = EngineJson.SerializeToElement(WindowManagement.Act(window, System.Text.Json.JsonElement.Parse(request), () => { }));
            return new JsonObject { ["status"] = answer.GetProperty("status").GetString(), ["ms"] = clock.ElapsedMilliseconds };
        }
        var requests = new Dictionary<string, string>
        {
            ["move"] = """{"action":"move","x":50,"y":60}""", ["resize"] = """{"action":"resize","width":300,"height":200}""",
            ["bottom"] = """{"action":"bottom"}""", ["restore"] = """{"action":"restore"}""",
        };
        var below = CreateWindowExW(0, "STATIC", "below", 0x80000000, 0, 0, 10, 10, 0, 0, 0, 0); // so that no other is at the bottom yet
        foreach (var (action, request) in requests)
            try { result[action] = Manage(request); } catch (Exception e) { result[action] = e.ToString(); }
        DestroyWindow(below);
        OtherDesktop.WriteReport(report, result);
    }
}
