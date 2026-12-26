using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// What using a control does, from its label AND its kind: a button named « Send » sends, a mail row « Please send me the
// file » or a file « call notes.docx » only opens. And what a plain yes answers: « Yes » under « Send this message to
// everyone? » sends. Rules of NexusBrowser 2.45.1, for desktop windows (recheck of 22/12/2026).
static class GestureLabels
{
    const RegexOptions Options = RegexOptions.CultureInvariant;
    // Command: a button or a menu item, a word anywhere in its label counts. Link: a link, a text, a group; its label must be a
    // command. Title: a row, a file, a tab; the command and nothing else. Choice: a box or a radio button. Field: never.
    // A slider is a command too: « Slide to pay » pays once moved (26/12/2026), and « Volume » says nothing outward.
    // Line: a line of text read by OCR, a command whose neighbour may be on the same line. Drawn: the text drawn where a
    // gesture lands (PointText.cs), a button unless it reads as a sentence.
    internal enum Kind { Command, Line, Drawn, Link, Title, Choice, Field }
    internal static Kind KindOf(JsonObject element)
    {
        if (element["drawn"] != null) return Kind.Drawn;
        if (element["ocr"] is JsonValue ocr && ocr.TryGetValue<bool>(out var read) && read) return Kind.Line;
        return (element["role"]?.ToString() ?? "") switch
        {
            "" or "button" or "splitbutton" or "menuitem" or "slider" => Kind.Command,
            "checkbox" or "radio" => Kind.Choice,
            "window" or "titlebar" or "edit" or "document" or "combobox" or "spinner" or "scrollbar" => Kind.Field,
            var role => GardeFous.IsTitleRole(role) ? Kind.Title : Kind.Link,
        };
    }

    // What a slider « Slide to confirm » does at its end, judged like the button « confirm »; empty for any other label.
    static readonly Regex SlideTo = new("^(slide|swipe|drag|(faites )?(glisser|glissez|balayer|balayez)) (right |left |the slider |it |a droite |vers la droite |le curseur )?(to|pour) ", Options);
    internal static string SlidesTo(string label) => GardeFous.Plain(label) is var flat && SlideTo.Match(flat) is { Success: true } start ? flat[start.Length..] : "";

