// The scene of every trial, inside the disposable sandbox: the lab apps and real Windows apps, covered by a maximized
// "user" window that holds the foreground, as a person's own work would. Before each trial the scene is reset outside
// the measurement (lab reset, a new Notepad file, Calculator cleared, the window covered or minimized, the cursor
// parked); after it, the judge reads the effect from the app itself: its event log, its controls, the saved file, the
// Calculator display or the registry value the Settings toggle writes.
using System.Diagnostics;
using System.Globalization;
using System.Windows.Automation;
using Microsoft.Win32;

namespace NexusCompare;

internal enum TaskKind { Text, Check, Select, Menu, Click, NotepadTypeSave, CalculatorAdd, SettingsToggle }

internal sealed record BenchTask(string Id, string App, TaskKind Kind, string Description, bool Minimized = false);

/// <summary>What the tool is asked to act on, and what the judge expects.</summary>
internal sealed record Target(nint Hwnd, uint Pid, string Title, string Value, bool Expected, string FilePath = "");

internal sealed record Verdict(bool Effect, string Detail);

internal static class Tasks
{
    public static readonly BenchTask[] All =
    [
        new("wpf-text", "wpf", TaskKind.Text, "Type a value into the Name field of a covered WPF window"),
        new("wpf-check", "wpf", TaskKind.Check, "Set the Option check box of a covered WPF window"),
        new("wpf-list", "wpf", TaskKind.Select, "Select Bravo in the Items list of a covered WPF window"),
        new("wpf-menu", "wpf", TaskKind.Menu, "Run File > Action from the menu of a covered WPF window"),
        new("wpf-minimized-click", "wpf", TaskKind.Click, "Click Validate in a minimized WPF window", Minimized: true),
        new("win32-text", "win32", TaskKind.Text, "Type a value into the Name field of a covered Win32 window"),
        new("win32-check", "win32", TaskKind.Check, "Set the Option check box of a covered Win32 window"),
        new("win32-list", "win32", TaskKind.Select, "Select Bravo in the Items list of a covered Win32 window"),
        new("win32-menu", "win32", TaskKind.Menu, "Run File > Action from the menu of a covered Win32 window"),
        new("win32-minimized-click", "win32", TaskKind.Click, "Click Validate in a minimized Win32 window", Minimized: true),
        new("notepad-type-save", "notepad", TaskKind.NotepadTypeSave, "Append a line to a covered Notepad document and save it (Ctrl+S)"),
        new("calculator-add", "calculator", TaskKind.CalculatorAdd, "Compute 12 + 30 in a covered Calculator"),
        new("settings-toggle", "settings", TaskKind.SettingsToggle, "Flip the \"Always show scrollbars\" toggle in a covered Settings window"),
    ];
}

/// <summary>Visible names of the real Windows apps in the sandbox's display language (the sandbox runs the host's
/// Windows image, so its language). The tools look elements up by these names, as an agent reading the screen would.</summary>
internal sealed record Names(string Settings, string ScrollbarsToggle, string Calculator, string[] CalculatorKeys, string NotepadEditor)
{
    public static Names Current => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr"
        ? new("Paramètres", "Toujours afficher les barres de défilement", "Calculatrice", ["Un", "Deux", "Plus", "Trois", "Zéro", "Égal à"], "Éditeur de texte")
        : new("Settings", "Always show scrollbars", "Calculator", ["One", "Two", "Plus", "Three", "Zero", "Equals"], "Text Editor");
}

internal sealed class Scene : IDisposable
{
    public static readonly Names Names = Names.Current;
    const string SettingsUri = "ms-settings:easeofaccess-visualeffects";
    const string CalculatorApp = @"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App";
    readonly string work, self;
    readonly CoverWindow cover;
    readonly Dictionary<string, (Process Process, nint Hwnd, string Log)> labs = [];
    Process? notepad;
    nint notepadWindow;
    long logOffset;
    int counter;

    public nint UserWindow => cover.Hwnd;
    public CoverWindow Cover => cover;
    public NativePoint Park { get; }
    public List<string> Unavailable { get; } = [];
    public int LabRestarts { get; private set; }
    public (nint Hwnd, string Log, uint Pid) Lab(string kind) => (labs[kind].Hwnd, labs[kind].Log, (uint)labs[kind].Process.Id);

