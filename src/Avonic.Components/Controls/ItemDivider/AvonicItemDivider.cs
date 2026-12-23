using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-item-divider</c>: a heading row between items, with start, default and end content, that can
/// stay at the top of what's scrolling.
/// </summary>
[TemplatePart("PART_Start", typeof(ContentPresenter))]
[TemplatePart("PART_Inner", typeof(Border))]
[TemplatePart("PART_Container", typeof(ContentPresenter))]
[TemplatePart("PART_End", typeof(ContentPresenter))]
public class AvonicItemDivider : TemplatedControl, IItemHost
{
    /// <summary><c>z-index: 100</c>. There's no variable for it.</summary>
    private const int StickyZIndex = 100;

    /// <summary>Ionic <c>color</c>.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicItemDivider>();

    /// <summary>
    /// Ionic <c>sticky</c>: the divider stays at the top of what's scrolling, until the end of its parent or until
    /// the next sticky divider covers it.
    /// </summary>
    public static readonly StyledProperty<bool> StickyProperty =
        AvaloniaProperty.Register<AvonicItemDivider, bool>(nameof(Sticky));

    /// <summary>Ionic's default slot.</summary>
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AvonicItemDivider, object?>(nameof(Content));

    /// <summary>Defines the <see cref="ContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<AvonicItemDivider, IDataTemplate?>(nameof(ContentTemplate));

    /// <summary>Ionic's <c>start</c> slot.</summary>
    public static readonly StyledProperty<object?> StartContentProperty =
        AvaloniaProperty.Register<AvonicItemDivider, object?>(nameof(StartContent));

    /// <summary>Defines the <see cref="StartContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> StartContentTemplateProperty =
        AvaloniaProperty.Register<AvonicItemDivider, IDataTemplate?>(nameof(StartContentTemplate));

    /// <summary>Ionic's <c>end</c> slot.</summary>
    public static readonly StyledProperty<object?> EndContentProperty =
        AvaloniaProperty.Register<AvonicItemDivider, object?>(nameof(EndContent));

    /// <summary>Defines the <see cref="EndContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> EndContentTemplateProperty =
        AvaloniaProperty.Register<AvonicItemDivider, IDataTemplate?>(nameof(EndContentTemplate));

    private readonly TranslateTransform _stickyOffset = new();
    private readonly List<AvonicList> _listsInTheWay = [];
    private Visual? _inParent;
    private ScrollViewer? _scrollViewer;
    private readonly StyleValue<ITransform?> _transform = new();
    private readonly StyleValue<int> _zIndex = new();
    private IDisposable? _containerZIndexFrame;

    /// <summary>Initializes a new instance of the <see cref="AvonicItemDivider"/> class.</summary>
    public AvonicItemDivider()
    {
        // Behaviour, so it doesn't depend on the theme, at style priority, as CSS is. Bound once, before any style, so that an
        // app's style still wins when sticky turns on after it.
        Bind(RenderTransformProperty, _transform, BindingPriority.Style);
        Bind(ZIndexProperty, _zIndex, BindingPriority.Style);
    }

    /// <summary>
    /// The color to use from your application's color palette. Default options are: <c>"primary"</c>, <c>"secondary"</c>,
    /// <c>"tertiary"</c>, <c>"success"</c>, <c>"warning"</c>, <c>"danger"</c>, <c>"light"</c>, <c>"medium"</c>, and
    /// <c>"dark"</c>. For more information on colors, see
    /// <see href="https://ionicframework.com/docs/theming/basics">theming</see>.
    /// </summary>
    public string? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>
    /// <para>
    /// When it's set to <see langword="true"/>, the item-divider will stay visible when it reaches the top of the viewport
    /// until the next <see cref="AvonicItemDivider"/> replaces it.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Ionic relies on CSS's <c>position: sticky</c>; Avonic moves the divider with a render transform, in the nearest
    /// <see cref="ScrollViewer"/>. In a virtualising list, the items need to be data with an item template, not controls.
    /// </remarks>
    public bool Sticky
    {
        get => GetValue(StickyProperty);
        set => SetValue(StickyProperty, value);
    }

    /// <summary>Content is placed between the named slots if provided without a slot.</summary>
    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>The data template for <see cref="Content"/>.</summary>
    public IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <summary>Content is placed to the left of the divider text in LTR, and to the right in RTL.</summary>
    public object? StartContent
    {
        get => GetValue(StartContentProperty);
        set => SetValue(StartContentProperty, value);
    }

    /// <summary>The data template for <see cref="StartContent"/>.</summary>
    public IDataTemplate? StartContentTemplate
    {
        get => GetValue(StartContentTemplateProperty);
        set => SetValue(StartContentTemplateProperty, value);
    }

