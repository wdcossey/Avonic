using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Avonic.Components.Tests;

/// <summary>
/// What Avalonia 12.1.4 does with a theme variant, which the design in docs/infra/color-system/README.md ("How it follows the
/// variant") rests on (#390): Avalonia's behaviour, not Avonic's, so that an upgrade that changes it is seen here.
/// </summary>
public class ThemeVariantFactsTests
{
    private const string Light = "#ff111111";
    private const string Dark = "#ffeeeeee";

    private static void Run(ThemeVariant app, Action test)
    {
        var application = Application.Current!;
        var requested = application.RequestedThemeVariant;
        var facts = new ResourceInclude(new Uri("avares://Avonic.Components.Tests/"))
        {
            Source = new Uri("avares://Avonic.Components.Tests/ThemeVariantFacts.axaml"),
        };
        application.RequestedThemeVariant = app;
        application.Resources.MergedDictionaries.Add(facts);
        try
        {
            test();
        }
        finally
        {
            application.Resources.MergedDictionaries.Remove(facts);
            application.RequestedThemeVariant = requested;
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static string? Read(IBrush? brush) => (brush as ISolidColorBrush)?.Color.ToUInt32().ToString("x8") is { } hex ? "#" + hex : null;

    /// <summary>What a border reads for <paramref name="key"/> in a light scope, and in a dark one.</summary>
    private static (string? InLight, string? InDark) InScopes(string key)
    {
        Border Reader() => new() { [!Border.BackgroundProperty] = new DynamicResourceExtension(key) };
        var (light, dark) = (Reader(), Reader());
        using var scene = new Scene(new StackPanel
        {
            Children =
            {
                new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = light },
                new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Dark, Child = dark },
            },
        });
        return (Read(light.Background), Read(dark.Background));
    }

    // The issue's question: one brush, shared by every reader, has one colour, that of the variant of the application it's in.
    [AvaloniaFact]
    public void A_Brush_Outside_The_Theme_Dictionaries_Follows_The_Application_Not_Its_Reader()
    {
        Run(ThemeVariant.Light, () => Assert.Equal((Light, Light), InScopes("Fact.BrushOutside")));
        Run(ThemeVariant.Dark, () => Assert.Equal((Dark, Dark), InScopes("Fact.BrushOutside")));
    }

    // A brush in a theme dictionary looks its colour up in that dictionary's variant, whatever the application's: so the light
    // values are the Default dictionary's, not outside them.
    [AvaloniaFact]
    public void A_Brush_In_Each_Theme_Dictionary_Follows_Its_Reader()
    {
        Run(ThemeVariant.Light, () => Assert.Equal((Light, Dark), InScopes("Fact.BrushInEach")));
        Run(ThemeVariant.Dark, () => Assert.Equal((Light, Dark), InScopes("Fact.BrushInEach")));
    }

    [AvaloniaFact]
    public void A_StaticResource_Outside_The_Theme_Dictionaries_Is_The_Default_Variants() =>
        Run(ThemeVariant.Dark, () => Assert.Equal((Light, Light), InScopes("Fact.BrushOutsideStatic")));

    // Why a template's part takes an alias from ResourceAlias, not a StaticResource in its Resources.
    [AvaloniaFact]
    public void A_StaticResource_Alias_In_A_Templates_Resources_Is_The_Default_Variants() => Run(ThemeVariant.Dark, () =>
    {
        var control = new ContentControl { Theme = (ControlTheme)Application.Current!.FindResource("Fact.Theme")! };
        using var scene = new Scene(control);
        var part = control.GetVisualDescendants().OfType<Border>().First();

        Assert.Equal(Dark, Read(part.BorderBrush));
        Assert.Equal(Light, Read((IBrush?)part.GetVisualDescendants().OfType<Decorator>().First().FindResource(ThemeVariant.Dark, "Fact.Alias")));
    });

    [AvaloniaFact]
    public void A_Popup_Is_The_Variant_Of_Its_Place() => Run(ThemeVariant.Light, () =>
    {
        var simple = new Avalonia.Themes.Simple.SimpleTheme();
        Application.Current!.Styles.Insert(0, simple);
        try
        {
            var child = new Border { [!Border.BackgroundProperty] = new DynamicResourceExtension("Fact.BrushInEach") };
            var popup = new Popup { Child = child };
            using var scene = new Scene(new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Dark, Child = new Panel { Children = { popup } } });
            popup.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Dark, Read(child.Background));
            popup.IsOpen = false;
        }
        finally
        {
            Application.Current.Styles.Remove(simple);
        }
    });
}
