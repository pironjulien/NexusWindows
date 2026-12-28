using System.Runtime.InteropServices;

// Keys and shortcuts in the background (shared bench of the three NexusWindows profiles, 21/10/2026; shortcuts ported
// from NexusClaude and NexusAGY on 25/10, parity bench: Ctrl+K 0/3 here, 3/3 there): WM_KEYDOWN/WM_KEYUP posted to the
// focus of the target's thread; for Ctrl/Shift, the keyboard state of THAT thread is simulated while it processes
// (AttachThreadInput to the target's thread only, never to the foreground one's), held through WaitForInputIdle (2 s at
// most) then at least HoldMs, then only the simulated keys get their value back. WaitForInputIdle is not an
// acknowledgement: the effect is still read back by the session, never announced ("sent"). Tk: simulated focus
// (WM_SETFOCUS sent, WM_KILLFOCUS posted after the keys). Chromium: simulated activation (ChromiumInput.Keys). Alt+key:
// WM_SYSKEYDOWN with the Alt context bit and the simulated state (since 3.20.13); Alt alone, Windows' own Alt shortcuts
// and the Windows key: refused. WPF, UWP, Firefox: not applicable (they ignore posted keys, measured).
static partial class Keys
{
    [StructLayout(LayoutKind.Sequential)]
    struct GuiThreadInfo { public int Size, Flags; public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret; public Win32.Rect CaretRect; }
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsChild(nint parent, nint child);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetKeyboardState(byte[] state);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKeyboardState(byte[] state);
    [LibraryImport("user32.dll")] private static partial uint MapVirtualKeyExW(uint code, uint type, nint layout);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial short VkKeyScanExW(char ch, nint layout);
    [LibraryImport("user32.dll")] internal static partial nint GetKeyboardLayout(uint thread);
    [LibraryImport("user32.dll")] private static partial uint WaitForInputIdle(nint process, uint ms);
    [LibraryImport("kernel32.dll")] private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint pid);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial int GetClassNameW(nint hwnd, [Out] char[] name, int max);

    [LibraryImport("user32.dll")] private static partial short GetAsyncKeyState(int vk);
    [LibraryImport("user32.dll")] private static partial nint SendMessageTimeoutW(nint hwnd, uint msg, nint wparam, nint lparam, uint flags, uint timeout, out nint result);

    const uint WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;
    const uint WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SETFOCUS = 0x0007, WM_KILLFOCUS = 0x0008;
    // Simulated modifiers held at least 0.5 s after sending: at 0.15 s, Ctrl+K posted to a covered Win32 window sometimes
    // arrived after the restore (NexusClaude's measurement of 23/10, bench/miss_probes.py).
    public const int HoldMs = 500;
    internal const int VK_SHIFT = 0x10, VK_CONTROL = 0x11;
    static readonly Dictionary<string, int> Named = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Return"] = 0x0D, ["Enter"] = 0x0D, ["Tab"] = 0x09, ["Escape"] = 0x1B, ["Esc"] = 0x1B, ["BackSpace"] = 0x08,
        ["Delete"] = 0x2E, ["Home"] = 0x24, ["End"] = 0x23, ["Left"] = 0x25, ["Up"] = 0x26, ["Right"] = 0x27, ["Down"] = 0x28,
        ["Page_Up"] = 0x21, ["Prior"] = 0x21, ["Page_Down"] = 0x22, ["Next"] = 0x22, ["space"] = 0x20, ["Insert"] = 0x2D,
        ["apps"] = 0x5D, ["menu"] = 0x5D, ["printscreen"] = 0x2C, ["pause"] = 0x13, ["capslock"] = 0x14,
        ["numlock"] = 0x90, ["scrolllock"] = 0x91, ["plus"] = 0xBB, ["minus"] = 0xBD, ["comma"] = 0xBC, ["period"] = 0xBE,
        ["multiply"] = 0x6A, ["add"] = 0x6B, ["subtract"] = 0x6D, ["decimal"] = 0x6E, ["divide"] = 0x6F,
        ["numpad0"] = 0x60, ["numpad1"] = 0x61, ["numpad2"] = 0x62, ["numpad3"] = 0x63, ["numpad4"] = 0x64,
        ["numpad5"] = 0x65, ["numpad6"] = 0x66, ["numpad7"] = 0x67, ["numpad8"] = 0x68, ["numpad9"] = 0x69,
    };
    static readonly HashSet<int> Extended = [0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x5B, 0x5C, 0x5D, 0x6F];

    // A key of the numeric keypad under the names used elsewhere (« numpadadd », « numpad_add », « kp_add »...),
    // to its name above; null for any other name. The keypad's Enter is the Enter key, which the guards know.
    internal static string? NumpadKey(string name)
    {
        var lower = name.ToLowerInvariant();
        var prefix = new[] { "numpad", "kp_", "num" }.FirstOrDefault(p => lower.Length > p.Length && lower.StartsWith(p, StringComparison.Ordinal));
        return (prefix is null ? lower : lower[prefix.Length..].TrimStart('_')) switch
        {
            "add" => "add", "subtract" => "subtract", "multiply" => "multiply", "divide" => "divide", "decimal" => "decimal",
            "plus" when prefix != null => "add", "minus" when prefix != null => "subtract", "enter" when prefix != null => "enter",
            [>= '0' and <= '9' and var digit] when prefix != null => "numpad" + digit,
            _ => null,
        };
    }

    static string ClassOf(nint hwnd) { var b = new char[256]; var n = GetClassNameW(hwnd, b, b.Length); return new string(b, 0, Math.Max(0, n)); }

    // "Control_L+s", "ctrl+k", "Return": (modifiers, key). Alt/Windows: refused, nothing is sent.
    // Layout of the TARGET thread (Codex's review, 21/10): the helper's layout turned "1" of a QWERTY keyboard into "&" in
    // an AZERTY target, and its implicit Shift could be wrong.
    static int Modifier(string name) => name.ToLowerInvariant() switch
    {
        "ctrl" or "control" or "control_l" or "control_r" => VK_CONTROL,
        "shift" or "shift_l" or "shift_r" => VK_SHIFT,
        "alt" or "alt_l" or "alt_r" => 0x12,
        "win" or "super" or "meta" or "windows" => 0x5B,
        _ => 0,
    };
    internal static (List<int> Mods, int Vk) ParseCore(string spec, bool physical, Func<char, short> scanCharacter, bool backgroundAlt = false)
    {
        var text = spec.Trim().Replace(" ", "");
        string[] parts = text == "+" ? ["+"] : text.Length > 2 && text.EndsWith("++", StringComparison.Ordinal)
            ? [.. text[..^2].Split('+'), "+"] : text.Split('+');
        if (parts.Any(part => part.Length == 0)) throw new BackgroundNotApplicableException("Incomplete key combination (missing key)");
        var mods = new List<int>();
        void RequireAllowed(int vk)
        {
            if (!physical && (vk is 0x5B or 0x5C || vk == 0x12 && !backgroundAlt)) throw new BackgroundNotApplicableException("Alt/Windows keys have no safe background technique (system keys)");
        }
        foreach (var m in parts[..^1])
        {
            // Historical physical alias; the Claude adapter canonicalizes the named menu key to apps.
            var modifier = physical && m.Equals("menu", StringComparison.OrdinalIgnoreCase) ? 0x12 : Modifier(m);
            if (modifier == 0) throw new BackgroundNotApplicableException($"Unknown modifier « {m} »");
            RequireAllowed(modifier);
            if (!mods.Contains(modifier)) mods.Add(modifier);
        }
        var key = parts[^1];
        int vk;
        if (parts.Length == 1 && Modifier(key) is var solo && solo != 0) { RequireAllowed(solo); vk = solo; }
        else if (Named.TryGetValue(NumpadKey(key) ?? key, out var named)) vk = named;
        else if (key.Length >= 2 && (key[0] == 'F' || key[0] == 'f') && int.TryParse(key[1..], out var f) && f is >= 1 and <= 24) vk = 0x6F + f;
        else if (key.Length == 1)
        {
            var scan = scanCharacter(key[0]);
            if (scan == -1 || ((scan >> 8) & 0x6) != 0) throw new BackgroundNotApplicableException("Key needs AltGr/Ctrl to type: no background technique");
            vk = scan & 0xFF;
            if (((scan >> 8) & 1) != 0 && !mods.Contains(VK_SHIFT)) mods.Add(VK_SHIFT);
        }
        else throw new BackgroundNotApplicableException($"Unknown key « {key} »");
        return (mods, vk);
    }
    internal static (List<int> Mods, int Vk) Parse(string spec, nint layout) => ParseCore(spec, false, ch => VkKeyScanExW(ch, layout));

    // Alt in the background, for a Chromium window only (05/11: alt+n, alt+1 refused « system keys »): its shortcuts are read
    // from WM_SYSKEYDOWN with the Alt context bit and the simulated keyboard state, under the same simulated activation as
    // any key. Never the Windows key, nor what Windows itself handles with Alt (Tab, Esc, Space for the system menu, F4
    // that closes): those keep their physical route.
    internal static readonly int[] AltForWindows = [0x09, 0x1B, 0x20, 0x73];
    public static (List<int> Mods, int Vk, nint Layout) ParseForChromium(nint window, string spec)
    {
        var layout = GetKeyboardLayout(Win32.GetWindowThreadProcessId(window, out _));
        var (mods, vk) = ParseCore(spec, true, ch => VkKeyScanExW(ch, layout));
        if (mods.Contains(0x5B) || mods.Contains(0x5C) || vk is 0x5B or 0x5C) throw new BackgroundNotApplicableException("Windows keys have no safe background technique (system keys)");
        if (vk == 0x12) throw new BackgroundNotApplicableException("Alt alone has no safe background technique (it would open the menu)");
        if (mods.Contains(0x12) && AltForWindows.Contains(vk)) throw new BackgroundNotApplicableException("Alt+Tab, Esc, Space and F4 belong to Windows: no background technique");
        return (mods, vk, layout);
    }

    // Real input supports Alt/Windows too; the background parser still refuses system modifiers before input.
    public static (List<int> Mods, int Vk) ParseFor(string spec, nint layout) => ParseCore(spec, true, ch => VkKeyScanExW(ch, layout));
    public static bool IsExtended(int vk) => Extended.Contains(vk);

    // A key without modifier posted to a window (down, then up): End and Backspace into a Qt field (FocusedText.cs).
    internal static void PostPlainKey(nint hwnd, int vk)
    {
        Win32.Post(hwnd, 0x0100, vk, KeyLparam(vk, false, 0));
        Win32.Post(hwnd, 0x0101, vk, KeyLparam(vk, true, 0));
    }
    // The same key sent (down, then up) and waited for: the window has handled it before anything posted after it. A Qt
    // field takes a WM_CHAR still queued behind a key down as that key's own text (End then « \clip.mp4 » lost the « \ »),
    // so a key that must come before text is sent, not posted. False when the window did not answer in time.
    internal static bool SendPlainKey(nint hwnd, int vk) =>
        Win32.Send(hwnd, 0x0100, vk, KeyLparam(vk, false, 0)) is not null && Win32.Send(hwnd, 0x0101, vk, KeyLparam(vk, true, 0)) is not null;
    static nint KeyLparam(int vk, bool up, nint layout)
    {
        long lp = 1 | ((long)(MapVirtualKeyExW((uint)vk, 0, layout) & 0xFF) << 16);
        if (Extended.Contains(vk)) lp |= 1L << 24;
        if (up) lp |= (1L << 30) | (1L << 31);
        return (nint)lp;
    }

    // Test seams: InFront and UserIdleFor.
    internal static Func<uint, bool> InFront { get; set; } = thread => { var fg = Win32.GetForegroundWindow(); return fg != 0 && Win32.GetWindowThreadProcessId(fg, out _) == thread; };
    internal const long ForegroundKeyIdleMs = 2000;
    // No physical input for that long: Raw Input when the guard reads it, otherwise GetLastInputInfo (which also counts
    // injected input, so it errs on the side of « active »).
    internal static Func<long, bool> UserIdleFor { get; set; } = ms =>
    {
        if (NativeMcpGuard.PhysicalIdleMs is { } physical) return physical >= ms;
        var info = new Win32.LastInputInfo { Size = (uint)Marshal.SizeOf<Win32.LastInputInfo>() };
        if (!Win32.GetLastInputInfo(ref info)) return false;
        return unchecked((uint)Environment.TickCount - info.Time) >= ms;
    };

    // Keyboard state simulated for the target thread only; on exit, only the simulated keys get their previous value back
    // (their PHYSICAL state if the user took the target meanwhile); unreadable: the whole previous state.
    sealed class SimulatedModifiers : IDisposable
    {
        readonly uint own = Win32.GetCurrentThreadId(), thread, pid;
        readonly List<int> vks;
        readonly byte[] saved = new byte[256];
        bool attached;
        public SimulatedModifiers(nint window, List<int> vks)
        {
            this.vks = vks;
            thread = Win32.GetWindowThreadProcessId(window, out pid);
            if (thread == 0 || InFront(thread) && !UserIdleFor(ForegroundKeyIdleMs)) throw new BackgroundNotApplicableException("The target shares the foreground thread and the user is active: simulated keyboard state refused");
            if (!Win32.AttachThreadInput(own, thread, true)) throw new BackgroundNotApplicableException("AttachThreadInput refused: nothing was sent");
            attached = true;
            GetKeyboardState(saved);
            var state = (byte[])saved.Clone();
            foreach (var vk in vks) state[vk] = 0x80;
            SetKeyboardState(state);
        }
        public void Dispose()
        {
            if (!attached) return;
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var process = OpenProcess(0x00100000 | 0x1000 /* SYNCHRONIZE | QUERY_LIMITED */, false, pid);
                if (process != 0) { try { _ = WaitForInputIdle(process, 2000); } finally { CloseHandle(process); } }
                var left = HoldMs - (int)clock.ElapsedMilliseconds;
                if (left > 0) Thread.Sleep(left);
            }
            finally
            {
                try
                {
                    var now = new byte[256];
                    if (!GetKeyboardState(now)) Array.Copy(saved, now, 256);
                    var taken = InFront(thread);
                    foreach (var vk in vks) now[vk] = taken ? (byte)(((GetAsyncKeyState(vk) & 0x8000) != 0 ? 0x80 : 0) | (saved[vk] & 1)) : saved[vk];
                    SetKeyboardState(now);
                }
                finally { Win32.AttachThreadInput(own, thread, false); attached = false; }
            }
        }
    }

    // Key or shortcut posted to `target`; modifiers simulated for the thread of `owner` (the targeted window).
    // started() before the first message: past it, any error is an unknown outcome (never replayed).
    internal static string PostCombo(nint owner, nint target, List<int> mods, int vk, nint layout, Action started)
    {
        var sent = 0;
        void Post(uint msg, int key, bool up)
        {
            if (sent == 0) { McpServer.BeforeKeySequenceInput(); McpServer.NativeInteraction.CheckInputLease(); started(); }
            var context = msg is WM_SYSKEYDOWN or WM_SYSKEYUP ? (nint)(1L << 29) : 0;
            try { Win32.Post(target, msg, key, KeyLparam(key, up, layout) | context); }
            catch (Exception error) when (sent > 0) { throw new InvalidOperationException($"Partial key input ({sent} messages posted); outcome unknown", error); }
            sent++;
        }
        using (mods.Count > 0 ? new SimulatedModifiers(owner, mods) : null)
        {
            // With Alt (Chromium only, ParseForChromium): system key messages with the Alt context bit, as Windows sends them.
            var alt = mods.Contains(0x12);
            foreach (var m in mods) Post(alt ? WM_SYSKEYDOWN : WM_KEYDOWN, m, false);
            Post(alt ? WM_SYSKEYDOWN : WM_KEYDOWN, vk, false);
            Post(alt ? WM_SYSKEYUP : WM_KEYUP, vk, true);
            for (var i = mods.Count - 1; i >= 0; i--) Post(alt && mods[i] == 0x12 ? WM_KEYUP : alt ? WM_SYSKEYUP : WM_KEYUP, mods[i], true);
        }
        return mods.Count > 0 ? "WM_KEYDOWN/WM_KEYUP, simulated keyboard state" : "WM_KEYDOWN/WM_KEYUP";
    }

    // Alt+letter in the background for any window that takes posted keys (WindowsAgentArena full runs, 16-17/12/2026:
    // LibreOffice and VLC menus, « Alt/Windows keys have no safe background technique », in nearly every Calc, Writer and
    // VLC task): WM_SYSKEYDOWN with the Alt context bit under the target thread's simulated keyboard state, as for Chromium
    // since 05/11. Measured on 17/12/2026 in the arena's VM: Alt+E posted so to LibreOffice Calc behind Notepad opened its
    // Edit menu, Notepad kept the foreground. Alt alone (the menu bar's keyboard mode), Alt+Tab, Esc, Space and F4 (Windows'
    // own) and the Windows key are still refused.
    public static (List<int> Mods, int Vk, nint Layout) ParseForWindow(nint window, string spec)
    {
        var layout = GetKeyboardLayout(Win32.GetWindowThreadProcessId(window, out _));
        var (mods, vk) = ParseCore(spec, false, ch => VkKeyScanExW(ch, layout), backgroundAlt: true);
        if (vk == 0x12) throw new BackgroundNotApplicableException("Alt alone has no safe background technique (it would open the menu)");
        if (mods.Contains(0x12) && AltForWindows.Contains(vk)) throw new BackgroundNotApplicableException("Alt+Tab, Esc, Space and F4 belong to Windows: no background technique");
        return (mods, vk, layout);
    }

    // Paint answers an arrow key on its canvas, with or without Shift, by moving the real mouse pointer, a posted key
    // included (WindowsAgentArena rehearsal of 26/12/2026: 125 mouse events, up to 869 pixels, while the answers said
    // nothing). The canvas has no class name of its own (an MFC « Afx:... » made at run time) and the focus may be read on
    // another window than it, so the arrows are refused in Paint's whole main window, its modern controls included (zoom
    // slider, font size box). Two places keep them: a classic text field (Edit, RichEdit: the Text tool) and Paint's dialog
    // boxes (Open, Save as).
    internal static bool MovesRealPointer(string process, string windowClass, string focusClass, int vk) =>
        vk is >= 0x25 and <= 0x28 && process.Equals("mspaint", StringComparison.OrdinalIgnoreCase) && windowClass != "#32770" &&
        !focusClass.StartsWith("Edit", StringComparison.OrdinalIgnoreCase) && !focusClass.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase);
    internal const string PaintArrows = "In Paint's main window the arrow keys can move the user's real mouse pointer (its canvas answers them that way), even when they are sent in the background";
    // The refusal of a key without a background technique. The arrow keys refused in Paint never take the automatic brief
    // foreground lease: the real keyboard moves the pointer just the same, so the user must agree first.
    internal static ForegroundNeededException NeedsForeground(Exception refusal) => new(refusal.Message, briefLease: !refusal.Message.Contains(PaintArrows, StringComparison.Ordinal));

    public static Outcome Send(nint window, string spec, Action started)
    {
        var cls = ClassOf(window);
        var tk = cls == "TkTopLevel";
        var classic = !cls.StartsWith("Chrome_WidgetWin_", StringComparison.Ordinal) && !cls.StartsWith("HwndWrapper", StringComparison.Ordinal) && cls != "ApplicationFrameWindow" &&
            !cls.StartsWith("Windows.UI.", StringComparison.Ordinal) && !tk && !cls.StartsWith("Mozilla", StringComparison.Ordinal);
        if (!classic && !tk) throw new BackgroundNotApplicableException("This interface ignores posted keys (measured): no background technique");
        var (mods, vk, layout) = ParseForWindow(window, spec);
        var thread = Win32.GetWindowThreadProcessId(window, out _);
        if (thread == 0) throw new BackgroundNotApplicableException("Window thread unknown");
        nint Focused()
        {
            var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
            return GetGUIThreadInfo(thread, ref info) && info.Focus != 0 && (info.Focus == window || IsChild(window, info.Focus)) ? info.Focus : window;
        }
        if (MovesRealPointer(Program.ProcessName(Win32.ProcessOf(window)), cls, ClassOf(Focused()), vk)) throw new BackgroundNotApplicableException(PaintArrows);
        // In front, the window's thread also gets what the user types: posted keys could interleave with theirs. A key
        // still goes, posted, when the user has not touched the mouse or keyboard for 2 s, read again right before sending
        // (WindowsAgentArena rehearsals, 16/12/2026: Enter in File Explorer's address bar and rename box, refused because
        // Explorer was in front, with nobody at the keyboard). With modifiers too since 3.20.13 (full runs of 16-17/12/2026:
        // Ctrl+S, Ctrl+D, Ctrl+Z, Shift+arrows refused in some forty strict-mode tasks whose application was in front, nobody
        // at the keyboard): the simulated state is that thread's, held 0.5 s, and a key the user presses meanwhile keeps its
        // real state when it is given back (SimulatedModifiers).
        if (InFront(thread) && !UserIdleFor(ForegroundKeyIdleMs))
            throw new BackgroundNotApplicableException("The target shares the foreground thread and the user is active: posted keys refused");
        EmergencyStop.ThrowIfStopped();
        if (!tk) return new("background:messages", PostCombo(window, Focused(), mods, vk, layout, started), "sent");
        // Tk routes the keyboard only to its focused window, kept from WM_SETFOCUS (FocusIn): simulated focus SENT to its
        // window alone (never WM_ACTIVATE), keys posted, then WM_KILLFOCUS POSTED (handled after them). NexusClaude's
        // measurement of 23/10: Ctrl+K received, window covered, foreground and cursor untouched.
        if (SendMessageTimeoutW(window, WM_SETFOCUS, 0, 0, 0x0002 /* ABORTIFHUNG */, 1000, out _) == 0)
            throw new BackgroundNotApplicableException("Tk did not answer WM_SETFOCUS within 1 s: no key was sent");
        try
        {
            if (InFront(thread) && !UserIdleFor(ForegroundKeyIdleMs)) throw new BackgroundNotApplicableException("The Tk window is in the foreground and the user is active: no key was sent");
            return new("background:messages", PostCombo(window, Focused(), mods, vk, layout, started) + ", simulated focus", "sent");
        }
        finally
        {
            // Taken back meanwhile by the user: their real focus is not undone.
            if (!InFront(thread)) try { Win32.Post(window, WM_KILLFOCUS, 0, 0); } catch (InvalidOperationException) { }
        }
    }
}
