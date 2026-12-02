using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avonic.Starter.Models;
using Avonic.Starter.Services;

namespace Avonic.Components.Tests.Starter;

/// <summary>The starter's theme: Avalonia's variant, Avonic's dark palette with it, and the primary colour on top of both.</summary>
public class ThemeServiceTests
{
    private static Color Brush(string key) =>
        ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

    [AvaloniaFact]
    public void Dark_Merges_The_Palette_And_Light_Takes_It_Out() => StarterStage.Run(theme =>
    {
        theme.Apply(ThemeMode.Dark, "blue");

        Assert.Equal(ThemeVariant.Dark, StarterStage.Requested);
        Assert.True(theme.IsDark);
        Assert.True(StarterStage.DarkPaletteMerged);
        // Ionic's dark background, through the brush every control reads.
        Assert.Equal(Color.Parse("#121212"), Brush("Avonic.BackgroundColorBrush"));

        theme.Apply(ThemeMode.Light, "blue");

        Assert.Equal(ThemeVariant.Light, StarterStage.Requested);
        Assert.False(theme.IsDark);
        Assert.False(StarterStage.DarkPaletteMerged);
        Assert.Equal(Colors.White, Brush("Avonic.BackgroundColorBrush"));
    });

    /// <summary>System leaves the variant to the platform, and the palette follows whatever it turns out to be.</summary>
    [AvaloniaFact]
    public void System_Follows_The_Actual_Variant() => StarterStage.Run(theme =>
    {
        theme.Apply(ThemeMode.System, "blue");

        Assert.Equal(ThemeVariant.Default, StarterStage.Requested);
        Assert.Equal(Application.Current!.ActualThemeVariant == ThemeVariant.Dark, StarterStage.DarkPaletteMerged);

        // Something else turning the app dark (here the variant set directly, as the system would through Default) brings the
        // palette and the dark primary with it.
        Application.Current.RequestedThemeVariant = ThemeVariant.Dark;

        Assert.True(StarterStage.DarkPaletteMerged);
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
}
