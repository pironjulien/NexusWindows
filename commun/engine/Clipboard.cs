using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

// Windows clipboard (31/10, idea taken from agent-desktop), same rights for the three profiles: reads the text and the
// copied files, writes text that is read back. Writing is a LOAN (the "invisible" axis): the user's content is set
// aside, format by format, and given back once the task's Ctrl+V is read back in its field (McpPastedLoan.cs), on
// restore, or alone after 61.8 s at the latest, never if they copied something meanwhile; refused while their clipboard
// holds private content. Content its author marks as sensitive (password managers: formats
// ExcludeClipboardContentFromMonitorProcessing / CanIncludeInClipboardHistory = 0) is never read; security codes are
// masked as in notifications. What the agent writes is an ordinary copy: marking it out of the history would make it
// pass for a secret, unreadable at the next read-back (real trial of 31/10).
static partial class Clipboard
{
    const uint CfUnicodeText = 13, CfHdrop = 15, CfDib = 8, GmemMoveable = 0x2;
    const int MaxText = 32768;
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenClipboard(nint owner);
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseClipboard();
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EmptyClipboard();
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsClipboardFormatAvailable(uint format);
    [LibraryImport("user32.dll")] private static partial nint GetClipboardData(uint format);
    [LibraryImport("user32.dll")] private static partial nint SetClipboardData(uint format, nint data);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial uint RegisterClipboardFormatW(string name);
    [LibraryImport("kernel32.dll")] private static partial nint GlobalAlloc(uint flags, nuint bytes);
    [LibraryImport("kernel32.dll")] private static partial nint GlobalLock(nint memory);
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalUnlock(nint memory);
    [LibraryImport("kernel32.dll")] private static partial nint GlobalFree(nint memory);
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial uint DragQueryFileW(nint drop, uint index, [Out] char[]? file, uint length);
    [LibraryImport("user32.dll")] private static partial uint EnumClipboardFormats(uint format);
    [LibraryImport("user32.dll")] private static partial uint GetClipboardSequenceNumber();
    [LibraryImport("kernel32.dll")] private static partial nuint GlobalSize(nint memory);
    // GDI or owner-drawn formats are no memory blocks; Windows synthesizes CF_BITMAP and metafiles from what is kept.
    static readonly HashSet<uint> NotMemory = [2, 3, 9, 14, 0x80, 0x82, 0x83, 0x8E];
    public const int LendMs = 61_800;
    static readonly object Gate = new();
    static List<(uint Format, byte[] Bytes)>? lent; static uint lentSequence; static string? lentText; static Os? lentOs; static object? lentOwner; static long lentUntil; static Timer? giveBack;

    static readonly uint Exclude = RegisterClipboardFormatW("ExcludeClipboardContentFromMonitorProcessing");
    static readonly uint History = RegisterClipboardFormatW("CanIncludeInClipboardHistory");

    static void Open()
    {
        // Another application may hold the clipboard for a few milliseconds.
        for (var attempt = 0; attempt < 20; attempt++) { if (OpenClipboard(0)) return; Thread.Sleep(25); }
        throw new InvalidOperationException("The clipboard is held by another application; nothing was read or written");
    }
    static bool Denied(uint format)
    {
        if (!IsClipboardFormatAvailable(format)) return false;
        var data = GetClipboardData(format); var locked = data == 0 ? 0 : GlobalLock(data);
        try { return locked == 0 || Marshal.ReadInt32(locked) == 0; } finally { if (locked != 0) GlobalUnlock(data); }
    }
    static string? Text()
    {
        if (!IsClipboardFormatAvailable(CfUnicodeText)) return null;
        var data = GetClipboardData(CfUnicodeText); var locked = data == 0 ? 0 : GlobalLock(data);
        if (locked == 0) return null;
        try { return Marshal.PtrToStringUni(locked); } finally { GlobalUnlock(data); }
    }

    /// <summary>The files on the clipboard and whether they were cut (Preferred DropEffect = move), read without
    /// changing anything; null when it holds no files or private content.</summary>
    internal static (List<string> Files, bool Cut)? FileDrop()
    {
        Open();
        try
        {
            if (IsClipboardFormatAvailable(Exclude) || !IsClipboardFormatAvailable(CfHdrop) || GetClipboardData(CfHdrop) is not (var drop and not 0)) return null;
            var files = new List<string>();
            for (uint i = 0, count = DragQueryFileW(drop, 0xFFFFFFFF, null, 0); i < count; i++)
            {
                var buffer = new char[DragQueryFileW(drop, i, null, 0) + 1];
                DragQueryFileW(drop, i, buffer, (uint)buffer.Length); files.Add(new string(buffer).TrimEnd('\0'));
            }
            var cut = false;
            var effect = RegisterClipboardFormatW("Preferred DropEffect");
            if (IsClipboardFormatAvailable(effect) && GetClipboardData(effect) is var data and not 0 && GlobalLock(data) is var locked and not 0)
            {
                try { cut = (Marshal.ReadInt32(locked) & 2) != 0 && (Marshal.ReadInt32(locked) & 1) == 0; } finally { GlobalUnlock(data); }
            }
            return files.Count == 0 ? null : (files, cut);
        }
        finally { CloseClipboard(); }
    }

