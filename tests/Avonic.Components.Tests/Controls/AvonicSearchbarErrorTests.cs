using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Themes;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// The searchbar's look for a binding's validation error (#454), an extension, as Ionic's has none: E01 to E12 in "The look of a
/// validation error" in docs/components/ion-searchbar/PLAN.md. What the error does besides is in <c>ValueControlValidationTests</c>.
/// </summary>
public class AvonicSearchbarErrorTests
{
    // ── Fixtures ─────────────────────────────────────────────────────────────────────────────

    private static readonly Color Danger = Color.Parse("#C5000F");
    private static readonly Color DangerInDark = Color.Parse("#F24C58");
    private static readonly Color Primary = Color.Parse("#0054E9");

    /// <summary>A model that takes the text and calls a <c>#</c> in it wrong.</summary>
    private sealed class Model : INotifyDataErrorInfo
    {
        public string? Text
        {
            get;
            set
            {
                field = value;
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Text)));
            }
        }

        public bool HasErrors => Text?.Contains('#', StringComparison.Ordinal) is true;

        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public IEnumerable GetErrors(string? propertyName) => HasErrors ? new[] { "Letters and digits only" } : [];
    }

    private static AvonicSearchbar Bound(string text)
    {
        // A binding holds its source weakly, so the control holds it.
        var model = new Model { Text = text };
        var searchbar = new AvonicSearchbar { Tag = model };
        searchbar.Bind(AvonicSearchbar.ValueProperty, new Binding(nameof(Model.Text)) { Source = model });
        return searchbar;
    }

    private static AvonicSearchbar WithError(AvonicSearchbar searchbar)
    {
        DataValidationErrors.SetErrors(searchbar, ["Not that"]);
        return searchbar;
    }

    private static T Part<T>(AvonicSearchbar searchbar, string name)
        where T : Control =>
        searchbar.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    private static Border Ring(AvonicSearchbar searchbar) => Part<Border>(searchbar, "PART_Error");

    private static AvonicIcon Icon(AvonicSearchbar searchbar) => Part<AvonicIcon>(searchbar, "PART_ErrorIcon");

    private static Border Clear(AvonicSearchbar searchbar) => Part<Border>(searchbar, "PART_ClearButton");

    private static TextBox Native(AvonicSearchbar searchbar) => Part<TextBox>(searchbar, "PART_NativeInput");

    /// <summary>Where it's drawn in the window, as a mirrored host mirrors a transform to itself.</summary>
    private static Rect OnScreen(Visual visual)
    {
        var window = TopLevel.GetTopLevel(visual)!;
        return new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    /// <summary>A searchbar in a white window, 390 wide: its box is 374 by 42 at 8, 8.</summary>
    private static Scene Show(params Control[] children)
    {
        var page = new StackPanel { [TextElement.FontSizeProperty] = 16.0 };
        page.Bind(TextElement.FontFamilyProperty, page.GetResourceObservable("Avonic.FontFamily"));
        page.Children.AddRange(children);
        var scene = new Scene(page);
        scene.Window.Background = Brushes.White;
        Settle();
        return scene;
    }

    private static WriteableBitmap Frame(Scene scene)
    {
        Settle();
        return scene.Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("no frame");
    }

    private static void MergeDark(AvonicTheme theme) =>
        theme.Resources.MergedDictionaries.Add(new ResourceInclude(new Uri("avares://Avonic.Themes/"))
        {
            Source = new Uri("avares://Avonic.Themes/Tokens/Palettes/Dark.axaml"),
        });

    // ── What shows, and when ─────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void E01_A_Bindings_Error_Shows_The_Ring_And_The_Icon_And_They_Go_With_It() => InstalledTheme.Run(_ =>
    {
        var searchbar = Bound("Zurich");
        using var scene = Show(searchbar, new Border { Height = 20 });
        Assert.False(Ring(searchbar).IsVisible);
        Assert.False(Icon(searchbar).IsVisible);
        using var before = Frame(scene);

        searchbar.SetCurrentValue(AvonicSearchbar.ValueProperty, "Zurich#");
        Settle();
        Assert.True(Ring(searchbar).IsVisible);
        Assert.True(Icon(searchbar).IsVisible);
        Assert.Equal("alert-circle-sharp", Icon(searchbar).Icon);
        Assert.Equal(Danger, ColorOf(Icon(searchbar).Foreground));

        // 2 px of red inside each edge of the box, 8 to 382 across and 8 to 50 down, and the box's white in it.
        using var frame = Frame(scene);
        foreach (var (x, y) in new[] { (200, 8), (200, 9), (200, 48), (200, 49), (8, 29), (9, 29), (380, 29), (381, 29) })
        {
            Assert.Equal(Danger, Frames.PixelAt(frame, x, y));
        }

        foreach (var (x, y) in new[] { (200, 10), (200, 47), (10, 29), (379, 29) })
        {
            Assert.Equal(Colors.White, Frames.PixelAt(frame, x, y));
        }

        // The disc of the icon, beside its "!".
        Assert.Equal(Danger, Frames.PixelAt(frame, 334, 29));

        searchbar.SetCurrentValue(AvonicSearchbar.ValueProperty, "Zurich");
        using var after = Frame(scene);
        Frames.AssertSameFrame(before, after);
    });

    [AvaloniaFact]
    public void E02_Nothing_Moves_When_The_Error_Comes() => InstalledTheme.Run(_ =>
    {
        var alone = new AvonicSearchbar { Value = "Zurich" };
        var inToolbar = new AvonicSearchbar { Value = "Zurich" };
        var toolbar = new AvonicToolbar { Content = inToolbar };
        using var scene = Show(alone, toolbar);
        List<Rect> Boxes() =>
        [
            .. new Visual[] { alone, toolbar, inToolbar }.Select(OnScreen),
            .. new[] { alone, inToolbar }.SelectMany(searchbar => new Visual[]
            {
                Native(searchbar), Clear(searchbar), Part<AvonicIcon>(searchbar, "PART_SearchIcon"), Part<ScrollViewer>(searchbar, "PART_ScrollViewer"),
            }).Select(OnScreen),
        ];
        var before = Boxes();
        Assert.Equal(58, alone.Bounds.Height, 0.6);

        WithError(alone);
        WithError(inToolbar);
        Settle();
        Assert.True(Ring(alone).IsVisible && Ring(inToolbar).IsVisible);
        Assert.Equal(before, Boxes());
        Assert.Equal(OnScreen(Native(alone)), OnScreen(Ring(alone)));
        Assert.Equal(OnScreen(Native(inToolbar)), OnScreen(Ring(inToolbar)));
    });

    /// <summary>Ionic's searchbar reads neither class, so markup copied from Ionic looks the same here.</summary>
    [AvaloniaFact]
    public void E03_Ionics_Classes_Dont_Turn_It_On() => InstalledTheme.Run(_ =>
    {
        var searchbar = new AvonicSearchbar { Value = "Zurich" };
        using var scene = Show(searchbar);
        using var before = Frame(scene);
        searchbar.Classes.AddRange(["ion-touched", "ion-invalid"]);
        using var after = Frame(scene);
        Frames.AssertSameFrame(before, after);
    });

    // ── Where the icon is ────────────────────────────────────────────────────────────────────

    /// <summary>Beside the clear button while that shows, and in its place, on its centre, while it doesn't.</summary>
    [AvaloniaTheory]
    [InlineData(SearchbarShowClearButton.Always, "Zurich", false, true)]
    [InlineData(SearchbarShowClearButton.Always, "", false, false)]
    [InlineData(SearchbarShowClearButton.Always, "", true, false)]
    [InlineData(SearchbarShowClearButton.Never, "Zurich", false, false)]
    [InlineData(SearchbarShowClearButton.Never, "Zurich", true, false)]
    [InlineData(SearchbarShowClearButton.Focus, "Zurich", false, false)]
    [InlineData(SearchbarShowClearButton.Focus, "Zurich", true, true)]
    [InlineData(SearchbarShowClearButton.Focus, "", true, false)]
    public void E04_The_Icon_Is_Beside_The_Clear_Button_Or_In_Its_Place(SearchbarShowClearButton show, string value, bool focus, bool beside) =>
        InstalledTheme.Run(_ =>
        {
            var searchbar = WithError(new AvonicSearchbar { ShowClearButton = show, Value = value });
            using var scene = Show(searchbar);
            if (focus)
            {
                searchbar.SetFocus();
                Settle();
            }

            Assert.Equal(beside, Clear(searchbar).IsVisible);
            Assert.Equal(new Rect(beside ? 329 : 348, 19, 20, 20), OnScreen(Icon(searchbar)));
            if (beside)
            {
                Assert.Equal(new Rect(347, 8, 22, 42), OnScreen(Clear(searchbar)));
            }
        });

    [AvaloniaFact]
    public void E05_Right_To_Left_Mirrors_It() => InstalledTheme.Run(_ =>
    {
        var typed = WithError(new AvonicSearchbar { Value = "RTL", FlowDirection = FlowDirection.RightToLeft });
        var empty = WithError(new AvonicSearchbar { FlowDirection = FlowDirection.RightToLeft });
        using var scene = Show(typed, empty);
        Assert.Equal(new Rect(21, 8, 22, 42), OnScreen(Clear(typed)));
        Assert.Equal(new Rect(41, 19, 20, 20), OnScreen(Icon(typed)));
        Assert.Equal(new Rect(22, 58 + 19, 20, 20), OnScreen(Icon(empty)));
        Assert.Equal(OnScreen(Native(typed)), OnScreen(Ring(typed)));
    });

    /// <summary>The cancel button is at the other end, inside the ring, and changes nothing of the icon's.</summary>
    [AvaloniaTheory]
    [InlineData(SearchbarShowCancelButton.Never, true, false)]
    [InlineData(SearchbarShowCancelButton.Focus, false, false)]
    [InlineData(SearchbarShowCancelButton.Focus, true, true)]
    [InlineData(SearchbarShowCancelButton.Always, false, true)]
    public void E06_The_Cancel_Button_Is_Clear_Of_The_Ring(SearchbarShowCancelButton show, bool focus, bool shown) => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { ShowCancelButton = show, Value = "Zurich", Color = "primary" });
        using var scene = Show(searchbar);
        if (focus)
        {
            searchbar.SetFocus();
            Settle();
        }

        var cancel = Part<Border>(searchbar, "PART_CancelButton");
        Assert.Equal(shown, cancel.IsVisible);
        Assert.Equal(new Rect(329, 19, 20, 20), OnScreen(Icon(searchbar)));

        // In a colour the ring is furthest in: 4 and its own 2.
        var inside = OnScreen(Ring(searchbar)).Deflate(2);
        var start = shown ? Part<AvonicIcon>(searchbar, "PART_CancelIcon") : Part<AvonicIcon>(searchbar, "PART_SearchIcon");
        Assert.True(inside.Contains(OnScreen(start)), $"{OnScreen(start)} in {inside}");
        Assert.True(inside.Contains(OnScreen(Icon(searchbar))));
    });

    [AvaloniaTheory]
    [InlineData(FlowDirection.LeftToRight)]
    [InlineData(FlowDirection.RightToLeft)]
    public void E07_Long_Text_Stops_Before_The_Icon(FlowDirection flow) => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { FlowDirection = flow, Value = new string('M', 80) });
        using var scene = Show(searchbar);
        searchbar.SetFocus();
        Settle();
        var text = OnScreen(Part<ScrollViewer>(searchbar, "PART_ScrollViewer"));
        var icon = OnScreen(Icon(searchbar));
        Assert.False(text.Intersects(icon), $"the text {text}, the icon {icon}");

        // In pixels too: the box's white between the last letter and the disc, down the whole line.
        using var frame = Frame(scene);
        var gap = flow == FlowDirection.LeftToRight ? (int)icon.X : (int)icon.Right - 1;
        Assert.All(Enumerable.Range(12, 34), y => Assert.Equal(Colors.White, Frames.PixelAt(frame, gap, y)));
    });

    // ── Its colours ──────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void E08_In_A_Color_It_Takes_The_Contrast_And_The_Ring_Moves_In() => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich", Color = "primary" });
        using var scene = Show(searchbar);
        Assert.Equal(Colors.White, ColorOf(Ring(searchbar).BorderBrush));
        Assert.Equal(Colors.White, ColorOf(Icon(searchbar).Foreground));
        Assert.Equal(OnScreen(Native(searchbar)).Deflate(4), OnScreen(Ring(searchbar)));
        using (var frame = Frame(scene))
        {
            Assert.Equal(Primary, Frames.PixelAt(frame, 200, 11));
            Assert.Equal(Colors.White, Frames.PixelAt(frame, 200, 12));
            Assert.Equal(Colors.White, Frames.PixelAt(frame, 200, 13));
            Assert.Equal(Primary, Frames.PixelAt(frame, 200, 14));
        }

        // A light colour's contrast is black.
        searchbar.Color = "warning";
        Settle();
        Assert.Equal(Colors.Black, ColorOf(Ring(searchbar).BorderBrush));
        Assert.Equal(Colors.Black, ColorOf(Icon(searchbar).Foreground));

        searchbar.Color = null;
        Settle();
        Assert.Equal(Danger, ColorOf(Ring(searchbar).BorderBrush));
        Assert.Equal(Danger, ColorOf(Icon(searchbar).Foreground));
        Assert.Equal(OnScreen(Native(searchbar)), OnScreen(Ring(searchbar)));
    });

    /// <summary>A coloured toolbar doesn't colour the searchbar's box, so the red is on the box's white there too.</summary>
    [AvaloniaFact]
    public void E08_In_A_Coloured_Toolbar_It_Stays_Red() => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich" });
        using var scene = Show(new AvonicToolbar { Color = "primary", Content = searchbar });
        Assert.Equal(Danger, ColorOf(Ring(searchbar).BorderBrush));
        Assert.Equal(Danger, ColorOf(Icon(searchbar).Foreground));
        Assert.Equal(Colors.White, ColorOf(Native(searchbar).Background));
        Assert.Equal(OnScreen(Native(searchbar)), OnScreen(Ring(searchbar)));
    });

    [AvaloniaFact]
    public void E09_The_Dark_Palette_Has_Its_Own_Red_And_Contrast() => InstalledTheme.Run(theme =>
    {
        MergeDark(theme);
        var plain = WithError(new AvonicSearchbar { Value = "Zurich" });
        var primary = WithError(new AvonicSearchbar { Value = "Zurich", Color = "primary" });
        using var scene = Show(plain, primary);
        Assert.Equal(DangerInDark, ColorOf(Ring(plain).BorderBrush));
        Assert.Equal(DangerInDark, ColorOf(Icon(plain).Foreground));
        Assert.Equal(Colors.Black, ColorOf(Ring(primary).BorderBrush));
        Assert.Equal(Colors.Black, ColorOf(Icon(primary).Foreground));
    });

    [AvaloniaFact]
    public void E10_Disabled_It_Fades_With_The_Rest() => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich", IsEnabled = false });
        using var scene = Show(searchbar);
        using var frame = Frame(scene);
        var faded = Frames.OverWhite(Danger, 0.4);
        foreach (var (x, y) in new[] { (200, 9), (334, 29) })
        {
            var pixel = Frames.PixelAt(frame, x, y);
            Assert.InRange(pixel.R, faded.R - 1, faded.R + 1);
            Assert.InRange(pixel.G, faded.G - 1, faded.G + 1);
            Assert.InRange(pixel.B, faded.B - 1, faded.B + 1);
        }
    });

    // ── An app's own ─────────────────────────────────────────────────────────────────────────

    /// <summary>An app's style with no pseudoclass. In a colour, whose rules have one, it needs <c>:ion-color</c> for the two colours.</summary>
    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("primary")]
    public void E11_An_Apps_Plain_Style_Beats_The_Values(string? color) => InstalledTheme.Run(_ =>
    {
        Style Of(string part, AvaloniaProperty property, object value) => new(x =>
        {
            var searchbar = x.OfType<AvonicSearchbar>();
            return (color is not null && value is IBrush ? searchbar.Class(":ion-color") : searchbar).Template().Name(part);
        })
        {
            Setters = { new Setter(property, value) },
        };

        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich", Color = color });
        using var scene = Scene.Styled(
            searchbar,
            Of("PART_Error", Border.BorderThicknessProperty, new Thickness(1)),
            Of("PART_Error", Border.BorderBrushProperty, Brushes.Blue),
            Of("PART_ErrorIcon", AvonicIcon.IconProperty, "warning-sharp"),
            Of("PART_ErrorIcon", TemplatedControl.ForegroundProperty, Brushes.Green));
        Assert.True(Ring(searchbar).IsVisible);
        Assert.Equal(new Thickness(1), Ring(searchbar).BorderThickness);
        Assert.Equal(Colors.Blue, ColorOf(Ring(searchbar).BorderBrush));
        Assert.Equal("warning-sharp", Icon(searchbar).Icon);
        Assert.Equal(Colors.Green, ColorOf(Icon(searchbar).Foreground));
    });

    [AvaloniaFact]
    public void E11_An_App_Turns_It_Off_With_A_Style_For_The_Error() => InstalledTheme.Run(_ =>
    {
        static Style Off(string part) =>
            new(x => x.OfType<AvonicSearchbar>().Class(":error").Template().Name(part)) { Setters = { new Setter(Visual.IsVisibleProperty, false) } };

        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich" });
        using var scene = Scene.Styled(searchbar, Off("PART_Error"), Off("PART_ErrorIcon"));
        Assert.Contains(":error", searchbar.Classes);
        Assert.False(Ring(searchbar).IsVisible);
        Assert.False(Icon(searchbar).IsVisible);
    });

    /// <summary>
    /// The one key recolours both, and the ring's corners are the box's, however the app sets those: less half the ring's
    /// thickness, as Avalonia rounds the middle of a border's line.
    /// </summary>
    [AvaloniaFact]
    public void E11_The_Keys_And_The_Boxs_Radius_Restyle_It() => InstalledTheme.Run(_ =>
    {
        var byKey = WithError(new AvonicSearchbar { Value = "Zurich" });
        byKey.Resources["Avonic.Searchbar.Md.InvalidColor"] = Brushes.Purple;
        byKey.Resources["Avonic.Searchbar.BorderRadius"] = new CornerRadius(21);
        var byStyle = WithError(new AvonicSearchbar { Value = "Zurich", Name = "Round" });
        var plain = WithError(new AvonicSearchbar { Value = "Zurich" });
        using var scene = Show(byKey, byStyle, plain);
        scene.Window.Styles.Add(new Style(x => x.OfType<AvonicSearchbar>().Name("Round").Class(":error").Template().Name("PART_NativeInput"))
        {
            Setters = { new Setter(TemplatedControl.CornerRadiusProperty, new CornerRadius(12)) },
        });
        Settle();
        Assert.Equal(Colors.Purple, ColorOf(Ring(byKey).BorderBrush));
        Assert.Equal(Colors.Purple, ColorOf(Icon(byKey).Foreground));
        Assert.Equal(new CornerRadius(20), Ring(byKey).CornerRadius);
        Assert.Equal(new CornerRadius(12), Native(byStyle).CornerRadius);
        Assert.Equal(new CornerRadius(11), Ring(byStyle).CornerRadius);
        Assert.Equal(new CornerRadius(1), Ring(plain).CornerRadius);
        Ring(plain).BorderThickness = new Thickness(6);
        Assert.Equal(new CornerRadius(0), Ring(plain).CornerRadius);
    });

    /// <summary>The box is white and the toolbar blue: no white of the box's corners shows past the ring's, at 4 to the pixel.</summary>
    [AvaloniaTheory]
    [InlineData(2)]
    [InlineData(12)]
    public void E11_The_Box_Doesnt_Show_Past_The_Rings_Corners(double radius) => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich" });
        searchbar.Resources["Avonic.Searchbar.BorderRadius"] = new CornerRadius(radius);
        searchbar.Resources["Avonic.Searchbar.Background"] = Brushes.White;
        searchbar.Resources["Avonic.Searchbar.BoxShadow"] = default(BoxShadows);
        using var scene = Show(new AvonicToolbar { Color = "primary", Content = searchbar });
        scene.Window.SetRenderScaling(4);
        using var frame = Frame(scene);
        var box = OnScreen(Native(searchbar));

        // Along the diagonal from outside each corner: the blue, a mix of it and the ring's red, and the red, before any white.
        foreach (var (x, y, dx, dy) in new[]
                 {
                     (box.X, box.Y, 1, 1), (box.Right, box.Y, -1, 1), (box.X, box.Bottom, 1, -1), (box.Right, box.Bottom, -1, -1),
                 })
        {
            var (left, top) = ((int)(x * 4) - (dx < 0 ? 1 : 0), (int)(y * 4) - (dy < 0 ? 1 : 0));
            var along = Enumerable.Range(0, (int)(radius * 4) + 4).Select(i => Frames.PixelAt(frame, left + i * dx, top + i * dy)).ToList();
            var outside = along.TakeWhile(color => color != Danger).ToList();
            Assert.True(outside.Count < along.Count, "no red");
            Assert.All(outside, color => Assert.True(color.G <= Primary.G + 40, $"{color} at {x}, {y}"));
        }
    });

    // ── Only a look ──────────────────────────────────────────────────────────────────────────

    /// <summary>A click on the icon or the ring is the field's, and a screen reader gets the error's text from the field alone.</summary>
    [AvaloniaFact]
    public void E12_It_Takes_No_Click_And_Says_Nothing() => InstalledTheme.Run(_ =>
    {
        var searchbar = WithError(new AvonicSearchbar { Value = "Zurich" });
        using var scene = Show(searchbar);
        Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(Icon(searchbar)));
        foreach (var at in new[] { OnScreen(Icon(searchbar)).Center, new Point(200, 9) })
        {
            using (Frame(scene))
            {
            }

            TopLevel.GetTopLevel(searchbar)!.FocusManager!.Focus(null);
            Settle();
            Assert.False(Native(searchbar).IsFocused);
            scene.Window.MouseDown(at, MouseButton.Left);
            scene.Window.MouseUp(at, MouseButton.Left);
            Settle();
            Assert.True(Native(searchbar).IsFocused, $"a click at {at}");
        }
    });

    // ── The picture ──────────────────────────────────────────────────────────────────────────

    /// <summary>For COMPARISON.md, with <c>AVONIC_CAPTURE_DIR</c> set.</summary>
    [AvaloniaTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void E13_On_A_Page(string palette) => InstalledTheme.Run(theme =>
    {
        if (palette == "dark")
        {
            MergeDark(theme);
        }

        var focused = Bound("Zürich#");
        var longText = Bound("Zürich Hauptbahnhof, platform #4");
        longText.ShowCancelButton = SearchbarShowCancelButton.Always;
        var rtl = Bound("Zürich#");
        rtl.FlowDirection = FlowDirection.RightToLeft;
        rtl.ShowCancelButton = SearchbarShowCancelButton.Always;
        var never = Bound("Zürich#");
        never.ShowClearButton = SearchbarShowClearButton.Never;
        var primary = Bound("Zürich#");
        primary.Color = "primary";
        var inToolbar = Bound("Zürich#");
        var disabled = Bound("Zürich#");
        disabled.IsEnabled = false;
        var round = Bound("Zürich#");
        round.Resources["Avonic.Searchbar.BorderRadius"] = new CornerRadius(21);
        var roundPrimary = Bound("Zürich#");
        roundPrimary.Color = "primary";
        roundPrimary.Resources["Avonic.Searchbar.BorderRadius"] = new CornerRadius(12);
        AvonicSearchbar[] errors = [focused, longText, rtl, never, primary, inToolbar, disabled, round, roundPrimary];

        using var scene = Show(Bound("Zürich"), focused, longText, rtl, never, primary,
            new AvonicToolbar { Color = "primary", Content = inToolbar }, disabled, round, roundPrimary);
        scene.Window.Width = 300;
        scene.Window.Height = 580;
        scene.Window.Bind(TemplatedControl.BackgroundProperty, scene.Window.GetResourceObservable("Avonic.BackgroundColorBrush"));
        scene.Window.SetRenderScaling(2);
        focused.SetFocus();
        using var frame = Frame(scene);
        Frames.Save(frame, $"avonic-searchbar-error-{palette}.png");
        Assert.All(errors, searchbar => Assert.True(Icon(searchbar).IsVisible));
    });
}
