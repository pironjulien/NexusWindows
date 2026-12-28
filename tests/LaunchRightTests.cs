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
    [InlineData("focus", "setValue")]
    public void A_refused_first_input_names_the_background_route_that_works_now(string purpose, string route)
    {
        var refusal = ChromiumInput.FirstInputRefused(purpose);
        Assert.False(refusal.BriefLease); // never the automatic brief foreground
        Assert.Contains(route, refusal.Instead!);
        Assert.Contains("goes in the background by itself once the user has pressed a key or clicked", refusal.Later!);
        Assert.StartsWith("Needs the foreground: ", refusal.Message);
        Assert.Contains("In the background now: ", refusal.Message);
        Assert.Contains("Otherwise ask the user's agreement", refusal.Message);
        Assert.EndsWith("nothing was sent", refusal.Message);
        // A refusal without such a route keeps its sentence.
        Assert.Contains("interface. Ask the user's agreement", new ForegroundNeededException("no route in this interface").Message);
    }

    // On a native list, neither « expand, then click its option » nor setValue changed anything (reviewer's lab of 26/12/2026).
    [Fact]
    public void A_refused_first_select_names_no_route_that_does_not_work()
    {
        var refusal = ChromiumInput.FirstInputRefused("select");
        Assert.Null(refusal.Instead);
        Assert.DoesNotContain("In the background now", refusal.Message);
        Assert.DoesNotContain("expand", refusal.Message);
        Assert.Contains("goes in the background by itself once the user has pressed a key or clicked", refusal.Message);
        Assert.Contains("Otherwise ask the user's agreement", refusal.Message);
        var failed = McpServer.RoutineFailure(refusal, inputAttempted: false);
        Assert.Null(failed["instead"]);
        var next = Next(failed);
        Assert.StartsWith("Later, without asking: this very step goes in the background by itself", next);
        Assert.True(next.IndexOf("pressed a key", StringComparison.Ordinal) < next.IndexOf(HandOff.Ask(), StringComparison.Ordinal), next);
    }
    // Antigravity's message field, a rich editor published as a combobox, ignores setValue (27/12/2026).
    [Fact]
    public void A_refused_first_text_in_a_rich_editor_does_not_advise_setValue()
    {
        var refusal = ChromiumInput.FirstInputRefused("append multiline text", richEditor: true);
        Assert.DoesNotContain("setValue", refusal.Message);
        Assert.Contains("goes in the background by itself once the user has pressed a key or clicked", refusal.Later!);
    }
    static string Next(JsonObject failed) =>
        McpServer.BatchResponse(new McpServer.SessionState("claude"), new JsonArray(failed), 1, 0, "failed", null)["structuredContent"]!["next"]!.GetValue<string>();

    // Whether a process's simulated activation is sent, goes under Windows' lock, or is refused; the lock, which holds back
    // every application, is asked for only when it is needed.
    [Theory]
    [InlineData(true, false, false, false, "Send", false)] // had its first one already
    [InlineData(false, true, false, false, "Send", false)] // the user said yes
    [InlineData(false, false, true, false, "Send", false)] // no launch right left
    [InlineData(false, false, false, true, "Locked", true)]
    [InlineData(false, false, false, false, "Refused", true)]
    public void A_first_input_is_sent_locked_or_refused(bool primed, bool agreed, bool noRight, bool lockGranted, string expected, bool lockAsked)
    {
        var asked = false;
        Assert.Equal(expected, ChromiumInput.DecideFirstInput(primed, agreed, () => noRight, () => { asked = true; return lockGranted; }).ToString());
        Assert.Equal(lockAsked, asked);
    }

    // A first key that went without asking is no yes for a browser's own menu item: only the user's yes is.
    [Fact]
    public void A_silent_first_input_is_not_the_users_yes()
    {
        const uint pid = 0xFFFFFFF1; // no process has it
        var before = Assert.Throws<ForegroundNeededException>(() => ChromiumInput.RequireFirstActivationAgreement(pid));
        Assert.Null(before.Instead); // no key can go yet
        ChromiumInput.Prime(pid);
        Assert.True(ChromiumInput.PrimedProcess(pid));
        var after = Assert.Throws<ForegroundNeededException>(() => ChromiumInput.RequireFirstActivationAgreement(pid));
        Assert.NotNull(after.Instead);
        using (ChromiumInput.AgreeFirstActivation(true)) ChromiumInput.RequireFirstActivationAgreement(pid);
        Assert.Throws<ForegroundNeededException>(() => ChromiumInput.RequireFirstActivationAgreement(pid));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void A_refused_menu_item_offers_a_key_only_when_a_key_can_go(bool browser, bool keyGoes)
    {
        var refusal = ChromiumInput.OwnMenuRefused(browser, keyGoes);
        Assert.False(refusal.BriefLease);
        Assert.Equal(keyGoes, refusal.Message.Contains("In the background now", StringComparison.Ordinal));
        Assert.Contains("with key", (keyGoes ? refusal.Instead : refusal.Later)!);
        Assert.Null(keyGoes ? refusal.Later : refusal.Instead);
        if (!keyGoes) Assert.Contains("once the user has pressed a key or clicked", refusal.Later!);
        // An Electron application has no address bar, and is no browser.
        Assert.Equal(browser, refusal.Message.Contains("address bar", StringComparison.Ordinal));
        Assert.Equal(browser, refusal.Message.Contains("browser", StringComparison.Ordinal));
    }

    // Electron 44 publishes process 0 for the elements of a page: the window's own process stands for it, never elsewhere.
    [Theory]
    [InlineData(1234, true, 1234u)]
    [InlineData(1234, false, 1234u)]
    [InlineData(0, true, 77u)]
    [InlineData(0, false, 0u)]
    public void A_page_control_without_a_process_belongs_to_its_window(int control, bool chromium, uint expected) =>
        Assert.Equal(expected, Program.ChromiumControlProcess(control, chromium, 77));

    [Fact]
    public void A_control_of_no_known_process_has_no_birth()
    {
        Assert.Equal(Program.ProcessStartedUtc((uint)Environment.ProcessId), Program.ChromiumControlStartedUtc(Environment.ProcessId, 0));
        Assert.Null(Program.ChromiumControlStartedUtc(0, 0));
    }

    [Fact]
    public void The_answer_gives_that_route_before_the_hand_off()
    {
        var failed = McpServer.RoutineFailure(ChromiumInput.FirstInputRefused("keys"), inputAttempted: false);
        Assert.Contains("palette", failed["instead"]!.GetValue<string>());
        var next = Next(failed);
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
    [InlineData(true, true, true, false, false)] // highlighted: a click chooses it, « selected » proves nothing
    [InlineData(true, false, true, false, true)] // merely selected: the exact state asked for, as before
    [InlineData(false, false, true, false, true)]
    [InlineData(true, true, false, false, true)] // the browser's own list, not a page
    [InlineData(true, true, true, true, true)] // a list that accepts several selections: one more click would take it off
    public void A_click_on_a_highlighted_option_is_never_already_done(bool selected, bool focused, bool page, bool several, bool expectsSelected)
    {
        var snapshot = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Code", ["automationId"] = "", ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 1, ["role"] = "document", ["name"] = "Code", ["automationId"] = page ? "RootWebArea" : "", ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 3, ["role"] = "list", ["name"] = "Commands", ["automationId"] = "", ["multiSelect"] = several, ["ancestors"] = new JsonArray(0, 1) },
                new JsonObject { ["index"] = 2, ["role"] = "listitem", ["name"] = "Select All, Control+A", ["automationId"] = "", ["selected"] = selected, ["focused"] = focused, ["visible"] = true, ["runtimeId"] = new JsonArray(42, 2), ["ancestors"] = new JsonArray(0, 1, 3) }),
        };
        var step = McpServer.NormalizeStep(new McpServer.SessionState("claude"), snapshot, new JsonObject { ["kind"] = "click", ["target"] = "Select All, Control+A" });
        Assert.Equal(expectsSelected, (step["expect"] as JsonObject)?["field"]?.GetValue<string>() == "selected");
        var nodes = new List<Node> { N(0, "window", "Code"), N(1, "document", "Code", page ? "RootWebArea" : "", 0), N(2, "list", "Commands", "", 0, 1), N(3, "listitem", "Select All", "", 0, 1, 2) };
        nodes[2].MultiSelect = several; nodes[3].Selected = selected; nodes[3].Focused = focused;
        Assert.Equal(!expectsSelected, PageMenu.HighlightedOption(nodes[3], nodes));
    }
}
