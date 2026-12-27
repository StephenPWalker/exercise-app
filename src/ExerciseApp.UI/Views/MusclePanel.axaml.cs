using Avalonia;
using Avalonia.Controls;
using ExerciseApp.Controls;

namespace ExerciseApp.Views;

/// <summary>Body diagram with the Train and Injuries tabs.</summary>
public partial class MusclePanel : UserControl
{
    // Shares BodyPair's inheritable property, so setting it here reaches the diagrams below.
    public static readonly StyledProperty<bool> CompactProperty =
        BodyPair.CompactProperty.AddOwner<MusclePanel>();

    public MusclePanel() => InitializeComponent();

    /// <summary>On phones, show one view (front or back) at a time so muscles are big enough to tap.</summary>
    public bool Compact { get => GetValue(CompactProperty); set => SetValue(CompactProperty, value); }
}
