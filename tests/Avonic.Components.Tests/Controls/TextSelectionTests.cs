using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// Selected text in every field Avonic draws: a background in the field's colour at <c>Avonic.TextSelectionOpacity</c>, the text
/// in its own colour, as Android's Material text fields draw it (measured on Android 15: the accent at 0.6). Ionic leaves
/// <c>::selection</c> to the browser, and Avonic's native text box themes replace the base theme's, which set the selection's
/// brush, so with no rule of Avonic's a selection drew nothing. Read from the frame, not only from the property.
/// </summary>
public class TextSelectionTests
{
    private const double Alpha = 0.6;

    public static TheoryData<string> Fields() => ["input", "textarea", "searchbar", "otp", "alert-input", "alert-textarea"];

    private static Control Field(string name) => name switch
    {
        "input" => new AvonicInput { Value = "Selected text" },
        "textarea" => new AvonicTextarea { Value = "Selected text" },
        "searchbar" => new AvonicSearchbar { Value = "Selected text" },
        "otp" => new AvonicInputOtp { Value = "1234" },
        "alert-input" => new AlertTextInput(),
        "alert-textarea" => new AlertTextareaInput(),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void A_selection_paints_the_primary_colour_behind_the_text(string name) => InstalledTheme.Run(_ =>
    {
        var field = Field(name);
        var (selected, under, box) = Select(field, capture: $"text-selection-{name}.png");

        Assert.Equal(Blend(Resource(field, "Avonic.Color.Primary"), under, Alpha), selected, Close);
        Assert.Null(box.SelectionForegroundBrush); // the text keeps its colour
    });

    [AvaloniaFact]
    public void An_input_with_a_colour_selects_in_that_colour() => InstalledTheme.Run(_ =>
    {
        var input = new AvonicInput { Value = "Selected text", [ColorPalette.ColorProperty] = "danger" };
        var (selected, under, _) = Select(input);

        Assert.Equal(Blend(Resource(input, "Avonic.Color.Danger"), under, Alpha), selected, Close);
    });

    [AvaloniaFact]
    public void An_invalid_input_still_selects_in_its_own_colour_not_the_danger_highlight() => InstalledTheme.Run(_ =>
    {
        var input = new AvonicInput { Value = "Selected text" };
        input.Classes.Add(AvonicInput.TouchedClass);
        input.Classes.Add(AvonicInput.InvalidClass);
        var (selected, under, _) = Select(input);

        Assert.Equal(Blend(Resource(input, "Avonic.Color.Primary"), under, Alpha), selected, Close);
    });

    [AvaloniaFact]
    public void A_coloured_searchbar_selects_in_its_contrast_over_its_colour() => InstalledTheme.Run(_ =>
    {
        var searchbar = new AvonicSearchbar { Value = "Selected text", [ColorPalette.ColorProperty] = "primary" };
        var (selected, under, _) = Select(searchbar);

        Assert.Equal(Blend(Resource(searchbar, "Avonic.Color.PrimaryContrast"), under, Alpha), selected, Close);
    });

    /// <summary>
    /// A field with no colour of its own in a coloured host. <c>ColorPalette</c>'s values inherit, as Ionic's custom properties do,
    /// and Ionic's rules read them only under <c>.ion-color</c>, so neither may the selection's: the searchbar's was the toolbar's
    /// contrast, white on its white box, and the others' the host's own colour, on that colour (#461). Chromium's highlight is the
    /// same in every host.
    /// </summary>
    public static TheoryData<string, string, bool> FieldsInColouredHosts()
    {
        var data = new TheoryData<string, string, bool>();
        foreach (var field in new[] { "input", "textarea", "searchbar", "otp" })
        {
            foreach (var host in new[] { "toolbar", "item", "content", "card" })
            {
                data.Add(field, host, false);
                data.Add(field, host, true);
            }
        }

        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(FieldsInColouredHosts))]
    public void A_field_with_no_colour_in_a_coloured_host_still_selects_in_primary(string name, string host, bool dark) => InstalledTheme.Run(_ => InPalette(dark, () =>
    {
        var field = Field(name);
        var (selected, under, _) = Select(field, host: Host(host, "danger", field));

        Assert.Equal(Blend(Resource(field, "Avonic.Color.Primary"), under, Alpha), selected, Close);
        Assert.NotEqual(under, selected, Close);
    }));

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_searchbar_in_a_primary_toolbar_selects_in_primary_on_its_own_box(bool dark) => InstalledTheme.Run(_ => InPalette(dark, () =>
    {
        var searchbar = Field("searchbar");
        var (selected, under, _) = Select(searchbar, host: Host("toolbar", "primary", searchbar));

        Assert.Equal(Blend(Resource(searchbar, "Avonic.Color.Primary"), under, Alpha), selected, Close);
        Assert.NotEqual(under, selected, Close);
    }));

    [AvaloniaTheory]
    [InlineData("input", "")]
    [InlineData("textarea", "")]
    [InlineData("otp", "")]
    [InlineData("searchbar", "Contrast")] // its box is its colour
    public void A_field_with_a_colour_in_a_coloured_host_selects_in_its_own(string name, string variant) => InstalledTheme.Run(_ =>
    {
        var field = Field(name);
        field.SetValue(ColorPalette.ColorProperty, "warning"); // whose contrast is black, where the host's is white
        var (selected, under, _) = Select(field, host: Host("toolbar", "danger", field));

        Assert.Equal(Blend(Resource(field, "Avonic.Color.Warning" + variant), under, Alpha), selected, Close);
    });

