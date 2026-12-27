using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;
using ExerciseApp.ViewModels;

namespace ExerciseApp.Tests;

public class ViewModelTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("mf-vm-").FullName;
    private DateTime _now = new(2026, 12, 22, 9, 0, 0);

    public void Dispose() => Directory.Delete(_dir, true);

    private MainViewModel NewVm()
    {
        var store = new SettingsStore(Path.Combine(_dir, "settings.json"));
        return new MainViewModel(store.Load(), store, new LibraryStore(Path.Combine(_dir, "library.json")), () => _now);
    }

    private static void Pick(MainViewModel vm, params MuscleGroup[] muscles)
    {
        foreach (var m in vm.Muscles) m.IsSelected = muscles.Contains(m.Muscle);
    }

    private static MainViewModel WithAllEquipment(MainViewModel vm)
    {
        foreach (var e in vm.Equipment) e.IsSelected = true;
        vm.Level = FitnessLevel.Intermediate;
        return vm;
    }

    // ------------------------------------------------------------ generating

    [Fact]
    public void Generate_WithNothingSelected_ShowsMessage_AndNoPlan()
    {
        var vm = NewVm();
        vm.Generate();
        Assert.False(vm.HasRoutine);
        Assert.True(vm.HasMessage);
    }

    [Fact]
    public void Generate_SingleDay_HasNoDaySelector()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        Assert.True(vm.HasRoutine);
        Assert.False(vm.HasMultipleDays);
        Assert.NotEmpty(vm.Rows);
        Assert.False(vm.HasMessage);
    }

    [Fact]
    public void Generate_Weekly_OffersDays_AndSwitchingChangesTheRoutine()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats);
        vm.SetTrainingDays(WeekSchedule.Default(3));
        vm.Generate();

        Assert.True(vm.HasMultipleDays);
        Assert.Equal(3, vm.Days.Count);
        var first = vm.RoutineTitle;
        var changed = new List<string>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName!);

        vm.SelectedDayIndex = 1;
        Assert.NotEqual(first, vm.RoutineTitle);
        Assert.Contains("Rows", changed);
        Assert.StartsWith("Wednesday", vm.RoutineTitle);
    }

    [Fact]
    public void SelectedDayIndex_IgnoresOutOfRange()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.SelectedDayIndex = 5;
        vm.SelectedDayIndex = -1;
        Assert.Equal(0, vm.SelectedDayIndex);
    }

    // -------------------------------------------------------- lock / swap / re-roll

    [Fact]
    public void Locking_UpdatesPlan_WithoutRebuildingRows()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        var rows = vm.Rows;

        rows[1].IsLocked = true;

        Assert.Same(rows, vm.Rows);
        Assert.True(vm.Routine!.Exercises[1].Locked);
        Assert.Contains("kept", vm.Status);

        rows[1].IsLocked = false;
        Assert.False(vm.Routine!.Exercises[1].Locked);
    }

    [Fact]
    public void Swap_ReplacesThatExercise_AndAnnouncesIt()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        var before = vm.Rows.Select(r => r.Name).ToList();

        vm.Swap(vm.Rows[0]);

        var after = vm.Rows.Select(r => r.Name).ToList();
        Assert.NotEqual(before[0], after[0]);
        Assert.Equal(before.Skip(1), after.Skip(1));
        Assert.Contains(before[0], vm.Status);
        Assert.Contains(after[0], vm.Status);
    }

    [Fact]
    public void Swap_ViaCommand_Works()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        var first = vm.Rows[0].Name;
        vm.SwapCommand.Execute(vm.Rows[0]);
        Assert.NotEqual(first, vm.Rows[0].Name);
    }

    [Fact]
    public void Reroll_KeepsLockedExercises_AndChangesTheRest()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats);
        vm.Generate();
        var keepName = vm.Rows[0].Name;
        vm.Rows[0].IsLocked = true;
        var before = vm.Rows.Select(r => r.Name).ToList();

        vm.RerollDay();

        var after = vm.Rows.Select(r => r.Name).ToList();
        Assert.Contains(keepName, after);
        Assert.True(vm.Rows.First(r => r.Name == keepName).IsLocked);
        Assert.NotEqual(before.Order(), after.Order());
        Assert.Contains("keeping 1 locked", vm.Status);
    }

    [Fact]
    public void Reroll_OnlyAffectsTheCurrentDay()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats);
        vm.SetTrainingDays(WeekSchedule.Default(3));
        vm.Generate();
        var day0 = vm.Plan!.Days[0].Exercises.Select(e => e.Exercise.Name).ToList();
        vm.SelectedDayIndex = 1;

        vm.RerollDay();

        Assert.Equal(day0, vm.Plan!.Days[0].Exercises.Select(e => e.Exercise.Name));
        Assert.Equal("Wednesday", vm.Plan.Days[1].DayLabel);
    }

    // ------------------------------------------------------------------ saving

    [Fact]
    public void Save_AddsToList_AndSurvivesRestart()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Glutes, MuscleGroup.Hamstrings);
        vm.Generate();
        vm.PlanName = "Leg day";
        vm.SaveCommand.Execute(null);

        Assert.Single(vm.SavedPlans);
        Assert.True(vm.HasSavedPlans);
        Assert.Equal("Saved (1)", vm.SavedTabHeader);
        Assert.Contains("Leg day", vm.Status);

        var restarted = NewVm();
        Assert.Equal("Leg day", Assert.Single(restarted.SavedPlans).Name);
    }

    [Fact]
    public void Save_WithSameName_UpdatesInsteadOfDuplicating()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.PlanName = "Mine";
        vm.SavePlan();
        vm.PlanName = "MINE";
        vm.SavePlan();
        Assert.Single(vm.SavedPlans);
        Assert.Contains("Updated", vm.Status);
    }

    [Fact]
    public void Save_WithBlankName_UsesPlanTitle()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.PlanName = "   ";
        vm.SavePlan();
        Assert.Equal(vm.PlanTitle, vm.SavedPlans[0].Name);
    }

    [Fact]
    public void Save_PreservesLocksAndSwaps()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        vm.Swap(vm.Rows[0]);
        vm.Rows[1].IsLocked = true;
        var names = vm.Rows.Select(r => r.Name).ToList();
        vm.SavePlan();

        var other = NewVm();
        other.LoadPlan(other.SavedPlans[0]);
        Assert.Equal(names, other.Rows.Select(r => r.Name));
        Assert.True(other.Rows[1].IsLocked);
    }

    [Fact]
    public void Load_RestoresSetupPanel_AndShowsRoutineTab()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Goal = Goal.Strength;
        vm.Minutes = 60;
        vm.SetTrainingDays(WeekSchedule.Default(2));
        vm.Generate();
        vm.SavePlan();

        var other = NewVm();
        other.SelectedTab = MainViewModel.HistoryTab;
        other.LoadPlan(other.SavedPlans[0]);

        Assert.Equal(Goal.Strength, other.Goal);
        Assert.Equal(60, other.Minutes);
        Assert.Equal(2, other.DaysPerWeek);
        Assert.Equal([MuscleGroup.Chest, MuscleGroup.Quads], other.Muscles.Where(m => m.IsSelected).Select(m => m.Muscle));
        Assert.All(other.Equipment, e => Assert.True(e.IsSelected));
        Assert.Equal(MainViewModel.RoutineTab, other.SelectedTab);
        Assert.True(other.HasMultipleDays);

        // ...and a loaded plan can be adjusted like a fresh one.
        var first = other.Rows[0].Name;
        other.Swap(other.Rows[0]);
        Assert.NotEqual(first, other.Rows[0].Name);
    }

    [Fact]
    public void DeleteSaved_RemovesFromListAndDisk()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.SavePlan();
        vm.DeleteSavedCommand.Execute(vm.SavedPlans[0]);
        Assert.Empty(vm.SavedPlans);
        Assert.False(vm.HasSavedPlans);
        Assert.Empty(NewVm().SavedPlans);
    }

    // ----------------------------------------------------------------- history

    [Fact]
    public void LogWorkout_RecordsCurrentDay_WithInjectedClock()
    {
        var vm = WithAllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats);
        vm.SetTrainingDays(WeekSchedule.Default(3));
        vm.Generate();
        vm.SelectedDayIndex = 2;

        vm.LogCommand.Execute(null);

        var item = Assert.Single(vm.History);
        Assert.StartsWith("Friday", item.Title);
        Assert.Equal(_now, item.Entry.Date);
        Assert.Equal(vm.Rows.Count, item.Entry.Exercises.Count);
        Assert.Equal("1 workout in the last 7 days · 1 in total", vm.HistorySummary);
        Assert.True(vm.HasHistory);
    }

    [Fact]
    public void History_SurvivesRestart_AndReportsLastTrained()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.LogWorkout();
        _now = _now.AddDays(3);
        Pick(vm, MuscleGroup.Quads);
        vm.Generate();
        vm.LogWorkout();

        var restarted = NewVm();
        Assert.Equal(2, restarted.History.Count);
        Assert.Equal("Quads — today", restarted.LastTrained[0]);
        Assert.Equal("Chest — 3 days ago", restarted.LastTrained[1]);
        Assert.Equal("2 workouts in the last 7 days · 2 in total", restarted.HistorySummary);
    }

    [Fact]
    public void DeleteHistory_Removes()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.LogWorkout();
        vm.DeleteHistoryCommand.Execute(vm.History[0]);
        Assert.Empty(vm.History);
        Assert.Equal("No workouts logged yet.", vm.HistorySummary);
        Assert.Empty(NewVm().History);
    }

    [Fact]
    public void Settings_IncludeTrainingDays_AndPersist()
    {
        var vm = NewVm();
        vm.SetTrainingDays(WeekSchedule.Default(4));
        var saved = new SettingsStore(Path.Combine(_dir, "settings.json")).Load();
        Assert.Equal(4, saved.DaysPerWeek);
        Assert.Equal(WeekSchedule.Default(4), saved.TrainingDays);
    }
}

