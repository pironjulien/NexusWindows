// First background input probe (bench/run.ps1 -Suite firstinput): does the first simulated activation of a Chromium or
// Electron process really take the user's foreground, and when? The omnibox probe of 14/12/2026 answered yes from Windows'
// foreground event alone; the same scenes read again on 15/12/2026 with the foreground itself (read every 2 ms) and the
// user window's lost activations showed that event raised while the user's window kept the foreground. This probe varies
// what decides Windows' right to the foreground (how the application started, whether the user typed since, how long the
// session has been without input) on Edge, Chrome and an Electron app of the bench's own, and judges each input by the
// page itself (its title says what it received).
//   start unattended: quiet, with a new engine that holds a right of its own (started by the application in front);
//   start launched: started by NexusWindows' launch after the user typed, as an agent does;
//   start front: started by the bench, came in front, then covered by the user's window (the launch right is spent);
//   start quiet: started by the user's own application without activation, never in front, no input since (the right is
//     whole: the worst case); typed, clicked, moved: the same, then the
//     user types one key, clicks or only moves the mouse in their window; early: types while it starts; regranted:
//     typed, then the user's application gives the right again; idle: quiet, then 205 s
//     without any input (past Windows' foreground lock timeout, 200 s);
//   route raw: the bench sends the engine's activation messages and an unmodified key itself (the control without any
//     guard); route engine: NexusWindows' act.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal static class FirstInputProbe
{
    const string Lab = @"C:\Tools\FirstInput";
    const string Page = """
        <!doctype html><html><head><meta charset="utf-8"><title>ready</title><style>[role=menu]{display:none}[role=menu].open{display:block}</style></head><body>
        <div role="menubar" aria-label="Lab menu"><div role="menuitem" tabindex="0" id="tools" aria-haspopup="true">Tools</div></div>
        <div role="menu" id="menu" aria-label="Tools menu"><div role="menuitem" tabindex="-1" id="palette">Lab Palette</div></div>
        <label>Notes <textarea id="notes" rows="3"></textarea></label>
        <input id="q" role="combobox" aria-label="Command" aria-expanded="true" aria-controls="list" aria-activedescendant="o1">
        <div role="listbox" aria-label="Commands" id="list"><div role="option" id="o1" aria-selected="true" tabindex="-1">Run Alpha</div><div role="option" id="o2" aria-selected="false" tabindex="-1">Run Beta</div></div>
        <div role="listbox" aria-label="Reports" aria-multiselectable="true"><div role="option" aria-selected="true" tabindex="-1">Report A</div><div role="option" aria-selected="false" tabindex="-1">Report B</div></div>
        <label>Flavour <select id="flavour"><option>Vanilla</option><option>Mint</option></select></label>
        <button id="go">Lab Button</button> <a id="link" href="#there">Lab Link</a>
        <script>
        const seen = []; const note = t => { seen.push(t); document.title = seen.join(' '); };
        addEventListener('keydown', e => note('key:' + e.key));
        document.getElementById('tools').onclick = () => { document.getElementById('menu').classList.toggle('open'); note('menu'); };
        document.getElementById('palette').onclick = () => note('palette');
        document.getElementById('o1').onclick = () => note('alpha'); document.getElementById('o2').onclick = () => note('beta');
        for (const o of document.querySelectorAll('[aria-multiselectable] [role=option]')) o.onclick = () => { const on = o.getAttribute('aria-selected') !== 'true'; o.setAttribute('aria-selected', on); o.focus(); note(o.textContent.slice(-1) + (on ? ':on' : ':off')); };
        document.getElementById('flavour').onchange = e => note('flavour:' + e.target.value);
        document.getElementById('go').onclick = () => note('button'); document.getElementById('link').onclick = () => note('link');
        document.getElementById('q').focus(); // the first option highlighted, as in a command palette
        document.getElementById('notes').addEventListener('input', e => { clearTimeout(window.later); window.later = setTimeout(() => note('text:' + e.target.value), 1200); }); // the title, the page's own name, never changes during a text
        </script></body></html>
        """;

    public static async Task<JsonObject> RunAsync(Scene scene, Observer observer, McpClient shared, string engine, int rounds, string[] only, Action<string> log)
    {
        var nexus = shared;
        Directory.CreateDirectory(Lab);
        var page = Path.Combine(Lab, "page.html");
        File.WriteAllText(page, Page);
        var url = new Uri(page).AbsoluteUri;
        var electron = PrepareElectron(page);
        var rows = new JsonArray();
        using var flashes = new FlashCount();
        string[] apps = ["edge", "chrome", "electron"];
        string[] starts = ["front", "quiet", "unattended", "launched", "moved", "clicked", "early", "typed", "regranted", "idle"];
        string[] routes = ["raw", "rawlock", "rawlock2", "rawallow", "key", "keyspawn", "text", "text2", "menuitem", "option", "multi", "select", "instead", "address", "settings"];
        foreach (var app in apps)
            foreach (var start in starts)
                foreach (var route in routes)
                {
                    var id = $"{app}-{start}-{route}";
                    if (only.Length > 0 && !only.Any(o => Matches(id, o))) continue;
                    if (only.Length == 0 && start == "idle") continue; // 205 s each: named explicitly
                    if (route is "address" or "settings" && app != "edge") continue;
                    if (route is "text" or "text2" or "menuitem" or "option" or "multi" or "select" or "instead" && app != "electron") continue; // a covered browser page is not published
                    if (app == "electron" && electron == null) continue;
                    for (var round = 1; round <= (start == "idle" ? 1 : rounds); round++)
                    {
                        var row = new JsonObject { ["scenario"] = id, ["round"] = round };
                        try
                        {
                            var hwnd = await Start(app, start, route is "address" or "settings" ? "about:blank" : url);
                            var titleBefore = Native.WindowText(hwnd);
                            if (start == "unattended")
                            {
                                // A new engine, as one started by the application in front (it holds a right of its own), and
                                // no key or click since: the only case where Windows grants it the lock.
                                nexus = await McpClient.StartAsync(engine, ["--mcp", "--agent", "claude"]);
                                scene.Cover.Send("allow " + nexus.ProcessId);
                                await Task.Delay(2500); // the engine's presence helper counts its own start as a moment of activity
                            }
                            observer.Begin(scene.UserWindow, scene.Park);
                            var flashed = flashes.Count;
                            var detail = await Act(route, hwnd);
                            await Task.Delay(2500);
                            var intrusion = observer.End();
                            if (nexus != shared) { await nexus.DisposeAsync(); nexus = shared; }
                            row["held"] = intrusion.HeldForeground; row["event"] = intrusion.TookForeground;
                            row["taskbarFlashes"] = flashes.Count - flashed;
                            row["deactivations"] = intrusion.UserWindowDeactivations;
                            row["away"] = new JsonArray([.. observer.SampledAway.Select(m => (JsonNode)m)]);
                            row["marks"] = new JsonArray([.. observer.Marks.Select(m => (JsonNode)m)]);
                            row["keptAtEnd"] = intrusion.ForegroundKept; row["mouse"] = intrusion.TookMouse; row["injectedKeys"] = intrusion.InjectedKeyEvents;
                            row["titleBefore"] = titleBefore; row["title"] = Native.WindowText(hwnd); row["detail"] = detail;
                        }
                        catch (Exception e) when (e is InvalidOperationException or IOException or TimeoutException) { observer.End(); row["error"] = e.Message; }
                        rows.Add(row);
                        log($"first input {id} #{round}: held {row["held"]} event {row["event"]} flashes {row["taskbarFlashes"]} away {row["away"]?.ToJsonString()} marks {row["marks"]?.ToJsonString()} title {row["title"]} {row["error"]} :: {row["detail"]}");
                    }
                }
        foreach (var process in new[] { "msedge", "chrome", "LabElectron" }) WaaScene.KillProcesses(process);
        return new JsonObject { ["firstinput"] = rows };

        // « edge-*-key » style names, with * for one part.
        static bool Matches(string id, string pattern)
        {
            var (a, b) = (id.Split('-'), pattern.Split('-'));
            return a.Length == b.Length && a.Zip(b).All(p => p.Second == "*" || p.First == p.Second);
        }

        async Task<nint> Start(string app, string start, string address)
        {
            foreach (var process in new[] { "msedge", "chrome", "LabElectron" }) WaaScene.KillProcesses(process);
            // launched takes the default profile: fresh too, or the browser offers to restore its pages.
            foreach (var data in new[] { @"Microsoft\Edge\User Data", @"Google\Chrome\User Data" }) WaaScene.DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), data));
            var profile = Path.Combine(Path.GetTempPath(), "first-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(profile);
            var (exe, process_, arguments) = app switch
            {
                "edge" => (new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.First(File.Exists), "msedge", $"--user-data-dir=\"{profile}\" --no-first-run --no-default-browser-check {address}"),
                "chrome" => (@"C:\Bench\chrome\chrome.exe", "chrome", $"--user-data-dir=\"{profile}\" --no-first-run --no-default-browser-check {address}"),
                _ => (electron!, "LabElectron", $"\"{Path.Combine(Lab, "app")}\" --user-data-dir=\"{profile}\""),
            };
            if (!File.Exists(exe)) throw new InvalidOperationException(exe + " is not in the sandbox");
            var line = $"\"{exe}\" {arguments}";
            Native.BringOwnWindowToFront(scene.UserWindow);
            if (start == "front") Process.Start(new ProcessStartInfo(exe, arguments) { UseShellExecute = false })?.Dispose();
            else if (start == "launched")
            {
                // As in real use: the user types (their request), then NexusWindows' own launch starts the application.
                Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
                await Task.Delay(1500);
                var launched = await nexus.CallAsync("launch", new JsonObject { ["app"] = exe, ["args"] = app == "electron" ? arguments : "--no-first-run " + address /* launch takes no browser profile */, ["then"] = "none" }, 90);
                if (launched.IsError) throw new InvalidOperationException("launch: " + launched.Text.Split('\n')[0]);
            }
            else scene.Cover.Send("start " + line);
            // The user types while the application is still starting (0.3 s after its start).
            if (start == "early") { await Task.Delay(300); Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0); }
            var hwnd = WaaScene.WaitWindow(h => Native.ClassName(h) == "Chrome_WidgetWin_1" && WaaScene.ProcessIs(h, process_) && Native.WindowText(h).Length > 0 && Native.IsWindowVisible(h), 30000);
            if (hwnd == 0) throw new InvalidOperationException(app + " did not open its window.");
            await Task.Delay(4000);
            var front = Native.Describe(Native.GetForegroundWindow());
            if (start == "front") { Native.BringOwnWindowToFront(hwnd); await Task.Delay(500); Native.BringOwnWindowToFront(scene.UserWindow); }
            else
            {
                // Never the bench's Alt here: it would change who holds the right. A window that came in front anyway is said.
                if (Native.GetForegroundWindow() != scene.UserWindow) throw new InvalidOperationException("quiet start came in front: " + front);
                Native.SetWindowPos(hwnd, scene.UserWindow, 0, 0, 0, 0, 0x13 /* no size, no move, no activation: behind the user's window */);
            }
            if (start == "moved") { Native.mouse_event(0x0001, 3, 0, 0, 0); Thread.Sleep(50); Native.mouse_event(0x0001, -3, 0, 0, 0); Native.SetCursorPos(scene.Park.X, scene.Park.Y); }
            if (start == "clicked") Native.ClickHere(); // the cursor is parked over the user's window
            if (start is "typed" or "regranted" or "idle") { Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0); }
            // The user's application gives the right again (AllowSetForegroundWindow), as a second instance does for the first.
            if (start == "regranted") { await Task.Delay(500); scene.Cover.Send("allow " + Native.ProcessOf(hwnd)); }
            if (start == "idle") await Task.Delay(205_000); else await Task.Delay(1500);
            return hwnd;
        }

        async Task<string> Act(string route, nint hwnd)
        {
            if (route.StartsWith("raw", StringComparison.Ordinal))
            {
                // rawlock2: the lock held for one short activation only (0.3 s), then the same input twice without it.
                if (route == "rawlock2")
                {
                    var held = Native.LockSetForegroundWindow(1);
                    Native.SendMessage(hwnd, 0x0086, 1, 0); Native.SendMessage(hwnd, 0x0006, 1, 0);
                    await Task.Delay(300);
                    var freed = Native.LockSetForegroundWindow(2);
                    await Task.Delay(1000);
                    Native.PostMessage(hwnd, 0x0006, 0, 0); Native.PostMessage(hwnd, 0x0086, 0, 0);
                    await Task.Delay(1000); observer.Mark("again without the lock");
                    return $"lock {held}, unlock {freed}, then: " + await Act("raw", hwnd);
                }
                // rawlock, rawallow: Windows' own calls first (LockSetForegroundWindow for the activation; AllowSetForegroundWindow
                // given to the user's window's process, which replaces the rights given before).
                var official = route == "rawlock" ? "lock " + Native.LockSetForegroundWindow(1) : route == "rawallow" ? "allow " + Native.AllowSetForegroundWindow(Native.ProcessOf(scene.UserWindow)) : "none";
                if (!official.EndsWith("True", StringComparison.Ordinal) && route != "raw") official += " error " + System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                observer.Mark("activation");
                Native.SendMessage(hwnd, 0x0086 /* WM_NCACTIVATE */, 1, 0);
                Native.SendMessage(hwnd, 0x0006 /* WM_ACTIVATE */, 1, 0);
                await Task.Delay(700);
                Native.PostMessage(hwnd, 0x0100, 0x77 /* F8 */, 0x00420001); Native.PostMessage(hwnd, 0x0101, 0x77, unchecked((nint)0xC0420001));
                await Task.Delay(300);
                Native.PostMessage(hwnd, 0x0006, 0, 0); Native.PostMessage(hwnd, 0x0086, 0, 0);
                if (route == "rawlock") official += ", unlock " + Native.LockSetForegroundWindow(2);
                return "activation messages and F8 by the bench; official call: " + official;
            }
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60);
            JsonObject[] steps = route switch
            {
                "key" or "keyspawn" => [new() { ["kind"] = "key", ["key"] = "f8" }],
                "text" or "text2" => [new() { ["kind"] = "typeText", ["target"] = "edit:Notes", ["text"] = "hello lab" }],
                "menuitem" => [new() { ["kind"] = "click", ["target"] = "menuitem:Tools" }],
                "multi" => [new() { ["kind"] = "click", ["target"] = "listitem:Report B" }],
                "select" => [new() { ["kind"] = "select", ["target"] = "combobox:Flavour", ["option"] = "Mint" }],
                "instead" => [new() { ["kind"] = "click", ["target"] = "button:Lab Button" }],
                "option" => [new() { ["kind"] = "click", ["target"] = "listitem:Run Alpha" }],
                "address" => [new() { ["kind"] = "setValue", ["target"] = "edit:Barre d’adresse et de recherche", ["value"] = "edge://version" }, new() { ["kind"] = "key", ["target"] = "edit:Barre d’adresse et de recherche", ["key"] = "enter" }],
                _ => [new() { ["kind"] = "click", ["target"] = "button:Paramètres et plus (Alt+F)" }],
            };
            // settings: a first silent key, which is no yes for the browser's own menu.
            var before = route == "settings" ? (await Send(hwnd, [new() { ["kind"] = "key", ["key"] = "f8" }]))[..60] + " || " : "";
            var text = before + await Send(hwnd, steps);
            if (route == "menuitem")
            {
                await Task.Delay(600);
                await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60);
                text += " || " + await Send(hwnd, [new() { ["kind"] = "click", ["target"] = "menuitem:Lab Palette" }]);
            }
            // multi: the same click twice more on an option of a list that accepts several selections, never taken off, then on
            // the option selected since the start.
            if (route == "multi")
                foreach (var again in new[] { "Report B", "Report B", "Report A" }) text += " || " + await LookAndSend(hwnd, new() { ["kind"] = "click", ["target"] = "listitem:" + again });
            // instead: the other routes a refused key names (a link, the menu step).
            if (route == "instead")
                text += " || " + await LookAndSend(hwnd, new() { ["kind"] = "click", ["target"] = "link:Lab Link" }) + " || " + await LookAndSend(hwnd, new() { ["kind"] = "menu", ["path"] = "Tools > Lab Palette" });
            // select: refused, the very step again once the user has pressed a key, as its refusal says.
            if (route == "select" && text.StartsWith("[handOff]", StringComparison.Ordinal))
            {
                observer.Mark("user key"); Native.keybd_event(0xE8, 0, 0, 0); Native.keybd_event(0xE8, 0, 2, 0);
                await Task.Delay(1500);
                text += " || " + await LookAndSend(hwnd, steps[0].DeepClone().AsObject());
            }
            if (route == "settings")
            {
                await Task.Delay(1500);
                var popup = Native.TopLevelWindows().Where(Native.IsWindowVisible).FirstOrDefault(h => WaaScene.ProcessIs(h, "msedge") && h != hwnd && Native.ClassName(h).StartsWith("Chrome_WidgetWin_", StringComparison.Ordinal) && Native.GetWindowRect(h, out var r) && r.Bottom - r.Top > 300);
                foreach (var window in new[] { popup, hwnd }.Where(w => w != 0))
                {
                    await nexus.CallAsync("look", new JsonObject { ["window"] = (long)window }, 60);
                    var clicked = await Send(window, [new() { ["kind"] = "click", ["target"] = "menuitem:Paramètres" }]);
                    text += " || " + clicked;
                    if (clicked.Contains("steps", StringComparison.Ordinal)) break;
                }
            }
            if (route == "keyspawn")
            {
                // The user's own gesture right after: a program their application starts must come in front (no lock left behind).
                observer.Mark("user gesture");
                scene.Cover.Send("spawn");
                var clock = Stopwatch.StartNew(); var shown = false;
                while (!shown && clock.ElapsedMilliseconds < 3000) { shown = Native.ClassName(Native.GetForegroundWindow()) == "NexusCompareProbeWindow"; await Task.Delay(10); }
                text = $"user's program in front: {shown} after {clock.ElapsedMilliseconds} ms || " + text;
            }
            if (route == "text2")
            {
                await Task.Delay(2500); observer.Mark("second text"); // the title changes 1.2 s after a text: let it
                await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60);
                text += " || " + await Send(hwnd, [new() { ["kind"] = "typeText", ["target"] = "edit:Notes", ["text"] = " again" }]);
            }
            if (route == "text")
            {
                var root = System.Windows.Automation.AutomationElement.FromHandle(hwnd);
                var field = root.FindFirst(System.Windows.Automation.TreeScope.Descendants, new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Edit));
                text += $" || UI Automation process of the field: {field?.Current.ProcessId}, of the window: {Native.ProcessOf(hwnd)}";
            }
            return text + (look.IsError ? " (look: " + look.Text.Split('\n')[0] + ")" : "");
        }

        async Task<string> LookAndSend(nint hwnd, JsonObject step)
        {
            await Task.Delay(600);
            await nexus.CallAsync("look", new JsonObject { ["window"] = (long)hwnd }, 60);
            return await Send(hwnd, [step]);
        }

        async Task<string> Send(nint hwnd, JsonObject[] steps)
        {
            var act = await nexus.CallAsync("act", new JsonObject { ["window"] = (long)hwnd, ["steps"] = new JsonArray([.. steps.Select(s => (JsonNode)s)]) }, 60);
            var first = act.Text.Split('\n')[0];
            return (act.Text.Contains("\"handOff\"", StringComparison.Ordinal) ? "[handOff] " : "") + (first.Length > 700 ? first[..700] : first);
        }
    }

    // An Electron app of the bench's own: the runtime of the Electron app lent by the host, copied without its application
    // (Electron, MIT), running the page above.
    static string? PrepareElectron(string page)
    {
        const string runtime = @"C:\Bench\electron";
        if (!Directory.Exists(runtime)) return null;
        var target = Path.Combine(Lab, "electron");
        foreach (var file in Directory.EnumerateFiles(runtime, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(runtime, file);
            if (relative.StartsWith(@"resources\", StringComparison.OrdinalIgnoreCase) && !relative.Equals(@"resources\default_app.asar", StringComparison.OrdinalIgnoreCase)) continue;
            if (relative.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)) continue;
            var copy = Path.Combine(target, relative.Equals("Antigravity.exe", StringComparison.OrdinalIgnoreCase) ? "LabElectron.exe" : relative);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy, true);
        }
        var app = Path.Combine(Lab, "app");
        Directory.CreateDirectory(app);
        File.WriteAllText(Path.Combine(app, "package.json"), """{ "name": "nexus-lab", "version": "1.0.0", "main": "main.js" }""");
        File.WriteAllText(Path.Combine(app, "main.js"), $$"""
            const { app, BrowserWindow } = require('electron');
            app.whenReady().then(() => { const w = new BrowserWindow({ width: 1000, height: 700, autoHideMenuBar: true, show: false }); w.setMenu(null);
              w.loadFile({{System.Text.Json.JsonSerializer.Serialize(page)}}); w.once('ready-to-show', () => w.showInactive()); });
            app.on('window-all-closed', () => app.quit());
            """);
        return Path.Combine(target, "LabElectron.exe");
    }
}

