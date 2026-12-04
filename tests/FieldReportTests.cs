// Faults reported from real use between 27/11 and 03/12/2026, each pinned by an offline check: no window is shown and no
// input is sent.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

public class FieldReportTests
{
    // Every kind the schema offers is run by the engine, and an unknown one is refused with the list (an AI without the
    // step schema sent {"do":"invoke"} and read only "Unsupported native action invoke").
    [Fact]
    public void Step_kinds_of_the_schema_run_and_an_unknown_kind_lists_them()
    {
        foreach (var kind in McpServer.StepKinds) McpServer.StepKind(kind);
        var refused = Assert.Throws<InvalidOperationException>(() => McpServer.StepKind("invoke"));
        Assert.StartsWith("Unsupported native action invoke", refused.Message);
        foreach (var kind in McpServer.StepKinds) Assert.Contains(kind, refused.Message);
    }

    // kind skips the older form's translation: its check would be dropped silently, so the pair is refused before anything.
    [Fact]
    public void A_kind_step_with_an_older_check_is_refused()
    {
        var step = new JsonObject { ["kind"] = "click", ["target"] = "OK", ["check"] = new JsonObject { ["target"] = "OK", ["checked"] = true } };
        var refused = Assert.Throws<InvalidOperationException>(() => McpServer.NormalizeStep(null!, null!, step));
        Assert.Contains("expect", refused.Message);
    }

    // The three profiles receive the same, complete step schema.
    [Fact]
    public void The_three_profiles_get_the_same_step_schema()
    {
        var steps = new[] { "claude", "codex", "antigravity" }.Select(agent =>
            McpServer.BuildToolsList(agent).OfType<JsonObject>().Single(t => t["name"]!.GetValue<string>() == "act")["inputSchema"]!["properties"]!["steps"]!).ToList();
        Assert.All(steps, s => Assert.Equal(steps[0].ToJsonString(), s.ToJsonString()));
        Assert.Equal(["kind"], steps[0]["items"]!["required"].Strings());
        Assert.Equal(McpServer.StepKinds, steps[0]["items"]!["properties"]!["kind"]!["enum"].Strings());
    }

    // A web field of WebView2 inside another application (Feedback Hub) is typed through UI Automation Value in the
    // background; Chromium's own windows keep their simulated-activation route, classic controls their messages.
    [Fact]
    public void Embedded_web_fields_are_typed_through_ui_automation()
    {
        Assert.True(Program.UiaTypingApplies("Chrome", "edit", chromiumWindow: false));
        Assert.True(Program.UiaTypingApplies("Chrome", "document", chromiumWindow: false));
        Assert.False(Program.UiaTypingApplies("Chrome", "edit", chromiumWindow: true));
        Assert.True(Program.UiaTypingApplies("XAML", "edit", chromiumWindow: false));
        Assert.True(Program.UiaTypingApplies("WPF", "combobox", chromiumWindow: false));
        Assert.False(Program.UiaTypingApplies("Win32", "edit", chromiumWindow: false));
        Assert.False(Program.UiaTypingApplies("WinForm", "edit", chromiumWindow: false));
        Assert.False(Program.UiaTypingApplies("Chrome", "button", chromiumWindow: false));
    }

    // A link handled by a Store app names that app's new window (feedback-hub: opened its window in 3 s, unattributed).
    [Fact]
    public void A_link_window_of_a_store_app_is_attributed_by_its_app_id()
    {
        const string hub = "Microsoft.WindowsFeedbackHub_8wekyb3d8bbwe!App";
        Assert.True(McpServer.LinkWindowMatches(true, hub, null, hub, () => throw new InvalidOperationException("no executable to compare")));
        Assert.True(McpServer.LinkWindowMatches(true, hub.ToLowerInvariant(), null, hub, () => false));
        Assert.False(McpServer.LinkWindowMatches(false, hub, null, hub, () => false));
        Assert.False(McpServer.LinkWindowMatches(true, "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", null, hub, () => false));
        Assert.True(McpServer.LinkWindowMatches(true, @"process:C:\x\chrome.exe", @"C:\x\chrome.exe", null, () => true));
        Assert.False(McpServer.LinkWindowMatches(true, @"process:C:\x\chrome.exe", null, null, () => true));
    }

    // A window command with an unknown outcome keeps the real cause of its failure.
    [Fact]
    public void An_unconfirmed_window_command_keeps_its_cause()
    {
        var outcome = McpServer.WindowCommandUnconfirmed("front", new InvalidOperationException("The display is off (screen asleep)."));
        Assert.Equal("sent-unconfirmed", outcome["status"]!.GetValue<string>());
        Assert.Equal("The display is off (screen asleep).", outcome["cause"]!.GetValue<string>());
        Assert.Contains("The display is off (screen asleep)", outcome["message"]!.GetValue<string>());
        Assert.Contains("No automatic replay", outcome["message"]!.GetValue<string>());
    }

    // WinUI 3 and XAML Islands apps are named as such, not Win32; Explorer's small header bridge does not count.
    [Fact]
    public void Winui_windows_are_named_winui()
    {
        Assert.Equal("WinUI", McpServer.FrameworkOf("WinUIDesktopWin32WindowClass", () => 0));
        Assert.Equal("WinUI", McpServer.FrameworkOf("Notepad", () => 0.98));
        Assert.Equal("WinUI", McpServer.FrameworkOf("CASCADIA_HOSTING_WINDOW_CLASS", () => 0.95));
        Assert.Equal("Win32", McpServer.FrameworkOf("CabinetWClass", () => 0.12));
        Assert.Equal("Win32", McpServer.FrameworkOf("Notepad", () => 0));
        Assert.Equal("UWP", McpServer.FrameworkOf("ApplicationFrameWindow", () => throw new InvalidOperationException("not read")));
        Assert.Equal("WPF", McpServer.FrameworkOf("HwndWrapper[app;;1]", () => throw new InvalidOperationException("not read")));
        Assert.Equal("Chromium", McpServer.FrameworkOf("Chrome_WidgetWin_1", () => throw new InvalidOperationException("not read")));
    }
}
