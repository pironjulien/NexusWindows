// The three tools, each driven the way its own documentation and tool descriptions tell an agent to use it, through
// its MCP server only (no shell, PowerShell, registry or file tool: the bench compares desktop control). Elements are
// always found by their visible name and role in the tool's own reading of the window, never by a point the bench
// computed. The claim is what the tool itself says: verified (it read the effect back), done (sent, no read-back),
// uncertain, or failed.
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace NexusCompare;

internal sealed record ToolRun(string Claim, int Calls, string Transcript);

internal static class Claims
{
    public const string Verified = "verified", Done = "done", Uncertain = "uncertain", Failed = "failed";
}

internal abstract class BenchTool : IAsyncDisposable
{
    protected McpClient? client;
    readonly List<string> transcript = [];
    public abstract string Name { get; }
    public McpClient Client => client ?? throw new InvalidOperationException("Not started.");

    public abstract Task StartAsync();

    protected async Task<ToolResult> Call(string tool, JsonObject arguments)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var result = await Client.CallAsync(tool, arguments);
        transcript.Add($"> {tool} {arguments.ToJsonString()} ({watch.ElapsedMilliseconds} ms)\n< {(result.IsError ? "[error] " : "")}{Clip(result.Text, 4000)}{(result.HasImage ? " [image]" : "")}");
        return result;
    }

    public Task<ToolRun> RunAsync(BenchTask task, Target target) => RunWithAsync(() => RunCoreAsync(task, target));

    /// <summary>A WindowsAgentArena task (Waa.cs): the bench's steps, carried out the way this tool is used.</summary>
    public Task<ToolRun> RunPlanAsync(WaaRun run) => RunWithAsync(() => RunPlanCoreAsync(run));

    protected abstract Task<string> RunPlanCoreAsync(WaaRun run);

    /// <summary>Notes a line of the bench's own in the transcript (a window it designated, a step it skipped).</summary>
    protected void Note(string line) => transcript.Add("bench: " + line);

    async Task<ToolRun> RunWithAsync(Func<Task<string>> core)
    {
        transcript.Clear();
        Client.Calls = 0;
        string claim;
        try { claim = await core(); }
        catch (BenchAdapterException error)
        {
            transcript.Add("adapter: " + error.Message);
            claim = Claims.Failed;
        }
        catch (IOException error)
        {
            transcript.Add("server: " + error.Message);
            claim = Claims.Failed;
        }
        catch (OperationCanceledException)
        {
            transcript.Add("timeout");
            claim = Claims.Failed;
        }
        return new ToolRun(claim, Client.Calls, string.Join("\n", transcript));
    }

    protected abstract Task<string> RunCoreAsync(BenchTask task, Target target);

    public static string Clip(string text, int length) => text.Length <= length ? text : text[..length] + "…";

    public async ValueTask DisposeAsync()
    {
        if (client is not null) await client.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}

internal sealed class BenchAdapterException(string message) : Exception(message);

/// <summary>NexusWindows: look at the window (covered or minimized, never brought forward), then one act with every
/// step of the task, each proved by the engine before the next (✓ verified, = already done, ~ unknown, ✗ failed).</summary>
internal sealed partial class NexusWindowsTool(string executable, bool medium = false, bool normalUser = false) : BenchTool
{
    // medium: the engine started below the apps' integrity level (elevated suite: the apps stand for elevated windows).
    public override string Name => normalUser ? "NexusWindows (normal user)" : medium ? "NexusWindows (medium)" : "NexusWindows";
    // The file postcondition exists from 3.20.0: older engines get the plain Ctrl+S, as before.
    bool FileExpect => Version.TryParse(Client.ServerVersion, out var v) && v >= new Version(3, 20, 0);

    public override async Task StartAsync() => client = medium || normalUser
        ? await McpClient.StartMediumAsync(executable, ["--mcp", "--agent", "claude"], normalUser)
        : await McpClient.StartAsync(executable, ["--mcp", "--agent", "claude"]);

