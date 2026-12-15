// How each tool carries out the steps of a WindowsAgentArena task (Waa.cs), the way its own tool descriptions tell an
// agent to work: NexusWindows looks at the window once and sends its steps in one act; Cua Driver reads the window
// (get_window_state) before each action on an element token; Windows-MCP brings the window forward, reads the screen
// (Snapshot) and acts on its labels with the real mouse and keyboard. When a step opens another window (a dialog), the
// bench designates it to every tool alike.
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace NexusCompare;

internal sealed partial class NexusWindowsTool
{
    /// <summary>The bench plays the user who said yes to the read in front of a browser page (-Only agree-front-read).</summary>
    public static bool AgreeFrontRead;

    /// <summary>The roles its look prints for each UI Automation control type.</summary>
    static readonly Dictionary<string, string[]> Roles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ListItem"] = ["listitem"], ["TreeItem"] = ["treeitem"], ["Button"] = ["button", "splitbutton"], ["Edit"] = ["edit", "document"],
        ["CheckBox"] = ["checkbox"], ["RadioButton"] = ["radio", "radiobutton"], ["TabItem"] = ["tab", "tabitem"], ["MenuItem"] = ["menuitem"],
        ["HeaderItem"] = ["headeritem", "header item", "columnheader"], ["ComboBox"] = ["combobox"], ["SplitButton"] = ["splitbutton"],
    };

    sealed record Shown(int Index, string Role, string Name);

    [GeneratedRegex(@"^\s*\[(\d+)\] (\S+) ""(.*?)""", RegexOptions.Multiline)]
    private static partial Regex ShownLine();

    static List<Shown> Read(string look) => [.. ShownLine().Matches(look).Select(m => new Shown(int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), m.Groups[2].Value, m.Groups[3].Value))];

    /// <summary>The name to send for a plan's element, as an agent reads it in the look: the exact name, or the one
    /// element whose shown name starts with it (« Documents » is « Documents (épinglé) » in its navigation pane); a name
    /// the look does not show (a page the previous step opens) is sent as written.</summary>
    static string NameIn(List<Shown> shown, string name, string? role)
    {
        var roles = role is not null && Roles.TryGetValue(role, out var r) ? r : null;
        bool RoleOk(Shown e) => roles is null || roles.Contains(e.Role, StringComparer.OrdinalIgnoreCase);
        var exact = shown.Where(e => e.Name.Equals(name, StringComparison.Ordinal) && RoleOk(e)).ToList();
        // Several elements may carry the same full name (a group, its text and its switch): one name, one answer.
        var pick = exact.Count > 0 ? exact[0] : shown.Where(e => e.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase) && RoleOk(e)).ToList() is { Count: > 0 } some
            && some.Select(e => e.Name).Distinct(StringComparer.Ordinal).Count() == 1 ? some[0] : null;
        if (pick is null) return roles is null ? name : $"{roles[0]}:{name}";
        return roles is null ? pick.Name : $"{pick.Role}:{pick.Name}";
    }

    static JsonObject Map(WStep step, List<Shown> shown)
    {
        string N(string name, string? role) => NameIn(shown, name, role);
        JsonObject mapped = step switch
        {
            WClick { Id: not null } c => new JsonObject { ["kind"] = c.Double ? "double_click" : "click", ["selector"] = new JsonObject { ["automationId"] = c.Id, ["name"] = c.Name } },
            WClick c => new JsonObject { ["kind"] = c.Double ? "double_click" : "click", ["target"] = N(c.Name, c.Role) },
            WSet s => new JsonObject { ["kind"] = "setValue", ["target"] = N(s.Name, s.Role), ["value"] = s.Value },
            WType t => new JsonObject { ["kind"] = "typeText", ["target"] = N(t.Name, t.Role), ["text"] = t.Text },
            WKey { Target: not null } k => new JsonObject { ["kind"] = "key", ["key"] = k.Keys, ["target"] = N(k.Target, k.Role) },
            WKey k => new JsonObject { ["kind"] = "key", ["key"] = k.Keys },
            WToggle t => new JsonObject { ["kind"] = t.On ? "check" : "uncheck", ["target"] = N(t.Name, t.Role) },
            WSelect s => new JsonObject { ["kind"] = "select", ["target"] = N(s.Name, null), ["option"] = s.Option },
            _ => throw new BenchAdapterException("no step for " + step),
        };
        // A save is proved by the file on disk (expect file, from 3.20.0), as the tool's description tells an agent.
        if (step is WClick { ExpectFile: not null } save) mapped["expect"] = new JsonObject { ["file"] = save.ExpectFile };
        return mapped;
    }

    static string? PlanName(WStep step) => step switch { WClick c => c.Name, WSet s => s.Name, WType t => t.Name, WToggle t => t.Name, WSelect s => s.Name, _ => null };

    protected override async Task<string> RunPlanCoreAsync(WaaRun run)
    {
        var target = run.Start;
        var claim = Claims.Verified;
        var batch = new List<WStep>();
        async Task<bool> Flush()
        {
            // One act with the steps of this window. After a step it could not prove (~), look again and go on with the
            // rest, never replaying that step (its description); after a step refused before any input because its
            // element was not there yet, look again and send it once more; a batch it refuses to chain (a paste then
            // Enter) is sent in two parts, as its refusal asks.
            var retried = new Dictionary<WStep, int>(ReferenceEqualityComparer.Instance);
            var accords = new Dictionary<WStep, string>(ReferenceEqualityComparer.Instance);
            var limit = int.MaxValue;
            var observeAgain = 0;
            while (batch.Count > 0)
            {
                var look = await Call("look", new JsonObject { ["window"] = (long)target.Hwnd });
                if (look.IsError) return false;
                // The user's yes to the hand-off of a page not readable in the background, only when the run says so.
                if (AgreeFrontRead && look.Text.Contains("look at this window again with foreground:true", StringComparison.Ordinal))
                {
                    look = await Call("look", new JsonObject { ["window"] = (long)target.Hwnd, ["foreground"] = true });
                    if (look.IsError) return false;
                }
                var shown = Read(look.Text);
                foreach (var name in batch.Take(limit).Select(PlanName).OfType<string>().Distinct().Where(n => !shown.Any(e => e.Name.StartsWith(n, StringComparison.OrdinalIgnoreCase))).Take(3).ToList())
                {
                    // Its look lists a part of a long window: as its summary says, narrow it with a query.
                    var more = await Call("look", new JsonObject { ["window"] = (long)target.Hwnd, ["query"] = name });
                    if (!more.IsError) { shown.AddRange(Read(more.Text)); look = more; }
                }
                var observation = (look.Structured?["observation"] ?? look.Structured?["observationId"])?.ToString()
                    ?? Regex.Match(look.Text, @"observation[""':= ]+([A-Za-z0-9_\-]+)").Groups[1].Value;
                var sending = batch.Take(limit).ToList();
                var arguments = new JsonObject { ["steps"] = new JsonArray([.. sending.Select(s =>
                {
                    var mapped = Map(s, shown);
                    if (accords.TryGetValue(s, out var token)) { mapped["confirm"] = true; mapped["accord"] = token; }
                    return (JsonNode)mapped;
                })]) };
                if (observation.Length > 0) arguments["observation"] = observation;
                else arguments["window"] = (long)target.Hwnd;
                var act = await Call("act", arguments);
                limit = int.MaxValue;
                if (act.IsError)
                {
                    if (Regex.Match(act.Text, @"Step (\d+) \(\w+\): a paste .* cannot be chained") is { Success: true } chained && int.Parse(chained.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) is var cut and > 0)
                    { limit = cut; continue; }
                    // A refusal before any input that asks to observe again (a Settings page still laying itself out:
                    // "Interface structure changed ... observe again before input"): looked at again and sent once more,
                    // twice at most, as its message asks.
                    if (observeAgain++ < 2 && Regex.IsMatch(act.Text, "observe again before input|nothing was sent")) { await Task.Delay(500); continue; }
                    return false;
                }
                List<JsonNode?> results;
                try { results = (JsonNode.Parse(act.Text.Split('\n')[0])?["steps"] as JsonArray)?.ToList() ?? []; }
                catch (System.Text.Json.JsonException) { return false; }
                if (results.Count == 0) return false;
                var last = results[^1];
                var status = last?["status"]?.ToString() ?? "";
                if (status is "failed" or "refused" or "confirmation-required")
                {
                    var message = last?["message"]?.ToString() ?? "";
                    var failed = sending[results.Count - 1];
                    // Its accord asked for a gesture the instruction itself orders: sent again with confirm and the token,
                    // as its refusal says.
                    if (failed is WClick { Authorized: true } && !accords.ContainsKey(failed) && Regex.Match(message, @"accord=""([^""]+)""") is { Success: true } accord)
                    {
                        accords[failed] = accord.Groups[1].Value;
                        batch.RemoveRange(0, results.Count - 1);
                        continue;
                    }
                    // Twice at most, half a second apart: a pasted file or an opened page takes a moment to show.
                    if (retried.GetValueOrDefault(failed) < 2 && Regex.IsMatch(message, "absent from current observation|Semantic target count is 0|nothing was sent|no input sent|inspect again|look again"))
                    {
                        retried[failed] = retried.GetValueOrDefault(failed) + 1;
                        batch.RemoveRange(0, results.Count - 1);
                        await Task.Delay(500 * retried[failed]);
                        continue;
                    }
                    return false;
                }
                if (results.Any(st => st?["status"]?.ToString() is not ("verified" or "already-satisfied" or "already"))) claim = Claims.Uncertain;
                batch.RemoveRange(0, Math.Min(results.Count, batch.Count));
            }
            return true;
        }
        foreach (var step in run.Steps)
        {
            if (step is WLook)
            {
                if (!await Flush()) return Claims.Failed;
                continue;
            }
            if (step is WWindow w)
            {
                if (!await Flush()) return Claims.Failed;
                target = await run.Resolve(w);
                Note($"window {target.Hwnd} \"{target.Title}\"");
                continue;
            }
            batch.Add(step);
        }
        return await Flush() ? claim : Claims.Failed;
    }
}

