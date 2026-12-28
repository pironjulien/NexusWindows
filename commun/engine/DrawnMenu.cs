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
        if (!Win32.IsWindowEnabled(window)) throw new ActionRefusedException("Window is disabled (a modal dialog may be open)");
        if (Win32.IsIconic(window)) throw new ActionRefusedException("Window is minimized, its drawn menus cannot be read: window(action=restore) puts it back without activating it; nothing was sent");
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
        var pressed = Win32.Probe(); // the bar was read since `before`: the window the user is in now is theirs to get back
        Click(window, at);
        var submenuOf = 0; var taken = false;
        for (var i = 1; i < segments.Length; i++)
        {
            var popup = WaitNewPopup(pid, [.. opened, .. shownBefore]);
            // An application just started still has the right to come in front, and VCL takes it at the first click: it held
            // the foreground during the whole walk, 4.7 s for a submenu (lab of 22/12/2026). The user's window gets it back
            // before the walk goes on; a menu that closes with it is opened once more, that right spent.
            if (i == 1 && Win32.GetForegroundWindow() is var front && front != pressed.Foreground && Win32.ProcessOf(front) == pid && Win32.ProcessOf(pressed.Foreground) != pid)
            {
                taken = true;
                // Under the token, like every give-back, and only when no peer holds it.
                using (ForegroundToken.HeldByThisThread ? null : ForegroundToken.TryAcquire("Drawn menu foreground give-back"))
                    if (ForegroundToken.HeldByThisThread) ForegroundReturn.GiveBack(pressed.Foreground, front, pressed.LastInput, sameProcess: true);
                Thread.Sleep(150);
                if (popup != 0 && !Open(popup)) { Click(window, at); popup = WaitNewPopup(pid, shownBefore); }
            }
            if (popup == 0 && i > 1) { Close(window, opened, at); throw new InvalidOperationException($"The submenu « {segments[i - 1]} » did not open: the menus were closed, no command was clicked"); }
            // The submenu opened is the one of the item asked for: beside it, never another item's.
            if (i > 1 && !Beside(popup, submenuOf)) { Close(window, [.. opened, popup], at); throw new InvalidOperationException($"Another submenu than « {segments[i - 1]} » opened: the menus were closed, no command was clicked"); }
            if (popup == 0) { Close(window, opened, at); throw new InvalidOperationException($"The menu « {segments[i - 1]} » did not open after its click; outcome unknown"); }
            opened.Add(popup);
            var menu = Capture.ReadText(popup);
            var item = menu is { } m ? Find(m.Lines, segments[i], anywhereInLine: false) ?? FindMisread(m.Lines, segments[i]) : null;
            if (item is not { } p)
            {
                Close(window, opened, at);
                var read = menu is { } shown ? string.Join(" | ", shown.Lines.Take(30).Select(l => l.Text)) : "nothing";
                throw new InvalidOperationException($"No item « {segments[i]} » read exactly in the menu « {segments[i - 1]} » (it shows: {read}): the menus opened were closed, nothing else was clicked");
            }
            if (i == 1 && segments.Length == 2) { Click(popup, p); break; }
            // A submenu opens neither on a posted click nor on a posted pointer move, and its items take no posted click (VCL
            // follows the real pointer, labs of 18 and 22/12/2026), but the menus take posted arrows: Down until that very item
            // is seen highlighted, then Right opens it or Enter runs it. Never another item's: not highlighted, nothing runs.
            submenuOf = p.Y;
            Thread.Sleep(350); // a menu just opened ignores Enter for a moment (lab of 22/12/2026)
            // Looked at once more just before the key: the user's own pointer crossing the menu moves its highlight.
            if (!Highlight(popup, p.Y) || !Capture.RowHighlighted(popup, p.Y) && !Highlight(popup, p.Y))
            {
                Close(window, opened, at);
                throw new InvalidOperationException($"The item « {segments[i]} » could not be highlighted in the background: the menus were closed, no command was run");
            }
            EmergencyStop.ThrowIfStopped();
            Keys.PostPlainKey(popup, i < segments.Length - 1 ? 0x27 : 0x0D);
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
            foregroundTaken: taken || after.Foreground != before.Foreground && after.Foreground != 0 && Win32.ProcessOf(after.Foreground) == pid,
            cursorMoved: before.Cursor.X != after.Cursor.X || before.Cursor.Y != after.Cursor.Y, inputDuringAction: before.LastInput != after.LastInput,
            foreground: new ProgramRunActionJson2(before: (long)before.Foreground, after: (long)after.Foreground, watchFrom: null));
    }

    const int MaxItems = 60, HighlightWaitMs = 1500;
    static bool Highlight(nint popup, int y)
    {
        for (var step = 0; step <= MaxItems; step++)
        {
            EmergencyStop.ThrowIfStopped();
            if (!Open(popup)) return false;
            if (Capture.RowHighlighted(popup, y)) return true;
            // One Down at a time, seen before the next: a second one posted to a busy application would land after the
            // look and move the highlight to the item below.
            if (Capture.Fingerprint(popup) is not { } drawn) return false; // unreadable: no key whose effect could not be seen
            Keys.PostPlainKey(popup, 0x28);
            var clock = System.Diagnostics.Stopwatch.StartNew(); var moved = false;
            while (!moved && clock.ElapsedMilliseconds < HighlightWaitMs) { Thread.Sleep(20); moved = Open(popup) && Capture.Fingerprint(popup) is { } shown && shown != drawn; }
            if (!moved) return Open(popup) && Capture.RowHighlighted(popup, y);
        }
        return false;
    }
    // The one line OCR misread by a letter (« Eormula to Value », « Insert Colu mns », lab of 22/12/2026): one letter
    // apart from the label (two make « Increase » and « Decrease » the same), itself at least eight letters long, the same length and the same digits (« budget-2026 » is
    // not « budget-2025 », « Insert Rows » not « Insert Row »), and every other line clearly further from it.
    internal static (int X, int Y)? FindMisread(IEnumerable<Ocr.Line> lines, string label)
    {
        var wanted = string.Concat(Words(label));
        if (wanted.Length < 8) return null;
        var ranked = lines.Select(line => (Line: line, Distance: MisreadDistance(line, wanted))).OrderBy(l => l.Distance).ToList();
        if (ranked.Count == 0 || ranked[0].Distance > 1 || ranked.Count > 1 && ranked[1].Distance < ranked[0].Distance + 3) return null;
        var found = ranked[0].Line; var read = Flat(found);
        // A letter alone is a name, never a misreading (« budget-a.ods » is not « budget-b.ods », nor « Style A » « Style B »).
        static string[] Alone(string text) => System.Text.RegularExpressions.Regex.Split(text.ToLowerInvariant(), @"[^\p{L}\p{N}]+").Where(w => w.Length == 1).ToArray();
        if (Alone(label) is { Length: > 0 } alone && !alone.All(Alone(found.Text).Contains)) return null;
        if (read.Length != wanted.Length || !read.Where(char.IsDigit).SequenceEqual(wanted.Where(char.IsDigit))) return null;
        return (found.Left + Math.Min(found.Width / 2, 60), found.Top + found.Height / 2);
    }
    // Letters apart between the label and the line without its trailing shortcut.
    static string Flat(Ocr.Line line) => string.Concat(Words(System.Text.RegularExpressions.Regex.Replace(line.Text, @"\s+(ctrl|shift|alt|strg|maj|cmd)\W.*$|\s+F\d{1,2}$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase)));
    static int MisreadDistance(Ocr.Line line, string wanted)
    {
        var read = Flat(line);
        var row = Enumerable.Range(0, wanted.Length + 1).ToArray();
        for (var i = 1; i <= read.Length; i++)
        {
            var diagonal = row[0]; row[0] = i;
            for (var j = 1; j <= wanted.Length; j++)
            {
                var next = Math.Min(Math.Min(row[j], row[j - 1]) + 1, diagonal + (read[i - 1] == wanted[j - 1] ? 0 : 1));
                diagonal = row[j]; row[j] = next;
            }
        }
        return row[^1];
    }
    // A submenu starts at its item's height, unless the bottom of the screen pushed it up: it then still spans that height.
    static bool Beside(nint popup, int y) => Win32.GetWindowRect(popup, out var box) && box.Top <= y + 6 && box.Bottom >= y - 6;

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
