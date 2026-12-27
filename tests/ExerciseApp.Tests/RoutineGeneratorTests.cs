using ExerciseApp.Core.Data;
using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;

namespace ExerciseApp.Tests;

public class RoutineGeneratorTests
{
    private static readonly Equipment Everything = Enum.GetValues<Equipment>().Aggregate(Equipment.None, (a, b) => a | b);
    private readonly RoutineGenerator _gen = new();

    private static WorkoutOptions Opts(IEnumerable<MuscleGroup> m, Equipment eq = Equipment.None,
        FitnessLevel lvl = FitnessLevel.Intermediate, Goal goal = Goal.Hypertrophy, int minutes = 45, int seed = 1) =>
        new(m.ToList(), lvl, goal, minutes, eq, seed);

    [Fact]
    public void Library_EveryMuscleHasBodyweightBeginnerExercise()
    {
        foreach (var m in Enum.GetValues<MuscleGroup>())
            Assert.Contains(ExerciseLibrary.All, e => e.Primary.Contains(m) && e.Equipment == Equipment.None && e.Level == FitnessLevel.Beginner);
    }

    [Fact]
    public void Library_HasWarmUpAndStretchForEveryMuscle()
    {
        foreach (var m in Enum.GetValues<MuscleGroup>())
        {
            Assert.True(ExerciseLibrary.WarmUps.ContainsKey(m));
            Assert.True(ExerciseLibrary.Stretches.ContainsKey(m));
        }
    }

    [Fact]
    public void Library_NamesAreUnique() =>
        Assert.Equal(ExerciseLibrary.All.Count, ExerciseLibrary.All.Select(e => e.Name).Distinct().Count());

    [Theory]
    [InlineData(MuscleGroup.Chest)]
    [InlineData(MuscleGroup.Calves)]
    [InlineData(MuscleGroup.Forearms)]
    public void SingleMuscle_ProducesExercisesTargetingIt(MuscleGroup m)
    {
        var r = _gen.Generate(Opts([m], Everything));
        Assert.NotEmpty(r.Exercises);
        Assert.All(r.Exercises, e => Assert.Contains(m, e.Exercise.Primary));
    }

    [Fact]
    public void OnlyUsesAvailableEquipment()
    {
        var r = _gen.Generate(Opts(Enum.GetValues<MuscleGroup>(), Equipment.Dumbbells, minutes: 90));
        Assert.All(r.Exercises, e => Assert.Equal(0, (int)(e.Exercise.Equipment & ~Equipment.Dumbbells)));
    }

    [Fact]
    public void RespectsFitnessLevel()
    {
        var r = _gen.Generate(Opts(Enum.GetValues<MuscleGroup>(), Everything, FitnessLevel.Beginner, minutes: 90));
        Assert.All(r.Exercises, e => Assert.Equal(FitnessLevel.Beginner, e.Exercise.Level));
    }

    [Fact]
    public void NoDuplicateExercises()
    {
        var r = _gen.Generate(Opts(Enum.GetValues<MuscleGroup>(), Everything, minutes: 90));
        Assert.Equal(r.Exercises.Count, r.Exercises.Select(e => e.Exercise.Name).Distinct().Count());
    }

    [Fact]
    public void EveryMuscleCovered_WhenTimeAllows()
    {
        var muscles = new[] { MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Abs };
        var r = _gen.Generate(Opts(muscles, Everything, minutes: 60));
        foreach (var m in muscles) Assert.Contains(r.Exercises, e => e.Exercise.Primary.Contains(m));
    }

    [Fact]
    public void LongerSessions_GetMoreWork()
    {
        var m = new[] { MuscleGroup.Chest, MuscleGroup.Lats };
        var short_ = _gen.Generate(Opts(m, Everything, minutes: 20)).Exercises.Count;
        var long_ = _gen.Generate(Opts(m, Everything, minutes: 75)).Exercises.Count;
        Assert.True(long_ > short_, $"{long_} should exceed {short_}");
    }

    [Theory]
    [InlineData(20)]
    [InlineData(45)]
    [InlineData(90)]
    public void EstimatedTime_StaysNearTarget(int minutes)
    {
        var r = _gen.Generate(Opts([MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.Quads], Everything, minutes: minutes));
        Assert.InRange(r.EstimatedMinutes, 1, minutes + 3);
    }

    [Fact]
    public void CompoundsComeBeforeIsolation_AndCoreIsLast()
    {
        var r = _gen.Generate(Opts([MuscleGroup.Chest, MuscleGroup.Triceps, MuscleGroup.Abs], Everything, minutes: 75));
        var firstIso = r.Exercises.ToList().FindIndex(e => !e.Exercise.Compound && !e.Exercise.Primary.All(p => p.IsCore()));
        var lastCompoundNonCore = r.Exercises.ToList().FindLastIndex(e => e.Exercise.Compound && !e.Exercise.Primary.All(p => p.IsCore()));
        if (firstIso >= 0) Assert.True(lastCompoundNonCore < firstIso);
        var firstCore = r.Exercises.ToList().FindIndex(e => e.Exercise.Primary.All(p => p.IsCore()));
        Assert.All(r.Exercises.Skip(firstCore), e => Assert.All(e.Exercise.Primary, p => Assert.True(p.IsCore())));
    }

    [Fact]
    public void SameSeed_IsDeterministic_DifferentSeedsVary()
    {
        var m = new[] { MuscleGroup.Chest, MuscleGroup.Shoulders };
        string Names(int seed) => string.Join(",", _gen.Generate(Opts(m, Everything, seed: seed)).Exercises.Select(e => e.Exercise.Name));
        Assert.Equal(Names(5), Names(5));
        Assert.Contains(Enumerable.Range(0, 20), s => Names(s) != Names(5));
    }

    [Fact]
    public void GoalChangesPrescription()
    {
        var m = new[] { MuscleGroup.Quads };
        var strength = _gen.Generate(Opts(m, Everything, goal: Goal.Strength)).Exercises[0];
        var endurance = _gen.Generate(Opts(m, Everything, goal: Goal.Endurance)).Exercises[0];
        Assert.True(strength.RestSeconds > endurance.RestSeconds);
    }

    [Fact]
    public void TimedExercises_UseSeconds()
    {
        var r = _gen.Generate(Opts([MuscleGroup.Abs], Equipment.None, FitnessLevel.Beginner, minutes: 90, seed: 3));
        foreach (var e in r.Exercises.Where(e => e.Exercise.Timed)) Assert.EndsWith("s", e.Reps);
    }

    [Fact]
    public void NoMuscles_Throws() =>
        Assert.Throws<ArgumentException>(() => _gen.Generate(Opts([], Everything)));

    [Fact]
    public void ImpossibleMuscle_IsReportedInNotes()
    {
        var onlyBarbellChest = new RoutineGenerator([new Exercise("X", [MuscleGroup.Chest], [], Equipment.Barbell, FitnessLevel.Beginner, true, "x")]);
        var r = onlyBarbellChest.Generate(Opts([MuscleGroup.Chest], Equipment.None));
        Assert.Empty(r.Exercises);
        Assert.Contains(r.Notes, n => n.Contains("Chest"));
    }

    [Fact]
    public void ToText_ContainsExercisesAndSections()
    {
        var text = _gen.Generate(Opts([MuscleGroup.Glutes], Everything)).ToText();
        Assert.Contains("WARM-UP", text);
        Assert.Contains("WORKOUT", text);
        Assert.Contains("COOL-DOWN", text);
    }
}
