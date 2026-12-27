using ExerciseApp.Core.Data;
using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;

namespace ExerciseApp.Tests;

public class PlanSplitterTests
{
    private static readonly MuscleGroup[] All = Enum.GetValues<MuscleGroup>();

    [Fact]
    public void OneDay_KeepsEverythingTogether()
    {
        var (days, notes) = PlanSplitter.Split(All, 1);
        Assert.Single(days);
        Assert.Equal(All.Length, days[0].Count);
        Assert.Empty(notes);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    public void EveryMuscleIsTrainedAtLeastOnce(int n)
    {
        var (days, _) = PlanSplitter.Split(All, n);
        Assert.Equal(n, days.Count);
        Assert.Equal(All.OrderBy(m => m), days.SelectMany(d => d).Distinct().OrderBy(m => m));
    }

    [Fact]
    public void RepeatedGroups_AreNeverOnConsecutiveDays_WhenThereIsMoreThanOneGroup()
    {
        var (days, _) = PlanSplitter.Split(All, 6);
        for (var i = 1; i < days.Count; i++) Assert.NotEqual(days[i - 1], days[i]);
    }

    [Fact]
    public void SingleMuscle_IsCappedAtThreeSessions_WithExplanation()
    {
        var (days, notes) = PlanSplitter.Split([MuscleGroup.Chest], 6);
        Assert.Equal(3, days.Count);
        Assert.Contains(notes, n => n.Contains("Limited to 3"));
    }

    [Fact]
    public void RelatedMuscles_StayTogether()
    {
        var (days, _) = PlanSplitter.Split(All, 4); // push / pull / legs / core
        var push = new[] { MuscleGroup.Chest, MuscleGroup.Shoulders, MuscleGroup.Triceps };
        Assert.Contains(days, d => push.All(d.Contains));
    }

    [Fact]
    public void DaysAreClamped()
    {
        Assert.Equal(PlanSplitter.MaxDays, PlanSplitter.Split(All, 50).Days.Count);
        Assert.Single(PlanSplitter.Split(All, -3).Days);
    }

    [Fact]
    public void NoMuscles_Throws() => Assert.Throws<ArgumentException>(() => PlanSplitter.Split([], 3));
}

public class WeeklyPlanTests
{
    private static readonly Equipment Everything = Enum.GetValues<Equipment>().Aggregate(Equipment.None, (a, b) => a | b);
    private readonly RoutineGenerator _gen = new();

    private static WorkoutOptions Opts(IEnumerable<MuscleGroup> m, int days, int seed = 1, Equipment eq = Equipment.None,
        FitnessLevel lvl = FitnessLevel.Intermediate, int minutes = 45) =>
        new(m.ToList(), lvl, Goal.Hypertrophy, minutes, eq, seed, days);

    [Fact]
    public void SingleDayPlan_HasOneUnlabelledDay()
    {
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Quads], 1));
        Assert.Single(plan.Days);
        Assert.Null(plan.Days[0].DayLabel);
        Assert.Equal(plan.Days[0].Title, plan.Title);
    }

    [Fact]
    public void MultiDayPlan_LabelsDaysAndCoversEveryMuscle()
    {
        var muscles = new[] { MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.Quads, MuscleGroup.Abs };
        var plan = _gen.GeneratePlan(Opts(muscles, 4, eq: Everything));
        Assert.Equal(4, plan.Days.Count);
        Assert.Equal(["Monday", "Tuesday", "Thursday", "Friday"], plan.Days.Select(d => d.DayLabel));
        foreach (var m in muscles)
            Assert.Contains(plan.Days, d => d.Exercises.Any(e => e.Exercise.Primary.Contains(m)));
        Assert.Contains("4-Day Plan", plan.Title);
        Assert.NotEmpty(plan.Notes);
    }

    [Fact]
    public void RepeatedMuscleGroup_GetsDifferentExercises()
    {
        // Two muscles over 4 days -> each group appears twice.
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Quads], 4, eq: Everything, minutes: 30));
        var first = plan.Days[0].Exercises.Select(e => e.Exercise.Name).ToHashSet();
        var again = plan.Days[2].Exercises.Select(e => e.Exercise.Name).ToHashSet();
        Assert.Equal(plan.Days[0].Muscles, plan.Days[2].Muscles);
        Assert.False(first.SetEquals(again));
    }

    [Fact]
    public void Plan_IsDeterministicForASeed()
    {
        var o = Opts([MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.Quads], 3, seed: 9, eq: Everything);
        string Sig(WorkoutPlan p) => string.Join("|", p.Days.Select(d => string.Join(",", d.Exercises.Select(e => e.Exercise.Name))));
        Assert.Equal(Sig(_gen.GeneratePlan(o)), Sig(_gen.GeneratePlan(o)));
    }

    [Fact]
    public void Plan_ExportsEveryDay()
    {
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats], 3, eq: Everything));
        foreach (var f in Enum.GetValues<ExportFormat>())
        {
            var text = RoutineExporter.Export(plan, f);
            foreach (var d in plan.Days) Assert.Contains(d.DayLabel!, text);
        }
        Assert.Equal(3, System.Text.Json.JsonDocument.Parse(RoutineExporter.Export(plan, ExportFormat.Json))
            .RootElement.GetProperty("Days").GetArrayLength());
    }
}

