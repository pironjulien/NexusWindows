// The first background input of a Chromium or Electron process (LaunchRight.cs): when it goes, when it is refused, and what
// a refusal says. The rule itself is measured in Windows Sandbox (bench/run.ps1 -Suite firstinput).
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class LaunchRightTests
{
    static readonly DateTime Start = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(4000, true)] // a key or a click after the application started: Windows took its right back
    [InlineData(100, false)] // within the helper's delay: unknown, so not taken back
    [InlineData(-4000, false)] // the prompt typed before the application was launched proves nothing
    public void A_press_after_the_start_takes_the_launch_right_back(int pressAfterStartMs, bool revoked) =>
        Assert.Equal(revoked, LaunchRight.Revoked(Start, Start.AddMilliseconds(pressAfterStartMs)));

    // The launch goes through Explorer: the application it starts has no right when Explorer had none to pass on.
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)] // the user is in a File Explorer window or on the desktop
    [InlineData(false, false, false)] // Explorer's own right not known to be taken back
    public void A_launch_gives_no_right_when_explorer_has_none(bool explorerInFront, bool explorerRevoked, bool none) =>
        Assert.Equal(none, LaunchRight.GivesNone(explorerInFront, explorerRevoked));

    [Fact]
    public void Only_the_very_process_a_launch_started_is_remembered()
    {
        Assert.False(LaunchRight.None((uint)Environment.ProcessId));
        LaunchRight.StartedWithout((uint)Environment.ProcessId);
        Assert.True(LaunchRight.None((uint)Environment.ProcessId));
        Assert.False(LaunchRight.None(0));
    }

    [Fact]
    public void Unknown_moments_never_count_as_taken_back()
    {
        Assert.False(LaunchRight.Revoked(null, Start));
        Assert.False(LaunchRight.Revoked(Start, null));
    }

    [Theory]
    [InlineData("keys", "click what it would trigger")]
    [InlineData("type", "setValue")]
    [InlineData("append multiline text", "setValue")]
    [InlineData("select", "expand the list")]
    [InlineData("focus", "setValue")]
    public void A_refused_first_input_names_the_background_route_that_works_now(string purpose, string route)
    {
        var refusal = ChromiumInput.FirstInputRefused(purpose);
        Assert.False(refusal.BriefLease); // never the automatic brief foreground
        Assert.Contains(route, refusal.Instead!);
        Assert.Contains("goes in the background by itself once the user has pressed a key or clicked", refusal.Instead!);
        Assert.StartsWith("Needs the foreground: ", refusal.Message);
        Assert.Contains("In the background now: ", refusal.Message);
        Assert.Contains("Otherwise ask the user's agreement", refusal.Message);
        Assert.EndsWith("nothing was sent", refusal.Message);
        // A refusal without such a route keeps its sentence.
        Assert.Contains("interface. Ask the user's agreement", new ForegroundNeededException("no route in this interface").Message);
    }

    [Fact]
    public void The_answer_gives_that_route_before_the_hand_off()
    {
        var failed = McpServer.RoutineFailure(ChromiumInput.FirstInputRefused("keys"), inputAttempted: false);
        Assert.Contains("palette", failed["instead"]!.GetValue<string>());
        var next = McpServer.BatchResponse(new McpServer.SessionState("claude"), new JsonArray(failed), 1, 0, "failed", null)["structuredContent"]!["next"]!.GetValue<string>();
        Assert.StartsWith("First, without the user, in the background: ", next);
        Assert.True(next.IndexOf("palette", StringComparison.Ordinal) < next.IndexOf(HandOff.Ask(), StringComparison.Ordinal), next);
    }

    static Node N(int index, string role, string name, string id = "", params int[] ancestors) => new()
    {
        Index = index, Role = role, Name = name, AutomationId = id, Description = "", FrameworkId = "Chrome", RuntimeId = [42, index], Ancestors = ancestors, Bounds = [0, 0, 10, 10],
    };

    [Fact]
    public void A_page_menu_item_is_told_from_the_browsers_own_menu()
    {
        var nodes = new List<Node> { N(0, "window", "Code"), N(1, "document", "Code", "RootWebArea", 0), N(2, "menu", "", "", 0, 1), N(3, "menuitem", "Command Palette...", "", 0, 1, 2), N(4, "menuitem", "Settings", "", 0) };
        Assert.True(PageMenu.InPage(nodes[3], nodes));
        Assert.False(PageMenu.InPage(nodes[4], nodes)); // Edge's « Paramètres »: still the user's yes
    }

    // VS Code's command palette (WindowsAgentArena rehearsal of 26/12/2026): its highlighted command reads selected and
    // focused; the click on it answered « = already satisfied » and nothing was sent.
    [Theory]
    [InlineData(true, true, true, false)] // highlighted: a click chooses it, « selected » proves nothing
    [InlineData(true, false, true, true)] // merely selected: the exact state asked for, as before
    [InlineData(false, false, true, true)]
    [InlineData(true, true, false, true)] // the browser's own list, not a page
    public void A_click_on_a_highlighted_option_is_never_already_done(bool selected, bool focused, bool page, bool expectsSelected)
    {
        var snapshot = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Code", ["automationId"] = "", ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 1, ["role"] = "document", ["name"] = "Code", ["automationId"] = page ? "RootWebArea" : "", ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 2, ["role"] = "listitem", ["name"] = "Select All, Control+A", ["automationId"] = "", ["selected"] = selected, ["focused"] = focused, ["visible"] = true, ["runtimeId"] = new JsonArray(42, 2), ["ancestors"] = new JsonArray(0, 1) }),
        };
        var step = McpServer.NormalizeStep(new McpServer.SessionState("claude"), snapshot, new JsonObject { ["kind"] = "click", ["target"] = "Select All, Control+A" });
        Assert.Equal(expectsSelected, (step["expect"] as JsonObject)?["field"]?.GetValue<string>() == "selected");
        var nodes = new List<Node> { N(0, "window", "Code"), N(1, "document", "Code", page ? "RootWebArea" : "", 0), N(2, "listitem", "Select All", "", 0, 1) };
        nodes[2].Selected = selected; nodes[2].Focused = focused;
        Assert.Equal(!expectsSelected, PageMenu.HighlightedOption(nodes[2], nodes));
    }
}
