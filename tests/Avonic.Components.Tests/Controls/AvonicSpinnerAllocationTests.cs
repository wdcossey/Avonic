using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// #351: a running spinner's frames, and a pull's redraws of the refresher's circle, allocate almost nothing of their own. On
/// main at 31f92b7 <c>circular</c> made a <see cref="StreamGeometry"/> per stretch per frame, a native path each that only the
/// finalizer freed, with a list of the stretches, and every name an array of its elements: one circular spinner was 475 KB/s
/// on a Pixel 8's UI thread, and 16 were 13 collections in 10 s. Avalonia's own cost of a frame (the dispatcher, the render
/// data it records, the compositor) isn't the spinner's, so each is measured beside a twin: a control in this file that draws
/// the same operations with the same values, from pens and geometry made once, on the same frames. What's left is the
/// control's own.
/// </summary>
public class AvonicSpinnerAllocationTests(ITestOutputHelper output)
{
    private const int Controls = 16;
    private const int Warm = 60;
    private const int Measured = 240;

    /// <summary>
    /// What a frame of <c>circular</c>, or a redraw of the pulling circle, may allocate of its own: the dash style its pen's
    /// dash changes to, and the change. Measured 155 bytes for each; main's were 1,443 and 884, and a list of the stretches
    /// alone would be over 100 more.
    /// </summary>
    private const double DashBound = 224;

    /// <summary>
    /// What a frame of any other name may allocate of its own: nothing, give or take Avalonia's pooled buffers, measured within
    /// 6 bytes either way. Main's array of elements, and a closure every render, were 215 bytes (crescent) to 920; the closure
    /// alone is 32.
    /// </summary>
    private const double NoneBound = 20;

    [AvaloniaTheory]
    [InlineData(SpinnerName.Bubbles)]
    [InlineData(SpinnerName.Circles)]
    [InlineData(SpinnerName.Circular)]
    [InlineData(SpinnerName.Crescent)]
    [InlineData(SpinnerName.Dots)]
    [InlineData(SpinnerName.Lines)]
    [InlineData(SpinnerName.LinesSmall)]
    [InlineData(SpinnerName.LinesSharp)]
    [InlineData(SpinnerName.LinesSharpSmall)]
    public void A_Running_Spinner_Makes_No_Geometry_Or_List_A_Frame(SpinnerName name)
    {
        var spinners = Least(() => BytesAFrame(() => new AvonicSpinner { SpinnerName = name, Foreground = Brushes.Black }, invalidate: false));
        var twins = Least(() => BytesAFrame(() => new SpinnerTwin(name), invalidate: false));

        var own = (spinners - twins) / Controls;
        var bound = name == SpinnerName.Circular ? DashBound : NoneBound;
        output.WriteLine($"{name}: {own:0} bytes a frame of its own, {spinners:0} for {Controls}, their twins {twins:0}");
        Assert.True(own <= bound, $"{name} allocates {own:0} bytes a frame of its own, more than {bound} ({spinners:0} for {Controls}, their twins {twins:0})");
    }

    [AvaloniaFact]
    public void A_Pull_Redraws_The_Refresher_Circle_With_No_Geometry()
    {
        var circles = Least(() => BytesAFrame(() => new RefresherCircle { Foreground = Brushes.Black }, invalidate: true));
        var twins = Least(() => BytesAFrame(() => new RefresherCircleTwin(), invalidate: true));

        var own = (circles - twins) / Controls;
        output.WriteLine($"refresher circle: {own:0} bytes a redraw of its own, {circles:0} for {Controls}, their twins {twins:0}");
        Assert.True(own <= DashBound, $"the refresher's circle allocates {own:0} bytes a redraw of its own ({circles:0} for {Controls}, their twins {twins:0})");
    }

    /// <summary>
    /// The least of two runs, so that something made once in a run (a cache, a pool growing) doesn't count against either side.
    /// </summary>
    private static double Least(Func<double> run) => Math.Min(run(), run());

