using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Sample;
using Avonic.Sample.Pages;
using Avonic.Themes;

namespace Avonic.Components.Tests;

/// <summary>
/// Controls are found from a build-time manifest and <c>[SamplePage]</c>, not a registration list.
/// A broken manifest would silently unstyle every control, so these tests make it fail CI.
/// </summary>
public partial class DiscoveryTests
{
    private static readonly Uri ComponentsBase = new("avares://Avonic.Components/");

    private static readonly Uri ThemesBase = new("avares://Avonic.Themes/");

    /// <summary>
    /// Each discovered dictionary file, loaded on its own: the theme merges them into one at build (Directory.Build.targets, #350),
    /// and each is still compiled on its own too.
    /// </summary>
    private static List<ResourceInclude> Includes(Type project)
    {
        var (baseUri, paths) = project == typeof(AvonicTheme)
            ? (ThemesBase, Avonic.Themes.XamlManifest.Paths.Where(path => !path.StartsWith("Styles/", StringComparison.Ordinal)))
            : (ComponentsBase, Avonic.Components.XamlManifest.Paths);
        return paths.Select(path => new ResourceInclude(baseUri) { Source = new Uri(baseUri, path) }).ToList();
    }

    /// <summary>Every key in a dictionary, including theme variants and nested dictionaries.</summary>
    private static IEnumerable<(ThemeVariant? Variant, object Key)> Entries(IResourceDictionary dictionary)
    {
        foreach (var key in dictionary.Keys)
        {
            yield return (null, key);
        }

        foreach (var (variant, provider) in dictionary.ThemeDictionaries)
        {
            if (provider is IResourceDictionary themed)
            {
                foreach (var key in themed.Keys)
                {
                    yield return (variant, key);
                }
            }
        }

        foreach (var merged in dictionary.MergedDictionaries)
        {
            var nested = merged is ResourceInclude include ? include.Loaded : merged as IResourceDictionary;
            if (nested is not null)
            {
                foreach (var entry in Entries(nested))
                {
                    yield return entry;
                }
            }
        }
    }

    private static void WithInstalledTheme(Action<AvonicTheme> test) => InstalledTheme.Run(test);

    private static void AssertResolvesRippleTheme(Styles styles)
    {
        Assert.True(styles.TryGetResource(typeof(AvonicRippleEffect), null, out var found));
        var theme = Assert.IsType<ControlTheme>(found);
        Assert.Equal(typeof(AvonicRippleEffect), theme.TargetType);
    }

    [AvaloniaFact]
    public void Components_Discovers_The_Ripple_ControlTheme() =>
        AssertResolvesRippleTheme(new AvonicComponentsStyles());

    [AvaloniaFact]
    public void Theme_Discovers_Tokens()
    {
        Assert.Contains("Tokens/Colors.axaml", Avonic.Themes.XamlManifest.Paths);
        var tokens = new ResourceInclude(ThemesBase) { Source = new Uri(ThemesBase, "Tokens/Colors.axaml") }.Loaded;
        Assert.NotEmpty(tokens.Keys);

        var theme = new AvonicTheme();
        Assert.All(tokens.Keys, key => Assert.True(theme.TryGetResource(key, null, out _), $"{key}"));
    }

    // A control's ::slotted rules, in a <Styles> file, because a ControlTheme's styles can't reach them.
    [AvaloniaFact]
    public void Theme_Discovers_Style_Files_And_They_Load()
    {
        var includes = new AvonicTheme().OfType<SlottedStyles>().SelectMany(slotted => slotted.OfType<StyleInclude>()).ToList();

        Assert.Contains(includes, include => include.Source == new Uri("avares://Avonic.Themes/Styles/Item.axaml"));
        Assert.Equal(Avonic.Themes.XamlManifest.Paths.Count(path => path.StartsWith("Styles/", StringComparison.Ordinal)), includes.Count);
        Assert.All(includes, include => Assert.IsType<Styles>(include.Loaded, exactMatch: false));
    }

