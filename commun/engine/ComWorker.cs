using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

// "Pure COM" child process (--com-worker): UI Automation patterns with AutoSetFocus = FALSE, without ever loading
// System.Windows.Automation (see Background.cs). One JSON request per line, one answer per line. It lives as long as the
// parent helper keeps its standard input open (the parent's death = the child's end).
static partial class ComWorker
{
    internal const string Uia = "background:uia";

    public static int Run()
    {
        EmergencyStop.Watch();
        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            Acted = false; // even if this line fails before Execute (malformed JSON after an earlier input)
            object result;
            try
            {
                using var json = JsonDocument.Parse(line);
                result = Execute(json.RootElement);
            }
            // The send point is what counts, whatever the kind of exception: a prior read can fail without input;
            // conversely an old Data mark must never erase a call already transmitted.
            catch (Exception error) { result = Failure(error); }
            Console.WriteLine(EngineJson.Serialize(result));
            Console.Out.Flush();
        }
        return 0;
    }

    // Boundary of the request: false as long as no call that can act (pattern, focus) has been tried. An emergency stop
    // before it is marked "before any pattern" (Codex's review of 24/10); after it, the outcome stays unknown.
    [ThreadStatic] internal static bool Acted;
    // Named *Json so the shape check of the test suite requires its source-generated metadata: without it the worker
    // died serializing its own failure and every refused click became "worker exited; outcome unknown" (08/11, Gemini).
    internal sealed record WorkerFailureJson(bool ok, string error, string message, bool beforeInput);
    internal static WorkerFailureJson Failure(Exception error) => new(false, error.GetType().Name, ErrorText(error), !Acted);
    static void BeforeAct()
    {
        try { EmergencyStop.ThrowIfStopped(); }
        catch (EmergencyStopException error) when (!Acted) { error.Data["beforeInput"] = true; throw; }
        Acted = true;
    }

    static object Execute(JsonElement request)
    {
        Acted = false;
        try { EmergencyStop.ThrowIfStopped(); }
        catch (EmergencyStopException error) { error.Data["beforeInput"] = true; throw; } // nothing called yet
        var op = request.GetProperty("op").GetString();
        var window = (nint)request.GetProperty("windowId").GetInt64();
        if (op == "realizeNamed") return RealizeNamed(window, request);
        if (op == "resumeStore") return ResumeStore(window, request);
        if (op == "scrollAt") return ScrollAt(window, request);
        if (op == "menuPath") return MenuPath(window, request);
        if (op == "flush") { var publication = ComUia.Shared.Flush(window); return new ComWorkerExecuteJson(ok: true, technique: Uia, mechanism: "ScrollIntoView (document)", effect: publication == "requested" ? "sent" : "none", publication: publication); }
        if (op is "takeFocus" or "hasFocus" && request.TryGetProperty("expectedWindowBirth", out _)) RequireBoundChromiumWindow(window, request);
        var runtimeId = request.GetProperty("runtimeId").EnumerateArray().Select(e => e.GetInt32()).ToArray();
        string Text(string key) => request.TryGetProperty(key, out var v) ? v.GetString() ?? "" : "";
        // Before the pattern, any failure (window or element gone, provider absent) comes before the input.
        nint element;
        var hint = request.TryGetProperty("nativeWindow", out var h) && h.ValueKind == JsonValueKind.Number ? (nint)h.GetInt64() : 0;
        try
        {
            EmergencyStop.ThrowIfStopped();
            element = ComUia.Shared.FindByRuntimeId(window, runtimeId, hint);
        }
        catch (Exception error) when (error is BackgroundNotApplicableException or EmergencyStopException)
        {
            // Target gone or emergency stop before any pattern: the same mark (Codex's review of 24/10).
            error.Data["beforeInput"] = true;
            throw;
        }
        catch (Exception error)
        {
            throw Before("UI Automation element unavailable before input: " + error.Message);
        }
        try
        {
            var outcome = op switch
            {
                "click" => Click(window, element, runtimeId, request.GetProperty("order").EnumerateArray().Select(e => e.GetString() ?? "").ToArray(),
                    request.TryGetProperty("listenInvoked", out var listen) && listen.ValueKind == JsonValueKind.True,
                    request.TryGetProperty("check", out var state) ? state.ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => null } : null),
                "invoke" => WithPattern(element, ComUia.InvokePatternId, p => { BeforeAct(); ComUia.CallSlot(p, 3); return new Outcome(Uia, "Invoke", "sent"); },
                    () => throw Before("No InvokePattern")),
                "scrollIntoView" => WithPattern(element, ComUia.ScrollItemPatternId, p => { BeforeAct(); ComUia.CallSlot(p, 3); return new Outcome(Uia, "ScrollItem.ScrollIntoView", "sent"); }, () => throw Before("No ScrollItemPattern")),
                "setFocus" => request.TryGetProperty("expectedWindowBirth", out _) ? SetBoundFocus(element, window, request) : SetFocus(element),
                "takeFocus" => request.TryGetProperty("expectedWindowBirth", out _) ? BoundChromiumFocus(element, window, request, true) : TakeFocus(element, window),
                "caretToEnd" => CaretToEnd(element),
                "hasFocus" => request.TryGetProperty("expectedWindowBirth", out _) ? BoundChromiumFocus(element, window, request, false) : new Outcome(Uia, "HasKeyboardFocus", ComUia.HasKeyboardFocus(element) ? "applied" : "none"),
                "setValue" => SetValue(element, Text("value")),
                "appendValue" => AppendValue(window, element, request, Text("text")),
                "expandCollapse" => ExpandCollapse(element, Text("action"), request.TryGetProperty("invokeFallback", out var fb) && fb.ValueKind == JsonValueKind.True),
                "selectItem" => SelectItem(window, element, request.GetProperty("containerRuntimeId").EnumerateArray().Select(e => e.GetInt32()).ToArray()),
                "selectOption" => SelectOption(window, element, Text("option"), request.TryGetProperty("combo", out var c) && c.GetBoolean(), request.TryGetProperty("suggestion", out var s) && s.GetBoolean()),
                _ => throw new InvalidOperationException("Unknown COM worker operation"),
            };
            return new ProgramKeyActionJson(ok: true, technique: outcome.Technique, mechanism: outcome.Mechanism, effect: outcome.Effect);
        }
        finally { ComUia.Release(element); }
    }
    // Focus without activation (MSAA accSelect), read back for up to 500 ms: "applied" if the element has the keyboard
    // focus, otherwise "sent" (focus requested but not read back; nothing is typed afterwards).
    static Outcome TakeFocus(nint element, nint window = 0)
    {
        BeforeAct();
        ComUia.TakeFocus(element);
        // A Chromium page behind other windows publishes its focus change only at an accessibility request (the same
        // ScrollIntoView of its document the bound text route makes): without it a focused web field read « not focused »
        // (05/11: a click in a page field, « Focus without activation not read back »).
        var chromium = window != 0 && ChromiumInput.HasChromiumContent(window);
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 500)
        {
            if (ComUia.HasKeyboardFocus(element)) return new(Uia, "accSelect(SELFLAG_TAKEFOCUS)", "applied");
            if (chromium && ComUia.Shared.Flush(window) == "stopped") throw new EmergencyStopException("Emergency stop during Chromium focus publication");
            Thread.Sleep(20);
        }
        return new(Uia, "accSelect(SELFLAG_TAKEFOCUS)", "sent");
    }
    static Outcome CaretToEnd(nint element)
    {
        BeforeAct();
        ComUia.CaretToEnd(element);
        return new(Uia, "TextRange caret to end", "applied");
    }
    static Outcome SetFocus(nint element)
    {
        BeforeAct();
        ComUia.SetFocus(element);
        return new("foreground:uia", "SetFocus", ComUia.HasKeyboardFocus(element) ? "applied" : "sent");
    }

    // WinForms menu (MenuStrip/ToolStrip, ContextMenuStrip; no Win32 menu bar) by its path in the bound window (shared
    // bench of 21/10: the UIA identities of ToolStrip items change at each read, "Target is no longer present"): each
    // segment {name, optional automation id} is searched DIRECTLY under the previous one (ComUia.MenuChild: never through
    // another menu item); a submenu whose items are not exposed yet is expanded (ExpandCollapse); the final command
    // through UIA Invoke. An absent item, a namesake, an incomplete read or no Invoke: not applicable, nothing is invoked,
    // and the submenus we expanded are collapsed and their closing READ BACK; an unproven closing is an unknown outcome
    // (Codex's review of 22/10).
    static ProgramKeyActionJson MenuPath(nint window, JsonElement request)
    {
        const int SubmenuItemsMs = 500, SubmenuOpenings = 3;
        var segments = request.GetProperty("path").EnumerateArray()
            .Select(p => (Name: p.GetProperty("name").GetString() ?? "", AutomationId: p.TryGetProperty("automationId", out var a) ? a.GetString() : null)).ToArray();
        if (segments.Length == 0 || segments.Any(p => p.Name.Length == 0)) throw new BackgroundNotApplicableException("Invalid menu path");
        var held = new List<nint>();
        var expanded = new List<nint>();
        var scope = ComUia.Shared.WindowElement(window);
        held.Add(scope);
        var invoked = false;
        try
        {
            foreach (var (name, automationId) in segments)
            {
                var item = ComUia.Shared.MenuChild(scope, name, automationId);
                if (item == 0 && held.Count > 1)
                {
                    var expand = ComUia.Pattern(scope, ComUia.ExpandCollapsePatternId);
                    var closedItself = false;
                    if (expand != 0)
                    {
                        try
                        {
                            // WPF closes an open submenu when the foreground changes anywhere (22/12/2026: read collapsed right
                            // after it opened, « not found at this level »), and may say « expanded » before its items are
                            // published. Opened again only once read back closed: opening runs no command.
                            for (var attempt = 0; attempt < SubmenuOpenings && item == 0; attempt++)
                            {
                                BeforeAct();
                                ComUia.CallSlot(expand, 3); // Expand
                                if (attempt == 0) expanded.Add(scope);
                                WaitState(expand, s => s is 1 or 2);
                                var clock = Stopwatch.StartNew(); var closed = false;
                                while ((item = ComUia.Shared.MenuChild(scope, name, automationId)) == 0 && !closed && clock.ElapsedMilliseconds < SubmenuItemsMs)
                                {
                                    Thread.Sleep(10);
                                    closed = ComUia.ReadInt(expand, 5) == 0;
                                }
                                closedItself = item == 0 && closed;
                                if (!closed || Capture.ScreenNotShown()) break; // open without the item, or it will close every time
                            }
                        }
                        finally { ComUia.Release(expand); }
                    }
                    if (closedItself && Capture.ScreenNotShown()) throw new BackgroundNotApplicableException(MenuNeedsScreen(name));
                }
                if (item == 0) throw new BackgroundNotApplicableException($"No background technique applies: menu item « {name} » not found at this level of the menu");
                held.Add(item);
                scope = item;
            }
            // The command's own Invoked event proves it was invoked, as for a click (InvokedMechanism).
            var outcome = WithPattern(scope, ComUia.InvokePatternId, p => { invoked = true; return ComUia.Shared.InvokeHeard(scope, p, BeforeAct) ? new Outcome(Uia, InvokedMechanism, "applied") : new Outcome(Uia, "Invoke (menu path)", "sent"); },
                () => throw new BackgroundNotApplicableException("No background technique applies: the menu command has no Invoke"));
            return new ProgramKeyActionJson(ok: true, technique: outcome.Technique, mechanism: outcome.Mechanism, effect: outcome.Effect);
        }
        finally
        {
            try
            {
                if (!invoked)
                {
                    for (var i = expanded.Count - 1; i >= 0; i--)
                        Collapse(expanded[i]);
                    // Every menu opened for the search is read back closed and no command was run: nothing was done.
                    Acted = false;
                }
            }
            finally { foreach (var element in held) ComUia.Release(element); }
        }
    }

    // A WPF menu captures the mouse to stay open, and WPF gives the capture up when GetCursorPos fails (MenuBase.IsMenuMode,
    // traced on 22/12/2026 on a desktop that is not the input desktop): the menu is closed before Expand returns and publishes
    // no item. The same day the menu route failed 8 times out of 8 in a remote desktop session that had stopped drawing its
    // screen, and worked again once the screen was back. Nothing in the background replaces the cursor, so the answer says
    // why and what to do.
    internal static string MenuNeedsScreen(string name) =>
        $"The menu closes again as soon as it opens, so « {name} » was not reached and no command was run: this session's screen is not shown " +
        "right now (a remote desktop left aside, a locked screen), and this app's menus cannot stay open then. " +
        "Use a button or another control of the window, or ask the user to show the screen again";

    // Collapse of a submenu we expanded, closing read back; unproven: unknown outcome (terminal, never swallowed).
    static void Collapse(nint item)
    {
        var pattern = ComUia.Pattern(item, ComUia.ExpandCollapsePatternId);
        if (pattern == 0) throw new InvalidOperationException("A menu opened for the search could not be closed; outcome unknown");
        try { CollapseVerified(() => { BeforeAct(); ComUia.CallSlot(pattern, 4); }, () => WaitState(pattern, s => s == 0)); }
        finally { ComUia.Release(pattern); }
    }
    public static void CollapseVerified(Action collapse, Func<int> state)
    {
        int after;
        try { collapse(); after = state(); }
        catch (Exception error) { throw new InvalidOperationException("A menu opened for the search could not be closed; outcome unknown: " + error.Message, error); }
        if (after != 0) throw new InvalidOperationException("A menu opened for the search is still open; outcome unknown");
    }

    // Background wheel of an interface that ignores the posted mouse (WPF, shared bench of 21/10, Codex's recipe A):
    // SEMANTIC scrolling of the smallest UI Automation container scrollable on that axis under the point, searched in the
    // subtree of the target window (ComUia.ScrollContainerAt). One small step per notch; position read back for up to
    // 1 s: changed = "applied", unchanged = "sent" (never a second technique). Already at the REAL end (0 or 100 %):
    // nothing is sent ("none"). Any failure from the first step on: unknown outcome. This is not a wheel event: a canvas
    // without ScrollPattern stays not applicable.
    static ProgramKeyActionJson ScrollAt(nint window, JsonElement request)
    {
        int Int(string key) => request.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
        var (x, y, deltaY, deltaX) = (Int("x"), Int("y"), Int("deltaY"), Int("deltaX"));
        var previous = Win32.SetThreadDpiAwarenessContext(-4); // PER_MONITOR_AWARE_V2: real pixels, like the capture
        nint element = 0, pattern = 0;
        try
        {
            var plan = ScrollPlan.Of(deltaY, deltaX);
            (element, pattern) = ComUia.Shared.ScrollContainerAt(window, x, y, plan.Vertical);
            if (pattern == 0) throw new BackgroundNotApplicableException("No scrollable UI Automation container of the window under the point on this axis");
            var slot = plan.Vertical ? 6 : 5; // get_CurrentVertical/HorizontalScrollPercent
            var before = ComUia.ReadDouble(pattern, slot);
            if (plan.AtEnd(before))
                return new ProgramKeyActionJson(ok: true, technique: Uia, mechanism: $"ScrollPattern: already at the end ({before} %)", effect: "none");
            EmergencyStop.ThrowIfStopped();
            try
            {
                for (var i = 0; i < plan.Notches; i++)
                {
                    BeforeAct();
                    if (plan.Vertical) ComUia.Scroll(pattern, 2, plan.Amount); else ComUia.Scroll(pattern, plan.Amount, 2);
                }
                var after = before;
                var clock = Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < 1000)
                {
                    after = ComUia.ReadDouble(pattern, slot);
                    if (after != before) break;
                    Thread.Sleep(50);
                }
                return new ProgramKeyActionJson(ok: true, technique: Uia, mechanism: $"ScrollPattern {plan.Notches}x ({before:0.##} % -> {after:0.##} %)", effect: after != before ? "applied" : "sent");
            }
            catch (Exception error)
            {
                // At least one step may have left: never "nothing was sent", never a fallback.
                throw new InvalidOperationException("Semantic scroll interrupted after input; outcome unknown, do not replay: " + error.Message, error);
            }
        }
        finally
        {
            ComUia.Release(pattern);
            ComUia.Release(element);
            if (previous != 0) Win32.SetThreadDpiAwarenessContext(previous);
        }
    }

    // Refusal raised before any pattern call of this request: marked, passed to the helper (beforeInput), which reports it
    // as "nothing sent" (Codex's review of 24/10).
    internal static BackgroundNotApplicableException Before(string message)
    {
        var error = new BackgroundNotApplicableException(message);
        if (!Acted) error.Data["beforeInput"] = true;
        return error;
    }
    static T WithPattern<T>(nint element, int patternId, Func<nint, T> action, Func<T> missing)
    {
        var pattern = ComUia.Pattern(element, patternId);
        if (pattern == 0) return missing();
        try { return action(pattern); } finally { ComUia.Release(pattern); }
    }
    static Outcome Toggle(nint pattern, bool? check) => ToggleTo(check, () => ComUia.ReadInt(pattern, 4), () => { BeforeAct(); ComUia.CallSlot(pattern, 3); });
    // One toggle for a click. A check or uncheck of a box with three states (0 off, 1 on, 2 mixed) goes on past the state
    // in between, as a person clicking until the box is right: an uncheck used to leave it mixed. Only once the first
    // toggle is read back, and only when the box showed its mixed state.
    internal static Outcome ToggleTo(bool? check, Func<int> state, Action toggle)
    {
        var before = state();
        toggle();
        var after = state();
        if (check is { } wanted && after != before && after != (wanted ? 1 : 0) && (before == 2 || after == 2))
        {
            toggle();
            return new(Uia, "Toggle", EffectAfterCall(state() == (wanted ? 1 : 0)));
        }
        return new(Uia, "Toggle", EffectAfterCall(after != before));
    }
    static Outcome Select(nint pattern)
    {
        BeforeAct();
        ComUia.CallSlot(pattern, 3);
        return new(Uia, "SelectionItem.Select", EffectAfterCall(ComUia.ReadInt(pattern, 6) != 0));
    }
    internal const string InvokedMechanism = "Invoke (Invoked event heard)";
    static Outcome Click(nint window, nint element, int[] runtimeId, string[] order, bool listenInvoked = false, bool? check = null) => ChooseClick(order, name => name switch
    {
        "toggle" => WithPattern<Outcome?>(element, ComUia.TogglePatternId, p => Toggle(p, check), () => null),
        "invoke" => WithPattern<Outcome?>(element, ComUia.InvokePatternId, p => listenInvoked
            ? (ComUia.Shared.InvokeHeard(element, p, BeforeAct) ? new(Uia, InvokedMechanism, "applied") : new(Uia, "Invoke", "sent"))
            : InvokeOnce(p), () => null),
        "default" => WithPattern<Outcome?>(element, ComUia.LegacyIAccessiblePatternId, p => { BeforeAct(); ComUia.CallSlot(p, 4); return new(Uia, "LegacyIAccessible.DoDefaultAction", "sent"); }, () => null),
        "browserDefault" => BrowserDefaultAction(window, element, runtimeId, openOnly: false),
        "browserExpand" => BrowserDefaultAction(window, element, runtimeId, openOnly: true),
        "select" => WithPattern<Outcome?>(element, ComUia.SelectionItemPatternId, p => Select(p), () => null),
        "expand" => WithPattern<Outcome?>(element, ComUia.ExpandCollapsePatternId, p => ClickExpandable(() => ComUia.ReadInt(p, 5), slot => { BeforeAct(); WithErrorCode(() => ComUia.CallSlot(p, slot)); }), () => null),
        _ => null,
    });
    // A Chromium browser's own button pressed through its MSAA default action (ComUia.ChromiumDoDefaultAction). On one
    // that opens a popup (an extension's menu), its ExpandCollapse state is read back: expanded proves the popup opened.
    // Chrome shows an extension's menu once its page has loaded, so that proof is waited for longer than a native menu's.
    internal const int PopupOpenWaitMs = 2000;
    internal const string OpensPopup = " (button opening its popup)", ClosesPopup = " (button closing its popup)";
    // A button that only opens and closes its popup (Edge's settings select-trigger, aria-haspopup, aria-expanded): clicked
    // means the other state. One already open is collapsed, as a person's click does: Expand on it is refused by Chromium
    // (0x80131509), and the click failed. The page publishes its new state a moment after the call, hence the wait
    // (30/12/2026: read at once, a menu that had opened was reported as unproven).
    internal static Outcome ClickExpandable(Func<int> state, Action<int> call)
    {
        var open = state() is 1;
        call(open ? 4 : 3);
        for (var clock = Stopwatch.StartNew(); ; Thread.Sleep(20))
        {
            var reached = open ? state() is 0 : state() is 1 or 2;
            if (reached || clock.ElapsedMilliseconds >= ExpandWaitMs)
                return new(Uia, open ? "ExpandCollapse.Collapse" + ClosesPopup : "ExpandCollapse.Expand" + OpensPopup, EffectAfterCall(reached));
        }
    }
    // openOnly (an expand step): pressed only while the live state reads collapsed, so an open menu is never toggled shut.
    internal const string AlreadyOpen = "popup already open: nothing sent";
    static Outcome? BrowserDefaultAction(nint window, nint element, int[] runtimeId, bool openOnly)
    {
        var expand = ComUia.Pattern(element, ComUia.ExpandCollapsePatternId);
        try
        {
            var state = expand != 0 ? ComUia.ReadInt(expand, 5) : -1;
            if (openOnly && state is 1 or 2) return new(Uia, AlreadyOpen, "applied");
            if (openOnly && state != 0) return null; // no state to open: not this route
            var opens = state == 0;
            if (ComUia.ChromiumDoDefaultAction(window, element, runtimeId, BeforeAct) is null) return null;
            if (!opens) return new(Uia, "MSAA accDoDefaultAction (browser control)", "sent");
            return new(Uia, "MSAA accDoDefaultAction" + OpensPopup, EffectAfterCall(WaitState(expand, s => s is 1 or 2, PopupOpenWaitMs) is 1 or 2));
        }
        finally { ComUia.Release(expand); }
    }
    static Outcome InvokeOnce(nint pattern) { BeforeAct(); ComUia.CallSlot(pattern, 3); return new(Uia, "Invoke", "sent"); }
    // The next pattern is consulted only if the previous one does not exist (null). An input without a read-back effect,
    // a lost ACK or an error after BeforeAct stay terminal: neither another pattern nor another click.
    internal static Outcome ChooseClick(string[] order, Func<string, Outcome?> attempt)
    {
        foreach (var name in order)
        {
            var outcome = attempt(name);
            if (outcome is { } done) return done;
        }
        throw Before("No background click pattern for this control"); // no pattern called
    }
    static Outcome SetValue(nint element, string value) => ComUia.ControlType(element) == 50015 ? SetSlider(element, value) : SetText(element, value);
    // A slider takes a number between its bounds, through its own RangeValue, without the mouse. Read back:
    // another position than the one asked is « sent », never « applied ». The application receives the number itself, which a
    // drag of the thumb could have snapped to a tick (WPF's IsSnapToTickEnabled). One that cannot be set is refused for good:
    // the real mouse and keyboard would set it no better.
    static Outcome SetSlider(nint element, string value) => WithPattern(element, ComUia.RangeValuePatternId, pattern =>
    {
        if (ComUia.ReadInt(pattern, 5) != 0) throw new ActionRefusedException("Read-only slider: its position cannot be set; nothing was sent");
        double low = ComUia.ReadDouble(pattern, 7), high = ComUia.ReadDouble(pattern, 6);
        if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var wanted) || !double.IsFinite(wanted) || wanted < low || wanted > high)
            throw new ActionRefusedException($"This slider takes a number from {ComUia.RangeText(low)} to {ComUia.RangeText(high)}; nothing was sent");
        BeforeAct();
        ComUia.SetRangeValue(pattern, wanted);
        return new Outcome(Uia, "RangeValue.SetValue", EffectAfterCall(Math.Abs(ComUia.ReadDouble(pattern, 4) - wanted) < 1e-6));
    }, () => throw new ActionRefusedException("This slider publishes no position that can be set; nothing was sent"));
    static Outcome SetText(nint element, string value) => WithPattern(element, ComUia.ValuePatternId, pattern =>
    {
        if (ComUia.ReadInt(pattern, 5) != 0) throw Before("Read-only value");
        BeforeAct();
        ComUia.SetValue(pattern, value);
        var after = ComUia.Value(pattern);
        return new Outcome(Uia, "Value.SetValue", EffectAfterCall(after == value));
    }, () => throw Before("No writable ValuePattern"));
    // State read through the ExpandCollapse pattern (0 collapsed, 1 expanded, 2 partial, 3 leaf), waited for 0.5 s at most:
    // some providers (WPF) open their popup asynchronously. Read every 10 ms: a WPF menu opens within a few milliseconds,
    // and a 50 ms step made every WPF menu command wait for it (bench of 16/12/2026).
    internal const int ExpandWaitMs = 500, ExpandPollMs = 10;
    static int WaitState(nint pattern, Func<int, bool> reached, int waitMs = ExpandWaitMs)
    {
        var clock = Stopwatch.StartNew();
        var state = ComUia.ReadInt(pattern, 5);
        while (!reached(state) && clock.ElapsedMilliseconds < waitMs) { Win32.Wait(TimeSpan.FromMilliseconds(ExpandPollMs)); state = ComUia.ReadInt(pattern, 5); }
        return state;
    }
    // A call already transmitted never becomes "none" because its effect is not published yet. Even a COM refusal after
    // the call does not prove the provider scheduled nothing. Invoke is a fallback only if the ExpandCollapse pattern is
    // ABSENT before any call, never after Expand/Collapse or after a failed read.
    static Outcome ExpandCollapse(nint element, string action, bool invokeFallback) => ChooseExpandCollapse(action, invokeFallback,
        () => WithPattern<Outcome?>(element, ComUia.ExpandCollapsePatternId, pattern =>
        {
            Func<int, bool> reached = action == "Expand" ? s => s is 1 or 2 : s => s == 0;
            return ExpandCollapseOnce(action,
                () => { BeforeAct(); WithErrorCode(() => ComUia.CallSlot(pattern, action == "Expand" ? 3 : 4)); },
                () => reached(WaitState(pattern, reached)));
        }, () => null),
        () => WithPattern<Outcome?>(element, ComUia.InvokePatternId, pattern =>
        {
            BeforeAct();
            ComUia.CallSlot(pattern, 3);
            return new Outcome(Uia, "Invoke (ExpandCollapsePattern absent)", "sent");
        }, () => null));

    // The provider's error keeps its kind and its HRESULT, and its message starts with that code: the system text alone is
    // localized, and the journal cuts it before the code.
    internal static void WithErrorCode(Action call)
    {
        try { call(); }
        catch (COMException error) { throw new COMException(ErrorText(error), error.HResult); }
        catch (Exception error) { throw new InvalidOperationException($"COM error 0x{error.HResult:X8}: {error.Message}", error); }
    }
    // The check of every COM call. .NET gives some codes a type of their own (E_ACCESSDENIED: UnauthorizedAccessException),
    // which the callers catch: the type and the message stay, and the code goes with the exception for ErrorText.
    internal static void Check(int code)
    {
        if (code >= 0) return;
        var error = Marshal.GetExceptionForHR(code)!;
        error.Data[ComCode] = code;
        throw error;
    }
    const string ComCode = "comError";
    // An exception's message, a COM error's with its code.
    internal static string ErrorText(Exception error) =>
        (error.Data[ComCode] as int? ?? (error is COMException ? error.HResult : null)) is { } code && !error.Message.Contains("COM error 0x", StringComparison.Ordinal)
            ? $"COM error 0x{code:X8}: {error.Message}" : error.Message;
    internal static string EffectAfterCall(bool reached) => reached ? "applied" : "sent";
    internal static Outcome ChooseExpandCollapse(string action, bool invokeFallback, Func<Outcome?> expand, Func<Outcome?> invoke)
    {
        if (expand() is { } first) return first;
        if (action == "Expand" && invokeFallback && invoke() is { } fallback) return fallback;
        throw Before("No applicable ExpandCollapsePattern or permitted InvokePattern");
    }
    internal static Outcome ExpandCollapseOnce(string action, Action apply, Func<bool> reached)
    {
        string mechanism = action;
        try { apply(); }
        catch (COMException error) when (IsRefusal(error.HResult))
        {
            mechanism += $" refused by the provider ({error.Message}), state read back; no replay";
        }
        return new(Uia, mechanism, EffectAfterCall(reached()));
    }
    // Known COM refusals whose state can be read back. They still count as transmitted: no other pattern after the call.
    internal static bool IsRefusal(int hresult) => hresult is unchecked((int)0x80131509) or unchecked((int)0x80040200);

    // Option of a combo box (container) picked through SelectionItem, then the list closed again: a list left open is a
    // popup above the user's windows (a click from them would pick an option there).
    static Outcome SelectItem(nint window, nint item, int[] containerRuntimeId)
    {
        var container = ComUia.Shared.FindByRuntimeId(window, containerRuntimeId);
        try
        {
            var selected = WithPattern(item, ComUia.SelectionItemPatternId, Select, () => throw Before("Option is not selectable"));
            return Close(container, selected with { Mechanism = "SelectionItem.Select" });
        }
        finally { ComUia.Release(container); }
    }
    // UIA list or combo box (WPF, XAML, Chromium): an option already published under the container, otherwise expanding
    // without focus, choice through SelectionItem, then collapsing (always for a combo box, otherwise if it was collapsed).
    // Option matching: a unique exact match, then a unique case-insensitive one; never partial. A suggestion of a search box
    // is invoked, as a click on it does: selecting it only previews it (Program.SuggestionsPopup).
    static Outcome SelectOption(nint window, nint container, string option, bool combo, bool suggestion)
    {
        var expand = ComUia.Pattern(container, ComUia.ExpandCollapsePatternId);
        var opened = false;
        try
        {
            nint item;
            try { item = FindOption(container, option, allowAbsent: true); }
            catch (BackgroundNotApplicableException error) { error.Data["beforeInput"] = true; throw; } // nothing expanded yet
            // A virtualized list (WPF ListBox, XAML ListView) publishes only the items on screen: the option is found by
            // its exact name through ItemContainer, then realized (#14: "Option is absent from the list" for an item
            // scrolled out of view). The same for a list already open, by the user or an earlier step.
            var realized = item == 0 && (expand == 0 || ComUia.ReadInt(expand, 5) is 1 or 2);
            if (realized) item = RealizedOption(container, option);
            if (item == 0)
            {
                if (ComUia.ReadInt(expand, 5) != 0) throw Before("Option is absent from the list"); // nothing expanded yet
                BeforeAct();
                ComUia.CallSlot(expand, 3);
                opened = true;
                for (var i = 0; i < 20 && item == 0; i++)
                {
                    item = FindOption(container, option, allowAbsent: true);
                    if (item == 0) Thread.Sleep(50);
                }
                // An open list publishes only the options on screen (Settings' time zone list, 140 zones: WindowsAgentArena
                // suite of 14/12/2026): the option is then found by its exact name through ItemContainer and realized.
                if (item == 0)
                {
                    try { item = RealizedOption(container, option); realized = true; }
                    catch (BackgroundNotApplicableException) { item = 0; }
                }
                if (item == 0) throw new InvalidOperationException("Option did not appear after expanding the list");
            }
            try
            {
                var selected = suggestion ? Click(window, item, [], ["invoke", "select"]) : WithPattern(item, ComUia.SelectionItemPatternId, Select, () => throw Before("Option is not selectable"));
                selected = selected with { Mechanism = (opened ? "ExpandCollapse+" : realized ? "ItemContainer+VirtualizedItem.Realize+" : "") + selected.Mechanism };
                return combo || opened ? Close(container, selected) : selected;
            }
            finally { ComUia.Release(item); }
        }
        catch (Exception error) when (opened && error is not EmergencyStopException)
        {
            // Whatever failed since we expanded it (namesakes, a refused selection): never left open above the user's windows.
            var closed = false;
            try { closed = Close(container, new Outcome(Uia, "ExpandCollapse", "applied")).Effect == "applied"; } catch (Exception) { }
            throw new InvalidOperationException($"{error.Message} ({(closed ? "list collapsed again" : "the list may still be open")}); outcome unknown", error);
        }
        finally { ComUia.Release(expand); }
    }
    // The single item of that exact name in a virtualized container, realized; refused before any input when the
    // container cannot search, holds no such item or holds several.
    static nint RealizedOption(nint container, string option)
    {
        var pattern = ComUia.ItemContainer(container);
        if (pattern == 0) throw Before("Option is absent from the list");
        nint found = 0, next = 0, realize = 0;
        try
        {
            try { found = ComUia.NamedVirtualItem(pattern, option); }
            catch (COMException) { throw Before("Option is absent from the list"); }
            if (found == 0) throw Before("Option is absent from the list");
            try { next = ComUia.NamedVirtualItem(pattern, option, found); }
            catch (COMException) { throw Before("Option cannot be told apart from namesakes in this list"); }
            if (next != 0) throw Before("Option appears several times; it cannot be chosen safely");
            realize = ComUia.VirtualizedItem(found);
            if (realize != 0) { BeforeAct(); ComUia.CallSlot(realize, 3); }
            var item = found; found = 0;
            return item;
        }
        finally { ComUia.Release(realize); ComUia.Release(next); ComUia.Release(found); ComUia.Release(pattern); }
    }
    static nint FindOption(nint container, string option, bool allowAbsent)
    {
        var items = ComUia.Shared.SelectableItems(container);
        try
        {
            int index;
            try { index = Program.MatchOption(items.Select(i => (string?)i.Name).ToList(), option); }
            catch (BackgroundNotApplicableException error) when (error.Message.Contains("absent") && allowAbsent) { return 0; }
            var found = items[index].Element;
            items[index] = (0, "");
            return found;
        }
        finally { foreach (var (element, _) in items) ComUia.Release(element); }
    }
    // Collapsing read back after the choice; the choice already made is never replayed. A list left open: effect "sent".
    static Outcome Close(nint container, Outcome selected)
    {
        var expand = ComUia.Pattern(container, ComUia.ExpandCollapsePatternId);
        if (expand == 0) return selected;
        try
        {
            // Some lists close by themselves after the choice: a late Collapse may then fail.
            if (ComUia.ReadInt(expand, 5) is 1 or 2)
            {
                try { BeforeAct(); ComUia.CallSlot(expand, 4); } catch (System.Runtime.InteropServices.COMException) { }
            }
            var closed = WaitState(expand, s => s == 0) == 0;
            return selected with { Mechanism = selected.Mechanism + "+Collapse", Effect = closed ? selected.Effect : "sent" };
        }
        finally { ComUia.Release(expand); }
    }
}

