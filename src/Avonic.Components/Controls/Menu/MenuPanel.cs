using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// The menu's host as <c>menu.md.css</c> places <c>.menu-inner</c> in it: <c>position: absolute; top: 0; bottom: 0</c> at the left
/// edge, or the right with <see cref="IsEndSide"/>, <c>--width</c> by <c>--height</c> within <c>--min-*</c> and <c>--max-*</c>. Each
/// size is a number (px) or a CSS string, read by <see cref="CssLength.Read(object?, double, Size)"/>: a
/// percentage of the host, <c>px</c>, <c>vw</c> and <c>vh</c> of the top level, <c>calc()</c>, <c>min()</c>, or <c>auto</c>. A width of
/// <c>auto</c> is shrink-to-fit, the content's max-content at most the host's width; a height of <c>auto</c> is the host's, as
/// <c>top: 0; bottom: 0</c> makes it. The maximum applies and then the minimum, which wins, as in CSS. It's laid out left to right,
/// so its side is physical, as <c>isEndSide</c> is.
/// </summary>
/// <remarks>
/// The host is <c>position: absolute</c>, so it adds nothing to its container's size: measured with no limit on an axis (in a
/// scroller), it asks for nothing on that axis, and only the main content sizes the container (#302). It's arranged at the sizes
/// read against the box it's given, and the content is measured again at that size there, so that what it lays out from its
/// measure (text that wraps, a grid's columns) fits the box it's shown in. On such an axis the panel measures the content at the
/// box it was last arranged in, so that the arrange's measure changes nothing and the layout settles. Beside the main content in
/// a split pane (<see cref="IsPaneVisible"/>, <c>position: relative</c>), it's in the row, and asks for its content's size.
/// </remarks>
public class MenuPanel : Panel
{
    /// <summary>Defines the <see cref="ContentWidth"/> property.</summary>
    public static readonly StyledProperty<object?> ContentWidthProperty =
        AvaloniaProperty.Register<MenuPanel, object?>(nameof(ContentWidth));

    /// <summary>Defines the <see cref="ContentMinWidth"/> property.</summary>
    public static readonly StyledProperty<object?> ContentMinWidthProperty =
        AvaloniaProperty.Register<MenuPanel, object?>(nameof(ContentMinWidth));

    /// <summary>Defines the <see cref="ContentMaxWidth"/> property.</summary>
    public static readonly StyledProperty<object?> ContentMaxWidthProperty =
        AvaloniaProperty.Register<MenuPanel, object?>(nameof(ContentMaxWidth));

    /// <summary>Defines the <see cref="ContentHeight"/> property.</summary>
    public static readonly StyledProperty<object?> ContentHeightProperty =
        AvaloniaProperty.Register<MenuPanel, object?>(nameof(ContentHeight));

    /// <summary>Defines the <see cref="ContentMinHeight"/> property.</summary>
    public static readonly StyledProperty<object?> ContentMinHeightProperty =
        AvaloniaProperty.Register<MenuPanel, object?>(nameof(ContentMinHeight));

    /// <summary>Defines the <see cref="ContentMaxHeight"/> property.</summary>
    public static readonly StyledProperty<object?> ContentMaxHeightProperty =
        AvaloniaProperty.Register<MenuPanel, object?>(nameof(ContentMaxHeight));

    /// <summary>The content is at the right edge: Ionic's <c>isEndSide</c>, physical.</summary>
    public static readonly StyledProperty<bool> IsEndSideProperty =
        AvaloniaProperty.Register<MenuPanel, bool>(nameof(IsEndSide));

    /// <summary>
    /// Shown beside the main content by a split pane (Ionic's <c>menu-pane-visible</c>, where the host is <c>position: relative</c>,
    /// a flex item): it asks for its content's size on an axis it's measured with no limit, where an absolute menu asks for none.
    /// </summary>
    public static readonly StyledProperty<bool> IsPaneVisibleProperty =
        AvaloniaProperty.Register<MenuPanel, bool>(nameof(IsPaneVisible));

    // The widest child's max-content, from the last measure: a width of auto in the arrange.
    private double _maxContentWidth;

    // The box the content was last arranged in: what it's measured at on an axis the panel is measured with no limit, so that the
    // arrange, which measures it at its box, finds it already measured there and the layout settles (#302).
    private Size? _arranged;

    static MenuPanel()
    {
        AffectsMeasure<MenuPanel>(ContentWidthProperty, ContentMinWidthProperty, ContentMaxWidthProperty, ContentHeightProperty,
            ContentMinHeightProperty, ContentMaxHeightProperty, IsPaneVisibleProperty);
        AffectsArrange<MenuPanel>(IsEndSideProperty);
    }

    /// <summary><c>--width</c>.</summary>
    public object? ContentWidth { get => GetValue(ContentWidthProperty); set => SetValue(ContentWidthProperty, value); }

    /// <summary><c>--min-width</c>.</summary>
    public object? ContentMinWidth { get => GetValue(ContentMinWidthProperty); set => SetValue(ContentMinWidthProperty, value); }

    /// <summary><c>--max-width</c>.</summary>
    public object? ContentMaxWidth { get => GetValue(ContentMaxWidthProperty); set => SetValue(ContentMaxWidthProperty, value); }

    /// <summary><c>--height</c>.</summary>
    public object? ContentHeight { get => GetValue(ContentHeightProperty); set => SetValue(ContentHeightProperty, value); }

