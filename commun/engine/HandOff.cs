using System.Globalization;
using System.Text.Json.Nodes;

// The standard hand-off (13/12/2026): when no background route exists for a step (ForegroundNeededException, nothing
// sent), the engine gives the AI ONE fixed sentence to relay to the user, in the Windows display language, and the
// way to go on once the user says yes: the same step with foreground:true, which waits for the user's hands to be off
// (NativeMcpGuard.WaitForPause, up to 8 s for 1.6 s without physical input), takes the shared foreground token, acts
// with the real mouse or keyboard and gives the foreground back. Last resort only: the result carries it solely when
// every background technique was refused before any input.
static class HandOff
{
    internal static bool French(CultureInfo? culture = null) => (culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "fr";

    // The sentence the AI relays word for word. Never a person's name (public product).
    internal static string Ask(CultureInfo? culture = null) => French(culture)
        ? "Je n'y arrive pas sans la souris : tu me laisses le PC 10 secondes ? Réponds oui, puis ne touche plus à rien jusqu'à ce que je te le rende."
        : "I can't do this without the mouse: can you leave me the PC for 10 seconds? Say yes, then don't touch anything until I give it back.";

    internal const string Then = "Only after the user's yes: repeat the refused step(s) with foreground:true (the engine waits for their hands to be off, then uses the real mouse/keyboard under the shared foreground token and gives the foreground back). Without a yes, stop: never retry otherwise.";

    internal static JsonObject Node(CultureInfo? culture = null) => new() { ["ask"] = Ask(culture), ["then"] = Then };
}
