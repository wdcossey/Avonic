using Avalonia;
using Avalonia.Styling;
using Avonic.Starter.Models;

namespace Avonic.Starter.Services;

/// <summary>
/// Puts the settings' theme and primary colour on the application. The theme is Avalonia's: <see cref="ThemeMode.System"/> leaves
/// <see cref="Application.RequestedThemeVariant"/> at <see cref="ThemeVariant.Default"/>, which follows the system. Avonic's dark
/// palette, which the theme doesn't merge itself, is on whenever the actual variant is dark, so the system turning dark while the
/// app runs turns it dark too, with the primary colour for that palette: <see cref="ThemeColors"/> has both.
/// </summary>
public sealed class ThemeService : IDisposable
{
    private readonly Application _app;
    private readonly ThemeColors _colors = new();
    private Swatch _primary = AccentPalette.Find(null);

    public ThemeService(Application app)
    {
        _app = app;
        _app.Resources.MergedDictionaries.Add(_colors);
        _app.ActualThemeVariantChanged += OnActualThemeVariantChanged;
    }

    /// <summary>Whether the dark palette is on, which <see cref="ThemeMode.System"/> leaves to the system.</summary>
    public bool IsDark => _colors.IsDark;

    public void Apply(ThemeMode theme, string primaryColor)
    {
        _primary = AccentPalette.Find(primaryColor);
        // Raises ActualThemeVariantChanged if the actual variant changes: the colours are shown there, and then not again below.
        _app.RequestedThemeVariant = theme switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
        ShowColors();
    }

    /// <summary>
    /// Stops following the system, and takes the colours out: the app's own service lives as long as the app, so only a test
    /// needs it.
    /// </summary>
    public void Dispose()
    {
        _app.ActualThemeVariantChanged -= OnActualThemeVariantChanged;
        _app.Resources.MergedDictionaries.Remove(_colors);
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) => ShowColors();

    private void ShowColors() => _colors.Show(_primary, dark: _app.ActualThemeVariant == ThemeVariant.Dark);
}
