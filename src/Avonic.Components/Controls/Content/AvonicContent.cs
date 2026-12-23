using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Metadata;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-content</c>: the scrolling area of a page, with a background and a slot for content that doesn't
/// scroll. Momentum and the touch gesture are Avalonia's. See <c>docs/components/ion-content/PLAN.md</c>.
/// </summary>
[TemplatePart("PART_Background", typeof(Control))]
[TemplatePart("PART_Scroll", typeof(ScrollViewer))]
[TemplatePart("PART_Container", typeof(ContentPresenter))]
[TemplatePart("PART_Fixed", typeof(ContentPresenter))]
public class AvonicContent : TemplatedControl
{
    /// <summary>
    /// Ionic's <c>.ion-content-scroll-host</c>: the class that marks a custom scroller, which the infinite scroll and the reorder
    /// group take as their content's, as they take an <see cref="AvonicContent"/>.
    /// </summary>
    public const string ScrollHostClass = "ion-content-scroll-host";

    /// <summary>The <c>setInterval</c> of <c>onScrollStart</c>'s watchdog.</summary>
    internal static readonly TimeSpan WatchDogInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>How long after the last scroll the watchdog calls it ended.</summary>
    internal static readonly TimeSpan WatchDogIdle = TimeSpan.FromMilliseconds(120);

    /// <summary>Whether the keys are macOS's, where Cmd with an arrow goes to the top or the bottom. Tests replace it.</summary>
    internal static Func<bool> IsMacOS { get; set; } = OperatingSystem.IsMacOS;

    /// <summary><c>scrollToPoint</c> jumps below this duration, in milliseconds.</summary>
    internal const double MinAnimatedDuration = 32;

    /// <summary>Ionic <c>color</c>.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicContent>();

    /// <summary>The default slot.</summary>
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AvonicContent, object?>(nameof(Content));

    /// <summary>The template for <see cref="Content"/>.</summary>
    public static readonly StyledProperty<Avalonia.Controls.Templates.IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<AvonicContent, Avalonia.Controls.Templates.IDataTemplate?>(nameof(ContentTemplate));

    /// <summary>The <c>fixed</c> slot: content that doesn't scroll.</summary>
    public static readonly StyledProperty<object?> FixedContentProperty =
        AvaloniaProperty.Register<AvonicContent, object?>(nameof(FixedContent));

    /// <summary>The template for <see cref="FixedContent"/>.</summary>
    public static readonly StyledProperty<Avalonia.Controls.Templates.IDataTemplate?> FixedContentTemplateProperty =
        AvaloniaProperty.Register<AvonicContent, Avalonia.Controls.Templates.IDataTemplate?>(nameof(FixedContentTemplate));

    /// <summary>Ionic <c>fixedSlotPlacement</c>.</summary>
    public static readonly StyledProperty<ContentFixedSlotPlacement> FixedSlotPlacementProperty =
        AvaloniaProperty.Register<AvonicContent, ContentFixedSlotPlacement>(nameof(FixedSlotPlacement));

    /// <summary>
    /// Ionic <c>forceOverscroll</c>: makes content that fits scrollable by one pixel. Null is the default, which is
    /// off in md.
    /// </summary>
    public static readonly StyledProperty<bool?> ForceOverscrollProperty =
        AvaloniaProperty.Register<AvonicContent, bool?>(nameof(ForceOverscroll));

    /// <summary>Ionic <c>fullscreen</c>: the background and scrolling area reach the edges of the page, behind what's around the content.</summary>
    public static readonly StyledProperty<bool> FullscreenProperty =
        AvaloniaProperty.Register<AvonicContent, bool>(nameof(Fullscreen));

    /// <summary>Ionic <c>scrollEvents</c>: whether the scroll events are raised.</summary>
    public static readonly StyledProperty<bool> ScrollEventsProperty =
        AvaloniaProperty.Register<AvonicContent, bool>(nameof(ScrollEvents));

    /// <summary>Ionic <c>scrollX</c>.</summary>
    public static readonly StyledProperty<bool> ScrollXProperty =
        AvaloniaProperty.Register<AvonicContent, bool>(nameof(ScrollX));

    /// <summary>Ionic <c>scrollY</c>.</summary>
    public static readonly StyledProperty<bool> ScrollYProperty =
        AvaloniaProperty.Register<AvonicContent, bool>(nameof(ScrollY), true);

    /// <summary>
    /// Ionic <c>--keyboard-offset</c>: added to the bottom padding, on top of whatever
    /// <see cref="TemplatedControl.Padding"/> is. The theme sets it from a token. An extension, because in Ionic it's
    /// only a variable.
    /// </summary>
    public static readonly StyledProperty<double> KeyboardOffsetProperty =
        AvaloniaProperty.Register<AvonicContent, double>(nameof(KeyboardOffset));

    /// <summary>
    /// Not Ionic's: a scroll bar to drag on each axis that can scroll, a desktop browser's, in place of the phone's thumb, and taking
    /// its width, as Chromium's does. Off by default, Ionic's md, as a phone draws it; <see cref="AvonicConfig.ContentScrollBars"/>
    /// gives the default when the content is made, at style priority, so a value set here or in a style wins.
    /// </summary>
    public static readonly StyledProperty<bool> ScrollBarsProperty =
        AvaloniaProperty.Register<AvonicContent, bool>(nameof(ScrollBars));

    /// <summary>What a scroll bar's arrow scrolls by, as a key's: Chromium's 40.</summary>
    internal const double LineStep = 40;

    /// <summary>The names of the scroll bar's buttons, which the content scrolls by, not Avalonia's <see cref="ScrollBar"/>.</summary>
    internal const string LineUpPart = "PART_LineUp";
    internal const string LineDownPart = "PART_LineDown";
    internal const string PageUpPart = "PART_PageUp";
    internal const string PageDownPart = "PART_PageDown";

