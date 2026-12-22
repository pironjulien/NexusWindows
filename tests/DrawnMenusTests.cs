// Menus an application draws itself, walked in the background (lab of 22/12/2026: VS Code and LibreOffice behind Notepad).
namespace NexusWindows.Tests;

public class DrawnMenusTests
{
    static Node N(int index, string role, string name, params int[] ancestors) => new()
    {
        Index = index, Role = role, Name = name, AutomationId = "", Description = "", FrameworkId = "Chrome", RuntimeId = [42, index], Ancestors = ancestors, Bounds = [0, 0, 10, 10],
    };

    [Fact]
    public void An_item_is_named_with_or_without_its_shortcut_never_by_a_part_of_its_label()
    {
        foreach (var (name, label) in new[] { ("Settings Ctrl+,", "Settings"), ("Save All Ctrl+K S", "Save All"), ("New File... Ctrl+Alt+Windows+N", "New File..."), ("New File… Ctrl+N", "new file..."),
            ("Open Folder... Ctrl+K Ctrl+O", "Open Folder..."), ("Close Window Alt+F4", "Close Window"), ("Rename F2", "Rename"), ("Exit", "Exit"), ("\uEAB2 Auto Save", "Auto Save"), ("\uEAB2Auto Save", "Auto Save") })
            Assert.True(PageMenu.Named(name, label), name);
        foreach (var (name, label) in new[] { ("Save As... Ctrl+Shift+S", "Save"), ("New Window with Profile", "New Window"), ("Close Folder Ctrl+K F", "Close"), ("Settings", ""), ("Send to all", "Send") })
            Assert.False(PageMenu.Named(name, label), name + " / " + label);
    }

    [Fact]
    public void An_item_is_judged_without_its_shortcut()
    {
        foreach (var (name, label) in new[] { ("Reply all Ctrl+Shift+R", "Reply all"), ("Save All Ctrl+K S", "Save All"), ("Rename F2", "Rename"), ("Open Folder... Ctrl+K Ctrl+O", "Open Folder..."), ("Reply all", "Reply all"), ("New Window with Profile", "New Window with Profile") })
            Assert.Equal(label, PageMenu.WithoutShortcut(name));
        Assert.NotEqual("", GardeFous.OutwardWord(PageMenu.WithoutShortcut("Reply all Ctrl+Shift+R")));
    }

    [Fact]
    public void The_menu_bar_item_is_the_pages_own_and_a_ticked_item_is_one_too()
    {
        var nodes = new List<Node> { N(0, "window", "Code"), N(1, "document", "Code", 0), N(2, "menubar", "", 0, 1), N(3, "menuitem", "File", 0, 1, 2), N(4, "menuitem", "Edit", 0, 1, 2),
            N(5, "menu", "", 0, 1, 2, 3), N(6, "checkbox", "Auto Save", 0, 1, 2, 3, 5), N(7, "menuitem", "File", 0, 1, 2, 3, 5), N(8, "checkbox", "Option", 0, 1) };
        Assert.Same(nodes[3], PageMenu.BarItem(nodes, "File")); // not the item of the same name inside a menu
        Assert.Null(PageMenu.BarItem(nodes, "Help"));
        // The ellipsis may be left out, the exact name first.
        List<Node> items = [N(0, "menuitem", "Command Palette... Ctrl+Shift+P"), N(1, "menuitem", "Save Ctrl+S"), N(2, "menuitem", "Save As... Ctrl+Shift+S"), N(3, "menuitem", "Open"), N(4, "menuitem", "Open...")];
        Assert.Same(items[0], PageMenu.Only(items, "Command Palette")); Assert.Same(items[2], PageMenu.Only(items, "Save As")); Assert.Same(items[1], PageMenu.Only(items, "Save"));
        Assert.Same(items[3], PageMenu.Only(items, "Open")); Assert.Null(PageMenu.Only(items, "Command"));
        Assert.True(PageMenu.IsItem(nodes[6], nodes));
        Assert.False(PageMenu.IsItem(nodes[8], nodes));
        Assert.True(PageMenu.OpensMenu(nodes[3], nodes));
        Assert.False(PageMenu.OpensMenu(nodes[7], nodes));
        Assert.Contains("browserDefault", Program.ClickOrder("menuitem", true, true, false, pageItem: true));
        Assert.DoesNotContain("browserDefault", Program.ClickOrder("menuitem", true, true, false));
    }

