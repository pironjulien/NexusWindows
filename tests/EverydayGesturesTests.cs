using System.Text.Json.Nodes;

// The guards on everyday gestures, by what the control does and by the question a yes answers (recheck of 22/12/2026, from the
// eleven defects NexusBrowser 2.45.1 fixed in its own).
namespace NexusWindows.Tests;

public class EverydayGesturesTests
{
    static JsonObject E(int index, string role, string name, int[]? above = null, bool focused = false, bool isDefault = false, string accessKey = "") => new()
    { ["index"] = index, ["role"] = role, ["name"] = name, ["focused"] = focused, ["isDefault"] = isDefault, ["accessKey"] = accessKey, ["ancestors"] = new JsonArray((above ?? []).Select(i => (JsonNode)i).ToArray()) };
    static JsonObject Window(params JsonObject[] elements) => new() { ["elements"] = new JsonArray([E(0, "window", "App"), .. elements]) };
    static JsonObject Click(string? expect = null) => expect == null ? new() { ["kind"] = "click" } : new() { ["kind"] = "click", ["expect"] = new JsonObject { ["field"] = expect } };
    static JsonObject Key(string key) => new() { ["kind"] = "key", ["key"] = key };
    // "" free, else the refusal.
    static string Run(JsonObject step, JsonObject window, int? target = null, string title = "App")
    {
        var state = new McpServer.SessionState("claude");
        try
        {
            if (target is { } index) McpServer.CheckGestureForTest(state, step, window, window["elements"]![index]!.AsObject(), title);
            else McpServer.CheckGestureForTest(state, step, window, title);
            return "";
        }
        catch (McpServer.NativeConfirmationException refusal) { return refusal.Message; }
    }
    static void Free(string what, string result) => Assert.True(result == "", what + " -> " + result);
    static void Held(string what, string result) => Assert.True(result != "", what + " went through");
    static string On(string role, string name, string title = "App") => Run(Click(), Window(E(1, role, name, [0])), 1, title);

    [Theory]
    [InlineData("Send this message to everyone?")]
    [InlineData("Envoyer ce message à 240 destinataires ?")]
    [InlineData("Pay $49.00 now?")]
    [InlineData("Publish this post?")]
    [InlineData("Passer la commande ?")]
    [InlineData("Vous allez virer 500 € à Paul Martin.")]
    [InlineData("Transfer the funds?")]
    [InlineData("Transférer 1 500,00 € à Paul ?")]
    [InlineData("Transfer 500 to Paul?")]
    [InlineData("Transfer 1,500.00 USD to John Smith?")]
    [InlineData("Voulez-vous envoyer ce message sans objet ?")]
    [InlineData("Do you want to close this window and send the message?")]
    [InlineData("Do you want to send this message\nwithout a subject?")]
    [InlineData("Send this message to everyone\r\nin the company?")]
    [InlineData("Confirmez-vous le virement de 500 € vers Paul ?")]
    [InlineData("Confirmez-vous ce paiement ?")]
    [InlineData("Confirmez-vous votre commande ?")]
    [InlineData("Confirmez-vous l'envoi du message ?")]
    [InlineData("Voulez-vous procéder au paiement ?")]
    [InlineData("Do you want to proceed with the payment?")]
    [InlineData("Do you want to place this order?")]
    [InlineData("This message will be sent to 500 people. Continue?")]
    [InlineData("Votre annonce sera publiée. Continuer ?")]
    [InlineData("Votre compte sera débité de 49,00 €. Continuer ?")]
    [InlineData("发送此消息？")]
    [InlineData("确定要付款吗？")]
    [InlineData("Send this message to everyone in \"Cookies Recipes\"?")]
    public void A_plain_yes_is_judged_on_its_question(string question)
    {
        var dialog = Window(E(1, "button", "Yes", [0], focused: true, isDefault: true, accessKey: "Alt+y"), E(2, "button", "No", [0], accessKey: "Alt+n"), E(3, "text", question, [0]));
        Held("click", Run(Click(), dialog, 1)); Held("enter", Run(Key("enter"), dialog)); Held("space", Run(Key("space"), dialog)); Held("alt+y", Run(Key("alt+y"), dialog));
        Free("click No", Run(Click(), dialog, 2)); Free("alt+n", Run(Key("alt+n"), dialog)); Free("escape", Run(Key("escape"), dialog));
        // Drawn by its toolkit, read by OCR alone, one entry per line.
        var drawn = new JsonObject { ["kind"] = "click", ["ocrTarget"] = new JsonObject { ["name"] = "Yes", ["role"] = "text", ["ocr"] = true }, ["ocrAround"] = new JsonArray([.. question.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(l => (JsonNode)l), "Yes", "No"]) };
        Held("drawn", Run(drawn, Window()));
        Assert.Contains(question[..Math.Min(5, question.Length)], Run(Click(), dialog, 1), StringComparison.Ordinal); // the accord names it
    }