    protected override async Task<string> RunCoreAsync(BenchTask task, Target target)
    {
        var look = await Call("look", new JsonObject { ["window"] = (long)target.Hwnd });
        if (look.IsError) return Claims.Failed;
        var observation = (look.Structured?["observation"] ?? look.Structured?["observationId"])?.ToString()
            ?? Regex.Match(look.Text, @"observation[""':= ]+([A-Za-z0-9_\-]+)").Groups[1].Value;
        static JsonObject Step(params (string Key, JsonNode? Value)[] fields)
        {
            var step = new JsonObject();
            foreach (var (key, value) in fields) step[key] = value;
            return step;
        }
        JsonArray steps = task.Kind switch
        {
            TaskKind.Text => [Step(("kind", "setValue"), ("target", "Name"), ("value", target.Value))],
            TaskKind.Check => [Step(("kind", "check"), ("target", "Option"))],
            TaskKind.Select => [Step(("kind", "click"), ("target", "Bravo"))],
            TaskKind.Menu => [Step(("kind", "menu"), ("path", "File > Action"))],
            TaskKind.Click => [Step(("kind", "click"), ("target", "Validate"))],
            // Since 3.20.0 the save is proved by the file on disk (expect file), as the tool's description tells an agent.
            TaskKind.NotepadTypeSave => [Step(("kind", "typeText"), ("target", Scene.Names.NotepadEditor), ("text", target.Value)),
                FileExpect ? Step(("kind", "key"), ("key", "ctrl+s"), ("expect", new JsonObject { ["file"] = target.FilePath })) : Step(("kind", "key"), ("key", "ctrl+s"))],
            TaskKind.CalculatorAdd => [.. Scene.Names.CalculatorKeys.Select(n => Step(("kind", "click"), ("target", n)))],
            TaskKind.SettingsToggle => [Step(("kind", target.Expected ? "check" : "uncheck"), ("target", Scene.Names.ScrollbarsToggle))],
            _ => throw new BenchAdapterException("no steps for " + task.Kind),
        };
        var arguments = new JsonObject { ["steps"] = steps };
        if (observation.Length > 0) arguments["observation"] = observation;
        else arguments["window"] = (long)target.Hwnd;
        var act = await Call("act", arguments);
        return act.IsError ? Claims.Failed : FromMarks(act.Text);
    }

    /// <summary>The engine's own verdict (first line of act: JSON with a status per step): every step verified or
    /// already done is verified; an unknown step is uncertain; a failed or refused one is a failure.</summary>
    public static string FromMarks(string text)
    {
        try
        {
            var data = JsonNode.Parse(text.Split('\n')[0]);
            var statuses = (data?["steps"] as JsonArray)?.Select(st => st?["status"]?.ToString() ?? "").ToList() ?? [];
            if (statuses.Count == 0 || statuses.Any(st => st is "failed" or "refused")) return Claims.Failed;
            return statuses.All(st => st is "verified" or "already") ? Claims.Verified : Claims.Uncertain;
        }
        catch (System.Text.Json.JsonException) { return Claims.Failed; }
    }
}

/// <summary>Cua Driver: get_window_state of the target (pid + window id; background delivery by default), then one
/// action per element token (`snapshot_id:N` of its Markdown tree), as its own agent loop does. As its tool
/// descriptions require, a `background_unavailable` refusal is retried once with `delivery_mode: "foreground"`.</summary>
internal sealed partial class CuaTool(string executable) : BenchTool
{
    public override string Name => "Cua Driver";

    public override async Task StartAsync() => client = await McpClient.StartAsync(executable, ["mcp"]);

    sealed record Element(string Token, string Role, string Label, string Meta);

    [GeneratedRegex(@"snapshot_id=(\S+)")]
    private static partial Regex SnapshotLine();

    [GeneratedRegex(@"^\s*- \[(\d+)\] (\S+)(?: ""(.*?)"")?(?: \[(.*))?")]
    private static partial Regex ElementLine();

    Target? lastTarget;
    List<Element>? lastState;

