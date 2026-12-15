using System.Runtime.InteropServices;

namespace NexusWindows.Tests;

// An option of a Win32 tree view in a dialog box (Folder Options' « Afficher les fichiers, dossiers et lecteurs cachés »)
// is clicked by the tree view's own messages: found from its UI Automation runtime id, selected by TVM_SELECTITEM, then
// Space posted to the tree (TreeOption.cs); the check box tree toggles its item's state image. Here a check box tree in a #32770 window, run by a
// thread of its own with a message loop, as a dialog's thread is.
public partial class TreeOptionClickTests
{
    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowEx(uint exStyle, string className, string? name, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool DestroyWindow(nint hwnd);
    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")] private static partial nint SendMessage(nint hwnd, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static partial nint SetWindowLongPtr(nint hwnd, int index, nint value);
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static partial nint GetWindowLongPtr(nint hwnd, int index);
    [LibraryImport("user32.dll", EntryPoint = "GetMessageW")] private static partial int GetMessage(out Msg msg, nint hwnd, uint min, uint max);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool TranslateMessage(in Msg msg);
    [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")] private static partial nint DispatchMessage(in Msg msg);
    [LibraryImport("user32.dll", EntryPoint = "PostThreadMessageW")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool PostThreadMessage(uint thread, uint message, nint wParam, nint lParam);
    [LibraryImport("kernel32.dll")] private static partial uint GetCurrentThreadId();
    [LibraryImport("comctl32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool InitCommonControlsEx(in Init init);
    [StructLayout(LayoutKind.Sequential)] struct Init { public int Size, Classes; }
    [StructLayout(LayoutKind.Sequential)] struct ActCtx { public int Size; public uint Flags; public nint Source; public ushort Architecture, Language; public nint AssemblyDirectory, ResourceName, ApplicationName, Module; }
    [LibraryImport("kernel32.dll", EntryPoint = "CreateActCtxW")] private static partial nint CreateActCtx(in ActCtx context);
    [LibraryImport("kernel32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool ActivateActCtx(nint context, out nint cookie);
    // Common Controls 6 for this thread, as a dialog of Windows has it (the test host has no manifest): shell32's own
    // manifest resource 124. TVM_MAPACCIDTOHTREEITEM exists from version 6 only.
    static void CommonControls6()
    {
        var shell32 = Marshal.StringToHGlobalUni(Path.Combine(Environment.SystemDirectory, "shell32.dll"));
        var context = CreateActCtx(new ActCtx { Size = Marshal.SizeOf<ActCtx>(), Flags = 0x8 /* ACTCTX_FLAG_RESOURCE_NAME_VALID */, Source = shell32, ResourceName = 124 });
        Assert.True(context != -1 && ActivateActCtx(context, out _));
    }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Insert { public nint Parent, After; public uint Mask; public nint Item; public uint State, StateMask; public nint Text; public int TextMax, Image, SelectedImage, Children; public nint Param; }
    const uint Child = 0x40000000, TvsCheckBoxes = 0x100, TVM_INSERTITEMW = 0x1132, TVM_GETITEMSTATE = 0x1127, TVM_MAPHTREEITEMTOACCID = 0x112B, TVM_GETNEXTITEM = 0x110A;

    sealed class Lab : IDisposable
    {
        public nint Root, Tree, First, Second;
        readonly Thread thread; uint threadId; readonly ManualResetEventSlim ready = new();
        public Lab(string rootClass)
        {
            thread = new Thread(() =>
            {
                CommonControls6();
                InitCommonControlsEx(new Init { Size = 8, Classes = 0x2 /* ICC_TREEVIEW_CLASSES */ });
                threadId = GetCurrentThreadId();
                Root = CreateWindowEx(0, rootClass, "Options", 0, 0, 0, 300, 300, 0, 0, 0, 0);
                Tree = CreateWindowEx(0, "SysTreeView32", null, Child, 0, 0, 200, 200, Root, 0, 0, 0);
                // TVS_CHECKBOXES set after creation, as the documentation asks: each item gets the unchecked image (1).
                SetWindowLongPtr(Tree, -16, GetWindowLongPtr(Tree, -16) | (nint)TvsCheckBoxes);
                First = Add("Alpha"); Second = Add("Bravo");
                ready.Set();
                while (GetMessage(out var msg, 0, 0, 0) > 0) { TranslateMessage(msg); DispatchMessage(msg); }
                DestroyWindow(Tree); DestroyWindow(Root);
            }) { IsBackground = true };
            thread.Start();
            Assert.True(ready.Wait(5000));
        }
        nint Add(string text)
        {
            var name = Marshal.StringToHGlobalUni(text);
            try
            {
                var insert = new Insert { Parent = 0, After = -0xFFFE /* TVI_LAST */, Mask = 0x1 /* TVIF_TEXT */, Text = name };
                unsafe { return SendMessage(Tree, TVM_INSERTITEMW, 0, (nint)(&insert)); }
            }
            finally { Marshal.FreeHGlobal(name); }
        }
        public bool WaitImage(nint item, int image)
        {
            for (var clock = System.Diagnostics.Stopwatch.StartNew(); clock.ElapsedMilliseconds < 2000; Thread.Sleep(20)) if (Image(item) == image) return true;
            return false;
        }
        public int Image(nint item) => (int)((SendMessage(Tree, TVM_GETITEMSTATE, item, 0xF000) & 0xF000) >> 12);
        // As UI Automation names an item of Folder Options' tree: the low 32 bits of its handle.
        public int[] RuntimeId(nint item) => [0, 0, 0, 0, 42, (int)Tree, 4, (int)(long)item, 0];
        // As an MSAA child id the tree view maps (TVM_MAPACCIDTOHTREEITEM).
        public int[] AccRuntimeId(nint item) => [0, 0, 0, 0, 42, (int)Tree, 4, (int)SendMessage(Tree, TVM_MAPHTREEITEMTOACCID, item, 0), 0];
        public void Dispose() { PostThreadMessage(threadId, 0x0012 /* WM_QUIT */, 0, 0); thread.Join(5000); }
    }

    static Node Item(string role, int[] runtimeId, bool? isChecked = null) =>
        new() { Role = role, Name = "Bravo", AutomationId = "", Description = "", RuntimeId = runtimeId, Ancestors = [], Bounds = [], Checked = isChecked, FrameworkId = "Win32" };
    static Exception Refused(string message) => new BackgroundNotApplicableException(message);

    [Fact]
    public void An_option_of_a_tree_in_a_dialog_is_selected_then_toggled_and_its_state_read_back()
    {
        using var lab = new Lab("#32770");
        Assert.Equal(1, lab.Image(lab.Second));
        Assert.True(TreeOption.Applies(lab.RuntimeId(lab.Second)));
        var started = false;
        var outcome = TreeOption.Click(Item("checkbox", lab.RuntimeId(lab.Second)), () => started = true, Refused);
        Assert.True(started);
        Assert.Equal((TreeOption.Toggled, "sent"), (outcome?.Mechanism, outcome?.Effect));
        Assert.True(lab.WaitImage(lab.Second, 2));
        Assert.Equal(1, lab.Image(lab.First));
        Assert.Equal(lab.Second, SendMessage(lab.Tree, TVM_GETNEXTITEM, 9 /* TVGN_CARET */, 0));
        // Named by its MSAA child id: the same item; toggled back.
        Assert.Equal((TreeOption.Toggled, "sent"), (TreeOption.Click(Item("checkbox", lab.AccRuntimeId(lab.Second)), () => { }, Refused) is { } back ? (back.Mechanism, back.Effect) : default));
        Assert.True(lab.WaitImage(lab.Second, 1));
    }

    [Fact]
    public void An_item_no_longer_in_a_dialog_tree_is_refused_before_any_input()
    {
        using var lab = new Lab("#32770");
        var started = false;
        var error = Assert.Throws<BackgroundNotApplicableException>(() => TreeOption.Click(Item("radio", [0, 0, 0, 0, 42, (int)lab.Tree, 4, 12345, 0]), () => started = true, Refused));
        Assert.Contains("no longer", error.Message);
        Assert.False(started);
    }

    [Fact]
    public void A_radio_option_already_chosen_sends_nothing()
    {
        using var lab = new Lab("#32770");
        var started = false;
        var outcome = TreeOption.Click(Item("radio", lab.RuntimeId(lab.First), isChecked: true), () => started = true, Refused);
        Assert.False(started);
        Assert.Equal(TreeOption.AlreadyChosen, outcome?.Mechanism);
        Assert.Equal(1, lab.Image(lab.First));
        Assert.NotEqual(lab.First, SendMessage(lab.Tree, TVM_GETNEXTITEM, 9, 0));
    }

    [Fact]
    public void A_plain_item_is_only_selected()
    {
        using var lab = new Lab("#32770");
        var outcome = TreeOption.Click(Item("treeitem", lab.RuntimeId(lab.Second)), () => { }, Refused);
        Assert.Equal((TreeOption.Selected, "applied"), (outcome?.Mechanism, outcome?.Effect));
        Assert.Equal(1, lab.Image(lab.Second));
    }

    [Fact]
    public void A_tree_outside_a_dialog_box_and_other_runtime_ids_are_left_to_the_other_techniques()
    {
        using var lab = new Lab("Static");
        Assert.False(TreeOption.Applies(lab.RuntimeId(lab.Second)));
        Assert.Null(TreeOption.Click(Item("checkbox", lab.RuntimeId(lab.Second)), () => { }, Refused));
        Assert.Null(TreeOption.Locate([42, 0, 4, 7]));
        Assert.Equal((lab.Tree, lab.First), TreeOption.Locate(lab.RuntimeId(lab.First)));
        Assert.Null(TreeOption.Locate([1, 2, 3]));
    }
}
