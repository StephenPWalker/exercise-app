using System.Text.Json;
using ExerciseApp.Core.Models;

namespace ExerciseApp.Core.Services;

public enum ThemeChoice { System, Light, Dark }

/// <summary>User preferences and last-used workout options, persisted between launches.</summary>
public sealed class AppSettings
{
    public const double MinScale = 0.8, MaxScale = 2.0;

    public double TextScale { get; set; } = 1.0;
    public ThemeChoice Theme { get; set; } = ThemeChoice.System;
    public bool HighContrast { get; set; }

    public FitnessLevel Level { get; set; } = FitnessLevel.Beginner;
    public Goal Goal { get; set; } = Goal.Hypertrophy;
    public int Minutes { get; set; } = 45;
    public int DaysPerWeek { get; set; } = 1;

    /// <summary>The weekdays the user trains on. Empty in older settings files; filled from <see cref="DaysPerWeek"/>.</summary>
    public List<DayOfWeek> TrainingDays { get; set; } = [];

    /// <summary>Muscles marked as injured, so they are protected in every plan.</summary>
    public List<MuscleGroup> Injured { get; set; } = [];
    public Equipment Equipment { get; set; } = Equipment.None;

    /// <summary>Clamp values read from disk so a hand-edited file can't break the UI.</summary>
    public AppSettings Sanitized()
    {
        TextScale = double.IsFinite(TextScale) ? Math.Clamp(TextScale, MinScale, MaxScale) : 1.0;
        if (!Enum.IsDefined(Theme)) Theme = ThemeChoice.System;
        if (!Enum.IsDefined(Level)) Level = FitnessLevel.Beginner;
        if (!Enum.IsDefined(Goal)) Goal = Goal.Hypertrophy;
        Minutes = Math.Clamp(Minutes, 10, 180);
        DaysPerWeek = Math.Clamp(DaysPerWeek, 1, 7);
        TrainingDays = [.. WeekSchedule.Normalize(TrainingDays.Where(Enum.IsDefined))];
        if (TrainingDays.Count == 0) TrainingDays = [.. WeekSchedule.Default(DaysPerWeek)];
        Injured = [.. Injured.Where(Enum.IsDefined).Distinct()];
        return this;
    }
}

public sealed class SettingsStore(string? path = null)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    public string Path { get; } = path ?? System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MuscleFocus", "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(Path))
                return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path), Options) ?? new()).Sanitized();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new AppSettings().Sanitized();
    }

    /// <summary>Best effort: failing to save preferences should never crash the app.</summary>
    public void Save(AppSettings s)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, JsonSerializer.Serialize(s, Options));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