internal sealed partial class CuaTool
{
    async Task<List<Element>> StateFor(Target target, string label)
    {
        var state = await State(target);
        if (state.Any(e => e.Label.StartsWith(label, StringComparison.OrdinalIgnoreCase))) return state;
        // Its reads stop at max_elements (250): as its description says, narrow the read with a query.
        var r = await Call("get_window_state", new JsonObject { ["pid"] = target.Pid, ["window_id"] = (long)target.Hwnd, ["query"] = label });
        if (r.IsError) return state;
        var snapshot = SnapshotLine().Match(r.Text).Groups[1].Value;
        var elements = new List<Element>();
        foreach (var line in r.Text.Split('\n'))
            if (ElementLine().Match(line) is { Success: true } m)
                elements.Add(new Element($"{snapshot}:{m.Groups[1].Value}", m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value));
        lastState = elements;
        return elements.Count > 0 ? elements : state;
    }

    static string Key(string key) => key.ToLowerInvariant() switch { "enter" => "return", "esc" => "escape", "del" => "delete", var k => k };

    protected override async Task<string> RunPlanCoreAsync(WaaRun run)
    {
        var target = run.Start;
        var claim = Claims.Verified;
        string Merge(string next) => next == Claims.Failed ? Claims.Failed : claim == Claims.Uncertain || next == Claims.Uncertain ? Claims.Uncertain : claim == Claims.Done || next == Claims.Done ? Claims.Done : Claims.Verified;
        foreach (var step in run.Steps)
        {
            if (step is WLook) continue;
            if (step is WWindow w)
            {
                target = await run.Resolve(w);
                Note($"window {target.Hwnd} \"{target.Title}\"");
                continue;
            }
            string result = Claims.Failed;
            // As for the other tools: an element its own read does not show yet (nothing was sent) is read again and the
            // step sent once more, twice at most.
            for (var attempt = 0; ; attempt++)
            {
            try
            {
            switch (step)
            {
                case WClick c:
                {
                    var state = await StateFor(target, c.Name);
                    var token = c.Id is null ? Need(state, c.Name, c.Role is null ? [] : [c.Role])
                        : state.FirstOrDefault(e => e.Label.Equals(c.Name, StringComparison.OrdinalIgnoreCase) && e.Meta.Contains("id=" + c.Id, StringComparison.Ordinal))?.Token
                            ?? Need(state, c.Name, c.Role is null ? [] : [c.Role]);
                    result = await Act((c.Double ? "double_click" : "click", Args(target, ("element_token", token))));
                    break;
                }
                case WSet s:
                {
                    var state = await StateFor(target, s.Name);
                    result = await Act(("set_value", Args(target, ("element_token", Need(state, s.Name, "Edit", "ComboBox")), ("value", s.Value))));
                    break;
                }
                case WType t:
                {
                    var state = await StateFor(target, t.Name);
                    result = await Act(("type_text", Args(target, ("element_token", Need(state, t.Name, "Document", "Edit")), ("text", t.Text))));
                    break;
                }
                case WKey k:
                {
                    var keys = k.Keys.Split('+').Select(Key).ToArray();
                    var field = k.Target is null ? null : Need(await StateFor(target, k.Target), k.Target, k.Role is null ? [] : [k.Role]);
                    var args = keys.Length == 1 ? Args(target, ("key", keys[0])) : Args(target, ("keys", new JsonArray([.. keys.Select(x => (JsonNode)x)])));
                    if (field is not null) args["element_token"] = field;
                    result = await Act((keys.Length == 1 ? "press_key" : "hotkey", args));
                    break;
                }
                case WToggle t:
                {
                    var state = await StateFor(target, t.Name);
                    // Of two elements of that name (a Settings toggle and the page's breadcrumb button), the switch.
                    var token = state.FirstOrDefault(e => e.Label.Equals(t.Name, StringComparison.OrdinalIgnoreCase) && (e.Meta.Contains("toggle", StringComparison.OrdinalIgnoreCase) || e.Role.Equals("CheckBox", StringComparison.OrdinalIgnoreCase)))?.Token
                        ?? Need(state, t.Name, "CheckBox", "Button", "ToggleSwitch");
                    result = IsOn(state, token) == t.On ? Claims.Verified : await Act(("click", Args(target, ("element_token", token))));
                    break;
                }
                case WSelect s:
                {
                    var state = await StateFor(target, s.Name);
                    result = await Act(("click", Args(target, ("element_token", Need(state, s.Name, "ComboBox")))));
                    if (result == Claims.Failed) break;
                    // The list opens in the app's window, or in a popup window of the same app.
                    var options = await StateFor(target, s.Option);
                    var option = options.FirstOrDefault(e => e.Label.Equals(s.Option, StringComparison.OrdinalIgnoreCase));
                    var where = target;
                    if (option is null)
                    {
                        var windows = await Call("list_windows", new JsonObject { ["pid"] = target.Pid, ["on_screen_only"] = true });
                        foreach (Match m in Regex.Matches(windows.Text, @"""window_id""\s*:\s*(\d+)"))
                        {
                            var id = long.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                            if (id == target.Hwnd) continue;
                            var popup = target with { Hwnd = (nint)id };
                            var found = (await State(popup)).FirstOrDefault(e => e.Label.Equals(s.Option, StringComparison.OrdinalIgnoreCase));
                            if (found is not null) { option = found; where = popup; break; }
                        }
                    }
                    if (option is null) throw new BenchAdapterException($"option \"{s.Option}\" not in Cua's element lists");
                    result = Merge(await Act(("click", Args(where, ("element_token", option.Token)))));
                    break;
                }
                default: throw new BenchAdapterException("no actions for " + step);
            }
            break;
            }
            catch (BenchAdapterException) when (attempt < 2 && step is not WLook) { await Task.Delay(500); }
            }
            claim = Merge(result);
            if (claim == Claims.Failed) return claim;
        }
        return claim;
    }
}

internal sealed partial class WindowsMcpTool
{
    /// <summary>Windows-MCP prints each element's role in the display language, as Windows names it (UI Automation's
    /// localized control type, read from the app: « élément de l’arborescence », « bouton partagé »).</summary>
    static readonly Dictionary<string, (string Fr, string En)> LocalRoles = new()
    {
        ["TreeItem"] = ("élément de l'arborescence", "tree item"), ["ListItem"] = ("élément de liste", "list item"), ["Button"] = ("bouton", "button"),
        ["Edit"] = ("modifier", "edit"), ["RadioButton"] = ("case d'option", "radio button"), ["TabItem"] = ("élément d'onglet", "tab item"),
        ["CheckBox"] = ("case à cocher", "check box"), ["MenuItem"] = ("élément de menu", "menu item"), ["SplitButton"] = ("bouton partagé", "split button"),
        ["ComboBox"] = ("zone de liste déroulante", "combo box"),
    };
    static string LocalRole(string role) => LocalRoles.TryGetValue(role, out var r) ? (WaaScene.French ? r.Fr : r.En) : role;
    static bool RoleIs(Element e, string local) => e.Role.Replace('’', '\'').Equals(local, StringComparison.OrdinalIgnoreCase);

    static Element Pick(List<Element> elements, string window, string name, string? role, bool toggle = false, bool notToggle = false)
    {
        var mine = elements.Where(e => window.Length == 0 || e.Window.Contains(window, StringComparison.OrdinalIgnoreCase)).ToList();
        if (mine.Count == 0) mine = elements;
        IEnumerable<Element> Named(Func<Element, bool> extra) =>
            mine.Where(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && extra(e))
                .Concat(mine.Where(e => e.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase) && extra(e)));
        var local = role is null ? null : LocalRole(role);
        return (toggle ? Named(e => e.Meta.Contains("toggle:", StringComparison.OrdinalIgnoreCase)).FirstOrDefault() : null)
            ?? (notToggle ? Named(e => !e.Meta.Contains("toggle:", StringComparison.OrdinalIgnoreCase)).FirstOrDefault() : null)
            ?? (local is null ? null : Named(e => RoleIs(e, local)).FirstOrDefault())
            ?? Named(_ => true).FirstOrDefault()
            ?? throw new BenchAdapterException($"\"{name}\" not in the Snapshot of \"{window}\"; seen: {string.Join(" | ", mine.Select(e => $"{e.Role} {e.Name}").Take(80))}");
    }

    protected override async Task<string> RunPlanCoreAsync(WaaRun run)
    {
        var target = run.Start;
        // It acts on what is on screen: the window is brought forward first (an agent retries a failed switch once).
        if (!await Ok("App", new JsonObject { ["mode"] = "switch", ["name"] = target.Title })
            && !await Ok("App", new JsonObject { ["mode"] = "switch", ["name"] = target.Title })) return Claims.Failed;
        foreach (var step in run.Steps)
        {
            var title = target.Title;
            if (step is WLook) continue;
            if (step is WWindow w)
            {
                target = await run.Resolve(w);
                Note($"window {target.Hwnd} \"{target.Title}\"");
                // A dialog opened by its real input is already in front; the switch is tried, not required.
                await Ok("App", new JsonObject { ["mode"] = "switch", ["name"] = target.Title });
                continue;
            }
            var ok = false;
            // As for the other tools: an element its Snapshot does not show yet (nothing was sent) is read again and the
            // step sent once more, twice at most.
            for (var attempt = 0; ; attempt++)
            {
            try
            {
            switch (step)
            {
                case WClick c:
                    // It shows no UI Automation id: of two elements of the same name, the one that is not a switch.
                    ok = await Ok("Click", new JsonObject { ["label"] = Pick(await Snapshot(), title, c.Name, c.Role, notToggle: c.Id is not null).Label, ["clicks"] = c.Double ? 2 : 1 });
                    break;
                case WSet s:
                    ok = await Ok("Type", new JsonObject { ["label"] = Pick(await Snapshot(), title, s.Name, s.Role).Label, ["text"] = s.Value, ["clear"] = true });
                    break;
                case WType t:
                    ok = await Ok("Type", new JsonObject { ["label"] = Pick(await Snapshot(), title, t.Name, t.Role).Label, ["text"] = t.Text, ["caret_position"] = "end" });
                    break;
                case WKey k:
                    ok = await Ok("Shortcut", new JsonObject { ["shortcut"] = k.Keys });
                    break;
                case WToggle t:
                {
                    var box = Pick(await Snapshot(), title, t.Name, t.Role, toggle: true);
                    var on = box.Meta.Contains("toggle:On", StringComparison.OrdinalIgnoreCase);
                    ok = on == t.On || await Ok("Click", new JsonObject { ["label"] = box.Label });
                    break;
                }
                case WSelect s:
                    ok = await Ok("Click", new JsonObject { ["label"] = Pick(await Snapshot(), title, s.Name, "ComboBox").Label })
                        && await Ok("Click", new JsonObject { ["label"] = Pick(await Snapshot(), "", s.Option, "ListItem").Label });
                    break;
                default: throw new BenchAdapterException("no actions for " + step);
            }
            break;
            }
            catch (BenchAdapterException) when (attempt < 2) { await Task.Delay(500); }
            }
            if (!ok) return Claims.Failed;
        }
        return Claims.Done;
    }
}
