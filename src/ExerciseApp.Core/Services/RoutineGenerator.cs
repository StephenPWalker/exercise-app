using ExerciseApp.Core.Data;
using ExerciseApp.Core.Models;

namespace ExerciseApp.Core.Services;

/// <summary>
/// Builds training sessions and weekly plans for the chosen muscles, fitted to the user's equipment,
/// level, goal and available time.
/// </summary>
public sealed class RoutineGenerator
{
    private const int MaxExercisesPerMuscle = 4;

    private readonly IReadOnlyList<Exercise> _library;

    public RoutineGenerator(IReadOnlyList<Exercise>? library = null) => _library = library ?? ExerciseLibrary.All;

    /// <summary>
    /// Builds a plan with one session per training day (a single session when only one day is chosen).
    /// Injured muscles are left out, and the sessions are laid out on the user's chosen weekdays.
    /// </summary>
    public WorkoutPlan GeneratePlan(WorkoutOptions o)
    {
        var injured = Injured(o);
        var targets = o.Muscles.Distinct().Where(m => !injured.Contains(m)).ToList();
        if (o.Muscles.Count == 0)
            throw new ArgumentException("Select at least one muscle group.", nameof(o));
        if (targets.Count == 0)
            throw new ArgumentException("Every selected muscle is marked as injured.", nameof(o));

        var week = o.TrainingDays is { Count: > 0 } chosen
            ? WeekSchedule.Normalize(chosen)
            : WeekSchedule.Default(o.DaysPerWeek);
        var (split, notes) = PlanSplitter.Split(targets, week.Count);
        var schedule = WeekSchedule.Spread(week, split.Count);

        var allNotes = new List<string>();
        var skipped = o.Muscles.Distinct().Where(injured.Contains).OrderBy(m => m).ToList();
        if (skipped.Count > 0)
            allNotes.Add($"Skipping {string.Join(", ", skipped.Select(m => m.DisplayName()))} because you marked {(skipped.Count == 1 ? "it" : "them")} as injured. Exercises that use injured muscles are avoided.");
        allNotes.AddRange(notes);

        var days = new List<Routine>();
        var usedByGroup = new Dictionary<string, HashSet<string>>();
        for (var i = 0; i < split.Count; i++)
        {
            var key = string.Join(",", split[i]);
            // When the same muscle group comes round again, steer towards different exercises.
            var avoid = usedByGroup.GetValueOrDefault(key);
            var dayOptions = o with { Muscles = split[i], Seed = o.Seed is { } s ? s + i : null };
            var label = split.Count > 1 ? schedule[i].ToString() : null;

            var day = Generate(dayOptions, avoid: avoid, dayLabel: label);
            days.Add(day);

            if (!usedByGroup.TryGetValue(key, out var set)) usedByGroup[key] = set = [];
            foreach (var e in day.Exercises) set.Add(e.Exercise.Name);
        }

        // Say up front when a session couldn't include a muscle, so it isn't buried at the bottom of the day.
        foreach (var day in days)
        {
            var missing = day.Muscles.Where(m => !day.Exercises.Any(e => e.Exercise.Primary.Contains(m))).ToList();
            if (missing.Count > 0)
                allNotes.Add($"{day.DayLabel ?? "This session"} couldn't include {string.Join(", ", missing.Select(m => m.DisplayName()))}: {RoutineBuilder.CoverageReason(injured.Count > 0)}");
        }

        // Rest-day check: the same muscles shouldn't be hit on back-to-back days (the week repeats, so Sun -> Mon counts).
        for (var i = 0; i < split.Count; i++)
        {
            var j = (i + 1) % split.Count;
            if (j == i || !WeekSchedule.AreConsecutive(schedule[i], schedule[j])) continue;
            var shared = split[i].Intersect(split[j]).OrderBy(m => m).ToList();
            if (shared.Count > 0)
                allNotes.Add($"{schedule[i]} and {schedule[j]} both train {string.Join(", ", shared.Select(m => m.DisplayName()))} on back-to-back days. Muscles need about 48 hours to recover, so consider moving one of those days.");
        }

        var title = days.Count == 1
            ? days[0].Title
            : $"{days.Count}-Day Plan — {string.Join(", ", targets.OrderBy(m => m).Select(m => m.DisplayName()))}";
        return new WorkoutPlan(title, o, days, allNotes);
    }

