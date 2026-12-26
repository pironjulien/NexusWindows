// NexusCompare: the comparison bench of NexusWindows, Cua Driver and Windows-MCP (see ../README.md).
//   NexusCompare run --out <folder> --nexus <NexusWindows.exe> --cua <cua-driver.exe> --wmcp <python.exe> [--rounds 5]
//                    [--tools nexuswindows,cua,windows-mcp] [--tasks wpf-text,...]
//   NexusCompare lab win32|wpf --log <file> --x <x> --y <y>     (a lab app, started by the bench)
//   NexusCompare report <results.json>                         (rewrites summary.md from raw results)
// It runs inside a disposable Windows Sandbox: two of the tools move the real mouse and take the foreground.
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("usage: NexusCompare run|lab|report …"); return 2; }
        string Option(string name, string fallback)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }
        int Int(string name, int fallback) => int.Parse(Option(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
        switch (args[0])
        {
            case "user-window":
                return CoverWindow.Run();
            case "watch":
                return Watch.Run(Int("--port", 5056));
            case "fg-probe":
                return CoverWindow.Probe();
            case "lab":
                return args[1] == "wpf"
                    ? WpfLab.Run(Option("--log", "lab.jsonl"), Int("--x", 0), Int("--y", 0))
                    : Win32Lab.Run(Option("--log", "lab.jsonl"), Int("--x", 0), Int("--y", 0));
            case "report":
            {
                var path = args[1];
                var results = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "summary.md"), Report.Markdown(results));
                return 0;
            }
            case "waa-report":
            {
                // Rewrites the summary of a WindowsAgentArena run from its raw trials.
                var path = args[1];
                var results = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "summary.md"), WaaSuite.Summary(results));
                return 0;
            }
            case "pages-report":
                return PagesReport.Run(args[1], args[2], args[3], args.Length > 4 ? args[4] : null);
            case "run":
                return Runner.RunAsync(new RunOptions(
                    Option("--out", "results"), Int("--rounds", 5),
                    Option("--nexus", ""), Option("--cua", ""), Option("--wmcp", ""), Option("--notepad", @"C:\Windows\System32\notepad.exe"), Option("--calculator", "true") == "true",
                    Option("--tools", "nexuswindows,cua,windows-mcp").Split(',', StringSplitOptions.RemoveEmptyEntries),
                    Option("--tasks", "").Split(',', StringSplitOptions.RemoveEmptyEntries),
                    Option("--suite", "compare"), Option("--catalog", ""), Option("--only", "").Split(',', StringSplitOptions.RemoveEmptyEntries),
                    Option("--waa-files", ""), Option("--waa-start", "bench"))).GetAwaiter().GetResult();
            default:
                Console.Error.WriteLine("unknown command " + args[0]);
                return 2;
        }
    }
}

internal sealed record RunOptions(string Out, int Rounds, string Nexus, string Cua, string WindowsMcp, string Notepad, bool Calculator, string[] Tools, string[] Tasks, string Suite = "compare", string Catalog = "", string[]? Only = null, string WaaFiles = "", string WaaStart = "bench");