    readonly string notepadExe;

    public Scene(string workFolder, string notepadExecutable, bool calculator)
    {
        if (!calculator) Unavailable.Add("calculator");
        work = workFolder;
        notepadExe = notepadExecutable;
        Directory.CreateDirectory(work);
        self = Environment.ProcessPath ?? throw new InvalidOperationException("No process path.");
        cover = new CoverWindow();
        Native.GetWindowRect(cover.Hwnd, out var rect);
        Park = new NativePoint { X = rect.Left + rect.Width / 2, Y = rect.Bottom - 120 };
        StartLab("win32", 60, 60);
        StartLab("wpf", 460, 60);
        StartRealApps();
    }

    void StartLab(string kind, int x, int y)
    {
        var log = Path.Combine(work, $"lab-{kind}.jsonl");
        if (!File.Exists(log)) File.WriteAllText(log, "");
        var start = EventLog.Length(log);
        var process = Process.Start(new ProcessStartInfo(self) { ArgumentList = { "lab", kind, "--log", log, "--x", x.ToString(CultureInfo.InvariantCulture), "--y", y.ToString(CultureInfo.InvariantCulture) }, UseShellExecute = false })
            ?? throw new InvalidOperationException("Lab did not start.");
        nint hwnd = 0;
        for (var i = 0; i < 200 && hwnd == 0; i++)
        {
            Thread.Sleep(100);
            var ready = EventLog.ReadFrom(log, start).FirstOrDefault(e => e.Event == "ready");
            if (ready.Event is not null) hwnd = nint.Parse(ready.Value, CultureInfo.InvariantCulture);
        }
        if (hwnd == 0) throw new InvalidOperationException($"The {kind} lab did not open its window.");
        labs[kind] = (process, hwnd, log);
    }

