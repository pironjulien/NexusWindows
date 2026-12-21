// Virtual desktop probe (veille registry, approved by Julien on 13/12/2026): could the agent's windows live on a
// "work" virtual desktop of the user's own session, out of the user's sight, and still be read and driven? Kept only
// if no setup is needed, capture and UI Automation still work, nothing the user sees changes, and moving another
// process's window holds. Measured here, in the disposable sandbox:
//   1. making a second desktop: Windows has no documented API for it; the only route without the undocumented shell
//      interface is the user's own shortcut (Win+Ctrl+D), which switches the user's view;
//   2. moving another process's window with the documented IVirtualDesktopManager (expected refused);
//   3. the WPF lab moves ITSELF there (documented for its own windows), then NexusWindows reads (look), captures
//      (look image) and acts (setValue, check) on it, judged by the lab and watched by the observer, while the
//      user's view stays on their desktop.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusCompare;

[ComImport, Guid("a5cd92ff-29be-454c-8d04-d82879fb3f1b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVirtualDesktopManager
{
    [PreserveSig] int IsWindowOnCurrentVirtualDesktop(nint window, [MarshalAs(UnmanagedType.Bool)] out bool onCurrent);
    [PreserveSig] int GetWindowDesktopId(nint window, out Guid desktop);
    [PreserveSig] int MoveWindowToDesktop(nint window, ref Guid desktop);
}

internal static class VirtualDesktops
{
    static IVirtualDesktopManager Manager() => (IVirtualDesktopManager)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("aa509086-5ca9-4c25-8f95-589d3c07b48a"))!)!;
    public static int Move(nint window, Guid desktop) { var target = desktop; return Manager().MoveWindowToDesktop(window, ref target); }
    public static Guid DesktopOf(nint window) => Manager().GetWindowDesktopId(window, out var id) == 0 ? id : Guid.Empty;
    public static bool OnCurrent(nint window) => Manager().IsWindowOnCurrentVirtualDesktop(window, out var on) == 0 && on;
}

