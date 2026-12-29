using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-radio</c>: a radio with its label. Checked is internal, as Ionic's <c>checked</c> is <c>@State</c>: in an
/// <see cref="AvonicRadioGroup"/> it follows the group's <see cref="AvonicRadioGroup.Value"/>, and alone a click checks it for
/// good. The look is in the theme. See <c>docs/components/ion-radio/README.md</c>.
/// </summary>
/// <remarks>
/// Checked is the pseudoclass <c>:checked</c> (Ionic's <c>radio-checked</c>), and the automation peer's <c>IsSelected</c>
/// (<c>aria-checked</c>).
/// </remarks>
[TemplatePart("PART_Label", typeof(Control))]
[TemplatePart("PART_Container", typeof(Control))]
[TemplatePart("PART_Mark", typeof(Control))]
[PseudoClasses(":checked", ":in-item", ":slot-start", ":slot-end",
    ":label-placement-start", ":label-placement-end", ":label-placement-fixed", ":label-placement-stacked",
    ":justify-start", ":justify-end", ":justify-space-between", ":alignment-start", ":alignment-center")]
public class AvonicRadio : ContentControl, IItemControl
{
    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>alignment</c>: <c>align-items</c> of the label and the radio. Set, the radio fills its line.</summary>
    public static readonly StyledProperty<RadioAlignment?> AlignmentProperty =
        AvaloniaProperty.Register<AvonicRadio, RadioAlignment?>(nameof(Alignment));

    /// <summary>Ionic <c>color</c>.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicRadio>();

    /// <summary>Ionic <c>justify</c>: <c>justify-content</c> of the label and the radio. Set, the radio fills its line.</summary>
    public static readonly StyledProperty<RadioJustify?> JustifyProperty =
        AvaloniaProperty.Register<AvonicRadio, RadioJustify?>(nameof(Justify));

    /// <summary>Ionic <c>labelPlacement</c>.</summary>
    public static readonly StyledProperty<RadioLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvonicRadio, RadioLabelPlacement>(nameof(LabelPlacement));