public class LockSwapTests
{
    private static readonly Equipment Everything = Enum.GetValues<Equipment>().Aggregate(Equipment.None, (a, b) => a | b);
    private readonly RoutineGenerator _gen = new();

    private static WorkoutOptions Opts(int seed = 1, params MuscleGroup[] m) =>
        new(m.Length == 0 ? [MuscleGroup.Chest, MuscleGroup.Quads] : m, FitnessLevel.Intermediate, Goal.Hypertrophy, 60, Everything, seed);

    [Fact]
    public void LockedExercises_SurviveARegenerate()
    {
        var day = _gen.Generate(Opts());
        var keep = day.Exercises.Take(2).ToList();
        var again = _gen.Generate(Opts(seed: 99), locked: keep);
        foreach (var k in keep)
            Assert.Contains(again.Exercises, e => e.Exercise.Name == k.Exercise.Name && e.Locked);
        Assert.Equal(again.Exercises.Count, again.Exercises.Select(e => e.Exercise.Name).Distinct().Count());
    }

    [Fact]
    public void Avoid_SteersTowardsOtherExercises()
    {
        var day = _gen.Generate(Opts());
        var avoid = day.Exercises.Select(e => e.Exercise.Name).ToHashSet();
        var again = _gen.Generate(Opts(), avoid: avoid);
        Assert.True(again.Exercises.Count(e => avoid.Contains(e.Exercise.Name)) < day.Exercises.Count);
    }

    [Fact]
    public void LockedExercise_CountsAgainstTheTimeBudget()
    {
        var o = Opts(1, MuscleGroup.Chest) with { Minutes = 20 };
        var free = _gen.Generate(o);
        var heavy = ExerciseLibrary.Find("Barbell Bench Press")!;
        var locked = RoutineGenerator.Prescribe(heavy, Goal.Hypertrophy, FitnessLevel.Intermediate) with { Sets = 6 };
        var with = _gen.Generate(o, locked: [locked]);
        Assert.True(with.Exercises.Count <= free.Exercises.Count);
        Assert.Contains(with.Exercises, e => e.Exercise.Name == heavy.Name);
    }

    [Fact]
    public void FindAlternative_WorksTheSameMuscle_AndIsNew()
    {
        var day = _gen.Generate(Opts());
        foreach (var target in day.Exercises)
        {
            var alt = _gen.FindAlternative(day, target, Opts(), seed: 3);
            Assert.NotNull(alt);
            Assert.NotEqual(target.Exercise.Name, alt!.Exercise.Name);
            Assert.DoesNotContain(day.Exercises, e => e.Exercise.Name == alt.Exercise.Name);
            Assert.True(alt.Exercise.Primary.Intersect(target.Exercise.Primary).Any());
        }
    }

