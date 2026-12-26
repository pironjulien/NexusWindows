using System.Diagnostics;

// A menu bar a Chromium or Electron page draws itself (VS Code's « File », « Edit »…), walked in the background: its items
// publish no UI Automation pattern, a posted click is ignored and a key would bring the window in front, but Chromium runs
// the MSAA default action of any page element as a click of that element (lab of 22/12/2026, VS Code behind Notepad:
// « File > Preferences > Settings » opened the settings, the foreground and the mouse untouched). Each item is found by its
// name in the window's own tree, the next one only among the items its parent's opening added.
static class PageMenu
{
    const int OpenWaitMs = 2500;
    const string Modifier = @"(ctrl|control|shift|alt|altgr|windows|win|cmd|meta|super|strg|maj|umschalt|option)";
    static readonly System.Text.RegularExpressions.Regex ShortcutTail = new($@"^(({Modifier}\+)+\S+|F\d{{1,2}})(\s+(({Modifier}\+)+\S+|\S+))?$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // Whether an item's name is this label, alone or followed by its shortcut (« Save All Ctrl+K S »): never a part of a label.
    internal static bool Named(string name, string label)
    {
        // A ticked item begins with its tick, a glyph of the icon font (« \uEAB2 Auto Save »).
        static string Flat(string text) => string.Join(' ', string.Concat(text.Where(c => char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.PrivateUse)).Replace("…", "...").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var (shown, wanted) = (Flat(name), Flat(label));
        if (wanted.Length == 0 || !shown.StartsWith(wanted, StringComparison.OrdinalIgnoreCase)) return false;
        return shown.Length == wanted.Length || shown[wanted.Length] == ' ' && ShortcutTail.IsMatch(shown[(wanted.Length + 1)..]);
    }
    // The one item of that name; else the one whose name only adds an ellipsis (« Command Palette... » asked without it), as in
    // the other kinds of menus.
    internal static Node? Only(List<Node> items, string label)
    {
        var named = items.Where(n => Named(n.Name, label)).ToList();
        if (named.Count == 0) named = items.Where(n => Named(n.Name, label.TrimEnd() + "...")).ToList();
        return named.Count == 1 ? named[0] : null;
    }

    // An item's name without its trailing shortcut: « Reply all Ctrl+Shift+R » is judged as « Reply all » too.
    internal static string WithoutShortcut(string name)
    {
        var words = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        for (var i = 1; i < words.Length; i++)
            if (ShortcutTail.IsMatch(string.Join(' ', words[i..]))) return string.Join(' ', words[..i]);
        return name;
    }

    // An item to tick (« Auto Save ») is a check box or a radio button of the menu for UI Automation.
    internal static bool IsItem(Node node, List<Node> nodes) => node.Role == "menuitem" ||
        node.Role is "checkbox" or "radio" && node.Ancestors.Length > 0 && nodes[node.Ancestors[^1]].Role is "menu" or "group" && node.Ancestors.Any(i => nodes[i].Role is "menu" or "menubar");
    static string Key(Node node) => string.Join('.', node.RuntimeId);
    static bool InBar(Node item, List<Node> nodes) => item.Ancestors.Reverse().Select(i => nodes[i].Role).FirstOrDefault(r => r is "menubar" or "menu") == "menubar";

    // An element drawn by the page itself (under its RootWebArea document), not by the browser's own toolbar or menus.
    internal static bool InPage(Node item, List<Node> nodes) => item.FrameworkId == "Chrome" && item.Ancestors.Any(i => nodes[i].Role == "document" && nodes[i].AutomationId.Equals("RootWebArea", StringComparison.OrdinalIgnoreCase));

    // The highlighted option of a page's list (VS Code's command palette, a site's suggestions): already selected, so
    // SelectionItem.Select does nothing, while a click chooses it. Its MSAA default action is that click. Never in a list that
    // accepts several selections: there the option was really chosen (the engine's own click gives it the focus), and one more
    // click takes it off (lab of 26/12/2026, 6 of 6).
    internal static bool HighlightedOption(Node item, List<Node> nodes) => item.Role == "listitem" && item.Selected == true && item.Focused && InPage(item, nodes)
        && !item.Ancestors.Any(i => nodes[i].MultiSelect);

    // The page's own menu bar item of that name, null when the window has none (another kind of menu, or no menu).
    internal static Node? BarItem(List<Node> nodes, string label)
    {
        var found = nodes.Where(n => n.FrameworkId == "Chrome" && n.Role == "menuitem" && InBar(n, nodes) && Named(n.Name, label)).ToList();
        return found.Count == 1 ? found[0] : null;
    }

    internal static ProgramMenuByNamesJson4 Walk(nint window, string path)
    {
        var segments = path.Split('>', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0) throw new InvalidOperationException("Invalid menu path");
        if (!Win32.IsWindowEnabled(window)) throw new ActionRefusedException("Window is disabled (a modal dialog may be open)");
        var before = Win32.Probe(); var pressed = before; // the last press: what the user did earlier says nothing of its dialog
        HashSet<string> known, resting;
        Node item;
        string mechanism;
        using (var tree = ComUia.Shared.ReadTree(window))
        {
            item = BarItem(tree.Nodes, segments[0]) ?? throw new BackgroundNotApplicableException($"No menu « {segments[0]} » in this window's menu bar: nothing was sent");
            (known, resting) = (Items(tree.Nodes), Resting(tree.Nodes));
            Program.InputStarted = true; // a refusal of this first press takes it back (FirstCall): nothing was sent
            pressed = Win32.Probe();
            mechanism = Program.PressPageItem(window, item).Mechanism;
        }
        for (var i = 1; i < segments.Length; i++)
        {
            var (found, shown, closed) = Next(window, known, segments[i]);
            // The menu was open already: the press closed it, and one more opens it again.
            if (found == null && closed && i == 1)
            {
                Repress(window, segments[0], known, resting);
                (found, shown, _) = Next(window, known, segments[i]);
            }
            if (found == null)
            {
                Close(window, segments[0], resting);
                throw new InvalidOperationException(shown.Count(n => Named(n, segments[i])) > 1 ? $"« {segments[i]} » shows several times in the menu « {segments[i - 1]} »: the menu was closed, nothing else was clicked"
                    : shown.Count == 0 ? $"The menu « {segments[i - 1]} » showed no item after its click; outcome unknown"
                    : $"No item « {segments[i]} » in the menu « {segments[i - 1]} » (it shows: {string.Join(" | ", shown.Take(40))}): the menu was closed, nothing else was clicked");
            }
            if (found.Disabled)
            {
                Close(window, segments[0], resting);
                throw new InvalidOperationException($"The item « {segments[i]} » is greyed: the menu was closed, nothing else was clicked");
            }
            known.UnionWith(shown.Keys);
            pressed = Win32.Probe();
            try { mechanism = Press(window, found); }
            catch (Exception error) when (error is BackgroundNotApplicableException or ActionRefusedException)
            {
                Close(window, segments[0], resting);
                throw new InvalidOperationException($"The item « {segments[i]} » could not be pressed ({error.Message}): the menu was closed, no command was run");
            }
        }
        // « Open File... »: its dialog comes in front up to 1.5 s later and is put back behind, as after a click.
        Program.WatchOpenedDialog(window, pressed.Foreground, pressed.LastInput);
        Thread.Sleep(Program.ActivationWatchMs);
        var after = Win32.Probe();
        return new ProgramMenuByNamesJson4(ok: true, technique: "background:uia", mechanism: mechanism, effect: "sent",
            foregroundTaken: after.Foreground != before.Foreground && after.Foreground != 0 && Win32.ProcessOf(after.Foreground) == Win32.ProcessOf(window),
            cursorMoved: before.Cursor.X != after.Cursor.X || before.Cursor.Y != after.Cursor.Y, inputDuringAction: before.LastInput != after.LastInput,
            foreground: new ProgramRunActionJson2(before: (long)before.Foreground, after: (long)after.Foreground, watchFrom: null));
    }

    // The items that appeared since `known`, and the one of that name among them, waited for until the list is stable.
    sealed class Shown : List<string> { public List<string> Keys = []; }
    static (Node? Found, Shown Items, bool Closed) Next(nint window, HashSet<string> known, string label)
    {
        var clock = Stopwatch.StartNew(); var previous = -1; Shown shown = []; var left = 0; Node? last = null;
        while (clock.ElapsedMilliseconds < OpenWaitMs)
        {
            EmergencyStop.ThrowIfStopped();
            Thread.Sleep(80);
            using var tree = ComUia.Shared.ReadTree(window);
            var items = tree.Nodes.Where(n => n.FrameworkId == "Chrome" && IsItem(n, tree.Nodes)).ToList();
            var added = items.Where(n => !known.Contains(Key(n))).ToList();
            left = items.Count(n => known.Contains(Key(n)));
            shown = [.. added.Select(n => n.Name)]; shown.Keys = [.. added.Select(Key)];
            if (added.Count == 0 && left < known.Count && clock.ElapsedMilliseconds > 400) return (null, shown, true);
            last = Only(added, label);
            if (added.Count > 0 && added.Count == previous) return (last, shown, false);
            previous = added.Count;
        }
        return (last, shown, shown.Count == 0 && left < known.Count);
    }

    static HashSet<string> Items(List<Node> nodes) => nodes.Where(n => n.FrameworkId == "Chrome" && IsItem(n, nodes)).Select(Key).ToHashSet(StringComparer.Ordinal);
    // The items outside the menu bar that show without any menu open (a page's side list may be a role=menu).
    static HashSet<string> Resting(List<Node> nodes) => nodes.Where(n => n.FrameworkId == "Chrome" && IsItem(n, nodes) && !InBar(n, nodes)).Select(Key).ToHashSet(StringComparer.Ordinal);
    // A press after the first one: whatever it answers, input has been sent.
    static string Press(nint window, Node item)
    {
        try { return Program.PressPageItem(window, item).Mechanism; }
        finally { Program.InputStarted = true; }
    }
    static void Repress(nint window, string bar, HashSet<string> known, HashSet<string> resting)
    {
        using var tree = ComUia.Shared.ReadTree(window);
        known.Clear(); known.UnionWith(Items(tree.Nodes));
        resting.Clear(); resting.UnionWith(Resting(tree.Nodes));
        if (BarItem(tree.Nodes, bar) is { } item) Press(window, item);
    }
    // The bar item toggles its menu: pressed again only while items the walk opened still show, then read back closed.
    static void Close(nint window, string bar, HashSet<string> resting)
    {
        bool Showing(List<Node> nodes) => Resting(nodes).Any(key => !resting.Contains(key));
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using (var tree = ComUia.Shared.ReadTree(window))
            {
                if (!Showing(tree.Nodes)) return;
                if (BarItem(tree.Nodes, bar) is not { } item) break;
                Press(window, item);
            }
            Thread.Sleep(350);
        }
        using var last = ComUia.Shared.ReadTree(window);
        if (Showing(last.Nodes))
            throw new InvalidOperationException("A menu opened for the search could not be closed; outcome unknown");
    }
}
