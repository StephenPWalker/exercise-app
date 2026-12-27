using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace ExerciseApp.Controls;

/// <summary>
/// Front and back body diagrams for one mode. Wide: side by side. Compact (phones): one at a time
/// with a Front / Back switch, so each muscle is large enough to tap.
/// </summary>
public sealed class BodyPair : UserControl
{
    public static readonly StyledProperty<BodyMode> ModeProperty =
        AvaloniaProperty.Register<BodyPair, BodyMode>(nameof(Mode));

    public static readonly StyledProperty<bool> CompactProperty =
        AvaloniaProperty.Register<BodyPair, bool>(nameof(Compact), inherits: true); // inherited from e.g. MusclePanel

    private static int _groups;
    private bool _built;

    public BodyMode Mode { get => GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    public bool Compact { get => GetValue(CompactProperty); set => SetValue(CompactProperty, value); }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_built) return;
        _built = true;
        Rebuild();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_built && (change.Property == CompactProperty || change.Property == ModeProperty)) Rebuild();
    }

    private void Rebuild()
    {
        var front = new BodyDiagram { Side = BodySide.Front, Mode = Mode };
        var back = new BodyDiagram { Side = BodySide.Back, Mode = Mode };

        if (!Compact)
        {
            MinHeight = 380;
            MaxHeight = double.PositiveInfinity;
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 4 };
            grid.Children.Add(Labelled(front, "FRONT", 0));
            grid.Children.Add(Labelled(back, "BACK", 1));
            Content = grid;
            return;
        }

        MinHeight = 380;
        MaxHeight = 500; // keep the figure on screen with its Front/Back switch; scroll for the rest
        var group = $"bodyside{++_groups}";
        var frontButton = new RadioButton { Content = "Front", GroupName = group, IsChecked = true, MinWidth = 90 };
        var backButton = new RadioButton { Content = "Back", GroupName = group, MinWidth = 90 };
        var switcher = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center,
            Children = { frontButton, backButton },
        };
        // Both diagrams stay built (so selections stay in sync); only one is shown.
        back.IsVisible = false;
        frontButton.IsCheckedChanged += (_, _) => { front.IsVisible = frontButton.IsChecked == true; back.IsVisible = !front.IsVisible; };

        var panel = new Panel { Children = { front, back } };
        var dock = new DockPanel();
        DockPanel.SetDock(switcher, Dock.Top);
        dock.Children.Add(switcher);
        dock.Children.Add(panel);
        Content = dock;
    }

    private static DockPanel Labelled(BodyDiagram diagram, string caption, int column)
    {
        var label = new TextBlock { Text = caption, Classes = { "caption" }, HorizontalAlignment = HorizontalAlignment.Center };
        DockPanel.SetDock(label, Dock.Bottom);
        var dock = new DockPanel { Children = { label, diagram } };
        Grid.SetColumn(dock, column);
        return dock;
    }
}
