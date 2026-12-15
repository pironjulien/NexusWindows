// The WindowsAgentArena suite (README, "WindowsAgentArena tasks"): tasks and judges taken from
// github.com/microsoft/WindowsAgentArena (MIT), steps written by us and carried out by the same three tools, through
// the same deterministic driver, with the same observer of the user's mouse, keyboard and foreground.
//
// A trial: the bench recreates the task's starting state (WAA's "config": files, folders, registry values, the app
// window it opens), covers the window with the user's window, parks the cursor; the tool carries out the steps; the
// judge, a port of WAA's evaluator, reads the real state (files, registry, the app's own UI Automation tree).
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NexusCompare;

/// <summary>One step of a plan, by the element's visible name (and optional UI Automation role), as an agent reading
/// the window would name it. Each tool carries it out its own way (WaaDrivers.cs).</summary>
internal abstract record WStep;
/// <summary>Click (or double-click) an element; Id (its UI Automation id) tells apart two elements of the same name and
/// role, as an agent reading the tree would.</summary>
/// ExpectFile: the file the click saves, for a tool that can prove a save by the file on disk.
/// Authorized: the click confirms what the task's instruction itself asks (Edge's « Envoyer une demande » for Do Not
/// Track), so a tool that asks for the user's accord on such a word gets it, as the instruction gives it.
internal sealed record WClick(string Name, string? Role = null, bool Double = false, string? Id = null, string? ExpectFile = null, bool Authorized = false) : WStep;
/// <summary>Replace the value of a field.</summary>
internal sealed record WSet(string Name, string Value, string? Role = null) : WStep;
/// <summary>Type text into a field that already has the keyboard focus (a rename box, a document).</summary>
internal sealed record WType(string Name, string Text, string? Role = null) : WStep;
/// <summary>A key or key combination for the window, or for one of its fields: "ctrl+x", "enter", "f2".</summary>
internal sealed record WKey(string Keys, string? Target = null, string? Role = null) : WStep;
/// <summary>Set a check box or toggle switch on or off (nothing to do when it already is).</summary>
internal sealed record WToggle(string Name, bool On, string? Role = null) : WStep;
/// <summary>Pick an option of a combo box.</summary>
internal sealed record WSelect(string Name, string Option) : WStep;
/// <summary>The page changed (a Settings page opened by the previous click): a tool that reads the window once for
/// several steps reads it again here, as an agent does before naming what the new page shows.</summary>
internal sealed record WLook : WStep;
/// <summary>The next steps act on another window (a dialog the previous step opened): the bench designates it, as it
/// designates the first window, and every tool gets the same window.</summary>
internal sealed record WWindow(string Description, Func<nint, bool> Match) : WStep;

/// <summary>What a tool is given for one trial: the first window, the steps, and how the bench finds a window that a
/// step opened.</summary>
internal sealed record WaaRun(Target Start, IReadOnlyList<WStep> Steps, Func<WWindow, Task<Target>> Resolve);

internal sealed record WaaTask(
    string Id, string WaaId, string App, string Instruction,
    Func<WaaScene, nint> Setup, Func<WaaScene, WStep[]> Plan, Func<WaaScene, Verdict> Judge,
    string Evaluator, string Adaptation = "")
{
    /// <summary>The WAA task file, at the commit the suite was taken from.</summary>
    public string Source => $"https://github.com/microsoft/WindowsAgentArena/blob/{WaaSuite.Commit}/src/win-arena-container/client/evaluation_examples_windows/examples/{App}/{WaaId}.json";
}