    internal static string Outward(string label, Kind kind, string title) => Judge(label, kind, title, confirm: false);
    internal static string Confirm(string label, Kind kind, string title) => Judge(label, kind, title, confirm: true);
    static string Judge(string label, Kind kind, string title, bool confirm) => kind switch
    {
        Kind.Field => "",
        Kind.Command => confirm ? GardeFous.ConfirmWord(label, title) : GardeFous.OutwardWord(label, title),
        Kind.Line => confirm ? GardeFous.ConfirmWord(label, title, ocr: true) : GardeFous.OutwardWord(label, title, ocr: true),
        Kind.Drawn => Judge(label, Kind.Line, title, confirm) is { Length: > 0 } word && !(ReadsAsTitle(label) && !StartsWithWord(label, word)) ? word : "",
        Kind.Choice => ActsAtOnce(label, confirm),
        Kind.Title => WholeCommand(label, true, confirm),
        _ => WholeCommand(label, false, confirm) is { Length: > 0 } word ? word : ReadsAsTitle(label) ? "" : LinkWord(label, confirm) is { Length: > 0 } any ? any : InWindow(label, title, confirm),
    };
    // A link is often a button (« Vérifier et payer », « Buy for $4.99 »): a word anywhere in it counts as on a button, unless the
    // label reads as the title of a page (« How to buy a car », « Purchase history ») or only quotes a price.
    static readonly Regex TitleStart = new(@"^(how|why|what|when|where|who|which|comment|pourquoi|quand|quel(le)?s?|ou|qui|guide|tips|faq|help|aide|about|a propos|your|votre|vos)\b", Options);
    static readonly Regex TitleNoun = new(@"\b(call|appel|purchase|buy|payment|paiement|publish|send|uninstall|checkout|virement)( and sell)? ?(history|historique|informations?|infos?|cent(er|re)|instructions|polic(y|ies)|guide|tips|settings|options|preferences|parametres|methods?|status|details|terms|conditions|help|quality|logs?|of duty)?$", Options);
    static readonly Regex SendsWhat = new(@"^(send|submit)\b(?! (settings|options|preferences|history)$)", Options); // « Send payment details »
    static bool ReadsAsTitle(string label)
    {
        var flat = GardeFous.Plain(label);
        return flat.Count(c => c == ' ') >= 8 || TitleStart.IsMatch(flat) || !SendsWhat.IsMatch(flat) && TitleNoun.Match(flat) is { Success: true } noun && (noun.Groups[2].Length > 0 || noun.Groups[3].Length > 0);
    }
    // « Pay 49.99 now and start your subscription for one year » is a button whatever its length.
    static bool StartsWithWord(string label, string word) => GardeFous.Plain(label).StartsWith(word.Split(" (")[0], StringComparison.Ordinal);
    static string LinkWord(string label, bool confirm)
    {
        var flat = GardeFous.Plain(label);
        foreach (var words in GardeFous.Words(confirm))
            if (GardeFous.Undenied(label, flat, words).Length > 0 && words.Matches(flat).FirstOrDefault(m => !char.IsDigit(m.Value[0]) && !char.IsDigit(m.Value[^1]) && !Priced.IsMatch(m.Value)) is { } word) return word.Value;
        return "";
    }
    static readonly Regex Priced = new("^(\\d.*|(eur|usd|gbp|jpy|chf) .*)$", Options);
    // A link « Valider » or « Valider l'opération » in a window about a payment: a label that starts with the verb of that window
    // (what it confirms besides a payment, an address or a choice, is left out by GardeFous). In a window that formats or
    // resets, the verb alone.
    // The header link of a help centre, a notice acknowledged.
    static readonly Regex OpensForm = new("^((submit|soumettre) (an?|une?) (support )?(request|ticket|case|review|claim|issue|idea|demande|avis|reclamation)|ok (j ai )?compris)$", Options);
    static string InWindow(string label, string title, bool confirm)
    {
        var flat = Regex.Replace(GardeFous.Plain(label), " (now|maintenant)$", "", Options);
        return (confirm ? GardeFous.ConfirmWord(label, title) : GardeFous.OutwardWord(label, title)) is { Length: > 0 } word && (word.StartsWith(flat + " (", StringComparison.Ordinal) ||
            !confirm && !OpensForm.IsMatch(flat) && word.EndsWith(" window)", StringComparison.Ordinal) && flat.StartsWith(word[..word.IndexOf(" (", StringComparison.Ordinal)] + " ", StringComparison.Ordinal)) ? word : "";
    }

    // A box ticked or a switch flipped changes a setting (« Envoyer des demandes « Ne pas me suivre » »), unless its whole label is
    // an outward command, which it then carries out at once (« Publish », « Subscribe », « Rendre public »).
    internal static string ActsAtOnce(string label, bool confirm = false)
    {
        var flat = Regex.Replace(GardeFous.Plain(label), " (now|maintenant)$", "", Options);
        // A means of payment or a price is a choice (« Virement », « 4,99 € »).
        if (flat.Length == 0 || char.IsDigit(flat[0]) || char.IsDigit(flat[^1]) || Means.IsMatch(flat)) return "";
        return GardeFous.Words(confirm).FirstOrDefault(r => r.Match(flat) is { Success: true } m && m.Length == flat.Length) != null ? flat : "";
    }

    static readonly Regex Means = new("^(payment|paiement|virement|checkout|purchase|(bank |wire )?transfer)$", Options);

