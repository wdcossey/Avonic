using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Animation;
using Avonic.Components.Behaviors;
using Avonic.Components.Overlays;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic's <c>ion-popover</c>, md: content in a box beside a reference, over a backdrop. Present it in code
/// (<c>new AvonicPopover { Content = … }.Present(PopoverEvent.From(e))</c>), or declare it in a page and open it with
/// <see cref="AvonicOverlay.Trigger"/> and <see cref="TriggerAction"/>, or <see cref="AvonicOverlay.IsOpen"/>: it's then moved to
/// the overlay layer while it's presented, as Ionic teleports an inline popover. A popover declared in another's content is nested:
/// a submenu. See <c>docs/components/ion-popover/README.md</c>.
/// </summary>
[TemplatePart("PART_Backdrop", typeof(AvonicBackdrop))]
[TemplatePart("PART_Wrapper", typeof(PopoverPanel))]
[TemplatePart("PART_Content", typeof(Border))]
[TemplatePart("PART_ContentPresenter", typeof(ContentPresenter))]
[TemplatePart("PART_Scroll", typeof(ScrollViewer))]
[PseudoClasses(Nested, ":side-top", ":side-right", ":side-bottom", ":side-left", ":side-start", ":side-end")]
public partial class AvonicPopover : AvonicOverlay
{
    /// <summary>Ionic's <c>popover-nested</c>: it's in another popover's content.</summary>
    public const string Nested = ":nested";

    /// <summary><c>--backdrop-opacity</c>'s md fallback, <c>var(--ion-backdrop-opacity, 0.32)</c>.</summary>
    internal const double DefaultBackdropOpacity = 0.32;

    /// <summary>Ionic <c>backdropDismiss</c>: a tap on the backdrop, Escape and back dismiss it.</summary>
    public static readonly StyledProperty<bool> BackdropDismissProperty =
        AvaloniaProperty.Register<AvonicPopover, bool>(nameof(BackdropDismiss), defaultValue: true);

    /// <summary>Ionic <c>showBackdrop</c>: whether the backdrop darkens the screen. It's there and takes a tap either way.</summary>
    public static readonly StyledProperty<bool> ShowBackdropProperty =
        AvaloniaProperty.Register<AvonicPopover, bool>(nameof(ShowBackdrop), defaultValue: true);

    /// <summary>Ionic <c>focusTrap</c>.</summary>
    public static readonly StyledProperty<bool> FocusTrapProperty =
        AvaloniaProperty.Register<AvonicPopover, bool>(nameof(FocusTrap), defaultValue: true);

    /// <summary>
    /// Ionic <c>keepContentsMounted</c>: the content is in the visual tree from when the popover is attached, and stays after a
    /// dismiss. Otherwise it's there only while the popover is presented, as a framework mounts an inline popover's content.
    /// </summary>
    public static readonly StyledProperty<bool> KeepContentsMountedProperty =
        AvaloniaProperty.Register<AvonicPopover, bool>(nameof(KeepContentsMounted));

    /// <summary>Ionic <c>dismissOnSelect</c>: a click in the content dismisses it.</summary>
    public static readonly StyledProperty<bool> DismissOnSelectProperty =
        AvaloniaProperty.Register<AvonicPopover, bool>(nameof(DismissOnSelect));

    /// <summary>Ionic <c>side</c>: which side of the reference it's on.</summary>
    public static readonly StyledProperty<PopoverSide> SideProperty =
        AvaloniaProperty.Register<AvonicPopover, PopoverSide>(nameof(Side), PopoverSide.Bottom);

    /// <summary>Ionic <c>alignment</c>: <c>start</c> in md, which <c>componentWillLoad</c> gives it when it's unset.</summary>
    public static readonly StyledProperty<PopoverAlignment> AlignmentProperty =
        AvaloniaProperty.Register<AvonicPopover, PopoverAlignment>(nameof(Alignment), PopoverAlignment.Start);

    /// <summary>Ionic <c>reference</c>: the trigger's box, or the event's point.</summary>
    public static readonly StyledProperty<PopoverReference> ReferenceProperty =
        AvaloniaProperty.Register<AvonicPopover, PopoverReference>(nameof(Reference), PopoverReference.Trigger);

    /// <summary>Ionic <c>size</c>: <c>--width</c>, or the reference's width.</summary>
    public static readonly StyledProperty<PopoverSize> SizeProperty =
        AvaloniaProperty.Register<AvonicPopover, PopoverSize>(nameof(Size), PopoverSize.Auto);

    /// <summary>Ionic <c>triggerAction</c>: what on the <see cref="AvonicOverlay.Trigger"/> presents it.</summary>
    public static readonly StyledProperty<PopoverTriggerAction> TriggerActionProperty =
        AvaloniaProperty.Register<AvonicPopover, PopoverTriggerAction>(nameof(TriggerAction), PopoverTriggerAction.Click);

