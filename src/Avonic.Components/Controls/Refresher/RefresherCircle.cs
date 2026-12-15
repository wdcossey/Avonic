using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Avonic.Components.Controls;

/// <summary>
/// The pulling circle of md's native refresher, drawn from the same config as <see cref="AvonicSpinner"/>'s <c>circular</c>:
/// <c>viewBox="24 24 48 48"</c>, a circle at 48, 48 of radius 20, a stroke of 5.6, its dash from 3 o'clock, clockwise. A part of
/// <see cref="AvonicRefresherContent"/>'s template: the pulling icon's circle, whose animation is set to <c>none</c>, so the pull
/// sets its dash. The refreshing icon's circle runs, so it's an <see cref="AvonicSpinner"/>, with an <c>animation-delay</c>.
/// </summary>
public sealed class RefresherCircle : Control
{
    /// <summary>The stroke's colour: the spinner's <c>currentColor</c>.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<RefresherCircle>();

    private double _dash = RefresherPullFrame.BaseCircleDash;

    /// <summary>The circle, whose pen's dash follows the pull, rather than a geometry each time it's drawn (#351).</summary>
    private readonly DashedCircle _circle = new();

    static RefresherCircle()
    {
        AffectsRender<RefresherCircle>(ForegroundProperty);
    }

    /// <inheritdoc cref="ForegroundProperty"/>
    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>The <c>circle</c>'s <c>stroke-dasharray</c> dash, in the <c>viewBox</c>'s units.</summary>
    internal double Dash
    {
        get => _dash;
        set
        {
            if (_dash != value)
            {
                _dash = value;
                InvalidateVisual();
            }
        }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new NoneAutomationPeer(this);

    /// <summary>The <c>svg</c> spinner draws by position, so a right-to-left ancestor doesn't mirror it.</summary>
    protected override bool BypassFlowDirectionPolicies => true;

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0 || Foreground is not { } brush)
        {
            return;
        }

        // stroke-dasharray: <dash>, 200px from the circle's start, with no offset.
        var config = SpinnerConfigs.Get(SpinnerName.Circular);
        using (context.PushTransform(SpinnerFrame.Transform(config, new SpinnerElementFrame(0, 0, 1, 1, 0, null), size)))
        {
            _circle.Draw(context, brush, config, _dash, SpinnerFrame.CircularGap, 0);
        }
    }
}