public class HistoryStatsTests
{
    private static HistoryEntry E(DateTime d, params MuscleGroup[] m) => new() { Date = d, Muscles = [.. m] };
    private static readonly DateTime Now = new(2026, 12, 22, 9, 0, 0);

    [Fact]
    public void WorkoutsInLast7Days_CountsCalendarDays()
    {
        var h = new[] { E(Now, MuscleGroup.Abs), E(Now.AddDays(-6).AddHours(-8)), E(Now.AddDays(-7)) };
        Assert.Equal(2, HistoryStats.WorkoutsInLastDays(h, 7, Now));
    }

    [Theory]
    [InlineData(0, "today")]
    [InlineData(1, "yesterday")]
    [InlineData(5, "5 days ago")]
    public void DaysAgo_ReadsNaturally(int days, string expected) =>
        Assert.Equal(expected, HistoryStats.DaysAgo(Now.AddDays(-days), Now));

    [Fact]
    public void LastTrained_UsesNewestDate_AndSortsNewestFirst()
    {
        var h = new[] { E(Now.AddDays(-5), MuscleGroup.Chest, MuscleGroup.Abs), E(Now.AddDays(-1), MuscleGroup.Chest) };
        var last = HistoryStats.LastTrained(h);
        Assert.Equal(MuscleGroup.Chest, last[0].Muscle);
        Assert.Equal(Now.AddDays(-1), last[0].Date);
        Assert.Equal(MuscleGroup.Abs, last[1].Muscle);
    }
}

