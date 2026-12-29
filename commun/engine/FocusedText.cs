using System.Text.Json.Nodes;

// typeText without a field (WindowsAgentArena, 16/12/2026): LibreOffice, VLC and other windows their own toolkit draws
// (VCL, Qt) expose no UI Automation text field, so a type step was refused (« Text input needs a named field ») while
// key steps of single characters reached them in the background. The text now goes the same way the keys go: its
// characters are posted as WM_CHAR to the window that holds the keyboard focus in the named window's thread, after the
// same focus and password checks as a key, in the background. Nothing reads the result back: the step is « ~ sent »,
// or judged by its expect.
static partial class McpServer
{
    internal const string FocusedTextMechanism = "WM_CHAR posted to the window holding the keyboard focus";
    const uint WM_CHAR_FOCUSED = 0x0102;

    // The characters to post: a line break is one Enter (\r), as a keyboard sends it; nothing else is translated.
    internal static IEnumerable<char> FocusedTextUnits(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r') { if (i + 1 < text.Length && text[i + 1] == '\n') i++; yield return '\r'; }
            else if (text[i] == '\n') yield return '\r';
            else yield return text[i];
        }
    }

    // A type that adds to a Qt field: the click on its middle (focusPoint) put the caret under the click, and the text went
    // in the middle of what the field held (lab of 18/12/2026, VLC's « Record directory or filename »: « ...\monday » typed
    // « \clip.mp4 » became « ...\mond\clip.mp4ay »). End first, sent and waited for so that no character is taken as its
    // text; a set erases the field from its end on its own (clearCount).
    // Only a one-line field (role edit, appendAtEnd from McpSession.AsPointOfUnstableControl): End in a combo box would pick
    // its last item, and in a multi-line field it reaches the end of the clicked line only.
    internal static bool AppendsAfterFocusClick(JsonObject step) => step["focusPoint"] is JsonObject && Bool(step, "appendAtEnd") && Number(step, "clearCount") <= 0;
    internal static void PlaceFocusedTextAtEnd(nint hwnd, JsonObject step)
    {
        if (!AppendsAfterFocusClick(step)) return;
        // The focus click was posted: a message sent now would be handled before it, and the click would then put the caret
        // back where it lands. Two sent messages first, each answered only when the thread retrieves its messages again,
        // so that the posted click has been taken before End is sent.
        if (Win32.Send(hwnd, 0x0000 /* WM_NULL */) is null || Win32.Send(hwnd, 0x0000) is null || !Keys.SendPlainKey(hwnd, 0x23 /* VK_END */))
            throw new InvalidOperationException("The field did not answer the End key that puts the text at its end: its click was sent, no text sent; outcome unknown");
    }

    static bool IsTab(string key) => key == "tab" || key.EndsWith("+tab", StringComparison.Ordinal);
    internal static bool PressesTab(JsonObject step) => Str(step, "key").Split(' ').Any(IsTab);
    // The Tab itself was sent, not only the keys before it in the sequence.
    internal static bool SentTab(JsonObject step, JsonObject result)
    {
        var keys = Str(step, "key").Split(' ');
        return (result["keySequence"]?["deliveries"] as JsonArray ?? []).Any(d => Str(d, "delivery") != "not-sent" && IsTab(keys[(int)Number(d, "index")]));
    }

    // A text without a target after a Tab goes to the field that holds the focus when its turn comes: it went on into the
    // field typed before the Tab. Without a field published there, the keyboard focus takes it (PerformFocusedText).
    static JsonObject AimAtFocusedField(SessionState state, JsonObject step, JsonObject snapshot)
    {
        if (!step.Remove("afterTab")) return snapshot;
        var left = state.RetainedFocus;
        JsonObject? field;
        for (var clock = System.Diagnostics.Stopwatch.StartNew(); ; snapshot = InspectNative(state))
        {
            var focus = ReadKeyFocus(state, snapshot, new JsonObject { ["kind"] = "key" }, requireReady: true, devtools: false);
            field = FocusedField(snapshot, focus);
            // A posted Tab may not be handled yet; in an editor that keeps it, the focus stays where it was.
            if (clock.ElapsedMilliseconds >= 300 || field == null || left == null || !(FindNative(snapshot, left) is { Count: 1 } one && ReferenceEquals(one[0], field))) break;
            EmergencyStop.ThrowIfStopped(); Thread.Sleep(50);
        }
        if (field == null || UnstableRuntimeIds((nint)state.BoundWindow!.Value.Id)) return snapshot;
        step.Remove("focusedText");
        step["focus"] = SelectorOf(field); step["observedIdentity"] = ElementIdentity(snapshot, field);
        if (step["expect"] == null && HasStableSelector(field))
        {
            step["expect"] = new JsonObject { ["selector"] = SelectorOf(field), ["field"] = "value", ["equals"] = Str(step, "text") };
            if (!Bool(step, "replace")) step["appends"] = true;
        }
        return snapshot;
    }
    // The text field of a keyboard focus read by ReadKeyFocus: the element that reports it, else the one whose window holds it.
    internal static JsonObject? FocusedField(JsonObject snapshot, JsonObject focus)
    {
        var elements = Elements(snapshot).OfType<JsonObject>().Where(e => !Bool(e, "ocr") && e["runtimeId"] is JsonArray { Count: > 0 }).ToList();
        var holder = focus["element"] is JsonObject element ? elements.Where(e => JsonNode.DeepEquals(e["runtimeId"], element["runtimeId"])).ToList()
            : Bool(focus, "assumed") || Number(focus, "nativeWindow") == 0 ? [] : elements.Where(e => Number(e, "nativeWindow") == Number(focus, "nativeWindow")).ToList();
        return holder is [var one] && Str(one, "role") is "edit" or "document" or "combobox" ? one : null;
    }

    static JsonObject PerformFocusedText(SessionState state, JsonObject step, JsonObject snapshot)
    {
        // A field of a Qt window (McpSession.AsPointOfUnstableControl): its click first, so that it holds the focus.
        if (step["focusPoint"] is JsonObject point)
            PerformNative(state, new JsonObject { ["kind"] = "click", ["x"] = point["x"]!.DeepClone(), ["y"] = point["y"]!.DeepClone(), ["placeOnly"] = true, ["indexAsPoint"] = true }, snapshot, physicalAllowed: false);
        var focus = ReadKeyFocus(state, snapshot, new JsonObject { ["kind"] = "key" }, requireReady: true, devtools: false);
        if (focus["nativeWindow"] is not JsonValue native) throw new ActionRefusedException("The keyboard focus cannot be verified in the named window; no text sent");
        if (!Bool(focus, "assumed")) step["focusWindow"] = native.DeepClone();
        JudgeReceivers(step, snapshot, null, state.RetainedFocus, () => ReadDrawnText(state, step, snapshot, null)); // Receivers.cs
        CheckGesture(state, step, snapshot, null);
        var hwnd = (nint)native.GetValue<long>();
        var sent = 0;
        Program.InputStarted = true;
        PlaceFocusedTextAtEnd(hwnd, step);
        // A set replaces the field's content: End, then one Backspace per character the field held (keys without modifier:
        // a posted Ctrl+A did not select in Qt, lab of 17/12/2026, the text went in the middle of the old one).
        if (Number(step, "clearCount") is var clear and > 0)
        {
            Keys.PostPlainKey(hwnd, 0x23 /* VK_END */);
            for (var i = 0; i < clear; i++) { EmergencyStop.ThrowIfStopped(); Keys.PostPlainKey(hwnd, 0x08 /* VK_BACK */); }
            // Characters wait until the field is read empty: a key down takes the next character of the queue as its own
            // (Qt peeks WM_CHAR after each WM_KEYDOWN), so text posted behind the Backspaces was swallowed by them.
            if (step["expect"]?["selector"] is JsonObject field)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < 3000)
                {
                    EmergencyStop.ThrowIfStopped();
                    var found = FindNative(InspectNative(state), field);
                    if (found.Count == 1 && ChromiumInput.WithoutPlaceholder(Str(found[0], "value"), Str(found[0], "name")).Length == 0) break;
                    Thread.Sleep(60);
                }
            }
        }
        foreach (var unit in FocusedTextUnits(Str(step, "text")))
        {
            EmergencyStop.ThrowIfStopped();
            Win32.Post(hwnd, WM_CHAR_FOCUSED, unit, 1);
            sent++;
        }
        var outcome = new JsonObject
        {
            ["ok"] = true, ["effect"] = "sent", ["technique"] = "background:messages",
            ["mechanism"] = FocusedTextMechanism, ["units"] = sent,
        };
        return ProveNative(state, step, snapshot, outcome);
    }
}
