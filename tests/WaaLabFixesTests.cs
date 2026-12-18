using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

// Fixes of 3.20.14, found in the WindowsAgentArena lab VM (bench/waa-agent/lab.ps1) on 17/12/2026, without a model.
[Collection("Engine")]
public class WaaLabFixesTests
{
    // VLC's menus open in the background, but Qt draws them in « Qt5QWindowPopupDropShadowSaveBits » windows titled
    // « vlc »: taken for a shadow, they were listed by no tool, so the agent never saw the open menu.
    [Theory]
    [InlineData("SysShadow", true)]
    [InlineData("Qt5QWindowPopupDropShadowSaveBits", false)]
    [InlineData("Qt5QWindowPopupSaveBits", false)]
    public void A_shadow_is_told_from_a_qt_menu(string cls, bool shadow) => Assert.Equal(shadow, Program.ShadowClass(cls));

    // VLC's Preferences (Qt): a control's runtime id is a new one at every read, so a check named in the look failed with
    // « control identity changed ». A plain click or a check goes to its visible center; a check is proved by its state
    // read again by role and name, so it is never a ✓ the tree did not show.
    static JsonObject Snapshot() => new() { ["frame"] = new JsonObject { ["left"] = 100.0, ["top"] = 50.0, ["width"] = 800.0, ["height"] = 600.0 } };
    static JsonObject Box(string role, string name, bool? isChecked = null)
    {
        var e = new JsonObject { ["role"] = role, ["name"] = name, ["bounds"] = new JsonArray(300.0, 250.0, 200.0, 20.0) };
        if (isChecked is { } c) e["checked"] = c;
        return e;
    }

    [Fact]
    public void A_check_on_a_qt_control_is_a_click_at_its_center_proved_by_its_state()
    {
        var step = new JsonObject { ["kind"] = "click" };
        var (kind, action) = ("click", "check");
        Assert.True(McpServer.AsPointOfUnstableControl(Snapshot(), step, Box("checkbox", "Start in minimal view mode", false), ref kind, ref action));
        Assert.Equal("click", action);
        Assert.Equal(300, (int)step["x"]!); Assert.Equal(210, (int)step["y"]!);
        Assert.True((bool)step["placeOnly"]!);
        var expect = step["expect"]!.AsObject();
        Assert.Equal("checked", (string)expect["field"]!);
        Assert.True((bool)expect["equals"]!);
        Assert.Equal("Start in minimal view mode", (string)expect["selector"]!["name"]!);
    }

    [Fact]
    public void A_plain_click_on_a_qt_control_goes_to_its_center_and_other_gestures_do_not()
    {
        var click = new JsonObject { ["kind"] = "click" };
        var (kind, action) = ("click", "click");
        Assert.True(McpServer.AsPointOfUnstableControl(Snapshot(), click, Box("button", "Save"), ref kind, ref action));
        Assert.Null(click["expect"]);
        var (k1, right) = ("click", "right_click");
        Assert.False(McpServer.AsPointOfUnstableControl(Snapshot(), new JsonObject { ["kind"] = "click" }, Box("button", "Save"), ref k1, ref right));
        // A checkbox whose state the tree does not give cannot be proved: refused as before.
        var (k2, check) = ("click", "check");
        Assert.False(McpServer.AsPointOfUnstableControl(Snapshot(), new JsonObject { ["kind"] = "click" }, Box("checkbox", "Loop"), ref k2, ref check));
        // A drop-down's options are not in its tree: refused with the route (click it, then the option in its popup).
        var (k4, pick) = ("select", "select");
        Assert.Throws<ActionRefusedException>(() => McpServer.AsPointOfUnstableControl(Snapshot(), new JsonObject { ["kind"] = "select", ["option"] = "Always fix" }, Box("combobox", "Damaged"), ref k4, ref pick));
        // Text never goes to a control that is no field.
        var (k3, typed) = ("typeText", "type");
        Assert.False(McpServer.AsPointOfUnstableControl(Snapshot(), new JsonObject { ["kind"] = "typeText", ["text"] = "x" }, Box("button", "Save"), ref k3, ref typed));
    }

