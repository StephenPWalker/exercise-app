using System.Collections.ObjectModel;
using System.Windows.Input;
using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;
using ExerciseApp.Services;

namespace ExerciseApp.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    public const int RoutineTab = 0, SavedTab = 1, HistoryTab = 2;

    private readonly RoutineGenerator _generator = new();
    private readonly AppSettings _settings;
    private readonly SettingsStore? _settingsStore;
    private readonly LibraryStore? _libraryStore;
    private readonly LibraryData _data;
    private readonly Func<DateTime> _now;

    private FitnessLevel _level;
    private Goal _goal;
    private int _minutes;
    private bool _updatingDays;
    private DateTime _month;
    private DateTime _selectedDate;
    private WorkoutPlan? _plan;
    private int _dayIndex;
    private IReadOnlyList<ExerciseRow> _rows = [];
    private int _selectedTab;
    private string _planName = "";
    private string _message = "";
    private string _status = "";

    public MainViewModel() : this(new AppSettings(), null, null) { }

    public MainViewModel(AppSettings settings, SettingsStore? settingsStore, LibraryStore? libraryStore, Func<DateTime>? now = null)
    {
        _settings = settings;
        _settingsStore = settingsStore;
        _libraryStore = libraryStore;
        _now = now ?? (() => DateTime.Now);
        _data = libraryStore?.Load() ?? new LibraryData();
        _selectedDate = _now().Date;
        _month = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);

        _level = settings.Level;
        _goal = settings.Goal;
        _minutes = settings.Minutes;

        Muscles = new ObservableCollection<MuscleItem>(Enum.GetValues<MuscleGroup>().Select(m => new MuscleItem(m)));
        foreach (var m in Muscles)
        {
            if (settings.Injured.Contains(m.Muscle)) m.IsInjured = true;
            m.PropertyChanged += (_, e) => OnMuscleChanged(m, e.PropertyName);
        }

        // Always at least one training day, even if handed unsanitised settings.
        var days = settings.TrainingDays.Count > 0 ? settings.TrainingDays : [DayOfWeek.Monday];
        Weekdays = WeekSchedule.Week.Select(d => new WeekdayItem(d) { IsSelected = days.Contains(d) }).ToList();
        foreach (var w in Weekdays) w.PropertyChanged += (_, _) => OnWeekdaysChanged(w);

        Equipment =
        [
            new(Core.Models.Equipment.Dumbbells, "Dumbbells", false),
            new(Core.Models.Equipment.Barbell, "Barbell & rack", false),
            new(Core.Models.Equipment.Machine, "Machines / cables", false),
            new(Core.Models.Equipment.Bands, "Resistance bands", false),
            new(Core.Models.Equipment.PullUpBar, "Pull-up bar", false),
            new(Core.Models.Equipment.Bench, "Bench / sturdy box", false),
        ];
        foreach (var e in Equipment)
        {
            e.IsSelected = settings.Equipment.HasFlag(e.Flag);
            e.PropertyChanged += (_, _) => SaveSettings();
        }

        SavedPlans = new ObservableCollection<SavedPlanItem>(_data.Plans.OrderByDescending(p => p.SavedAt).Select(p => new SavedPlanItem(p)));
        History = new ObservableCollection<HistoryItem>(_data.History.OrderByDescending(h => h.Date).Select(h => new HistoryItem(h)));

        RefreshCalendar();

        IncreaseTextCommand = new RelayCommand(_ => TextScale += TextStep);
        DecreaseTextCommand = new RelayCommand(_ => TextScale -= TextStep);
        ResetTextCommand = new RelayCommand(_ => TextScale = 1.0);
        GenerateCommand = new RelayCommand(_ => Generate());
        ClearCommand = new RelayCommand(_ => SetSelection([]));
        PresetCommand = new RelayCommand(p =>
        {
            if (p is not string name || !MuscleGroupInfo.Presets.TryGetValue(name, out var group)) return;
            SetSelection(group);
            // A whole-body selection only makes sense as a split; suggest one rather than cramming everything into a day.
            if (name == MuscleGroupInfo.WholeBody && DaysPerWeek == 1)
            {
                SetTrainingDays(WeekSchedule.Default(3));
                Status = "Whole body selected. Training days set to Mon, Wed and Fri so the muscles are split across your week; change them if you prefer one full-body session.";
            }
        });
        SwapCommand = new RelayCommand(p => { if (p is ExerciseRow r) Swap(r); });
        RerollCommand = new RelayCommand(_ => RerollDay());
        SaveCommand = new RelayCommand(_ => SavePlan());
        LoadCommand = new RelayCommand(p => { if (p is SavedPlanItem i) LoadPlan(i); });
        DeleteSavedCommand = new RelayCommand(p => { if (p is SavedPlanItem i) DeleteSaved(i); });
        LogCommand = new RelayCommand(_ => LogWorkout());
        DeleteHistoryCommand = new RelayCommand(p => { if (p is HistoryItem i) DeleteHistory(i); });
        InjuryPresetCommand = new RelayCommand(p =>
        {
            if (p is string name && MuscleGroupInfo.InjuryPresets.TryGetValue(name, out var g)) SetInjuries(g);
        });
        ClearInjuriesCommand = new RelayCommand(_ => SetInjuries([]));
        PreviousMonthCommand = new RelayCommand(_ => ShowMonth(_month.AddMonths(-1)));
        NextMonthCommand = new RelayCommand(_ => ShowMonth(_month.AddMonths(1)));
        TodayCommand = new RelayCommand(_ => { _selectedDate = _now().Date; ShowMonth(new DateTime(_selectedDate.Year, _selectedDate.Month, 1)); });
        SelectDateCommand = new RelayCommand(p => { if (p is CalendarDay d) SelectDate(d.Date); });
    }

    // ------------------------------------------------------------------ inputs

    public ObservableCollection<MuscleItem> Muscles { get; }
    public IReadOnlyList<EquipmentItem> Equipment { get; }
    public IEnumerable<string> PresetNames => MuscleGroupInfo.Presets.Keys;
    public IReadOnlyList<FitnessLevel> Levels { get; } = Enum.GetValues<FitnessLevel>();
    public IReadOnlyList<Goal> Goals { get; } = Enum.GetValues<Goal>();
    public IReadOnlyList<int> DurationOptions { get; } = [20, 30, 45, 60, 75, 90];

    public ICommand IncreaseTextCommand { get; }
    public ICommand DecreaseTextCommand { get; }
    public ICommand ResetTextCommand { get; }
    public ICommand GenerateCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand PresetCommand { get; }
    public ICommand SwapCommand { get; }
    public ICommand RerollCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand DeleteSavedCommand { get; }
    public ICommand LogCommand { get; }
    public ICommand DeleteHistoryCommand { get; }
    public ICommand InjuryPresetCommand { get; }
    public ICommand ClearInjuriesCommand { get; }
    public ICommand PreviousMonthCommand { get; }
    public ICommand NextMonthCommand { get; }
    public ICommand TodayCommand { get; }
    public ICommand SelectDateCommand { get; }

    public FitnessLevel Level { get => _level; set { if (Set(ref _level, value)) SaveSettings(); } }
    public Goal Goal { get => _goal; set { if (Set(ref _goal, value)) SaveSettings(); } }
    public int Minutes { get => _minutes; set { if (Set(ref _minutes, value)) SaveSettings(); } }
    // ---------------------------------------------------------------- training days

    public IReadOnlyList<WeekdayItem> Weekdays { get; }
    public int DaysPerWeek => Weekdays.Count(w => w.IsSelected);
    public IReadOnlyList<DayOfWeek> TrainingDays => Weekdays.Where(w => w.IsSelected).Select(w => w.Day).ToList();

    public string TrainingDaysSummary => DaysPerWeek == 1
        ? $"One session ({Weekdays.First(w => w.IsSelected).Name})"
        : $"{DaysPerWeek} days a week: {string.Join(", ", Weekdays.Where(w => w.IsSelected).Select(w => WeekSchedule.Short(w.Day)))}";

    public void SetTrainingDays(IEnumerable<DayOfWeek> days)
    {
        var set = WeekSchedule.Normalize(days).ToHashSet();
        if (set.Count == 0) return;
        _updatingDays = true;
        foreach (var w in Weekdays) w.IsSelected = set.Contains(w.Day);
        _updatingDays = false;
        OnTrainingDaysChanged();
    }

    private void OnWeekdaysChanged(WeekdayItem changed)
    {
        if (_updatingDays) return;
        if (DaysPerWeek == 0) // a plan needs at least one day, so undo clearing the last one
        {
            _updatingDays = true;
            changed.IsSelected = true;
            _updatingDays = false;
        }
        OnTrainingDaysChanged();
    }

    private void OnTrainingDaysChanged()
    {
        SaveSettings();
        Raise(nameof(DaysPerWeek)); Raise(nameof(TrainingDaysSummary)); Raise(nameof(DaysHint)); Raise(nameof(HasDaysHint));
    }

    /// <summary>Shown when lots of muscles are picked but everything would go into one session.</summary>
    public string DaysHint => Muscles.Count(m => m.IsSelected) >= MuscleGroupInfo.CrowdedSessionThreshold && DaysPerWeek == 1
        ? "That's a lot of muscles for one session. Pick 3 or more training days to split them up."
        : "";
    public bool HasDaysHint => DaysHint.Length > 0;

    public string SelectionSummary
    {
        get
        {
            var picked = Muscles.Where(m => m.IsSelected).Select(m => m.Name).ToList();
            return picked.Count == 0 ? "Click the body to pick muscles to focus on" : string.Join(", ", picked);
        }
    }

    // ------------------------------------------------------ accessibility / appearance

    private const double TextStep = 0.1;

    public double TextScale
    {
        get => _settings.TextScale;
        set
        {
            var v = Math.Round(Math.Clamp(value, AppSettings.MinScale, AppSettings.MaxScale), 2);
            if (Math.Abs(v - _settings.TextScale) < 0.001) return;
            _settings.TextScale = v;
            Raise(); Raise(nameof(TextScalePercent)); Raise(nameof(CanIncreaseText)); Raise(nameof(CanDecreaseText));
            ApplyAppearance();
        }
    }

    public string TextScalePercent => $"{Math.Round(TextScale * 100)}%";
    public bool CanIncreaseText => TextScale < AppSettings.MaxScale - 0.001;
    public bool CanDecreaseText => TextScale > AppSettings.MinScale + 0.001;
    public IReadOnlyList<ThemeChoice> Themes { get; } = Enum.GetValues<ThemeChoice>();

    public ThemeChoice Theme
    {
        get => _settings.Theme;
        set { if (_settings.Theme == value) return; _settings.Theme = value; Raise(); ApplyAppearance(); }
    }

    public bool HighContrast
    {
        get => _settings.HighContrast;
        set { if (_settings.HighContrast == value) return; _settings.HighContrast = value; Raise(); ApplyAppearance(); }
    }

    public void ApplyAppearance()
    {
        Appearance.Apply(_settings);
        SaveSettings();
    }

    private void SaveSettings()
    {
        _settings.Level = Level;
        _settings.Goal = Goal;
        _settings.Minutes = Minutes;
        _settings.DaysPerWeek = DaysPerWeek;
        _settings.TrainingDays = [.. TrainingDays];
        _settings.Injured = [.. InjuredMuscles];
        _settings.Equipment = CurrentEquipment();
        _settingsStore?.Save(_settings);
    }

    private Equipment CurrentEquipment() =>
        Equipment.Where(e => e.IsSelected).Aggregate(Core.Models.Equipment.None, (a, e) => a | e.Flag);

    // ------------------------------------------------------------------ plan / routine

    /// <summary>Feedback for actions (copy, save, swap…). Shown in a live region so screen readers announce it.</summary>
    public string Status { get => _status; set { if (Set(ref _status, value)) Raise(nameof(HasStatus)); } }
    public bool HasStatus => Status.Length > 0;

    public string Message { get => _message; private set { if (Set(ref _message, value)) Raise(nameof(HasMessage)); } }
    public bool HasMessage => Message.Length > 0;

    public int SelectedTab { get => _selectedTab; set => Set(ref _selectedTab, value); }

    /// <summary>Which page the phone layout shows: 0 body, 1 setup, 2 plan. Ignored by the desktop layout.</summary>
    public const int PlanPage = 2;
    private int _mobilePage;
    public int MobilePage { get => _mobilePage; set => Set(ref _mobilePage, value); }

    /// <summary>The browser-based print view needs a desktop; phones use Export and share instead.</summary>
    public bool CanPrint => !OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS();

    public WorkoutPlan? Plan => _plan;
    public bool HasRoutine => _plan is not null;
    public bool HasMultipleDays => _plan is { Days.Count: > 1 };
    public Routine? Routine => _plan?.Days[_dayIndex];

    public IReadOnlyList<DayTab> Days => _plan is null ? [] : _plan.Days.Select(d =>
        new DayTab(d.DayLabel ?? "Session", string.Join(", ", d.Muscles.Select(m => m.DisplayName())))).ToList();

    public int SelectedDayIndex
    {
        get => _dayIndex;
        set
        {
            if (_plan is null || value < 0 || value >= _plan.Days.Count || value == _dayIndex) return;
            _dayIndex = value;
            Raise();
            RaiseRoutine();
        }
    }

    public string PlanTitle => _plan?.Title ?? "";
    public string RoutineTitle => Routine?.FullTitle ?? "";
    public string RoutineSubtitle => Routine is null ? "" : $"{Routine.Exercises.Count} exercises · about {Routine.EstimatedMinutes} min";
    public IReadOnlyList<ExerciseRow> Rows => _rows;
    public IReadOnlyList<string> WarmUp => Routine?.WarmUp ?? [];
    public IReadOnlyList<string> CoolDown => Routine?.CoolDown ?? [];
    public IReadOnlyList<string> Notes => Routine?.Notes ?? [];
    public IReadOnlyList<string> PlanNotes => _plan?.Notes ?? [];
    public bool HasPlanNotes => PlanNotes.Count > 0;

    /// <summary>Name offered in the Save box; defaults to the plan's title.</summary>
    public string PlanName { get => _planName; set => Set(ref _planName, value); }

    private void SetPlan(WorkoutPlan? plan, int day = 0)
    {
        _plan = plan;
        _dayIndex = plan is null ? 0 : Math.Clamp(day, 0, plan.Days.Count - 1);
        Raise(nameof(Plan)); Raise(nameof(HasRoutine)); Raise(nameof(HasMultipleDays)); Raise(nameof(Days));
        Raise(nameof(SelectedDayIndex)); Raise(nameof(PlanTitle)); Raise(nameof(PlanNotes)); Raise(nameof(HasPlanNotes));
        RaiseRoutine();
        RefreshCalendar();
    }

    private void RaiseRoutine(bool rebuildRows = true)
    {
        if (rebuildRows) _rows = Routine?.Exercises.Select((e, i) => new ExerciseRow(i + 1, e, OnLockChanged)).ToList() ?? [];
        Raise(nameof(Routine));
        Raise(nameof(RoutineTitle)); Raise(nameof(RoutineSubtitle));
        Raise(nameof(WarmUp)); Raise(nameof(CoolDown)); Raise(nameof(Notes));
        Raise(nameof(DayRecoveryNote)); Raise(nameof(HasDayRecoveryNote));
        if (rebuildRows) Raise(nameof(Rows));
    }

    private void SetSelection(IEnumerable<MuscleGroup> groups)
    {
        var set = groups.ToHashSet();
        foreach (var m in Muscles) m.IsSelected = set.Contains(m.Muscle) && !m.IsInjured;
    }

    // ------------------------------------------------------------------ injuries

    public IEnumerable<string> InjuryPresetNames => MuscleGroupInfo.InjuryPresets.Keys;
    public IReadOnlyList<MuscleGroup> InjuredMuscles => Muscles.Where(m => m.IsInjured).Select(m => m.Muscle).ToList();
    public bool HasInjuries => Muscles.Any(m => m.IsInjured);

    public string InjurySummary => HasInjuries
        ? $"Avoiding: {string.Join(", ", Muscles.Where(m => m.IsInjured).Select(m => m.Name))}"
        : "No injuries marked. Click a muscle to protect it.";

    public void SetInjuries(IEnumerable<MuscleGroup> groups)
    {
        var set = groups.ToHashSet();
        foreach (var m in Muscles) m.IsInjured = set.Contains(m.Muscle);
    }

    private void OnMuscleChanged(MuscleItem m, string? property)
    {
        if (property == nameof(MuscleItem.IsInjured))
        {
            if (m.IsInjured && m.IsSelected) m.IsSelected = false; // an injured muscle can't also be trained
            Raise(nameof(InjurySummary)); Raise(nameof(HasInjuries));
            SaveSettings();
        }
        else if (property == nameof(MuscleItem.IsSelected) && m.IsSelected && m.IsInjured)
        {
            m.IsSelected = false; // ignore attempts to train an injured muscle
            return;
        }
        Raise(nameof(SelectionSummary)); Raise(nameof(RecoveryNote)); Raise(nameof(HasRecoveryNote));
        Raise(nameof(DaysHint)); Raise(nameof(HasDaysHint));
    }

    private WorkoutOptions CurrentOptions(List<MuscleGroup> selected) =>
        new(selected, Level, Goal, Minutes, CurrentEquipment(), null, DaysPerWeek, InjuredMuscles, TrainingDays);

    /// <summary>Options for adjusting one day of the current plan (swap, re-roll): the plan's own settings, that day's muscles.</summary>
    private WorkoutOptions OptionsFor(Routine day) => _plan!.Options with { Muscles = day.Muscles, Seed = null };

    public void Generate()
    {
        var selected = Muscles.Where(m => m.IsSelected).Select(m => m.Muscle).ToList();
        if (selected.Count == 0)
        {
            Message = "Pick at least one muscle group on the body diagram first.";
            Status = "";
            SetPlan(null);
            return;
        }

        Message = "";
        try { SetPlan(_generator.GeneratePlan(CurrentOptions(selected))); }
        catch (ArgumentException e)
        {
            Message = e.Message;
            SetPlan(null);
            return;
        }
        PlanName = _plan!.Title;
        SelectedTab = RoutineTab;
        MobilePage = PlanPage;
        Status = "";
    }

    private void ReplaceDay(Routine day, bool rebuildRows = true)
    {
        var days = _plan!.Days.ToList();
        days[_dayIndex] = day;
        _plan = _plan with { Days = days };
        RaiseRoutine(rebuildRows);
    }

    public void Swap(ExerciseRow row)
    {
        if (Routine is not { } day) return;
        var index = row.Number - 1;
        if (index < 0 || index >= day.Exercises.Count) return;

        var old = day.Exercises[index];
        if (_generator.FindAlternative(day, old, OptionsFor(day)) is not { } replacement)
        {
            Status = $"No other exercise for {old.Exercise.PrimaryText} fits your equipment and level.";
            return;
        }
        ReplaceDay(RoutineGenerator.Replace(day, index, replacement));
        Status = $"Swapped {old.Exercise.Name} for {replacement.Exercise.Name}.";
    }

    private void OnLockChanged(ExerciseRow row, bool locked)
    {
        if (Routine is not { } day) return;
        var index = row.Number - 1;
        if (index < 0 || index >= day.Exercises.Count) return;
        ReplaceDay(RoutineGenerator.SetLocked(day, index, locked), rebuildRows: false);
        Status = locked ? $"{row.Name} will be kept when you re-roll." : $"{row.Name} unlocked.";
    }

    /// <summary>Rebuilds the current day around its locked exercises.</summary>
    public void RerollDay()
    {
        if (Routine is not { } day) return;
        var locked = day.Exercises.Where(e => e.Locked).ToList();
        var avoid = day.Exercises.Where(e => !e.Locked).Select(e => e.Exercise.Name).ToHashSet();
        ReplaceDay(_generator.Generate(OptionsFor(day), locked, avoid, day.DayLabel));
        Status = locked.Count == 0
            ? "Re-rolled this session with new exercises."
            : $"Re-rolled this session, keeping {locked.Count} locked exercise{(locked.Count == 1 ? "" : "s")}.";
    }

    // ------------------------------------------------------------ saved plans

    public ObservableCollection<SavedPlanItem> SavedPlans { get; }
    public bool HasSavedPlans => SavedPlans.Count > 0;
    public string SavedTabHeader => SavedPlans.Count == 0 ? "Saved" : $"Saved ({SavedPlans.Count})";

    public void SavePlan()
    {
        if (_plan is null) return;
        var name = string.IsNullOrWhiteSpace(PlanName) ? _plan.Title : PlanName.Trim();

        var existing = _data.Plans.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        var saved = PlanSerializer.ToSaved(_plan, name, existing?.Id);
        if (existing is not null)
        {
            _data.Plans.Remove(existing);
            var old = SavedPlans.FirstOrDefault(i => i.Saved.Id == existing.Id);
            if (old is not null) SavedPlans.Remove(old);
        }
        _data.Plans.Add(saved);
        SavedPlans.Insert(0, new SavedPlanItem(saved));
        RaiseSavedChanged();
        Status = PersistLibrary()
            ? (existing is null ? $"Saved “{name}”." : $"Updated “{name}”.")
            : "Couldn't write the saved plans file, so this will be lost when you close the app.";
    }

    public void LoadPlan(SavedPlanItem item)
    {
        var o = item.Saved.Options;
        var plan = PlanSerializer.FromSaved(item.Saved);

        // Put the setup panel back as it was so Re-roll and Swap keep working with the same settings.
        SetInjuries(o.Injured);
        SetSelection(o.Muscles);
        Goal = o.Goal; Level = o.Level; Minutes = o.Minutes;
        SetTrainingDays(o.TrainingDays.Count > 0 ? o.TrainingDays : WeekSchedule.Default(o.DaysPerWeek));
        foreach (var e in Equipment) e.IsSelected = o.Equipment.HasFlag(e.Flag);

        Message = "";
        SetPlan(plan);
        PlanName = item.Name;
        SelectedTab = RoutineTab;
        MobilePage = PlanPage;
        Status = $"Loaded “{item.Name}”.";
    }

    public void DeleteSaved(SavedPlanItem item)
    {
        _data.Plans.RemoveAll(p => p.Id == item.Saved.Id);
        SavedPlans.Remove(item);
        RaiseSavedChanged();
        PersistLibrary();
        Status = $"Deleted “{item.Name}”.";
    }

    private void RaiseSavedChanged()
    {
        Raise(nameof(HasSavedPlans));
        Raise(nameof(SavedTabHeader));
    }

    // ---------------------------------------------------------------- history

    public ObservableCollection<HistoryItem> History { get; }
    public bool HasHistory => History.Count > 0;

    public string HistorySummary
    {
        get
        {
            if (_data.History.Count == 0) return "No workouts logged yet.";
            var week = HistoryStats.WorkoutsInLastDays(_data.History, 7, _now());
            return $"{week} workout{(week == 1 ? "" : "s")} in the last 7 days · {_data.History.Count} in total";
        }
    }

    /// <summary>When each muscle was last trained, to help judge recovery.</summary>
    public IReadOnlyList<string> LastTrained => HistoryStats.LastTrained(_data.History)
        .Select(t => $"{t.Muscle.DisplayName()} — {HistoryStats.DaysAgo(t.Date, _now())}").ToList();

    /// <summary>Records the session on screen as completed.</summary>
    public void LogWorkout()
    {
        if (Routine is not { } day) return;
        var entry = PlanSerializer.ToHistory(day);
        entry.Date = _now();
        _data.History.Add(entry);
        History.Insert(0, new HistoryItem(entry));
        RaiseHistoryChanged();
        Status = PersistLibrary() ? $"Logged “{day.FullTitle}” in your history." : "Couldn't write the history file, so this will be lost when you close the app.";
    }

    public void DeleteHistory(HistoryItem item)
    {
        _data.History.RemoveAll(h => h.Id == item.Entry.Id);
        History.Remove(item);
        RaiseHistoryChanged();
        PersistLibrary();
        Status = "Removed from history.";
    }

    private void RaiseHistoryChanged()
    {
        Raise(nameof(HasHistory)); Raise(nameof(HistorySummary)); Raise(nameof(LastTrained));
        Raise(nameof(RecoveryNote)); Raise(nameof(HasRecoveryNote)); Raise(nameof(DayRecoveryNote)); Raise(nameof(HasDayRecoveryNote));
        RefreshCalendar();
    }

    // ---------------------------------------------------------- rest-day awareness

    private string RecoveryText(IEnumerable<MuscleGroup> muscles)
    {
        var recovering = HistoryStats.StillRecovering(_data.History, muscles, _now());
        if (recovering.Count == 0) return "";
        var list = string.Join(", ", recovering.Select(r => $"{r.Muscle.DisplayName()} ({HistoryStats.DaysAgo(r.Date, _now())})"));
        return $"Still recovering: {list}. Muscles need about 48 hours between hard sessions, so consider training something else first.";
    }

    /// <summary>Warning for the muscles currently picked on the body diagram.</summary>
    public string RecoveryNote => RecoveryText(Muscles.Where(m => m.IsSelected).Select(m => m.Muscle));
    public bool HasRecoveryNote => RecoveryNote.Length > 0;

    /// <summary>Warning for the session on screen, based on what the history says you trained recently.</summary>
    public string DayRecoveryNote => Routine is { } day ? RecoveryText(day.Muscles) : "";
    public bool HasDayRecoveryNote => DayRecoveryNote.Length > 0;

    // ------------------------------------------------------------------ calendar

    private IReadOnlyList<CalendarDay> _calendarDays = [];

    public IReadOnlyList<CalendarDay> CalendarDays => _calendarDays;
    public string CalendarTitle => _month.ToString("MMMM yyyy");
    public IReadOnlyList<string> WeekdayHeaders { get; } = WeekSchedule.Week.Select(d => WeekSchedule.Short(d)).ToList();

    public string SelectedDateText => _selectedDate.ToString("dddd d MMMM yyyy");
    public IReadOnlyList<HistoryItem> SelectedEntries =>
        History.Where(h => h.Entry.Date.Date == _selectedDate).OrderBy(h => h.Entry.Date).ToList();
    public bool HasSelectedEntries => SelectedEntries.Count > 0;

    /// <summary>What to say about a selected day with nothing logged.</summary>
    public string SelectedEmptyText
    {
        get
        {
            if (HasSelectedEntries) return "";
            if (PlannedFor(_selectedDate) is { } planned && _selectedDate >= _now().Date) return $"Planned: {planned}";
            return _selectedDate > _now().Date ? "Nothing planned yet." : "Rest day: no workout logged.";
        }
    }

    /// <summary>The plan's session for this date's weekday (only upcoming days of a weekly plan).</summary>
    private string? PlannedFor(DateTime date)
    {
        if (_plan is null || date.Date < _now().Date) return null;
        return _plan.Days.FirstOrDefault(d => d.DayLabel == date.DayOfWeek.ToString())?.Title;
    }

    private void ShowMonth(DateTime month)
    {
        _month = new DateTime(month.Year, month.Month, 1);
        RefreshCalendar();
    }

    private void SelectDate(DateTime date)
    {
        _selectedDate = date.Date;
        if (date.Year != _month.Year || date.Month != _month.Month) _month = new DateTime(date.Year, date.Month, 1);
        RefreshCalendar();
    }

    private void RefreshCalendar()
    {
        var counts = _data.History.GroupBy(h => h.Date.Date).ToDictionary(g => g.Key, g => g.Count());
        var today = _now().Date;
        var start = _month.AddDays(-(((int)_month.DayOfWeek + 6) % 7)); // weeks start on Monday
        _calendarDays = Enumerable.Range(0, 42).Select(i =>
        {
            var d = start.AddDays(i);
            return new CalendarDay(d, d.Month == _month.Month, d == today, d == _selectedDate,
                counts.GetValueOrDefault(d), PlannedFor(d));
        }).ToList();

        Raise(nameof(CalendarDays)); Raise(nameof(CalendarTitle));
        Raise(nameof(SelectedDateText)); Raise(nameof(SelectedEntries)); Raise(nameof(HasSelectedEntries)); Raise(nameof(SelectedEmptyText));
    }

    private bool PersistLibrary() => _libraryStore?.Save(_data) ?? true;
}