public class WholeBodyTests
{
    private static MainViewModel Vm() => new();

    [Fact]
    public void WholeBodyPreset_SelectsEveryMuscle_AndIsListedFirst()
    {
        var vm = Vm();
        Assert.Equal(MuscleGroupInfo.WholeBody, vm.PresetNames.First());
        vm.PresetCommand.Execute(MuscleGroupInfo.WholeBody);
        Assert.All(vm.Muscles, m => Assert.True(m.IsSelected));
        Assert.Equal(Enum.GetValues<MuscleGroup>().Length, vm.Muscles.Count(m => m.IsSelected));
    }

    [Fact]
    public void WholeBodyPreset_SuggestsAWeeklySplit_WhenOnOneDay()
    {
        var vm = Vm();
        Assert.Equal(1, vm.DaysPerWeek);
        vm.PresetCommand.Execute(MuscleGroupInfo.WholeBody);
        Assert.Equal(3, vm.DaysPerWeek);
        Assert.Contains("Training days set to Mon, Wed and Fri", vm.Status);

        vm.Generate();
        Assert.Equal(3, vm.Days.Count);
        Assert.Equal(Enum.GetValues<MuscleGroup>().Length, vm.Plan!.Days.SelectMany(d => d.Muscles).Distinct().Count());
    }