    void StartRealApps()
    {
        // Calculator and Settings stay open for the whole run; Notepad gets a new document per trial.
        if (!Unavailable.Contains("calculator"))
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { CalculatorApp }, UseShellExecute = false });
            if (WaitWindow(h => Native.WindowText(h) == Names.Calculator, 20000) == 0) Unavailable.Add("calculator");
        }
        catch (System.ComponentModel.Win32Exception) { Unavailable.Add("calculator"); }
        try
        {
            Process.Start(new ProcessStartInfo(SettingsUri) { UseShellExecute = true });
            if (WaitWindow(h => Native.WindowText(h) == Names.Settings, 20000) == 0) Unavailable.Add("settings");
        }
        catch (System.ComponentModel.Win32Exception) { Unavailable.Add("settings"); }
        if (!File.Exists(notepadExe)) Unavailable.Add("notepad");
        Thread.Sleep(3000);
    }

    static nint WaitWindow(Func<nint, bool> match, int timeoutMs)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeoutMs)
        {
            var found = Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && match(h));
            if (found != 0) return found;
            Thread.Sleep(200);
        }
        return 0;
    }

    static nint FindWindow(string title) => Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && Native.WindowText(h) == title);

    /// <summary>Resets the app of a task, covers (or minimizes) its window and gives the foreground back to the user
    /// window, then parks the cursor. Returns the target and the value the judge will expect.</summary>
    public Target Prepare(BenchTask task, string tool, int round)
    {
        counter++;
        var token = $"{tool}-{round}-{counter}";
        Target target;
        switch (task.App)
        {
            case "win32":
            case "wpf":
            {
                if (!Native.IsWindow(labs[task.App].Hwnd))
                {
                    // The app died during the previous trial (its log says why): a new one for this trial.
                    LabRestarts++;
                    try { labs[task.App].Process.Kill(true); } catch (InvalidOperationException) { }
                    labs[task.App].Process.Dispose();
                    StartLab(task.App, task.App == "win32" ? 60 : 460, 60);
                }
                var (_, hwnd, log) = labs[task.App];
                var before = EventLog.Length(log);
                Native.PostMessage(hwnd, Native.WmApp + 1, 0, 0);
                for (var i = 0; i < 50 && !EventLog.ReadFrom(log, before).Any(e => e.Event == "reset"); i++) Thread.Sleep(50);
                logOffset = EventLog.Length(log);
                Home(hwnd, task.App == "win32" ? 60 : 460, 60, 360, task.App == "win32" ? 300 : 360);
                target = new Target(hwnd, Native.ProcessOf(hwnd), Native.WindowText(hwnd), token, true);
                break;
            }
            case "notepad":
            {
                CloseNotepad();
                var file = Path.Combine(work, $"note-{counter}.txt");
                File.WriteAllText(file, "Bench note\r\n");
                var name = Path.GetFileName(file);
                notepad = Process.Start(new ProcessStartInfo(notepadExe) { ArgumentList = { file }, UseShellExecute = false });
                notepadWindow = WaitWindow(h => Native.WindowText(h).Contains(name, StringComparison.OrdinalIgnoreCase), 20000);
                if (notepadWindow == 0) throw new InvalidOperationException("Notepad did not open the document.");
                Thread.Sleep(1000);
                if (!File.Exists(Path.Combine(work, "..", "uia-notepad.txt"))) DumpTree(notepadWindow, Path.Combine(work, "..", "uia-notepad.txt"));
                Home(notepadWindow, 120, 120, 700, 500);
                target = new Target(notepadWindow, Native.ProcessOf(notepadWindow), Native.WindowText(notepadWindow), token, true, file);
                break;
            }
            case "calculator":
            {
                var hwnd = FindWindow(Names.Calculator);
                ClearCalculator(hwnd);
                Home(hwnd, 200, 100, 340, 560);
                target = new Target(hwnd, Native.ProcessOf(hwnd), Names.Calculator, "42", true);
                break;
            }
            case "settings":
            {
                var hwnd = FindWindow(Names.Settings);
                Home(hwnd, 150, 80, 1000, 700);
                target = new Target(hwnd, Native.ProcessOf(hwnd), Names.Settings, Names.ScrollbarsToggle, !AlwaysShowScrollbars());
                break;
            }
            default: throw new ArgumentException("Unknown app " + task.App);
        }
        if (task.Minimized) Native.ShowWindow(target.Hwnd, Native.SwShowMinNoActive);
        Thread.Sleep(300);
        if (!Native.BringOwnWindowToFront(cover.Hwnd)) throw new InvalidOperationException("The user window could not take the foreground back.");
        Native.SetCursorPos(Park.X, Park.Y);
        Thread.Sleep(400);
        return target;
    }

    /// <summary>Puts a window back to its place and size, restored, without activating it.</summary>
    static void Home(nint hwnd, int x, int y, int width, int height)
    {
        if (Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SwShowNoActivate);
        // SWP_NOACTIVATE | SWP_NOZORDER | SWP_NOOWNERZORDER
        Native.SetWindowPos(hwnd, 0, x, y, width, height, 0x0010 | 0x0004 | 0x0200);
    }

    /// <summary>Whether the window is under the user window (covered) and not minimized, as the trial requires.</summary>
    public string Placement(Target target)
    {
        if (Native.IsIconic(target.Hwnd)) return "minimized";
        var order = Native.TopLevelWindows();
        Native.GetWindowRect(target.Hwnd, out var t);
        Native.GetWindowRect(cover.Hwnd, out var c);
        var overlaps = t.Left < c.Right && c.Left < t.Right && t.Top < c.Bottom && c.Top < t.Bottom;
        return overlaps && order.IndexOf(cover.Hwnd) < order.IndexOf(target.Hwnd) ? "covered" : "visible";
    }

    public Verdict Judge(BenchTask task, Target target)
    {
        // The effect may arrive after the tool answered: poll up to 3 s, then keep listening 0.8 s for a duplicate.
        var watch = Stopwatch.StartNew();
        Verdict verdict;
        do
        {
            verdict = JudgeOnce(task, target);
            if (verdict.Effect) break;
            Thread.Sleep(100);
        }
        while (watch.ElapsedMilliseconds < 3000);
        if (verdict.Effect && task.Kind is TaskKind.Menu or TaskKind.Click)
        {
            Thread.Sleep(800);
            verdict = JudgeOnce(task, target);
        }
        return verdict;
    }

    Verdict JudgeOnce(BenchTask task, Target target)
    {
        switch (task.App)
        {
            case "win32":
            case "wpf":
            {
                var events = EventLog.ReadFrom(labs[task.App].Log, logOffset);
                var seen = string.Join(" | ", events.Select(e => $"{e.Event} {e.Value}"));
                if (!Native.IsWindow(target.Hwnd)) seen = "APP CLOSED OR CRASHED | " + seen;
                if (seen.Length > 300) seen = seen[..300];
                bool ok;
                if (task.App == "win32" && Native.IsWindow(target.Hwnd))
                {
                    var state = Win32Lab.ReadState(target.Hwnd);
                    ok = task.Kind switch
                    {
                        TaskKind.Text => state.Name == target.Value,
                        TaskKind.Check => state.Option,
                        TaskKind.Select => state.Selected == "Bravo",
                        TaskKind.Menu => events.Count(e => e.Event == "menu") == 1,
                        TaskKind.Click => events.Count(e => e.Event == "click") == 1,
                        _ => false,
                    };
                    return new Verdict(ok, $"state name='{state.Name}' option={state.Option} selected='{state.Selected}'; events: {seen}");
                }
                string? Last(string name) => events.LastOrDefault(e => e.Event == name).Value;
                ok = task.Kind switch
                {
                    TaskKind.Text => Last("text") == target.Value,
                    TaskKind.Check => Last("check") == "on",
                    TaskKind.Select => Last("select") == "Bravo",
                    TaskKind.Menu => events.Count(e => e.Event == "menu") == 1,
                    TaskKind.Click => events.Count(e => e.Event == "click") == 1,
                    _ => false,
                };
                return new Verdict(ok, "events: " + seen);
            }
            case "notepad":
            {
                string text;
                try { text = File.ReadAllText(target.FilePath); }
                catch (IOException) { text = ""; }
                var editor = Native.IsWindow(target.Hwnd) ? Native.ControlText(Native.GetDlgItem(target.Hwnd, 15)) : "(closed)";
                return new Verdict(text.Contains(target.Value, StringComparison.Ordinal),
                    "file: " + text.Replace("\r\n", "\\n", StringComparison.Ordinal) + " | editor: " + editor.Replace("\r\n", "\\n", StringComparison.Ordinal));
            }
            case "calculator":
            {
                var display = CalculatorDisplay(target.Hwnd);
                return new Verdict(display.TrimEnd().EndsWith("42", StringComparison.Ordinal) && !display.Contains("1242", StringComparison.Ordinal), "display: " + display);
            }
            case "settings":
            {
                var now = AlwaysShowScrollbars();
                return new Verdict(now == target.Expected, $"always show scrollbars: {now} (expected {target.Expected})");
            }
            default: return new Verdict(false, "unknown app");
        }
    }

    /// <summary>HKCU\Control Panel\Accessibility\DynamicScrollbars: 0 when "Always show scrollbars" is on.</summary>
    static bool AlwaysShowScrollbars()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Accessibility");
        return key?.GetValue("DynamicScrollbars") is int value && value == 0;
    }

    static AutomationElement? Find(nint hwnd, string automationId)
    {
        try
        {
            return AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, automationId));
        }
        catch (ElementNotAvailableException) { return null; }
    }

    /// <summary>The window's UI Automation tree as the bench reads it (role, name, id): written once per app so that
    /// anyone can check the names the tools were asked to find.</summary>
    public static void DumpTree(nint hwnd, string path)
    {
        var lines = new List<string>();
        void Walk(AutomationElement element, int depth)
        {
            if (lines.Count > 600 || depth > 25) return;
            try
            {
                var c = element.Current;
                lines.Add($"{new string(' ', depth * 2)}{c.ControlType?.ProgrammaticName.Replace("ControlType.", "", StringComparison.Ordinal) ?? "?"} \"{c.Name}\" id={c.AutomationId}");
                var child = TreeWalker.ControlViewWalker.GetFirstChild(element);
                while (child is not null)
                {
                    Walk(child, depth + 1);
                    child = TreeWalker.ControlViewWalker.GetNextSibling(child);
                }
            }
            catch (Exception error) when (error is ElementNotAvailableException or InvalidOperationException or System.Runtime.InteropServices.COMException) { }
        }
        try { Walk(AutomationElement.FromHandle(hwnd), 0); }
        catch (ElementNotAvailableException) { lines.Add("(window gone)"); }
        File.WriteAllLines(path, lines);
    }

    public IEnumerable<(string App, nint Hwnd)> Windows()
    {
        foreach (var (kind, lab) in labs) yield return (kind, lab.Hwnd);
        if (FindWindow(Names.Calculator) is var calc && calc != 0) yield return ("calculator", calc);
        if (FindWindow(Names.Settings) is var settings && settings != 0) yield return ("settings", settings);
    }

    static string CalculatorDisplay(nint hwnd) => Find(hwnd, "CalculatorResults")?.Current.Name ?? "(no display)";

    /// <summary>Clears Calculator through its own Clear button (bench setup, outside the measurement).</summary>
    static void ClearCalculator(nint hwnd)
    {
        foreach (var id in new[] { "clearButton", "clearEntryButton" })
            if (Find(hwnd, id) is { } button && button.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern))
            {
                ((InvokePattern)pattern).Invoke();
                Thread.Sleep(200);
            }
    }

    /// <summary>Closes the trial's Notepad (its document is already judged; an unsaved one is discarded).</summary>
    public void CloseNotepad()
    {
        if (notepadWindow != 0)
        {
            var pid = Native.ProcessOf(notepadWindow);
            try { using var p = Process.GetProcessById((int)pid); p.Kill(); p.WaitForExit(5000); }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            notepadWindow = 0;
        }
        notepad?.Dispose();
        notepad = null;
    }

    public void Dispose()
    {
        CloseNotepad();
        foreach (var (process, _, _) in labs.Values)
        {
            try { process.Kill(true); } catch (InvalidOperationException) { }
            process.Dispose();
        }
        cover.Dispose();
    }
}