    /// <summary>Ionic <c>ionScrollStart</c>.</summary>
    public static readonly RoutedEvent<ScrollBaseDetailEventArgs> IonScrollStartEvent =
        RoutedEvent.Register<AvonicContent, ScrollBaseDetailEventArgs>(nameof(IonScrollStart), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionScroll</c>.</summary>
    public static readonly RoutedEvent<ScrollDetailEventArgs> IonScrollEvent =
        RoutedEvent.Register<AvonicContent, ScrollDetailEventArgs>(nameof(IonScroll), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionScrollEnd</c>.</summary>
    public static readonly RoutedEvent<ScrollBaseDetailEventArgs> IonScrollEndEvent =
        RoutedEvent.Register<AvonicContent, ScrollBaseDetailEventArgs>(nameof(IonScrollEnd), RoutingStrategies.Bubble);


    private Control? _background;
    private ScrollViewer? _scroll;
    private ContentPresenter? _container;
    private ContentPresenter? _fixed;
    private ScrollGestureRecognizer? _recognizer;
    private ContentKeyboardScroll? _keyboard;
    private bool _focusedByPointer;
    private RoutedEventArgs? _passedOver;
    private RepeatButton? _barPressed;
    private IPointer? _barPressPointer;
    private int _barClicks;
    private Point _barPointer;
    private readonly List<IDisposable> _containerChildDefaults = [];
    private readonly List<IDisposable> _fixedChildDefaults = [];

    // componentOnReady, for a scroll requested before the first layout.
    private bool _hasLoaded;
    private bool _wasDetached;
    private TaskCompletionSource? _loaded;

    private double _offsetTop;
    private double _offsetBottom;

    private bool _isScrolling;
    private TimeSpan _lastScroll;
    private bool _queued;
    private IDisposable? _frame;
    private IDisposable? _watchDog;
    private ScrollState _detail;

    static AvonicContent()
    {
        // role="main". An overlay's own PR turns this off for the content inside it.
        AutomationProperties.LandmarkTypeProperty.OverrideDefaultValue<AvonicContent>(AutomationLandmarkType.Main);

        // The host has no overflow rule, and Fullscreen and the fixed slot reach outside it. Avalonia clips by default.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicContent>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicContent"/> class.</summary>
    public AvonicContent()
    {
        // ScrollBars' default, read once here, as a prop's default from the config is. At style priority, and before any style, so
        // that an app's value, set or in a style, wins.
        if (AvonicConfig.ContentScrollBars)
        {
            SetValue(ScrollBarsProperty, true, BindingPriority.Style);
        }
    }

    /// <inheritdoc cref="ColorProperty"/>
    public string? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="ContentProperty"/>
    [Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <inheritdoc cref="ContentTemplateProperty"/>
    public Avalonia.Controls.Templates.IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <inheritdoc cref="FixedContentProperty"/>
    public object? FixedContent
    {
        get => GetValue(FixedContentProperty);
        set => SetValue(FixedContentProperty, value);
    }

    /// <inheritdoc cref="FixedContentTemplateProperty"/>
    public Avalonia.Controls.Templates.IDataTemplate? FixedContentTemplate
    {
        get => GetValue(FixedContentTemplateProperty);
        set => SetValue(FixedContentTemplateProperty, value);
    }

    /// <inheritdoc cref="FixedSlotPlacementProperty"/>
    public ContentFixedSlotPlacement FixedSlotPlacement
    {
        get => GetValue(FixedSlotPlacementProperty);
        set => SetValue(FixedSlotPlacementProperty, value);
    }

    /// <inheritdoc cref="ForceOverscrollProperty"/>
    public bool? ForceOverscroll
    {
        get => GetValue(ForceOverscrollProperty);
        set => SetValue(ForceOverscrollProperty, value);
    }

    /// <inheritdoc cref="FullscreenProperty"/>
    public bool Fullscreen
    {
        get => GetValue(FullscreenProperty);
        set => SetValue(FullscreenProperty, value);
    }

    /// <inheritdoc cref="KeyboardOffsetProperty"/>
    public double KeyboardOffset
    {
        get => GetValue(KeyboardOffsetProperty);
        set => SetValue(KeyboardOffsetProperty, value);
    }

    /// <inheritdoc cref="ScrollEventsProperty"/>
    public bool ScrollEvents
    {
        get => GetValue(ScrollEventsProperty);
        set => SetValue(ScrollEventsProperty, value);
    }

    /// <inheritdoc cref="ScrollXProperty"/>
    public bool ScrollX
    {
        get => GetValue(ScrollXProperty);
        set => SetValue(ScrollXProperty, value);
    }

    /// <inheritdoc cref="ScrollYProperty"/>
    public bool ScrollY
    {
        get => GetValue(ScrollYProperty);
        set => SetValue(ScrollYProperty, value);
    }

    /// <inheritdoc cref="ScrollBarsProperty"/>
    public bool ScrollBars
    {
        get => GetValue(ScrollBarsProperty);
        set => SetValue(ScrollBarsProperty, value);
    }

    /// <inheritdoc cref="IonScrollStartEvent"/>
    public event EventHandler<ScrollBaseDetailEventArgs>? IonScrollStart
    {
        add => AddHandler(IonScrollStartEvent, value);
        remove => RemoveHandler(IonScrollStartEvent, value);
    }

    /// <inheritdoc cref="IonScrollEvent"/>
    public event EventHandler<ScrollDetailEventArgs>? IonScroll
    {
        add => AddHandler(IonScrollEvent, value);
        remove => RemoveHandler(IonScrollEvent, value);
    }

    /// <inheritdoc cref="IonScrollEndEvent"/>
    public event EventHandler<ScrollBaseDetailEventArgs>? IonScrollEnd
    {
        add => AddHandler(IonScrollEndEvent, value);
        remove => RemoveHandler(IonScrollEndEvent, value);
    }

    /// <summary>
    /// Ionic <c>getScrollElement</c>. It's synchronous, because once it's in a tree the template can be applied on
    /// demand, where Ionic has to wait for the component to load. Null before then, because the template comes from a
    /// theme that it finds through the tree, so not in a constructor, or if a replaced template has no
    /// <c>PART_Scroll</c>.
    /// </summary>
    public ScrollViewer? GetScrollElement()
    {
        ApplyTemplate();
        return _scroll;
    }

    /// <summary><c>.inner-scroll</c>'s <c>padding-top</c>, which is on the part inside the scroller here.</summary>
    internal double InnerScrollPaddingTop => _container?.Padding.Top ?? 0;

    /// <summary>Ionic <c>scrollToTop</c>.</summary>
    /// <param name="duration">In milliseconds.</param>
    /// <returns>A task that's finished when the scroll is, and already finished for a jump.</returns>
    public Task ScrollToTop(double duration = 0) => ScrollToPoint(null, 0, duration);

    /// <summary>Ionic <c>scrollToBottom</c>.</summary>
    /// <param name="duration">In milliseconds.</param>
    /// <returns>A task that's finished when the scroll is, and already finished for a jump.</returns>
    public async Task ScrollToBottom(double duration = 0)
    {
        if (await WaitForScrollElement() is not { } element)
        {
            return;
        }

        // Reading scrollHeight makes a browser lay out, so content added just now counts.
        element.UpdateLayout();
        await ScrollToPoint(null, element.Extent.Height - element.Viewport.Height, duration);
    }

    /// <summary>Ionic <c>scrollByPoint</c>.</summary>
    /// <param name="x">The distance on the horizontal axis.</param>
    /// <param name="y">The distance on the vertical axis.</param>
    /// <param name="duration">In milliseconds.</param>
    /// <returns>A task that's finished when the scroll is, and already finished for a jump.</returns>
    public async Task ScrollByPoint(double x, double y, double duration)
    {
        if (await WaitForScrollElement() is { } element)
        {
            // Reading scrollTop makes a browser lay out, so content that changed just now counts.
            element.UpdateLayout();
            await ScrollToPoint(x + element.Offset.X, y + element.Offset.Y, duration);
        }
    }

    /// <summary>
    /// Ionic <c>scrollToPoint</c>. A null coordinate stays where it is. Below 32 ms it jumps at once. Otherwise it
    /// waits a frame, then eases out, even with <see cref="AvonicConfig.Animated"/> off, as Ionic's ignores
    /// <c>animated</c>. As in Ionic, nothing cancels it: a second call or the user's finger doesn't stop it, and the
    /// last write of each frame wins.
    /// </summary>
    /// <param name="x">The point on the horizontal axis.</param>
    /// <param name="y">The point on the vertical axis.</param>
    /// <param name="duration">In milliseconds.</param>
    /// <returns>A task that's finished when the scroll is, and already finished for a jump.</returns>
    public async Task ScrollToPoint(double? x, double? y, double duration = 0)
    {
        if (await WaitForScrollElement() is not { } element)
        {
            return;
        }

        // Setting scrollTop makes a browser lay out, and Avalonia limits an offset by the last layout.
        element.UpdateLayout();

        if (duration < MinAnimatedDuration)
        {
            var offset = element.Offset;
            element.SetCurrentValue(ScrollViewer.OffsetProperty, new Vector(x ?? offset.X, y ?? offset.Y));
            return;
        }

        await Animate(element, x, y, duration);
    }

    private static Task Animate(ScrollViewer element, double? x, double? y, double duration)
    {
        var done = new TaskCompletionSource();
        var fromX = element.Offset.X;
        var fromY = element.Offset.Y;
        var deltaX = x is { } toX ? toX - fromX : 0;
        var deltaY = y is { } toY ? toY - fromY : 0;
        var startTime = 0d;

        void Step()
        {
            var linearTime = Math.Min(1, (AvonicConfig.Now().TotalMilliseconds - startTime) / duration) - 1;
            var easedT = Math.Pow(linearTime, 3) + 1;
            var offset = element.Offset;
            element.SetCurrentValue(ScrollViewer.OffsetProperty, new Vector(
                deltaX != 0 ? Math.Floor(easedT * deltaX + fromX) : offset.X,
                deltaY != 0 ? Math.Floor(easedT * deltaY + fromY) : offset.Y));

            if (easedT < 1)
            {
                AvonicConfig.RequestFrame(element, Step);
            }
            else
            {
                done.SetResult();
            }
        }

        // "chill out for a frame first"
        AvonicConfig.RequestFrame(element, () =>
        {
            startTime = AvonicConfig.Now().TotalMilliseconds;
            Step();
        });

        return done.Task;
    }

    /// <summary>
    /// Waits for the first layout, so that a scroll requested before it isn't lost to an empty extent. A control that was
    /// removed before it came has nothing to wait for, until it's back.
    /// </summary>
    private async Task<ScrollViewer?> WaitForScrollElement()
    {
        if (!_hasLoaded && (!_wasDetached || VisualRoot is not null))
        {
            _loaded ??= new TaskCompletionSource();
            await _loaded.Task;
        }

        return GetScrollElement();
    }

    /// <inheritdoc/>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        _hasLoaded = true;
        _loaded?.TrySetResult();
        _loaded = null;
    }

    /// <summary>
    /// <c>width: 100%; height: 100%; contain: size</c>: it fills what it's given and never sizes to its content, so
    /// with no height to fill, in a <see cref="StackPanel"/> or an <c>Auto</c> row, it's zero high, as in Ionic.
    /// The children still get what's really available, because a parent can arrange it bigger than it measured, as a
    /// <see cref="ScrollViewer"/> does, and a child measured at zero stays at zero.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        base.MeasureOverride(availableSize);
        return new Size(
            double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_scroll is not null)
        {
            _scroll.PropertyChanged -= OnScrollPropertyChanged;
            _scroll.TemplateApplied -= OnScrollTemplateApplied;
            _scroll.RemoveHandler(PointerWheelChangedEvent, OnPassedOver);
            _scroll.RemoveHandler(KeyDownEvent, OnPassedOver);
            _scroll.RemoveHandler(KeyDownEvent, OnScrollKeyDown);
            _scroll.RemoveHandler(GotFocusEvent, OnScrollGotFocus);
            _scroll.RemoveHandler(RequestBringIntoViewEvent, OnScrollRequestBringIntoView);
            _scroll.RemoveHandler(Button.ClickEvent, OnScrollBarClick);
            _scroll.RemoveHandler(PointerPressedEvent, OnScrollBarPointer);
            _scroll.RemoveHandler(PointerMovedEvent, OnScrollBarPointer);
        }

        if (_container is not null)
        {
            _container.PropertyChanged -= OnContainerPropertyChanged;
            _container.RemoveHandler(PointerWheelChangedEvent, OnContainerInput);
            _container.RemoveHandler(KeyDownEvent, OnScrollKey);
            _container.RemoveHandler(KeyDownEvent, OnContainerKeyDownTunnel);
        }

        _keyboard?.Stop();
        _keyboard = null;

        if (_fixed is not null)
        {
            _fixed.PropertyChanged -= OnFixedPropertyChanged;
        }

        _background = e.NameScope.Find<Control>("PART_Background");
        _scroll = e.NameScope.Find<ScrollViewer>("PART_Scroll");
        _container = e.NameScope.Find<ContentPresenter>("PART_Container");
        _fixed = e.NameScope.Find<ContentPresenter>("PART_Fixed");

        if (_scroll is not null)
        {
            _scroll.PropertyChanged += OnScrollPropertyChanged;
            _scroll.TemplateApplied += OnScrollTemplateApplied;
            _scroll.AddHandler(PointerWheelChangedEvent, OnPassedOver, RoutingStrategies.Bubble, handledEventsToo: true);
            _scroll.AddHandler(KeyDownEvent, OnPassedOver, RoutingStrategies.Bubble, handledEventsToo: true);
            _scroll.AddHandler(KeyDownEvent, OnScrollKeyDown, RoutingStrategies.Tunnel);
            _scroll.AddHandler(GotFocusEvent, OnScrollGotFocus);
            _scroll.AddHandler(RequestBringIntoViewEvent, OnScrollRequestBringIntoView);
            _scroll.AddHandler(Button.ClickEvent, OnScrollBarClick);
            _scroll.AddHandler(PointerPressedEvent, OnScrollBarPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
            _scroll.AddHandler(PointerMovedEvent, OnScrollBarPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
            // overscroll-behavior: contain
            _scroll.SetCurrentValue(ScrollViewer.IsScrollChainingEnabledProperty, false);
            _keyboard = new ContentKeyboardScroll(_scroll);
        }

        if (_container is not null)
        {
            _container.PropertyChanged += OnContainerPropertyChanged;
            _container.AddHandler(PointerWheelChangedEvent, OnContainerInput);
            _container.AddHandler(KeyDownEvent, OnScrollKey);
            _container.AddHandler(KeyDownEvent, OnContainerKeyDownTunnel, RoutingStrategies.Tunnel);
        }

        if (_fixed is not null)
        {
            _fixed.PropertyChanged += OnFixedPropertyChanged;
        }

        UpdateInsets();
        UpdateFixedPlacement();
        UpdateContainerChild();
        UpdateFixedChild();
        UpdateFocusable();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ScrollXProperty || change.Property == ScrollYProperty)
        {
            UpdateAxes();
            UpdateOverscroll();
            UpdateFocusable();
        }
        else if (change.Property == ScrollBarsProperty)
        {
            UpdateAxes();
        }
        else if (change.Property == ForceOverscrollProperty)
        {
            UpdateOverscroll();
        }
        else if (change.Property == PaddingProperty || change.Property == KeyboardOffsetProperty)
        {
            UpdateInsets();
        }
        else if (change.Property == FixedSlotPlacementProperty)
        {
            UpdateFixedPlacement();
        }
        else if (change.Property == FullscreenProperty)
        {
            OnFullscreenChanged();
        }
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        // disconnectedCallback
        _frame?.Dispose();
        _frame = null;
        _queued = false;
        _keyboard?.Stop();
        OnScrollEnd();

        _wasDetached = true;

        // Removed before its first layout: a scroll that was waiting for one has nothing left to wait for. This runs
        // after Loaded, so if it was a move and it's back by now, Loaded has already released it, with a real layout.
        if (_loaded is not null)
        {
            Dispatcher.UIThread.Post(() =>
            {
                _loaded?.TrySetResult();
                _loaded = null;
            }, DispatcherPriority.Background);
        }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ContentAutomationPeer(this);

    private void OnScrollPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.OffsetProperty)
        {
            // A browser's disconnected element doesn't scroll, and an animation can outlive its control.
            if (ScrollEvents && VisualRoot is not null)
            {
                OnScroll();
            }
        }
        else if (e.Property == ScrollViewer.ViewportProperty)
        {
            UpdateOverscroll();
            UpdateFocusable();
        }
        else if (e.Property == ScrollViewer.ExtentProperty)
        {
            UpdateFocusable();
        }
    }

    private void OnScrollTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        _recognizer = e.NameScope.Find<ScrollContentPresenter>("PART_ContentPresenter")
            ?.GestureRecognizers.OfType<ScrollGestureRecognizer>().FirstOrDefault();
        UpdateAxes();
    }

    /// <summary>
    /// With no axis on, the wheel belongs to whatever's outside, as with <c>overflow: hidden</c>. Avalonia's presenter doesn't ask
    /// whether an axis is on, only whether there's somewhere to go, so the wheel is marked handled to get past it, and
    /// <see cref="OnPassedOver"/> takes that back on the other side. Keys go through <see cref="OnScrollKey"/>.
    /// </summary>
    private void OnContainerInput(object? sender, RoutedEventArgs e)
    {
        if (!ScrollX && !ScrollY)
        {
            PassOver(e);
        }
    }

    /// <summary>Marks input handled to get it past Avalonia's scroller, for <see cref="OnPassedOver"/> to take back.</summary>
    private void PassOver(RoutedEventArgs e)
    {
        _passedOver = e;
        e.Handled = true;
    }

    private void OnPassedOver(object? sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(_passedOver, e))
        {
            _passedOver = null;
            e.Handled = false;
        }
    }

