using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace MyApp.Tests;

/// <summary>A page in a phone-sized window, closed at the end of the test.</summary>
public sealed class Screen : IDisposable
{
    public Screen(Control page)
    {
        Window = new Window { Width = 390, Height = 844, Content = new AvonicApp { Content = page } };
        Window.Show();
    }

    public Window Window { get; }

    /// <summary>The first control of a type, in the page or in an overlay over it.</summary>
    public T Find<T>(Func<T, bool>? which = null) where T : Control =>
        Window.GetVisualDescendants().OfType<T>().First(which ?? (_ => true));

    /// <summary>Whether a text can be seen, in the page or in an overlay over it.</summary>
    public bool Shows(string text) =>
        Window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsEffectivelyVisible);

    /// <summary>A click in the middle of a control, where the mouse really is.</summary>
    public void Click(Control target)
    {
        var middle = new Point(target.Bounds.Width / 2, target.Bounds.Height / 2);
        var point = target.TranslatePoint(middle, Window)!.Value;
        Window.MouseDown(point, MouseButton.Left);
        Window.MouseUp(point, MouseButton.Left);
    }

    /// <summary>Waits until something is so, and fails if it isn't within ten seconds.</summary>
    public static async Task Until(Func<bool> condition)
    {
        var deadline = Environment.TickCount64 + 10_000;
        while (!condition())
        {
            Assert.True(Environment.TickCount64 < deadline, "It wasn't so within ten seconds.");
            await Task.Delay(1);
        }
    }

    public void Dispose() => Window.Close();
}
