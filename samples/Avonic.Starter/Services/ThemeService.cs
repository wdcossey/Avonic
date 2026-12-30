using Avalonia;
using Avalonia.Styling;
using Avonic.Starter.Models;

namespace Avonic.Starter.Services;

/// <summary>
/// Puts the settings' theme and primary colour on the application. The theme is Avalonia's: <see cref="ThemeMode.System"/> leaves
/// <see cref="Application.RequestedThemeVariant"/> at <see cref="ThemeVariant.Default"/>, which follows the system. Avonic's theme
/// follows the actual variant, Ionic's dark palette included, so the system turning dark while the app runs turns it dark too, and
/// the primary colour has a value for each: <see cref="ThemeColors"/>.
/// </summary>
public sealed class ThemeService : IDisposable
{
    private readonly Application _app;
    private readonly ThemeColors _colors = new();

    public ThemeService(Application app)
    {
        _app = app;
        _app.Resources.MergedDictionaries.Add(_colors);
    }

    /// <summary>Whether the app is dark, which <see cref="ThemeMode.System"/> leaves to the system.</summary>
    public bool IsDark => _app.ActualThemeVariant == ThemeVariant.Dark;

    public void Apply(ThemeMode theme, string primaryColor)
    {
        _colors.Show(AccentPalette.Find(primaryColor));
        _app.RequestedThemeVariant = theme switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    /// <summary>Takes the colours out: the app's own service lives as long as the app, so only a test needs it.</summary>
    public void Dispose() => _app.Resources.MergedDictionaries.Remove(_colors);
}
