using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Avonic.Components.Tests.Controls;
using Stage = Avonic.Components.Tests.Controls.AvonicPopoverTests.Stage;

namespace Avonic.Components.Tests;

/// <summary>
/// #390: Avonic follows Avalonia's theme variant, on the application, on a window and in a <see cref="ThemeVariantScope"/>, with
/// Ionic's dark palette, and what an app sets itself wins in either (docs/infra/color-system/README.md, "Dark palette").
/// </summary>
public class ThemeVariantTests
{
    private const string LightPrimary = "#0054e9";
    private const string DarkPrimary = "#4d8dff";
    private const string LightItem = "#ffffff";
    private const string DarkItem = "#1e1e1e";

    private static void WithTheme(Action<Application> test)
    {
        var app = Application.Current!;
        var requested = app.RequestedThemeVariant;
        try
        {
            InstalledTheme.Run(_ => test(app));
        }
        finally
        {
            app.RequestedThemeVariant = requested;
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static Border Reader(string key) => new() { [!Border.BackgroundProperty] = new DynamicResourceExtension(key) };

    private static ThemeVariantScope Scope(ThemeVariant variant, Control child) => new() { RequestedThemeVariant = variant, Child = child };

    private static void AssertColor(string expected, IBrush? brush) =>
        Assert.Equal(Color.Parse(expected), Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color);

    /// <summary>An item whose background changes at once: Avalonia's transitions run on real time.</summary>
    private static AvonicItem Item()
    {
        var item = new AvonicItem { Content = "Item" };
        item.TemplateApplied += (_, e) => e.NameScope.Find<Border>("PART_Native")!.Transitions = [];
        return item;
    }

    /// <summary>What the item draws: its native part's background.</summary>
    private static IBrush? Background(AvonicItem item)
    {
        Dispatcher.UIThread.RunJobs();
        return item.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Native").Background;
    }

    // ── Where the variant is asked for ───────────────────────────────────────────────────────

    [AvaloniaFact]
    public void The_Applications_Variant_Turns_The_Theme_Dark_And_Light_Again() => WithTheme(app =>
    {
        var primary = Reader("Avonic.Color.PrimaryBrush");
        var item = Item();
        using var scene = new Scene(new StackPanel { Children = { primary, item } });
        AssertColor(LightPrimary, primary.Background);
        AssertColor(LightItem, Background(item));

        app.RequestedThemeVariant = ThemeVariant.Dark;
        AssertColor(DarkItem, Background(item));
        AssertColor(DarkPrimary, primary.Background);
        Assert.Equal(Color.Parse(DarkPrimary), item.FindResource(item.ActualThemeVariant, "Avonic.Color.Primary"));

        app.RequestedThemeVariant = ThemeVariant.Light;
        AssertColor(LightItem, Background(item));
        AssertColor(LightPrimary, primary.Background);
    });

    [AvaloniaFact]
    public void One_Windows_Variant_Is_Its_Own() => WithTheme(_ =>
    {
        var item = Item();
        var other = Item();
        using var dark = new Scene(item);
        using var light = new Scene(other);

        dark.Window.RequestedThemeVariant = ThemeVariant.Dark;

        AssertColor(DarkItem, Background(item));
        AssertColor(LightItem, Background(other));
    });

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Scope_Is_Its_Own_Variant_Whatever_The_App_Is(bool appDark) => WithTheme(app =>
    {
        app.RequestedThemeVariant = appDark ? ThemeVariant.Dark : ThemeVariant.Light;
        var (outside, dark, light) = (Item(), Item(), Item());
        var (darkBrush, lightBrush) = (Reader("Avonic.Color.PrimaryBrush"), Reader("Avonic.Color.PrimaryBrush"));
        var changing = Scope(ThemeVariant.Dark, new StackPanel { Children = { dark, darkBrush } });
        using var scene = new Scene(new StackPanel
        {
            Children = { outside, changing, Scope(ThemeVariant.Light, new StackPanel { Children = { light, lightBrush } }) },
        });

        AssertColor(appDark ? DarkItem : LightItem, Background(outside));
        AssertColor(DarkItem, Background(dark));
        AssertColor(DarkPrimary, darkBrush.Background);
        AssertColor(LightItem, Background(light));
        AssertColor(LightPrimary, lightBrush.Background);

        changing.RequestedThemeVariant = ThemeVariant.Light;
        AssertColor(LightItem, Background(dark));
        AssertColor(LightPrimary, darkBrush.Background);
    });

    // A variant of an app's own that inherits dark is dark where it has no value of its own.
    [AvaloniaFact]
    public void A_Variant_That_Inherits_Dark_Is_Dark() => WithTheme(_ =>
    {
        var item = Item();
        using var scene = new Scene(Scope(new ThemeVariant("Midnight", ThemeVariant.Dark), item));

        AssertColor(DarkItem, Background(item));
    });

    // ── What an app sets itself ──────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void An_Apps_Key_Wins_Over_Both_Variants() => WithTheme(app =>
    {
        app.Resources["Avonic.Color.Primary"] = Colors.Lime;
        app.Resources["Avonic.ItemBackgroundBrush"] = Brushes.Red;
        try
        {
            var (light, dark) = (Reader("Avonic.Color.PrimaryBrush"), Reader("Avonic.Color.PrimaryBrush"));
            var item = Item();
            using var scene = new Scene(new StackPanel { Children = { light, Scope(ThemeVariant.Dark, new StackPanel { Children = { dark, item } }) } });

            Assert.Equal(Colors.Lime, ((ISolidColorBrush)light.Background!).Color);
            Assert.Equal(Colors.Lime, ((ISolidColorBrush)dark.Background!).Color);
            Assert.Same(Brushes.Red, Background(item));
        }
        finally
        {
            app.Resources.Remove("Avonic.Color.Primary");
            app.Resources.Remove("Avonic.ItemBackgroundBrush");
        }
    });

    // Avalonia's own way to a colour per variant: the theme's brushes follow the app's value for their own variant.
    [AvaloniaFact]
    public void An_Apps_Key_For_One_Variant_Wins_In_That_One() => WithTheme(app =>
    {
        var own = new ResourceDictionary
        {
            ThemeDictionaries = { [ThemeVariant.Dark] = new ResourceDictionary { ["Avonic.Color.Primary"] = Colors.Lime } },
        };
        app.Resources.MergedDictionaries.Add(own);
        try
        {
            var (light, dark) = (Reader("Avonic.Color.PrimaryBrush"), Reader("Avonic.Color.PrimaryBrush"));
            using var scene = new Scene(new StackPanel { Children = { light, Scope(ThemeVariant.Dark, dark) } });

            AssertColor(LightPrimary, light.Background);
            Assert.Equal(Colors.Lime, ((ISolidColorBrush)dark.Background!).Color);
        }
        finally
        {
            app.Resources.MergedDictionaries.Remove(own);
        }
    });

    // ── ColorPalette ─────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void A_Named_Colour_Follows_The_Variant_While_Shown() => WithTheme(app =>
    {
        var own = new ResourceDictionary
        {
            ThemeDictionaries =
            {
                [ThemeVariant.Default] = Four("Sea", "#101010", "#202020", "#303030", "#404040"),
                [ThemeVariant.Dark] = Four("Sea", "#a0a0a0", "#b0b0b0", "#c0c0c0", "#d0d0d0"),
            },
        };
        app.Resources.MergedDictionaries.Add(own);
        try
        {
            var (danger, sea) = (new Border(), new Border());
            ColorPalette.SetColor(danger, "danger");
            ColorPalette.SetColor(sea, "sea");
            var scope = Scope(ThemeVariant.Light, new StackPanel { Children = { danger, sea } });
            using var scene = new Scene(scope);

            void AssertLight()
            {
                AssertPalette(danger, "#c5000f", "#ffffff", "#ad000d", "#cb1a27");
                AssertPalette(sea, "#101010", "#202020", "#303030", "#404040");
            }

            AssertLight();
            scope.RequestedThemeVariant = ThemeVariant.Dark;
            AssertPalette(danger, "#f24c58", "#000000", "#d5434d", "#f35e69");
            AssertPalette(sea, "#a0a0a0", "#b0b0b0", "#c0c0c0", "#d0d0d0");
            scope.RequestedThemeVariant = ThemeVariant.Light;
            AssertLight();
        }
        finally
        {
            app.Resources.MergedDictionaries.Remove(own);
        }
    });

