using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;

namespace Avonic.Starter.Services;

/// <summary>
/// The app's colours, merged into the application's resources by <see cref="ThemeService"/>: the primary colour's keys, and on
/// dark Ionic's dark palette under them. A change of resources goes through the whole UI, and a dictionary makes one for each key
/// set and each dictionary merged or taken out. This makes one for the whole switch.
/// </summary>
public sealed class ThemeColors : ResourceProvider
{
    private readonly ResourceInclude _darkPalette = new(new Uri("avares://Avonic.Starter/"))
    {
        Source = new Uri("avares://Avonic.Themes/Tokens/Palettes/Dark.axaml"),
    };

    private ResourceDictionary _primary = new();
    private (Swatch Primary, bool Dark)? _shown;

    /// <summary>Whether the dark palette is on.</summary>
    public bool IsDark => _shown is { Dark: true };

    public override bool HasResources => true;

    /// <summary>Changes the colours, if they aren't these already.</summary>
    public void Show(Swatch primary, bool dark)
    {
        if (_shown == (primary, dark))
        {
            return;
        }

        _shown = (primary, dark);
        _primary = new ResourceDictionary();
        AccentPalette.Apply(_primary, primary, dark);
        RaiseResourcesChanged();
    }

    /// <summary>The primary colour's keys first, as the dark palette has a primary of its own.</summary>
    public override bool TryGetResource(object key, ThemeVariant? theme, out object? value) =>
        _primary.TryGetResource(key, theme, out value)
        || (IsDark && _darkPalette.TryGetResource(key, theme, out value));

    // The palette's brushes follow its colours through the application, so it needs to know it.
    protected override void OnAddOwner(IResourceHost owner)
    {
        ((IResourceProvider)_darkPalette).AddOwner(owner);
        base.OnAddOwner(owner);
    }

    protected override void OnRemoveOwner(IResourceHost owner)
    {
        ((IResourceProvider)_darkPalette).RemoveOwner(owner);
        base.OnRemoveOwner(owner);
    }
}
