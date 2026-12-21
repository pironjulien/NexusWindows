// Windows pages campaign (13/12/2026): every useful Windows surface (Settings pages, Control Panel applets, MMC consoles,
// Task Manager, Explorer and properties dialogs, common dialogs) driven through NexusWindows' own MCP tools, one page
// at a time, in the disposable sandbox. Per page: open it (launch, or the bench for what only a gesture opens), read it
// (look), and for the pages with a representative setting, change it (act), check the REAL effect (registry value,
// file attribute), put it back (act again, the bench restoring directly only if that failed), close it. The same
// observer as the comparison measures the person's mouse, keyboard and foreground during the read and the change; the
// open is measured apart (a new window is shown by Windows itself). The hosting executable's manifest says whether
// the page needs elevation on a PC with UAC (requestedExecutionLevel, autoElevate).
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace NexusCompare;

internal static partial class Pages
{
    public static async Task<JsonObject> RunAsync(string catalogPath, string outFolder, Scene scene, Observer observer, McpClient nexus, string[] only, Action<string> log)
    {
        var catalog = JsonNode.Parse(File.ReadAllText(catalogPath))!.AsObject();
        var looks = Directory.CreateDirectory(Path.Combine(outFolder, "pages")).FullName;
        var results = new JsonArray();
        foreach (var page in (catalog["pages"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var id = page["id"]!.ToString();
            var category = page["category"]?.ToString() ?? "";
            if (only.Length > 0 && !only.Any(o => id.StartsWith(o, StringComparison.OrdinalIgnoreCase) || category.Equals(o, StringComparison.OrdinalIgnoreCase))) continue;
            JsonObject result;
            var transcript = new List<string>();
            try { result = await PageAsync(page, looks, scene, observer, nexus, transcript); }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                // A bench fault is recorded against the page and the campaign goes on.
                result = new JsonObject { ["id"] = id, ["category"] = category, ["verdict"] = "bench-error", ["detail"] = "bench: " + error.GetType().Name + ": " + error.Message, ["transcript"] = string.Join("\n", transcript) };
            }
            results.Add(result);
            File.AppendAllText(Path.Combine(outFolder, "pages.jsonl"), result.ToJsonString() + Environment.NewLine);
            log($"page {id}: {result["verdict"]} open={result["opened"]} lines={result["lines"]} change={result["change"]?["effect"]} {result["detail"]}");
        }
        return new JsonObject { ["pages"] = results };
    }

    static async Task<JsonObject> PageAsync(JsonObject page, string looks, Scene scene, Observer observer, McpClient nexus, List<string> transcript)
    {
        var id = page["id"]!.ToString();
        var result = new JsonObject { ["id"] = id, ["category"] = page["category"]?.ToString(), ["name"] = page["name"]?.ToString() };
        async Task<ToolResult> Call(string tool, JsonObject arguments)
        {
            var watch = Stopwatch.StartNew();
            transcript.Add($"> {tool} {arguments.ToJsonString()} (no answer yet)");
            var answer = await nexus.CallAsync(tool, arguments, 300);
            transcript.RemoveAt(transcript.Count - 1);
            transcript.Add($"> {tool} {arguments.ToJsonString()} ({watch.ElapsedMilliseconds} ms)\n< {(answer.IsError ? "[error] " : "")}{BenchTool.Clip(answer.Text, 4000)}");
            return answer;
        }
        var before = Native.TopLevelWindows().ToHashSet();
        var processesBefore = Process.GetProcesses().Select(p => p.Id).ToHashSet();
        Native.BringOwnWindowToFront(scene.UserWindow);
        Native.SetCursorPos(scene.Park.X, scene.Park.Y);
        var open = page["open"]!.AsObject();
        nint window = 0;
        var openWatch = Stopwatch.StartNew();
        observer.Begin(scene.UserWindow, scene.Park);
        if (open["launch"] is { } target)
        {
            var arguments = new JsonObject { ["app"] = target.ToString() };
            if (open["args"] is { } args) arguments["args"] = args.ToString();
            var launched = await Call("launch", arguments);
            result["launch"] = launched.IsError ? "error" : ((launched.Structured as JsonObject)?["status"] as JsonValue)?.ToString();
            window = WindowOf(launched.Structured);
        }
        else if (open["bench"] is { } command)
        {
            // Only a gesture opens it (a properties dialog, a common dialog of an app): the bench opens it, unmeasured.
            using var shell = Process.Start(new ProcessStartInfo("powershell.exe") { ArgumentList = { "-NoProfile", "-WindowStyle", "Hidden", "-Command", command.ToString() }, UseShellExecute = false, CreateNoWindow = true });
            result["launch"] = "bench";
        }
        var title = page["window"]?.ToString();
        var exact = page["windowExact"]?.GetValue<bool>() == true;
        // A Store app's inner CoreWindow carries the same title as its frame: the frame is the window agents see.
        bool Titled(nint h) => Native.ClassName(h) != "Windows.UI.Core.CoreWindow" && (title == null || (exact ? Native.WindowText(h) == title : Native.WindowText(h).Contains(title, StringComparison.OrdinalIgnoreCase)));
        var deadline = Stopwatch.StartNew();
        while ((window == 0 || !Native.IsWindow(window) || !Titled(window)) && deadline.ElapsedMilliseconds < 30000)
        {
            var found = Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && (title != null ? Titled(h) : !before.Contains(h) && Native.WindowText(h).Length > 0));
            if (found != 0) window = found;
            else await Task.Delay(250);
            if (window != 0 && title == null) break;
        }
        var openIntrusion = observer.End();
        result["openMs"] = openWatch.ElapsedMilliseconds;
        result["openTookForeground"] = openIntrusion.TookForeground;
        result["openTookMouse"] = openIntrusion.TookMouse;
        result["openTookKeyboard"] = openIntrusion.TookKeyboard;
        result["openIntrusion"] = Intrusion(openIntrusion);
        result["openForegroundAtEnd"] = openIntrusion.ForegroundAtEnd;
        if (window == 0 || !Native.IsWindow(window))
        {
            result["opened"] = false;
            result["verdict"] = "not-available";
            result["detail"] = "no window opened";
            result["transcript"] = string.Join("\n", transcript);
            Cleanup(scene, before, processesBefore, 0);
            return result;
        }
        result["opened"] = true;
        var pid = Native.ProcessOf(window);
        var image = ImagePath(pid);
        result["window"] = Native.Describe(window);
        result["host"] = image;
        result["elevation"] = Manifest.Level(image);
        result["windowIntegrity"] = $"0x{Native.IntegrityOf(pid):X}";
        Native.BringOwnWindowToFront(scene.UserWindow);
        await Task.Delay(1500); // let the page fill in

        // Read: the whole tree, as an agent would.
        Native.SetCursorPos(scene.Park.X, scene.Park.Y);
        observer.Begin(scene.UserWindow, scene.Park);
        var readWatch = Stopwatch.StartNew();
        var look = await Call("look", new JsonObject { ["window"] = (long)window });
        // Settings shows its Home page first and then the page asked for, later in a slow guest: read again once before
        // deciding that the address opened Home (the page does not exist here).
        if (page["category"]?.ToString() == "settings" && HomeShown(look.Text))
        {
            await Task.Delay(3000);
            readWatch.Restart();
            look = await Call("look", new JsonObject { ["window"] = (long)window });
        }
        result["readMs"] = readWatch.ElapsedMilliseconds;
        var readIntrusion = observer.End();
        File.WriteAllText(Path.Combine(looks, SafeName(id) + ".txt"), look.Text);
        var lines = look.Text.Split('\n').Count(l => l.Trim().Length > 0);
        result["lines"] = lines;
        result["readError"] = look.IsError ? BenchTool.Clip(look.Text, 300) : null;
        var anchors = (page["read"] as JsonArray ?? []).Select(a => a!.ToString()).ToList();
        var missing = anchors.Where(a => !look.Text.Contains(a, StringComparison.OrdinalIgnoreCase)).ToList();
        result["anchorsMissing"] = new JsonArray([.. missing.Select(m => (JsonNode)m)]);
        result["readIntrusion"] = Intrusion(readIntrusion);
        var readOk = !look.IsError && lines >= 3 && missing.Count == 0;

        string verdict = readOk ? "background" : "fails";
        string? detail = readOk ? null : look.IsError ? "look failed" : missing.Count > 0 ? "missing: " + string.Join(", ", missing) : "almost nothing read";
        if (readIntrusion.Any) { verdict = "intrusive"; detail = "the read touched the user's input or foreground"; }
        if (readOk && page["category"]?.ToString() == "settings" && HomeShown(look.Text)) { verdict = "not-available"; detail = "the address opens Settings' Home page here"; }

        if (readOk && page["change"] is JsonObject change)
        {
            var outcome = await ChangeAsync(change, window, scene, observer, Call);
            result["change"] = outcome;
            var effect = outcome["effect"]?.GetValue<bool>() == true;
            var claim = outcome["claim"]?.ToString();
            var intrusive = outcome["intrusive"]?.GetValue<bool>() == true;
            if (outcome["needsForeground"]?.GetValue<bool>() == true) { verdict = "needs-real-input"; detail = "a step has no background route here (hand-off)"; }
            else if (!effect) { verdict = "fails"; detail = "setting not changed: " + claim; }
            else if (intrusive) { verdict = "intrusive"; detail = "the change touched the user's input or foreground"; }
            else if (outcome["flash"]?.GetValue<bool>() == true) { verdict = "flash"; detail = "the page's window came in front for a moment, the user's window was given back"; }
            else if (claim is not (Claims.Verified or Claims.Done)) { verdict = "background"; detail = "changed, but the tool's claim was " + claim; }
        }
        result["verdict"] = verdict;
        result["detail"] = detail;
        result["fallback"] = page["fallback"]?.DeepClone();
        result["transcript"] = string.Join("\n", transcript);
        Cleanup(scene, before, processesBefore, window, async w => await Call("window", new JsonObject { ["action"] = "close", ["window"] = (long)w }));
        return result;
    }

