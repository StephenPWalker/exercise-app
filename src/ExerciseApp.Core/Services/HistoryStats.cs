using ExerciseApp.Core.Models;

namespace ExerciseApp.Core.Services;

public static class HistoryStats
{
    public static int WorkoutsInLastDays(IEnumerable<HistoryEntry> history, int days, DateTime now) =>
        history.Count(h => h.Date >= now.Date.AddDays(-(days - 1)) && h.Date <= now);

    /// <summary>The most recent date each muscle was trained, newest first.</summary>
    public static IReadOnlyList<(MuscleGroup Muscle, DateTime Date)> LastTrained(IEnumerable<HistoryEntry> history)
    {
        var last = new Dictionary<MuscleGroup, DateTime>();
        foreach (var h in history)
            foreach (var m in h.Muscles)
                if (!last.TryGetValue(m, out var d) || h.Date > d) last[m] = h.Date;
        return last.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)).ToList();
    }

    /// <summary>"today", "yesterday", "3 days ago"… using calendar days, not 24-hour blocks.</summary>
    public static string DaysAgo(DateTime date, DateTime now)
    {
        var d = (now.Date - date.Date).Days;
        return d switch { <= 0 => "today", 1 => "yesterday", _ => $"{d} days ago" };
    }

    /// <summary>
    /// Which of <paramref name="muscles"/> were trained today or yesterday, i.e. probably still recovering
    /// (muscles generally need about 48 hours between hard sessions).
    /// </summary>
    public static IReadOnlyList<(MuscleGroup Muscle, DateTime Date)> StillRecovering(
        IEnumerable<HistoryEntry> history, IEnumerable<MuscleGroup> muscles, DateTime now)
    {
        var wanted = muscles.ToHashSet();
        return LastTrained(history)
            .Where(t => wanted.Contains(t.Muscle) && (now.Date - t.Date.Date).Days is >= 0 and <= 1)
            .ToList();
    }
}