    /// <summary>
    /// Page Up and Page Down in a one-line text field scroll the content in Chromium, where a base theme's <see cref="TextBox"/>
    /// takes them and does nothing with them, so they're taken on the way down, by the content closest to the field. A multi-line
    /// one keeps them, as a <c>&lt;textarea&gt;</c> moves its caret with them.
    /// </summary>
    private void OnContainerKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.PageUp or Key.PageDown && TextFieldOf(e.Source) is { AcceptsReturn: false } field
            && field.FindAncestorOfType<AvonicContent>() == this)
        {
            OnScrollKey(sender, e);
        }
    }

    /// <summary>
    /// A key with focus on the scroll part itself, before Avalonia's <see cref="ScrollViewer"/> takes Page Up and Page Down by a
    /// whole viewport. Nothing's under it to take the key first.
    /// </summary>
    private void OnScrollKeyDown(object? sender, KeyEventArgs e)
    {
        if (ReferenceEquals(e.Source, _scroll))
        {
            OnScrollKey(sender, e);
        }
    }

    /// <summary>
    /// A browser's keyboard scrolling, measured in Chromium: an extension, as it isn't Ionic's. A key it would scroll by that can't
    /// scroll this way, at the limit or on an axis that's off, goes on to whatever's outside, as Chromium's does even past
    /// <c>overscroll-behavior: contain</c>, and never to Avalonia's own page keys. A text field keeps all but the page keys.
    /// </summary>
    private void OnScrollKey(object? sender, KeyEventArgs e)
    {
        if (e.Handled || _scroll is not { } scroll || _keyboard is not { } keyboard
            || e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown or Key.Home or Key.End or Key.Space))
        {
            return;
        }

        var from = keyboard.Target;
        if ((TextFieldOf(e.Source) is null || e.Key is Key.PageUp or Key.PageDown) && KeyTarget(scroll, from, e.Key, e.KeyModifiers) is { } target
            && (Math.Abs(target.X - from.X) >= 0.5 || Math.Abs(target.Y - from.Y) >= 0.5))
        {
            keyboard.To(target);
            e.Handled = true;
        }
        else
        {
            PassOver(e);
        }
    }

    /// <summary>The text field the source is, or is in, inside this content's scroll part.</summary>
    private TextBox? TextFieldOf(object? source)
    {
        for (var visual = source as Visual; visual is not null && visual != _scroll; visual = visual.GetVisualParent())
        {
            if (visual is TextBox field)
            {
                return field;
            }
        }

        return null;
    }

    /// <summary>
    /// Where a key goes from <paramref name="from"/>, limited to the range, or null if it doesn't scroll. An arrow is 40, a page
    /// 87.5% of the viewport, rounded down; Space a page down and Shift+Space up; Alt with an up or down arrow a page; Home and End,
    /// and with Ctrl, the top and the bottom. Left and Right are physical, so in RTL Left goes towards the end. Other modifiers do
    /// nothing, as in Chromium.
    /// </summary>
    private Vector? KeyTarget(ScrollViewer scroll, Vector from, Key key, KeyModifiers modifiers)
    {
        const double line = LineStep;
        var page = PageStep(scroll.Viewport.Height);
        var maxX = Math.Max(0, scroll.Extent.Width - scroll.Viewport.Width);
        var maxY = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        var rtl = scroll.FlowDirection == Avalonia.Media.FlowDirection.RightToLeft;

        double? dy = (key, modifiers) switch
        {
            (Key.Up, KeyModifiers.None) => -line,
            (Key.Down, KeyModifiers.None) => line,
            (Key.Up, KeyModifiers.Alt) or (Key.PageUp, KeyModifiers.None) or (Key.Space, KeyModifiers.Shift) => -page,
            (Key.Down, KeyModifiers.Alt) or (Key.PageDown, KeyModifiers.None) or (Key.Space, KeyModifiers.None) => page,
            (Key.Home, KeyModifiers.None or KeyModifiers.Control) => double.NegativeInfinity,
            (Key.End, KeyModifiers.None or KeyModifiers.Control) => double.PositiveInfinity,
            // macOS's own: Cmd with an up or down arrow, the top and the bottom. From Chromium's macOS key bindings, not measured.
            (Key.Up, KeyModifiers.Meta) when IsMacOS() => double.NegativeInfinity,
            (Key.Down, KeyModifiers.Meta) when IsMacOS() => double.PositiveInfinity,
            _ => null,
        };
        double? dx = (key, modifiers) switch
        {
            (Key.Left, KeyModifiers.None) => rtl ? line : -line,
            (Key.Right, KeyModifiers.None) => rtl ? -line : line,
            _ => null,
        };

        // ScrollY off is still a scroller to a script, with somewhere to go, so it's asked. ScrollX off has nowhere to go, as it's
        // Disabled, which the limit below sees.
        if (dy is { } y && ScrollY)
        {
            return new Vector(from.X, Math.Clamp(from.Y + y, 0, maxY));
        }

        if (dx is { } x)
        {
            return new Vector(Math.Clamp(from.X + x, 0, maxX), from.Y);
        }

        return null;
    }

    /// <summary>A page, a key's or the scroll bar's track's: 87.5% of the viewport, rounded down, as Chromium's.</summary>
    internal static double PageStep(double viewport) => Math.Max(1, Math.Floor(viewport * 0.875));

    /// <summary>
    /// The scroll bar's arrows and track, when <see cref="ScrollBars"/> is on: as Chromium scrolls by them, an arrow 40 and the track a
    /// page along the bar, eased as a key is, a step during one adding to it, rather than Avalonia's 16 and a whole viewport at once.
    /// Their buttons have names of their own, so that the <see cref="ScrollBar"/> doesn't take them. A repeat of the track stops once
    /// the thumb covers the pointer, as Chromium's does; the click of the press always pages.
    /// </summary>
    private void OnScrollBarClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not RepeatButton { TemplatedParent: ScrollBar bar } button || !ReferenceEquals(bar.TemplatedParent, _scroll)
            || _scroll is not { } scroll || _keyboard is not { } keyboard)
        {
            return;
        }

        var vertical = bar.Orientation == Orientation.Vertical;
        var viewport = vertical ? scroll.Viewport.Height : scroll.Viewport.Width;
        double? step = button.Name switch
        {
            LineUpPart => -LineStep,
            LineDownPart => LineStep,
            PageUpPart => -PageStep(viewport),
            PageDownPart => PageStep(viewport),
            _ => null,
        };
        if (step is not { } delta)
        {
            return;
        }

        e.Handled = true;
        var from = keyboard.Target;
        var max = vertical ? Math.Max(0, scroll.Extent.Height - viewport) : Math.Max(0, scroll.Extent.Width - viewport);
        var at = vertical ? from.Y : from.X;
        // A repeat comes from the button's timer while it's held; a click with the button not pressed, as automation's, is a first.
        var repeat = button.IsPressed && ReferenceEquals(_barPressed, button) && _barClicks++ > 0;
        if (repeat && button.Name is PageUpPart or PageDownPart && ThumbReachedPointer(button, at, max, delta > 0))
        {
            return;
        }

        var to = Math.Clamp(at + delta, 0, max);
        if (Math.Abs(to - at) >= 0.5)
        {
            keyboard.To(vertical ? from.WithY(to) : from.WithX(to));
        }
    }

    /// <summary>
    /// Whether the thumb, where it will be at <paramref name="offset"/>, already covers the pointer held on the track, or is past it:
    /// Chromium's track scroll stops there. Where the thumb is comes from the <see cref="Track"/>'s own sizes, as it places it.
    /// </summary>
    private bool ThumbReachedPointer(RepeatButton button, double offset, double max, bool forward)
    {
        if (button.GetVisualParent() is not Track { Thumb: { } thumb } track || max <= 0)
        {
            return false;
        }

        var vertical = track.Orientation == Orientation.Vertical;
        var length = vertical ? track.Bounds.Height : track.Bounds.Width;
        var thumbLength = vertical ? thumb.Bounds.Height : thumb.Bounds.Width;
        var start = (length - thumbLength) * offset / max;
        if (this.TranslatePoint(_barPointer, track) is not { } point)
        {
            return false;
        }

        var position = vertical ? point.Y : point.X;
        return forward ? start + thumbLength >= position : start <= position;
    }

    /// <summary>
    /// A press on the scroll bar, and where the pointer is while one of its buttons is held, for <see cref="ThumbReachedPointer"/>.
    /// The press moves no focus when something has it, as Chromium's doesn't (measured: a field keeps it, and Page Down in it still
    /// scrolls the content); with nothing focused, the scroller takes it, as from a press on the content, so the keys scroll it after,
    /// as they do in Chromium.
    /// </summary>
    private void OnScrollBarPointer(object? sender, PointerEventArgs e)
    {
        if (e.RoutedEvent == PointerPressedEvent)
        {
            // Only the scroller's own bars, which are inside it: no further up than the scroller.
            RepeatButton? button = null;
            var visual = e.Source as Visual;
            while (visual is not null && visual is not ScrollBar && !ReferenceEquals(visual, _scroll))
            {
                button ??= visual as RepeatButton;
                visual = visual.GetVisualParent();
            }

            if (visual is not ScrollBar bar || !ReferenceEquals(bar.TemplatedParent, _scroll))
            {
                return;
            }

            if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not null)
            {
                KeepFocus.During((PointerPressedEventArgs)e);
            }

            _barPressed = button;
            _barPressPointer = e.Pointer;
            _barClicks = 0;
        }
        else if (!ReferenceEquals(e.Pointer, _barPressPointer) || _barPressed is not { IsPressed: true })
        {
            // Another pointer's move, or one with no button held, isn't the held one's.
            return;
        }

        _barPointer = e.GetPosition(this);
    }

    /// <summary>
    /// A scroller that can scroll takes focus, as Chromium's does: from Tab, as a tab stop when nothing in it can take focus, and
    /// from a press, which Chromium routes the keys by without moving focus. Avalonia sends keys only to what has focus, so here a
    /// press on the content focuses it. Content that fits, or an axis that's off, doesn't count, as <c>overflow: hidden</c> doesn't.
    /// One that stops being able to scroll while it has focus loses it, as Chromium blurs what stops being focusable.
    /// </summary>
    private void UpdateFocusable()
    {
        if (_scroll is not { } scroll)
        {
            return;
        }

        var canScroll = (ScrollY && ContentScrollIndicator.HasRange(scroll.Extent.Height, scroll.Viewport.Height))
            || ContentScrollIndicator.HasRange(scroll.Extent.Width, scroll.Viewport.Width);
        scroll.SetCurrentValue(FocusableProperty, canScroll);
        if (!canScroll && scroll.IsFocused)
        {
            (TopLevel.GetTopLevel(this)?.FocusManager as FocusManager)?.Focus(null);
        }
    }

    /// <summary>
    /// A press focuses the scroller only so that the keys reach it, where Chromium moves no focus, so it mustn't bring the scroller
    /// into view in a content around it, as that focus would: a nested content part way out of view would jump. Avalonia focuses a
    /// mouse's press on the way down, and a finger's or a pen's tap on release, not a scroll, as Chromium sends a tap's
    /// <c>mousedown</c> after it, and asks to bring it into view straight after. Tab still brings it in.
    /// </summary>
    private void OnScrollRequestBringIntoView(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (_focusedByPointer && ReferenceEquals(e.TargetObject, _scroll))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Tab doesn't stop on a scroller with something in it that can take focus: Chromium's keyboard-focusable scroller has none. So
    /// Tab goes on into it, and Shift+Tab, coming back out of it, goes on past it. Read at the time, as what's in it can change.
    /// </summary>
    private void OnScrollGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, _scroll) && e.NavigationMethod == NavigationMethod.Pointer)
        {
            // Only for the request that comes with this focus.
            _focusedByPointer = true;
            Dispatcher.UIThread.Post(() => _focusedByPointer = false, DispatcherPriority.Background);
        }

        if (!ReferenceEquals(e.Source, _scroll) || e.NavigationMethod != NavigationMethod.Tab
            || TopLevel.GetTopLevel(this)?.FocusManager is not { } focus
            || focus.FindNextElement(NavigationDirection.Next) is not Visual next || !_scroll.IsVisualAncestorOf(next))
        {
            return;
        }

        var target = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? focus.FindNextElement(NavigationDirection.Previous) : next as IInputElement;
        target?.Focus(NavigationMethod.Tab, e.KeyModifiers);
    }

    private void OnContainerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty)
        {
            UpdateContainerChild();
        }
    }

    private void OnFixedPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty)
        {
            UpdateFixedChild();
        }
    }

    /// <summary>
    /// <c>.scroll-x</c> and <c>.scroll-y</c>. On is <see cref="ScrollBarVisibility.Hidden"/>, because a phone's scroll
    /// bars aren't Ionic's: the template's are shown only with <see cref="ScrollBars"/>, which makes it
    /// <see cref="ScrollBarVisibility.Auto"/>, and its indicators only where an axis is hidden. Horizontal off is <see cref="ScrollBarVisibility.Disabled"/>, so text
    /// wraps to the width, where hidden measures it as if the width had no end. Vertical off is still hidden, with no
    /// gesture, because <c>overflow: hidden</c> is a scroller to a script and keeps its position, where disabled would
    /// reset it. That takes blocking input by hand, and a drag at an angle can't be blocked with horizontal on, so
    /// that one combination is disabled.
    /// </summary>
    private void UpdateAxes()
    {
        if (_scroll is null)
        {
            return;
        }

        // ScrollBars: overflow: auto, a bar where there's somewhere to scroll. Never with ScrollY off, as overflow: hidden has none.
        var on = ScrollBars ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden;
        _scroll.SetCurrentValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollX ? on : ScrollBarVisibility.Disabled);
        _scroll.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
            ScrollY ? on : !ScrollX ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled);
        _recognizer?.SetCurrentValue(ScrollGestureRecognizer.CanVerticallyScrollProperty, ScrollY);
    }

    /// <summary><c>.inner-scroll</c>'s and <c>#background-content</c>'s <c>top</c>, <c>bottom</c> and <c>padding</c>.</summary>
    private void UpdateInsets()
    {
        var outward = new Thickness(0, -_offsetTop, 0, -_offsetBottom);
        _background?.SetCurrentValue(MarginProperty, outward);
        _scroll?.SetCurrentValue(MarginProperty, outward);

        var padding = Padding;
        _container?.SetCurrentValue(
            ContentPresenter.PaddingProperty,
            new Thickness(padding.Left, padding.Top + _offsetTop, padding.Right, padding.Bottom + KeyboardOffset + _offsetBottom));
    }

    /// <summary>
    /// <c>.overscroll::before</c>, a pixel below the padding box: content that fits can scroll by one pixel, and longer
    /// content is unchanged.
    /// </summary>
    private void UpdateOverscroll()
    {
        if (_scroll is not null)
        {
            _container?.SetCurrentValue(
                MinHeightProperty,
                ForceOverscroll == true && ScrollY ? _scroll.Viewport.Height + 1 : 0d);
        }
    }

    /// <summary>The slot's position in the DOM decides its paint order and its place in the tab order, as here.</summary>
    private void UpdateFixedPlacement()
    {
        if (_fixed?.GetVisualParent() is not Panel panel || _scroll is null)
        {
            return;
        }

        var fixedIndex = panel.Children.IndexOf(_fixed);
        var scrollIndex = panel.Children.IndexOf(_scroll);
        if (scrollIndex < 0)
        {
            return;
        }

        var before = FixedSlotPlacement == ContentFixedSlotPlacement.Before;
        if (before == fixedIndex > scrollIndex)
        {
            panel.Children.Move(fixedIndex, scrollIndex);
        }
    }

    /// <summary>
    /// A block is as high as its content, where Avalonia would stretch it to the viewport. An app's own alignment wins, its style
    /// too: a presenter sets its child before it adds it to the logical tree, which styles it, so the frame here comes first.
    /// </summary>
    private void UpdateContainerChild()
    {
        Reset(_containerChildDefaults);
        if (_container?.Child is { } child)
        {
            Add(_containerChildDefaults, child.SetValue(VerticalAlignmentProperty, VerticalAlignment.Top, BindingPriority.Style));
        }
    }

    /// <summary>
    /// <c>position: absolute</c> with no inset: it's as big as its content, at the host's corner. An app's own alignment wins, its
    /// style too, as for <see cref="UpdateContainerChild"/>. A slot holds one child here, so a panel that overlaps its children (a
    /// plain <see cref="Panel"/>, a <see cref="Canvas"/>, or a <see cref="Grid"/> with no rows or columns) stands for the slot, as
    /// Ionic takes any number of <c>slot="fixed"</c> elements: it's left to fill the host, and its children, such as several
    /// <see cref="AvonicFab"/>s, place themselves in it. A panel that lays its children out, a <see cref="StackPanel"/> or a
    /// <see cref="Grid"/> with columns say, is a <c>div</c> around them, so it's one block at the corner. Read when it's slotted.
    /// </summary>
    private void UpdateFixedChild()
    {
        Reset(_fixedChildDefaults);
        if (_fixed?.Child is { } child && !StandsForTheSlot(child))
        {
            Add(_fixedChildDefaults, child.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Left, BindingPriority.Style));
            Add(_fixedChildDefaults, child.SetValue(VerticalAlignmentProperty, VerticalAlignment.Top, BindingPriority.Style));
        }
    }

    private static bool StandsForTheSlot(Control child) =>
        child.GetType() == typeof(Panel) || child is Canvas || child is Grid { RowDefinitions.Count: 0, ColumnDefinitions.Count: 0 };

    private static void Reset(List<IDisposable> frames)
    {
        foreach (var frame in frames)
        {
            frame.Dispose();
        }

        frames.Clear();
    }

    private static void Add(List<IDisposable> frames, IDisposable? frame)
    {
        if (frame is not null)
        {
            frames.Add(frame);
        }
    }

    private void OnFullscreenChanged()
    {
        if (Fullscreen)
        {
            // Ionic looks again on a render, a window resize 100 ms later, and since 8.8.19 a change of the host's own size, a
            // frame later (its ResizeObserver). A page's layout is what can change the answer, a move included, so this follows it,
            // at once.
            LayoutUpdated += OnLayoutUpdated;
            ReadDimensions();
        }
        else
        {
            LayoutUpdated -= OnLayoutUpdated;
            SetOffsets(0, 0);
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => ReadDimensions();

    /// <summary>
    /// <c>readDimensions</c>: <c>offsetTop</c>, and the page's height less that and the host's. <c>offsetTop</c> counts from the
    /// offset parent: the closest <c>.ion-page</c> above the host, or in tabs their <c>.tabs-inner</c> (<c>position: relative</c>),
    /// whichever is nearer, and the page itself otherwise. So in tabs the offsets reach the tabs' bottom (a bottom tab bar and a
    /// footer), and with a top tab bar the top is 0 and the bottom runs past the tabs by the bar, as measured in Chromium.
    /// </summary>
    private void ReadDimensions()
    {
        if (FindPage() is not { } page)
        {
            return;
        }

        var tabsInner = (page as AvonicTabs)?.Inner;
        var top = 0d;
        for (Visual? visual = this; visual is not null && visual != page; visual = visual.GetVisualParent())
        {
            if (visual != this && (IsIonPage(visual) || visual == tabsInner))
            {
                break;
            }

            top += visual.Bounds.Y;

            // offsetTop doesn't move with an ancestor's scroll.
            if (visual.GetVisualParent() is ScrollContentPresenter scroller)
            {
                top += scroller.Offset.Y;
            }
        }

        top = Math.Max(top, 0);
        SetOffsets(top, Math.Max(page.Bounds.Height - top - Bounds.Height, 0));
    }

    /// <summary>
    /// <c>getPageElement</c>: the closest <see cref="AvonicTabs"/>, whatever is between, else the closest <c>.ion-page</c>, or else
    /// the parent. Avonic has no <c>ion-app</c> or popover yet.
    /// </summary>
    private Visual? FindPage() =>
        this.FindAncestorOfType<AvonicTabs>()
        ?? this.GetVisualAncestors().FirstOrDefault(IsIonPage)
        ?? this.GetVisualParent();

    private static bool IsIonPage(Visual visual) => visual.Classes.Contains("ion-page");

    private void SetOffsets(double top, double bottom)
    {
        if (top != _offsetTop || bottom != _offsetBottom)
        {
            _offsetTop = top;
            _offsetBottom = bottom;
            UpdateInsets();
        }
    }

    private void OnScroll()
    {
        var shouldStart = !_isScrolling;
        _lastScroll = AvonicConfig.Now();
        if (shouldStart)
        {
            OnScrollStart();
        }

        if (!_queued)
        {
            _queued = true;
            _frame = AvonicConfig.RequestFrame(this, () =>
            {
                _queued = false;
                _frame = null;
                RaiseScroll(shouldStart);
            });
        }
    }

    /// <summary>
    /// <c>onScrollStart</c>. A handler's exception is logged, as <c>emit()</c> reports it, and the watchdog still starts: otherwise
    /// the content would stay scrolling, with no end and no start again (#360).
    /// </summary>
    private void OnScrollStart()
    {
        _isScrolling = true;
        ReportException.Raise(this, new ScrollBaseDetailEventArgs(IonScrollStartEvent, true));
        _watchDog?.Dispose();
        _watchDog = AvonicConfig.Schedule(WatchDog, WatchDogInterval);
    }

    private void WatchDog()
    {
        if (_lastScroll < AvonicConfig.Now() - WatchDogIdle)
        {
            OnScrollEnd();
        }
        else
        {
            _watchDog = AvonicConfig.Schedule(WatchDog, WatchDogInterval);
        }
    }

    private void OnScrollEnd()
    {
        _watchDog?.Dispose();
        _watchDog = null;
        if (_isScrolling)
        {
            _isScrolling = false;

            // Logged, as emit() reports it: it's raised in the detach too, whose work and Avalonia's must go on (#360)
            ReportException.Raise(this, new ScrollBaseDetailEventArgs(IonScrollEndEvent, false));
        }
    }

    /// <summary><c>updateScrollDetail</c>. The state lasts between scrolls, as Ionic's one detail object does.</summary>
    private void RaiseScroll(bool shouldStart)
    {
        if (_scroll is not { } scroll)
        {
            return;
        }

        var timestamp = AvonicConfig.Now().TotalMilliseconds;
        var previous = _detail;
        var current = previous;
        var currentX = scroll.Offset.X;
        var currentY = scroll.Offset.Y;
        var timeDelta = timestamp - previous.CurrentTime;

        if (shouldStart)
        {
            current.StartTime = timestamp;
            current.StartX = currentX;
            current.StartY = currentY;
            current.VelocityX = current.VelocityY = 0;
        }

        current.CurrentTime = timestamp;
        current.CurrentX = currentX;
        current.CurrentY = currentY;

        if (timeDelta is > 0 and < 100)
        {
            current.VelocityX = (currentX - previous.CurrentX) / timeDelta * 0.7 + current.VelocityX * 0.3;
            current.VelocityY = (currentY - previous.CurrentY) / timeDelta * 0.7 + current.VelocityY * 0.3;
        }

        _detail = current;
        RaiseEvent(new ScrollDetailEventArgs(IonScrollEvent)
        {
            ScrollTop = currentY,
            ScrollLeft = currentX,
            StartX = current.StartX,
            StartY = current.StartY,
            StartTime = current.StartTime,
            CurrentX = currentX,
            CurrentY = currentY,
            VelocityX = current.VelocityX,
            VelocityY = current.VelocityY,
            DeltaX = currentX - current.StartX,
            DeltaY = currentY - current.StartY,
            CurrentTime = timestamp,
        });
    }

    private sealed class ContentAutomationPeer(AvonicContent owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }

    private struct ScrollState
    {
        public double StartX, StartY, StartTime, CurrentX, CurrentY, VelocityX, VelocityY, CurrentTime;
    }


}
