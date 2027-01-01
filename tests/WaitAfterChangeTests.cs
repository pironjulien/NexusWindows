// A wait is sent for the window to change: a window that changed since the look, or an element gone since then, never
// refuses it (usage logs of 31/12/2026: 23 lone waits refused « Interface structure changed », 5 waits after a click refused
// because the element clicked was no longer there).
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class WaitAfterChangeTests
{
    const string ChildVariable = "NEXUS_TEST_WAIT_AFTER_CHANGE";

    [Fact]
    public void A_wait_that_names_an_element_keeps_only_its_expect()
    {
        var snapshot = JsonNode.Parse("""
            {"elements":[
              {"index":0,"role":"window","name":"Job","runtimeId":[1],"ancestors":[],"visible":true},
              {"index":1,"role":"button","name":"Start","runtimeId":[2],"ancestors":[0],"visible":true}]}
            """)!.AsObject();
        var state = new McpServer.SessionState("claude") { BoundWindow = (1, "process:fixture.exe", "Job", 1) };
        McpServer.LookMemory(state, 1).Shown.Add(1);
        JsonObject Normalized(string step) => McpServer.NormalizeStep(state, snapshot, JsonNode.Parse(step)!.AsObject(), allowFutureTarget: true);
        foreach (var target in new[] { "\"[1]\"", "\"button:Start\"" })
        {
            var step = Normalized($$$"""{"kind":"wait","target":{{{target}}},"expect":{"element":"[1]","exists":false}}""");
            Assert.Null(step["selector"]); Assert.Null(step["observedIdentity"]);
            Assert.Equal("Start", step["expect"]!["selector"]!["name"]!.GetValue<string>());
        }
        Assert.Null(Normalized("""{"kind":"wait","target":"[1]","seconds":1}""")["observedIdentity"]);
        Assert.NotNull(Normalized("""{"kind":"click","target":"[1]"}""")["observedIdentity"]);
        // Nothing else tells what a named wait is for: the element is still looked for.
        // By its index as by its name: a wait that read nothing came back « ✓, Waited 0 ms » with the element gone.
        Assert.NotNull(Normalized("""{"kind":"wait","target":"button:Start"}""")["selector"]);
        foreach (var wait in new[] { """{"kind":"wait","target":"[1]"}""", """{"kind":"wait","target":"[1]","seconds":0}""" })
        {
            var step = Normalized(wait);
            Assert.NotNull(step["selector"]); Assert.NotNull(step["observedIdentity"]);
            Assert.False(McpServer.WaitNeedsNoElement(step));
        }
        Assert.Throws<ActionRefusedException>(() => Normalized("""{"kind":"wait","target":"[0]","seconds":1}""")); // never shown
    }

    [Fact]
    public void A_wait_never_scrolls_to_the_element_it_names()
    {
        var step = JsonNode.Parse("""{"kind":"wait","selector":{"role":"button","name":"Start"}}""")!.AsObject();
        var before = new JsonObject { ["elements"] = new JsonArray() };
        Assert.Same(before, McpServer.PrepareNativeTarget(new McpServer.SessionState("claude"), step, before, () => Assert.Fail("input sent")));
    }

    // A routine's step is bound to its element; a wait was bound to whatever had the focus when it was saved.
    [Fact]
    public void A_saved_wait_is_replayed_whatever_has_the_focus()
    {
        static JsonObject Window(string focused) => JsonNode.Parse($$"""
            {"elements":[
              {"index":0,"role":"window","name":"Job","ancestors":[]},
              {"index":1,"role":"button","name":"Start","ancestors":[0],"focused":{{(focused == "Start" ? "true" : "false")}}},
              {"index":2,"role":"button","name":"Other","ancestors":[0],"focused":{{(focused == "Other" ? "true" : "false")}}}]}
            """)!.AsObject();
        static bool Replays(string step, string? savedAnchor = null)
        {
            var parsed = JsonNode.Parse(step)!.AsObject();
            var entry = new JsonObject { ["anchors"] = new JsonArray(savedAnchor ?? McpServer.AnchorNative(Window("Start"), parsed)) };
            return McpServer.AnchorHolds(entry, 0, parsed, McpServer.AnchorNative(Window("Other"), parsed));
        }
        const string wait = """{"kind":"wait","expect":{"text":"Done"}}""", key = """{"kind":"key","key":"enter"}""";
        Assert.True(Replays(wait));
        Assert.Matches("^[a-f0-9]{64}$", McpServer.AnchorNative(Window("Start"), JsonNode.Parse(wait)!.AsObject())); // the form a routine file accepts
        Assert.True(Replays(wait, McpServer.AnchorNative(Window("Start"), JsonNode.Parse(key)!.AsObject()))); // saved by an older version
        Assert.False(Replays(key)); // a key goes to the focus: another one is still refused
        Assert.False(Replays("""{"kind":"click","selector":{"role":"button","name":"Start"}}""", "other"));
    }

    [Fact]
    public void A_wait_holds_on_a_real_window_that_changed()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(WaitAfterChangeTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = answer.ToJsonString();
        Assert.True(answer["batch"]?["status"]?.GetValue<string>() == "success", all); // the click, then the wait
        Assert.True(answer["batch"]!["steps"]!.AsArray().Count == 2, all);
        Assert.True(answer["alone"]?["status"]?.GetValue<string>() == "success", all);
        // A gesture after the wait still needs its target: the element that went is not clicked.
        Assert.True(answer["gesture"]?["steps"]?[1]?["mark"]?.GetValue<string>() == "✗", all);
        // A click without expect, then the wait that reads what it did: both run, and so does the click after them.
        foreach (var plain in new[] { "plain", "plainUnnamed" })
        {
            Assert.True(answer[plain]?["steps"]?.AsArray().Count == 3, all);
            Assert.True(answer[plain]!["steps"]![0]!["status"]!.GetValue<string>() == "sent-unconfirmed", all);
            Assert.True(answer[plain]!["steps"]![1]!["status"]!.GetValue<string>() == "verified", all);
        }
        // Without the wait's proof, nothing more is sent: an unmet wait, and a key straight after the click, stop as before.
        Assert.True(answer["unmet"]?["steps"]?.AsArray().Count == 2, all);
        Assert.True(answer["unmet"]!["steps"]![1]!["success"]?.GetValue<bool>() != true, all);
        Assert.True(answer["key"]?["steps"]?.AsArray().Count == 1, all);
        // Nor does an expect that already held, or a delay that names an element: the key after them is not sent.
        foreach (var blind in new[] { "held", "namedDelay" })
        {
            Assert.True(answer[blind]?["steps"]?.AsArray().Count == 2, all);
            Assert.True(answer[blind]!["status"]!.GetValue<string>() == "unverified" && answer[blind]!["progress"]!["nextStep"]!.GetValue<int>() == 2, all);
        }
        Assert.True(answer["delay"]?["steps"]?.AsArray().Count == 1, all); // a mere delay proves nothing
        // The element is gone: a duration holds, a wait for nothing is refused, by index as by name.
        Assert.True(answer["named"]?["steps"]?.AsArray().Count == 3, all);
        Assert.True(answer["named"]!["steps"]![1]!["status"]!.GetValue<string>() == "waited", all);
        Assert.True(answer["named"]!["steps"]![2]!["mark"]!.GetValue<string>() == "✗", all);
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "wait-test", version = "1" } });
        JsonNode Act(long window, string steps) => SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window, steps = JsonNode.Parse(steps), fallback = false } })).DeepClone();
        JsonNode Look(long window) => server.Rpc("tools/call", new { name = "look", arguments = new { window } });
        const string start = """{"kind":"click","target":"button:Start","expect":{"selector":{"role":"button","name":"Start"},"exists":false}}""";
        const string done = """{"kind":"wait","target":"button:Start","timeoutMs":8000,"expect":{"selector":{"role":"button","name":"Done"},"exists":true}}""";
        var result = new JsonObject();
        using (var lab = new ActSpeedTests.SpeedLab("wpf_wait_lab.ps1"))
        {
            Look(lab.Window);
            result["batch"] = Act(lab.Window, $"[{start},{done}]");
        }
        using (var lab = new ActSpeedTests.SpeedLab("wpf_wait_lab.ps1"))
        {
            void Changed() { for (var clock = Stopwatch.StartNew(); lab.Count("done") == 0 && clock.ElapsedMilliseconds < 8000;) Thread.Sleep(20); }
            Look(lab.Window);
            Act(lab.Window, $"[{start}]"); // its answer shows the window without « Done »
            Changed();
            result["alone"] = Act(lab.Window, $"[{done.Replace("Start", "Other")}]");
            result["gesture"] = Act(lab.Window, $"[{done.Replace("Start", "Other")},{start}]");
        }
        const string plainClick = """{"kind":"click","target":"button:Start"}""";
        const string other = """{"kind":"click","target":"button:Other"}""";
        JsonNode Fresh(Func<JsonNode, string> steps)
        {
            using var lab = new ActSpeedTests.SpeedLab("wpf_wait_lab.ps1");
            return Act(lab.Window, steps(Look(lab.Window)));
        }
        result["plain"] = Fresh(_ => $"[{plainClick},{done},{other}]");
        result["plainUnnamed"] = Fresh(_ => $"[{plainClick},{done.Replace("\"target\":\"button:Start\",", "")},{other}]");
        result["unmet"] = Fresh(_ => $"[{plainClick},{done.Replace("8000", "300").Replace("Done", "Never")},{other}]");
        result["key"] = Fresh(_ => $$"""[{{plainClick}},{"kind":"key","key":"enter"}]""");
        result["delay"] = Fresh(_ => $$"""[{{plainClick}},{"kind":"wait","seconds":0.1},{{other}}]""");
        const string held = """{"kind":"wait","expect":{"selector":{"role":"button","name":"Never"},"exists":false}}""";
        result["held"] = Fresh(_ => $$"""[{{plainClick}},{{held}},{"kind":"key","key":"enter"}]""");
        result["namedDelay"] = Fresh(_ => $$"""[{{plainClick}},{"kind":"wait","target":"button:Start","seconds":0.1},{"kind":"key","key":"enter"}]""");
        result["named"] = Fresh(look =>
        {
            var index = System.Text.RegularExpressions.Regex.Match(look["result"]!["content"]![0]!["text"]!.GetValue<string>(), @"\[(\d+)\] button ""?Start").Groups[1].Value;
            return $$"""[{"kind":"click","target":"[{{index}}]"},{"kind":"wait","target":"[{{index}}]","seconds":0.1},{"kind":"wait","target":"[{{index}}]"}]""";
        });
        OtherDesktop.WriteReport(report, result);
    }
}
