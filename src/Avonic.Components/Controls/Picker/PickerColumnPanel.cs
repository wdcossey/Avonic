using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-picker-column</c>'s <c>.picker-opts</c>: the options one under another, each as wide as the widest
/// (<c>display: block</c>), between three empty rows above and three below, so that the first and the last option can reach the
/// centre; with a snap point at the centre of each option that <c>scroll-snap-align: center</c> gives one: every enabled option,
/// and every option when the column is disabled.
/// </summary>
public sealed class PickerColumnPanel : Panel, IScrollSnapPointsInfo
{
    /// <summary><c>.picker-opts</c>' padding. Its top and bottom are added to the empty rows.</summary>
    public static readonly StyledProperty<Thickness> PaddingProperty =
        Decorator.PaddingProperty.AddOwner<PickerColumnPanel>();

    /// <summary>The height of each of the six <c>.picker-item-empty</c> rows.</summary>
    public static readonly StyledProperty<double> EmptyRowHeightProperty =
        AvaloniaProperty.Register<PickerColumnPanel, double>(nameof(EmptyRowHeight));

    /// <summary>The number of empty rows on each side, as Ionic renders them.</summary>
    internal const int EmptyRows = 3;

    private IReadOnlyList<double> _snapPoints = [];
    private IReadOnlyList<double> _snapTops = [];
    private IReadOnlyList<double> _snapBottoms = [];

    static PickerColumnPanel()
    {
        AffectsMeasure<PickerColumnPanel>(PaddingProperty, EmptyRowHeightProperty);
    }

    /// <summary><c>.picker-opts</c>' padding. Its top and bottom are added to the empty rows.</summary>
    public Thickness Padding
    {
        get => GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>The height of each of the six <c>.picker-item-empty</c> rows, three above the options and three below.</summary>
    public double EmptyRowHeight
    {
        get => GetValue(EmptyRowHeightProperty);
        set => SetValue(EmptyRowHeightProperty, value);
    }

    /// <summary>Where the options start: the padding and the three empty rows.</summary>
    internal double Top => Padding.Top + EmptyRows * EmptyRowHeight;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0.0;
        var height = 0.0;
        var inner = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (var child in Children)
        {
            child.Measure(inner);
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
        }

        return new Size(width + Padding.Left + Padding.Right, height + Top + Padding.Bottom + EmptyRows * EmptyRowHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var y = Top;
        var width = Math.Max(0, finalSize.Width - Padding.Left - Padding.Right);
        foreach (var child in Children)
        {
            var height = child.DesiredSize.Height;
            child.Arrange(new Rect(Padding.Left, y, width, height));
            y += height;
        }

        UpdateSnapPoints();
        return finalSize;
    }

    /// <summary>Called by the column when what snaps may have changed: an option's or the column's <c>disabled</c>.</summary>
    internal void UpdateSnapPoints()
    {
        var column = this.FindAncestorOfType<AvonicPickerColumn>();
        var columnDisabled = column is { IsEffectivelyEnabled: false };
        var points = new List<double>();
        var tops = new List<double>();
        var bottoms = new List<double>();
        foreach (var child in Children)
        {
            if (child is AvonicPickerColumnOption option && child.IsVisible && (columnDisabled || option.IsEnabled))
            {
                points.Add(child.Bounds.Y + child.Bounds.Height / 2);
                tops.Add(child.Bounds.Top);
                bottoms.Add(child.Bounds.Bottom);
            }
        }

        var changed = !points.SequenceEqual(_snapPoints) || !tops.SequenceEqual(_snapTops);
        _snapPoints = points;
        _snapTops = tops;
        _snapBottoms = bottoms;
        if (changed)
        {
            VerticalSnapPointsChanged?.Invoke(this, new RoutedEventArgs());
        }
    }

    /// <summary>The centres that snap, in the panel's own coordinates, which are the scroller's content's.</summary>
    internal IReadOnlyList<double> SnapCentres => _snapPoints;

    /// <inheritdoc/>
    public bool AreHorizontalSnapPointsRegular { get; set; }

    /// <inheritdoc/>
    public bool AreVerticalSnapPointsRegular { get; set; }

    /// <inheritdoc/>
    public IReadOnlyList<double> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment snapPointsAlignment)
    {
        if (orientation == Orientation.Horizontal)
        {
            return [];
        }

        return snapPointsAlignment switch
        {
            SnapPointsAlignment.Center => _snapPoints,
            SnapPointsAlignment.Near => _snapTops,
            _ => _snapBottoms,
        };
    }

    /// <inheritdoc/>
    public double GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment snapPointsAlignment, out double offset)
    {
        offset = 0;
        return 0;
    }

    /// <inheritdoc/>
    public event EventHandler<RoutedEventArgs>? HorizontalSnapPointsChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public event EventHandler<RoutedEventArgs>? VerticalSnapPointsChanged;
}