    /// <summary>Builds one session.</summary>
    /// <param name="locked">Exercises to keep exactly as they are; the rest of the session is built around them.</param>
    /// <param name="avoid">Exercise names to steer away from (e.g. ones used earlier in the week).</param>
    public Routine Generate(WorkoutOptions o, IReadOnlyList<RoutineExercise>? locked = null,
        IReadOnlySet<string>? avoid = null, string? dayLabel = null)
    {
        if (o.Muscles.Count == 0)
            throw new ArgumentException("Select at least one muscle group.", nameof(o));

        var injured = Injured(o);
        var rng = o.Seed is { } seed ? new Random(seed) : new Random();
        var muscles = o.Muscles.Distinct().Where(m => !injured.Contains(m)).OrderBy(m => m).ToList();
        if (muscles.Count == 0)
            throw new ArgumentException("Every selected muscle is marked as injured.", nameof(o));
        var pool = Pool(o);

        var budget = Math.Max(10, o.Minutes - RoutineBuilder.WarmUpMinutes - RoutineBuilder.CoolDownMinutes) * 60;
        var chosen = new List<RoutineExercise>();
        var coverage = muscles.ToDictionary(m => m, _ => 0);
        var exhausted = new HashSet<MuscleGroup>();
        var used = 0;

        void Add(RoutineExercise e)
        {
            chosen.Add(e);
            used += RoutineBuilder.Seconds(e);
            foreach (var p in e.Exercise.Primary.Where(coverage.ContainsKey)) coverage[p]++;
        }

        // A kept exercise that now conflicts with an injury is dropped rather than risk it.
        foreach (var l in locked ?? []) if (!Conflicts(l.Exercise, injured)) Add(l with { Locked = true });

        while (true)
        {
            // Always work on the least-covered muscle that can still take another exercise.
            var target = muscles
                .Where(m => !exhausted.Contains(m) && coverage[m] < MaxExercisesPerMuscle)
                .OrderBy(m => coverage[m])
                .Cast<MuscleGroup?>()
                .FirstOrDefault();
            if (target is not { } muscle) break;

            var chosenExercises = chosen.Select(c => c.Exercise).ToList();
            var pick = pool
                .Where(e => e.Primary.Contains(muscle) && chosenExercises.All(c => c.Name != e.Name))
                .OrderByDescending(e => Score(e, muscle, o, muscles, coverage, chosenExercises, avoid, rng))
                .FirstOrDefault();
            if (pick is null) { exhausted.Add(muscle); continue; }

            var entry = Prescribe(pick, o.Goal, o.Level);
            if (chosen.Count > 0 && used + RoutineBuilder.Seconds(entry) > budget) { exhausted.Add(muscle); continue; }

            Add(entry);
        }

        return RoutineBuilder.Assemble(muscles, Order(chosen), o.Goal, dayLabel, injured.OrderBy(m => m).ToList());
    }

    /// <summary>Suggests a replacement for <paramref name="target"/> that works the same muscles, or null if none exists.</summary>
    public RoutineExercise? FindAlternative(Routine routine, RoutineExercise target, WorkoutOptions o, int? seed = null)
    {
        var rng = seed is { } s ? new Random(s) : new Random();
        var taken = routine.Exercises.Select(e => e.Exercise.Name).ToHashSet();

        var best = Pool(o)
            .Where(e => !taken.Contains(e.Name) && e.Primary.Intersect(target.Exercise.Primary).Any())
            .OrderByDescending(e =>
                e.Primary.Intersect(target.Exercise.Primary).Count() * 1.5
                + (e.Primary[0] == target.Exercise.Primary[0] ? 1.0 : 0)
                + (e.Compound == target.Exercise.Compound ? 2.0 : 0)
                + (e.Timed == target.Exercise.Timed ? 0.5 : 0)
                + (e.Equipment != target.Exercise.Equipment ? 0.3 : 0) // offer something genuinely different
                + (e.Level == o.Level ? 0.3 : 0)
                + rng.NextDouble())
            .FirstOrDefault();

        return best is null ? null : Prescribe(best, o.Goal, o.Level);
    }