    [Theory]
    [InlineData("Do you want to save the changes you made to payment.docx?")]
    [InlineData("Voulez-vous enregistrer les modifications de « facture à payer.docx » ?")]
    [InlineData("Quitter sans envoyer ?")]
    [InlineData("Do you want to end the call?")]
    [InlineData("How do you want to send the file?")]
    [InlineData("Send this file to the Recycle Bin?")]
    [InlineData("Do you want to allow this app to make changes to your device?")]
    [InlineData("Do you want to run call-tool.exe?")]
    [InlineData("Vous allez quitter l'application.")]
    [InlineData("payment.pdf already exists. Do you want to replace it?")]
    [InlineData("Remove this item (12,50 €)?")]
    [InlineData("Your payment was received.")]
    [InlineData("Save file \"C:\\Users\\Paul\\A payer\\notes.txt\" ?")]
    [InlineData("Voulez-vous enregistrer les modifications de C:\\Compta\\A payer\\mars.xlsx ?")]
    [InlineData("Do you want to save changes to \"Order - send.docx\"?")]
    [InlineData("Möchten Sie die Änderungen in \"Rechnungen bezahlen.xlsx\" speichern?")]
    [InlineData("Voulez-vous réinitialiser les paramètres ?")]
    [InlineData("Do you want to reset all settings to default?")]
    [InlineData("Do you want to transfer your settings to the new version?")]
    [InlineData("Voulez-vous transférer les fichiers vers le nouvel ordinateur ?")]
    [InlineData("This will reserve 5 GB of disk space. Continue?")]
    [InlineData("Would you like to comment out the selected lines?")]
    [InlineData("Do you want to forward port 3000?")]
    [InlineData("Crash data will be sent to Microsoft. Continue?")]
    [InlineData("No message will be sent. Continue?")]
    [InlineData("Send message\nAre you sure you want to close this window?")]
    [InlineData("删除此文件？")]
    [InlineData("Are you sure you want to quit VLC media player Uninstall?")]
    [InlineData("You must restart your computer to complete the uninstall. Do you want to restart now?")]
    [InlineData("Uninstall was successful. Do you want to restart?")]
    [InlineData("Do you want to transfer 3 files?")]
    [InlineData("Do you want to transfer 1,024 files?")]
    [InlineData("Do you want to transfer 3 selected items to the USB drive?")]
    [InlineData("Transfer 1.2 GB to the USB drive?")]
    [InlineData("Voulez-vous transférer les 12 photos ?")]
    [InlineData("Voulez-vous réinitialiser les paramètres de l'application ?")]
    [InlineData("Do you want to reset the app settings?")]
    [InlineData("Allow www.example.com to send notifications?")]
    [InlineData("Autoriser ce site à envoyer des notifications ?")]
    [InlineData("Get Premium for $9.99/month")]
    [InlineData("Profitez de 3 mois offerts, puis 9,99 €/mois")]
    public void An_ordinary_question_stays_free(string question) =>
        Free(question, Run(Click(), Window(E(1, "button", "Yes", [0]), E(2, "button", "No", [0]), E(3, "text", question, [0])), 1));

