using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avonic.Themes;
using ComponentsManifest = Avonic.Components.XamlManifest;
using ThemesManifest = Avonic.Themes.XamlManifest;

namespace Avonic.Components.Tests;

/// <summary>
/// #350: each project's discovered dictionaries are one dictionary, merged at build (Directory.Build.targets), so that a lookup asks
/// one dictionary per project and not 199; and the theme's <c>Styles/</c> files, which have no resources, aren't asked at all. The
/// one dictionary must answer every key as the files merged one by one did, in both variants, under the dark palette an app merges
/// itself and under an app's own value, brushes that follow a colour key included. The dark variant (#390) answers as the files did
/// under that palette.
/// </summary>
public class ThemeResourcesTests
{
    private static readonly ThemeVariant[] Variants = [ThemeVariant.Light, ThemeVariant.Dark];

    private static readonly Uri ComponentsBase = new("avares://Avonic.Components/");

    private static readonly Uri ThemesBase = new("avares://Avonic.Themes/");

    /// <summary>An app's own primary: not a named colour, so that it reads as hex.</summary>
    private static readonly Color AppRed = Color.FromRgb(0xFE, 0, 0);

    // What made a lookup slow: one merged dictionary per file. A miss asks every dictionary a lookup through the theme can reach: the
    // theme's own and the stubs' own, each with its project's one dictionary merged in, which holds every key of the project's files,
    // the tokens' in its theme dictionaries: one for the default variant, and for dark the palette with the tokens under it.
    [AvaloniaFact]
    public void A_Lookup_Through_The_Theme_Reaches_One_Dictionary_Per_Project()
    {
        var theme = new AvonicTheme();
        var dictionaries = Dictionaries(theme).ToList();

        Assert.Equal(4, dictionaries.Count);
        var flat = dictionaries.Where(d => d.Count > 0).ToList();
        Assert.Equal(2, flat.Count);
        Assert.All(flat, d => Assert.Empty(d.MergedDictionaries));
        AssertKeys(FileKeys(ThemesBase, ThemesFiles().Where(path => !IsToken(path))), flat[0]);
        AssertKeys(FileKeys(ComponentsBase, ComponentsManifest.Paths), flat[1]);
        Assert.Same(flat[0], Assert.Single(theme.Resources.MergedDictionaries));

        var tokens = FileKeys(ThemesBase, ThemesFiles().Where(IsToken));
        Assert.Equal(2, flat[0].ThemeDictionaries.Count);
        var light = Assert.IsType<ResourceDictionary>(flat[0].ThemeDictionaries[ThemeVariant.Default]);
        Assert.Empty(light.MergedDictionaries);
        AssertKeys(tokens, light);
        var dark = Assert.IsType<ResourceDictionary>(flat[0].ThemeDictionaries[ThemeVariant.Dark]);
        Assert.True(FileKeys(ThemesBase, ["Tokens/Palettes/Dark.axaml"]).SetEquals(dark.Keys));
        var under = Assert.IsType<ResourceDictionary>(Assert.Single(dark.MergedDictionaries));
        Assert.Empty(under.MergedDictionaries);
        AssertKeys(tokens, under);
    }

    [AvaloniaFact]
    public void The_Components_Stubs_Alone_Are_One_Dictionary()
    {
        var stubs = new AvonicComponentsStyles();
        var dictionaries = Dictionaries(stubs).ToList();

        Assert.Equal(2, dictionaries.Count);
        var flat = Assert.IsType<ResourceDictionary>(Assert.Single(stubs.Resources.MergedDictionaries));
        Assert.Empty(flat.MergedDictionaries);
        AssertKeys(FileKeys(ComponentsBase, ComponentsManifest.Paths), flat);
    }

    // The Styles/ files' rules: about 230, which a lookup asked one by one for every key the theme doesn't have (each element's
    // implicit theme by type among them). They have no resources, so the theme doesn't ask them: a resource put in one isn't found.
    [AvaloniaFact]
    public void A_Lookup_Through_The_Theme_Does_Not_Ask_The_Styles_Files()
    {
        var theme = new AvonicTheme();
        var slotted = Assert.Single(theme.OfType<SlottedStyles>());
        Assert.NotEmpty(slotted);
        Assert.All(slotted, include => Assert.IsType<StyleInclude>(include));
        var probe = new Style { Resources = { ["Avonic.Probe.350"] = "found" } };
        slotted.Add(probe);

        Assert.True(probe.TryGetResource("Avonic.Probe.350", null, out _));
        Assert.False(theme.TryGetResource("Avonic.Probe.350", null, out _));
    }