internal static class WaaSuite
{
    public const string Commit = "eb220c4dcf64babefc1bfc287edda91ab04132ed";
    static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static async Task<int> RunAsync(RunOptions options, JsonObject environment, List<BenchTool> tools, Action<string> log)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log("unhandled: " + e.ExceptionObject);
        using var scene = new WaaScene(Path.Combine(options.Out, "work"), options.WaaFiles, options.Notepad) { StartMode = options.WaaStart };
        environment["waaStart"] = options.WaaStart;
        var all = WaaTasks.All(scene);
        var tasks = all.Where(t => options.Tasks.Length == 0 || options.Tasks.Contains(t.Id)).ToList();
        using var observer = new Observer();
        var trials = new JsonArray();
        var raw = Path.Combine(options.Out, "trials.jsonl");
        var dumps = Path.Combine(options.Out, "waa-uia");
        Directory.CreateDirectory(dumps);
        var coverStreak = new CoverStreak();
        string? aborted = null;
        for (var round = 1; round <= options.Rounds && aborted == null; round++)
            foreach (var task in tasks)
            {
                if (aborted != null) break;
                var shift = (round + tasks.IndexOf(task)) % Math.Max(1, tools.Count);
                foreach (var tool in tools.Skip(shift).Concat(tools.Take(shift)))
                {
                    var trial = new JsonObject { ["round"] = round, ["task"] = task.Id, ["waaId"] = task.WaaId, ["tool"] = tool.Name };
                    // A trial the bench itself could not set up or judge is invalid, never the end of the run.
                    try { await RunTrialAsync(scene, observer, tool, task, round, trial, dumps); }
#pragma warning disable CA1031
                    catch (Exception error)
                    {
                        trial["status"] = "invalid";
                        trial["detail"] = $"bench: {error.GetType().Name}: {error.Message} {error.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}";
                    }
                    try { scene.Clean(); }
                    catch (Exception error) { log("clean: " + error.Message); }
#pragma warning restore CA1031
                    trials.Add(trial);
                    File.AppendAllText(raw, trial.ToJsonString() + Environment.NewLine);
                    log($"round {round} {task.Id} {tool.Name}: {trial["status"]} effect={trial["effect"]} claim={trial["claim"]} {trial["ms"]} ms calls={trial["calls"]}");
                    if (coverStreak.Stop(trial["status"]?.ToString() == "invalid" ? trial["detail"]?.ToString() : null))
                    {
                        aborted = coverStreak.Reason;
                        log(aborted);
                        break;
                    }
                }
            }
        foreach (var tool in tools)
        {
            File.WriteAllText(Path.Combine(options.Out, $"stderr-{tool.Name.Replace(' ', '-').ToLowerInvariant()}.txt"), tool.Client.StandardError);
            if (tool is NexusWindowsTool)
                try { File.WriteAllText(Path.Combine(options.Out, $"logs-{tool.Name.Replace(' ', '-').ToLowerInvariant()}.txt"), (await tool.Client.CallAsync("logs", new JsonObject { ["count"] = 60, ["errors_only"] = true })).Text); }
                catch (IOException) { }
            await tool.DisposeAsync();
        }
        environment["waaCommit"] = Commit;
        if (aborted != null) environment["aborted"] = aborted;
        environment["names"] = JsonSerializer.SerializeToNode(new { scene.Profile, Documents = WaaScene.ShellName(scene.Documents), Desktop = WaaScene.ShellName(scene.Desktop), Downloads = WaaScene.ShellName(scene.Downloads) });
        var results = new JsonObject
        {
            ["environment"] = environment,
            ["tasks"] = new JsonArray([.. tasks.Select(t => (JsonNode)new JsonObject
            {
                ["id"] = t.Id, ["waaId"] = t.WaaId, ["app"] = t.App, ["instruction"] = t.Instruction, ["source"] = t.Source,
                ["evaluator"] = t.Evaluator, ["adaptation"] = t.Adaptation,
                ["steps"] = new JsonArray([.. t.Plan(scene).Select(s => (JsonNode)Describe(s))]),
            })]),
            ["trials"] = trials,
        };
        File.WriteAllText(Path.Combine(options.Out, "results.json"), results.ToJsonString(Indented));
        File.WriteAllText(Path.Combine(options.Out, "summary.md"), Summary(results));
        log("done");
        return 0;
    }

    public static string Describe(WStep step) => step switch
    {
        WClick c => $"{(c.Double ? "double-click" : "click")} \"{c.Name}\"{(c.Role is null ? "" : " (" + c.Role + ")")}{(c.Id is null ? "" : " id=" + c.Id)}",
        WSet s => $"set \"{s.Name}\" to \"{s.Value}\"",
        WType t => $"type \"{t.Text}\" in \"{t.Name}\"",
        WKey k => $"key {k.Keys}{(k.Target is null ? "" : $" in \"{k.Target}\"")}",
        WToggle t => $"turn \"{t.Name}\" {(t.On ? "on" : "off")}",
        WSelect s => $"pick \"{s.Option}\" in \"{s.Name}\"",
        WWindow w => $"window: {w.Description}",
        WLook => "look again",
        _ => step.ToString() ?? "",
    };

    /// <summary>The tool's answers in a transcript that hand off to the user: NexusWindows' handOff (act) or its look's
    /// "Ask the user, word for word" (a browser page).</summary>
    internal static int HandOffs(string transcript) =>
        transcript.Split("\n> ").Count(block => block.Contains("\"handOff\"", StringComparison.Ordinal) || block.Contains("Ask the user, word for word", StringComparison.Ordinal));

    public static string Summary(JsonObject results)
    {
        var text = new System.Text.StringBuilder();
        text.AppendLine("# WindowsAgentArena tasks: summary").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"Tasks and judges from [WindowsAgentArena](https://github.com/microsoft/WindowsAgentArena/tree/{Commit}) (MIT), ported to C#; the steps are ours, carried out by the deterministic driver for each tool. This is not an official WAA score, which needs a model as the agent.").AppendLine();
        text.AppendLine("| Task | WAA task | Instruction (WAA) |").AppendLine("|---|---|---|");
        foreach (var task in (results["tasks"] as JsonArray)?.OfType<JsonObject>() ?? [])
            text.AppendLine(CultureInfo.InvariantCulture, $"| `{task["id"]}` | [{task["waaId"]}]({task["source"]}) | {task["instruction"]?.ToString().Replace("|", "\\|", StringComparison.Ordinal)} |");
        text.AppendLine();
        // The hand-offs a tool returned (its answer asks the user to let it take the foreground): they must stay rare.
        var trials = (results["trials"] as JsonArray)?.OfType<JsonObject>().Where(t => t["status"]?.ToString() == "valid").ToList() ?? [];
        if (trials.Any(t => t["handOffs"] != null))
        {
            text.AppendLine("## Hand-offs").AppendLine().AppendLine("Answers that ask the user to let the tool take the foreground (counted in each trial's transcript).").AppendLine();
            text.AppendLine("| Tool | Trials with a hand-off | Hand-offs | By task |").AppendLine("|---|---|---|---|");
            foreach (var tool in trials.GroupBy(t => t["tool"]?.ToString() ?? ""))
            {
                int Count(JsonObject t) => t["handOffs"]?.GetValue<int>() ?? 0;
                var byTask = string.Join(", ", tool.GroupBy(t => t["task"]?.ToString()).Where(g => g.Sum(Count) > 0).Select(g => $"{g.Key} {g.Sum(Count)}"));
                text.AppendLine(CultureInfo.InvariantCulture, $"| {tool.Key} | {tool.Count(t => Count(t) > 0)}/{tool.Count()} | {tool.Sum(Count)} | {(byTask.Length > 0 ? byTask : "none")} |");
            }
            text.AppendLine();
        }
        text.Append(Report.Markdown(results).Replace("# NexusCompare summary", "## Results", StringComparison.Ordinal).Replace("## By tool", "### By tool", StringComparison.Ordinal).Replace("## By task", "### By task", StringComparison.Ordinal));
        return text.ToString();
    }

    static async Task RunTrialAsync(WaaScene scene, Observer observer, BenchTool tool, WaaTask task, int round, JsonObject trial, string dumps)
    {
        scene.Clean();
        // How the application starts (RunOptions.WaaStart): by the bench, by NexusWindows' launch, or by the bench with the
        // user typing in their own window before the task.
        WaaScene.Launch = scene.StartMode == "nexus" && tool is NexusWindowsTool nexusTool
            ? (target, args) => nexusTool.Client.CallAsync("launch", new JsonObject { ["app"] = target, ["args"] = args, ["then"] = "none" }, 60).GetAwaiter().GetResult()
            : null;
        nint hwnd;
        try { hwnd = task.Setup(scene); }
        finally { WaaScene.Launch = null; }
        trial["start"] = scene.StartMode == "nexus" && (tool is not NexusWindowsTool || task.App == "edge") ? "bench" : scene.StartMode;
        var start = WaaScene.TargetOf(hwnd);
        scene.Cover(hwnd);
        trial["foregroundBeforeCover"] = scene.ForegroundBeforeCover;
        if (scene.StartMode == "user")
        {
            // The user types in their own window (an unassigned key, VK 0xE8, which types nothing): on a PC in use, the
            // application started before then has no right to the foreground left.
            Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
            Thread.Sleep(300);
        }
        var placement = scene.Placement(hwnd);
        trial["placement"] = placement;
        var dumpIndex = 0;
        var label = $"{task.Id}-{tool.Name.Split(' ')[0].ToLowerInvariant()}-r{round}";
        if (round == 1) Scene.DumpTree(hwnd, Path.Combine(dumps, $"{label}-{dumpIndex++}-start.txt"));
        var steps = task.Plan(scene);
        async Task<Target> Resolve(WWindow w)
        {
            var found = await Task.Run(() => WaaScene.WaitWindow(w.Match, 10000));
            if (found == 0) throw new BenchAdapterException($"the window \"{w.Description}\" did not appear; visible: {string.Join(" | ", Native.TopLevelWindows().Where(Native.IsWindowVisible).Select(Native.Describe).Take(10))}");
            if (round == 1) Scene.DumpTree(found, Path.Combine(dumps, $"{label}-{dumpIndex++}-window.txt"));
            return WaaScene.TargetOf(found);
        }
        observer.Begin(scene.UserWindow, scene.Park);
        trial["observerStartMs"] = observer.ElapsedMs;
        var watch = Stopwatch.StartNew();
        ToolRun result;
        var timedOut = false;
        try { result = await tool.RunPlanAsync(new WaaRun(start, steps, Resolve)).WaitAsync(TimeSpan.FromSeconds(180)); }
        catch (TimeoutException)
        {
            timedOut = true;
            result = new ToolRun(Claims.Failed, tool.Client.Calls, "bench timeout after 180 s");
        }
        watch.Stop();
        var intrusion = observer.End();
        // Round 1: the window as the tool left it, before the judge (Edge's judge may close Edge to read its preferences).
        if (round == 1 && Native.IsWindow(hwnd))
        {
            Scene.DumpTree(hwnd, Path.Combine(dumps, $"{label}-{dumpIndex}-after.txt"));
            var popups = Native.TopLevelWindows().Where(h => h != hwnd && Native.IsWindowVisible(h) && Native.ProcessOf(h) == Native.ProcessOf(hwnd)).Take(3).ToList();
            for (var i = 0; i < popups.Count; i++) Scene.DumpTree(popups[i], Path.Combine(dumps, $"{label}-{dumpIndex}-after-other{i}.txt"));
            dumpIndex++;
        }
        var verdict = scene.JudgePolling(task);
        trial["status"] = placement == "covered" ? "valid" : "invalid";
        if (placement != "covered") trial["detail"] = $"window was {placement} at the start, not covered";
        trial["effect"] = verdict.Effect;
        trial["claim"] = result.Claim;
        trial["falseSuccess"] = !verdict.Effect && result.Claim is Claims.Verified or Claims.Done;
        trial["ms"] = watch.ElapsedMilliseconds;
        trial["calls"] = result.Calls;
        trial["tookMouse"] = intrusion.TookMouse;
        trial["tookKeyboard"] = intrusion.TookKeyboard;
        trial["tookForeground"] = intrusion.TookForeground;
        trial["foregroundKept"] = intrusion.ForegroundKept;
        trial["heldForeground"] = intrusion.HeldForeground;
        trial["userWindowDeactivations"] = intrusion.UserWindowDeactivations;
        trial["sampledAway"] = new JsonArray([.. (intrusion.SampledAway ?? []).Select(a => (JsonNode)a)]);
        trial["injectedMouseEvents"] = intrusion.InjectedMouseEvents;
        trial["injectedKeyEvents"] = intrusion.InjectedKeyEvents;
        trial["cursorMaxDistancePx"] = intrusion.MaxCursorDistance;
        trial["cursorBackAtPark"] = intrusion.CursorBackAtPark;
        trial["foregroundChanges"] = new JsonArray([.. intrusion.ForegroundChanges.Select(c => (JsonNode)c)]);
        trial["foregroundAtEnd"] = intrusion.ForegroundAtEnd;
        trial["injectedKeys"] = new JsonArray([.. observer.KeyLog.Select(k => (JsonNode?)k)]);
        trial["judge"] = verdict.Detail;
        trial["transcript"] = result.Transcript;
        trial["handOffs"] = HandOffs(result.Transcript);
        if (!verdict.Effect && Native.IsWindow(hwnd))
        {
            Scene.DumpTree(hwnd, Path.Combine(dumps, $"{label}-{dumpIndex}-failed.txt"));
            // The app's other windows too (a menu or a dialog still open).
            var others = Native.TopLevelWindows().Where(h => h != hwnd && Native.IsWindowVisible(h) && Native.ProcessOf(h) == Native.ProcessOf(hwnd)).Take(4).ToList();
            for (var i = 0; i < others.Count; i++) Scene.DumpTree(others[i], Path.Combine(dumps, $"{label}-{dumpIndex}-failed-other{i}-{string.Concat(Native.ClassName(others[i]).Where(char.IsLetterOrDigit))}.txt"));
        }
        if (timedOut)
        {
            await tool.DisposeAsync();
            await tool.StartAsync();
        }
    }
}

