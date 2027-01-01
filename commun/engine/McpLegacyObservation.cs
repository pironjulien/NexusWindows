using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

static partial class McpServer
{
    internal sealed class NativeLookMemory
    {
        public string Identity = "";
        public int Next;
        public Dictionary<string, int> Ids = new(StringComparer.Ordinal);
        public Dictionary<int, string> Lines = new();
        // What "changes" compares: each element's line without position, and its centre in the window's own frame
        // (README: moving the window is not a change, a scroll is a move); kept whether or not an image is shown.
        public Dictionary<int, string> Contents = new();
        public Dictionary<int, string> Places = new();
        // What each element was when it was last told, to say « (was …) » and to follow an element its application renames
        // (Calculator's display: another name, so another index).
        public Dictionary<int, ElementFact> Facts = new();
        // The window's elements were listed whole (not a query, a region, an image): an act may then answer by changes.
        public bool Listed;
        public HashSet<int> Shown = new();
        public JsonObject? Image;
        public Dictionary<string, string> Sent = new(StringComparer.Ordinal);
    }
    internal sealed record ElementFact(string Role, string Id, string Corner, string Name, string States, string Runtime = "");
    internal static ElementFact FactOf(JsonObject element, JsonObject? frame)
    {
        var states = "";
        if (element["value"] != null && !Bool(element, "password")) states += $" value=\"{Truncate(Str(element, "value"), 80)}\"";
        foreach (var field in new[] { "checked", "selected", "expanded" }) if (element[field] != null) states += $" {field}={element[field]}";
        states += Bool(element, "disabled") ? " disabled=true" : "";
        var corner = frame != null && element["bounds"] is JsonArray { Count: 4 } b ? $"{Math.Round(b[0]!.GetValue<double>() - Number(frame, "left"))},{Math.Round(b[1]!.GetValue<double>() - Number(frame, "top"))}" : "";
        return new(Str(element, "role"), Str(element, "automationId"), corner, Truncate(Str(element, "name"), 80), states, element["runtimeId"] is JsonArray { Count: > 0 } id ? id.ToJsonString() : "");
    }
    // « (was "L'affichage est 0") »: what differs from the element as it was last told, nothing when only its focus or place did.
    internal static string Was(ElementFact old, ElementFact now)
    {
        var name = old.Name != now.Name ? $" \"{old.Name}\"" : "";
        var states = old.States != now.States ? old.States.Length > 0 ? old.States : " without that state" : "";
        return name.Length + states.Length > 0 ? $" (was{name}{states})" : "";
    }
    // The elements that got another index, new -> old: the same live element under the same name (File Explorer numbers its
    // files by position, so one file deleted renumbers all those below), then those their application renamed: the same role
    // and automation id, else the same role at the same corner of the window. One on each side; anything less certain stays
    // one added and one removed, and so does an item of a list, whose number and place pass to its neighbour.
    static bool Item(ElementFact fact) => fact.Role is "listitem" or "treeitem" or "dataitem" or "headeritem" or "tab" && fact.Id.All(char.IsAsciiDigit);
    internal static Dictionary<int, int> Renamed(IReadOnlyDictionary<int, ElementFact> before, IReadOnlyDictionary<int, ElementFact> after)
    {
        var pairs = new Dictionary<int, int>();
        foreach (var key in new Func<ElementFact, string>[]
        {
            f => f.Runtime.Length > 0 && f.Name.Length > 0 ? f.Role + f.Runtime + f.Name : "",
            f => f.Id.Length > 0 && !Item(f) ? f.Role + "#" + f.Id : "",
            f => f.Corner.Length > 0 && !Item(f) ? f.Role + "@" + f.Corner : "",
        })
        {
            var gone = before.Where(p => !after.ContainsKey(p.Key) && !pairs.ContainsValue(p.Key) && key(p.Value).Length > 0).GroupBy(p => key(p.Value)).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.Single().Key);
            foreach (var g in after.Where(p => !before.ContainsKey(p.Key) && !pairs.ContainsKey(p.Key) && key(p.Value).Length > 0).GroupBy(p => key(p.Value)).Where(g => g.Count() == 1).ToList())
                if (gone.TryGetValue(g.Key, out var old)) pairs[g.Single().Key] = old;
        }
        return pairs;
    }
    static readonly ConditionalWeakTable<SessionState, Dictionary<long, NativeLookMemory>> NativeLooks = new();
    [ThreadStatic] static (long Window, string Birth)? BoundObservationIdentity;
    internal static NativeLookMemory LookMemory(SessionState state, long window, JsonObject? snapshot = null)
    {
        var windows = NativeLooks.GetOrCreateValue(state);
        if (!windows.TryGetValue(window, out var memory)) windows[window] = memory = new();
        if (snapshot != null)
        {
            var identity = Str(snapshot, "processStartedUtc") + "|" + Str(snapshot, "revision");
            if (memory.Identity != identity) windows[window] = memory = new() { Identity = identity };
        }
        return memory;
    }
    static string NodeKey(JsonObject snapshot, JsonObject element) => StableIdentityPart(snapshot, element).ToJsonString(JsonOut);
    internal static void PublishNativeIndices(SessionState state, JsonObject snapshot, NativeLookMemory memory)
    {
        var translated = new Dictionary<int, int>();
        var used = new HashSet<int>();
        foreach (var element in Elements(snapshot).OfType<JsonObject>())
        {
            var key = NodeKey(snapshot, element);
            // Two elements a provider describes identically (Programs and Features, 13/12/2026: "An item with the same
            // key has already been added. Key: 51") keep distinct numbers: the next one of the same description is its
            // own key, stable from one look to the next.
            for (var occurrence = 2; memory.Ids.TryGetValue(key, out var taken) && used.Contains(taken); occurrence++)
                key = NodeKey(snapshot, element) + "#" + occurrence;
            if (!memory.Ids.TryGetValue(key, out var id)) memory.Ids[key] = id = ++memory.Next;
            used.Add(id);
            translated[(int)Number(element, "index")] = id;
        }
        foreach (var element in Elements(snapshot).OfType<JsonObject>())
        {
            element["index"] = translated[(int)Number(element, "index")];
            element["ancestors"] = new JsonArray((element["ancestors"] as JsonArray ?? new()).Select(i => (JsonNode)JsonValue.Create(translated[i!.GetValue<int>()])!).ToArray());
        }
        // The focused element and the full tree name the same indices as the elements (01/12/2026: "focused_element":
        // "14 text ..." beside an element list where that element was [15], in every native window).
        if (snapshot["accessibility"] is JsonObject accessibility)
        {
            if (accessibility["focused_element"] is JsonValue focused && focused.TryGetValue<string>(out var line)) accessibility["focused_element"] = RenumberLine(line, translated);
            if (accessibility["tree"] is JsonValue tree && tree.TryGetValue<string>(out var text))
                accessibility["tree"] = string.Join("\n", text.Split('\n').Select(l => RenumberLine(l, translated)));
        }
    }
    // "<spaces><index> <rest>" with the engine's index replaced by the published one; any other line unchanged.
    internal static string RenumberLine(string line, IReadOnlyDictionary<int, int> translated)
    {
        var start = 0; while (start < line.Length && line[start] == ' ') start++;
        var end = start; while (end < line.Length && char.IsAsciiDigit(line[end])) end++;
        if (end == start || end >= line.Length || line[end] != ' ' || !int.TryParse(line.AsSpan(start, end - start), out var raw) || !translated.TryGetValue(raw, out var id)) return line;
        return string.Concat(line.AsSpan(0, start), id.ToString(System.Globalization.CultureInfo.InvariantCulture), line.AsSpan(end));
    }
    internal static JsonObject RequireNativeFrame(JsonObject snapshot)
    {
        if (snapshot["frame"] is not JsonObject frame || new[] { "left", "top", "width", "height" }.Any(field => !double.IsFinite(Number(frame, field, double.NaN)))
            || Number(frame, "width") <= 0 || Number(frame, "height") <= 0)
            throw new ActionRefusedException("The current window has no attested capture frame; look again before requesting an image or OCR");
        return frame;
    }
    // UIA controls without their own HWND belong to the observed root: the
    // native Marks.Scoped contract represents that scope with numeric zero.
    internal static JsonArray NativeCaptureMarks(JsonObject snapshot, string marks) =>
        new(Elements(snapshot).OfType<JsonObject>().Where(e => e["bounds"] is JsonArray && (marks == "all" || Str(e, "name").Length == 0 || Bool(e, "ocr"))).Take(400)
            .Select(e => (JsonNode)new JsonObject { ["index"] = e["index"]!.DeepClone(), ["bounds"] = e["bounds"]!.DeepClone(), ["scope"] = e["nativeWindow"]?.DeepClone() ?? JsonValue.Create(0L) }).ToArray());
    static JsonObject ReadNativeCapture(SessionState state, JsonObject snapshot, JsonArray? zoom = null, string marks = "none", bool textOnly = false)
    {
        var frame = RequireNativeFrame(snapshot);
        var request = NativeRequest(state, "capture"); request["directory"] = Path.Combine(NativeStateRoot(state.Agent), "captures");
        if (zoom != null) request["zoom"] = zoom;
        if (textOnly) request["textOnly"] = true;
        if (marks != "none")
        {
            request["treeFrame"] = frame.DeepClone();
            request["marks"] = NativeCaptureMarks(snapshot, marks);
        }
        var shot = ObjectOf(ExecuteInternal(request));
        if (Bool(shot, "blank") || Str(shot, "path").Length == 0) throw new CaptureUnavailableException("The application returned a blank image; no usable screenshot was published");
        if (shot["windowFrame"] is not JsonObject capturedFrame || !JsonNode.DeepEquals(capturedFrame, snapshot["frame"]))
            throw new ActionRefusedException("Window geometry changed during capture; look again");
        return shot;
    }
    static void AppendNativeOcr(SessionState state, JsonObject snapshot, JsonObject shot, NativeLookMemory memory)
    {
        var frame = RequireNativeFrame(snapshot);
        var request = NativeRequest(state, "ocr"); request["path"] = Str(shot, "path");
        var ocr = ObjectOf(ExecuteInternal(request)); snapshot["ocr"] = ocr.DeepClone();
        foreach (var line in (ocr["lines"] as JsonArray ?? new()).OfType<JsonObject>())
        {
            var text = Str(line, "text"); if (text.Length == 0) continue;
            var key = "ocr|" + text + "|" + Number(line, "left") + "|" + Number(line, "top");
            if (!memory.Ids.TryGetValue(key, out var id)) memory.Ids[key] = id = ++memory.Next;
            Elements(snapshot).Add(EngineJson.Node(new JsonObject { ["index"] = id, ["role"] = "text", ["name"] = text, ["ocr"] = true,
                ["bounds"] = new JsonArray(Number(line, "left"), Number(line, "top"), Number(line, "width"), Number(line, "height")), ["ocrFrame"] = frame.DeepClone(), ["ancestors"] = new JsonArray() }));
        }
    }
    internal static string NativeLine(JsonObject element, JsonObject? reference)
    {
        var line = $"[{element["index"]}] {element["role"]} \"{Str(element, "name")}\"" + (Str(element, "context").Length > 0 ? $" ({Str(element, "context")})" : "");
        if (Bool(element, "ocr")) line += " (OCR)";
        if (element["value"] != null && !Bool(element, "password")) line += $" = \"{Str(element, "value")}\"";
        // This line is what the AI reads (the JSON twin no longer goes out, McpServer.ForWire): a state that can change is
        // said both ways, the others only when they hold; the automation id serves the selectors.
        foreach (var field in new[] { "checked", "selected", "expanded" }) if (element[field] != null) line += $" {field}={element[field]}";
        foreach (var field in new[] { "disabled", "focused", "password", "valueTruncated", "isDefault" }) if (Bool(element, field)) line += $" {field}=true";
        foreach (var flag in element["flags"] as JsonArray ?? []) line += " " + flag;
        if (Str(element, "automationId") is { Length: > 0 } id && id != Str(element, "name")) line += " id=" + id;
        if (Str(element, "accessKey") is { Length: > 0 } accessKey) line += $" key=\"{accessKey}\"";
        if (Str(element, "description") is { Length: > 0 } description && description != Str(element, "name")) line += $" ({Truncate(description, 120)})";
        if (reference?["frame"] is JsonObject frame && element["bounds"] is JsonArray { Count: 4 } bounds)
        {
            var x = (bounds[0]!.GetValue<double>() + bounds[2]!.GetValue<double>() / 2 - Number(frame, "left")) * Number(reference, "width") / Number(frame, "width");
            var y = (bounds[1]!.GetValue<double>() + bounds[3]!.GetValue<double>() / 2 - Number(frame, "top")) * Number(reference, "height") / Number(frame, "height");
            line += $" @{Math.Round(x)},{Math.Round(y)}";
        }
        return line;
    }
    // Centre of an element in its window's own frame ("" without bounds or frame): moving the window changes nothing.
    internal static string PlaceInWindow(JsonObject element, JsonObject? frame)
    {
        if (frame == null || element["bounds"] is not JsonArray { Count: 4 } b) return "";
        var x = b[0]!.GetValue<double>() + b[2]!.GetValue<double>() / 2 - Number(frame, "left");
        var y = b[1]!.GetValue<double>() + b[3]!.GetValue<double>() / 2 - Number(frame, "top");
        return $"{Math.Round(x)},{Math.Round(y)}";
    }
    // [2-21] [25] [30-31]: indices grouped into consecutive runs.
    internal static string IndexRanges(IEnumerable<int> indices)
    {
        var parts = new List<string>(); int? start = null, end = null;
        foreach (var i in indices.Order())
        {
            if (end == i - 1) { end = i; continue; }
            if (start != null) parts.Add(start == end ? $"[{start}]" : $"[{start}-{end}]");
            start = end = i;
        }
        if (start != null) parts.Add(start == end ? $"[{start}]" : $"[{start}-{end}]");
        return string.Join(" ", parts);
    }
    // Number of descendants of each element, from the ancestor chains every element carries.
    internal static Dictionary<int, int> ParentCounts(JsonObject snapshot)
    {
        var counts = new Dictionary<int, int>();
        foreach (var element in Elements(snapshot).OfType<JsonObject>())
            foreach (var ancestor in element["ancestors"] as JsonArray ?? new()) { var key = ancestor!.GetValue<int>(); counts[key] = counts.GetValueOrDefault(key) + 1; }
        return counts;
    }
    // A layout wrapper: an unnamed pane/group/custom with no id, value or focus, which only holds other elements.
    internal static bool EmptyContainer(JsonObject element, Dictionary<int, int> descendants)
        => Str(element, "role") is "pane" or "group" or "custom" && Str(element, "name").Length == 0 && Str(element, "automationId").Length == 0
            && element["value"] == null && !Bool(element, "focused") && !Bool(element, "ocr") && descendants.GetValueOrDefault((int)Number(element, "index", -1)) > 0;
    // A label that repeats its parent: an image or text without action, value or focus whose name is its direct parent's
    // name or value (Gemini's 24 cards list each title twice, button then image; an edit repeats its value as text, 08/11).
    // The parent stays listed and carries the action; the echo comes back with detail="full".
    internal static bool EchoLabel(JsonObject element, Dictionary<int, JsonObject> byIndex)
    {
        if (Str(element, "role") is not ("image" or "text") || Bool(element, "invoke") || Bool(element, "focused") || Bool(element, "ocr") || Bool(element, "selected") || Bool(element, "checked")
            || element["value"] != null || element["actions"] is JsonArray { Count: > 0 }) return false;
        var name = NormalizeLegacyText(Str(element, "name"));
        if (name.Length == 0 || element["ancestors"] is not JsonArray { Count: > 0 } ancestors || !byIndex.TryGetValue(ancestors[^1]!.GetValue<int>(), out var parent)) return false;
        return name == NormalizeLegacyText(Str(parent, "name")) || name == NormalizeLegacyText(Str(parent, "value"));
    }
    // show="table": headers then rows of the grid at or under element N (GridPattern/TablePattern, Explorer Details view,
    // DataGridView, WPF DataGrid), or, without a grid (Task Manager), the rows of the observed tree: list, data or tree
    // items under N, one cell per child.
    static JsonObject NativeTable(SessionState state, JsonObject snapshot, int within, int maximum)
    {
        var all = Elements(snapshot).OfType<JsonObject>().ToList();
        var root = all.First(e => Number(e, "index", -1) == within);
        if (root["runtimeId"] is JsonArray { Count: > 0 } runtimeId)
        {
            var request = NativeRequest(state, "table");
            request["runtimeId"] = runtimeId.DeepClone(); request["nativeWindow"] = root["nativeWindow"]?.DeepClone(); request["maxRows"] = maximum;
            try
            {
                var read = ObjectOf(ExecuteInternal(request));
                if (Bool(read, "grid"))
                    return new JsonObject { ["source"] = "grid", ["headers"] = read["headers"]!.DeepClone(), ["rows"] = read["rows"]!.DeepClone(),
                        ["rowCount"] = read["rowCount"]!.DeepClone(), ["columnCount"] = read["columnCount"]!.DeepClone() };
            }
            catch (Exception error) when (error is InvalidOperationException or System.Runtime.InteropServices.COMException && error is not ActionRefusedException) { }
        }
        return TreeTable(all, within, maximum);
    }
    internal static JsonObject TreeTable(List<JsonObject> all, int within, int maximum)
    {
        int Parent(JsonObject e) => e["ancestors"] is JsonArray { Count: > 0 } chain ? chain[^1]!.GetValue<int>() : -1;
        bool Under(JsonObject e) => (e["ancestors"] as JsonArray)?.Any(i => i!.GetValue<int>() == within) == true;
        string Text(JsonObject e) => Str(e, "value").Length > 0 && !Bool(e, "password") ? Str(e, "value") : Str(e, "name");
        var items = all.Where(e => Under(e) && Str(e, "role") is "listitem" or "dataitem" or "treeitem").ToList();
        var itemIndexes = items.Select(e => (int)Number(e, "index")).ToHashSet();
        var rows = new List<List<string>>();
        // Cells grouped in row containers (DataGridView: custom "Row 0" holding one data item per column), else one row
        // per item with one cell per child (WinForms ListView, Task Manager).
        var grouped = items.Where(e => Parent(e) != within && !itemIndexes.Contains(Parent(e))).GroupBy(Parent).ToList();
        if (grouped.Count > 0 && grouped.All(g => g.Count() > 1) && grouped.Sum(g => g.Count()) == items.Count)
            rows = grouped.Select(g => g.Select(Text).ToList()).ToList();
        else foreach (var item in items)
        {
            var index = (int)Number(item, "index");
            var cells = all.Where(e => Parent(e) == index && Str(e, "role") is not ("listitem" or "dataitem" or "treeitem" or "image")).Select(Text).ToList();
            if (cells.Count == 0 || Str(item, "name").Length > 0 && !cells.Contains(Str(item, "name"))) cells.Insert(0, Text(item));
            rows.Add(cells);
        }
        var columns = rows.Select(r => r.Count).DefaultIfEmpty(0).Max();
        // Column headers: the first container of header items that holds no row (row headers sit inside their rows).
        var rowParents = items.Select(Parent).ToHashSet();
        var headers = all.Where(e => Under(e) && Str(e, "role") is "header" or "headeritem" && !rowParents.Contains(Parent(e)))
            .GroupBy(Parent).Where(g => g.Count() > 1).Select(g => g.Select(e => Str(e, "name")).ToList()).FirstOrDefault() ?? [];
        if (headers.Count == columns + 1) headers.RemoveAt(0); // top-left corner cell of a grid with row headers
        return new JsonObject { ["source"] = "tree", ["headers"] = new JsonArray(headers.Select(h => (JsonNode)JsonValue.Create(h)!).ToArray()),
            ["rows"] = new JsonArray(rows.Take(maximum).Select(r => (JsonNode)new JsonArray(r.Select(c => (JsonNode)JsonValue.Create(c)!).ToArray())).ToArray()),
            ["rowCount"] = rows.Count, ["columnCount"] = Math.Max(headers.Count, columns) };
    }
    internal const int TableCell = 500; // a longer cell ends with « … »; format="json" gives it whole
    internal static List<string> TableLines(JsonObject table)
    {
        // Bidirectional marks (Explorer dates) are dropped: invisible, they only cost characters.
        static string Cell(JsonNode? c) => Truncate(Regex.Replace(c?.GetValue<string>() ?? "", "[\u200E\u200F\u202A-\u202E]", ""), TableCell).Replace(" | ", " / ");
        var lines = new List<string>();
        if (table["headers"] is JsonArray { Count: > 0 } headers) lines.Add("headers: " + string.Join(" | ", headers.Select(Cell)));
        var n = 0;
        foreach (var row in table["rows"]!.AsArray().OfType<JsonArray>()) lines.Add($"{++n}. " + string.Join(" | ", row.Select(Cell)));
        if (n == 0) lines.Add("No row.");
        return lines;
    }
    // Named containers holding a large part of the window: the places worth a look within=N.
    internal static List<string> Regions(JsonObject snapshot, Dictionary<int, int> descendants)
    {
        var all = Elements(snapshot).OfType<JsonObject>().ToList();
        var regions = all.Select((e, order) => (Element: e, Order: order, Count: descendants.GetValueOrDefault((int)Number(e, "index", -1))))
            .Where(r => r.Count >= 8 && r.Count < all.Count * 9 / 10 && (Str(r.Element, "name").Length > 0 || Str(r.Element, "automationId").Length > 0))
            .OrderByDescending(r => r.Count).Take(12).OrderBy(r => r.Order);
        return regions.Select(r => $"[{r.Element["index"]}] {r.Element["role"]} \"{Truncate(Str(r.Element, "name").Length > 0 ? Str(r.Element, "name") : Str(r.Element, "automationId"), 40)}\" ({r.Count})").ToList();
    }
    static string Truncate(string text, int length) => text.Length <= length ? text.ReplaceLineEndings(" ") : text[..length].ReplaceLineEndings(" ") + "…";
    // Listed elements without defaults (null, false, empty) nor internal identities: the full record stays in the
    // observation acts resolve against, and with detail="full" (31/10: ~400 characters per element, mostly empty fields).
    internal static JsonObject CompactElement(JsonObject element)
    {
        var compact = new JsonObject { ["index"] = element["index"]?.DeepClone(), ["role"] = element["role"]?.DeepClone() };
        foreach (var field in new[] { "name", "context", "automationId", "description", "accessKey" }) if (Str(element, field).Length > 0) compact[field] = Str(element, field);
        if (element["value"] != null && !Bool(element, "password")) compact["value"] = element["value"]!.DeepClone();
        foreach (var field in new[] { "checked", "selected", "expanded" }) if (element[field] is JsonValue state) compact[field] = state.DeepClone();
        foreach (var field in new[] { "disabled", "focused", "password", "valueTruncated", "isDefault", "invoke", "ocr" }) if (Bool(element, field)) compact[field] = true;
        foreach (var field in new[] { "actions", "flags" }) if (element[field] is JsonArray { Count: > 0 } list) compact[field] = list.DeepClone();
        if (element["bounds"] is JsonArray { Count: 4 } bounds) compact["bounds"] = bounds.DeepClone();
        if (element["ancestors"] is JsonArray { Count: > 0 } ancestors) compact["parent"] = ancestors[^1]!.DeepClone();
        return compact;
    }
    static JsonObject ObserveBoundNative(SessionState state, JsonObject args, bool modern, (long Id, string App, string Title, long Pid) expected, string birth)
    {
        var previous = BoundObservationIdentity;
        try
        {
            if (birth.Length == 0) throw new ActionRefusedException("Observed launch process has no birth identity; no observation returned");
            BoundObservationIdentity = (expected.Id, birth);
            return ObserveCompatibleNative(state, args, modern, expected, birth);
        }
        finally { BoundObservationIdentity = previous; }
    }
    // `fresh`: the window just read by the act's settle, shown as it is instead of reading it once more.
    internal static JsonObject ObserveCompatibleNative(SessionState state, JsonObject args, bool modern, (long Id, string App, string Title, long Pid)? expected = null, string? expectedBirth = null, JsonObject? fresh = null)
    {
        args = args.DeepClone().AsObject();
        var screen = Str(args, "window").Trim().ToLowerInvariant();
        if (screen is "screen" or "écran" or "ecran") return FullScreenNative(state, args);
        // mode="text" is the tree (the published schema of the three profiles); show="text" is the document text.
        var nativeText = args["show"] == null && Str(args, "mode") == "text";
        var show = nativeText ? "elements" : Str(args, "show", Str(args, "mode", "auto"));
        if (show is not ("auto" or "both" or "image" or "elements" or "text" or "changes" or "none" or "table")) throw new InvalidOperationException("Unknown look presentation");
        var prior = state.BoundWindow; var target = ResolveWindow(state, args, modern);
        if (expected is { } known && (target.Id != known.Id || target.Pid != known.Pid || !target.App.Equals(known.App, StringComparison.OrdinalIgnoreCase) || Program.ProcessStartedUtc((uint)target.Pid) != expectedBirth))
            throw new ActionRefusedException("The launched window/process was replaced before observation; no screen returned");
        if (prior?.Id != target.Id) { state.RetainedFocus = null; state.Image = null; state.RegionImage = null; state.Pending = null; state.CurrentObservation = null; state.CurrentObservationId = null; }
        if (show == "none" && args["routine_info"] == null) return new JsonObject { ["content"] = new JsonArray(TextBlock("No observation requested; previous displayed indices retained.")) };
        state.CurrentObservation = null; state.CurrentObservationId = null;
        JsonObject snapshot;
        // foreground:true: the read in front the user agreed to, for a browser page unreadable in the background.
        // Only a look asks for it: an act's foreground:true (its steps) observes the window as usual first.
        using (Bool(args, "foreground") && args["steps"] == null && args["routine"] == null ? ChromiumReveal.AllowFrontRead() : null) snapshot = fresh != null && prior?.Id == target.Id ? fresh : InspectNative(state);
        var memory = LookMemory(state, target.Id, snapshot);
        PublishNativeIndices(state, snapshot, memory);
        var nativeCount = Elements(snapshot).Count;
        var minimized = Win32.IsIconic((nint)target.Id);
        var wantsImage = !minimized && (show is "both" or "image" || args["region"] != null || args["zoom"] != null || Bool(args, "capture_screenshot") || Bool(args, "annotate") || args["output_path"] != null || (show == "auto" || nativeText) && nativeCount < 6 && !(args.ContainsKey("capture_screenshot") && !Bool(args, "capture_screenshot")));
        var needsOcr = !minimized && nativeCount < 6 && show is not ("text" or "none" or "table");
        JsonObject? full = null, shot = null;
        if (wantsImage || needsOcr)
        {
            var marks = Bool(args, "annotate") ? "all" : Str(args, "marks", "auto");
            full = ReadNativeCapture(state, snapshot, marks: needsOcr ? "none" : marks);
            if (needsOcr) AppendNativeOcr(state, snapshot, full, memory);
            if (needsOcr && wantsImage && marks != "none") full = ReadNativeCapture(state, snapshot, marks: marks);
            if (args["region"] is JsonArray region)
            {
                var basis = memory.Image ?? full;
                if (args["image"] != null && Str(args, "image") != state.Image?.Id) throw new ActionRefusedException("Image id does not match the current image");
                if (basis["windowFrame"] is not JsonObject old || !SameFrameSize(old, snapshot["frame"]!.AsObject())) { args.Remove("region"); shot = full; }
                else { var movedBasis = basis.DeepClone().AsObject(); movedBasis["frame"] = TranslateFrame(basis["frame"]!.AsObject(), old, snapshot["frame"]!.AsObject()); shot = ReadNativeCapture(state, snapshot, ImageRegion(movedBasis, region, false)); }
            }
            else if (args["zoom"] is JsonArray zoom) shot = ReadNativeCapture(state, snapshot, ImageRegion(snapshot, zoom, true));
            else shot = full;
        }
        var id = state.NextObservationId(); var shotId = "img-" + id;
        var reference = shot != null && wantsImage && args["region"] == null ? shot : memory.Image;
        if (reference == null && full != null) reference = full;
        if (reference?["windowFrame"] is JsonObject referenceFrame)
        {
            if (snapshot["frame"] is not JsonObject currentFrame || !SameFrameSize(referenceFrame, currentFrame)) reference = null;
            else { reference = reference.DeepClone().AsObject(); reference["frame"] = TranslateFrame(reference["frame"]!.AsObject(), referenceFrame, snapshot["frame"]!.AsObject()); }
        }
        var query = Str(args, "query");
        // 150 lines by default for the three profiles (the rest is summarized with its regions), up to 2000 on request.
        var maximum = (int)Math.Clamp(Number(args, "max_elements", 150), 10, 2000);
        // query "A|B" lists the elements that carry A or B (05/11: three looks for three names).
        var alternatives = query.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        bool Wanted(JsonObject e) => query.Length == 0 || alternatives.Any(a => TargetName.Contains(Str(e, "name"), a) || TargetName.Contains(Str(e, "value"), a));
        // Dense windows (Claude, Slack, Teams: hundreds of nested unnamed panes): every profile reads a skeleton first, then one
        // region with within=N, like agent-desktop's --skeleton/--root (31/10). Unnamed containers stay targetable by name
        // of their children and come back with detail="full".
        var within = args["within"] != null ? (int)Number(args, "within") : -1;
        if (within >= 0 && !Elements(snapshot).OfType<JsonObject>().Any(e => Number(e, "index", -1) == within)) throw new ActionRefusedException("within: element absent from current observation; look again");
        var parents = ParentCounts(snapshot);
        var skeleton = Str(args, "detail") != "full";
        bool Inside(JsonObject e) => within < 0 || Number(e, "index", -1) == within || (e["ancestors"] as JsonArray)?.Any(i => i!.GetValue<int>() == within) == true;
        var byIndex = Elements(snapshot).OfType<JsonObject>().GroupBy(e => (int)Number(e, "index", -1)).ToDictionary(g => g.Key, g => g.First());
        bool Noise(JsonObject e) => skeleton && (EmptyContainer(e, parents) || EchoLabel(e, byIndex));
        var hidden = Elements(snapshot).OfType<JsonObject>().Count(e => Wanted(e) && Inside(e) && skeleton && EmptyContainer(e, parents));
        var echoes = Elements(snapshot).OfType<JsonObject>().Count(e => Wanted(e) && Inside(e) && skeleton && !EmptyContainer(e, parents) && EchoLabel(e, byIndex));
        // Every element's line is remembered, whatever this look lists: "changes" then compares the whole window state,
        // even after a narrow query (31/10: a filtered look followed by changes listed everything as new).
        var allLines = Elements(snapshot).OfType<JsonObject>().ToDictionary(e => (int)Number(e, "index"), e => NativeLine(e, reference));
        var previousLines = memory.Lines;
        var contents = Elements(snapshot).OfType<JsonObject>().ToDictionary(e => (int)Number(e, "index"), e => NativeLine(e, null));
        var places = Elements(snapshot).OfType<JsonObject>().ToDictionary(e => (int)Number(e, "index"), e => PlaceInWindow(e, snapshot["frame"] as JsonObject));
        var previousContents = memory.Contents; var previousPlaces = memory.Places; var previousFacts = memory.Facts;
        var facts = Elements(snapshot).OfType<JsonObject>().ToDictionary(e => (int)Number(e, "index"), e => FactOf(e, snapshot["frame"] as JsonObject));
        var changed = show == "changes" && previousLines.Count > 0;
        bool Moved(int i) => previousPlaces.TryGetValue(i, out var was) && was.Length > 0 && places[i].Length > 0 && was != places[i];
        bool Differs(int i) => !previousContents.TryGetValue(i, out var old) || old != contents[i] || Moved(i);
        var visible = Elements(snapshot).OfType<JsonObject>().Where(e => Wanted(e) && Inside(e) && !Noise(e)).ToList();
        var candidates = visible.Where(e => !changed || Differs((int)Number(e, "index"))).ToList();
        // When almost everything changed (60 %), the full list says more than a list of changes (README).
        // What went away counts too, of what the AI was told only (a long page left for a short view, 21/12/2026).
        var renamed = changed ? Renamed(previousFacts, facts) : [];
        var gone = changed ? previousLines.Keys.Where(i => !allLines.ContainsKey(i) && memory.Shown.Contains(i) && !renamed.ContainsValue(i)).ToHashSet() : [];
        var mostChanged = changed && visible.Count > 0 && candidates.Count + gone.Count >= 0.6 * (visible.Count + gone.Count);
        if (mostChanged) { changed = false; candidates = visible; }
        // A common scroll: elements whose only change is their place become one line of index ranges.
        var movedOnly = changed ? candidates.Select(e => (int)Number(e, "index")).Where(i => previousContents.TryGetValue(i, out var old) && old == contents[i] && Moved(i)).ToHashSet() : [];
        if (movedOnly.Count < 2) movedOnly.Clear();
        var listed = candidates.Where(e => !movedOnly.Contains((int)Number(e, "index"))).Take(maximum).ToList();
        var lines = listed.ToDictionary(e => (int)Number(e, "index"), e => allLines[(int)Number(e, "index")]);
        var removed = changed ? previousLines.Where(p => gone.Contains(p.Key) && (query.Length == 0 || alternatives.Any(a => p.Value.Contains(a, StringComparison.OrdinalIgnoreCase)))).Select(p => "- " + p.Value).ToList() : [];
        string ChangeLine(int index, string line) =>
            renamed.TryGetValue(index, out var old) ? "~ " + line + (Was(previousFacts[old], facts[index]) is { Length: > 0 } was ? was.Replace(" (was", $" (was [{old}]", StringComparison.Ordinal) : $" (was [{old}])")
            : previousLines.ContainsKey(index) ? "~ " + line + (previousFacts.TryGetValue(index, out var fact) ? Was(fact, facts[index]) : "") : "+ " + line;
        var rendered = changed ? lines.Select(p => ChangeLine(p.Key, p.Value)).Concat(removed).ToList() : lines.Values.ToList();
        if (movedOnly.Count > 0) rendered.Insert(0, $"~ {IndexRanges(movedOnly)} moved");
        if (mostChanged) rendered.Insert(0, "Most of the window changed: full list.");
        var nothingListed = changed && rendered.Count == 0;
        if (nothingListed) rendered = ["No visible element change since the previous look."];
        if (show == "text") rendered = [Str(snapshot["accessibility"], "document_text")];
        if (show is "none" or "image") rendered.Clear();
        JsonObject? table = null;
        if (show == "table")
        {
            if (within < 0) throw new ActionRefusedException("show=\"table\" needs within=N: the list, grid or table to read");
            table = NativeTable(state, snapshot, within, maximum);
            rendered = TableLines(table);
            listed.Clear();
        }
        // What can still fail comes before the look is remembered as told: after an error the AI saw nothing of it.
        var routines = new NativeRoutineMemory(state.Agent, target.App); routines.Sync(); var saved = routines.List();
        var routineInfo = Str(args, "routine_info");
        var routineEntry = routineInfo.Length > 0 ? routines.Read(routineInfo) ?? throw new InvalidOperationException("Routine not found") : null;
        var bytes = shot != null && wantsImage ? File.ReadAllBytes(Str(shot, "path")) : null;
        string? output = null;
        if (bytes != null && args["output_path"] != null) { output = ExportPath(Str(args, "output_path"), Str(shot, "path")); Directory.CreateDirectory(Path.GetDirectoryName(output)!); File.Copy(Str(shot, "path"), output, true); }
        if (shot != null && wantsImage)
        {
            // A full image takes points without an id; a region takes the points that carry its own screenshotId.
            if (args["region"] == null) { state.Image = new NativeImage(shotId, target.Id, shot); memory.Image = shot.DeepClone().AsObject(); state.RegionImage = null; }
            else state.RegionImage = new NativeImage(shotId, target.Id, shot);
        }
        // Indices displayed by an earlier look stay usable after a "changes" look that lists only what moved.
        // A narrowed look (query, within) adds what it lists to what the previous looks showed, instead of hiding it (05/11:
        // "This index was not displayed" for a button listed by the full look just before). Each #N still carries its
        // identity, checked again before any input.
        // The reference of the next "changes" is what was told: an element this look did not list (a query, a region, an
        // image, a list cut short) keeps the state it was last told in, so that its change is still said later.
        // One that appeared since the window was listed stays to be told as well.
        var narrowed = query.Length > 0 || within >= 0 || show is "none" or "image" or "text" or "table";
        var told = show is "none" or "image" or "text" or "table" ? [] : lines.Keys.Concat(movedOnly).ToHashSet();
        Dictionary<int, T> Told<T>(Dictionary<int, T> before, Dictionary<int, T> now)
        {
            var kept = narrowed ? new Dictionary<int, T>(before) : before.Where(p => now.ContainsKey(p.Key)).ToDictionary(p => p.Key, p => p.Value);
            foreach (var (index, value) in now) if (told.Contains(index) || !memory.Listed && !kept.ContainsKey(index)) kept[index] = value;
            return kept;
        }
        memory.Lines = Told(previousLines, allLines); memory.Contents = Told(previousContents, contents); memory.Places = Told(previousPlaces, places); memory.Facts = Told(previousFacts, facts);
        if (!narrowed && !changed) memory.Listed = true;
        memory.Shown = changed || narrowed ? memory.Shown.Where(allLines.ContainsKey).Concat(table != null ? [within] : show is "none" or "image" or "text" ? [] : lines.Keys).ToHashSet() : listed.Select(e => (int)Number(e, "index")).ToHashSet();
        if (shot?["marks"]?["drawn"] is JsonArray drawn && wantsImage) foreach (var shown in drawn) memory.Shown.Add(shown!.GetValue<int>());
        var data = snapshot.DeepClone().AsObject(); data["observation"] = id; data["window"] = target.Id; data["hwnd"] = target.Id; data["title"] = target.Title; data["routines"] = saved;
        // The data of the look, sent whole with format="json" only (McpServer.ForWire): the full tree and document text
        // (~25,000 tokens on a long web page, Chrome Web Store dashboard, 31/10) only with detail="full" or show="text"; an
        // image or a filtered look carries only the elements it lists and a short summary.
        if (nothingListed) data["nothingListed"] = true;
        data["elements"] = new JsonArray((show is "none" or "image" ? [] : listed).Select(e => Str(args, "detail") != "full" ? CompactElement(e) : e.DeepClone()).ToArray());
        if (Str(args, "detail") != "full" && show != "text" && data["accessibility"] is JsonObject accessibility)
        {
            accessibility.Remove("tree"); accessibility.Remove("document_text"); accessibility.Remove("document_truncated");
        }
        var total = Elements(snapshot).Count;
        if (table != null) data["table"] = table;
        data["summary"] = table != null ? $"table [{within}]: {table["rows"]!.AsArray().Count} of {table["rowCount"]} row(s), {table["columnCount"]} column(s), read by {table["source"]}" +
            (Number(table, "rowCount") > table["rows"]!.AsArray().Count ? "; more rows with max_elements" : "") + "." : (show is "none" or "image" ? $"{total} elements in the window, none listed with show=\"{show}\""
            : changed ? $"{listed.Count} added or changed element(s), {removed.Count} removed" : $"{listed.Count} of {total} element(s) listed")
            + (query.Length > 0 ? $" for query \"{query}\"" : "") + (within >= 0 ? $" within [{within}]" : "")
            + (hidden > 0 ? $"; {hidden} empty container(s) hidden" : "")
            + (echoes > 0 ? $"; {echoes} label(s) repeating their parent hidden" : "")
            + (Elements(snapshot).OfType<JsonObject>().Count(e => (e["flags"] as JsonArray)?.Any(f => f?.ToString() == "unreadable") == true) is var unreadable and > 0
                ? $"; content of {unreadable} element(s) unreadable by UI Automation (flag unreadable): use the image and image points there" : "")
            + (candidates.Count - movedOnly.Count > listed.Count ? $"; {candidates.Count - movedOnly.Count - listed.Count} more: narrow with query, within or max_elements" : "")
            + (skeleton && within < 0 && query.Length == 0 && candidates.Count - movedOnly.Count > listed.Count && Regions(snapshot, parents) is { Count: > 0 } regions ? "; regions (look within=N): " + string.Join(", ", regions) : "")
            + (show == "text" || Str(args, "detail") == "full" ? "" : "; full tree and document text with detail=\"full\"") + ".";
        if (routineEntry != null) data["routineDefinition"] = routineEntry.DeepClone();
        var text = $"window {target.Id} \"{target.Title}\" · observation {id}\n" + string.Join('\n', rendered);
        if (show is not ("none" or "image" or "text")) text += "\n" + Str(data, "summary");
        // What only the JSON answer said (format="json" still gives it whole).
        if (Str(args, "detail") == "full" && show is not ("none" or "image" or "text") && snapshot["accessibility"] is JsonObject whole)
        {
            if (Str(whole, "tree").Length > 0) text += "\nfull tree:\n" + Str(whole, "tree").TrimEnd();
            if (Str(whole, "document_text").Length > 0) text += "\ndocument text:\n" + Str(whole, "document_text") + (Bool(whole, "document_truncated") ? "\n(document text truncated)" : "");
        }
        if (show == "text" && snapshot["accessibility"] is JsonObject read)
            text += (Bool(read, "document_truncated") ? "\n(document text truncated: scroll the document to read further)" : "")
                + "\n" + (Str(read, "focused_element") is { Length: > 0 } source ? "text of the focused element: " + source : "no focused element: focus the document to read its text") + ".";
        if (snapshot["storeContentReady"] is JsonValue ready && ready.TryGetValue<bool>(out var loaded) && !loaded) text += "\nThis Store app was suspended and is still loading: its content may be incomplete, look again.";
        if (saved.Count > 0) text += "\nroutines: " + saved.ToJsonString(JsonOut);
        if (data["routineDefinition"] is JsonObject definition) text += "\nroutine " + routineInfo + ": " + definition.ToJsonString(JsonOut);
        if (minimized) text += "\nWindow minimized: list only; restore explicitly before requesting an image.";
        if (Str(snapshot, "publication") == "background-unreadable")
        {
            // Chrome with NexusBrowser installed: the page is read there, in the background. Otherwise the hand-off.
            var chrome = Program.ProcessName((uint)target.Pid).Equals("chrome", StringComparison.OrdinalIgnoreCase);
            if (chrome && ChromiumReveal.NexusBrowserInstalled())
            {
                data["pageReadBy"] = "NexusBrowser";
                text += "\nThis page is not readable in the background (Chrome publishes it only to a reader in front). NexusBrowser is installed: read and drive this page with its browser_* tools.";
            }
            else
            {
                data["handOff"] = HandOff.BrowserNode(offerNexusBrowser: chrome);
                text += "\nThis page is not readable in the background (" + (chrome ? "Chrome" : "the browser") + " publishes it only to a reader in front)" + (Bool(args, "foreground") ? "; the read in front did not show it either" : "")
                    + ". Ask the user, word for word: «" + HandOff.Browser(chrome) + "» " + HandOff.BrowserThen;
            }
        }
        else if (Str(snapshot, "publication") == "read-in-front") text += "\nRead in front with the user's agreement (foreground:true): the browser was in front for one read and the user's window was given back; the page stays readable in the background.";
        var note = state.Accords.Read($"window {target.Id} \"{target.Title}\"", text); if (note.Length > 0) text += "\n" + note;
        var content = new JsonArray(TextBlock(text));
        if (bytes != null)
        {
            if (output != null) { data["output_path"] = output; content.Add(EngineJson.Node(TextBlock("image saved to " + output))); }
            var areaKey = (args["region"] ?? args["zoom"])?.ToJsonString() ?? "full";
            var print = Routines.Digest(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) + shot!["frame"]!.ToJsonString());
            data["image"] = shotId; data["capture"] = shot.DeepClone();
            if (!modern && show != "image" && memory.Sent.TryGetValue(areaKey, out var oldPrint) && oldPrint == print) content.Add(EngineJson.Node(TextBlock($"Image unchanged: same pixels and frame, now {shotId} (its screenshotId for points); show=image resends it.")));
            else { content.Add(EngineJson.Node(TextBlock($"image {shotId}; {shot.ToJsonString(JsonOut)}"))); content.Add(EngineJson.Node(new JsonObject { ["type"] = "image", ["data"] = Convert.ToBase64String(bytes), ["mimeType"] = Str(shot, "mimeType") })); memory.Sent[areaKey] = print; }
        }
        if (Str(args, "format") == "json") content[0] = TextBlock(data); // last: with the image and its saved path
        if (routineEntry != null) state.ReviewedRoutines[ReviewKey(target.App, routineInfo)] = RoutineStamp(routineEntry);
        state.CurrentObservation = EngineJson.SerializeToElement(snapshot); state.CurrentObservationId = id; state.ObservedAt = DateTimeOffset.UtcNow;
        return new JsonObject { ["content"] = content, ["structuredContent"] = data };
    }
    static bool SameFrameSize(JsonObject a, JsonObject b) => Number(a, "width") == Number(b, "width") && Number(a, "height") == Number(b, "height");
    internal static string NormalizeLegacyText(string? text) => Regex.Replace(text ?? "", @"\s+", " ").Trim();
    // The older check form's state of an element (a field's value or a part of it), never its mere presence or absence.
    internal static bool LegacyStateCheck(JsonObject expect) => expect["all"] is JsonArray all ? all.OfType<JsonObject>().All(LegacyStateCheck) : expect["selector"] != null && Bool(expect, "exists") && expect["field"] != null && (expect["equals"] != null || expect["includes"] != null);
    internal static void CheckShownExpectationIndices(SessionState state, JsonObject expectation)
    {
        if (expectation["all"] is JsonArray all) foreach (var part in all.OfType<JsonObject>()) CheckShownExpectationIndices(state, part);
        if (IsLegacyIndex(expectation["element"]) && int.TryParse(expectation["element"]!.ToString().Trim().Trim('#', '[', ']'), out var index)
            && !LookMemory(state, state.BoundWindow!.Value.Id).Shown.Contains(index)) throw new ActionRefusedException("Postcondition index was not displayed in the previous look; use an exact visible name");
    }
    static void ValidateCurrentOcr(SessionState state, JsonObject snapshot, JsonObject observed)
    {
        var prior = observed["ocrFrame"]?.AsObject() ?? throw new ActionRefusedException("OCR target has no observed frame");
        var frame = snapshot["frame"]!.AsObject();
        if (!SameFrameSize(prior, frame)) throw new ActionRefusedException("Window resized since OCR; look again before input");
        var capture = ReadNativeCapture(state, snapshot); var request = NativeRequest(state, "ocr"); request["path"] = Str(capture, "path");
        var current = ObjectOf(ExecuteInternal(request)); var bounds = observed["bounds"]!.AsArray();
        var left = bounds[0]!.GetValue<double>() + Number(frame, "left") - Number(prior, "left");
        var top = bounds[1]!.GetValue<double>() + Number(frame, "top") - Number(prior, "top");
        var found = (current["lines"] as JsonArray ?? new()).OfType<JsonObject>().Where(line => Str(line, "text") == Str(observed, "name") && Number(line, "left") == left && Number(line, "top") == top && Number(line, "width") == bounds[2]!.GetValue<double>() && Number(line, "height") == bounds[3]!.GetValue<double>()).ToList();
        if (found.Count != 1) throw new ActionRefusedException("The observed OCR text moved, changed or became ambiguous; no input sent");
    }
    // Any item of a Win32 tree view (SysTreeView32) in a dialog box, out of view: its UI Automation proxy brings it into
    // view by taking the focus, and Windows then put the dialog in front and left it there, after an injected key (VK 0xB9)
    // NexusWindows did not send (Folder Options' « Afficher les fichiers, dossiers et lecteurs cachés », WindowsAgentArena,
    // 15/12/2026, 5 trials of 5 in both start modes). Nothing is scrolled: the hand-off, before any input. Decided by the
    // control's class, never by its label. Since 3.20.8 a click goes through the tree view's own messages instead
    // (TreeOption.cs); the hand-off stays for any other gesture on such an item.
    // The tree view is the element's own window, the window its MSAA runtime id names (UI Automation's proxy ids are
    // [.., 42, hwnd, ..]), or that of one of its ancestors ("ancestors": indices in the same observation).
    internal static nint TreeViewOf(JsonObject element, JsonObject? observation = null)
    {
        static bool IsTree(long hwnd) => hwnd != 0 && Win32.ClassName((nint)hwnd).Equals("SysTreeView32", StringComparison.OrdinalIgnoreCase);
        static long Long(JsonNode? node) => node is JsonValue v ? v.TryGetValue<long>(out var l) ? l : v.TryGetValue<int>(out var i) ? i : v.TryGetValue<double>(out var d) ? (long)d : 0 : 0;
        if (Long(element["nativeWindow"]) is var native && IsTree(native)) return (nint)native;
        if (element["runtimeId"] is JsonArray id)
        {
            var parts = id.Select(Long).ToArray();
            for (var k = 0; k + 1 < parts.Length; k++) if (parts[k] == 42 && IsTree(parts[k + 1])) return (nint)parts[k + 1];
        }
        if (element["ancestors"] is JsonArray ancestors && observation?["elements"] is JsonArray all)
        {
            var byIndex = all.OfType<JsonObject>().Where(e => e["index"] != null).GroupBy(e => (long)Number(e, "index")).ToDictionary(g => g.Key, g => g.First());
            foreach (var a in ancestors.Reverse())
                if (byIndex.TryGetValue(Long(a), out var node) && Long(node["nativeWindow"]) is var hwnd && IsTree(hwnd)) return (nint)hwnd;
        }
        return 0;
    }
    internal static int[] RuntimeIdInts(JsonArray id) => [.. id.Select(n => n is JsonValue v && v.TryGetValue<long>(out var l) ? (int)l : n is JsonValue d && d.TryGetValue<double>(out var x) ? (int)x : 0)];
    internal static bool ScrollTakesForeground(JsonObject element, JsonObject? observation = null) =>
        TreeViewOf(element, observation) is var tree and not 0 && Win32.ClassName(Win32.GetAncestor(tree, Win32.GA_ROOT)) == "#32770";
    internal static bool FocusedInputSink(JsonObject step, JsonObject target) =>
        Str(step, "kind") is "typeText" or "key" && Str(target, "role") is "edit" or "document" && Bool(target, "focused");
    internal static JsonObject PrepareNativeTarget(SessionState state, JsonObject step, JsonObject before, Action beforeInput)
    {
        if (step["ocrTarget"] != null || Str(step, "kind") == "wait") return before; // a wait sends nothing, not even a scroll
        var selector = step["selector"] as JsonObject ?? step["focus"] as JsonObject;
        if (selector == null) return before;
        // A shown index keeps its observed identity: an off-screen one (long web page) is scrolled into view like a named target.
        var already = step["observedIdentity"] != null ? [StepTarget(before, step, selector)] : FindNative(before, selector);
        // A covered Chromium page does not lay out what an earlier step brought (Chrome's occlusion: Edge's « Polices »
        // settings page published an empty group, WindowsAgentArena suite of 14/12/2026): shown once without activation
        // (ChromiumReveal), then read again before the target is called absent.
        if (already.Count == 0 && state.BoundWindow is { } bound && ChromiumInput.IsChromium((nint)bound.Id) && ChromiumReveal.TryReveal((nint)bound.Id))
        {
            for (var wait = Stopwatch.StartNew(); already.Count == 0 && wait.ElapsedMilliseconds < 1500; Thread.Sleep(150))
            {
                before = InspectNative(state); already = FindNative(before, selector);
            }
        }
        if (already.Count > 1 && ByIntent(already, Str(step, "futureIntent")) is { } meant)
        {
            // The step names it by its exact selector from now on, so the gesture and its proof aim at that one.
            var named = selector; selector = SelectorOf(meant); step[step["selector"] != null ? "selector" : "focus"] = selector.DeepClone(); already = [meant];
            // Its own postcondition (checked, value) named the element the same way: it reads that one too.
            if (step["expect"] is JsonObject proof && JsonNode.DeepEquals(proof["selector"], named)) proof["selector"] = selector.DeepClone();
        }
        if (already.Count > 1) throw new ActionRefusedException("Ambiguous target cannot be materialized");
        if (already.Count == 1 && Str(step, "futureIntent") == "toggle" && already[0]["checked"] == null && Str(already[0], "role") != "radio")
            throw new ActionRefusedException("Target exposes no checked state; nothing was sent");
        if (already.Count == 1 && Bool(already[0], "visible")) return before;
        // An option of a combo box, or a line of a list, read by messages: it is chosen at its rank wherever it is laid out, and
        // has no place on screen to be scrolled to (« choose an option », answered to a click on that very option).
        if (already.Count == 1 && Str(step, "kind") == "click" && PlainClick(step) && already[0]["runtimeId"] is JsonArray read && RuntimeIdInts(read) is [ComUia.Synthetic, _, ComUia.SyntheticItem, _]) return before;
        // Text and keys for an edit field that already has the keyboard focus go to that focus, wherever the field is laid
        // out: an editor's input sink is kept out of view on purpose (VS Code's Monaco textarea, Chromium: « Target still
        // out of view after scrolling » in 11 VS Code runs of the full runs of 16-17/12/2026, though the focus was there).
        if (already.Count == 1 && FocusedInputSink(step, already[0])) return before;
        if (already.Count == 1)
        {
            if (state.Interaction == null && ScrollTakesForeground(already[0], before))
            {
                // A click: the tree view's own messages select the item, which brings it into view without the focus
                // (TreeOption.cs); nothing is scrolled here.
                if (Str(step, "kind") == "click" && step["count"] == null && already[0]["runtimeId"] is JsonArray id && TreeOption.Applies(RuntimeIdInts(id))) return before;
                throw new ForegroundNeededException("this item of a Win32 tree in a dialog box is out of view, and bringing it into view would take the foreground", briefLease: false);
            }
            var scroll = NativeRequest(state, "secondary"); scroll["selector"] = SelectorOf(already[0]); scroll["action"] = "ScrollIntoView"; AddIdentity(scroll, already[0], before);
            var entered = false;
            try
            {
                ExecuteInternal(scroll); entered = Program.InputStarted; if (entered) beforeInput();
                // Chromium publishes the new geometry asynchronously: read back until the same target is visible (1.618 s at most).
                var timer = Stopwatch.StartNew();
                while (true)
                {
                    var fresh = InspectNative(state);
                    var moved = step["observedIdentity"] != null ? StepTarget(fresh, step, selector) : UniqueNative(fresh, selector);
                    if (Bool(moved, "visible")) return fresh;
                    if (timer.ElapsedMilliseconds >= 1618) throw new ActionRefusedException("Target still out of view after scrolling; inspect again");
                    EmergencyStop.ThrowIfStopped(); Thread.Sleep(80);
                }
            }
            catch { if (entered || Program.InputStarted) { beforeInput(); Program.InputStarted = true; } throw; }
        }
        if (Str(selector, "name").Length == 0) throw new ActionRefusedException("Target absent from the current window; nothing was sent for this step. Aim at an element the window shows now, or give its exact name if it is in a list that is not scrolled to it");
        var request = NativeRequest(state, "realizeNamed"); request["selector"] = selector.DeepClone();
        if (Str(selector, "role").StartsWith("legacy/", StringComparison.Ordinal)) request["selector"]!.AsObject().Remove("role");
        JsonObject result;
        try { result = ObjectOf(ExecuteInternal(request)); }
        catch { if (Program.InputStarted) beforeInput(); throw; }
        var sent = Bool(result, "inputSent"); if (sent) beforeInput();
        if (!Bool(result, "found")) return before;
        try
        {
            var fresh = InspectNative(state); var target = UniqueNative(fresh, selector);
            if (!Bool(target, "visible")) throw new ActionRefusedException("Materialized target is still not visible; observe again");
            return fresh;
        }
        catch { if (sent) Program.InputStarted = true; throw; }
    }
    static JsonObject TranslateFrame(JsonObject frame, JsonObject old, JsonObject current) => new() { ["left"] = Number(frame, "left") + Number(current, "left") - Number(old, "left"), ["top"] = Number(frame, "top") + Number(current, "top") - Number(old, "top"), ["width"] = Number(frame, "width"), ["height"] = Number(frame, "height") };
    internal const int SettleCapMs = 300;
    internal const int SettleGapMs = 50;
    // Reads until two readings 50 ms apart are equal, or the cap runs out; true when the window settled.
    internal static bool WaitWindowSettled(Func<string> read, int capMs) => WaitWindowSettled<string>(read, s => s, capMs, null, 0, out _);
    // The same, keeping the last reading (the window as it settled: the act's final observation shows it without reading
    // the window once more). `first`, read `firstTicks` (Stopwatch) after the last input, stands for the first reading:
    // the proof of the last step has just read the window, so the settle does not read it again before its 50 ms gap.
    // The gap and the cap run from that reading, and the window must still be read equal once more after it.
    internal static bool WaitWindowSettled<T>(Func<T> read, Func<T, string> key, int capMs, T? first, long firstTicks, out T last) where T : class
    {
        var reused = first is not null && firstTicks != 0 && Stopwatch.GetElapsedTime(firstTicks).TotalMilliseconds < capMs;
        var started = reused ? firstTicks : Stopwatch.GetTimestamp();
        last = reused ? first! : read();
        var readAt = reused ? firstTicks : Stopwatch.GetTimestamp(); // the gap runs from the end of a reading
        var previous = key(last);
        while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < capMs)
        {
            EmergencyStop.ThrowIfStopped();
            Win32.Wait(TimeSpan.FromMilliseconds(SettleGapMs) - Stopwatch.GetElapsedTime(readAt));
            last = read();
            readAt = Stopwatch.GetTimestamp();
            var current = key(last);
            if (current == previous) return true;
            previous = current;
        }
        return false;
    }
    // The windows that appeared or went away since the steps began (a dialog, a menu, a document's window), so that the next
    // call aims at them without listing every window first (full runs of 16-17/12/2026: 131 « windows » calls right after an
    // uncertain act, in each mode). Whose act opened them is not claimed: the user or another application may have.
    internal static void ReportWindows(JsonObject data, List<(long Id, string App, string Title, long Pid, long Owner, string OwnerTitle)>? before, List<(long Id, string App, string Title, long Pid, long Owner, string OwnerTitle)> now)
    {
        if (before == null) return;
        static JsonArray Rows(IEnumerable<(long Id, string App, string Title, long Pid, long Owner, string OwnerTitle)> windows) => new(windows.Take(5).Select(w =>
        {
            var row = new JsonObject { ["window"] = w.Id, ["title"] = Truncate(w.Title, 120), ["app"] = w.App };
            if (w.Owner != 0) row["dialogOf"] = w.Owner;
            return (JsonNode)row;
        }).ToArray());
        var known = before.Select(w => w.Id).ToHashSet(); var present = now.Select(w => w.Id).ToHashSet();
        if (Rows(now.Where(w => !known.Contains(w.Id))) is { Count: > 0 } opened) data["windowsOpened"] = opened;
        if (Rows(before.Where(w => !present.Contains(w.Id))) is { Count: > 0 } closed) data["windowsClosed"] = closed;
    }
    // The elements a window publishes besides its frame (itself, its title bar, its menu bars and what they hold) and that say
    // something: a nameless pane tells nothing. LibreOffice
    // publishes the frame alone, seven elements: what it draws is only in the image, which must come with the answer (replay
    // of 21/12/2026: its « Confirm File Format » box was told without it).
    internal static int ContentCount(JsonObject snapshot)
    {
        var all = Elements(snapshot).OfType<JsonObject>().ToList();
        var bars = all.Where(e => Str(e, "role") is "titlebar" or "menubar").Select(e => (int)Number(e, "index", -1)).ToHashSet();
        return all.Count(e => !Bool(e, "ocr") && Str(e, "name").Length + Str(e, "value").Length > 0 && Str(e, "role") is not ("window" or "titlebar" or "menubar") && (e["ancestors"] as JsonArray)?.Any(i => bars.Contains(i!.GetValue<int>())) != true);
    }
    internal const string NextOnImage = "The window's elements do not tell what these steps did: judge it on the image below. No step will be replayed automatically";
    // What an unproved batch says next, from the window as its steps found it and as they left it.
    internal static string NextAfter(bool changed, bool listed, bool image, bool focusOnly = false) => (changed
        ? "The window changed after these steps" + (listed ? " (below, with what each element was): read it to judge their effect" : "; read it to judge their effect")
        : focusOnly ? "Only the keyboard focus moved after these steps" + (listed ? " (below)" : "")
        : "Nothing changed in the window's elements after these steps: they may have had no effect there" + (listed ? "; any difference listed below is older" : "") + (image ? "; see the image" : ""))
        + ". No step will be replayed automatically";
    static JsonObject FinishLegacyAct(SessionState state, JsonObject args, JsonObject result)
    {
        var windowsBefore = state.WindowsBefore; state.WindowsBefore = null;
        GiveBackPastedLoan(state, result);
        var finished = FinishLegacyActWindow(state, args, result);
        if (finished["structuredContent"] is JsonObject data && data["operation"] == null && data["forgotten"] == null)
            try { ReportWindows(data, windowsBefore, windowsBefore == null ? [] : ListDesktopWindows()); }
            catch (Exception error) when (error is not EmergencyStopException) { /* the steps are done and reported: a list that cannot be read adds nothing */ }
        return finished;
    }
    static JsonObject FinishLegacyActWindow(SessionState state, JsonObject args, JsonObject result)
    {
        // The three profiles get the updated window in the same answer unless then="none" (one call instead of act + look).
        if (result["structuredContent"]?["forgotten"] != null || result["structuredContent"]?["operation"] != null || Str(args, "then", "auto") == "none" || state.BoundWindow is not { } target || !Win32.IsWindow((nint)target.Id)) return result;
        var status = Str(result["structuredContent"], "status");
        JsonObject settled;
        try
        {
            // An explicit settle_ms is waited in full. By default the window is read until two readings 50 ms apart are
            // identical (every element's name, value and state), 300 ms at most: the answer shows the settled window
            // without a fixed 300 ms wait on every act (bench of 13/12/2026: two thirds of a WPF check box's act).
            if (args["settle_ms"] != null)
            {
                var delay = (int)Math.Clamp(Number(args, "settle_ms", 300), 0, 5000);
                var timer = Stopwatch.StartNew(); while (timer.ElapsedMilliseconds < delay) { EmergencyStop.ThrowIfStopped(); Thread.Sleep((int)Math.Min(50, delay - timer.ElapsedMilliseconds)); }
                settled = InspectNative(state);
            }
            else
            {
                var proofRead = state.ReadAfterInput;
                WaitWindowSettled(() => InspectNative(state), s => Elements(s).ToJsonString(), SettleCapMs, proofRead?.Snapshot, proofRead?.Ticks ?? 0, out var lastRead);
                settled = lastRead;
            }
            // An uncertain or failed batch shows the window's image too, except when its only uncertainty is a click the
            // application acknowledged (its message says so; the elements read after it are the useful part).
            var acknowledgedOnly = status == "unverified" && result["structuredContent"]?["steps"] is JsonArray done && done.OfType<JsonObject>()
                .All(s => Str(s, "mark") != "~" || Str(s, "message") is InvokedProof or HandledProof);
            var presentation = Str(args, "then", "auto");
            // By default, a window already listed whole answers by what changed (the engine sees it: in the full runs of
            // 16-17/12/2026, 82 and 90 % of the uncertain acts had changed the window, and the whole list was 2.7 times
            // longer); its image comes with it only when an unproved batch changed nothing there. A window never listed,
            // or too poor to tell (canvas, self-drawn), is shown as before.
            // A browser page not published in the background says nothing through its toolbar: shown as before too.
            var telling = ContentCount(settled) >= 3 && Str(settled, "publication") != "background-unreadable";
            var unproved = status is "unverified" or "failed";
            if (presentation == "auto" && LookMemory(state, target.Id).Listed && telling) presentation = "changes";
            else if (unproved && presentation == "auto" && !acknowledgedOnly) presentation = "both";
            // Against the window as the steps found it, not against the last list, which may be older than them.
            var changedBySteps = state.BatchStart is not { } start || RepeatStateDigest(start) != RepeatStateDigest(settled);
            static string Focus(JsonObject snapshot) => string.Join("|", Elements(snapshot).OfType<JsonObject>().Where(e => Bool(e, "focused")).Select(e => e["runtimeId"]?.ToJsonString() + Str(e, "role") + Str(e, "name")));
            var focusOnly = !changedBySteps && Focus(state.BatchStart!) != Focus(settled);
            var look = new JsonObject { ["window"] = target.Id, ["show"] = presentation };
            if (presentation == "changes" && unproved && !changedBySteps) look["capture_screenshot"] = true;
            var observed = ObserveCompatibleNative(state, look, false, fresh: settled);
            if (status == "unverified" && !telling && result["structuredContent"]!["handOff"] == null && observed["structuredContent"]?["image"] != null)
                result["structuredContent"]!["next"] = NextOnImage;
            if (status == "unverified" && telling && result["structuredContent"]!["handOff"] == null)
                result["structuredContent"]!["next"] = NextAfter(changedBySteps, presentation == "changes" && !Bool(observed["structuredContent"], "nothingListed"), observed["structuredContent"]?["image"] != null, focusOnly);
            foreach (var block in observed["content"]!.AsArray()) result["content"]!.AsArray().Add(block!.DeepClone());
            result["structuredContent"]!["observation"] = observed["structuredContent"]?.DeepClone();
        }
        catch (Exception error)
        {
            // The window closed while it was read (a dialog's OK, 15/12/2026): nothing is left to observe, which is no error.
            if (!Win32.IsWindow((nint)target.Id)) { result["content"]!.AsArray().Add(EngineJson.Node(TextBlock(WindowClosedNote))); return result; }
            result["content"]!.AsArray().Add(EngineJson.Node(TextBlock("Actions were not replayed. Final observation unavailable: " + error.Message))); result["structuredContent"]!["observationError"] = error.Message;
        }
        return result;
    }
    internal const string WindowClosedNote = "The window closed after the actions (its handle was destroyed): nothing left to observe";
    static JsonObject RunClaudeCompatibleAct(SessionState state, JsonObject args, bool modern)
    {
        var controls = RoutineCompatibilityArgs(args);
        // For every act that may send something, panels and continuations included; never one left by a refused act.
        var asked = Str(controls, "operation", "run");
        state.WindowsBefore = asked == "continue" || asked == "run" && (args["steps"] is JsonArray { Count: > 0 } || controls["routine"] is JsonValue) ? ListDesktopWindows() : null;
        state.BatchStart = null;
        if (PlanShellAct(args) == null && Str(controls, "operation", "run") == "run")
        {
            var prior = state.BoundWindow;
            var named = ResolveWindow(state, args, modern);
            if (state.CurrentObservation == null || prior?.Id != named.Id || DateTimeOffset.UtcNow - state.ObservedAt > TimeSpan.FromSeconds(60))
            {
                // A first semantic act is historically supported. It does not publish an image or any index.
                var snapshot = InspectNative(state); var memory = LookMemory(state, named.Id, snapshot);
                // An image of this same window (look or act then="image") stays usable for points: NativePoint still refuses
                // it when the window moved or was resized, and the element under the point is read again before input.
                state.Pending = null; state.RetainedFocus = null;
                if (state.Image?.Window != named.Id) { memory.Image = null; state.Image = null; state.RegionImage = null; }
                PublishNativeIndices(state, snapshot, memory);
                // An index keeps naming the same element (same identity key) for the whole life of the window's process: the
                // indices shown by the previous look stay usable when they are still present (05/11: after an act with
                // then="none", the next act was refused, « This index was not displayed in the previous look »).
                memory.Shown.IntersectWith(Elements(snapshot).OfType<JsonObject>().Select(e => (int)Number(e, "index")));
                state.CurrentObservation = EngineJson.SerializeToElement(snapshot); state.CurrentObservationId = state.NextObservationId(); state.ObservedAt = DateTimeOffset.UtcNow;
            }
            // A run of steps or of a routine: the same batch resent blind is refused (McpRepeatGuard.cs).
            if (args["steps"] is JsonArray { Count: > 0 } || controls["routine"] is JsonValue)
                return GuardedAct(state, args, named.Id, () => RunShellAct(state, args, modern));
        }
        return RunShellAct(state, args, modern);
    }
}
