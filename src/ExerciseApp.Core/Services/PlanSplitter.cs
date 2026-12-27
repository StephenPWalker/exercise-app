using ExerciseApp.Core.Models;
using static ExerciseApp.Core.Models.MuscleGroup;

namespace ExerciseApp.Core.Services;

/// <summary>Divides the chosen muscles across the training days of a week.</summary>
public static class PlanSplitter
{
    public const int MaxDays = 7;
    private const int MaxSessionsPerMuscle = 3;

    // Related muscles are kept adjacent so each day has a coherent theme (push / pull / legs / core).
    private static readonly MuscleGroup[] Order =
    [
        Chest, Shoulders, Triceps,
        Lats, Traps, Biceps, Forearms,
        Quads, Glutes, Hamstrings, Calves,
        Abs, Obliques, LowerBack,
    ];

    /// <summary>
    /// Returns the muscles to train on each day. Muscles are split into at most <paramref name="days"/> themed groups
    /// that rotate through the week, so repeats of the same group are never on consecutive days.
    /// </summary>
    public static (IReadOnlyList<IReadOnlyList<MuscleGroup>> Days, IReadOnlyList<string> Notes) Split(
        IReadOnlyCollection<MuscleGroup> muscles, int days)
    {
        var ordered = Order.Where(muscles.Contains).ToList();
        if (ordered.Count == 0) throw new ArgumentException("Select at least one muscle group.", nameof(muscles));

        days = Math.Clamp(days, 1, MaxDays);
        if (days == 1) return ([ordered], []);

        var groups = Math.Min(days, ordered.Count);
        var sessions = Math.Min(days, groups * MaxSessionsPerMuscle);

        // Balanced contiguous chunks, e.g. 14 muscles in 3 groups -> 5, 5, 4.
        var chunks = new List<IReadOnlyList<MuscleGroup>>();
        var start = 0;
        for (var g = 0; g < groups; g++)
        {
            var size = ordered.Count / groups + (g < ordered.Count % groups ? 1 : 0);
            chunks.Add(ordered.GetRange(start, size));
            start += size;
        }

        var plan = Enumerable.Range(0, sessions).Select(d => chunks[d % groups]).ToList();

        var notes = new List<string>();
        if (sessions < days)
            notes.Add($"Limited to {sessions} sessions: training these muscles more often than {MaxSessionsPerMuscle}× a week leaves too little time to recover.");
        notes.Add(groups == 1
            ? "Leave at least one rest day between sessions."
            : "Spread the days across your week and leave at least one rest day between sessions that train the same muscles.");
        return (plan, notes);
    }
}