    [Fact]
    public void WholeBodyPreset_RespectsAnExistingMultiDayChoice()
    {
        var vm = Vm();
        vm.SetTrainingDays(WeekSchedule.Default(5));
        vm.PresetCommand.Execute(MuscleGroupInfo.WholeBody);
        Assert.Equal(5, vm.DaysPerWeek);
        Assert.Equal("", vm.Status);
    }

    [Fact]
    public void OtherPresets_DoNotChangeDays()
    {
        var vm = Vm();
        vm.PresetCommand.Execute("Core");
        Assert.Equal(1, vm.DaysPerWeek);
    }

    [Fact]
    public void Hint_AppearsOnlyWhenCrowdedAndOneDay()
    {
        var vm = Vm();
        Assert.False(vm.HasDaysHint);

        foreach (var m in vm.Muscles) m.IsSelected = true; // picked by hand, not via the preset
        Assert.True(vm.HasDaysHint);

        vm.SetTrainingDays(WeekSchedule.Default(3));
        Assert.False(vm.HasDaysHint);
        vm.SetTrainingDays(WeekSchedule.Default(1));
        Assert.True(vm.HasDaysHint);

        vm.ClearCommand.Execute(null);
        Assert.False(vm.HasDaysHint);
    }

    [Fact]
    public void HintRaisesChangeNotifications()
    {
        var vm = Vm();
        var raised = new List<string>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName!);
        vm.Muscles[0].IsSelected = true;
        Assert.Contains(nameof(MainViewModel.HasDaysHint), raised);
    }
}

public class WeekdayInjuryCalendarTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("mf-vm2-").FullName;
    private DateTime _now = new(2026, 12, 22, 9, 0, 0); // a Tuesday
    public void Dispose() => Directory.Delete(_dir, true);

    // Loads settings from disk exactly as the app does at startup, so "restart" tests are honest.
    private MainViewModel NewVm()
    {
        var store = new SettingsStore(Path.Combine(_dir, "settings.json"));
        return new MainViewModel(store.Load(), store, new LibraryStore(Path.Combine(_dir, "library.json")), () => _now);
    }

    private static void Pick(MainViewModel vm, params MuscleGroup[] m)
    {
        foreach (var x in vm.Muscles) x.IsSelected = m.Contains(x.Muscle);
    }

    private static MainViewModel AllEquipment(MainViewModel vm)
    {
        foreach (var e in vm.Equipment) e.IsSelected = true;
        vm.Level = FitnessLevel.Intermediate;
        return vm;
    }

    // ------------------------------------------------------------ training days

    [Fact]
    public void Weekdays_StartWithMondayOnly_AndCannotBeEmptied()
    {
        var vm = NewVm();
        Assert.Equal([DayOfWeek.Monday], vm.TrainingDays);
        vm.Weekdays[0].IsSelected = false; // try to clear the last day
        Assert.Equal(1, vm.DaysPerWeek);
        Assert.True(vm.Weekdays[0].IsSelected);
    }

    [Fact]
    public void TogglingWeekdays_UpdatesSummary_AndPersists()
    {
        var vm = NewVm();
        vm.Weekdays.First(w => w.Day == DayOfWeek.Wednesday).IsSelected = true;
        vm.Weekdays.First(w => w.Day == DayOfWeek.Saturday).IsSelected = true;
        Assert.Equal(3, vm.DaysPerWeek);
        Assert.Equal("3 days a week: Mon, Wed, Sat", vm.TrainingDaysSummary);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Saturday],
            new SettingsStore(Path.Combine(_dir, "settings.json")).Load().TrainingDays);
    }

    [Fact]
    public void PlanIsLaidOutOnTheChosenWeekdays()
    {
        var vm = AllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats);
        vm.SetTrainingDays([DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Sunday]);
        vm.Generate();
        Assert.Equal(["Tuesday", "Thursday", "Sunday"], vm.Plan!.Days.Select(d => d.DayLabel));
        Assert.StartsWith("Tuesday", vm.Days[0].Label);
    }

    // ----------------------------------------------------------------- injuries

    [Fact]
    public void MarkingInjury_DeselectsThatMuscle_AndBlocksSelectingIt()
    {
        var vm = NewVm();
        var chest = vm.Muscles.First(m => m.Muscle == MuscleGroup.Chest);
        chest.IsSelected = true;
        chest.IsInjured = true;
        Assert.False(chest.IsSelected);
        Assert.True(vm.HasInjuries);
        Assert.Equal("Avoiding: Chest", vm.InjurySummary);

        chest.IsSelected = true; // e.g. a click on the diagram or chip
        Assert.False(chest.IsSelected);
    }

    [Fact]
    public void PresetsSkipInjuredMuscles()
    {
        var vm = NewVm();
        vm.Muscles.First(m => m.Muscle == MuscleGroup.Triceps).IsInjured = true;
        vm.PresetCommand.Execute("Push");
        Assert.Equal([MuscleGroup.Chest, MuscleGroup.Shoulders], vm.Muscles.Where(m => m.IsSelected).Select(m => m.Muscle));
        vm.PresetCommand.Execute(MuscleGroupInfo.WholeBody);
        Assert.Equal(Enum.GetValues<MuscleGroup>().Length - 1, vm.Muscles.Count(m => m.IsSelected));
    }

    [Fact]
    public void InjuryPresets_SetAndClear()
    {
        var vm = NewVm();
        vm.InjuryPresetCommand.Execute("Arms");
        Assert.Equal([MuscleGroup.Biceps, MuscleGroup.Triceps, MuscleGroup.Forearms], vm.InjuredMuscles);
        vm.InjuryPresetCommand.Execute("Legs"); // replaces, doesn't add
        Assert.DoesNotContain(MuscleGroup.Biceps, vm.InjuredMuscles);
        vm.ClearInjuriesCommand.Execute(null);
        Assert.False(vm.HasInjuries);
        Assert.StartsWith("No injuries", vm.InjurySummary);
    }

    [Fact]
    public void Injuries_ShapeTheGeneratedPlan()
    {
        var vm = AllEquipment(NewVm());
        vm.InjuryPresetCommand.Execute("Shoulders");
        vm.PresetCommand.Execute(MuscleGroupInfo.WholeBody);
        vm.SetTrainingDays(WeekSchedule.Default(3));
        vm.Generate();

        var banned = new[] { MuscleGroup.Shoulders, MuscleGroup.Traps };
        Assert.All(vm.Plan!.Days.SelectMany(d => d.Exercises), e =>
        {
            Assert.Empty(e.Exercise.Primary.Intersect(banned));
            Assert.Empty(e.Exercise.Secondary.Intersect(banned));
        });
        Assert.True(vm.HasPlanNotes); // "Skipping…" only applies to selected muscles; here none were, so notes are the split guidance
    }

    [Fact]
    public void Injuries_PersistAcrossRestarts_AndTravelWithSavedPlans()
    {
        var vm = AllEquipment(NewVm());
        vm.InjuryPresetCommand.Execute("Arms");
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        vm.SavePlan();

        var restarted = NewVm();
        Assert.Equal([MuscleGroup.Biceps, MuscleGroup.Triceps, MuscleGroup.Forearms], restarted.InjuredMuscles);

        restarted.ClearInjuriesCommand.Execute(null);
        restarted.LoadPlan(restarted.SavedPlans[0]);
        Assert.Equal([MuscleGroup.Biceps, MuscleGroup.Triceps, MuscleGroup.Forearms], restarted.InjuredMuscles);
    }

    [Fact]
    public void SwapOnAPlanWithInjuries_StaysSafe()
    {
        var vm = AllEquipment(NewVm());
        vm.InjuryPresetCommand.Execute("Arms");
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        for (var i = 0; i < 5; i++) vm.Swap(vm.Rows[0]);
        var arms = new[] { MuscleGroup.Biceps, MuscleGroup.Triceps, MuscleGroup.Forearms };
        Assert.All(vm.Routine!.Exercises, e =>
        {
            Assert.Empty(e.Exercise.Primary.Intersect(arms));
            Assert.Empty(e.Exercise.Secondary.Intersect(arms));
        });
    }

    // ------------------------------------------------------------ rest-day awareness

    [Fact]
    public void SelectionWarns_AboutMusclesTrainedTodayOrYesterday()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.LogWorkout(); // chest today

        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        Assert.True(vm.HasRecoveryNote);
        Assert.Contains("Chest (today)", vm.RecoveryNote);
        Assert.DoesNotContain("Quads", vm.RecoveryNote);

        _now = _now.AddDays(2);
        Pick(vm, MuscleGroup.Chest); // re-raise
        Assert.False(vm.HasRecoveryNote);
    }

    [Fact]
    public void RoutineWarns_WhenItsMusclesAreStillRecovering()
    {
        var vm = AllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        Assert.False(vm.HasDayRecoveryNote);
        vm.LogWorkout();
        Assert.True(vm.HasDayRecoveryNote);
        Assert.Contains("Chest", vm.DayRecoveryNote);
    }

    // ---------------------------------------------------------------- calendar

    [Fact]
    public void Calendar_ShowsSixWeeks_MondayFirst_StartingInTheRightPlace()
    {
        var vm = NewVm(); // December 2026: the 1st is a Tuesday
        Assert.Equal("December 2026", vm.CalendarTitle);
        Assert.Equal(42, vm.CalendarDays.Count);
        Assert.Equal(new DateTime(2026, 11, 30), vm.CalendarDays[0].Date); // Monday before the 1st
        Assert.Equal(DayOfWeek.Monday, vm.CalendarDays[0].Date.DayOfWeek);
        Assert.False(vm.CalendarDays[0].InMonth);
        Assert.True(vm.CalendarDays[1].InMonth);
        Assert.Equal(["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"], vm.WeekdayHeaders);
        Assert.True(vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 22)).IsToday);
    }

    [Fact]
    public void Calendar_MarksLoggedDays_WithCounts()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.LogWorkout();
        vm.LogWorkout(); // two on the same day
        var today = vm.CalendarDays.Single(d => d.IsToday);
        Assert.True(today.HasWorkout);
        Assert.Equal(2, today.Count);
        Assert.Equal("✓ ×2", today.Marker);
        Assert.Contains("2 workouts logged", today.Accessible);
        Assert.Equal(1, vm.CalendarDays.Count(d => d.HasWorkout));
    }

    [Fact]
    public void ClickingADate_ShowsThatDaysWorkout()
    {
        var vm = AllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads);
        vm.Generate();
        vm.LogWorkout();
        var expected = vm.Rows.Count;

        _now = _now.AddDays(1);
        vm.TodayCommand.Execute(null);
        Assert.False(vm.HasSelectedEntries);
        Assert.Equal("Rest day: no workout logged.", vm.SelectedEmptyText);

        vm.SelectDateCommand.Execute(vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 22)));
        Assert.True(vm.HasSelectedEntries);
        Assert.Equal(expected, vm.SelectedEntries[0].Entry.Exercises.Count);
        Assert.Equal("Tuesday 22 December 2026", vm.SelectedDateText);
        Assert.True(vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 22)).IsSelected);
    }

    [Fact]
    public void Calendar_NavigatesMonths_AndSelectingAnotherMonthsDateSwitchesMonth()
    {
        var vm = NewVm();
        vm.NextMonthCommand.Execute(null);
        Assert.Equal("January 2027", vm.CalendarTitle);
        vm.PreviousMonthCommand.Execute(null);
        vm.PreviousMonthCommand.Execute(null);
        Assert.Equal("November 2026", vm.CalendarTitle);

        vm.SelectDateCommand.Execute(vm.CalendarDays.Last()); // a trailing day from December
        Assert.Equal("December 2026", vm.CalendarTitle);
        vm.TodayCommand.Execute(null);
        Assert.Equal("December 2026", vm.CalendarTitle);
    }

    [Fact]
    public void Calendar_ShowsPlannedSessions_OnUpcomingWeekdays()
    {
        var vm = AllEquipment(NewVm());
        Pick(vm, MuscleGroup.Chest, MuscleGroup.Quads, MuscleGroup.Lats);
        vm.SetTrainingDays([DayOfWeek.Wednesday, DayOfWeek.Friday]);
        vm.Generate();

        var wed = vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 23));
        Assert.True(wed.IsPlanned);
        Assert.Equal("plan", wed.Marker);
        var fri = vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 25));
        Assert.True(fri.IsPlanned);
        Assert.False(vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 24)).IsPlanned);
        Assert.False(vm.CalendarDays.Single(d => d.Date == new DateTime(2026, 12, 16)).IsPlanned); // past Wednesday

        vm.SelectDateCommand.Execute(wed);
        Assert.StartsWith("Planned:", vm.SelectedEmptyText);
    }

    [Fact]
    public void DeletingAWorkout_ClearsItsCalendarMark()
    {
        var vm = NewVm();
        Pick(vm, MuscleGroup.Chest);
        vm.Generate();
        vm.LogWorkout();
        vm.DeleteHistoryCommand.Execute(vm.History[0]);
        Assert.DoesNotContain(vm.CalendarDays, d => d.HasWorkout);
        Assert.False(vm.HasSelectedEntries);
    }
}

