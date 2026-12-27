using ExerciseApp.Core.Services;

namespace ExerciseApp.Core.Models;

/// <param name="Injured">Muscles to protect: they are never trained, and exercises that use them (even as helpers) are avoided.</param>
/// <param name="TrainingDays">The weekdays the user trains on. When set it overrides <c>DaysPerWeek</c>.</param>
public sealed record WorkoutOptions(
    IReadOnlyCollection<MuscleGroup> Muscles,
    FitnessLevel Level,
    Goal Goal,
    int Minutes,
    Equipment Available,
    int? Seed = null,
    int DaysPerWeek = 1,
    IReadOnlyCollection<MuscleGroup>? Injured = null,
    IReadOnlyList<DayOfWeek>? TrainingDays = null);

/// <param name="Locked">Locked exercises are kept when a day is re-rolled.</param>
public sealed record RoutineExercise(Exercise Exercise, int Sets, string Reps, int RestSeconds, bool Locked = false)
{
    public string Prescription => $"{Sets} × {Reps}";
    public string RestText => $"Rest {RestSeconds} s";
}

/// <summary>One training session.</summary>
public sealed record Routine(
    string Title,
    IReadOnlyList<MuscleGroup> Muscles,
    Goal Goal,
    IReadOnlyList<string> WarmUp,
    IReadOnlyList<RoutineExercise> Exercises,
    IReadOnlyList<string> CoolDown,
    int EstimatedMinutes,
    IReadOnlyList<string> Notes,
    string? DayLabel = null,
    IReadOnlyList<MuscleGroup>? Injured = null)
{
    /// <summary>Title including the day label for multi-day plans, e.g. "Day 2: Chest — Strength Workout".</summary>
    public string FullTitle => DayLabel is null ? Title : $"{DayLabel}: {Title}";

    /// <summary>Same session with a different exercise list; warm-up, cool-down, notes and timing are rebuilt.</summary>
    public Routine WithExercises(IReadOnlyList<RoutineExercise> exercises) =>
        RoutineBuilder.Assemble(Muscles, exercises, Goal, DayLabel, Injured);

    public string ToText() => RoutineExporter.ToText(this);
}

/// <summary>A week of sessions (a single session when <see cref="WorkoutOptions.DaysPerWeek"/> is 1).</summary>
public sealed record WorkoutPlan(
    string Title,
    WorkoutOptions Options,
    IReadOnlyList<Routine> Days,
    IReadOnlyList<string> Notes);
