using System.Text.Json;

// A menu its toolkit draws itself, walked in the background by what it shows (LibreOffice's VCL: its menu bar and menus
// expose nothing to UI Automation and the frame has no Win32 menu; « No Win32 menu bar » refused « Sheet > Insert Sheet
// at End... », « Format > Cells... » in 14 of its 43 WindowsAgentArena tasks, 18/12/2026). Each item is found by its words
// read by OCR in a background capture (the menu bar in the frame's top band, then each menu as it opens), clicked by
// posted mouse messages, which VCL takes behind other windows (labs of 17-18/12/2026). An item not read exactly: the
// menus opened are closed (Escape posted, their closing read back) and nothing else is clicked.
static class DrawnMenu
{
    internal const int MenuBarBand = 90; // the frame's title bar and menu bar, in pixels from its top
    const int OpenWaitMs = 2000;

    // The words of a label as a menu shows them: case, accelerator marks and the trailing ellipsis aside.
    internal static string[] Words(string label) =>
        label.Replace("~", "").Replace("&", "").Replace("…", " ").Replace("...", " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(w => new string(w.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant()).Where(w => w.Length > 0).ToArray();

    // The words of one OCR line that are exactly the label (a menu line may end with its shortcut, « Fill Down Ctrl+D »):
    // in a menu, the line's first words; in the menu bar, any run of words. Their rectangle, or null when absent or twice.
    internal static (int X, int Y)? Find(IEnumerable<Ocr.Line> lines, string label, bool anywhereInLine, int? maxTop = null)
    {
        var wanted = Words(label);
        if (wanted.Length == 0) return null;
        var hits = new List<(int, int)>();
        foreach (var line in lines)
        {
            if (maxTop is { } top && line.Top > top) continue;
            var words = line.Words.Select(w => (Word: w, Text: string.Join("", Words(w.Text)))).Where(w => w.Text.Length > 0).ToList();
            for (var start = 0; start + wanted.Length <= words.Count; start++)
            {
                if (!anywhereInLine && start > 0) break;
                if (!wanted.Select((w, i) => words[start + i].Text == w).All(x => x)) continue;
                var first = words[start].Word; var last = words[start + wanted.Length - 1].Word;
                // In a menu the label is the whole line or is followed by a shortcut; in the bar, any separate run of words.
                if (!anywhereInLine && start + wanted.Length < words.Count && !Shortcut(string.Join(" ", words.Skip(start + wanted.Length).Select(w => w.Word.Text)))) continue;
                hits.Add(((first.Left + last.Left + last.Width) / 2, (Math.Min(first.Top, last.Top) + Math.Max(first.Top + first.Height, last.Top + last.Height)) / 2));
            }
        }
        return hits.Count == 1 ? hits[0] : null;
    }
    internal static bool Shortcut(string rest) =>
        System.Text.RegularExpressions.Regex.IsMatch(rest.Trim(), @"^((ctrl|shift|alt|strg|maj|cmd)\s*\+\s*)+\S+$|^F\d{1,2}$|^[►▶>›]$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    internal static ProgramMenuByNamesJson4 Walk(nint window, string path, JsonElement request)
    {
        var segments = path.Split('>', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0) throw new InvalidOperationException("Invalid menu path");
        // A submenu of a drawn menu opens neither on a posted click nor on a posted pointer move (VCL follows the real
        // pointer: lab of 18/12/2026, « Sheet > Fill Cells > Fill Down », « Data > Calculate > Formula to Value »).
        if (segments.Length > 2)
            throw new BackgroundNotApplicableException($"A submenu of this drawn menu (« {segments[1]} ») does not open in the background (measured): nothing was sent. The command's shortcut, when its menu shows one, goes in the background");
        if (!Win32.IsWindowEnabled(window)) throw new ActionRefusedException("Window is disabled (a modal dialog may be open)");
        var pid = Win32.ProcessOf(window);
        // VCL keeps its frame enabled under its own modal dialogs: a click on the menu bar then opens nothing (lab of
        // 18/12/2026, « Append Sheet » open). Refused before any input, naming the dialog to answer first.
        if (OwnedDialog(window) is { } dialog) throw new ActionRefusedException($"A dialog of this window is open (« {Win32.Title(dialog)} »): answer or close it first; nothing was sent");
        var before = Win32.Probe();
        var bar = Capture.ReadText(window) ?? throw new BackgroundNotApplicableException("This window's drawn menu bar could not be read (no OCR text): nothing was sent");
        var at = Find(bar.Lines, segments[0], anywhereInLine: true, maxTop: bar.Area.Top + MenuBarBand)
            ?? throw new BackgroundNotApplicableException($"No menu « {segments[0]} » read exactly once in this window's drawn menu bar: nothing was sent");
        // A menu of this window already showing (one an earlier gesture left open) gets Escape first, and nothing else; any
        // pop-up of the process still showing is never taken for the menu this walk opens (lab of 18/12/2026: « Edit >
        // Redo », greyed, left the Edit menu open and the next call, « Sheet > Insert Sheet at End... », failed on it with
        // « Window has no size »; an Edit menu opened by a click on the bar made « Sheet » look unopened, VCL showing it in
        // the same window). Only pop-ups this frame owns (VCL's menus are, lab of 18/12/2026): another document's menu,
        // the same process, is left to the user, and no Escape goes to the frame (it would cancel a cell being edited).
        var opened = new List<nint>();
        var stale = Popups(pid).Where(p => Win32.GetWindow(p, Win32.GW_OWNER) == window).ToList();
        if (stale.Count > 0)
        {
            foreach (var popup in stale) Keys.PostPlainKey(popup, 0x1B);
            var wait = System.Diagnostics.Stopwatch.StartNew();
            while (stale.Any(Open) && wait.ElapsedMilliseconds < 400) Thread.Sleep(50);
        }
        var shownBefore = Popups(pid);
        Click(window, at);
        for (var i = 1; i < segments.Length; i++)
        {
            var popup = WaitNewPopup(pid, [.. opened, .. shownBefore]);
            if (popup == 0) { Close(window, opened, at); throw new InvalidOperationException($"The menu « {segments[i - 1]} » did not open after its click; outcome unknown"); }
            opened.Add(popup);
            var menu = Capture.ReadText(popup);
            var item = menu is { } m ? Find(m.Lines, segments[i], anywhereInLine: false) : null;
            if (item is not { } p)
            {
                Close(window, opened, at);
                var read = menu is { } shown ? string.Join(" | ", shown.Lines.Take(30).Select(l => l.Text)) : "nothing";
                throw new InvalidOperationException($"No item « {segments[i]} » read exactly in the menu « {segments[i - 1]} » (it shows: {read}): the menus opened were closed, nothing else was clicked");
            }
            Click(popup, p);
        }
        // The command's click closes the menus: read back, else its outcome is unknown.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (opened.Any(Open) && clock.ElapsedMilliseconds < OpenWaitMs) Thread.Sleep(50);
        // A greyed item takes the click and leaves its menu open (lab of 18/12/2026, « Edit > Redo » with nothing to redo):
        // the menus are closed, so that none is left for the next gesture to find.
        if (opened.Any(Open))
        {
            Close(window, opened, at);
            throw new InvalidOperationException($"The menu stayed open after the click on « {segments[^1]} » (a greyed item does not run): it was closed; the command most likely did not run, outcome unknown");
        }
        var after = Win32.Probe();
        return new ProgramMenuByNamesJson4(ok: true, technique: "background:messages", mechanism: "drawn menu read by OCR, posted clicks", effect: "sent",
            foregroundTaken: after.Foreground != before.Foreground && after.Foreground != 0 && Win32.ProcessOf(after.Foreground) == pid,
            cursorMoved: before.Cursor.X != after.Cursor.X || before.Cursor.Y != after.Cursor.Y, inputDuringAction: before.LastInput != after.LastInput,
            foreground: new ProgramRunActionJson2(before: (long)before.Foreground, after: (long)after.Foreground, watchFrom: null));
    }

    static nint? OwnedDialog(nint window)
    {
        nint found = 0;
        Win32.EnumWindows((w, _) =>
        {
            if (w != window && Win32.IsWindowVisible(w) && Win32.GetWindow(w, Win32.GW_OWNER) == window && Win32.Title(w).Length > 0) { found = w; return false; }
            return true;
        }, 0);
        return found == 0 ? null : found;
    }

    static bool Open(nint popup) => Win32.IsWindow(popup) && Win32.IsWindowVisible(popup);

    static void Click(nint hwnd, (int X, int Y) at)
    {
        if (Win32.DwmGetWindowAttribute(hwnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out var f, 16) != 0) throw new InvalidOperationException("Menu window geometry unreadable; outcome unknown");
        Pointer.Act(hwnd, "click", at.X, at.Y, [f.Left, f.Top, f.Width, f.Height], "left", 1, 0, 0, () => Program.InputStarted = true);
    }

    // The visible pop-up tool windows of this process (Program.PopupOfApplication): its open menus.
    internal static List<nint> Popups(uint pid)
    {
        var found = new List<nint>();
        Win32.EnumWindows((w, _) =>
        {
            if (Win32.ProcessOf(w) != pid) return true;
            nint owner = Win32.GetWindow(w, Win32.GW_OWNER);
            if (Program.PopupOfApplication(w, Win32.GetWindowLongW(w, -20), Win32.ClassName(w), ref owner)) found.Add(w);
            return true;
        }, 0);
        return found;
    }

    // A menu of this process that was not open before: a visible pop-up tool window none of `known`.
    static nint WaitNewPopup(uint pid, List<nint> known, int waitMs = OpenWaitMs)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < waitMs)
        {
            var found = NewPopup(Popups(pid), known);
            if (found != 0) { Thread.Sleep(150); return found; } // drawn: its items are painted a moment after it shows
            Thread.Sleep(50);
        }
        return 0;
    }
    internal static nint NewPopup(IEnumerable<nint> shown, ICollection<nint> known) => shown.FirstOrDefault(w => !known.Contains(w));

    // Escape posted once per open menu, their closing read back; menus that stay open make the outcome unknown.
    // Escape posted to each open menu, deepest first, then to the frame; if a menu still shows, the menu bar item clicked
    // again (it toggles its menu closed). Their closing read back; menus that stay open make the outcome unknown.
    static void Close(nint window, List<nint> opened, (int X, int Y) barItem)
    {
        bool AnyOpen() => opened.Any(Open);
        bool Wait(int ms) { var c = System.Diagnostics.Stopwatch.StartNew(); while (AnyOpen() && c.ElapsedMilliseconds < ms) Thread.Sleep(50); return !AnyOpen(); }
        foreach (var popup in Enumerable.Reverse(opened).Where(Open).ToList()) { Keys.PostPlainKey(popup, 0x1B); Thread.Sleep(150); }
        if (Wait(400)) return;
        Keys.PostPlainKey(window, 0x1B);
        if (Wait(400)) return;
        Click(window, barItem);
        if (!Wait(OpenWaitMs)) throw new InvalidOperationException("A menu opened for the search could not be closed; outcome unknown");
    }
}
