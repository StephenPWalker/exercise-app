using Avalonia;
using Avalonia.Controls;

namespace ExerciseApp.Views;

/// <summary>
/// The whole app UI as a hostable view (no window), so it can sit in a desktop window or fill an Android activity.
/// Wide areas get three columns; narrow ones (phones, small windows) get a single column with bottom tabs.
/// </summary>
public partial class MainView : UserControl
{
    /// <summary>Below this width the three columns no longer fit and the phone layout is used.</summary>
    public const double PhoneLayoutMaxWidth = 900;

    private bool? _phone;

    public MainView()
    {
        InitializeComponent();
        ChooseLayout(Bounds.Width);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty) ChooseLayout(Bounds.Width);
    }

    /// <summary>
    /// Decided by width alone (so a tablet or a wide window gets three columns). Before the first layout pass
    /// the width is unknown, so a phone OS assumes a phone.
    /// </summary>
    public static bool UsePhoneLayout(double width) =>
        width > 0 ? width < PhoneLayoutMaxWidth : OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    private void ChooseLayout(double width)
    {
        var phone = UsePhoneLayout(width);
        if (_phone == phone) return;
        _phone = phone;

        // State lives in the view model, so swapping layouts loses nothing.
        LayoutHost.Content = phone ? new MobileLayout() : new DesktopLayout();
        Root.Classes.Set("compact", phone);
        Root.Margin = phone ? new Thickness(8) : new Thickness(12);
    }
}
