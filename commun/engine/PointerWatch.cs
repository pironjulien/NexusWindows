using System.Text.Json.Nodes;

// The user's real mouse pointer around a background step (WindowsAgentArena rehearsal of 26/12/2026: Paint moved it by up to
// 869 pixels while it handled posted arrow keys, and no answer said so). No background technique moves it: when it moved
// although nobody and nothing gave any input, a program placed it itself (SetCursorPos), and the step says so. The user may
// be moving his mouse at that very moment, so any doubt means silence: input of any kind since shortly before the step (his
// mouse, touchpad, touch screen or keyboard, another agent's injected input), a pointer that cannot be read (locked screen,
// another desktop). And the pointer is never put back: the place it left may no longer be where the user wants it.
static class PointerWatch
{
    // LastInput: Windows' tick of the last input of the session, whatever its device, injected input included; SetCursorPos
    // is no input. Physical: the presence guard's own stamp of the user's last input, null when it is not known.
    internal readonly record struct Reading(bool Known, int X, int Y, uint LastInput, long IdleMs, long? Physical);
    // Quiet before the step: the tick of the last input has the system timer's grain (about 16 ms) and the presence guard
    // reports one input per 100 ms at most, so an input just before the step could hide one just after its start.
    internal const int QuietBeforeMs = 250;
    // An input whose tick was not recorded yet when the pointer was read shows after that rest.
    internal const int ConfirmMs = 150;
    internal const string Moved = "The user's real mouse pointer moved during this step although nothing touched the mouse or the keyboard: " +
        "the application very likely moved it itself. It was not put back; do not repeat this gesture in the background";

    // Test seam: the act loop reads the pointer through it.
    internal static Func<Reading> Reader { get; set; } = Read;
    static Reading Read()
    {
        var known = Win32.GetCursorPos(out var at);
        var info = new Win32.LastInputInfo { Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Win32.LastInputInfo>() };
        known &= Win32.GetLastInputInfo(ref info);
        return new(known, at.X, at.Y, info.Time, unchecked((uint)Environment.TickCount - info.Time), NativeMcpGuard.PhysicalInputStamp);
    }

    internal static bool MovedWithoutInput(Reading before, Reading after) =>
        before.Known && after.Known && (before.X != after.X || before.Y != after.Y) && NoInputBetween(before, after);
    static bool NoInputBetween(Reading before, Reading after) =>
        before.IdleMs >= QuietBeforeMs && before.LastInput == after.LastInput && before.Physical == after.Physical;

    // Adds cursorMoved and its sentence to the report of a step that sent something; its mark stays what the step proved.
    internal static void Report(JsonObject step, JsonObject result, Reading before, Func<Reading> read, Action<int> wait)
    {
        if (step["kind"]?.ToString() == "wait" || result["mark"]?.ToString() is not ("✓" or "~")) return;
        if (!MovedWithoutInput(before, read())) return;
        wait(ConfirmMs);
        if (!NoInputBetween(before, read())) return;
        result["cursorMoved"] = true;
        result["message"] = result["message"]?.ToString() is { Length: > 0 } message ? message.TrimEnd('.') + ". " + Moved : Moved;
    }
}
