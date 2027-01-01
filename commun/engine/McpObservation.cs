using System.Text.Json.Nodes;

static partial class McpServer
{
    static void CheckNativeApplication(JsonObject observed, JsonObject current)
    {
        if (Number(observed, "processId") <= 0 || Number(observed, "processId") != Number(current, "processId"))
            throw new ActionRefusedException("Application identity changed since look; nothing sent");
        foreach (var key in new[] { "processStartedUtc", "revision" })
            if (Str(observed, key).Length == 0 || Str(observed, key) != Str(current, key))
                throw new ActionRefusedException("Application identity changed since look; nothing sent");
        foreach (var key in new[] { "processId", "contentProcessId", "contentProcessStartedUtc" })
            if (!JsonNode.DeepEquals(observed[key], current[key]))
                throw new ActionRefusedException("Application identity changed since look; nothing sent");
    }

    // A semantic gesture follows the observed control, not whichever control happens to acquire its name later.
    // Keep the broad guard for batches, routines, keyboard, OCR and pixels: they have no single observed UIA scope.
    static JsonObject? BindObservedNativeTarget(JsonObject observed, JsonObject current, JsonObject args, JsonArray steps)
    {
        if (Str(args, "operation", "run") != "run" || args["routine"] != null || args["remember"] != null || steps.Count == 0)
            return null;
        var step = steps[0]!.AsObject();
        // Several steps on that one control (a field set, then its Enter) are one gesture on one observed scope (Edge's
        // address bar, WindowsAgentArena rehearsals 16/12/2026: refused 3 to 5 times in a row, « Interface structure
        // changed », while its new tab page rewrote other parts of itself). Each later step names the same control and is
        // a gesture or its key; a batch over several controls keeps the broad guard.
        if (steps.Count > 1)
        {
            var named = step["selector"] as JsonObject ?? step["focus"] as JsonObject;
            // A wait sends nothing (it only reads its expect): it may close such a batch, with or without a target.
            bool SameControl(JsonNode? n)
            {
                if (n is not JsonObject later) return false;
                var laterTarget = later["selector"] as JsonObject ?? later["focus"] as JsonObject;
                if (Str(later, "kind") == "wait" && laterTarget == null) return true;
                return Str(later, "kind") is "click" or "setValue" or "typeText" or "select" or "secondary" or "key" or "wait" &&
                    !new[] { "point", "x", "y", "from", "to", "screenshotId", "ocrTarget" }.Any(later.ContainsKey) && !Bool(later, "placeOnly") &&
                    JsonNode.DeepEquals(laterTarget, named);
            }
            if (named == null || !steps.Skip(1).All(SameControl)) return null;
        }
        if (Str(step, "kind") is not ("click" or "setValue" or "typeText" or "select" or "secondary" or "scroll" or "hover" or "focus") ||
            new[] { "point", "x", "y", "from", "to", "screenshotId", "ocrTarget" }.Any(step.ContainsKey) || Bool(step, "placeOnly")) return null;
        var selector = step["selector"] as JsonObject ?? step["focus"] as JsonObject;
        if (selector == null) return null;
        if (step["observedIdentity"] == null && FindNative(observed, selector).Count == 0)
        {
            if (FindNative(current, selector).Count != 0)
                throw new ActionRefusedException("The target was not present in the look; observe again before input");
            return null; // unchanged virtualized lists retain their guarded materialization path
        }
        var target = StepTarget(observed, step, selector);
        if (Bool(target, "ocr") || target["runtimeId"] is not JsonArray { Count: > 0 }) return null;
        var ancestors = target["ancestors"] as JsonArray;
        if (ancestors == null || ancestors.Count == 0 || ancestors.Any(i => Elements(observed).OfType<JsonObject>()
            .Single(e => Number(e, "index", -1) == i!.GetValue<int>())["runtimeId"] is not JsonArray { Count: > 0 })) return null;
        if (step["observedIdentity"] == null) UniqueNative(current, selector); // named targets must remain unambiguous
        step["observedIdentity"] ??= ElementIdentity(observed, target);
        foreach (var later in steps.Skip(1).OfType<JsonObject>().Where(l => (l["selector"] ?? l["focus"]) != null)) later["observedIdentity"] ??= step["observedIdentity"]!.DeepClone();
        var fresh = StepTarget(current, step, selector);
        if (Bool(fresh, "disabled") || Bool(fresh, "password"))
            throw new ActionRefusedException("The observed target is disabled or protected; no input sent");
        return target;
    }