    [Fact]
    public void A_set_on_a_qt_field_is_its_click_then_the_text_to_the_focus_proved_by_its_value()
    {
        var step = new JsonObject { ["kind"] = "setValue", ["value"] = @"C:\Users\Docker\Downloads" };
        var (kind, action) = ("setValue", "set");
        Assert.True(McpServer.AsPointOfUnstableControl(Snapshot(), step, Box("edit", "Record directory or filename"), ref kind, ref action));
        Assert.Equal("typeText", kind);
        Assert.Equal(@"C:\Users\Docker\Downloads", (string)step["text"]!);
        Assert.Null(step["value"]);
        Assert.Equal(0, (int)step["clearCount"]!);
        Assert.Equal(300, (int)step["focusPoint"]!["x"]!);
        Assert.Equal(@"C:\Users\Docker\Downloads", (string)step["expect"]!["equals"]!);
        Assert.Equal("value", (string)step["expect"]!["field"]!);
        // A type appends: no content selected, no value to prove.
        var append = new JsonObject { ["kind"] = "typeText", ["text"] = "abc" };
        var (k2, a2) = ("typeText", "type");
        Assert.True(McpServer.AsPointOfUnstableControl(Snapshot(), append, Box("edit", "Name"), ref k2, ref a2));
        Assert.Null(append["clearCount"]); Assert.Null(append["expect"]);
        // The old content is erased one character at a time; a value the tree cut short cannot be counted: refused.
        var full = Box("edit", "Record directory or filename"); full["value"] = @"C:\Temp";
        var replace = new JsonObject { ["kind"] = "setValue", ["value"] = "D" };
        var (k3, a3) = ("setValue", "set");
        Assert.True(McpServer.AsPointOfUnstableControl(Snapshot(), replace, full, ref k3, ref a3));
        Assert.Equal(7, (int)replace["clearCount"]!);
        full["valueTruncated"] = true;
        var (k4, a4) = ("setValue", "set");
        Assert.False(McpServer.AsPointOfUnstableControl(Snapshot(), new JsonObject { ["kind"] = "setValue", ["value"] = "D" }, full, ref k4, ref a4));
    }

    // A heavy page: past 4096 elements the tree read so far is kept (parents of the rest flagged unreadable) instead of
    // failing the look; a level-by-level read stops after its time budget; a too deep branch is cut alone.
    [Theory]
    [InlineData(10, 3, false, 0L, "Within")]
    [InlineData(4096, 3, false, 0L, "Full")]
    [InlineData(10, 65, false, 0L, "TooDeep")]
    [InlineData(10, 3, true, 20001L, "Full")]
    [InlineData(10, 3, false, 60000L, "Within")]
    public void A_tree_read_stops_at_its_bounds_without_failing(int nodes, int depth, bool levels, long elapsedMs, string expected) =>
        Assert.Equal(expected, TreeBounds.Reached(nodes, depth, levels, elapsedMs).ToString());