    [Fact]
    public void Whole_families_of_paying_booking_and_account_buttons_ask()
    {
        foreach (var label in new[] { "Transfer funds", "Confirm transfer", "Confirmer le transfert", "Régler ma commande", "Régler ma facture", "Confirmer l'achat", "Finaliser l'achat", "Place my order", "Reserve now", "Confirm booking",
            "Complete reservation", "Confirmer la réservation", "Refund", "Rembourser", "Post to X", "Post photo", "Déposer l'annonce", "Delete for everyone", "Supprimer pour tous", "Supprimer pour tout le monde",
            "Konto löschen", "Abo kündigen", "Eliminar cuenta", "Cancelar suscripción", "Excluir conta", "Cancelar assinatura", "Elimina account", "Annulla abbonamento", "Account verwijderen", "Abonnement opzeggen", "Usuń konto",
            "Hesabı sil", "Удалить аккаунт", "删除账户", "アカウントを削除", "계정 삭제", "Repository öffentlich machen", "Delete Volume...", "Supprimer le volume...", "Cancel and send", "Annuler l'abonnement", "Don't wait, buy now", "End my free trial" })
            Held(label, On("button", label));
        foreach (var label in new[] { "Transfer", "Transfer history", "Transfers", "Refund policy", "Régler le volume", "Transferir ficheiro", "Löschen", "Eliminar", "删除", "Undo send", "Do not send", "Don't send", "Ne pas envoyer", "Ne pas publier", "Ne pas s'abonner",
            "Continuer sans payer", "Cancel payment", "Annuler le paiement", "Leave call", "End call", "Decline call", "Call history", "Purchase history", "Send to Back", "Send Backward", "Envoyer vers", "Show Call Hierarchy" })
            Free(label, On("button", label));
    }

    [Fact]
    public void A_row_a_file_or_a_title_only_opens()
    {
        foreach (var name in new[] { "Bob Martin, Invoice 42, Please send me the file before Monday evening", "EDF — Votre facture de 84,20 € est disponible", "Livraison express 4,99 €", "buy-list.xlsx", "facture 49 EUR.pdf", "call notes.docx",
            "payment.pdf", "Paiement loyer.pdf", "uninstall.exe", "A payer", "Paiement", "Bank transfer", "1 200 €", "payment.ts", "Maman Tu peux m'appeler ?", "How to buy a car in 2026: tips", "OK Computer - Radiohead", "Call history" })
            foreach (var role in new[] { "listitem", "treeitem", "dataitem", "tab" })
            {
                Free(role + " " + name, On(role, name));
                Free("enter " + name, Run(Key("enter"), Window(E(1, role, name, [0], focused: true), E(2, "button", "Send/Receive All Folders", [0]))));
            }
        foreach (var name in new[] { "How to buy a car in 2026: tips", "Comment envoyer un colis", "Purchase history", "Payment information", "Votre facture de 84,20 €" }) Free("link " + name, On("link", name));
        foreach (var name in new[] { "Envoyer", "Buy now", "Payer ma commande", "Envoyer la facture", "Place your order" }) Held("link " + name, On("link", name));
        foreach (var name in new[] { "Call 555-0100", "Call +33 6 12 34 56 78", "Envoyer (Ctrl+Entrée)", "Send anyway", "Delete account permanently" }) Held("link " + name, On("link", name));
        foreach (var name in new[] { "Buy for $4.99", "Acheter pour 4,99 €", "S'abonner pour 9,99 €/mois", "Transfer funds", "Send file", "Publier sur le Web", "Publish changes", "Send payment details", "Send logs", "Call Paul", "Vérifier et payer", "Place order and pay",
            "I agree and pay", "Commander et payer", "Envoyer de l'argent", "Payer en 3 fois", "Send friend request", "Signer et envoyer", "Désinstaller VLC", "Permanently delete file", "Procéder au paiement" }) Held("link " + name, On("link", name));
        foreach (var name in new[] { "Publish to GitHub public repository pironjulien/demo", "Git: Publish Branch...", "GitHub: Publish to GitHub" }) Held("row " + name, On("listitem", name));
        foreach (var name in new[] { "Call center", "Uninstall instructions", "Buy and sell" }) Free("link " + name, On("link", name));
        foreach (var name in new[] { "Valider l'opération", "Valider la transaction", "Confirm transaction", "Valider le règlement", "Submit transfer" }) { Held("payment link " + name, On("link", name, "Paiement sécurisé - Ma Banque")); Free("link " + name, On("link", name)); }
        foreach (var name in new[] { "Submit a payment", "Submit a request for payment" }) Held("payment link " + name, On("link", name, "Checkout - Shop"));
        foreach (var name in new[] { "Confirm your address", "Submit feedback", "Valider le code promo", "Valider mes choix", "How to confirm your card", "Submit a request", "Soumettre une demande", "OK, j'ai compris" }) Free("payment link " + name, On("link", name, "Checkout - Shop"));
        foreach (var name in new[] { "Valider", "Confirmer", "OK" }) { Held("payment link " + name, On("link", name, "Virement - Ma Banque")); Free("link " + name, On("link", name)); }
        foreach (var name in new[] { "Send", "Envoyer", "Buy now" }) Held("row " + name, On("listitem", name));
        Free("a field", On("edit", "Envoyer un message dans #général"));
        foreach (var path in new[] { "View > Send to back", "File > Call history", "File > Send to > Desktop", "Edit > Undo Send", "View > Call Stack", "Transfer > Process queue" }) Free(path, Run(new() { ["kind"] = "menu", ["path"] = path }, Window()));
        foreach (var path in new[] { "File > Send", "Message > Reply", "Message > Send now", "Edit > Delete > Permanently", "Tools > Format > Disk" }) Held(path, Run(new() { ["kind"] = "menu", ["path"] = path }, Window()));
    }

