// Bench of 16/12/2026: Notepad's Ctrl+S took 1.4 s, 0.5 s of it holding the simulated Ctrl for the posted keys and
// 0.3 s watching the foreground; Cua Driver, which brings Notepad in front to press the keys, took 1.39 s. A shortcut
// that the window's own accelerator table maps to a command of its menu bar is now posted as that command, the way
// the application's accelerator sends it, with no keyboard state to hold. The menu bar walk also read the item count
// of a submenu of 8 to 15 items as a separator and hid Notepad's whole File menu. The 300 ms foreground watch after a
// posted shortcut now runs beside the step's proof (its saved file) instead of before it.
using System.Runtime.InteropServices;

namespace NexusWindows.Tests;

public class AcceleratorCommandTests
{
    [DllImport("user32.dll")] static extern nint CreateMenu();
    [DllImport("user32.dll")] static extern nint CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenuW(nint menu, uint flags, nint id, string? item);
    [DllImport("user32.dll")] static extern bool DestroyMenu(nint menu);

    static Accelerators.Entry Virtual(ushort flags, int vk, ushort id) => new((ushort)(0x01 | flags), (ushort)vk, id);

    [Fact]
    public void A_ctrl_or_ctrl_shift_shortcut_maps_to_its_single_command()
    {
        Accelerators.Entry[] table = [Virtual(0x08, 'S', 3), Virtual(0x08 | 0x04, 'S', 4), Virtual(0x08, 'A', 25), new(0x08, 0x13, 9)];
        Assert.Equal((ushort)3, Accelerators.CommandFor(table, [Keys.VK_CONTROL], 'S'));
        Assert.Equal((ushort)4, Accelerators.CommandFor(table, [Keys.VK_CONTROL, Keys.VK_SHIFT], 'S'));
        Assert.Null(Accelerators.CommandFor(table, [Keys.VK_SHIFT], 'S')); // not in the table
        Assert.Null(Accelerators.CommandFor(table, [Keys.VK_CONTROL], 'Z'));
        // Alt keeps its own route; two tables that disagree leave the shortcut to the keys.
        Assert.Null(Accelerators.CommandFor([Virtual(0x10, 'F', 7)], [0x12], 'F'));
        Assert.Null(Accelerators.CommandFor([Virtual(0x08, 'S', 3), Virtual(0x08, 'S', 5)], [Keys.VK_CONTROL], 'S'));
        Assert.Equal((ushort)3, Accelerators.CommandFor([Virtual(0x08, 'S', 3), Virtual(0x08, 'S', 3)], [Keys.VK_CONTROL], 'S'));
    }

    [Fact]
    public void The_accelerator_table_is_read_from_the_executable_as_data()
    {
        var notepad = Path.Combine(Environment.SystemDirectory, "notepad.exe");
        Assert.SkipUnless(File.Exists(notepad), "No notepad.exe on this Windows");
        var table = Accelerators.Read(notepad);
        Assert.SkipWhen(table.Length == 0, "This notepad.exe carries no accelerator table (the Store Notepad's launcher)");
        Assert.NotNull(Accelerators.CommandFor(table, [Keys.VK_CONTROL], 'S'));
    }

    // The 300 ms watch after a posted shortcut runs beside the step's proof and is collected after it: counted from the
    // gesture, it is over when the proof took longer (no second wait), and still watched in full right after the gesture.
    [Fact]
    public void The_posted_gesture_watch_counts_from_the_gesture_not_from_its_collection()
    {
        var front = (Win32.GetForegroundWindow(), new Win32.Point(), 0u);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal((false, (string?)null), Program.WatchPosted(front.Item1, front, System.Diagnostics.Stopwatch.GetTimestamp() - System.Diagnostics.Stopwatch.Frequency));
        Assert.True(clock.ElapsedMilliseconds < 50, $"{clock.ElapsedMilliseconds} ms");
        clock.Restart();
        Program.WatchPosted(front.Item1, front, System.Diagnostics.Stopwatch.GetTimestamp());
        Assert.InRange(clock.ElapsedMilliseconds, Program.PostedWatchMs - 5, Program.PostedWatchMs + 150);
        Assert.Null(Program.FinishPostedWatch()); // nothing pending in this process
    }

    [Fact]
    public void A_submenu_of_ten_items_is_walked_not_taken_for_a_separator()
    {
        var bar = CreateMenu();
        var file = CreatePopupMenu();
        try
        {
            for (var i = 1; i <= 9; i++) AppendMenuW(file, 0, i, $"Command {i}\tCtrl+{i}");
            AppendMenuW(file, 0x800 /* MF_SEPARATOR */, 0, null);
            AppendMenuW(bar, 0x10 /* MF_POPUP */, file, "&File");
            var commands = Program.MenuCommands(bar);
            Assert.Equal(9, commands.Count);
            Assert.Equal(["File", "Command 3"], commands.Single(c => c.Id == 3).Path);
        }
        finally { DestroyMenu(bar); }
    }
}