    // LibreOffice's « Confirm File Format » exposes no button to UI Automation; the look reads its texts by OCR. A button
    // named with its role is found as the one OCR text of that name (a pointer target, click only), never a guess.
    [Fact]
    public void A_button_named_with_its_role_in_a_self_drawn_dialog_is_its_ocr_text()
    {
        static JsonObject Ocr(int index, string name) => new() { ["index"] = index, ["role"] = "text", ["name"] = name, ["ocr"] = true, ["bounds"] = new JsonArray(10.0, 10.0, 80.0, 20.0) };
        var snapshot = new JsonObject { ["elements"] = new JsonArray(new JsonObject { ["index"] = 1, ["role"] = "window", ["name"] = "Confirm File Format" },
            Ocr(2, "Use Excel 2007-365!"), Ocr(3, "Use ODF Format!")) };
        var found = McpServer.ResolveTarget(snapshot, JsonValue.Create("button:Use Excel 2007-365!")!);
        Assert.Equal(2, (int)found["index"]!);
        Assert.True((bool)found["ocr"]!);
        // OCR's own case and dashes (the arena's LibreOffice, lab of 18/12/2026): the same words; a part of them, never.
        Elements(snapshot).Add(Ocr(5, "use Excel 2007—365 Format"));
        Assert.Equal(5, (int)McpServer.ResolveTarget(snapshot, JsonValue.Create("button:Use Excel 2007-365 Format")!)["index"]!);
        Assert.Null(McpServer.OcrForRoleName(snapshot, "button:Use Excel"));
        // A text no role asks for, or two OCR texts with the name: no fallback.
        Assert.Null(McpServer.OcrForRoleName(snapshot, "checkbox:Use ODF Format!"));
        Elements(snapshot).Add(Ocr(4, "Use ODF Format!"));
        Assert.Throws<ActionRefusedException>(() => McpServer.ResolveTarget(snapshot, JsonValue.Create("button:Use ODF Format!")!));
    }
    static JsonArray Elements(JsonObject snapshot) => (JsonArray)snapshot["elements"]!;

    // 16/12/2026: a build started where no policy could be found ended at its start, three times, on « NEXUS_GARDE_FOUS
    // is not set ». The session starts; every guarded gesture is refused, fail closed, saying why.
    [Fact]
    public void A_missing_safety_policy_refuses_gestures_instead_of_stopping_the_engine()
    {
        // An empty policy path is the variable unset (no environment change: other tests read it in parallel).
        var registry = new GardeFous.AccordsRegistry(policyFile: ""); // the session's: no exception
        Assert.NotNull(registry);
        var error = Assert.Throws<InvalidDataException>(() => GardeFous.Load(""));
        Assert.Contains("Safety policy not found", error.Message);
        Assert.Contains("nothing was sent", error.Message);
    }

    // Usage logs of 16/12/2026: six failed typeText on Notepad recorded as « Target » alone. The quoted target goes (the
    // caller's or the screen's words), what happened stays.
    [Theory]
    [InlineData("Target \"Bonjour Julien\" absent from current observation; look again (nothing was sent)", "Target absent from current observation: look again (nothing was sent)")]
    [InlineData("Ambiguous target \"OK\": #3 button, #9 button", "Ambiguous target (several elements match)")]
    public void A_logged_failure_on_a_named_target_says_what_happened_without_the_name(string message, string logged)
    {
        // The shared journal too: the quoted words masked, the message kept past them (it was cut at the quote).
        Assert.Equal("Target … absent from current observation; look again", Journal.CleanError("Target \"Bonjour Julien\" absent from current observation; look again (nothing was sent)"));
        foreach (var mode in new[] { McpServer.DiagnosticMode.Legacy, McpServer.DiagnosticMode.Fresh })
        {
            Assert.Equal(logged, McpServer.DebugDiagnostic(message, mode));
            Assert.DoesNotContain("Bonjour", McpServer.DebugDiagnostic(message, mode)!);
        }
    }

