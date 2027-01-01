using System.Diagnostics;

// Chromium (Chrome, Edge, Electron) in the background, the SHARED recipe of the three NexusWindows profiles (bench of
// 21/10; NexusClaude act_chromium._select_by_typing / _sim_focus, NexusAGY _chromium_simulated_typing): Chromium reads
// the keyboard only while its window is active, and a <select>'s list does not open in the background ("Option did not
// appear after expanding"). SIMULATED activation: WM_NCACTIVATE then WM_ACTIVATE sent to the top-level window (it
// believes itself active without being so, the user's foreground untouched), DOM focus through MSAA accSelect (read
// back), characters through WM_CHAR, effect read back; deactivation POSTED on exit (handled after the characters still
// queued), every potential activation included.
// Under the shared foreground token, within a bounded deadline (Budget after the token, whole path and cleanup
// included). First time for a process: its launch foreground right may have been used (foreground taken then given
// back, reported) and Chromium received a real deactivation: activation sent again and focus taken back before any
// typing. Typing in bounded UNITS: the target's focus read again before each, the value read back after each (nothing
// leaves until what came before is read back; never an arbitrary delay). EXACT comparisons (only line endings
// normalized). Before the first character, any failure = not applicable; after it, an unknown outcome (emergency stop
// included, said "after input"), never replayed. A window already in the foreground: path not applicable, the usual
// techniques apply (Background.cs).
// Failure after at least one character sent: unknown outcome (never turned into "not applicable").
sealed class AfterInputException(string message, Exception inner) : InvalidOperationException(message, inner);

