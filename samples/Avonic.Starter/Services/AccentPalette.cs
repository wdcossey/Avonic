using Avalonia.Controls;
using Avalonia.Media;

namespace Avonic.Starter.Services;

/// <summary>A primary colour the settings page offers, with the base it has on the light palette and on the dark one.</summary>
/// <param name="Key">What <see cref="Models.AppSettings.PrimaryColor"/> saves.</param>
/// <param name="Name">What the page calls it.</param>
/// <param name="Light">The base on the light palette.</param>
/// <param name="Dark">The base on the dark palette: lighter, as Ionic's dark palette is, so it reads on a dark background.</param>
public sealed record Swatch(string Key, string Name, Color Light, Color Dark)
{
    /// <summary>
    /// The colour's name for a control's <c>Color</c>, <c>swatch-indigo</c>: <see cref="AccentPalette.Apply"/> defines its keys, so
    /// that <c>Color="swatch-indigo"</c> works as <c>Color="primary"</c> does.
    /// </summary>
    public string ColorName => "swatch-" + Key;
}

/// <summary>
/// The primary colours the settings page offers, and what it takes to make one the app's primary: Avonic's four keys for it,
/// <c>Avonic.Color.Primary</c> and its contrast, shade and tint, in a dictionary <see cref="ThemeColors"/> puts in the application's resources. Every
/// brush the theme has for primary follows those keys, so every control that's primary by default (a toggle, a checkbox, the selected tab, a segment's
/// indicator, a progress bar, a fab) changes with them. See https://github.com/wdcossey/Avonic/blob/main/docs/infra/color-system/README.md, "Restyling an app".
/// </summary>
public static class AccentPalette
{
    public const string DefaultKey = "blue";

    /// <summary>
    /// Ionic's own primary first, then a few others. Each base on the light palette is dark enough for white text, and on the dark
    /// palette light enough for black, as Ionic's own primary is.
    /// </summary>
    public static IReadOnlyList<Swatch> Swatches { get; } =
    [
        new("blue", "Blue", Color.Parse("#0054E9"), Color.Parse("#4D8DFF")),
        new("indigo", "Indigo", Color.Parse("#3F51B5"), Color.Parse("#8C9EFF")),
        new("purple", "Purple", Color.Parse("#7B1FA2"), Color.Parse("#CE93D8")),
        new("pink", "Pink", Color.Parse("#C2185B"), Color.Parse("#F48FB1")),
        new("red", "Red", Color.Parse("#C62828"), Color.Parse("#EF9A9A")),
        new("orange", "Orange", Color.Parse("#BF360C"), Color.Parse("#FFAB91")),
        new("green", "Green", Color.Parse("#2E7D32"), Color.Parse("#81C784")),
        new("teal", "Teal", Color.Parse("#00796B"), Color.Parse("#4DB6AC")),
    ];

    /// <summary>The swatch with that key, or Ionic's blue for a key that isn't one, such as one an older version saved.</summary>
    public static Swatch Find(string? key) => Swatches.FirstOrDefault(s => s.Key == key) ?? Swatches[0];

    /// <summary>
    /// Makes <paramref name="primary"/> the primary colour, on the palette <paramref name="dark"/> says, and defines every swatch as a
    /// colour of its own (<see cref="Swatch.ColorName"/>) on that palette, for the page's swatches to show themselves.
    /// </summary>
    public static void Apply(IResourceDictionary resources, Swatch primary, bool dark)
    {
        SetColor(resources, "Primary", dark ? primary.Dark : primary.Light);
        foreach (var swatch in Swatches)
        {
            SetColor(resources, "Swatch" + char.ToUpperInvariant(swatch.Key[0]) + swatch.Key[1..], dark ? swatch.Dark : swatch.Light);
        }
    }

    /// <summary>
    /// A colour's four keys, as Ionic's color generator makes them: the base; its contrast, black or white, whichever reads better
    /// on it; its shade, 12% towards black; its tint, 10% towards white.
    /// </summary>
    private static void SetColor(IResourceDictionary resources, string name, Color color)
    {
        resources[$"Avonic.Color.{name}"] = color;
        resources[$"Avonic.Color.{name}Contrast"] = Contrast(color);
        resources[$"Avonic.Color.{name}Shade"] = Shade(color);
        resources[$"Avonic.Color.{name}Tint"] = Tint(color);
    }

    /// <summary>Ionic's color generator: mixed with black at 12%.</summary>
    public static Color Shade(Color color) => Mix(color, Colors.Black, 0.12);

    /// <summary>Ionic's color generator: mixed with white at 10%.</summary>
    public static Color Tint(Color color) => Mix(color, Colors.White, 0.10);

    /// <summary>Black or white, whichever has the higher WCAG contrast ratio with <paramref name="color"/>.</summary>
    public static Color Contrast(Color color)
    {
        var luminance = RelativeLuminance(color);
        var withBlack = (luminance + 0.05) / 0.05;
        var withWhite = 1.05 / (luminance + 0.05);
        return withBlack >= withWhite ? Colors.Black : Colors.White;
    }

    private static Color Mix(Color color, Color with, double weight)
    {
        byte Channel(byte from, byte to) => (byte)Math.Round(from + (to - from) * weight, MidpointRounding.AwayFromZero);
        return Color.FromRgb(Channel(color.R, with.R), Channel(color.G, with.G), Channel(color.B, with.B));
    }

    private static double RelativeLuminance(Color color)
    {
        static double Linear(byte channel)
        {
            var c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }
}
