using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace ExerciseApp.Android;

/// <summary>Starts the shared Avalonia <see cref="App"/> full-screen on Android.</summary>
[Activity(
    Label = "Muscle Focus",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity<App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) => base.CustomizeAppBuilder(builder);
}