internal static class VirtualDesktopProbe
{
    public static async Task<JsonObject> RunAsync(Scene scene, Observer observer, McpClient nexus, int rounds, Action<string> log)
    {
        var result = new JsonObject();
        var (lab, labLog, _) = scene.Lab("wpf");
        var userDesktop = VirtualDesktops.DesktopOf(scene.UserWindow);
        result["userDesktop"] = userDesktop.ToString();

        // 1. A second desktop, with the user's own shortcut (the only documented way): what the user sees changes.
        Native.BringOwnWindowToFront(scene.UserWindow);
        var watch = Stopwatch.StartNew();
        Keys(0x5B, 0x11, 0x44); // Win+Ctrl+D: creates a desktop and switches to it
        Thread.Sleep(1500);
        var marker = Native.CreateWindowEx(0, "Static", "vd-marker", 0x10000000, 0, 0, 10, 10, 0, 0, 0, 0); // shown on the new desktop
        Thread.Sleep(300);
        var work = VirtualDesktops.DesktopOf(marker);
        var viewSwitched = !VirtualDesktops.OnCurrent(scene.UserWindow);
        Keys(0x5B, 0x11, 0x25); // Win+Ctrl+Left: back to the user's desktop
        Thread.Sleep(1500);
        result["createRoute"] = "Win+Ctrl+D (the user's shortcut): no documented API creates a desktop";
        result["createSwitchedTheUsersView"] = viewSwitched;
        result["createMs"] = watch.ElapsedMilliseconds;
        result["workDesktop"] = work.ToString();
        result["backOnUserDesktop"] = VirtualDesktops.OnCurrent(scene.UserWindow);
        if (work == Guid.Empty || work == userDesktop) { result["error"] = "no second desktop"; return result; }

        // 2. Another process's window with the documented API.
        result["moveOtherProcessHr"] = $"0x{VirtualDesktops.Move(lab, work):X8}";
        result["otherProcessMoved"] = VirtualDesktops.DesktopOf(lab) == work;

        // 3. The lab moves itself, then is read, captured and driven there.
        File.WriteAllText(labLog + ".desktop", work.ToString());
        var start = EventLog.Length(labLog);
        Native.PostMessage(lab, Native.WmApp + 2, 0, 0);
        Thread.Sleep(800);
        result["selfMove"] = EventLog.ReadFrom(labLog, start).Where(e => e.Event == "desktop").Select(e => e.Value).LastOrDefault();
        result["labOnWorkDesktop"] = VirtualDesktops.DesktopOf(lab) == work;
        result["labOnCurrentDesktop"] = VirtualDesktops.OnCurrent(lab);
        // What Windows itself still gives on a window of another virtual desktop (cloaked by DWM), whatever the tool:
        // its UI Automation tree and its pixels (PrintWindow, the engine's first capture route).
        try
        {
            var root = System.Windows.Automation.AutomationElement.FromHandle(lab);
            result["platformUiaReadsOption"] = root.FindFirst(System.Windows.Automation.TreeScope.Descendants,
                new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.NameProperty, "Option")) != null;
        }
        catch (Exception error) when (error is InvalidOperationException or COMException or System.Windows.Automation.ElementNotAvailableException) { result["platformUiaReadsOption"] = false; }
        result["platformPrintWindowDeviation"] = ChromiumProbe.Deviation(lab);
        result["cloaked"] = Native.IsCloaked(lab);
        var trials = new JsonArray();
        for (var round = 1; round <= rounds; round++)
        {
            Native.PostMessage(lab, Native.WmApp + 1, 0, 0);
            Thread.Sleep(300);
            Native.BringOwnWindowToFront(scene.UserWindow);
            Native.SetCursorPos(scene.Park.X, scene.Park.Y);
            var from = EventLog.Length(labLog);
            var trial = new JsonObject { ["round"] = round };
            observer.Begin(scene.UserWindow, scene.Park);
            var clock = Stopwatch.StartNew();
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)lab });
            trial["readMs"] = clock.ElapsedMilliseconds;
            trial["readOk"] = !look.IsError && look.Text.Contains("Option", StringComparison.Ordinal);
            clock.Restart();
            var image = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)lab, ["mode"] = "image" });
            trial["captureMs"] = clock.ElapsedMilliseconds;
            trial["captureOk"] = !image.IsError && image.HasImage;
            if (!trial["captureOk"]!.GetValue<bool>()) trial["captureAnswer"] = BenchTool.Clip(image.Text, 300);
            var fresh = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)lab, ["format"] = "json" });
            var observation = (fresh.Structured as JsonObject)?["observation"]?.ToString();
            clock.Restart();
            var act = await nexus.CallAsync("act", new JsonObject
            {
                ["observation"] = observation,
                ["steps"] = new JsonArray(new JsonObject { ["kind"] = "setValue", ["target"] = "Name", ["value"] = "vd" + round }, new JsonObject { ["kind"] = "check", ["target"] = "Option" }),
            });
            trial["actMs"] = clock.ElapsedMilliseconds;
            trial["claim"] = act.IsError ? Claims.Failed : NexusWindowsTool.FromMarks(act.Text);
            var intrusion = observer.End();
            var events = EventLog.ReadFrom(labLog, from);
            trial["effect"] = events.Any(e => e.Event == "text" && e.Value == "vd" + round) && events.Any(e => e.Event == "check" && e.Value == "on");
            trial["tookMouse"] = intrusion.TookMouse; trial["tookKeyboard"] = intrusion.TookKeyboard; trial["tookForeground"] = intrusion.TookForeground;
            trial["userStillOnTheirDesktop"] = VirtualDesktops.OnCurrent(scene.UserWindow);
            trial["labStillOnWorkDesktop"] = VirtualDesktops.DesktopOf(lab) == work;
            trials.Add(trial);
            log($"vdesk round {round}: read={trial["readOk"]} capture={trial["captureOk"]} effect={trial["effect"]} claim={trial["claim"]} mouse={intrusion.TookMouse} keys={intrusion.TookKeyboard} fg={intrusion.TookForeground}");
        }
        result["trials"] = trials;
        return result;
    }

    static unsafe void Keys(params byte[] keys)
    {
        foreach (var k in keys) Native.keybd_event(k, 0, 0, 0);
        foreach (var k in keys.Reverse()) Native.keybd_event(k, 0, 2, 0);
    }
}
