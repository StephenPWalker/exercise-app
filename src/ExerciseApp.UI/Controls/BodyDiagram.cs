using Path = Avalonia.Controls.Shapes.Path;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Automation;
using Avalonia.Media;
using ExerciseApp.Core.Models;
using ExerciseApp.ViewModels;

namespace ExerciseApp.Controls;

/// <summary>
/// Clickable front or back view of the body. DataContext must be the <see cref="MainViewModel"/>;
/// clicking a muscle toggles its <see cref="MuscleItem.IsSelected"/>.
/// </summary>
public sealed class BodyDiagram : UserControl
{
    public static readonly StyledProperty<BodySide> SideProperty =
        AvaloniaProperty.Register<BodyDiagram, BodySide>(nameof(Side));

    public static readonly StyledProperty<BodyMode> ModeProperty =
        AvaloniaProperty.Register<BodyDiagram, BodyMode>(nameof(Mode));

    private readonly Canvas _canvas = new() { Width = BodyRegions.Width, Height = BodyRegions.Height };
    private bool _built;

    public BodyDiagram()
    {
        Content = new Viewbox { Stretch = Stretch.Uniform, Child = _canvas };
        Focusable = false;
        ActualThemeVariantChanged += (_, _) => RefreshAll();
    }

    private readonly List<Action> _refreshers = [];

    private void RefreshAll()
    {
        foreach (var r in _refreshers) r();
        foreach (var path in _silhouette) path.Fill = Brush("DiagramBody");
    }

    private readonly List<Path> _silhouette = [];

    /// <summary>Looks up a brush for the current theme (light, dark or high contrast).</summary>
    private IBrush Brush(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out var v) && v is IBrush b ? b : Brushes.Gray;

    public BodySide Side { get => GetValue(SideProperty); set => SetValue(SideProperty, value); }

    /// <summary>Train: clicking picks muscles to work. Injury: clicking marks muscles to protect.</summary>
    public BodyMode Mode { get => GetValue(ModeProperty); set => SetValue(ModeProperty, value); }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_built || DataContext is not MainViewModel vm) return;
        _built = true;
        AutomationProperties.SetName(this, Mode == BodyMode.Injury
            ? $"Injury diagram, {Side.ToString().ToLowerInvariant()} view. Use the injury muscle list to mark muscles with the keyboard."
            : $"Body diagram, {Side.ToString().ToLowerInvariant()} view. Use the muscle list to choose muscles with the keyboard.");
        Build(vm);
    }

    private void Build(MainViewModel vm)
    {
        foreach (var part in BodyRegions.Silhouette) AddSilhouette(Mirrored(part));

        // Head and neck.
        AddSilhouette(new EllipseGeometry(new Rect(100 - 17, 6, 34, 42)));
        AddSilhouette(Geometry.Parse("M 92,44 L 108,44 L 108,62 L 92,62 Z"));

        var regions = Side == BodySide.Front ? BodyRegions.Front : BodyRegions.Back;
        foreach (var (muscle, data) in regions)
        {
            var item = vm.Muscles.First(m => m.Muscle == muscle);
            var path = new Path
            {
                Data = Mirrored(data),
                StrokeJoin = PenLineJoin.Round,
                Cursor = new Cursor(StandardCursorType.Hand),
            };

            var hovering = false;
            var injuryMode = Mode == BodyMode.Injury;
            void Refresh()
            {
                if (item.IsInjured)
                {
                    // Dashed heavy outline as well as colour, so "injured" never relies on colour alone.
                    path.Fill = Brush(hovering && injuryMode ? "DiagramInjuredHover" : "DiagramInjured");
                    path.Stroke = Brush("DiagramInjuredOutline");
                    path.StrokeThickness = 2.4;
                    path.StrokeDashArray = [2.5, 1.5];
                    return;
                }
                path.StrokeDashArray = null;
                var active = !injuryMode && item.IsSelected;
                path.Fill = Brush((active, hovering) switch
                {
                    (true, true) => "DiagramSelectedHover",
                    (true, false) => "DiagramSelected",
                    (false, true) => "DiagramHover",
                    _ => "DiagramIdle",
                });
                // Selection is also shown by a heavier outline, so it never relies on colour alone.
                path.Stroke = Brush(active ? "DiagramSelectedOutline" : "DiagramOutline");
                path.StrokeThickness = active ? 2.6 : 1.2;
            }
            _refreshers.Add(Refresh);

            void UpdateTip() => ToolTip.SetTip(path, item.IsInjured
                ? (injuryMode ? $"{item.Name} (marked as injured, click to clear)" : $"{item.Name} (injured, being avoided)")
                : item.Name);
            UpdateTip();
            AutomationProperties.SetName(path, item.IsInjured ? $"{item.Name}, injured" : item.Name);

            path.PointerEntered += (_, _) => { hovering = true; Refresh(); };
            path.PointerExited += (_, _) => { hovering = false; Refresh(); };
            path.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(path).Properties.IsLeftButtonPressed) return;
                if (injuryMode) item.IsInjured = !item.IsInjured;
                else if (!item.IsInjured) item.IsSelected = !item.IsSelected; // injured muscles can't be picked for training
                e.Handled = true;
            };
            item.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(MuscleItem.IsSelected) or nameof(MuscleItem.IsInjured))
                {
                    Refresh(); UpdateTip();
                    AutomationProperties.SetName(path, item.IsInjured ? $"{item.Name}, injured" : item.Name);
                }
            };

            Refresh();
            _canvas.Children.Add(path);
        }
    }

    private void AddSilhouette(Geometry g)
    {
        var p = new Path { Data = g, Fill = Brush("DiagramBody"), IsHitTestVisible = false };
        _silhouette.Add(p);
        _canvas.Children.Add(p);
    }

    /// <summary>The left-half shape plus its mirror image across x = 100.</summary>
    private static Geometry Mirrored(string leftHalf)
    {
        var left = Geometry.Parse(leftHalf);
        var right = Geometry.Parse(leftHalf);
        right.Transform = new MatrixTransform(new Matrix(-1, 0, 0, 1, BodyRegions.Width, 0));
        return new GeometryGroup { Children = [left, right] };
    }
}
