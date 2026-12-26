// A click on a suggestion of a search box (WindowsAgentArena rehearsal of 26/12/2026, Clock's « Add new location »): the
// item was only selected, the step answered ✓, the suggestions stayed open and the choice was not taken. The suggestion is
// now invoked, as double_click already did, and ✓ needs the suggestions to have closed. The same for a select aimed at the
// list of suggestions. On a desktop of its own (OtherDesktop): nothing shows on the user's screen.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class SuggestionPopupTests
{
    const string ChildVariable = "NEXUS_TEST_SUGGESTIONS";

    [Fact]
    public void A_clicked_suggestion_is_chosen_and_verified_only_once_the_suggestions_have_closed()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(SuggestionPopupTests), nameof(Child_on_the_other_desktop), ChildVariable);
        var all = answer.ToJsonString();
        string Mark(string step) => answer[step]!["steps"]!.AsArray()[^1]!["mark"]!.GetValue<string>();
        int Count(string evt) => answer["events"]![evt]!.GetValue<int>();

        // Invoked, but the suggestions stay open: sent, never ✓, whatever the step's own expect proves.
        Assert.True(Mark("broken") == "~", all);
        Assert.True(Mark("brokenWithExpect") == "~", all);
        // Chosen: the suggestions closed, and the button that needs a choice works.
        Assert.True(Mark("munich") == "✓", all);
        // The same by a select on the list, also when the look came before the suggestions.
        Assert.True(Mark("selectBroken") == "~", all);
        Assert.True(Mark("selectMunich") == "✓", all);
        Assert.True(Mark("selectLater") == "✓", all);
        Assert.True(Count("added") == 3 && Count("nothing to add") == 0, all);
        // One technique per step: a suggestion is invoked and not selected.
        Assert.True(Count("suggestion invoked") == 6 && Count("suggestion selected") == 0, all);
        // An ordinary list is selected as before, even when its items can be invoked.
        Assert.True(Mark("ordinary") == "✓", all);
        Assert.True(Mark("ordinarySelect") == "✓", all);
        Assert.True(Count("item selected") == 2 && Count("item invoked") == 0, all);
    }

    // Choosing a suggestion can act at once: the option a select names is guarded like the same suggestion clicked. An
    // option of an ordinary list is only selected.
    [Theory]
    [InlineData("SuggestionsPopup", "Delete account", true)]
    [InlineData("SuggestionsPopup", "Munich, Germany", false)]
    [InlineData("Panel", "Delete account", false)]
    public void A_suggestion_picked_by_select_is_guarded_like_a_click(string container, string option, bool refused)
    {
        var snapshot = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 0, ["role"] = "window", ["automationId"] = container, ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 1, ["role"] = "list", ["automationId"] = "SuggestionsList", ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 2, ["role"] = "listitem", ["name"] = option, ["ancestors"] = new JsonArray(0, 1) }),
        };
        Exception? Guard(JsonObject step, int target) => Record.Exception(() =>
            McpServer.CheckGestureForTest(new McpServer.SessionState("claude"), step, snapshot, snapshot["elements"]![target]!.AsObject(), "Search"));
        var picked = Guard(new JsonObject { ["kind"] = "select", ["option"] = option }, 1);
        Assert.Equal(refused, picked is McpServer.NativeConfirmationException);
        if (container == "SuggestionsPopup") Assert.Equal(Guard(new JsonObject { ["kind"] = "click" }, 2)?.GetType(), picked?.GetType());
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new ActSpeedTests.SpeedLab("wpf_suggestion_lab.ps1");
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "suggestion-test", version = "1" } });
        JsonNode Act(params object[] steps)
        {
            var look = SelfTest.Data(server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window } }));
            return SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, observation = look["observation"]!.GetValue<string>(), steps, fallback = false } })).DeepClone();
        }
        var result = new JsonObject
        {
            ["broken"] = Act(new { kind = "click", target = "listitem:Broken" }),
            ["brokenWithExpect"] = Act(new { kind = "click", target = "listitem:Broken", expect = new { selector = new { role = "button", name = "Add" }, exists = true } }),
            ["munich"] = Act(new { kind = "click", target = "listitem:Munich, Germany" }),
            ["add"] = Act(new { kind = "click", target = "button:Add" }),
            ["selectLater"] = Act(new { kind = "click", target = "button:Search" }, new { kind = "select", target = "Suggestions", option = "Munich, Germany" }),
            ["addLater"] = Act(new { kind = "click", target = "button:Add" }),
            ["search"] = Act(new { kind = "click", target = "button:Search" }),
            ["selectBroken"] = Act(new { kind = "select", target = "list:Suggestions", option = "Broken" }),
            ["selectMunich"] = Act(new { kind = "select", target = "list:Suggestions", option = "Munich, Germany" }),
            ["addSelected"] = Act(new { kind = "click", target = "button:Add" }),
            ["ordinary"] = Act(new { kind = "click", target = "listitem:Alpha" }),
            ["ordinarySelect"] = Act(new { kind = "select", target = "list:Items", option = "Bravo" }),
        };
        Thread.Sleep(300);
        var events = new JsonObject();
        foreach (var name in new[] { "suggestion selected", "suggestion invoked", "added", "nothing to add", "item selected", "item invoked" }) events[name] = lab.Count(name);
        result["events"] = events;
        OtherDesktop.WriteReport(report, result);
    }
}
