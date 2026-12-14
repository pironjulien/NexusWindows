// Why Edge's pages are absent from NexusWindows' look when Edge was opened by the user and is covered (WindowsAgentArena
// suite of 14/12/2026: edge://settings published no page to UI Automation, for every tool). Per technique, a fresh Edge
// opens the bench page as WAA's config starts Edge, covered by the user's window; the technique is applied by the bench;
// then NexusWindows' look is read and the known strings of the page counted. The observer records what each technique
// takes from the user. Diagnostic only: the engine adopts what works without taking anything.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal static partial class EdgeProbe
{
    [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(nint hwnd, uint id, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object? accessible);
    [DllImport("user32.dll")] static extern nint SendMessageTimeoutW(nint hwnd, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowExW(nint parent, nint after, string? cls, string? title);
    [DllImport("user32.dll")] static extern bool SystemParametersInfoW(uint action, uint param, nint value, uint flags);
    [DllImport("oleacc.dll")] static extern int AccessibleChildren([MarshalAs(UnmanagedType.IUnknown)] object container, int start, int count, [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.Struct)] object[] children, out int obtained);

    [ComImport, Guid("6d5140c1-7436-11ce-8034-00aa006009fa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServiceProvider { [PreserveSig] int QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object? result); }

    static readonly Guid IidIAccessible = new("618736e0-3c3d-11cf-810c-00aa00389b71");
    static readonly Guid IidIAccessible2 = new("e89f726e-c4f4-4c19-bb19-b647d7fa8478");

    delegate bool EnumProc(nint hwnd, nint data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(nint parent, EnumProc proc, nint data);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint hwnd, int command);

    static List<nint> Children(nint top)
    {
        var all = new List<nint>();
        EnumChildWindows(top, (h, _) => { all.Add(h); return true; }, 0);
        return all;
    }

    static nint RenderWidget(nint top) => Children(top).FirstOrDefault(h => Native.ClassName(h) == "Chrome_RenderWidgetHostHWND");

    static string Classes(nint top) => string.Join(",", Children(top).Select(Native.ClassName).Distinct());

    static int ManagedKnown(nint top)
    {
        try
        {
            var names = System.Windows.Automation.AutomationElement.FromHandle(top).FindAll(System.Windows.Automation.TreeScope.Descendants, System.Windows.Automation.Condition.TrueCondition)
                .Cast<System.Windows.Automation.AutomationElement>().Select(e => { try { return e.Current.Name ?? ""; } catch (System.Windows.Automation.ElementNotAvailableException) { return ""; } }).ToList();
            var all = string.Join("\n", names);
            return ChromiumProbeKnown().Count(k => all.Contains(k, StringComparison.Ordinal));
        }
        catch (Exception e) when (e is System.Windows.Automation.ElementNotAvailableException or COMException or InvalidOperationException) { return -1; }
    }

    public static async Task<JsonObject> RunAsync(Scene scene, Observer observer, McpClient nexus, string folder, string[] only, Action<string> log)
    {
        var result = new JsonObject();
        var page = Path.Combine(folder, "chromium.html");
        File.WriteAllText(page, ChromiumProbe.Page());
        var techniques = new Dictionary<string, Func<nint, string>>
        {
            ["none"] = _ => "nothing",
            ["msaa-client"] = top =>
            {
                // WM_GETOBJECT(OBJID_CLIENT) on the page host, as an MSAA client (Narrator, NVDA) starts.
                var host = RenderWidget(top);
                if (host == 0) return "no page host window: " + Classes(top);
                var iid = IidIAccessible;
                var hr = AccessibleObjectFromWindow(host, 0xFFFFFFFC, ref iid, out var acc);
                int children = -1;
                try { if (acc is not null) children = (int)((dynamic)acc).accChildCount; } catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException) { }
                return $"host {host:X} hr {hr:X} children {children}";
            },
            ["ia2-service"] = top =>
            {
                // The same, then QueryService(IAccessible2), which screen readers ask for and Chromium watches.
                var host = RenderWidget(top);
                if (host == 0) host = top;
                var iid = IidIAccessible;
                var hr = AccessibleObjectFromWindow(host, 0xFFFFFFFC, ref iid, out var acc);
                var ia2 = "none";
                if (acc is IServiceProvider provider)
                {
                    var s = IidIAccessible; var i = IidIAccessible2;
                    var qs = provider.QueryService(ref s, ref i, out var got);
                    ia2 = $"QueryService {qs:X} {(got is null ? "null" : "object")}";
                }
                return $"host {host:X} hr {hr:X} {ia2}";
            },
            ["managed-uia"] = top => $"managed UIA known {ManagedKnown(top)}",
            ["brief-foreground"] = top =>
            {
                // Diagnostic: Edge in front for 300 ms, then the user's window back (the engine's brief lease).
                Native.BringOwnWindowToFront(top); Thread.Sleep(300); Native.BringOwnWindowToFront(scene.UserWindow);
                return "front 300 ms";
            },
            ["brief-front-document"] = top =>
            {
                // In front only while UI Automation asks for the page's document once, then back.
                var clock = Stopwatch.StartNew();
                Native.BringOwnWindowToFront(top);
                var doc = System.Windows.Automation.AutomationElement.FromHandle(top).FindFirst(System.Windows.Automation.TreeScope.Descendants,
                    new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Document));
                var inFront = clock.ElapsedMilliseconds;
                Native.BringOwnWindowToFront(scene.UserWindow);
                return $"front {inFront} ms, document {(doc is null ? "absent" : "found")}";
            },
            ["brief-front-600"] = top =>
            {
                var clock = Stopwatch.StartNew();
                Native.BringOwnWindowToFront(top);
                var deadline = Stopwatch.StartNew(); string seen = "absent";
                while (deadline.ElapsedMilliseconds < 600)
                {
                    var doc = System.Windows.Automation.AutomationElement.FromHandle(top).FindFirst(System.Windows.Automation.TreeScope.Descendants,
                        new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Document));
                    if (doc is not null && doc.FindFirst(System.Windows.Automation.TreeScope.Children, System.Windows.Automation.Condition.TrueCondition) is not null) { seen = "with content"; break; }
                    Thread.Sleep(50);
                }
                var inFront = clock.ElapsedMilliseconds;
                Native.BringOwnWindowToFront(scene.UserWindow);
                return $"front {inFront} ms, document {seen}";
            },
            ["brief-foreground-read"] = top =>
            {
                // Diagnostic: in front while read once, then back.
                Native.BringOwnWindowToFront(top); Thread.Sleep(1500);
                var known = ManagedKnown(top);
                Native.BringOwnWindowToFront(scene.UserWindow);
                return $"front 1.5 s, managed known while in front {known}";
            },
            ["msaa-walk-ia2"] = top =>
            {
                // A screen reader's first pass: the MSAA tree walked from the window, IAccessible2 asked of every object.
                var iid = IidIAccessible;
                var hr = AccessibleObjectFromWindow(top, 0xFFFFFFFC, ref iid, out var root);
                var queue = new Queue<object>(); if (root is not null) queue.Enqueue(root);
                int visited = 0, ia2 = 0;
                while (queue.Count > 0 && visited < 400)
                {
                    var node = queue.Dequeue(); visited++;
                    if (node is IServiceProvider sp) { var sv = IidIAccessible; var i2 = IidIAccessible2; if (sp.QueryService(ref sv, ref i2, out var got) == 0 && got is not null) ia2++; }
                    try
                    {
                        dynamic d = node; int n = d.accChildCount;
                        var kids = new object[Math.Min(n, 50)];
                        if (n > 0 && AccessibleChildren(node, 0, kids.Length, kids, out var obtained) >= 0)
                            for (var k = 0; k < obtained; k++) if (kids[k] is not null && kids[k] is not int) queue.Enqueue(kids[k]);
                    }
                    catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException) { }
                }
                return $"hr {hr:X} visited {visited} ia2 {ia2}";
            },
            ["msaa-d3d"] = top =>
            {
                var d3d = Children(top).FirstOrDefault(h => Native.ClassName(h) == "Intermediate D3D Window");
                var iid = IidIAccessible;
                var hr = AccessibleObjectFromWindow(d3d, 0xFFFFFFFC, ref iid, out var acc);
                SendMessageTimeoutW(d3d, 0x003D, 0, -25, 0x2, 2000, out var lr);
                return $"d3d {d3d:X} hr {hr:X} uia lresult {lr:X}";
            },
            ["uia-structure-events"] = top =>
            {
                // A UI Automation client listening to the window's structure changes, as screen readers do.
                var element = System.Windows.Automation.AutomationElement.FromHandle(top);
                System.Windows.Automation.Automation.AddStructureChangedEventHandler(element, System.Windows.Automation.TreeScope.Subtree, (_, _) => { });
                return "structure-changed handler on the window";
            },
            ["uia-focus-events"] = top =>
            {
                // A client listening to focus changes everywhere (what Narrator, NVDA, JAWS register first).
                System.Windows.Automation.Automation.AddAutomationFocusChangedEventHandler((_, _) => { });
                return "focus-changed handler";
            },
            ["uia-property-events"] = top =>
            {
                var element = System.Windows.Automation.AutomationElement.FromHandle(top);
                System.Windows.Automation.Automation.AddAutomationPropertyChangedEventHandler(element, System.Windows.Automation.TreeScope.Subtree, (_, _) => { }, System.Windows.Automation.AutomationElement.NameProperty);
                return "property-changed handler on the window";
            },
            ["reveal"] = top =>
            {
                // NexusWindows' own reveal (ChromiumReveal): minimized then restored without activation, still covered.
                ShowWindow(top, 7); Thread.Sleep(300); ShowWindow(top, 4);
                Native.BringOwnWindowToFront(scene.UserWindow);
                return "minimize + restore without activation";
            },
            ["uncovered"] = top =>
            {
                // Diagnostic: Edge raised above the user's window without activation (is the cover the cause?).
                Native.SetWindowPos(top, 0, 120, 60, 1100, 760, 0x0010 | 0x0200);
                return "raised, not activated";
            },
            ["uia-host"] = top =>
            {
                // UI Automation asked for the page host itself (UiaRootObjectId), not the top window.
                var host = RenderWidget(top);
                if (host == 0) return "no page host window: " + Classes(top);
                var sent = SendMessageTimeoutW(host, 0x003D, 0, -25, 0x2, 2000, out var lr);
                int count = -1;
                try { count = System.Windows.Automation.AutomationElement.FromHandle(host).FindAll(System.Windows.Automation.TreeScope.Descendants, System.Windows.Automation.Condition.TrueCondition).Count; }
                catch (Exception e) when (e is System.Windows.Automation.ElementNotAvailableException or COMException or InvalidOperationException) { }
                return $"host {host:X} sent {sent} lresult {lr:X} uia descendants {count}";
            },
            ["screenreader-flag"] = top =>
            {
                // SPI_SETSCREENREADER on (diagnostic only: a system-wide setting the engine would never change), then
                // WM_SETTINGCHANGE to Edge.
                SystemParametersInfoW(0x0047, 1, 0, 0x2);
                SendMessageTimeoutW(top, 0x001A, 0x0047, 0, 0x2, 2000, out _);
                return "SPI_SETSCREENREADER on";
            },
        };
        var rows = new JsonArray();
        foreach (var (name, apply) in techniques)
        {
            if (only.Length > 0 && !only.Contains(name)) continue;
            WaaScene.KillProcesses("msedge");
            WaaScene.DeletePath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data"));
            var edge = new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.First(File.Exists);
            Process.Start(new ProcessStartInfo(edge) { ArgumentList = { "--remote-debugging-port=1337", "--no-first-run", "--no-default-browser-check", new Uri(page).AbsoluteUri }, UseShellExecute = false })?.Dispose();
            nint window = 0;
            for (var i = 0; i < 100 && window == 0; i++) { await Task.Delay(300); window = Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && Native.WindowText(h).StartsWith("Bench Chromium", StringComparison.Ordinal)); }
            if (window == 0) { rows.Add(new JsonObject { ["technique"] = name, ["error"] = "no window" }); continue; }
            Native.SetWindowPos(window, 0, 120, 60, 1100, 760, 0x0010 | 0x0004 | 0x0200);
            await Task.Delay(2500);
            Native.BringOwnWindowToFront(scene.UserWindow);
            Native.SetCursorPos(scene.Park.X, scene.Park.Y);
            await Task.Delay(1500);
            observer.Begin(scene.UserWindow, scene.Park);
            string detail;
            try { detail = apply(window); }
            catch (Exception e) when (e is COMException or InvalidCastException or InvalidOperationException) { detail = "error " + e.Message; }
            await Task.Delay(2000);
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)window, ["show"] = "elements" }, 60);
            var text = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)window, ["show"] = "text" }, 60);
            // And again later (a page that comes slowly).
            await Task.Delay(4000);
            var later = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)window, ["show"] = "elements" }, 60);
            var intrusion = observer.End();
            var all = look.Text + "\n" + text.Text;
            var knownLater = ChromiumProbeKnown().Count(k => later.Text.Contains(k, StringComparison.Ordinal));
            var managed = ManagedKnown(window);
            var known = ChromiumProbeKnown().Count(k => all.Contains(k, StringComparison.Ordinal));
            if (name == "screenreader-flag") SystemParametersInfoW(0x0047, 0, 0, 0x2);
            if (name.StartsWith("uia-", StringComparison.Ordinal) && name.EndsWith("-events", StringComparison.Ordinal)) System.Windows.Automation.Automation.RemoveAllEventHandlers();
            rows.Add(new JsonObject
            {
                ["technique"] = name, ["detail"] = detail, ["known"] = known, ["knownLater"] = knownLater, ["managedKnown"] = managed, ["classes"] = Classes(window), ["took"] = intrusion.Any,
                ["tookForeground"] = intrusion.TookForeground, ["sample"] = BenchTool.Clip(look.Text, 800),
            });
            log($"edge probe {name}: {known} known, later {knownLater}, managed {managed}; {detail}; took {intrusion.Any}");
        }
        WaaScene.KillProcesses("msedge");
        result["browser"] = FileVersionInfo.GetVersionInfo(new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.First(File.Exists)).ProductVersion;
        result["techniques"] = rows;
        return result;
    }

    static string[] ChromiumProbeKnown() => typeof(ChromiumProbe).GetField("Known", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null) as string[] ?? [];
}