    /// <summary>Content is placed to the right of the divider text in LTR, and to the left in RTL.</summary>
    public object? EndContent
    {
        get => GetValue(EndContentProperty);
        set => SetValue(EndContentProperty, value);
    }

    /// <summary>The data template for <see cref="EndContent"/>.</summary>
    public IDataTemplate? EndContentTemplate
    {
        get => GetValue(EndContentTemplateProperty);
        set => SetValue(EndContentTemplateProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == StickyProperty && VisualRoot is not null)
        {
            UpdateSticking();
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateSticking();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        StopSticking();
    }

    // ── position: sticky ─────────────────────────────────────────────────────────────────────

    private void UpdateSticking()
    {
        StopSticking();
        if (!Sticky)
        {
            return;
        }

        // What's beside the divider, and what it has to be drawn above, is the presenter's if it has one.
        _inParent = AvonicList.ContainerOf(this);
        if (AvonicList.IsStuckCopy(_inParent))
        {
            // The list's copy of a recycled row, which the list sticks.
            _inParent = null;
            return;
        }

        // A virtualising panel recycles the row once its place is above the top, so the list sticks a copy then.
        AvonicList.WatchStickyRow(_inParent);
        FindScrollport();

        // Through the values bound in the constructor, which an app's value or style beats.
        _transform.Set(_stickyOffset);
        _zIndex.Set(StickyZIndex);
        if (_inParent != this)
        {
            // An items control's wrapper, which is what the panel sorts, and isn't in the DOM: it takes the divider's own
            // z-index, so that an app's value or style for the divider reaches it, as it does a divider that isn't wrapped.
            _containerZIndexFrame = _inParent.Bind(ZIndexProperty, this.GetObservable(ZIndexProperty), BindingPriority.Style);
        }

        if (_scrollViewer is not null)
        {
            LayoutUpdated += OnLayoutUpdated;
        }

        UpdateStickyOffset();
    }

    private void StopSticking()
    {
        LayoutUpdated -= OnLayoutUpdated;
        _transform.Clear();
        _zIndex.Clear();
        _containerZIndexFrame?.Dispose();
        _containerZIndexFrame = null;
        _inParent = null;
        _scrollViewer = null;
        _listsInTheWay.Clear();
    }

    /// <summary>A scroll is a change of arrangement, so a layout pass is the one thing that follows every cause.</summary>
    private void OnLayoutUpdated(object? sender, EventArgs e) => UpdateStickyOffset();

    /// <summary>
    /// Moves the drawing, not the layout, as <c>position: sticky</c> does: at the top of the scrollport, but
    /// never above where it would be, and never out of its parent.
    /// </summary>
    private void UpdateStickyOffset()
    {
        var offset = 0.0;
        if (_inParent?.GetVisualParent() is { } parent && _scrollViewer is { } scrollViewer && !IsInAnInsetList())
        {
            // Bounds don't include this control's own transform, or its margin.
            var top = Bounds.Top;
            for (Visual? visual = this; visual != _inParent && visual is not null;)
            {
                visual = visual.GetVisualParent();
                top += visual?.Bounds.Top ?? 0;
            }

            if (parent.TranslatePoint(new Point(0, top), scrollViewer) is { } natural)
            {
                // Measured: the border box reaches the top of the scroller's padding, whatever its own margin, but the
                // bottom margin stays in the parent.
                var toParentEnd = parent.Bounds.Height - top - Bounds.Height - Margin.Bottom;
                offset = Math.Min(ContentUtils.GetScrollportTop(scrollViewer) - natural.Y, toParentEnd);
                offset = Math.Max(offset, 0);
            }
        }

        _stickyOffset.Y = offset;
    }

    /// <summary>What scrolls, and the lists before it, once per attach, because the offset runs on every layout pass.</summary>
    private void FindScrollport()
    {
        foreach (var ancestor in this.GetVisualAncestors())
        {
            if (ancestor is ScrollViewer scrollViewer)
            {
                _scrollViewer = scrollViewer;
                return;
            }

            if (ancestor is AvonicList list)
            {
                _listsInTheWay.Add(list);
            }
        }
    }

    /// <summary>
    /// An inset list has <c>overflow: hidden</c>, so it's the divider's scrollport, and it never scrolls. Measured:
    /// the divider just moves with the page.
    /// </summary>
    private bool IsInAnInsetList()
    {
        foreach (var list in _listsInTheWay)
        {
            if (list.Inset)
            {
                return true;
            }
        }

        return false;
    }
}