    [Fact]
    public void FindAlternative_RespectsEquipment()
    {
        var o = Opts() with { Available = Equipment.None, Level = FitnessLevel.Beginner };
        var day = _gen.Generate(o);
        var alt = _gen.FindAlternative(day, day.Exercises[0], o);
        if (alt is not null) Assert.Equal(Equipment.None, alt.Exercise.Equipment & ~Equipment.None);
    }

    [Fact]
    public void FindAlternative_ReturnsNull_WhenNothingElseFits()
    {
        var only = new Exercise("Only", [MuscleGroup.Chest], [], Equipment.None, FitnessLevel.Beginner, true, "x");
        var gen = new RoutineGenerator([only]);
        var o = Opts(1, MuscleGroup.Chest);
        var day = gen.Generate(o);
        Assert.Null(gen.FindAlternative(day, day.Exercises[0], o));
    }

    [Fact]
    public void Replace_KeepsPosition_AndRebuildsRoutine()
    {
        var day = _gen.Generate(Opts());
        var alt = _gen.FindAlternative(day, day.Exercises[1], Opts())!;
        var swapped = RoutineGenerator.Replace(day, 1, alt);
        Assert.Equal(alt.Exercise.Name, swapped.Exercises[1].Exercise.Name);
        Assert.Equal(day.Exercises[0].Exercise.Name, swapped.Exercises[0].Exercise.Name);
        Assert.Equal(day.Exercises.Count, swapped.Exercises.Count);
    }

    [Fact]
    public void SetLocked_TogglesOnlyThatExercise()
    {
        var day = _gen.Generate(Opts());
        var locked = RoutineGenerator.SetLocked(day, 0, true);
        Assert.True(locked.Exercises[0].Locked);
        Assert.All(locked.Exercises.Skip(1), e => Assert.False(e.Locked));
        Assert.False(RoutineGenerator.SetLocked(locked, 0, false).Exercises[0].Locked);
    }

    [Theory]
    [InlineData("8-12", 10)]
    [InlineData("4-6", 5)]
    [InlineData("15", 15)]
    [InlineData("junk", 10)]
    public void AverageReps_ReadsRanges(string reps, int expected) =>
        Assert.Equal(expected, RoutineBuilder.AverageReps(reps));
}

public class LibraryStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("mf-lib-").FullName;
    private LibraryStore Store => new(Path.Combine(_dir, "nested", "library.json"));
    public void Dispose() => Directory.Delete(_dir, true);

    private static WorkoutPlan Plan()
    {
        var o = new WorkoutOptions([MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats], FitnessLevel.Intermediate,
            Goal.Strength, 45, Equipment.Dumbbells | Equipment.Bench, 5, 3);
        var plan = new RoutineGenerator().GeneratePlan(o);
        var d0 = RoutineGenerator.SetLocked(plan.Days[0], 0, true);
        return plan with { Days = [d0, .. plan.Days.Skip(1)] };
    }

    [Fact]
    public void Plan_RoundTripsThroughSavedForm()
    {
        var plan = Plan();
        var back = PlanSerializer.FromSaved(PlanSerializer.ToSaved(plan, "Mine"));
        Assert.Equal(plan.Title, back.Title);
        Assert.Equal(plan.Options.Goal, back.Options.Goal);
        Assert.Equal(plan.Options.Available, back.Options.Available);
        Assert.Equal(plan.Days.Count, back.Days.Count);
        for (var i = 0; i < plan.Days.Count; i++)
        {
            Assert.Equal(plan.Days[i].DayLabel, back.Days[i].DayLabel);
            Assert.Equal(plan.Days[i].Exercises.Select(e => (e.Exercise.Name, e.Sets, e.Reps, e.RestSeconds, e.Locked)),
                         back.Days[i].Exercises.Select(e => (e.Exercise.Name, e.Sets, e.Reps, e.RestSeconds, e.Locked)));
            Assert.Equal(plan.Days[i].EstimatedMinutes, back.Days[i].EstimatedMinutes);
        }
    }

    [Fact]
    public void FileRoundTrip_PreservesPlansAndHistory()
    {
        var plan = Plan();
        var data = new LibraryData();
        data.Plans.Add(PlanSerializer.ToSaved(plan, "Push day"));
        data.History.Add(PlanSerializer.ToHistory(plan.Days[0]));
        Assert.True(Store.Save(data));

        var loaded = Store.Load();
        Assert.Equal("Push day", loaded.Plans[0].Name);
        Assert.Equal(plan.Days[0].Exercises.Count, loaded.History[0].Exercises.Count);
        Assert.Equal(plan.Days.Count, PlanSerializer.FromSaved(loaded.Plans[0]).Days.Count);
        Assert.False(File.Exists(Store.Path + ".tmp"));
    }

    [Fact]
    public void UnknownExercises_AreDropped_NotFatal()
    {
        var saved = PlanSerializer.ToSaved(Plan(), "x");
        saved.Days[0].Exercises.Add(new SavedExercise { Name = "Removed In A Later Version", Sets = 3, Reps = "10", RestSeconds = 60 });
        var back = PlanSerializer.FromSaved(saved);
        Assert.DoesNotContain(back.Days[0].Exercises, e => e.Exercise.Name.StartsWith("Removed"));
    }

    [Fact]
    public void MissingOrCorruptFile_GivesEmptyLibrary()
    {
        Assert.Empty(Store.Load().Plans);
        Directory.CreateDirectory(Path.GetDirectoryName(Store.Path)!);
        File.WriteAllText(Store.Path, "[[ nope");
        Assert.Empty(Store.Load().History);
    }
}

