// Pen probe (veille registry, idea of 2026-11-08, approved as a trial on 2026-12-13): can a synthetic pen tap
// (InjectSyntheticPointerInput, POINTER_FEEDBACK_NONE, no AttachThreadInput) give a WPF window a double click or a
// context menu without touching the person's cursor, foreground or screen? The WPF lab is put on top of the user's
// window WITHOUT being activated (a pen reaches what is visible at the point), the user's window keeps the foreground,
// the cursor is parked. The lab logs what it received; the observer measures cursor, foreground and injected input,
// and the cursor's visibility is sampled (a pen hides the mouse cursor: a visible change on the screen).
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Windows.Automation;

namespace NexusCompare;

internal static class PenProbe
{
    const int PtPen = 3, FeedbackNone = 3;
    const uint InRange = 0x2, InContact = 0x4, FirstButton = 0x10, SecondButton = 0x20, Down = 0x10000, Update = 0x20000, Up = 0x40000;

    public static JsonObject Run(Scene scene, Observer observer, int rounds, Action<string> log)
    {
        var trials = new JsonArray();
        var device = Native.CreateSyntheticPointerDevice(PtPen, 1, FeedbackNone);
        if (device == 0) return new JsonObject { ["error"] = "CreateSyntheticPointerDevice(PT_PEN, POINTER_FEEDBACK_NONE) failed", ["trials"] = trials };
        try
        {
            for (var round = 1; round <= rounds; round++)
            {
                foreach (var gesture in new[] { "double", "right" })
                {
                    var trial = Trial(scene, observer, device, gesture);
                    trial["round"] = round;
                    trials.Add(trial);
                    log($"pen round {round} {gesture}: effect={trial["effect"]} cursor={trial["cursorMaxDistancePx"]} foreground={trial["tookForeground"]} hidden={trial["cursorHiddenSamples"]} events={trial["events"]?.ToJsonString()}");
                }
            }
        }
        finally { Native.DestroySyntheticPointerDevice(device); }
        var valid = trials.OfType<JsonObject>().Where(t => t["status"]?.ToString() == "valid").ToList();
        bool All(string key) => valid.Count > 0 && valid.All(t => t[key]?.GetValue<bool>() == true);
        bool None(string key) => valid.All(t => t[key]?.GetValue<bool>() != true);
        var summary = new JsonObject
        {
            ["validTrials"] = valid.Count,
            ["effects"] = valid.Count(t => t["effect"]?.GetValue<bool>() == true),
            ["cursorUntouched"] = None("tookMouse"),
            ["foregroundUntouched"] = None("tookForeground"),
            ["cursorNeverHidden"] = valid.All(t => t["cursorHiddenSamples"]?.GetValue<int>() == 0),
            ["allEffects"] = All("effect"),
        };
        summary["keep"] = summary["allEffects"]!.GetValue<bool>() && summary["cursorUntouched"]!.GetValue<bool>() && summary["foregroundUntouched"]!.GetValue<bool>() && summary["cursorNeverHidden"]!.GetValue<bool>();
        return new JsonObject { ["summary"] = summary, ["trials"] = trials };
    }

