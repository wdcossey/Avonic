using System.Diagnostics.CodeAnalysis;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avonic.Components;

namespace Avonic.Themes;

/// <summary>
/// The Avonic theme: a recreation of Ionic's <c>md</c> mode. Add to <c>Application.Styles</c>.
/// It layers the styled templates and resource keys over <see cref="AvonicComponentsStyles"/>,
/// so consumers never need to add the component stubs separately. It follows Avalonia's theme variant: Ionic's dark palette in
/// <c>ThemeVariant.Dark</c>, on the application, a window or a <c>ThemeVariantScope</c>, and light in any other.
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

    /// <summary>Initializes a new instance of the <see cref="AvonicTheme"/> class.</summary>
    public AvonicTheme(IServiceProvider? _ = null)
    {
        Add(new AvonicComponentsStyles());

        // Every discovered Tokens/ and Controls/ file, merged into one dictionary at build (Directory.Build.targets, #350). The theme's
        // own Resources are asked before its children, so a template here with a stub's key replaces the stub.
        Resources.MergedDictionaries.Add(DiscoveredResources.Build());

        // The Styles/ files, in ordinal order, behind a Styles that a resource lookup doesn't walk (#350).
        var slotted = new SlottedStyles();
        foreach (var path in OrderForMerge(XamlManifest.Paths))
        {
            if (path.StartsWith(StylesFolder, StringComparison.Ordinal))
            {
                slotted.Add(IncludeStyles(new Uri(BaseUri, path)));
            }
        }

        Add(slotted);
    }

    /// <summary>
    /// A <c>&lt;Styles&gt;</c> file of this assembly, loaded by URI, which Avalonia does through the assembly's compiled XAML loader,
    /// found by reflection (<c>AvaloniaXamlLoader.Load</c>): a trimmed app keeps it, and every file it builds, through the
    /// <see cref="DynamicDependencyAttribute"/>, which also keeps the files an app can merge itself by URI (<c>Tokens/Palettes/Dark.axaml</c>,
    /// <c>Css/Typography.axaml</c>) (docs/infra/packaging/README.md, "Trimming and AOT").
    /// </summary>
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods, XamlLoaderType, "Avonic.Themes")]
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The compiled XAML loader the URIs are found through is kept by the DynamicDependency.")]
    private static StyleInclude IncludeStyles(Uri source) => new(BaseUri) { Source = source };

    /// <summary>Glob order differs between file systems, so merge order is fixed here.</summary>
    internal static IEnumerable<string> OrderForMerge(IEnumerable<string> paths) =>
        paths.Order(StringComparer.Ordinal);
}
