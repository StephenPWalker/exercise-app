namespace ExerciseApp.Core.Models;

/// <summary>Muscle groups the user can focus on. Declaration order roughly follows training priority (big to small).</summary>
public enum MuscleGroup
{
    Chest,
    Lats,
    Quads,
    Glutes,
    Hamstrings,
    Shoulders,
    Traps,
    LowerBack,
    Biceps,
    Triceps,
    Abs,
    Obliques,
    Forearms,
    Calves,
}

public static class MuscleGroupInfo
{
    public static string DisplayName(this MuscleGroup m) => m switch
    {
        MuscleGroup.LowerBack => "Lower Back",
        _ => m.ToString(),
    };

    public static bool IsCore(this MuscleGroup m) =>
        m is MuscleGroup.Abs or MuscleGroup.Obliques or MuscleGroup.LowerBack;

    public const string WholeBody = "Whole body";

    /// <summary>At this many muscles in a single session the workout gets long; the UI suggests splitting it over days.</summary>
    public const int CrowdedSessionThreshold = 8;

    /// <summary>Quick-select groups for marking injuries.</summary>
    public static IReadOnlyDictionary<string, MuscleGroup[]> InjuryPresets { get; } = new Dictionary<string, MuscleGroup[]>
    {
        ["Arms"] = [MuscleGroup.Biceps, MuscleGroup.Triceps, MuscleGroup.Forearms],
        ["Shoulders"] = [MuscleGroup.Shoulders, MuscleGroup.Traps],
        ["Back"] = [MuscleGroup.Lats, MuscleGroup.Traps, MuscleGroup.LowerBack],
        ["Legs"] = [MuscleGroup.Quads, MuscleGroup.Hamstrings, MuscleGroup.Glutes, MuscleGroup.Calves],
    };

    /// <summary>Quick-select presets shown in the UI.</summary>
    public static IReadOnlyDictionary<string, MuscleGroup[]> Presets { get; } = new Dictionary<string, MuscleGroup[]>
    {
        [WholeBody] = Enum.GetValues<MuscleGroup>(),
        ["Upper body"] = [MuscleGroup.Chest, MuscleGroup.Lats, MuscleGroup.Shoulders, MuscleGroup.Biceps, MuscleGroup.Triceps],
        ["Lower body"] = [MuscleGroup.Quads, MuscleGroup.Glutes, MuscleGroup.Hamstrings, MuscleGroup.Calves],
        ["Core"] = [MuscleGroup.Abs, MuscleGroup.Obliques, MuscleGroup.LowerBack],
        ["Push"] = [MuscleGroup.Chest, MuscleGroup.Shoulders, MuscleGroup.Triceps],
        ["Pull"] = [MuscleGroup.Lats, MuscleGroup.Traps, MuscleGroup.Biceps, MuscleGroup.Forearms],
    };
}