    static async Task<JsonObject> ChangeAsync(JsonObject change, nint window, Scene scene, Observer observer, Func<string, JsonObject, Task<ToolResult>> call)
    {
        var outcome = new JsonObject();
        var verify = change["verify"]!.AsObject();
        var original = Read(verify);
        outcome["before"] = original;
        Native.BringOwnWindowToFront(scene.UserWindow);
        Native.SetCursorPos(scene.Park.X, scene.Park.Y);
        observer.Begin(scene.UserWindow, scene.Park);
        var watch = Stopwatch.StartNew();
        var claim = await CallsAsync(change["calls"] as JsonArray ?? [], window, call, outcome);
        var expected = verify["equals"]?.ToString();
        string? now = null;
        var wait = Stopwatch.StartNew();
        while (wait.ElapsedMilliseconds < 4000) { now = Read(verify); if (now == expected) break; await Task.Delay(200); }
        outcome["ms"] = watch.ElapsedMilliseconds;
        var intrusion = observer.End();
        outcome["after"] = now;
        outcome["effect"] = now == expected && now != original;
        outcome["claim"] = claim;
        outcome["intrusion"] = Intrusion(intrusion);
        // The page's own process, or the user's window lost at the end: a window of an unrelated Windows process that
        // popped up meanwhile (rgnupdt.exe's console, seen once) is recorded but not counted against the page.
        var own = ProcessName(Native.ProcessOf(window));
        outcome["intrusive"] = intrusion.TookMouse || intrusion.TookKeyboard || !intrusion.ForegroundKept;
        // The page's own window came in front for a moment and the user's window was given back: reported apart.
        outcome["flash"] = intrusion.ForegroundKept && intrusion.ForegroundChanges.Any(c => own.Length > 0 && c.Contains(" " + own + ": ", StringComparison.OrdinalIgnoreCase));
        // Put it back with the tool, as an agent would; the bench restores directly only if that failed.
        if (change["restore"] is JsonObject restore && now != original)
        {
            var target = window;
            if (restore["reopen"]?.GetValue<bool>() == true || !Native.IsWindow(window)) target = 0;
            var restoreClaim = await CallsAsync(restore["calls"] as JsonArray ?? [], target, call, new JsonObject());
            var back = Stopwatch.StartNew();
            while (back.ElapsedMilliseconds < 4000 && Read(verify) != original) await Task.Delay(200);
            outcome["restoredByTool"] = Read(verify) == original;
            outcome["restoreClaim"] = restoreClaim;
        }
        if (Read(verify) != original) { Write(verify, original); outcome["restoredByBench"] = Read(verify) == original; }
        return outcome;
    }

