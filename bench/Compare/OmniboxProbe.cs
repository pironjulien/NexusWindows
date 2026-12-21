// Omnibox probe (bench/run.ps1 -Suite omnibox): which part of typing an address in a covered Edge's address bar brings
// Edge in front? Each scenario starts a fresh Edge as the WindowsAgentArena tasks do (OpenEdge), covers it with the
// user's window, then lets NexusWindows (or the bench itself, for the direct routes) do one thing; the observer records
// every foreground change and injected input.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal static class OmniboxProbe
{
    const string Address = "edge://settings/privacy";

    public static async Task<JsonObject> RunAsync(Scene scene, Observer observer, McpClient nexus, string[] only, Action<string> log)
    {
        var rows = new JsonArray();
        var omnibox = $"edit:{"Barre d’adresse et de recherche"}";
        Task<string> Act(nint hwnd, params JsonObject[] steps) => ActWith(hwnd, false, steps);
        async Task<string> ActWith(nint hwnd, bool foreground, params JsonObject[] steps)
        {
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd, ["format"] = "json" }, 60);
            var observation = look.Structured?["observation"]?.ToString();
            var args = new JsonObject { ["steps"] = new JsonArray([.. steps.Select(s => (JsonNode)s)]) };
            if (foreground) args["foreground"] = true;
            if (observation is { Length: > 0 }) args["observation"] = observation;
            var act = await nexus.CallAsync("act", args, 60);
            var first = act.Text.Split('\n')[0];
            var handOff = act.Text.Contains("\"handOff\"", StringComparison.Ordinal) ? "[handOff] " : "";
            var status = System.Text.RegularExpressions.Regex.Match(first, "\"status\":\"(\\w+)\"").Groups[1].Value;
            return handOff + status + " " + (first.Length > 300 ? first[..300] : first) + (act.Structured?["firstActivation"] is { } fa ? " [firstActivation " + fa + "]" : "");
        }
        async Task<string> Launch(string exe, string args)
        {
            if (!File.Exists(exe)) return "not measured: " + exe + " is not in the sandbox";
            observer.Mark("launch");
            var launched = await nexus.CallAsync("launch", new JsonObject { ["app"] = exe, ["args"] = args, ["then"] = "none" }, 90);
            observer.Mark("launch returned");
            var data = launched.Structured ?? (System.Text.RegularExpressions.Regex.Match(launched.Text, "^\\{.*\\}", System.Text.RegularExpressions.RegexOptions.Multiline) is { Success: true } m ? JsonNode.Parse(m.Value) as JsonObject : null);
            var foreground = data?["foreground"]?.ToJsonString() ?? "(no foreground report)";
            return "foregroundReturned " + (data?["foregroundReturned"]?.ToString() ?? "?") + " :: " + foreground + " :: " + launched.Text.Split('\n')[0][..Math.Min(400, launched.Text.Split('\n')[0].Length)];
        }
        string StartDirect(string exe, string args, short show)
        {
            observer.Mark("start show " + show);
            var startup = new Native.LaunchStartupInfo { cb = System.Runtime.InteropServices.Marshal.SizeOf<Native.LaunchStartupInfo>(), dwFlags = 1, wShowWindow = show };
            var ok = Native.CreateLaunchProcess(null, ("\"" + exe + "\" " + args + "\0").ToCharArray(), 0, 0, false, 0, 0, null, ref startup, out var info);
            if (ok) { Native.CloseLaunchHandle(info.hThread); Native.CloseLaunchHandle(info.hProcess); }
            Thread.Sleep(5000);
            return ok ? "started pid " + info.dwProcessId : "CreateProcess failed " + System.Runtime.InteropServices.Marshal.GetLastWin32Error();
        }
        string StartWmi(string exe, string args, int show)
        {
            observer.Mark("wmi create");
            var command = "$s = New-CimInstance -ClassName Win32_ProcessStartup -ClientOnly -Property @{ ShowWindow = [uint16]" + show + " }; "
                + "(Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = '\"" + exe + "\" " + args + "'; ProcessStartupInformation = $s }).ReturnValue";
            using var ps = Process.Start(new ProcessStartInfo("powershell.exe") { ArgumentList = { "-NoProfile", "-Command", command }, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
            var output = ps.StandardOutput.ReadToEnd().Trim(); ps.WaitForExit(30000);
            Thread.Sleep(5000);
            return "WMI ReturnValue " + output;
        }
        string StartTask(string exe, string args)
        {
            observer.Mark("task run");
            var create = new ProcessStartInfo("schtasks.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in new[] { "/Create", "/TN", "NexusProbeLaunch", "/TR", "\"" + exe + "\" " + args, "/SC", "ONCE", "/ST", "23:59", "/IT", "/F" }) create.ArgumentList.Add(a);
            using (var p = Process.Start(create)!) { p.WaitForExit(20000); }
            var run = new ProcessStartInfo("schtasks.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in new[] { "/Run", "/TN", "NexusProbeLaunch" }) run.ArgumentList.Add(a);
            string output;
            using (var p = Process.Start(run)!) { output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd(); p.WaitForExit(20000); }
            Thread.Sleep(5000);
            return "schtasks: " + output.Trim();
        }
        async Task<string> SaveAs(nint hwnd, bool? attached)
        {
            string lockResult = "";
            if (attached is { } attach) lockResult = "lock " + ForegroundLock(true, attach) + " ";
            observer.Mark("type and ctrl+s");
            var a = await Act(hwnd, new JsonObject { ["kind"] = "typeText", ["target"] = "Éditeur de texte", ["text"] = "x" }, new JsonObject { ["kind"] = "key", ["key"] = "ctrl+s" });
            await Task.Delay(2500);
            if (attached is { } again) lockResult += "unlock " + ForegroundLock(false, again);
            var pid = Native.ProcessOf(hwnd);
            foreach (var dialog in Native.TopLevelWindows().Where(h => Native.ClassName(h) == "#32770" && Native.ProcessOf(h) == pid)) Native.PostMessage(dialog, Native.WmClose, 0, 0);
            return lockResult + " :: " + a;
        }
        // The user's gesture, then whether its window came in front (within 2 s); the window is closed afterwards.
        string Gesture(string what)
        {
            observer.Mark("user gesture " + what);
            Func<nint, bool> match;
            if (what == "winr")
            {
                Native.keybd_event(0x5B, 0, 0, 0); Native.keybd_event(0x52, 0, 0, 0); Native.keybd_event(0x52, 0, 2, 0); Native.keybd_event(0x5B, 0, 2, 0);
                match = h => Native.ClassName(h) == "#32770" && WaaScene.ProcessIs(h, "explorer");
            }
            else
            {
                scene.Cover.Send(what);
                match = what == "own" ? h => Native.WindowText(h) == "User's own second window" : h => Native.ClassName(h) == "NexusCompareProbeWindow";
            }
            var clock = Stopwatch.StartNew(); nint seen = 0;
            while (clock.ElapsedMilliseconds < 2000)
            {
                var front = Native.GetForegroundWindow();
                if (front != 0 && match(Win32Root(front))) return "front: True after " + clock.ElapsedMilliseconds + " ms" + Close(Win32Root(front));
                seen = Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && match(h));
                Thread.Sleep(20);
            }
            return "front: False (" + (seen == 0 ? "window not shown" : "shown behind") + ", in front: " + Native.Describe(Native.GetForegroundWindow()) + ")" + Close(seen);
            static nint Win32Root(nint h) => h;
            static string Close(nint h) { if (h != 0) Native.PostMessage(h, Native.WmClose, 0, 0); return ""; }
        }
        async Task<string> UserGesture(bool? locked, string what)
        {
            var result = locked == true ? "lock " + ForegroundLock(true, false) + " :: " : "";
            try { result += Gesture(what); }
            finally { if (locked == true) result += " :: unlock " + ForegroundLock(false, false); }
            await Task.Delay(1500);
            Native.BringOwnWindowToFront(scene.UserWindow);
            return result;
        }
        static string LockMarker() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nexus", "foreground-lock.pid");
        // A real act (type, then Ctrl+S: Save As opens) and the user's gesture as soon as the engine's lock is set.
        async Task<string> UserGestureDuringAct(nint hwnd, string what)
        {
            var act = Act(hwnd, new JsonObject { ["kind"] = "typeText", ["target"] = "Éditeur de texte", ["text"] = "x" }, new JsonObject { ["kind"] = "key", ["key"] = "ctrl+s" });
            var clock = Stopwatch.StartNew();
            while (!File.Exists(LockMarker()) && !act.IsCompleted && clock.ElapsedMilliseconds < 10000) await Task.Delay(5);
            var during = File.Exists(LockMarker());
            var gesture = Gesture(what);
            var a = await act;
            await Task.Delay(1500);
            foreach (var dialog in Native.TopLevelWindows().Where(h => Native.ClassName(h) == "#32770" && Native.ProcessOf(h) == Native.ProcessOf(hwnd))) Native.PostMessage(dialog, Native.WmClose, 0, 0);
            Native.BringOwnWindowToFront(scene.UserWindow);
            return "lock seen during the act: " + during + " :: " + gesture + " :: " + (a.Length > 200 ? a[..200] : a);
        }
        // The engine killed while its act holds the lock: is the lock left (the user's own spawned program then stays
        // behind), and does the next engine release it at its start?
        async Task<string> EngineKilledDuringAct(nint hwnd)
        {
            var engines = Process.GetProcessesByName("NexusWindows");
            var exe = engines.Select(p => { try { return p.MainModule?.FileName; } catch (System.ComponentModel.Win32Exception) { return null; } }).FirstOrDefault(f => f != null && f.Contains("engine", StringComparison.OrdinalIgnoreCase))
                ?? engines.Select(p => { try { return p.MainModule?.FileName; } catch (System.ComponentModel.Win32Exception) { return null; } }).FirstOrDefault(f => f != null);
            var act = Act(hwnd, new JsonObject { ["kind"] = "typeText", ["target"] = "Éditeur de texte", ["text"] = "x" }, new JsonObject { ["kind"] = "key", ["key"] = "ctrl+s" });
            var clock = Stopwatch.StartNew();
            while (!File.Exists(LockMarker()) && clock.ElapsedMilliseconds < 10000) await Task.Delay(5);
            var during = File.Exists(LockMarker());
            observer.Mark("engine killed");
            foreach (var engine in Process.GetProcessesByName("NexusWindows")) { try { engine.Kill(true); engine.WaitForExit(5000); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { } finally { engine.Dispose(); } }
            try { await act; } catch (Exception e) when (e is not OutOfMemoryException) { }
            var markerLeft = File.Exists(LockMarker());
            var afterKill = Gesture("spawn");
            await Task.Delay(1500);
            Native.BringOwnWindowToFront(scene.UserWindow);
            string recovery = "no engine path";
            if (exe != null)
            {
                using var next = Process.Start(new ProcessStartInfo(exe) { ArgumentList = { "--mcp", "--agent", "claude" }, UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true })!;
                await Task.Delay(3000);
                recovery = "next engine started; marker left after its start: " + File.Exists(LockMarker());
                try { next.Kill(true); } catch (InvalidOperationException) { }
            }
            var afterRecovery = Gesture("spawn");
            foreach (var dialog in Native.TopLevelWindows().Where(h => Native.ClassName(h) == "#32770" && Native.ProcessOf(h) == Native.ProcessOf(hwnd))) Native.PostMessage(dialog, Native.WmClose, 0, 0);
            Native.BringOwnWindowToFront(scene.UserWindow);
            return $"lock seen during the act: {during} :: marker left after the kill: {markerLeft} :: user's program after the kill: {afterKill} :: {recovery} :: user's program after recovery: {afterRecovery}";
        }
        async Task<string> FolderOptions(bool space, bool tvm = false)
        {
            const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            Microsoft.Win32.Registry.SetValue(key, "Hidden", 2, Microsoft.Win32.RegistryValueKind.DWord);
            foreach (var old in Native.TopLevelWindows().Where(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"))) Native.PostMessage(old, Native.WmClose, 0, 0);
            Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,Options_RunDLL 7") { UseShellExecute = false })?.Dispose();
            var dialog = WaaScene.WaitWindow(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"), 15000);
            if (dialog == 0) return "Folder Options did not open";
            await Task.Delay(1500);
            // The user's window back in front, then the user types in it (their input, not the dialog's).
            Native.BringOwnWindowToFront(scene.UserWindow);
            await Task.Delay(300);
            Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
            await Task.Delay(500);
            observer.End(); observer.Begin(scene.UserWindow, scene.Park); // the measure starts here, after the bench's own gestures
            var root = System.Windows.Automation.AutomationElement.FromHandle(dialog);
            var item = root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, "Afficher les fichiers, dossiers et lecteurs cachés"));
            if (item == null) return "option not found";
            var patterns = string.Join(",", item.GetSupportedPatterns().Select(p => p.ProgrammaticName));
            string how;
            observer.Mark("select");
            var tree = (nint)item.Current.NativeWindowHandle;
            if (tree == 0) tree = FindChild(dialog, "SysTreeView32");
            if (tvm)
            {
                // UIA_LegacyIAccessibleChildIdPropertyId (30091); the managed client has no LegacyIAccessible pattern.
                var property = System.Windows.Automation.AutomationProperty.LookupById(30091);
                var raw = property != null ? item.GetCurrentPropertyValue(property, true) : null;
                var childId = raw is int id ? id : -1;
                var hItem = childId > 0 ? Native.SendMessage(tree, 0x112A /* TVM_MAPACCIDTOHTREEITEM */, childId, 0) : 0;
                var selected = hItem != 0 ? Native.SendMessage(tree, 0x110B /* TVM_SELECTITEM */, 9 /* TVGN_CARET */, hItem) : 0;
                how = $"childId {childId} hItem {hItem} TVM_SELECTITEM {selected}";
            }
            else if (item.TryGetCurrentPattern(System.Windows.Automation.SelectionItemPattern.Pattern, out var sel)) { ((System.Windows.Automation.SelectionItemPattern)sel).Select(); how = "Select"; }
            else how = "no SelectionItem";
            await Task.Delay(600);
            if (space && tree != 0)
            {
                observer.Mark("space");
                Native.PostMessage(tree, 0x0100, 0x20, 0x00390001); Native.PostMessage(tree, 0x0101, 0x20, unchecked((nint)0xC0390001));
                await Task.Delay(600);
                var ok = FindChild(dialog, "Button", "OK");
                observer.Mark("ok");
                if (ok != 0) Native.PostMessage(ok, 0x00F5 /* BM_CLICK */, 0, 0);
                await Task.Delay(1500);
            }
            var state = "?";
            try { state = item.TryGetCurrentPattern(System.Windows.Automation.SelectionItemPattern.Pattern, out var s2) ? "selected " + ((System.Windows.Automation.SelectionItemPattern)s2).Current.IsSelected : "?"; } catch (System.Windows.Automation.ElementNotAvailableException) { state = "gone"; }
            var hidden = Microsoft.Win32.Registry.GetValue(key, "Hidden", null);
            foreach (var d in Native.TopLevelWindows().Where(h => h == dialog)) Native.PostMessage(d, Native.WmClose, 0, 0);
            return $"patterns {patterns} :: {how} :: item {state} :: Hidden = {hidden} :: tree {tree}";
        }
        async Task<string> FolderOptionsNexus()
        {
            const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            Microsoft.Win32.Registry.SetValue(key, "Hidden", 2, Microsoft.Win32.RegistryValueKind.DWord);
            Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,Options_RunDLL 7") { UseShellExecute = false })?.Dispose();
            var dialog = WaaScene.WaitWindow(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"), 15000);
            if (dialog == 0) return "Folder Options did not open";
            await Task.Delay(1500);
            Native.BringOwnWindowToFront(scene.UserWindow);
            await Task.Delay(300);
            Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
            await Task.Delay(500);
            observer.End(); observer.Begin(scene.UserWindow, scene.Park);
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)dialog, ["detail"] = "full", ["format"] = "json" }, 60);
            var elements = look.Structured?["observation"] is JsonObject o && o["elements"] is JsonArray a ? a : look.Structured?["elements"] as JsonArray;
            var dump = new List<string>();
            var byIndex = elements?.OfType<JsonObject>().Where(e => e["index"] != null).GroupBy(e => e["index"]!.ToString()).ToDictionary(g => g.Key, g => g.First()) ?? [];
            var radio = elements?.OfType<JsonObject>().FirstOrDefault(e => (e["name"]?.ToString() ?? "").StartsWith("Afficher les fichiers, dossiers et lecteurs", StringComparison.Ordinal));
            for (var e = radio; e != null && dump.Count < 6; e = e["parent"] != null && byIndex.TryGetValue(e["parent"]!.ToString(), out var p) ? p : null) dump.Add(e.ToJsonString());
            var observation = look.Structured?["observation"]?.ToString();
            observer.Mark("click");
            var args = new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["kind"] = "click", ["target"] = "radio:Afficher les fichiers, dossiers et lecteurs cachés" }, new JsonObject { ["kind"] = "click", ["target"] = "button:OK" }) };
            if (observation is { Length: > 0 }) args["observation"] = observation; else args["window"] = (long)dialog;
            var act = await nexus.CallAsync("act", args, 60);
            await Task.Delay(1500);
            var hidden = Microsoft.Win32.Registry.GetValue(key, "Hidden", null);
            foreach (var d in Native.TopLevelWindows().Where(h => h == dialog)) Native.PostMessage(d, Native.WmClose, 0, 0);
            return "structured: " + (look.Structured?.ToJsonString() is { } js ? js[..Math.Min(300, js.Length)] : "none") + " :: chain: " + string.Join(" <- ", dump) + " :: act: " + act.Text.Split('\n')[0] + " :: Hidden = " + hidden;
        }
        // hidden-*: the direct routes to « show hidden files » (WindowsAgentArena explorer-show-hidden-files), judged by a
        // File Explorer window open on a folder that holds a hidden file: does the window list it afterwards (its UI
        // Automation tree), and what does the registry say?
        //   reg-none / reg-setting / reg-assoc: Hidden = 1 written, then nothing / WM_SETTINGCHANGE « ShellState »
        //     broadcast / SHChangeNotify(SHCNE_ASSOCCHANGED).
        //   api: SHGetSetSettings(SSF_SHOWALLOBJECTS, set), the shell's own documented setter.
        //   api-open: the same while Folder Options is open, then its OK: does the dialog write its own state back?
        //   tree: Folder Options open; the option's tree item found from its UI Automation runtime id (MSAA child id
        //     mapped by TVM_MAPACCIDTOHTREEITEM), selected by TVM_SELECTITEM (sent), Space posted to the tree, then OK
        //     by WM_COMMAND IDOK sent to the dialog; state images read before and after.
        const string HiddenProbeFolder = @"C:\ProbeHidden";
        const string HiddenProbeFile = "hiddenprobe.nxp";
        nint HiddenProbeExplorer()
        {
            foreach (var old in Native.TopLevelWindows().Where(h => Native.ClassName(h) == "CabinetWClass")) Native.PostMessage(old, Native.WmClose, 0, 0);
            foreach (var old in Native.TopLevelWindows().Where(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"))) Native.PostMessage(old, Native.WmClose, 0, 0);
            Thread.Sleep(800);
            Directory.CreateDirectory(HiddenProbeFolder);
            File.WriteAllText(Path.Combine(HiddenProbeFolder, "visible.nxp"), "v");
            var hidden = Path.Combine(HiddenProbeFolder, HiddenProbeFile);
            if (!File.Exists(hidden)) File.WriteAllText(hidden, "h");
            File.SetAttributes(hidden, FileAttributes.Hidden);
            // The starting state through the shell's own setter, so File Explorer's cached state follows it.
            HiddenProbeNative.SetShowAll(false);
            HiddenProbeNative.Broadcast();
            Thread.Sleep(800);
            return WaaScene.OpenExplorer(HiddenProbeFolder);
        }
        static string HiddenListed(nint explorer)
        {
            try
            {
                var root = System.Windows.Automation.AutomationElement.FromHandle(explorer);
                var found = root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, HiddenProbeFile)) != null;
                var visible = root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, "visible.nxp")) != null;
                return $"hidden listed {found} (visible listed {visible})";
            }
            catch (System.Windows.Automation.ElementNotAvailableException) { return "explorer gone"; }
        }
        async Task<string> HiddenListedWithin(nint explorer, int ms)
        {
            var clock = Stopwatch.StartNew();
            var last = HiddenListed(explorer);
            while (!last.StartsWith("hidden listed True", StringComparison.Ordinal) && clock.ElapsedMilliseconds < ms) { await Task.Delay(200); last = HiddenListed(explorer); }
            return last + $" after {clock.ElapsedMilliseconds} ms";
        }
        static object? HiddenValue() => Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", null);
        void UserTypesFirst()
        {
            Native.BringOwnWindowToFront(scene.UserWindow);
            Thread.Sleep(300);
            Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
            Thread.Sleep(500);
            observer.End(); observer.Begin(scene.UserWindow, scene.Park); // the measure starts here, after the bench's own gestures
        }
        async Task<string> HiddenRegistry(string notify)
        {
            var explorer = HiddenProbeExplorer();
            var start = HiddenListed(explorer) + ", Hidden = " + HiddenValue();
            UserTypesFirst();
            observer.Mark("write");
            Microsoft.Win32.Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 1, Microsoft.Win32.RegistryValueKind.DWord);
            if (notify == "setting") HiddenProbeNative.Broadcast();
            if (notify == "assoc") HiddenProbeNative.SHChangeNotify(0x08000000, 0, 0, 0);
            if (notify == "api") HiddenProbeNative.SetShowAll(true);
            var after = await HiddenListedWithin(explorer, 3000);
            return $"start: {start} :: {notify}: {after}, Hidden = {HiddenValue()}";
        }
        async Task<string> HiddenApiWhileOpen()
        {
            var explorer = HiddenProbeExplorer();
            Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,Options_RunDLL 7") { UseShellExecute = false })?.Dispose();
            var dialog = WaaScene.WaitWindow(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"), 15000);
            if (dialog == 0) return "Folder Options did not open";
            await Task.Delay(1500);
            UserTypesFirst();
            observer.Mark("api");
            HiddenProbeNative.SetShowAll(true);
            var after = await HiddenListedWithin(explorer, 3000) + ", Hidden = " + HiddenValue();
            observer.Mark("ok");
            Native.SendMessageTimeout(dialog, 0x0111, 1 /* IDOK */, FindChild(dialog, "Button", "OK"), 0x2, 5000, out _);
            await Task.Delay(1500);
            return $"api: {after} :: after the dialog's OK: {HiddenListed(explorer)}, Hidden = {HiddenValue()}";
        }
        async Task<string> HiddenTree()
        {
            var explorer = HiddenProbeExplorer();
            Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,Options_RunDLL 7") { UseShellExecute = false })?.Dispose();
            var dialog = WaaScene.WaitWindow(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"), 15000);
            if (dialog == 0) return "Folder Options did not open";
            await Task.Delay(1500);
            UserTypesFirst();
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)dialog, ["detail"] = "full", ["format"] = "json" }, 60);
            var elements = (look.Structured?["observation"] as JsonObject)?["elements"] as JsonArray ?? look.Structured?["elements"] as JsonArray ?? [];
            JsonObject? Named(string prefix) => elements.OfType<JsonObject>().FirstOrDefault(e => (e["name"]?.ToString() ?? "").StartsWith(prefix, StringComparison.Ordinal));
            var show = Named("Afficher les fichiers, dossiers et lecteurs"); var hide = Named("Ne pas afficher les fichiers");
            if (show?["runtimeId"] is not JsonArray id) return "option not in the look";
            var parts = id.Select(n => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : 0).ToArray();
            var k = Array.IndexOf(parts, 42L);
            if (k < 0 || k + 3 >= parts.Length) return "runtime id " + id.ToJsonString();
            nint tree = (nint)parts[k + 1]; var childId = parts[k + 3];
            var hItem = Native.SendMessage(tree, 0x112A /* TVM_MAPACCIDTOHTREEITEM */, (nint)childId, 0);
            nint HideItem() => hide?["runtimeId"] is JsonArray h && h.Select(n => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : 0).ToArray() is var hp && hp.Length > k + 3 ? Native.SendMessage(tree, 0x112A, (nint)hp[k + 3], 0) : 0;
            var hideItem = HideItem();
            string States() => $"show img {(Native.SendMessage(tree, 0x1127 /* TVM_GETITEMSTATE */, hItem, 0xF000) >> 12)} hide img {(hideItem != 0 ? Native.SendMessage(tree, 0x1127, hideItem, 0xF000) >> 12 : -1)} caret {(Native.SendMessage(tree, 0x110A /* TVM_GETNEXTITEM */, 9, 0) == hItem ? "show" : "other")} apply {HiddenProbeNative.IsWindowEnabled(FindChild(dialog, "Button", "&Appliquer") is var ap and not 0 ? ap : FindChild(dialog, "Button", "Appliquer"))}";
            var before = $"runtime id {id.ToJsonString()} hItem {hItem} hide {hideItem} :: checked show {show["checked"]?.ToJsonString() ?? "null"} hide {hide?["checked"]?.ToJsonString() ?? "null"} :: {States()}";
            if (hItem == 0) return before;
            observer.Mark("select");
            var selected = Native.SendMessage(tree, 0x110B /* TVM_SELECTITEM */, 9 /* TVGN_CARET */, hItem);
            await Task.Delay(300);
            var afterSelect = States();
            observer.Mark("space");
            Native.PostMessage(tree, 0x0100, 0x20, 0x00390001); Native.PostMessage(tree, 0x0101, 0x20, unchecked((nint)0xC0390001));
            await Task.Delay(500);
            var afterSpace = States();
            var look2 = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)dialog, ["detail"] = "full", ["format"] = "json" }, 60);
            var elements2 = (look2.Structured?["observation"] as JsonObject)?["elements"] as JsonArray ?? look2.Structured?["elements"] as JsonArray ?? [];
            var show2 = elements2.OfType<JsonObject>().FirstOrDefault(e => (e["name"]?.ToString() ?? "").StartsWith("Afficher les fichiers, dossiers et lecteurs", StringComparison.Ordinal));
            var hide2 = elements2.OfType<JsonObject>().FirstOrDefault(e => (e["name"]?.ToString() ?? "").StartsWith("Ne pas afficher les fichiers", StringComparison.Ordinal));
            var listedBeforeOk = HiddenListed(explorer);
            observer.Mark("ok");
            Native.SendMessageTimeout(dialog, 0x0111, 1 /* IDOK */, FindChild(dialog, "Button", "OK"), 0x2, 5000, out var handled);
            var after = await HiddenListedWithin(explorer, 3000);
            return $"{before} :: TVM_SELECTITEM {selected} :: {afterSelect} :: space: {afterSpace} :: checked show {show2?["checked"]?.ToJsonString() ?? "null"} hide {hide2?["checked"]?.ToJsonString() ?? "null"} visibleNow {show2?["visible"]} :: before OK {listedBeforeOk} :: OK: dialog {(Native.IsWindow(dialog) ? "open" : "closed")}, {after}, Hidden = {HiddenValue()}";
        }
        // hidden-nexus: NexusWindows itself in Folder Options, as an agent: its look, then one act (the option clicked, OK).
        async Task<string> HiddenNexus()
        {
            var explorer = HiddenProbeExplorer();
            Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,Options_RunDLL 7") { UseShellExecute = false })?.Dispose();
            var dialog = WaaScene.WaitWindow(h => Native.ClassName(h) == "#32770" && Native.WindowText(h).StartsWith("Options d", StringComparison.Ordinal) && WaaScene.ProcessIs(h, "explorer"), 15000);
            if (dialog == 0) return "Folder Options did not open";
            await Task.Delay(1500);
            UserTypesFirst();
            var full = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)dialog, ["detail"] = "full", ["format"] = "json" }, 60);
            var look = full;
            var elements = (full.Structured?["observation"] as JsonObject)?["elements"] as JsonArray ?? full.Structured?["elements"] as JsonArray ?? [];
            string Checked(string prefix) => elements.OfType<JsonObject>().FirstOrDefault(e => (e["name"]?.ToString() ?? "").StartsWith(prefix, StringComparison.Ordinal))?["checked"]?.ToJsonString() ?? "null";
            var before = $"look: show checked {Checked("Afficher les fichiers, dossiers et lecteurs")}, hide checked {Checked("Ne pas afficher les fichiers")}; images show/hide {Images(elements)}";
            observer.Mark("act");
            var args = new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["kind"] = "click", ["target"] = "radio:Afficher les fichiers, dossiers et lecteurs cachés" }, new JsonObject { ["kind"] = "click", ["target"] = "button:OK" }) };
            if (look.Structured?["observation"]?.ToString() is { Length: > 0 } observation) args["observation"] = observation; else args["window"] = (long)dialog;
            var act = await nexus.CallAsync("act", args, 60);
            observer.Mark("act returned");
            var look2 = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)dialog, ["detail"] = "full", ["format"] = "json" }, 60);
            var elements2 = (look2.Structured?["observation"] as JsonObject)?["elements"] as JsonArray ?? look2.Structured?["elements"] as JsonArray ?? [];
            string Checked2(string prefix) => elements2.OfType<JsonObject>().FirstOrDefault(e => (e["name"]?.ToString() ?? "").StartsWith(prefix, StringComparison.Ordinal))?["checked"]?.ToJsonString() ?? "null";
            string Images(JsonArray all)
            {
                var parts = new List<string>();
                foreach (var prefix in new[] { "Afficher les fichiers, dossiers et lecteurs", "Ne pas afficher les fichiers" })
                {
                    var e = all.OfType<JsonObject>().FirstOrDefault(x => (x["name"]?.ToString() ?? "").StartsWith(prefix, StringComparison.Ordinal));
                    if (e?["runtimeId"] is not JsonArray id) { parts.Add("?"); continue; }
                    var ids = id.Select(n => n is JsonValue v && v.TryGetValue<long>(out var l) ? l : 0).ToArray();
                    var k = Array.IndexOf(ids, 42L);
                    var tree = (nint)ids[k + 1]; var low = (int)ids[k + 3];
                    nint found = 0; var stack = new Stack<nint>(); var r = Native.SendMessage(tree, 0x110A, 0, 0); if (r != 0) stack.Push(r);
                    while (stack.Count > 0 && found == 0) { var it = stack.Pop(); if ((int)(long)it == low) found = it; var nx = Native.SendMessage(tree, 0x110A, 1, it); if (nx != 0) stack.Push(nx); var ch = Native.SendMessage(tree, 0x110A, 4, it); if (ch != 0) stack.Push(ch); }
                    parts.Add(found == 0 ? "not found" : $"img {(Native.SendMessage(tree, 0x1127, found, 0xF000) >> 12)} caret {Native.SendMessage(tree, 0x110A, 9, 0) == found}");
                }
                return string.Join(" / ", parts);
            }
            var lookAfter = $"look after: show checked {Checked2("Afficher les fichiers, dossiers et lecteurs")}, hide checked {Checked2("Ne pas afficher les fichiers")}; images show/hide {Images(elements2)}; apply enabled {HiddenProbeNative.IsWindowEnabled(FindChild(dialog, "Button", "Appliquer"))}";
            if (Native.IsWindow(dialog)) { observer.Mark("bench OK"); Native.SendMessageTimeout(dialog, 0x0111, 1, FindChild(dialog, "Button", "OK"), 0x2, 5000, out _); lookAfter += " :: bench sent OK"; }
            var after = await HiddenListedWithin(explorer, 3000);
            var first = act.Text.Split('\n')[0];
            return $"{before} :: act: {(first.Length > 900 ? first[..900] : first)} :: {lookAfter} :: dialog {(Native.IsWindow(dialog) ? "open" : "closed")}, {after}, Hidden = {HiddenValue()}";
        }
        static nint FindChild(nint parent, string cls, string? text = null)
        {
            nint found = 0;
            foreach (var child in Native.ChildWindows(parent))
                if (Native.ClassName(child) == cls && (text == null || Native.WindowText(child) == text)) { found = child; break; }
            return found;
        }
        async Task<string> FreshSaveAs(string route)
        {
            WaaScene.KillProcesses("notepad");
            var exe = new[] { @"C:\Bench\in\apps\notepad\notepad.exe", @"C:\Windows\System32\notepad.exe" }.First(File.Exists);
            observer.Mark("start by " + route);
            string how = route switch
            {
                "launch" => (await nexus.CallAsync("launch", new JsonObject { ["app"] = exe, ["then"] = "none" }, 60)).Text.Split('\n')[0] is var line ? line[..Math.Min(160, line.Length)] : "",
                "wmi" => StartWmi(exe, "", 4),
                "task" => StartTask(exe, ""),
                _ => StartDirect(exe, "", 4),
            };
            var hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Notepad", 15000);
            if (hwnd == 0) return "no Notepad window :: " + how;
            await Task.Delay(1500);
            var front = Native.Describe(Native.GetForegroundWindow());
            return how + " :: in front before Save As: " + front + " :: " + await SaveAsCommand(hwnd, 0);
        }
        void UserKey()
        {
            if (Native.GetForegroundWindow() != scene.UserWindow) throw new InvalidOperationException("The user's window is not in front for the user's key.");
            Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
            Thread.Sleep(300);
        }
        async Task<string> SaveAsCommand(nint hwnd, int idleMs)
        {
            var before = Native.Describe(Native.GetForegroundWindow());
            if (idleMs > 0) await Task.Delay(idleMs);
            observer.Mark("WM_COMMAND Save As");
            Native.PostMessage(hwnd, 0x0111 /* WM_COMMAND */, 4 /* File > Save As */, 0);
            await Task.Delay(2500);
            var pid = Native.ProcessOf(hwnd);
            var dialogs = Native.TopLevelWindows().Where(h => Native.ClassName(h) == "#32770" && Native.ProcessOf(h) == pid).ToList();
            foreach (var dialog in dialogs) Native.PostMessage(dialog, Native.WmClose, 0, 0);
            return "in front before: " + before + " :: dialogs " + dialogs.Count;
        }
        static string ForegroundLock(bool lockIt, bool attach)
        {
            var thread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out _);
            var own = Native.GetCurrentThreadId();
            var attached = attach && Native.AttachThreadInput(own, thread, true);
            try
            {
                var ok = Native.LockSetForegroundWindow(lockIt ? 1u : 2u);
                return ok + (ok ? "" : " error " + System.Runtime.InteropServices.Marshal.GetLastWin32Error()) + (attach ? attached ? " attached" : " not attached" : "");
            }
            finally { if (attached) Native.AttachThreadInput(own, thread, false); }
        }
        static nint OpenNotepad(bool quiet = false)
        {
            WaaScene.KillProcesses("notepad");
            var exe = new[] { @"C:\Bench\in\apps\notepad\notepad.exe", @"C:\Windows\System32\notepad.exe" }.First(File.Exists);
            uint pid;
            if (quiet)
            {
                var startup = new Native.LaunchStartupInfo { cb = System.Runtime.InteropServices.Marshal.SizeOf<Native.LaunchStartupInfo>(), dwFlags = 1, wShowWindow = 4 };
                if (!Native.CreateLaunchProcess(null, ("\"" + exe + "\"\0").ToCharArray(), 0, 0, false, 0, 0, null, ref startup, out var info)) throw new InvalidOperationException("Notepad did not start.");
                Native.CloseLaunchHandle(info.hThread); Native.CloseLaunchHandle(info.hProcess); pid = (uint)info.dwProcessId;
            }
            else { using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })!; pid = (uint)process.Id; }
            var hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Notepad" && Native.ProcessOf(h) == pid, 20000);
            if (hwnd == 0) throw new InvalidOperationException("Notepad did not open.");
            Thread.Sleep(1500);
            return hwnd;
        }
        static nint OpenChrome()
        {
            const string exe = @"C:\Bench\chrome\chrome.exe";
            if (!File.Exists(exe)) throw new InvalidOperationException("Chrome is not in the sandbox");
            WaaScene.KillProcesses("chrome");
            var start = new ProcessStartInfo(exe) { UseShellExecute = false };
            foreach (var a in new[] { "--user-data-dir=" + FreshProfile("chrome"), "--no-first-run", "--no-default-browser-check", "about:blank" }) start.ArgumentList.Add(a);
            Process.Start(start)?.Dispose();
            var hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Chrome_WidgetWin_1" && WaaScene.ProcessIs(h, "chrome") && Native.WindowText(h).Length > 0, 30000);
            if (hwnd == 0) throw new InvalidOperationException("Chrome did not open its window.");
            Thread.Sleep(3000);
            return hwnd;
        }
        static string? FirstEditName(nint hwnd)
        {
            var root = System.Windows.Automation.AutomationElement.FromHandle(hwnd);
            var edit = root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Edit));
            return edit?.Current.Name is { Length: > 0 } name ? name : null;
        }
        static nint OpenElectron()
        {
            const string exe = @"C:\Bench\electron\Antigravity.exe";
            if (!File.Exists(exe)) throw new InvalidOperationException("Antigravity is not in the sandbox");
            WaaScene.KillProcesses("Antigravity");
            var start = new ProcessStartInfo(exe) { UseShellExecute = false };
            start.ArgumentList.Add("--user-data-dir=" + FreshProfile("electron"));
            start.ArgumentList.Add("--extensions-dir=" + FreshProfile("electron-extensions"));
            Process.Start(start)?.Dispose();
            var hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Chrome_WidgetWin_1" && WaaScene.ProcessIs(h, "Antigravity") && Native.WindowText(h).Length > 0, 30000);
            if (hwnd == 0) throw new InvalidOperationException("Antigravity did not open its window.");
            Thread.Sleep(5000);
            return hwnd;
        }
        static string FreshProfile(string name)
        {
            var path = Path.Combine(Path.GetTempPath(), "nexus-probe-" + name + "-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(path);
            return path;
        }
        static string EdgeExe() => new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.First(File.Exists);
        static JsonObject Set(string target, string value) => new() { ["kind"] = "setValue", ["target"] = target, ["value"] = value };
        static JsonObject Key(string target, string key) => new() { ["kind"] = "key", ["key"] = key, ["target"] = target };
        var scenarios = new Dictionary<string, Func<nint, Task<string>>>
        {
            ["look"] = async hwnd => (await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60)).Text.Split('\n')[0],
            ["setvalue"] = hwnd => Act(hwnd, Set(omnibox, Address)),
            ["setvalue-then-enter"] = async hwnd =>
            {
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(2500);
                observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["setvalue-enter"] = hwnd => Act(hwnd, Set(omnibox, Address), Key(omnibox, "enter")),
            ["enter-about-blank"] = async hwnd =>
            {
                var a = await Act(hwnd, Set(omnibox, "about:blank"));
                await Task.Delay(2500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["enter-user-active"] = async hwnd =>
            {
                // The user is active (a key 1 s before Enter, an unassigned key that types nothing, on their own window):
                // does Windows' foreground lock then keep Edge behind?
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500);
                Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
                await Task.Delay(1000); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["enter-noactivate"] = async hwnd =>
            {
                // WS_EX_NOACTIVATE on Edge's window during the navigation, put back after.
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(2500);
                var ex = Native.GetWindowLongPtr(hwnd, -20);
                Native.SetWindowLongPtr(hwnd, -20, ex | 0x08000000);
                observer.Mark("enter");
                var k = await Act(hwnd, Key(omnibox, "enter"));
                await Task.Delay(2500);
                Native.SetWindowLongPtr(hwnd, -20, ex);
                return a + " || " + k;
            },
            ["menu-settings"] = async hwnd =>
            {
                // Edge's menu, then its Settings item, through NexusWindows (no address bar).
                observer.Mark("menu");
                var m = await Act(hwnd, new JsonObject { ["kind"] = "click", ["target"] = "button:Paramètres et plus (Alt+F)" });
                await Task.Delay(1500);
                var w = Native.TopLevelWindows().Where(Native.IsWindowVisible).Where(h => WaaScene.ProcessIs(h, "msedge") && h != hwnd).FirstOrDefault();
                var item = await Act(w != 0 ? w : hwnd, new JsonObject { ["kind"] = "click", ["target"] = "menuitem:Paramètres" });
                return m + " || " + item;
            },
            ["two-navigations"] = async hwnd =>
            {
                // The first navigation, given back, then a second one: does Edge still come in front?
                var a = await Act(hwnd, Set(omnibox, "about:blank"), Key(omnibox, "enter"));
                await Task.Delay(3000);
                Native.BringOwnWindowToFront(scene.UserWindow);
                await Task.Delay(1500);
                var b = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500); observer.Mark("second enter");
                return a + " || " + b + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["user-saw-edge-first"] = async hwnd =>
            {
                // As when the user opened Edge: it was in front once (the bench brings it there, before the measure is
                // relevant), then the user went back to their work.
                observer.Mark("edge in front by the bench");
                Native.BringOwnWindowToFront(hwnd); await Task.Delay(800);
                Native.BringOwnWindowToFront(scene.UserWindow); await Task.Delay(1500);
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["setvalue-then-enter-explorer"] = async hwnd =>
            {
                // Edge started by File Explorer, as from the taskbar or the Start menu.
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["alt-enter"] = async hwnd =>
            {
                // Alt+Enter: the address in a new tab, the New Tab page left as it is.
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500); observer.Mark("alt+enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "alt+enter"));
            },
            ["blank-first"] = async hwnd =>
            {
                // Edge started on about:blank instead of its New Tab page.
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["wait-45s"] = async hwnd =>
            {
                // Edge left alone 45 s after its launch, then the same navigation.
                await Task.Delay(45000);
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["omnibox-patterns"] = async hwnd =>
            {
                // Value set through UI Automation, then the omnibox's own default action (no key, no activation message).
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(1500);
                var root = System.Windows.Automation.AutomationElement.FromHandle(hwnd);
                var box = root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.AndCondition(
                    new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Edit),
                    new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, "Barre d’adresse et de recherche")));
                if (box is null) return a + " || no omnibox";
                var patterns = string.Join(",", box.GetSupportedPatterns().Select(p => p.ProgrammaticName));
                observer.Mark("default action");
                string how = "none";
                if (box.TryGetCurrentPattern(System.Windows.Automation.InvokePattern.Pattern, out var inv)) { ((System.Windows.Automation.InvokePattern)inv).Invoke(); how = "Invoke"; }
                // ExpandCollapse.Expand on the omnibox never returned (two runs, the sandbox timed out): not tried here.
                return a + " || patterns " + patterns + " || " + how;
            },
            ["launch-on-url"] = async _ =>
            {
                // Edge not running: NexusWindows launches it directly on the address, then the task goes on in the page
                // and with a second address through the address bar.
                observer.Mark("launch");
                var edge = new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.First(File.Exists);
                var launched = await nexus.CallAsync("launch", new JsonObject { ["app"] = edge, ["args"] = "--no-first-run --no-default-browser-check " + Address }, 90);
                await Task.Delay(4000);
                var hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Chrome_WidgetWin_1" && WaaScene.ProcessIs(h, "msedge") && Native.WindowText(h).Length > 0, 15000);
                if (hwnd == 0) return "no Edge window :: " + launched.Text.Split('\n')[0];
                Native.BringOwnWindowToFront(scene.UserWindow);
                await Task.Delay(1500);
                observer.Mark("second address");
                var b = await Act(hwnd, Set(omnibox, "edge://settings/appearance"), Key(omnibox, "enter"));
                return launched.Text.Split('\n')[0] + " || " + Native.WindowText(hwnd) + " || " + b;
            },
            // launch-*: NexusWindows launches a Chromium or Electron app that is not running (a fresh profile each time),
            // with the user's window in front; the observer says whether it came in front and stayed there.
            ["launch-edge"] = _ => Launch(EdgeExe(), "--no-first-run --no-default-browser-check about:blank"),
            ["launch-chrome"] = _ => Launch(@"C:\Bench\chrome\chrome.exe", "--no-first-run --no-default-browser-check about:blank"),
            ["launch-electron"] = _ => Launch(@"C:\Bench\electron\Antigravity.exe", "--user-data-dir=" + FreshProfile("electron") + " --extensions-dir=" + FreshProfile("electron-extensions")),
            // route-*: the bench itself starts Edge by one route each, NexusWindows not involved: which route gives the new
            // process no right to come in front?
            ["route-direct-shownoactivate"] = _ => Task.FromResult(StartDirect(EdgeExe(), "--no-first-run --no-default-browser-check about:blank", 4)),
            ["route-direct-showminnoactive"] = _ => Task.FromResult(StartDirect(EdgeExe(), "--no-first-run --no-default-browser-check about:blank", 7)),
            ["route-wmi-shownoactivate"] = _ => Task.FromResult(StartWmi(EdgeExe(), "--no-first-run --no-default-browser-check about:blank", 4)),
            ["route-task"] = _ => Task.FromResult(StartTask(EdgeExe(), "--no-first-run --no-default-browser-check about:blank")),
            ["route-wmi-environment"] = _ => Task.FromResult(StartWmi(@"C:\Windows\System32\cmd.exe", @"/c set > C:\Bench\out\wmi-environment.txt", 0)),
            // Control: the bench itself really puts Edge in front for about half a second (an ALT press, then
            // SetForegroundWindow), then gives the user's window back: the measure must count it as truly held.
            ["control-real-take"] = async hwnd =>
            {
                observer.Mark("bench puts Edge in front");
                var taken = Native.BringOwnWindowToFront(hwnd);
                await Task.Delay(600);
                observer.Mark("bench gives the user's window back");
                var back = Native.BringOwnWindowToFront(scene.UserWindow);
                return "Edge in front: " + taken + ", given back: " + back;
            },
            // electron-*: an Electron app (Antigravity, lent by the host) started by the bench and covered, then
            // NexusWindows' first simulated activation in its process (a key), as in Edge's first-escape scenarios.
            ["electron-first-key"] = async hwnd =>
            {
                observer.Mark("first key");
                var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd, ["format"] = "json" }, 60);
                var observation = look.Structured?["observation"]?.ToString();
                var args = new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["kind"] = "key", ["key"] = "escape" }) };
                if (observation is { Length: > 0 }) args["observation"] = observation; else args["window"] = (long)hwnd;
                var act = await nexus.CallAsync("act", args, 60);
                var first = act.Text.Split('\n')[0];
                return (act.Text.Contains("\"handOff\"", StringComparison.Ordinal) ? "[handOff] " : "") + (first.Length > 300 ? first[..300] : first);
            },
            // chrome-*: Chrome (lent by the host) started by the bench on a fresh profile and covered, then NexusWindows'
            // first simulated activation in its process: a key alone, or the address bar's value then Enter.
            ["chrome-first-key"] = async hwnd => { observer.Mark("first key"); return await Act(hwnd, new JsonObject { ["kind"] = "key", ["key"] = "escape" }); },
            ["chrome-address-enter"] = async hwnd =>
            {
                var omniboxName = FirstEditName(hwnd);
                if (omniboxName is null) return "no address bar found";
                var a = await Act(hwnd, Set("edit:" + omniboxName, "chrome://version"));
                await Task.Delay(2500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key("edit:" + omniboxName, "enter"));
            },
            // dialog-*: classic Notepad started by the bench and covered, then NexusWindows types and presses Ctrl+S: Save As
            // comes in front (WAA's notepad tasks). "-locked": the foreground lock (LockSetForegroundWindow) set for the
            // gesture by a process that is not in front, attached to the foreground thread's input; "-lock-alone": same
            // without the attachment.
            ["dialog-saveas"] = hwnd => SaveAs(hwnd, null),
            ["dialog-saveas-locked"] = hwnd => SaveAs(hwnd, true),
            ["dialog-saveas-lock-alone"] = hwnd => SaveAs(hwnd, false),
            ["setvalue-then-escape"] = async hwnd =>
            {
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(2500); observer.Mark("escape");
                return a + " || " + await Act(hwnd, Key(omnibox, "escape"));
            },
            ["setvalue-then-look"] = async hwnd =>
            {
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(2500); observer.Mark("look");
                return a + " || " + (await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60)).Text.Split('\n')[0];
            },
            ["two-escapes"] = async hwnd =>
            {
                // NexusWindows' first simulated activation in this Edge (Escape, no navigation), then a second one.
                observer.Mark("first escape");
                var a = await Act(hwnd, Key(omnibox, "escape"));
                await Task.Delay(2500);
                Native.BringOwnWindowToFront(scene.UserWindow);
                await Task.Delay(1500); observer.Mark("second escape");
                var b = await Act(hwnd, Key(omnibox, "escape"));
                await Task.Delay(1500); observer.Mark("enter");
                var c = await Act(hwnd, Set(omnibox, Address), Key(omnibox, "enter"));
                return a + " || " + b + " || " + c;
            },
            ["agreed-then-background"] = async hwnd =>
            {
                // The hand-off, the user's yes (foreground:true), then the next inputs in the background.
                observer.Mark("escape refused");
                var a = await Act(hwnd, Key(omnibox, "escape"));
                await Task.Delay(1500); observer.Mark("escape with the yes");
                var b = await ActWith(hwnd, true, Key(omnibox, "escape"));
                await Task.Delay(2500);
                Native.BringOwnWindowToFront(scene.UserWindow);
                await Task.Delay(1500); observer.Mark("address and enter in the background");
                var c = await Act(hwnd, Set(omnibox, Address), Key(omnibox, "enter"));
                return a + " || " + b + " || " + c;
            },
            ["enter-edge-version"] = async hwnd =>
            {
                var a = await Act(hwnd, Set(omnibox, "edge://version"));
                await Task.Delay(2500); observer.Mark("enter");
                return a + " || " + await Act(hwnd, Key(omnibox, "enter"));
            },
            ["suggestion-invoke"] = async hwnd =>
            {
                // The omnibox's first suggestion invoked through UI Automation, by the bench, instead of Enter.
                var a = await Act(hwnd, Set(omnibox, Address));
                await Task.Delay(2500);
                var root = System.Windows.Automation.AutomationElement.FromHandle(hwnd);
                var items = root.FindAll(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.ListItem));
                var names = new List<string>();
                foreach (System.Windows.Automation.AutomationElement item in items) names.Add(item.Current.Name);
                var first = items.Cast<System.Windows.Automation.AutomationElement>().FirstOrDefault(i => i.Current.Name.Contains("settings/privacy", StringComparison.OrdinalIgnoreCase) || i.Current.Name.Contains("Confidentialit", StringComparison.OrdinalIgnoreCase));
                observer.Mark("invoke");
                string how = "no suggestion";
                if (first != null)
                {
                    if (first.TryGetCurrentPattern(System.Windows.Automation.InvokePattern.Pattern, out var inv)) { ((System.Windows.Automation.InvokePattern)inv).Invoke(); how = "Invoke " + first.Current.Name; }
                    else if (first.TryGetCurrentPattern(System.Windows.Automation.SelectionItemPattern.Pattern, out var sel)) { ((System.Windows.Automation.SelectionItemPattern)sel).Select(); how = "Select " + first.Current.Name; }
                    else how = "no pattern on " + first.Current.Name;
                }
                return a + " || " + how + " || items: " + string.Join(" ; ", names.Take(8));
            },
            // lock-*: Windows' foreground lock (NexusWindows 3.20.7 holds it during an act) must never stop the user. While
            // it is held (by the bench, as the engine does, or by a real act), the user's own gestures must bring their
            // window in front: Win+R, a program their application starts, a second window of their application.
            // "front: True" is the expected answer. The engine killed during an act must not leave the lock behind.
            // saveas-*: what lets Notepad's Save As take the foreground? "-cmd": the bench posts File > Save As
            // (WM_COMMAND) itself, no NexusWindows; "-noalt": Notepad started without activation, so the bench never presses
            // Alt to give the user's window the foreground back (Alt lets the next SetForegroundWindow through);
            // "-idle": the same after 205 s without any input (Windows' foreground lock timeout is 200 s).
            ["saveas-cmd"] = hwnd => SaveAsCommand(hwnd, 0),
            ["saveas-cmd-noalt"] = hwnd => SaveAsCommand(hwnd, 0),
            ["saveas-engine-noalt"] = hwnd => SaveAs(hwnd, null),
            ["saveas-zz-cmd-noalt-idle"] = hwnd => SaveAsCommand(hwnd, 205_000),
            // "-input": the user types in their own window (an unassigned key, VK 0xE8, which types nothing) after the
            // application started and before the dialog: does the user's input take the application's right away?
            ["saveas-cmd-noalt-input"] = hwnd => { UserKey(); return SaveAsCommand(hwnd, 0); },
            ["saveas-engine-noalt-input"] = hwnd => { UserKey(); return SaveAs(hwnd, null); },
            ["saveas-engine-input"] = hwnd => { UserKey(); return SaveAs(hwnd, null); },
            // fresh-*: Notepad started now by one route (NexusWindows' launch, Windows' process service WMI, the task
            // scheduler, the bench's own CreateProcess), without activation, then File > Save As posted by the bench: which
            // route leaves the new process no right to bring its dialog in front?
            // folderopts-*: Folder Options' « Afficher les fichiers, dossiers et lecteurs cachés » (a radio button drawn in
            // the Advanced settings tree, out of view), set by the bench as NexusWindows would without the foreground:
            // UI Automation SelectionItem.Select on the item (the tree view selects it itself, TVM_SELECTITEM), then Space
            // posted to the tree (the dialog toggles its selected option), then OK clicked by BM_CLICK; the registry value
            // Hidden read back. "-select": the selection only; "-space": the whole route.
            ["folderopts-select"] = _ => FolderOptions(space: false),
            ["folderopts-space"] = _ => FolderOptions(space: true),
            // "-tvm": no UI Automation gesture at all: the item's MSAA child id (read through UI Automation) mapped to its
            // tree item (TVM_MAPACCIDTOHTREEITEM), selected by the tree view itself (TVM_SELECTITEM, sent), then Space
            // posted and OK clicked by BM_CLICK.
            ["folderopts-tvm"] = _ => FolderOptions(space: true, tvm: true),
            // NexusWindows itself on the option: its observation of the option and its ancestors, then its click.
            ["folderopts-nexus"] = _ => FolderOptionsNexus(),
            ["hidden-reg-none"] = _ => HiddenRegistry("none"),
            ["hidden-reg-setting"] = _ => HiddenRegistry("setting"),
            ["hidden-reg-assoc"] = _ => HiddenRegistry("assoc"),
            ["hidden-api"] = _ => HiddenRegistry("api"),
            ["hidden-api-open"] = _ => HiddenApiWhileOpen(),
            ["hidden-tree"] = _ => HiddenTree(),
            ["hidden-nexus"] = _ => HiddenNexus(),
            ["fresh-launch"] = _ => FreshSaveAs("launch"),
            ["fresh-wmi"] = _ => FreshSaveAs("wmi"),
            ["fresh-task"] = _ => FreshSaveAs("task"),
            ["fresh-direct"] = _ => FreshSaveAs("direct"),


            ["lock-none-spawn"] = _ => UserGesture(null, "spawn"),
            ["lock-held-spawn"] = _ => UserGesture(true, "spawn"),
            ["lock-held-own"] = _ => UserGesture(true, "own"),
            ["lock-held-winr"] = _ => UserGesture(true, "winr"),
            ["lock-act-spawn"] = hwnd => UserGestureDuringAct(hwnd, "spawn"),
            ["lock-act-winr"] = hwnd => UserGestureDuringAct(hwnd, "winr"),
            ["lock-zz-engine-killed"] = hwnd => EngineKilledDuringAct(hwnd),
        };
        // The launch and route scenarios run three times each (a launch's foreground varies from one run to the next).
        var runs = scenarios.SelectMany(s => Enumerable.Range(1, s.Key.StartsWith("launch-", StringComparison.Ordinal) || s.Key.StartsWith("route-", StringComparison.Ordinal) || s.Key.StartsWith("electron-", StringComparison.Ordinal) || s.Key.StartsWith("chrome-", StringComparison.Ordinal) || s.Key.StartsWith("dialog-", StringComparison.Ordinal) || (s.Key.StartsWith("lock-", StringComparison.Ordinal) || s.Key.StartsWith("saveas-", StringComparison.Ordinal) || s.Key.StartsWith("fresh-", StringComparison.Ordinal) || s.Key.StartsWith("folderopts-", StringComparison.Ordinal) || s.Key.StartsWith("hidden-", StringComparison.Ordinal)) && !s.Key.Contains("-zz", StringComparison.Ordinal) ? 3 : 1)
            .Select(round => (Key: s.Key, Name: round == 1 ? s.Key : s.Key + "#" + round, Run: s.Value))).ToList();
        foreach (var (key, name, run) in runs)
        {
            if (only.Length > 0 && !only.Contains(key)) continue;
            string detail; Intrusion intrusion; string title; long deactivations;
            try
            {
                var launching = name.StartsWith("launch-", StringComparison.Ordinal) || name.StartsWith("route-", StringComparison.Ordinal) || name.StartsWith("fresh-", StringComparison.Ordinal) || name.StartsWith("folderopts-", StringComparison.Ordinal) || name.StartsWith("hidden-", StringComparison.Ordinal);
                if (launching)
                {
                    foreach (var process in new[] { "msedge", "chrome", "Antigravity" }) WaaScene.KillProcesses(process);
                    WaaScene.DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data"));
                    WaaScene.DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\User Data"));
                }
                var hwnd = launching ? 0 : name.StartsWith("electron-", StringComparison.Ordinal) ? OpenElectron() : name.StartsWith("chrome-", StringComparison.Ordinal) ? OpenChrome() : name.Contains("-noalt", StringComparison.Ordinal) ? OpenNotepad(quiet: true) : name.StartsWith("dialog-", StringComparison.Ordinal) || name.StartsWith("lock-", StringComparison.Ordinal) || name.StartsWith("saveas-", StringComparison.Ordinal) ? OpenNotepad() : WaaScene.OpenEdge(viaExplorer: name.EndsWith("-explorer", StringComparison.Ordinal), startPage: name == "blank-first" ? "about:blank" : null);
                var atLaunch = Native.Describe(Native.GetForegroundWindow());
                Native.BringOwnWindowToFront(scene.UserWindow);
                Native.SetCursorPos(scene.Park.X, scene.Park.Y);
                Thread.Sleep(1500);
                observer.Begin(scene.UserWindow, scene.Park);
                var clock = Stopwatch.StartNew();
                detail = "in front after launch: " + atLaunch + " :: " + await run(hwnd);
                await Task.Delay(3000);
                intrusion = observer.End();
                deactivations = intrusion.UserWindowDeactivations;
                if (hwnd == 0) hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Chrome_WidgetWin_1" && (WaaScene.ProcessIs(h, "msedge") || WaaScene.ProcessIs(h, "chrome") || WaaScene.ProcessIs(h, "Antigravity")) && Native.WindowText(h).Length > 0, 1000);
                title = Native.WindowText(hwnd);
            }
            catch (Exception e) when (e is InvalidOperationException or IOException or TimeoutException)
            {
                rows.Add(new JsonObject { ["scenario"] = name, ["error"] = e.Message });
                log($"omnibox probe {name}: error {e.Message}");
                continue;
            }
            rows.Add(new JsonObject
            {
                ["scenario"] = name, ["tookForeground"] = intrusion.TookForeground, ["heldForeground"] = intrusion.HeldForeground, ["foregroundKept"] = intrusion.ForegroundKept,
                ["injectedKeys"] = intrusion.InjectedKeyEvents, ["changes"] = new JsonArray([.. intrusion.ForegroundChanges.Select(c => (JsonNode)c)]),
                ["marks"] = new JsonArray([.. observer.Marks.Select(m => (JsonNode)m)]), ["sampledAway"] = new JsonArray([.. observer.SampledAway.Select(m => (JsonNode)m)]), ["userWindowDeactivations"] = deactivations, ["title"] = title, ["detail"] = detail,
            });
            log($"omnibox probe {name}: foreground {intrusion.TookForeground} ({string.Join(" | ", intrusion.ForegroundChanges)}) sampled away ({string.Join(" | ", observer.SampledAway)}) user window deactivated {deactivations} marks {string.Join(" | ", observer.Marks)} title {title} :: {detail}");
        }
        foreach (var process in new[] { "msedge", "chrome", "Antigravity", "notepad" }) WaaScene.KillProcesses(process);
        return new JsonObject { ["omnibox"] = rows };
    }
}

/// <summary>The shell's settings calls of the hidden-* probe scenarios.</summary>
internal static class HiddenProbeNative
{
    [System.Runtime.InteropServices.DllImport("shell32.dll")] public static extern void SHChangeNotify(int eventId, uint flags, nint item1, nint item2);
    [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern void SHGetSetSettings(byte[] state, uint mask, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] bool set);
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern nint SendMessageTimeout(nint hwnd, uint message, nint wParam, string lParam, uint flags, uint timeout, out nint result);
    [System.Runtime.InteropServices.DllImport("user32.dll")][return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] public static extern bool IsWindowEnabled(nint hwnd);
    /// <summary>SHELLSTATE.fShowAllObjects (bit 0 of its first DWORD) through SHGetSetSettings(SSF_SHOWALLOBJECTS).</summary>
    public static void SetShowAll(bool show)
    {
        var state = new byte[64];
        state[0] = (byte)(show ? 1 : 0);
        SHGetSetSettings(state, 0x1, true);
    }
    public static void Broadcast() => SendMessageTimeout(0xFFFF, 0x001A /* WM_SETTINGCHANGE */, 0, "ShellState", 0x2, 3000, out _);
}