    // What a whole command may put before its verb, and after it; anything else makes a title (« How to buy a car »).
    static readonly Regex Start = new(@"^((yes|oui|ok|please|confirm\w*|valid(er|ez)|finali\w+|complete|finish|secure|express|quick|1|one|click|proceed|continue|continuer|go|pass(er|ez)|all(er|ez)|make|start|begin|commenc(er|ez)|demarr(er|ez)|faire|lancer|nouveau|new|an?|une?|" +
        @"submit|save|enregistrer|and|et|then|puis|to|au|the|la|le|l|my|your|mon|ma|votre|de) )*$", Options);
    const string Now = "now|today|online|here|again|later|maintenant|plus tard|en ligne|ici|ahora|agora|ora|jetzt|nu";
    static readonly Regex End = new($@"^( ({Now}|all|tout|tous|it|them|us|ctrl|alt|enter|entree|anyway|quand meme|permanently|definitivement|(and|et) (archive\w*|archiver|close|fermer)|\d+|eur|usd|gbp|(my|your|our|the|this|that|mon|ma|mes|votre|vos|notre|le|la|les|l|ce|cet|cette)( \w+){{1,2}}|(to|with|by|via|a|au|avec|par)( \w+){{1,2}}|" +
        @"(an? |une? )?(messages?|e ?mails?|mails?|orders?|commandes?|payments?|paiements?|requests?|demandes?|comments?|commentaires?|repl(y|ies)|reponses?|posts?|articles?|invoices?|factures?|feedback|avis|money|argent)))*$", Options);
    static readonly Regex Publishing = new("^((git|github) )?publish (branch|to github( (public|private) repository.*)?)$", Options);
    static readonly Regex Noun = new("^(payment|paiement|virement|(bank |wire )transfer|checkout|purchase|call)$", Options);
    static readonly Regex NounEnd = new($"^( ({Now}))*$", Options);
    static readonly Regex FileName = new(@"\.\w{1,5}$", Options);
    static string WholeCommand(string label, bool title, bool confirm)
    {
        if (title && FileName.IsMatch(label.Trim())) return "";
        var flat = GardeFous.Plain(label);
        // Rows of VS Code's command list, which create the repository and push the code.
        if (title && Publishing.IsMatch(flat)) return "publish";
        if (flat.Count(c => c == ' ') >= 8) return "";
        foreach (var words in GardeFous.Words(confirm))
            foreach (Match m in words.Matches(flat))
            {
                if (char.IsDigit(m.Value[0]) || char.IsDigit(m.Value[^1])) continue; // a price alone
                if (title ? m.Index > 0 : !Start.IsMatch(flat[..m.Index])) continue;
                var noun = Noun.IsMatch(m.Value);
                if (!title && m.Value.StartsWith("call", StringComparison.Ordinal) | m.Value.StartsWith("appel", StringComparison.Ordinal) && Regex.IsMatch(flat[(m.Index + m.Length)..], @"^( \d+)+$", Options)) return m.Value; // « Call 555-0100 »
                if (title && noun && m.Value != "call") continue; // a cell or a folder « Paiement »
                if ((noun ? NounEnd : End).IsMatch(flat[(m.Index + m.Length)..])) return m.Value;
            }
        return GardeFous.ScriptWord(label, confirm) is { Length: > 0 } other && GardeFous.Script(label).Length <= other.Length + 4 ? other : "";
    }

    // A field whose Enter sends what it holds, with no button to say so (Discord's « Message #general »).
    static readonly Regex MessageField = new(@"^\s*(message\s*[#@]|(envoy(er|ez)|send) ((un|une|an?|your|votre) )?(\w+ )?(message|sms|reply|reponse)\b|(ecrire|ecrivez|saisir|saisissez|taper|tapez|entrer|entrez|type|write|enter) (un|a|your|votre) (nouveau |new )?message\b|reply\s*(\.\.\.|…)\s*$)", Options | RegexOptions.IgnoreCase);
    internal static bool SendsOnEnter(string name) => MessageField.IsMatch(name.Normalize(System.Text.NormalizationForm.FormD).Replace("\u0301", "").Replace("\u0300", ""));

