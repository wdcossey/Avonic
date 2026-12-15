using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avonic.Sample.Diagnostics;
using Avonic.Themes;

namespace Avonic.Components.Tests.Sample;

/// <summary>
/// #350's prototype, <see cref="ThemeFlatten"/>, which a <c>-p:AvonicPerf=true</c> build runs behind <c>AVONIC_FLATTEN=1</c> on the
/// Pixel: the flat theme must resolve every key as the merged one does, in both theme variants, with the dark palette an app merges
/// itself, and under an app's own value, so that a wrong flatten fails here and not on the phone.
/// </summary>
public class ThemeFlattenTests
{
    private static readonly ThemeVariant[] Variants = [ThemeVariant.Light, ThemeVariant.Dark];

    private static readonly Uri ThemesBase = new("avares://Avonic.Themes/");

    /// <summary>An app's own primary: not a named colour, so that it reads as hex.</summary>
    private static readonly Color AppRed = Color.FromRgb(0xFE, 0, 0);

    [AvaloniaFact]
    public void The_Flat_Theme_Finds_The_Same_Raw_Entry_For_Every_Key_And_Variant()
    {
        var theme = new AvonicTheme();
        var targets = Targets(theme);
        var expected = targets.ToDictionary(t => t, t => Keys(t).ToDictionary(k => k, k => Variants.Select(v => RawMerged(t, k, v)).ToArray()));

        var result = ThemeFlatten.Apply([theme]);

        Assert.Equal(2, result.Styles);
        Assert.Equal(0, result.Conflicts);
        Assert.True(result.Dictionaries > 100, result.Line());
        foreach (var target in targets)
        {
            var flat = Assert.IsType<ResourceDictionary>(Assert.Single(target.Resources.MergedDictionaries));
            Assert.Equal(expected[target].Count, flat.Count + flat.ThemeDictionaries.Values.OfType<ResourceDictionary>().SelectMany(d => d.Keys).Except(flat.Keys).Distinct().Count());
            foreach (var (key, raws) in expected[target])
            {
                for (var i = 0; i < Variants.Length; i++)
                {
                    Assert.True(ReferenceEquals(raws[i], RawFlat(flat, key, Variants[i])), $"{key} in {Variants[i]}");
                }
            }
        }
    }

    [AvaloniaFact]
    public void The_Flat_Theme_Resolves_Every_Key_To_The_Same_Value_In_Both_Variants()
    {
        var merged = Resolve(flatten: false, dark: false, appPrimary: null, out var keys);
        var flat = Resolve(flatten: true, dark: false, appPrimary: null, out _);

        Assert.True(keys > 800, $"{keys} keys");
        AssertSame(merged, flat);
    }

    [AvaloniaFact]
    public void With_The_Dark_Palette_An_App_Merges_The_Flat_Theme_Follows_It()
    {
        var merged = Resolve(flatten: false, dark: true, appPrimary: null, out _);
        var flat = Resolve(flatten: true, dark: true, appPrimary: null, out _);

        AssertSame(merged, flat);

        // Dark's primary, through Colors.axaml's brush that follows the Color key.
        Assert.Equal("brush #ff4d8dff 1", flat[("Avonic.Color.PrimaryBrush", ThemeVariant.Light)]);
    }

    [AvaloniaFact]
    public void An_Apps_Own_Value_Still_Wins_Over_The_Flat_Theme()
    {
        var merged = Resolve(flatten: false, dark: false, appPrimary: AppRed, out _);
        var flat = Resolve(flatten: true, dark: false, appPrimary: AppRed, out _);

        AssertSame(merged, flat);
        Assert.Equal("#fffe0000", flat[("Avonic.Color.Primary", ThemeVariant.Light)]);
        Assert.Equal("brush #fffe0000 1", flat[("Avonic.Color.PrimaryBrush", ThemeVariant.Dark)]);
    }

    private static void AssertSame(Dictionary<(string Key, ThemeVariant Variant), string> merged, Dictionary<(string Key, ThemeVariant Variant), string> flat)
    {
        var differ = merged.Where(pair => !flat.TryGetValue(pair.Key, out var value) || value != pair.Value)
            .Select(pair => $"{pair.Key.Key} in {pair.Key.Variant}: {pair.Value} merged, {flat.GetValueOrDefault(pair.Key) ?? "missing"} flat")
            .ToList();
        Assert.True(differ.Count == 0, string.Join(Environment.NewLine, differ.Take(20)));
        Assert.Equal(merged.Count, flat.Count);
    }

