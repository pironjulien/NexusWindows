// The clipboard loan (commun/engine/Clipboard.cs) on a simulated clipboard: the user's real clipboard is never opened.
using System.Text;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class ClipboardLoanTests
{
    const uint UnicodeText = 13;
    static byte[] Bytes(string text) => Encoding.Unicode.GetBytes(text + "\u0000");

    sealed class Fake
    {
        public List<(uint Format, byte[] Bytes)> Content = [(UnicodeText, Bytes("user"))];
        public uint Sequence = 1;
        public int OpenFailures, PutFailures;
        public bool Unkeepable;
        public Action? WhileOpening, AfterClosing; // the user copying at that very moment, once
        static void Once(ref Action? action) { var now = action; action = null; now?.Invoke(); }
        public Clipboard.Os Os => new(
            Open: () => { if (OpenFailures > 0) { OpenFailures--; throw new InvalidOperationException("held"); } Once(ref WhileOpening); },
            Close: () => { Sequence++; Once(ref AfterClosing); },
            Empty: () => { Content = []; Sequence++; return true; },
            Put: (format, bytes) => { if (PutFailures > 0) { PutFailures--; throw new InvalidOperationException("refused"); } Content.Add((format, bytes)); Sequence++; },
            Sequence: () => Sequence,
            Keep: () => Unkeepable ? null : Content.ToList(),
            Text: () => Content.Where(c => c.Format == UnicodeText).Select(c => Encoding.Unicode.GetString(c.Bytes).TrimEnd('\u0000')).FirstOrDefault(),
            Private: () => false);
        public string? Text => Os.Text();
    }

    static string Status(JsonObject result) => result["status"]!.GetValue<string>();

    [Fact]
    public void A_give_back_that_fails_keeps_the_loan_and_the_next_try_returns_the_users_content()
    {
        var clipboard = new Fake();
        Assert.Equal("verified", Status(Clipboard.Write("task", clipboard.Os)));
        Assert.Equal("task", clipboard.Text);
        // Another application holds the clipboard: the loan was dropped here and the user's content lost for good.
        clipboard.OpenFailures = 1;
        Assert.Throws<InvalidOperationException>(() => Clipboard.Restore(clipboard.Os));
        Assert.True(Clipboard.Lending);
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("user", clipboard.Text);
        Assert.False(Clipboard.Lending);
        Assert.Equal("nothing-lent", Status(Clipboard.Restore(clipboard.Os)));
    }

    [Fact]
    public void A_give_back_refused_halfway_is_not_taken_for_a_newer_copy_of_the_user()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.PutFailures = 1;
        Assert.Throws<InvalidOperationException>(() => Clipboard.Restore(clipboard.Os));
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("user", clipboard.Text);
    }

    [Fact]
    public void A_write_that_fails_after_emptying_gives_the_users_content_back()
    {
        var clipboard = new Fake { PutFailures = 1 };
        Assert.Throws<InvalidOperationException>(() => Clipboard.Write("task", clipboard.Os));
        Assert.Null(clipboard.Text); // emptied, the task's text refused
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("user", clipboard.Text);
    }

    [Fact]
    public void Content_that_cannot_be_set_aside_is_left_in_the_clipboard()
    {
        var clipboard = new Fake { Unkeepable = true };
        var read = 0;
        Assert.Throws<GuardRailException>(() => Clipboard.Write("task", clipboard.Os with { Text = () => { read++; return "secret"; } }));
        Assert.Equal(0, read); // refused: the content is not even read
        Assert.Equal("user", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void A_newer_copy_of_the_user_always_wins()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++;
        Assert.Equal("kept-newer-copy", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void A_copy_made_while_the_give_back_waits_for_the_clipboard_wins()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.WhileOpening = () => { clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++; };
        Assert.Equal("kept-newer-copy", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
        Assert.False(Clipboard.Lending);
    }

    [Fact]
    public void A_copy_made_while_a_second_write_waits_for_the_clipboard_is_the_one_given_back()
    {
        var clipboard = new Fake();
        Clipboard.Write("task", clipboard.Os);
        clipboard.WhileOpening = () => { clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++; };
        Assert.Equal("verified", Status(Clipboard.Write("task again", clipboard.Os)));
        Assert.Equal("given-back", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
    }

    [Fact]
    public void A_copy_made_right_after_the_task_closed_the_clipboard_is_not_taken_for_the_tasks_own()
    {
        var clipboard = new Fake();
        clipboard.AfterClosing = () => { clipboard.Content = [(UnicodeText, Bytes("newer"))]; clipboard.Sequence++; };
        Clipboard.Write("task", clipboard.Os);
        Assert.Equal("kept-newer-copy", Status(Clipboard.Restore(clipboard.Os)));
        Assert.Equal("newer", clipboard.Text);
    }
}
