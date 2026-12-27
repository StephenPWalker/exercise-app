using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;

namespace ExerciseApp.Tests;

public class SettingsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("mf-test-").FullName;
    private string FilePath => Path.Combine(_dir, "sub", "settings.json");

    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void MissingFile_GivesDefaults() =>
        Assert.Equal(1.0, new SettingsStore(FilePath).Load().TextScale);

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var store = new SettingsStore(FilePath);
        store.Save(new AppSettings
        {
            TextScale = 1.5, Theme = ThemeChoice.Dark, HighContrast = true,
            Goal = Goal.Strength, Level = FitnessLevel.Advanced, Minutes = 60,
            Equipment = Equipment.Dumbbells | Equipment.Bench,
        });
        var s = store.Load();
        Assert.Equal(1.5, s.TextScale);
        Assert.Equal(ThemeChoice.Dark, s.Theme);
        Assert.True(s.HighContrast);
        Assert.Equal(Goal.Strength, s.Goal);
        Assert.Equal(Equipment.Dumbbells | Equipment.Bench, s.Equipment);
    }

    [Fact]
    public void CorruptFile_FallsBackToDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ not json");
        Assert.Equal(45, new SettingsStore(FilePath).Load().Minutes);
    }

    [Fact]
    public void OutOfRangeValues_AreClamped()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """{ "TextScale": 99, "Minutes": -5, "Theme": "Dark" }""");
        var s = new SettingsStore(FilePath).Load();
        Assert.Equal(AppSettings.MaxScale, s.TextScale);
        Assert.Equal(10, s.Minutes);
        Assert.Equal(ThemeChoice.Dark, s.Theme);
    }
}

public class FirstRunTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("mf-first-").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact]
    public void NoSettingsFile_StillGivesATrainingDay()
    {
        var s = new SettingsStore(Path.Combine(_dir, "none.json")).Load();
        Assert.Equal([DayOfWeek.Monday], s.TrainingDays);
    }

    [Fact]
    public void ViewModel_SurvivesSettingsWithNoDays()
    {
        var vm = new ExerciseApp.ViewModels.MainViewModel(new AppSettings { TrainingDays = [] }, null, null);
        Assert.Equal(1, vm.DaysPerWeek);
        Assert.Contains("Monday", vm.TrainingDaysSummary);
    }
}
