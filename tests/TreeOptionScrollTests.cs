using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Folder Options' « Afficher les fichiers, dossiers et lecteurs cachés » is an item of a Win32 tree view in a dialog box.
// Brought into view through its UI Automation proxy, it took the focus and Windows left Folder Options in front after an
// injected key (WindowsAgentArena, 15/12/2026). Any item of a SysTreeView32 in a dialog box is never scrolled without the
// user's yes, whatever its role or label: the tree view is found by the item's window, its MSAA runtime id or its ancestors.
public partial class TreeOptionScrollTests
{
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowEx(uint exStyle, string className, string? name, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool DestroyWindow(nint hwnd);
    [LibraryImport("comctl32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool InitCommonControlsEx(in Init init);
    [StructLayout(LayoutKind.Sequential)] struct Init { public int Size, Classes; }
    const uint Child = 0x40000000;

    static JsonObject Element(string role, nint native) => new() { ["role"] = role, ["name"] = "Option", ["nativeWindow"] = (long)native };

    [Fact]
    public void An_item_of_a_win32_tree_in_a_dialog_is_not_scrolled_into_view_without_the_users_yes()
    {
        InitCommonControlsEx(new Init { Size = 8, Classes = 0x2 /* ICC_TREEVIEW_CLASSES */ });
        var dialog = CreateWindowEx(0, "#32770", "Options", 0, 0, 0, 100, 100, 0, 0, 0, 0);
        var tree = CreateWindowEx(0, "SysTreeView32", null, Child, 0, 0, 10, 10, dialog, 0, 0, 0);
        var lone = CreateWindowEx(0, "SysTreeView32", null, 0, 0, 0, 10, 10, 0, 0, 0, 0);
        var edit = CreateWindowEx(0, "Edit", null, Child, 0, 0, 10, 10, dialog, 0, 0, 0);
        Assert.NotEqual(0, tree);
        try
        {
            // Any role: decided by the control's class.
            foreach (var role in new[] { "radio", "checkbox", "treeitem" })
                Assert.True(McpServer.ScrollTakesForeground(Element(role, tree)));
            Assert.False(McpServer.ScrollTakesForeground(Element("checkbox", edit)));
            Assert.False(McpServer.ScrollTakesForeground(Element("radio", 0)));
            // A tree view that is not in a dialog box (File Explorer's navigation pane) still scrolls.
            Assert.False(McpServer.ScrollTakesForeground(Element("treeitem", lone)));
            // Served through MSAA (Folder Options), the item names no window: its tree is the window its runtime id names
            // ([.., 42, hwnd, ..]), or that of one of its ancestors.
            var byRuntimeId = new JsonObject { ["role"] = "radio", ["nativeWindow"] = 0, ["runtimeId"] = new JsonArray(0, 0, 0, 0, 42, (long)tree, 4, 323391872, 0) };
            Assert.True(McpServer.ScrollTakesForeground(byRuntimeId));
            var observation = new JsonObject { ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 1, ["role"] = "window", ["nativeWindow"] = (long)dialog },
                new JsonObject { ["index"] = 29, ["role"] = "tree", ["nativeWindow"] = (long)tree, ["ancestors"] = new JsonArray(1) },
                new JsonObject { ["index"] = 30, ["role"] = "radio", ["nativeWindow"] = 0, ["ancestors"] = new JsonArray(1, 29) }) };
            Assert.True(McpServer.ScrollTakesForeground(observation["elements"]![2]!.AsObject(), observation));
            var outside = new JsonObject { ["elements"] = new JsonArray(
                new JsonObject { ["index"] = 1, ["role"] = "window", ["nativeWindow"] = (long)dialog },
                new JsonObject { ["index"] = 2, ["role"] = "radio", ["ancestors"] = new JsonArray(1) }) };
            Assert.False(McpServer.ScrollTakesForeground(outside["elements"]![1]!.AsObject(), outside));
        }
        finally { DestroyWindow(edit); DestroyWindow(lone); DestroyWindow(tree); DestroyWindow(dialog); }
    }
}