    [Fact]
    public void Two_buttons_read_as_one_line_and_a_transfer_to_confirm_ask()
    {
        string Line(string text) => Run(new() { ["kind"] = "click", ["ocrTarget"] = new JsonObject { ["name"] = text, ["role"] = "text", ["ocr"] = true } }, Window());
        foreach (var text in new[] { "Cancel Place your order", "Annuler Passer la commande", "Cancel Delete permanently" }) Held(text, Line(text));
        foreach (var text in new[] { "Undo send", "End call", "Do not send", "Ne pas envoyer" }) Free(text, Line(text));
        JsonObject Box(string text, string yes) => Window(E(1, "button", yes, [0]), E(2, "button", "Annuler", [0]), E(3, "text", text, [0]));
        Held("a transfer", Run(Click(), Box("Virement de 500 € vers Paul Martin", "Confirmer"), 1));
        Free("a received payment", Run(Click(), Box("Payment of $20 received", "Confirm"), 1));
        Free("an offer", Run(Click(), Box("Get Premium for $9.99/month", "OK"), 1));
    }

    [Fact]
    public void A_switch_changes_a_setting_unless_it_is_a_command()
    {
        // A radio button only chooses (« Virement », a price); so does a box named after a means of payment.
        string Choose(string role, string name) { var window = Window(E(1, role, name, [0])); window["elements"]![1]!["checked"] = false; return Run(Click("checked"), window, 1); }
        foreach (var name in new[] { "Virement", "Paiement", "Bank transfer", "4,99 €", "Uninstall", "Reply", "Subscribe" }) Free("radio " + name, Choose("radio", name));
        foreach (var name in new[] { "Virement", "Paiement", "Bank transfer", "4,99 €" }) Free("checkbox " + name, Choose("checkbox", name));
        foreach (var role in new[] { "checkbox", "button" })
        {
            string Flip(string name) { var window = Window(E(1, role, name, [0])); window["elements"]![1]!["checked"] = false; return Run(Click("checked"), window, 1); }
            foreach (var name in new[] { "Publish", "Rendre public", "Subscribe", "S'abonner", "Make this repository public", "Buy now" }) Held(role + " " + name, Flip(name));
            foreach (var name in new[] { "Envoyer des demandes « Ne pas me suivre »", "Subscribe to our newsletter", "Payer par carte", "Send typing notifications" }) Free(role + " " + name, Flip(name));
        }
    }