    static Ocr.Line L(string text, int top) => new(text, 10, top, text.Length * 7, 14) { Words = [] };

    [Fact]
    public void An_item_misread_by_a_letter_is_found_only_when_nothing_else_is_close()
    {
        Ocr.Line[] menu = [L("Recalculate", 10), L("Recalculate Hard Ctrl+Shift+F9", 32), L("Eormula to Value", 54), L("Insert Colu mns", 76)];
        Assert.Equal(54 + 7, DrawnMenu.FindMisread(menu, "Formula to Value")!.Value.Y);
        Assert.Null(DrawnMenu.FindMisread(menu, "Formula to Text"));
        Assert.Null(DrawnMenu.FindMisread(menu, "Delete")); // too short to allow a letter
        // « Insert Rows » and « Insert Row » side by side: which one was misread is unknown.
        Assert.Null(DrawnMenu.FindMisread([L("budget-2026.ods", 10), L("Untitled", 32)], "budget-2025.ods")); // a digit read is never a misread one
        Assert.Null(DrawnMenu.FindMisread([L("Decrease Paragraph Spacing", 10), L("Copy", 32)], "Increase Paragraph Spacing"));
        Assert.Null(DrawnMenu.FindMisread([L("budget-b.ods", 10), L("Close Window", 32)], "budget-a.ods"));
        Assert.Null(DrawnMenu.FindMisread([L("Style B Bold", 10), L("Something else", 32)], "Style A Bold"));
        Assert.Null(DrawnMenu.FindMisread([L("Insert Rows", 10), L("Copy", 32)], "Insert Row"));
        Assert.Null(DrawnMenu.FindMisread([L("Delete Rowz", 10), L("Delete Row", 32)], "Delete Rows"));
    }

    [Fact]
    public void The_highlighted_row_is_the_one_without_the_menus_background()
    {
        const int width = 200, height = 100;
        var pixels = new byte[width * height * 4];
        void Fill(int from, int to, byte value, int left = 0, int right = width) { for (var y = from; y < to; y++) for (var x = left; x < right; x++) for (var c = 0; c < 3; c++) pixels[(y * width + x) * 4 + c] = value; }
        Fill(0, height, 240); Fill(40, 60, 120); Fill(12, 24, 0, 30, 120); // a highlighted row, and the text of another
        Assert.True(Capture.RowHighlighted(pixels, width, height, 50));
        Assert.False(Capture.RowHighlighted(pixels, width, height, 18));
        Assert.False(Capture.RowHighlighted(pixels, width, height, 80));
        Assert.False(Capture.RowHighlighted(pixels, width, height, 400));
        // Menus of one and two items, the highlight on most of them; strips that disagree say nothing.
        byte[] Menu(int h, int from, int to) { var p = new byte[width * h * 4]; for (var y = 0; y < h; y++) for (var x = 0; x < width; x++) for (var c = 0; c < 3; c++) p[(y * width + x) * 4 + c] = (byte)(y >= from && y < to ? 120 : 240); return p; }
        Assert.True(Capture.RowHighlighted(Menu(32, 5, 27), width, 32, 16));
        Assert.False(Capture.RowHighlighted(Menu(32, 0, 0), width, 32, 16));
        Assert.True(Capture.RowHighlighted(Menu(54, 5, 27), width, 54, 16));
        Assert.False(Capture.RowHighlighted(Menu(54, 5, 27), width, 54, 38));
        Assert.False(Capture.RowHighlighted(Menu(32, 0, 27), width, 32, 16));
        var large = Capture.Enlarged(pixels, width, height);
        Assert.Equal(width * height * 16, large.Length);
        Assert.Equal(120, large[(100 * width * 2 + 100) * 4]);
    }
}
