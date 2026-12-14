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
    public void Two_elements_described_identically_keep_distinct_published_indices()
    {
        // Programs and Features, 13/12/2026: two list rows a provider describes identically made the look fail with "An
        // item with the same key has already been added".
        JsonObject Snapshot() => new()
        {
            ["processStartedUtc"] = "2026-12-13T21:00:00Z", ["revision"] = "appwiz",
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Programmes", ["runtimeId"] = new JsonArray(1), ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 1, ["role"] = "text", ["name"] = "", ["runtimeId"] = new JsonArray(), ["ancestors"] = new JsonArray(0) },
                new JsonObject { ["index"] = 2, ["role"] = "text", ["name"] = "", ["runtimeId"] = new JsonArray(), ["ancestors"] = new JsonArray(0) }),
        };
        var state = new McpServer.SessionState("claude");
        var first = Snapshot();
        McpServer.PublishNativeIndices(state, first, McpServer.LookMemory(state, 100, first));
        var ids = first["elements"]!.AsArray().Select(e => e!["index"]!.GetValue<int>()).ToList();
        Assert.Equal(3, ids.Distinct().Count());
        // The same window read again keeps the same numbers.
        var second = Snapshot();
        McpServer.PublishNativeIndices(state, second, McpServer.LookMemory(state, 100, second));
        Assert.Equal(ids, second["elements"]!.AsArray().Select(e => e!["index"]!.GetValue<int>()).ToList());
    }

    [Fact]
    public void Check_aims_at_the_toggle_beside_a_breadcrumb_of_the_same_name()
    {
        // Settings, 13/12/2026: the page's breadcrumb button and its toggle are both « Notifications ».
        var snapshot = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 47, ["role"] = "button", ["name"] = "Notifications", ["ancestors"] = new JsonArray() },
                new JsonObject { ["index"] = 54, ["role"] = "button", ["name"] = "Notifications", ["checked"] = true, ["ancestors"] = new JsonArray() }),
        };
        Assert.Equal(54, McpServer.ResolveTarget(snapshot, JsonValue.Create("Notifications")!, toggle: true)["index"]!.GetValue<int>());
        // A plain click stays ambiguous: nothing tells which one is meant.
        Assert.Throws<ActionRefusedException>(() => McpServer.ResolveTarget(snapshot, JsonValue.Create("Notifications")!));
    }

    [Fact]
    public void A_browser_page_is_read_in_front_only_after_the_user_agreed()
    {
        // The user's decision of 14/12/2026: never the foreground without asking, even for one brief read.
        Assert.False(ChromiumReveal.ActivationDue(allowed: false, browser: true, foreground: false, minimized: false, cloaked: false));
        Assert.True(ChromiumReveal.ActivationDue(allowed: true, browser: true, foreground: false, minimized: false, cloaked: false));
        Assert.False(ChromiumReveal.ActivationDue(true, true, foreground: true, false, false)); // already in front: nothing to start
        Assert.False(ChromiumReveal.ActivationDue(true, true, false, minimized: true, false)); // minimized by the user: left alone
        Assert.False(ChromiumReveal.ActivationDue(true, true, false, false, cloaked: true)); // on another virtual desktop
        Assert.False(ChromiumReveal.ActivationDue(true, browser: false, false, false, false)); // an Electron app or a dialog
        // The hand-off: NexusBrowser offered only for Chrome (it drives Chrome only), the read in front only after a yes.
        var fr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        Assert.Contains("NexusBrowser", HandOff.Browser(offerNexusBrowser: true, fr));
        Assert.DoesNotContain("NexusBrowser", HandOff.Browser(offerNexusBrowser: false, fr));
        Assert.Contains("foreground:true", HandOff.BrowserThen);
        Assert.Contains("Only after the user's yes", HandOff.BrowserThen);
    }

    [Fact]
    public void File_Explorer_paste_goes_through_the_shell_only_for_its_own_paste_button()
    {
        // The label is the shell's own (shell32 string 31380), in the display language.
        Assert.True(Explorer.PasteDue("CabinetWClass", "button", "Coller", "Coller"));
        Assert.False(Explorer.PasteDue("CabinetWClass", "button", "Copier", "Coller"));   // another command
        Assert.False(Explorer.PasteDue("Notepad", "button", "Coller", "Coller"));         // not File Explorer
        Assert.False(Explorer.PasteDue("CabinetWClass", "menuitem", "Coller", "Coller")); // a context menu item: unchanged
        Assert.False(Explorer.PasteDue("CabinetWClass", "button", "", ""));               // label unreadable: unchanged
        Assert.False(string.IsNullOrEmpty(Explorer.PasteLabel()));
    }

    [Fact]
    public void Every_role_the_look_prints_qualifies_a_name()
    {
        // File Explorer's column header, shown as « splitbutton "Modifié le" » (WindowsAgentArena suite of 14/12/2026).
        var snapshot = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 29, ["role"] = "splitbutton", ["name"] = "Modifié le", ["ancestors"] = new JsonArray(25, 26) },
                new JsonObject { ["index"] = 37, ["role"] = "edit", ["name"] = "Modifié le", ["ancestors"] = new JsonArray(25, 35) }),
        };
        Assert.Equal(29, McpServer.ResolveTarget(snapshot, JsonValue.Create("splitbutton:Modifié le")!)["index"]!.GetValue<int>());
        Assert.Equal(37, McpServer.ResolveTarget(snapshot, JsonValue.Create("edit:Modifié le")!)["index"]!.GetValue<int>());
        // An unknown prefix stays part of the name.
        Assert.Throws<ActionRefusedException>(() => McpServer.ResolveTarget(snapshot, JsonValue.Create("truc:Modifié le")!));
    }

    [Fact]
    public void A_target_a_previous_step_brings_is_told_apart_by_what_its_step_does()
    {
        // Settings > Notifications reached by the batch's previous click: the breadcrumb button and the toggle share the name.
        var found = new List<JsonObject>
        {
            new() { ["index"] = 47, ["role"] = "button", ["name"] = "Notifications" },
            new() { ["index"] = 54, ["role"] = "button", ["name"] = "Notifications", ["checked"] = true, ["automationId"] = "Toggle" },
        };
        Assert.Equal(54, McpServer.ByIntent(found, "toggle")!["index"]!.GetValue<int>());
        Assert.Null(McpServer.ByIntent(found, ""));
        var zone = new List<JsonObject> { new() { ["index"] = 53, ["role"] = "group", ["name"] = "Fuseau horaire" }, new() { ["index"] = 64, ["role"] = "combobox", ["name"] = "Fuseau horaire" } };
        Assert.Equal(64, McpServer.ByIntent(zone, "select")!["index"]!.GetValue<int>());
    }

    [Fact]
    public void A_control_and_the_parts_inside_it_that_repeat_its_name_are_one_target()
    {
        // Settings > System, WindowsAgentArena suite of 14/12/2026: the list item « Notifications » holds a group and a
        // text of the same name; look shows one element, and a click on the name aims at the list item.
        var snapshot = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 63, ["role"] = "listitem", ["name"] = "Notifications", ["ancestors"] = new JsonArray(1, 2) },
                new JsonObject { ["index"] = 64, ["role"] = "group", ["name"] = "Notifications", ["ancestors"] = new JsonArray(1, 2, 63) },
                new JsonObject { ["index"] = 65, ["role"] = "text", ["name"] = "Notifications", ["ancestors"] = new JsonArray(1, 2, 63, 64) }),
        };
        Assert.Equal(63, McpServer.ResolveTarget(snapshot, JsonValue.Create("Notifications")!)["index"]!.GetValue<int>());
        // A Settings card (a group) named like the combo box inside it: the combo box is meant.
        var card = new JsonObject
        {
            ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 57, ["role"] = "group", ["name"] = "Personnaliser votre arrière-plan", ["ancestors"] = new JsonArray(1) },
                new JsonObject { ["index"] = 58, ["role"] = "text", ["name"] = "Personnaliser votre arrière-plan", ["ancestors"] = new JsonArray(1, 57) },
                new JsonObject { ["index"] = 60, ["role"] = "combobox", ["name"] = "Personnaliser votre arrière-plan", ["ancestors"] = new JsonArray(1, 57) }),
        };
        Assert.Equal(60, McpServer.ResolveTarget(card, JsonValue.Create("Personnaliser votre arrière-plan")!)["index"]!.GetValue<int>());
        // Two controls side by side (neither inside the other) stay ambiguous.
        snapshot["elements"]!.AsArray().Add(new JsonObject { ["index"] = 70, ["role"] = "button", ["name"] = "Notifications", ["ancestors"] = new JsonArray(1, 2) });
        Assert.Throws<ActionRefusedException>(() => McpServer.ResolveTarget(snapshot, JsonValue.Create("Notifications")!));
    }

    [Fact]
    public void An_unnamed_control_with_an_identity_is_aimed_at_by_its_role_and_runtime_id()
    {
        // regedit's address bar: an edit without name or id, 13/12/2026.
        var bar = new JsonObject { ["index"] = 14, ["role"] = "edit", ["name"] = "", ["runtimeId"] = new JsonArray(42, 7) };
        Assert.Equal("{\"role\":\"edit\"}", McpServer.SelectorOf(bar).ToJsonString());
        // Without a runtime id nothing would tell it apart later: still refused.
        Assert.Throws<InvalidOperationException>(() => McpServer.SelectorOf(new JsonObject { ["role"] = "pane", ["name"] = "" }));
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

    [Fact]
    public void A_control_panel_applet_host_is_a_hand_over_candidate()
    {
        var system = Environment.SystemDirectory;
        Assert.True(McpServer.WindowsHostApp("process:" + Path.Combine(system, "rundll32.exe")));
        Assert.True(McpServer.WindowsHostApp("process:" + Path.Combine(system, "MMC.EXE")));
        Assert.False(McpServer.WindowsHostApp("process:C:\\Temp\\rundll32.exe"));
        Assert.False(McpServer.WindowsHostApp("process:" + Path.Combine(system, "notepad.exe")));
        Assert.False(McpServer.WindowsHostApp("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"));
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        Assert.True(McpServer.ControlPanelHandOff(Path.Combine(Environment.SystemDirectory, "control.exe"), "process:" + Path.Combine(windows, "explorer.exe")));
        Assert.False(McpServer.ControlPanelHandOff(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "process:" + Path.Combine(windows, "explorer.exe")));
    }
}