    // What the theme doesn't ask must have nothing to find.
    [AvaloniaFact]
    public void No_Styles_File_Has_A_Resource()
    {
        var slotted = Assert.Single(new AvonicTheme().OfType<SlottedStyles>());

        Assert.All(slotted.OfType<StyleInclude>(), include => Assert.False(((IResourceNode)include.Loaded).HasResources, include.Source!.ToString()));
    }

    [AvaloniaFact]
    public void The_One_Dictionary_Resolves_Every_Key_As_The_Files_Did_And_Dark_As_Under_The_Palette()
    {
        var reference = PerVariant(appPrimary: null);

        Assert.True(reference.Count > 1600, $"{reference.Count} keys and variants");
        AssertSame(reference, Resolve(() => new AvonicTheme(), dark: false, appPrimary: null));
        // Whatever the application's own variant is: it's the reader's that counts.
        AssertSame(reference, Resolve(() => new AvonicTheme(), dark: false, appPrimary: null, ThemeVariant.Dark));
    }

    // The includes the prototype took out of the merged list lost their owner, and every brush that follows a colour key in
    // Colors.axaml turned transparent: the brush is anchored to the dictionary it was built in.
    [AvaloniaFact]
    public void With_The_Dark_Palette_An_App_Merges_The_Theme_Follows_It()
    {
        var reference = Resolve(Reference, dark: true, appPrimary: null);
        var theme = Resolve(() => new AvonicTheme(), dark: true, appPrimary: null);

        AssertSame(reference, theme);
        Assert.Equal("brush #ff4d8dff 1", theme[("Avonic.Color.PrimaryBrush", ThemeVariant.Light)]);
    }

    [AvaloniaFact]
    public void An_Apps_Own_Value_Still_Wins_Over_The_Theme()
    {
        var reference = PerVariant(AppRed);
        var theme = Resolve(() => new AvonicTheme(), dark: false, appPrimary: AppRed);

        AssertSame(reference, theme);
        Assert.Equal("#fffe0000", theme[("Avonic.Color.Primary", ThemeVariant.Light)]);
        Assert.Equal("brush #fffe0000 1", theme[("Avonic.Color.PrimaryBrush", ThemeVariant.Dark)]);
    }

    /// <summary>What the files answered: light's values without the palette, and dark's under it, as an app merged it.</summary>
    private static Dictionary<(string Key, ThemeVariant Variant), string> PerVariant(Color? appPrimary) =>
        Resolve(Reference, dark: false, appPrimary).Where(pair => pair.Key.Variant == ThemeVariant.Light)
            .Concat(Resolve(Reference, dark: true, appPrimary).Where(pair => pair.Key.Variant == ThemeVariant.Dark))
            .ToDictionary();

    private static void AssertKeys(HashSet<object> expected, ResourceDictionary dictionary)
    {
        Assert.True(expected.Count > 50, $"{expected.Count} keys");
        Assert.True(expected.SetEquals(dictionary.Keys), $"{expected.Count} keys in the files, {dictionary.Count} in the dictionary");
    }

    private static IEnumerable<string> ThemesFiles() =>
        ThemesManifest.Paths.Where(path => !path.StartsWith("Styles/", StringComparison.Ordinal));

    private static bool IsToken(string path) => path.StartsWith("Tokens/", StringComparison.Ordinal);

    private static ResourceInclude Include(Uri baseUri, string path) => new(baseUri) { Source = new Uri(baseUri, path) };

    private static HashSet<object> FileKeys(Uri baseUri, IEnumerable<string> paths) =>
        paths.SelectMany(path => Include(baseUri, path).Loaded.Keys).ToHashSet();

    /// <summary>
    /// The dictionaries a lookup through <paramref name="styles"/> asks, in order, leaving out a rule's that has none (Avalonia makes
    /// it when it's read): each one's own entries first, then its merged dictionaries, last first.
    /// </summary>
    private static IEnumerable<ResourceDictionary> Dictionaries(IStyle styles)
    {
        if (styles is SlottedStyles)
        {
            yield break;
        }

        var own = styles switch
        {
            Styles s => s.Resources as ResourceDictionary,
            StyleBase { Resources: ResourceDictionary rule } when rule.Count > 0 || rule.MergedDictionaries.Count > 0 => rule,
            _ => null,
        };
        if (own is not null)
        {
            foreach (var dictionary in WithMerged(own))
            {
                yield return dictionary;
            }
        }

        IReadOnlyList<IStyle> children = styles is StyleInclude include ? [include.Loaded] : styles.Children;
        for (var i = children.Count - 1; i >= 0; i--)
        {
            foreach (var dictionary in Dictionaries(children[i]))
            {
                yield return dictionary;
            }
        }
    }