    private static ResourceDictionary Four(string name, string @base, string contrast, string shade, string tint) => new()
    {
        [$"Avonic.Color.{name}"] = Color.Parse(@base),
        [$"Avonic.Color.{name}Contrast"] = Color.Parse(contrast),
        [$"Avonic.Color.{name}Shade"] = Color.Parse(shade),
        [$"Avonic.Color.{name}Tint"] = Color.Parse(tint),
    };

    private static void AssertPalette(StyledElement element, string @base, string contrast, string shade, string tint)
    {
        AssertColor(@base, ColorPalette.GetBase(element));
        AssertColor(contrast, ColorPalette.GetContrast(element));
        AssertColor(shade, ColorPalette.GetShade(element));
        AssertColor(tint, ColorPalette.GetTint(element));
        Assert.Equal(Color.Parse(@base), ColorPalette.GetBaseColor(element));
        Assert.Equal(Color.Parse(contrast), ColorPalette.GetContrastColor(element));
    }

    // ── What's shown outside the scope it's from ─────────────────────────────────────────────

    // An overlay in a page moves to the overlay host while it's presented, outside the page's scope, and stays its variant, as an
    // Avalonia Popup does, also when it changes while it's open.
    [AvaloniaFact]
    public void An_Overlay_In_A_Dark_Scope_Is_Dark_While_Presented()
    {
        using var stage = new Stage();
        var item = Item();
        var popover = new AvonicPopover { Content = item };
        var scope = Scope(ThemeVariant.Dark, new Panel { Children = { popover } });
        stage.Page.Children.Add(scope);
        Stage.Settle();
        var variants = new List<ThemeVariant?>();
        popover.ActualThemeVariantChanged += (_, _) => variants.Add(popover.ActualThemeVariant);

        popover.IsOpen = true;
        stage.After(600);
        stage.Render();
        Assert.IsType<OverlayHost>(popover.Parent);
        Assert.Equal(ThemeVariant.Dark, popover.ActualThemeVariant);
        AssertColor(DarkItem, Background(item));
        // Never another variant on the way, which would run the theme's transitions.
        Assert.Empty(variants);

        scope.RequestedThemeVariant = ThemeVariant.Light;
        AssertColor(LightItem, Background(item));
        scope.RequestedThemeVariant = ThemeVariant.Dark;
        variants.Clear();

        popover.IsOpen = false;
        stage.After(600);
        Assert.IsType<Panel>(popover.Parent);
        Assert.Empty(variants);
        Assert.False(popover.IsSet(ThemeVariantScope.ActualThemeVariantProperty));
    }