    /// <summary>Ionic <c>value</c>. Null gets a unique one when the radio is attached, as <c>connectedCallback</c> gives it.</summary>
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<AvonicRadio, object?>(nameof(Value));

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>ionFocus</c>: the radio itself got focus.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonFocusEvent =
        RoutedEvent.Register<AvonicRadio, RoutedEventArgs>(nameof(IonFocus), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionBlur</c>: the radio itself lost focus.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonBlurEvent =
        RoutedEvent.Register<AvonicRadio, RoutedEventArgs>(nameof(IonBlur), RoutingStrategies.Bubble);

    /// <summary>Emitted when the radio button has focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonFocus
    {
        add => AddHandler(IonFocusEvent, value);
        remove => RemoveHandler(IonFocusEvent, value);
    }

    /// <summary>Emitted when the radio button loses focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonBlur
    {
        add => AddHandler(IonBlurEvent, value);
        remove => RemoveHandler(IonBlurEvent, value);
    }

    // ── State ────────────────────────────────────────────────────────────────────────────────

    /// <summary><c>radioButtonIds</c>, for <c>ion-rb-N</c>.</summary>
    private static int s_ids;

    private AvonicRadioGroup? _group;
    private bool _checked;
    private Control? _label;
    private readonly StyleValue<bool> _tabStop = new();
    private readonly StyleValue<bool> _activatable = new();
    private readonly StyleValue<bool> _focusVisible = new();

    static AvonicRadio()
    {
        // tabindex="-1": focusable, and not a tab stop until a group makes it one.
        FocusableProperty.OverrideDefaultValue<AvonicRadio>(true);
        IsTabStopProperty.OverrideDefaultValue<AvonicRadio>(false);

        // display: inline-block, as wide as its content. The theme stretches it where Ionic makes it a block.
        HorizontalAlignmentProperty.OverrideDefaultValue<AvonicRadio>(HorizontalAlignment.Left);

        // overflow: visible, for the focus circle around the ring. A TemplatedControl clips by default.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicRadio>(false);

        LabelPlacementProperty.Changed.AddClassHandler<AvonicRadio>((radio, _) => radio.UpdateClasses());
        JustifyProperty.Changed.AddClassHandler<AvonicRadio>((radio, _) => radio.UpdateClasses());
        AlignmentProperty.Changed.AddClassHandler<AvonicRadio>((radio, _) => radio.UpdateClasses());
        ValueProperty.Changed.AddClassHandler<AvonicRadio>((radio, _) =>
        {
            radio.UpdateState();
            radio._group?.RadiosChanged();
        });
        // radio.disabled: its own.
        IsEnabledProperty.Changed.AddClassHandler<AvonicRadio>((radio, _) => radio._group?.RadiosChanged());
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicRadio"/> class.</summary>
    public AvonicRadio()
    {
        // onClick, on the host: a DOM click on release, with no keys, as the radio is a div.
        // It lives as long as the radio, through the handlers it adds to it.
        _ = new NativeButton(this, _ => Click(), () => false, UpdateIsEffectivelyEnabled);

        AddHandler(GotFocusEvent, (_, e) =>
        {
            if (e.Source == this)
            {
                ReportException.Raise(this, new RoutedEventArgs(IonFocusEvent));
            }
        });
        AddHandler(LostFocusEvent, (_, e) =>
        {
            if (e.Source == this)
            {
                ReportException.Raise(this, new RoutedEventArgs(IonBlurEvent));
            }
        });

        // At style priority, as the classes and tabindex are, so an app's own value wins. Bound once, before any style, so that an
        // app's style still wins when the group or an item changes them after it.
        Bind(IsTabStopProperty, _tabStop, BindingPriority.Style);
        Bind(Activatable.IsEnabledProperty, _activatable, BindingPriority.Style);
        Bind(FocusVisible.IsEnabledProperty, _focusVisible, BindingPriority.Style);

        UpdateClasses();
        UpdateHostContext(inItem: false);
    }

    /// <summary>
    /// How to control the alignment of the radio and label on the cross axis. <see cref="RadioAlignment.Start"/>: The label and
    /// control will appear on the left of the cross axis in LTR, and on the right side in RTL.
    /// <see cref="RadioAlignment.Center"/>: The label and control will appear at the center of the cross axis in both LTR and
    /// RTL. Setting this property will change the radio <c>display</c> to <c>block</c>.
    /// </summary>
    /// <remarks>
    /// Set, the radio fills its line.
    /// </remarks>
    public RadioAlignment? Alignment
    {
        get => GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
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
    /// How to pack the label and radio within a line. <see cref="RadioJustify.Start"/>: The label and radio will appear on the
    /// left in LTR and on the right in RTL. <see cref="RadioJustify.End"/>: The label and radio will appear on the right in LTR
    /// and on the left in RTL. <see cref="RadioJustify.SpaceBetween"/>: The label and radio will appear on opposite ends of the
    /// line with space between the two elements. Setting this property will change the radio <c>display</c> to <c>block</c>.
    /// </summary>
    /// <remarks>
    /// Set, the radio fills its line.
    /// </remarks>
    public RadioJustify? Justify
    {
        get => GetValue(JustifyProperty);
        set => SetValue(JustifyProperty, value);
    }

    /// <summary>
    /// Where to place the label relative to the radio. <see cref="RadioLabelPlacement.Start"/>: The label will appear to the
    /// left of the radio in LTR and to the right in RTL. <see cref="RadioLabelPlacement.End"/>: The label will appear to the
    /// right of the radio in LTR and to the left in RTL. <see cref="RadioLabelPlacement.Fixed"/>: The label has the same
    /// behavior as <see cref="RadioLabelPlacement.Start"/> except it also has a fixed width. Long text will be truncated with
    /// ellipses ("..."). <see cref="RadioLabelPlacement.Stacked"/>: The label will appear above the radio regardless of the
    /// direction. The alignment of the label can be controlled with the <see cref="Alignment"/> property.
    /// </summary>
    public RadioLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <summary>The value of the radio.</summary>
    /// <remarks>
    /// Null gets a unique one when the radio is attached, as <c>connectedCallback</c> gives it.
    /// </remarks>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    ItemControlType IItemControl.ItemControlType => ItemControlType.Radio;

    /// <summary>Ionic's <c>checked</c>: <c>radio-checked</c>, <c>aria-checked</c>.</summary>
    internal bool IsChecked => _checked;

    /// <summary>The group around it, which Ionic finds with <c>closest('ion-radio-group')</c>.</summary>
    internal AvonicRadioGroup? Group => _group;

    /// <summary><c>firstInteractive.click()</c>, from an item whose padding was tapped.</summary>
    void IItemControl.OnItemTap() => Click();

    /// <summary>
    /// A DOM <c>click</c> on the radio: its own <c>onClick</c>, then the group's, which the click bubbles to. A disabled radio
    /// takes no click, from a press or from automation.
    /// </summary>
    internal void Click()
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        if (_group is { } group)
        {
            group.OnRadioClick(this);
        }
        else
        {
            // Alone, a radio can't be unchecked: there's no group to allow an empty selection.
            SetChecked(true);
        }
    }

    // ── The group ────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);

        // connectedCallback: a unique value, and the group.
        if (Value is null)
        {
            SetCurrentValue(ValueProperty, $"ion-rb-{s_ids++}");
        }

        _group = this.GetLogicalAncestors().OfType<AvonicRadioGroup>().FirstOrDefault();
        if (_group is not null)
        {
            _group.ValueChanged += UpdateState;
            UpdateState();
        }
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);

        if (_group is not null)
        {
            _group.ValueChanged -= UpdateState;
            _group.RadiosChanged();
            _group = null;
        }
    }