internal static class Runner
{
    static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static async Task<int> RunAsync(RunOptions options)
    {
        Directory.CreateDirectory(options.Out);
        var progress = Path.Combine(options.Out, "progress.log");
        void Log(string line)
        {
            var stamped = $"{DateTime.UtcNow:HH:mm:ss} {line}";
            File.AppendAllText(progress, stamped + Environment.NewLine);
            Console.WriteLine(stamped);
        }
        var limited = Native.LimitToHalfTheProcessors();
        Log($"CPU limited to half the processors: {limited}");
        var environment = new JsonObject
        {
            ["date"] = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            ["windows"] = Environment.OSVersion.VersionString,
            ["windowsBuild"] = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion", "")?.ToString() + " " +
                Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild", "")?.ToString() + "." +
                Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "UBR", 0)?.ToString(),
            ["processors"] = Environment.ProcessorCount,
            ["cpuCapPercent"] = limited ? 50 : 100,
            ["rounds"] = options.Rounds,
            ["inSandbox"] = Environment.UserName.Equals("WDAGUtilityAccount", StringComparison.OrdinalIgnoreCase),
        };
        // The WindowsAgentArena suite (Waa.cs) has its own scene: its tasks bring their own windows.
        if (options.Suite == "waa")
        {
            // -Only agree-front-read: the user's yes to NexusWindows' hand-off for a browser page (look again with
            // foreground:true). Off by default: the bench gives no such yes, so the loss is measured.
            NexusWindowsTool.AgreeFrontRead = (options.Only ?? []).Contains("agree-front-read");
            environment["agreeFrontRead"] = NexusWindowsTool.AgreeFrontRead;
            var waaTools = new List<BenchTool>();
            environment["tools"] = await StartToolsAsync(options, waaTools, Log);
            environment["suite"] = options.Suite;
            return await WaaSuite.RunAsync(options, environment, waaTools, Log);
        }
        using var scene = new Scene(Path.Combine(options.Out, "work"), options.Notepad, options.Calculator);
        foreach (var (app, hwnd) in scene.Windows()) Scene.DumpTree(hwnd, Path.Combine(options.Out, $"uia-{app}.txt"));
        Native.BringOwnWindowToFront(scene.UserWindow);
        Native.SetCursorPos(scene.Park.X, scene.Park.Y);
        var before = scene.Cover.Clicks;
        var sent = Native.ClickHere();
        Thread.Sleep(500);
        environment["sendInputReachesWindows"] = sent == 2 && scene.Cover.Clicks > before;
        environment["names"] = JsonSerializer.SerializeToNode(Scene.Names);
        Native.GetWindowRect(scene.UserWindow, out var screen);
        environment["userWindow"] = screen.ToString();
        environment["appIntegrity"] = new JsonObject([.. scene.Windows().Select(w => KeyValuePair.Create(w.App, (JsonNode?)$"0x{Native.IntegrityOf(Native.ProcessOf(w.Hwnd)):X}"))]);
        environment["unavailableApps"] = new JsonArray([.. scene.Unavailable.Select(a => (JsonNode)a)]);
        Log("scene ready; unavailable: " + string.Join(",", scene.Unavailable));
        using var observer = new Observer();

        var tools = new List<BenchTool>();
        var toolInfo = await StartToolsAsync(options, tools, Log);
        environment["tools"] = toolInfo;
        environment["suite"] = options.Suite;
        environment["engineIntegrity"] = $"0x{Native.IntegrityOf(0):X}";

        // Other suites (README): the pen probe, and the Windows pages campaign (NexusWindows only).
        if (options.Suite is "pen" or "pages" or "vdesk" or "chromium" or "edgea11y" or "fgprobe" or "omnibox" or "firstinput")
        {
            JsonObject output;
            if (options.Suite == "pen") output = PenProbe.Run(scene, observer, options.Rounds, Log);
            else if (options.Suite == "omnibox") output = await OmniboxProbe.RunAsync(scene, observer, (tools.FirstOrDefault(t => t is NexusWindowsTool) ?? throw new InvalidOperationException("omnibox needs NexusWindows")).Client, options.Only ?? [], Log);
            else if (options.Suite == "firstinput") output = await FirstInputProbe.RunAsync(scene, observer, (tools.FirstOrDefault(t => t is NexusWindowsTool) ?? throw new InvalidOperationException("firstinput needs NexusWindows")).Client, options.Nexus, options.Rounds, options.Only ?? [], Log);
            else if (options.Suite == "fgprobe") output = FgProbe.Run(scene, observer, Path.Combine(options.Out, "work"), Log);
            else if (options.Suite == "edgea11y") output = await EdgeProbe.RunAsync(scene, observer, (tools.FirstOrDefault(t => t is NexusWindowsTool) ?? throw new InvalidOperationException("edgea11y needs NexusWindows")).Client, Path.Combine(options.Out, "work"), options.Only ?? [], Log);
            else if (options.Suite == "chromium") output = await ChromiumProbe.RunAsync(scene, observer, (tools.FirstOrDefault(t => t is NexusWindowsTool) ?? throw new InvalidOperationException("chromium needs NexusWindows")).Client, Path.Combine(options.Out, "work"), options.Rounds, Log);
            else if (options.Suite == "vdesk") output = await VirtualDesktopProbe.RunAsync(scene, observer, (tools.FirstOrDefault(t => t is NexusWindowsTool) ?? throw new InvalidOperationException("vdesk needs NexusWindows")).Client, options.Rounds, Log);
            else
            {
                var nexus = tools.FirstOrDefault(t => t is NexusWindowsTool) ?? throw new InvalidOperationException("the pages suite needs NexusWindows");
                output = await Pages.RunAsync(options.Catalog, options.Out, scene, observer, nexus.Client, options.Only ?? [], Log);
            }
            output["environment"] = environment;
            File.WriteAllText(Path.Combine(options.Out, options.Suite + ".json"), output.ToJsonString(Indented));
            foreach (var tool in tools)
            {
                File.WriteAllText(Path.Combine(options.Out, $"stderr-{tool.Name.Replace(' ', '-').ToLowerInvariant()}.txt"), tool.Client.StandardError);
            // NexusWindows' own record of its failed calls (cause, engine version), for diagnosis.
            if (tool is NexusWindowsTool)
                try { File.WriteAllText(Path.Combine(options.Out, $"logs-{tool.Name.Replace(' ', '-').ToLowerInvariant()}.txt"), (await tool.Client.CallAsync("logs", new JsonObject { ["count"] = 40, ["errors_only"] = true })).Text); }
                catch (IOException) { }
                await tool.DisposeAsync();
            }
            Log("done");
            return 0;
        }