public class LayoutTests
{
    [Theory]
    [InlineData(360, true)]
    [InlineData(430, true)]
    [InlineData(899, true)]
    [InlineData(900, false)]
    [InlineData(1360, false)]
    public void LayoutIsChosenByWidth(double width, bool phone) =>
        Assert.Equal(phone, ExerciseApp.Views.MainView.UsePhoneLayout(width));

    [Fact]
    public void BeforeFirstLayout_DesktopOsAssumesDesktop() =>
        Assert.Equal(OperatingSystem.IsAndroid() || OperatingSystem.IsIOS(), ExerciseApp.Views.MainView.UsePhoneLayout(0));

    [Fact]
    public void BuildingARoutine_JumpsThePhoneLayoutToThePlan()
    {
        var vm = new MainViewModel();
        Assert.Equal(0, vm.MobilePage);
        vm.Muscles[0].IsSelected = true;
        vm.Generate();
        Assert.Equal(MainViewModel.PlanPage, vm.MobilePage);
    }

    [Fact]
    public void FailedBuild_StaysOnTheCurrentPage()
    {
        var vm = new MainViewModel { MobilePage = 1 };
        vm.Generate(); // nothing selected
        Assert.Equal(1, vm.MobilePage);
    }

    [Fact]
    public void Printing_IsOnlyOfferedOnDesktop() =>
        Assert.Equal(!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS(), new MainViewModel().CanPrint);
}
