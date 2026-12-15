using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avonic.Components;
using Avonic.Themes;

namespace Avonic.Sample.Diagnostics;

/// <summary>
/// The prototype of #350: <see cref="AvonicTheme"/> and <see cref="AvonicComponentsStyles"/> each merge one
/// <see cref="ResourceInclude"/> per discovered <c>.axaml</c> (about 199 between them), and Avalonia asks each merged dictionary in
/// turn, last first, so a key that isn't there costs every one of them. This copies each loaded include's entries into one flat
/// dictionary per <see cref="Styles"/>, at start, raw: a deferred entry (a template, a <c>ControlTheme</c>) stays deferred, and is
/// built from the flat dictionary the first time it's asked for. Only a <c>-p:AvonicPerf=true</c> build calls it, behind
/// <c>AVONIC_FLATTEN=1</c>; the headless test (<c>ThemeFlattenTests</c>) checks that the flat theme resolves every key as the
/// merged one does. Nothing in the library changes.
/// </summary>
/// <remarks>
/// <para>Precedence is kept: an include merged later wins, as the merged lookup asks the last first; within one dictionary its own
/// entries beat its theme dictionaries, which beat its own merged dictionaries. A flat dictionary asks its own entries for every
/// key before any theme dictionary, so a key that one include has plainly and a later one has per theme variant would resolve
/// differently: <see cref="Result.Conflicts"/> counts those, and the test wants none.</para>
/// <para>The includes stay owned by the app after they leave the merged list: a <c>DynamicResource</c> in a brush in a dictionary
/// (Colors.axaml's brushes follow their <c>Color</c> keys) is anchored to the dictionary it was loaded in, and resolves from that
/// dictionary's owner. Without an owner, every such brush would lose its colour.</para>
/// </remarks>
public static class ThemeFlatten
{
    /// <summary>The environment variable, and the Android intent extra, that turns it on (<c>1</c>).</summary>
    public const string Variable = "AVONIC_FLATTEN";

    /// <summary>What a flatten did: the <see cref="Styles"/> flattened, the dictionaries copied, the entries in the flat ones.</summary>
    public sealed record Result(int Styles, int Dictionaries, int Entries, int ThemeVariantEntries, int Conflicts, double Milliseconds)
    {
        /// <summary><c>flatten: 2 styles, 199 dictionaries into 2, 1234 entries, 0 per theme variant, 0 conflicts, 12.3 ms</c>.</summary>
        public string Line() => string.Create(CultureInfo.InvariantCulture,
            $"flatten: {Styles} styles, {Dictionaries} dictionaries into {Styles}, {Entries} entries, {ThemeVariantEntries} per theme variant, {Conflicts} conflicts, {Milliseconds:0.0} ms");
    }

