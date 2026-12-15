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
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60);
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
                var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60);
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
        };
        // The launch and route scenarios run three times each (a launch's foreground varies from one run to the next).
        var runs = scenarios.SelectMany(s => Enumerable.Range(1, s.Key.StartsWith("launch-", StringComparison.Ordinal) || s.Key.StartsWith("route-", StringComparison.Ordinal) || s.Key.StartsWith("electron-", StringComparison.Ordinal) || s.Key.StartsWith("chrome-", StringComparison.Ordinal) ? 3 : 1)
            .Select(round => (Key: s.Key, Name: round == 1 ? s.Key : s.Key + "#" + round, Run: s.Value))).ToList();
        foreach (var (key, name, run) in runs)
        {
            if (only.Length > 0 && !only.Contains(key)) continue;
            string detail; Intrusion intrusion; string title; long deactivations;
            try
            {
                var launching = name.StartsWith("launch-", StringComparison.Ordinal) || name.StartsWith("route-", StringComparison.Ordinal);
                if (launching)
                {
                    foreach (var process in new[] { "msedge", "chrome", "Antigravity" }) WaaScene.KillProcesses(process);
                    WaaScene.DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data"));
                    WaaScene.DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\User Data"));
                }
                var hwnd = launching ? 0 : name.StartsWith("electron-", StringComparison.Ordinal) ? OpenElectron() : name.StartsWith("chrome-", StringComparison.Ordinal) ? OpenChrome() : WaaScene.OpenEdge(viaExplorer: name.EndsWith("-explorer", StringComparison.Ordinal), startPage: name == "blank-first" ? "about:blank" : null);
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
        foreach (var process in new[] { "msedge", "chrome", "Antigravity" }) WaaScene.KillProcesses(process);
        return new JsonObject { ["omnibox"] = rows };
    }
}