    public static JsonObject Read()
    {
        Open();
        try
        {
            if (IsClipboardFormatAvailable(Exclude) || Denied(History))
                return new JsonObject { ["sensitive"] = true, ["note"] = "The application that copied this content marked it private (password manager); it is not read." };
            var result = new JsonObject();
            if (Text() is { } text)
            {
                result["truncated"] = text.Length > MaxText;
                result["text"] = Notifications.Mask(text.Length > MaxText ? text[..MaxText] : text, "");
            }
            if (IsClipboardFormatAvailable(CfHdrop) && GetClipboardData(CfHdrop) is var drop and not 0)
            {
                var files = new JsonArray();
                for (uint i = 0, count = DragQueryFileW(drop, 0xFFFFFFFF, null, 0); i < count; i++)
                {
                    var buffer = new char[DragQueryFileW(drop, i, null, 0) + 1];
                    DragQueryFileW(drop, i, buffer, (uint)buffer.Length); files.Add(EngineJson.Node(new string(buffer).TrimEnd('\0')));
                }
                result["files"] = files;
            }
            if (IsClipboardFormatAvailable(CfDib)) result["image"] = true;
            if (result.Count == 0) result["empty"] = true;
            return result;
        }
        finally { CloseClipboard(); }
    }

    static void Put(uint format, byte[] bytes)
    {
        var memory = GlobalAlloc(GmemMoveable, (nuint)bytes.Length);
        if (memory == 0) throw new InvalidOperationException("Clipboard memory unavailable");
        var locked = GlobalLock(memory);
        if (locked == 0) { GlobalFree(memory); throw new InvalidOperationException("Clipboard memory unavailable"); }
        Marshal.Copy(bytes, 0, locked, bytes.Length); GlobalUnlock(memory);
        // After a successful SetClipboardData, the system owns the memory.
        if (SetClipboardData(format, memory) == 0) { GlobalFree(memory); throw new InvalidOperationException("The clipboard refused the content"); }
    }

    // The system calls of a loan, replaced in the tests: the loan is never tried on the user's real clipboard there.
    internal sealed record Os(Action Open, Action Close, Func<bool> Empty, Action<uint, byte[]> Put, Func<uint> Sequence,
        Func<List<(uint Format, byte[] Bytes)>?> Keep, Func<string?> Text, Func<bool> Private);
    static readonly Os Real = new(Open, () => CloseClipboard(), EmptyClipboard, Put, GetClipboardSequenceNumber, Keep, Text,
        () => IsClipboardFormatAvailable(Exclude) || Denied(History));
    internal static int RetryMs = 2_000;
    internal static Func<long> Clock = () => Environment.TickCount64; // replaced in the tests
    const int MaxRetries = 10;
    static int retries;
    internal static bool Lending { get { lock (Gate) return lent != null; } }
    /// <summary>The task's text while the clipboard is lent to this conversation, null otherwise.</summary>
    internal static string? LentText(object owner) { lock (Gate) return LentBy(owner) ? lentText : null; }
    /// <summary>Whether this conversation (its SessionState) lent the clipboard its text.</summary>
    internal static bool LentBy(object owner) { lock (Gate) return lent != null && lentOwner == owner; }
    /// <summary>Another conversation of this server (McpConversations.cs) has its text in the clipboard: read, written over or
    /// pasted, it would reach the wrong task; copied over, that task would paste the copy. A copy the user made since has
    /// already ended that loan. Past its time, a loan whose give-back failed is tried once more instead: its own conversation
    /// may be over, and the timer gives up after a few tries.</summary>
    internal static void RequireNotLentElsewhere(object? owner)
    {
        lock (Gate)
        {
            if (lent == null || lentOwner == null || lentOwner == owner || lentOs!.Sequence() != lentSequence) return;
            if (Overdue) try { Restore(lentOs); return; } catch (InvalidOperationException) { /* Still not given back: refused below. */ }
            throw new ActionRefusedException("The clipboard holds the text of another conversation for a minute at most; nothing was read, written, copied or pasted. Try again then");
        }
    }

    static void Arm(Os os, int delay)
    {
        giveBack?.Dispose();
        giveBack = new Timer(_ => { try { Restore(os); } catch { /* Restore keeps the loan and arms the next try itself. */ } }, null, delay, Timeout.Infinite);
    }

    public static JsonObject Write(string text, object owner) => Write(text, Real, owner);

