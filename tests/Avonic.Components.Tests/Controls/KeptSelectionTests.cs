using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A native text field keeps its selection when it loses focus, as Chromium's does, and doesn't paint it (#340's follow-up).
/// Measured on Ionic 9.0.11 with throwaway scripts: <c>measure.js</c>, <c>measure-tall.js</c>, <c>measure-window2.js</c>,
/// <c>measure-right.js</c>. The highlight is read from the frame.
/// </summary>
public class KeptSelectionTests
{
    public static TheoryData<string> Fields() => ["input", "searchbar", "textarea", "otp"];

    public static TheoryData<string> LongFields() => ["input", "searchbar", "textarea"];

    // Measured, all of the text selected: focus to a button, or blur(): 0 to the end still, the highlight's colour gone from the
    // field (29 % of an input's pixels while focused); setFocus() again: 0 to the end, painted (an input's text at its start).
    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void Blur_keeps_the_selection_unpainted_and_focus_from_code_has_it_back(string name) => Run(name, field =>
    {
        field.Native.Focus();
        field.Native.SelectAll();
        Settle();
        field.AssertSelected(0, field.Length, painted: true, "focused");

        field.Before.Focus();
        Settle();
        field.AssertSelected(0, field.Length, painted: false, "blurred");

        field.Native.Focus();
        Settle();
        field.AssertSelected(0, field.Length, painted: true, "focused again");
    });

    // Measured: 2 to 6 selected, focus to a button, setFocus(), then Z typed: it replaces the selection.
    [AvaloniaTheory]
    [MemberData(nameof(LongFields))]
    public void Typing_after_focus_from_code_replaces_the_kept_selection(string name) => Run(name, field =>
    {
        field.Native.Focus();
        field.Select(2, 6);
        field.Before.Focus();
        Settle();
        field.Native.Focus();
        Settle();
        field.Scene.Window.KeyTextInput("Z");
        Settle();
        Assert.Equal("abZghij", field.Native.Text);
        field.AssertSelected(3, 3, painted: false, "typed");
    });

    // Measured: the last four characters of a value wider than the field selected, focus to a button, the field back at its start,
    // then setFocus(): they're selected, and scrollLeft stays at 0; a textarea's scrollTop too. Chromium's focus() reveals a
    // caret, not a selection.
    [AvaloniaTheory]
    [MemberData(nameof(LongFields))]
    public void Focus_doesnt_scroll_the_field_to_a_kept_selection(string name) => Run(name, field =>
    {
        field.Value = name == "textarea" ? TextFieldOwnScroll.Lines : TextFieldOwnScroll.LongValue;
        Settle();
        var own = field.Native.GetVisualDescendants().OfType<ScrollViewer>().First(viewer => viewer.Name == "PART_ScrollViewer");
        field.Native.Focus();
        field.Select(field.Length - 4, field.Length);
        field.Before.Focus();
        Settle();
        own.Offset = default;
        Settle();

        field.Native.Focus();
        Settle();
        field.AssertSelected(field.Length - 4, field.Length, painted: null, "focused again");
        Assert.True(own.Extent.Width > own.Viewport.Width + 50 || own.Extent.Height > own.Viewport.Height + 50);
        Assert.Equal(default, own.Offset);
    });

    // Measured, all selected and blurred: the same value set in code, still 0 to the end; another, the caret at its end, and
    // setFocus() reveals it; 2 to 6 selected and a value of four characters: 4 to 4.
    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void A_new_value_in_code_while_blurred_leaves_the_caret_at_its_end_the_same_value_leaves_the_selection(string name) => Run(name, field =>
    {
        void SelectAndBlur()
        {
            field.Native.Focus();
            field.Native.SelectAll();
            field.Before.Focus();
            Settle();
            Assert.Equal((0, field.Length), field.Selection);
        }

        SelectAndBlur();
        field.Value = field.Value;
        Settle();
        field.AssertSelected(0, field.Length, painted: false, "the same value");

        // As long as the last one, so that the caret is at its end already.
        field.Value = name == "otp" ? "9234" : "ABCDEFGHIJ";
        Settle();
        Assert.Equal(name == "otp" ? "9" : "ABCDEFGHIJ", field.Native.Text);
        field.AssertSelected(field.Length, field.Length, painted: false, "another, as long");
        Assert.Equal(field.Length, field.Native.CaretIndex);

        if (name != "otp")
        {
            SelectAndBlur();
            field.Value = "four";
            Settle();
            field.AssertSelected(4, 4, painted: false, "a shorter one");
        }

        field.Native.Focus();
        Settle();
        Assert.Equal(field.Length, field.Native.CaretIndex);
        Assert.Equal((field.Length, field.Length), field.Selection);
    });

    // Chromium's own context menu doesn't blur the field: its selection stays, painted. Avalonia's takes the focus.
    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void The_fields_own_context_menu_keeps_the_highlight_until_it_closes_with_the_focus_elsewhere(string name) => Run(name, field =>
    {
        var copy = new MenuItem { Header = "Copy" };
        var menu = new MenuFlyout { Items = { copy }, Placement = PlacementMode.Bottom, VerticalOffset = 60 };
        field.Native.ContextFlyout = menu;
        field.Native.Focus();
        field.Native.SelectAll();
        Settle();

        menu.ShowAt(field.Native);
        Settle();
        copy.Focus();
        Settle();
        Assert.True(menu.IsOpen);
        Assert.False(field.Native.IsFocused);
        Assert.True(field.Native.CanCopy);
        field.AssertSelected(0, field.Length, painted: true, "its menu open, with focus");

        menu.Hide();
        field.Native.Focus();
        Settle();
        field.AssertSelected(0, field.Length, painted: true, "its menu closed, focus back");

        menu.ShowAt(field.Native);
        Settle();
        copy.Focus();
        Settle();
        field.Before.Focus();
        menu.Hide();
        Settle();
        Assert.False(field.Native.IsFocused);
        field.AssertSelected(0, field.Length, painted: false, "its menu closed, focus elsewhere");
    });

    // Measured, another tab in front: blur events, the selection kept and painted, in the system's grey (200, 200, 200); the tab
    // back: focus events, the selection kept and painted. Here in the field's own colour throughout.
    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void An_inactive_window_keeps_the_highlight_and_has_it_back(string name) => Run(name, field =>
    {
        field.Native.Focus();
        field.Native.SelectAll();
        Settle();

        field.WindowAwayAndBack(() => field.AssertSelected(0, field.Length, painted: true, "the window inactive"));
        Assert.True(field.Native.IsFocused);
        field.AssertSelected(0, field.Length, painted: true, "the window active again");

        // The focus moved on while the window was inactive.
        field.WindowAwayAndBack(() => field.Before.Focus());
        Assert.False(field.Native.IsFocused);
        field.AssertSelected(0, field.Length, painted: false, "the window active again, the focus elsewhere");

        // Focused and blurred to a button, all while the window is inactive: the window has no part in that blur.
        field.WindowAwayAndBack(() =>
        {
            field.Native.Focus();
            field.Native.SelectAll();
            Settle();
            field.Before.Focus();
            Settle();
            field.AssertSelected(0, field.Length, painted: false, "blurred to a button, the window inactive");
        });
    });

    // Measured, another tab in front and this one back, an input's caret at the end of a value wider than it, scrolled to: blurred,
    // scrollLeft 0, and focused again, still 0. The window's focus doesn't reveal the caret.
    [AvaloniaTheory]
    [InlineData("input")]
    [InlineData("searchbar")]
    public void The_window_active_again_leaves_a_one_line_field_at_its_start(string name) => Run(name, field =>
    {
        field.Value = TextFieldOwnScroll.LongValue;
        Settle();
        var own = field.Native.GetVisualDescendants().OfType<ScrollViewer>().First(viewer => viewer.Name == "PART_ScrollViewer");
        field.Native.Focus();
        Settle();
        Assert.True(own.Offset.X > 50);

        field.WindowAwayAndBack(() => Assert.Equal(0, own.Offset.X));
        Assert.True(field.Native.IsFocused);
        Assert.Equal(field.Length, field.Native.CaretIndex);
        Assert.Equal(0, own.Offset.X);
    });

    // An OTP box whose character is selected, and the same one typed, or one it refuses, which it writes back: the native input has
    // replaced its selection, and its caret is at the end, so there's none to keep.
    [AvaloniaTheory]
    [InlineData("4")]
    [InlineData("x")]
    public void Typing_over_an_otp_boxs_selection_leaves_none_to_keep(string typed) => Run("otp", field =>
    {
        var last = field.Control.GetVisualDescendants().OfType<TextBox>().Last();
        last.Focus();
        last.SelectAll();
        Settle();
        field.Scene.Window.KeyTextInput(typed);
        Settle();
        Assert.Equal("4", last.Text);
        Assert.Equal((1, 1), (last.SelectionStart, last.SelectionEnd));

        field.Before.Focus();
        Settle();
        last.Focus();
        Settle();
        Assert.Equal((1, 1), (last.SelectionStart, last.SelectionEnd));
    });

    // blur(): the focus goes to nothing, in a window that's active.
    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void Focus_lost_to_nothing_hides_the_highlight(string name) => Run(name, field =>
    {
        field.Native.Focus();
        field.Native.SelectAll();
        Settle();
        field.Scene.Window.FocusManager!.Focus(null);
        Settle();
        Assert.False(field.Native.IsFocused);
        field.AssertSelected(0, field.Length, painted: false, "blurred to nothing");
    });

    // A selection made by code in a field that never had focus isn't painted either, nor after a new template or a new place in
    // the tree, whose text presenter shows a selection by default.
    [AvaloniaTheory]
    [MemberData(nameof(Fields))]
    public void An_unfocused_field_never_paints_it_whatever_its_template_or_place(string name) => Run(name, field =>
    {
        field.Native.SelectAll();
        Settle();
        field.AssertSelected(0, field.Length, painted: false, "never focused");

        field.Native.Template = new Again(field.Native.Template!);
        Settle();
        field.AssertSelected(0, field.Length, painted: false, "a new template");

        var parent = (Panel)field.Control.Parent!;
        parent.Children.Remove(field.Control);
        Settle();
        parent.Children.Add(field.Control);
        Settle();
        Assert.True(field.Native.IsAttachedToVisualTree());
        field.AssertSelected(0, field.Length, painted: false, "added again");
    });

    // Measured, 0 to 6 selected and blurred, the right button down in the selection: the field has focus, and its caret is where it
    // was pressed. Avalonia's right press doesn't focus a field, but its text box keeps a selection that's pressed on, which a menu
    // would then copy, unseen. Focused, the selection stays (measured too).
    [AvaloniaTheory]
    [MemberData(nameof(LongFields))]
    public void A_right_press_on_a_selection_that_isnt_painted_clears_it(string name) => Run(name, field =>
    {
        field.Native.Focus();
        field.Native.SelectAll();
        Settle();
        field.RightClick();
        field.AssertSelected(0, field.Length, painted: true, "a right click, focused");

        field.Before.Focus();
        Settle();
        field.RightClick();
        var (start, end) = field.Selection;
        Assert.Equal(start, end);
        Assert.False(field.Native.CanCopy);
    });

    // A finger's hold in Avalonia's text box selects the word under it before the release focuses the field, and on a selection asks
    // for the menu instead. On a selection that isn't painted, it's the word, painted, as before the field kept its selection.
    [AvaloniaTheory]
    [MemberData(nameof(LongFields))]
    public void A_hold_on_a_selection_that_isnt_painted_selects_the_word_and_paints_it(string name) => Run(name, field =>
    {
        field.Value = "one two three";
        Settle();
        field.Native.Focus();
        field.Native.SelectAll();
        field.Before.Focus();
        Settle();

        var asked = 0;
        field.Native.AddHandler(Control.ContextRequestedEvent, (_, _) => asked++, handledEventsToo: true);
        var finger = field.Scene.Window.TouchBegin(field.At(4), RawInputModifiers.None);
        var wait = Application.Current!.PlatformSettings!.HoldWaitDuration + TimeSpan.FromMilliseconds(100);
        var held = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => held.Continue = false, wait);
        Dispatcher.UIThread.PushFrame(held);
        Assert.Equal(0, asked);
        Assert.Equal("one", field.Native.SelectedText.Trim());
        field.AssertSelected(0, field.Native.SelectionEnd, painted: true, "held");
        field.Scene.Window.TouchEnd(finger, field.At(4), RawInputModifiers.None);
        Settle();
        Assert.True(field.Native.IsFocused);
    });

    // Avalonia's own two properties, at a priority an app's plain style beats.
    [AvaloniaTheory]
    [InlineData("input")]
    [InlineData("textarea")]
    [InlineData("otp")]
    public void An_apps_style_can_clear_the_selection_or_show_it(string name)
    {
        Run(name, field =>
        {
            field.Native.Focus();
            field.Native.SelectAll();
            field.Before.Focus();
            Settle();
            field.AssertSelected(0, 0, painted: false, "cleared");
        }, Style(TextBox.ClearSelectionOnLostFocusProperty, true));

        Run(name, field =>
        {
            field.Native.Focus();
            field.Native.SelectAll();
            field.Before.Focus();
            Settle();
            field.AssertSelected(0, field.Length, painted: true, "shown");
        }, Style(TextBox.IsInactiveSelectionHighlightEnabledProperty, true));

        static Style Style(AvaloniaProperty property, object value) =>
            new(x => x.Is<TextBox>()) { Setters = { new Setter(property, value) } };
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    /// <summary>The field after a button, on white, over the base theme, whose window has the layer a menu opens in.</summary>
    private static void Run(string name, Action<Field> test, params IStyle[] styles)
    {
        var baseTheme = new Avalonia.Themes.Simple.SimpleTheme();
        Application.Current!.Styles.Insert(0, baseTheme);
        try
        {
            InstalledTheme.Run(_ =>
            {
                Control control = name switch
                {
                    "input" => new AvonicInput { Value = "abcdefghij" },
                    "searchbar" => new AvonicSearchbar { Value = "abcdefghij" },
                    "textarea" => new AvonicTextarea { Value = "abcdefghij", Rows = 2 },
                    "otp" => new AvonicInputOtp { Value = "1234" },
                    _ => throw new ArgumentOutOfRangeException(nameof(name)),
                };
                var before = new Button { Content = "before" };
                using var scene = Scene.Styled(new StackPanel { Margin = new Thickness(16), Children = { before, control } }, styles);
                scene.Window.Background = Brushes.White;
                Settle();
                test(new Field(scene, before, control));
            });
        }
        finally
        {
            Application.Current.Styles.Remove(baseTheme);
        }
    }

    /// <summary>The same template again, for a new presenter.</summary>
    private sealed class Again(IControlTemplate template) : IControlTemplate
    {
        public TemplateResult<Control>? Build(TemplatedControl control) => template.Build(control);
    }

    private sealed record Field(Scene Scene, Button Before, Control Control)
    {
        public TextBox Native => Control.GetVisualDescendants().OfType<TextBox>().First();

        public int Length => Native.Text!.Length;

        public (int Start, int End) Selection => (Native.SelectionStart, Native.SelectionEnd);

        public string? Value
        {
            get => Control switch
            {
                AvonicInput input => input.Value,
                AvonicSearchbar searchbar => searchbar.Value,
                AvonicTextarea textarea => textarea.Value,
                AvonicInputOtp otp => otp.Value,
                _ => throw new InvalidOperationException(),
            };
            set
            {
                switch (Control)
                {
                    case AvonicInput input: input.Value = value; break;
                    case AvonicSearchbar searchbar: searchbar.Value = value; break;
                    case AvonicTextarea textarea: textarea.Value = value; break;
                    case AvonicInputOtp otp: otp.Value = value; break;
                }
            }
        }

        private TextPresenter Presenter => Native.GetVisualDescendants().OfType<TextPresenter>().First();

        public void Select(int start, int end)
        {
            Native.SelectionStart = start;
            Native.SelectionEnd = end;
            Settle();
        }

        /// <summary>The selection, and whether the frame has its highlight, primary at 0.6 over white.</summary>
        public void AssertSelected(int start, int end, bool? painted, string step)
        {
            Assert.True(Selection == (start, end), $"{step}: {Selection}, not {(start, end)}");
            if (painted is not { } expected)
            {
                return;
            }

            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Settle();
            var frame = Scene.Window.CaptureRenderedFrame()!;
            var highlight = Frames.OverWhite((Color)Control.FindResource("Avonic.Color.Primary")!, Math.Round(0.6 * 255) / 255);
            var origin = Presenter.TranslatePoint(default, Scene.Window)!.Value;
            var pixels = 0;
            for (var y = (int)origin.Y; y < origin.Y + Presenter.Bounds.Height; y++)
            {
                for (var x = (int)origin.X; x < origin.X + Presenter.Bounds.Width; x++)
                {
                    var pixel = Frames.PixelAt(frame, x, y);
                    if (Math.Abs(pixel.R - highlight.R) <= 2 && Math.Abs(pixel.G - highlight.G) <= 2 && Math.Abs(pixel.B - highlight.B) <= 2)
                    {
                        pixels++;
                    }
                }
            }

            Assert.True(expected ? pixels > 20 : pixels == 0, $"{step}: {pixels} pixels of the highlight");
        }

        /// <summary>A point in the text, <paramref name="x"/> px in, in the window.</summary>
        public Point At(double x) => Presenter.TranslatePoint(new Point(x, 8), Scene.Window)!.Value;

        public void RightClick()
        {
            Scene.Window.MouseDown(At(8), MouseButton.Right, RawInputModifiers.None);
            Scene.Window.MouseUp(At(8), MouseButton.Right, RawInputModifiers.None);
            Settle();
        }

        public void WindowAwayAndBack(Action away) => TextFieldOwnScroll.WindowAwayAndBack(Scene.Window, away);
    }
}