    // LibreOffice's drawn menus (18/12/2026): an item is the exact words of one OCR line (the bar: any run of words of its
    // one line; a menu: the line's first words, then nothing or a shortcut), case, accelerators and ellipsis aside; never a
    // part of a longer label, never one of two.
    [Fact]
    public void A_drawn_menu_item_is_found_by_its_exact_words()
    {
        static Ocr.Line L(int top, params string[] words)
        {
            var list = words.Select((w, i) => new Ocr.Word(w, 10 + i * 60, top, 50, 16)).ToList();
            return new Ocr.Line(string.Join(" ", words), 10, top, 60 * words.Length, 16) { Words = list };
        }
        var bar = new[] { L(40, "File", "Edit", "View", "Insert", "Format", "Styles", "Sheet", "Data", "Tools", "Window", "Help") };
        Assert.Equal((10 + 6 * 60 + 25, 48), DrawnMenu.Find(bar, "Sheet", anywhereInLine: true, maxTop: 90));
        Assert.Null(DrawnMenu.Find(bar, "Sheet", anywhereInLine: true, maxTop: 30)); // below the menu bar band
        Assert.Null(DrawnMenu.Find(bar, "Sheets", anywhereInLine: true));
        var menu = new[] { L(100, "Insert", "Sheet..."), L(120, "Insert", "Sheet", "at", "End..."), L(140, "Fill", "Down", "Ctrl+D"), L(160, "Fill", "Down", "Series") };
        Assert.Equal(120 + 8, DrawnMenu.Find(menu, "Insert Sheet at End...", anywhereInLine: false)!.Value.Y);
        Assert.Equal(100 + 8, DrawnMenu.Find(menu, "~Insert Sheet…", anywhereInLine: false)!.Value.Y);
        Assert.Equal(140 + 8, DrawnMenu.Find(menu, "Fill Down", anywhereInLine: false)!.Value.Y); // its shortcut follows
        Assert.Null(DrawnMenu.Find(menu, "Sheet at End", anywhereInLine: false)); // a part of a label
        Assert.Null(DrawnMenu.Find(menu.Append(L(180, "Insert", "Sheet")), "Insert Sheet", anywhereInLine: false)); // twice
    }

    // Gmail's star (18/12/2026): two clicks at an image point of a page Chrome did not publish in the background, « sent »,
    // no effect. Nothing can read such a click back: still « ~ », saying so and how to check, never « ✓ » nor « ✗ ».
    [Fact]
    public void A_point_click_on_an_unreadable_page_says_its_effect_cannot_be_verified()
    {
        JsonObject Sent() => new() { ["status"] = "sent-unconfirmed", ["mark"] = "~", ["message"] = "Input sent; no exact postcondition was supplied." };
        var point = new JsonObject { ["kind"] = "click", ["x"] = 10, ["y"] = 10 };
        var result = Sent();
        McpServer.NoteUnreadablePoint(result, point, new JsonObject { ["publication"] = "background-unreadable" });
        Assert.Equal("~", (string)result["mark"]!);
        Assert.Contains("cannot be verified", (string)result["message"]!);
        Assert.Contains("foreground:true", (string)result["message"]!);
        // A readable page, or a named element: the usual answer.
        result = Sent(); McpServer.NoteUnreadablePoint(result, point, new JsonObject { ["publication"] = "requested" });
        Assert.DoesNotContain("cannot be verified", (string)result["message"]!);
        result = Sent(); McpServer.NoteUnreadablePoint(result, new JsonObject { ["kind"] = "click", ["selector"] = new JsonObject { ["name"] = "Star" } }, new JsonObject { ["publication"] = "background-unreadable" });
        Assert.DoesNotContain("cannot be verified", (string)result["message"]!);
    }

