using System.Text.Json.Nodes;

// Which control a gesture really acts on, and what it says it does: one answer for every route (a key with or without a
// target, Enter and Space, typed characters, the wheel, setValue; a click and a drag find theirs at their point, PointText.cs).
// A key goes to the element that holds the focus, whatever the step names: a window, a pane or a document named as target only
// holds what receives it (recheck of 26/12/2026: `key end` aimed at a window moved « Slide to pay » without the user's yes).
// Many windows report no focused element in the background: the native window that holds the focus of the thread
// (step.focusWindow, set just before the input) is then the one. When it cannot be told, every candidate is judged.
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
        // What a surface holds in its own native window: a control with a window of its own would hold the focus itself.
        var natives = Natives(all);
        List<JsonObject> Within(JsonObject surface) { var own = NativeOf(surface, natives); return [.. all.Where(e => Bool(e, "visible", true) && Inside(e, surface) && NativeOf(e, natives) == own)]; }
        Receivers Surface(JsonObject surface) { var among = Within(surface); return new(surface, Field(surface) && !among.Any(e => Str(e, "role") is "button" or "splitbutton"), among); }

        if ((step["selector"] as JsonObject ?? step["focus"] as JsonObject) is { } selector)
        {
            JsonObject? named;
            try { named = StepTarget(observation, step, selector); } catch (ActionRefusedException) { named = Deepest(FindNative(observation, selector)); }
            if (named != null && (Str(step, "kind") != "key" || !HoldsReceiver(named))) return new(named, Field(named), []);
        }
        // The step's own click gives the focus to the field under its point.
        if (step["focusPoint"] != null) return new(null, false, []);
        var focused = all.Where(e => Bool(e, "focused")).ToList(); var leaf = Deepest(focused); var native = (long)Number(step, "focusWindow");
        if (focused.Count > 1) try { leaf = FocusedKeyLeaf(observation, retained, (nint)native) ?? leaf; } catch (ActionRefusedException) { return new(null, false, focused); }
        // A surface with a native window of its own may report the focus of that window alone, never of the control inside it.
        if (leaf != null) return HoldsReceiver(leaf) && Number(leaf, "nativeWindow") != 0 && !Web(leaf) ? Surface(leaf) : new(leaf, Field(leaf), []);
        for (var (holder, depth) = ((nint)native, 0); holder != 0 && leaf == null && depth < 64; holder = Win32.GetAncestor(holder, 1 /* GA_PARENT */), depth++)
            leaf = all.Where(e => Number(e, "nativeWindow") == holder).MaxBy(e => Number(e, "depth"));
        if (leaf != null && !HoldsReceiver(leaf)) return new(leaf, Field(leaf), []);
        // A list, a tree, a tab control: the keys go to it or to one of its own parts.
        if (leaf != null && Str(leaf, "role") is "list" or "table" or "tree" or "datagrid" or "calendar") return Surface(leaf);
        if (leaf != null && Str(leaf, "role") is "tab" or "header") return new(null, false, Within(leaf));
        return new(null, false, [.. all.Where(e => Bool(e, "visible", true))]);
    }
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
        "typeText" => Bool(step, "focusedText") && Str(step, "text", Str(step, "value")).Any(c => char.IsAsciiDigit(c) || c is '+' or '-'),
        _ => false,
    };
    // A key that moves a focused slider to another position or to its end: arrows, Home, End and Page keys with any modifier,
    // and what some applications' own sliders take too, « + », « - » and the digits, the keypad's included.
    static bool SliderKey(string keys) => keys.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Any(key => SliderKeys.IsMatch(NormalizeKeyChord(key)));
    static readonly System.Text.RegularExpressions.Regex SliderKeys = new(@"^(.*\+)?(end|home|left|right|up|down|page_?up|page_?down|prior|next|arrow\w+)$|^(shift\+)?([0-9+-]|plus|minus|add|subtract|numpad[0-9])$",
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
    // The wheel goes to what is under its point (step.wheelAt, on the screen). Over a bare surface, a classic window gets it as a
    // whole, and may give it to its focused part: that slider, or each one the window draws itself when no focus is reported.
    // Not where the toolkit finds the control by the point (byPoint), nor over what scrolls by itself.
    static List<JsonObject> WheelSliders(JsonObject step, List<JsonObject> all, JsonObject? target, Func<IEnumerable<JsonObject?>, List<JsonObject>> of)
    {
        var hits = step["wheelAt"] is JsonObject at ? all.Where(e => Bool(e, "visible", true) && Holds(e, Number(at, "x"), Number(at, "y"))).ToList() : [];
        if (of(target != null ? [target, .. hits] : hits) is { Count: > 0 } under) return under;
        if (Bool(step["wheelAt"], "byPoint") || hits.Any(e => Str(e, "role") is "list" or "listitem" or "table" or "datagrid" or "dataitem" or "tree" or "treeitem" or "document" or "edit" or "combobox" or "spinner" or "scrollbar")) return [];
        var windows = hits.Select(e => (long)Number(e, "nativeWindow")).Where(w => w != 0).ToHashSet();
        var natives = Natives(all);
        var drawn = all.Where(e => Str(e, "role") == "slider" && Bool(e, "visible", true) && Number(e, "nativeWindow") == 0 && windows.Contains(NativeOf(e, natives))).ToList();
        var focused = all.Where(e => Bool(e, "focused") && !HoldsReceiver(e)).ToList();
        return focused.Count == 0 ? drawn : [.. drawn.Where(of(focused).Contains)];
    }
    // Toolkits that find the control under the wheel by its point, or whose container is scrolled by UI Automation (Pointer.cs).
    static bool WheelByPoint(nint window) => Win32.ClassName(window) is var name && new[] { "HwndWrapper", "Chrome_WidgetWin_", "Mozilla", "Windows.UI.", "ApplicationFrameWindow", "Qt" }.Any(start => name.StartsWith(start, StringComparison.Ordinal));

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