    [AvaloniaTheory]
    [InlineData("input")]
    [InlineData("textarea")]
    [InlineData("otp")]
    [InlineData("searchbar")]
    public void A_field_with_an_unknown_colour_and_nothing_behind_it_selects_in_primary(string name) => InstalledTheme.Run(_ =>
    {
        var field = Field(name);
        field.SetValue(ColorPalette.ColorProperty, "nonexistent");
        var (selected, under, _) = Select(field);

        Assert.Equal(Blend(Resource(field, "Avonic.Color.Primary"), under, Alpha), selected, Close);
    });

    [AvaloniaFact]
    public void An_app_restyles_it_to_a_solid_highlight_with_its_own_text_colour() => InstalledTheme.Run(_ =>
    {
        var input = new AvonicInput { Value = "Selected text" };
        var white = new SolidColorBrush(Colors.White);
        var (selected, _, box) = Select(input, resources =>
        {
            resources["Avonic.TextSelectionOpacity"] = 1.0;
            resources["Avonic.TextSelectionColorBrush"] = white;
        });

        Assert.Equal(Resource(input, "Avonic.Color.Primary"), selected, Close);
        Assert.Same(white, box.SelectionForegroundBrush);
    });

    /// <summary>
    /// The field focused, captured with no selection and then with all of it selected: the colour most of the changed pixels
    /// inside the text's presenter take (the selection's, as the glyphs' edges vary), and what was under them.
    /// </summary>
    private static (Color Selected, Color Under, TextBox Box) Select(
        Control field, Action<IResourceDictionary>? resources = null, string? capture = null, Control? host = null)
    {
        using var scene = new Scene(new StackPanel { Margin = new Thickness(16), Children = { host ?? field } }, 390, 160);
        scene.Window.Background = Brushes.White;
        resources?.Invoke(scene.Window.Resources);
        Dispatcher.UIThread.RunJobs();

        var box = field.GetVisualDescendants().OfType<TextBox>().First();
        if (string.IsNullOrEmpty(box.Text))
        {
            box.Text = "Selected text";
        }

        box.Focus();
        Dispatcher.UIThread.RunJobs();
        box.SelectionStart = box.SelectionEnd = box.Text!.Length; // the caret at the end, away from the text
        var plain = Capture(scene);
        box.SelectAll();
        var withSelection = Capture(scene);
        if (capture is not null)
        {
            Frames.Save(withSelection, capture); // with AVONIC_CAPTURE_DIR set, for the PR
        }

        var presenter = box.GetVisualDescendants().OfType<TextPresenter>().First();
        var origin = presenter.TranslatePoint(default, scene.Window)!.Value;
        var changed = new List<(Color After, Color Before)>();
        for (var y = (int)origin.Y; y < (int)(origin.Y + presenter.Bounds.Height); y++)
        {
            for (var x = (int)origin.X; x < (int)(origin.X + presenter.Bounds.Width); x++)
            {
                var before = Frames.PixelAt(plain, x, y);
                var after = Frames.PixelAt(withSelection, x, y);
                if (before != after)
                {
                    changed.Add((after, before));
                }
            }
        }

        Assert.NotEmpty(changed); // a selection that draws nothing was the bug
        var selected = changed.GroupBy(p => p.After).MaxBy(g => g.Count())!;
        var under = selected.GroupBy(p => p.Before).MaxBy(g => g.Count())!.Key;
        return (selected.Key, under, box);
    }

    private static Control Host(string name, string color, Control field)
    {
        Control host = name switch
        {
            "toolbar" => new AvonicToolbar { Content = field },
            "item" => new AvonicItem { Content = field },
            "content" => new AvonicContent { Content = field, Height = 100 },
            "card" => new AvonicCard { Content = field },
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        host.SetValue(ColorPalette.ColorProperty, color);
        return host;
    }

    private static void InPalette(bool dark, Action test)
    {
        if (dark)
        {
            ToolbarTest.InDark(test);
        }
        else
        {
            test();
        }
    }

    private static WriteableBitmap Capture(Scene scene)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var frame = scene.Window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        return frame!;
    }

    private static Color Resource(Control control, string key) =>
        Assert.IsType<Color>(control.FindResource(key));

    private static Color Blend(Color top, Color under, double alpha)
    {
        // The alpha is rounded to a byte first, as Css.Rgba rounds it, as Chromium does.
        var a = Math.Round(alpha * 255) / 255;
        byte Mix(byte t, byte u) => (byte)Math.Round(t * a + u * (1 - a));
        return Color.FromRgb(Mix(top.R, under.R), Mix(top.G, under.G), Mix(top.B, under.B));
    }

    private static readonly IEqualityComparer<Color> Close = EqualityComparer<Color>.Create(
        (a, b) => Math.Abs(a.R - b.R) <= 2 && Math.Abs(a.G - b.G) <= 2 && Math.Abs(a.B - b.B) <= 2 && a.A == b.A,
        c => 0);
}