    static JsonObject? NativeTargetContext(JsonObject snapshot, JsonObject target)
    {
        var elements = Elements(snapshot).OfType<JsonObject>().ToDictionary(e => Number(e, "index", -1));
        foreach (var index in (target["ancestors"] as JsonArray ?? new()).Reverse())
        {
            var ancestor = elements[index!.GetValue<int>()];
            if (Str(ancestor, "role") is "group" or "pane" or "region" or "toolbar" or "list" or "tree" or "table" or "menu" or "tabpanel" or "document" or "window" &&
                HasStableSelector(ancestor)) return ancestor;
        }
        return null;
    }

    // With the gesture's target given: its own value (the batch may just have set it) and the text of the context's live
    // labels and images (a running timer, a counter, a carousel caption) do not count; the commands, fields, selection,
    // check and expand states around it still do.
    internal static string NativeContextDigest(JsonObject snapshot, JsonObject context, JsonObject? gestureTarget = null)
    {
        var index = Number(context, "index", -1);
        var nodes = new JsonArray();
        // A scroll bar and its buttons are no part of what the gesture means: bringing an item of a Win32 list into view adds
        // « Page up » to its scroll bar, and the click that followed was refused, the list only scrolled. The bar the gesture
        // aims at, or whose button it aims at, stays part of it.
        var aimed = new[] { context, gestureTarget }.OfType<JsonObject>().SelectMany(e => (e["ancestors"] as JsonArray ?? new()).Select(i => i!.GetValue<int>()).Append((int)Number(e, "index", -1))).ToHashSet();
        var bars = Elements(snapshot).OfType<JsonObject>().Where(e => Str(e, "role") == "scrollbar").Select(e => (int)Number(e, "index", -1)).Where(i => !aimed.Contains(i)).ToHashSet();
        foreach (var element in Elements(snapshot).OfType<JsonObject>().Where(e => Number(e, "index", -2) == index ||
            (e["ancestors"] as JsonArray ?? new()).Any(i => i!.GetValue<int>() == index)))
        {
            if (bars.Contains((int)Number(element, "index", -2)) || (element["ancestors"] as JsonArray ?? new()).Any(i => bars.Contains(i!.GetValue<int>()))) continue;
            var node = new JsonObject();
            // Geometry, published indexes and focus can change without changing the semantic gesture. Values,
            // selection and local command structure belong to its context and must still agree with the look.
            foreach (var key in new[] { "depth", "role", "name", "automationId", "value", "valueTruncated", "checked", "selected", "expanded", "disabled", "password" })
            {
                var live = gestureTarget != null && (Number(element, "index", -2) == Number(gestureTarget, "index", -3) && key is "value" or "valueTruncated" ||
                    Str(element, "role") is "text" or "image" && key is "name" or "value" or "valueTruncated");
                if (!live) node[key] = element[key]?.DeepClone();
            }
            nodes.Add(EngineJson.Node(node));
        }
        return Routines.Digest(nodes.ToJsonString(JsonOut));
    }

    static string NativeWindowContext(JsonObject snapshot)
    {
        var windows = new JsonArray(Elements(snapshot).OfType<JsonObject>().Where(e => Str(e, "role") is "window" or "dialog").Select(e =>
        {
            var node = StableIdentityPart(snapshot, e); node["disabled"] = e["disabled"]?.DeepClone(); return (JsonNode)node;
        }).ToArray());
        return Routines.Digest(windows.ToJsonString(JsonOut));
    }

