using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Review of the Windows system apps absent from the bench (01/12/2026: Notepad, Terminal, Clock, Microsoft Store,
// Calculator, Settings, Photos, Feedback Hub), WinUI 3 / AppWindow / UWP families.
public class SystemAppFamiliesTests
{
    static readonly McpServer.LaunchPresence Shown = McpServer.LaunchPresence.Shown,
        HiddenStore = McpServer.LaunchPresence.HiddenStore, Invisible = McpServer.LaunchPresence.Invisible;

    static (List<string> Windows, bool Fresh)? Pick((string Name, bool New, McpServer.LaunchPresence Presence)[] windows, bool settled, bool patient) =>
        McpServer.LaunchAttribution(windows, w => w.New, w => w.Presence, settled, patient) is { } p ? (p.Windows.Select(w => w.Name).ToList(), p.Fresh) : null;

    static void Expect((List<string> Windows, bool Fresh)? pick, bool fresh, params string[] names)
    {
        Assert.NotNull(pick);
        Assert.Equal(names, pick.Value.Windows);
        Assert.Equal(fresh, pick.Value.Fresh);
    }

    [Fact]
    public void A_launch_never_names_a_hidden_helper_window_created_before_the_apps_own()
    {
        // Notepad: "GDI+ Window (Notepad.exe)" comes first, invisible; the launch waits for the real window.
        var helperOnly = new[] { ("GDI+ Window (Notepad.exe)", true, Invisible) };
        Assert.Null(Pick(helperOnly, settled: false, patient: false));
        Assert.Null(Pick(helperOnly, settled: true, patient: true));
        // Terminal: its hidden "Windows Terminal" and its real window, both new: only the real one is named.
        var terminal = new[] { ("Windows Terminal", true, Invisible), ("Terminal", true, Shown) };
        Expect(Pick(terminal, settled: false, patient: false), true, "Terminal");
    }

    [Fact]
    public void A_cloaked_store_window_is_named_only_when_nothing_shown_came_in_time()
    {
        // Clock: its CoreWindow shows cloaked before ApplicationFrameHost frames it; the frame is the window to name.
        var starting = new[] { ("Horloge core", true, HiddenStore) };
        Assert.Null(Pick(starting, settled: true, patient: false));
        var framed = new[] { ("Horloge core", true, HiddenStore), ("Horloge", true, Shown) };
        Expect(Pick(framed, settled: false, patient: false), true, "Horloge");
        // A suspended Store app that stays hidden: its window, only once patient.
        Expect(Pick(starting, settled: true, patient: true), true, "Horloge core");
    }

    [Fact]
    public void An_existing_shown_window_is_named_after_the_settling_delay_as_a_weaker_proof()
    {
        var reused = new[] { ("Paramètres", false, Shown) };
        Assert.Null(Pick(reused, settled: false, patient: false));
        Expect(Pick(reused, settled: true, patient: false), false, "Paramètres");
    }

    [Fact]
    public void A_program_that_hands_over_to_a_packaged_app_returns_that_apps_only_new_window_as_a_candidate()
    {
        // System32\calc.exe: ShellExecute("ms-calculator:") then exit; the Calculator window is born after the launch.
        Assert.Equal(42L, McpServer.LaunchHandOff<long>(ownWindows: 0, settled: true, bornAfter: [42L]));
        // Not before the settling delay, never beside a window of the program itself, never among several.
        Assert.Null(McpServer.LaunchHandOff<long>(ownWindows: 0, settled: false, bornAfter: [42L]));
        Assert.Null(McpServer.LaunchHandOff<long>(ownWindows: 1, settled: true, bornAfter: [42L]));
        Assert.Null(McpServer.LaunchHandOff<long>(ownWindows: 0, settled: true, bornAfter: [42L, 43L]));
        Assert.Null(McpServer.LaunchHandOff<long>(ownWindows: 0, settled: true, bornAfter: []));
    }

    [Fact]
    public void The_focused_element_and_the_full_tree_name_the_published_indices()
    {
        // Calculator, 01/12/2026: "focused_element": "14 text L'affichage est 0" beside the element published [15].
        var snapshot = new JsonObject
        {
            ["processStartedUtc"] = "2026-12-01T20:57:21Z", ["revision"] = "calc",
            ["accessibility"] = new JsonObject
            {
                ["tree"] = "0 window Calculatrice\r\n  1 text (offscreen) L’expression est \r\n  2 text L’affichage est 0\r\n",
                ["focused_element"] = "2 text L’affichage est 0",
            },
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Calculatrice", ["runtimeId"] = new JsonArray(1), ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 1, ["role"] = "text", ["name"] = "L’expression est ", ["runtimeId"] = new JsonArray(2), ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 2, ["role"] = "text", ["name"] = "L’affichage est 0", ["runtimeId"] = new JsonArray(3), ["ancestors"] = new JsonArray(0) }),
        };
        var state = new McpServer.SessionState("claude");
        McpServer.PublishNativeIndices(state, snapshot, McpServer.LookMemory(state, 100, snapshot));
        var display = snapshot["elements"]!.AsArray().OfType<JsonObject>().Single(e => e["name"]!.GetValue<string>() == "L’affichage est 0");
        var id = display["index"]!.GetValue<int>();
        Assert.NotEqual(2, id);
        Assert.Equal($"{id} text L’affichage est 0", snapshot["accessibility"]!["focused_element"]!.GetValue<string>());
        var tree = snapshot["accessibility"]!["tree"]!.GetValue<string>();
        Assert.Contains($"\r\n  {id} text L’affichage est 0\r\n", tree);
        Assert.StartsWith($"{snapshot["elements"]![0]!["index"]} window Calculatrice\r\n", tree);
    }

    [Fact]
    public void Renumbering_leaves_lines_without_a_known_leading_index_unchanged()
    {
        var map = new Dictionary<int, int> { [3] = 7 };
        Assert.Equal("    7 button OK", McpServer.RenumberLine("    3 button OK", map));
        Assert.Equal("4 button OK", McpServer.RenumberLine("4 button OK", map));
        Assert.Equal("", McpServer.RenumberLine("", map));
        Assert.Equal("3", McpServer.RenumberLine("3", map));
        Assert.Equal("button 3 OK", McpServer.RenumberLine("button 3 OK", map));
    }
}
