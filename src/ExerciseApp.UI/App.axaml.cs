using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ExerciseApp.Core.Services;
using ExerciseApp.ViewModels;
using ExerciseApp.Views;

namespace ExerciseApp;

/// <summary>Shared by every platform head (desktop, Android): each just starts this application.</summary>
public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        var store = new SettingsStore();
        var vm = new MainViewModel(store.Load(), store, new LibraryStore());
        vm.ApplyAppearance();

        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                desktop.MainWindow = new MainWindow { DataContext = vm };
                break;
            case ISingleViewApplicationLifetime singleView: // Android / iOS: no windows, one view
                singleView.MainView = new MainView { DataContext = vm };
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