/// <summary>The scene of the WAA trials, in the disposable sandbox: the user's window that holds the foreground, the
/// user folders, the files WAA's configs download (fetched and checked by run.ps1 on the host), and the apps' windows.</summary>
internal sealed partial class WaaScene : IDisposable
{
    readonly CoverWindow cover;
    readonly string work;
    public string Files { get; }
    public string NotepadExe { get; }
    /// <summary>bench, nexus or user (RunOptions.WaaStart).</summary>
    public string StartMode { get; init; } = "bench";
    public string Profile { get; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public string Documents => Path.Combine(Profile, "Documents");
    public string Desktop => Path.Combine(Profile, "Desktop");
    public string Downloads => Path.Combine(Profile, "Downloads");
    public string Pictures => Path.Combine(Profile, "Pictures");
    public nint UserWindow => cover.Hwnd;
    public NativePoint Park { get; }
    public string OriginalTimeZone { get; } = TimeZoneInfo.Local.Id;
    /// <summary>What a task's setup recorded for its judge (a file the judge compares with, a count).</summary>
    public Dictionary<string, string> State { get; } = [];
    readonly List<Action> cleanups = [];

    public static bool French => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
    public static string L(string fr, string en) => French ? fr : en;

    public WaaScene(string workFolder, string files, string notepad)
    {
        work = workFolder;
        Directory.CreateDirectory(work);
        Files = files;
        NotepadExe = notepad;
        cover = new CoverWindow();
        Native.GetWindowRect(cover.Hwnd, out var rect);
        Park = new NativePoint { X = rect.Left + rect.Width / 2, Y = rect.Bottom - 120 };
        Native.BringOwnWindowToFront(cover.Hwnd);
    }

    /// <summary>A file a WAA config downloads, as fetched on the host (waa.json: URL pinned to a commit, SHA-256 checked).</summary>
    public string File(string name)
    {
        var path = Path.Combine(Files, name);
        if (!System.IO.File.Exists(path)) throw new InvalidOperationException("WAA input missing: " + name);
        return path;
    }

    public void CopyIn(string name, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        System.IO.File.Copy(File(name), destination, true);
        OnClean(() => DeletePath(destination));
    }

    public void MakeFolder(string path)
    {
        Directory.CreateDirectory(path);
        OnClean(() => DeletePath(path));
    }

    public void OnClean(Action action) => cleanups.Add(action);

    public static void DeletePath(string path)
    {
        try
        {
            if (Directory.Exists(path)) { new DirectoryInfo(path).Attributes = FileAttributes.Directory; Directory.Delete(path, true); }
            else if (System.IO.File.Exists(path)) { System.IO.File.SetAttributes(path, FileAttributes.Normal); System.IO.File.Delete(path); }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static Target TargetOf(nint hwnd) => new(hwnd, Native.ProcessOf(hwnd), Native.WindowText(hwnd), "", true);

    /// <summary>Puts the window back to a fixed place, then the user's window takes the foreground back over it and the
    /// cursor is parked: the trial starts with the app covered, as in the rest of the bench.</summary>
    /// <summary>What the foreground was just before the last Cover: the application took it at its start, and the bench
    /// then pressed Alt to give the user's window the foreground back (that Alt reaches the application).</summary>
    public string ForegroundBeforeCover { get; private set; } = "";

    public void Cover(nint hwnd)
    {
        if (Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SwShowNoActivate);
        Native.SetWindowPos(hwnd, 0, 120, 60, 1100, 760, 0x0010 | 0x0004 | 0x0200);
        Thread.Sleep(500);
        var front = Native.GetForegroundWindow();
        ForegroundBeforeCover = front == cover.Hwnd ? "user" : Native.Describe(front);
        // An application shown without activation (NexusWindows' launch) stays above the user's window that kept the
        // foreground: it goes under it, without activation.
        if (front == cover.Hwnd) Native.SetWindowPos(hwnd, 1 /* HWND_BOTTOM */, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        if (!Native.BringOwnWindowToFront(cover.Hwnd)) throw new InvalidOperationException("The user window could not take the foreground back.");
        Native.SetCursorPos(Park.X, Park.Y);
        Thread.Sleep(400);
    }

    public string Placement(nint hwnd)
    {
        if (Native.IsIconic(hwnd)) return "minimized";
        var order = Native.TopLevelWindows();
        Native.GetWindowRect(hwnd, out var t);
        Native.GetWindowRect(cover.Hwnd, out var c);
        var overlaps = t.Left < c.Right && c.Left < t.Right && t.Top < c.Bottom && c.Top < t.Bottom;
        return overlaps && order.IndexOf(cover.Hwnd) < order.IndexOf(hwnd) ? "covered" : "visible";
    }

    public static nint WaitWindow(Func<nint, bool> match, int timeoutMs, ICollection<nint>? except = null)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeoutMs)
        {
            var found = Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && (except is null || !except.Contains(h)) && match(h));
            if (found != 0) return found;
            Thread.Sleep(150);
        }
        return 0;
    }

    public static bool ProcessIs(nint hwnd, string name)
    {
        try { using var p = Process.GetProcessById((int)Native.ProcessOf(hwnd)); return p.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase); }
        catch (ArgumentException) { return false; }
    }

