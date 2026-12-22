// Audit of 21/12/2026: outward and irreversible words of other languages, deleting for good (Shift+Delete and the dialog it
// opens), a postcondition already true that skipped its step, and answers that carried the window twice. The cases of
// the two independent reviews of the same day are kept here.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public class AuditOf21DecemberTests
{
    static AuditOf21DecemberTests() => GardeFous.EnsureDefaultPolicy();

    [Fact]
    public void Outward_words_of_other_languages_need_an_accord()
    {
        foreach (var label in new[] { "Senden", "Senden (Strg-Eingabe)", "Nachricht senden", "Absenden", "Bezahlen", "Jetzt zahlen", "Zahlen", "Jetzt kaufen", "Kostenpflichtig bestellen",
            "Überweisen", "Veröffentlichen", "Anrufen", "Enviar", "Enviar (Ctrl-Enter)", "Enviar mensaje", "Pagar", "Pagar ahora", "Confirmar pago", "Confirmar e pagar", "Comprar",
            "Publicar", "Llamar", "Transferir dinero", "Finalizar compra", "Fazer pedido", "Assinar", "Invia", "Invia messaggio", "Paga ora", "Acquista", "Pubblica", "Effettua ordine",
            "Verzenden", "Verstuur", "Betalen", "Betaal nu", "Bestelling plaatsen", "Afrekenen", "Bestellen", "Wyślij", "Zapłać", "Kup teraz", "Kupuję i płacę", "Gönder", "Şimdi öde", "Öde",
            "Satın al", "Siparişi tamamla", "Отправить", "Отправить письмо", "Оплатить", "Купить", "Подтвердить оплату", "Надіслати", "Замовити", "发送", "立即发送", "立即购买", "立即付款", "确认付款",
            "确认支付", "確認付款", "提交订单", "傳送", "送信", "送信(S)", "メッセージを送信", "購入する", "今すぐ支払う", "보내기", "전송하기", "결제하기",
            "Bestel", "Koop", "Verzend", "Kup bilet", "Alışverişi tamamla", "Подзвонити", "Придбати", "Senden an Paul", "Kauf abschließen", "Сообщение отправить", "确认下单", "立即下单", "发送给张三",
            "重新发送", "打电话给张三", "发布评论", "支付宝支付", "電話をかける", "Enviar al fondo de pensiones", "发送并永久删除", "Plaatsen", "إتمام الشراء", "تأكيد الدفع", "Повідомлення надіслати", "Comprar por WhatsApp", "Comprar por Pix", "Acquista per telefono", "إرسال", "شراء",
            "Order now", "Submit order", "Post comment", "Post your answer", "Submit review", "Reply all", "Reply to all", "Répondre à tous", "Forward message", "Place bid", "Bid now", "Enchérir",
            "Compra ahora", "Comprar 2 entradas", "Comprar por 45.000 COP", "Comprar por S/ 20,00", "Acquista per 500 monete", "Abschicken", "Bestel nu", "Make payment", "Confirm payment", "Paiement en 3 fois", "Commander", "Confirm order", "Share now", "Post all", "Partager maintenant" })
            Assert.True(GardeFous.OutwardWord(label) != "", label);
    }

    [Fact]
    public void Irreversible_words_of_other_languages_need_a_confirmation()
    {
        foreach (var label in new[] { "Endgültig löschen", "Papierkorb leeren", "Deinstallieren", "Eliminar permanentemente", "Vaciar papelera", "Desinstalar",
            "Excluir permanentemente", "Esvaziar lixeira", "Elimina definitivamente", "Svuota cestino", "Disinstalla", "Definitief verwijderen", "Prullenbak leegmaken",
            "Usuń trwale", "Kalıcı olarak sil", "Удалить навсегда", "Очистить корзину", "永久删除", "永久删除文件", "清空回收站", "格式化磁盘", "完全に削除", "ごみ箱を空にする", "영구 삭제" })
        {
            Assert.True(GardeFous.ConfirmWord(label) != "", label);
            Assert.True(GardeFous.OutwardWord(label) == "", label); // confirm alone, no accord
        }
    }

    [Fact]
    public void Harmless_words_of_other_languages_stay_free()
    {
        foreach (var label in new[] { "Löschen", "Gesendet", "Nicht senden", "Speichern", "Abbrechen", "Zahlenformat", "Posten Sie hier", "Eliminar", "Enviados", "Enviar al fondo", "Enviar para trás",
            "Guardar", "Transferir", "Transferir ficheiro", "Cuentas por pagar", "Contas a pagar", "Nómina paga.pdf", "Elimina", "Inviati", "Annulla", "Ordina", "Busta paga.pdf", "Paga base",
            "Rete pubblica", "Cartella pubblica", "Chiave pubblica", "Pubblica amministrazione", "Verwijderen", "Usuń", "Удалить", "Отправленные", "Отправить на задний план", "Форматировать документ",
            "已发送", "支付宝", "删除", "格式化", "永久许可证已激活", "送信済み", "送信元", "削除", "フォーマット(F)", "보낸편지함", "삭제", "Share", "Partager", "Silence", "Order",
            "전송 완료", "결제 내역", "구매 내역", "전송 속도", "결제 수단", "اتصل بنا", "重新发送验证码", "不发送", "取消发送", "发送到(N)", "傳送到", "发布日期", "发布商", "支付密码", "Enviar detrás del texto", "Enviar para trás do texto", "Enviar al fondo (F)", "支付方式", "发送成功",
            "Payment history", "Payment methods", "Payment settings", "Moyens de paiement", "Historique de paiement", "Commander's log", "Comprar por categoría", "Acquista per categoria",
            "Order history", "Complete Order History", "Confirm Order Details" })
            Assert.True(GardeFous.ConfirmWord(label) == "", label + " -> " + GardeFous.ConfirmWord(label));
    }

    static JsonObject Dialog(string[] texts, params string[] buttons)
    {
        var elements = new JsonArray(new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Fichier" });
        for (var i = 0; i < buttons.Length; i++)
            elements.Add((JsonNode)new JsonObject { ["index"] = i + 1, ["role"] = "button", ["name"] = buttons[i], ["focused"] = i == 0, ["isDefault"] = i == 0, ["ancestors"] = new JsonArray(0) });
        foreach (var text in texts) elements.Add((JsonNode)new JsonObject { ["index"] = elements.Count, ["role"] = "text", ["name"] = text, ["ancestors"] = new JsonArray(0) });
        return new JsonObject { ["elements"] = elements };
    }
    static JsonObject With(JsonObject observation, params (string Role, string Name, int Parent)[] more)
    {
        var elements = observation["elements"]!.AsArray();
        foreach (var (role, name, parent) in more)
        {
            var above = (elements[parent]!["ancestors"] as JsonArray)?.DeepClone().AsArray() ?? []; above.Add((JsonNode)JsonValue.Create(parent));
            elements.Add((JsonNode)new JsonObject { ["index"] = elements.Count, ["role"] = role, ["name"] = name, ["ancestors"] = above, ["automationId"] = role == "document" ? "RootWebArea" : "" });
        }
        return observation;
    }
    static void Check(JsonObject step, JsonObject observation, int? target = null)
    {
        var state = new McpServer.SessionState("claude");
        if (target is { } index) McpServer.CheckGestureForTest(state, step, observation, observation["elements"]![index]!.AsObject(), "Fichier");
        else McpServer.CheckGestureForTest(state, step, observation, "Fichier");
    }
    static void Held(JsonObject step, JsonObject observation, int? target = null) => Assert.Throws<McpServer.NativeConfirmationException>(() => Check(step, observation, target));
    static JsonObject Click(bool confirm = false) => new() { ["kind"] = "click", ["confirm"] = confirm };
    static JsonObject Key(string key, bool confirm = false) => new() { ["kind"] = "key", ["key"] = key, ["confirm"] = confirm };

    [Theory]
    [InlineData("Voulez-vous vraiment supprimer ce fichier de façon permanente ?", "Oui", "Non")]
    [InlineData("Voulez-vous effacer définitivement ces messages ?", "Effacer", "Ne pas effacer")]
    [InlineData("Are you sure you want to permanently delete this file?", "Yes", "No")]
    [InlineData("Permanently remove this item?", "Remove", "Keep it")]
    [InlineData("Delete the file? You can't undo this action.", "Proceed", "Cancel")]
    [InlineData("Möchten Sie diese Datei wirklich unwiderruflich löschen?", "Ja", "Nicht löschen")]
    [InlineData("¿Está seguro de que desea eliminar este archivo de forma permanente?", "Aceptar", "No eliminar")]
    [InlineData("Eliminare definitivamente il file?", "Sì", "No")]
    [InlineData("确实要永久删除此文件吗？", "确认", "否(N)")]
    [InlineData("このファイルを完全に削除しますか?", "はい(Y)", "いいえ(N)")]
    [InlineData("Удалить файл безвозвратно?", "Да", "Нет")]
    // Found by NexusAndroid (22/12/2026): a yes that begins like a no, other ways to say « for good ».
    [InlineData("Permanently delete this file?", "No, delete it", "Not now")]
    [InlineData("Supprimer définitivement ce fichier ?", "Non, supprimer", "Refuser")]
    [InlineData("Permanently delete your data?", "Cancel account", "Deny")]
    [InlineData("Permanently delete this file?", "Cancel and delete", "Leave it")]
    [InlineData("Delete this file? You won't be able to recover it.", "Delete", "Cancel")]
    [InlineData("Supprimer ce fichier ? Vous ne pourrez plus le récupérer.", "Supprimer", "Annuler")]
    [InlineData("Datei löschen? Sie kann nicht wiederhergestellt werden.", "Löschen", "Abbrechen")]
    [InlineData("¿Borrar para siempre?", "Borrar", "Cancelar")]
    [InlineData("Clear all history? This can't be undone.", "Clear", "Cancel")]
    [InlineData("Vider l'historique ? Cette action est irréversible.", "Vider", "Annuler")]
    [InlineData("删除后无法恢复，确定删除？", "删除", "拒绝")]
    [InlineData("Datei endgültig löschen?", "Nein, löschen", "Ablehnen")]
    // Review of 22/12/2026: a question that names an automatic backup or a delay, a « bin » folder, other yes.
    [InlineData("Are you sure you want to permanently delete 'automatic-backup.zip'?", "Yes", "No")]
    [InlineData("This will permanently delete the workflow \"Automatic backup\".", "Continue", "Cancel")]
    [InlineData("Your account and all its data will be permanently deleted in 30 days.", "Continue", "Cancel")]
    [InlineData("Delete 'bin'? This action is irreversible.", "Delete", "Cancel")]
    [InlineData("Permanently delete this file?", "No thanks, delete it", "Cancel")]
    [InlineData("Permanently delete this file?", "Cancel & delete", "Keep")]
    [InlineData("Permanently delete this file?", "Don't keep", "No, keep it")]
    // Found by NexusBrowser (22/12/2026).
    [InlineData("Datei für immer löschen?", "Löschen", "Alle ablehnen")]
    [InlineData("Supprimer définitivement ?", "Non, ne pas conserver", "Tout refuser")]
    [InlineData("Permanently delete this file?", "Cancel, don't keep it", "Move to the recycle bin")]
    [InlineData("Supprimer définitivement ce fichier ?", "Supprimer", "Mettre à la corbeille")]
    [InlineData("Restore factory settings? All your data will be permanently deleted.", "Restore", "Reject all")]
    [InlineData("Os arquivos serão apagados permanentemente.", "Continuar", "Cancelar")]
    [InlineData("Удалить файл безвозвратно?", "Удалить", "Не удалять")]
    [InlineData("永久删除此文件？", "删除", "取消删除")]
    [InlineData("ファイルを完全に削除しますか？", "削除", "いいえ、削除しない")]
    [InlineData("¿Eliminar definitivamente?", "No conservar", "No, conservar")]
    [InlineData("Trwale usunąć plik?", "Nie, usuń", "Anuluj")]
    [InlineData("¿Eliminar definitivamente?", "No, eliminar", "Rechazar")]
    [InlineData("永久删除？", "不再提示，删除", "取消")]
    [InlineData("Excluir para sempre?", "Excluir", "Recusar")]
    [InlineData("Eliminare per sempre?", "Elimina", "Rifiuta")]
    [InlineData("削除すると復元できません", "削除", "キャンセル")]
    [InlineData("삭제하면 복구할 수 없습니다", "삭제", "취소")]
    [InlineData("Удалить? Это действие нельзя будет отменить", "Удалить", "Отмена")]
    [InlineData("حذف الملف نهائيا؟", "حذف", "إلغاء")]
    public void Any_button_but_a_refusal_needs_a_confirmation_in_a_dialog_that_deletes_for_good(string text, string yes, string no)
    {
        var dialog = Dialog([text], yes, no);
        Held(Click(), dialog, 1);
        foreach (var key in new[] { "enter", "space", "ctrl+enter", "alt+o", "y" }) Held(Key(key), dialog);
        Check(Click(confirm: true), dialog, 1);
        Check(Key("enter", confirm: true), dialog);
        // The refusal, and the keys that press no button.
        Check(Click(), dialog, 2);
        foreach (var key in new[] { "escape", "tab", "left", "home", "alt+f4", "ctrl+c" }) Check(Key(key), dialog);
        dialog["elements"]![1]!["focused"] = false; dialog["elements"]![2]!["focused"] = true; dialog["elements"]![2]!["accessKey"] = "Alt+n";
        foreach (var key in new[] { "enter", "space", "n", "alt+n" }) Check(Key(key), dialog);
    }

    [Fact]
    public void The_question_may_take_two_texts()
    {
        Held(Click(), Dialog(["Delete this note?", "This can't be undone."], "Delete", "Cancel"), 1);
        Held(Key("enter"), Dialog(["Supprimer cette note ?", "Cette action est irréversible."], "Supprimer", "Annuler"));
        Held(Click(), Dialog(["Cette action ne peut pas être annulée."], "Supprimer", "Annuler"), 1); // the verb is the button's
        Held(Click(), Dialog(["Empty the Recycle Bin?", "This can't be undone."], "Empty", "Cancel"), 1);
        Check(Click(), Dialog(["Move this file to the Recycle Bin?", "Items in the Recycle Bin are permanently deleted after 30 days."], "Move", "Cancel"), 1);
        Held(Click(), Dialog(["Delete the folder C:\\proj\\bin?", "This can't be undone."], "Yes", "No"), 1);
        foreach (var reversible in new[] { "Delete this file? It can be restored from the version history.", "Clear the formatting? It can be undone with Ctrl+Z.", "Remove this device? You will not get notifications from it." })
            Check(Click(), Dialog([reversible], "OK", "Cancel"), 1);
        Held(Click(), Dialog(["Delete 3 photos from the trash?", "This can't be undone."], "Delete", "Cancel"), 1);
        Held(Click(), Dialog(["Supprimer 3 éléments de la corbeille ?", "Cette action est irréversible."], "Supprimer", "Annuler"), 1);
        Held(Click(), Dialog(["Usunąć projekt \"Koszty 2026\"?", "Tej operacji nie można cofnąć."], "Usuń", "Anuluj"), 1);
        Held(Click(), Dialog(["刪除此檔案？", "此操作無法撤銷。"], "刪除", "取消"), 1);
        Held(Click(), Dialog(["Eliminare la nota?", "Questa operazione non è reversibile."], "Elimina", "Annulla"), 1);
        foreach (var sent in new[] { "Send this file to the Recycle Bin?", "Envoyer à la corbeille ?", "¿Enviar a la papelera?" }) Check(Click(), Dialog([sent], "Yes", "No"), 1);
        foreach (var emptied in new[] { "Empty the Recycle Bin?", "Vider la corbeille ?", "¿Vaciar la papelera?" }) Held(Click(), Dialog([emptied], "Yes", "No"), 1);
        Assert.False(GardeFous.MovesToBin("Vacía la papelera"));
        Check(Click(), Dialog(["削除しますか？この操作は元に戻せます。"], "削除", "キャンセル"), 1);
        Check(Click(), Dialog(["ファイルを削除しますか？後で復元できます。"], "削除", "キャンセル"), 1);
        // Not when the dialog speaks of the Recycle Bin.
        Check(Click(), Dialog(["Voulez-vous vraiment déplacer ce fichier vers la Corbeille ?", "Les éléments sont supprimés après 30 jours."], "Oui", "Non"), 1);
        Check(Click(), Dialog(["Delete this file?", "It moves to the Recycle Bin, emptied for good after 30 days."], "Delete", "Cancel"), 1);
    }

    [Fact]
    public void The_dialog_is_found_whatever_its_lists_or_its_host_window_hold()
    {
        // Ninety files listed under the question.
        var many = With(Dialog(["These files will be permanently deleted."], "Yes", "No"), ("list", "Files", 0));
        var list = many["elements"]!.AsArray().Count - 1;
        for (var i = 0; i < 90; i++) With(many, ("listitem", $"file{i}.txt", list));
        Held(Click(), many, 1);
        // A dialog drawn inside its application's window, itself full of content.
        var host = new JsonObject { ["elements"] = new JsonArray(new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Notes" }) };
        for (var i = 0; i < 60; i++) With(host, ("text", $"Paragraph {i}", 0));
        With(host, ("window", "Delete note", 0)); var inner = host["elements"]!.AsArray().Count - 1;
        With(host, ("text", "Delete this note permanently?", inner), ("button", "Delete", inner), ("button", "Cancel", inner), ("button", "Bold", 0));
        Held(Click(), host, inner + 2);
        Check(Click(), host, inner + 3);
        Check(Click(), host, inner + 4); // outside the dialog
    }

    [Theory]
    [InlineData("pane")]
    [InlineData("window")]
    public void A_dialog_declared_by_a_web_page_is_held_too(string role)
    {
        var page = new JsonObject { ["elements"] = new JsonArray(new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "Notes - Chrome" }) };
        With(page, ("document", "Notes", 0)); With(page, ("button", "Bold", 1), (role, "Delete note", 1));
        With(page, ("text", "Permanently delete this note?", 3), ("button", "Delete", 3), ("button", "Cancel", 3));
        Held(Click(), page, 5);
        Check(Click(), page, 6);
        Check(Click(), page, 2);
    }

    [Fact]
    public void A_dialog_read_by_OCR_is_held_too()
    {
        JsonObject Ocr(string name) => new() { ["index"] = 9, ["role"] = "text", ["name"] = name, ["ocr"] = true };
        var window = new JsonObject { ["elements"] = new JsonArray(new JsonObject { ["index"] = 0, ["role"] = "window", ["name"] = "App" }) };
        JsonObject On(string line, params string[] lines) => new() { ["kind"] = "click", ["ocrTarget"] = Ocr(line), ["ocrAround"] = new JsonArray(lines.Select(l => (JsonNode)JsonValue.Create(l)!).ToArray()) };
        Held(On("Yes", "Permanently delete", "this file?", "Yes", "No"), window, 0);
        Check(On("No", "Permanently delete", "this file?", "Yes", "No"), window, 0);
        Check(On("Yes", "Save this file?", "Yes", "No"), window, 0);
    }

    [Fact]
    public void A_policy_that_predates_the_new_sections_is_refused_without_stopping_the_session()
    {
        var data = JsonNode.Parse(File.ReadAllText(TestEnvironment.Policy))!;
        data["confirmation"]!.AsObject().Remove("suppression_definitive");
        var old = Path.Combine(TestEnvironment.SharedHome, "policy-v2-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(old, data.ToJsonString());
        Assert.Contains("3.21.0", Assert.Throws<InvalidDataException>(() => GardeFous.Load(old)).Message, StringComparison.Ordinal);
        _ = new GardeFous.AccordsRegistry(policyFile: old);
    }

    [Fact]
    public void A_generic_verb_is_held_in_a_payment_window_of_another_language()
    {
        foreach (var (label, title) in new[] { ("Confirmar", "Pago"), ("Conferma", "Pagamento"), ("Bestätigen", "Zahlung"), ("Bevestigen", "Betaling"), ("Potwierdź", "Płatność"), ("Onayla", "Ödeme") })
        {
            Assert.True(GardeFous.OutwardWord(label, title) != "", label);
            Assert.Equal("", GardeFous.OutwardWord(label, "Notes"));
        }
    }

    [Fact]
    public void Content_settings_and_information_are_not_the_question()
    {
        // A page, a file name, a setting, and an information with a single button.
        var page = With(Dialog([], "Yes", "No"), ("document", "Help", 0)); var root = page["elements"]!.AsArray().Count - 1;
        With(page, ("text", "Files deleted here are permanently removed.", root), ("button", "Next", root), ("button", "Previous", root));
        Check(Click(), page, root + 2);
        var folder = With(Dialog([], "Trier", "Afficher"), ("list", "Éléments", 0)); With(folder, ("listitem", "Permanently delete - notes.txt", 3));
        foreach (var key in new[] { "enter", "f5", "ctrl+c", "ctrl+s" }) Check(Key(key), folder);
        var setting = With(Dialog([], "OK", "Annuler"), ("checkbox", "Supprimer définitivement les éléments sans passer par la Corbeille", 0));
        Check(Click(), setting, 1);
        Check(Click(), Dialog(["The item was permanently deleted."], "OK"), 1);
    }

    [Fact]
    public void Shift_delete_needs_a_confirmation_outside_a_text_field()
    {
        JsonObject Focus(params JsonObject[] elements) => new() { ["elements"] = new JsonArray(elements) };
        var row = Focus(new JsonObject { ["index"] = 0, ["role"] = "listitem", ["name"] = "notes.txt", ["focused"] = true });
        foreach (var key in new[] { "shift+delete", "maj+suppr", "Shift_L+del" }) Held(Key(key), row);
        Check(Key("shift+delete", confirm: true), row);
        Check(Key("delete"), row); // goes to the Recycle Bin
        Check(Key("ctrl+delete"), row);
        Check(Key("shift+delete"), Focus(new JsonObject { ["index"] = 0, ["role"] = "edit", ["name"] = "Nom", ["focused"] = true })); // a cut
        Check(Key("shift+delete"), Focus(new JsonObject { ["index"] = 0, ["role"] = "document", ["name"] = "Texte", ["focused"] = true }));
        // A web mail's row whose page reports the focus too, and the page alone: no text field.
        Held(Key("shift+delete"), Focus(new JsonObject { ["index"] = 0, ["role"] = "document", ["automationId"] = "RootWebArea", ["name"] = "Mail", ["focused"] = true },
            new JsonObject { ["index"] = 1, ["role"] = "listitem", ["name"] = "Message", ["focused"] = true, ["ancestors"] = new JsonArray(0) }));
        Held(Key("shift+delete"), Focus(new JsonObject { ["index"] = 0, ["role"] = "document", ["automationId"] = "RootWebArea", ["name"] = "Mail", ["focused"] = true }));
    }

    [Fact]
    public void An_element_already_present_or_absent_never_counts_a_step_as_done()
    {
        JsonObject Expect(params (string Key, JsonNode? Value)[] fields)
        {
            var expect = new JsonObject { ["selector"] = new JsonObject { ["name"] = "L’affichage est 0" } };
            foreach (var (key, value) in fields) expect[key] = value;
            return expect;
        }
        JsonObject All(params JsonNode[] parts) => new() { ["all"] = new JsonArray(parts) };
        Assert.False(McpServer.AlreadyDone(Expect(("exists", false))));
        Assert.False(McpServer.AlreadyDone(Expect(("exists", true))));
        Assert.False(McpServer.AlreadyDone(Expect(("exists", true), ("field", "value"))));
        Assert.False(McpServer.AlreadyDone(Expect(("field", "name"), ("equals", "L’affichage est 0")))); // found by that very name
        Assert.False(McpServer.AlreadyDone(new JsonObject { ["text"] = "Saved" }));
        Assert.False(McpServer.AlreadyDone(All()));
        Assert.True(McpServer.AlreadyDone(new JsonObject { ["selector"] = new JsonObject { ["automationId"] = "CalculatorResults" }, ["field"] = "name", ["equals"] = "L’affichage est 0" }));
        Assert.True(McpServer.AlreadyDone(Expect(("field", "checked"), ("equals", true))));
        Assert.True(McpServer.AlreadyDone(Expect(("exists", true), ("field", "value"), ("includes", "x")))); // the older check form
        Assert.True(McpServer.AlreadyDone(All(Expect(("field", "checked"), ("equals", true)), Expect(("exists", true))))); // the same element
        Assert.False(McpServer.AlreadyDone(All(Expect(("field", "checked"), ("equals", true)), Expect(("exists", false)))));
        Assert.False(McpServer.AlreadyDone(All(Expect(("field", "checked"), ("equals", true)), new JsonObject { ["selector"] = new JsonObject { ["name"] = "Other" }, ["exists"] = true })));
        // As an AI writes it: the element by its visible name, resolved in the window, must have that name.
        var shown = JsonNode.Parse("""{"frame":{"left":0,"top":0,"width":100,"height":100},"elements":[{"index":0,"role":"window","name":"Calculatrice","ancestors":[]},{"index":1,"role":"text","name":"L’affichage est 0","automationId":"CalculatorResults","runtimeId":[42,1],"ancestors":[0],"bounds":[10,10,50,20]}]}""")!.AsObject();
        Assert.False(McpServer.AlreadyDone(McpServer.NormalizeExpectation(shown, new JsonObject { ["element"] = "L’affichage est 0", ["field"] = "name", ["equals"] = "L’affichage est 0" })));
        Assert.True(McpServer.AlreadyDone(McpServer.NormalizeExpectation(shown, new JsonObject { ["element"] = "[1]", ["field"] = "name", ["equals"] = "L’affichage est 0" })));
        foreach (var empty in new[] { All(), All(JsonValue.Create("Saved")!) })
            Assert.Throws<InvalidOperationException>(() => McpServer.NormalizeExpectation(new JsonObject { ["elements"] = new JsonArray() }, empty));
    }

    [Fact]
    public void An_answer_carries_the_window_once()
    {
        JsonObject Text(string text) => new() { ["type"] = "text", ["text"] = text };
        var data = new JsonObject
        {
            ["status"] = "success", ["foregroundReturned"] = "not-taken",
            ["steps"] = new JsonArray(new JsonObject { ["status"] = "verified", ["mark"] = "✓", ["verified"] = null, ["trace"] = null, ["attempts"] = null }),
            ["observation"] = new JsonObject { ["elements"] = new JsonArray(new JsonObject { ["name"] = "Alpha" }) },
        };
        var act = McpServer.ForWire(new JsonObject { ["content"] = new JsonArray(Text("{\"status\":\"success\"}"), Text("window 1 \"Lab\" · observation obs-1\n[1] button \"Alpha\"")), ["structuredContent"] = data.DeepClone() }, declaresOutput: false);
        Assert.Null(act["structuredContent"]);
        SelfTest.Same("""{"status":"success","foregroundReturned":"not-taken","steps":[{"status":"verified","mark":"✓","verified":null}]}""", JsonNode.Parse(act["content"]![0]!["text"].S()));
        Assert.Contains("Alpha", act["content"]![1]!["text"].S());
        // Kept where MCP requires it, and for a refusal whose retry fields are not in its text.
        Assert.NotNull(McpServer.ForWire(new JsonObject { ["content"] = new JsonArray(Text("[]")), ["structuredContent"] = new JsonObject() }, declaresOutput: true)["structuredContent"]);
        Assert.NotNull(McpServer.ForWire(new JsonObject { ["content"] = new JsonArray(Text("busy")), ["isError"] = true, ["structuredContent"] = new JsonObject { ["retry_safe"] = true } }, declaresOutput: false)["structuredContent"]);
    }

    [Fact]
    public void An_element_line_says_what_the_json_said()
    {
        var element = JsonNode.Parse("""{"index":7,"role":"button","name":"Sept","automationId":"num7Button","disabled":false,"focused":false,"expanded":false,"accessKey":"Alt+S","flags":["offscreen"]}""")!.AsObject();
        Assert.Equal("[7] button \"Sept\" expanded=false offscreen id=num7Button key=\"Alt+S\"", McpServer.NativeLine(element, null));
        element["disabled"] = true;
        Assert.Contains(" disabled=true", McpServer.NativeLine(element, null));
        // A table's cells are whole up to 500 characters.
        var path = @"C:\Users\someone\Documents\a-long-folder-name\another-one\report-2026-final-version.pdf";
        Assert.Equal(["1. " + path], McpServer.TableLines(new JsonObject { ["rows"] = new JsonArray(new JsonArray(path)) }));
    }
}
