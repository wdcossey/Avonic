using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avonic.Starter.Services;

namespace Avonic.Components.Tests.Starter;

/// <summary>The starter's primary colours: made as Ionic's color generator makes a colour, checked against Ionic's own palettes.</summary>
public class AccentPaletteTests
{
    public static TheoryData<string, string> IonicColors()
    {
        var data = new TheoryData<string, string>();
        foreach (var palette in new[] { "Colors.axaml", "Palettes/Dark.axaml" })
        {
            foreach (var name in new[] { "Primary", "Secondary", "Tertiary", "Success", "Warning", "Danger" })
            {
                data.Add(palette, name);
            }
        }

        return data;
    }

    /// <summary>
    /// Ionic's six main colours, light and dark, are what the generator makes of their bases: the shade, the tint and the contrast.
    /// So a swatch made the same way sits in the app as Ionic's own primary does.
    /// </summary>
    [AvaloniaTheory]
    [MemberData(nameof(IonicColors))]
    public void Generator_Matches_Ionics_Palette(string palette, string name)
    {
        var tokens = (IResourceProvider)new ResourceInclude(new Uri("avares://Avonic.Themes/"))
        {
            Source = new Uri($"avares://Avonic.Themes/Tokens/{palette}"),
        }.Loaded;
        Color Read(string key) => tokens.TryGetResource($"Avonic.Color.{name}{key}", null, out var value) ? (Color)value! : throw new KeyNotFoundException(key);

        var color = Read("");

        Assert.Equal(Read("Shade"), AccentPalette.Shade(color));
        Assert.Equal(Read("Tint"), AccentPalette.Tint(color));
        Assert.Equal(Read("Contrast"), AccentPalette.Contrast(color));
    }

    [AvaloniaFact]
    public void Ionics_Blue_Is_The_First_And_The_Default()
    {
        var blue = AccentPalette.Swatches[0];

        Assert.Equal(AccentPalette.DefaultKey, blue.Key);
        Assert.Equal(Color.Parse("#0054E9"), blue.Light);
        Assert.Equal(Color.Parse("#4D8DFF"), blue.Dark);
        Assert.Same(blue, AccentPalette.Find("no-such-colour"));
        Assert.Same(blue, AccentPalette.Find(null));
    }

    /// <summary>Every swatch reads as Ionic's primary does: white text on its light base, black on its dark one.</summary>
    [AvaloniaFact]
    public void Every_Swatch_Takes_White_Text_On_Light_And_Black_On_Dark()
    {
        Assert.All(AccentPalette.Swatches, swatch =>
        {
            Assert.Equal(Colors.White, AccentPalette.Contrast(swatch.Light));
            Assert.Equal(Colors.Black, AccentPalette.Contrast(swatch.Dark));
        });
        Assert.Equal(AccentPalette.Swatches.Count, AccentPalette.Swatches.Select(s => s.Key).Distinct().Count());
    }

    /// <summary>A swatch defines the four keys of the primary, and of a colour of its own by its name, on the palette asked for.</summary>
    [AvaloniaFact]
    public void Apply_Sets_The_Primary_And_Each_Swatch()
    {
        var resources = new ResourceDictionary();
        var teal = AccentPalette.Find("teal");

        AccentPalette.Apply(resources, teal, dark: false);

        Assert.Equal(teal.Light, resources["Avonic.Color.Primary"]);
        Assert.Equal(Colors.White, resources["Avonic.Color.PrimaryContrast"]);
        Assert.Equal(AccentPalette.Shade(teal.Light), resources["Avonic.Color.PrimaryShade"]);
        Assert.Equal(AccentPalette.Tint(teal.Light), resources["Avonic.Color.PrimaryTint"]);
        Assert.Equal("swatch-teal", teal.ColorName);
        Assert.Equal(teal.Light, resources["Avonic.Color.SwatchTeal"]);

        AccentPalette.Apply(resources, teal, dark: true);

        Assert.Equal(teal.Dark, resources["Avonic.Color.Primary"]);
        Assert.Equal(Colors.Black, resources["Avonic.Color.PrimaryContrast"]);
        Assert.Equal(AccentPalette.Find("pink").Dark, resources["Avonic.Color.SwatchPink"]);
    }
}
