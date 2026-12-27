namespace ExerciseApp.Core.Services;

/// <summary>Helpers for choosing and laying out training weekdays (weeks start on Monday).</summary>
public static class WeekSchedule
{
    public static readonly IReadOnlyList<DayOfWeek> Week =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    /// <summary>Distinct weekdays in Monday-first order.</summary>
    public static IReadOnlyList<DayOfWeek> Normalize(IEnumerable<DayOfWeek> days)
    {
        var set = days.ToHashSet();
        return Week.Where(set.Contains).ToList();
    }

    /// <summary>A sensible spread of <paramref name="count"/> days with rest between them.</summary>
    public static IReadOnlyList<DayOfWeek> Default(int count) => Math.Clamp(count, 1, 7) switch
    {
        1 => [DayOfWeek.Monday],
        2 => [DayOfWeek.Monday, DayOfWeek.Thursday],
        3 => [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday],
        4 => [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday],
        5 => [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
        6 => Week.Take(6).ToList(),
        _ => Week,
    };

    /// <summary>Picks <paramref name="count"/> of the days as evenly spaced as possible.</summary>
    public static IReadOnlyList<DayOfWeek> Spread(IReadOnlyList<DayOfWeek> days, int count)
    {
        if (count >= days.Count) return days;
        if (count <= 1) return [days[0]];
        return Enumerable.Range(0, count)
            .Select(i => days[(int)Math.Round(i * (days.Count - 1.0) / (count - 1))])
            .ToList();
    }

    /// <summary>True when the two weekdays are next to each other (Sunday and Monday count, since the week repeats).</summary>
    public static bool AreConsecutive(DayOfWeek a, DayOfWeek b)
    {
        var diff = Math.Abs(Array.IndexOf(Week.ToArray(), a) - Array.IndexOf(Week.ToArray(), b));
        return diff == 1 || diff == 6;
    }

    public static string Short(DayOfWeek d) => d.ToString()[..3];
}