// Managed helper side: a reused --com-worker child, one request at a time, bounded delay. The child is attached to a
// Job Object (KILL_ON_JOB_CLOSE): if the helper dies (delay exceeded on the Node side, which kills it), Windows kills the
// child too, which therefore can no longer act afterwards on an action already reported "unknown".
static partial class ComBridge
{
    static Process? child;
    public const int TimeoutMs = 10000; // bound of a call to the UI Automation patterns process
    static nint job;

    [StructLayout(LayoutKind.Sequential)]
    struct BasicLimit
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit; public uint LimitFlags; public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit; public nuint Affinity; public uint PriorityClass, SchedulingClass;
    }
    [StructLayout(LayoutKind.Sequential)] struct IoCounters { public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes; }
    [StructLayout(LayoutKind.Sequential)]
    struct ExtendedLimit { public BasicLimit Basic; public IoCounters Io; public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed; }
    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)] private static partial nint CreateJobObjectW(nint attributes, string? name);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(nint job, int infoClass, ref ExtendedLimit info, int size);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(nint job, nint process);
    const int JobObjectExtendedLimitInformation = 9;
    const uint KillOnJobClose = 0x2000;

    // Job of the helper process, created once; its handle is never closed before the helper ends (closing = the
    // children's death).
    static nint Job()
    {
        if (job != 0) return job;
        var created = CreateJobObjectW(0, null);
        if (created == 0) throw new BackgroundNotApplicableException($"Job Object unavailable (error {Marshal.GetLastWin32Error()}); COM worker not started");
        var info = new ExtendedLimit { Basic = new BasicLimit { LimitFlags = KillOnJobClose } };
        if (!SetInformationJobObject(created, JobObjectExtendedLimitInformation, ref info, Marshal.SizeOf<ExtendedLimit>()))
            throw new BackgroundNotApplicableException($"Job Object limit refused (error {Marshal.GetLastWin32Error()}); COM worker not started");
        return job = created;
    }

    public static Outcome Call(object request) => Call(request, TimeoutMs);
    public static Outcome Call(object request, int timeoutMs)
    {
        var reply = CallData(request, timeoutMs);
        string Text(string key) => reply.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        return new(Text("technique"), Text("mechanism"), Text("effect"));
    }
    public static JsonElement CallData(object request, int timeoutMs = TimeoutMs)
    {
        // Start, Job Object and serialization come before any request is written: their failures consume no input. A
        // WriteLine/Flush error, on the other hand, may follow a partial send: never reclassified.
        var process = BeforeRequest(() => child is { HasExited: false } ? child : Start());
        var requestLine = BeforeRequest(() => EngineJson.Serialize(request));
        string? line;
        try
        {
            process.StandardInput.WriteLine(requestLine);
            process.StandardInput.Flush();
            var read = process.StandardOutput.ReadLineAsync();
            if (!read.Wait(timeoutMs)) { Stop(); throw new InvalidOperationException("COM UI Automation worker timed out; outcome unknown"); }
            line = read.Result;
        }
        catch (IOException error) { Stop(); throw new InvalidOperationException("COM UI Automation worker lost; outcome unknown: " + error.Message); }
        if (line == null) { Stop(); throw new InvalidOperationException("COM UI Automation worker exited; outcome unknown"); }
        using var json = JsonDocument.Parse(line);
        var reply = json.RootElement;
        string Text(string key) => reply.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        if (reply.GetProperty("ok").GetBoolean()) return reply.Clone();
        var message = Text("message");
        var before = reply.TryGetProperty("beforeInput", out var b) && b.ValueKind == JsonValueKind.True;
        throw ReplyError(Text("error"), message, before);
    }
    internal static T BeforeRequest<T>(Func<T> prepare)
    {
        try { return prepare(); }
        catch (Exception error) { throw ReplyError(error.GetType().Name, ComWorker.ErrorText(error), true); }
    }
    // Phase attested by the worker: a failure to get/read the pattern before the call allows another path.
    // A firm refusal and STOP keep their nature. After the call, any failure is terminal, even if it carried an old
    // refusal marker or a preparatory mark from a sub-step.
    internal static Exception ReplyError(string error, string message, bool beforeInput)
    {
        if (error == nameof(EmergencyStopException)) return Stop(message, beforeInput);
        if (!beforeInput) return new InvalidOperationException(message + " (outcome unknown)");
        Exception refusal = error switch
        {
            nameof(GuardRailException) => new GuardRailException(message),
            nameof(ActionRefusedException) => new ActionRefusedException(message),
            _ => new BackgroundNotApplicableException(message),
        };
        refusal.Data["beforeInput"] = true;
        return refusal;
    }
    // Emergency stop of the COM process, with its "before any pattern" mark if it had one (FirstCall reads it).
    static EmergencyStopException Stop(string message, bool beforeInput)
    {
        var error = new EmergencyStopException(message);
        if (beforeInput) error.Data["beforeInput"] = true;
        return error;
    }

    static Process Start()
    {
        Stop();
        var start = new ProcessStartInfo(Program.HelperExecutable is { Length: > 0 } helper ? helper : throw new InvalidOperationException("Helper path unavailable"), "--com-worker")
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
            StandardOutputEncoding = new UTF8Encoding(false), StandardInputEncoding = new UTF8Encoding(false), StandardErrorEncoding = new UTF8Encoding(false),
        };
        var jobHandle = Job();
        child = Process.Start(start) ?? throw new BackgroundNotApplicableException("COM UI Automation worker did not start");
        // Before any request: a child not bound to the helper could outlive it. Nothing has been sent.
        if (!AssignProcessToJobObject(jobHandle, child.Handle))
        {
            var error = Marshal.GetLastWin32Error();
            Stop();
            throw new BackgroundNotApplicableException($"COM worker could not be bound to the helper (Job Object, error {error}); nothing was sent");
        }
        child.ErrorDataReceived += (_, _) => { }; // drains stderr without keeping it
        child.BeginErrorReadLine();
        return child;
    }
    static void Stop()
    {
        var current = child; child = null;
        try { if (current is { HasExited: false }) current.Kill(); } catch (InvalidOperationException) { }
        current?.Dispose();
    }
}
