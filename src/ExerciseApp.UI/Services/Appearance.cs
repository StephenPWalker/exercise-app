using Avalonia;
using Avalonia.Styling;
using ExerciseApp.Core.Services;

namespace ExerciseApp.Services;

/// <summary>Applies text scale and theme to the running application.</summary>
public static class Appearance
{
    /// <summary>Dark base with the high-contrast palette defined in App.axaml.</summary>
    public static readonly ThemeVariant HighContrastVariant = new("HighContrast", ThemeVariant.Dark);

    // Base sizes (pt) for every text role; each is multiplied by the user's text scale.
    private static readonly (string Key, double Size)[] FontSizes =
    [
        ("ControlContentThemeFontSize", 14), // Fluent's size for buttons, combo boxes, check boxes…
        ("FontSizeCaption", 12),
        ("FontSizeBody", 14),
        ("FontSizeStrong", 15),
        ("FontSizeEmphasis", 16),
        ("FontSizeSection", 13),
        ("FontSizeNumber", 18),
        ("FontSizeTitle", 20),
    ];

    public static void Apply(AppSettings s)
    {
        if (Application.Current is not { } app) return;

        foreach (var (key, size) in FontSizes)
            app.Resources[key] = Math.Round(size * s.TextScale, 1);

        app.RequestedThemeVariant = s.HighContrast ? HighContrastVariant : s.Theme switch
        {
            ThemeChoice.Light => ThemeVariant.Light,
            ThemeChoice.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }
}
