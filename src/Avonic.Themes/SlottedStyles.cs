using Avalonia.Controls;
using Avalonia.Styling;

namespace Avonic.Themes;

/// <summary>
/// The theme's <c>Styles/</c> files, which hold rules and no resources (<c>DiscoveryTests</c> fails if one gets any). Avalonia looks a
/// resource up in a <see cref="Styles"/> by asking each of its children, and each rule under them, in turn: about 230 rules here, which
/// every key the theme doesn't have walked, each element's implicit theme by type among them, after #350 had made the theme's own
/// dictionaries one. So these answer that they have none, without asking their rules (#350).
/// </summary>
internal sealed class SlottedStyles : Styles, IResourceNode
{
    bool IResourceNode.HasResources => false;

    bool IResourceNode.TryGetResource(object key, ThemeVariant? theme, out object? value)
    {
        value = null;
        return false;
    }
}