/// <summary>The person's own work: a maximized window that holds the foreground during every trial. It lives in a
/// process of its own (NexusCompare user-window): Windows lets a process started by the foreground process take the
/// foreground, and the tools are started by the bench, so with this window in the bench's own process every tool held
/// that right, which the person's real foreground app never gives them (foreground probe of 14/12/2026).</summary>
internal sealed unsafe class CoverWindow : IDisposable
{
    readonly System.Diagnostics.Process process;
    public nint Hwnd { get; }

    public CoverWindow()
    {
        var self = Environment.ProcessPath ?? throw new InvalidOperationException("No process path.");
        process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(self) { ArgumentList = { "user-window" }, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardInput = true })
            ?? throw new InvalidOperationException("The user window did not start.");
        var line = process.StandardOutput.ReadLine() ?? throw new InvalidOperationException("The user window did not report its handle.");
        Hwnd = nint.Parse(line, System.Globalization.CultureInfo.InvariantCulture);
        Native.BringOwnWindowToFront(Hwnd);
    }

    /// <summary>Left clicks the window received (kept by its process in GWLP_USERDATA, low 32 bits).</summary>
    public int Clicks => (int)(Native.GetWindowLongPtr(Hwnd, -21) & 0xFFFFFFFF);
    /// <summary>Times the window lost activation to another window, however briefly (WM_ACTIVATE WA_INACTIVE, kept in
    /// the high 32 bits of GWLP_USERDATA): a foreground event alone may name a window that never held the foreground.</summary>
    public static long Deactivations(nint hwnd) => Native.GetWindowLongPtr(hwnd, -21) >> 32;

    /// <summary>The user window's own process: creates the window, prints its handle, runs until its input closes.</summary>
    public static int Run()
    {
        var instance = Native.GetModuleHandle(0);
        fixed (char* name = "NexusCompareUserWindow")
        {
            var windowClass = new WindowClass { Procedure = &Procedure, Instance = instance, ClassName = name, Background = 6, Cursor = Native.LoadCursor(0, 32512) };
            Native.RegisterClass(windowClass);
        }
        var hwnd = Native.CreateWindowEx(0, "NexusCompareUserWindow", "User's own work (bench cover window)", 0x00CF0000, 0, 0, 800, 600, 0, 0, instance, 0);
        Native.ShowWindow(hwnd, Native.SwMaximize);
        var thread = Native.GetCurrentThreadId();
        // The bench closes our input when it ends: the window ends with it. Before that, a line on the input is a gesture
        // of the user's own application (the foreground lock scenarios of the omnibox bench): "spawn" starts a program of
        // ours that opens its window and asks for the foreground (an application the user's app starts), "own" opens a
        // second window of this application and brings it in front.
        new Thread(() =>
        {
            try
            {
                while (Console.In.ReadLine() is { } line)
                {
                    if (line == "spawn") System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { ArgumentList = { "fg-probe" }, UseShellExecute = false })?.Dispose();
                    // "start <command line>": a program this application starts without activation (SW_SHOWNOACTIVATE), as the
                    // foreground application: Windows gives it the whole launch right to the foreground.
                    else if (line.StartsWith("start ", StringComparison.Ordinal))
                    {
                        var startup = new Native.LaunchStartupInfo { cb = System.Runtime.InteropServices.Marshal.SizeOf<Native.LaunchStartupInfo>(), dwFlags = 1, wShowWindow = 4 };
                        if (Native.CreateLaunchProcess(null, (line[6..] + "\0").ToCharArray(), 0, 0, false, 0, 0, null, ref startup, out var info)) { Native.CloseLaunchHandle(info.hThread); Native.CloseLaunchHandle(info.hProcess); }
                    }
                    else if (line.StartsWith("allow ", StringComparison.Ordinal)) Native.AllowSetForegroundWindow(uint.Parse(line[6..], System.Globalization.CultureInfo.InvariantCulture));
                    else if (line == "own") Native.PostThreadMessage(thread, 0x8001 /* WM_APP + 1 */, 0, 0);
                }
            }
            catch (IOException) { }
            Native.PostThreadMessage(thread, 0x0012, 0, 0);
        }) { IsBackground = true }.Start();
        Console.Out.WriteLine(((long)hwnd).ToString(System.Globalization.CultureInfo.InvariantCulture));
        Console.Out.Flush();
        while (Native.GetMessage(out var message, 0, 0, 0) > 0)
        {
            if (message.Message == 0x8001)
            {
                var second = Native.CreateWindowEx(0, "NexusCompareUserWindow", "User's own second window", 0x00CF0000, 200, 200, 500, 300, 0, 0, instance, 0);
                Native.ShowWindow(second, Native.SwShowNormal);
                Native.SetForegroundWindow(second);
                continue;
            }
            Native.TranslateMessage(message);
            Native.DispatchMessage(message);
        }
        return 0;
    }

    /// <summary>Asks the user's application to make a gesture of its own ("spawn", "own": see Run).</summary>
    public void Send(string line) { process.StandardInput.WriteLine(line); process.StandardInput.Flush(); }

    /// <summary>A program started by the user's application: opens its window and asks for the foreground, then ends
    /// after a few seconds.</summary>
    public static int Probe()
    {
        var instance = Native.GetModuleHandle(0);
        fixed (char* name = "NexusCompareProbeWindow")
        {
            var windowClass = new WindowClass { Procedure = &Procedure, Instance = instance, ClassName = name, Background = 6, Cursor = Native.LoadCursor(0, 32512) };
            Native.RegisterClass(windowClass);
        }
        var hwnd = Native.CreateWindowEx(0, "NexusCompareProbeWindow", "Started by the user's application", 0x00CF0000, 260, 260, 500, 300, 0, 0, instance, 0);
        Native.ShowWindow(hwnd, Native.SwShowNormal);
        Native.SetForegroundWindow(hwnd);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 6000)
        {
            while (Native.PeekMessage(out var message, 0, 0, 0, 1)) { Native.TranslateMessage(message); Native.DispatchMessage(message); }
            Thread.Sleep(20);
        }
        return 0;
    }

    [UnmanagedCallersOnly]
    static nint Procedure(nint hwnd, uint message, nint wParam, nint lParam)
    {
        if (message == 0x0201) Native.SetWindowLongPtr(hwnd, -21, Native.GetWindowLongPtr(hwnd, -21) + 1); // WM_LBUTTONDOWN
        if (message == 0x0006 && (wParam & 0xFFFF) == 0) Native.SetWindowLongPtr(hwnd, -21, (nint)(Native.GetWindowLongPtr(hwnd, -21) + (1L << 32))); // WM_ACTIVATE, WA_INACTIVE
        return Native.DefWindowProc(hwnd, message, wParam, lParam);
    }

    public void Dispose()
    {
        try { process.StandardInput.Close(); if (!process.WaitForExit(3000)) process.Kill(); }
        catch (Exception error) when (error is InvalidOperationException or IOException or System.ComponentModel.Win32Exception) { }
        process.Dispose();
    }
}