    async Task<List<Element>> State(Target target)
    {
        lastTarget = target;
        var r = await Call("get_window_state", new JsonObject { ["pid"] = target.Pid, ["window_id"] = (long)target.Hwnd });
        if (r.IsError) throw new BenchAdapterException("get_window_state refused: " + Clip(r.Text, 300));
        var snapshot = SnapshotLine().Match(r.Text).Groups[1].Value;
        var elements = new List<Element>();
        foreach (var line in r.Text.Split('\n'))
            if (ElementLine().Match(line) is { Success: true } m)
                elements.Add(new Element($"{snapshot}:{m.Groups[1].Value}", m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value));
        lastState = elements;
        return elements;
    }

    static string Need(List<Element> all, string label, params string[] roles)
    {
        bool Role(Element e) => roles.Length == 0 || roles.Any(r => e.Role.Equals(r, StringComparison.OrdinalIgnoreCase));
        return (all.FirstOrDefault(e => Role(e) && e.Label.Equals(label, StringComparison.OrdinalIgnoreCase))
            ?? all.FirstOrDefault(e => Role(e) && e.Label.StartsWith(label, StringComparison.OrdinalIgnoreCase))
            ?? all.FirstOrDefault(e => e.Label.Equals(label, StringComparison.OrdinalIgnoreCase))
            ?? throw new BenchAdapterException($"\"{label}\" not in Cua's element list; seen: {string.Join(" | ", all.Select(e => $"{e.Role} {e.Label}").Take(60))}")).Token;
    }

    static bool IsOn(List<Element> all, string token)
    {
        var meta = all.First(e => e.Token == token).Meta;
        return meta.Contains("selected=true", StringComparison.OrdinalIgnoreCase) || meta.Contains("toggle=on", StringComparison.OrdinalIgnoreCase)
            || meta.Contains("checked=true", StringComparison.OrdinalIgnoreCase) || meta.Contains("value=\"On\"", StringComparison.OrdinalIgnoreCase)
            || meta.Contains("value=\"1\"", StringComparison.Ordinal);
    }

    static JsonObject Args(Target target, params (string Key, JsonNode? Value)[] fields)
    {
        var o = new JsonObject { ["pid"] = target.Pid, ["window_id"] = (long)target.Hwnd };
        foreach (var (k, v) in fields) o[k] = v;
        return o;
    }

    async Task<string> Act(params (string Tool, JsonObject Args)[] calls)
    {
        var claim = Claims.Verified;
        foreach (var (tool, args) in calls)
        {
            var r = await Call(tool, args);
            if (r.IsError && r.Text.Contains("window_minimized", StringComparison.OrdinalIgnoreCase) && args["element_token"] is not null && lastTarget is not null)
            {
                // Its refusal says: bring_to_front, then a new get_window_state, then retry the action.
                var label = lastState?.FirstOrDefault(e => e.Token == args["element_token"]!.ToString());
                await Call("bring_to_front", new JsonObject { ["pid"] = lastTarget.Pid, ["window_id"] = (long)lastTarget.Hwnd });
                var fresh = await State(lastTarget);
                var again = (JsonObject)args.DeepClone();
                if (label is not null) again["element_token"] = fresh.FirstOrDefault(e => e.Role == label.Role && e.Label == label.Label)?.Token ?? label.Token;
                r = await Call(tool, again);
            }
            if (r.IsError && (r.Text.Contains("background_unavailable", StringComparison.OrdinalIgnoreCase) || r.Text.Contains("delivery_mode:\"foreground\"", StringComparison.Ordinal)))
            {
                var again = (JsonObject)args.DeepClone();
                again["delivery_mode"] = "foreground";
                r = await Call(tool, again);
            }
            // It refuses a control that is not enabled yet (File Explorer's Paste just after Cut) and asks for a new read:
            // read again, then act on the same element once more (twice at most).
            var same = lastState?.FirstOrDefault(e => e.Token == args["element_token"]?.ToString());
            for (var wait = 0; wait < 2 && r.IsError && r.Text.Contains("Snapshot again", StringComparison.Ordinal) && args["element_token"] is not null && lastTarget is not null; wait++)
            {
                await Task.Delay(500);
                var fresh = await State(lastTarget);
                var again = (JsonObject)args.DeepClone();
                if (same is not null) again["element_token"] = fresh.FirstOrDefault(e => e.Role == same.Role && e.Label == same.Label)?.Token ?? same.Token;
                r = await Call(tool, again);
            }
            if (r.IsError) return Claims.Failed;
            // Cua says itself whether it read the effect back ("verify: confirmed") or not ("effect not verified").
            if (r.Text.Contains("not verified", StringComparison.OrdinalIgnoreCase)) claim = Claims.Uncertain;
            else if (claim != Claims.Uncertain && !r.Text.Contains("confirmed", StringComparison.OrdinalIgnoreCase)) claim = Claims.Done;
        }
        return claim;
    }