    private static IEnumerable<ResourceDictionary> WithMerged(ResourceDictionary dictionary)
    {
        yield return dictionary;
        for (var i = dictionary.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            var merged = dictionary.MergedDictionaries[i] switch
            {
                ResourceInclude include => include.Loaded as ResourceDictionary,
                var other => other as ResourceDictionary,
            };
            if (merged is not null)
            {
                foreach (var nested in WithMerged(merged))
                {
                    yield return nested;
                }
            }
        }
    }

    /// <summary>The layout before #350: a dictionary per file, merged one by one, the theme's over the stubs'.</summary>
    private static Styles Reference()
    {
        var stubs = new Styles();
        foreach (var path in ComponentsManifest.Paths.Order(StringComparer.Ordinal))
        {
            stubs.Resources.MergedDictionaries.Add(Include(ComponentsBase, path));
        }

        var theme = new Styles { stubs };
        foreach (var path in ThemesFiles().Order(StringComparer.Ordinal))
        {
            theme.Resources.MergedDictionaries.Add(Include(ThemesBase, path));
        }

        return theme;
    }

    private static void AssertSame(Dictionary<(string Key, ThemeVariant Variant), string> expected, Dictionary<(string Key, ThemeVariant Variant), string> actual)
    {
        var differ = expected.Where(pair => !actual.TryGetValue(pair.Key, out var value) || value != pair.Value)
            .Select(pair => $"{pair.Key.Key} in {pair.Key.Variant}: {pair.Value} expected, {actual.GetValueOrDefault(pair.Key) ?? "missing"}")
            .ToList();
        Assert.True(differ.Count == 0, string.Join(Environment.NewLine, differ.Take(20)));
        Assert.Equal(expected.Count, actual.Count);
    }

    /// <summary>
    /// Every key of the discovered files resolved from a control four levels down in a window, in each variant, described by value,
    /// with <paramref name="theme"/> installed in the app.
    /// </summary>
    private static Dictionary<(string Key, ThemeVariant Variant), string> Resolve(Func<Styles> theme, bool dark, Color? appPrimary, ThemeVariant? variant = null)
    {
        var app = Application.Current!;
        var requested = app.RequestedThemeVariant;
        app.RequestedThemeVariant = variant ?? ThemeVariant.Light;
        var installed = theme();
        var palette = Include(ThemesBase, "Tokens/Palettes/Dark.axaml");
        app.Styles.Add(installed);
        if (dark)
        {
            app.Resources.MergedDictionaries.Add(palette);
        }

        if (appPrimary is { } primary)
        {
            app.Resources["Avonic.Color.Primary"] = primary;
        }

        var keys = FileKeys(ThemesBase, ThemesFiles()).Concat(FileKeys(ComponentsBase, ComponentsManifest.Paths))
            .OfType<string>().Distinct().Order(StringComparer.Ordinal).ToList();
        var deep = new Border();
        var window = new Window { Content = new Border { Child = new Panel { Children = { new Decorator { Child = deep } } } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var values = new Dictionary<(string, ThemeVariant), object?>();
            foreach (var reader in Variants)
            {
                foreach (var key in keys)
                {
                    deep.TryFindResource(key, reader, out var value);
                    values[(key, reader)] = value;
                }
            }

            // Brushes that follow a Color key update through their bindings.
            Dispatcher.UIThread.RunJobs();
            return values.ToDictionary(pair => pair.Key, pair => Describe(pair.Value));
        }
        finally
        {
            window.Close();
            app.Styles.Remove(installed);
            app.Resources.MergedDictionaries.Remove(palette);
            app.Resources.Remove("Avonic.Color.Primary");
            app.RequestedThemeVariant = requested;
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static string Describe(object? value) => value switch
    {
        null => "null",
        Color color => color.ToString(),
        ISolidColorBrush brush => string.Create(CultureInfo.InvariantCulture, $"brush {brush.Color} {brush.Opacity}"),
        IGradientBrush gradient => $"{gradient.GetType().Name} {string.Join(" ", gradient.GradientStops.Select(s => string.Create(CultureInfo.InvariantCulture, $"{s.Color}@{s.Offset}")))}",
        ControlTheme controlTheme => $"theme {controlTheme.TargetType?.Name} {controlTheme.Setters.Count} setters {controlTheme.Children.Count} children based on {controlTheme.BasedOn?.TargetType?.Name}",
        string text => "string " + text,
        IFormattable formattable => $"{value.GetType().Name} {formattable.ToString(null, CultureInfo.InvariantCulture)}",
        _ => value.GetType().FullName ?? value.GetType().Name,
    };
}
