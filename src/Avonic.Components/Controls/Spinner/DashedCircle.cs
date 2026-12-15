using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Avonic.Components.Controls;

/// <summary>
/// A spinner's <c>circle</c> stroked with <c>stroke-dasharray: dash, gap</c> and <c>stroke-dashoffset</c>, drawn as the browser
/// draws it: the whole circle, whose path starts at 3 o'clock and runs clockwise, with the dash on the pen. One pen is kept, and
/// only its dash style is replaced when the dash changes, so a frame makes no geometry, where a new one per stretch per frame
/// was a native path each, freed by the finalizer (#351). For <c>circular</c>'s running dash and the native refresher's pulling
/// circle.
/// </summary>
internal sealed class DashedCircle
{
    /// <summary>The dash and the gap, in the pen's thickness, as <see cref="DashStyle"/> counts them. Copied by each style.</summary>
    private readonly double[] _dashes = new double[2];

    private Pen? _pen;
    private SpinnerConfig? _config;
    private double _dash = double.NaN;
    private double _gap = double.NaN;
    private double _offset = double.NaN;

    /// <summary>
    /// Strokes <paramref name="config"/>'s circle with <paramref name="brush"/>, its <c>stroke-width</c> and
    /// <c>stroke-linecap</c>, and the dash given, in the <c>viewBox</c>'s units. A dash of 0 or less draws nothing, as an SVG
    /// stroke's doesn't with a butt cap.
    /// </summary>
    public void Draw(DrawingContext context, IBrush brush, SpinnerConfig config, double dash, double gap, double offset)
    {
        if (dash <= 0 || config.StrokeWidth <= 0)
        {
            return;
        }

        if (_pen is null || !ReferenceEquals(_pen.Brush, brush) || _config != config)
        {
            _pen = new Pen(brush, config.StrokeWidth, lineCap: config.LineCap);
            _config = config;
            _dash = _gap = _offset = double.NaN;
        }

        if (dash != _dash || gap != _gap || offset != _offset)
        {
            _dash = dash;
            _gap = gap;
            _offset = offset;
            _dashes[0] = dash / config.StrokeWidth;
            _dashes[1] = gap / config.StrokeWidth;
            _pen.DashStyle = new ImmutableDashStyle(_dashes, offset / config.StrokeWidth);
        }

        context.DrawEllipse(null, _pen, config.Center, config.Radius, config.Radius);
    }
}