    static bool ValidateNativeTargetContext(JsonObject observed, JsonObject current, JsonObject args, JsonArray steps)
    {
        CheckNativeApplication(observed, current);
        var target = BindObservedNativeTarget(observed, current, args, steps);
        if (target != null && NativeTargetContext(observed, target) is { } context &&
            (Str(context, "role") != "window" || context["ancestors"] is JsonArray { Count: > 0 }))
        {
            var step = steps[0]!.AsObject();
            var selector = step["selector"] as JsonObject ?? step["focus"]!.AsObject();
            var freshTarget = StepTarget(current, step, selector);
            var freshContext = NativeTargetContext(current, freshTarget);
            var ancestors = (target["ancestors"] as JsonArray ?? new()).Select(i => Elements(observed).OfType<JsonObject>().Single(e => Number(e, "index", -1) == i!.GetValue<int>())).ToList();
            var freshAncestors = (freshTarget["ancestors"] as JsonArray ?? new()).Select(i => Elements(current).OfType<JsonObject>().Single(e => Number(e, "index", -1) == i!.GetValue<int>())).ToList();
            // The context must agree with the look except for its live text: a label or image of the same container (Clock's
            // running timer, a counter, a carousel caption) or the field the batch itself just set changed while the agent
            // thought, and every act was refused (full runs of 16-17/12/2026: Clock 02F1 refused from step 2 to 12). The
            // target is still bound to its identity (StepTarget), its container to its own, the commands, fields and states
            // around it to the look's, and the window's dialogs too.
            if (freshContext != null && JsonNode.DeepEquals(StableIdentityPart(observed, context), StableIdentityPart(current, freshContext)) &&
                NativeContextDigest(observed, context, target) == NativeContextDigest(current, freshContext, freshTarget) &&
                NativeWindowContext(observed) == NativeWindowContext(current) &&
                ancestors.Zip(freshAncestors).All(pair => Bool(pair.First, "disabled") == Bool(pair.Second, "disabled") && Bool(pair.First, "password") == Bool(pair.Second, "password"))) return true;
            throw new ActionRefusedException("The observed target/context changed since look; no input sent");
        }
        // A classic control right under the window (a Windows Open dialog: « Nom du fichier », « Ouvrir ») has no local
        // context, but its own window handle: no other control can take its place. It is checked on its own subtree and the
        // window's dialogs, not on every element of the window (05/11: the file list refreshed, « Interface structure
        // changed », and the typing was refused). A control without its own handle keeps the whole-window guard.
        if (target != null && NativeTargetContext(observed, target) is { } root && Str(root, "role") == "window" && root["ancestors"] is not JsonArray { Count: > 0 } &&
            OwnWindowHandle(observed, target, root))
        {
            var step = steps[0]!.AsObject();
            var freshTarget = StepTarget(current, step, step["selector"] as JsonObject ?? step["focus"]!.AsObject());
            if (NativeContextDigest(observed, target) == NativeContextDigest(current, freshTarget) && NativeWindowContext(observed) == NativeWindowContext(current) &&
                Bool(freshTarget, "disabled") == Bool(target, "disabled")) return true;
            throw new ActionRefusedException("The observed target changed since look; no input sent");
        }
        return false;
    }

    // A batch whose every step names a classic control with a handle of its own, unchanged since the look (the Open
    // dialog: type the file name, then « Ouvrir »): its window's other parts may change (the file list refreshes) without
    // refusing the batch; each step still resolves and guards its own target before input. Any step without a named
    // target, or on a control without its own handle, keeps the whole-window guard.
    static bool EveryStepOnItsOwnHandle(JsonObject observed, JsonObject current, JsonObject args, JsonArray steps)
    {
        if (Str(args, "operation", "run") != "run" || args["routine"] != null || args["remember"] != null || steps.Count == 0) return false;
        if (NativeWindowContext(observed) != NativeWindowContext(current)) return false;
        var root = Elements(observed).OfType<JsonObject>().FirstOrDefault(e => e["ancestors"] is not JsonArray { Count: > 0 });
        if (root == null) return false;
        foreach (var node in steps)
        {
            if (node is not JsonObject step || (step["selector"] as JsonObject ?? step["focus"] as JsonObject) is not { } selector) return false;
            if (new[] { "point", "x", "y", "screenshotId", "ocrTarget" }.Any(step.ContainsKey)) return false;
            JsonObject before, after;
            try { before = UniqueNative(observed, selector); after = UniqueNative(current, selector); }
            catch (ActionRefusedException) { return false; }
            if (!OwnWindowHandle(observed, before, root) || !JsonNode.DeepEquals(ElementIdentity(observed, before), ElementIdentity(current, after)) ||
                NativeContextDigest(observed, before) != NativeContextDigest(current, after) || Bool(after, "disabled")) return false;
        }
        return true;
    }

