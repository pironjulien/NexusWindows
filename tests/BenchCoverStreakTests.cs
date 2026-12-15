using NexusCompare;

namespace NexusWindows.Tests;

// 15/12/2026: once the bench could no longer give the user's window the foreground back, it went through 86 more trials,
// all invalid the same way. It now stops after 3 in a row, with the reason.
public class BenchCoverStreakTests
{
    const string Invalid = "bench: InvalidOperationException: " + CoverStreak.Marker + ". at NexusCompare.WaaScene.Cover(IntPtr hwnd)";

    [Fact]
    public void The_run_stops_after_three_trials_in_a_row_where_the_users_window_could_not_be_given_back()
    {
        var streak = new CoverStreak();
        Assert.False(streak.Stop(Invalid));
        Assert.False(streak.Stop(Invalid));
        // A trial that ran (or was invalid for another reason) starts the count again.
        Assert.False(streak.Stop(null));
        Assert.False(streak.Stop("bench: the window \"Options des dossiers\" did not appear"));
        Assert.False(streak.Stop(Invalid));
        Assert.False(streak.Stop(Invalid));
        Assert.True(streak.Stop(Invalid));
        Assert.Contains("3 trials in a row", streak.Reason, StringComparison.Ordinal);
    }
}