    /// <summary>Exercise at <paramref name="index"/> replaced by <paramref name="replacement"/>, keeping its position.</summary>
    public static Routine Replace(Routine routine, int index, RoutineExercise replacement)
    {
        var list = routine.Exercises.ToList();
        list[index] = replacement;
        return routine.WithExercises(list);
    }

    public static Routine SetLocked(Routine routine, int index, bool locked)
    {
        var list = routine.Exercises.ToList();
        list[index] = list[index] with { Locked = locked };
        return routine.WithExercises(list);
    }

    private List<Exercise> Pool(WorkoutOptions o)
    {
        var injured = Injured(o);
        return _library
            .Where(e => e.Level <= o.Level && (e.Equipment & ~o.Available) == 0 && !Conflicts(e, injured))
            .ToList();
    }

    private static HashSet<MuscleGroup> Injured(WorkoutOptions o) => o.Injured?.ToHashSet() ?? [];

    /// <summary>True if the exercise works an injured muscle, even as a helper.</summary>
    public static bool Conflicts(Exercise e, IReadOnlySet<MuscleGroup> injured) =>
        injured.Count > 0 && (e.Primary.Any(injured.Contains) || e.Secondary.Any(injured.Contains));

    private static List<RoutineExercise> Order(IEnumerable<RoutineExercise> chosen) => chosen
        .OrderBy(c => c.Exercise.Primary.All(p => p.IsCore()) ? 1 : 0) // core work last
        .ThenBy(c => c.Exercise.Compound ? 0 : 1)                      // big lifts while fresh
        .ThenBy(c => c.Exercise.Primary.Min())
        .ToList();

    private static double Score(Exercise e, MuscleGroup target, WorkoutOptions o, List<MuscleGroup> selected,
        Dictionary<MuscleGroup, int> coverage, List<Exercise> chosen, IReadOnlySet<string>? avoid, Random rng)
    {
        var score = e.Primary.Count(selected.Contains) * 2.0;           // hits several chosen muscles at once
        score += e.Secondary.Count(selected.Contains) * 0.2;
        if (coverage[target] == 0) score += e.Compound ? 1.5 : 0;        // start each muscle with a compound lift
        else score += e.Compound ? 0 : 1.0;                              // then finish it with isolation
        if (e.Level == o.Level) score += 0.5;                            // prefer exercises pitched at the user's level
        score -= chosen.Count(c => c.Equipment == e.Equipment) * 0.5;    // variety of equipment
        score -= e.Primary.Count(p => selected.Contains(p) && coverage[p] >= 2) * 1.0; // don't over-train a muscle that's already covered
        if (avoid?.Contains(e.Name) == true) score -= 3.0;
        return score + rng.NextDouble() * 1.2;
    }

    public static RoutineExercise Prescribe(Exercise e, Goal goal, FitnessLevel level)
    {
        var (sets, reps, rest) = (goal, e.Compound) switch
        {
            (Goal.Strength, true) => (4, "4-6", 120),
            (Goal.Strength, false) => (3, "8-10", 75),
            (Goal.Hypertrophy, true) => (3, "8-12", 75),
            (Goal.Hypertrophy, false) => (3, "10-15", 60),
            (_, true) => (3, "15-20", 45),
            _ => (3, "15-25", 30),
        };

        // Bodyweight-only moves can't be loaded for low reps, so use a harder-to-fail range.
        if (goal == Goal.Strength && !e.Timed && e.Equipment is (Equipment.None or Equipment.Bench or Equipment.PullUpBar))
            reps = "6-10";

        if (level == FitnessLevel.Beginner) sets = Math.Max(2, sets - 1);
        else if (level == FitnessLevel.Advanced && e.Compound) sets++;

        if (e.Timed)
        {
            reps = level switch { FitnessLevel.Beginner => "20-30 s", FitnessLevel.Intermediate => "30-45 s", _ => "45-60 s" };
            rest = Math.Min(rest, 60);
        }
        return new RoutineExercise(e, sets, reps, rest);
    }
}