    /// <summary><c>updateState</c>: checked when the group's value is this one's.</summary>
    private void UpdateState()
    {
        if (_group is { } group)
        {
            SetChecked(group.Selects(Value));
        }
    }

    private void SetChecked(bool value)
    {
        if (_checked == value)
        {
            return;
        }

        _checked = value;
        PseudoClasses.Set(":checked", value);
        if (ControlAutomationPeer.FromElement(this) is { } peer)
        {
            peer.RaisePropertyChangedEvent(Avalonia.Automation.SelectionItemPatternIdentifiers.IsSelectedProperty, !value, value);
        }
    }

    /// <summary><c>setButtonTabindex</c>: 0 makes it the group's tab stop, at style priority, so an app's own value wins.</summary>
    internal void SetTabStop(bool value) => _tabStop.SetWhen(value, true);

    // ── Host context ─────────────────────────────────────────────────────────────────────────

    /// <summary>The item's <c>item-multiple-inputs</c>.</summary>
    private const string ItemMultipleInputs = AvonicItem.MultipleInputsPseudoClass;

    private ItemMultipleInputsObserver? _item;

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // hostContext('ion-item'), read at render, which is when it's attached here. itemFocusObserver: item-multiple-inputs
        // comes after this has rendered, so watch for it.
        _item?.Dispose();
        _item = ItemMultipleInputsObserver.Create(this, () => UpdateHostContext(inItem: true), ItemMultipleInputs);
        UpdateHostContext(_item is not null);

