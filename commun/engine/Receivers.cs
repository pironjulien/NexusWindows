using System.Text.Json.Nodes;

// Which control a gesture really acts on, and what it says it does: one answer for every route (a key with or without a
// target, Enter and Space, typed characters, the wheel, setValue; a click and a drag find theirs at their point, PointText.cs).
// A key goes to the element that holds the focus, whatever the step names: a window, a pane, a group or a document, named as
// target or reported as focused, only holds what receives it (recheck of 26/12/2026: `key end` aimed at a window moved
// « Slide to pay » without the user's yes).
// Many windows report no focused element in the background: the native window that holds the focus of the thread
// (step.focusWindow, set just before the input) is then the one, never the window that stands in when nothing has
// it. When it cannot be told, every candidate is judged.
static partial class McpServer
{
    // Leaf: the element that receives, null when unknown. InField: it is a text field. Among: when the leaf is unknown, or is
    // only the surface that holds what receives, the elements it may be.
    internal sealed record Receivers(JsonObject? Leaf, bool InField, List<JsonObject> Among)
    {
        // The leaf a key presses, unknown when a button around may be it.
        public JsonObject? Pressing => Among.Any(e => Str(e, "role") is "button" or "splitbutton") ? null : Leaf;
    }
    internal static Receivers KeyReceivers(JsonObject step, JsonObject observation, JsonObject? retained)
    {
        var all = Elements(observation).OfType<JsonObject>().Where(e => !Bool(e, "ocr")).ToList();
        static bool Web(JsonObject e) => Str(e, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase);
        // A page's own document is no text field.
        static bool Field(JsonObject? e) => e != null && (Str(e, "role") is "edit" or "combobox" || Str(e, "role") == "document" && !Web(e));
        static JsonObject? Deepest(List<JsonObject> of) => of.LastOrDefault(e => !of.Any(other => !ReferenceEquals(e, other) && Inside(other, e)));
        // What a surface draws itself, in its own native window: a control with a window of its own would hold the focus itself,
        // unless the toolkit keeps the focus on one window and hands the keys to the others. A list without a native window
        // takes the keys for its rows, never for a button inside one.
        var natives = Natives(all);
        List<JsonObject> Within(JsonObject surface)
        {
            var own = NativeOf(surface, natives); var hands = HandsKeysOver((nint)own);
            var rows = Number(surface, "nativeWindow") == 0 && IsRows(surface) ? all.Where(e => Str(e, "role") is "listitem" or "treeitem" or "dataitem" && Inside(e, surface)).ToList() : [];
            return [.. all.Where(e => Bool(e, "visible", true) && Inside(e, surface) && (hands || NativeOf(e, natives) == own) && !rows.Any(row => Inside(e, row)))];
        }
        Receivers Surface(JsonObject surface) { var among = Within(surface); return new(surface, Field(surface) && !among.Any(e => Str(e, "role") is "button" or "splitbutton"), among); }
        // A web page says itself which of its elements has the focus. Firefox's document has no id: its window tells.
        bool Page(JsonObject e) => Web(e) || InWebPage(observation, e) || Win32.ClassName((nint)NativeOf(e, natives)).StartsWith("Mozilla", StringComparison.Ordinal) &&
            all.Any(d => Str(d, "role") == "document" && (ReferenceEquals(d, e) || Inside(e, d)));

        JsonObject? aimed = null; // the surface the step names
        if ((step["selector"] as JsonObject ?? step["focus"] as JsonObject) is { } selector)
        {
            JsonObject? named;
            try { named = StepTarget(observation, step, selector); } catch (ActionRefusedException) { named = Deepest(FindNative(observation, selector)); }
            if (named != null && (Str(step, "kind") != "key" || !HoldsReceiver(named))) return new(named, Field(named), []);
            aimed = named;
        }
        // The step's own click gives the focus to the field under its point.
        if (step["focusPoint"] != null) return new(null, false, []);
        var focused = all.Where(e => Bool(e, "focused")).ToList(); var leaf = Deepest(focused); var native = (long)Number(step, "focusWindow");
        // Several say they have it, and none can be told to be the one, or the step names another of them: each one, and what it holds.
        Receivers Each() => new(null, false, [.. focused.Concat(focused.Where(e => HoldsReceiver(e) && !Page(e)).SelectMany(Within)).Distinct()]);
        if (focused.Count > 1)
        {
            try { leaf = FocusedKeyLeaf(observation, retained, (nint)native) ?? leaf; } catch (ActionRefusedException) { return Each(); }
            if (aimed != null && Bool(aimed, "focused") && !Page(aimed) && leaf != null && !ReferenceEquals(leaf, aimed) && !Inside(leaf, aimed)) return Each();
        }
        // The control that holds the native focus, else the nearest window around it that the tree shows.
        JsonObject? holder = null; var depth = 0;
        for (var at = (nint)native; at != 0 && depth < 64; at = Win32.GetAncestor(at, 1 /* GA_PARENT */), depth++)
            if ((holder = all.Where(e => Number(e, "nativeWindow") == at).MaxBy(e => Number(e, "depth"))) != null) break;
        // A surface may report the focus for the control inside it that really has it: the native focus tells which when that
        // control has a window of its own, else each control the surface draws counts.
        if (leaf != null && (!HoldsReceiver(leaf) || Page(leaf))) return new(leaf, Field(leaf), []);
        if (leaf != null && !(holder != null && Inside(holder, leaf))) return Surface(leaf);
        if (holder == null) return new(null, false, [.. all.Where(e => Bool(e, "visible", true))]);
        if (!HoldsReceiver(holder)) return new(holder, Field(holder), []);
        // A list, a tree: the keys go to it or to one of its own parts.
        if (IsRows(holder)) return Surface(holder);
        // Any other surface takes the keys itself and gives them to what it draws. When the focus is in a window the tree does
        // not show, every control may be the one.
        return new(null, false, depth == 0 || Str(holder, "role") is "tab" or "header" ? Within(holder) : [.. all.Where(e => Bool(e, "visible", true))]);
    }
    static bool IsRows(JsonObject element) => Str(element, "role") is "list" or "table" or "tree" or "datagrid" or "calendar";
    // Windows that hold the focus alone for controls with native windows of their own: Chromium's (its page is in another
    // window) and Tk's.
    static bool HandsKeysOver(nint window) => Win32.ClassName(window) is var name && new[] { "Chrome_", "Cef", "Tk" }.Any(start => name.StartsWith(start, StringComparison.Ordinal));
    // An element a key does not act on by itself: a surface, or a mere text.
    static bool HoldsReceiver(JsonObject element) => IsSurface(element) || Str(element, "role") is "text" or "titlebar" or "separator";
    // The native window an element is drawn in: its own, else the nearest one around it.
    static long NativeOf(JsonObject element, List<JsonObject> natives) => (long)Number(natives.Where(e => ReferenceEquals(e, element) || Inside(element, e)).MaxBy(e => Number(e, "depth")), "nativeWindow");
    static List<JsonObject> Natives(List<JsonObject> all) => [.. all.Where(e => Number(e, "nativeWindow") != 0)];