public class WeekdayAndInjuryTests
{
    private static readonly Equipment Everything = Enum.GetValues<Equipment>().Aggregate(Equipment.None, (a, b) => a | b);
    private readonly RoutineGenerator _gen = new();
    private static readonly MuscleGroup[] All = Enum.GetValues<MuscleGroup>();

    private static WorkoutOptions Opts(IEnumerable<MuscleGroup> m, IEnumerable<MuscleGroup>? injured = null,
        IEnumerable<DayOfWeek>? days = null, int seed = 1, FitnessLevel lvl = FitnessLevel.Intermediate) =>
        new(m.ToList(), lvl, Goal.Hypertrophy, 45, Everything, seed, 1, injured?.ToList(), days?.ToList());

    // -------------------------------------------------------------- weekdays

    [Fact]
    public void ChosenWeekdays_LabelTheDays_InWeekOrder()
    {
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.Quads],
            days: [DayOfWeek.Saturday, DayOfWeek.Monday, DayOfWeek.Wednesday]));
        Assert.Equal(["Monday", "Wednesday", "Saturday"], plan.Days.Select(d => d.DayLabel));
    }

    [Fact]
    public void OneChosenDay_IsASingleUnlabelledSession()
    {
        var plan = _gen.GeneratePlan(Opts(All, days: [DayOfWeek.Friday]));
        Assert.Single(plan.Days);
        Assert.Null(plan.Days[0].DayLabel);
    }

    [Fact]
    public void SeveralMuscles_OnBackToBackDays_AreFlagged_WhenGroupsOverlap()
    {
        // One muscle, three consecutive days -> every session trains it.
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest], days: [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday]));
        Assert.Contains(plan.Notes, n => n.Contains("back-to-back") && n.Contains("Chest"));
    }

    [Fact]
    public void DifferentGroups_OnConsecutiveDays_AreNotFlagged()
    {
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Quads], days: [DayOfWeek.Monday, DayOfWeek.Tuesday]));
        Assert.DoesNotContain(plan.Notes, n => n.Contains("back-to-back"));
    }

    [Fact]
    public void CappedSessions_AreSpreadAcrossTheChosenDays()
    {
        // One muscle is capped at 3 sessions; of 6 chosen days they should be spaced out, not Mon/Tue/Wed.
        var week = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest], days: week));
        Assert.Equal(["Monday", "Wednesday", "Saturday"], plan.Days.Select(d => d.DayLabel));
    }

    [Theory]
    [InlineData(1, new[] { DayOfWeek.Monday })]
    [InlineData(3, new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })]
    public void DefaultSchedule(int n, DayOfWeek[] expected) =>
        Assert.Equal(expected, WeekSchedule.Default(n));

    [Fact]
    public void Normalize_SortsMondayFirst_AndDeduplicates() =>
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Sunday],
            WeekSchedule.Normalize([DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Sunday]));

    [Theory]
    [InlineData(DayOfWeek.Monday, DayOfWeek.Tuesday, true)]
    [InlineData(DayOfWeek.Sunday, DayOfWeek.Monday, true)]
    [InlineData(DayOfWeek.Monday, DayOfWeek.Wednesday, false)]
    public void Consecutive(DayOfWeek a, DayOfWeek b, bool expected) =>
        Assert.Equal(expected, WeekSchedule.AreConsecutive(a, b));

    // -------------------------------------------------------------- injuries

    [Theory]
    [InlineData(MuscleGroup.Shoulders)]
    [InlineData(MuscleGroup.Quads)]
    [InlineData(MuscleGroup.Forearms)]
    [InlineData(MuscleGroup.LowerBack)]
    public void InjuredMuscle_IsNeverUsed_PrimaryOrSecondary(MuscleGroup injured)
    {
        var others = All.Where(m => m != injured).ToList();
        for (var seed = 0; seed < 10; seed++)
        {
            var day = _gen.Generate(Opts(others, [injured], seed: seed));
            Assert.NotEmpty(day.Exercises);
            Assert.All(day.Exercises, e =>
            {
                Assert.DoesNotContain(injured, e.Exercise.Primary);
                Assert.DoesNotContain(injured, e.Exercise.Secondary);
            });
        }
    }

    [Fact]
    public void InjuredMuscle_SelectedForTraining_IsSkipped_WithANote()
    {
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Quads], [MuscleGroup.Quads]));
        Assert.All(plan.Days[0].Exercises, e => Assert.DoesNotContain(MuscleGroup.Quads, e.Exercise.Primary));
        Assert.Contains(plan.Notes, n => n.Contains("Skipping Quads"));
        Assert.DoesNotContain(MuscleGroup.Quads, plan.Days.SelectMany(d => d.Muscles));
    }

    [Fact]
    public void AllSelectedMusclesInjured_Throws()
    {
        Assert.Throws<ArgumentException>(() => _gen.GeneratePlan(Opts([MuscleGroup.Chest], [MuscleGroup.Chest])));
        Assert.Throws<ArgumentException>(() => _gen.Generate(Opts([MuscleGroup.Chest], [MuscleGroup.Chest])));
    }

    [Fact]
    public void Swap_NeverSuggestsAnInjuredExercise()
    {
        var o = Opts([MuscleGroup.Chest, MuscleGroup.Quads], [MuscleGroup.Shoulders]);
        var day = _gen.Generate(o);
        foreach (var target in day.Exercises)
        {
            var alt = _gen.FindAlternative(day, target, o);
            if (alt is null) continue;
            Assert.DoesNotContain(MuscleGroup.Shoulders, alt.Exercise.Primary);
            Assert.DoesNotContain(MuscleGroup.Shoulders, alt.Exercise.Secondary);
        }
    }

    [Fact]
    public void LockedExercise_ThatConflictsWithAnInjury_IsDropped()
    {
        var pushUp = RoutineGenerator.Prescribe(ExerciseLibrary.Find("Push-Up")!, Goal.Hypertrophy, FitnessLevel.Beginner);
        var day = _gen.Generate(Opts([MuscleGroup.Chest, MuscleGroup.Quads], [MuscleGroup.Triceps]), locked: [pushUp]);
        Assert.DoesNotContain(day.Exercises, e => e.Exercise.Name == "Push-Up");
    }

    [Fact]
    public void Injuries_RoundTripThroughSavedPlans()
    {
        var plan = _gen.GeneratePlan(Opts([MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats],
            [MuscleGroup.Biceps], [DayOfWeek.Tuesday, DayOfWeek.Saturday]));
        var back = PlanSerializer.FromSaved(PlanSerializer.ToSaved(plan, "x"));
        Assert.Equal([MuscleGroup.Biceps], back.Options.Injured);
        Assert.Equal([DayOfWeek.Tuesday, DayOfWeek.Saturday], back.Options.TrainingDays);
        Assert.Equal(["Tuesday", "Saturday"], back.Days.Select(d => d.DayLabel));
    }

    [Fact]
    public void Settings_MigrateOldDaysPerWeek_AndSanitizeInjuries()
    {
        var s = new AppSettings { DaysPerWeek = 3 }.Sanitized();
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday], s.TrainingDays);

        var t = new AppSettings { TrainingDays = [DayOfWeek.Sunday, DayOfWeek.Monday], Injured = [MuscleGroup.Abs, MuscleGroup.Abs, (MuscleGroup)99] }.Sanitized();
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Sunday], t.TrainingDays);
        Assert.Equal([MuscleGroup.Abs], t.Injured);
    }

    // ------------------------------------------------------------- recovery

    [Fact]
    public void StillRecovering_FlagsTodayAndYesterdayOnly()
    {
        var now = new DateTime(2026, 12, 22, 9, 0, 0);
        var h = new[]
        {
            new HistoryEntry { Date = now.AddDays(-1), Muscles = [MuscleGroup.Chest] },
            new HistoryEntry { Date = now, Muscles = [MuscleGroup.Quads] },
            new HistoryEntry { Date = now.AddDays(-2), Muscles = [MuscleGroup.Lats] },
        };
        var rec = HistoryStats.StillRecovering(h, [MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats, MuscleGroup.Abs], now);
        Assert.Equal([MuscleGroup.Quads, MuscleGroup.Chest], rec.Select(r => r.Muscle));
    }
}

