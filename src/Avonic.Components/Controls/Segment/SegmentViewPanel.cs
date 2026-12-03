using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-segment-view</c>'s <c>display: flex</c> row of contents, each <c>width: 100%</c> of the view and as high as the
/// view, with a snap point at each, as <c>scroll-snap-align: center</c> gives.
/// </summary>
public sealed class SegmentViewPanel : Panel, IScrollSnapPointsInfo
{
    private double _pageWidth;

    /// <summary>Initializes a new instance of the <see cref="SegmentViewPanel"/> class.</summary>
    public SegmentViewPanel()
    {
        // overflow-x: hidden with swiping off: a wheel that a content didn't take doesn't page the view either. Here, below the
        // view's scroller, so that a content's own vertical scroll still has it first.
        AddHandler(PointerWheelChangedEvent, (_, e) => e.Handled |= this.FindAncestorOfType<AvonicSegmentView>() is { CanSwipe: false });
    }

    /// <summary>The view's width, which a scroller around this panel doesn't pass on.</summary>
    private double Page(Size available) =>
        this.FindAncestorOfType<AvonicSegmentView>()?.PageWidth is { } page && double.IsFinite(page) ? page
        : double.IsFinite(available.Width) ? available.Width : 0;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var page = Page(availableSize);
        var height = 0.0;
        foreach (var child in Children)
        {
            child.Measure(new Size(page, availableSize.Height));
            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new Size(page * Children.Count, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var page = Children.Count == 0 ? 0 : finalSize.Width / Children.Count;
        for (var i = 0; i < Children.Count; i++)
        {
            Children[i].Arrange(new Rect(i * page, 0, page, finalSize.Height));
        }

        if (page != _pageWidth)
        {
            _pageWidth = page;
            HorizontalSnapPointsChanged?.Invoke(this, new RoutedEventArgs());
        }

        return finalSize;
    }

    /// <summary>Whether the horizontal snap points are a page apart. <see langword="true"/> by default.</summary>
    public bool AreHorizontalSnapPointsRegular { get; set; } = true;

    /// <summary>Whether the vertical snap points are regular. There are none.</summary>
    public bool AreVerticalSnapPointsRegular { get; set; }

    /// <summary>A snap point in each page, horizontally; none vertically.</summary>
    public IReadOnlyList<double> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment snapPointsAlignment) =>
        orientation == Orientation.Horizontal
            ? Enumerable.Range(0, Children.Count).Select(i => i * _pageWidth + Within(snapPointsAlignment)).ToList()
            : [];

    /// <summary>The page's width between snap points, horizontally, with the offset of one in its page; 0 vertically.</summary>
    public double GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment snapPointsAlignment, out double offset)
    {
        offset = orientation == Orientation.Horizontal ? Within(snapPointsAlignment) : 0;
        return orientation == Orientation.Horizontal ? _pageWidth : 0;
    }

    /// <summary>Where in a page its snap point is.</summary>
    private double Within(SnapPointsAlignment alignment) => alignment switch
    {
        SnapPointsAlignment.Center => _pageWidth / 2,
        SnapPointsAlignment.Far => _pageWidth,
        _ => 0,
    };

    /// <summary>Raised when the page's width changes, which moves the snap points.</summary>
    public event EventHandler<RoutedEventArgs>? HorizontalSnapPointsChanged;

    /// <summary>Never raised: there are no vertical snap points.</summary>
    public event EventHandler<RoutedEventArgs>? VerticalSnapPointsChanged
    {
        add { }
        remove { }
    }
}
