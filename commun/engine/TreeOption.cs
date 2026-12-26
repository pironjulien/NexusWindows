// An option drawn in a Win32 tree view of a dialog box (Folder Options' « Afficher les fichiers, dossiers et lecteurs
// cachés », Internet Options' Advanced tab): clicked by the tree view's own messages, without UI Automation and without
// the foreground. Through UI Automation, its MSAA proxy took the focus to bring the item into view or select it, and
// Windows put the dialog in front and left it there (WindowsAgentArena, 15/12/2026; omnibox probe folderopts-select,
// 3 of 3). Here the item is found from its runtime id (Locate: the low 32 bits of its handle, or an MSAA child id
// or its handle), selected by the tree view itself (TVM_SELECTITEM, which scrolls it into view without the
// focus), then Space is posted to the tree view: the tree (a check box tree) or the dialog (an options tree, which toggles
// its selected option on TVN_KEYDOWN) changes the option exactly as for a person's Space, and the dialog's own OK or Apply
// writes it. The option's checked state (MSAA) is read back by the step's postcondition. A plain item is only selected.
// The open dialog is never bypassed: the option changes in that dialog, which the user sees, and only its own OK applies
// it (writing the setting behind it while the dialog stays open would be overwritten by its OK: probe hidden-api-open).
static class TreeOption
{
    const uint TVM_GETNEXTITEM = 0x110A, TVM_SELECTITEM = 0x110B, TVM_MAPACCIDTOHTREEITEM = 0x112A;
    const uint WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101;
    const int TVGN_CARET = 9, VK_SPACE = 0x20;
    internal const string Toggled = "TVM_SELECTITEM+Space", Selected = "TVM_SELECTITEM: selection read back",
        AlreadyChosen = "radio option already chosen: nothing sent", AlreadyInState = "box already in that state: nothing sent";

    // The tree view and the item named by a UI Automation runtime id of the MSAA proxy, [.., 42, tree, 4, id, ..]
    // (UiaAppendRuntimeId's 42, the window, OBJID_CLIENT, the item): in Folder Options the id is the low 32 bits of the
    // item's handle (omnibox probe hidden-tree, 15/12/2026: TVM_MAPACCIDTOHTREEITEM knew none of them), elsewhere it may
    // be the MSAA child id the tree view maps. The tree is walked by handles (TVGN_ROOT, CHILD, NEXT; no memory read in
    // the application): exactly one item must carry that id, otherwise nothing is sent.
    internal static (nint Tree, nint Item)? Locate(IReadOnlyList<int> runtimeId)
    {
        for (var k = 0; k + 3 < runtimeId.Count; k++)
        {
            if (runtimeId[k] != 42 || runtimeId[k + 2] != 4 || runtimeId[k + 3] == 0) continue;
            var tree = (nint)runtimeId[k + 1];
            if (tree == 0 || !Win32.ClassName(tree).Equals("SysTreeView32", StringComparison.OrdinalIgnoreCase)) continue;
            var id = runtimeId[k + 3];
            var matches = Items(tree).Where(item => (int)(long)item == id).Take(2).ToList();
            if (matches.Count == 1) return (tree, matches[0]);
            if (matches.Count == 0 && Win32.Send(tree, TVM_MAPACCIDTOHTREEITEM, id) is { } mapped and not 0) return (tree, mapped);
            return null;
        }
        return null;
    }
    const int TVGN_ROOT = 0, TVGN_NEXT = 1, TVGN_CHILD = 4, MaxItems = 20000;
    static IEnumerable<nint> Items(nint tree)
    {
        var pending = new Stack<nint>();
        if ((Win32.Send(tree, TVM_GETNEXTITEM, TVGN_ROOT) ?? 0) is var root and not 0) pending.Push(root);
        for (var count = 0; pending.Count > 0 && count < MaxItems; count++)
        {
            var item = pending.Pop();
            yield return item;
            if ((Win32.Send(tree, TVM_GETNEXTITEM, TVGN_NEXT, item) ?? 0) is var next and not 0) pending.Push(next);
            if ((Win32.Send(tree, TVM_GETNEXTITEM, TVGN_CHILD, item) ?? 0) is var child and not 0) pending.Push(child);
        }
    }
    static nint? Tree(IReadOnlyList<int> runtimeId)
    {
        for (var k = 0; k + 1 < runtimeId.Count; k++)
            if (runtimeId[k] == 42 && (nint)runtimeId[k + 1] is var tree and not 0 && Win32.ClassName(tree).Equals("SysTreeView32", StringComparison.OrdinalIgnoreCase)) return tree;
        return null;
    }
    internal static bool InDialog(nint tree) => Win32.ClassName(Win32.GetAncestor(tree, Win32.GA_ROOT)) == "#32770";
    // Applies to an item of a tree view in a dialog box: the guard of an out-of-view item lets this route bring it into view.
    internal static bool Applies(IReadOnlyList<int> runtimeId) => Tree(runtimeId) is { } tree && InDialog(tree);

