using Avalonia;
using Avalonia.Styling;
using Avonic.Components.Overlays;

namespace Avonic.Components;

/// <summary>
/// The functional stub templates for every Avonic control — structure only, no visual opinion.
/// <c>Avonic.Themes.AvonicTheme</c> includes this automatically; add it yourself only when
/// using <c>Avonic.Components</c> with your own templates.
/// </summary>
public class AvonicComponentsStyles : Styles
{
    /// <summary>Initializes a new instance of the <see cref="AvonicComponentsStyles"/> class.</summary>
    public AvonicComponentsStyles(IServiceProvider? _ = null)
    {
        // Every discovered Controls/**/*.axaml, merged into one dictionary at build (Directory.Build.targets, #350).
        Resources.MergedDictionaries.Add(DiscoveredResources.Build());

        // Before the app's first top level, so that an overlay presented with none finds the current activity's.
        OpenTopLevels.Start(Application.Current?.ApplicationLifetime);
    }
}
