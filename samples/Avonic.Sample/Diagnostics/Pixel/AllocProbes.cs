#if AVONIC_PERF
using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avonic.Components.Controls;

namespace Avonic.Sample.Diagnostics.Pixel;

/// <summary>
/// #351's probes: what main allocates, and how often it collects, in what each item of the issue does, over a fixed span, on the
/// device. Nothing in the library changes; these numbers decide whether each is worth fixing. Each probe is one <c>alloc:</c> line:
/// the UI thread's allocated bytes (<see cref="GC.GetAllocatedBytesForCurrentThread"/>), the whole process's
/// (<see cref="GC.GetTotalAllocatedBytes"/>), the collections of each generation, the native heap's change on Android, and the
/// frames where frames matter.
/// </summary>
public static class AllocProbes
{
    private static readonly TimeSpan SpinnerSpan = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Warm = TimeSpan.FromSeconds(1);

    public static async Task Run(Action<Control> show, Func<TopLevel?> top, Action<string> write, Func<string?>? foreground)
    {
        void Check(string label)
        {
            if (PerfProbe.NotInFront(label, foreground) is { } warning)
            {
                write(warning);
            }
        }

        // 1. Spinners running: nothing on screen but them, and the frame watch, which the first line (none) measures alone.
        foreach (var (name, count) in new (SpinnerName?, int)[]
                 {
                     (null, 0), (SpinnerName.Circular, 1), (SpinnerName.Circular, 4), (SpinnerName.Circular, 16),
                     (SpinnerName.Crescent, 1), (SpinnerName.Crescent, 4), (SpinnerName.Crescent, 16),
                 })
        {
            var label = name is null ? "alloc: spinner none x0" : $"alloc: spinner {name.ToString()!.ToLowerInvariant()} x{count}";
            show(Spinners(name ?? SpinnerName.Circular, count, out _));
            await Task.Delay(Warm);
            PerfProbe.Collect();
            var frames = new PerfProbe.FrameWatch(top()).Start();
            var before = PerfProbe.Counters.Take();
            await Task.Delay(SpinnerSpan);
            var after = PerfProbe.Counters.Take();
            var seconds = Stopwatch.GetElapsedTime(before.Timestamp, after.Timestamp).TotalSeconds;
            write(string.Create(CultureInfo.InvariantCulture,
                $"{label}, {seconds:0.0} s: {after.Since(before)}, ui thread {(after.ThreadBytes - before.ThreadBytes) / 1024.0 / seconds:0.0} KB/s, {frames.Stop()}"));
            Check(label);
        }

        // 2. The process-wide visibility watch: an unrelated control's IsVisible set 1,000 times, with no spinner and with 16 running.
        foreach (var count in new[] { 0, 16 })
        {
            var page = Spinners(SpinnerName.Circular, count, out var panel);
            var other = new Border { Width = 10, Height = 10, Background = Brushes.Gray };
            panel.Children.Insert(0, other);
            show(page);
            await Task.Delay(Warm);
            for (var round = 1; round <= 3; round++)
            {
                PerfProbe.Collect();
                var before = PerfProbe.Counters.Take();
                for (var i = 0; i < 1000; i++)
                {
                    other.IsVisible = !other.IsVisible;
                }

                var after = PerfProbe.Counters.Take();
                var ms = Stopwatch.GetElapsedTime(before.Timestamp, after.Timestamp).TotalMilliseconds;
                write(string.Create(CultureInfo.InvariantCulture,
                    $"alloc: visibility x1000, {count} spinners, round {round}: {ms:0.00} ms, {ms:0.000} us a change, {after.Since(before)}"));
                await Task.Delay(200);
            }

            Check($"alloc: visibility, {count} spinners");
        }

        // 3. An accordion group of 10 and of 100: the middle one opened and closed, 50 times each.
        foreach (var count in new[] { 10, 100 })
        {
            var group = Accordions(count);
            show(new ScrollViewer { Content = group });
            await Task.Delay(Warm);
            var value = $"a{count / 2}";
            for (var round = 1; round <= 2; round++)
            {
                PerfProbe.Collect();
                var before = PerfProbe.Counters.Take();
                long setTicks = 0, setBytes = 0;
                for (var i = 0; i < 50; i++)
                {
                    foreach (var next in new object?[] { value, null })
                    {
                        var b = GC.GetAllocatedBytesForCurrentThread();
                        var t = Stopwatch.GetTimestamp();
                        group.Value = next;
                        setTicks += Stopwatch.GetTimestamp() - t;
                        setBytes += GC.GetAllocatedBytesForCurrentThread() - b;
                        group.UpdateLayout();
                    }
                }

                var after = PerfProbe.Counters.Take();
                var setMs = setTicks * 1000.0 / Stopwatch.Frequency;
                var allMs = Stopwatch.GetElapsedTime(before.Timestamp, after.Timestamp).TotalMilliseconds;
                write(string.Create(CultureInfo.InvariantCulture,
                    $"alloc: accordion x{count}, round {round}, 100 changes: the sets {setMs:0.0} ms ({setMs / 100:0.000} ms a change), {PerfProbe.Mb(setBytes)} ({setBytes / 100 / 1024.0:0.0} KB a change); with a layout each {allMs:0.0} ms, {after.Since(before)}"));
                await Task.Delay(500);
            }

            Check($"alloc: accordion x{count}");
        }

        // 4. The menu's swipe, a finger by code: 300 moves, one a frame, each a ProgressStep of its animation.
        await MenuSwipe(show, top, write);
        Check("alloc: menu swipe");
        show(new Panel());
    }

