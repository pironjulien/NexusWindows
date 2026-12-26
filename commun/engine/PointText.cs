using System.Text.Json.Nodes;

// What a click or a drag presses, when its name does not say it. One rule: what is pressed is the deepest control at the point
// or aimed at, and only its own label counts, never the name of what contains it (a row, a WPF tab, which is the parent of
// all its content). Its label is its name, else the published text it contains (a button made of an icon and « Send »), else
// the text drawn in it, read by OCR (« Send » painted on an unnamed button).
// Without any control there (a window its toolkit draws itself, a canvas, an unpublished page) the guards had no word to
// judge: « Send » or « Delete permanently » clicked at its coordinates went out without the user's yes, while the same text
// aimed at by name was held (audit of 23/12/2026). The text drawn at the point is then judged like a button (a sentence is not
// one), with the lines around it as its dialog. The window is read only when nothing published tells: a point on a named
// button, a field, a row or a published text costs no reading, nor does a text the look read by OCR, just read again.
//   - No text at the point (an icon, a drawing): the click goes, and the step says that nothing could be judged; in a
//     small drawn dialog whose question deletes, sends or pays, it counts as the yes.
//   - The window cannot be read now (blank or failed capture, OCR failing): refused unless confirm:true, except for a named
//     element that has its own UI Automation gesture (invoke, toggle, select): it goes, with the same note.
//   - No OCR language in Windows: goes, with the same note.
static partial class McpServer
{
    // An element that says what a click on it does: a field, or a named control or text. A surface (window, pane, canvas,
    // page, image...) says nothing of what is drawn on it, whatever its name.
    internal static bool TellsWhatItIs(JsonObject element) => Bool(element, "visible", true) && Str(element, "role") switch
    {
        // An unnamed slider aimed at or moved is read all the same (Settled): « Slide to pay » may be drawn on it.
        "edit" or "combobox" or "spinner" or "slider" or "scrollbar" or "thumb" or "titlebar" or "separator" => true,
        // A text editor. A web page (Firefox's root has no id of its own), a PDF or any other document is a surface.
        "document" => Bool(element, "editable") && !Str(element, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase),
        "" or "window" or "pane" or "group" or "custom" or "image" or "list" or "table" or "tree" or "datagrid" or "toolbar" or "statusbar" or
            "menubar" or "menu" or "header" or "appbar" or "calendar" or "semanticzoom" or "tooltip" or "unknown" => false,
        "tab" when element["selected"] is not JsonValue => false, // the tab control itself, not one of its tabs
        _ => Named(element),
    };
    // A name with something to read: not empty, nor the glyph of an icon font alone (private use area).
    static bool Named(JsonObject element) => Str(element, "name").Any(c => !char.IsWhiteSpace(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.PrivateUse);

    // A control a click presses by itself. A cell (custom with a selected state) belongs to its row; the arrow of a scroll bar
    // or of a slider, to that bar.
    static bool IsControl(JsonObject element) => Bool(element, "visible", true) && Str(element, "role") switch
    {
        "button" or "splitbutton" or "link" or "menuitem" or "checkbox" or "radio" or "edit" or "combobox" or "spinner" or "slider" or "scrollbar" => true,
        "listitem" or "treeitem" or "dataitem" or "tab" => element["selected"] is JsonValue || Bool(element, "invoke"),
        "custom" => Bool(element, "invoke") && element["selected"] is not JsonValue,
        "document" => TellsWhatItIs(element),
        _ => false,
    };
    // setValue on a slider moves it, as a drag of its thumb does, and so does a key it takes (SliderKey).
    static bool MovesSlider(JsonObject step, JsonObject? target) => Str(target, "role") == "slider" && (Str(step, "kind") == "setValue" || Str(step, "kind") == "key" && SliderKey(Str(step, "key")));
    // A key that moves a focused slider to another position or to its end: arrows, Home, End and Page keys with any modifier,
    // and what some applications' own sliders take too, « + », « - » and the digits, the keypad's included.
    static bool SliderKey(string keys) => keys.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Any(key => SliderKeys.IsMatch(NormalizeKeyChord(key)));
    static readonly System.Text.RegularExpressions.Regex SliderKeys = new(@"^(.*\+)?(end|home|left|right|up|down|page_?up|page_?down|prior|next|arrow\w+)$|^(shift\+)?([0-9+-]|plus|minus|add|subtract|numpad[0-9])$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    // The sliders a key may move: the focused one or the one the step names, or the slider around its focused thumb; none when
    // the key goes elsewhere. A window in the background often reports no focused element: the control that holds the focus
    // of its thread (step.focusWindow, set at the key's entry guard) is the one. When it cannot be told, every slider counts.
    internal static List<JsonObject> SlidersMovedByKey(JsonObject step, JsonObject observation, JsonObject? retained)
    {
        if (Str(step, "kind") != "key" || !SliderKey(Str(step, "key"))) return [];
        var elements = Elements(observation).OfType<JsonObject>().ToList();
        List<JsonObject> Every(bool focused) => [.. elements.Where(e => Str(e, "role") == "slider" && !Bool(e, "ocr") && Bool(e, "visible", true) && (!focused || Bool(e, "focused")))];
        var (leaf, _) = KeyLeaf(step, observation, elements);
        if ((step["selector"] as JsonObject ?? step["focus"] as JsonObject) is null)
        {
            if (elements.Count(e => Bool(e, "focused")) > 1) try { leaf = FocusedKeyLeaf(observation, retained) ?? leaf; } catch (ActionRefusedException) { return Every(focused: true); }
            if (leaf == null && Number(step, "focusWindow") is var focus and not 0) leaf = elements.Where(e => Number(e, "nativeWindow") == focus).MaxBy(e => Number(e, "depth"));
            if (leaf == null || !Bool(leaf, "focused") && Str(leaf, "role") is "window" or "pane" or "document" or "custom" or "group") return Every(focused: false);
        }
        if (leaf == null || Str(leaf, "role") is "edit" or "combobox") return [];
        return Str(leaf, "role") == "slider" ? [leaf] : elements.LastOrDefault(e => Str(e, "role") == "slider" && Inside(leaf, e)) is { } around ? [around] : [];
    }
    static bool Inside(JsonObject element, JsonObject container) => Under(element, (int)Number(container, "index", -1));
    static bool Settled(JsonObject control, List<JsonObject> all) => Str(control, "role") == "slider" ? Named(control) : TellsWhatItIs(control) || all.Any(e => Str(e, "role") is "scrollbar" or "spinner" && Inside(control, e));
    // The deepest control among the elements under the point, a group shaped like a button included (it is pressed, not the row
    // that holds it). Two of them when a surface lies over another (a dialog over a
    // page), and the tree does not say which is on top: the one that has no label yet comes first.
    static JsonObject? Pressed(List<JsonObject> hits, List<JsonObject> all)
    {
        var controls = hits.Where(e => IsControl(e) || ShapedLikeAButton(e, all)).ToList();
        var deepest = controls.Where(c => !controls.Any(other => Inside(other, c))).OrderByDescending(c => Number(c, "depth")).ToList();
        var pressed = deepest.FirstOrDefault(c => !Settled(c, all)) ?? deepest.FirstOrDefault();
        // The part of a slider's track under the point moves that slider: its label counts.
        return pressed == null ? null : all.FirstOrDefault(e => Str(e, "role") == "slider" && Inside(pressed, e)) ?? pressed;
    }
    // What an element says by itself: everything it contains, but the other controls and what they contain.
    static List<JsonObject> Content(JsonObject element, List<JsonObject> all)
    {
        var inside = all.Where(e => Inside(e, element) && Bool(e, "visible", true)).ToList();
        var controls = inside.Where(IsControl).ToList();
        return [.. inside.Where(e => !controls.Contains(e) && !controls.Any(c => Inside(e, c)))];
    }
    // A thumb is a part of its slider, never its label (Windows names it « Position », which hid the text drawn on the slider).
    static string LabelInside(JsonObject element, List<JsonObject> all) => string.Join(" ", Content(element, all).Where(e => Named(e) && Str(e, "role") != "thumb").Select(e => Str(e, "name").Trim()).Distinct());
    // The control with its published label for name, when it has none of its own.
    static JsonObject WithLabel(JsonObject element, List<JsonObject> all)
    {
        if (!IsControl(element) || Named(element) || LabelInside(element, all) is not { Length: > 0 } label) return element;
        var labelled = element.DeepClone().AsObject(); labelled["name"] = label; return labelled;
    }
    // A clickable group whose whole published content is one label, at most four lines of text high: a button by its shape. The
    // clickable wrapper of a page is not.
    static bool ShapedLikeAButton(JsonObject element, List<JsonObject> all) => Bool(element, "invoke") && Str(element, "role") is not "window" && element["bounds"] is JsonArray { Count: 4 } own &&
        Content(element, all).Where(e => Str(e, "role") == "text" && Named(e)).Select(e => e["bounds"]).OfType<JsonArray>().Where(b => b.Count == 4).Select(b => b[3]!.GetValue<double>()).DefaultIfEmpty().Max() * 4 >= own[3]!.GetValue<double>();

    // The elements whose rectangle holds a point of the screen.
    internal static List<JsonObject> HitsAt(JsonObject snapshot, double x, double y) => [.. Elements(snapshot).OfType<JsonObject>().Where(e => Holds(e, x, y))];
    static bool Holds(JsonObject element, double x, double y) => element["bounds"] is JsonArray { Count: 4 } b && x >= b[0]!.GetValue<double>() && y >= b[1]!.GetValue<double>() &&
        x < b[0]!.GetValue<double>() + b[2]!.GetValue<double>() && y < b[1]!.GetValue<double>() + b[3]!.GetValue<double>();

    // Gives the safeguards (step.pointText, judged by CheckGesture) the label of what the gesture presses, when neither its target
    // nor what contains it is that label. target: the element aimed at, null for a point (x, y, on the screen). read: the lines
    // the window draws, asked for only when nothing published tells.
    internal static void JudgePressed(JsonObject step, JsonObject snapshot, JsonObject? target, double x, double y, Func<JsonArray> read)
    {
        if (Str(step, "kind") is not ("click" or "drag") && !MovesSlider(step, target) || step["ocrTarget"] != null) return;
        // An option read by messages (ComUia.Synthetic) has no place on screen; its name is its whole label, judged as such.
        if (target != null && Named(target) && target["runtimeId"] is JsonArray id && RuntimeIdInts(id) is [ComUia.Synthetic, _, ComUia.SyntheticItem, _]) return;
        var all = Elements(snapshot).OfType<JsonObject>().ToList(); var center = target != null ? VisibleCenterOf(snapshot, target) : null;
        if (center is { } middle) (x, y) = (middle.X + Number(snapshot["frame"], "left"), middle.Y + Number(snapshot["frame"], "top"));
        // An element that is no control (a group, an image, a text) is clicked at its center: what is there gets the click.
        var hits = target != null && (center == null || IsControl(target)) ? [target] : HitsAt(snapshot, x, y);
        // A named button laid over deeper content (a dialog drawn over its page) may be the one on top: it is judged as well.
        if (target == null && hits.MaxBy(e => Number(e, "depth")) is { } last &&
            hits.Where(e => Str(e, "role") is "button" or "splitbutton" or "link" or "menuitem" && Bool(e, "visible", true) && Named(e) && !ReferenceEquals(e, last) && !Inside(last, e)).ToList() is { Count: > 0 } over)
            step["pointOver"] = new JsonArray([.. over.Select(e => (JsonNode)e.DeepClone())]);
        // A box ticked or unticked is a setting, whatever is drawn on it.
        bool Sets(JsonObject e) => e["checked"] is JsonValue && Str(step["expect"], "field") == "checked";
        void Labelled(JsonObject element, string label) => step["pointText"] = new JsonObject { ["role"] = Str(element, "role"), ["name"] = label };
        var pressed = Pressed(hits, all);
        var tells = pressed == null ? hits.Where(e => TellsWhatItIs(e) || Sets(e)).MaxBy(e => Number(e, "depth")) : Settled(pressed, all) || Sets(pressed) ? pressed : null;
        if (tells != null)
        {
            if (target != null && Named(tells) && Number(tells, "index", -1) != Number(target, "index", -1) && !Inside(target, tells)) Labelled(tells, Str(tells, "name"));
            return;
        }
        if (pressed != null && LabelInside(pressed, all) is { Length: > 0 } label) { Labelled(pressed, label); return; }
        JudgePoint(step, snapshot, target != null && center == null ? [] : read(), (int)x, (int)y, pressed ?? target, pressed != null);
    }
    static JsonArray ReadDrawnText(SessionState state, JsonObject step, JsonObject snapshot, JsonObject? target)
    {
        try
        {
            var shot = ReadNativeCapture(state, snapshot, textOnly: true);
            var request = NativeRequest(state, "ocr"); request["path"] = Str(shot, "path"); request["words"] = true;
            var read = ObjectOf(ExecuteInternal(request));
            if (Str(read, "unavailable") is { Length: > 0 } why && !Bool(read, "missing")) throw new CaptureUnavailableException(why);
            return read["lines"] as JsonArray ?? [];
        }
        catch (Exception error) when (error is not (EmergencyStopException or JulienActiveException or ActionRefusedException))
        {
            var ownGesture = target != null && Str(target, "name").Trim().Length > 0 && PointGesture([target]) != null;
            if (!Bool(step, "confirm") && !ownGesture) throw new NativeConfirmationException($"What is drawn there cannot be read ({error.Message}), so it cannot be judged: nothing sent. Look again; confirm:true requires the user's explicit order for what this gesture does");
            return [];
        }
    }
    // within: the control pressed, or the element aimed at when there is none; only the text inside it counts.
    static void JudgePoint(JsonObject step, JsonObject snapshot, JsonArray lines, int x, int y, JsonObject? within, bool control)
    {
        var all = Elements(snapshot).OfType<JsonObject>().ToList(); var own = within == null ? [] : Str(within, "role") == "slider" ? [.. all.Where(e => Inside(e, within))] : Content(within, all); // the two sides of a slider's track are buttons (« Page right »)
        // The text of another published element is that element's, but for what holds the point (it contains what is pressed) and
        // for a text laid over the control pressed (its neighbour in the tree).
        bool Over(JsonObject e) => control && Str(e, "role") == "text" && e["bounds"] is JsonArray { Count: 4 } b && Holds(within!, b[0]!.GetValue<double>() + b[2]!.GetValue<double>() / 2, b[1]!.GetValue<double>() + b[3]!.GetValue<double>() / 2);
        var others = all.Where(e => TellsWhatItIs(e) && !Holds(e, x, y) && !own.Contains(e) && !Over(e)).ToList();
        // A canvas keeps its name, which says nothing of what is drawn at the point.
        control = control && !(Str(within, "role") == "custom" && Named(within!));
        var label = new JsonObject { ["role"] = control ? Str(within, "role") : "text", ["name"] = DrawnTextAt(lines, x, y, others, within, whole: control) ?? "" };
        // A box or a row is judged as such, everything else as the button it is or may be (GestureLabels).
        if (GestureLabels.KindOf(label) is GestureLabels.Kind.Command or GestureLabels.Kind.Link) { label["ocr"] = true; if (!control) label["drawn"] = true; }
        step["pointText"] = label;
        step["ocrAround"] = new JsonArray(lines.OfType<JsonObject>().Select(line => (JsonNode)JsonValue.Create(Str(line, "text"))!).ToArray());
    }

    // The text drawn at a point: the closest one within a button's padding (3 heights of its line beside it, 1.5 above or
    // below). A line OCR read across two buttons (« Cancel    Send ») is cut where the gap between its words is wider than
    // the line is high. The text of the other published elements is left out. With an element aimed at, only the text inside
    // it counts, at any distance when it is one line high. whole: a control, whose label is all the text inside it.
    static string? DrawnTextAt(JsonArray lines, int x, int y, List<JsonObject> others, JsonObject? within, bool whole)
    {
        var tall = within?["bounds"] is JsonArray { Count: 4 } own ? own[3]!.GetValue<double>() : double.MaxValue;
        (string Text, double Distance)? best = null; var all = new List<string>();
        foreach (var line in lines.OfType<JsonObject>().OrderBy(l => Number(l, "top")))
        {
            var height = Math.Max(1, Number(line, "height"));
            var words = (line["words"] as JsonArray ?? []).OfType<JsonObject>().OrderBy(w => Number(w, "left")).ToList();
            if (words.Count == 0) words = [line];
            for (int from = 0, to = 1; from < words.Count; from = to, to++)
            {
                while (to < words.Count && Number(words[to], "left") - Number(words[to - 1], "left") - Number(words[to - 1], "width") <= height) to++;
                var left = Number(words[from], "left"); var right = Number(words[to - 1], "left") + Number(words[to - 1], "width");
                var top = Number(line, "top"); var (middleX, middleY) = ((left + right) / 2, top + height / 2);
                if (others.Any(e => Holds(e, middleX, middleY)) || within != null && !Holds(within, middleX, middleY)) continue;
                var text = string.Join(" ", words.Skip(from).Take(to - from).Select(w => Str(w, "text"))); all.Add(text);
                var beside = Math.Max(0, Math.Max(left - x, x - right)); var above = Math.Max(0, Math.Max(top - y, y - top - height));
                if (tall > 4 * height && (beside > 3 * height || above > 1.5 * height) || best is { } closer && closer.Distance <= beside + above) continue;
                best = (text, beside + above);
            }
        }
        return whole ? string.Join(" ", all) : best?.Text;
    }

    internal const string UnjudgedPointNote = "No text could be read there: the safeguards could not judge what it does.";
    internal static void NoteUnjudgedPoint(JsonObject stepResult, JsonObject step)
    {
        if (step["pointText"] is JsonObject text && Str(text, "name").Length == 0 && Str(stepResult, "status") is not ("already-satisfied" or "failed"))
            stepResult["message"] = (Str(stepResult, "message") + " " + UnjudgedPointNote).Trim();
    }
}