    // One presented from code has no place in a page: it's the window's, as one appended to ion-app is the app's.
    [AvaloniaFact]
    public async Task An_Overlay_From_Code_Is_The_Windows_Variant()
    {
        using var stage = new Stage();
        stage.Window.RequestedThemeVariant = ThemeVariant.Dark;
        var alert = new AvonicAlert { Header = "Header" };

        var present = alert.Present(stage.Window);
        stage.After(600);
        await present;

        Assert.Equal(ThemeVariant.Dark, alert.ActualThemeVariant);
    }

    [AvaloniaFact]
    public async Task An_Overlay_From_Code_Follows_An_App_In_A_Scope()
    {
        using var stage = new Stage();
        var scope = Scope(ThemeVariant.Dark, new AvonicApp { Content = new Panel() });
        stage.Window.Content = scope;
        Stage.Settle();
        var alert = new AvonicAlert { Header = "Header" };

        var present = alert.Present(stage.Window);
        stage.After(600);
        await present;

        Assert.Equal(ThemeVariant.Dark, alert.ActualThemeVariant);
        scope.RequestedThemeVariant = ThemeVariant.Light;
        Assert.Equal(ThemeVariant.Light, alert.ActualThemeVariant);
    }

    [AvaloniaTheory]
    [InlineData(SelectInterface.Alert)]
    [InlineData(SelectInterface.ActionSheet)]
    [InlineData(SelectInterface.Popover)]
    [InlineData(SelectInterface.Modal)]
    public void A_Selects_Interface_Is_The_Selects_Variant(SelectInterface @interface)
    {
        using var stage = new Stage();
        var select = AvonicSelectCaptureTests.Select("s", s => { s.Interface = @interface; s.Value = "banana"; });
        var scope = Scope(ThemeVariant.Dark, new Border { Width = 390, Child = select });
        stage.Page.Children.Add(scope);
        Stage.Settle();

        stage.Click(select.TranslatePoint(new Point(select.Bounds.Width / 2, select.Bounds.Height / 2), stage.Window)!.Value);
        stage.After(600);
        stage.Render();
        var overlay = select.Overlay!;
        Assert.Equal(ThemeVariant.Dark, overlay.ActualThemeVariant);

        scope.RequestedThemeVariant = ThemeVariant.Light;
        Assert.Equal(ThemeVariant.Light, overlay.ActualThemeVariant);

        // And follows it no longer once it has gone, so that the select doesn't hold every interface it opened.
        _ = overlay.Dismiss();
        stage.After(600);
        Assert.Null(select.Overlay);
        Assert.False(overlay.IsSet(ThemeVariantScope.ActualThemeVariantProperty));
    }

