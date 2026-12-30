using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using Avonic.Starter.Models;
using Avonic.Starter.Services;

namespace Avonic.Components.Tests.Starter;

/// <summary>The starter's theme: Avalonia's variant, Avonic's dark palette with it, and the primary colour on top of both.</summary>
public class ThemeServiceTests
{
    private static Color Brush(string key) =>
        ((ISolidColorBrush)Application.Current!.FindResource(Application.Current!.ActualThemeVariant, key)!).Color;

    [AvaloniaFact]
    public void Dark_Turns_The_Palette_On_And_Light_Turns_It_Off() => StarterStage.Run(theme =>
    {
        theme.Apply(ThemeMode.Dark, "blue");

        Assert.Equal(ThemeVariant.Dark, StarterStage.Requested);
        Assert.True(theme.IsDark);
        Assert.True(StarterStage.DarkPaletteOn);
        // Ionic's dark background, through the brush every control reads.
        Assert.Equal(Color.Parse("#121212"), Brush("Avonic.BackgroundColorBrush"));

        theme.Apply(ThemeMode.Light, "blue");

        Assert.Equal(ThemeVariant.Light, StarterStage.Requested);
        Assert.False(theme.IsDark);
        Assert.False(StarterStage.DarkPaletteOn);
        Assert.Equal(Colors.White, Brush("Avonic.BackgroundColorBrush"));
    });

    /// <summary>System leaves the variant to the platform, and the palette follows whatever it turns out to be.</summary>
    [AvaloniaFact]
    public void System_Follows_The_Actual_Variant() => StarterStage.Run(theme =>
    {
        theme.Apply(ThemeMode.System, "blue");

        Assert.Equal(ThemeVariant.Default, StarterStage.Requested);
        Assert.Equal(Application.Current!.ActualThemeVariant == ThemeVariant.Dark, StarterStage.DarkPaletteOn);

        // Something else turning the app dark (here the variant set directly, as the system would through Default) brings the
        // palette and the dark primary with it.
        Application.Current.RequestedThemeVariant = ThemeVariant.Dark;

        Assert.True(StarterStage.DarkPaletteOn);
        Assert.Equal(AccentPalette.Find("blue").Dark, Brush("Avonic.Color.PrimaryBrush"));
    });

    /// <summary>The primary goes to every brush of it, and wins over the dark palette's own primary.</summary>
    [AvaloniaFact]
    public void Primary_Follows_The_Swatch_On_Either_Palette() => StarterStage.Run(theme =>
    {
        var pink = AccentPalette.Find("pink");

        theme.Apply(ThemeMode.Light, "pink");

        Assert.Equal(pink.Light, Brush("Avonic.Color.PrimaryBrush"));
        Assert.Equal(Colors.White, Brush("Avonic.Color.PrimaryContrastBrush"));
        Assert.Equal(AccentPalette.Shade(pink.Light), Brush("Avonic.Color.PrimaryShadeBrush"));

        theme.Apply(ThemeMode.Dark, "pink");

        Assert.Equal(pink.Dark, Brush("Avonic.Color.PrimaryBrush"));
        Assert.Equal(Colors.Black, Brush("Avonic.Color.PrimaryContrastBrush"));
        Assert.Equal(AccentPalette.Tint(pink.Dark), Brush("Avonic.Color.PrimaryTintBrush"));
    });

    /// <summary>
    /// A change of resources goes through every control in the app, so a switch of colour makes one, with every key of it, and a
    /// switch of theme, or to what's there already, makes none: the variant changes instead (#399, #390).
    /// </summary>
    [AvaloniaFact]
    public void A_Switch_Changes_The_Resources_Once() => StarterStage.Run(theme =>
    {
        theme.Apply(ThemeMode.Light, "blue");

        Assert.Equal(0, StarterStage.ResourceChanges(() => theme.Apply(ThemeMode.Dark, "blue")));
        Assert.Equal(Color.Parse("#121212"), Brush("Avonic.BackgroundColorBrush"));
        Assert.Equal(0, StarterStage.ResourceChanges(() => theme.Apply(ThemeMode.Dark, "blue")));
        Assert.Equal(1, StarterStage.ResourceChanges(() => theme.Apply(ThemeMode.Dark, "pink")));
        // Both at once.
        Assert.Equal(1, StarterStage.ResourceChanges(() => theme.Apply(ThemeMode.Light, "green")));
        Assert.Equal(AccentPalette.Find("green").Light, Brush("Avonic.Color.PrimaryBrush"));
        Assert.Equal(Colors.White, Brush("Avonic.BackgroundColorBrush"));

        // The system's variant changing, as System leaves it to.
        Assert.Equal(0, StarterStage.ResourceChanges(() => Application.Current!.RequestedThemeVariant = ThemeVariant.Dark));
        Assert.Equal(AccentPalette.Find("green").Dark, Brush("Avonic.Color.PrimaryBrush"));
    });

    /// <summary>The dark palette's own brushes, which follow its colours, on a control that's shown while the theme changes.</summary>
    [AvaloniaFact]
    public void A_Shown_Control_Follows_The_Palettes_Own_Brushes() => StarterStage.Run(theme =>
    {
        theme.Apply(ThemeMode.Light, "blue");
        var toolbar = new Border { [!Border.BackgroundProperty] = new DynamicResourceExtension("Avonic.Toolbar.Md.BorderColorBrush") };
        using var scene = new Scene(toolbar);
        Color Shown() => ((ISolidColorBrush)toolbar.Background!).Color;
        var light = Shown();

        theme.Apply(ThemeMode.Dark, "blue");
        Assert.Equal(Color.Parse("#363636"), Shown());

        theme.Apply(ThemeMode.Light, "blue");
        Assert.Equal(light, Shown());
    });

    /// <summary>The colour is there for both variants at once, for a scope of the other one, and can be taken out and put back.</summary>
    [AvaloniaFact]
    public void The_Colour_Has_A_Value_For_Each_Variant_And_Can_Be_Taken_Out() => StarterStage.Run(theme =>
    {
        var app = Application.Current!;
        var pink = AccentPalette.Find("pink");
        Color Primary(ThemeVariant variant) => (Color)app.FindResource(variant, "Avonic.Color.Primary")!;
        theme.Apply(ThemeMode.Light, "pink");
        Assert.Equal((pink.Light, pink.Dark), (Primary(ThemeVariant.Light), Primary(ThemeVariant.Dark)));

        var merged = app.Resources.MergedDictionaries;
        var colors = Assert.Single(merged.OfType<ThemeColors>());
        merged.Remove(colors);
        var ionic = AccentPalette.Find("blue");
        Assert.Equal((ionic.Light, ionic.Dark), (Primary(ThemeVariant.Light), Primary(ThemeVariant.Dark)));

        merged.Add(colors);
        Assert.Equal((pink.Light, pink.Dark), (Primary(ThemeVariant.Light), Primary(ThemeVariant.Dark)));
    });
}
