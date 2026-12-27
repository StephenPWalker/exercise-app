namespace ExerciseApp.Core.Models;

[Flags]
public enum Equipment
{
    None = 0, // bodyweight only
    Dumbbells = 1,
    Barbell = 2,
    Machine = 4, // machines and cable stations
    Bands = 8,
    PullUpBar = 16,
    Bench = 32, // bench, sturdy box or chair
}

public enum FitnessLevel
{
    Beginner,
    Intermediate,
    Advanced,
}

public enum Goal
{
    Hypertrophy,
    Strength,
    Endurance,
}

/// <param name="Equipment">All flags listed are required to perform the exercise.</param>
/// <param name="Level">Minimum fitness level for which the exercise is suitable.</param>
/// <param name="Timed">True for isometric holds, which are prescribed in seconds rather than reps.</param>
public sealed record Exercise(
    string Name,
    MuscleGroup[] Primary,
    MuscleGroup[] Secondary,
    Equipment Equipment,
    FitnessLevel Level,
    bool Compound,
    string Instructions,
    bool Timed = false)
{
    public string PrimaryText => string.Join(" · ", Primary.Select(m => m.DisplayName()));

    public string EquipmentText => Equipment == Equipment.None
        ? "Bodyweight"
        : string.Join(" + ", Enum.GetValues<Equipment>().Where(f => f != Equipment.None && Equipment.HasFlag(f)));
}