    // Each call: look the window (the page's own, or a dialog by a part of its title), then act with its steps.
    static async Task<string> CallsAsync(JsonArray calls, nint window, Func<string, JsonObject, Task<ToolResult>> call, JsonObject outcome)
    {
        var claim = Claims.Verified;
        foreach (var item in calls.OfType<JsonObject>())
        {
            JsonNode target = item["window"] is { } named ? named.DeepClone() : (long)window;
            if (item["launch"] is { } relaunch)
            {
                var again = new JsonObject { ["app"] = relaunch.ToString() };
                if (item["launchArgs"] is { } relaunchArgs) again["args"] = relaunchArgs.ToString();
                await call("launch", again);
                await Task.Delay(1500);
            }
            if (item["wait"] is { } pause) await Task.Delay(pause.GetValue<int>());
            var look = await call("look", new JsonObject { ["window"] = target });
            if (look.IsError) return Claims.Failed;
            var observation = ((look.Structured as JsonObject)?["observation"] as JsonValue)?.ToString() ?? ((look.Structured as JsonObject)?["observationId"] as JsonValue)?.ToString()
                ?? Regex.Match(look.Text, @"· observation (\S+)").Groups[1].Value;
            var steps = item["steps"]!.DeepClone().AsArray();
            // "pick": the nth element of a role and name in THIS look, by its number, as an agent picks one of two
            // identical buttons (Environment Variables' two "New...") or an unnamed field (regedit's address bar).
            foreach (var step in steps.OfType<JsonObject>())
            {
                if (step["pick"] is not JsonObject pick) continue;
                var role = pick["role"]!.ToString(); var name = pick["name"]?.ToString() ?? "";
                var found = look.Text.Split('\n').Select(l => Regex.Match(l, "^\\[(\\d+)\\] (\\S+) \"([^\"]*)\"")).Where(m => m.Success && m.Groups[2].Value == role && m.Groups[3].Value == name).ToList();
                var nth = pick["nth"]?.GetValue<int>() ?? 1;
                step.Remove("pick");
                if (found.Count >= nth) step["target"] = "[" + found[nth - 1].Groups[1].Value + "]";
            }
            var arguments = new JsonObject { ["steps"] = steps };
            if (observation is { Length: > 0 }) arguments["observation"] = observation; else arguments["window"] = target.DeepClone();
            var act = await call("act", arguments);
            if ((act.Structured as JsonObject)?["handOff"] is not null || act.Text.Contains("\"needsForeground\":true", StringComparison.Ordinal)) outcome["needsForeground"] = true;
            var marks = act.IsError ? Claims.Failed : NexusWindowsTool.FromMarks(act.Text);
            if (marks == Claims.Failed) return Claims.Failed;
            if (marks == Claims.Uncertain) claim = Claims.Uncertain;
            await Task.Delay(400);
        }
        return claim;
    }

