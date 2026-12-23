using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Stage = Avonic.Components.Tests.Controls.AvonicModalTests.Stage;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// The alert's, the action sheet's and the toast's text in a font whose lines are taller than Roboto's (#418), beside Chromium
/// 141 with the same font, given by <c>--ion-font-family</c>, at 390 x 844. A <c>line-height: normal</c> is the font's own, so the
/// boxes grow; a fixed one (<c>1.25rem</c>, the alert's buttons and the toast's header and message) keeps its height, and the text
/// is centred over it. CSS clips neither. <see cref="TallRoboto"/>'s glyphs are Roboto's, so uncut text has Roboto's ink.
/// </summary>
public class OverlayLineHeightTests
{
    private static AvonicOverlay Overlay(string name) => name switch
    {
        "basic" => new AvonicAlert
        {
            Header = "Typography", SubHeader = "Type, jumpy", Message = "Message: gypsy type", Buttons = ["Façade", "OK"],
        },
        "wrap" => new AvonicAlert
        {
            Header = "Typography", Message = "A message long enough to wrap, gypsy type on both of its lines", Buttons = ["OK"],
        },
        "radios" => new AvonicAlert
        {
            Header = "Typography", Buttons = ["OK"],
            Inputs =
            [
                new AlertInput { Type = AlertInputType.Radio, Label = "Gypsy", Value = "a" },
                new AlertInput { Type = AlertInputType.Radio, Label = "Jumpy type", Value = "b" },
            ],
        },
        "checkboxes" => new AvonicAlert
        {
            Header = "Typography", Buttons = ["OK"],
            Inputs = [new AlertInput { Type = AlertInputType.Checkbox, Label = "Gypsy", Value = "a" }],
        },
        "inputs" => new AvonicAlert
        {
            Header = "Typography", Buttons = ["OK"],
            Inputs =
            [
                new AlertInput { Value = "gypsy type" },
                new AlertInput { Placeholder = "gypsy type" },
                new AlertInput { Type = AlertInputType.Textarea, Value = "gypsy type" },
            ],
        },
        "sheet" => new AvonicActionSheet { Header = "Typography", SubHeader = "Type, jumpy", Buttons = ["Gypsy", "Jumpy"] },
        "toast" => new AvonicToast { Header = "Typography", Message = "Message: gypsy type", Buttons = ["Façade"] },
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static AvonicOverlay Shown(Stage stage, string name, FontFamily? font)
    {
        var overlay = Overlay(name);
        if (font is not null)
        {
            // As an app sets the variable: a toast's button takes the font from it, not from the toast.
            stage.Window.Resources["Avonic.FontFamily"] = font;
        }

        stage.Window.SetRenderScaling(2);
        overlay.Present(stage.Window);
        stage.After(800);
        stage.Render();
        return overlay;
    }

    private static Rect Box(Visual visual, Stage stage) =>
        new(visual.TranslatePoint(default, stage.Window)!.Value, visual.Bounds.Size);

    private static T Part<T>(Visual overlay, string name, int index = 0)
        where T : Control => overlay.GetVisualDescendants().OfType<T>().Where(c => c.Name == name).ElementAt(index);

    /// <summary>
    /// The first and last rows of a line of text's ink, in device pixels at 2x: from a row just above the baseline, which has
    /// ink, up and down to a row with none. Its letters have ascenders and descenders, so its ink has no gap.
    /// </summary>
    private static (int Top, int Bottom) Ink(Stage stage, Control text)
    {
        var (layout, origin) = text switch
        {
            TextBlock block => (block.TextLayout, block.Padding.Top),
            TextPresenter presenter => (presenter.TextLayout, 0d),
            _ => throw new ArgumentException("Not text", nameof(text)),
        };
        var box = Box(text, stage);
        var frame = stage.Window.CaptureRenderedFrame()!;
        var (left, right) = ((int)(box.X * 2), (int)((box.X + Math.Min(box.Width, layout.WidthIncludingTrailingWhitespace)) * 2));

        bool HasInk(int y)
        {
            var background = Frames.PixelAt(frame, left - 4, y);
            for (var x = left; x < right; x++)
            {
                var pixel = Frames.PixelAt(frame, x, y);
                if (Math.Abs(pixel.R - background.R) + Math.Abs(pixel.G - background.G) + Math.Abs(pixel.B - background.B) > 60)
                {
                    return true;
                }
            }

            return false;
        }

        var start = (int)((box.Y + origin + layout.TextLines[0].Baseline - 3) * 2);
        Assert.True(HasInk(start), $"No ink at {start / 2.0} in {box}");
        var (top, bottom) = (start, start);
        while (HasInk(top - 1))
        {
            top--;
        }

        while (HasInk(bottom + 1))
        {
            bottom++;
        }

        return (top, bottom);
    }

    private static Control Text(AvonicOverlay overlay, string part, int index) => part switch
    {
        // The string's own TextBlock, in the message's presenter.
        "PART_MessagePresenter" => Part<ContentPresenter>(overlay, part).GetVisualDescendants().OfType<TextBlock>().Single(),
        "PART_TextPresenter" => Part<TextPresenter>(overlay, part, index),
        _ => Part<TextBlock>(overlay, part, index),
    };

    [AvaloniaTheory]
    // line-height: normal
    [InlineData("basic", "PART_Title", 0)]
    [InlineData("basic", "PART_SubTitle", 0)]
    [InlineData("basic", "PART_MessagePresenter", 0)]
    [InlineData("radios", "PART_Label", 0)]
    [InlineData("checkboxes", "PART_Label", 0)]
    [InlineData("inputs", "PART_TextPresenter", 0)]
    [InlineData("inputs", "PART_Placeholder", 1)]
    [InlineData("inputs", "PART_TextPresenter", 2)]
    [InlineData("sheet", "PART_TitleText", 0)]
    [InlineData("sheet", "PART_SubTitle", 0)]
    [InlineData("toast", "PART_Label", 0)]
    // line-height: 1, and the fixed 1.25rem
    [InlineData("sheet", "PART_Label", 0)]
    [InlineData("basic", "PART_Inner", 0)]
    [InlineData("toast", "PART_Header", 0)]
    [InlineData("toast", "PART_Message", 0)]
    public void Text_In_A_Taller_Font_Is_Not_Cut(string name, string part, int index)
    {
        (int Top, int Bottom) InkWith(FontFamily? font)
        {
            using var stage = new Stage();
            return Ink(stage, Text(Shown(stage, name, font), part, index));
        }

        var roboto = InkWith(null);
        var tall = InkWith(TallRoboto.Family);

        // The same glyphs. Their place within a pixel may differ, which moves an edge's faint row in or out.
        Assert.InRange(tall.Bottom - tall.Top, roboto.Bottom - roboto.Top - 1, roboto.Bottom - roboto.Top + 1);
    }

    // Chromium's heights with the same font: the title 36 for Roboto's 24, 29 for 19, 25 for 16.
    [AvaloniaTheory]
    [InlineData("basic", "PART_Wrapper", 0, 210)]
    [InlineData("basic", "PART_Title", 0, 36)]
    [InlineData("basic", "PART_SubTitle", 0, 29)]
    [InlineData("basic", "PART_Message", 0, 49)]
    [InlineData("basic", "PART_ButtonGroup", 0, 56)]
    [InlineData("wrap", "PART_Message", 0, 78)]
    [InlineData("radios", "PART_Wrapper", 0, 239)]
    [InlineData("radios", "PART_Label", 1, 29)]
    [InlineData("checkboxes", "PART_Wrapper", 0, 184)]
    [InlineData("checkboxes", "PART_Label", 0, 29)]
    [InlineData("inputs", "PART_Field", 0, 46)]
    [InlineData("inputs", "PART_Field", 2, 71)]
    [InlineData("sheet", "PART_Title", 0, 107)]
    [InlineData("sheet", "PART_TitleText", 0, 29)]
    [InlineData("sheet", "PART_SubTitle", 0, 25)]
    [InlineData("toast", "PART_Wrapper", 0, 70)]
    [InlineData("toast", "PART_Header", 0, 20)]
    [InlineData("toast", "PART_Message", 0, 20)]
    [InlineData("toast", "PART_Label", 0, 25)]
    public void A_Taller_Fonts_Boxes_Are_Chromiums(string name, string part, int index, double height)
    {
        using var stage = new Stage();
        var overlay = Shown(stage, name, TallRoboto.Family);

        Assert.Equal(height, Part<Control>(overlay, part, index).Bounds.Height, 0.5);
    }

    // Chromium splits the leading: a 25 px line over a fixed 20 starts 3 above it, so its baseline is 15 down, as Roboto's is.
    [AvaloniaTheory]
    [InlineData("basic", "PART_Inner")]
    [InlineData("toast", "PART_Header")]
    [InlineData("toast", "PART_Message")]
    public void Text_Taller_Than_A_Fixed_Line_Is_Centred_Over_It(string name, string part)
    {
        double BaselineWith(FontFamily? font)
        {
            using var stage = new Stage();
            var text = Text(Shown(stage, name, font), part, 0);

            // overflow: visible, as Chromium computes it: a glyph past the line's edge is drawn.
            Assert.Equal(font is null, text.ClipToBounds);
            return Ink(stage, text).Top / 2.0 - Box(text, stage).Y;
        }

        Assert.Equal(BaselineWith(null), BaselineWith(TallRoboto.Family), 1.0);
    }
}