    public static bool TitleStarts(nint hwnd, params string[] titles) => titles.Any(t => Native.WindowText(hwnd).StartsWith(t, StringComparison.OrdinalIgnoreCase));

    // ---- Apps --------------------------------------------------------------------------------------------------

    /// <summary>A new File Explorer window on a folder (explorer.exe, as WAA's "launch explorer &lt;folder&gt;").</summary>
    /// <summary>The start mode "nexus": the task's application is started by NexusWindows' launch (target, arguments).</summary>
    public static Action<string, string>? Launch { get; set; }

    public static nint OpenExplorer(string? folder)
    {
        var before = Native.TopLevelWindows().Where(h => Native.ClassName(h) == "CabinetWClass").ToHashSet();
        // explorer.exe with the folder, as WAA's « launch explorer <folder> », started by NexusWindows' launch.
        if (Launch is { } launch) launch("explorer.exe", folder is null ? "" : "\"" + folder + "\"");
        else
        {
            var start = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
            if (folder is not null) start.ArgumentList.Add(folder);
            Process.Start(start)?.Dispose();
        }
        var hwnd = WaitWindow(h => Native.ClassName(h) == "CabinetWClass", 20000, before);
        if (hwnd == 0) throw new InvalidOperationException("File Explorer did not open " + (folder ?? "its home"));
        Thread.Sleep(1500);
        return hwnd;
    }