    // A page that goes while its overlay is open has no variant any more: the overlay keeps the one it had until it's away.
    [AvaloniaFact]
    public void An_Open_Overlay_Stays_Dark_As_Its_Page_Is_Removed()
    {
        using var stage = new Stage();
        stage.Window.RequestedThemeVariant = ThemeVariant.Dark;
        var item = Item();
        var popover = new AvonicPopover { Content = item };
        var page = new Panel { Children = { popover } };
        stage.Page.Children.Add(page);
        Stage.Settle();
        popover.IsOpen = true;
        stage.After(600);
        AssertColor(DarkItem, Background(item));
        var variants = new List<ThemeVariant?>();
        popover.ActualThemeVariantChanged += (_, _) => variants.Add(popover.ActualThemeVariant);

        stage.Page.Children.Remove(page);

        Assert.IsType<OverlayHost>(popover.Parent);
        Assert.Empty(variants);
        AssertColor(DarkItem, Background(item));
    }

    [AvaloniaFact]
    public void A_Selects_Interface_Stays_Dark_As_The_Select_Is_Removed()
    {
        using var stage = new Stage();
        stage.Window.RequestedThemeVariant = ThemeVariant.Dark;
        var select = AvonicSelectCaptureTests.Select("s", s => { s.Interface = SelectInterface.Alert; s.Value = "banana"; });
        var page = new Border { Width = 390, Child = select };
        stage.Page.Children.Add(page);
        Stage.Settle();
        stage.Click(select.TranslatePoint(new Point(select.Bounds.Width / 2, select.Bounds.Height / 2), stage.Window)!.Value);
        stage.After(600);
        var overlay = select.Overlay!;
        Assert.Equal(ThemeVariant.Dark, overlay.ActualThemeVariant);

        stage.Page.Children.Remove(page);

        Assert.IsType<OverlayHost>(overlay.Parent);
        Assert.Equal(ThemeVariant.Dark, overlay.ActualThemeVariant);
    }

    [AvaloniaFact]
    public async Task An_Overlay_Stays_Dark_As_The_App_Is_Replaced()
    {
        using var stage = new Stage();
        stage.Window.RequestedThemeVariant = ThemeVariant.Dark;
        stage.Window.Content = new AvonicApp { Content = new Panel() };
        Stage.Settle();
        var alert = new AvonicAlert { Header = "Header" };
        var present = alert.Present(stage.Window);
        stage.After(600);
        await present;
        var variants = new List<ThemeVariant?>();
        alert.ActualThemeVariantChanged += (_, _) => variants.Add(alert.ActualThemeVariant);

        stage.Window.Content = new AvonicApp { Content = new Panel() };
        Stage.Settle();

        Assert.Empty(variants);
        Assert.Equal(ThemeVariant.Dark, alert.ActualThemeVariant);
    }