    // The control (or, for a field synthesized under a classic combo box, that combo box) has a window handle of its own,
    // which no other element of the observation shares.
    static bool OwnWindowHandle(JsonObject snapshot, JsonObject target, JsonObject root)
    {
        var holder = target["runtimeId"] is JsonArray { Count: 4 } id && id[0]!.GetValue<int>() == -1 && (target["ancestors"] as JsonArray) is { Count: > 0 } chain
            ? Elements(snapshot).OfType<JsonObject>().FirstOrDefault(e => Number(e, "index", -1) == chain[^1]!.GetValue<int>()) ?? target : target;
        var handle = Number(holder, "nativeWindow");
        return handle != 0 && handle != Number(root, "nativeWindow") && Elements(snapshot).OfType<JsonObject>().Count(e => Number(e, "nativeWindow") == handle) == 1;
    }

    internal static bool ValidateNativeObservation(JsonObject observed, JsonObject current, JsonObject args, JsonArray steps)
    {
        if (ValidateNativeTargetContext(observed, current, args, steps)) return true;
        if (StructureNative(observed) == StructureNative(current)) return false;
        if (EveryStepOnItsOwnHandle(observed, current, args, steps)) return false;
        if (EveryStepResolvesAgain(observed, current, args, steps) || OnlyWaits(args, steps)) return false;
        throw new ActionRefusedException("Interface structure changed in the observed target/context; observe again before input");
    }

    // The window changed somewhere since the look (a live region, a list that refreshed), but every step of the batch still
    // finds what it means: a target bound to its identity is found again with it, a named target is found once and is the
    // element the look showed under that name, a key or a text without target goes to the keyboard focus (read again
    // before input), a point comes from the latest image (its own guard). The window's dialogs must
    // be the look's. Full runs of 16-17/12/2026: « Interface structure changed » refused acts in some thirty tasks while
    // the agent thought (Edge, Chrome, Calc, Writer, VLC), each refusal costing one of the 15 steps.
    static bool EveryStepResolvesAgain(JsonObject observed, JsonObject current, JsonObject args, JsonArray steps)
    {
        if (Str(args, "operation", "run") != "run" || args["routine"] != null || args["remember"] != null || steps.Count == 0) return false;
        if (NativeWindowContext(observed) != NativeWindowContext(current)) return false;
        foreach (var node in steps)
        {
            // Only targets bound to the runtime identity the look showed ([N] of the look): a key, a point or a name alone
            // keeps the whole-window guard (the focus or the place may have moved with the change).
            if (node is not JsonObject step || step["observedIdentity"] == null || step["ocrTarget"] != null || Bool(step, "indexAsPoint") || Bool(step, "placeOnly") ||
                (step["selector"] as JsonObject ?? step["focus"] as JsonObject) is not { } selector) return false;
            try
            {
                var fresh = StepTarget(current, step, selector);
                if (Bool(fresh, "disabled") || Bool(fresh, "password")) return false;
            }
            catch (ActionRefusedException) { return false; }
        }
        return true;
    }

    // A wait sends nothing and is there for the window to change. A batch that also holds a gesture keeps the whole guard: the
    // window may change again during the wait, and nothing would compare the gesture's context with the look.
    static bool OnlyWaits(JsonObject args, JsonArray steps) =>
        Str(args, "operation", "run") == "run" && args["routine"] == null && args["remember"] == null && steps.Count > 0 && steps.All(s => s is JsonObject step && Str(step, "kind") == "wait");
}