public class CoverageNoteTests
{
    private static readonly Equipment Everything = Enum.GetValues<Equipment>().Aggregate(Equipment.None, (a, b) => a | b);
    private readonly RoutineGenerator _gen = new();

    [Fact]
    public void WhenInjuriesBlockAMuscle_PlanSaysSoUpFront_AndBlamesInjuries()
    {
        // Every available lat exercise uses the biceps as a helper, so marking Biceps injured leaves nothing for Lats.
        var row = new Exercise("Row", [MuscleGroup.Lats], [MuscleGroup.Biceps], Equipment.None, FitnessLevel.Beginner, true, "x");
        var squat = new Exercise("Squat", [MuscleGroup.Quads], [], Equipment.None, FitnessLevel.Beginner, true, "x");
        var gen = new RoutineGenerator([row, squat]);
        var o = new WorkoutOptions([MuscleGroup.Lats, MuscleGroup.Quads], FitnessLevel.Beginner, Goal.Hypertrophy, 45,
            Equipment.None, 1, 1, [MuscleGroup.Biceps], null);

        var plan = gen.GeneratePlan(o);

        var note = Assert.Single(plan.Notes, n => n.Contains("couldn't include Lats"));
        Assert.Contains("injuries", note);
        Assert.Contains(plan.Days[0].Notes, n => n.Contains("Lats") && n.Contains("injuries"));
        Assert.Equal(["Squat"], plan.Days[0].Exercises.Select(e => e.Exercise.Name));
    }

    [Fact]
    public void WithoutInjuries_TheReasonDoesNotMentionThem()
    {
        var only = new RoutineGenerator([new Exercise("X", [MuscleGroup.Chest], [], Equipment.Barbell, FitnessLevel.Beginner, true, "x")]);
        var o = new WorkoutOptions([MuscleGroup.Chest], FitnessLevel.Beginner, Goal.Hypertrophy, 30, Equipment.None);
        var note = Assert.Single(only.GeneratePlan(o).Notes);
        Assert.Contains("couldn't include Chest", note);
        Assert.DoesNotContain("injur", note);
    }

    [Fact]
    public void FullyCoveredPlans_HaveNoCoverageNote()
    {
        var o = new WorkoutOptions([MuscleGroup.Chest, MuscleGroup.Quads], FitnessLevel.Intermediate, Goal.Hypertrophy, 45, Everything);
        Assert.DoesNotContain(_gen.GeneratePlan(o).Notes, n => n.Contains("couldn't include"));
    }
}
