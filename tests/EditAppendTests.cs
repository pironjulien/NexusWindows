using System.Reflection;
using System.Runtime.InteropServices;

namespace NexusWindows.Tests;

// Real, hidden Win32 edit controls: no focus, visible window or input on the user's desktop.
[Collection("Engine")]
public class EditAppendTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(nint window);

    static Outcome EditReplace(nint edit, string text, bool replaceAll) =>
        (Outcome)typeof(Program).GetMethod("EditReplace", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [edit, text, replaceAll])!;

    // Bench of 13/12/2026: in a document just opened in Notepad the caret is at the start, and typeText put its text
    // before the existing one, while the tool promises "appended at the end".
    [Theory]
    [InlineData(0x44u /* ES_MULTILINE | ES_AUTOVSCROLL */, "Bench note\r\n", "nexuswindows-1", "Bench note\r\nnexuswindows-1")]
    [InlineData(0x80u /* ES_AUTOHSCROLL */, "Name", " added", "Name added")]
    public void Typed_text_is_appended_at_the_end_whatever_the_caret(uint style, string initial, string typed, string expected)
    {
        var root = CreateWindowExW(0, "STATIC", "NexusWindows hidden edit test", 0, 0, 0, 300, 200, 0, 0, 0, 0);
        Assert.NotEqual(0, root);
        try
        {
            var edit = CreateWindowExW(0, "EDIT", "", 0x40000000u | style, 0, 0, 280, 150, root, 0, 0, 0);
            Assert.NotEqual(0, edit);
            Assert.NotNull(Win32.SendText(edit, 0x000C /* WM_SETTEXT */, 0, initial));
            Assert.NotNull(Win32.Send(edit, Win32.EM_SETSEL, 0, 0)); // caret at the start, as in a document just opened
            var result = EditReplace(edit, typed, replaceAll: false);
            Assert.Equal(expected, Win32.WindowText(edit));
            Assert.Equal("applied", result.Effect);
        }
        finally { DestroyWindow(root); }
    }

    [Fact]
    public void Typed_text_inserted_elsewhere_is_not_reported_as_applied()
    {
        var root = CreateWindowExW(0, "STATIC", "NexusWindows hidden edit test", 0, 0, 0, 300, 200, 0, 0, 0, 0);
        Assert.NotEqual(0, root);
        try
        {
            var edit = CreateWindowExW(0, "EDIT", "", 0x40000000u | 0x80u, 0, 0, 280, 30, root, 0, 0, 0);
            Assert.NotEqual(0, edit);
            Assert.NotNull(Win32.SendText(edit, 0x000C /* WM_SETTEXT */, 0, "abc"));
            // A field limited to its current length takes nothing: the effect is none, never applied.
            Assert.NotNull(Win32.Send(edit, 0x00C5 /* EM_LIMITTEXT */, 3));
            Assert.Equal("none", EditReplace(edit, "def", replaceAll: false).Effect);
        }
        finally { DestroyWindow(root); }
    }
}