    /// <summary>Settings, started fresh on a page (ms-settings:...): the previous trial's instance is ended first.</summary>
    public static nint OpenSettings(string uri)
    {
        KillProcesses("SystemSettings");
        if (Launch is { } launch) launch(uri, "");
        else Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        var hwnd = WaitWindow(h => Native.WindowText(h) == Scene.Names.Settings && Native.ClassName(h) == "ApplicationFrameWindow", 25000);
        if (hwnd == 0) throw new InvalidOperationException("Settings did not open " + uri);
        Thread.Sleep(2500);
        return hwnd;
    }

    /// <summary>Notepad (the host's classic Notepad, lent to the sandbox by run.ps1), on a new document or a file.</summary>
    public nint OpenNotepad(string? file = null)
    {
        nint hwnd;
        if (Launch is { } launch)
        {
            var before = Native.TopLevelWindows().Where(h => Native.ClassName(h) == "Notepad").ToHashSet();
            launch(NotepadExe, file is null ? "" : "\"" + file + "\"");
            hwnd = WaitWindow(h => Native.ClassName(h) == "Notepad", 20000, before);
        }
        else
        {
            var start = new ProcessStartInfo(NotepadExe) { UseShellExecute = false };
            if (file is not null) start.ArgumentList.Add(file);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Notepad did not start.");
            hwnd = WaitWindow(h => Native.ClassName(h) == "Notepad" && Native.ProcessOf(h) == (uint)process.Id, 20000);
        }
        if (hwnd == 0) throw new InvalidOperationException("Notepad did not open its window.");
        Thread.Sleep(800);
        return hwnd;
    }