    // ---- Real effects ----
    static string? Read(JsonObject verify)
    {
        if (verify["registry"] is { } key)
        {
            var value = Registry.GetValue(key.ToString(), verify["value"]?.ToString() ?? "", null);
            // "default": what Windows uses while the value is absent, so absent and that value are the same state.
            return value switch { null => verify["default"]?.ToString(), byte[] bytes => Convert.ToHexString(bytes), string[] many => string.Join("|", many), _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) };
        }
        if (verify["file"] is { } file)
            return File.Exists(file.ToString()) ? ((File.GetAttributes(file.ToString()) & FileAttributes.ReadOnly) != 0 ? "readonly" : "writable") : null;
        throw new InvalidOperationException("unknown verify kind");
    }
    static void Write(JsonObject verify, string? value)
    {
        if (verify["registry"] is { } key)
        {
            var (hive, path) = Split(key.ToString());
            using var opened = hive.CreateSubKey(path, true);
            var name = verify["value"]?.ToString() ?? "";
            if (value == null || value == verify["default"]?.ToString() && opened.GetValue(name) is null) { opened.DeleteValue(name, false); return; }
            var kind = opened.GetValueNames().Contains(name) ? opened.GetValueKind(name) : RegistryValueKind.String;
            object data = kind switch { RegistryValueKind.DWord => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture), RegistryValueKind.QWord => long.Parse(value, System.Globalization.CultureInfo.InvariantCulture), RegistryValueKind.Binary => Convert.FromHexString(value), RegistryValueKind.MultiString => value.Split('|'), _ => value };
            opened.SetValue(name, data, kind);
            return;
        }
        if (verify["file"] is { } file && value != null)
        {
            var attributes = File.GetAttributes(file.ToString());
            File.SetAttributes(file.ToString(), value == "readonly" ? attributes | FileAttributes.ReadOnly : attributes & ~FileAttributes.ReadOnly);
        }
    }
    static (RegistryKey Hive, string Path) Split(string key)
    {
        var slash = key.IndexOf('\\');
        var hive = key[..slash].ToUpperInvariant() switch { "HKEY_CURRENT_USER" or "HKCU" => Registry.CurrentUser, "HKEY_LOCAL_MACHINE" or "HKLM" => Registry.LocalMachine, _ => throw new InvalidOperationException("hive " + key) };
        return (hive, key[(slash + 1)..]);
    }

    // ---- Helpers ----
    static bool HomeShown(string look) => Regex.IsMatch(look, "listitem \"(Accueil|Home)\" selected=true");
    static nint WindowOf(JsonNode? structured)
    {
        var window = structured as JsonObject;
        var first = (window?["windows"] as JsonArray)?.FirstOrDefault() as JsonObject;
        foreach (var candidate in new[] { window?["bound"], (window?["window"] as JsonObject)?["id"], window?["window"], first?["id"] })
            if (candidate is JsonValue v && v.TryGetValue<long>(out var id) && id != 0) return (nint)id;
        return 0;
    }
    static string ProcessName(uint pid)
    {
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch (ArgumentException) { return ""; }
    }
    static JsonObject Intrusion(Intrusion i) => new()
    {
        ["foregroundKept"] = i.ForegroundKept, ["foregroundAtEnd"] = i.ForegroundAtEnd,
        ["tookMouse"] = i.TookMouse, ["tookKeyboard"] = i.TookKeyboard, ["tookForeground"] = i.TookForeground,
        ["injectedMouseEvents"] = i.InjectedMouseEvents, ["injectedKeyEvents"] = i.InjectedKeyEvents, ["cursorMaxDistancePx"] = i.MaxCursorDistance,
        ["foregroundChanges"] = new JsonArray([.. i.ForegroundChanges.Select(c => (JsonNode)c)]),
    };
    static string ImagePath(uint pid)
    {
        try { using var p = Process.GetProcessById((int)pid); return p.MainModule?.FileName ?? ""; }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { return ""; }
    }
    [GeneratedRegex(@"[^A-Za-z0-9._-]+")] private static partial Regex Unsafe();
    static string SafeName(string id) => Unsafe().Replace(id, "_");

    // Closes what the page opened: the tool's own close first, then WM_CLOSE, then the new processes it started
    // (never Explorer or a process that was there before).
    static void Cleanup(Scene scene, HashSet<nint> before, HashSet<int> processesBefore, nint window, Func<nint, Task>? close = null)
    {
        if (window != 0 && Native.IsWindow(window) && close != null) { try { close(window).Wait(15000); } catch (AggregateException) { } }
        Thread.Sleep(500);
        foreach (var h in Native.TopLevelWindows().Where(h => !before.Contains(h) && Native.IsWindowVisible(h))) Native.PostMessage(h, Native.WmClose, 0, 0);
        Thread.Sleep(800);
        foreach (var p in Process.GetProcesses())
        {
            if (processesBefore.Contains(p.Id)) { p.Dispose(); continue; }
            var name = p.ProcessName.ToLowerInvariant();
            if (name is "mmc" or "systemsettings" or "rundll32" or "control" or "taskmgr" or "regedit" or "msconfig" or "msinfo32" or "resmon" or "perfmon" or "dxdiag" or "notepad" or "charmap" or "systempropertiesadvanced" or "systempropertiescomputername" or "systempropertiesperformance" or "systempropertiesprotection" or "systempropertiesremote" or "systempropertieshardware" or "netplwiz" or "dfrgui" or "cleanmgr" or "colorcpl" or "cttune" or "iscsicpl" or "odbcad32" or "winver" or "fsquirt" or "wf" or "sigverif" or "dpiscaling" or "eudcedit" or "magnify" or "osk" or "powershell")
                try { p.Kill(true); } catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            p.Dispose();
        }
        Native.BringOwnWindowToFront(scene.UserWindow);
    }
}