    /// <summary>
    /// The bytes the UI thread allocates a frame, with <see cref="Controls"/> of what <paramref name="make"/> makes on screen, over
    /// <see cref="Measured"/> frames of the test clock, each composed. With <paramref name="invalidate"/>, each frame changes a
    /// <see cref="RefresherCircle"/>'s dash, as a pull's step does, or invalidates its twin.
    /// </summary>
    private static double BytesAFrame(Func<Control> make, bool invalidate)
    {
        using var clock = new TestClock();
        var panel = new StackPanel();
        for (var i = 0; i < Controls; i++)
        {
            var control = make();
            control.Width = 28;
            control.Height = 28;
            panel.Children.Add(control);
        }

        using var scene = new Scene(panel);
        var time = 0.0;
        var before = 0L;
        for (var frame = 0; frame < Warm + Measured; frame++)
        {
            if (frame == Warm)
            {
                before = GC.GetAllocatedBytesForCurrentThread();
            }

            time += 16;
            clock.At(time);
            if (invalidate)
            {
                foreach (var child in panel.Children)
                {
                    if (child is RefresherCircle circle)
                    {
                        circle.Dash = 1 + frame % 100;
                    }
                    else
                    {
                        child.InvalidateVisual();
                    }
                }
            }

            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Measured;
    }

    /// <summary>
    /// A spinner's drawing operations, in <see cref="AvonicSpinner.Render"/>'s order, with its values at each instant, from a
    /// pen and a geometry made once: <c>circular</c>'s pen keeps one dash, and <c>crescent</c>'s arc is a circle. It asks for a
    /// frame as the spinner does, from its attach at 0 ms on the test clock, which is when the spinner's animations start.
    /// </summary>
    private sealed class SpinnerTwin : Control
    {
        private readonly SpinnerConfig _config;
        private readonly Pen? _pen;
        private readonly Geometry _arc;
        private readonly Action _onFrame;
        private IDisposable? _frame;

        public SpinnerTwin(SpinnerName name)
        {
            _config = SpinnerConfigs.Get(name);
            var width = _config.StrokeWidth;
            _pen = width <= 0 ? null
                : _config.Animation == SpinnerAnimation.Circular
                    ? new Pen(Brushes.Black, width, new ImmutableDashStyle([50.5 / width, SpinnerFrame.CircularGap / width], -7.5 / width), _config.LineCap)
                    : new Pen(Brushes.Black, width, lineCap: _config.LineCap);
            _arc = new EllipseGeometry(new Rect(_config.Center - new Vector(_config.Radius, _config.Radius), new Size(2 * _config.Radius, 2 * _config.Radius)));
            _onFrame = OnFrame;
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _frame = AvonicConfig.RequestFrame(this, _onFrame);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            _frame?.Dispose();
            _frame = null;
        }

        private void OnFrame()
        {
            InvalidateVisual();
            _frame = AvonicConfig.RequestFrame(this, _onFrame);
        }

        public override void Render(DrawingContext context)
        {
            var size = Bounds.Size;
            context.FillRectangle(Brushes.Transparent, new Rect(size));
            var fill = _config.Fill ? Brushes.Black : null;
            var elapsed = AvonicConfig.Now().TotalMilliseconds;
            for (var i = 0; i < _config.Count; i++)
            {
                // circular's svg stays where it is (SpinnerFrame), and only its dash moves, which this pen doesn't.
                var frame = _config.Animation == SpinnerAnimation.Circular
                    ? new SpinnerElementFrame(0, 0, 1, 1, 0, null)
                    : SpinnerFrame.Compute(_config, _config.Dur, i, elapsed);
                if (frame.Opacity <= 0 || frame.Scale <= 0)
                {
                    continue;
                }

                using (context.PushOpacity(frame.Opacity))
                using (context.PushTransform(SpinnerFrame.Transform(_config, frame, size)))
                {
                    if (_config.IsLine)
                    {
                        context.DrawLine(_pen!, _config.Center + new Vector(0, _config.Y1), _config.Center + new Vector(0, _config.Y2));
                    }
                    else if (_config.Animation == SpinnerAnimation.Circular)
                    {
                        context.DrawEllipse(null, _pen, _config.Center, _config.Radius, _config.Radius);
                    }
                    else if (_config.Dash is not null)
                    {
                        context.DrawGeometry(null, _pen, _arc);
                    }
                    else
                    {
                        context.DrawEllipse(fill, _pen, _config.Center, _config.Radius, _config.Radius);
                    }
                }
            }
        }
    }

    /// <summary><see cref="RefresherCircle.Render"/>'s operations, with a pen whose dash is made once.</summary>
    private sealed class RefresherCircleTwin : Control
    {
        private static readonly SpinnerConfig Config = SpinnerConfigs.Get(SpinnerName.Circular);

        private readonly Pen _pen = new(
            Brushes.Black, Config.StrokeWidth, new ImmutableDashStyle([50 / Config.StrokeWidth, SpinnerFrame.CircularGap / Config.StrokeWidth], 0));

        public override void Render(DrawingContext context)
        {
            using (context.PushTransform(SpinnerFrame.Transform(Config, new SpinnerElementFrame(0, 0, 1, 1, 0, null), Bounds.Size)))
            {
                context.DrawEllipse(null, _pen, Config.Center, Config.Radius, Config.Radius);
            }
        }
    }
}
