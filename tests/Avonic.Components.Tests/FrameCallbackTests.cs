using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Animation;
using Avonic.Components.Controls;
using Avonic.Components.Tests.Behaviors;

namespace Avonic.Components.Tests;

/// <summary>
/// <see cref="AvonicConfig.RequestFrame"/>'s real frames, in Avalonia's render pass rather than on a <see cref="TestClock"/>: a
/// callback that throws, as one that raises an app's event whose handler throws, is logged, and the pass's other callbacks run, as a
/// browser runs each <c>requestAnimationFrame</c> callback and reports the exceptions (#387). What Avalonia does by itself is held
/// by <c>ManualRenderTimerTests</c>.
/// </summary>
public class FrameCallbackTests(ITestOutputHelper output)
{
    /// <summary>What reached the dispatcher unhandled, kept from ending the test, as an app that handles it to stay alive does.</summary>
    private sealed class Unhandled : IDisposable
    {
        public Unhandled() => Dispatcher.UIThread.UnhandledException += OnUnhandled;

        public List<Exception> Exceptions { get; } = [];

        public void Dispose() => Dispatcher.UIThread.UnhandledException -= OnUnhandled;

        private void OnUnhandled(object? sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Exceptions.Add(e.Exception);
            e.Handled = true;
        }
    }

    /// <summary>One render tick, and the passes it lets run.</summary>
    private static void Tick()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    // The issue's: the scroll's callback first, then two animations', all waiting for one frame. Nothing else asks for a frame, so
    // unguarded the animations' callbacks stayed in Avalonia's queue, and their plays never finished.
    [AvaloniaFact]
    public void A_Throwing_IonScroll_Handler_Does_Not_Stop_The_Animations_On_The_Same_Frame()
    {
        var content = new AvonicContent { Content = new Border { Height = 2000 }, ScrollEvents = true };
        var first = new Border { Height = 10 };
        var second = new Border { Height = 10 };
        using var scene = new Scene(new StackPanel
        {
            Children = { new Panel { Height = 300, VerticalAlignment = VerticalAlignment.Top, Children = { content } }, first, second },
        });
        Tick();
        Tick();

        var now = TimeSpan.Zero;
        var previousNow = AvonicConfig.Now;
        AvonicConfig.Now = () => now;
        try
        {
            using var unhandled = new Unhandled();
            using var log = new ErrorLog();
            var scrolls = 0;
            content.IonScroll += (_, _) =>
            {
                scrolls++;
                throw new InvalidOperationException("an app's handler");
            };

            var scroll = content.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Name == "PART_Scroll");
            scroll.Offset = new Vector(0, 100);
            var plays = new[] { first, second }
                .Select(element => AvonicAnimation.Create().AddElement(element).Duration(100).FromTo("opacity", 0, 0.5).Play())
                .ToArray();

            for (var i = 0; i < 6; i++)
            {
                Tick();
                now += TimeSpan.FromMilliseconds(60);
            }

            Assert.Equal(1, scrolls);
            Assert.All(plays, play => Assert.True(play.IsCompletedSuccessfully));
            Assert.Equal(0.5, first.Opacity);
            Assert.Equal(0.5, second.Opacity);
            Assert.Empty(unhandled.Exceptions);
            Assert.Equal(1, log.FrameThrew);

            // And the next scroll is heard.
            scroll.Offset = new Vector(0, 200);
            Tick();
            Tick();
            Assert.Equal(2, scrolls);
        }
        finally
        {
            AvonicConfig.Now = previousNow;
        }
    }

    /// <summary>
    /// It's every frame of every animation, so the guard costs nothing: a frame is its handle and the delegate Avalonia is given,
    /// 104 bytes, where main at 3fdef47 had a closure too, 120, and running one allocates nothing. Beside the same frames asked of
    /// Avalonia with a delegate made once, whose queue and pass are its own.
    /// </summary>
    [AvaloniaFact]
    public void A_Frame_Allocates_Its_Handle_And_Its_Delegate_And_Nothing_To_Run()
    {
        const int Frames = 1000;
        var element = new Border();
        using var scene = new Scene(element);
        Action callback = () => { };
        Action<TimeSpan> raw = _ => { };

        double BytesAFrame(Action ask)
        {
            var before = 0L;
            for (var run = 0; run < 3; run++)
            {
                before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < Frames; i++)
                {
                    ask();
                }

                Tick();
                Tick();
            }

            return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Frames;
        }

        var baseline = BytesAFrame(() => scene.Window.RequestAnimationFrame(raw));
        var own = BytesAFrame(() => AvonicConfig.RequestFrame(element, callback)) - baseline;
        output.WriteLine($"{own:0.0} bytes a frame of its own, Avalonia's {baseline:0.0}");
        Assert.InRange(own, 1, 110);

        AvonicConfig.RunFrame(element, callback);
        var beforeRun = GC.GetAllocatedBytesForCurrentThread();
        AvonicConfig.RunFrame(element, callback);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - beforeRun);
    }
}