// requestedExecutionLevel and autoElevate of an executable's embedded manifest: whether its windows run elevated on a
// PC with UAC (requireAdministrator, highestAvailable for an administrator, or autoElevate).
internal static unsafe partial class Manifest
{
    [System.Runtime.InteropServices.LibraryImport("kernel32.dll", EntryPoint = "LoadLibraryExW", StringMarshalling = System.Runtime.InteropServices.StringMarshalling.Utf16)] private static partial nint LoadLibraryEx(string path, nint file, uint flags);
    [System.Runtime.InteropServices.LibraryImport("kernel32.dll", EntryPoint = "FindResourceW")] private static partial nint FindResource(nint module, nint name, nint type);
    [System.Runtime.InteropServices.LibraryImport("kernel32.dll")] private static partial nint LoadResource(nint module, nint resource);
    [System.Runtime.InteropServices.LibraryImport("kernel32.dll")] private static partial nint LockResource(nint data);
    [System.Runtime.InteropServices.LibraryImport("kernel32.dll")] private static partial uint SizeofResource(nint module, nint resource);
    [System.Runtime.InteropServices.LibraryImport("kernel32.dll")][return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] private static partial bool FreeLibrary(nint module);

    public static string Level(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "unknown";
        var module = LoadLibraryEx(path, 0, 0x2 | 0x20); // as datafile, as image resource
        if (module == 0) return "unknown";
        try
        {
            var resource = FindResource(module, 1, 24);
            if (resource == 0) return "asInvoker (no manifest)";
            var text = System.Text.Encoding.UTF8.GetString((byte*)LockResource(LoadResource(module, resource)), (int)SizeofResource(module, resource));
            var level = Regex.Match(text, "requestedExecutionLevel[^>]*level=[\"'](\\w+)").Groups[1].Value;
            var auto = Regex.IsMatch(text, "<autoElevate[^>]*>\\s*true", RegexOptions.IgnoreCase);
            return (level.Length > 0 ? level : "asInvoker") + (auto ? " + autoElevate" : "");
        }
        finally { FreeLibrary(module); }
    }
}
