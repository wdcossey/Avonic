using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;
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
    private static readonly Uri BaseUri = new("avares://Avonic.Components/");

    /// <summary>The class Avalonia's XAML compiler adds to the assembly, whose <c>TryLoad</c> builds a file from its URI.</summary>
    private const string XamlLoaderType = "CompiledAvaloniaXaml.!XamlLoader";

    /// <summary>Initializes a new instance of the <see cref="AvonicComponentsStyles"/> class.</summary>
    public AvonicComponentsStyles(IServiceProvider? _ = null)
    {
        foreach (var path in OrderForMerge(XamlManifest.Paths))
        {
            Resources.MergedDictionaries.Add(Include(new Uri(BaseUri, path)));
        }

        // Before the app's first top level, so that an overlay presented with none finds the current activity's.
        OpenTopLevels.Start(Application.Current?.ApplicationLifetime);
    }

    /// <summary>
    /// A file of this assembly, loaded by URI, which Avalonia does through the assembly's compiled XAML loader, found by reflection
    /// (<c>AvaloniaXamlLoader.Load</c>): a trimmed app keeps it, and every file it builds, through the
    /// <see cref="DynamicDependencyAttribute"/> (docs/infra/packaging/README.md, "Trimming and AOT").
    /// </summary>
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods, XamlLoaderType, "Avonic.Components")]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The compiled XAML loader the URIs are found through is kept by the DynamicDependency.")]
    private static ResourceInclude Include(Uri source) => new(BaseUri) { Source = source };

    /// <summary>Glob order differs between file systems, so merge order is fixed here.</summary>
    internal static IEnumerable<string> OrderForMerge(IEnumerable<string> paths) =>
        paths.Order(StringComparer.Ordinal);
}