    static JsonObject Trial(Scene scene, Observer observer, nint device, string gesture)
    {
        var (lab, logPath, _) = scene.Lab("wpf");
        var trial = new JsonObject { ["gesture"] = gesture };
        Native.PostMessage(lab, Native.WmApp + 1, 0, 0); // reset: no selection, no menu open
        Thread.Sleep(300);
        Native.BringOwnWindowToFront(scene.UserWindow);
        Native.SetCursorPos(scene.Park.X, scene.Park.Y);
        // Visible at the point, not active: the user's window (still in front) is moved below the lab for the trial,
        // since Windows does not raise another process's window above the foreground one without activating it.
        // Every other window (Settings, the other lab) out of the way, without activation, for the trial only.
        var aside = Native.TopLevelWindows().Where(h => h != lab && h != scene.UserWindow && Native.IsWindowVisible(h) && !Native.IsIconic(h)
            && Native.WindowText(h).Length > 0 && Native.ClassName(h) is not ("Shell_TrayWnd" or "Progman" or "WorkerW")).ToList();
        foreach (var h in aside) Native.ShowWindow(h, Native.SwShowMinNoActive);
        Native.GetWindowRect(lab, out var labRect);
        Native.ShowWindow(scene.UserWindow, Native.SwShowNoActivate);
        Native.SetWindowPos(scene.UserWindow, 0, 0, labRect.Bottom + 20, 1200, 500, 0x0010);
        Native.BringOwnWindowToFront(scene.UserWindow);
        Native.SetWindowPos(lab, 0, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040);
        Thread.Sleep(300);
        var bravo = AutomationElement.FromHandle(lab).FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Bravo"));
        if (bravo is null) { trial["status"] = "invalid"; trial["detail"] = "Bravo not found"; return trial; }
        var box = bravo.Current.BoundingRectangle;
        var point = new NativePoint { X = (int)(box.X + box.Width / 2), Y = (int)(box.Y + box.Height / 2) };
        var under = Native.GetAncestor(Native.WindowFromPoint(point), 2);
        var userInFront = Native.GetForegroundWindow() == scene.UserWindow;
        trial["status"] = under == lab && userInFront ? "valid" : "invalid";
        if (under != lab || !userInFront) trial["detail"] = $"window at the point: {Native.Describe(under)}; foreground: {Native.Describe(Native.GetForegroundWindow())}";
        var start = EventLog.Length(logPath);
        var hidden = 0;
        var sampling = true;
        observer.Begin(scene.UserWindow, scene.Park);
        var sampler = new Thread(() =>
        {
            while (Volatile.Read(ref sampling))
            {
                var info = new CursorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<CursorInfo>() };
                if (Native.GetCursorInfo(ref info) && (info.Flags & 0x1) == 0) Interlocked.Increment(ref hidden); // CURSOR_SHOWING off
                Thread.Sleep(5);
            }
        }) { IsBackground = true };
        sampler.Start();
        var watch = Stopwatch.StartNew();
        var injected = gesture == "double"
            ? Tap(device, point, barrel: false) && Wait(90) && Tap(device, point, barrel: false)
            : Tap(device, point, barrel: true);
        var injectError = injected ? 0 : System.Runtime.InteropServices.Marshal.GetLastWin32Error();
        Thread.Sleep(900);
        Volatile.Write(ref sampling, false);
        sampler.Join();
        var intrusion = observer.End();
        var events = EventLog.ReadFrom(logPath, start);
        trial["injected"] = injected;
        if (!injected) trial["injectError"] = injectError;
        trial["ms"] = watch.ElapsedMilliseconds;
        trial["effect"] = events.Any(e => e.Event == (gesture == "double" ? "double" : "context"));
        trial["events"] = new JsonArray([.. events.Select(e => (JsonNode)(e.Event + (e.Value.Length > 0 ? ":" + e.Value : "")))]);
        trial["tookMouse"] = intrusion.TookMouse;
        trial["tookForeground"] = intrusion.TookForeground;
        trial["injectedMouseEvents"] = intrusion.InjectedMouseEvents;
        trial["cursorMaxDistancePx"] = intrusion.MaxCursorDistance;
        trial["cursorBackAtPark"] = intrusion.CursorBackAtPark;
        trial["foregroundChanges"] = new JsonArray([.. intrusion.ForegroundChanges.Select(c => (JsonNode)c)]);
        trial["foregroundAtEnd"] = intrusion.ForegroundAtEnd;
        trial["cursorHiddenSamples"] = hidden;
        Native.PostMessage(lab, Native.WmApp + 1, 0, 0);
        Thread.Sleep(200);
        foreach (var h in aside) Native.ShowWindow(h, Native.SwShowNoActivate);
        Native.ShowWindow(scene.UserWindow, Native.SwMaximize);
        Native.BringOwnWindowToFront(scene.UserWindow);
        return trial;
    }

    static bool Wait(int ms) { Thread.Sleep(ms); return true; }

    // One pen tap at a screen point: hover in range, contact (first button, or the barrel button for a right click),
    // lift, leave the range. The same frames a real pen sends, nothing in between.
    static unsafe bool Tap(nint device, NativePoint at, bool barrel)
    {
        var button = barrel ? SecondButton : FirstButton;
        PointerTypeInfo Frame(uint flags, int change)
        {
            var frame = new PointerTypeInfo { Type = PtPen, PenFlags = barrel ? 1u : 0u, PenMask = 0x1, Pressure = (flags & InContact) != 0 ? 512u : 0u };
            frame.Pointer.Type = PtPen;
            frame.Pointer.Flags = flags;
            frame.Pointer.Pixel = at;
            frame.Pointer.ButtonChange = change;
            return frame;
        }
        var frames = new[]
        {
            Frame(InRange | Update, 0),
            Frame(InRange | InContact | button | Down, barrel ? 3 : 1),
            Frame(InRange | Up, barrel ? 4 : 2),
            Frame(Update, 0),
        };
        foreach (var f in frames)
        {
            var copy = f;
            if (!Native.InjectSyntheticPointerInput(device, &copy, 1)) return false;
            Thread.Sleep(15);
        }
        return true;
    }
}
