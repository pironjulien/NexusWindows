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

    // A browser page that only a read in front makes readable (ChromiumReveal.cs, the user's decision of 14/12/2026):
    // never done without asking. In Chrome without NexusBrowser the sentence offers both ways; NexusBrowser drives Chrome
    // only, so for Edge it offers the read in front alone.
    internal static string Browser(bool offerNexusBrowser, CultureInfo? culture = null) => (French(culture), offerNexusBrowser) switch
    {
        (true, true) => "Je ne peux pas lire cette page sans mettre le navigateur devant : installe NexusBrowser, ou laisse-moi mettre la fenêtre devant un instant. Pour la mettre devant, réponds oui, puis ne touche à rien jusqu'à ce que je te la rende.",
        (true, false) => "Je ne peux pas lire cette page sans mettre le navigateur devant : tu me laisses mettre la fenêtre devant un instant ? Réponds oui, puis ne touche à rien jusqu'à ce que je te la rende.",
        (false, true) => "I can't read this page without bringing the browser in front: install NexusBrowser, or let me bring the window in front for a moment. To bring it in front, say yes, then don't touch anything until I give it back.",
        _ => "I can't read this page without bringing the browser in front: can you let me bring the window in front for a moment? Say yes, then don't touch anything until I give it back.",
    };

    internal const string BrowserThen = "Only after the user's yes: look at this window again with foreground:true (the engine waits for their hands to be off, brings the browser in front for one read, 600 ms at most, and gives their window back; the page then stays readable in the background). Without a yes, stop: never retry otherwise.";

    internal static JsonObject BrowserNode(bool offerNexusBrowser, CultureInfo? culture = null) => new() { ["ask"] = Browser(offerNexusBrowser, culture), ["then"] = BrowserThen };
}
