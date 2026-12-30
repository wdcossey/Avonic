using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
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
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Overlays;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-select</c>: a field that shows the chosen option's text, and opens an interface to choose (<see cref="Interface"/>):
/// an <see cref="AvonicAlert"/>, an <see cref="AvonicActionSheet"/>, an <see cref="AvonicPopover"/> or an <see cref="AvonicModal"/>.
/// The options are <see cref="Items"/>, <see cref="AvonicSelectOption"/>s, or made from data
/// (<see cref="ItemsSource"/>). The look is in the theme. See <c>docs/components/ion-select/README.md</c>.
/// </summary>
/// <remarks>
/// Ionic's hidden <c>&lt;button&gt;</c> is the host itself: focusable, a click on release, Enter and Space, through
/// <see cref="NativeButton"/>. The interfaces are made in code when it opens, as Ionic's controllers make them, and presented in
/// the select's top level.
/// </remarks>
[TemplatePart("PART_Container", typeof(Control))]
[TemplatePart("PART_Start", typeof(ContentPresenter))]
[TemplatePart("PART_End", typeof(ContentPresenter))]
[TemplatePart("PART_LabelContent", typeof(ContentPresenter))]
[PseudoClasses(":in-item", ":in-item-color", ":select-disabled", ":select-expanded", ":has-expanded-icon", ":has-value")]
[PseudoClasses(":label-floating", ":has-placeholder", ":has-placeholder-shown", ":has-focus", ":fill-outline", ":fill-solid")]
[PseudoClasses(":justify-start", ":justify-end", ":justify-space-between", ":shape-round", ":label-text-wrapper-hidden")]
[PseudoClasses(":label-placement-start", ":label-placement-end", ":label-placement-fixed", ":label-placement-floating")]
[PseudoClasses(":label-placement-stacked", ":has-bottom", ":ion-hover")]
public partial class AvonicSelect : TemplatedControl, IItemControl, IInputHost
{
    /// <summary>The style class an app sets once the user has been in the field, read with <see cref="InvalidClass"/>.</summary>
    public const string TouchedClass = ValidationErrors.TouchedClass;

    /// <summary>The style class an app sets when the value is invalid.</summary>
    public const string InvalidClass = ValidationErrors.InvalidClass;

    /// <summary>The style class an app sets when the value is valid.</summary>
    public const string ValidClass = "ion-valid";

    /// <summary>md's <c>toggleIcon</c> when there's none: <c>caretDownSharp</c>.</summary>
    internal const string MdToggleIcon = "caret-down-sharp";

    /// <summary><c>OPTION_CLASS</c>: every option of every interface has it.</summary>
    internal const string OptionClass = "select-interface-option";

    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>value</c>. Null is <c>undefined</c>. Two-way by default, as the user changes it.</summary>
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<AvonicSelect, object?>(nameof(Value), defaultBindingMode: BindingMode.TwoWay,
            enableDataValidation: true);

    /// <summary>Ionic <c>cancelText</c>.</summary>
    public static readonly StyledProperty<string> CancelTextProperty =
        AvaloniaProperty.Register<AvonicSelect, string>(nameof(CancelText), "Cancel");

    /// <summary>Ionic <c>okText</c>.</summary>
    public static readonly StyledProperty<string> OkTextProperty =
        AvaloniaProperty.Register<AvonicSelect, string>(nameof(OkText), "OK");

    /// <summary>Ionic <c>color</c>: the highlight when focused or open.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicSelect>();

    /// <summary>
    /// Ionic <c>compareWith</c>: a <c>Func&lt;object?, object?, bool&gt;</c> given the current value then an option's, or the name
    /// of a property (or a dictionary's key) to compare on both. Anything else is strict equality.
    /// </summary>
    public static readonly StyledProperty<object?> CompareWithProperty =
        AvaloniaProperty.Register<AvonicSelect, object?>(nameof(CompareWith));