    // Whether a gesture moves the slider that receives it: setValue, a drag, the wheel, a key or a typed character it takes.
    static bool Slides(JsonObject step) => Str(step, "kind") switch
    {
        "setValue" or "drag" or "scroll" => true,
        "key" => SliderKey(Str(step, "key")),
        "typeText" => Bool(step, "focusedText") && Str(step, "text", Str(step, "value")).Any(c => char.IsAsciiDigit(c) || c is '+' or '-' or '='),
        _ => false,
    };
    // A key that moves a focused slider to another position or to its end: arrows, Home, End and Page keys with any modifier,
    // and what some applications' own sliders take too, « + » (« = » on the same key), « - » and the digits, the keypad's included.
    static bool SliderKey(string keys) => keys.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Any(key => SliderKeys.IsMatch(NormalizeKeyChord(key)));
    static readonly System.Text.RegularExpressions.Regex SliderKeys = new(@"^(.*\+)?(end|home|left|right|up|down|page_?up|page_?down|prior|next|arrow\w+)$|^(shift\+)?([0-9+=-]|plus|minus|add|subtract|numpad[0-9])$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    // An element's own slider: itself, or the one it is a part of (a thumb, a side of the track).
    static JsonObject? SliderOf(JsonObject? element, List<JsonObject> all) => element == null || Str(element, "role") == "slider" ? element : all.LastOrDefault(e => Str(e, "role") == "slider" && Inside(element, e));
    // The sliders a gesture may move (a click and a drag: PointText.cs).
    internal static List<JsonObject> MovedSliders(JsonObject step, JsonObject observation, JsonObject? target, JsonObject? retained)
    {
        if (!Slides(step)) return [];
        var all = Elements(observation).OfType<JsonObject>().Where(e => !Bool(e, "ocr")).ToList();
        List<JsonObject> Of(IEnumerable<JsonObject?> elements) => [.. elements.Select(e => SliderOf(e, all)).OfType<JsonObject>().Distinct()];
        switch (Str(step, "kind"))
        {
            case "setValue": return Str(target, "role") == "slider" ? [target!] : [];
            case "scroll": return WheelSliders(step, all, target, Of);
            case "key" or "typeText":
                var receivers = KeyReceivers(step, observation, retained);
                return Str(receivers.Leaf, "role") is "edit" or "combobox" ? [] : Of(receivers.Among.Prepend(receivers.Leaf!));
            default: return [];
        }
    }
    // The wheel goes to the native window under its point (step.wheelAt, on the screen). One with a slider of its own moves it;
    // a classic window that draws its controls itself may give the wheel to its focused one, wherever the point is: over
    // another slider, a list it draws too, or nothing. That slider is judged as well, or each one the window draws when no
    // focus is reported. Not where the toolkit finds the control by the point (byPoint).
    static List<JsonObject> WheelSliders(JsonObject step, List<JsonObject> all, JsonObject? target, Func<IEnumerable<JsonObject?>, List<JsonObject>> of)
    {
        var hits = step["wheelAt"] is JsonObject at ? all.Where(e => Bool(e, "visible", true) && Holds(e, Number(at, "x"), Number(at, "y"))).ToList() : [];
        var under = of(target != null ? [target, .. hits] : hits);
        if (Bool(step["wheelAt"], "byPoint") || under.Any(e => Number(e, "nativeWindow") != 0)) return under;
        var natives = Natives(all);
        // What scrolls by itself in a window of its own keeps the wheel; any other window may pass it to the one around it.
        var scrolls = hits.Where(e => Number(e, "nativeWindow") != 0 && (IsRows(e) || Str(e, "role") is "document" or "edit" or "combobox" or "spinner" or "scrollbar")).ToList();
        var windows = (under.Count > 0 ? under.Select(e => NativeOf(e, natives)) : (scrolls.Count > 0 ? scrolls : hits).Select(e => (long)Number(e, "nativeWindow"))).Where(w => w != 0).ToHashSet();
        var drawn = all.Where(e => Str(e, "role") == "slider" && Bool(e, "visible", true) && Number(e, "nativeWindow") == 0 && windows.Contains(NativeOf(e, natives))).ToList();
        var focused = all.Where(e => Bool(e, "focused") && !HoldsReceiver(e)).ToList();
        return [.. under.Concat(focused.Count == 0 ? drawn : drawn.Where(of(focused).Contains)).Distinct()];
    }
    // Toolkits that find the control under the wheel by its point, or whose container is scrolled by UI Automation (Pointer.cs).
    static bool WheelByPoint(nint window, int x, int y) => Win32.ClassName(window) is var name && new[] { "HwndWrapper", "Chrome_WidgetWin_", "Mozilla", "Windows.UI.", "ApplicationFrameWindow", "Qt" }.Any(start => name.StartsWith(start, StringComparison.Ordinal)) || Pointer.XamlAt(window, x, y);

    // The buttons Enter or Space (kinds: GardeFous.KeyKinds) may press: the one known to receive it, else each one that may.
    static List<JsonObject> PressedByKey(Receivers receivers, string[] kinds, List<JsonObject> all)
    {
        if (!kinds.Contains("submit") && !kinds.Contains("press")) return [];
        if (Str(receivers.Leaf, "role") is "button" or "splitbutton" or "link") return [receivers.Leaf!];
        var composed = all.Where(e => Str(e, "role") is "slider" or "scrollbar" or "spinner" or "combobox" or "titlebar").ToList(); // their arrows never take the focus
        return [.. receivers.Among.Where(e => Bool(e, "visible", true) && !Bool(e, "disabled") && (Str(e, "role") is "button" or "splitbutton" ||
            kinds.Contains("submit") && Str(e, "role") == "link" || kinds.Contains("press") && (Str(e, "role") is "checkbox" or "radio" || Str(e, "role") == "custom" && IsControl(e))) &&
            !composed.Any(whole => Inside(e, whole)))];
    }
    // What a key or a typed text may press: Enter for a line break; a space presses a button that has the focus, and a text of
    // spaces alone is the Space key.
    static string[] PressKinds(JsonObject step, Receivers receivers, bool textUsesEnter)
    {
        var kind = Str(step, "kind"); if (kind == "key") return GardeFous.KeyKinds(Str(step, "key"));
        if (kind != "typeText" && !(kind == "setValue" && textUsesEnter)) return [];
        var text = Str(step, "text", Str(step, "value")); var kinds = new List<string>();
        if (text.IndexOfAny(['\r', '\n']) >= 0) kinds.Add("submit");
        if (kind == "typeText" && Bool(step, "focusedText") && text.Contains(' ') && (Str(receivers.Leaf, "role") is "button" or "splitbutton" || text.Trim().Length == 0)) kinds.Add("press");
        return [.. kinds];
    }

    // Gives the safeguards (step.drawnOn, judged by CheckGesture) the text drawn on each control the gesture may act on that
    // publishes none, all from one reading of the window. One without a readable text keeps an empty label, which the step's
    // answer says (NoteUnjudgedPoint). The window unreadable: refused as for a click, unless the control is only one of the
    // buttons that might have the focus.
    internal static void JudgeReceivers(JsonObject step, JsonObject observation, JsonObject? target, JsonObject? retained, Func<JsonArray> read)
    {
        var all = Elements(observation).OfType<JsonObject>().ToList(); var receivers = KeyReceivers(step, observation, retained);
        bool Silent(JsonObject e) => !Named(e) && LabelInside(e, all).Length == 0;
        var sliders = MovedSliders(step, observation, target, retained).Where(Silent).ToList();
        var buttons = Str(step, "kind") is "key" or "typeText" ? PressedByKey(receivers, PressKinds(step, receivers, false), all).Where(Silent).ToList() : [];
        if (sliders.Count + buttons.Count == 0) return;
        JsonArray lines = [];
        if (sliders.Concat(buttons).Any(e => VisibleCenterOf(observation, e) != null))
            try { lines = read(); } catch (NativeConfirmationException) when (sliders.Count == 0 && receivers.Pressing == null) { }
        var labels = new JsonArray();
        foreach (var control in sliders.Concat(buttons))
        {
            var center = VisibleCenterOf(observation, control) ?? (0, 0); // out of the window: no text of it
            labels.Add((JsonNode)DrawnLabel(observation, lines, (int)(center.X + Number(observation["frame"], "left")), (int)(center.Y + Number(observation["frame"], "top")), control, control: true));
        }
        step["drawnOn"] = labels; step["ocrAround"] = Around(lines);
    }
}
