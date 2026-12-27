using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;

namespace ExerciseApp.ViewModels;

public sealed class MuscleItem(MuscleGroup muscle) : ViewModelBase
{
    private bool _isSelected;
    private bool _isInjured;
    public MuscleGroup Muscle { get; } = muscle;
    public string Name => Muscle.DisplayName();

    /// <summary>Marked as injured: never trained, and exercises that use it are avoided.</summary>
    public bool IsInjured
    {
        get => _isInjured;
        set => Set(ref _isInjured, value);
    }
    public bool CanTrain => !IsInjured;

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }
}

public sealed class EquipmentItem(Equipment flag, string name, bool isSelected) : ViewModelBase
{
    private bool _isSelected = isSelected;
    public Equipment Flag { get; } = flag;
    public string Name { get; } = name;

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }
}

/// <summary>One exercise line in the routine view. Locking is reported back to the view model.</summary>
public sealed class ExerciseRow(int number, RoutineExercise item, Action<ExerciseRow, bool> onLockChanged) : ViewModelBase
{
    private bool _isLocked = item.Locked;

    public int Number { get; } = number;
    public RoutineExercise Item { get; } = item;
    public string Name => Item.Exercise.Name;
    public string Prescription => Item.Prescription;
    public string RestText => Item.RestText;
    public string Muscles => Item.Exercise.PrimaryText;
    public string Equipment => Item.Exercise.EquipmentText;
    public string Instructions => Item.Exercise.Instructions;
    public string SwapLabel => $"Swap {Name} for a different exercise";
    public string LockLabel => $"Keep {Name} when re-rolling";

    public bool IsLocked
    {
        get => _isLocked;
        set { if (Set(ref _isLocked, value)) onLockChanged(this, value); }
    }
}

/// <summary>A day button in the weekly plan.</summary>
public sealed record DayTab(string Label, string Focus)
{
    public string Accessible => $"{Label}: {Focus}";
}

/// <summary>A training-day toggle (Mon…Sun).</summary>
public sealed class WeekdayItem(DayOfWeek day) : ViewModelBase
{
    private bool _isSelected;
    public DayOfWeek Day { get; } = day;
    public string Short => Day.ToString()[..2];
    public string Name => Day.ToString();

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }
}

/// <summary>One cell of the progress calendar.</summary>
public sealed record CalendarDay(DateTime Date, bool InMonth, bool IsToday, bool IsSelected, int Count, string? Planned)
{
    public string Number => Date.Day.ToString();
    public bool HasWorkout => Count > 0;
    public bool IsPlanned => Planned is not null && Count == 0;
    public bool Dim => !InMonth;
    public string Marker => Count switch { 0 => IsPlanned ? "plan" : "", 1 => "✓", _ => $"✓ ×{Count}" };

    public string Accessible
    {
        get
        {
            var text = Date.ToString("dddd d MMMM");
            if (Count > 0) text += Count == 1 ? ", 1 workout logged" : $", {Count} workouts logged";
            else if (IsPlanned) text += $", planned: {Planned}";
            if (IsToday) text += ", today";
            return text;
        }
    }
}

public sealed record SavedPlanItem(SavedPlan Saved)
{
    public string Name => Saved.Name;
    public string Summary
    {
        get
        {
            var days = Saved.Days.Count == 1 ? "1 session" : $"{Saved.Days.Count} days";
            return $"{days} · {string.Join(", ", Saved.Options.Muscles.OrderBy(m => m).Select(m => m.DisplayName()))}";
        }
    }
    public string SavedText => $"Saved {Saved.SavedAt:d MMM yyyy}";
}

public sealed record HistoryItem(HistoryEntry Entry)
{
    public string Title => Entry.Title;
    public string DateText => Entry.Date.ToString("ddd d MMM yyyy, HH:mm");
    public string TimeText => Entry.Date.ToString("HH:mm");
    public string Muscles => string.Join(", ", Entry.Muscles.OrderBy(m => m).Select(m => m.DisplayName()));
    public string Details => string.Join(Environment.NewLine, Entry.Exercises);
}
