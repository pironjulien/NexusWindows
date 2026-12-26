// A WPF menu when the session's screen is not shown (22/12/2026: in a remote session that had stopped drawing, two tests of the
// menu route failed every time with « not found at this level of the menu », which sent the agent looking for a wrong name).
// The state is reproduced away from the user: this test host runs itself on a desktop made with CreateDesktop, which is
// never the input desktop, so Windows refuses the mouse position there too, and nothing shows on the user's screen.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class UnshownScreenMenuTests
{
    const string ChildVariable = "NEXUS_TEST_UNSHOWN_MENU";

    [Fact]
    public void A_wpf_menu_that_cannot_stay_open_says_that_the_screen_is_not_shown()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        var answer = OtherDesktop.Run(typeof(UnshownScreenMenuTests), nameof(Child_on_the_other_desktop), ChildVariable);
        Assert.False(answer["shown"]!.GetValue<bool>(), "The other desktop reads as shown.");
        var step = answer["step"]!.AsObject();
        // No success is claimed, the command did not run, and the cause is the screen, not the item's name.
        Assert.False(step["success"]!.GetValue<bool>(), step.ToJsonString());
        Assert.Equal(0, answer["ran"]!.GetValue<int>());
        Assert.Contains(ComWorker.MenuNeedsScreen("Action"), step["message"]!.GetValue<string>());
        Assert.DoesNotContain("not found", step["message"]!.GetValue<string>());
    }

    // Does nothing in a normal run: only the test above starts it, on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        using var lab = new ActSpeedTests.SpeedLab();
        using var server = new McpStdioTests.Server(["--mcp", "--agent", "claude"]);
        server.Rpc("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "unshown-menu-test", version = "1" } });
        var look = SelfTest.Data(server.Rpc("tools/call", new { name = "look", arguments = new { window = lab.Window } }));
        var reply = SelfTest.Data(server.Rpc("tools/call", new { name = "act", arguments = new { window = lab.Window, observation = look["observation"]!.GetValue<string>(), steps = new[] { new { kind = "menu", path = "File > Action" } }, fallback = false } }));
        Thread.Sleep(300);
        var step = (reply["steps"] as JsonArray)?[0]?.DeepClone() ?? reply.DeepClone();
        OtherDesktop.WriteReport(report, new JsonObject { ["shown"] = !Capture.ScreenNotShown(), ["ran"] = lab.Count("menu"), ["step"] = step });
    }
}