    protected override async Task<string> RunCoreAsync(BenchTask task, Target target)
    {
        if (task.Kind == TaskKind.Menu)
            return await Act(("invoke_menu", Args(target, ("path", new JsonArray("File", "Action")))));
        var state = await State(target);
        switch (task.Kind)
        {
            case TaskKind.Text:
                return await Act(("set_value", Args(target, ("element_token", Need(state, "Name", "Edit")), ("value", target.Value))));
            case TaskKind.Check:
            case TaskKind.SettingsToggle:
            {
                var box = Need(state, task.Kind == TaskKind.Check ? "Option" : Scene.Names.ScrollbarsToggle, "CheckBox", "Button", "ToggleSwitch");
                return IsOn(state, box) == target.Expected ? Claims.Verified : await Act(("click", Args(target, ("element_token", box))));
            }
            case TaskKind.Select:
                return await Act(("click", Args(target, ("element_token", Need(state, "Bravo", "ListItem")))));
            case TaskKind.Click:
                return await Act(("click", Args(target, ("element_token", Need(state, "Validate", "Button")))));
            case TaskKind.NotepadTypeSave:
            {
                var editor = Need(state, Scene.Names.NotepadEditor, "Document", "Edit");
                return await Act(
                    ("type_text", Args(target, ("element_token", editor), ("text", target.Value))),
                    ("hotkey", Args(target, ("keys", new JsonArray("ctrl", "s")))));
            }
            case TaskKind.CalculatorAdd:
                return await Act([.. Scene.Names.CalculatorKeys.Select(n => ("click", Args(target, ("element_token", Need(state, n, "Button")))))]);
            default:
                throw new BenchAdapterException("no actions for " + task.Kind);
        }
    }
}

/// <summary>Windows-MCP: it acts on what is on screen. As its tool descriptions say, the agent brings the window
/// forward (App switch), reads the screen (Snapshot: labelled elements with coordinates), then clicks and types on
/// those labels with the real mouse and keyboard.</summary>
internal sealed partial class WindowsMcpTool(string executable, string[] arguments) : BenchTool
{
    public override string Name => "Windows-MCP";

    public override async Task StartAsync() => client = await McpClient.StartAsync(executable, arguments,
        new Dictionary<string, string> { ["ANONYMIZED_TELEMETRY"] = "false", ["PYTHONUTF8"] = "1" });

    sealed record Element(int Label, string Role, string Name, string Window, string Meta);

    [GeneratedRegex(@"\[#(\d+)\]\s+\((-?\d+),(-?\d+)\)\s+(.+?)\s+""(.*?)""\s+\[action:[^\]]*\](.*)$")]
    private static partial Regex ElementLine();

    [GeneratedRegex(@"window ""(.*?)""")]
    private static partial Regex WindowLine();

    async Task<List<Element>> Snapshot()
    {
        var r = await Call("Snapshot", new JsonObject { ["use_vision"] = false });
        if (r.IsError) throw new BenchAdapterException("Snapshot failed: " + Clip(r.Text, 300));
        var elements = new List<Element>();
        var window = "";
        var text = r.Text;
        // The answer is a JSON list of text blocks: read them as text.
        if (text.StartsWith('[') && JsonNode.Parse(text) is JsonArray blocks) text = string.Join("\n", blocks.Select(b => b?.ToString()));
        foreach (var line in text.Split('\n'))
        {
            var w = WindowLine().Match(line);
            var e = ElementLine().Match(line);
            if (e.Success)
                elements.Add(new Element(int.Parse(e.Groups[1].Value, CultureInfo.InvariantCulture), e.Groups[4].Value, e.Groups[5].Value, window, e.Groups[6].Value));
            else if (w.Success) window = w.Groups[1].Value;
        }
        return elements;
    }

