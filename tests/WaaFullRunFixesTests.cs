using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Fixes of 3.20.13, from the WindowsAgentArena full runs of 16-17/12/2026 (bench/waa-agent/failures-full.md).
public class WaaFullRunFixesTests
{
    // LibreOffice and VLC menus: Alt+letter goes in the background (WM_SYSKEYDOWN under the simulated state), as it went
    // for Chromium only; Alt alone, Windows' own Alt shortcuts and the Windows key are still refused.
    [Theory]
    [InlineData("alt+f")]
    [InlineData("Alt+e")]
    [InlineData("alt+shift+s")]
    public void Alt_with_a_letter_parses_for_a_background_window(string spec)
    {
        var (mods, vk, _) = Keys.ParseForWindow(0, spec);
        Assert.Contains(0x12, mods);
        Assert.NotEqual(0x12, vk);
    }

    [Theory]
    [InlineData("alt")]
    [InlineData("alt+tab")]
    [InlineData("alt+F4")]
    [InlineData("alt+space")]
    [InlineData("alt+Escape")]
    [InlineData("win+r")]
    public void Alt_alone_windows_own_alt_shortcuts_and_the_windows_key_stay_refused(string spec) =>
        Assert.Throws<BackgroundNotApplicableException>(() => Keys.ParseForWindow(0, spec));

    // A pop-up menu closes on any chosen item: its closing is « ~ », never ✓ (the command's effect is not read back).
    [Fact]
    public void A_popup_menu_that_closes_after_the_click_is_no_proof()
    {
        var closed = new JsonObject { ["status"] = "verified", ["mark"] = "✓", ["message"] = McpServer.ClosedProof };
        var outcome = new JsonObject { ["technique"] = "background:messages", ["effect"] = "sent" };
        var popup = McpServer.PopupClosedIsNoProof(Program.Popup, closed, outcome)!;
        Assert.Equal("~", popup["mark"]!.GetValue<string>());
        Assert.Equal(McpServer.PopupClosedNote, popup["message"]!.GetValue<string>());
        // A dialog's OK that closes its dialog stays a proof.
        Assert.Same(closed, McpServer.PopupClosedIsNoProof("Folder Options", closed, outcome));
    }

    // VS Code's Monaco keeps its input sink out of view: text and keys for a focused edit field go to the focus without
    // first scrolling it into view (« Target still out of view after scrolling »); a click still needs it shown.
    [Fact]
    public void Text_and_keys_for_a_focused_field_out_of_view_go_to_the_focus()
    {
        var sink = new JsonObject { ["role"] = "edit", ["focused"] = true, ["visible"] = false };
        Assert.True(McpServer.FocusedInputSink(new JsonObject { ["kind"] = "typeText" }, sink));
        Assert.True(McpServer.FocusedInputSink(new JsonObject { ["kind"] = "key" }, sink));
        Assert.False(McpServer.FocusedInputSink(new JsonObject { ["kind"] = "click" }, sink));
        Assert.False(McpServer.FocusedInputSink(new JsonObject { ["kind"] = "typeText" }, new JsonObject { ["role"] = "edit", ["focused"] = false }));
        Assert.False(McpServer.FocusedInputSink(new JsonObject { ["kind"] = "typeText" }, new JsonObject { ["role"] = "button", ["focused"] = true }));
    }

    // Only Qt's top-level windows get index clicks as points (their runtime ids change at every read).
    [Fact]
    public void Only_qt_windows_have_unstable_runtime_ids() => Assert.False(McpServer.UnstableRuntimeIds(0));

    // A point of the latest image goes on after a « ~ » step, like a step that names its own target; a point made from an
    // index (no runtime identity) or a place for the wheel does not.
    [Fact]
    public void A_point_of_the_latest_image_continues_a_batch_after_an_unconfirmed_step()
    {
        Assert.True(McpServer.PointOfLatestImage(new JsonObject { ["kind"] = "click", ["point"] = new JsonObject { ["x"] = 10, ["y"] = 20 }, ["screenshotId"] = "img-1" }));
        Assert.True(McpServer.PointOfLatestImage(new JsonObject { ["kind"] = "click", ["target"] = "120,45" }));
        Assert.False(McpServer.PointOfLatestImage(new JsonObject { ["kind"] = "click", ["x"] = 10, ["y"] = 20, ["placeOnly"] = true, ["indexAsPoint"] = true }));
        Assert.False(McpServer.PointOfLatestImage(new JsonObject { ["kind"] = "key", ["key"] = "Return" }));
    }
}
