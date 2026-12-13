using System.Diagnostics;

namespace NexusWindows.Tests;

// Bench of 13/12/2026: every act waited a fixed 300 ms before reading the window it returns. It now reads until the
// window is stable, with the same 300 ms cap for a window still changing.
public class ActSettleTests
{
    [Fact]
    public void A_settled_window_is_returned_without_waiting_the_cap()
    {
        var reads = 0;
        var clock = Stopwatch.StartNew();
        Assert.True(McpServer.WaitWindowSettled(() => { reads++; return "same"; }, McpServer.SettleCapMs));
        Assert.Equal(2, reads);
        Assert.True(clock.ElapsedMilliseconds < McpServer.SettleCapMs);
    }

    [Fact]
    public void A_window_still_changing_is_read_until_the_cap()
    {
        var reads = 0;
        var clock = Stopwatch.StartNew();
        Assert.False(McpServer.WaitWindowSettled(() => (++reads).ToString(System.Globalization.CultureInfo.InvariantCulture), McpServer.SettleCapMs));
        Assert.True(clock.ElapsedMilliseconds >= McpServer.SettleCapMs);
        Assert.True(reads >= 3);
    }

    [Fact]
    public void A_window_that_settles_late_is_read_until_it_settles()
    {
        var reads = 0;
        Assert.True(McpServer.WaitWindowSettled(() => ++reads < 3 ? reads.ToString(System.Globalization.CultureInfo.InvariantCulture) : "dialog open", McpServer.SettleCapMs));
        Assert.Equal(4, reads);
    }
}
