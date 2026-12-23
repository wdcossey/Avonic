using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A text field's own scroll, its text's scroller in the native field's template (#337): the field in a page scroller 300 high,
/// after a button to Tab from, over the base theme and Avonic's. Shared by the input's, the searchbar's and the textarea's tests.
/// </summary>
internal sealed class TextFieldOwnScroll
{
    /// <summary>Measured in Chromium (#337): wider than a 390 px input, as the value set in code there.</summary>
    public const string LongValue = "a long value set in code that is much wider than the input box, more and more text";

    /// <summary>Thirteen lines, more than a two-row textarea shows, as in Chromium.</summary>
    public static readonly string Lines = string.Join("\n", Enumerable.Range(0, 13).Select(i => $"line {i}"));

    private TextFieldOwnScroll(Scene scene, Button before, ScrollViewer page, TextBox native, ScrollViewer own)
    {
        Scene = scene;
        Before = before;
        Page = page;
        Native = native;
        Own = own;
    }

    public Scene Scene { get; }

    public Button Before { get; }

    public ScrollViewer Page { get; }

    public TextBox Native { get; }

    /// <summary>The native field's own scroller, <c>PART_ScrollViewer</c>.</summary>
    public ScrollViewer Own { get; }

    public double MaxX => Own.Extent.Width - Own.Viewport.Width;

    public double MaxY => Own.Extent.Height - Own.Viewport.Height;

    /// <summary>Runs <paramref name="test"/> with <paramref name="field"/> <paramref name="above"/> px down the page.</summary>
    public static void Run(TemplatedControl field, Action<TextFieldOwnScroll> test, double above = 0)
    {
        var styles = Application.Current!.Styles;
        var baseTheme = new Avalonia.Themes.Simple.SimpleTheme();
        styles.Insert(0, baseTheme);
        try
        {
            InstalledTheme.Run(_ =>
            {
                var before = new Button { Content = "before" };
                var page = new ScrollViewer
                {
                    Height = 300,
                    Content = new StackPanel { Children = { new Border { Height = above }, before, field, new Border { Height = 400 } } },
                };
                using var scene = new Scene(new StackPanel { Children = { page } });
                Settle();
                var native = field.GetVisualDescendants().OfType<TextBox>().First(box => box.Name == "PART_NativeInput");
                var own = native.GetVisualDescendants().OfType<ScrollViewer>().First(viewer => viewer.Name == "PART_ScrollViewer");
                test(new TextFieldOwnScroll(scene, before, page, native, own));
            });
        }
        finally
        {
            styles.Remove(baseTheme);
        }
    }

    public static void Settle() => Dispatcher.UIThread.RunJobs();

    /// <summary>Focus from the button before, by Tab.</summary>
    public void Tab()
    {
        Before.Focus();
        Settle();
        Key(PhysicalKey.Tab);
    }

    /// <summary>Focus elsewhere: the button before.</summary>
    public void Blur()
    {
        Before.Focus();
        Settle();
        Assert.False(Native.IsKeyboardFocusWithin);
    }

    public void Key(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        Scene.Window.KeyPressQwerty(key, modifiers);
        Scene.Window.KeyReleaseQwerty(key, modifiers);
        Settle();
    }

    /// <summary>A key and the character it types, as a keyboard sends them.</summary>
    public void Type(PhysicalKey key, string text)
    {
        Scene.Window.KeyPressQwerty(key, RawInputModifiers.None);
        Scene.Window.KeyTextInput(text);
        Scene.Window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Settle();
    }

    /// <summary>
    /// The window loses its focus and its activation, and then gets both back, as a platform says so (Win32's
    /// <c>WM_ACTIVATE</c> and <c>WM_KILLFOCUS</c>). <paramref name="away"/> runs while it's inactive,
    /// and <paramref name="back"/> as soon as it's active again.
    /// </summary>
    public static void WindowAwayAndBack(Window window, Action away, Action? back = null)
    {
        Raise("Deactivated");
        Raise("LostFocus");
        Settle();
        Assert.False(window.IsActive);
        Assert.Null(window.FocusManager!.GetFocusedElement());
        away();
        Settle();
        Raise("Activated");
        back?.Invoke();
        Settle();
        Assert.True(window.IsActive);

        // A callback of the window's platform implementation, which headless has no call for.
        void Raise(string callback)
        {
            var platform = typeof(TopLevel).GetProperty("PlatformImpl")!.GetValue(window)!;
            var property = platform.GetType().GetProperty(callback);
            Assert.NotNull(property);
            ((Action)property.GetValue(platform)!)();
        }
    }

    /// <summary>The caret's line, in the page scroller's viewport.</summary>
    public Rect CaretInPage()
    {
        var presenter = Native.GetVisualDescendants().OfType<TextPresenter>().First(text => text.Name == "PART_TextPresenter");
        var caret = presenter.TextLayout.HitTestTextPosition(presenter.CaretIndex);
        return caret.TransformToAABB(presenter.TransformToVisual(Page)!.Value);
    }

    /// <summary>The caret's line is in the page's viewport.</summary>
    public void AssertPageShowsCaret(string step)
    {
        var caret = CaretInPage();
        Assert.True(caret.Height > 10 && caret.Top >= -0.5 && caret.Bottom <= Page.Viewport.Height + 0.5,
            $"{step}: the caret {caret} in the page's {Page.Viewport}, at {Page.Offset}");
    }

    /// <summary>A mouse click at the middle of <paramref name="target"/>.</summary>
    public void Click(Visual target)
    {
        var point = new Rect(target.Bounds.Size).TransformToAABB(target.TransformToVisual(Scene.Window)!.Value).Center;
        Scene.Window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        Settle();
        Scene.Window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Settle();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Settle();
    }

    /// <summary>Its own scroll put back to the start, as a test step.</summary>
    public void ScrollOwnToStart()
    {
        Own.Offset = default;
        Settle();
        Assert.Equal(default, Own.Offset);
    }

    /// <summary>A one-line field shows the start of its text, which is longer than it.</summary>
    public void AssertShowsStart(string step)
    {
        Assert.True(MaxX > 50, $"{step}: the text overflows by {MaxX}");
        Assert.True(Own.Offset.X == 0, $"{step}: own offset {Own.Offset.X}, of {MaxX}");
    }

    /// <summary>A one-line field shows the end of its text, where its caret is.</summary>
    public void AssertShowsEnd(string step)
    {
        Assert.True(MaxX > 50, $"{step}: the text overflows by {MaxX}");
        Assert.True(Own.Offset.X >= MaxX - 1, $"{step}: own offset {Own.Offset.X}, of {MaxX}");
    }

    /// <summary>A textarea shows its first lines.</summary>
    public void AssertShowsFirstLines(string step)
    {
        Assert.True(MaxY > 50, $"{step}: the lines overflow by {MaxY}");
        Assert.True(Own.Offset.Y == 0, $"{step}: own offset {Own.Offset.Y}, of {MaxY}");
    }

    /// <summary>A textarea shows its last lines, where its caret is.</summary>
    public void AssertShowsLastLines(string step)
    {
        Assert.True(MaxY > 50, $"{step}: the lines overflow by {MaxY}");
        Assert.True(Own.Offset.Y >= MaxY - 1, $"{step}: own offset {Own.Offset.Y}, of {MaxY}");
    }
}