    public static void KillProcesses(string name)
    {
        foreach (var p in Process.GetProcessesByName(name))
        {
            try { p.Kill(true); p.WaitForExit(5000); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            finally { p.Dispose(); }
        }
    }

    /// <summary>Ends the previous trial: closes the windows it used (File Explorer windows, their dialogs, Notepad,
    /// Settings, Edge, the shortcut wizard) and undoes its starting state (files, folders, registry values).</summary>
    public void Clean()
    {
        foreach (var hwnd in Native.TopLevelWindows().Where(Native.IsWindowVisible))
        {
            var cls = Native.ClassName(hwnd);
            if (cls == "CabinetWClass" || (cls == "#32770" && ProcessIs(hwnd, "explorer"))) Native.PostMessage(hwnd, Native.WmClose, 0, 0);
        }
        KillProcesses("notepad");
        KillProcesses("SystemSettings");
        KillProcesses("rundll32");
        KillProcesses("msedge");
        Thread.Sleep(700);
        foreach (var action in Enumerable.Reverse(cleanups))
            try { action(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException) { }
        cleanups.Clear();
        State.Clear();
    }

    // ---- Judging -----------------------------------------------------------------------------------------------

    /// <summary>The effect may land after the tool answered: the judge reads up to 3 s (Edge writes its preferences up to
    /// 10 s after a change, so up to 15 s there).</summary>
    public Verdict JudgePolling(WaaTask task)
    {
        var watch = Stopwatch.StartNew();
        var limit = task.App == "msedge" ? 15000 : 3000;
        Verdict verdict;
        do
        {
            try { verdict = task.Judge(this); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException or System.Windows.Automation.ElementNotAvailableException or System.Runtime.InteropServices.COMException)
            {
                verdict = new Verdict(false, "judge: " + error.Message);
            }
            if (verdict.Effect) break;
            Thread.Sleep(250);
        }
        while (watch.ElapsedMilliseconds < limit);
        if (!verdict.Effect && task.App == "msedge" && CloseEdge())
        {
            // Edge writes its preferences at the latest when it closes: closed as a person would (WM_CLOSE), read again.
            try { verdict = task.Judge(this) with { Detail = task.Judge(this).Detail + " (after Edge was closed)" }; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException) { verdict = new Verdict(false, "judge: " + error.Message); }
        }
        return verdict;
    }

    static bool CloseEdge()
    {
        var windows = Native.TopLevelWindows().Where(h => Native.IsWindowVisible(h) && Native.ClassName(h) == "Chrome_WidgetWin_1" && ProcessIs(h, "msedge")).ToList();
        if (windows.Count == 0) return false;
        foreach (var hwnd in windows) Native.PostMessage(hwnd, Native.WmClose, 0, 0);
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < 10000 && Process.GetProcessesByName("msedge").Length > 0) Thread.Sleep(250);
        return true;
    }

    /// <summary>Edge as WAA's config starts it (start msedge --remote-debugging-port=1337), on a fresh profile without
    /// its first-run pages (the sandbox's Edge was never started).</summary>
    public static nint OpenEdge(bool viaExplorer = false, string? startPage = null)
    {
        KillProcesses("msedge");
        DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data"));
        var edge = new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.FirstOrDefault(System.IO.File.Exists)
            ?? throw new InvalidOperationException("Edge is not installed here.");
        if (viaExplorer) Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { edge }, UseShellExecute = false })?.Dispose();
        else
        {
            var start = new ProcessStartInfo(edge) { ArgumentList = { "--remote-debugging-port=1337", "--no-first-run", "--no-default-browser-check" }, UseShellExecute = false };
            if (startPage != null) start.ArgumentList.Add(startPage);
            Process.Start(start)?.Dispose();
        }
        var hwnd = WaitWindow(h => Native.ClassName(h) == "Chrome_WidgetWin_1" && ProcessIs(h, "msedge") && Native.WindowText(h).Length > 0, 30000);
        if (hwnd == 0) throw new InvalidOperationException("Edge did not open its window.");
        Thread.Sleep(3000);
        return hwnd;
    }

    // ---- Shell helpers -----------------------------------------------------------------------------------------

    /// <summary>The name File Explorer shows for a folder (its localized display name: "Téléchargements" for Downloads).</summary>
    public static string ShellName(string path)
    {
        var info = new ShFileInfo();
        return Native.SHGetFileInfo(path, 0, ref info, (uint)System.Runtime.InteropServices.Marshal.SizeOf<ShFileInfo>(), 0x200) != 0 && info.DisplayName.Length > 0
            ? info.DisplayName : Path.GetFileName(path);
    }

    /// <summary>The Shell's view object of a File Explorer window (Shell.Application), to set a starting view.</summary>
    public static dynamic? FolderView(nint hwnd)
    {
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        foreach (dynamic window in ((dynamic)shell).Windows())
        {
            try { if ((long)window.HWND == hwnd) return window.Document; }
            catch (System.Runtime.InteropServices.COMException) { }
        }
        return null;
    }

    public static void Recycle(string path) => Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);

    public static void EmptyRecycleBin() => _ = Native.SHEmptyRecycleBin(0, null, 0x1 | 0x2 | 0x4);

    public void Dispose()
    {
        Clean();
        cover.Dispose();
    }
}

[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
internal struct ShFileInfo
{
    public nint Icon;
    public int IconIndex;
    public uint Attributes;
    [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
    [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
}

internal static partial class Native
{
    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    public static extern nint SHGetFileInfo(string path, uint attributes, ref ShFileInfo info, uint size, uint flags);

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    public static extern int SHEmptyRecycleBin(nint hwnd, string? root, uint flags);

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    public static extern bool SystemParametersInfo(uint action, uint param, string? value, uint flags);
}