    // Gmail's star (18/12/2026): « Non suivi » clicked, the page recreated the control as « Suivis » under a new index; the
    // expect on [245] came back « unmet » although the effect took place. The element is found again by its place: same
    // role, same ancestors, same spot; never another row's, never one of two.
    [Fact]
    public void A_postcondition_finds_a_recreated_element_by_its_place_not_its_old_index()
    {
        static JsonObject E(int index, string role, string name, double x, params int[] ancestors) => new()
        {
            ["index"] = index, ["role"] = role, ["name"] = name, ["runtimeId"] = new JsonArray(42, index),
            ["ancestors"] = new JsonArray(ancestors.Select(a => (JsonNode)a).ToArray()), ["bounds"] = new JsonArray(x, 300.0, 20.0, 20.0),
        };
        var before = new JsonObject { ["elements"] = new JsonArray(E(10, "row", "Facture décembre", 0, 1), E(11, "row", "Réunion", 0, 1),
            E(245, "button", "Non suivi", 360, 1, 10), E(246, "button", "Non suivi", 360, 1, 11)) };
        // Two stars named alike: the expect is written on the shown index of the first row.
        var expect = McpServer.NormalizeExpectation(before, new JsonObject { ["element"] = "[245]", ["field"] = "name", ["equals"] = "Suivis" });
        Assert.NotNull(expect["identity"]);
        var after = new JsonObject { ["elements"] = new JsonArray(E(12, "row", "Facture décembre", 0, 1), E(13, "row", "Réunion", 0, 1),
            E(301, "button", "Suivis", 360, 1, 12), E(302, "button", "Non suivi", 360, 1, 13)) };
        // Lab of 18/12/2026: the other row's star keeps the old name; the place, not the name, says which one was clicked.
        Assert.True(McpServer.ExpectationHolds(null!, after, expect));
        var found = McpServer.AtPlace(after, (JsonObject)expect["identity"]!);
        Assert.Equal(301, (int)found.Single()["index"]!);
        // Moved away, or another row's control only: nothing found, so the postcondition stays unobserved.
        Elements(after).RemoveAt(2);
        Assert.Empty(McpServer.AtPlace(after, (JsonObject)expect["identity"]!));
    }

    // VS Code's title-bar menu (HTML in Electron, lab of 18/12/2026): its items expose no pattern. A menu path or a click
    // on one is refused with what is true, and the window's own command list when its tree offers one that can be invoked;
    // a menu whose items can be expanded or invoked (WinForms, WPF, Win32 through UIA) is left alone.
    [Fact]
    public void A_menu_drawn_by_the_page_is_refused_with_the_command_list_of_its_window()
    {
        static JsonObject E(int index, string role, string name, int parent, bool invoke = false)
        {
            // As the observation holds it: the parent is the last of the ancestors (lab of 18/12/2026: « parent » is the look's).
            var e = new JsonObject { ["index"] = index, ["role"] = role, ["name"] = name, ["ancestors"] = new JsonArray(parent), ["bounds"] = new JsonArray(10.0, 10.0, 30.0, 20.0) };
            if (invoke) e["invoke"] = true;
            return e;
        }
        var snapshot = new JsonObject { ["elements"] = new JsonArray(E(1, "window", "Welcome - Visual Studio Code", 0), E(20, "menubar", "", 1),
            E(21, "menuitem", "File", 20), E(22, "menuitem", "Edit", 20), E(32, "button", "Open Quick Access", 1, invoke: true)) };
        var file = (JsonObject)Elements(snapshot)[2]!;
        var menu = McpServer.DrawnMenuRefusal(snapshot, "menu", "menu", null, false)!;
        Assert.Contains("drawn by the application", menu);
        Assert.Contains("nothing was sent", menu);
        Assert.Contains("[32] button \"Open Quick Access\"", menu);
        Assert.DoesNotContain("Win32", menu);
        Assert.Contains("« File »", McpServer.DrawnMenuRefusal(snapshot, "click", "click", file, false)!);
        // A click on its image point (placeOnly), a check, or a button: not this refusal.
        Assert.Null(McpServer.DrawnMenuRefusal(snapshot, "click", "click", file, true));
        Assert.Null(McpServer.DrawnMenuRefusal(snapshot, "click", "click", (JsonObject)Elements(snapshot)[4]!, false));
        // Without a command list that can be invoked, it says so.
        Elements(snapshot).RemoveAt(4);
        Assert.Contains("No command list", McpServer.DrawnMenuRefusal(snapshot, "menu", "menu", null, false)!);
        // A menu bar whose items expand (Win32, WinForms, WPF through UIA) is not drawn by the page.
        file["expanded"] = false;
        Assert.Null(McpServer.DrawnMenuRefusal(snapshot, "menu", "menu", null, false));
    }