    /// <summary>Ionic <c>event</c>: what <see cref="AvonicOverlay.Present()"/> positions it by when it's given none.</summary>
    public static readonly StyledProperty<PopoverEvent?> EventProperty =
        AvaloniaProperty.Register<AvonicPopover, PopoverEvent?>(nameof(Event));

    /// <summary>The default slot.</summary>
    public static readonly StyledProperty<object?> ContentProperty =
        ContentControl.ContentProperty.AddOwner<AvonicPopover>();

    /// <summary>The template for <see cref="Content"/> when it isn't a control.</summary>
    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        ContentControl.ContentTemplateProperty.AddOwner<AvonicPopover>();

    /// <summary>Ionic <c>ionPopoverWillPresent</c>, raised before <see cref="AvonicOverlay.WillPresent"/>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonPopoverWillPresentEvent =
        RoutedEvent.Register<AvonicPopover, RoutedEventArgs>(nameof(IonPopoverWillPresent), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionPopoverDidPresent</c>, raised before <see cref="AvonicOverlay.DidPresent"/>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonPopoverDidPresentEvent =
        RoutedEvent.Register<AvonicPopover, RoutedEventArgs>(nameof(IonPopoverDidPresent), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionPopoverWillDismiss</c>, raised before <see cref="AvonicOverlay.WillDismiss"/>.</summary>
    public static readonly RoutedEvent<OverlayEventArgs> IonPopoverWillDismissEvent =
        RoutedEvent.Register<AvonicPopover, OverlayEventArgs>(nameof(IonPopoverWillDismiss), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionPopoverDidDismiss</c>, raised before <see cref="AvonicOverlay.DidDismiss"/>.</summary>
    public static readonly RoutedEvent<OverlayEventArgs> IonPopoverDidDismissEvent =
        RoutedEvent.Register<AvonicPopover, OverlayEventArgs>(nameof(IonPopoverDidDismiss), RoutingStrategies.Bubble);

    /// <summary>
    /// What a call to <see cref="Present(PopoverEvent?)"/> or <c>presentFromTrigger</c> gave, for <see cref="OnPresenting"/>, which
    /// runs in the same asynchronous flow under the lock: Ionic's arguments to <c>present()</c>. Kept with the popover it's for, so
    /// another popover presented from inside the flow doesn't read it.
    /// </summary>
    private static readonly AsyncLocal<PresentCall?> s_presentCall = new();

    /// <summary>A call to <see cref="Dismiss(object?, string?, bool)"/> with <c>dismissParentPopover</c> false, for <see cref="OnDismissing"/>.</summary>
    private static readonly AsyncLocal<AvonicPopover?> s_keepParent = new();

    private AvonicBackdrop? _backdrop;
    private PopoverPanel? _wrapper;
    private Action? _removeWrapperClick;
    private Border? _content;
    private ContentPresenter? _presenter;
    private ScrollViewer? _scroll;
    private bool _mounted;
    private AvonicPopover? _listenedTo;
    private AvonicPopover? _parentPopover;
    private IDisposable? _direction;
    private IDisposable? _origin;

    /// <summary>The transform's origin the enter animation worked out, in the content's own coordinates, given with its place.</summary>
    private RelativePoint _pendingOrigin;
    private PopoverEvent? _presentEvent;
    private bool _focusDescendantOnPresent;

    /// <summary>Initializes a new instance of the <see cref="AvonicPopover"/> class.</summary>
    public AvonicPopover()
    {
        // The safe areas inside, 0: ::slotted(.popover-viewport). The popover's position reads the host's. In the popover's own
        // Styles, as the card's: a lookup reads them after its Resources, so an app's own key there wins, and an app can't replace
        // them, as it can Resources (XAML's <AvonicPopover.Resources><ResourceDictionary>).
        Styles.Add(new Styles
        {
            Resources =
            {
                [AppSafeArea.TopKey] = 0d,
                [AppSafeArea.BottomKey] = 0d,
                [AppSafeArea.LeftKey] = 0d,
                [AppSafeArea.RightKey] = 0d,
            },
        });
        UpdateSide();
    }

    /// <summary>If <see langword="true"/>, the popover will be dismissed when the backdrop is clicked.</summary>
    public bool BackdropDismiss
    {
        get => GetValue(BackdropDismissProperty);
        set => SetValue(BackdropDismissProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, a backdrop will be displayed behind the popover. This property controls whether or not the
    /// backdrop darkens the screen when the popover is presented. It does not control whether or not the backdrop is active or
    /// present.
    /// </summary>
    public bool ShowBackdrop
    {
        get => GetValue(ShowBackdropProperty);
        set => SetValue(ShowBackdropProperty, value);
    }

    /// <summary>
    /// <para>
    /// If <see langword="true"/>, focus will not be allowed to move outside of this overlay. If <see langword="false"/>, focus
    /// will be allowed to move outside of the overlay.
    /// </para>
    /// <para>
    /// In most scenarios this property should remain set to <see langword="true"/>. Setting this property to
    /// <see langword="false"/> can cause severe accessibility issues as users relying on assistive technologies may be able to
    /// move focus into a confusing state. We recommend only setting this to <see langword="false"/> when absolutely necessary.
    /// </para>
    /// <para>
    /// Developers may want to consider disabling focus trapping if this overlay presents a non-Avonic overlay from a 3rd party
    /// library. Developers would disable focus trapping on the Avonic overlay when presenting the 3rd party overlay and then
    /// re-enable focus trapping when dismissing the 3rd party overlay and moving focus back to the Avonic overlay.
    /// </para>
    /// </summary>
    public bool FocusTrap
    {
        get => GetValue(FocusTrapProperty);
        set => SetValue(FocusTrapProperty, value);
    }

    /// <summary>
    /// <para>
    /// If <see langword="true"/>, the <see cref="Content"/> passed into <see cref="AvonicPopover"/> will automatically be mounted
    /// when the popover is created. The component will remain mounted even when the popover is dismissed. However, the component
    /// will be destroyed when the popover is destroyed. This property is not reactive and should only be used when initially
    /// creating a popover.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Mounted is in the visual tree: from when the popover is attached, and after a dismiss. Otherwise the content is there only
    /// while the popover is presented, as a framework mounts an inline popover's content. It applies to every popover, where
    /// Ionic's applies only to inline popovers in JavaScript frameworks.
    /// </remarks>
    public bool KeepContentsMounted
    {
        get => GetValue(KeepContentsMountedProperty);
        set => SetValue(KeepContentsMountedProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, the popover will be automatically dismissed when the content has been clicked.
    /// </summary>
    public bool DismissOnSelect
    {
        get => GetValue(DismissOnSelectProperty);
        set => SetValue(DismissOnSelectProperty, value);
    }

    /// <summary>
    /// Describes which side of the <see cref="Reference"/> point to position the popover on. The
    /// <see cref="PopoverSide.Start"/> and <see cref="PopoverSide.End"/> values are RTL-aware, and the
    /// <see cref="PopoverSide.Left"/> and <see cref="PopoverSide.Right"/> values are not.
    /// </summary>
    public PopoverSide Side
    {
        get => GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    /// <summary>
    /// Describes how to align the popover content with the <see cref="Reference"/> point. Defaults to
    /// <see cref="PopoverAlignment.Start"/>, as in <c>md</c> mode.
    /// </summary>
    /// <remarks>Avonic is md only: Ionic's <c>ios</c> mode defaults to <see cref="PopoverAlignment.Center"/>.</remarks>
    public PopoverAlignment Alignment
    {
        get => GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    /// <summary>
    /// Describes what to position the popover relative to. If <see cref="PopoverReference.Trigger"/>, the popover will be
    /// positioned relative to the trigger button. If passing in an event, this is determined via
    /// <see cref="PopoverEvent.Target"/>. If <see cref="PopoverReference.Event"/>, the popover will be positioned relative to
    /// the x/y coordinates of the trigger action. If passing in an event, this is determined via
    /// <see cref="PopoverEvent.ClientPosition"/>.
    /// </summary>
    public PopoverReference Reference
    {
        get => GetValue(ReferenceProperty);
        set => SetValue(ReferenceProperty, value);
    }

    /// <summary>
    /// Describes how to calculate the popover width. If <see cref="PopoverSize.Cover"/>, the popover width will match the width
    /// of the trigger. If <see cref="PopoverSize.Auto"/>, the popover width will be set to a static default value.
    /// </summary>
    public PopoverSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// Describes what kind of interaction with the trigger that should cause the popover to open. Does not apply when the
    /// <see cref="AvonicOverlay.Trigger"/> property is <see langword="null"/>. If <see cref="PopoverTriggerAction.Click"/>, the
    /// popover will be presented when the trigger is left clicked. If <see cref="PopoverTriggerAction.Hover"/>, the popover will
    /// be presented when a pointer hovers over the trigger. If <see cref="PopoverTriggerAction.ContextMenu"/>, the popover will
    /// be presented when the trigger is right clicked on desktop and long pressed on mobile. This will also prevent your
    /// device's normal context menu from appearing.
    /// </summary>
    public PopoverTriggerAction TriggerAction
    {
        get => GetValue(TriggerActionProperty);
        set => SetValue(TriggerActionProperty, value);
    }

    /// <summary>The event to pass to the popover animation.</summary>
    /// <remarks>What <see cref="AvonicOverlay.Present()"/> positions the popover by when it's given none.</remarks>
    public PopoverEvent? Event
    {
        get => GetValue(EventProperty);
        set => SetValue(EventProperty, value);
    }

    /// <summary>Content is placed inside of the popover's <c>content</c> part.</summary>
    [Content]
    [DependsOn(nameof(ContentTemplate))]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>The template for <see cref="Content"/> when it isn't a control.</summary>
    public IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <summary>Emitted before the popover has presented.</summary>
    public event EventHandler<RoutedEventArgs>? IonPopoverWillPresent
    {
        add => AddHandler(IonPopoverWillPresentEvent, value);
        remove => RemoveHandler(IonPopoverWillPresentEvent, value);
    }

    /// <summary>Emitted after the popover has presented.</summary>
    public event EventHandler<RoutedEventArgs>? IonPopoverDidPresent
    {
        add => AddHandler(IonPopoverDidPresentEvent, value);
        remove => RemoveHandler(IonPopoverDidPresentEvent, value);
    }

    /// <summary>Emitted before the popover has dismissed.</summary>
    public event EventHandler<OverlayEventArgs>? IonPopoverWillDismiss
    {
        add => AddHandler(IonPopoverWillDismissEvent, value);
        remove => RemoveHandler(IonPopoverWillDismissEvent, value);
    }

    /// <summary>Emitted after the popover has dismissed.</summary>
    public event EventHandler<OverlayEventArgs>? IonPopoverDidDismiss
    {
        add => AddHandler(IonPopoverDidDismissEvent, value);
        remove => RemoveHandler(IonPopoverDidDismissEvent, value);
    }

    /// <summary>Whether the content is in the visual tree: presented, or kept mounted.</summary>
    internal bool IsContentMounted => _mounted;

    /// <summary>The backdrop part.</summary>
    internal AvonicBackdrop? Backdrop => _backdrop;

    /// <summary>The <c>wrapper</c>, <c>.popover-wrapper</c>.</summary>
    internal PopoverPanel? Wrapper => _wrapper;

    /// <summary>The <c>content</c> part, <c>.popover-content</c>.</summary>
    internal Border? ContentPart => _content;

    /// <summary>Ionic's <c>parentPopover</c>: the popover whose content this one was in when it was first attached.</summary>
    internal AvonicPopover? ParentPopover => _parentPopover;

    /// <inheritdoc/>
    protected internal override bool BackdropDismissEnabled => BackdropDismiss;

    /// <inheritdoc/>
    protected internal override bool FocusTrapEnabled => FocusTrap;

    /// <inheritdoc/>
    protected override RoutedEvent<RoutedEventArgs> ControlWillPresentEvent => IonPopoverWillPresentEvent;

    /// <inheritdoc/>
    protected override RoutedEvent<RoutedEventArgs> ControlDidPresentEvent => IonPopoverDidPresentEvent;

    /// <inheritdoc/>
    protected override RoutedEvent<OverlayEventArgs> ControlWillDismissEvent => IonPopoverWillDismissEvent;

    /// <inheritdoc/>
    protected override RoutedEvent<OverlayEventArgs> ControlDidDismissEvent => IonPopoverDidDismissEvent;

    /// <summary>The options <c>present()</c> gives the enter animation.</summary>
    protected override object? AnimationOptions => new PopoverAnimationOptions(_presentEvent, Size, TriggerElement, Reference, Side, Alignment);

    /// <summary>
    /// <c>md.enter.js</c>: the place worked out from the layout, then 300 ms on <c>cubic-bezier(0.36,0.66,0.04,1)</c>: the backdrop to
    /// <c>--backdrop-opacity</c>, the wrapper 0.01 to 1 over its own 150 ms, the content <c>scale(0.8)</c> to 1 from its origin.
    /// </summary>
    protected override AnimationBuilder MdEnterAnimation => (baseElement, options) =>
    {
        var popover = (AvonicPopover)baseElement;
        var place = popover.WorkOutPlace(options as PopoverAnimationOptions ?? (PopoverAnimationOptions)popover.AnimationOptions!);
        var backdrop = AvonicAnimation.Create()
            .AddElement(popover._backdrop)
            .FromTo("opacity", 0.01, popover.BackdropOpacity())
            .BeforeStyles(new() { ["pointer-events"] = "none" })
            .AfterClearStyles(["pointer-events"]);
        var wrapper = AvonicAnimation.Create()
            .AddElement(popover._wrapper)
            .Duration(150)
            .FromTo("opacity", 0.01, 1);
        // Ionic's fifth, .popover-viewport 0.01 to 1, looks for it in the shadow root, where the slotted viewport isn't: it
        // animates nothing (measured, M1), so it isn't here.
        var content = AvonicAnimation.Create()
            .AddElement(popover._content)
            .BeforeAddWrite(() => popover.ApplyPlace(place))
            .FromTo("transform", "scale(0.8)", "scale(1)");
        return AvonicAnimation.Create()
            .Easing("cubic-bezier(0.36,0.66,0.04,1)")
            .Duration(300)
            .AddAnimation(backdrop, wrapper, content);
    };

    /// <summary><c>md.leave.js</c>: 150 ms, <c>ease</c>, the backdrop to 0 and the wrapper 0.99 to 0; then the place is taken away.</summary>
    protected override AnimationBuilder MdLeaveAnimation => (baseElement, _) =>
    {
        var popover = (AvonicPopover)baseElement;
        var backdrop = AvonicAnimation.Create()
            .AddElement(popover._backdrop)
            .FromTo("opacity", popover.BackdropOpacity(), 0);
        var wrapper = AvonicAnimation.Create()
            .AddElement(popover._wrapper)
            .FromTo("opacity", 0.99, 0);
        return AvonicAnimation.Create()
            .Easing("ease")
            .AfterAddWrite(popover.ClearPlace)
            .Duration(150)
            .AddAnimation(backdrop, wrapper);
    };

    /// <summary>
    /// Ionic <c>present(event)</c>: positioned by <paramref name="ev"/>, or by <see cref="Event"/> when it's null. The select presents
    /// its popover this way, with itself as the target.
    /// </summary>
    public Task Present(PopoverEvent? ev) => PresentWith(ev, focusDescendant: false);

    /// <summary>
    /// Ionic <c>dismiss(data, role, dismissParentPopover)</c>: with <paramref name="dismissParentPopover"/> false, a nested popover
    /// is dismissed alone. <see cref="AvonicOverlay.Dismiss(object?, string?)"/> is this with true.
    /// </summary>
    public Task<bool> Dismiss(object? data, string? role, bool dismissParentPopover)
    {
        if (dismissParentPopover)
        {
            return Dismiss(data, role);
        }

        var previous = s_keepParent.Value;
        s_keepParent.Value = this;
        try
        {
            return Dismiss(data, role);
        }
        finally
        {
            s_keepParent.Value = previous;
        }
    }

    /// <summary>Ionic's <c>presentFromTrigger(event, focusDescendant)</c>.</summary>
    internal Task PresentWith(PopoverEvent? ev, bool focusDescendant)
    {
        var previous = s_presentCall.Value;
        s_presentCall.Value = new PresentCall(this, ev, focusDescendant);
        try
        {
            // One made in code presents in its event's window, as Ionic's has one document; an inline one in its own.
            if (Parent is null && (ev ?? Event)?.Target is { } target && TopLevel.GetTopLevel(target) is { } top)
            {
                while (top is PopupRoot { ParentTopLevel: { } parent })
                {
                    top = parent;
                }

                return Present(top);
            }

            return Present();
        }
        finally
        {
            s_presentCall.Value = previous;
        }
    }

    /// <summary>A present from input, which nothing awaits, its fault logged.</summary>
    internal void PresentFromTrigger(PopoverEvent? ev, bool focusDescendant = false) =>
        LogFault(PresentWith(ev, focusDescendant), "present");

    /// <summary>A dismiss from input of this popover alone, which nothing awaits, its fault logged.</summary>
    internal void DismissAlone() => LogFault(Dismiss(null, null, dismissParentPopover: false), "dismiss");

    /// <summary>
    /// Ionic's own <c>present()</c> before the shared one: the event and whether to focus inside after, the direction it has in its
    /// page, the content mounted, the keyboard and the dismiss interactions.
    /// </summary>
    protected override void OnPresenting()
    {
        var call = s_presentCall.Value is { } c && ReferenceEquals(c.Popover, this) ? c : null;
        _presentEvent = call?.Event ?? Event;
        _focusDescendantOnPresent = call?.FocusDescendant ?? false;

        // dir copied from where it is, unless it has its own, as it's hoisted out of its page.
        _direction?.Dispose();
        _direction = null;
        if (!IsSet(FlowDirectionProperty))
        {
            var direction = ((Visual?)Placeholder ?? this).FlowDirection;
            _direction = SetValue(FlowDirectionProperty, direction, BindingPriority.Style);
        }

        Mount(true);
        ConfigureKeyboardInteraction();
        ConfigureDismissInteraction();
    }

    /// <summary>Ionic's own <c>present()</c> after the shared one: the first focusable inside, after a keyboard activation.</summary>
    protected override void OnPresented()
    {
        if (_focusDescendantOnPresent)
        {
            _focusDescendantOnPresent = false;
            FocusFirstDescendant();
        }
    }

    /// <summary>Ionic's own <c>dismiss()</c> before the shared one: the parent popover first, not awaited, unless it's to stay.</summary>
    protected override Task<bool> OnDismissing(object? data, string? role)
    {
        // Only while it's shown: one click here can come as a tap and a button's click, each a dismiss, where Ionic's is one, and
        // a second, late dismiss of the parent could close a menu opened again meanwhile.
        var keepParent = ReferenceEquals(s_keepParent.Value, this);
        if (!keepParent && IsShown && _parentPopover is { } parent)
        {
            // Not awaited, and its own lock first, a microtask: its events come after this one's willDismiss (M7).
            Dispatcher.UIThread.Post(() => LogFault(parent.Dismiss(data, role), "dismiss"));
        }

        return Task.FromResult(true);
    }

    /// <summary>Ionic's own <c>dismiss()</c> after the shared one: the interactions go, the content is unmounted, the direction goes.</summary>
    protected override void OnDismissed(bool dismissed)
    {
        if (!dismissed)
        {
            return;
        }

        // The keyboard's handler stays: no key reaches a dismissed popover, and the next present replaces it.
        RemoveDismissInteraction();
        if (!KeepContentsMounted)
        {
            Mount(false);
        }

        _direction?.Dispose();
        _direction = null;
        _presentEvent = null;

        // Back in a place that has left the tree, which nothing will detach again: the parent and its listener go now.
        if (!((ILogical)this).IsAttachedToLogicalTree)
        {
            LeaveParent();
        }
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _backdrop = e.NameScope.Find<AvonicBackdrop>("PART_Backdrop");
        _removeWrapperClick?.Invoke();
        _wrapper = e.NameScope.Find<PopoverPanel>("PART_Wrapper");
        _removeWrapperClick = _wrapper is null ? null : PopoverClick.Listen(_wrapper, OnWrapperClick);
        _content = e.NameScope.Find<Border>("PART_Content");
        if (_presenter is not null)
        {
            _presenter.Content = null;
        }

        _presenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        _scroll = e.NameScope.Find<ScrollViewer>("PART_Scroll");
        UpdatePresenter();
        UpdateNested();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty)
        {
            if (change.OldValue is ILogical oldChild)
            {
                LogicalChildren.Remove(oldChild);
            }

            if (change.NewValue is ILogical newChild && newChild.LogicalParent is null)
            {
                LogicalChildren.Add(newChild);
            }

            UpdatePresenter();
        }
        else if (change.Property == ContentTemplateProperty)
        {
            UpdatePresenter();
        }
        else if (change.Property == SideProperty)
        {
            UpdateSide();
        }
        else if (change.Property == TriggerActionProperty)
        {
            ConfigureTrigger();
        }
        else if (change.Property == KeepContentsMountedProperty && !IsShown)
        {
            if (change.GetNewValue<bool>() && TopLevel.GetTopLevel(this) is not null)
            {
                ApplyTemplate();
                Mount(true);
            }
            else if (!change.GetNewValue<bool>())
            {
                Mount(false);
            }
        }
    }

    /// <summary>
    /// Ionic's <c>componentWillLoad</c>: the parent popover, the closest one around it; and <c>componentDidLoad</c>'s listener to the
    /// parent's <c>ionPopoverWillDismiss</c>, which dismisses this one alone. Ionic finds the parent once and never removes the
    /// listener, so a parent keeps every nested popover it ever had, and one moved keeps following the old parent: here the
    /// listener is there while this one is in the tree, and the parent is found again at each attach (#343, ADR 0005,
    /// docs/infra/ionic-issues.md). The overlay host isn't a place: there it's presented, and its place is the placeholder.
    /// </summary>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        if (Parent is OverlayHost)
        {
            return;
        }

        _parentPopover = this.GetLogicalAncestors().OfType<AvonicPopover>().FirstOrDefault();
        ListenTo(_parentPopover);
        UpdateNested();
    }

    /// <summary>
    /// Ionic's <c>disconnectedCallback</c>, which has no such listener: removed, with the parent, unless it's only moved for its
    /// presentation. Out of its parent, it's no longer nested: presented from code, it has its backdrop, and its dismiss leaves the
    /// old parent.
    /// </summary>
    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        if (!IsMovedForPresentation)
        {
            LeaveParent();
        }
    }

    private void LeaveParent()
    {
        ListenTo(null);
        _parentPopover = null;
        UpdateNested();
    }

    private void ListenTo(AvonicPopover? parent)
    {
        if (ReferenceEquals(parent, _listenedTo))
        {
            return;
        }

        _listenedTo?.RemoveHandler(IonPopoverWillDismissEvent, OnParentWillDismiss);
        _listenedTo = parent;
        parent?.AddHandler(IonPopoverWillDismissEvent, OnParentWillDismiss);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // keepContentsMounted: mounted from creation, which here is the first attach to a page.
        if (KeepContentsMounted)
        {
            ApplyTemplate();
            Mount(true);
        }
    }

    private void OnParentWillDismiss(object? sender, OverlayEventArgs e)
    {
        // Its own lock first, a microtask: after the parent's willDismiss events (M7).
        if (ReferenceEquals(e.Source, _parentPopover))
        {
            Dispatcher.UIThread.Post(DismissAlone);
        }
    }

    /// <summary>Ionic's <c>popover-side-${side}</c>: <c>:side-bottom</c> and the rest, which no md rule reads but the nested offsets.</summary>
    private void UpdateSide()
    {
        foreach (var side in Enum.GetValues<PopoverSide>())
        {
            PseudoClasses.Set(":side-" + side.ToString().ToLowerInvariant(), side == Side);
        }
    }

    /// <summary><c>popover-nested</c>: no backdrop, and the offsets of <c>popover.md.css</c>.</summary>
    private void UpdateNested()
    {
        var nested = _parentPopover is not null;
        PseudoClasses.Set(Nested, nested);
        _backdrop?.IsVisible = !nested;
    }

    /// <summary>
    /// <c>var(--backdrop-opacity)</c>: <c>Avonic.Popover.BackdropOpacity</c>, falling back to <c>Avonic.BackdropOpacity</c>
    /// (<c>--ion-backdrop-opacity</c>), then 0.32.
    /// </summary>
    internal double BackdropOpacity()
    {
        foreach (var key in (string[])["Avonic.Popover.BackdropOpacity", "Avonic.BackdropOpacity"])
        {
            if (this.TryFindResource(key, ActualThemeVariant, out var value) && Css.IsSet(value) && value is double or float or int)
            {
                return Convert.ToDouble(value);
            }
        }

        return DefaultBackdropOpacity;
    }

    // ── Positioning: md.enter.js ───────────────────────────────────────────────────────────

    /// <summary>
    /// What <c>md.enter.js</c> works out before it plays: the content's box read from the layout, as <c>getBoundingClientRect</c>
    /// forces one, then <see cref="PopoverPosition"/>, in the top level's coordinates, which are the viewport's, left to right
    /// whatever the direction, as the client's are. The overlay host covers it; in a right-to-left window it's mirrored.
    /// </summary>
    private PopoverPanel.Placement? WorkOutPlace(PopoverAnimationOptions options)
    {
        if (_content is null || _wrapper is null || Parent is not Visual host || TopLevel.GetTopLevel(this) is not { } root)
        {
            return null;
        }

        UpdateLayout();
        var rtl = FlowDirection == FlowDirection.RightToLeft;
        var bodyWidth = host.Bounds.Width;
        var bodyHeight = host.Bounds.Height;
        var cover = options.Size == PopoverSize.Cover;
        var referenceElement = options.Trigger ?? options.Event?.Target;
        var contentWidth = _content.Bounds.Width;
        var contentHeight = _content.Bounds.Height;
        if (cover && referenceElement is not null && BoxIn(referenceElement, root) is { } referenceBox)
        {
            contentWidth = referenceBox.Width;
        }

        var defaultPosition = new PopoverPosition.Result(
            bodyHeight / 2 - contentHeight / 2, bodyWidth / 2 - contentWidth / 2, null, rtl ? 1 : 0, 0);
        var reference = referenceElement is null ? null : BoxIn(referenceElement, root);
        Point? point = options.Event is { } ev ? PointIn(ev, root) ?? default(Point) : null;
        var results = PopoverPosition.GetPopoverPosition(rtl, contentWidth, contentHeight, options.Reference, options.Side,
            options.Alignment, defaultPosition, reference, point);

        // md's padding and the safe areas, none for cover; the CSS adds the real safe area wherever it's checked.
        var safe = SafeArea(host);
        var adjusted = PopoverPosition.CalculateWindowAdjustment(options.Side, results.Top, results.Left,
            cover ? 0 : PopoverPosition.MdBodyPadding, bodyWidth, bodyHeight, contentWidth, contentHeight, cover ? default : safe,
            results.OriginX, results.OriginY, results.Reference);
        var left = adjusted.Left + (adjusted.CheckSafeAreaLeft ? safe.Left : 0) - (adjusted.CheckSafeAreaRight ? safe.Right : 0);
        var top = adjusted.Top + (adjusted.CheckSafeAreaTop ? safe.Top : 0);
        double? bottom = adjusted.Bottom is { } b ? b + (adjusted.CheckSafeAreaBottom ? safe.Bottom : 0) : null;
        var mirrored = _wrapper.TransformToVisual(root) is { } m && m.M11 < 0;
        _pendingOrigin = new RelativePoint(mirrored ? 1 - adjusted.OriginX : adjusted.OriginX, adjusted.OriginY, RelativeUnit.Relative);
        return new PopoverPanel.Placement(top, left, bottom, cover ? contentWidth : null, mirrored);
    }

    /// <summary>The content's <c>beforeStyles</c> and the base's <c>beforeAddWrite</c>: the place, the origin, cover's width.</summary>
    private void ApplyPlace(PopoverPanel.Placement? place)
    {
        if (_wrapper is null || _content is null || place is null)
        {
            return;
        }

        _wrapper.Place = place;
        _origin?.Dispose();
        _origin = _content.SetValue(RenderTransformOriginProperty, _pendingOrigin, BindingPriority.Animation);
    }

    /// <summary>The leave's <c>afterAddWrite</c>: <c>top</c>, <c>left</c>, <c>bottom</c>, <c>transform-origin</c> and <c>--width</c> removed.</summary>
    private void ClearPlace()
    {
        _wrapper?.Place = null;
        _origin?.Dispose();
        _origin = null;
    }

    /// <summary>
    /// An element's box in the top level's coordinates, as <c>getBoundingClientRect</c>; through the screen for one in a popup
    /// of the window, which is a top level of its own; null for one in no window.
    /// </summary>
    private static Rect? BoxIn(Visual element, Visual root)
    {
        if (element.TransformToVisual(root) is { } matrix)
        {
            return new Rect(element.Bounds.Size).TransformToAABB(matrix);
        }

        return ThroughScreen(element, default, root) is { } topLeft && ThroughScreen(element, new Point(element.Bounds.Width, element.Bounds.Height), root) is { } bottomRight
            ? new Rect(topLeft, bottomRight)
            : null;
    }

    /// <summary>A point of one top level's in another's coordinates, through the screen; null if either isn't in a window.</summary>
    private static Point? ThroughScreen(Visual from, Point point, Visual root) =>
        TopLevel.GetTopLevel(from) is not null && TopLevel.GetTopLevel(root) is not null
            ? root.PointToClient(from.PointToScreen(point))
            : null;

    /// <summary>The event's point in the popover's top level; null with none, or out of its window.</summary>
    private Point? PointIn(PopoverEvent ev, Visual root)
    {
        if (ev.ClientPosition is not { } point)
        {
            return null;
        }

        var top = ev.Target is { } target ? TopLevel.GetTopLevel(target) : TopLevel.GetTopLevel(this);
        return top is null ? null : top.TranslatePoint(point, root) ?? ThroughScreen(top, point, root);
    }

    /// <summary><c>getSafeAreaInsets</c>: the <c>Avonic.SafeArea*</c> keys as the host reads them, outside the popover's own zeros.</summary>
    private static Thickness SafeArea(Visual host)
    {
        double Read(string key) => host is IResourceHost resources && resources.TryFindResource(key, out var value) && value is double d ? d : 0;
        return new Thickness(Read(AppSafeArea.LeftKey), Read(AppSafeArea.TopKey), Read(AppSafeArea.RightKey), Read(AppSafeArea.BottomKey));
    }

    // ── Content ───────────────────────────────────────────────────────────────────────────

    private void Mount(bool mounted)
    {
        _mounted = mounted;

        // The presenter is inside the scroller, whose own template waits for a measure that a hidden popover doesn't have.
        if (mounted)
        {
            _scroll?.ApplyTemplate();
        }

        UpdatePresenter();
    }

    private void UpdatePresenter()
    {
        if (_presenter is null)
        {
            return;
        }

        _presenter.ContentTemplate = ContentTemplate;
        _presenter.Content = _mounted ? Content : null;

        // .popover-content is overflow: auto, and the viewport a flex column: an ion-content in it has min-height: 0, so it
        // shrinks to the box and scrolls itself; anything else is as tall as it is, and the box scrolls it.
        _scroll?.VerticalScrollBarVisibility = Content is AvonicContent ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
    }

    /// <summary>Ionic's <c>focusFirstDescendant(el)</c>: the first focusable element in the content, else the popover.</summary>
    private void FocusFirstDescendant()
    {
        var first = (_presenter as Visual ?? this).GetVisualDescendants().OfType<InputElement>()
            .FirstOrDefault(e => e.Focusable && e.IsEffectivelyEnabled && e.IsEffectivelyVisible && KeyboardNavigation.GetIsTabStop(e));
        if (first is not null)
        {
            first.Focus(NavigationMethod.Directional);
        }
        else
        {
            Focus();
        }
    }

    /// <summary>What a call to <c>present</c> gave.</summary>
    private sealed record PresentCall(AvonicPopover Popover, PopoverEvent? Event, bool FocusDescendant);
}

/// <summary>The options <c>present()</c> gives the popover's enter animation, as Ionic's <c>opts</c>.</summary>
/// <param name="Event"><c>event || this.event</c>.</param>
/// <param name="Size"><c>size</c>.</param>
/// <param name="Trigger"><c>triggerEl</c>.</param>
/// <param name="Reference"><c>reference</c>.</param>
/// <param name="Side"><c>side</c>.</param>
/// <param name="Alignment"><c>align</c>.</param>
public sealed record PopoverAnimationOptions(
    PopoverEvent? Event,
    PopoverSize Size,
    Visual? Trigger,
    PopoverReference Reference,
    PopoverSide Side,
    PopoverAlignment Alignment);
