using System.Text.Json;
using System.Text.Json.Serialization;
using ExerciseApp.Core.Data;
using ExerciseApp.Core.Models;

namespace ExerciseApp.Core.Services;

// ---- On-disk shapes. Exercises are stored by name so the exercise library can evolve. ----

public sealed class SavedExercise
{
    public string Name { get; set; } = "";
    public int Sets { get; set; }
    public string Reps { get; set; } = "";
    public int RestSeconds { get; set; }
    public bool Locked { get; set; }
}

public sealed class SavedDay
{
    public List<MuscleGroup> Muscles { get; set; } = [];
    public string? DayLabel { get; set; }
    public List<SavedExercise> Exercises { get; set; } = [];
}

public sealed class SavedOptions
{
    public List<MuscleGroup> Muscles { get; set; } = [];
    public FitnessLevel Level { get; set; }
    public Goal Goal { get; set; }
    public int Minutes { get; set; } = 45;
    public Equipment Equipment { get; set; }
    public int DaysPerWeek { get; set; } = 1;
    public List<MuscleGroup> Injured { get; set; } = [];
    public List<DayOfWeek> TrainingDays { get; set; } = [];
}

public sealed class SavedPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public DateTime SavedAt { get; set; } = DateTime.Now;
    public string Title { get; set; } = "";
    public SavedOptions Options { get; set; } = new();
    public List<SavedDay> Days { get; set; } = [];
    public List<string> Notes { get; set; } = [];
}

/// <summary>A workout the user marked as done.</summary>
public sealed class HistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Date { get; set; } = DateTime.Now;
    public string Title { get; set; } = "";
    public List<MuscleGroup> Muscles { get; set; } = [];
    public List<string> Exercises { get; set; } = [];
    public int Minutes { get; set; }
}

public sealed class LibraryData
{
    public List<SavedPlan> Plans { get; set; } = [];
    public List<HistoryEntry> History { get; set; } = [];
}

/// <summary>Converts between live plans and their saved form.</summary>
public static class PlanSerializer
{
    public static SavedPlan ToSaved(WorkoutPlan plan, string name, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = name,
        SavedAt = DateTime.Now,
        Title = plan.Title,
        Notes = [.. plan.Notes],
        Options = new SavedOptions
        {
            Muscles = [.. plan.Options.Muscles],
            Level = plan.Options.Level,
            Goal = plan.Options.Goal,
            Minutes = plan.Options.Minutes,
            Equipment = plan.Options.Available,
            DaysPerWeek = plan.Options.DaysPerWeek,
            Injured = [.. plan.Options.Injured ?? []],
            TrainingDays = [.. plan.Options.TrainingDays ?? []],
        },
        Days = plan.Days.Select(d => new SavedDay
        {
            Muscles = [.. d.Muscles],
            DayLabel = d.DayLabel,
            Exercises = d.Exercises.Select(e => new SavedExercise
            {
                Name = e.Exercise.Name, Sets = e.Sets, Reps = e.Reps, RestSeconds = e.RestSeconds, Locked = e.Locked,
            }).ToList(),
        }).ToList(),
    };

    /// <summary>Rebuilds a plan. Exercises no longer in the library are dropped.</summary>
    public static WorkoutPlan FromSaved(SavedPlan s)
    {
        var o = s.Options;
        var options = new WorkoutOptions([.. o.Muscles], o.Level, o.Goal, o.Minutes, o.Equipment, null, o.DaysPerWeek,
            [.. o.Injured], o.TrainingDays.Count > 0 ? [.. o.TrainingDays] : null);
        var days = s.Days.Select(d =>
        {
            var exercises = d.Exercises
                .Select(e => ExerciseLibrary.Find(e.Name) is { } ex ? new RoutineExercise(ex, e.Sets, e.Reps, e.RestSeconds, e.Locked) : null)
                .OfType<RoutineExercise>()
                .ToList();
            return RoutineBuilder.Assemble(d.Muscles, exercises, o.Goal, d.DayLabel, o.Injured);
        }).ToList();
        return new WorkoutPlan(s.Title, options, days, s.Notes);
    }

    public static HistoryEntry ToHistory(Routine day) => new()
    {
        Title = day.FullTitle,
        Muscles = [.. day.Muscles],
        Exercises = day.Exercises.Select(e => $"{e.Exercise.Name} — {e.Prescription}").ToList(),
        Minutes = day.EstimatedMinutes,
    };
}

/// <summary>Reads and writes saved plans and workout history as one JSON file.</summary>
public sealed class LibraryStore(string? path = null)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Path { get; } = path ?? System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MuscleFocus", "library.json");

    public LibraryData Load()
    {
        try
        {
            if (File.Exists(Path))
                return JsonSerializer.Deserialize<LibraryData>(File.ReadAllText(Path), Options) ?? new();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new LibraryData();
    }

    /// <summary>Writes via a temp file so a crash mid-save can't corrupt existing data. Returns false on failure.</summary>
    public bool Save(LibraryData data)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            var tmp = Path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(data, Options));
            File.Move(tmp, Path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