    private static Control Spinners(SpinnerName name, int count, out WrapPanel panel)
    {
        panel = new WrapPanel { Margin = new Thickness(16) };
        for (var i = 0; i < count; i++)
        {
            panel.Children.Add(new AvonicSpinner { SpinnerName = name, Margin = new Thickness(4) });
        }

        return new Border { Child = new StackPanel { Children = { new TextBlock { Text = $"{count} {name} spinners", Margin = new Thickness(16) }, panel } } };
    }

    private static AvonicAccordionGroup Accordions(int count)
    {
        var group = new AvonicAccordionGroup();
        var items = new List<AvonicAccordion>();
        for (var i = 0; i < count; i++)
        {
            items.Add(new AvonicAccordion
            {
                Value = $"a{i}",
                HeaderContent = new AvonicItem { Content = new AvonicLabel { Content = $"Accordion {i}" } },
                ContentContent = new TextBlock { Text = $"Content {i}", Margin = new Thickness(16) },
            });
        }

        foreach (var item in items)
        {
            group.Items.Add(item);
        }

        return group;
    }

    /// <summary>
    /// The start menu of a page like the sample's, swiped open from the window's left edge by a finger by code (<see cref="TouchInjector"/>):
    /// down at 10 px, 300 moves to 80% of the window's width, one each frame, then up; then closed, and again, three times. The
    /// line counts the 300 moves: what each step allocates (the animation's <c>MatrixTransform</c>, the interpolated list, the boxed
    /// doubles, and the gesture's own work) and the frames.
    /// </summary>
    private static async Task MenuSwipe(Action<Control> show, Func<TopLevel?> top, Action<string> write)
    {
        var main = new Border { Name = "MainContent", Background = Brushes.White, Child = new TextBlock { Text = "Main content", Margin = new Thickness(16) } };
        var menu = new AvonicMenu
        {
            MenuId = "probe-menu",
            ContentId = "MainContent",
            Content = new StackPanel { Children = { new AvonicItem { Content = new AvonicLabel { Content = "Inbox" } }, new AvonicItem { Content = new AvonicLabel { Content = "Outbox" } } } },
        };
        var root = new Grid();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        scope.Register("MainContent", main);
        root.Children.Add(menu);
        root.Children.Add(main);
        show(root);
        await Task.Delay(Warm);

        if (top() is not { } window)
        {
            write("alloc: menu swipe, failed: no top level");
            return;
        }

        for (var round = 1; round <= 3; round++)
        {
            try
            {
                using var finger = new TouchInjector(window);
                var y = window.ClientSize.Height / 2;
                var x = 10.0;
                var to = window.ClientSize.Width * 0.8;
                var step = (to - x) / 300;
                await PerfProbe.FrameWatch.Next(window);
                finger.Down(new Point(x, y));
                await PerfProbe.FrameWatch.Next(window);
                PerfProbe.Collect();
                var frames = new PerfProbe.FrameWatch(window).Start();
                var before = PerfProbe.Counters.Take();
                long inputTicks = 0;
                for (var i = 0; i < 300; i++)
                {
                    x += step;
                    var t = Stopwatch.GetTimestamp();
                    finger.Move(new Point(x, y));
                    inputTicks += Stopwatch.GetTimestamp() - t;
                    await PerfProbe.FrameWatch.Next(window);
                }

                var after = PerfProbe.Counters.Take();
                var frameLine = frames.Stop();
                var moved = menu.IsMenuAnimatingForProbe();
                finger.Up(new Point(x, y));
                await Task.Delay(800);
                var opened = menu.IsOpen();
                var inputMs = inputTicks * 1000.0 / Stopwatch.Frequency;
                write(string.Create(CultureInfo.InvariantCulture,
                    $"alloc: menu swipe, round {round}, 300 moves: {Stopwatch.GetElapsedTime(before.Timestamp, after.Timestamp).TotalMilliseconds:0} ms, input handling {inputMs:0.0} ms ({inputMs / 300:0.000} ms a move), {after.Since(before)}, {(after.ThreadBytes - before.ThreadBytes) / 300 / 1024.0:0.0} KB a move, {frameLine}, swiping {(moved ? "yes" : "NO")}, opened {(opened ? "yes" : "NO")}"));
                await menu.Close(false);
                await Task.Delay(400);
            }
            catch (Exception ex)
            {
                write($"alloc: menu swipe, round {round}, failed: {ex.GetType().Name}: {ex.Message}");
                return;
            }
        }
    }

    /// <summary>Whether the menu is animating, a swipe included: its internal <c>IsMenuAnimating</c>, so a swipe that never started shows.</summary>
    private static bool IsMenuAnimatingForProbe(this AvonicMenu menu) => IsMenuAnimating(menu);

    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = "get_IsMenuAnimating")]
    private static extern bool IsMenuAnimating(AvonicMenu menu);
}
#endif