        // Here, not with the group above: it finds its radios in the visual tree, which they join after the logical.
        _group?.RadiosChanged();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _item?.Dispose();
        _item = null;
    }

    /// <summary>
    /// <c>in-item</c>, and <c>ion-activatable</c> only when not in one: the item is, as the radio is its cover. <c>ion-focusable</c>
    /// when not in one, or in a multi-input item, which has no cover, so each control draws its own indicator. <c>[slot=start]</c>
    /// and <c>[slot=end]</c> are a host's start and end slots, an item's or a toolbar's.
    /// </summary>
    private void UpdateHostContext(bool inItem)
    {
        PseudoClasses.Set(":in-item", inItem);
        var slot = (Parent as ContentPresenter)?.Name;
        PseudoClasses.Set(":slot-start", slot == "PART_Start");
        PseudoClasses.Set(":slot-end", slot == "PART_End");

        // At style priority, as the classes are, so an app's own value wins. A value it already has raises nothing, so a move
        // doesn't either.
        _activatable.Set(!inItem);
        _focusVisible.Set(!inItem || _item?.Has(ItemMultipleInputs) == true);
    }

    private void UpdateClasses()
    {
        var placement = LabelPlacement;
        PseudoClasses.Set(":label-placement-start", placement == RadioLabelPlacement.Start);
        PseudoClasses.Set(":label-placement-end", placement == RadioLabelPlacement.End);
        PseudoClasses.Set(":label-placement-fixed", placement == RadioLabelPlacement.Fixed);
        PseudoClasses.Set(":label-placement-stacked", placement == RadioLabelPlacement.Stacked);

        var justify = Justify;
        PseudoClasses.Set(":justify-start", justify == RadioJustify.Start);
        PseudoClasses.Set(":justify-end", justify == RadioJustify.End);
        PseudoClasses.Set(":justify-space-between", justify == RadioJustify.SpaceBetween);

        var alignment = Alignment;
        PseudoClasses.Set(":alignment-start", alignment == RadioAlignment.Start);
        PseudoClasses.Set(":alignment-center", alignment == RadioAlignment.Center);
    }

    // ── Template ─────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_label is not null)
        {
            _label.PropertyChanged -= OnLabelChanged;
        }

        _label = e.NameScope.Find<Control>("PART_Label");
        if (_label is not null)
        {
            _label.PropertyChanged += OnLabelChanged;
        }

        UpdateLabel();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // Ionic renders again when any of its props changes, and reads the label's textContent then.
        if (change.Property.OwnerType == typeof(AvonicRadio) || change.Property == ContentProperty
            || change.Property == ColorProperty || change.Property == IsEnabledProperty)
        {
            UpdateLabel();
        }
    }

    /// <summary>Data is what its template makes, once the presenter has made it.</summary>
    private void OnLabelChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty)
        {
            UpdateLabel();
        }
    }

    /// <summary>
    /// <c>label-text-wrapper-hidden</c>: <c>el.textContent === ''</c>, which Ionic reads at each render, so an icon alone, with no
    /// text, hides the label, measured in Chromium. Here at each change of the content and each measure too, which a change of a
    /// shown label's text causes, as the checkbox does.
    /// </summary>
    private void UpdateLabel()
    {
        if (_label is not null && TextContent.HasText(Content, _label as ContentPresenter) is var shown && _label.IsVisible != shown)
        {
            _label.IsVisible = shown;
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        UpdateLabel();
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RadioAutomationPeer(this);

    /// <summary>
    /// <c>role="radio"</c>, <c>aria-checked</c> and <c>aria-disabled</c>, named from the label, as a browser names a radio from
    /// its content. Selecting an unchecked radio is a screen reader's activation, which is a DOM <c>click</c>.
    /// </summary>
    private sealed class RadioAutomationPeer(AvonicRadio owner) : ControlAutomationPeer(owner), ISelectionItemProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.RadioButton;

        protected override string? GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? AccessibleText.Of(owner) : name;
        }

        public bool IsSelected => owner.IsChecked;

        public ISelectionProvider? SelectionContainer => null;

        /// <summary>Selecting a selected radio leaves it so, where a click on it could clear the group's value.</summary>
        public void Select()
        {
            if (!owner.IsChecked)
            {
                owner.Click();
            }
        }

        public void AddToSelection() => Select();

        public void RemoveFromSelection()
        {
        }
    }
}