    // Styles/ apply in ordinal order: a later rule of the same specificity wins.
    [AvaloniaFact]
    public void Theme_Includes_Style_Files_In_Ordinal_Order()
    {
        var sources = new AvonicTheme().OfType<SlottedStyles>().SelectMany(slotted => slotted.OfType<StyleInclude>())
            .Select(include => include.Source!.AbsolutePath).ToList();

        Assert.Equal(sources.Order(StringComparer.Ordinal), sources);
    }

    [AvaloniaFact]
    public void Theme_Still_Layers_Over_The_Component_Stubs() =>
        WithInstalledTheme(AssertResolvesRippleTheme);

    [Fact]
    public void Theme_Merge_Order_Is_Ordinal()
    {
        string[] paths = ["Tokens/Z.axaml", "Controls/b.axaml", "Tokens/A.axaml", "Controls/B.axaml"];

        Assert.Equal(
            ["Controls/B.axaml", "Controls/b.axaml", "Tokens/A.axaml", "Tokens/Z.axaml"],
            AvonicTheme.OrderForMerge(paths));
    }

    // Dictionary entries are built on first lookup, so loading a file proves nothing about its
    // contents. Looking up every key is what catches a mistyped {StaticResource} token.
    [AvaloniaFact]
    public void Every_Discovered_Resource_Builds_With_The_Theme_Installed() =>
        WithInstalledTheme(theme =>
        {
            foreach (var project in new[] { typeof(AvonicComponentsStyles), typeof(AvonicTheme) })
            {
                var includes = Includes(project);
                Assert.NotEmpty(includes);

                foreach (var (variant, key) in includes.SelectMany(include => Entries(include.Loaded)))
                {
                    Assert.True(theme.TryGetResource(key, variant, out _), $"Could not resolve {key}");
                }
            }
        });