    static readonly Regex Calling = new(@"\b(call|appel(er|ez)?)\b", Options);
    // Outward buttons a plain Enter never presses from elsewhere: a synchronization, a repository's branch, a call.
    static readonly Regex NotByEnter = new(@"^(send receive|envoyer recevoir|publish (branch|changes|repository|to github)|publier (la branche|les modifications|sur github))\b|\b(call|appel(er|ez)?)\b", Options);
    // A field that dials: Enter calls the number typed there.
    static readonly Regex Dials = new(@"\b(number|numero|phone|telephone|dial|composer)\b", Options);
    static readonly Regex PhoneNumber = new(@"^\s*\+?[\d .()/-]{6,}\s*$", Options);
    internal static bool DialsOnEnter(string field, params string[] texts) => Dials.IsMatch(GardeFous.Plain(field)) || texts.Any(t => PhoneNumber.IsMatch(t));
    static readonly Regex Publishes = new(@"^(publish|publier|publiez)\b", Options);
    // « Publish repository » is a toolbar button of GitHub Desktop, and the button of the dialog that publishes, where Enter in a
    // field presses it: told apart by the « Cancel » beside it.
    static readonly Regex PublishesInDialog = new("^publish repository$", Options);
    internal static bool EnterMayPress(string label, bool inEditor, bool dials, bool inDialog) => GardeFous.Plain(label) is var flat && (inDialog && PublishesInDialog.IsMatch(flat) || dials && Calling.IsMatch(flat) || !NotByEnter.IsMatch(flat)) && !(inEditor && Publishes.IsMatch(flat));
    // Classic Outlook's compose window: Enter is a new line or accepts a recipient; only Ctrl+Enter, Alt+S and the button send.
    static readonly Regex ComposeWindow = new(@" - message \((html|plain text|rich text|texte brut|texte enrichi)\)\s*$", Options | RegexOptions.IgnoreCase);
    internal static bool ComposesMail(string title) => ComposeWindow.IsMatch(title);
    // Teams' own shortcuts, which start or accept a call without any button.
    internal static bool Calls(string title, string chord) => Regex.IsMatch(title, @"\bTeams\b", Options) &&
        chord.ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Any(c => c.Replace(" ", "") is "alt+shift+a" or "alt+shift+v" or "ctrl+shift+a" or "ctrl+shift+s" or "shift+alt+a" or "shift+alt+v" or "shift+ctrl+a" or "shift+ctrl+s");