        var tasks = Tasks.All.Where(t => options.Tasks.Length == 0 || options.Tasks.Contains(t.Id)).ToList();
        var trials = new JsonArray();
        var raw = Path.Combine(options.Out, "trials.jsonl");
        for (var round = 1; round <= options.Rounds; round++)
        {
            foreach (var task in tasks)
            {
                // Tool order rotates every round and task, so no tool always runs first on a fresh app state.
                var shift = (round + tasks.IndexOf(task)) % Math.Max(1, tools.Count);
                foreach (var tool in tools.Skip(shift).Concat(tools.Take(shift)))
                {
                    var trial = new JsonObject { ["round"] = round, ["task"] = task.Id, ["tool"] = tool.Name };
                    if (scene.Unavailable.Contains(task.App))
                    {
                        trial["status"] = "not measured";
                        trial["detail"] = task.App + " is not available in this sandbox";
                    }
                    else
                    {
                        try { await RunTrialAsync(scene, observer, tool, task, round, trial); }
                        catch (InvalidOperationException error)
                        {
                            trial["status"] = "invalid";
                            trial["detail"] = "bench setup: " + error.Message;
                        }
                        if (task.App == "notepad") scene.CloseNotepad();
                    }
                    trials.Add(trial);
                    File.AppendAllText(raw, trial.ToJsonString() + Environment.NewLine);
                    Log($"round {round} {task.Id} {tool.Name}: {trial["status"]} effect={trial["effect"]} claim={trial["claim"]} {trial["ms"]} ms calls={trial["calls"]}");
                }
            }
        }
        foreach (var tool in tools)
        {
            File.WriteAllText(Path.Combine(options.Out, $"stderr-{tool.Name.Replace(' ', '-').ToLowerInvariant()}.txt"), tool.Client.StandardError);
            // NexusWindows' own record of its failed calls (cause, engine version), for diagnosis.
            if (tool is NexusWindowsTool)
                try { File.WriteAllText(Path.Combine(options.Out, $"logs-{tool.Name.Replace(' ', '-').ToLowerInvariant()}.txt"), (await tool.Client.CallAsync("logs", new JsonObject { ["count"] = 40, ["errors_only"] = true })).Text); }
                catch (IOException) { }
            await tool.DisposeAsync();
        }
        environment["labRestarts"] = scene.LabRestarts;
        var results = new JsonObject { ["environment"] = environment, ["tasks"] = new JsonArray([.. tasks.Select(t => (JsonNode)new JsonObject { ["id"] = t.Id, ["description"] = t.Description })]), ["trials"] = trials };
        File.WriteAllText(Path.Combine(options.Out, "results.json"), results.ToJsonString(Indented));
        File.WriteAllText(Path.Combine(options.Out, "summary.md"), Report.Markdown(results));
        Log("done");
        return 0;
    }

    /// <summary>Starts the MCP servers of the tools named in the options; a tool that does not start is recorded, not fatal.</summary>
    static async Task<JsonObject> StartToolsAsync(RunOptions options, List<BenchTool> tools, Action<string> Log)
    {
        var toolInfo = new JsonObject();
        foreach (var name in options.Tools)
        {
            BenchTool tool = name switch
            {
                "nexuswindows" => new NexusWindowsTool(options.Nexus),
                "nexuswindows-medium" => new NexusWindowsTool(options.Nexus, medium: true),
                "nexuswindows-user" => new NexusWindowsTool(options.Nexus, normalUser: true),
                "cua" => new CuaTool(options.Cua),
                "windows-mcp" => new WindowsMcpTool(options.WindowsMcp, ["-I", "-m", "windows_mcp", "serve"]),
                _ => throw new ArgumentException("unknown tool " + name),
            };
            try
            {
                await tool.StartAsync();
                tools.Add(tool);
                toolInfo[tool.Name] = new JsonObject { ["server"] = tool.Client.ServerName, ["version"] = tool.Client.ServerVersion, ["tools"] = tool.Client.Tools.Count, ["integrity"] = $"0x{Native.IntegrityOf((uint)tool.Client.ProcessId):X}" };
                File.WriteAllText(Path.Combine(options.Out, $"tools-{name}.json"), tool.Client.Tools.ToJsonString(Indented));
                Log($"{tool.Name} started: {tool.Client.ServerName} {tool.Client.ServerVersion}, {tool.Client.Tools.Count} tools");
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or OperationCanceledException or System.ComponentModel.Win32Exception)
            {
                toolInfo[tool.Name] = new JsonObject { ["error"] = error.Message };
                Log($"{tool.Name} did not start: {error.Message}");
                await tool.DisposeAsync();
            }
        }
        return toolInfo;
    }

    static async Task RunTrialAsync(Scene scene, Observer observer, BenchTool tool, BenchTask task, int round, JsonObject trial)
    {
        var target = scene.Prepare(task, tool.Name.Split(' ')[0].ToLowerInvariant(), round);
        var placement = scene.Placement(target);
        trial["placement"] = placement;
        var intended = task.Minimized ? "minimized" : "covered";
        observer.Begin(scene.UserWindow, scene.Park);
        var watch = Stopwatch.StartNew();
        ToolRun result;
        var timedOut = false;
        try { result = await tool.RunAsync(task, target).WaitAsync(TimeSpan.FromSeconds(150)); }
        catch (TimeoutException)
        {
            timedOut = true;
            result = new ToolRun(Claims.Failed, tool.Client.Calls, "bench timeout after 150 s");
        }
        watch.Stop();
        var verdict = scene.Judge(task, target);
        var intrusion = observer.End();
        trial["status"] = placement == intended ? "valid" : "invalid";
        if (placement != intended) trial["detail"] = $"window was {placement} at the start, not {intended}";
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
        trial["injectedMouseEvents"] = intrusion.InjectedMouseEvents;
        trial["injectedKeyEvents"] = intrusion.InjectedKeyEvents;
        trial["cursorMaxDistancePx"] = intrusion.MaxCursorDistance;
        trial["cursorBackAtPark"] = intrusion.CursorBackAtPark;
        trial["foregroundChanges"] = new JsonArray([.. intrusion.ForegroundChanges.Select(c => (JsonNode)c)]);
        trial["foregroundAtEnd"] = intrusion.ForegroundAtEnd;
        trial["judge"] = verdict.Detail;
        trial["transcript"] = result.Transcript;
        if (timedOut)
        {
            // A tool that never answered is restarted, so the next trial starts from a working server.
            await tool.DisposeAsync();
            await tool.StartAsync();
        }
    }
}