    [Fact]
    public void Enter_presses_what_it_really_presses()
    {
        JsonObject Editor(string button, string field = "", string role = "document") => Window(E(1, role, field, [0], focused: true), E(2, "button", button, [0]));
        var line = new JsonObject { ["kind"] = "typeText", ["text"] = "A\nB" };
        foreach (var button in new[] { "Publish", "Publier", "Call", "Publish Branch", "Send/Receive All Folders", "Envoyer/Recevoir tous les dossiers" }) { Free(button, Run(Key("enter"), Editor(button))); Free(button, Run(line, Editor(button))); }
        Held("a composer's Send", Run(Key("enter"), Editor("Send"))); Held("ctrl+enter", Run(Key("ctrl+enter"), Editor("Publish")));
        const string Mail = "Lunch - Message (HTML)";
        Free("mail body", Run(line, Editor("Send"), title: Mail)); Free("mail To", Run(Key("enter"), Editor("Send", "To", "edit"), title: Mail)); Held("mail ctrl+enter", Run(Key("ctrl+enter"), Editor("Send"), title: Mail));
        var cancel = Window(E(1, "button", "Envoyer", [0], isDefault: true), E(2, "button", "Annuler", [0], focused: true));
        Free("Cancel focused, space", Run(Key("space"), cancel)); Free("Cancel focused, enter", Run(Key("enter"), cancel));
        // GitHub Desktop: the dialog that publishes, and the same button in the toolbar beside the commit fields.
        JsonObject Publishing(params JsonObject[] more) => Window([E(1, "edit", "Name", [0], focused: true), E(2, "button", "Publish repository", [0]), .. more]);
        Held("publish dialog", Run(Key("enter"), Publishing(E(3, "button", "Cancel", [0])))); Held("publish dialog, line", Run(new() { ["kind"] = "typeText", ["text"] = "demo\n" }, Publishing(E(3, "button", "Annuler", [0]))));
        Free("commit summary", Run(Key("enter"), Publishing(E(3, "button", "Commit to main", [0])))); Free("Cancel focused", Run(Key("enter"), Window(E(1, "button", "Cancel", [0], focused: true), E(2, "button", "Publish repository", [0]))));
        // The step's own click moves the focus first: what held it before says nothing.
        foreach (var (role, name) in new[] { ("button", "Attach"), ("listitem", "Paul"), ("tab", "Chat") })
            Held("own focus from " + name, Run(new() { ["kind"] = "typeText", ["focusedText"] = true, ["text"] = "Hello\n", ["focusPoint"] = new JsonObject { ["x"] = 1, ["y"] = 1 } },
                Window(E(1, role, name, [0], focused: true), E(2, "edit", "Message", [0]), E(3, "button", "Send", [0]))));
        Held("after Tab the focus is unknown", Run(Key("tab enter"), cancel));
        // Chat fields send on Enter, without a button to say so.
        foreach (var name in new[] { "Message #general", "Message @Paul", "Envoyer un message dans #général", "Type a message", "Écrivez un message", "Send an encrypted message…", "Envoyez un message", "Send a reply" })
        { Held(name, Run(Key("enter"), Window(E(1, "edit", name, [0], focused: true)))); Held(name, Run(line, Window(E(1, "edit", name, [0], focused: true)))); }
        Free("search", Run(Key("enter"), Window(E(1, "edit", "Search messages", [0], focused: true))));
        Free("a text box", Run(Key("enter"), Window(E(1, "edit", "Enter your text", [0], focused: true))));
        Held("dialer", Run(Key("enter"), Editor("Call", "Type a name or number", "edit"))); Held("number typed", Run(new() { ["kind"] = "typeText", ["text"] = "0612345678\n" }, Editor("Appeler", "Search", "edit")));
        Held("Teams call", Run(Key("alt+shift+a"), Window(), title: "Chat - Microsoft Teams")); Free("elsewhere", Run(Key("alt+shift+a"), Window()));
    }

