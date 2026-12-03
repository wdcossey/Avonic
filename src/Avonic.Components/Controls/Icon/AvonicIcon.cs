using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Automation.Peers;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.Threading;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionicons' <c>ion-icon</c>. A box <c>1em</c> square showing one SVG, in the current text colour, or, with no SVG, its
/// <see cref="Content"/>: a glyph from an icon font, as ionicons 8.1.0's default slot.
/// </summary>
/// <remarks>
/// It draws the SVG itself, so it has no template. Ionic's only inner element, <c>.icon-inner</c>, carries the RTL flip and
/// centres the slot; here a <see cref="ContentPresenter"/> made when there's content does both. See
/// <c>docs/components/ion-icon/README.md</c>.
/// </remarks>
public class AvonicIcon : Control
{
    // ── Ionic constants (icon.css, at the browser's 16 px rem) ───────────────────────────────

    internal const double SmallSize = 18;   // 1.125rem
    internal const double LargeSize = 32;   // 2rem
    internal const double DefaultStrokeWidth = 32; // var(--ionicon-stroke-width, 32px)

    internal const string StrokeWidthKey = "Avonic.Icon.IoniconStrokeWidth";

    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Ionic's <c>name</c>, such as <c>chevron-forward</c>. Renamed because
    /// <see cref="StyledElement.Name"/> already exists.
    /// </summary>
    public static readonly StyledProperty<string?> IconNameProperty =
        AvaloniaProperty.Register<AvonicIcon, string?>(nameof(IconName));

    /// <summary>Ionic's <c>md</c>: which icon to use on md mode. Beats <see cref="IconName"/>.</summary>
    public static readonly StyledProperty<string?> MdProperty =
        AvaloniaProperty.Register<AvonicIcon, string?>(nameof(Md));

    /// <summary>Ionic's <c>icon</c>: a name, or a source if it contains <c>/</c> or <c>.</c>.</summary>
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<AvonicIcon, string?>(nameof(Icon));

    /// <summary>
    /// Ionic's <c>src</c>: an <c>avares://</c> or <c>data:image/svg+xml</c> source. Anything else is blank.
    /// </summary>
    public static readonly StyledProperty<string?> SrcProperty =
        AvaloniaProperty.Register<AvonicIcon, string?>(nameof(Src));

    /// <summary>Ionic's <c>color</c>. Beats <see cref="Foreground"/>, as <c>!important</c> does.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicIcon>();

    /// <summary>Ionic's <c>size</c>. Beats <see cref="FontSize"/>, as <c>!important</c> does.</summary>
    public static readonly StyledProperty<IconSize?> SizeProperty =
        AvaloniaProperty.Register<AvonicIcon, IconSize?>(nameof(Size));

    /// <summary>
    /// Ionic's <c>flipRtl</c>: whether to mirror in right-to-left layouts. By default, only arrows and
    /// chevrons do.
    /// </summary>
    public static readonly StyledProperty<bool?> FlipRtlProperty =
        AvaloniaProperty.Register<AvonicIcon, bool?>(nameof(FlipRtl));

    /// <summary>Ionic's <c>currentColor</c>. Inherited.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<AvonicIcon>();

    /// <summary>Ionic's <c>1em</c>: the size of the box. Inherited.</summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner<AvonicIcon>();

    /// <summary>
    /// For themes: set on a host, the <c>font-size</c> its <c>::slotted(ion-icon)</c> rule gives the icons that are its own children,
    /// per state in the host's own <c>ControlTheme</c>. Not inherited, as <c>::slotted</c> reaches only the slot's children. NaN, the
    /// default, gives nothing.
    /// </summary>
    public static readonly AttachedProperty<double> SlotFontSizeProperty =
        AvaloniaProperty.RegisterAttached<AvonicIcon, Control, double>("SlotFontSize", double.NaN);

    /// <summary>
    /// Ionic's default slot (ionicons 8.1.0): shown only while there's no SVG, centred both ways in the box and overflowing it
    /// evenly, in the icon's colour and at the icon's size, which beats a font size the content sets, as
    /// <c>::slotted(*) { font-size: inherit !important }</c> does. Usually a <see cref="TextBlock"/> in an icon font.
    /// </summary>
    public static readonly StyledProperty<object?> ContentProperty =
        ContentControl.ContentProperty.AddOwner<AvonicIcon>();

    private SvgArtwork _artwork = SvgArtwork.Empty;
    private ContentPresenter? _slot;
    private readonly StyleValue<double> _slottedFontSize = new();
    private IDisposable? _slottedFontSizeBinding;
    private string? _iconName;
    private double _strokeWidth = DefaultStrokeWidth;
    private IDisposable? _strokeWidthSubscription;
    private readonly StyleValue<double> _slotFontSize = new();
    private IDisposable? _slotFontSizeSubscription;
    private IDisposable? _slotFontSizeBinding;