static partial class ChromiumInput
{
    const uint WM_ACTIVATE = 0x0006, WM_NCACTIVATE = 0x0086, WM_CHAR = 0x0102;
    // LockedSettleMs: how long Windows' foreground lock is held on a first activation. Released after 150 ms, an Electron
    // window once came in front for 21 ms at that moment (26/12/2026); after 600 ms, never (40 of 40).
    public const int Budget = 9000, Unit = 8, FirstSettleMs = 150, LockedSettleMs = 600, PrimeWaitMs = 1000;
    // Message text (typeText, WriteClaude): packets of 64 characters, each still read back before the next one. Eight per
    // packet made a short message take one read-back every 8 characters (05/11: about 2 s for a 58-character line).
    public const int TextUnit = 64;
    // Text: historical contract of the Claude profile (NexusClaude server._run, timeout_s=180, typing in slices without a
    // global 9 s cap), for the three MCP profiles since 01/11. Each packet is still read back and guarded (focus,
    // presence, STOP, MCP client cancellation). The JSON request mode without --mcp (Program.cs) keeps Budget.
    public const int McpTextBudget = 170_000;
    public static int TextBudget { get; set; } = McpTextBudget;
    static readonly HashSet<uint> Primed = new();
    // The processes the user agreed to let in front (foreground:true), apart from Primed: a first input that went without
    // asking, because it could not take the foreground, is no yes for a browser's own menu item. The set of the conversation
    // whose call runs (McpServer.CallTool): a yes given in one conversation is none in another.
    internal static HashSet<uint> Agreed { get; set; } = [];
    [ThreadStatic] static bool firstActivationAgreed;
    /// <summary>The user's yes (foreground:true) for the calls inside the scope: a first simulated activation may go.</summary>
    internal static IDisposable AgreeFirstActivation(bool agreed) { var was = firstActivationAgreed; firstActivationAgreed = agreed; return new Restore(() => firstActivationAgreed = was); }
    sealed class Restore(Action undo) : IDisposable { public void Dispose() => undo(); }
    /// <summary>After the user's yes (foreground:true) on a Chromium or Electron window whose process had no simulated
    /// activation yet in this engine session: that first activation now, alone (nothing typed), so the process uses its
    /// launch right while the user agreed to it; the foreground is given back and its next inputs stay in the
    /// background. The agreed step itself may then go by the real keyboard, which would not use that right.</summary>
    internal static string PrimeAgreed(nint window, int? quietMs)
    {
        var top = Top(window);
        if (!SupportsSimulatedActivation(Win32.ClassName(top))) return "not chromium";
        if (Top(Win32.GetForegroundWindow()) == top) return "in front";
        if (Win32.IsIconic(top)) return "minimized"; // Run refuses it
        if (!Agreed.Add(Win32.ProcessOf(top)) && Primed.Contains(Win32.ProcessOf(top))) return "already";
        // Nothing left to use up: no activation for its own sake.
        if (Primed.Contains(Win32.ProcessOf(top)) || LaunchRight.None(Win32.ProcessOf(top))) { Primed.Add(Win32.ProcessOf(top)); return "done"; }
        using var agreed = AgreeFirstActivation(true);
        // The process coming in front during it is what the user agreed to: Run gives their window back; a refusal here
        // (the window came in front before the end) leaves nothing to undo, the step itself goes on.
        try
        {
            Run(window, null, quietMs, "first activation (agreed)", null, (t, _) =>
            {
                // Edge came in front about 220 ms after its first activation: wait for it (1 s at most), so that the
                // window is given back by Run, not left in front.
                var clock = Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < PrimeWaitMs && Top(Win32.GetForegroundWindow()) != t) Thread.Sleep(20);
                return new("background:simulated-activation", "activation only (first, agreed)", "applied");
            });
        }
        catch (BackgroundNotApplicableException error) { return Primed.Contains(Win32.ProcessOf(top)) ? "done (" + error.Message + ")" : "refused: " + error.Message; }
        catch (JulienActiveException error) { return "deferred: " + error.Message; }
        catch (ActionRefusedException) when (Win32.IsIconic(top)) { return "minimized"; } // since the check above
        return Primed.Contains(Win32.ProcessOf(top)) ? "done" : "not done";
    }
    /// <summary>The hand-off before an item of a browser's own menu that opens a page (Edge's « Paramètres »): the browser
    /// brings itself in front then, even without its launch right (55 ms, 15/12/2026).</summary>
    internal static void RequireFirstActivationAgreement(nint window) => RequireFirstActivationAgreement(Win32.ProcessOf(Top(window)));
    internal static void RequireFirstActivationAgreement(uint pid)
    {
        if (!Agreed.Contains(pid) && !firstActivationAgreed)
            throw OwnMenuRefused(ChromiumReveal.Browsers.Contains(Program.ProcessName(pid)), keyGoes: Primed.Contains(pid) || LaunchRight.None(pid));
    }
    // Both routes end with a key: before a key can go, they are what will work, never what works now (the reviewer's lab of
    // 26/12/2026: the first key refused, then this refusal advised sending one).
    internal static ForegroundNeededException OwnMenuRefused(bool browser, bool keyGoes)
    {
        var route = browser ? "open that page from the address bar: setValue its address (edge://settings, chrome://settings, or the site), then key enter on it; for another command, send its shortcut with key"
            : "send the command's own shortcut with key, when it has one";
        return new(browser ? "an item of the browser's own menu brings the browser in front when it opens a page"
            : "this item belongs to a menu of the application's window, not of its page, and choosing it may bring the application in front", briefLease: false,
            instead: keyGoes ? route : null, later: keyGoes ? null : "once the user has pressed a key or clicked anywhere, in their own window too, " + route);
    }
    // The first input refused because Windows would let the application come in front: what to do instead of looping (an
    // agent of the WindowsAgentArena rehearsal of 26/12/2026 went round VS Code's palette, menus and a relaunch). A select
    // names no other route: on a native list, expand then a click on the option, and setValue, changed nothing (lab of
    // 26/12/2026, 3 of 3 and 2 of 2).
    // A page's rich editor (role combobox) ignores UI Automation's SetValue: setValue is no other route there (27/12/2026,
    // Antigravity's message field: this refusal advised it, and nothing was written).
    internal static ForegroundNeededException FirstInputRefused(string purpose, bool richEditor = false) => new(
        "nobody has pressed a key or clicked since this application started, so Windows would let its first background input bring it in front", briefLease: false,
        instead: purpose switch
        {
            "keys" => "instead of a key, click what it would trigger (the button, link, menu item, or the highlighted item of a list or palette instead of Enter), or run it with menu when the window has a menu bar",
            "select" => null,
            _ when richEditor => null,
            "focus" => "no click is needed to write in a field: setValue writes it directly",
            _ => "setValue writes the field directly (the whole value)",
        },
        later: "this very step goes in the background by itself once the user has pressed a key or clicked anywhere, in their own window too");
    /// <summary>How a simulated activation goes: sent as it is, under Windows' foreground lock, or refused before anything is
    /// sent. A process's first one could use its launch right and come in front: it is sent only after the user's yes or when
    /// that right is known to be gone, otherwise under the lock, which is asked for in that case alone.</summary>
    internal enum FirstInput { Send, Locked, Refused }
    internal static FirstInput DecideFirstInput(bool primed, bool agreed, Func<bool> noLaunchRight, Func<bool> takeLock) =>
        primed || agreed || noLaunchRight() ? FirstInput.Send : takeLock() ? FirstInput.Locked : FirstInput.Refused;
    /// <summary>This process had its first simulated activation. Never the user's yes (Agreed).</summary>
    internal static void Prime(uint pid) => Primed.Add(pid);
    /// <summary>Whether this process already had its first simulated activation in this engine session.</summary>
    internal static bool PrimedProcess(uint pid) => Primed.Contains(pid);
    /// <summary>Whether text can be typed in this window now without a refusal: in front, or a simulated activation may go.</summary>
    internal static bool CanTypeNow(nint window)
    {
        var top = Top(window); var pid = Win32.ProcessOf(top);
        return InForeground(top) || !Win32.IsIconic(top) && (Primed.Contains(pid) || LaunchRight.None(pid));
    }
    /// <summary>Whether setValue is typed: a page's editable combobox, when typing can go. Never the browser's own fields: the
    /// address bar completes what is typed, and Enter would then open another address.</summary>
    internal static bool SetByTyping(Node target, bool inPage, Func<bool> canType) => target.Role == "combobox" && target.HasText && inPage && canType();

    public readonly record struct Result(Outcome Outcome, bool Taken, string? GiveBack);

    public static bool SupportsSimulatedActivation(string topClass) => topClass.StartsWith("Chrome_WidgetWin_", StringComparison.Ordinal);
    public static bool IsChromium(nint window) => SupportsSimulatedActivation(Win32.ClassName(Top(window)));
    public readonly record struct HostChild(string Class, uint Pid, long Root);
    public static bool OwnedCef(uint pid, long root, IEnumerable<HostChild> children) => pid != 0 && root != 0 && children.Any(
        child => child.Class == "CefBrowserWindow" && child.Pid == pid && child.Root == root);
    // Steam/CEF in an SDL frame does NOT accept the simulated activation of Chrome's HWND. Publishing and clicks can
    // still handle its web content. An SDL name or a child belonging to another process is not enough.
    public static bool IsCefHost(nint window)
    {
        var top = Top(window); var pid = Win32.ProcessOf(top); var found = false;
        if (top == 0 || pid == 0) return false;
        Win32.EnumChildWindows(top, (child, _) =>
        {
            if (Win32.ClassName(child) != "CefBrowserWindow") return true;
            found = OwnedCef(pid, (long)top, [new HostChild("CefBrowserWindow", Win32.ProcessOf(child), (long)Top(child))]);
            return !found;
        }, 0);
        return found;
    }
    public static bool HasChromiumContent(nint window) => IsChromium(window) || IsCefHost(window);
    public static bool InForeground(nint window) => Top(Win32.GetForegroundWindow()) == Top(window);
    static nint Top(nint window) => Win32.GetAncestor(window, Win32.GA_ROOT) is var root && root != 0 ? root : window;

    // Click on a Chromium editable surface: focus without activation, read back.
    // started: called just before the first activation message (RunAction: "input left" only from there on).
    public static Result Focus(nint window, Node target, int? quietMs, Action? started = null) =>
        Run(window, target, quietMs, "focus", started, (_, _) => new("background:simulated-activation", "accSelect focus (simulated activation)", "applied"));

    // Chromium <select>: focus then typing of the label (one unit); keyboard search picks the option.
    public static Result Select(nint window, Node target, string option, int? quietMs, Action? started = null)
    {
        if (option.Length == 0 || option.Length > 64) throw new BackgroundNotApplicableException("Option label must be 1 to 64 characters to be typed");
        return Run(window, target, quietMs, "select", started, (top, deadline) =>
            TypeUnits(window, target, top, option, deadline, [option], _ => null, value => Same(value, option), "option typed"));
    }

    // Text appended at the end of a Chromium field or rich editor (caret put at the end, read back unit by unit).
    public static Result Type(nint window, Node target, string text, int? quietMs, Action? started = null)
    {
        if (text.Length == 0) throw new BackgroundNotApplicableException("Nothing to type");
        if (text.Contains('\n') || text.Contains('\r')) throw new BackgroundNotApplicableException("Line breaks are typed by the physical fallback (Chromium inserts them only from the key)");
        return Run(window, target, quietMs, "type", started, (top, deadline) =>
        {
            var before = ReadValue(window, target, deadline) ?? throw new BackgroundNotApplicableException("Field value unreadable: nothing was typed");
            Call(new ProgramForegroundActionJson(op: "caretToEnd", windowId: (long)window, runtimeId: target.RuntimeId, nativeWindow: (long)target.NativeWindow), deadline);
            var units = Units(text);
            return TypeUnits(window, target, top, text, deadline, units, typed => before + typed, value => Same(value, before + text), "text typed at the end");
        }, budget: TextBudget);
    }

    // Chromium key or shortcut (Ctrl+K): simulated activation, keys posted to the top-level window with the keyboard
    // state simulated for its thread (Keys.PostCombo), deactivation posted; no targeted element, the page receives the
    // keys at its DOM focus. NexusClaude's recipe (methods.simulated_activation, "simulated activation, simulated
    // keyboard": Ctrl+K received by the page, the user's foreground untouched). Effect read back by the session ("sent").
    public static Result SendKeys(nint window, string spec, int? quietMs, Action? started = null)
    {
        var (mods, vk, layout) = Keys.ParseForChromium(window, spec);
        if (EditingKey(mods, vk)) throw new BackgroundNotApplicableException("A Chromium editor does not apply editing keys while its window is inactive (measured 05/11: Backspace, Delete, Home and Ctrl+A had no effect in Codex): no background technique");
        return Run(window, null, quietMs, "keys", started, (top, _) =>
        {
            var posted = false;
            try
            {
                var how = Keys.PostCombo(top, top, mods, vk, layout, () => posted = true);
                return new("background:simulated-activation", how + " (simulated activation)", "sent");
            }
            catch (Exception error) when (posted && error is not EmergencyStopException)
            {
                throw new AfterInputException($"Keys interrupted after input; outcome unknown, do not replay: {error.Message}", error);
            }
        });
    }

    // Keys that edit the text or move its caret or selection: Backspace, Delete, Home, End, Page Up/Down, arrows, and
    // Ctrl+A, C, V, X, Y, Z. Command keys an app handles itself (Enter, Escape, Ctrl+K, F keys) still go in the background.
    internal static bool EditingKey(IReadOnlyCollection<int> mods, int vk)
    {
        if (mods.Contains(0x12) || mods.Contains(0x5B) || mods.Contains(0x5C)) return false; // Alt and Windows shortcuts are commands
        if (vk is 0x08 or 0x2E or (>= 0x21 and <= 0x28)) return true;
        return mods.Contains(0x11) && vk is 'A' or 'C' or 'V' or 'X' or 'Y' or 'Z';
    }

    // Exact equality, only line endings normalized (Codex's review of 22/10: case and spaces count).
    public static bool Same(string? actual, string expected) => actual is not null && actual.Replace("\r\n", "\n") == expected.Replace("\r\n", "\n");

    // Typing units: at most Unit UTF-16 units, without splitting a surrogate pair.
    public static List<string> Units(string text, int size = Unit)
    {
        var units = new List<string>();
        for (var i = 0; i < text.Length;)
        {
            var length = Math.Min(size, text.Length - i);
            if (i + length < text.Length && char.IsHighSurrogate(text[i + length - 1])) length--;
            units.Add(text.Substring(i, length));
            i += length;
        }
        return units;
    }

    static int Remaining(long deadline) => (int)Math.Max(0, deadline - Environment.TickCount64);
    static Outcome Call(object request, long deadline)
    {
        var left = Remaining(deadline);
        if (left <= 0) throw new TimeoutException("Chromium input budget exhausted");
        return ComBridge.Call(request, Math.Min(left, ComBridge.TimeoutMs));
    }

    static string? ReadValue(nint window, Node target, long deadline)
    {
        Call(new ChromiumInputReadValueJson(op: "flush", windowId: (long)window, runtimeId: Array.Empty<int>()), deadline);
        using var tree = ComUia.Shared.ReadIdentity(window, target.RuntimeId, target.NativeWindow);
        return tree.Nodes.Count > 0 ? tree.Nodes[^1].Value : null;
    }

    // `expectedSoFar(typed)`: expected value after the units already sent (null: read back only at the end).
    static Outcome TypeUnits(nint window, Node target, nint top, string text, long deadline, List<string> units,
        Func<string, string?> expectedSoFar, Func<string?, bool> done, string what)
    {
        var sent = 0;
        var typed = "";
        string Partial() => $"{sent} of {text.Length} characters sent";
        try
        {
            foreach (var unit in units)
            {
                EmergencyStop.ThrowIfStopped();
                if (Top(Win32.GetForegroundWindow()) == top)
                    throw sent == 0 ? new BackgroundNotApplicableException("The user switched to the window: nothing was typed")
                        : new InvalidOperationException("The user switched to the window while typing: typing stopped");
                var focus = Call(new ProgramForegroundActionJson(op: "hasFocus", windowId: (long)window, runtimeId: target.RuntimeId, nativeWindow: (long)target.NativeWindow), deadline);
                if (focus.Effect != "applied")
                    throw sent == 0 ? new BackgroundNotApplicableException("The field lost the focus: nothing was typed")
                        : new InvalidOperationException("The field lost the focus while typing: typing stopped");
                foreach (var ch in unit) { Win32.Post(top, WM_CHAR, ch, 1); sent++; }
                typed += unit;
                if (expectedSoFar(typed) is not { } expected || typed.Length == text.Length) continue;
                // Nothing leaves until this unit is read back (no arbitrary delay: a deadline only).
                while (!Same(ReadValue(window, target, deadline), expected))
                {
                    if (Remaining(deadline) <= 0) throw new InvalidOperationException("Typed unit not read back in time: typing stopped");
                    Thread.Sleep(20);
                }
            }
            while (Remaining(deadline) > 0)
            {
                if (done(ReadValue(window, target, deadline))) return new("background:simulated-activation", $"WM_CHAR {sent} ({what}, simulated activation)", "applied");
                Thread.Sleep(20);
            }
            return new("background:simulated-activation", $"WM_CHAR {sent} ({what}, simulated activation)", "sent");
        }
        catch (EmergencyStopException) when (sent > 0)
        {
            // Emergency stop after characters (typing or read-back): a partial state, never "nothing was sent".
            throw new EmergencyStopException($"Emergency stop after input: {Partial()}; outcome unknown, do not replay");
        }
        catch (Exception error) when (sent > 0 && error is not EmergencyStopException)
        {
            throw new AfterInputException($"Typing interrupted after input: {Partial()}; outcome unknown, do not replay: {error.Message}", error);
        }
    }

    static Result Run(nint window, Node? target, int? quietMs, string purpose, Action? started, Func<nint, long, Outcome> act,
        Action<nint, Node, long>? focusTarget = null, int? budget = null)
    {
        var top = Top(window);
        if (!SupportsSimulatedActivation(Win32.ClassName(top)))
            throw new BackgroundNotApplicableException("Not a top-level Chromium window: simulated activation not applicable");
        if (Top(Win32.GetForegroundWindow()) == top)
            throw new BackgroundNotApplicableException("The window is in the foreground: simulated activation not needed");
        // A minimized window restores itself in front when it is told it is active (6 of 6 on Antigravity, 26-27/12/2026).
        RefuseMinimized(top);
        using var token = ForegroundToken.Acquire("Chromium simulated activation (" + purpose + ")");
        var deadline = Environment.TickCount64 + (budget ?? Budget);
        var pid = Win32.ProcessOf(top);
        var first = !Primed.Contains(pid);
        // A process that still holds Windows' launch right uses it at its first simulated activation and comes in front
        // (LaunchRight.cs, measured). The user's rule of 14/12/2026: never without asking. So the first activation goes
        // only when that cannot happen: the right was taken back (a key or click since the process started) or never given
        // (NexusWindows' launch), or Windows' own foreground lock is held during it; otherwise the standard hand-off,
        // nothing sent, no brief lease. After the user's yes (foreground:true) it is done under the shared token and their
        // window is given back.
        // Julien keeps working while the agent works (05/11): posted messages to a window that is not in front never meet
        // his keyboard or mouse, so they do not wait for him to stop. Only a process's first simulated activation can use
        // its launch right to the foreground (handled below): that one still waits for a quiet moment.
        // Measured 05/11: Codex running for an hour still came in front for 17 ms at a new engine's first activation, so
        // every first activation waits for a quiet moment, whatever the age of the process.
        if (first) JulienPause.ThrowIfActive(quietMs);
        EmergencyStop.ThrowIfStopped();
        IDisposable? taking = null;
        var route = DecideFirstInput(!first, firstActivationAgreed, () => LaunchRight.None(pid), () => (taking = LaunchRight.Hold()) != null);
        using var hold = taking;
        if (route == FirstInput.Refused) throw FirstInputRefused(purpose, richEditor: target?.Role == "combobox");
        var noted = Win32.GetForegroundWindow();
        var input = Win32.Probe().LastInput;
        var taken = false;
        string? giveBack = null;
        var activated = false; // no activation message before: nothing to undo on exit
        void TakeTargetFocus()
        {
            if (target is null) return;
            if (focusTarget is null) Focus(window, target, deadline); else focusTarget(window, target, deadline);
        }
        try
        {
            RefuseMinimized(top); // again: the token may have been waited for (8 s), and the user may have minimized it meanwhile
            started?.Invoke();
            activated = true; // preconditions, token, pause and STOP passed: the first activation message leaves
            Activate(top);
            TakeTargetFocus();
            if (first)
            {
                // First simulated activation of this process: its launch foreground right may have been used during the
                // focus. Foreground given back to the user, then activation sent again and focus taken back; nothing typed yet.
                Thread.Sleep(hold != null ? LockedSettleMs : FirstSettleMs);
                if (Top(Win32.GetForegroundWindow()) == top)
                {
                    taken = true;
                    giveBack = ForegroundReturn.GiveBack(noted, window, input);
                    if (giveBack != "restored") throw new BackgroundNotApplicableException($"First activation took the foreground ({giveBack}): nothing was typed");
                    RefuseMinimized(top, "nothing was typed");
                    Activate(top);
                    TakeTargetFocus();
                }
                Prime(pid);
                hold?.Dispose(); // the right is used up without the foreground: the input itself needs no lock
            }
            if (Top(Win32.GetForegroundWindow()) == top)
                throw new BackgroundNotApplicableException("The user switched to the window: nothing was typed");
            return new(act(top, deadline), taken, giveBack);
        }
        catch (Exception error) when (error is not (BackgroundNotApplicableException or EmergencyStopException or ActionRefusedException or JulienActiveException or AfterInputException or McpServer.NativeConfirmationException))
        {
            // Before the first character (focus, delay, read): nothing was typed.
            throw new BackgroundNotApplicableException($"Chromium input impossible before typing ({error.GetType().Name}: {error.Message}): nothing was typed");
        }
        finally
        {
            if (!activated) { }
            else if (Top(Win32.GetForegroundWindow()) != top)
            {
                try { Win32.Post(top, WM_ACTIVATE, 0 /* WA_INACTIVE */, 0); Win32.Post(top, WM_NCACTIVATE, 0, 0); } catch (InvalidOperationException) { }
                Thread.Sleep(30);
            }
            else
            {
                taken = true; // kept by the user when they acted meanwhile (GiveBack)
                giveBack = ForegroundReturn.GiveBack(noted, window, input);
            }
            LastTaken = taken;
            LastGiveBack = giveBack;
        }
    }

    // Taking and giving back the foreground of the last path (read by RunAction, and after an error by
    // McpServer.NoteForegroundOfFailure).
    [ThreadStatic] public static bool LastTaken;
    [ThreadStatic] public static string? LastGiveBack;

    static void RefuseMinimized(nint top, string untouched = "nothing was sent")
    {
        if (Win32.IsIconic(top))
            throw new ActionRefusedException("Window is minimized: window(action=restore) puts it back behind the others without activating it, then look again; " + untouched);
    }

    static void Activate(nint top)
    {
        if (Win32.Send(top, WM_NCACTIVATE, 1) is null || Win32.Send(top, WM_ACTIVATE, 1 /* WA_ACTIVE */) is null)
            throw new BackgroundNotApplicableException("The window does not answer activation messages: nothing was typed");
    }

    static void Focus(nint window, Node target, long deadline)
    {
        var focus = Call(new ProgramForegroundActionJson(op: "takeFocus", windowId: (long)window, runtimeId: target.RuntimeId, nativeWindow: (long)target.NativeWindow), deadline);
        if (focus.Effect != "applied") throw new BackgroundNotApplicableException("Focus without activation not read back on the element: nothing was typed");
    }
}