    // ---- The question a plain yes answers ----
    static readonly Regex Approval = new("^(y|yes|yep|ok|okay|sure|i m sure|i am sure|i agree|agree|accept|approve|allow|continue|proceed|confirm|submit|go ahead|do it|o|oui|d accord|je suis (sur|d accord)|continuer|confirmer|valider|poursuivre|accepter|j accepte|je confirme|autoriser|" +
        @"j|ja|fortfahren|weiter|bestatigen|akzeptieren|si|sim|aceptar|aceitar|confirmar|continuar|prosseguir|de acuerdo|conferma\w*|continua|procedi|accetta|bevestigen|doorgaan|akkoord|tak|potwierdz\w*|kontynuuj|evet|tamam|onayla|devam)\b", Options);
    static readonly Regex ApprovalScript = new(@"^(да|так|ок|подтвер|підтвер|продолж|продовж|是|好|确定|確定|确认|確認|继续|繼續|同意|はい|続行|承認|実行|예|네|확인|계속|نعم|موافق|متابعة|تأكيد)", Options);
    static readonly Regex GoesElsewhere = new("^(continue|continuer|poursuivre) (?!(and|et|to (pay|order|send|publish)|anyway|quand meme|now|maintenant)\\b)", Options);
    static readonly Regex Spoken = new(
        @"\b(commenter|partager|repondre|postuler|(to|and|then|now|please|you) (post|comment(?! out)|order|share|reply|forward(?! ports?\b)|bid|donate|refund|book|reserve(?! ((some|the|more|\d+) )*(disk|space|gb|go|mb|mo|tb)\b))|" +
        @"transfer(er|ez)? ((de|l|the|this|your|my|some|all|les|des|le|cet|cette|mon|votre) )*(money|funds?|argent|fonds|amount|somme|montant|solde|balance|call|appel|domain|domaine|ownership|propriete|(?!(\d+ )+(\w+ )?(files?|fichiers?|photos?|images?|videos?|items?|elements?|documents?|dossiers?|folders?|songs?|morceaux|contacts?|messages?|e ?mails?|kb|mb|gb|tb|ko|mo|go)\b)\d+)|place (this|an|the|your|my) order|" +
        @"(confirm(er|ez)?|valid(er|ez)|finalis(er|ez)|proceed with|go ahead with|proceder (a|au)) (la |le |l |ce |cet |cette |votre |ma |mon |your |my |the |this )?(reservation|booking|transfert|transfer|achat|envoi|commande|order|purchase)|" +
        @"regl(er|ez) (la |le |l |votre |ma |cette )?(facture|commande|achat|reservation|montant|solde)|rembours(er|ez)|" +
        @"enviar|publicar|comprar|pagar|compartir|compartilhar|reenviar|encaminhar|donar|doar|llamar|(confirmar|realizar|finalizar) (el |la |o |a |su |tu |seu )?(envio|pedido|compra|pago|pagamento)|" +
        @"inviare|pubblicare|acquistare|comprare|pagare|condividere|inoltrare|chiamare|(ab|ver)?senden|abschicken|veroffentlichen|kaufen|bezahlen|bestellen|uberweisen|weiterleiten|spenden|anrufen|verzenden|versturen|publiceren|kopen|betalen|overmaken|bellen)\b|" +
        @"^(post|share|order|forward(?! ports?\b)|reply|refund|book|reserve(?! ((some|the|\d+) )*(disk|space|gb|go|mb|mo|tb)\b))( (this|the|your|my|it|these|to|all|now|a|an|\d+)\b|$)", Options);
    static readonly Regex Asides = new(@"\b(not|never|t|no longer) be able to (?!undo|cancel)\w.*$|\b(no longer|cannot|can t) (?!undo|cancel|be )\w.*$|\bne pour\w+ (plus|pas) (?!annul|revenir)\w.*$|" +
        @"\b(send|envoyer|senden|enviar) (you |vous )?(des |de )?notifications?$|\b(send|call|text|e ?mail) you\b|(?<!\b\w+ez )\b(vous|te|t) (envoyer|appeler|ecrire|transmettre)\b|\bbefore( (you|we|i|it|they))? \w+|\bavant (de |d |que (vous |nous |je )?)\w+", Options);
    static readonly Regex AsksWhich = new(@"^(((a|de|sur|dans|to|in|on) )?(where|who|whom|whose|which|what|ou|qui|que|quel(le)?s?)|how|why|when|comment|pourquoi|quand)\b", Options);
    static readonly Regex Announces = new(@"^((vous allez|vous etes sur le point|tu vas|(you are|you re) about to|you will|(this|it) will|(ceci|cela|cette action) va|your (card|account) will)\b)( (also|now|then|immediately|immediatement|maintenant|be|have to|need to|de|d))* ?", Options);
    // « This message will be sent to 500 people. Continue? », never « No message... », nor what Windows reports or the user receives.
    static readonly Regex WillBe = new(@"\b(will be|sera|seront) ((also|now|immediately|immediatement|ensuite) )?(sent|published|posted|charged|billed|envoye\w*|publie\w*|debite\w*|preleve\w*)\b", Options);
    static readonly Regex NotOurs = new(@"\b(no|not|never|nothing|aucun\w*|rien|ne|pas|jamais|microsoft|diagnosti\w*|crash\w*|usage|reports?|rapports?|confirmation|codes?|links?|liens?|notifications?|reminders?|rappels?|receipt|recu|you|vous|recycle bin|corbeille|trash)\b", Options);
    // A path or a quoted file name is a file, whatever its words (« C:\Compta\A payer\mars.xlsx »).
    static readonly Regex Files = new(@"\b[A-Za-z]:\\[^?""»”<>|\r\n]*|[""“«][^""”»“«\r\n]*\.\w{1,5}\s*[""”»]", Options);
    static readonly Regex InvertedYou = new(@"\b(confirmez|validez|autorisez|procedez) vous\b", Options);
    static readonly Regex TakesMoney = new(@"\b(charged?|debit\w*|prelev\w*|billed)\b", Options);
    // What is done to a document that only names the word: « Do you want to save the changes you made to payment.docx? ».
    static readonly Regex OnFile = new(@"\b(sav(e|ing)|enregistrer|open|ouvrir|replace|remplacer|overwrite|ecraser|copy|copier|move|deplacer|rename|renommer|delet(e|ing)|supprimer|remove|retirer|close|fermer|discard|keep|conserver|print|imprimer|run|executer|allow|install\w*|update|trust)\b", Options);
    static readonly Regex PageNoun = new("^(call|purchase|payment|paiement|virement|checkout)$", Options);
    static readonly Regex MadeNoun = new(@"^(purchase|call|payment|paiement|virement|checkout)( (now|maintenant|of|de|en|by|par|with|avec|to|a)\b|$)|\b(to|confirm\w*|make|start|submit|complete|proceed( with)?|go ahead with|proceder( a)?|valid(er|ez)|effectu(er|ez)|autoris(er|ez)|authori[sz]e|approve|lanc(er|ez))( (the|this|your|a|le|ce|cet|votre|au|un|l))? (call|purchase|payment|paiement|virement|appel)\b", Options);
    static readonly Regex Consent = new(@"\b(cookies?|traceurs?|trackers?|gdpr|rgpd)\b", Options);