    // A frozen application (its window's thread answers no message): the failed call says which application and pid,
    // and that nothing was read or sent, instead of « Unexpected HRESULT » (full run of 17/12/2026, LibreOffice).
    [Fact]
    public void A_call_failing_on_a_frozen_application_names_it_and_says_nothing_was_sent()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        nint frozen = 0;
        using var created = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            frozen = CreateWindowExW(0, "STATIC", "Frozen lab window", 0 /* hidden */, 0, 0, 100, 100, 0, 0, 0, 0);
            created.Set();
            release.Wait(); // the thread stops pumping messages: the window answers nothing, like a suspended process
            DestroyWindow(frozen);
        }) { IsBackground = true };
        thread.Start();
        created.Wait(TestContext.Current.CancellationToken);
        try
        {
            var args = new System.Text.Json.Nodes.JsonObject { ["window"] = (long)frozen };
            var text = HungApplication.Explain(new COMException("Unexpected HRESULT has been returned from a call to a COM component."), args, 0);
            Assert.NotNull(text);
            Assert.StartsWith("✗ The application is not responding", text);
            Assert.Contains($"(pid {Environment.ProcessId})", text);
            Assert.Contains("Nothing was read or sent", text);
            // Another failure, or a window that answers, keeps its own message.
            Assert.Null(HungApplication.Explain(new InvalidOperationException("x"), args, 0));
        }
        finally { release.Set(); thread.Join(5000); }
        var alive = CreateWindowExW(0, "STATIC", "Answering lab window", 0, 0, 0, 100, 100, 0, 0, 0, 0);
        try { Assert.Null(HungApplication.Explain(new COMException("x"), new System.Text.Json.Nodes.JsonObject { ["window"] = (long)alive }, 0)); }
        finally { DestroyWindow(alive); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WndClass
    {
        public uint Style; public nint WndProc; public int ClsExtra, WndExtra; public nint Instance, Icon, Cursor, Background;
        public string? MenuName; public string ClassName;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WndClass wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool UnregisterClassW(string cls, nint instance);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(int exStyle, string cls, string title, uint style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint hwnd);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern nint GetModuleHandleW(string? name);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, BestFitMapping = false)] static extern nint GetProcAddress(nint module, [MarshalAs(UnmanagedType.LPStr)] string name);

    [Fact]
    public void An_unowned_qt_menu_is_a_popup_of_its_programs_window()
    {
        Assert.SkipWhen(Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true", "Live windows: run on a desktop (test.ps1).");
        const string cls = "Qt5QWindowPopupDropShadowSaveBits";
        var instance = GetModuleHandleW(null);
        var wc = new WndClass { WndProc = GetProcAddress(GetModuleHandleW("user32.dll"), "DefWindowProcW"), Instance = instance, ClassName = cls };
        RegisterClassW(ref wc);
        const uint WS_POPUP = 0x80000000, WS_VISIBLE = 0x10000000, WS_OVERLAPPEDWINDOW = 0x00CF0000; const int WS_EX_TOOLWINDOW = 0x80;
        var main = CreateWindowExW(0x08000000 /* noactivate */, "STATIC", "Lab player", WS_OVERLAPPEDWINDOW | WS_VISIBLE, -3000, -3000, 400, 300, 0, 0, 0, 0);
        var menu = CreateWindowExW(WS_EX_TOOLWINDOW | 0x08000000, cls, "vlc", WS_POPUP | WS_VISIBLE, -2900, -2900, 220, 300, 0, 0, instance, 0);
        try
        {
            Assert.NotEqual(0, menu);
            nint owner = 0;
            Assert.True(Program.PopupOfApplication(menu, WS_EX_TOOLWINDOW | 0x08000000, cls, ref owner));
            Assert.NotEqual(0, owner);
            Assert.Equal(Environment.ProcessId, (int)Win32.ProcessOf(owner));
        }
        finally
        {
            DestroyWindow(menu); DestroyWindow(main);
            UnregisterClassW(cls, instance);
        }
    }
}
