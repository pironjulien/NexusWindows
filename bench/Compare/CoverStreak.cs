namespace NexusCompare;

/// <summary>Trials in a row where the bench could not give the user's window the foreground back before the trial. Past
/// a few, every following trial is invalid the same way: the run stops with that reason instead of going through them
/// (15/12/2026: after the sandbox client released every modifier key at once, 86 trials of 105 ended invalid that way).</summary>
internal sealed class CoverStreak(int limit = 3)
{
    public const string Marker = "The user window could not take the foreground back";
    int streak;

    /// <summary>Records a trial's outcome (its invalidity detail, or null for a trial that ran); true when the run must stop.</summary>
    public bool Stop(string? invalidDetail)
    {
        streak = invalidDetail?.Contains(Marker, StringComparison.Ordinal) == true ? streak + 1 : 0;
        return streak >= limit;
    }

    public string Reason => $"stopped: the bench could not give the user's window the foreground back in {streak} trials in a row; nothing measured after that is valid. Look at the sandbox session (input desktop, keyboard state) and run again.";
}
