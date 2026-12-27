using System.Text.RegularExpressions;
using ExerciseApp.Core.Data;
using ExerciseApp.Core.Models;

namespace ExerciseApp.Core.Services;

/// <summary>Assembles a <see cref="Routine"/> (titles, warm-up, cool-down, notes, timing) from a list of exercises.</summary>
public static partial class RoutineBuilder
{
    public const int WarmUpMinutes = 5;
    public const int CoolDownMinutes = 5;
    private const int SetupSecondsPerExercise = 20;
    private const int SecondsPerRep = 3;
    private const int TimedHoldSeconds = 30;

    public static Routine Assemble(IReadOnlyCollection<MuscleGroup> muscles, IReadOnlyList<RoutineExercise> exercises,
        Goal goal, string? dayLabel = null, IReadOnlyList<MuscleGroup>? injured = null)
    {
        var ms = muscles.Distinct().OrderBy(m => m).ToList();
        var uncovered = ms.Where(m => !exercises.Any(e => e.Exercise.Primary.Contains(m))).ToList();
        var seconds = exercises.Sum(Seconds);
        return new Routine(
            Title: BuildTitle(ms, goal),
            Muscles: ms,
            Goal: goal,
            WarmUp: BuildWarmUp(ms, exercises),
            Exercises: exercises,
            CoolDown: BuildCoolDown(ms),
            EstimatedMinutes: (int)Math.Round(seconds / 60.0) + WarmUpMinutes + CoolDownMinutes,
            Notes: BuildNotes(goal, uncovered, injured is { Count: > 0 }),
            DayLabel: dayLabel,
            Injured: injured);
    }

    /// <summary>Estimated seconds to complete an exercise: setup plus every set and its rest.</summary>
    public static int Seconds(RoutineExercise e)
    {
        var work = e.Exercise.Timed ? TimedHoldSeconds : AverageReps(e.Reps) * SecondsPerRep;
        return SetupSecondsPerExercise + e.Sets * (work + e.RestSeconds);
    }

    /// <summary>Midpoint of a rep range such as "8-12"; 10 if it can't be read.</summary>
    public static int AverageReps(string reps)
    {
        var nums = Digits().Matches(reps).Select(m => int.Parse(m.Value)).ToList();
        return nums.Count == 0 ? 10 : (int)Math.Round(nums.Average());
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    private static string BuildTitle(List<MuscleGroup> muscles, Goal goal)
    {
        var names = muscles.Count <= 3
            ? string.Join(" & ", muscles.Select(m => m.DisplayName()))
            : $"{muscles.Count}-Muscle Focus";
        var style = goal switch { Goal.Strength => "Strength", Goal.Endurance => "Endurance", _ => "Muscle-Building" };
        return $"{names} — {style} Workout";
    }

    private static List<string> BuildWarmUp(List<MuscleGroup> muscles, IReadOnlyList<RoutineExercise> exercises)
    {
        var list = new List<string> { "3 min easy cardio (brisk walk, bike, jump rope or jumping jacks)" };
        list.AddRange(muscles.Select(m => ExerciseLibrary.WarmUps[m]));
        if (exercises.Count > 0)
            list.Add($"1–2 light ramp-up sets of {exercises[0].Exercise.Name} before your working sets");
        return list;
    }

    private static List<string> BuildCoolDown(List<MuscleGroup> muscles)
    {
        var list = muscles.Select(m => ExerciseLibrary.Stretches[m]).ToList();
        list.Add("Slow nasal breathing for 1 min to bring your heart rate down");
        return list;
    }

    /// <summary>Why a muscle ended up without exercises; shared by day notes and plan notes.</summary>
    public static string CoverageReason(bool hasInjuries) => hasInjuries
        ? "your marked injuries rule out the exercises that work them (even as helper muscles), or the equipment, level or time doesn't allow it. Add equipment, lengthen the session, or train them in a separate workout."
        : "add equipment, lengthen the session, or train them in a separate workout.";

    private static List<string> BuildNotes(Goal goal, List<MuscleGroup> uncovered, bool hasInjuries)
    {
        var notes = new List<string>();
        if (uncovered.Count > 0)
            notes.Add($"Couldn't fit {string.Join(", ", uncovered.Select(m => m.DisplayName()))}: {CoverageReason(hasInjuries)}");
        notes.Add(goal switch
        {
            Goal.Strength => "Use a weight that leaves 1–2 reps in reserve. When you hit the top of the rep range on every set, add a little weight.",
            Goal.Endurance => "Use light-to-moderate loads and keep form crisp as you fatigue. Add reps each week before adding weight.",
            _ => "Choose weights that make the last 2 reps of each set hard but clean. When you hit the top of the range on all sets, increase the load.",
        });
        notes.Add("Train each muscle group 2–3 times per week with at least 48 hours between hard sessions for the same muscle.");
        notes.Add("Stop any exercise that causes sharp or joint pain, and check with a doctor if you have an injury or health condition.");
        return notes;
    }
}
