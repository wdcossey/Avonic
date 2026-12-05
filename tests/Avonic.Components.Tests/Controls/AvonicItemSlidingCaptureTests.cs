using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>Real frames for the compare step. With <c>AVONIC_CAPTURE_DIR</c> set they're also saved, for <c>COMPARISON.md</c>.</summary>
public class AvonicItemSlidingCaptureTests
{
    /// <summary>The same content as the snippet at the top of docs/components/ion-item-sliding/COMPARISON.md.</summary>
    internal static (AvonicList List, AvonicItemSliding A, AvonicItemSliding B) Page()
    {
        static AvonicItem Item(string text) => new() { Content = new AvonicLabel { Content = text } };

        var a = new AvonicItemSliding
        {
            Items =
            {
                new AvonicItemOptions { Side = ItemOptionsSide.Start, Items = { new AvonicItemOption { Color = "success", Content = "Archive" } } },
                Item("Options on both sides"),
                new AvonicItemOptions
                {
                    Items =
                    {
                        new AvonicItemOption { Content = "Favorite" },
                        new AvonicItemOption { Color = "danger", Expandable = true, Content = "Delete" },
                    },
                },
            },
        };
        var b = new AvonicItemSliding
        {
            Items =
            {
                Item("Icons"),
                new AvonicItemOptions
                {
                    Items =
                    {
                        new AvonicItemOption { Color = "tertiary", IconOnlyContent = new AvonicIcon { IconName = "pin" } },
                        new AvonicItemOption { Color = "warning", TopContent = new AvonicIcon { IconName = "star" }, Content = "Star" },
                        new AvonicItemOption { Color = "medium", IsEnabled = false, StartContent = new AvonicIcon { IconName = "trash" }, Content = "Off" },
                    },
                },
            },
        };
        var c = new AvonicItemSliding { Items = { Item("Plain item") } };
        return (new AvonicList { Items = { a, b, c } }, a, b);
    }

    [AvaloniaFact]
    public void Reference_Page() => InstalledTheme.Run(_ =>
    {
        using var clock = new TestClock();
        var (list, a, b) = Page();
        using var scene = new Scene(new StackPanel { Children = { list } }, 390, 844);
        scene.Window.Background = Brushes.White;
        scene.Window.SetRenderScaling(2);
        Dispatcher.UIThread.RunJobs();
        Save(scene, "avonic-item-sliding-page.png");

        a.Open(ItemOptionsSide.End);
        clock.At(1000);
        Save(scene, "avonic-item-sliding-open-end.png");
        Assert.InRange(a.GetOpenAmount(), 149, 154);

        a.Open(ItemOptionsSide.Start);
        clock.At(2000);
        Save(scene, "avonic-item-sliding-open-start.png");

        b.Open();
        clock.At(3000);
        Save(scene, "avonic-item-sliding-open-b.png");
        Assert.True(b.GetOpenAmount() > 0);

        // A full swipe held: from 300 to 40 in 8 px steps a frame apart, held 700 ms, as in Chromium.
        b.Close();
        clock.At(4000);
        var finger = new Gestures.GestureTests.Finger(scene, clock).Down(300, 32, 5000);
        double t = 5000;
        for (var x = 296.0; x >= 40; x -= 8)
        {
            t += 16;
            finger.Move(x, 32, t);
        }

        clock.At(t + 700);
        Save(scene, "avonic-item-sliding-swipe.png");
        Assert.True(a.GetOpenAmount() > 180);
        finger.Up(40, 32, t + 716);
    });

    // a.open('end'), then a finger held on Favorite's centre for 400 ms, as Chromium's frame in COMPARISON.md: the ripple, fully
    // grown, tints the whole option, padding included (#325).
    [AvaloniaFact]
    public void Press_Frame() => InstalledTheme.Run(_ =>
    {
        using var clock = new TestClock();
        var (list, a, _) = Page();
        using var scene = new Scene(new StackPanel { Children = { list } }, 390, 844);
        scene.Window.Background = Brushes.White;
        scene.Window.SetRenderScaling(2);
        Dispatcher.UIThread.RunJobs();
        a.Open(ItemOptionsSide.End);
        clock.At(1000);
        Dispatcher.UIThread.RunJobs();

        var favorite = a.Items.OfType<AvonicItemOptions>().Single(o => o.Side == ItemOptionsSide.End).Items.OfType<AvonicItemOption>().First();
        var centre = favorite.TranslatePoint(new Point(favorite.Bounds.Width / 2, favorite.Bounds.Height / 2), scene.Window)!.Value;
        var finger = new Gestures.GestureTests.Finger(scene, clock).Down(centre.X, centre.Y, 1100);
        clock.At(1500);
        var ripple = favorite.GetVisualDescendants().OfType<AvonicRippleEffect>().Single(r => r.Name == "PART_Ripple");
        ripple.Tick();
        Save(scene, "avonic-item-sliding-press.png");
        finger.Up(centre.X, centre.Y, 1516);

        Assert.Single(ripple.Ripples);
    });

    private static void Save(Scene scene, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var frame = scene.Window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        Frames.Save(frame!, name);
    }
}