    /// <summary><c>--min-height</c>.</summary>
    public object? ContentMinHeight { get => GetValue(ContentMinHeightProperty); set => SetValue(ContentMinHeightProperty, value); }

    /// <summary><c>--max-height</c>.</summary>
    public object? ContentMaxHeight { get => GetValue(ContentMaxHeightProperty); set => SetValue(ContentMaxHeightProperty, value); }

    /// <inheritdoc cref="IsEndSideProperty"/>
    public bool IsEndSide { get => GetValue(IsEndSideProperty); set => SetValue(IsEndSideProperty, value); }

    /// <inheritdoc cref="IsPaneVisibleProperty"/>
    public bool IsPaneVisible { get => GetValue(IsPaneVisibleProperty); set => SetValue(IsPaneVisibleProperty, value); }

    private IDisposable? _viewport;

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _viewport = CssLength.MeasureOnViewportChange(this);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _viewport?.Dispose();
        _viewport = null;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = availableSize.Width;
        var height = availableSize.Height;
        var viewport = Viewport(availableSize);
        var (minWidth, maxWidth, minHeight, maxHeight) = Limits(availableSize, viewport);
        var fixedWidth = CssLength.Read(ContentWidth, width, viewport);
        var fixedHeight = CssLength.Read(ContentHeight, height, viewport);

        var desired = default(Size);
        _maxContentWidth = 0;
        foreach (var child in Children)
        {
            double w;
            if (fixedWidth is { } fw)
            {
                w = Clamp(fw, minWidth, maxWidth);
            }
            else
            {
                // Shrink-to-fit: the max-content, at most the room, then the maximum and the minimum.
                child.Measure(Size.Infinity);
                _maxContentWidth = Math.Max(_maxContentWidth, child.DesiredSize.Width);
                w = Clamp(Math.Min(child.DesiredSize.Width, width), minWidth, maxWidth);
            }

            var h = Clamp(fixedHeight ?? (double.IsInfinity(height) ? 0 : height), minHeight, maxHeight);
            if (fixedHeight is null && double.IsInfinity(height))
            {
                child.Measure(new Size(w, double.PositiveInfinity));
                h = Clamp(child.DesiredSize.Height, minHeight, maxHeight);
            }

            desired = new Size(Math.Max(desired.Width, w), Math.Max(desired.Height, h));

            // On an axis with no limit, the box it was arranged in last time, which the arrange will measure it at again unless the
            // room has changed: a measure there now would change its desired size in the arrange, and measure the panel again.
            child.Measure(new Size(
                double.IsInfinity(width) && _arranged is { } byWidth ? byWidth.Width : w,
                double.IsInfinity(height) && _arranged is { } byHeight ? byHeight.Height : h));
        }

        // position: absolute adds nothing to the container on an axis with no limit; beside the content in a pane, its own size.
        var inFlow = IsPaneVisible;
        return new Size(
            double.IsInfinity(width) ? (inFlow ? desired.Width : 0) : width,
            double.IsInfinity(height) ? (inFlow ? desired.Height : 0) : height);
    }

    /// <summary>
    /// Arranges the content at the sizes read against <paramref name="finalSize"/>, the host's box, which is what CSS reads them
    /// against: in a scroller, measured with no height (or no width), a percentage or no height is the host's, not the content's
    /// (#302). The content is measured at that size first, when it was last measured at another, so that it's laid out for the box
    /// it's shown in.
    /// </summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var viewport = Viewport(finalSize);
        var (minWidth, maxWidth, minHeight, maxHeight) = Limits(finalSize, viewport);
        var width = Clamp(CssLength.Read(ContentWidth, finalSize.Width, viewport) ?? Math.Min(_maxContentWidth, finalSize.Width),
            minWidth, maxWidth);
        var height = Clamp(CssLength.Read(ContentHeight, finalSize.Height, viewport) ?? finalSize.Height, minHeight, maxHeight);
        var rect = new Rect(IsEndSide ? finalSize.Width - width : 0, 0, width, height);
        _arranged = rect.Size;
        foreach (var child in Children)
        {
            // Measured at another size, as on an axis with no limit the first time or after the room changed: measured at its box,
            // which measures the panel once more (Avalonia's ChildDesiredSizeChanged), at that box too, and then it's settled.
            if (LayoutInformation.GetPreviousMeasureConstraint(child) != rect.Size)
            {
                child.Measure(rect.Size);

                // Its arrange may be at the same box as last time, which it would skip, laid out for the other measure.
                child.InvalidateArrange();
            }

            child.Arrange(rect);
        }

        return finalSize;
    }

    private Size Viewport(Size room) => TopLevel.GetTopLevel(this)?.ClientSize ?? room;

    /// <summary><c>--min-width</c>, <c>--max-width</c>, <c>--min-height</c> and <c>--max-height</c> against <paramref name="room"/>.</summary>
    private (double MinWidth, double MaxWidth, double MinHeight, double MaxHeight) Limits(Size room, Size viewport) => (
        CssLength.Read(ContentMinWidth, room.Width, viewport) ?? 0,
        CssLength.Read(ContentMaxWidth, room.Width, viewport) ?? double.PositiveInfinity,
        CssLength.Read(ContentMinHeight, room.Height, viewport) ?? 0,
        CssLength.Read(ContentMaxHeight, room.Height, viewport) ?? double.PositiveInfinity);

    private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(value, max));
}