    [AvaloniaFact]
    public void No_Key_Is_Defined_Twice_Within_A_Project()
    {
        // The one dictionary each project's files are merged into at build would throw when it's built, naming the key.
        Assert.Empty(DuplicateKeys(typeof(AvonicComponentsStyles)));
        Assert.Empty(DuplicateKeys(typeof(AvonicTheme)));

        static IEnumerable<(ThemeVariant? Variant, object Key)> DuplicateKeys(Type project) =>
            Includes(project)
                .SelectMany(include => Entries(include.Loaded))
                .GroupBy(entry => entry)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key);
    }

    // A project's files are one dictionary at build (#350), so a {StaticResource} finds a key of another file of the project in it,
    // before the app's own value, where each file on its own let the app's win. A reference to another file's key is a
    // DynamicResource, which looks from the control, and so finds the app's first. But for these: an alias in a template's
    // Resources to a brush, which as a brush of its own following the Color key with a DynamicResource kept the datetime alive
    // after it left (AvonicDatetimeSingleGridTests). They still follow an app's Color key; an app's own brush for the key doesn't
    // reach them.
    private static readonly string[] StaticAcrossFiles =
    [
        "src/Avonic.Themes/Controls/AvonicDatetime.axaml: Avonic.TextColorStep350Brush",
        "src/Avonic.Themes/Controls/AvonicDatetime.axaml: Avonic.Color.PrimaryBrush",
    ];

    [AvaloniaFact]
    public void No_StaticResource_Names_A_Key_Of_Another_File_Of_Its_Project()
    {
        var crossing = new List<string>();
        foreach (var (project, folder) in new[] { (typeof(AvonicComponentsStyles), "src/Avonic.Components"), (typeof(AvonicTheme), "src/Avonic.Themes") })
        {
            var includes = Includes(project);
            var projectKeys = includes.SelectMany(include => include.Loaded.Keys.OfType<string>()).ToHashSet();
            foreach (var include in includes)
            {
                var path = include.Source!.AbsolutePath.TrimStart('/');
                var text = File.ReadAllText(RepoRoot.File(folder, path));
                // The file's own entries, as a lookup finds them; not a key of a template's own Resources inside it.
                var ownKeys = include.Loaded.Keys.OfType<string>().ToHashSet();
                crossing.AddRange(StaticReference().Matches(text)
                    .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value)
                    .Where(key => projectKeys.Contains(key) && !ownKeys.Contains(key))
                    .Select(key => $"{folder}/{path}: {key}"));
            }
        }

        Assert.Equal(StaticAcrossFiles, crossing);
    }

    // The stub input's native text box, through a key of NativeTextField.axaml: an app's own theme for it wins.
    [AvaloniaFact]
    public void An_Apps_Own_Theme_For_A_Part_Of_Another_File_Wins()
    {
        var app = Application.Current!;
        var mine = new ControlTheme(typeof(TextBox)) { BasedOn = (ControlTheme)app.FindResource("Avonic.TextField.NativeInput")! };
        app.Resources["Avonic.TextField.NativeInput"] = mine;
        try
        {
            var input = new AvonicInput();
            var window = new Window { Content = input };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Same(mine, input.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_NativeInput").Theme);
            window.Close();
        }
        finally
        {
            app.Resources.Remove("Avonic.TextField.NativeInput");
        }
    }

    [GeneratedRegex("\\{StaticResource\\s+(?:ResourceKey=)?([^}\\s,]+)|<StaticResource[^>]*ResourceKey=\"([^\"]+)\"")]
    private static partial Regex StaticReference();

    [AvaloniaFact]
    public void Sample_Catalog_Finds_The_Ripple_Page() =>
        Assert.IsType<RippleEffectPage>(
            Assert.Single(
                SamplePageCatalog.Discover(typeof(MainWindow).Assembly),
                entry => entry.Title == "ion-ripple-effect").Create());

    [AvaloniaFact]
    public void Sample_Every_Page_Can_Be_Shown_Under_The_Theme() =>
        WithInstalledTheme(_ =>
        {
            foreach (var entry in SamplePageCatalog.Discover(typeof(MainWindow).Assembly))
            {
                var window = new Window { Content = entry.Create() };
                window.Show();
                Dispatcher.UIThread.RunJobs();
                window.Close();
            }
        });

    // The shell gives a page the window's height and no more, so a taller one would be cut off with no way to reach the rest.
    [AvaloniaFact]
    public void Sample_A_Page_Taller_Than_The_Window_Scrolls_Itself() =>
        WithInstalledTheme(_ =>
        {
            const double ShellHeight = 844 - 56;
            foreach (var entry in SamplePageCatalog.Discover(typeof(MainWindow).Assembly))
            {
                var page = entry.Create();
                var window = new Window { Width = 390, Height = 844, Content = page };
                window.Show();
                Dispatcher.UIThread.RunJobs();
                page.Measure(new Size(390, double.PositiveInfinity));
                var scrolls = page.GetLogicalDescendants().Any(child => child is ScrollViewer or AvonicContent);
                var height = page.DesiredSize.Height;
                window.Close();

                Assert.True(scrolls || height <= ShellHeight, $"{entry.Title} is {height} high, in {ShellHeight}, and doesn't scroll.");
            }
        });

    // Titles sort the opposite way to Order, so a title-only sort can't pass by coincidence.
    [SamplePage("b-no-order")]
    private sealed class NoOrderPage;

    [SamplePage("a-order-2", Order = 2)]
    private sealed class OrderTwoPage;

    [SamplePage("z-order-1", Order = 1)]
    private sealed class OrderOneLastPage;

    [SamplePage("y-order-1", Order = 1)]
    private sealed class OrderOneFirstPage;

    [Fact]
    public void Sample_Catalog_Orders_By_Order_Then_Title()
    {
        var titles = SamplePageCatalog.Discover(typeof(DiscoveryTests).Assembly).Select(entry => entry.Title);

        Assert.Equal(["y-order-1", "z-order-1", "a-order-2", "b-no-order"], titles);
    }

    [Fact]
    public void Sample_Every_Page_Is_Marked_For_Discovery()
    {
        var unmarked = typeof(MainWindow).Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("Page", StringComparison.Ordinal)
                           && !type.IsAbstract
                           && typeof(Control).IsAssignableFrom(type)
                           && type.GetCustomAttribute<SamplePageAttribute>() is null);

        Assert.Empty(unmarked);
    }
}