    internal static JsonObject Write(string text, Os os, object? owner = null)
    {
        if (text.Length > MaxText) throw new ActionRefusedException($"Text longer than {MaxText} characters; nothing was written");
        EmergencyStop.ThrowIfStopped();
        lock (Gate)
        {
            RequireNotLentElsewhere(owner);
            var verified = false; var written = false;
            os.Open();
            try
            {
                // A lend still running keeps the user's original content, never the task's own earlier text.
                if (lent != null && CopiedSince(os)) { lent = null; giveBack?.Dispose(); giveBack = null; }
                if (lent == null)
                {
                    if (os.Private())
                        throw new GuardRailException("The user's clipboard holds private content (password manager); nothing was written");
                    // Content that cannot be set aside (a metafile alone, a format its owner does not render) would be
                    // lost for good: the clipboard is left as it is.
                    lent = os.Keep() ?? throw new GuardRailException("The user's clipboard holds content that cannot be set aside and given back; nothing was written");
                    lentOs = os;
                }
                lentOwner = owner; lentUntil = Clock() + LendMs;
                if (!os.Empty()) throw new InvalidOperationException("The clipboard could not be emptied; nothing was written");
                os.Put(CfUnicodeText, System.Text.Encoding.Unicode.GetBytes(text + "\0"));
                verified = os.Text() == text;
                written = true;
            }
            finally
            {
                lentText = lent != null ? os.Text() : null; // refused: private content is not even read
                os.Close();
                // Read after closing: closing the clipboard advances its sequence (live test of 31/10 took the task's own
                // write for a newer copy and kept the user's content aside).
                if (lent != null) { lentSequence = os.Sequence(); retries = 0; Arm(os, written ? LendMs : RetryMs); }
            }
            return new JsonObject { ["status"] = verified ? "verified" : "unknown", ["verified"] = verified, ["length"] = text.Length, ["givenBackInMs"] = LendMs };
        }
    }

    // Null: formats are there and none could be copied aside.
    static List<(uint Format, byte[] Bytes)>? Keep()
    {
        var kept = new List<(uint, byte[])>(); var present = 0;
        for (var format = EnumClipboardFormats(0); format != 0; format = EnumClipboardFormats(format))
        {
            present++;
            if (NotMemory.Contains(format)) continue;
            var data = GetClipboardData(format); var size = data == 0 ? 0 : (long)GlobalSize(data);
            if (size <= 0) continue;
            var locked = GlobalLock(data); if (locked == 0) continue;
            try { var bytes = new byte[size]; Marshal.Copy(locked, bytes, 0, (int)size); kept.Add((format, bytes)); } finally { GlobalUnlock(data); }
        }
        return present > 0 && kept.Count == 0 ? null : kept;
    }

    // Whether someone copied since the loan. Read while the clipboard is open, when nobody else can write: the wait for it can
    // last half a second, and a copy made meanwhile was emptied with the task's text (28/12/2026). The text is compared too:
    // the loan's sequence is read after closing, so a copy made in between carries that very number.
    static bool CopiedSince(Os os) => os.Sequence() != lentSequence || os.Text() != lentText;

    // Gives the user's content back, unless someone copied after the task's text (their newer copy wins). The loan is
    // closed only once everything is back: a clipboard held by another application, or a refused format, keeps it and
    // arms another try (it was dropped at the first failure, and the user's content with it).
    public static JsonObject Restore() => Restore(Real);
    /// <summary>The same, once the task's text has been pasted; null when that text is no longer the one lent.</summary>
    internal static JsonObject? RestorePasted(string text, object owner) { lock (Gate) return Returnable(owner) && lentText == text ? Restore(lentOs!) : null; }
    /// <summary>The end of this conversation's own loan; another conversation's goes on.</summary>
    internal static JsonObject RestoreFor(object owner)
    {
        lock (Gate) return Returnable(owner) ? Restore(lentOs!) : new JsonObject { ["status"] = "nothing-lent" };
    }
    static bool Overdue => Clock() >= lentUntil;
    static bool Returnable(object owner) => lent != null && (lentOwner == null || lentOwner == owner || Overdue);

    internal static JsonObject Restore(Os os)
    {
        lock (Gate)
        {
            giveBack?.Dispose(); giveBack = null;
            if (lent == null) return new JsonObject { ["status"] = "nothing-lent" };
            var opened = false;
            try
            {
                os.Open(); opened = true;
                try
                {
                    if (CopiedSince(os))
                    {
                        lent = null; lentText = null;
                        return new JsonObject { ["status"] = "kept-newer-copy", ["note"] = "The clipboard changed after the task's text; that newer content stays." };
                    }
                    if (!os.Empty()) throw new InvalidOperationException("The clipboard could not be emptied; the user's content was not given back");
                    lentOwner = null; // the task's text is gone: no conversation waits for it, even if a format is refused below
                    foreach (var (format, bytes) in lent) os.Put(format, bytes);
                }
                finally { if (lent != null) lentText = os.Text(); os.Close(); }
            }
            catch
            {
                // What this attempt changed is the loan's own state, not a newer copy of the user's.
                if (opened) lentSequence = os.Sequence();
                if (retries++ < MaxRetries) Arm(os, RetryMs);
                throw;
            }
            var count = lent.Count; lent = null; lentText = null;
            return new JsonObject { ["status"] = "given-back", ["formats"] = count };
        }
    }

    static Clipboard() => AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Restore(); } catch { /* Best effort at exit. */ } };
}
