using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avonic.Starter.Models;

namespace Avonic.Starter.Services;

/// <summary>
/// Puts the settings' theme and primary colour on the application. The theme is Avalonia's: <see cref="ThemeMode.System"/> leaves
/// <see cref="Application.RequestedThemeVariant"/> at <see cref="ThemeVariant.Default"/>, which follows the system. Avonic's dark
/// palette, which the theme doesn't merge itself, is merged into the application's resources whenever the actual variant is dark,
/// so the system turning dark while the app runs turns it dark too, and the primary colour is set again for that palette, in a
/// dictionary of its own merged after the palette.
/// </summary>
public sealed class ThemeService : IDisposable
{
    private readonly Application _app;
    private readonly ResourceInclude _darkPalette;
    private Swatch _primary = AccentPalette.Find(null);
    private ResourceDictionary? _accent;

    public ThemeService(Application app)
    {
        _app = app;
        _darkPalette = new ResourceInclude(new Uri("avares://Avonic.Starter/"))
        {
            Source = new Uri("avares://Avonic.Themes/Tokens/Palettes/Dark.axaml"),
        };
        _app.ActualThemeVariantChanged += OnActualThemeVariantChanged;
    }

    /// <summary>Whether the dark palette is on, which <see cref="ThemeMode.System"/> leaves to the system.</summary>
    public bool IsDark => _app.ActualThemeVariant == ThemeVariant.Dark;

    public void Apply(ThemeMode theme, string primaryColor)
    {
        _primary = AccentPalette.Find(primaryColor);
        var requested = theme switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
        if (_app.RequestedThemeVariant != requested)
        {
            // Raises ActualThemeVariantChanged, and so Refresh, when the actual variant changes.
            _app.RequestedThemeVariant = requested;
        }

        Refresh();
    }

    /// <summary>Stops following the system: the app's own service lives as long as the app, so only a test needs it.</summary>
    public void Dispose() => _app.ActualThemeVariantChanged -= OnActualThemeVariantChanged;

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        var merged = _app.Resources.MergedDictionaries;
        var dark = IsDark;

        // Every colour key in one dictionary, put in at once: a change of resources goes through the whole UI, so one change
        // rather than one for each of the 36 keys.
        var accent = new ResourceDictionary();
        AccentPalette.Apply(accent, _primary, dark);

        if (_accent is not null && merged.IndexOf(_accent) is >= 0 and var at && merged.Contains(_darkPalette) == dark)
        {
            merged[at] = accent;
        }
        else
        {
            if (_accent is not null)
            {
                merged.Remove(_accent);
            }

            if (dark && !merged.Contains(_darkPalette))
            {
                merged.Add(_darkPalette);
            }
            else if (!dark)
            {
                merged.Remove(_darkPalette);
            }

            // After the dark palette: of two merged dictionaries, the later one's key wins, so this primary beats the palette's own.
            merged.Add(accent);
        }

        _accent = accent;
    }
}
