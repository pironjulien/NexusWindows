// Choosing in a WPF combo box on a desktop of its own (OtherDesktop): a list the engine opened never stays open after a
// failure, and an option out of view is found in a list that is already open.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class ComboListTests
{
    const string ChildVariable = "NEXUS_TEST_COMBO_LISTS";

    [Fact]
    public void A_list_is_closed_after_a_failed_choice_and_searched_whole_when_already_open()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(ComboListTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = answer.ToJsonString();
        JsonNode Step(string name) => answer[name]!["steps"]!.AsArray()[^1]!;

        Assert.True(Step("twins")["mark"].S() == "~" && Step("twins")["message"].S().Contains("list collapsed again", StringComparison.Ordinal), all);
        Assert.True(answer["opened"]!.GetValue<int>() == 1 && answer["closed"]!.GetValue<int>() == 1, all);

        Assert.True(Step("open")["mark"].S() == "✓", all);
        Assert.True(Step("zone")["mark"].S() == "✓", all);
        Assert.True(answer["chosen"]!.GetValue<int>() == 1, all);
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new ActSpeedTests.SpeedLab("wpf_combo_lab.ps1");
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "combo-test", version = "1" } });
        JsonNode Act(object step)
        {
            var look = SelfTest.Data(server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window } }));
            return SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, observation = look["observation"]!.GetValue<string>(), steps = new[] { step }, fallback = false } })).DeepClone();
        }
        var result = new JsonObject { ["twins"] = Act(new { kind = "select", target = "combobox:Twins", option = "Paris" }) };
        Thread.Sleep(300);
        result["opened"] = lab.Count("twins opened"); result["closed"] = lab.Count("twins closed");
        result["open"] = Act(new Dictionary<string, object> { ["do"] = "expand", ["target"] = "combobox:Zones" });
        result["zone"] = Act(new { kind = "select", target = "combobox:Zones", option = "Zone 120" });
        Thread.Sleep(300);
        result["chosen"] = lab.Count("Zone 120");
        OtherDesktop.WriteReport(report, result);
    }
}