/// <summary>Taskbar buttons that flashed (HSHELL_FLASH): what Windows shows the user when it refuses the foreground to a
/// window that asked for it.</summary>
internal sealed partial class FlashCount : IDisposable
{
    [System.Runtime.InteropServices.LibraryImport("user32.dll")][return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] private static partial bool RegisterShellHookWindow(nint hwnd);
    [System.Runtime.InteropServices.LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = System.Runtime.InteropServices.StringMarshalling.Utf16)] private static partial uint RegisterWindowMessage(string name);
    const int HSHELL_FLASH = 0x8006;
    System.Windows.Threading.Dispatcher? dispatcher;
    int count;
    public int Count => Volatile.Read(ref count);
    public FlashCount()
    {
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            var shell = RegisterWindowMessage("SHELLHOOK");
            using var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("NexusCompareFlash") { WindowStyle = 0, Width = 0, Height = 0 });
            source.AddHook((nint _, int message, nint wParam, nint _, ref bool _) => { if ((uint)message == shell && (int)wParam == HSHELL_FLASH) Interlocked.Increment(ref count); return 0; });
            RegisterShellHookWindow(source.Handle);
            dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            ready.Set();
            System.Windows.Threading.Dispatcher.Run();
        }) { IsBackground = true, Name = "taskbar flashes" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
    }
    public void Dispose() => dispatcher?.InvokeShutdown();
}