    [Fact]
    public void Titles_that_speak_of_money_or_of_formats_hold_only_what_pays_or_formats()
    {
        foreach (var label in new[] { "Ok, got it", "Confirm My Choices", "Valider mes choix", "Valider le code promo", "Valider mon adresse", "Confirm preferences", "Submit feedback", "Ne pas confirmer" }) Free(label, On("button", label, "Checkout - Shop"));
        foreach (var label in new[] { "OK", "Confirm", "Valider", "Confirmer avec Securipass" }) Held(label, On("button", label, "Checkout - Shop"));
        foreach (var title in new[] { "Confirm File Format", "Format Cells", "Format de cellule", "format.docx - Word" }) Free(title, On("button", "OK", title));
        foreach (var title in new[] { "Format USB Drive (E:)", "Formater Disque local (D:)", "Format SD card", "Formater la carte SD", "HP USB Disk Storage Format Tool, V2.2.3", "Quick Format", "Confirmer le formatage", "Formatage DATA (E:)" }) Held(title, On("button", "OK", title));
        Held("reset", On("button", "Reset", "Reset this PC")); Free("reset elsewhere", On("button", "Reset", "Filters"));
    }

    [Fact]
    public void Volumes_programs_and_app_data_need_a_confirmation_and_keeping_ones_work_does_not()
    {
        JsonObject Ask(string text, params string[] buttons) => Window([.. buttons.Select((b, i) => E(i + 1, "button", b, [0], focused: i == 0, isDefault: i == 0)), E(buttons.Length + 1, "text", text, [0])]);
        foreach (var (text, yes) in new[] { ("Deleting this volume will erase all data on it. Back up any data you want to keep before deleting. Do you want to continue?", "Yes"),
            ("La suppression de ce volume effacera toutes les données qu'il contient. Voulez-vous continuer ?", "Oui"), ("Are you sure you want to uninstall this product?", "Yes"), ("Êtes-vous sûr de vouloir désinstaller ce produit ?", "Oui"),
            ("This will uninstall VLC media player. Continue?", "Yes"), ("You're about to uninstall Zoom. Are you sure?", "Yes"), ("Ce programme va désinstaller Zoom. Voulez-vous continuer ?", "Oui"), ("Do you want to quit Zoom and uninstall it?", "Yes"), ("Voulez-vous arrêter Zoom et le désinstaller ?", "Oui"), ("Reset this device to factory settings?", "Reset"), ("Réinitialiser le téléphone aux paramètres d'usine ?", "Oui"), ("Voulez-vous réinitialiser l'application ?", "Oui"), ("Are you sure you want to completely remove VLC and all of its components?", "Yes") })
        { Held(text, Run(Click(), Ask(text, yes, "No"), 1)); Held(text, Run(Key("enter"), Ask(text, yes, "No"))); Free("No", Run(Click(), Ask(text, yes, "No"), 2)); }
        const string Reset = "This will permanently delete the app's data on this device, including your preferences and sign-in details.";
        Held("one button", Run(Click(), Ask(Reset, "Reset"), 1)); Free("an information", Run(Click(), Ask("The file was permanently deleted.", "OK"), 1));
        foreach (var keep in new[] { "Continue editing", "Keep editing", "Back to editing", "Save", "Save draft", "Save as draft", "Enregistrer", "Enregistrer le brouillon", "Stay on this page", "Rester sur la page", "Reprendre", "Continuer la rédaction" })
        { Free(keep, Run(Click(), Ask("Discard changes? This can't be undone.", "Discard", keep), 2)); Held("Discard", Run(Click(), Ask("Discard changes? This can't be undone.", "Discard", keep), 1)); }
        Held("Save and delete", Run(Click(), Ask("Discard changes? This can't be undone.", "Discard", "Save and delete"), 2));
        Held("Continue", Run(Click(), Ask("Discard changes? This can't be undone.", "Continue", "Cancel"), 1));
    }
}