    static AvonicIcon()
    {
        AffectsMeasure<AvonicIcon>(FontSizeProperty, SizeProperty);
        AffectsRender<AvonicIcon>(ForegroundProperty, ColorProperty, ColorPalette.BaseProperty, FlipRtlProperty, FlowDirectionProperty);

        // display: inline-block. A 1em box at the start of its parent, rather than stretching to fill it.
        HorizontalAlignmentProperty.OverrideDefaultValue<AvonicIcon>(HorizontalAlignment.Left);
        VerticalAlignmentProperty.OverrideDefaultValue<AvonicIcon>(VerticalAlignment.Top);

        // contain: layout style (8.1.0; strict before) doesn't clip, so a slotted glyph wider than the box shows. The SVG's
        // overflow: hidden still clips the SVG: Render clips it.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicIcon>(false);

        ContentProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.UpdateSlot());

        IconNameProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.LoadIcon());
        MdProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.LoadIcon());
        IconProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.LoadIcon());
        SrcProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.LoadIcon());

        SizeProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.UpdatePseudoClasses());
        FlipRtlProperty.Changed.AddClassHandler<AvonicIcon>((icon, _) => icon.UpdatePseudoClasses());
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicIcon"/> class.</summary>
    public AvonicIcon()
    {
        // Before any style: see OnPropertyChanged.
        _slotFontSizeBinding = Bind(FontSizeProperty, _slotFontSize, BindingPriority.Style);
    }

    /// <summary>Gets the value of the <see cref="SlotFontSizeProperty"/> attached property on an element.</summary>
    /// <param name="host">The element.</param>
    /// <returns>The value.</returns>
    public static double GetSlotFontSize(Control host) => host.GetValue(SlotFontSizeProperty);

    /// <summary>Sets the value of the <see cref="SlotFontSizeProperty"/> attached property on an element.</summary>
    /// <param name="host">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetSlotFontSize(Control host, double value) => host.SetValue(SlotFontSizeProperty, value);

    /// <inheritdoc cref="IconNameProperty"/>
    public string? IconName
    {
        get => GetValue(IconNameProperty);
        set => SetValue(IconNameProperty, value);
    }

    /// <inheritdoc cref="MdProperty"/>
    public string? Md
    {
        get => GetValue(MdProperty);
        set => SetValue(MdProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="SrcProperty"/>
    public string? Src
    {
        get => GetValue(SrcProperty);
        set => SetValue(SrcProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public string? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public IconSize? Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="FlipRtlProperty"/>
    public bool? FlipRtl
    {
        get => GetValue(FlipRtlProperty);
        set => SetValue(FlipRtlProperty, value);
    }

    /// <inheritdoc cref="ForegroundProperty"/>
    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <inheritdoc cref="FontSizeProperty"/>
    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <inheritdoc cref="ContentProperty"/>
    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// Ionicons' <c>addIcons</c>: makes each source available by name. It beats a bundled icon of the
    /// same name, and the first registration of a name wins. A camelCase key also registers in kebab-case.
    /// Call it on the UI thread.
    /// </summary>
    public static void AddIcons(IReadOnlyDictionary<string, string> icons)
    {
        Dispatcher.UIThread.VerifyAccess();
        IconStore.AddIcons(icons);
    }

    /// <summary>Avalonia mirrors drawing under a right-to-left ancestor. Ionic doesn't, so opt out.</summary>
    protected override bool BypassFlowDirectionPolicies => true;

    /// <summary><c>role="img"</c>. <c>AutomationProperties.Name</c> is Ionic's <c>aria-label</c>.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new IconAutomationPeer(this);

    private sealed class IconAutomationPeer(AvonicIcon owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string GetClassNameCore() => nameof(AvonicIcon);

        /// <summary><c>role="img"</c>'s children are presentational, so a slotted glyph's text isn't read.</summary>
        protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() => null;
    }

    /// <summary>
    /// <c>svgContent ? .icon-inner with the SVG : .icon-inner with a &lt;slot&gt;</c>. A failed or unknown icon gives
    /// <see cref="SvgArtwork.Empty"/>, Ionic's empty <c>svgContent</c>, so the slot shows.
    /// </summary>
    private bool HasSvg => !ReferenceEquals(_artwork, SvgArtwork.Empty);

    /// <summary>The presenter for <see cref="Content"/>, made the first time there's content, so an icon with none costs nothing.</summary>
    private void UpdateSlot()
    {
        if (_slot is null)
        {
            if (Content is null)
            {
                return;
            }

            _slot = new ContentPresenter();
            LogicalChildren.Add(_slot);
            VisualChildren.Add(_slot);
        }

        _slot.Content = Content;

        // ::slotted(*) { font-size: inherit !important }: an element in the slot takes the icon's size over its own. Through a
        // binding at animation priority, the one above a local value. A string's TextBlock inherits it from the presenter.
        _slottedFontSizeBinding?.Dispose();
        _slottedFontSizeBinding = Content is Control child
            ? child.Bind(TextElement.FontSizeProperty, _slottedFontSize, BindingPriority.Animation)
            : null;

        UpdateSlotState();
        InvalidateMeasure();
    }

    /// <summary>What the slot takes from the icon: visible without an SVG, its size, its colour and the RTL flip.</summary>
    private void UpdateSlotState()
    {
        if (_slot is null)
        {
            return;
        }

        _slot.IsVisible = !HasSvg;
        _slot.SetValue(TextElement.FontSizeProperty, EffectiveSize);
        _slottedFontSize.Set(EffectiveSize);

        // :host(.ion-color) { color: var(--ion-color-base) !important }, inherited by the slot.
        if (!string.IsNullOrEmpty(Color) && ColorPalette.GetBase(this) is { } baseBrush)
        {
            _slot.SetValue(TextElement.ForegroundProperty, baseBrush);
        }
        else
        {
            _slot.ClearValue(TextElement.ForegroundProperty);
        }

        // :host(.flip-rtl):host-context([dir='rtl']) .icon-inner { transform: scaleX(-1) }. The slot is centred in the box, so
        // its own centre is the box's.
        _slot.RenderTransform = FlowDirection == FlowDirection.RightToLeft && ShouldBeFlippable ? new ScaleTransform(-1, 1) : null;
    }

    private double EffectiveSize => Size switch
    {
        IconSize.Small => SmallSize,
        IconSize.Large => LargeSize,
        _ => FontSize,
    };

    /// <summary>
    /// <c>flipRtl || shouldAutoFlip</c>. Uses the name even if <see cref="Src"/> supplies the artwork.
    /// </summary>
    private bool ShouldBeFlippable =>
        FlipRtl == true ||
        (FlipRtl != false && _iconName is not null && (_iconName.Contains("arrow") || _iconName.Contains("chevron")));

    /// <summary><c>loadIcon</c>, with the order from <c>getUrl</c>.</summary>
    private void LoadIcon()
    {
        _iconName = IconResolver.GetName(IconName, Icon, Md);

        var artwork =
            IconResolver.GetSrc(Src) is { } src ? IconStore.GetSource(src) :
            _iconName is not null ? IconStore.GetNamed(_iconName) :
            IconResolver.GetSrc(Icon) is { } iconSrc ? IconStore.GetSource(iconSrc) :
            null;

        // `if (url)`: a change to no icon at all leaves the last one showing.
        if (artwork is not null)
        {
            _artwork = artwork;

            _strokeWidthSubscription?.Dispose();
            _strokeWidthSubscription = null;
            if (artwork.UsesStrokeWidthVariable)
            {
                _strokeWidthSubscription = this.GetResourceObservable(StrokeWidthKey).Subscribe(new Avalonia.Reactive.AnonymousObserver<object?>(value =>
                {
                    _strokeWidth = value is double width ? width : DefaultStrokeWidth;
                    InvalidateVisual();
                }));
            }
        }

        UpdatePseudoClasses();
        InvalidateVisual();
    }

    /// <summary>
    /// <c>::slotted(ion-icon) { font-size }</c> in a host's CSS: the host's <see cref="SlotFontSizeProperty"/>, given to this
    /// while it's the host's own child, worked out from its logical parent, as <see cref="AvonicImg"/>'s <c>:in-avatar</c> is. So a
    /// host's state can change it with no rule in <c>Styles/</c>, which every element pays for. Not as a rule in the icon's own
    /// <c>ControlTheme</c>: one with a pseudoclass beats an app's plain style, and an app's style beats a <c>::slotted</c> rule.
    /// </summary>
    /// <remarks>
    /// Through the binding the constructor made, at style priority, so that an app's style, applied after, beats it: of two
    /// values at one priority the later wins. Taken away while there's no size, as a binding that gives nothing gives the
    /// default, not the inherited <c>font-size</c>, and made again when there is one, which then beats an app's style that was
    /// already there: only for an icon moved into a host from another parent, or a host whose size comes after its icon is styled.
    /// </remarks>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_slot is not null &&
            (change.Property == FontSizeProperty || change.Property == ColorProperty ||
             change.Property == ColorPalette.BaseProperty || change.Property == FlowDirectionProperty))
        {
            UpdateSlotState();
        }

        if (change.Property == ParentProperty)
        {
            _slotFontSizeSubscription?.Dispose();
            _slotFontSizeSubscription = null;
            if (Parent is Control host)
            {
                _slotFontSizeSubscription = host.GetObservable(SlotFontSizeProperty)
                    .Subscribe(new Avalonia.Reactive.AnonymousObserver<double>(OnSlotFontSize));
            }
            else
            {
                OnSlotFontSize(double.NaN);
            }
        }
    }

    private void OnSlotFontSize(double size)
    {
        if (double.IsNaN(size))
        {
            _slotFontSizeBinding?.Dispose();
            _slotFontSizeBinding = null;
            return;
        }

        _slotFontSize.Set(size);
        _slotFontSizeBinding ??= Bind(FontSizeProperty, _slotFontSize, BindingPriority.Style);
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":size-small", Size == IconSize.Small);
        PseudoClasses.Set(":size-large", Size == IconSize.Large);
        PseudoClasses.Set(":flip-rtl", ShouldBeFlippable);
        UpdateSlotState();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // .icon-inner is a flex box with the slot's content as its item: as wide and tall as its content, overflowing the box.
        _slot?.Measure(Avalonia.Size.Infinity);
        return new(EffectiveSize, EffectiveSize);
    }

    /// <summary><c>align-items: center; justify-content: center</c>, which overflows both sides evenly.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_slot is not null)
        {
            var content = _slot.DesiredSize;
            _slot.Arrange(new Rect((finalSize.Width - content.Width) / 2, (finalSize.Height - content.Height) / 2, content.Width, content.Height));
        }

        return finalSize;
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        var bounds = Bounds.Size;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        // Ionic's host is a box, so all of it takes input, including the middle of an outline icon and
        // a blank icon. A transparent brush hit-tests, and no brush wouldn't.
        context.FillRectangle(Brushes.Transparent, new Rect(bounds));

        if (_artwork.Layers.Count == 0)
        {
            return;
        }

        var color = CurrentColor();

        // :host(.flip-rtl):host-context([dir='rtl']) .icon-inner { transform: scaleX(-1); }
        var flip = FlowDirection == FlowDirection.RightToLeft && ShouldBeFlippable
            ? new Matrix(-1, 0, 0, 1, bounds.Width, 0)
            : Matrix.Identity;

        // The SVG's overflow: hidden.
        using (context.PushClip(new Rect(bounds)))
        using (context.PushTransform(ViewBoxTransform(bounds) * flip))
        {
            foreach (var layer in _artwork.Layers)
            {
                using (context.PushTransform(layer.Transform))
                {
                    context.DrawGeometry(BrushFor(layer.Fill, color), PenFor(layer, color), layer.Geometry);
                }
            }
        }
    }

    /// <summary>:host(.ion-color) { color: var(--ion-color-base) !important; }</summary>
    private IBrush? CurrentColor()
    {
        var hasColor = !string.IsNullOrEmpty(Color);
        return hasColor ? ColorPalette.GetBase(this) ?? Foreground : Foreground;
    }

    private static IBrush? BrushFor(SvgArtwork.Paint? paint, IBrush? currentColor) => paint switch
    {
        null => null,
        { Brush: { } brush } => brush,
        _ => currentColor,
    };

    private Pen? PenFor(SvgArtwork.Layer layer, IBrush? currentColor)
    {
        var brush = BrushFor(layer.Stroke, currentColor);
        var width = layer.StrokeWidthFromVariable ? _strokeWidth : layer.StrokeWidth;
        return brush is null || width <= 0
            ? null
            : new Pen(brush, width, lineCap: layer.LineCap, lineJoin: layer.LineJoin, miterLimit: layer.MiterLimit);
    }

    /// <summary>The SVG's default, <c>preserveAspectRatio="xMidYMid meet"</c>.</summary>
    private Matrix ViewBoxTransform(Size bounds)
    {
        if (_artwork.ViewBox is not { } viewBox)
        {
            return Matrix.Identity;
        }

        var scale = Math.Min(bounds.Width / viewBox.Width, bounds.Height / viewBox.Height);
        return Matrix.CreateTranslation(-viewBox.X, -viewBox.Y)
             * Matrix.CreateScale(scale, scale)
             * Matrix.CreateTranslation((bounds.Width - viewBox.Width * scale) / 2, (bounds.Height - viewBox.Height * scale) / 2);
    }
}