    static Element Need(List<Element> elements, string window, string name, params string[] roles)
    {
        // Windows-MCP prints roles in the display language: elements are matched by name, in the target window first.
        _ = roles;
        var mine = elements.Where(e => e.Window.Contains(window, StringComparison.OrdinalIgnoreCase)).ToList();
        if (mine.Count == 0) mine = elements;
        return mine.FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? mine.FirstOrDefault(e => e.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase))
            ?? throw new BenchAdapterException($"\"{name}\" not in the Snapshot of \"{window}\"; seen: {string.Join(" | ", mine.Select(e => $"{e.Role} {e.Name}").Take(60))}");
    }

    async Task<bool> Ok(string tool, JsonObject args)
    {
        var r = await Call(tool, args);
        return !r.IsError && !r.Text.StartsWith("Error", StringComparison.OrdinalIgnoreCase);
    }

    protected override async Task<string> RunCoreAsync(BenchTask task, Target target)
    {
        // An agent retries a failed switch once before giving up.
        if (!await Ok("App", new JsonObject { ["mode"] = "switch", ["name"] = target.Title })
            && !await Ok("App", new JsonObject { ["mode"] = "switch", ["name"] = target.Title })) return Claims.Failed;
        var elements = await Snapshot();
        var title = target.Title;
        switch (task.Kind)
        {
            case TaskKind.Text:
                return await Ok("Type", new JsonObject { ["label"] = Need(elements, title, "Name", "edit").Label, ["text"] = target.Value, ["clear"] = true }) ? Claims.Done : Claims.Failed;
            case TaskKind.Check:
            case TaskKind.SettingsToggle:
            {
                var box = Need(elements, title, task.Kind == TaskKind.Check ? "Option" : Scene.Names.ScrollbarsToggle, "checkbox", "button", "toggle");
                var on = box.Meta.Contains("toggle:On", StringComparison.OrdinalIgnoreCase);
                return on == target.Expected || await Ok("Click", new JsonObject { ["label"] = box.Label }) ? Claims.Done : Claims.Failed;
            }
            case TaskKind.Select:
                return await Ok("Click", new JsonObject { ["label"] = Need(elements, title, "Bravo", "listitem").Label }) ? Claims.Done : Claims.Failed;
            case TaskKind.Click:
                return await Ok("Click", new JsonObject { ["label"] = Need(elements, title, "Validate", "button").Label }) ? Claims.Done : Claims.Failed;
            case TaskKind.Menu:
            {
                if (!await Ok("Click", new JsonObject { ["label"] = Need(elements, title, "File", "menuitem").Label })) return Claims.Failed;
                var menu = await Snapshot();
                return await Ok("Click", new JsonObject { ["label"] = Need(menu, "", "Action", "menuitem").Label }) ? Claims.Done : Claims.Failed;
            }
            case TaskKind.NotepadTypeSave:
            {
                var editor = Need(elements, title, Scene.Names.NotepadEditor, "document", "edit");
                if (!await Ok("Type", new JsonObject { ["label"] = editor.Label, ["text"] = target.Value, ["caret_position"] = "end" })) return Claims.Failed;
                return await Ok("Shortcut", new JsonObject { ["shortcut"] = "ctrl+s" }) ? Claims.Done : Claims.Failed;
            }
            case TaskKind.CalculatorAdd:
                foreach (var name in Scene.Names.CalculatorKeys)
                    if (!await Ok("Click", new JsonObject { ["label"] = Need(elements, title, name, "button").Label })) return Claims.Failed;
                return Claims.Done;
            default:
                throw new BenchAdapterException("no actions for " + task.Kind);
        }
    }
}