    // State image of an item of a check box tree (TVS_CHECKBOXES): 1 unchecked, 2 checked, 0 none.
    static int StateImage(nint tree, nint item) => (int)(((Win32.Send(tree, 0x1127 /* TVM_GETITEMSTATE */, item, 0xF000) ?? 0) & 0xF000) >> 12);
    static nint Caret(nint tree) => Win32.Send(tree, TVM_GETNEXTITEM, TVGN_CARET) ?? 0;

    // Null: not an item of a tree view in a dialog box (the other techniques decide), unless a check or uncheck step (check)
    // aims at the box of a tree item, in any window: its proxy's Toggle did nothing on a Win32 tree and also opened the
    // branch of a WinForms one. A mere click on an item never changes its box. Checked: the item's own state as UI
    // Automation read it (MSAA's STATE_SYSTEM_CHECKED, ComUia): a radio option already chosen sends nothing.
    internal static Outcome? Click(Node target, Action inputStarted, Func<string, Exception> nothingSent, bool? check = null)
    {
        if (Locate(target.RuntimeId) is not { } found)
        {
            // A tree view of a dialog box whose item is no longer found: refused rather than left to UI Automation.
            if (Tree(target.RuntimeId) is { } gone && InDialog(gone)) throw nothingSent("This option is no longer in its tree; inspect again");
            return null;
        }
        var (tree, item) = found;
        var box = check != null && target.Role == "treeitem" && StateImage(tree, item) is 1 or 2;
        if (!InDialog(tree) && !box) return null;
        if (!Win32.IsWindowEnabled(tree)) throw nothingSent("The options tree is disabled");
        // An option is a radio or check box item (its role and state come from MSAA: Folder Options draws them as the
        // items' own images, not as state images, omnibox probe hidden-nexus); any other item is only selected.
        var option = target.Role is "radio" or "checkbox";
        if (option && target.Role == "radio" && target.Checked == true) return new(Program.MessagesTechnique, AlreadyChosen, "applied");
        if (box && StateImage(tree, item) == (check == true ? 2 : 1)) return new(Program.MessagesTechnique, AlreadyInState, "applied");
        inputStarted();
        if (Caret(tree) != item) Win32.Send(tree, TVM_SELECTITEM, TVGN_CARET, item);
        if (Caret(tree) != item) throw new InvalidOperationException("The tree did not select this option; nothing was toggled");
        if (!option && !box) return new(Program.MessagesTechnique, Selected, "applied");
        // Space as the tree receives it from the keyboard (scan code 0x39), through the dialog's own message loop. Its
        // checked state is read back by the step's postcondition (the option's MSAA state, read again through UI Automation).
        Win32.Post(tree, WM_KEYDOWN, VK_SPACE, 0x00390001);
        Win32.Post(tree, WM_KEYUP, VK_SPACE, unchecked((nint)0xC0390001));
        return new(Program.MessagesTechnique, Toggled, "sent");
    }
}