    /// <summary>
    /// Every key of the theme resolved from a control four levels down in a window, in each variant, and described by value: a new
    /// <see cref="AvonicTheme"/> each time, flattened after it's added to the app, as the perf build does it.
    /// </summary>
    private static Dictionary<(string Key, ThemeVariant Variant), string> Resolve(bool flatten, bool dark, Color? appPrimary, out int keys)
    {
        var app = Application.Current!;
        var theme = new AvonicTheme();
        var palette = new ResourceInclude(ThemesBase) { Source = new Uri(ThemesBase, "Tokens/Palettes/Dark.axaml") };
        app.Styles.Add(theme);
        if (dark)
        {
            app.Resources.MergedDictionaries.Add(palette);
        }

        if (appPrimary is { } primary)
        {
            app.Resources["Avonic.Color.Primary"] = primary;
        }

        var all = Targets(theme).SelectMany(Keys).OfType<string>().Distinct().Order(StringComparer.Ordinal).ToList();
        keys = all.Count;
        if (flatten)
        {
            Assert.Equal(0, ThemeFlatten.Apply([theme]).Conflicts);
        }

        var deep = new Border();
        var root = new Border { Child = new Panel { Children = { new Decorator { Child = deep } } } };
        var window = new Window { Content = root };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var values = new Dictionary<(string, ThemeVariant), object?>();
            foreach (var variant in Variants)
            {
                foreach (var key in all)
                {
                    deep.TryFindResource(key, variant, out var value);
                    values[(key, variant)] = value;
                }
            }

            // Brushes that follow a Color key update through their bindings.
            Dispatcher.UIThread.RunJobs();
            return values.ToDictionary(pair => pair.Key, pair => Describe(pair.Value));
        }
        finally
        {
            window.Close();
            app.Styles.Remove(theme);
            app.Resources.MergedDictionaries.Remove(palette);
            app.Resources.Remove("Avonic.Color.Primary");
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static string Describe(object? value) => value switch
    {
        null => "null",
        Color color => color.ToString(),
        ISolidColorBrush brush => string.Create(CultureInfo.InvariantCulture, $"brush {brush.Color} {brush.Opacity}"),
        IGradientBrush gradient => $"{gradient.GetType().Name} {string.Join(" ", gradient.GradientStops.Select(s => $"{s.Color}@{s.Offset.ToString(CultureInfo.InvariantCulture)}"))}",
        ControlTheme controlTheme => $"theme {controlTheme.TargetType?.Name} {controlTheme.Setters.Count} setters {controlTheme.Children.Count} children based on {controlTheme.BasedOn?.TargetType?.Name}",
        string text => "string " + text,
        IFormattable formattable => $"{value.GetType().Name} {formattable.ToString(null, CultureInfo.InvariantCulture)}",
        _ => value.GetType().FullName ?? value.GetType().Name,
    };

    /// <summary>AvonicComponentsStyles, which AvonicTheme holds, and AvonicTheme.</summary>
    private static List<Styles> Targets(AvonicTheme theme) => [.. theme.OfType<Avonic.Components.AvonicComponentsStyles>(), theme];

    private static IEnumerable<object> Keys(Styles styles) =>
        styles.Resources.MergedDictionaries.Select(Dictionary)
            .SelectMany(d => d.Keys.Concat(d.ThemeDictionaries.Values.Select(v => (ResourceDictionary)Dictionary(v)).SelectMany(v => v.Keys)))
            .Distinct();

    private static ResourceDictionary Dictionary(IResourceProvider provider) => provider switch
    {
        ResourceInclude include => (ResourceDictionary)include.Loaded,
        ResourceDictionary dictionary => dictionary,
        _ => throw new NotSupportedException(provider.GetType().Name),
    };

    /// <summary>The stored entry the merged lookup would answer with, without building it: the last dictionary first, as Avalonia asks.</summary>
    private static object? RawMerged(Styles styles, object key, ThemeVariant variant)
    {
        var merged = styles.Resources.MergedDictionaries;
        for (var i = merged.Count - 1; i >= 0; i--)
        {
            if (RawFlat(Dictionary(merged[i]), key, variant) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>The stored entry one dictionary answers with: its own, then its variant's, then the default variant's.</summary>
    private static object? RawFlat(ResourceDictionary dictionary, object key, ThemeVariant variant)
    {
        if (Raw(dictionary, key) is { } own)
        {
            return own;
        }

        foreach (var v in new[] { variant, ThemeVariant.Default })
        {
            if (dictionary.ThemeDictionaries.TryGetValue(v, out var provider) && Raw(Dictionary(provider), key) is { } themed)
            {
                return themed;
            }
        }

        return null;
    }

    private static object? Raw(ResourceDictionary dictionary, object key) =>
        dictionary.FirstOrDefault(pair => Equals(pair.Key, key)) is { Key: not null } pair ? pair.Value ?? Null : null;

    private static readonly object Null = new();
}
