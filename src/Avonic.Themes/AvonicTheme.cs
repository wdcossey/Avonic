using System.Diagnostics.CodeAnalysis;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avonic.Components;

namespace Avonic.Themes;

/// <summary>
/// The Avonic theme: a recreation of Ionic's <c>md</c> mode. Add to <c>Application.Styles</c>.
/// It layers the styled templates and resource keys over <see cref="AvonicComponentsStyles"/>,
/// so consumers never need to add the component stubs separately.
/// </summary>
/// <example>
/// <code>
/// &lt;Application.Styles&gt;
///     &lt;themes:AvonicTheme /&gt;
/// &lt;/Application.Styles&gt;
/// </code>
/// </example>
public class AvonicTheme : Styles
{
    private static readonly Uri BaseUri = new("avares://Avonic.Themes/");

    /// <summary>The class Avalonia's XAML compiler adds to the assembly, whose <c>TryLoad</c> builds a file from its URI.</summary>
    private const string XamlLoaderType = "CompiledAvaloniaXaml.!XamlLoader";

    /// <summary>
    /// <c>Styles/*.axaml</c> are <c>&lt;Styles&gt;</c> files. A <c>ControlTheme</c>'s styles can't reach a
    /// control's slotted content, so rules like <c>::slotted(ion-icon)</c> go here.
    /// </summary>
    private const string StylesFolder = "Styles/";

    // Each file is loaded by URI, which Avalonia does through the assembly's compiled XAML loader, found by reflection
    // (AvaloniaXamlLoader.Load): a trimmed app keeps it, and every file it builds, through the DynamicDependency
    // (docs/infra/packaging/README.md, "Trimming and AOT").
    /// <summary>Initializes a new instance of the <see cref="AvonicTheme"/> class.</summary>
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods, XamlLoaderType, "Avonic.Themes")]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The compiled XAML loader the URIs are found through is kept by the DynamicDependency.")]
    public AvonicTheme(IServiceProvider? _ = null)
    {
        Add(new AvonicComponentsStyles());

        foreach (var path in OrderForMerge(XamlManifest.Paths))
        {
            var source = new Uri(BaseUri, path);
            if (path.StartsWith(StylesFolder, StringComparison.Ordinal))
            {
                Add(new StyleInclude(BaseUri) { Source = source });
            }
            else
            {
                Resources.MergedDictionaries.Add(new ResourceInclude(BaseUri) { Source = source });
            }
        }
    }

    /// <summary>Glob order differs between file systems, so merge order is fixed here.</summary>
    internal static IEnumerable<string> OrderForMerge(IEnumerable<string> paths) =>
        paths.Order(StringComparer.Ordinal);
}
