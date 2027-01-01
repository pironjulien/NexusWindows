using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// The MCP adapter owns observation lifetime, action translation, proof and continuation.
// Program.Execute is the existing low-level desktop provider; a transmitted gesture is never retried.
static partial class McpServer
{
    public sealed record NativeImage(string Id, long Window, JsonObject Capture);
    public sealed record PendingNativeBatch(string Token, DateTimeOffset Created, long Window, long Pid,
        string Started, string Revision, string Boundary, JsonArray Steps, int Next, JsonArray Results,
        JsonArray? Definition, string? Remember, string? Routine, string? RoutineStamp, JsonArray Anchors, int Transitions);

    internal static string Str(JsonNode? o, string key, string fallback = "") => o?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : fallback;
    internal static bool Bool(JsonNode? o, string key, bool fallback = false) => o?[key] is JsonValue v && v.TryGetValue<bool>(out var b) ? b : fallback;
    internal static double Number(JsonNode? o, string key, double fallback = 0)
    {
        if (o?[key] is not JsonValue v) return fallback;
        if (v.TryGetValue<double>(out var n)) return double.IsFinite(n) ? n : fallback;
        if (v.TryGetValue<int>(out var i)) return i;
        if (v.TryGetValue<long>(out var l)) return l;
        return fallback;
    }
    internal static JsonObject ObjectOf(JsonElement e) => JsonNode.Parse(e.GetRawText())!.AsObject();
    static JsonObject NativeRequest(SessionState state, string operation)
    {
        state.Interaction?.Check();
        var w = state.BoundWindow ?? throw new InvalidOperationException("Look at a named window first");
        var request = new JsonObject { ["operation"] = operation, ["windowId"] = w.Id, ["app"] = w.App, ["expectedPid"] = w.Pid, ["quietMs"] = 1618 };
        if (BoundObservationIdentity is { } expected && expected.Window == w.Id) request["expectedProcessStartedUtc"] = expected.Birth;
        return request;
    }
    static JsonObject InspectNative(SessionState state)
    {
        GuardClaudeDevtools(state);
        var snapshot = ObjectOf(ExecuteInternal(NativeRequest(state, "inspect")));
        if (!Bool(snapshot, "ok")) throw new InvalidOperationException(Str(snapshot, "message", "Native inspection failed"));
        AnnotateRowContext(snapshot);
        return snapshot;
    }
    // Repeated controls of a flat list (chrome://extensions: every card's « Supprimer », « Détails » and switch are siblings
    // of one group, the cards themselves unpublished) carry the label of their row: the first named text of the run of
    // siblings that ends at them, one period long (the distance to the neighbouring control of the same role and name).
    // Shown in the look and part of the element's identity, so a card the page re-binds to another extension is never
    // acted on by its old index (05/11: an index meant for NexusBrowser's card reached the neighbouring extension).
    internal static void AnnotateRowContext(JsonObject snapshot)
    {
        if (snapshot["elements"] is not JsonArray elements) return;
        var all = elements.OfType<JsonObject>().Where(e => !Bool(e, "ocr")).ToList();
        foreach (var family in all.GroupBy(e => (e["ancestors"] as JsonArray) is { Count: > 0 } a ? a[^1]!.GetValue<int>() : -1))
        {
            var siblings = family.ToList();
            var repeated = siblings.Select((e, i) => (Element: e, Position: i))
                .Where(t => Str(t.Element, "name").Length > 0 && Str(t.Element, "role") is not ("text" or "heading" or "group" or "pane" or "image" or "document" or "window"))
                .GroupBy(t => Str(t.Element, "role") + "\n" + Str(t.Element, "name")).Where(g => g.Count() > 1);
            foreach (var group in repeated)
            {
                var positions = group.Select(t => t.Position).ToList();
                for (var k = 0; k < positions.Count; k++)
                {
                    var position = positions[k];
                    var period = k > 0 ? position - positions[k - 1] : positions[k + 1] - position;
                    for (var j = Math.Max(0, position - period + 1); j < position; j++)
                    {
                        var candidate = siblings[j];
                        if (Str(candidate, "role") is not ("text" or "heading") || Str(candidate, "name").Trim().Length == 0) continue;
                        siblings[position]["context"] = Str(candidate, "name").Trim();
                        break;
                    }
                }
            }
        }
    }
    internal static JsonArray Elements(JsonObject snapshot) => snapshot["elements"] as JsonArray ?? throw new InvalidOperationException("Incomplete native observation");
    static JsonObject TranslateNativeAlias(string name, JsonObject arguments)
    {
        var args = arguments.DeepClone().AsObject();
        if (name == "computer_open_path") args["app"] ??= args["path"]?.DeepClone();
        if (name == "computer_get_window_state") { args["format"] = "json"; args["annotate"] = Bool(args, "annotate_screenshot"); }
        if (name == "computer_take_screenshot")
        {
            args["mode"] = "image"; args["annotate"] = Bool(args, "annotate_screenshot");
        }
        if (name == "computer_close_window") args["action"] = "close";
        if (name == "computer_focus_window") { args["action"] = "front"; args["foreground"] = true; }
        var action = name switch { "computer_click" => "click", "computer_type_text" => Bool(args, "clear_first") ? "set" : "type", "computer_press_key" => "key",
            "computer_scroll" => "scroll", "computer_drag" => "drag", "computer_mouse_move" => "hover", _ => "" };
        if (action.Length == 0) return args;
        var step = new JsonObject { ["action"] = action };
        foreach (var field in new[] { "text", "x", "y", "from_x", "from_y", "to_x", "to_y", "box_2d", "button", "delta_x", "delta_y", "confirm", "accord", "expect" })
            if (args[field] != null) step[field] = args[field]!.DeepClone();
        if (args["element_index"] != null) step["target"] = "#" + args["element_index"];
        if (name == "computer_click") step["count"] = Number(args, "click_count", 1);
        if (name == "computer_press_key") step["key"] = Str(args, "keys", Str(args, "key"));
        if (Bool(args, "submit")) throw new ActionRefusedException("Use a separate observed Enter step so its exact submission can be guarded");
        args["steps"] = new JsonArray(step); return args;
    }
    internal static JsonObject SelectorOf(JsonObject element)
    {
        var selector = new JsonObject { ["role"] = Str(element, "role") };
        if (Str(element, "automationId").Length > 0) selector["automationId"] = Str(element, "automationId");
        if (Str(element, "name").Length > 0) selector["name"] = Str(element, "name");
        // An unnamed control (regedit's address bar, pages campaign of 13/12/2026) is still aimed at by its number: its
        // runtime id goes with the request and the engine finds it by that id, then checks its role and ancestry.
        if (selector.Count == 1 && !(element["runtimeId"] is JsonArray { Count: > 0 })) throw new InvalidOperationException("This element has no stable semantic selector: use its current image point");
        return selector;
    }
    // Where an element is, independent of its name and index: its role, automation id, the roles and names of its
    // ancestors, and the center of its bounds.
    internal static JsonObject? ElementPlace(JsonObject snapshot, JsonObject element)
    {
        if (element["bounds"] is not JsonArray { Count: 4 } b || Str(element, "role").Length == 0) return null;
        var byIndex = Elements(snapshot).OfType<JsonObject>().GroupBy(e => (int)Number(e, "index", -1)).ToDictionary(g => g.Key, g => g.First());
        var path = new JsonArray();
        foreach (var i in element["ancestors"] as JsonArray ?? [])
            if (byIndex.TryGetValue(i!.GetValue<int>(), out var a)) path.Add((JsonNode)JsonValue.Create(Str(a, "role") + ":" + Str(a, "name")));
        return new JsonObject
        {
            ["role"] = Str(element, "role"), ["automationId"] = Str(element, "automationId"), ["path"] = path,
            ["x"] = b[0]!.GetValue<double>() + b[2]!.GetValue<double>() / 2, ["y"] = b[1]!.GetValue<double>() + b[3]!.GetValue<double>() / 2,
            ["w"] = b[2]!.GetValue<double>(), ["h"] = b[3]!.GetValue<double>(),
        };
    }
    // The one element at that place after the gesture: same role, automation id and ancestor path, its center within half
    // of its size of the old one. None or two: nothing (the postcondition is then not observed, never guessed).
    internal static List<JsonObject> AtPlace(JsonObject snapshot, JsonObject place)
    {
        var found = Elements(snapshot).OfType<JsonObject>().Where(e =>
            ElementPlace(snapshot, e) is { } p && Str(p, "role") == Str(place, "role") && Str(p, "automationId") == Str(place, "automationId") &&
            JsonNode.DeepEquals(p["path"], place["path"]) &&
            Math.Abs(Number(p, "x") - Number(place, "x")) <= Math.Max(4, Number(place, "w") / 2) &&
            Math.Abs(Number(p, "y") - Number(place, "y")) <= Math.Max(4, Number(place, "h") / 2)).Take(2).ToList();
        return found.Count == 1 ? found : [];
    }
    static bool HasStableSelector(JsonObject element) => Str(element, "automationId").Length > 0 || Str(element, "name").Length > 0;
    // Center of the element's part inside the observed window frame, relative to that frame (pointer x/y of a step).
    internal static (int X, int Y)? VisibleCenterOf(JsonObject snapshot, JsonObject element)
    {
        if (snapshot["frame"] is not JsonObject frame || element["bounds"] is not JsonArray { Count: 4 } b) return null;
        var (fl, ft) = (Number(frame, "left"), Number(frame, "top"));
        var left = Math.Max(b[0]!.GetValue<double>(), fl); var top = Math.Max(b[1]!.GetValue<double>(), ft);
        var right = Math.Min(b[0]!.GetValue<double>() + b[2]!.GetValue<double>(), fl + Number(frame, "width"));
        var bottom = Math.Min(b[1]!.GetValue<double>() + b[3]!.GetValue<double>(), ft + Number(frame, "height"));
        if (right <= left || bottom <= top) return null;
        return ((int)((left + right) / 2 - fl), (int)((top + bottom) / 2 - ft));
    }
    static bool MatchesNative(JsonObject element, JsonObject selector, JsonArray elements)
    {
        foreach (var kv in selector)
        {
            if (kv.Key == "ancestor")
            {
                if (kv.Value is not JsonObject ancestor || element["ancestors"] is not JsonArray chain ||
                    !chain.Any(i => elements.OfType<JsonObject>().Any(e => Number(e, "index", -1) == i!.GetValue<int>() && MatchesNative(e, ancestor, elements)))) return false;
            }
            else if (kv.Key == "window") { if (Number(element, "nativeWindow") != kv.Value!.GetValue<long>()) return false; }
            else if (kv.Key == "role" && kv.Value?.GetValue<string>() is { } role && role.StartsWith("legacy/", StringComparison.Ordinal)) { if (!LegacyRoles(role[7..]).Contains(Str(element, "role"))) return false; }
            else if (kv.Key == "name") { if (!TargetName.Same(Str(element, "name"), kv.Value?.GetValue<string>())) return false; }
            // A split button is a button (05/11: the « Ouvrir » of the Open dialog Chrome shows is one; aimed as a button, it was
            // « Semantic target count is 0 »).
            else if (kv.Key == "role" && kv.Value?.GetValue<string>() == "button") { if (Str(element, "role") is not ("button" or "splitbutton")) return false; }
            else if (kv.Key is "role" or "automationId") { if (Str(element, kv.Key) != kv.Value?.GetValue<string>()) return false; }
            else throw new InvalidOperationException($"Unknown selector field {kv.Key}");
        }
        return selector.Count > 0;
    }
    static List<JsonObject> FindNative(JsonObject snapshot, JsonObject selector)
    {
        var elements = Elements(snapshot);
        var found = elements.OfType<JsonObject>().Where(e => MatchesNative(e, selector, elements)).ToList();
        if (found.Count > 1 && selector["role"] == null)
        {
            var controls = found.Where(e => Str(e, "role") != "text" && !Bool(e, "ocr")).ToList();
            if (controls.Count > 0) found = controls;
            if (found.Count > 1)
            {
                // A control and the parts inside it that repeat its name are one target, the control: a combo box and its
                // list, or a Settings list item and its group (WindowsAgentArena suite of 14/12/2026: « Notifications »,
                // « Date et heure » were refused as ambiguous while look showed one element, the echoes being hidden).
                var containers = found.Where(e => Str(e, "role") is not ("group" or "pane" or "custom") && found.All(other => ReferenceEquals(e, other) ||
                    (other["ancestors"] as JsonArray)?.Any(i => i!.GetValue<int>() == Number(e, "index", -1)) == true)).ToList();
                if (containers.Count == 1) found = containers;
                // A Settings card is a group named like the one control it holds or stands beside (« Fuseau horaire »,
                // « Personnaliser votre arrière-plan »): the control is meant, never the card.
                else if (found.Where(e => Str(e, "role") is not ("group" or "pane" or "custom")).ToList() is { Count: 1 } single) found = single;
            }
        }
        return found;
    }
    /// <summary>Of several elements a future target's name matches, the one its step means: the toggle for check and
    /// uncheck (a Settings toggle beside its page's breadcrumb button), the combo box or list for select.</summary>
    internal static JsonObject? ByIntent(List<JsonObject> found, string intent) => intent switch
    {
        "toggle" => found.Where(e => e["checked"] != null).ToList() is { Count: 1 } toggles ? toggles[0] : null,
        "select" => found.Where(e => Str(e, "role") is "combobox" or "list").ToList() is { Count: 1 } lists ? lists[0] : null,
        _ => null,
    };
    static JsonObject UniqueNative(JsonObject snapshot, JsonObject selector)
    {
        var matches = FindNative(snapshot, selector);
        if (matches.Count != 1) throw new ActionRefusedException($"Semantic target count is {matches.Count}; expected one. Look again; no input sent.");
        return matches[0];
    }
    // The identity of a container without the text a page rewrites while it lives (05/11, « Interface structure changed » and
    // new indices after every click of a page that sets its title): a web page's document (its runtime identity changes
    // with the page, its name is the page title), the browser window and panes whose name is that title, and the memory
    // figure Chrome appends to a tab's name. Any other renamed element is another element.
    internal static JsonObject StableIdentityPart(JsonObject snapshot, JsonObject element)
    {
        var part = IdentityPart(element);
        var role = Str(element, "role"); var name = Str(element, "name");
        if (role == "document" && Str(element, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase)) part["name"] = null;
        else if (role is "window" or "pane" && element["runtimeId"] is JsonArray { Count: > 0 } && name.Length > 0 && Elements(snapshot).OfType<JsonObject>().Any(d =>
            Str(d, "role") == "document" && Str(d, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase) && Str(d, "name").Length > 0 && name.StartsWith(Str(d, "name"), StringComparison.Ordinal)))
            part["name"] = null;
        else if (role == "tab" && name.Length > 0) part["name"] = TabName(name);
        return part;
    }
    internal static string TabName(string name) => Regex.Replace(name, @"\s+-\s+(?:Utilisation (?:élevée )?de la mémoire|(?:High )?memory usage)\s+-\s+[0-9]+(?:[.,][0-9]+)?\s*(?:[KMGTPE](?:o|B))\z", "",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    internal static JsonObject ElementIdentity(JsonObject snapshot, JsonObject element) => new()
    {
        ["runtimeId"] = element["runtimeId"]?.DeepClone(), ["nativeWindow"] = element["nativeWindow"]?.DeepClone(),
        ["role"] = element["role"]?.DeepClone(), ["name"] = element["name"]?.DeepClone(), ["automationId"] = element["automationId"]?.DeepClone(),
        ["context"] = element["context"]?.DeepClone(),
        ["ancestors"] = new JsonArray((element["ancestors"] as JsonArray ?? new JsonArray()).Select(i =>
            StableIdentityPart(snapshot, Elements(snapshot).OfType<JsonObject>().Single(e => Number(e, "index", -1) == i!.GetValue<int>()))).ToArray())
    };
    static JsonObject IdentityPart(JsonObject element) => new() { ["runtimeId"] = element["runtimeId"]?.DeepClone(), ["nativeWindow"] = element["nativeWindow"]?.DeepClone(), ["role"] = element["role"]?.DeepClone(), ["name"] = element["name"]?.DeepClone(), ["automationId"] = element["automationId"]?.DeepClone() };
    internal static JsonObject StepTarget(JsonObject snapshot, JsonObject step, JsonObject selector)
    {
        if (step["observedIdentity"] is not JsonObject identity) return UniqueNative(snapshot, selector);
        var matches = Elements(snapshot).OfType<JsonObject>().Where(e => JsonNode.DeepEquals(e["runtimeId"], identity["runtimeId"])).ToList();
        if (matches.Count != 1 || !JsonNode.DeepEquals(ElementIdentity(snapshot, matches[0]), identity) || !MatchesNative(matches[0], selector, Elements(snapshot)))
            throw new ActionRefusedException("The element shown at that index was replaced or moved to another context; no input sent");
        return matches[0];
    }
    internal static JsonObject ResolveTarget(JsonObject snapshot, JsonNode target, bool toggle = false)
    {
        if (target is JsonObject selector) return UniqueNative(snapshot, selector);
        var name = target.ToString();
        if (Regex.IsMatch(name, @"^\s*\d+\s*$") && Elements(snapshot).OfType<JsonObject>().Any(e => Str(e, "name") == name.Trim())) throw new ActionRefusedException("Numeric target is ambiguous: use #N for an index or name:N for its visible name");
        if (IsLegacyIndex(target) && int.TryParse(name.Trim('#', '[', ']'), out var index)) // digits only: « +10 » is a button's name
            return Elements(snapshot).OfType<JsonObject>().SingleOrDefault(e => Number(e, "index", -1) == index) ?? throw new ActionRefusedException("Element index absent from current observation");
        // An index beyond any int (#99999999999) is an index no look showed, not a name (found by McpToolArgumentFuzzTests).
        if (Regex.IsMatch(name, @"^\s*(?:#|\[)?\d+\]?\s*$")) throw new ActionRefusedException("Element index absent from current observation");
        var exact = FindNative(snapshot, LegacySelector(JsonValue.Create(name)!));
        if (exact.Count == 1) return exact[0];
        // check/uncheck: a Settings toggle is named like its page's breadcrumb button or the button that opens its page
        // (pages campaign of 13/12/2026: « Filtres de couleur », « Notifications »; WindowsAgentArena suite of 14/12/2026:
        // « Assistant Stockage », the toggle below the fold); only one of them has a checked state, and that one is meant,
        // on screen or not (it is scrolled into view).
        if (exact.Count > 1 && toggle && exact.Where(e => e["checked"] != null).ToList() is { Count: 1 } toggles) return toggles[0];
        // Two controls with the same name, only one of them on screen (05/11: Codex's two « Nouveau chat », the second one a
        // hidden hover button): the visible one is the one the user sees and means.
        var shown = exact.Where(e => (e["flags"] as JsonArray)?.Any(f => f?.ToString() == "offscreen") != true).ToList();
        if (exact.Count > 1 && shown.Count == 1) return shown[0];
        if (exact.Count > 1) throw new ActionRefusedException($"Ambiguous target \"{name}\": {string.Join(", ", exact.Select(e => $"#{e["index"]} {e["role"]}" + (Str(e, "context").Length > 0 ? $" ({Str(e, "context")})" : "")))}");
        // « Supprimer (Google Docs hors connexion) »: a repeated control named with its row, as the look shows it.
        if (exact.Count == 0 && Regex.Match(name, @"^(.+?) \((.+)\)$") is { Success: true } row)
        {
            var inRow = FindNative(snapshot, LegacySelector(JsonValue.Create(row.Groups[1].Value)!)).Where(e => Str(e, "context") == row.Groups[2].Value.Trim()).ToList();
            if (inRow.Count == 1) return inRow[0];
            if (inRow.Count > 1) throw new ActionRefusedException($"Ambiguous target \"{name}\": {string.Join(", ", inRow.Select(e => $"#{e["index"]} {e["role"]}"))}");
        }
        // A button, menu item, link or tab named with its role in a window whose toolkit draws its controls itself
        // (LibreOffice's « Confirm File Format »: « button:Use Excel 2007-365! » absent, its text read by the look's OCR,
        // mini-run of 18/12/2026): the one OCR text with exactly that name is the place to click, a pointer target only
        // (its click is ~, never ✓).
        if (exact.Count == 0 && OcrForRoleName(snapshot, name) is { } drawn) return drawn;
        // Partial field labels are usable, but never fuzzy button/link/menu matching.
        var partialSelector = LegacySelector(JsonValue.Create(name)!); var partialName = Str(partialSelector, "name");
        var partial = Elements(snapshot).OfType<JsonObject>().Where(e => Str(e, "role") is "edit" or "combobox" && TargetName.Contains(Str(e, "name"), partialName) && (partialSelector["role"] == null || MatchesNative(e, new JsonObject { ["role"] = partialSelector["role"]!.DeepClone() }, Elements(snapshot)))).ToList();
        if (partial.Count == 1) return partial[0];
        throw new ActionRefusedException(partial.Count > 1 ? $"Ambiguous field target \"{name}\"" : $"Target \"{name}\" absent from current observation; look again");
    }
    internal static JsonObject? OcrForRoleName(JsonObject snapshot, string target)
    {
        var selector = LegacySelector(JsonValue.Create(target)!);
        if (Str(selector, "role") is not ("legacy/button" or "legacy/bouton" or "legacy/menuitem" or "legacy/menu" or "legacy/link" or "legacy/lien" or "legacy/tab")) return null;
        // Compared on letters and digits only, case ignored: OCR reads « Use Excel 2007-365 Format » as « use Excel
        // 2007—365 Format » (lab of 18/12/2026, the arena's LibreOffice); the same words, never a part of them.
        var name = OcrWords(Program.Label(Str(selector, "name")));
        if (name.Length == 0) return null;
        var drawn = Elements(snapshot).OfType<JsonObject>().Where(e => Bool(e, "ocr") && OcrWords(Program.Label(Str(e, "name"))) == name).Take(2).ToList();
        return drawn.Count == 1 ? drawn[0] : null;
    }
    static string OcrWords(string text) => new(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static JsonObject ObserveNative(SessionState state, JsonObject args, bool modern)
        => ObserveCompatibleNative(state, args, modern);
    internal static JsonArray ImageRegion(JsonObject basis, JsonArray box, bool normalized)
    {
        if (box.Count != 4 || basis["frame"] is not JsonObject f) throw new InvalidOperationException("Region requires a native frame");
        var v = box.Select(n => n!.GetValue<double>()).ToArray();
        if (v.Any(n => !double.IsFinite(n))) throw new InvalidOperationException("Invalid region");
        var width = normalized ? 1000 : Number(basis, "width"); var height = normalized ? 1000 : Number(basis, "height");
        var (x1, y1, x2, y2) = normalized ? (v[1], v[0], v[3], v[2]) : (v[0], v[1], v[2], v[3]);
        if (width <= 0 || height <= 0 || x1 < 0 || y1 < 0 || x2 <= x1 || y2 <= y1 || x2 > width || y2 > height) throw new InvalidOperationException(FormattableString.Invariant($"Region outside current image, {x1:0.#},{y1:0.#},{x2:0.#},{y2:0.#} in {width:0.#} x {height:0.#}"));
        return new JsonArray((int)(Number(f, "left") + x1 * Number(f, "width") / width), (int)(Number(f, "top") + y1 * Number(f, "height") / height),
            (int)Math.Ceiling((x2 - x1) * Number(f, "width") / width), (int)Math.Ceiling((y2 - y1) * Number(f, "height") / height));
    }

    // The engine kind of a step's action; an unknown one is refused with the kinds that exist (03/12: an AI without the
    // step schema sent {"do":"invoke"} and only read "Unsupported native action invoke").
    internal static string StepKind(string action)
    {
        var kind = action switch { "set" or "clear" => "setValue", "type" => "typeText", "check" or "uncheck" or "double_click" or "right_click" => "click", "expand" or "collapse" => "secondary", "focus" => "focus", _ => action };
        if (kind is not ("click" or "setValue" or "typeText" or "key" or "secondary" or "select" or "menu" or "scroll" or "hover" or "drag" or "wait" or "focus"))
            throw new InvalidOperationException($"Unsupported native action {action}: kind is one of {string.Join(", ", StepKinds)}");
        return kind;
    }
    // Qt (VLC) gives its controls a new UI Automation runtime id at every read: a control bound to the id of the look is
    // never found again (full runs of 16-17/12/2026: « Target is no longer present (control identity changed) » in all 28
    // VLC runs, and on VLC's first-start dialog in the arena's VM on 17/12). Its index clicks go to the visible center,
    // as for a control listed without any id.
    // A plain click on such a control goes to its visible center, as a click on that image point would, with the point's own
    // guards. A check or uncheck too, proved by the control's checked state read again by its role and name after the click
    // (already in that state: « = », nothing sent); never a ✓ the tree did not show. Text for one of its fields: a click at
    // the field's center, then the characters to the keyboard focus (FocusedText.cs), after selecting the field's content
    // for a set; a set is proved by the field's value read again by role and name (lab of 17/12/2026, VLC's record folder).
    internal static bool AsPointOfUnstableControl(JsonObject snapshot, JsonObject step, JsonObject target, ref string kind, ref string action)
    {
        // Its drop-down lists are drawn in a (popup) without items in the tree (lab of 17/12/2026): said before any input.
        if (kind == "select") throw new ActionRefusedException("This Qt drop-down cannot be picked by name (nothing was sent): click it, then click the option in its « (popup) » window (look with show:both reads the options)");
        if (VisibleCenterOf(snapshot, target) is not { } middle) return false;
        if (kind is "setValue" or "typeText")
        {
            if (Str(target, "role") is not ("edit" or "document" or "combobox") || Bool(target, "password")) return false;
            var replace = kind == "setValue" || Bool(step, "replace");
            // What the field holds is erased key by key: a value the tree cut short cannot be counted.
            if (replace && Bool(target, "valueTruncated")) return false;
            var text = action == "clear" ? "" : Str(step, kind == "setValue" ? "value" : "text", Str(step, "text"));
            step["kind"] = "typeText"; step["text"] = text; step.Remove("value"); step.Remove("replace");
            step["focusPoint"] = new JsonObject { ["x"] = middle.X, ["y"] = middle.Y };
            if (replace) step["clearCount"] = ChromiumInput.WithoutPlaceholder(Str(target, "value"), Str(target, "name")).Length;
            else if (Str(target, "role") == "edit") step["appendAtEnd"] = true; // FocusedText: End before the text
            if (replace && step["expect"] == null && Str(target, "name").Length > 0)
                step["expect"] = new JsonObject
                {
                    ["selector"] = new JsonObject { ["role"] = Str(target, "role"), ["name"] = Str(target, "name") },
                    ["field"] = "value", ["equals"] = text,
                };
            kind = "typeText"; action = "type";
            return true;
        }
        if (kind != "click" || !PlainClick(step)) return false;
        if (action is "check" or "uncheck")
        {
            if (target["checked"] is not JsonValue || Str(target, "name").Length == 0 || step["expect"] != null) return false;
            step["expect"] = new JsonObject
            {
                ["selector"] = new JsonObject { ["role"] = Str(target, "role"), ["name"] = Str(target, "name") },
                ["field"] = "checked", ["equals"] = action == "check",
            };
            action = "click";
        }
        else if (action != "click") return false;
        step["x"] = middle.X; step["y"] = middle.Y; step["placeOnly"] = true; step["indexAsPoint"] = true;
        if (action == "click" && step["expect"] == null && QtMenuBarItem(snapshot, target)) step["qtMenuBar"] = true;
        return true;
    }
    // An item of a Qt window's menu bar (VLC's « Tools Alt+s »): its menu opens in a « (popup) » window of the process,
    // which is what the click is proved by (QtMenuVerdict). The title bar's « System » menu is Windows' own.
    internal static bool QtMenuBarItem(JsonObject snapshot, JsonObject target)
    {
        if (Str(target, "role") != "menuitem" || target["ancestors"] is not JsonArray ancestors) return false;
        var parents = ancestors.Select(a => a is JsonValue v && v.TryGetValue<double>(out var d) ? (int)d : a is JsonValue w && w.TryGetValue<int>(out var i) ? i : -1).ToHashSet();
        return Elements(snapshot).OfType<JsonObject>().Any(e => parents.Contains((int)Number(e, "index", -1)) && Str(e, "role") == "menubar" && Str(e, "name") != "System");
    }
    // A click on a Qt menu bar item, read back: its menu showing is a ✓ that names the menu's window; no menu showing is
    // a ✗ (nothing is open), never « ~ sent ». The audit of 18/12/2026 saw VLC take the foreground for such a click once
    // (not reproduced since: in the lab its menu opens behind Notepad without taking anything); the foreground given back
    // to the user then closes the menu, which is said with the route that stays in the background.
    internal static JsonObject QtMenuVerdict(long? opened, bool taken, string? returned, JsonObject? outcome, bool closedOpenMenu = false)
    {
        if (opened is { } menu)
            return StepResult("verified", "✓", true, true, $"Its menu opened in window {menu} « (popup) »: look at that window, then click the item", outcome);
        // A menu was showing before the click: a click on its bar item toggles it closed (lab of 19/12/2026).
        if (closedOpenMenu && !taken)
            return StepResult("failed", "✗", false, false, "A menu of this window was open and the click closed it (a bar item toggles its menu): nothing is open now; click the item again to open its menu", outcome);
        var why = taken && returned is not (null or "" or "not-taken")
            ? "The application took the foreground to open its menu; the foreground was given back to the user's window, which closed the menu: nothing is open"
            : "No menu of this window opened after the click: nothing is open";
        return StepResult("failed", "✗", false, false, why + ". In the background, the command's keyboard shortcut (shown next to it in the menu) is the route; the menu needs the foreground otherwise", outcome);
    }
    // A menu bar a Chromium or Electron page draws itself (VS Code's « File », « Edit »…, lab of 18/12/2026): its items
    // expose no UI Automation pattern (no Invoke, no ExpandCollapse, no default action), a posted click does not open them
    // and keys would bring the window in front at Electron's first input. A menu path or a plain click on such an item is
    // refused before anything is sent, saying so, with the window's own command list when its tree offers one that can be
    // invoked (a button named for quick access or a command palette), found by what the tree exposes, never by the app.
    internal static string? DrawnMenuRefusal(JsonObject snapshot, string kind, string action, JsonObject? target, bool placeOnly)
    {
        var elements = Elements(snapshot).OfType<JsonObject>().ToList();
        static bool Actionable(JsonObject e) => Bool(e, "invoke") || e["expanded"] is JsonValue || e["actions"] is JsonArray { Count: > 0 } || e["checked"] is JsonValue;
        // The observation names an element's parent as the last of its ancestors (the look prints it as « parent »).
        static double Parent(JsonObject e) => e["ancestors"] is JsonArray { Count: > 0 } chain ? chain[^1]!.GetValue<int>() : Number(e, "parent", -2);
        bool InDrawnBar(JsonObject item)
        {
            if (Str(item, "role") != "menuitem" || Actionable(item)) return false;
            var bar = elements.FirstOrDefault(e => Number(e, "index", -1) == Parent(item));
            return bar != null && Str(bar, "role") == "menubar" &&
                   elements.Where(e => Parent(e) == Number(bar, "index", -2) && Str(e, "role") == "menuitem").All(e => !Actionable(e));
        }
        string what;
        if (kind == "menu")
        {
            var bar = elements.FirstOrDefault(e => Str(e, "role") == "menubar" && elements.Any(i => Parent(i) == Number(e, "index", -2) && InDrawnBar(i)));
            if (bar == null) return null;
            what = "This window's menu bar is drawn by the application";
        }
        else if (kind == "click" && action == "click" && !placeOnly && target != null && InDrawnBar(target)) what = $"The menu « {Str(target, "name")} » is drawn by the application";
        else return null;
        var route = elements.FirstOrDefault(e => Bool(e, "invoke") && Str(e, "role") is "button" or "menuitem" or "link" &&
            (e["flags"] as JsonArray)?.Any(f => f?.ToString() == "offscreen") != true &&
            System.Text.RegularExpressions.Regex.IsMatch(Str(e, "name"), @"\b(quick access|command palette|show all commands)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        var message = what + " (no accessibility pattern): it cannot be opened in the background; nothing was sent.";
        message += route != null
            ? $" In the background, its commands are in [{Number(route, "index")}] {Str(route, "role")} \"{Str(route, "name")}\": click it, then type the command's name in the box it opens."
            : " No command list of this window can be opened in the background.";
        return message + " With the user's agreement, foreground:true clicks it with the real mouse.";
    }
    // A wait with a condition of its own, and one that says what it is for (that condition or a duration): neither looks for
    // the element it names. One with neither is about that element, which must still be there.
    internal static bool WaitsForExpectation(JsonNode? step) => step is JsonObject s && Str(s, "kind") == "wait" && (s["expect"] ?? s["text"]) != null;
    internal static bool WaitNeedsNoElement(JsonObject step) => WaitsForExpectation(step) || Str(step, "kind") == "wait" && Number(step, "seconds") > 0;
    internal static bool UnstableRuntimeIds(nint window) => Win32.ClassName(window) is var cls && cls.StartsWith("Qt", StringComparison.Ordinal) && cls.Contains("QWindow", StringComparison.Ordinal);
    internal static JsonObject NormalizeStep(SessionState state, JsonObject snapshot, JsonObject original, bool allowFutureTarget = false, bool actForeground = false)
    {
        // type keeps its insertion at the end (rich editors, documents, the shared bench); replace:true asks for the whole field.
        var replaceField = original["replace"] is JsonValue replaceValue && replaceValue.TryGetValue<bool>(out var replaceWanted) && replaceWanted;
        // kind skips the older form's translation: a check beside it would be dropped without a word, so it is refused.
        if (original["kind"] != null && original["check"] != null) throw new InvalidOperationException("check belongs to the older do form; with kind, prove the step with expect");
        var step = LegacyStep(original); step.Remove("observedIdentity"); step.Remove("focusedText"); step.Remove("indexAsPoint"); step.Remove("ocrTarget"); step.Remove("ocrAround"); step.Remove("pointText"); step.Remove("pointOver"); step.Remove("drawnOn"); step.Remove("wheelAt"); step.Remove("focusWindow"); step.Remove("observedDestination"); step.Remove("placeOnly"); step.Remove("futureIntent"); step.Remove("checkTo"); step.Remove("focusPoint"); step.Remove("clearCount"); step.Remove("afterTab"); step.Remove("appends");
        var action = Str(step, "kind", Str(step, "do", Str(step, "action", "")));
        if (action.Length == 0) throw new InvalidOperationException("Every step needs action or kind");
        var kind = StepKind(action);
        step["kind"] = kind; step.Remove("do");
        if (kind == "key") { step["key"] = NormalizeKeySequence(Str(step, "key")); if (state.RetainedFocus != null && PressesTab(step)) state.FocusMovedByTab = true; }
        if (action is not ("secondary")) step.Remove("action");
        if (step["target"] is JsonArray at && at.Count == 2)
        { step["point"] = new JsonObject { ["x"] = at[0]!.DeepClone(), ["y"] = at[1]!.DeepClone() }; step.Remove("target"); }
        else if (step["target"] is JsonValue tv && tv.TryGetValue<string>(out var coords) && System.Text.RegularExpressions.Regex.IsMatch(coords, @"^-?\d+(?:\.\d+)?\s*,\s*-?\d+(?:\.\d+)?$"))
        { var parts = coords.Split(','); step["point"] = new JsonObject { ["x"] = double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), ["y"] = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) }; step.Remove("target"); }
        JsonObject? target = null; var placeOnly = false;
        var selector = step["selector"] as JsonObject ?? step["focus"] as JsonObject;
        if (selector != null)
        {
            if (!allowFutureTarget || FindNative(snapshot, selector).Count > 0) target = UniqueNative(snapshot, selector);
        }
        else if (step["target"] != null)
        {
            try
            {
                target = ResolveTarget(snapshot, step["target"]!, action is "check" or "uncheck");
                if (Bool(target, "ocr")) { step["ocrTarget"] = target.DeepClone(); step["ocrAround"] = new JsonArray(Elements(snapshot).OfType<JsonObject>().Where(e => Bool(e, "ocr")).Select(e => (JsonNode)JsonValue.Create(Str(e, "name"))!).ToArray()); }
                else if (kind is "scroll" or "hover" && !HasStableSelector(target))
                {
                    // An unnamed container (a web page's document) is a place for the wheel, not an identity: its visible center.
                    var center = VisibleCenterOf(snapshot, target) ?? throw new ActionRefusedException("This element has no visible part in the window; scroll its container instead");
                    step["x"] = center.X; step["y"] = center.Y; step["placeOnly"] = true; placeOnly = true;
                }
                else selector = SelectorOf(target);
                if (Bool(target, "ocr") && kind is not ("click" or "hover" or "drag")) throw new ActionRefusedException("OCR text is a pointer target only; it exposes no editable or selection control");
                if (IsLegacyIndex(step["target"]))
                {
                    if (!LookMemory(state, state.BoundWindow!.Value.Id).Shown.Contains((int)Number(target, "index"))) throw new ActionRefusedException("This index was not displayed in the previous look");
                    // A wait that says what it is for does not need the element, which may be gone by then.
                    if (WaitNeedsNoElement(step)) { }
                    else if (!Bool(target, "ocr") && !placeOnly)
                    {
                        if (target["runtimeId"] is not JsonArray runtime || runtime.Count == 0 || UnstableRuntimeIds((nint)state.BoundWindow!.Value.Id))
                        {
                            // A control its toolkit lists without a runtime identity (VLC's Qt buttons, WindowsAgentArena
                            // rehearsals 16/12/2026: refused by index): a plain left click goes to its visible center, as a
                            // click on that image point would, with the point's own guards.
                            if (AsPointOfUnstableControl(snapshot, step, target, ref kind, ref action)) { placeOnly = true; selector = null; }
                            else throw new ActionRefusedException("The shown index has no stable runtime identity; no input sent");
                        }
                        else step["observedIdentity"] = ElementIdentity(snapshot, target);
                    }
                }
                // A control named in a Qt window: its runtime id is a new one at every read, so the name finds it in the look
                // but never again at the gesture (« control identity changed », lab of 17/12/2026 on VLC's Preferences).
                else if (!Bool(target, "ocr") && !placeOnly && state.BoundWindow is { } bound && UnstableRuntimeIds((nint)bound.Id) &&
                         AsPointOfUnstableControl(snapshot, step, target, ref kind, ref action)) { placeOnly = true; selector = null; }
                // A repeated control named with its row is bound to that very control, like an index.
                else if (Str(target, "context").Length > 0 && !placeOnly && target["runtimeId"] is JsonArray { Count: > 0 } && step["target"]!.ToString().EndsWith(')'))
                    step["observedIdentity"] = ElementIdentity(snapshot, target);
            }
            catch (ActionRefusedException e) when (allowFutureTarget && e.Message.Contains(" absent from current observation", StringComparison.Ordinal) && !step["target"]!.ToString().StartsWith('#'))
            {
                selector = new JsonObject { ["name"] = step["target"]!.ToString() };
            }
            // check/uncheck named like an element of the current page that is no switch (Settings' home lists a
            // « Notifications » card, the switch is on the page an earlier step opens): the switch is looked for when the
            // step comes, never the card clicked instead (WindowsAgentArena suite of 14/12/2026).
            if (allowFutureTarget && action is "check" or "uncheck" && target is not null && target["checked"] == null && Str(target, "role") != "radio"
                && step["target"] is JsonValue && !IsLegacyIndex(step["target"]))
            {
                selector = new JsonObject { ["name"] = Str(target, "name") }; target = null; step.Remove("observedIdentity");
            }
            // What the step does tells two same-named elements apart when it comes (a Settings page the previous step
            // opened, or a name the look also gave to the breadcrumb button).
            if (action is "check" or "uncheck") step["futureIntent"] = "toggle";
            else if (kind == "select") step["futureIntent"] = "select";
        }
        else if (kind == "typeText" && state.RetainedFocus != null && !state.FocusMovedByTab) { selector = state.RetainedFocus.DeepClone().AsObject(); target = UniqueNative(snapshot, selector); }
        if (!actForeground && !Bool(step, "foreground") && state.BoundWindow is { } menuWindow && Win32.ClassName((nint)menuWindow.Id).StartsWith("Chrome_WidgetWin", StringComparison.Ordinal) &&
            !ChromiumInput.HasChromiumContent((nint)menuWindow.Id) && // its menus are walked in the background (PageMenu.cs)
            DrawnMenuRefusal(snapshot, kind, action, target, placeOnly) is { } drawnMenu)
            throw new ActionRefusedException(drawnMenu);
        // A wait is judged on its expect alone, whatever becomes of the element it names.
        if (WaitsForExpectation(step)) { selector = null; step.Remove("selector"); step.Remove("focus"); step.Remove("observedIdentity"); }
        if (selector != null)
        {
            step[kind == "typeText" ? "focus" : "selector"] = selector.DeepClone();
            if (kind is "click" or "setValue" or "typeText" && target != null && Str(target, "role") is "edit" or "document") state.RetainedFocus = selector.DeepClone().AsObject();
        }
        step.Remove("target"); if (placeOnly) target = null;
        if (kind is "setValue" or "typeText")
        {
            // A type without a field goes to the window's keyboard focus as posted characters (FocusedText.cs); a set still
            // replaces a named field's content and needs one.
            if (target == null && selector == null)
            {
                if (kind == "setValue") throw new InvalidOperationException("A value needs a named field (setValue replaces a field's content); type the text to send it to the keyboard focus");
                step["focusedText"] = true;
                if (state.FocusMovedByTab) step["afterTab"] = true; // AimAtFocusedField
            }
            if (Bool(target, "password")) throw new GuardRailException("Password controls require the dedicated supported workflow");
            var text = action == "clear" ? "" : Str(step, kind == "setValue" ? "value" : "text", Str(step, "text"));
            step[kind == "setValue" ? "value" : "text"] = text;
            if (kind == "setValue") step.Remove("text");
            // type with replace:true replaces the field's content, like set but with real keystrokes (04/11: typing a URL
            // into Chrome's address bar gave "chrome://extensionschrome//extensions/"). Without it, the text goes at the end
            // and a verified step says so when the field already held text.
            step.Remove("replace");
            if (kind == "typeText" && replaceField) step["replace"] = true;
        }
        if (action == "double_click") step["count"] = 2;
        if (action == "right_click") step["button"] = "right";
        if (action is "expand" or "collapse") step["action"] = action == "expand" ? "Expand" : "Collapse";
        if (target is not null && action is "check" or "uncheck" && Str(target, "role") == "radio" && target["checked"] == null) target["checked"] = target["selected"]?.DeepClone();
        if (kind == "drag")
        {
            step["point"] ??= step["from"]?.DeepClone(); step["x"] ??= step["from_x"]?.DeepClone(); step["y"] ??= step["from_y"]?.DeepClone();
            if (step["to"] is JsonValue toValue && toValue.TryGetValue<string>(out var destinationText) && Regex.IsMatch(destinationText, @"^-?\d+(?:\.\d+)?\s*,\s*-?\d+(?:\.\d+)?$"))
            { var parts = destinationText.Split(','); step["to"] = new JsonArray(double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)); }
            else if (IsLegacyIndex(step["to"])) { var destination = ResolveTarget(snapshot, step["to"]!); if (!LookMemory(state, state.BoundWindow!.Value.Id).Shown.Contains((int)Number(destination, "index"))) throw new ActionRefusedException("Drag destination index was not displayed"); step["observedDestination"] = ElementIdentity(snapshot, destination); step["to"] = SelectorOf(destination); }
        }
        if (kind == "scroll") { step["scrollY"] ??= -Number(step, "delta_y"); step["scrollX"] ??= Number(step, "delta_x"); step.Remove("delta_y"); step.Remove("delta_x"); }
        if (kind == "click" && action is "check" or "uncheck") { step["futureIntent"] = "toggle"; step["checkTo"] = action == "check"; }
        if (step["expect"] is JsonObject expectation)
        {
            CheckShownExpectationIndices(state, expectation);
            step["expect"] = NormalizeExpectation(snapshot, expectation);
        }
        else if (selector != null)
        {
            var field = kind switch { "setValue" or "typeText" or "select" => "value", "secondary" when Str(step, "action") is "Expand" or "Collapse" => "expanded", "click" when SelectsItem(snapshot, step, target, action) => "selected", "click" when action is "check" or "uncheck" || target?["checked"] != null => "checked", "click" when PlainClick(step) && Str(target, "role") is "listitem" or "radio" or "tab" or "treeitem" && !HighlightedOption(snapshot, target!) => "selected", "focus" => "focused", _ => "" };
            if (field.Length > 0)
            {
                JsonNode? wanted = kind switch
                {
                    "setValue" => step["value"]?.DeepClone(), "typeText" => JsonValue.Create((Bool(step, "replace") ? "" : HeldText(target)) + Str(step, "text")), "select" => step["option"]?.DeepClone(),
                    "secondary" => JsonValue.Create(Str(step, "action") == "Expand"),
                    "click" when action == "check" => JsonValue.Create(true), "click" when action == "uncheck" => JsonValue.Create(false),
                    "click" when field == "checked" => JsonValue.Create(!Bool(target, "checked")), _ => JsonValue.Create(true),
                };
                step["expect"] = SuggestionsClosed(snapshot, step, target) is { } closed ? closed
                    : new JsonObject { ["selector"] = selector!.DeepClone(), ["field"] = field, ["equals"] = wanted };
                if (kind == "typeText" && !Bool(step, "replace")) step["appends"] = true;
            }
        }
        if (action is "check" or "uncheck" && target != null && target["checked"] == null) throw new ActionRefusedException("Target exposes no checked state");
        return step;
    }
    // A click proved by the selection although the element is no plain list item: a tree item with a box beside it (its click
    // selects it, check and uncheck change the box), and a day of a calendar, a button that reads selected once chosen.
    static bool SelectsItem(JsonObject snapshot, JsonObject step, JsonObject? target, string action) =>
        target != null && action is not ("check" or "uncheck") && PlainClick(step) && target["selected"] is JsonValue && !InWebPage(snapshot, target) &&
        (Str(target, "role") == "treeitem" || Str(target, "role") == "button" && !Bool(target, "selected") && (target["ancestors"] as JsonArray ?? []).Select(i => i!.GetValue<int>()).ToHashSet() is var above &&
            Elements(snapshot).OfType<JsonObject>().Any(e => Str(e, "role") == "calendar" && above.Contains((int)Number(e, "index", -1))));
    // The highlighted option of a page's list (VS Code's command palette) reads selected before it is chosen: « selected »
    // proves nothing of a click on it (« = already satisfied », nothing sent, 26/12/2026). See PageMenu.HighlightedOption,
    // whose rule this is, the lists that accept several selections left out.
    internal static bool HighlightedOption(JsonObject snapshot, JsonObject target) =>
        Str(target, "role") == "listitem" && Bool(target, "selected") && Bool(target, "focused") && InWebPage(snapshot, target) && !InMultiSelectList(snapshot, target);
    static bool InMultiSelectList(JsonObject snapshot, JsonObject target)
    {
        var above = (target["ancestors"] as JsonArray ?? []).Select(i => i!.GetValue<int>()).ToHashSet();
        return Elements(snapshot).OfType<JsonObject>().Any(e => Bool(e, "multiSelect") && above.Contains((int)Number(e, "index", -1)));
    }
    // What proves that a click on a suggestion of a search box, or a select on their list, chose it: its popup has closed.
    // The item reads selected while nothing is chosen yet (Program.SuggestionsPopup). Null for any other step or target.
    internal static JsonObject? SuggestionsClosed(JsonObject snapshot, JsonObject step, JsonObject? target)
    {
        if (target == null || !(Str(step, "kind") == "select" || Str(step, "kind") == "click" && PlainClick(step) && Str(target, "role") == "listitem") || InWebPage(snapshot, target)) return null;
        var above = (target["ancestors"] as JsonArray ?? []).Select(i => i!.GetValue<int>()).ToHashSet();
        var popup = Elements(snapshot).OfType<JsonObject>().FirstOrDefault(e => Str(e, "automationId") == Program.SuggestionsPopup && above.Contains((int)Number(e, "index", -1)));
        return popup == null ? null : new JsonObject { ["selector"] = new JsonObject { ["role"] = Str(popup, "role"), ["automationId"] = Program.SuggestionsPopup }, ["exists"] = false };
    }
    internal static JsonObject NormalizeExpectation(JsonObject snapshot, JsonObject original)
    {
        if (original["all"] is JsonArray given && (given.Count == 0 || given.Any(part => part is not JsonObject))) throw new InvalidOperationException("Empty postcondition: all needs one or more conditions, each an object");
        if (original["all"] is JsonArray all) return new JsonObject { ["all"] = new JsonArray(all.OfType<JsonObject>().Select(e => (JsonNode)NormalizeExpectation(snapshot, e)).ToArray()) };
        // A file on disk (FileExpectation.cs): stamped with the moment the gesture begins.
        if (original["file"] != null || original["newFileIn"] != null)
        {
            var onDisk = original.DeepClone().AsObject(); onDisk.Remove("sinceTicks"); onDisk.Remove("before");
            FileExpectation.Validate(onDisk); FileExpectation.Stamp(onDisk); return onDisk;
        }
        if (original["selector"] != null || original["text"] != null) { Routines.ValidateExpectation(original); return original.DeepClone().AsObject(); }
        if (original["title"] != null || original["title_contains"] != null) return original.DeepClone().AsObject();
        var converted = original["element"] != null && (original["field"] != null || original["equals"] != null || original["includes"] != null)
            ? original.DeepClone().AsObject() : LegacyElementExpectation(original);
        if (converted["all"] != null) return NormalizeExpectation(snapshot, converted);
        if (converted["element"] != null)
        {
            var element = converted["element"]!;
            try
            {
                var resolved = ResolveTarget(snapshot, element);
                // Found by the very name it must have: kept as a name, so that being there already proves nothing (AlreadyDone).
                if (!IsLegacyIndex(element) && Str(converted, "field", "name") == "name" && LegacySelector(element) is var byName && Str(byName, "name").Length > 0 &&
                    NormalizeLegacyText(Str(byName, "name")) == NormalizeLegacyText(Str(converted, "equals", Str(converted, "includes"))))
                {
                    converted["selector"] = byName; converted.Remove("element"); Routines.ValidateExpectation(converted); return converted;
                }
                converted["selector"] = SelectorOf(resolved);
                // The element itself, beside its name: a page that recreates a control under a new name (Gmail's « Non
                // suivi » becoming « Suivis », 18/12/2026) has the same role at the same place among the same ancestors.
                if (ElementPlace(snapshot, resolved) is { } place) converted["identity"] = place;
            }
            catch (ActionRefusedException) when (!IsLegacyIndex(element)) { converted["selector"] = LegacySelector(element); }
            converted.Remove("element");
        }
        Routines.ValidateExpectation(converted); return converted;
    }
    static bool TextShownByOcr(SessionState state, JsonObject snapshot, string wanted)
    {
        try
        {
            var shot = ReadNativeCapture(state, snapshot);
            var request = NativeRequest(state, "ocr"); request["path"] = Str(shot, "path");
            var lines = ObjectOf(ExecuteInternal(request))["lines"] as JsonArray ?? new();
            var shown = string.Join(" ", lines.OfType<JsonObject>().Select(line => Str(line, "text")));
            return NormalizeLegacyText(shown).Contains(NormalizeLegacyText(wanted), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception error) when (error is not EmergencyStopException) { return false; } // capture or OCR unavailable: the tree alone judges
    }
    internal const string AlreadyTrueRefusal = "The postcondition is already true before input, so it cannot prove this gesture; nothing was sent. Choose a condition that this gesture changes, or leave expect out";
    // Whether an expect already true means the step is done (« = », nothing sent): a state named exactly (a value, checked,
    // a title). An element merely present or absent says nothing of the gesture (21/12/2026, Calculator: a click on « = »
    // whose expect was « [the display « 0 »] exists:false », already true, was skipped and counted as done), nor does the
    // name of an element found by that very name. Its presence beside an exact state of the same element adds nothing.
    internal static bool AlreadyDone(JsonObject expect)
    {
        if (expect["all"] is not JsonArray all) return !NamedByItself(expect) && (ExactExpectation(expect) || LegacyStateCheck(expect));
        var parts = all.OfType<JsonObject>().ToList();
        var exact = parts.Where(AlreadyDone).ToList();
        return exact.Count > 0 && parts.All(p => exact.Contains(p) || p["field"] == null && Bool(p, "exists") && exact.Any(e => JsonNode.DeepEquals(e["selector"], p["selector"])));
    }
    static bool NamedByItself(JsonObject expect) => expect["selector"] is JsonObject selector && expect["identity"] == null && selector["automationId"] == null &&
        Str(expect, "field", "name") == "name" && Str(selector, "name").Length > 0 && NormalizeLegacyText(Str(selector, "name")) == NormalizeLegacyText(Str(expect, "equals", Str(expect, "includes")));
    static bool ExactExpectation(JsonObject expect) => expect["equals"] != null || expect["title"] != null || expect["all"] is JsonArray all && all.OfType<JsonObject>().All(ExactExpectation);
    // ocr: a text the window shows but its tree does not carry (WPF TextBlock named by AutomationProperties.Name, drawn
    // label) is also looked for by OCR in a background capture of the window, before the gesture (an already visible text
    // cannot verify it) and after. Only for a text that must appear; "gone" stays judged on the tree.
    internal static bool ExpectationHolds(SessionState state, JsonObject snapshot, JsonObject expect, bool ocr = false)
    {
        if (expect["all"] is JsonArray all) return all.OfType<JsonObject>().All(e => ExpectationHolds(state, snapshot, e, ocr));
        if (expect["file"] != null || expect["newFileIn"] != null) return FileExpectation.Holds(expect);
        if (expect["text"] is JsonValue text)
        {
            var wanted = text.GetValue<string>();
            var found = Elements(snapshot).OfType<JsonObject>().Any(e => !Bool(e, "password") && (Str(e, "name").Contains(wanted, StringComparison.OrdinalIgnoreCase) || Str(e, "value").Contains(wanted, StringComparison.OrdinalIgnoreCase)));
            if (Bool(expect, "gone")) return !found;
            return found || ocr && wanted.Trim().Length > 0 && TextShownByOcr(state, snapshot, wanted);
        }
        if (expect["title"] != null) return Win32.Title((nint)state.BoundWindow!.Value.Id) == Str(expect, "title");
        if (expect["title_contains"] != null) return Win32.Title((nint)state.BoundWindow!.Value.Id).Contains(Str(expect, "title_contains"), StringComparison.Ordinal);
        var matches = FindNative(snapshot, expect["selector"]!.AsObject());
        if (expect["exists"] != null && !Bool(expect, "exists")) return matches.Count == 0;
        // The element the expect was written on: the one at its place (a page may recreate it under a new name, and a
        // namesake in another row is another element), else a match of its name among the same ancestors.
        // The name's one match among the same ancestors stays the answer (a page that moves the element keeps it); only
        // a name that no longer matches it, or matches another row's element, gives way to the place.
        if (expect["field"] != null && expect["identity"] is JsonObject place &&
            !(matches.Count == 1 && ElementPlace(snapshot, matches[0]) is { } own && JsonNode.DeepEquals(own["path"], place["path"])))
        {
            var here = AtPlace(snapshot, place);
            if (here.Count == 1) matches = here;
            else if (matches.Count > 1) matches = matches.Where(m => ElementPlace(snapshot, m) is { } p && JsonNode.DeepEquals(p["path"], place["path"])).ToList();
        }
        if (matches.Count > 1) throw new ActionRefusedException("Ambiguous postcondition target");
        if (matches.Count == 0) return false;
        if (Bool(matches[0], "password") || Bool(matches[0], "valueTruncated") && Str(expect, "field", "name") == "value") return false;
        var field = Str(expect, "field", "name");
        JsonNode? actual = matches[0][field];
        // A radio button carries its state as SelectionItem (selected), a text or a label its text as its name.
        if (field == "checked" && actual == null && Str(matches[0], "role") == "radio") actual = matches[0]["selected"];
        if (field == "value" && actual == null && Str(matches[0], "role") is "text" or "label") actual = matches[0]["name"];
        // A list carries no value of its own (Win32 and WinForms ListBox, WPF ListBox): its value is the name of the one
        // item selected under it, the option a select step picks, compared like the option was matched (#14: a select
        // applied and notified was reported "Postcondition not observed").
        var listValue = field == "value" && actual == null && Str(matches[0], "role") == "list";
        if (listValue) actual = SelectedItemName(snapshot, matches[0]);
        if (actual == null && (expect["equals"] != null || expect["includes"] != null)) return false;
        if (listValue && expect["equals"] is JsonValue option && option.TryGetValue<string>(out var optionText))
            return string.Equals(Program.Label(actual!.ToString()), Program.Label(optionText), StringComparison.OrdinalIgnoreCase);
        // A slider's position is a number, however it is written (« 40.0 »).
        if (field == "value" && Str(matches[0], "role") == "slider" && SliderNumber(expect["equals"]) is { } wantedPosition && SliderNumber(actual) is { } position) return Math.Abs(wantedPosition - position) < 1e-6;
        // Text is compared with its spaces normalized (line breaks, non-breaking spaces), and includes ignores case.
        // A field showing its placeholder as its value is empty (Codex, 05/11: a cleared field read « Que voulez-vous faire ? »).
        if (expect["equals"] is JsonValue eq && field == "value" && eq.TryGetValue<string>(out var expectedText)) return NormalizeLegacyText(Str(matches[0], "role") is "edit" or "document" or "combobox" ? ChromiumInput.WithoutPlaceholder(actual?.ToString() ?? "", Str(matches[0], "name")) : actual?.ToString()) == NormalizeLegacyText(expectedText);
        if (expect["equals"] != null) return JsonNode.DeepEquals(actual, expect["equals"]);
        if (expect["includes"] != null) return NormalizeLegacyText(actual?.ToString()).Contains(NormalizeLegacyText(Str(expect, "includes")), StringComparison.OrdinalIgnoreCase);
        return expect.ContainsKey("exists") && Bool(expect, "exists");
    }
    static double? SliderNumber(JsonNode? value) => double.TryParse(value?.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? number : null;
    // Name of the single item selected under a list in an observation; null when none or several are selected.
    internal static JsonValue? SelectedItemName(JsonObject snapshot, JsonObject list)
    {
        var index = Number(list, "index", -1);
        var selected = Elements(snapshot).OfType<JsonObject>().Where(e => Str(e, "role") == "listitem" && Bool(e, "selected") &&
            (e["ancestors"] as JsonArray)?.Any(i => i!.GetValue<int>() == index) == true).ToList();
        return selected.Count == 1 ? JsonValue.Create(Str(selected[0], "name")) : null;
    }
    // A click proven by the clicked element alone (README, step marks): the Invoked event its provider raised, or its own
    // state read back after Toggle or SelectionItem.Select. Never another change on screen (a clock or a stream does that too).
    // An Invoked event or a handled command says the control received the click, not what the click did: it is « ~ »,
    // never ✓ (WindowsAgentArena rehearsals, 16/12/2026: Clock's search suggestion reported ✓ « Invoked » while no city was
    // added). Only a state read back proves a click: the control's own Toggle or SelectionItem state, a closed window, or
    // the step's expect.
    internal const string InvokedProof = "Invoked: the control reported the click; its effect was not read back (give expect to check it)";
    internal const string HandledProof = "Handled: the application's window returned from the command; its effect was not read back (give expect to check it)";
    internal static bool AcknowledgedOnly(JsonObject step, JsonObject? outcome) =>
        Str(step, "kind") is "click" or "menu" && Str(outcome, "effect") == "applied" && Str(outcome, "mechanism") is ComWorker.InvokedMechanism or Program.CommandHandled;
    // The « ~ » of a click the application acknowledged without its effect being read (null for any other outcome).
    internal static JsonObject? AcknowledgedResult(JsonObject step, JsonObject? outcome) => AcknowledgedOnly(step, outcome)
        ? StepResult("sent-unconfirmed", "~", null, false, Str(outcome, "mechanism") == ComWorker.InvokedMechanism ? InvokedProof : HandledProof, outcome) : null;
    internal static bool SelfProvedClick(JsonObject step, JsonObject? outcome) =>
        Str(step, "kind") == "click" && Str(outcome, "effect") == "applied" &&
        (Str(outcome, "mechanism") is "Toggle" or "SelectionItem.Select" or TreeOption.Selected or TreeOption.AlreadyChosen ||
         Str(outcome, "mechanism").EndsWith(ComWorker.OpensPopup, StringComparison.Ordinal) ||
         Str(outcome, "mechanism").EndsWith(ComWorker.ClosesPopup, StringComparison.Ordinal)); // its expanded state read back
    internal static JsonObject? NativeResultWithoutProofRead(JsonObject step, JsonObject? outcome, string? error)
    {
        if (error != null) return StepResult("unknown", "~", null, false, error, outcome);
        if (step["expect"] is JsonObject) return null;
        if (Str(step, "kind") == "scroll" && Str(outcome, "effect") == "applied" && (Str(outcome, "mechanism").StartsWith("ScrollPattern ", StringComparison.Ordinal) ||
            Str(outcome, "mechanism").Contains(Pointer.WheelReadBack, StringComparison.Ordinal))) return null;
        if (Str(step, "kind") == "drag" && Str(outcome, "mechanism").EndsWith(Pointer.DragReadBack, StringComparison.Ordinal))
            return StepResult("verified", "✓", true, true, "The canvas changed along the drag and was read back.", outcome);
        if (Str(step, "kind") == "drag" && Str(outcome, "mechanism").EndsWith(Pointer.DragStrayed, StringComparison.Ordinal))
            return StepResult("sent-unconfirmed", "~", null, false, "The canvas changed along the drag, but also away from it. That is normal if the drag moved or resized a selection or a shape; a line may have been pulled astray by a movement of the real mouse. Look at it; only if it is wrong, Undo (Ctrl+Z) takes the drag back.", outcome);
        if (Str(step, "kind") == "drag" && Str(outcome, "mechanism").EndsWith(Pointer.DragMoved, StringComparison.Ordinal))
            return StepResult("verified", "✓", true, true, "The drag moved what it held (a selection, a shape or one of its edges), read back at its new place.", outcome);
        if (Str(step, "kind") == "drag" && Str(outcome, "mechanism").EndsWith(Pointer.DragPartly, StringComparison.Ordinal))
            return StepResult("sent-unconfirmed", "~", null, false, "The canvas changed, but not all along the drag. Look at it before another gesture: the drag may have done what was asked, or only the brush's tip that Paint shows under the moving mouse was seen.", outcome);
        if (Str(step, "kind") == "drag" && Str(outcome, "mechanism").EndsWith(Pointer.DragUnchanged, StringComparison.Ordinal))
            return StepResult("sent-unconfirmed", "~", null, false, "The drag was sent and the canvas did not change: check the chosen tool and colour before another gesture.", outcome);
        // An acknowledged click is still read once after the gesture (its dialog may have closed: that is proof), then « ~ ».
        if (SelfProvedClick(step, outcome) || AcknowledgedOnly(step, outcome)) return null;
        return StepResult("sent-unconfirmed", "~", null, false, "Input sent; no exact postcondition was supplied. Look before deciding the next gesture.", outcome);
    }
    static JsonObject ProveNative(SessionState state, JsonObject step, JsonObject before, JsonObject? outcome, string? error = null, bool inputEverSent = true) =>
        FinishForegroundWatch(state, outcome, NameExpandCollapse(step, outcome, ProveNativeRead(state, step, before, outcome, error, inputEverSent)));
    // An expand or a collapse whose outcome is unknown says which one it was and the provider's error code, if any.
    internal static JsonObject NameExpandCollapse(JsonObject step, JsonObject? outcome, JsonObject result)
    {
        if (Str(step, "kind") != "secondary" || Str(step, "action") is not ("Expand" or "Collapse") || Str(result, "status") is not ("unknown" or "unmet")) return result;
        var message = Str(result, "message");
        var code = message.StartsWith("COM error 0x", StringComparison.Ordinal) ? "" : System.Text.RegularExpressions.Regex.Match(Str(outcome, "mechanism"), "COM error 0x[0-9A-F]{8}").Value;
        result["message"] = $"{Str(step, "action")} outcome unknown, {(code.Length > 0 ? code + "; " : "")}{message}";
        return result;
    }
    // The end of a background gesture's foreground watch (Program.ActivationWatchMs) left to the step: after the step's read
    // back, what is left of the 30 ms is waited, then the foreground is read again. Taken when it went, at the gesture's
    // return or at the end of the watch, to a window of the target's process that was not in front before.
    internal static JsonObject FinishForegroundWatch(SessionState state, JsonObject? outcome, JsonObject result)
    {
        if (outcome?["foreground"] is not JsonObject foreground || foreground["watchFrom"] is not JsonValue from || state.BoundWindow is not { } bound) return result;
        foreground.Remove("watchFrom");
        // A posted gesture's 300 ms watch (Program.PostedUnderToken), held under the token: finished here, after the proof.
        if (Program.FinishPostedWatch() is { } posted)
        {
            foreground["after"] = (long)Win32.GetForegroundWindow();
            var postedTaken = posted.Taken || Bool(outcome, "foregroundTaken");
            outcome["foregroundTaken"] = postedTaken; result["foregroundTaken"] = postedTaken;
            if (posted.GiveBack != null) { outcome["foregroundReturned"] = posted.GiveBack; result["foregroundReturned"] = posted.GiveBack; }
            return result;
        }
        var left = Program.ActivationWatchMs - Stopwatch.GetElapsedTime(from.GetValue<long>()).TotalMilliseconds;
        Win32.Wait(TimeSpan.FromMilliseconds(left));
        var now = Win32.GetForegroundWindow();
        foreground["after"] = (long)now;
        var taken = ForegroundTakenBy(Number(foreground, "before"), now, (nint)bound.Id) || Bool(outcome, "foregroundTaken");
        outcome["foregroundTaken"] = taken;
        result["foregroundTaken"] = taken;
        return result;
    }
    internal static bool ForegroundTakenBy(double before, nint now, nint window) =>
        now != 0 && (long)now != (long)before && Win32.ProcessOf(now) == Win32.ProcessOf(window);
    static JsonObject ProveNativeRead(SessionState state, JsonObject step, JsonObject before, JsonObject? outcome, string? error, bool inputEverSent)
    {
        // This flag belongs to the gesture, not to Program.Execute's per-request bit: later reads reset that bit.
        try
        {
            if (error == null && ClosedAfterGesture(state, step, outcome) is { } closedFirst) return closedFirst;
            if (NativeResultWithoutProofRead(step, outcome, error) is { } unproved) return unproved;
            var after = ReadOrClosed(state, step, outcome, out var closed);
            if (closed != null) return closed;
            if (step["expect"] is not JsonObject expect)
            {
                if (AcknowledgedResult(step, outcome) is { } acknowledged) return acknowledged;
                var proof = !SelfProvedClick(step, outcome) ? "Chosen container's scroll offset changed and was read back"
                    : "The clicked control's own state changed and was read back";
                return StepResult("verified", "✓", true, true, proof, outcome);
            }
            var timer = Stopwatch.StartNew(); var timeout = Math.Clamp(Number(step, "timeoutMs", FileExpectation.Applies(expect) ? FileExpectation.DefaultTimeoutMs : 1618), 0, 30000);
            var asSent = SpacesDiffer(before, step, FieldOf(before, step)); // the normalized comparison already held before
            while (true)
            {
                if (FieldRewrites(after, expect, outcome) || ExpectationHolds(state, after, expect, ocr: true) && !(asSent && SpacesDiffer(after, step, FieldOf(after, step)))) return StepResult("verified", "✓", true, true, AppendedNote(step, before), outcome);
                if (timer.ElapsedMilliseconds >= timeout) return StepResult("unmet", "~", false, false, "Postcondition not observed; no automatic replay", outcome);
                EmergencyStop.ThrowIfStopped(); Thread.Sleep(50); after = ReadOrClosed(state, step, outcome, out closed);
                if (closed != null) return closed;
            }
        }
        catch (Exception e) when (inputEverSent)
        {
            return StepResult(e is EmergencyStopException or JulienActiveException ? "interrupted" : "unknown", "~", null, false, error ?? ComWorker.ErrorText(e), outcome);
        }
    }
    // A click on OK (or Cancel, Close, Yes...) closes its dialog: the window read back afterwards no longer exists. Until
    // 3.20.8 that read failed and the step was reported "~ Window no longer exists" although the dialog had done what was
    // asked (bench of 15/12/2026, Folder Options' OK). The closure is now read back itself: the window the gesture was
    // sent to existed (the request checked it) and its handle is destroyed after it. A click or menu command that closes
    // its window is verified by that closure; a postcondition is still judged when it can be without the window (a file
    // on disk, an element or a text that must be gone), otherwise the step stays "~" and says the window closed.
    static JsonObject ReadOrClosed(SessionState state, JsonObject step, JsonObject? outcome, out JsonObject? closed)
    {
        closed = null;
        try { var read = InspectNative(state); state.ReadAfterInput = (read, Stopwatch.GetTimestamp()); return read; }
        catch (Exception e) when (e is not (EmergencyStopException or JulienActiveException) && ClosedAfterGesture(state, step, outcome) is { } gone)
        {
            closed = gone; return new JsonObject();
        }
    }
    // A set or a type proved by the field's value, compared with its spaces and line breaks normalized: right for a proof,
    // wrong to call the text already there (« = », nothing sent, for a set that only changed a space into a line
    // break, and for a line break or a space typed at the end). Never in a web page, whose editors rewrite spaces.
    // Nor on a slider, whose value is a number (« 62.50 » is 62.5), not a text.
    internal static bool SpacesDiffer(JsonObject snapshot, JsonObject step, JsonObject? target)
    {
        if (Str(step, "kind") is not ("setValue" or "typeText") || target == null || Str(target, "role") == "slider" || step["expect"] is not JsonObject expect || Bool(target, "valueTruncated") || InWebPage(snapshot, target)) return false;
        bool OfField(JsonNode? selector) => JsonNode.DeepEquals(selector, step["selector"] ?? step["focus"]) ||
            selector is JsonObject named && FindNative(snapshot, named) is { Count: 1 } one && one[0]["index"] is { } index && JsonNode.DeepEquals(index, target["index"]);
        return ValuesWanted(expect, OfField).Any(text => !SameLines(HeldText(target), text));
    }
    // The texts an expect names for the value of the field it is written on, alone or among several conditions (all).
    static IEnumerable<string> ValuesWanted(JsonObject expect, Func<JsonNode?, bool> ofField) =>
        expect["all"] is JsonArray all ? all.OfType<JsonObject>().SelectMany(e => ValuesWanted(e, ofField))
        : Str(expect, "field") == "value" && ofField(expect["selector"]) && expect["equals"] is JsonValue wanted && wanted.TryGetValue<string>(out var text) ? [text] : [];
    // What a field holds. A native rich text field publishes one line break more than it holds, at its end: a text typed
    // after « a b » was then expected after « a b\n » (« ~ » although it was there). Its window gives the text itself.
    static string HeldText(JsonObject? target)
    {
        var value = Str(target, "value");
        if (value.EndsWith('\n') || value.EndsWith('\r'))
        {
            var field = (nint)Number(target, "nativeWindow");
            if (field != 0 && Win32.BaseClass(field).StartsWith("richedit", StringComparison.Ordinal) &&
                Win32.SendGetText(field, Win32.WM_GETTEXTLENGTH, Win32.WM_GETTEXT, 0, false) is { } held) return held;
        }
        return ChromiumInput.WithoutPlaceholder(value, Str(target, "name"));
    }
    // The same text, line endings aside.
    internal static bool SameLines(string shown, string wanted)
    {
        static string Lines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');
        return Lines(shown) == Lines(wanted);
    }
    static JsonObject? FieldOf(JsonObject snapshot, JsonObject step) => (step["selector"] ?? step["focus"]) is JsonObject selector && FindNative(snapshot, selector) is { Count: 1 } one ? one[0] : null;
    // A field that puts the text in its own form: all capitals, an input mask with its own separators, a date picker. The
    // engine read the first two back as such right after the gesture (outcome); read here again on the field itself.
    internal static bool FieldRewrites(JsonObject after, JsonObject expect, JsonObject? outcome)
    {
        if (Str(expect, "field") != "value" || expect["equals"] is not JsonValue wanted || !wanted.TryGetValue<string>(out var text) || expect["selector"] is not JsonObject selector) return false;
        var anyCase = Str(outcome, "mechanism").EndsWith(Program.CaseSetByField, StringComparison.Ordinal); var masked = Str(outcome, "mechanism") == Program.MaskTyped; var date = Str(outcome, "mechanism").EndsWith(Program.DateTaken, StringComparison.Ordinal);
        if (!date && (Str(outcome, "effect") != "applied" || !anyCase && !masked) || FindNative(after, selector) is not { Count: 1 } fields) return false;
        var shown = Str(fields[0], "value");
        return date ? Program.SameDate(shown, text) : anyCase ? string.Equals(shown, text, StringComparison.OrdinalIgnoreCase) : Program.MaskProved(shown, text);
    }
    static JsonObject? ClosedAfterGesture(SessionState state, JsonObject step, JsonObject? outcome) =>
        state.BoundWindow is { } window ? PopupClosedIsNoProof(window.Title, ClosedWindowProof(step, outcome, (nint)window.Id), outcome) : null;
    // A pop-up menu closes on any chosen item: its closing says the click arrived, not what the command did (« ~ »).
    internal const string PopupClosedNote = "The menu closed after the click; the command's effect was not read back (look at the window it acts on)";
    internal static JsonObject? PopupClosedIsNoProof(string title, JsonObject? closed, JsonObject? outcome) =>
        closed != null && title == Program.Popup && Str(closed, "message") == ClosedProof
            ? StepResult("sent-unconfirmed", "~", null, false, PopupClosedNote, outcome) : closed;
    internal const string ClosedProof = "The window closed after the gesture: its handle was destroyed (read back)";
    internal static JsonObject? ClosedWindowProof(JsonObject step, JsonObject? outcome, nint window)
    {
        if (outcome == null || window == 0 || Str(step, "kind") is not ("click" or "menu") || Str(outcome, "effect") == "none" || Win32.IsWindow(window)) return null;
        if (step["expect"] is not JsonObject expect) return StepResult("verified", "✓", true, true, ClosedProof, outcome);
        var timer = Stopwatch.StartNew();
        var timeout = Math.Clamp(Number(step, "timeoutMs", FileExpectation.Applies(expect) ? FileExpectation.DefaultTimeoutMs : 1618), 0, 30000);
        while (true)
        {
            var holds = ExpectationWithoutWindow(expect);
            if (holds == null) return StepResult("unknown", "~", null, false, ClosedProof + "; its postcondition named that window and can no longer be read", outcome);
            if (holds == true) return StepResult("verified", "✓", true, true, ClosedProof + "; postcondition read back", outcome);
            if (timer.ElapsedMilliseconds >= timeout) return StepResult("unmet", "~", false, false, ClosedProof + "; postcondition not observed; no automatic replay", outcome);
            EmergencyStop.ThrowIfStopped(); Thread.Sleep(50);
        }
    }
    // A postcondition judged without the closed window: a file on disk, or an element or a text that must be gone (a
    // destroyed window shows nothing). Null when any part needs to read the window (a value, a title, a text shown).
    internal static bool? ExpectationWithoutWindow(JsonObject expect)
    {
        if (expect["all"] is JsonArray all)
        {
            var parts = all.OfType<JsonObject>().Select(ExpectationWithoutWindow).ToList();
            return parts.Any(p => p == null) ? null : parts.All(p => p == true);
        }
        if (expect["file"] != null || expect["newFileIn"] != null) return FileExpectation.Holds(expect);
        if (expect["text"] != null && Bool(expect, "gone")) return true;
        if (expect["selector"] != null && expect["exists"] != null && !Bool(expect, "exists")) return true;
        return null;
    }
    // type without replace:true into a field that already held text: verified, and said plainly (04/11, Chrome's address bar).
    internal static string? AppendedNote(JsonObject step, JsonObject before)
    {
        if (Str(step, "kind") != "typeText" || Bool(step, "replace") || step["focus"] is not JsonObject focus) return null;
        var fields = FindNative(before, focus);
        if (fields.Count != 1 || Bool(fields[0], "password") || Str(fields[0], "value").Trim().Length == 0) return null;
        return "Text appended after the field's existing text; to replace it, type with replace:true or use set";
    }
    // A background gesture that failed after its input has no outcome to say that its window came in front: what the engine
    // noted (ChromiumInput) says it, in the answer and in the journal.
    internal static JsonObject NoteForegroundOfFailure(JsonObject result)
    {
        if (!ChromiumInput.LastTaken && ChromiumInput.LastGiveBack is null) return result;
        result["foregroundTaken"] = ChromiumInput.LastTaken; result["foregroundReturned"] = ChromiumInput.LastGiveBack;
        return result;
    }
    internal static JsonObject StepResult(string status, string mark, bool? verified, bool success, string? message, JsonObject? outcome = null) => new()
    {
        ["status"] = status, ["mark"] = mark, ["verified"] = verified, ["success"] = success,
        ["message"] = message, ["technique"] = outcome?["technique"]?.DeepClone(), ["effect"] = outcome?["effect"]?.DeepClone(),
        ["foregroundTaken"] = outcome?["foregroundTaken"]?.DeepClone() ?? JsonValue.Create(false), ["foregroundReturned"] = outcome?["foregroundReturned"]?.DeepClone(),
        ["attempts"] = outcome?["attempts"]?.DeepClone(),
        ["trace"] = outcome?["trace"]?.DeepClone(),
    };
    const string NativeAttemptsKey = "NexusWindows.NativeFallbackAttempts";
    static string NativeAttemptError(Exception error) => error switch
    {
        AfterInputException => "AfterInputException", BackgroundNotApplicableException => "BackgroundNotApplicableException",
        ActionRefusedException => "ActionRefusedException", EmergencyStopException => "EmergencyStopException",
        JulienActiveException => "UserActiveException", NativeConfirmationException => "NativeConfirmationException",
        TimeoutException => "TimeoutException", IOException => "IOException", ArgumentException => "ArgumentException",
        InvalidOperationException => "InvalidOperationException", _ => "Exception",
    };
    // Called only after the caller proved that its background attempt refused before input.
    // Metadata records the transport path, never a key, field value, selector or exception message.
    internal static JsonObject NativeFallbackAttempt(Func<JsonObject> fallback, Func<bool> inputAttempted)
    {
        var attempts = new JsonArray(new JsonObject { ["method"] = "background", ["status"] = "refused-before-input", ["error_type"] = "BackgroundNotApplicableException" });
        try
        {
            var outcome = fallback();
            attempts.Add(EngineJson.Node(new JsonObject { ["method"] = "physical", ["status"] = "returned" }));
            outcome["attempts"] = attempts; return outcome;
        }
        catch (Exception error)
        {
            attempts.Add(EngineJson.Node(new JsonObject { ["method"] = "physical", ["status"] = inputAttempted() || error is AfterInputException ? "input-uncertain" : "refused-before-input", ["error_type"] = NativeAttemptError(error) }));
            error.Data[NativeAttemptsKey] = attempts;
            throw;
        }
    }
    static JsonObject NativeFailureAttempts(JsonObject result, Exception error)
    {
        if (error.Data[NativeAttemptsKey] is JsonArray attempts) result["attempts"] = attempts.DeepClone();
        return result;
    }
    // A single left click. A double or right click on a list item, tree item or tab does more than select it: with
    // "selected" as its inferred proof, one on an item already selected was dropped as "=" (nothing sent, nothing opened).
    internal static bool PlainClick(JsonObject step) => Number(step, "count", 1) <= 1 && Str(step, "button", "left") == "left";
    // The one enabled element under a point that has its own UIA gesture, or null (none, or several nested: ambiguous).
    internal static JsonObject? PointGesture(IEnumerable<JsonObject> hits)
    {
        var actionable = hits.Where(e => Bool(e, "visible") && !Bool(e, "disabled") && !Bool(e, "password") && Str(e, "role") != "window" &&
            (Bool(e, "invoke") || e["checked"] is JsonValue || e["selected"] is JsonValue)).Take(2).ToList();
        return actionable.Count == 1 ? actionable[0] : null;
    }
    static void AddIdentity(JsonObject request, JsonObject element, JsonObject observation)
    {
        foreach (var field in new[] { "runtimeId", "nativeWindow" }) request[field] = element[field]?.DeepClone();
        var chain = element["ancestors"] as JsonArray ?? new JsonArray();
        request["ancestry"] = new JsonArray(chain.Select(i => Elements(observation).OfType<JsonObject>().First(e => Number(e, "index", -1) == i!.GetValue<int>()).DeepClone()).ToArray());
    }
    static void CheckGesture(SessionState state, JsonObject step, JsonObject observation, JsonObject? target, NativeTextSubmitScope? textSubmit = null, string? currentTitle = null, bool textUsesEnter = false)
    {
        var kind = Str(step, "kind");
        var triggers = new List<JsonObject>();
        if (step["ocrTarget"] is JsonObject ocrTrigger && kind is "click" or "drag" or "secondary") triggers.Add(ocrTrigger);
        var all = Elements(observation).OfType<JsonObject>().ToList();
        // Who receives the gesture (Receivers.cs), and the sliders it moves, judged alike whatever moves them.
        var receivers = KeyReceivers(step, observation, state.RetainedFocus); var sliders = MovedSliders(step, observation, target, state.RetainedFocus);
        if (kind is "key" or "typeText" || sliders.Count > 0) target = sliders.Count switch { 1 => sliders[0], > 1 => null, _ => kind == "key" ? null : target };
        if (step["pointText"] is JsonObject pointText && kind is "click" or "drag") triggers.Add(pointText); // PointText.cs
        triggers.AddRange((step["drawnOn"] as JsonArray ?? []).OfType<JsonObject>());
        if (kind is "click" or "drag") triggers.AddRange((step["pointOver"] as JsonArray ?? []).OfType<JsonObject>());
        var context = currentTitle ?? Win32.Title((nint)state.BoundWindow!.Value.Id);
        var outward = new List<string>();
        // A switch flipped (an element with a checked state, as check/uncheck aim at) changes a setting and sends nothing:
        // Edge's « Envoyer des demandes « Ne pas me suivre » » switch was refused as a send (WindowsAgentArena suite of
        // 14/12/2026). Flipped back as easily, it is no irreversible action either. A box named « Publish » acts at once.
        var settingSwitch = target != null && kind == "click" && target["checked"] is JsonValue && Str(step["expect"], "field") == "checked";
        foreach (var acted in kind is "click" or "secondary" or "drag" ? target != null ? [target] : [] : sliders)
        {
            // A window or its title bar is the surface of a dialog, not a control: its title names the question, not the
            // answer clicked (WindowsAgentArena rehearsals, 16/12/2026: a click in LibreOffice's « Confirm File Format »
            // box, whose tree holds only the window, was refused as an irreversible action whatever the button under it).
            // The buttons, links and menu items under the point are still guarded below and by their own labels.
            if (Str(acted, "role") is not ("window" or "titlebar")) triggers.Add(Str(acted, "role") == "slider" ? WithLabel(acted, all) : acted);
            // The control that receives the click is also the button, link or menu item around the element named or found
            // under the point: the icon or text inside « Envoyer » carries no word of its own and went out without accord.
            foreach (var i in acted["ancestors"] as JsonArray ?? [])
                if (all.FirstOrDefault(e => Number(e, "index", -1) == i!.GetValue<int>()) is { } ancestor &&
                    Str(ancestor, "role") is "button" or "splitbutton" or "link" or "menuitem" or "slider") triggers.Add(ancestor);
            // An unnamed control whose label was found inside it is judged on that label, not as a button nothing is known of.
            if (Str(step["pointText"], "name").Length > 0) triggers.RemoveAll(t => IsControl(t) && !Named(t) && Str(t, "role") != "slider"); // a slider's description counts too
        }
        if (kind == "menu")
        {
            // Each segment, never the path as one label: a word anchored on the whole label (^reply$, ^formater$) never matched
            // "Message > Reply", and « Send to > Desktop » was taken for a send.
            var segments = Str(step, "path").Split('>', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (var segment in segments) triggers.Add(new JsonObject { ["name"] = segment, ["role"] = "menuitem" });
            // A command over two levels (« Delete > Permanently »).
            for (var i = 1; i < segments.Length; i++)
                if (GardeFous.Plain(segments[i - 1]) is not ("send to" or "envoyer vers")) triggers.Add(new JsonObject { ["name"] = segments[i - 1] + " " + segments[i], ["role"] = "menuitem" });
        }
        // A suggestion picked by a select is invoked like a clicked one (Program.SuggestionsPopup): the same guard.
        if (kind == "select" && SuggestionsClosed(observation, step, target) != null) triggers.Add(new JsonObject { ["name"] = Str(step, "option"), ["role"] = "listitem" });
        // ValuePattern/WM_SETTEXT replace field contents, including newlines, without pressing Enter.
        // A transport that really types Enter rechecks the current submission context at that boundary.
        var keyKinds = PressKinds(step, receivers, textUsesEnter);
        if (keyKinds.Length > 0)
        {
            var elements = all;
            // A key reaches one surface of a browser: its own toolbar (the address bar) or one page. Enter typed in the address
            // bar never presses a page's button (05/11: « Envoyer pour examen » of the Chrome Web Store dashboard was taken for
            // the action of Enter in the address bar). The key's field is the one named by the step, else the one the batch
            // aimed at; unknown, every surface still counts.
            var surface = kind == "key" ? KeySurface(observation, step, state.RetainedFocus) : null;
            var leaf = receivers.Leaf;
            // After an earlier key of the same step (Tab, an arrow), or the step's own focus click, the focus is elsewhere: unknown.
            if (kind == "key" && Str(step, "key").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > 1) leaf = null;
            var leafRole = leaf == null ? "" : Str(leaf, "role");
            var sends = keyKinds.Contains("send");
            if (leafRole is "button" or "splitbutton" or "link" && !sends) triggers.AddRange(PressedByKey(receivers, keyKinds, elements, TypesEnter(step, textUsesEnter)).Prepend(leaf!).Distinct()); // Enter and Space press that control alone, but a line break typed in WPF
            else
            {
                // Outward buttons Enter may press from a field: never from a row, nor a new line of a mail being written.
                var nearby = sends || keyKinds.Contains("submit") && !keyKinds.Contains("line") && leafRole is not ("listitem" or "treeitem" or "dataitem" or "tab") && !GestureLabels.ComposesMail(context);
                var inEditor = leafRole == "document" && !Str(leaf!, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase);
                var dials = leaf != null && GestureLabels.DialsOnEnter(Str(leaf, "name"), Str(leaf, "value"), Str(step, "text", Str(step, "value")));
                var inDialog = elements.Any(e => Str(e, "role") == "button" && GardeFous.Plain(Str(e, "name")) is "cancel" or "annuler");
                var onlySpace = leaf != null && !sends && !keyKinds.Contains("submit"); // Space never presses the default button from a known focus
                triggers.AddRange(elements.Where(e => (surface == null || WebRoot(observation, e) == surface) && (Bool(e, "focused") || Bool(e, "isDefault") && !onlySpace ||
                    nearby && Str(e, "role") is "button" or "menuitem" && GardeFous.OutwardWord(Str(e, "name")).Length > 0 && (sends || GestureLabels.EnterMayPress(Str(e, "name"), inEditor, dials, inDialog)))));
                // The focus unknown: each button that may have it. Enter leaves out those it never presses from elsewhere.
                // A mail being written keeps Enter.
                triggers.AddRange(PressedByKey(receivers, keyKinds, elements, TypesEnter(step, textUsesEnter) && !GestureLabels.ComposesMail(context)).Where(e => (surface == null || WebRoot(observation, e) == surface) && !triggers.Contains(e) &&
                    (keyKinds.Contains("press") || GestureLabels.EnterMayPress(Str(e, "name"), inEditor, dials, inDialog))));
                if ((sends || keyKinds.Contains("submit") && !keyKinds.Contains("line")) && leafRole is "edit" or "document" or "combobox" && GestureLabels.SendsOnEnter(Str(leaf!, "name"))) outward.Add(Str(leaf!, "name"));
            }
            triggers = [.. triggers.Select(t => WithLabel(t, elements))]; // PointText.cs
        }
        triggers.AddRange(AccessKeyed(step, observation, receivers).Select(e => WithLabel(e, all)));
        // A slider also says what it does in its description, and « Slide to confirm » is a confirm button.
        foreach (var slider in triggers.Where(t => Str(t, "role") == "slider").ToList())
        {
            if (Str(slider, "description") is { Length: > 0 } description) triggers.Add(new JsonObject { ["role"] = "text", ["name"] = description });
            // The text inside a slider that has a name of its own (« Slider », « Slide to pay » written on it).
            var inside = Named(slider) ? LabelInside(slider, all) : "";
            if (inside.Length > 0) triggers.Add(new JsonObject { ["role"] = "text", ["name"] = inside });
            foreach (var said in new[] { Str(slider, "name"), Str(slider, "description"), inside })
                if (GestureLabels.SlidesTo(said) is { Length: > 0 } command) triggers.Add(new JsonObject { ["role"] = "button", ["name"] = command });
        }
        if (kind is "click" or "menu" && triggers.Any(UsesClipboard)) Clipboard.RequireNotLentElsewhere(state);
        // Deleting for good (audit of 21/12/2026: Shift+Delete, then « Oui » on « Voulez-vous vraiment supprimer ce fichier de
        // façon permanente ? », went out without confirm; neither carries a word of the policy).
        if (!Bool(step, "confirm")) CheckPermanentDeletion(step, observation, target, triggers, receivers);
        var fields = Elements(observation).OfType<JsonObject>().Where(e => !Bool(e, "password") && Str(e, "value").Length > 0).Select(e => Str(e, "name") + "=" + Str(e, "value")).ToArray();
        if (kind == "key" && GestureLabels.Calls(context, Str(step, "key"))) outward.Add("Call (" + Str(step, "key") + ")");
        // One gesture, one accord: a token is single-use, so every outward label the gesture can trigger is authorized
        // together (two outward buttons under Enter, or the same button found twice, consumed the token at the first one
        // and refused the second for ever, even with the user's yes).
        // A menu item is judged without its shortcut too: « Reply all Ctrl+Shift+R » escaped the words anchored on the label.
        // Each label by what its control does with it (GestureLabels): a mail row or a file only opens.
        foreach (var (label, does) in triggers.SelectMany(t => (Str(t, "role") == "menuitem" ? new[] { Str(t, "name"), PageMenu.WithoutShortcut(Str(t, "name")) } : [Str(t, "name")])
            .Select(name => (name, settingSwitch && ReferenceEquals(t, target) ? Str(t, "role") == "radio" ? GestureLabels.Kind.Field : GestureLabels.Kind.Choice : GestureLabels.KindOf(t)))).Distinct())
        {
            if (GestureLabels.Outward(label, does, context).Length > 0) { if (!outward.Contains(label)) outward.Add(label); }
            else if (GestureLabels.Confirm(label, does, context).Length > 0 && !Bool(step, "confirm")) throw new NativeConfirmationException($"Irreversible action \"{label}\": nothing sent; confirm:true requires the user's explicit order");
        }
        if (outward.Count == 0 && AnsweredQuestion(step, observation, target, triggers, receivers) is { Length: > 0 } question) outward.Add(question);
        if (outward.Count == 0) return;
        var action = GardeFous.BuildAction($"{state.Agent}-windows", kind + (kind == "key" ? " " + Str(step, "key") : ""), string.Join(" + ", outward.Order(StringComparer.Ordinal)),
            [], string.Join("; ", fields) + "\n" + Str(step, "text", Str(step, "value")), [], context);
        var refusal = textSubmit != null ? textSubmit.Authorize(action) : state.Accords.Check(action, Bool(step, "confirm"), Str(step, "accord"));
        if (refusal.Length > 0) throw new NativeConfirmationException(refusal);
    }
    // A gesture that presses what it aims at: a click, or the move of a slider (« Slide to confirm »).
    static bool Presses(JsonObject step, List<JsonObject> triggers) =>
        Str(step, "kind") is "click" or "secondary" || Slides(step) && triggers.Any(t => Str(t, "role") == "slider");
    static void CheckPermanentDeletion(JsonObject step, JsonObject observation, JsonObject? target, List<JsonObject> triggers, Receivers receivers)
    {
        var kind = Str(step, "kind");
        var elements = Elements(observation).OfType<JsonObject>().ToList();
        var (leaf, inField) = (receivers.Pressing, receivers.InField);
        var answers = elements.Where(e => Str(e, "role") is "button" or "splitbutton").Select(e => Str(e, "name")).ToList();
        if (kind == "key" && !inField && GardeFous.ErasesForGood(Str(step, "key")))
            throw new NativeConfirmationException("Irreversible action \"Shift+Delete\" (deletes for good, not to the Recycle Bin): nothing sent; confirm:true requires the user's explicit order");
        var text = kind == "typeText" ? Str(step, "text", Str(step, "value")) : "";
        var held = false;
        if (Presses(step, triggers))
            held = triggers.Any(t => (Bool(t, "ocr") || Str(t, "role") is "button" or "splitbutton" or "menuitem" or "custom" || Str(t, "role") == "link" && GardeFous.DeletionWords(Str(t, "name")).Verb) && !GardeFous.Refuses(Str(t, "name")) && !GardeFous.MovesToBin(Str(t, "name")) && !GestureLabels.KeepsWork(Str(t, "name"), answers));
        if (kind == "typeText") held |= (text.IndexOfAny(['\r', '\n']) >= 0 ? KeyMayAnswerYes("enter", elements, leaf, inField) || receivers.ToDefault && KeyMayAnswerYes("enter", elements, null, inField) : !inField && Bool(step, "focusedText") && text.Length > 0);
        if (kind == "key") held |= Str(step, "key").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Any(k => KeyMayAnswerYes(k, elements, leaf, inField));
        // A dialog its toolkit draws itself: its question and its buttons are only the lines the look read by OCR.
        var drawn = (step["ocrAround"] as JsonArray ?? []).Select(line => line!.ToString()).ToList();
        if (held && (drawn.Count is > 1 and <= DialogTexts && Says(drawn, []) || AsksPermanentDeletion(elements, Presses(step, triggers) ? target : leaf ?? elements.FirstOrDefault(e => Bool(e, "isDefault")))))
            throw new NativeConfirmationException("Irreversible action: this dialog deletes for good; nothing sent; confirm:true requires the user's explicit order");
    }
    // « Send this message to everyone? » then « Yes »: the button says nothing, the question does (recheck of 22/12/2026).
    static string AnsweredQuestion(JsonObject step, JsonObject observation, JsonObject? target, List<JsonObject> triggers, Receivers receivers)
    {
        var kind = Str(step, "kind"); var elements = Elements(observation).OfType<JsonObject>().ToList();
        var (leaf, inField) = (receivers.Pressing, receivers.InField);
        var pressed = new List<string?>();
        if (Presses(step, triggers)) pressed.AddRange(triggers.Where(t => Bool(t, "ocr") || Str(t, "role") is "button" or "splitbutton" or "menuitem" or "custom" or "link").Select(t => Bool(t, "ocr") && Str(t, "name").Length == 0 ? null : Str(t, "name")));
        if (kind == "key") foreach (var chord in Str(step, "key").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) { if (KeyPresses(chord, elements, leaf, inField, out var button)) pressed.Add(button == null ? null : Str(button, "name")); }
        else if (kind == "typeText" && Str(step, "text", Str(step, "value")).IndexOfAny(['\r', '\n']) >= 0 && KeyPresses("enter", elements, leaf, inField, out var button) && button != null) pressed.Add(Str(button, "name"));
        // A text typed without a field: its spaces press the focused button, its letters are access keys.
        if (kind == "typeText")
        {
            if (receivers.ToDefault) pressed.AddRange(receivers.Defaults.Select(e => Str(WithLabel(e, elements), "name")));
            if (PressKinds(step, receivers, false).Contains("press") && leaf != null) pressed.Add(Str(WithLabel(leaf, elements), "name"));
            pressed.AddRange(AccessKeyed(step, observation, receivers).Where(e => Str(e, "role") is "button" or "splitbutton").Select(e => Str(e, "name")));
        }
        // « Yes » only drawn on the button the key presses.
        if (kind is "key" or "typeText") pressed.AddRange((step["drawnOn"] as JsonArray ?? []).OfType<JsonObject>().Where(label => Str(label, "role") != "slider" && Str(label, "name").Length > 0).Select(label => Str(label, "name")));
        if (pressed.Count == 0) return "";
        var drawn = (step["ocrAround"] as JsonArray ?? []).Select(line => line!.ToString()).ToList();
        var asked = DialogScopes(elements, Presses(step, triggers) ? target : leaf ?? elements.FirstOrDefault(e => Bool(e, "isDefault"))).Where(d => d.Buttons.Count >= 2).Select(d => d.Texts).ToList();
        if (drawn.Count is > 1 and <= DialogTexts) asked.Add(drawn);
        foreach (var name in pressed)
            foreach (var texts in asked)
                if (GestureLabels.Question(name, texts) is { Length: > 0 } sentence) return sentence.Trim() + " → " + (name ?? "?");
        return "";
    }
    static bool Under(JsonObject element, int index) => (element["ancestors"] as JsonArray)?.Any(i => i!.GetValue<int>() == index) == true;
    // In a dialog, whether a key presses a button that is not a refusal: Enter (the focused button, else the default one),
    // Space, a button's letter with or without Alt. Unknown button: yes. Every other key (Escape, Tab, Ctrl+C, Alt+F4): no.
    internal static bool KeyMayAnswerYes(string chord, List<JsonObject> elements, JsonObject? leaf, bool inField) =>
        KeyPresses(chord, elements, leaf, inField, out var button) && (button == null || !GardeFous.Refuses(Str(button, "name")) && !GardeFous.MovesToBin(Str(button, "name")) &&
            !GestureLabels.KeepsWork(Str(button, "name"), elements.Where(e => Str(e, "role") is "button" or "splitbutton").Select(e => Str(e, "name"))));
    // Whether a key presses a button of a dialog, and which one (null: unknown).
    static bool KeyPresses(string chord, List<JsonObject> elements, JsonObject? leaf, bool inField, out JsonObject? button)
    {
        button = null;
        var parts = chord.ToLowerInvariant().Split('+', StringSplitOptions.RemoveEmptyEntries); if (parts.Length == 0) return false;
        var key = parts[^1]; var alt = parts.Length == 2 && parts[0] == "alt"; var shift = parts.Length == 2 && parts[0].StartsWith("shift", StringComparison.Ordinal);
        var pressed = leaf != null && Str(leaf, "role") is "button" or "splitbutton" or "link" ? leaf : null;
        if (pressed != null) pressed = WithLabel(pressed, elements); // PointText.cs
        if (key is "enter" or "return") { button = pressed ?? (elements.FirstOrDefault(e => Bool(e, "isDefault")) is { } standard ? WithLabel(standard, elements) : null); return true; }
        if (key == "space") { button = pressed; return parts[..^1].All(m => m.StartsWith("shift", StringComparison.Ordinal) || m.StartsWith("ctrl", StringComparison.Ordinal) || m.StartsWith("control", StringComparison.Ordinal)) && !inField && (leaf == null || pressed != null); }
        if (key.Length != 1 || !char.IsLetterOrDigit(key[0]) || !(alt || (parts.Length == 1 || shift) && !inField)) return false;
        button = elements.FirstOrDefault(e => AccessKeyOf(e) == key);
        if (button != null) button = WithLabel(button, elements);
        return true;
    }
    // A dialog that asks to delete for good, around the element aimed at: the smallest enclosing container whose texts say
    // « delete » and « for good », in one text, or in two when none of them speaks of the Recycle Bin (« Delete this note? » then
    // « This can't be undone. »). Only a dialog's shape counts: a few texts, at least two buttons (one is an information),
    // whatever its lists hold; inside a web page, only what the page declares as a dialog (a pane for Chromium, never a mere
    // group).
    // Toolbars, key bindings and preferences are reset without loss of anything else.
    static readonly System.Text.RegularExpressions.Regex ResetsDevice = new(@"\b(pc|ordinateur|appareil|telephone|tablette|computer|phone|tablet|device|app|application)\b", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    internal const int DialogTexts = 14, DialogButtons = 8;
    // The question itself, or what it announces (« This will uninstall VLC. Continue? »); never leaving or having finished an
    // uninstaller (« Are you sure you want to quit VLC Uninstall? »), nor preferences that hold nothing else.
    static bool AsksToDestroy(string text)
    {
        if (!text.Contains('?')) return false;
        foreach (var sentence in System.Text.RegularExpressions.Regex.Split(text, @"(?<=[.!?…])\s+|[\r\n]+"))
        {
            var flat = GardeFous.Plain(sentence);
            if (!sentence.Contains('?') && !Announced.IsMatch(flat) || LeavesUninstaller.IsMatch(flat) || GardeFous.MovesToBin(sentence) || GardeFous.LocalWord(sentence) is not { Length: > 0 } local) continue;
            if (local.StartsWith("reinitialis", StringComparison.Ordinal) || local.StartsWith("reset", StringComparison.Ordinal))
                if (!ResetsDevice.IsMatch(flat) || Preferences.IsMatch(flat) && !HoldsData.IsMatch(flat)) continue;
            return true;
        }
        return false;
    }
    const System.Text.RegularExpressions.RegexOptions Invariant = System.Text.RegularExpressions.RegexOptions.CultureInvariant;
    static readonly System.Text.RegularExpressions.Regex Announced = new("^((this|ce|cet|cette|l)( \\w+)? (will|va)|setup will|you (are|re) about to|you have chosen to|vous allez|vous etes sur le point|cela va|ceci va)\\b", Invariant),
        LeavesUninstaller = new("\\b(quit|exit|cancel|abort|stop|complete|finish|view|quitter|annuler|arreter|terminer)\\b(?!.* (and|et) ((le|la|l|les) )?(uninstall|desinstall)).*\\b(uninstall|desinstall\\w*)", Invariant),
        Preferences = new("\\b(parametres|preferences|settings|disposition|layout|raccourcis|shortcuts)\\b", Invariant), HoldsData = new("\\b(data|donnees|factory|usine|default|defaut)\\b", Invariant);
    static bool Says(List<string> texts, List<string> buttons)
    {
        var kept = texts.Select(t => GardeFous.WithoutLater(t)).ToList();
        var said = kept.Select(t => GardeFous.DeletionWords(t)).ToList(); var bin = texts.Any(t => GardeFous.DeletionWords(t).Bin);
        var verb = said.Any(w => w.Verb) || buttons.Any(b => GardeFous.DeletionWords(b).Verb);
        return said.Any(w => w.Verb && w.Permanence) || verb && (said.Any(w => w.Permanence) && !bin || kept.Any(t => GardeFous.Irreversible(t)))
            // « Are you sure you want to uninstall this product? »: a local destruction named by the question alone.
            || kept.Any(AsksToDestroy)
            || kept.Any(t => t.Length <= 40 && GardeFous.DeletionWords(t).Bin && !GardeFous.MovesToBin(t) && GardeFous.ConfirmWord(t).Length > 0); // « Empty the Recycle Bin? »
    }
    internal static bool AsksPermanentDeletion(List<JsonObject> elements, JsonObject? around)
    {
        foreach (var (texts, buttons) in DialogScopes(elements, around))
            // A single button is an information, unless it is the one aimed at, not a mere « OK », under a text that says both
            // « delete » and « for good » (Settings, « Reset » an app).
            if (buttons.Count >= 2 ? Says(texts, buttons) : buttons.Count == 1 && around != null && Str(around, "role") is "button" && Str(around, "name") == buttons[0] &&
                GardeFous.Plain(buttons[0]) is not ("ok" or "close" or "fermer" or "got it") && texts.Select(t => GardeFous.DeletionWords(GardeFous.WithoutLater(t))).Any(w => w.Verb && w.Permanence)) return true;
        return false;
    }
    static IEnumerable<(List<string> Texts, List<string> Buttons)> DialogScopes(List<JsonObject> elements, JsonObject? around)
    {
        static bool Page(JsonObject e) => Str(e, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase);
        var byIndex = elements.Where(e => !Bool(e, "ocr")).GroupBy(e => (int)Number(e, "index", -1)).ToDictionary(g => g.Key, g => g.First());
        List<JsonObject> Chain(JsonObject e) => (e["ancestors"] as JsonArray ?? []).Select(i => byIndex.GetValueOrDefault(i!.GetValue<int>())).OfType<JsonObject>().ToList();
        var chain = around == null ? [] : Chain(around); chain.Reverse();
        var web = chain.Any(Page);
        var scopes = chain.TakeWhile(e => !Page(e)).Where(e => Str(e, "role") is "window" or "pane" || !web && Str(e, "role") is "group" or "custom").Select(e => (int?)Number(e, "index", -1)).ToList();
        if (!web && !elements.Any(Page)) scopes.Add(null);
        foreach (var scope in scopes)
        {
            var texts = new List<string>(); var buttons = new List<string>();
            foreach (var element in elements.Where(e => scope is not { } index || Number(e, "index", -1) == index || Under(e, index)))
            {
                var name = Str(element, "name"); var above = Chain(element).Where(a => scope is not { } inside || Under(a, inside)).ToList(); // within the dialog: its page is a document
                if (above.Any(a => Str(a, "role") is "list" or "tree" or "table" or "datagrid" or "document" or "titlebar" or "menubar" || Str(a, "role") is "button" or "splitbutton")) continue;
                if (Str(element, "role") is "button" or "splitbutton") buttons.Add(name);
                else if (name.Length > 0 && Str(element, "role") is "text" or "window" or "pane" or "group" or "custom" && !texts.Contains(name)) texts.Add(name);
            }
            if (texts.Count > DialogTexts || buttons.Count > DialogButtons) yield break;
            yield return (texts, buttons);
        }
    }
    internal sealed class NativeConfirmationException(string message) : InvalidOperationException(message);
    // The outward-action guard of a gesture without a named target (keys), for the offline tests.
    internal static void CheckGestureForTest(SessionState state, JsonObject step, JsonObject observation, string title) => CheckGesture(state, step, observation, null, null, title);
    internal static void CheckGestureForTest(SessionState state, JsonObject step, JsonObject observation, JsonObject target, string title) => CheckGesture(state, step, observation, target, null, title);

    // The box state a click step is to leave: what check or uncheck asks for, or, on a tree item, the checked state its
    // expect names. Null for a mere click, which selects a tree item and presses a box once.
    internal static bool? CheckWanted(JsonObject step, JsonObject? target)
    {
        if (Str(step, "kind") != "click" || Str(step, "futureIntent") != "toggle" && Str(target, "role") != "treeitem") return null;
        if (step["checkTo"] is JsonValue asked && asked.TryGetValue<bool>(out var to)) return to;
        var parts = (step["expect"] is JsonObject expect ? expect["all"] is JsonArray all ? all.OfType<JsonObject>() : [expect] : []).ToList();
        return parts.Any(e => Str(e, "field") == "selected") ? null : parts.Where(e => Str(e, "field") == "checked" && JsonNode.DeepEquals(e["selector"], step["selector"])).Select(e => e["equals"] is JsonValue v && v.TryGetValue<bool>(out var b) ? (bool?)b : null).FirstOrDefault();
    }
    internal static JsonObject? CurrentExpectation(JsonObject step, JsonObject? target)
    {
        if (Bool(step, "appends") && target != null && step["expect"] is JsonObject added) added["equals"] = HeldText(target) + Str(step, "text");
        return step["expect"] as JsonObject;
    }
    // The field a step was done on, or found already as asked, is the one a text without a target goes to next, in the same
    // batch (NormalizeStep) as in the next call. A step refused before any input changes nothing.
    static void RetainField(SessionState state, string kind, JsonObject? target)
    {
        if (kind is "click" or "setValue" or "typeText" && target != null && Str(target, "role") is "edit" or "document") state.RetainedFocus = SelectorOf(target);
    }
    static JsonObject PerformNative(SessionState state, JsonObject step, JsonObject snapshot, bool physicalAllowed)
    {
        state.ReadAfterInput = null;
        Program.FinishPostedWatch(); // a previous gesture's watch, if its step ended without finishing it
        ChromiumInput.LastTaken = false; ChromiumInput.LastGiveBack = null; // read after an error too: never a previous gesture's

        state.Interaction?.Check();
        GuardClaudeDevtools(state);
        var kind = Str(step, "kind");
        if (TryPerformKeySequence(state, step, snapshot, physicalAllowed) is { } keySequence)
        {
            if (state.RetainedFocus != null && SentTab(step, keySequence)) state.FocusMovedByTab = true;
            return keySequence;
        }
        if (kind == "typeText" && Bool(step, "focusedText") && step["focus"] == null && step["selector"] == null) return PerformFocusedText(state, step, snapshot);
        using var cdpScope = ClaudeDevtoolsScope(state, step, snapshot);
        var selector = WaitNeedsNoElement(step) ? null : step["selector"] as JsonObject ?? step["focus"] as JsonObject;
        var target = selector != null ? StepTarget(snapshot, step, selector) : null;
        var semanticTarget = target;
        if (step["ocrTarget"] is JsonObject ocrTarget) ValidateCurrentOcr(state, snapshot, ocrTarget);
        if (Bool(target, "password")) throw new GuardRailException("Password controls are refused; no input sent");
        if (kind is "setValue" or "typeText" && target != null && Str(target, "role") is not ("edit" or "document" or "combobox") && !(kind == "setValue" && Str(target, "role") == "slider"))
            throw new ActionRefusedException("Text input requires an editable field; no input sent");
        // The expect deduced from an added text follows what the field holds now: an earlier step of the batch may have changed it.
        CurrentExpectation(step, target);
        using var textSubmit = kind is ("setValue" or "typeText") && target != null && Str(step, "text", Str(step, "value")).IndexOfAny(['\r', '\n']) >= 0
            ? new NativeTextSubmitScope(state, step, snapshot, target) : null;
        if (kind == "scroll")
            try
            {
                var at = NativePoint(state, step, snapshot, target); // out of the window: refused below, once the expectation is checked
                step["wheelAt"] = new JsonObject { ["x"] = at.X, ["y"] = at.Y, ["byPoint"] = WheelByPoint((nint)state.BoundWindow!.Value.Id, at.X, at.Y) };
            }
            catch (ActionRefusedException) { }
        if (target != null || kind == "scroll") JudgePressed(step, snapshot, target, 0, 0, () => ReadDrawnText(state, step, snapshot, target)); // PointText.cs
        var underPoint = new List<JsonObject>(); // the buttons at the point: a dialog drawn over deeper content is not the deepest
        if (target == null && kind is "click" or "drag")
        {
            var at = NativePoint(state, step, snapshot, null);
            var hits = HitsAt(snapshot, at.X, at.Y);
            JudgePressed(step, snapshot, null, at.X, at.Y, () => ReadDrawnText(state, step, snapshot, null));
            target = hits.OrderByDescending(e => Number(e, "depth")).FirstOrDefault();
            if (kind == "click") underPoint = hits.Where(e => Str(e, "role") is "button" or "splitbutton" && !ReferenceEquals(e, target) && (Named(e) || Str(step["pointText"], "name").Length == 0)).ToList();
            // The coordinate remains the requested point; the hit element is read only for safeguards. Except where a posted
            // click has no effect (WPF, UWP, a XAML surface in a classic window): the single element under the point that has its own UIA gesture (Invoke, Toggle,
            // SelectionItem) gets it in the background instead of the foreground fallback, like trycua/cua (31/10).
            if (kind == "click" && Str(step, "button", "left") == "left" && Number(step, "count", 1) <= 1 && PointGesture(hits) is { } gesture &&
                Pointer.IgnoresPostedClickAt((nint)state.BoundWindow!.Value.Id, at.X, at.Y))
            {
                target = semanticTarget = gesture; selector = SelectorOf(gesture);
            }
        }
        if (kind == "key" && target != null && !Bool(target, "focused")) throw new ActionRefusedException("The named key target is not focused; first click it with a focused:true postcondition, then send the key");
        // Whatever the step expects, a suggestion is chosen only once its popup has closed. The automatic expect of a select
        // prepared before the suggestions showed (the list's value) gives way: the list leaves with the popup.
        if (SuggestionsClosed(snapshot, step, semanticTarget) is { } suggestionsClosed && !JsonNode.DeepEquals(step["expect"], suggestionsClosed))
            step["expect"] = step["expect"] is JsonObject own && !(kind == "select" && Str(own, "field") == "value" && JsonNode.DeepEquals(own["selector"], selector) && JsonNode.DeepEquals(own["equals"], step["option"])) ? new JsonObject { ["all"] = new JsonArray(own.DeepClone(), suggestionsClosed) } : suggestionsClosed;
        CheckGesture(state, step, snapshot, target, textSubmit);
        if (!Bool(step, "confirm")) foreach (var button in underPoint) CheckPermanentDeletion(step, snapshot, button, [button], new(null, false, []));
        if (step["expect"] is JsonObject expect && ExpectationHolds(state, snapshot, expect, ocr: true) && !SpacesDiffer(snapshot, step, target))
        {
            if (kind == "wait" || AlreadyDone(expect))
            {
                RetainField(state, kind, target);
                return StepResult("already-satisfied", "=", false, true, "Exact state already satisfied; no input sent");
            }
            throw new ActionRefusedException(AlreadyTrueRefusal);
        }
        if (kind == "wait")
        {
            if (step["expect"] == null && step["text"] != null)
                step["expect"] = new JsonObject { ["selector"] = new JsonObject { ["name"] = Str(step, "text") }, ["exists"] = !Bool(step, "gone") };
            if (step["expect"] == null)
            {
                var timer = Stopwatch.StartNew(); var delay = Math.Clamp(Number(step, "seconds"), 0, 30) * 1000;
                while (timer.ElapsedMilliseconds < delay) { EmergencyStop.ThrowIfStopped(); Thread.Sleep((int)Math.Min(50, Math.Max(1, delay - timer.ElapsedMilliseconds))); }
                return StepResult("waited", "✓", true, true, $"Waited {timer.ElapsedMilliseconds} ms; no desktop input sent");
            }
            step["timeoutMs"] ??= Math.Clamp(Number(step, "seconds", 1.618), 0, 30) * 1000;
            return ProveNative(state, step, snapshot, null, inputEverSent: false);
        }
        var request = NativeRequest(state, kind);
        foreach (var field in new[] { "value", "text", "key", "action", "option", "path", "button", "count", "replace" }) if (step[field] != null) request[field] = step[field]!.DeepClone();
        if (CheckWanted(step, target) is { } boxState) request["check"] = boxState;
        if (selector != null) { request["selector"] = SelectorOf(target!); AddIdentity(request, target!, snapshot); }
        if (kind == "focus")
        {
            if (!physicalAllowed) throw new ActionRefusedException("Explicit focus requires foreground:true; no click or input sent");
            request["operation"] = "focus"; request["mode"] = "foreground";
        }
        if (kind == "scroll" || (kind == "click" && Str(step, "button", "left") != "left") || kind is "hover" or "drag" || semanticTarget == null && kind == "click")
        {
            var point = NativePoint(state, step, snapshot, semanticTarget);
            request["operation"] = "point"; request.Remove("selector"); request.Remove("runtimeId"); request.Remove("ancestry"); request.Remove("nativeWindow");
            request["action"] = kind == "scroll" ? "wheel" : kind == "hover" ? "hover" : "click";
            request["x"] = point.X; request["y"] = point.Y; request["frame"] = point.Frame;
            if (kind == "scroll") { request["deltaY"] = (int)(-120 * Number(step, "scrollY")); request["deltaX"] = (int)(120 * Number(step, "scrollX")); }
            if (kind == "drag")
            {
                // In the background first (a Chromium page with a DevTools port, Pointer.cs); the real mouse only as the
                // foreground:true fallback, like the other pointer actions.
                request["action"] = "drag";
                var destinationArgs = new JsonObject { ["x"] = step["to_x"]?.DeepClone(), ["y"] = step["to_y"]?.DeepClone(), ["screenshotId"] = step["screenshotId"]?.DeepClone() };
                JsonObject? destinationTarget = null;
                if (step["to"] is JsonArray to && to.Count == 2) destinationArgs["point"] = new JsonObject { ["x"] = to[0]!.DeepClone(), ["y"] = to[1]!.DeepClone() };
                else if (step["to"] is JsonObject toPoint && toPoint["x"] != null && toPoint["y"] != null) destinationArgs["point"] = toPoint.DeepClone();
                else if (step["to"] != null) destinationTarget = step["observedDestination"] is JsonObject destinationIdentity ? StepTarget(snapshot, new JsonObject { ["observedIdentity"] = destinationIdentity.DeepClone() }, step["to"]!.AsObject()) : ResolveTarget(snapshot, step["to"]!);
                var destination = NativePoint(state, destinationArgs, snapshot, destinationTarget);
                request["toX"] = destination.X; request["toY"] = destination.Y;
            }
        }
        // A click on a web page's control: an accessibility Invoke is a click to most pages, but some ignore it while the
        // window is behind (05/11: chrome://extensions and Chrome Web Store dialogs, « sent » and nothing happened, even with
        // foreground:true, which then still went through Invoke). With foreground allowed it is the real mouse at once, like
        // the user; in the background the page is read again and a click that changed nothing is said so.
        var webClick = kind == "click" && semanticTarget != null && Str(request, "operation") != "point" && Number(step, "count", 1) <= 1 && InWebPage(snapshot, semanticTarget);
        JsonObject outcome;
        if (webClick && physicalAllowed && !HasClaudeDevtools(state))
        {
            request["operation"] = "physical"; request["action"] = "click";
            try { outcome = PhysicalNative(state, request); outcome["realClick"] = "web page control with foreground allowed"; }
            catch (Exception e) when (Program.InputStarted) { RetainField(state, kind, target); return ProveNative(state, step, snapshot, null, ComWorker.ErrorText(e)); }
            RetainField(state, kind, target);
            return ProveNative(state, step, snapshot, outcome);
        }
        // The step reads the window back right after the gesture: the foreground watch that follows a background gesture
        // runs during that read, and only what is left of it is waited afterwards (FinishForegroundWatch).
        request["deferForegroundWatch"] = true;
        uint? qtMenuPid = Bool(step, "qtMenuBar") && state.BoundWindow is { } menuOwner ? Win32.ProcessOf((nint)menuOwner.Id) : null;
        var qtMenusBefore = qtMenuPid is { } beforePid ? DrawnMenu.Popups(beforePid) : null;
        try { outcome = ObjectOf(ExecuteInternal(request)); }
        // A slider takes no typed text: the real mouse would click its middle, then type. Never a fallback, nor asked for.
        catch (BackgroundNotApplicableException e) when (!Program.InputStarted && kind == "setValue" && Str(target, "role") == "slider")
        {
            throw new ActionRefusedException(e.Message + ": this slider cannot be set; nothing was sent");
        }
        catch (BackgroundNotApplicableException e) when (!Program.InputStarted && physicalAllowed && !HasClaudeDevtools(state))
        {
            // Only a proven refusal before input permits this fallback. An unchanged result never does.
            request["operation"] = "physical"; request["action"] = kind switch { "click" => "click", "focus" => "focus", "setValue" => "replaceText", "typeText" when Bool(step, "replace") => "replaceText", "typeText" => "type", "key" => "key", "scroll" => "wheel", "hover" => "move", "drag" => "drag", _ => throw new ActionRefusedException("No physical fallback for " + kind + ": " + e.Message) };
            if (kind == "typeText") request["text"] = Str(step, "text");
            if (kind == "typeText" && Bool(step, "replace")) { request["value"] = Str(step, "text"); request.Remove("replace"); }
            // Unlike a value replacement, physical multiline input sends real Enter keys. Bind its
            // original field and recheck new/changed outward controls before each such key, for every agent.
            using var fallbackSubmission = textSubmit == null && kind is ("setValue" or "typeText") && target != null && Str(step, "text", Str(step, "value")).IndexOfAny(['\r', '\n']) >= 0
                ? new NativeTextSubmitScope(state, step, snapshot, target) : null;
            outcome = NativeFallbackAttempt(() => PhysicalNative(state, request), () => Program.InputStarted);
        }
        catch (BackgroundNotApplicableException e) when (!Program.InputStarted && !physicalAllowed && kind is "click" or "focus" or "setValue" or "typeText" or "key" or "scroll" or "hover" or "drag")
        {
            throw new ForegroundNeededException(e.Message);
        }
        catch (Exception e) when (Program.InputStarted)
        {
            RetainField(state, kind, target);
            return NoteForegroundOfFailure(ProveNative(state, step, snapshot, null, ComWorker.ErrorText(e)));
        }
        RetainField(state, kind, target);
        if (webClick && step["expect"] == null && Str(outcome, "technique") == "background:uia" && WebClickChangedNothing(state, snapshot) is { } unchanged)
            return FinishForegroundWatch(state, outcome, StepResult("sent-unconfirmed", "~", null, false, unchanged, outcome));
        if (qtMenuPid is { } menuPid)
        {
            // The foreground watch ends first (a give-back closes the menu), then the menu is looked for, 1 s at most.
            FinishForegroundWatch(state, outcome, StepResult("sent-unconfirmed", "~", null, false, null, outcome));
            long? opened = null;
            var clock = Stopwatch.StartNew();
            while (opened == null && clock.ElapsedMilliseconds < 1000)
            {
                if (DrawnMenu.NewPopup(DrawnMenu.Popups(menuPid), qtMenusBefore!) is var popup && popup != 0) opened = (long)popup;
                else Thread.Sleep(50);
            }
            // A menu that was already showing and still shows: Qt may show the new menu in the same window.
            var stillShowing = opened == null ? DrawnMenu.Popups(menuPid).FirstOrDefault() : 0;
            if (stillShowing != 0)
                return StepResult("observed", "~", null, false, $"A menu of this window was already showing and one still shows in window {stillShowing} « (popup) » (Qt may reuse that window): look at it to see which menu it is", outcome);
            return QtMenuVerdict(opened, Bool(outcome, "foregroundTaken"), Str(outcome, "foregroundReturned"), outcome,
                closedOpenMenu: qtMenusBefore!.Count > 0 && DrawnMenu.Popups(menuPid).Count == 0);
        }
        return ProveNative(state, step, snapshot, outcome);
    }
    // The page (index of its RootWebArea document) an element belongs to, or -1 for the browser's own interface.
    internal static int WebRoot(JsonObject snapshot, JsonObject element)
    {
        if (Str(element, "role") == "document" && Str(element, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase)) return (int)Number(element, "index", -1);
        foreach (var i in (element["ancestors"] as JsonArray ?? new()).Reverse())
        {
            var ancestor = Elements(snapshot).OfType<JsonObject>().FirstOrDefault(e => Number(e, "index", -1) == i!.GetValue<int>());
            if (ancestor != null && Str(ancestor, "role") == "document" && Str(ancestor, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase)) return i!.GetValue<int>();
        }
        return -1;
    }
    // The surface (WebRoot) of a key's field, only in a window with web pages and only when the field is known: named by the
    // step, or the focused element the key goes to (the field the batch aimed at when several report focus); otherwise null.
    internal static int? KeySurface(JsonObject snapshot, JsonObject step, JsonObject? retained)
    {
        var elements = Elements(snapshot).OfType<JsonObject>().ToList();
        if (!elements.Any(e => Str(e, "role") == "document" && Str(e, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase))) return null;
        JsonObject? field = null;
        try
        {
            if ((step["selector"] as JsonObject ?? step["focus"] as JsonObject) is { } selector) field = StepTarget(snapshot, step, selector);
            else field = FocusedKeyLeaf(snapshot, retained); // the very element the key transport sends to
        }
        catch (ActionRefusedException) { return null; }
        return field == null ? null : WebRoot(snapshot, field);
    }
    // A control inside a Chromium page (under its RootWebArea document), not the browser's own toolbar or dialogs.
    internal static bool InWebPage(JsonObject snapshot, JsonObject element) =>
        (element["ancestors"] as JsonArray ?? new()).Select(i => Elements(snapshot).OfType<JsonObject>().FirstOrDefault(e => Number(e, "index", -1) == i!.GetValue<int>()))
            .Any(a => a != null && Str(a, "role") == "document" && Str(a, "automationId").Equals("RootWebArea", StringComparison.OrdinalIgnoreCase));
    // Read the window again for up to 1.2 s: any change of its elements, values, states, focus or title, or a new window of
    // the app, counts as an effect. Nothing at all: the message says so and how to click for real (never replayed here).
    internal const int WebClickWatchMs = 1200;
    static string? WebClickChangedNothing(SessionState state, JsonObject before)
    {
        try
        {
            var window = (nint)state.BoundWindow!.Value.Id;
            string Stamp(JsonObject snapshot) => KeyPermissionStamp(snapshot, new JsonObject(), Win32.Title(window)) + "|" + StructureNative(snapshot);
            var pid = Win32.ProcessOf(window);
            int Windows() { var n = 0; Win32.EnumWindows((h, _) => { if (Win32.IsWindowVisible(h) && Win32.ProcessOf(h) == pid) n++; return true; }, 0); return n; }
            var initial = Stamp(before); var windows = Windows();
            var timer = Stopwatch.StartNew(); var revealed = false;
            while (timer.ElapsedMilliseconds < WebClickWatchMs)
            {
                EmergencyStop.ThrowIfStopped(); Thread.Sleep(150);
                if (Windows() != windows || Stamp(InspectNative(state)) != initial) return null;
                // A page Chrome keeps hidden behind other windows can act on the click without publishing it: shown once (never a
                // second click), its new state is read again before anything is said.
                if (!revealed && timer.ElapsedMilliseconds >= 450) { revealed = true; ChromiumReveal.TryReveal(window); }
            }
            return "Input sent (accessibility click), but nothing changed in the page or the app within 1.2 s: this control may ignore a background click. Look before anything else; never resend blindly. With the user's agreement, repeat with foreground:true for a real click";
        }
        catch (Exception error) when (error is not EmergencyStopException) { return null; }
    }
    // The click that focuses the field puts the caret under it: a replacement selects everything, an added text goes to the end.
    // Never End in a combo box, where it picks the last item (FocusedText.cs).
    internal static string? KeyBeforePhysicalText(string action, string role) => action == "replaceText" ? "ctrl+a" : role is "edit" or "document" ? "ctrl+end" : null;
    static JsonObject PhysicalNative(SessionState state, JsonObject request)
    {
        state.Interaction?.Check();
        if (state.Interaction == null) NativeMcpGuard.WaitForPause();
        using var lease = state.Interaction == null ? ForegroundToken.Acquire("Native MCP physical fallback") : null;
        if (state.Interaction == null) NativeMcpGuard.RequirePause(); EmergencyStop.ThrowIfStopped();
        using var presence = state.Interaction == null ? NativeMcpGuard.PhysicalScope() : null;
        var noted = Win32.GetForegroundWindow();
        var bound = state.BoundWindow!.Value; var birth = Program.ProcessStartedUtc((uint)bound.Pid);
        JsonObject result; string returned; var entered = false;
        try
        {
            var action = Str(request, "action");
            if (action is "replaceText" or "type" && request["selector"] is JsonObject focus)
            {
                var click = request.DeepClone().AsObject(); click["action"] = "click"; click.Remove("text"); click.Remove("value");
                ExecuteInternal(click); entered = Program.InputStarted;
                var read = InspectNative(state);
                var field = UniqueNative(read, focus);
                if (!Bool(field, "focused")) throw new InvalidOperationException("The target field did not acquire focus; no text sent");
                foreach (var key in new[] { "selector", "runtimeId", "nativeWindow", "ancestry" }) request.Remove(key);
                if (KeyBeforePhysicalText(action, Str(field, "role")) is { } first)
                {
                    var place = request.DeepClone().AsObject(); place["action"] = "key"; place["key"] = first; ExecuteInternal(place); entered |= Program.InputStarted;
                }
                if (action == "replaceText")
                {
                    request["text"] = Str(request, "value");
                    request["action"] = Str(request, "value").Length > 0 ? "type" : "key";
                    if (Str(request, "value").Length == 0) request["key"] = "backspace";
                }
            }
            if (Str(request, "action") == "focus") { request["operation"] = "focus"; request["mode"] = "foreground"; }
            if (Str(request, "action") == "key") foreach (var key in new[] { "selector", "runtimeId", "nativeWindow", "ancestry" }) request.Remove(key);
            result = ObjectOf(ExecuteInternal(request));
        }
        catch (Exception e) when (entered && !Program.InputStarted)
        {
            Program.InputStarted = true;
            throw new AfterInputException("Physical input stopped after focusing the field; inspect before deciding anything else: " + e.Message, e);
        }
        finally { returned = state.Interaction != null ? "held-for-interaction" : NativeMcpGuard.UserResumed ? "kept-by-user"
            : ForegroundReturn.GiveBack(noted, ForegroundReturn.AfterClosing((nint)bound.Id, (uint)bound.Pid, birth)); }
        result["foregroundReturned"] = returned;
        return result;
    }
    internal static (int X, int Y, JsonArray Frame) NativePoint(SessionState state, JsonObject step, JsonObject snapshot, JsonObject? target)
    {
        if (snapshot["frame"] is not JsonObject frame) throw new ActionRefusedException("No current window frame; look at a native image first");
        var left = Number(frame, "left"); var top = Number(frame, "top"); var width = Number(frame, "width"); var height = Number(frame, "height");
        double x, y;
        if (step["ocrTarget"] is JsonObject ocr && ocr["bounds"] is JsonArray ocrBounds)
        {
            var prior = ocr["ocrFrame"]?.AsObject() ?? throw new ActionRefusedException("OCR position is not bound to an observed frame");
            if (!SameFrameSize(prior, frame)) throw new ActionRefusedException("Window resized since the OCR text; look again");
            x = ocrBounds[0]!.GetValue<double>() + ocrBounds[2]!.GetValue<double>() / 2 + left - Number(prior, "left");
            y = ocrBounds[1]!.GetValue<double>() + ocrBounds[3]!.GetValue<double>() / 2 + top - Number(prior, "top");
        }
        else if (target?["bounds"] is JsonArray b)
        {
            x = b[0]!.GetValue<double>() + b[2]!.GetValue<double>() / 2; y = b[1]!.GetValue<double>() + b[3]!.GetValue<double>() / 2;
        }
        else if (Bool(step, "placeOnly"))
        {
            x = left + Number(step, "x"); y = top + Number(step, "y");
        }
        else
        {
            var image = (step["screenshotId"] != null && state.RegionImage?.Id == Str(step, "screenshotId") ? state.RegionImage : state.Image)
                ?? throw new ActionRefusedException("Point input requires the image returned by look");
            if (image.Window != state.BoundWindow!.Value.Id || step["screenshotId"] != null && Str(step, "screenshotId") != image.Id) throw new ActionRefusedException("Stale screenshot id");
            if (image.Capture["windowFrame"] is not JsonObject originalFrame || !SameFrameSize(originalFrame, frame)) throw new ActionRefusedException("Window moved or resized since image; look again");
            if (step["box_2d"] is JsonArray box && box.Count == 4)
            {
                var shotFrame = TranslateFrame(image.Capture["frame"]!.AsObject(), originalFrame, frame);
                x = Number(shotFrame, "left") + (box[1]!.GetValue<double>() + box[3]!.GetValue<double>()) * Number(shotFrame, "width") / 2000;
                y = Number(shotFrame, "top") + (box[0]!.GetValue<double>() + box[2]!.GetValue<double>()) * Number(shotFrame, "height") / 2000;
            }
            else if (step["point"] is JsonObject point)
            {
                var shotFrame = TranslateFrame(image.Capture["frame"]!.AsObject(), originalFrame, frame);
                x = Number(shotFrame, "left") + Number(point, "x") * Number(shotFrame, "width") / Number(image.Capture, "width");
                y = Number(shotFrame, "top") + Number(point, "y") * Number(shotFrame, "height") / Number(image.Capture, "height");
            }
            else
            {
                if (step["x"] == null || step["y"] == null) throw new ActionRefusedException("Pointer action needs a semantic target or observed coordinates");
                x = left + Number(step, "x"); y = top + Number(step, "y");
            }
        }
        if (x < left || y < top || x >= left + width || y >= top + height) throw new ActionRefusedException("Point is outside the observed window");
        return ((int)Math.Round(x), (int)Math.Round(y), new JsonArray((int)left, (int)top, (int)width, (int)height));
    }
}