    // The checked option's rule, .item-radio-checked, is a dictionary of the theme's brushes copied into the item.
    [AvaloniaTheory]
    [InlineData(false, "Avonic.Item.Background")]
    [InlineData(true, "Avonic.Item.Color")]
    public void A_Checked_Options_Rule_Follows_The_Variant(bool multiple, string key)
    {
        using var stage = new Stage();
        var content = new AvonicSelectPopover
        {
            Multiple = multiple,
            Options = [new SelectOverlayOption { Text = "A", Value = "a", Checked = true }, new SelectOverlayOption { Text = "B", Value = "b" }],
        };
        var scope = Scope(ThemeVariant.Dark, content);
        stage.Page.Children.Add(scope);
        Stage.Settle();
        var row = content.OptionList.Rows[0].Item;
        ISolidColorBrush Rule() => Assert.IsAssignableFrom<ISolidColorBrush>(row.FindResource(row.ActualThemeVariant, key));

        AssertColor(DarkPrimary, Rule());
        scope.RequestedThemeVariant = ThemeVariant.Light;
        AssertColor(LightPrimary, Rule());
        // The unchecked one has no rule still.
        Assert.False(content.OptionList.Rows[1].Item.FindResource(ThemeVariant.Light, key) is ISolidColorBrush);
    }

    // ── A template's aliases ─────────────────────────────────────────────────────────────────

    // The calendar's previous and next buttons, step 350, and the default buttons, primary: aliases in the datetime's template.
    [AvaloniaFact]
    public void The_Datetimes_Buttons_Follow_The_Variant()
    {
        using var stage = new Stage();
        var datetime = new AvonicDatetime { Value = "2023-06-15T13:47:00", ShowDefaultButtons = true };
        var scope = Scope(ThemeVariant.Dark, datetime);
        stage.Page.Children.Add(scope);
        Stage.Settle();
        IBrush? Color(string part)
        {
            var button = datetime.GetVisualDescendants().OfType<AvonicButton>().First(b => b.Name == part);
            return button.FindResource(button.ActualThemeVariant, "Avonic.Button.Color") as IBrush;
        }

        AssertColor("#acacac", Color("PART_NextButton"));
        AssertColor(DarkPrimary, Color("PART_ConfirmButton"));
        scope.RequestedThemeVariant = ThemeVariant.Light;
        AssertColor("#595959", Color("PART_NextButton"));
        AssertColor(LightPrimary, Color("PART_ConfirmButton"));
    }

    [AvaloniaFact]
    public void An_Alias_Follows_Its_Key_And_Goes_With_It()
    {
        var element = new Border();
        ResourceAlias.SetKeys(element, "Test.Alias=Test.Source");
        var parent = new Border { Child = element };
        using var scene = new Scene(parent);
        Assert.False(element.Resources.ContainsKey("Test.Alias"));

        parent.Resources["Test.Source"] = Brushes.Red;
        Assert.Same(Brushes.Red, element.Resources["Test.Alias"]);
        parent.Resources["Test.Source"] = Brushes.Blue;
        Assert.Same(Brushes.Blue, element.Resources["Test.Alias"]);
        parent.Resources.Remove("Test.Source");
        Assert.False(element.Resources.ContainsKey("Test.Alias"));

        parent.Resources["Test.Source"] = Brushes.Red;
        ResourceAlias.SetKeys(element, "Test.Other=Test.Source");
        Assert.False(element.Resources.ContainsKey("Test.Alias"));
        Assert.Same(Brushes.Red, element.Resources["Test.Other"]);
        ResourceAlias.SetKeys(element, null);
        parent.Resources["Test.Source"] = Brushes.Blue;
        Assert.False(element.Resources.ContainsKey("Test.Other"));
    }

    [AvaloniaTheory]
    [InlineData("Test.Alias")]
    [InlineData("=Test.Source")]
    [InlineData("Test.Alias=")]
    [InlineData("Test.Alias=Test.Alias")]
    public void An_Alias_That_Isnt_Two_Keys_Throws(string keys) =>
        Assert.Throws<ArgumentException>(() => ResourceAlias.SetKeys(new Border(), keys));
}