    /// <summary>
    /// Flattens every <see cref="AvonicTheme"/> and <see cref="AvonicComponentsStyles"/> in <paramref name="styles"/> and the
    /// <see cref="Styles"/> nested in it. Call it before the first control looks a resource up: a control already in the tree sees a
    /// resources change, and looks again.
    /// </summary>
    public static Result Apply(IEnumerable<IStyle> styles)
    {
        var started = Stopwatch.GetTimestamp();
        int count = 0, dictionaries = 0, entries = 0, themed = 0, conflicts = 0;
        foreach (var target in Targets(styles))
        {
            var (d, e, t, c) = Flatten(target);
            count += d > 0 ? 1 : 0;
            dictionaries += d;
            entries += e;
            themed += t;
            conflicts += c;
        }

        return new Result(count, dictionaries, entries, themed, conflicts, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    private static IEnumerable<Styles> Targets(IEnumerable<IStyle> styles)
    {
        foreach (var style in styles)
        {
            if (style is not Styles nested)
            {
                continue;
            }

            // Children first: AvonicTheme holds AvonicComponentsStyles.
            foreach (var inner in Targets(nested))
            {
                yield return inner;
            }

            if (nested is AvonicTheme or AvonicComponentsStyles)
            {
                yield return nested;
            }
        }
    }

    /// <summary>One <see cref="Styles"/>'s merged dictionaries into one: (dictionaries copied, entries, entries per variant, conflicts).</summary>
    private static (int Dictionaries, int Entries, int Themed, int Conflicts) Flatten(Styles styles)
    {
        var resources = styles.Resources;
        var merged = resources.MergedDictionaries.ToList();
        if (merged.Count == 0 || merged is [ResourceDictionary { MergedDictionaries.Count: 0 }])
        {
            return (0, 0, 0, 0);
        }

        var flat = new ResourceDictionary();
        var copied = 0;
        foreach (var provider in merged)
        {
            copied += Copy(provider, flat);
        }

        // A key a dictionary has plainly that a later one has only per variant: the merged lookup would find the later one's.
        var conflicts = 0;
        foreach (var variant in flat.ThemeDictionaries.Values.OfType<ResourceDictionary>())
        {
            conflicts += variant.Keys.Count(key => flat.ContainsKey(key) && WinsPerVariant(merged, key));
        }

        var owner = styles.Owner;
        for (var i = merged.Count - 1; i >= 0; i--)
        {
            resources.MergedDictionaries.RemoveAt(i);
        }

        resources.MergedDictionaries.Add(flat);
        Keep(styles, merged, owner);
        var themed = flat.ThemeDictionaries.Values.OfType<ResourceDictionary>().Sum(variant => variant.Count);
        return (copied, flat.Count, themed, conflicts);
    }

    /// <summary>Whether the last dictionary that has <paramref name="key"/> at all has it only per theme variant.</summary>
    private static bool WinsPerVariant(IReadOnlyList<IResourceProvider> merged, object key)
    {
        for (var i = merged.Count - 1; i >= 0; i--)
        {
            if (Dictionary(merged[i]) is not { } dictionary)
            {
                continue;
            }

            if (dictionary.ContainsKey(key))
            {
                return false;
            }

            if (dictionary.ThemeDictionaries.Values.OfType<ResourceDictionary>().Any(variant => variant.ContainsKey(key)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Copies <paramref name="provider"/>'s entries into <paramref name="flat"/>, raw, lowest precedence first: its own merged
    /// dictionaries, its theme dictionaries, its own entries. Returns the dictionaries copied.
    /// </summary>
    private static int Copy(IResourceProvider provider, ResourceDictionary flat)
    {
        var dictionary = Dictionary(provider)
            ?? throw new NotSupportedException($"A merged {provider.GetType().Name} that isn't a ResourceDictionary can't be flattened.");
        var copied = 1;
        foreach (var nested in dictionary.MergedDictionaries)
        {
            copied += Copy(nested, flat);
        }

        foreach (var (variant, themeProvider) in dictionary.ThemeDictionaries)
        {
            var source = Dictionary(themeProvider)
                ?? throw new NotSupportedException($"A theme dictionary {themeProvider.GetType().Name} that isn't a ResourceDictionary can't be flattened.");
            if (source.MergedDictionaries.Count > 0)
            {
                throw new NotSupportedException("A theme dictionary with merged dictionaries of its own isn't flattened.");
            }

            if (!flat.ThemeDictionaries.TryGetValue(variant, out var target))
            {
                target = new ResourceDictionary();
                flat.ThemeDictionaries.Add(variant, target);
            }

            Raw((ResourceDictionary)target, source);
        }

        Raw(flat, dictionary);
        return copied;
    }

    /// <summary>The entries as they're stored: the enumerator doesn't build a deferred one, and the flat dictionary keeps it deferred.</summary>
    private static void Raw(ResourceDictionary target, ResourceDictionary source)
    {
        foreach (var (key, value) in source)
        {
            target[key] = value;
        }
    }

    private static ResourceDictionary? Dictionary(IResourceProvider provider) => provider switch
    {
        ResourceInclude include => include.Loaded as ResourceDictionary,
        ResourceDictionary dictionary => dictionary,
        _ => null,
    };

    /// <summary>The includes stay owned by whatever owns the theme, now and when that changes: see the remarks.</summary>
    private static void Keep(Styles styles, IReadOnlyList<IResourceProvider> includes, IResourceHost? owner)
    {
        var current = owner;
        if (current is not null)
        {
            foreach (var include in includes)
            {
                include.AddOwner(current);
            }
        }

        styles.OwnerChanged += (_, _) =>
        {
            var next = styles.Owner;
            if (ReferenceEquals(next, current))
            {
                return;
            }

            foreach (var include in includes)
            {
                if (current is not null)
                {
                    include.RemoveOwner(current);
                }

                if (next is not null)
                {
                    include.AddOwner(next);
                }
            }

            current = next;
        };
    }
}
