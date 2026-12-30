using Avalonia.Controls;
using Avalonia.Styling;

namespace Avonic.Starter.Services;

/// <summary>
/// The app's primary colour, merged into the application's resources by <see cref="ThemeService"/>: its keys for light and its keys
/// for dark, and a lookup gets those of the theme variant it asks for, as Avonic's own palette does. A change of resources goes
/// through the whole UI, and a dictionary makes one for each key set and each dictionary merged or taken out. This makes one for the
/// whole colour, and none when the variant changes.
/// </summary>
public sealed class ThemeColors : ResourceProvider
{
    private ResourceDictionary _light = new();
    private ResourceDictionary _dark = new();
    private Swatch? _shown;

    public override bool HasResources => true;

    /// <summary>Changes the primary colour, if it isn't this already.</summary>
    public void Show(Swatch primary)
    {
        if (_shown == primary)
        {
            return;
        }

        _shown = primary;
        (_light, _dark) = (new ResourceDictionary(), new ResourceDictionary());
        AccentPalette.Apply(_light, primary, dark: false);
        AccentPalette.Apply(_dark, primary, dark: true);
        RaiseResourcesChanged();
    }

    public override bool TryGetResource(object key, ThemeVariant? theme, out object? value) =>
        (theme == ThemeVariant.Dark ? _dark : _light).TryGetResource(key, theme, out value);
}