    /// <summary>Ionic <c>errorText</c>: under the select while it has the classes <c>ion-touched</c> and <c>ion-invalid</c>.</summary>
    public static readonly StyledProperty<string?> ErrorTextProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(ErrorText));

    /// <summary>Ionic <c>helperText</c>: under the select, unless it's invalid.</summary>
    public static readonly StyledProperty<string?> HelperTextProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(HelperText));

    /// <summary>Ionic <c>expandedIcon</c>: the icon while open, which then doesn't turn.</summary>
    public static readonly StyledProperty<string?> ExpandedIconProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(ExpandedIcon));

    /// <summary>Ionic <c>toggleIcon</c>. Null is md's <c>caret-down-sharp</c>.</summary>
    public static readonly StyledProperty<string?> ToggleIconProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(ToggleIcon));

    /// <summary>Ionic <c>fill</c>. Null is none.</summary>
    public static readonly StyledProperty<SelectFill?> FillProperty =
        AvaloniaProperty.Register<AvonicSelect, SelectFill?>(nameof(Fill));

    /// <summary>Ionic <c>shape</c>. Null is the default.</summary>
    public static readonly StyledProperty<SelectShape?> ShapeProperty =
        AvaloniaProperty.Register<AvonicSelect, SelectShape?>(nameof(Shape));

    /// <summary>Ionic <c>interface</c>.</summary>
    public static readonly StyledProperty<SelectInterface> InterfaceProperty =
        AvaloniaProperty.Register<AvonicSelect, SelectInterface>(nameof(Interface));

    /// <summary>
    /// Ionic <c>interfaceOptions</c>: the interface's properties by name, in Ionic's camelCase or Avonic's PascalCase, with
    /// <c>header</c>, <c>subHeader</c>, <c>message</c> and <c>cssClass</c> read as Ionic reads them. See the README.
    /// </summary>
    public static readonly StyledProperty<IReadOnlyDictionary<string, object?>?> InterfaceOptionsProperty =
        AvaloniaProperty.Register<AvonicSelect, IReadOnlyDictionary<string, object?>?>(nameof(InterfaceOptions));

    /// <summary>Ionic <c>justify</c>. Null is the wrapper's <c>space-between</c>. Not with a floating or stacked label.</summary>
    public static readonly StyledProperty<SelectJustify?> JustifyProperty =
        AvaloniaProperty.Register<AvonicSelect, SelectJustify?>(nameof(Justify));

    /// <summary>Ionic <c>label</c>. Beats <see cref="LabelContent"/>.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(Label));

    /// <summary>Ionic <c>labelPlacement</c>.</summary>
    public static readonly StyledProperty<SelectLabelPlacement> LabelPlacementProperty =
        SelectControlPanel.LabelPlacementProperty.AddOwner<AvonicSelect>();

    /// <summary>Ionic <c>multiple</c>: the value is a list.</summary>
    public static readonly StyledProperty<bool> MultipleProperty =
        AvaloniaProperty.Register<AvonicSelect, bool>(nameof(Multiple));

    /// <summary>Ionic <c>placeholder</c>: shown when there's no text.</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(Placeholder));

    /// <summary>Ionic <c>required</c>: a screen reader says it's required.</summary>
    public static readonly StyledProperty<bool> RequiredProperty =
        AvaloniaProperty.Register<AvonicSelect, bool>(nameof(Required));

    /// <summary>Ionic <c>selectedText</c>: shown in place of the options' text, unless null or empty.</summary>
    public static readonly StyledProperty<string?> SelectedTextProperty =
        AvaloniaProperty.Register<AvonicSelect, string?>(nameof(SelectedText));

    /// <summary>Ionic's <c>label</c> slot. Shown only when <see cref="Label"/> is null.</summary>
    public static readonly StyledProperty<object?> LabelContentProperty =
        AvaloniaProperty.Register<AvonicSelect, object?>(nameof(LabelContent));

    /// <summary>Defines the <see cref="LabelContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> LabelContentTemplateProperty =
        AvaloniaProperty.Register<AvonicSelect, IDataTemplate?>(nameof(LabelContentTemplate));

    /// <summary>Ionic's <c>start</c> slot.</summary>
    public static readonly StyledProperty<object?> StartContentProperty =
        AvaloniaProperty.Register<AvonicSelect, object?>(nameof(StartContent));

    /// <summary>Defines the <see cref="StartContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> StartContentTemplateProperty =
        AvaloniaProperty.Register<AvonicSelect, IDataTemplate?>(nameof(StartContentTemplate));

    /// <summary>Ionic's <c>end</c> slot.</summary>
    public static readonly StyledProperty<object?> EndContentProperty =
        AvaloniaProperty.Register<AvonicSelect, object?>(nameof(EndContent));

    /// <summary>Defines the <see cref="EndContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> EndContentTemplateProperty =
        AvaloniaProperty.Register<AvonicSelect, IDataTemplate?>(nameof(EndContentTemplate));

    /// <summary>
    /// Ionic's internal <c>--highlight-color</c>: the focused, valid or invalid colour, which the theme works out per state, so that
    /// the highlight, the label, the icon and the borders read one value.
    /// </summary>
    public static readonly StyledProperty<IBrush?> HighlightBrushProperty =
        AvaloniaProperty.Register<AvonicSelect, IBrush?>(nameof(HighlightBrush));

    /// <summary><c>renderSelectText</c>'s text: the value's text, or the placeholder. For the template.</summary>
    public static readonly DirectProperty<AvonicSelect, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvonicSelect, string>(nameof(DisplayText), select => select.DisplayText);

    /// <summary><c>renderSelectIcon</c>'s icon: <see cref="ExpandedIcon"/> while open, else <see cref="ToggleIcon"/> or md's. For the template.</summary>
    public static readonly DirectProperty<AvonicSelect, string> SelectIconProperty =
        AvaloniaProperty.RegisterDirect<AvonicSelect, string>(nameof(SelectIcon), select => select.SelectIcon);

    /// <summary>Defines the <see cref="ShownErrorText"/> property. For the template.</summary>
    public static readonly DirectProperty<AvonicSelect, string?> ShownErrorTextProperty =
        AvaloniaProperty.RegisterDirect<AvonicSelect, string?>(nameof(ShownErrorText), select => select.ShownErrorText);

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>ionChange</c>: the user chose a new value in an interface. Not when <see cref="Value"/> is set in code.</summary>
    public static readonly RoutedEvent<SelectChangeEventArgs> IonChangeEvent =
        RoutedEvent.Register<AvonicSelect, SelectChangeEventArgs>(nameof(IonChange), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionCancel</c>: the alert's or the action sheet's cancel.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonCancelEvent =
        RoutedEvent.Register<AvonicSelect, RoutedEventArgs>(nameof(IonCancel), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionDismiss</c>: the interface has been dismissed.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonDismissEvent =
        RoutedEvent.Register<AvonicSelect, RoutedEventArgs>(nameof(IonDismiss), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionFocus</c>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonFocusEvent =
        RoutedEvent.Register<AvonicSelect, RoutedEventArgs>(nameof(IonFocus), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionBlur</c>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonBlurEvent =
        RoutedEvent.Register<AvonicSelect, RoutedEventArgs>(nameof(IonBlur), RoutingStrategies.Bubble);

    private readonly OptionList _items;
    private readonly StyleValue<bool> _required = new();
    private readonly ListLike _values = new();
    private ContentPresenter? _start;
    private ContentPresenter? _end;
    private ContentPresenter? _labelContent;
    private Control? _container;
    private AvonicItem? _item;
    private AvonicOverlay? _overlay;
    private bool _isExpanded;
    private bool _hasFocus;
    private bool _invalid;
    private string _displayText = "";
    private string _text = "";
    private string _selectIcon = MdToggleIcon;
    private string? _shownErrorText;

    static AvonicSelect()
    {
        ValidationErrors.Follow<AvonicSelect>(select => select.UpdateErrorText());

        // The hidden <button> is a tab stop.
        FocusableProperty.OverrideDefaultValue<AvonicSelect>(true);
        // overflow: visible, for the floating label over the outline. A TemplatedControl clips by default.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicSelect>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicSelect"/> class.</summary>
    public AvonicSelect()
    {
        _items = new OptionList(this);
        _items.CollectionChanged += OnItemsChanged;

        // The host's onClick, and the <button>'s Enter and Space, which click it.
        _ = new NativeButton(this, OnClick, () => true, UpdateIsEffectivelyEnabled);

        // On the way down, before NativeButton's click on release.
        AddHandler(PointerReleasedEvent, OnPointerReleasedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(GotFocusEvent, OnGotFocus);
        AddHandler(LostFocusEvent, OnLostFocus);

        // aria-required, at style priority, so an app's own value wins.
        Bind(AutomationProperties.IsRequiredForFormProperty, _required, BindingPriority.Style);

        // ion-focusable, always (TODO FW-6451 in Ionic): an item around it reacts to its focus.
        SetValue(FocusVisible.IsEnabledProperty, true, BindingPriority.Style);

        Classes.CollectionChanged += OnClassesChanged;
        UpdateText();
        UpdateClasses();
    }

    /// <summary>The value of the select.</summary>
    /// <remarks>
    /// Null is <c>undefined</c>. Two-way by default, as the user changes it.
    /// </remarks>
    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>The text to display on the cancel button.</summary>
    public string CancelText { get => GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }

    /// <summary>The text to display on the ok button.</summary>
    public string OkText { get => GetValue(OkTextProperty); set => SetValue(OkTextProperty, value); }

    /// <summary>
    /// <para>
    /// The color to use from your application's color palette. Default options are: <c>"primary"</c>, <c>"secondary"</c>,
    /// <c>"tertiary"</c>, <c>"success"</c>, <c>"warning"</c>, <c>"danger"</c>, <c>"light"</c>, <c>"medium"</c>, and
    /// <c>"dark"</c>. For more information on colors, see
    /// <see href="https://ionicframework.com/docs/theming/basics">theming</see>.
    /// </para>
    /// </summary>
    /// <remarks>The highlight's colour when the select is focused or open. Avonic has only Ionic's modern select syntax.</remarks>
    public string? Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    /// <summary>
    /// This property allows developers to specify a custom function or property name for comparing objects when determining the
    /// selected option in the <see cref="AvonicSelect"/>. When not specified, the default behavior will use strict equality
    /// (===) for comparison.
    /// </summary>
    /// <remarks>
    /// A <c>Func&lt;object?, object?, bool&gt;</c> given the current value then an option's, or the name of a property (or a
    /// dictionary's key) to compare on both. Anything else is <see cref="object.Equals(object, object)"/>, .NET's strict
    /// equality.
    /// </remarks>
    public object? CompareWith { get => GetValue(CompareWithProperty); set => SetValue(CompareWithProperty, value); }

    /// <summary>Text that is placed under the select and displayed when an error is detected.</summary>
    /// <remarks>
    /// An error is the style classes <c>ion-touched</c> and <c>ion-invalid</c> together or, an extension, a validation error of
    /// <see cref="Value"/>'s binding, which shows its own text (<see cref="ShownErrorText"/>) where this is null or empty.
    /// </remarks>
    public string? ErrorText { get => GetValue(ErrorTextProperty); set => SetValue(ErrorTextProperty, value); }

    /// <summary>Text that is placed under the select and displayed when no error is detected.</summary>
    public string? HelperText { get => GetValue(HelperTextProperty); set => SetValue(HelperTextProperty, value); }

    /// <summary>
    /// The toggle icon to show when the select is open. If defined, the icon rotation behavior in <c>md</c> mode will be
    /// disabled. If undefined, <see cref="ToggleIcon"/> will be used for when the select is both open and closed.
    /// </summary>
    public string? ExpandedIcon { get => GetValue(ExpandedIconProperty); set => SetValue(ExpandedIconProperty, value); }

    /// <summary>
    /// The toggle icon to use. Defaults to <c>caretDownSharp</c> for <c>md</c> mode.
    /// </summary>
    /// <remarks>
    /// Null is md's <c>caret-down-sharp</c>. Avonic is md only, so Ionic's <c>ios</c> default, <c>chevronExpand</c>, isn't used.
    /// </remarks>
    public string? ToggleIcon { get => GetValue(ToggleIconProperty); set => SetValue(ToggleIconProperty, value); }

    /// <summary>
    /// The fill for the select. If <see cref="SelectFill.Solid"/> the select will have a background. If
    /// <see cref="SelectFill.Outline"/> the select will be transparent with a border. Only available in <c>md</c> mode.
    /// </summary>
    /// <remarks>
    /// Null is none.
    /// </remarks>
    public SelectFill? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>The shape of the select. If <see cref="SelectShape.Round"/> it will have an increased border radius.</summary>
    /// <remarks>
    /// Null is the default.
    /// </remarks>
    public SelectShape? Shape { get => GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    /// <summary>
    /// The interface the select should use: <see cref="SelectInterface.ActionSheet"/>, <see cref="SelectInterface.Popover"/>,
    /// <see cref="SelectInterface.Alert"/>, or <see cref="SelectInterface.Modal"/>.
    /// </summary>
    public SelectInterface Interface { get => GetValue(InterfaceProperty); set => SetValue(InterfaceProperty, value); }

    /// <summary>
    /// <para>
    /// Any additional options that the <c>alert</c>, <c>action-sheet</c> or <c>popover</c> interface can take. See
    /// <see cref="AvonicAlert"/>, <see cref="AvonicActionSheet"/>, <see cref="AvonicPopover"/>, and <see cref="AvonicModal"/> for
    /// the create options for each interface.
    /// </para>
    /// <para>
    /// Note: <see cref="InterfaceOptions"/> will not override <see cref="AvonicAlert.Inputs"/> or
    /// <see cref="AvonicAlert.Buttons"/> with the <c>alert</c> interface.
    /// </para>
    /// </summary>
    /// <remarks>
    /// The interface's properties by name, in Ionic's camelCase or Avonic's PascalCase, a string converted as XAML would.
    /// <c>header</c>, <c>subHeader</c>, <c>message</c> and <c>cssClass</c> (style classes) are read as Ionic reads them. A key
    /// with no property is ignored; a value the property can't take is ignored and logged.
    /// </remarks>
    public IReadOnlyDictionary<string, object?>? InterfaceOptions
    {
        get => GetValue(InterfaceOptionsProperty);
        set => SetValue(InterfaceOptionsProperty, value);
    }

    /// <summary>
    /// How to pack the label and select within a line. <see cref="Justify"/> does not apply when the label and select are on
    /// different lines when <see cref="LabelPlacement"/> is set to <see cref="SelectLabelPlacement.Floating"/> or
    /// <see cref="SelectLabelPlacement.Stacked"/>.
    /// <see cref="SelectJustify.Start"/>: The label and select will appear on the left in LTR and on the right in RTL.
    /// <see cref="SelectJustify.End"/>: The label and select will appear on the right in LTR and on the left in RTL.
    /// <see cref="SelectJustify.SpaceBetween"/>: The label and select will appear on opposite ends of the line with space
    /// between the two elements.
    /// </summary>
    /// <remarks>
    /// Null is the wrapper's <c>space-between</c>.
    /// </remarks>
    public SelectJustify? Justify { get => GetValue(JustifyProperty); set => SetValue(JustifyProperty, value); }

    /// <summary>
    /// <para>
    /// The visible label associated with the select.
    /// </para>
    /// <para>
    /// Use this if you need to render a plaintext label.
    /// </para>
    /// <para>
    /// The <see cref="Label"/> property will take priority over the <see cref="LabelContent"/> slot if both are used.
    /// </para>
    /// </summary>
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    /// <summary>
    /// Where to place the label relative to the select. <see cref="SelectLabelPlacement.Start"/>: The label will appear to the
    /// left of the select in LTR and to the right in RTL. <see cref="SelectLabelPlacement.End"/>: The label will appear to the
    /// right of the select in LTR and to the left in RTL. <see cref="SelectLabelPlacement.Floating"/>: The label will appear
    /// smaller and above the select when the select is focused or it has a value. Otherwise it will appear on top of the
    /// select. <see cref="SelectLabelPlacement.Stacked"/>: The label will appear smaller and above the select even
    /// when the select is blurred or has no value. <see cref="SelectLabelPlacement.Fixed"/>: The label has the same behavior as
    /// <see cref="SelectLabelPlacement.Start"/> except it also has a fixed width. Long text will be truncated with ellipses
    /// ("..."). When using <see cref="SelectLabelPlacement.Floating"/> or <see cref="SelectLabelPlacement.Stacked"/> we
    /// recommend initializing the select with either a <see cref="Value"/> or a <see cref="Placeholder"/>.
    /// </summary>
    public SelectLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <summary>If <see langword="true"/>, the select can accept multiple values.</summary>
    public bool Multiple { get => GetValue(MultipleProperty); set => SetValue(MultipleProperty, value); }

    /// <summary>The text to display when the select is empty.</summary>
    public string? Placeholder { get => GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, screen readers will announce it as a required field. This property works only for
    /// accessibility purposes.
    /// </summary>
    /// <remarks><see cref="Avalonia.Automation.AutomationProperties.IsRequiredForFormProperty"/>, at style priority.</remarks>
    public bool Required { get => GetValue(RequiredProperty); set => SetValue(RequiredProperty, value); }

    /// <summary>The text to display instead of the selected option's value.</summary>
    public string? SelectedText { get => GetValue(SelectedTextProperty); set => SetValue(SelectedTextProperty, value); }

    /// <summary>
    /// The label text to associate with the select. Use the <see cref="LabelPlacement"/> property to control where the label is
    /// placed relative to the select. Use this if you need to render a label with controls.
    /// </summary>
    public object? LabelContent { get => GetValue(LabelContentProperty); set => SetValue(LabelContentProperty, value); }

    /// <summary>The template for <see cref="LabelContent"/> when it isn't a control.</summary>
    public IDataTemplate? LabelContentTemplate
    {
        get => GetValue(LabelContentTemplateProperty);
        set => SetValue(LabelContentTemplateProperty, value);
    }

    /// <summary>Content to display at the leading edge of the select.</summary>
    public object? StartContent { get => GetValue(StartContentProperty); set => SetValue(StartContentProperty, value); }

    /// <summary>The template for <see cref="StartContent"/> when it isn't a control.</summary>
    public IDataTemplate? StartContentTemplate
    {
        get => GetValue(StartContentTemplateProperty);
        set => SetValue(StartContentTemplateProperty, value);
    }

    /// <summary>Content to display at the trailing edge of the select.</summary>
    public object? EndContent { get => GetValue(EndContentProperty); set => SetValue(EndContentProperty, value); }

    /// <summary>The template for <see cref="EndContent"/> when it isn't a control.</summary>
    public IDataTemplate? EndContentTemplate
    {
        get => GetValue(EndContentTemplateProperty);
        set => SetValue(EndContentTemplateProperty, value);
    }

    /// <inheritdoc cref="HighlightBrushProperty"/>
    public IBrush? HighlightBrush { get => GetValue(HighlightBrushProperty); set => SetValue(HighlightBrushProperty, value); }

    /// <summary>The options, Ionic's <c>ion-select-option</c> children, in order.</summary>
    /// <remarks>
    /// With an <see cref="ItemsSource"/>, those made for its items: changing them then throws <see cref="InvalidOperationException"/>.
    /// </remarks>
    [Content]
    public AvaloniaList<AvonicSelectOption> Items => _items;

    /// <inheritdoc cref="DisplayTextProperty"/>
    public string DisplayText
    {
        get => _displayText;
        private set => SetAndRaise(DisplayTextProperty, ref _displayText, value);
    }

    /// <inheritdoc cref="SelectIconProperty"/>
    public string SelectIcon
    {
        get => _selectIcon;
        private set => SetAndRaise(SelectIconProperty, ref _selectIcon, value);
    }

    /// <summary>
    /// The error text the template shows while the select is invalid: <see cref="ErrorText"/>, or where that's null or empty, the
    /// first error's that <see cref="Value"/>'s binding, or the app, has given it (<see cref="DataValidationErrors"/>). An extension.
    /// </summary>
    public string? ShownErrorText
    {
        get => _shownErrorText;
        private set => SetAndRaise(ShownErrorTextProperty, ref _shownErrorText, value);
    }

    /// <summary>
    /// <para>
    /// Emitted when the value has changed.
    /// </para>
    /// <para>
    /// This event will not emit when programmatically setting the <see cref="Value"/> property.
    /// </para>
    /// </summary>
    public event EventHandler<SelectChangeEventArgs>? IonChange
    {
        add => AddHandler(IonChangeEvent, value);
        remove => RemoveHandler(IonChangeEvent, value);
    }

    /// <summary>Emitted when the selection is cancelled.</summary>
    public event EventHandler<RoutedEventArgs>? IonCancel
    {
        add => AddHandler(IonCancelEvent, value);
        remove => RemoveHandler(IonCancelEvent, value);
    }

    /// <summary>Emitted when the overlay is dismissed.</summary>
    public event EventHandler<RoutedEventArgs>? IonDismiss
    {
        add => AddHandler(IonDismissEvent, value);
        remove => RemoveHandler(IonDismissEvent, value);
    }

    /// <summary>Emitted when the select has focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonFocus
    {
        add => AddHandler(IonFocusEvent, value);
        remove => RemoveHandler(IonFocusEvent, value);
    }

    /// <summary>Emitted when the select loses focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonBlur
    {
        add => AddHandler(IonBlurEvent, value);
        remove => RemoveHandler(IonBlurEvent, value);
    }

    // ── State ────────────────────────────────────────────────────────────────────────────────

    /// <summary><c>isExpanded</c>: an interface is open, or opening.</summary>
    internal bool IsExpanded => _isExpanded;

    /// <summary>The open interface, or null.</summary>
    internal AvonicOverlay? Overlay => _overlay;

    /// <summary><c>hasLabel</c>: a <c>label</c>, even <c>""</c>, or anything in the <c>label</c> slot.</summary>
    private bool HasLabel => Label is not null || LabelContent is not null;

    /// <summary><c>labelText</c>: the label, or the <c>label</c> slot's text; null with neither.</summary>
    internal string? LabelText => Label ?? (LabelContent is null ? null : AvonicSelectOption.TextOf(_labelContent?.Child ?? LabelContent));

    /// <summary><c>getText()</c>: the selected text, or the matching options' text.</summary>
    internal string GetText() => SelectedText is { Length: > 0 } selected ? selected : GenerateText();

    /// <summary><c>hasValue</c>.</summary>
    private bool HasValue => _text.Length > 0;

    // ── Lifecycle ────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _start = e.NameScope.Find<ContentPresenter>("PART_Start");
        _end = e.NameScope.Find<ContentPresenter>("PART_End");
        _container = e.NameScope.Find<Control>("PART_Container");
        if (_labelContent is not null)
        {
            _labelContent.PropertyChanged -= OnLabelContentChanged;
        }

        _labelContent = e.NameScope.Find<ContentPresenter>("PART_LabelContent");
        if (_labelContent is not null)
        {
            _labelContent.PropertyChanged += OnLabelContentChanged;
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // hostContext('ion-item') and ('ion-item.ion-color'), at render.
        _item = this.FindAncestorOfType<AvonicItem>();
        UpdateClasses();

        // connectedCallback's emitStyle.
        EmitStyle();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        PseudoClasses.Set(Activatable.HoverPseudoClass, false);
        _item = null;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ValueProperty || change.Property == SelectedTextProperty || change.Property == CompareWithProperty
            || change.Property == PlaceholderProperty || change.Property == MultipleProperty)
        {
            UpdateText();
            UpdateClasses();
            if (change.Property == ValueProperty)
            {
                _values.OnValueChanged(change.NewValue);
            }

            if (change.Property == ValueProperty || change.Property == PlaceholderProperty)
            {
                // The watchers' styleChanged.
                EmitStyle();
            }
        }
        else if (change.Property == ToggleIconProperty || change.Property == ExpandedIconProperty)
        {
            UpdateIcon();
            UpdateClasses();
        }
        else if (change.Property == LabelProperty || change.Property == LabelContentProperty || change.Property == HelperTextProperty
                 || change.Property == LabelPlacementProperty || change.Property == FillProperty
                 || change.Property == ShapeProperty || change.Property == JustifyProperty)
        {
            UpdateClasses();
            UpdateAutomation();
        }
        else if (change.Property == ErrorTextProperty)
        {
            UpdateErrorText();
        }
        else if (change.Property == IsEnabledProperty)
        {
            UpdateClasses();
            EmitStyle();
        }
        else if (change.Property == RequiredProperty)
        {
            _required.Set(Required);
        }
        else if (change.Property == AutomationProperties.NameProperty)
        {
            UpdateAutomation();
        }
        else if (change.Property == ItemsSourceProperty || change.Property == ItemTemplateProperty
                 || change.Property == DisplayMemberBindingProperty)
        {
            OnDataPropertyChanged(change.Property);
        }
    }

    /// <summary>The error text that shows: the app's, or a validation error's.</summary>
    private void UpdateErrorText()
    {
        ShownErrorText = ValidationErrors.ShownText(this, ErrorText);
        UpdateClasses();
        UpdateAutomation();
    }

    private void OnLabelContentChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty)
        {
            UpdateAutomation();
        }
    }

    // ── The options ──────────────────────────────────────────────────────────────────────────

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefuseItemsChange(e);
        foreach (var option in e.OldItems?.OfType<AvonicSelectOption>() ?? [])
        {
            option.Changed -= OnOptionChanged;
            LogicalChildren.Remove(option);
        }

        foreach (var option in e.NewItems?.OfType<AvonicSelectOption>() ?? [])
        {
            option.Changed += OnOptionChanged;
            LogicalChildren.Add(option);
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var option in LogicalChildren.OfType<AvonicSelectOption>().Where(option => !_items.Contains(option)).ToList())
            {
                option.Changed -= OnOptionChanged;
                LogicalChildren.Remove(option);
            }
        }

        OnOptionsChanged();
    }

    private void OnOptionChanged(AvonicSelectOption option) => OnOptionsChanged();

    /// <summary><c>watchForOptions</c>' callback: the open interface's options again, and the text.</summary>
    private void OnOptionsChanged()
    {
        if (_changingOptions)
        {
            // Once, after the last (ChangeOptions).
            return;
        }

        UpdateText();
        UpdateClasses();

        // The MutationObserver's callback comes once for a batch of changes: the open interface is made again once, after them.
        if (!_overlayUpdatePosted && _overlay is not null)
        {
            _overlayUpdatePosted = true;
            Dispatcher.UIThread.Post(() =>
            {
                _overlayUpdatePosted = false;
                UpdateOverlayOptions();
            });
        }
    }

    private bool _overlayUpdatePosted;

    /// <summary><c>generateText</c>.</summary>
    private string GenerateText()
    {
        var value = Value;
        if (value is null)
        {
            return "";
        }

        if (AsList(value) is { } values)
        {
            return string.Join(", ", values.Cast<object?>().Select(TextForValue).Where(text => text is not null));
        }

        return TextForValue(value) ?? "";
    }

    /// <summary><c>textForValue</c>: the first matching option's text, or null when there's none or its text is empty.</summary>
    private string? TextForValue(object? value)
    {
        var option = _items.FirstOrDefault(option => CompareOptions(value, option.OptionValue));
        return option is null || option.Text.Length == 0 ? null : option.Text;
    }

    /// <summary><c>Array.isArray</c>: a list, not any enumerable, as a string or a dictionary isn't an array.</summary>
    internal static IList? AsList(object? value) => value as IList;

    /// <summary><c>compareOptions</c>.</summary>
    internal bool CompareOptions(object? current, object? compare) => CompareWith switch
    {
        Func<object?, object?, bool> compareWith => compareWith(current, compare),
        string property => Equals(CompareWithUtils.Read(current, property, this, "ion-select"), CompareWithUtils.Read(compare, property, this, "ion-select")),
        _ when AsList(compare) is { } values => values.Cast<object?>().Any(value => Equals(value, current)),
        _ => Equals(current, compare),
    };

    /// <summary><c>isOptionSelected</c>.</summary>
    internal bool IsOptionSelected(object? current, object? compare)
    {
        if (current is null)
        {
            return false;
        }

        return AsList(current) is { } values
            ? values.Cast<object?>().Any(value => CompareOptions(value, compare))
            : CompareOptions(current, compare);
    }

    /// <summary><c>isValueEqual</c>: the same value, or for <see cref="Multiple"/> the same values in any order.</summary>
    internal bool IsValueEqual(object? current, object? now)
    {
        if (Multiple)
        {
            var currentValues = AsList(current)?.Cast<object?>().ToList() ?? [];
            var newValues = AsList(now)?.Cast<object?>().ToList() ?? [];
            if (currentValues.Count != newValues.Count)
            {
                return false;
            }

            // A multiset compare: each new value must match a distinct current one.
            foreach (var value in newValues)
            {
                var index = currentValues.FindIndex(item => CompareOptions(item, value));
                if (index < 0)
                {
                    return false;
                }

                currentValues.RemoveAt(index);
            }

            return true;
        }

        if (current is null && now is null)
        {
            return true;
        }

        if (current is null || now is null)
        {
            return false;
        }

        return CompareOptions(current, now);
    }

    /// <summary>
    /// <c>setValue</c>: the new value and <c>ionChange</c>, unless it's equal to the current one. With <see cref="Multiple"/>, the
    /// value is a list of the type the app gave, for a view model's typed property (#380); the event has the interface's array.
    /// </summary>
    internal void SetValueFromUser(object? value)
    {
        if (IsValueEqual(Value, value))
        {
            return;
        }

        SetCurrentValue(ValueProperty, Multiple && value is object?[] values ? _values.From(values) : value);
        ReportException.Raise(this, new SelectChangeEventArgs(IonChangeEvent, value));
    }

    // ── Render ───────────────────────────────────────────────────────────────────────────────

    /// <summary><c>renderSelectText</c>: the text, or the placeholder when it's <c>""</c>.</summary>
    private void UpdateText()
    {
        // Worked out once per change: hasValue and the accessible name read it.
        var text = _text = GetText();
        var placeholder = text.Length == 0 && Placeholder is not null;
        DisplayText = placeholder ? Placeholder! : text;
        PseudoClasses.Set(":has-placeholder-shown", placeholder);
        UpdateAutomation();
    }

    /// <summary><c>renderSelectIcon</c>.</summary>
    private void UpdateIcon() => SelectIcon = _isExpanded && ExpandedIcon is { } expanded ? expanded : ToggleIcon ?? MdToggleIcon;

    /// <summary><c>render</c>'s host classes.</summary>
    private void UpdateClasses()
    {
        var placement = LabelPlacement;
        var floatingOrStacked = placement is SelectLabelPlacement.Floating or SelectLabelPlacement.Stacked;
        var hasValue = HasValue;
        PseudoClasses.Set(":in-item", _item is not null);
        PseudoClasses.Set(":in-item-color", _item?.Classes.Contains(":ion-color") == true);
        PseudoClasses.Set(":select-disabled", !IsEnabled);
        PseudoClasses.Set(":select-expanded", _isExpanded);
        PseudoClasses.Set(":has-expanded-icon", ExpandedIcon is not null);
        PseudoClasses.Set(":has-value", hasValue);
        PseudoClasses.Set(":label-floating",
            placement == SelectLabelPlacement.Stacked
            || (placement == SelectLabelPlacement.Floating && (hasValue || _hasFocus || _isExpanded)));
        PseudoClasses.Set(":has-placeholder", Placeholder is not null);
        PseudoClasses.Set(":has-focus", _hasFocus);
        PseudoClasses.Set(":fill-outline", Fill == SelectFill.Outline);
        PseudoClasses.Set(":fill-solid", Fill == SelectFill.Solid);
        var justify = floatingOrStacked ? null : Justify;
        PseudoClasses.Set(":justify-start", justify == SelectJustify.Start);
        PseudoClasses.Set(":justify-end", justify == SelectJustify.End);
        PseudoClasses.Set(":justify-space-between", justify == SelectJustify.SpaceBetween);
        PseudoClasses.Set(":shape-round", Shape == SelectShape.Round);
        PseudoClasses.Set(":label-placement-start", placement == SelectLabelPlacement.Start);
        PseudoClasses.Set(":label-placement-end", placement == SelectLabelPlacement.End);
        PseudoClasses.Set(":label-placement-fixed", placement == SelectLabelPlacement.Fixed);
        PseudoClasses.Set(":label-placement-floating", placement == SelectLabelPlacement.Floating);
        PseudoClasses.Set(":label-placement-stacked", placement == SelectLabelPlacement.Stacked);
        PseudoClasses.Set(":label-text-wrapper-hidden", !HasLabel);

        // renderBottomContent: only with helper or error text.
        PseudoClasses.Set(":has-bottom", !string.IsNullOrEmpty(HelperText) || !string.IsNullOrEmpty(ShownErrorText));
    }

    /// <summary><c>emitStyle</c>: <c>interactive-disabled</c> to an item around it.</summary>
    private void EmitStyle() =>
        IonStyle.Emit(this, new Dictionary<string, bool> { ["interactive-disabled"] = !IsEnabled });

    private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // The validationObserver: a new aria-describedby when ion-touched or ion-invalid change.
        var invalid = ValidationErrors.IsInvalid(this);
        if (invalid != _invalid)
        {
            _invalid = invalid;
            UpdateAutomation();
        }
    }

    // ── Input ────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>onClick</c>: a click on the host, or Enter or Space on the <c>&lt;button&gt;</c>, focuses it and opens it, unless it
    /// started on interactive content in the start or end slot.
    /// </summary>
    private void OnClick(object? source)
    {
        if (source is Visual visual && SlottedInteractive(visual))
        {
            _enterDown = false;
            _pointerPoint = null;
            return;
        }

        // The click's own point, for a popover placed by the event; a key's click has none, as Chromium gives it 0, 0.
        var openedByEnter = source == this && _enterDown;
        var ev = new PopoverEvent(this, _pointerPoint);
        _enterDown = false;
        _pointerPoint = null;
        SetFocus();
        LogFault(Open(ev, openedByEnter));
    }

    /// <summary>A DOM <c>click()</c> on the select, from automation: its <c>onClick</c>.</summary>
    internal void Click() => OnClick(this);

    /// <summary>
    /// <c>getSlottedClickContent</c> and <c>INTERACTIVE_SLOTTED_CONTENT</c>: the click started inside what's in the start or end
    /// slot, on something that handles its own click: a focusable control other than the select, or a button.
    /// </summary>
    private bool SlottedInteractive(Visual source)
    {
        foreach (var slot in new[] { _start, _end })
        {
            if (slot?.Child is not { } slotted || (source != slotted && !slotted.IsVisualAncestorOf(source)))
            {
                continue;
            }

            for (Visual? at = source; at is not null && at != slot; at = at.GetVisualParent())
            {
                if (at is Button or IItemControl || (at is InputElement { Focusable: true } element && element != this)
                    || (at is Control control && FocusVisible.GetIsEnabled(control)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>An Enter key down is being handled: its click opened the select, and its key up may land in the interface.</summary>
    private bool _enterDown;

    /// <summary>The release of the press being handled, in the top level's coordinates: the click's <c>clientX</c>, <c>clientY</c>.</summary>
    private Point? _pointerPoint;

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // A class handler, so it runs before NativeButton's, whose Enter clicks; OnClick takes it back.
        _enterDown = e.Key == Key.Enter;
        _pointerPoint = null;
        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _enterDown = false;

            // The Enter that opened it came up before focus went into the interface: its repeats are over.
            if (_overlay is { } overlay && ContentList(overlay) is { } list)
            {
                list.IgnoreEnterUntilKeyUp = false;
            }
        }

        base.OnKeyUp(e);
    }

    private void OnPointerReleasedTunnel(object? sender, PointerReleasedEventArgs e) =>
        _pointerPoint = TopLevel.GetTopLevel(this) is { } top ? e.GetPosition(top) : null;

    /// <summary><c>setFocus</c>: the <c>&lt;button&gt;</c>.</summary>
    private void SetFocus() => Focus();

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source != this)
        {
            return;
        }

        // onFocus
        _hasFocus = true;
        UpdateClasses();
        ReportException.Raise(this, new RoutedEventArgs(IonFocusEvent, this));
    }

    private void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        if (e.Source != this)
        {
            return;
        }

        // onBlur
        _hasFocus = false;
        UpdateClasses();
        ReportException.Raise(this, new RoutedEventArgs(IonBlurEvent, this));
    }

    /// <inheritdoc/>
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);

        // @media (any-hover: hover): a mouse or a pen, not a finger.
        PseudoClasses.Set(Activatable.HoverPseudoClass, e.Pointer.Type != PointerType.Touch);
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        PseudoClasses.Set(Activatable.HoverPseudoClass, false);
    }

    // ── Item ─────────────────────────────────────────────────────────────────────────────────

    ItemControlType IItemControl.ItemControlType => ItemControlType.Select;

    /// <summary>The item calls <c>click()</c>: the select's <c>onClick</c>, with itself as the target.</summary>
    void IItemControl.OnItemTap()
    {
        if (IsEffectivelyEnabled)
        {
            OnClick(this);
        }
    }

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new SelectAutomationPeer(this);

    /// <summary>
    /// <c>ariaLabel</c>: the app's name (Ionic's inherited <c>aria-label</c>) or the label's text, then <c>", "</c> and the text, or
    /// the placeholder when there's none.
    /// </summary>
    internal string AccessibleName(string? appName)
    {
        var rendered = _text;
        if (rendered.Length == 0 && Placeholder is { } placeholder)
        {
            rendered = placeholder;
        }

        // inheritedAttributes['aria-label'] ?? labelText: an empty name is still the app's.
        var defined = appName ?? LabelText;
        return defined is null ? rendered : rendered.Length == 0 ? defined : $"{defined}, {rendered}";
    }

    /// <summary><c>getHintTextId</c>: the error text when invalid, else the helper text.</summary>
    internal string? HintText => ValidationErrors.IsInvalid(this) && !string.IsNullOrEmpty(ShownErrorText) ? ShownErrorText
        : !string.IsNullOrEmpty(HelperText) ? HelperText
        : null;

    private void UpdateAutomation()
    {
        if (ControlAutomationPeer.FromElement(this) is SelectAutomationPeer peer)
        {
            peer.Update();
        }
    }
}