    // The sentence a plain yes answers, when it says send, pay or publish: a question, or the announcement of the action (« Vous
    // allez virer 500 € »). pressed null: a key whose button is unknown, taken for a yes.
    internal static string Question(string? pressed, IEnumerable<string> texts)
    {
        if (pressed != null)
        {
            var flat = GardeFous.Plain(pressed);
            if (!Approval.IsMatch(flat) && !ApprovalScript.IsMatch(GardeFous.Script(pressed)) || GoesElsewhere.IsMatch(flat) || GardeFous.Refuses(pressed)) return "";
        }
        // The end of a very long text holds its question.
        var all = texts.Select(t => t.Length > 2000 ? t[^2000..] : t).ToList();
        foreach (var said in all.Concat(Wrapped(all)).SelectMany(t => Regex.Split(t, @"(?<=[.!?…؟])\s+|(?<=[。！？])\s*|[\r\n]+")).Where(t => t.Trim().Length > 0).Distinct().ToList())
        {
            var sentence = Files.Replace(said, " file ");
            var whole = InvertedYou.Replace(GardeFous.Plain(sentence), "$1"); var question = sentence.TrimEnd('"', '»', ' ', ')', '\u00a0', '\u202f').EndsWith('?') || sentence.Contains('？') || sentence.Contains('؟');
            if (whole.Length > 400 || GardeFous.MovesToBin(sentence) || question && AsksWhich.IsMatch(whole) || Consent.IsMatch(whole) && !SendsFirst.IsMatch(whole)) continue;
            if (!question)
            {
                if (WillBe.IsMatch(whole) && !NotOurs.IsMatch(whole)) return said;
                // « Virement de 500 € vers Paul » then « Confirmer »; « OK » under an offer only closes it.
                if (pressed != null && Confirms.IsMatch(GardeFous.Plain(pressed)) && Payment.IsMatch(whole) && GardeFous.AnyPrice.IsMatch(whole) && !Past.IsMatch(whole)) return said;
                if (Announces.Match(whole) is not { Success: true } start) continue;
                var rest = whole[start.Length..];
                if (TakesMoney.IsMatch(rest) && GardeFous.AnyPrice.IsMatch(rest) || new[] { GardeFous.Words(false)[0], Spoken }.Any(r => r.Match(rest) is { Success: true, Index: 0 } m && !char.IsDigit(m.Value[0]) && m.Length < rest.Length && Asked(m.Value, rest))) return said;
                continue;
            }
            // Clause by clause: « Close and send? » sends, « Quitter sans envoyer ? » does not.
            foreach (var clause in GardeFous.Clauses.Split(Regex.Replace(sentence, @"(?<=\d)[.,](?=\d)", " ")).Select(c => Asides.Replace(InvertedYou.Replace(GardeFous.Plain(c), "$1"), " ")))
            {
                var word = GardeFous.Undenied(clause, clause, GardeFous.Words(false)[0]);
                if (word.Length > 0 && (char.IsDigit(word[0]) || word is "eur" or "usd" || !Asked(word, clause))) word = "";
                if (word.Length == 0) word = GardeFous.Undenied(clause, clause, Spoken);
                if (word.Length == 0) continue;
                if (OnFile.IsMatch(clause[..Math.Max(0, clause.IndexOf(word, StringComparison.Ordinal))]) || PageNoun.IsMatch(word) && !MadeNoun.IsMatch(clause)) continue;
                return said;
            }
            if (GardeFous.ScriptWord(sentence, false).Length > 0) return said;
        }
        return "";
    }
    static readonly Regex Confirms = new("^(confirm\\w*|valid(er|ez)|autoris(er|ez)|authori[sz]e|approve|submit)( (now|maintenant))?$", Options);
    static readonly Regex Payment = new(@"^((nouveau|new|your|votre|the|le) )?(virement|paiement|payment|transfer|transfert|bank transfer|wire transfer)\b", Options);
    static readonly Regex Past = new(@"\b(received|sent|completed|failed|declined|recu|envoye|effectue|termine|refuse|history|historique)\b", Options);
    static readonly Regex SendsFirst = new("^(send|pay|publish|envoy(er|ez)|payer|publier)\\b", Options);
    // Files and settings are transferred, disk space is reserved: a word of a button, not of these questions.
    static bool Asked(string word, string clause) => !word.StartsWith("transfere", StringComparison.Ordinal) && !(word.StartsWith("reserv", StringComparison.Ordinal) && Regex.IsMatch(clause, @"\b(disk|disque|espace|space|gb|go|mb|mo|tb)\b", Options));
    // A question wrapped over several lines, or read line by line: each line that goes on from the one before, joined to it.
    static IEnumerable<string> Wrapped(List<string> texts)
    {
        var joined = ""; var parts = 0;
        foreach (var line in texts.SelectMany(t => Regex.Split(t, @"[\r\n]+")).Select(l => l.Trim()).Where(l => l.Length > 0))
        {
            if (joined.Length > 0 && !".!?…:؟。！？".Contains(joined[^1]) && char.IsLower(line[0])) { joined += " " + line; parts++; continue; }
            if (parts > 0) yield return joined;
            (joined, parts) = (line, 0);
        }
        if (parts > 0) yield return joined;
    }

    // « Save » beside « Discard »: the answer that keeps the work.
    static readonly Regex SavesWork = new("^(save|enregistrer|sauvegarder|resume|reprendre)( (changes|(les |mes )?modifications))?$", Options);
    internal static bool KeepsWork(string label, IEnumerable<string> buttons) => SavesWork.IsMatch(GardeFous.Plain(label)) && buttons.Any(b => b != label && GardeFous.DeletionWords(b).Verb && !GardeFous.Refuses(b));
}
