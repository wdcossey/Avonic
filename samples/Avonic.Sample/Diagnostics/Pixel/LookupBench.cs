#if AVONIC_PERF
using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avonic.Themes;

namespace Avonic.Sample.Diagnostics.Pixel;

/// <summary>
/// #350's microbenchmark, in the app, so that it runs on the phone, with the theme flattened or not (<c>AVONIC_FLATTEN</c>): a
/// resource looked up from a control four levels below the sample's benchmark area, by a key that isn't there, by keys in the first
/// and the last of the theme's merged files and one in the middle, and by <c>typeof(Border)</c> (an implicit theme the base theme
/// doesn't have, a miss, which every <c>Border</c> pays); then 5,000 <c>Border</c>s and 5,000 <c>TextBlock</c>s attached and laid
/// out. Each is timed over several rounds; the line gives the best and the median.
/// </summary>
public static class LookupBench
{
    private const int Lookups = 50_000;
    private const int LookupRounds = 5;
    private const int Elements = 5_000;
    private const int ElementRounds = 7;

    public static async Task Run(Panel area, Action<string> write, Func<string?>? foreground)
    {
        var deep = new Border();
        var root = new Border { Child = new Panel { Children = { new Decorator { Child = deep } } } };
        area.Children.Add(root);
        try
        {
            await Task.Delay(200);
            foreach (var (label, key) in Keys())
            {
                write(Lookup(label, deep, key));
                await Task.Delay(50);
            }

            var panel = new StackPanel();
            area.Children.Add(panel);
            var times = new List<double>();
            for (var round = 0; round < ElementRounds; round++)
            {
                PerfProbe.Collect();
                var started = Stopwatch.GetTimestamp();
                for (var i = 0; i < Elements; i++)
                {
                    panel.Children.Add(new Border());
                    panel.Children.Add(new TextBlock { Text = "x" });
                }

                panel.UpdateLayout();
                area.UpdateLayout();
                times.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                panel.Children.Clear();
                await Task.Delay(50);
            }

            area.Children.Remove(panel);
            write(string.Create(CultureInfo.InvariantCulture,
                $"lookup: {Elements * 2} plain elements attached and laid out, best {times.Min():0.0} ms, median {PerfProbe.Median(times):0.0} ms, over {ElementRounds} rounds"));
            if (PerfProbe.NotInFront("lookup", foreground) is { } warning)
            {
                write(warning);
            }
        }
        finally
        {
            area.Children.Remove(root);
        }
    }

    private static string Lookup(string label, Border deep, object key)
    {
        var found = deep.TryFindResource(key, out _);
        var times = new List<double>();
        for (var round = 0; round < LookupRounds; round++)
        {
            var started = Stopwatch.GetTimestamp();
            for (var i = 0; i < Lookups; i++)
            {
                deep.TryFindResource(key, out _);
            }

            times.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds * 1000 / Lookups);
        }

        return string.Create(CultureInfo.InvariantCulture,
            $"lookup: {label}, {(found ? "found" : "missed")}, best {times.Min():0.000} us, median {PerfProbe.Median(times):0.000} us, {Lookups} a round, {LookupRounds} rounds");
    }

    /// <summary>
    /// The keys, by where their file merges: read from a theme of its own, not the app's, as the app's may be flattened already. The
    /// merged lookup asks the last file first, so the first file's key is the dearest.
    /// </summary>
    private static IEnumerable<(string Label, object Key)> Keys()
    {
        yield return ("a string key that isn't there", "Avonic.NoSuchKey.350");
        yield return ("typeof(Border)", typeof(Border));
        var merged = new AvonicTheme().Resources.MergedDictionaries.OfType<ResourceInclude>()
            .Select(include => (Path: include.Source?.ToString() ?? "", Keys: include.Loaded.Keys.OfType<string>().Order(StringComparer.Ordinal).ToList()))
            .Where(file => file.Keys.Count > 0)
            .ToList();
        if (merged.Count > 0)
        {
            var first = merged[0];
            var middle = merged[merged.Count / 2];
            var last = merged[^1];
            yield return ($"{first.Keys[0]} (first file, {Short(first.Path)})", first.Keys[0]);
            yield return ($"{middle.Keys[0]} (middle file, {Short(middle.Path)})", middle.Keys[0]);
            yield return ($"{last.Keys[0]} (last file, {Short(last.Path)})", last.Keys[0]);
        }
        else
        {
            // A theme flattened at build (#350, PR #374) has no includes left to pick from: the keys the merged run picked.
            yield return ("Avonic.BreadcrumbCollapsedIndicator (first file, Controls/AvonicBreadcrumb.axaml)", "Avonic.BreadcrumbCollapsedIndicator");
            yield return ("Avonic.Item.Background (middle file, Tokens/Item.axaml)", "Avonic.Item.Background");
            yield return ("Avonic.Buttons.Md.ButtonBorderRadius (last file, Tokens/Toolbar.axaml)", "Avonic.Buttons.Md.ButtonBorderRadius");
        }

        yield return ("Avonic.Color.PrimaryBrush (Tokens/Colors.axaml)", "Avonic.Color.PrimaryBrush");
    }

    private static string Short(string path) => path.Replace("avares://Avonic.Themes/", "", StringComparison.Ordinal);
}
#endif
