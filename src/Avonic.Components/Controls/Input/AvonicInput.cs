using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-input</c>: a one-line text field with a label, start and end slots, a clear button, helper and error text and a
/// counter. The native <c>&lt;input&gt;</c> is a <see cref="TextBox"/>, <c>PART_NativeInput</c>. The look is in the theme. See
/// <c>docs/components/ion-input/README.md</c>.
/// </summary>
/// <remarks>
/// <see cref="Value"/> and the text box's <c>Text</c> are kept in step with a guard, so that only the user's edits raise
/// <see cref="IonInput"/>, as only the native <c>input</c> event does in Ionic. A click on the wrapper is the <c>&lt;label for&gt;</c>'s
/// activation, through <see cref="NativeButton"/> with no keys; the clear button is a native <c>&lt;button&gt;</c> of its own.
/// </remarks>
[TemplatePart("PART_NativeInput", typeof(TextBox))]
[TemplatePart("PART_Wrapper", typeof(Control))]
[TemplatePart("PART_ClearButton", typeof(Control))]
[TemplatePart("PART_LabelContent", typeof(ContentPresenter))]
[PseudoClasses(":has-value", ":has-focus", ":label-floating", ":in-item", ":in-item-color", ":input-disabled", ":readonly")]
[PseudoClasses(":fill-outline", ":fill-solid", ":shape-round", ":label-text-wrapper-hidden", ":has-bottom", ":ion-hover")]
[PseudoClasses(":label-placement-start", ":label-placement-end", ":label-placement-fixed", ":label-placement-floating", ":label-placement-stacked")]
public class AvonicInput : TemplatedControl, IItemControl, IInputHost
{
    /// <summary>The style class an app sets once the user has been in the field, read with <see cref="InvalidClass"/>.</summary>
    public const string TouchedClass = LabelledTextField.TouchedClass;

    /// <summary>The style class an app sets when the value is invalid.</summary>
    public const string InvalidClass = LabelledTextField.InvalidClass;

    /// <summary>The style class an app sets when the value is valid.</summary>
    public const string ValidClass = LabelledTextField.ValidClass;

    /// <summary><c>checkClearOnEdit</c>'s <c>IGNORED_KEYS</c>: these don't edit, so they don't clear.</summary>
    private static readonly HashSet<Key> IgnoredKeys =
    [
        Key.Enter, Key.Tab, Key.LeftShift, Key.RightShift, Key.LWin, Key.RWin, Key.LeftAlt, Key.RightAlt, Key.LeftCtrl,
        Key.RightCtrl,
    ];

    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>value</c>. Two-way by default, as Ionic's is mutable and the input sets it.</summary>
    public static readonly StyledProperty<string?> ValueProperty =
        AvaloniaProperty.Register<AvonicInput, string?>(nameof(Value), "", defaultBindingMode: BindingMode.TwoWay,
            enableDataValidation: true);

    /// <summary>Ionic <c>type</c>. Two-way by default, as the password toggle sets it.</summary>
    public static readonly StyledProperty<InputType> TypeProperty =
        AvaloniaProperty.Register<AvonicInput, InputType>(nameof(Type), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Ionic <c>label</c>. Beats <see cref="LabelContent"/>.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AvonicInput, string?>(nameof(Label));

    /// <summary>Ionic <c>labelPlacement</c>.</summary>
    public static readonly StyledProperty<InputLabelPlacement> LabelPlacementProperty =
        InputWrapperPanel.LabelPlacementProperty.AddOwner<AvonicInput>();

    /// <summary>Ionic <c>fill</c>. Null is none.</summary>
    public static readonly StyledProperty<InputFill?> FillProperty =
        AvaloniaProperty.Register<AvonicInput, InputFill?>(nameof(Fill));

    /// <summary>Ionic <c>shape</c>. Null is the default.</summary>
    public static readonly StyledProperty<InputShape?> ShapeProperty =
        AvaloniaProperty.Register<AvonicInput, InputShape?>(nameof(Shape));

    /// <summary>Ionic <c>color</c>: the highlight when focused.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicInput>();

    /// <summary>Ionic <c>placeholder</c>.</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvonicInput, string?>(nameof(Placeholder));

    /// <summary>Ionic <c>readonly</c>: focusable, but not editable.</summary>
    public static readonly StyledProperty<bool> ReadonlyProperty =
        AvaloniaProperty.Register<AvonicInput, bool>(nameof(Readonly));

    /// <summary>Ionic <c>required</c>: the native input says it's required to a screen reader.</summary>
    public static readonly StyledProperty<bool> RequiredProperty =
        AvaloniaProperty.Register<AvonicInput, bool>(nameof(Required));

    /// <summary>Ionic <c>maxlength</c>: typing stops there, and the counter counts to it.</summary>
    public static readonly StyledProperty<int?> MaxlengthProperty =
        AvaloniaProperty.Register<AvonicInput, int?>(nameof(Maxlength));

    /// <summary>Ionic <c>clearInput</c>: a button that clears the value, while there's one.</summary>
    public static readonly StyledProperty<bool> ClearInputProperty =
        AvaloniaProperty.Register<AvonicInput, bool>(nameof(ClearInput));

    /// <summary>Ionic <c>clearInputIcon</c>: an <see cref="AvonicIcon.Icon"/>. Null is the theme's.</summary>
    public static readonly StyledProperty<string?> ClearInputIconProperty =
        AvaloniaProperty.Register<AvonicInput, string?>(nameof(ClearInputIcon));

    /// <summary>Ionic <c>clearOnEdit</c>. Null is <c>Type == Password</c>.</summary>
    public static readonly StyledProperty<bool?> ClearOnEditProperty =
        AvaloniaProperty.Register<AvonicInput, bool?>(nameof(ClearOnEdit));

    /// <summary>Ionic <c>counter</c>: <c>length / maxlength</c> under the field, with <see cref="Maxlength"/>.</summary>
    public static readonly StyledProperty<bool> CounterProperty =
        AvaloniaProperty.Register<AvonicInput, bool>(nameof(Counter));

    /// <summary>Ionic <c>counterFormatter</c>: the counter's text from the length and the limit.</summary>
    public static readonly StyledProperty<Func<int, int, string>?> CounterFormatterProperty =
        AvaloniaProperty.Register<AvonicInput, Func<int, int, string>?>(nameof(CounterFormatter));

    /// <summary>Ionic <c>debounce</c>, in milliseconds: how long <see cref="IonInput"/> waits after the last edit.</summary>
    public static readonly StyledProperty<int?> DebounceProperty =
        AvaloniaProperty.Register<AvonicInput, int?>(nameof(Debounce));

    /// <summary>Ionic <c>helperText</c>: under the field, unless the input is invalid.</summary>
    public static readonly StyledProperty<string?> HelperTextProperty =
        AvaloniaProperty.Register<AvonicInput, string?>(nameof(HelperText));

    /// <summary>Ionic <c>errorText</c>: under the field while it has the style classes <c>ion-touched</c> and <c>ion-invalid</c>.</summary>
    public static readonly StyledProperty<string?> ErrorTextProperty =
        AvaloniaProperty.Register<AvonicInput, string?>(nameof(ErrorText));

    /// <summary>Ionic <c>autofocus</c>: the field takes focus when it's loaded.</summary>
    public static readonly StyledProperty<bool> AutofocusProperty =
        AvaloniaProperty.Register<AvonicInput, bool>(nameof(Autofocus));

    /// <summary>Ionic <c>autocapitalize</c>: <c>on</c>, <c>sentences</c>, <c>words</c>, <c>characters</c>, or off.</summary>
    public static readonly StyledProperty<string> AutocapitalizeProperty =
        AvaloniaProperty.Register<AvonicInput, string>(nameof(Autocapitalize), "off");

    /// <summary>
    /// Ionic <c>autocorrect</c>: the soft keyboard's suggestions, off by default. A <c>boolean</c> since Ionic 9.0, which renders
    /// <c>autoCorrect: this.autocorrect ? 'on' : 'off'</c>.
    /// </summary>
    public static readonly StyledProperty<bool> AutocorrectProperty =
        AvaloniaProperty.Register<AvonicInput, bool>(nameof(Autocorrect));

    /// <summary>Ionic <c>enterkeyhint</c>: the soft keyboard's Enter key.</summary>
    public static readonly StyledProperty<InputEnterkeyhint?> EnterkeyhintProperty =
        AvaloniaProperty.Register<AvonicInput, InputEnterkeyhint?>(nameof(Enterkeyhint));

    /// <summary>Ionic <c>inputmode</c>: which soft keyboard, beating <see cref="Type"/>'s.</summary>
    public static readonly StyledProperty<InputInputmode?> InputmodeProperty =
        AvaloniaProperty.Register<AvonicInput, InputInputmode?>(nameof(Inputmode));

    /// <summary>Ionic's <c>label</c> slot. Shown only when <see cref="Label"/> is null.</summary>
    public static readonly StyledProperty<object?> LabelContentProperty =
        AvaloniaProperty.Register<AvonicInput, object?>(nameof(LabelContent));

    /// <summary>Defines the <see cref="LabelContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> LabelContentTemplateProperty =
        AvaloniaProperty.Register<AvonicInput, IDataTemplate?>(nameof(LabelContentTemplate));

    /// <summary>Ionic's <c>start</c> slot, before the field.</summary>
    public static readonly StyledProperty<object?> StartContentProperty =
        AvaloniaProperty.Register<AvonicInput, object?>(nameof(StartContent));

    /// <summary>Defines the <see cref="StartContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> StartContentTemplateProperty =
        AvaloniaProperty.Register<AvonicInput, IDataTemplate?>(nameof(StartContentTemplate));

    /// <summary>Ionic's <c>end</c> slot, after the field: where an <see cref="AvonicInputPasswordToggle"/> goes.</summary>
    public static readonly StyledProperty<object?> EndContentProperty =
        AvaloniaProperty.Register<AvonicInput, object?>(nameof(EndContent));

    /// <summary>Defines the <see cref="EndContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> EndContentTemplateProperty =
        AvaloniaProperty.Register<AvonicInput, IDataTemplate?>(nameof(EndContentTemplate));

    /// <summary>
    /// Ionic's internal <c>--highlight-color</c>: the focused, valid or invalid colour, which the theme works out per state, so
    /// that the highlight, the caret, the label and the borders read one value.
    /// </summary>
    public static readonly StyledProperty<IBrush?> HighlightBrushProperty =
        AvaloniaProperty.Register<AvonicInput, IBrush?>(nameof(HighlightBrush));

    /// <summary><c>renderCounter</c>'s text, or null when there's no counter. For the template.</summary>
    public static readonly DirectProperty<AvonicInput, string?> CounterTextProperty =
        AvaloniaProperty.RegisterDirect<AvonicInput, string?>(nameof(CounterText), input => input.CounterText);

    /// <summary>Defines the <see cref="ShownErrorText"/> property. For the template.</summary>
    public static readonly DirectProperty<AvonicInput, string?> ShownErrorTextProperty =
        AvaloniaProperty.RegisterDirect<AvonicInput, string?>(nameof(ShownErrorText), input => input.ShownErrorText);

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>ionInput</c>: each edit by the user, after <see cref="Debounce"/>. Not when <see cref="Value"/> is set in code.</summary>
    public static readonly RoutedEvent<InputInputEventArgs> IonInputEvent =
        RoutedEvent.Register<AvonicInput, InputInputEventArgs>(nameof(IonInput), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionChange</c>: the user committed a change, with Enter or by leaving the field.</summary>
    public static readonly RoutedEvent<InputChangeEventArgs> IonChangeEvent =
        RoutedEvent.Register<AvonicInput, InputChangeEventArgs>(nameof(IonChange), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionFocus</c>: the field has focus.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonFocusEvent =
        RoutedEvent.Register<AvonicInput, RoutedEventArgs>(nameof(IonFocus), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionBlur</c>: the field lost focus.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonBlurEvent =
        RoutedEvent.Register<AvonicInput, RoutedEventArgs>(nameof(IonBlur), RoutingStrategies.Bubble);

    private readonly NativeTextField _field;
    private readonly LabelledTextField _label;
    private Control? _clearButton;
    private AvonicItem? _item;
    private bool _hasFocus;
    private bool _didInputClearOnEdit;
    private string? _focusedValue;
    private string? _counterText;
    private string? _shownErrorText;

    static AvonicInput()
    {
        ValidationErrors.Follow<AvonicInput>(input => input.UpdateErrorText());

        // The host isn't a tab stop: the native input inside it is.
        FocusableProperty.OverrideDefaultValue<AvonicInput>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicInput"/> class.</summary>
    public AvonicInput()
    {
        _field = new NativeTextField(this, ValueProperty, MaxlengthProperty)
        {
            WaitsForComposition = true,
            StaysOutOfView = true,
            KeyDownFirst = true,
            Edited = OnNativeEdited,
            Focused = OnNativeGotFocus,
            Blurred = OnNativeLostFocus,
            KeyDown = OnNativeKeyDown,
            Typing = () => CheckClearOnEdit(Key.None),
        };
        _label = new LabelledTextField(this, _field, SetFocus, UpdateAutomation);

        // The <label for> around the field: a click on it focuses the input, on release, with no keys.
        _ = new NativeButton(this, _label.OnLabelClick, () => false, UpdateIsEffectivelyEnabled);

        // The clear button's onPointerDown preventDefault: a press on it doesn't take focus from the field. Here, on the way
        // down, before the press reaches the button.
        AddHandler(PointerPressedEvent, OnPressedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);

        _label.FollowClasses();
        UpdateClasses();
    }

    /// <summary>The value of the input.</summary>
    /// <remarks>
    /// Two-way by default, as Ionic's is mutable and the input sets it.
    /// </remarks>
    public string? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>The type of control to display. The default type is text.</summary>
    /// <remarks>
    /// Two-way by default, as the password toggle sets it.
    /// </remarks>
    public InputType Type
    {
        get => GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>
    /// <para>
    /// The visible label associated with the input.
    /// </para>
    /// <para>
    /// Use this if you need to render a plaintext label.
    /// </para>
    /// <para>
    /// The <see cref="Label"/> property will take priority over the <see cref="LabelContent"/> slot if both are used.
    /// </para>
    /// </summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>
    /// Where to place the label relative to the input. <see cref="InputLabelPlacement.Start"/>: The label will appear to the
    /// left of the input in LTR and to the right in RTL. <see cref="InputLabelPlacement.End"/>: The label will appear to the
    /// right of the input in LTR and to the left in RTL. <see cref="InputLabelPlacement.Floating"/>: The label will appear
    /// smaller and above the input when the input is focused or it has a value. Otherwise it will appear on top of the input.
    /// <see cref="InputLabelPlacement.Stacked"/>: The label will appear smaller and above the input even when the
    /// input is blurred or has no value. <see cref="InputLabelPlacement.Fixed"/>: The label has the same behavior as
    /// <see cref="InputLabelPlacement.Start"/> except it also has a fixed width. Long text will be truncated with ellipses
    /// ("...").
    /// </summary>
    public InputLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <summary>
    /// The fill for the input. If <see cref="InputFill.Solid"/> the input will have a background. If
    /// <see cref="InputFill.Outline"/> the input will be transparent with a border. Only available in <c>md</c> mode.
    /// </summary>
    /// <remarks>
    /// Null is none.
    /// </remarks>
    public InputFill? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>The shape of the input. If <see cref="InputShape.Round"/> it will have an increased border radius.</summary>
    /// <remarks>
    /// Null is the default.
    /// </remarks>
    public InputShape? Shape
    {
        get => GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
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
    /// Instructional text that shows before the input has a value. This property applies only when the <see cref="Type"/>
    /// property is set to <see cref="InputType.Email"/>, <see cref="InputType.Number"/>, <see cref="InputType.Password"/>,
    /// <see cref="InputType.Search"/>, <see cref="InputType.Tel"/>, <see cref="InputType.Text"/>, or <see cref="InputType.Url"/>,
    /// otherwise it is ignored.
    /// </summary>
    /// <remarks>
    /// Those are all of Avonic's types, so it always applies.
    /// </remarks>
    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>If <see langword="true"/>, the user cannot modify the value.</summary>
    public bool Readonly
    {
        get => GetValue(ReadonlyProperty);
        set => SetValue(ReadonlyProperty, value);
    }

    /// <summary>If <see langword="true"/>, the user must fill in a value before submitting a form.</summary>
    /// <remarks>
    /// Avonic has no forms: the native text box is marked required to automation
    /// (<see cref="AutomationProperties.IsRequiredForFormProperty"/>), for a screen reader.
    /// </remarks>
    public bool Required
    {
        get => GetValue(RequiredProperty);
        set => SetValue(RequiredProperty, value);
    }

    /// <summary>
    /// If the value of the type attribute is <see cref="InputType.Text"/>, <see cref="InputType.Email"/>,
    /// <see cref="InputType.Search"/>, <see cref="InputType.Password"/>, <see cref="InputType.Tel"/>, or
    /// <see cref="InputType.Url"/>, this attribute specifies the maximum number of characters that the user can enter.
    /// </summary>
    /// <remarks>
    /// Avonic applies it to <see cref="InputType.Number"/> too. 0 allows nothing to be typed; a negative value is no limit.
    /// </remarks>
    public int? Maxlength
    {
        get => GetValue(MaxlengthProperty);
        set => SetValue(MaxlengthProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, a clear icon will appear in the input when there is a value. Clicking it clears the input.
    /// </summary>
    public bool ClearInput
    {
        get => GetValue(ClearInputProperty);
        set => SetValue(ClearInputProperty, value);
    }

    /// <summary>
    /// The icon to use for the clear button. Only applies when <see cref="ClearInput"/> is set to <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// An <see cref="AvonicIcon.Icon"/>. Null is the theme's.
    /// </remarks>
    public string? ClearInputIcon
    {
        get => GetValue(ClearInputIconProperty);
        set => SetValue(ClearInputIconProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, the value will be cleared after focus upon edit. Defaults to <see langword="true"/> when
    /// <see cref="Type"/> is <c>"password"</c>, <see langword="false"/> for all other types.
    /// </summary>
    /// <remarks>
    /// Null is that default.
    /// </remarks>
    public bool? ClearOnEdit
    {
        get => GetValue(ClearOnEditProperty);
        set => SetValue(ClearOnEditProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, a character counter will display the ratio of characters used and the total character limit.
    /// Developers must also set the <see cref="Maxlength"/> property for the counter to be calculated correctly.
    /// </summary>
    public bool Counter
    {
        get => GetValue(CounterProperty);
        set => SetValue(CounterProperty, value);
    }

    /// <summary>
    /// <para>
    /// A callback used to format the counter text. By default the counter text is set to "itemLength / maxLength".
    /// </para>
    /// </summary>
    /// <remarks>
    /// Called with the value's length and <see cref="Maxlength"/>.
    /// </remarks>
    public Func<int, int, string>? CounterFormatter
    {
        get => GetValue(CounterFormatterProperty);
        set => SetValue(CounterFormatterProperty, value);
    }

    /// <summary>
    /// Set the amount of time, in milliseconds, to wait to trigger the <see cref="IonInput"/> event after each keystroke.
    /// </summary>
    public int? Debounce
    {
        get => GetValue(DebounceProperty);
        set => SetValue(DebounceProperty, value);
    }

    /// <summary>Text that is placed under the input and displayed when no error is detected.</summary>
    public string? HelperText
    {
        get => GetValue(HelperTextProperty);
        set => SetValue(HelperTextProperty, value);
    }

    /// <summary>Text that is placed under the input and displayed when an error is detected.</summary>
    /// <remarks>
    /// An error is the style classes <c>ion-touched</c> and <c>ion-invalid</c> together or, an extension, a validation error of
    /// <see cref="Value"/>'s binding, which shows its own text (<see cref="ShownErrorText"/>) where this is null or empty.
    /// </remarks>
    public string? ErrorText
    {
        get => GetValue(ErrorTextProperty);
        set => SetValue(ErrorTextProperty, value);
    }

    /// <summary>
    /// Sets the <see href="https://developer.mozilla.org/en-US/docs/Web/HTML/Global_attributes/autofocus"><c>autofocus</c>
    /// attribute</see> on the native input element.
    /// </summary>
    /// <remarks>
    /// In Avonic, the native text box takes focus when the input is first loaded, if nothing in the window has focus yet.
    /// </remarks>
    public bool Autofocus
    {
        get => GetValue(AutofocusProperty);
        set => SetValue(AutofocusProperty, value);
    }

    /// <summary>
    /// Indicates whether and how the text value should be automatically capitalized as it is entered/edited by the user.
    /// Available options: <c>"off"</c>, <c>"none"</c>, <c>"on"</c>, <c>"sentences"</c>, <c>"words"</c>, <c>"characters"</c>.
    /// </summary>
    public string Autocapitalize
    {
        get => GetValue(AutocapitalizeProperty);
        set => SetValue(AutocapitalizeProperty, value);
    }

    /// <summary>Whether auto correction should be enabled when the user is entering/editing the text value.</summary>
    /// <remarks>
    /// The soft keyboard's suggestions (<see cref="TextInputOptions.ShowSuggestionsProperty"/>). A <c>boolean</c> since Ionic
    /// 9.0, which renders <c>autoCorrect: this.autocorrect ? 'on' : 'off'</c>.
    /// </remarks>
    public bool Autocorrect
    {
        get => GetValue(AutocorrectProperty);
        set => SetValue(AutocorrectProperty, value);
    }

    /// <summary>
    /// A hint to the soft keyboard for which enter key to display. Possible values: <see cref="InputEnterkeyhint.Enter"/>,
    /// <see cref="InputEnterkeyhint.Done"/>, <see cref="InputEnterkeyhint.Go"/>, <see cref="InputEnterkeyhint.Next"/>,
    /// <see cref="InputEnterkeyhint.Previous"/>, <see cref="InputEnterkeyhint.Search"/>, and
    /// <see cref="InputEnterkeyhint.Send"/>.
    /// </summary>
    /// <remarks>
    /// The native text box's <see cref="TextInputOptions.ReturnKeyTypeProperty"/>. Null is the platform's.
    /// </remarks>
    public InputEnterkeyhint? Enterkeyhint
    {
        get => GetValue(EnterkeyhintProperty);
        set => SetValue(EnterkeyhintProperty, value);
    }

    /// <summary>
    /// A hint to the soft keyboard for which keyboard to display. Possible values: <see cref="InputInputmode.Text"/>,
    /// <see cref="InputInputmode.Tel"/>, <see cref="InputInputmode.Url"/>, <see cref="InputInputmode.Email"/>,
    /// <see cref="InputInputmode.Numeric"/>, <see cref="InputInputmode.Decimal"/>, and <see cref="InputInputmode.Search"/>.
    /// </summary>
    /// <remarks>
    /// The native text box's <see cref="TextInputOptions.ContentTypeProperty"/>, beating <see cref="Type"/>'s; null leaves it to
    /// the type. Avonic has no <c>"none"</c>.
    /// </remarks>
    public InputInputmode? Inputmode
    {
        get => GetValue(InputmodeProperty);
        set => SetValue(InputmodeProperty, value);
    }

    /// <summary>
    /// The label text to associate with the input. Use the <see cref="LabelPlacement"/> property to control where the label is
    /// placed relative to the input. Use this if you need to render a label with custom content.
    /// </summary>
    /// <remarks>
    /// Shown only when <see cref="Label"/> is null.
    /// </remarks>
    public object? LabelContent
    {
        get => GetValue(LabelContentProperty);
        set => SetValue(LabelContentProperty, value);
    }

    /// <summary>The data template for <see cref="LabelContent"/>.</summary>
    public IDataTemplate? LabelContentTemplate
    {
        get => GetValue(LabelContentTemplateProperty);
        set => SetValue(LabelContentTemplateProperty, value);
    }

    /// <summary>Content to display at the leading edge of the input.</summary>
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

    /// <summary>Content to display at the trailing edge of the input.</summary>
    /// <remarks>
    /// Where an <see cref="AvonicInputPasswordToggle"/> goes.
    /// </remarks>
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

    /// <summary>
    /// Ionic's internal <c>--highlight-color</c>: the focused, valid or invalid colour, which the theme works out per state, so
    /// that the highlight, the caret, the label and the borders read one value. An extension, for the theme.
    /// </summary>
    public IBrush? HighlightBrush
    {
        get => GetValue(HighlightBrushProperty);
        set => SetValue(HighlightBrushProperty, value);
    }

    /// <summary>
    /// The counter's text (<c>renderCounter</c>'s), or null when there's no counter. An extension, for the template.
    /// </summary>
    public string? CounterText
    {
        get => _counterText;
        private set => SetAndRaise(CounterTextProperty, ref _counterText, value);
    }

    /// <summary>
    /// The error text the template shows while the input is invalid: <see cref="ErrorText"/>, or where that's null or empty, the first
    /// error's that <see cref="Value"/>'s binding, or the app, has given it (<see cref="DataValidationErrors"/>). An extension.
    /// </summary>
    /// <remarks>
    /// While <see cref="Type"/> is <see cref="InputType.Password"/>, a failed conversion (an <see cref="InvalidCastException"/>) has no
    /// text of its own, as Avalonia's quotes what was typed.
    /// </remarks>
    public string? ShownErrorText
    {
        get => _shownErrorText;
        private set => SetAndRaise(ShownErrorTextProperty, ref _shownErrorText, value);
    }

    /// <summary>
    /// <para>
    /// The <see cref="IonInput"/> event is fired each time the user modifies the input's value. Unlike the
    /// <see cref="IonChange"/> event, the <see cref="IonInput"/> event is fired for each alteration to the input's value. This
    /// typically happens for each keystroke as the user types.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Raised after <see cref="Debounce"/>. <see cref="InputInputEventArgs.Value"/> is the new value; Avonic carries no native
    /// event, where Ionic's detail has the DOM's <c>InputEvent</c> or <c>Event</c>.
    /// </remarks>
    public event EventHandler<InputInputEventArgs>? IonInput
    {
        add => AddHandler(IonInputEvent, value);
        remove => RemoveHandler(IonInputEvent, value);
    }

    /// <summary>
    /// <para>
    /// The <see cref="IonChange"/> event is fired when the user modifies the input's value. Unlike the <see cref="IonInput"/>
    /// event, the <see cref="IonChange"/> event is only fired when changes are committed, not as the user types.
    /// </para>
    /// <para>
    /// Depending on the way the users interacts with the element, the <see cref="IonChange"/> event fires at a different
    /// moment:
    /// </para>
    /// <list type="bullet">
    /// <item><description>When the user commits the change explicitly (e.g. by pressing the "Enter" key).</description></item>
    /// <item><description>When the element loses focus after its value has changed: for elements where the user's interaction is
    /// typing.</description></item>
    /// </list>
    /// <para>
    /// This event will not emit when programmatically setting the <see cref="Value"/> property.
    /// </para>
    /// </summary>
    public event EventHandler<InputChangeEventArgs>? IonChange
    {
        add => AddHandler(IonChangeEvent, value);
        remove => RemoveHandler(IonChangeEvent, value);
    }

    /// <summary>Emitted when the input has focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonFocus
    {
        add => AddHandler(IonFocusEvent, value);
        remove => RemoveHandler(IonFocusEvent, value);
    }

    /// <summary>Emitted when the input loses focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonBlur
    {
        add => AddHandler(IonBlurEvent, value);
        remove => RemoveHandler(IonBlurEvent, value);
    }

    // ── Methods ──────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>setFocus()</c>: focuses the native input.</summary>
    public void SetFocus() => GetInputElement()?.Focus();

    /// <summary>
    /// Ionic <c>getInputElement()</c>: the native input, a <see cref="TextBox"/>. Ionic waits for the component to load; this
    /// applies the template if it hasn't been, which needs the input in a tree that has its theme. Null before then, or if the
    /// template has no <c>PART_NativeInput</c>.
    /// </summary>
    public TextBox? GetInputElement()
    {
        if (_field.Native is null)
        {
            ApplyTemplate();
        }

        return _field.Native;
    }

    // ── State ────────────────────────────────────────────────────────────────────────────────

    /// <summary><c>getValue</c>: null is <c>""</c>.</summary>
    private string CurrentValue => Value ?? "";

    /// <summary><c>hasValue</c>.</summary>
    private bool HasValue => CurrentValue.Length > 0;

    /// <summary><c>hasLabel</c>: a <c>label</c>, even <c>""</c>, or anything in the <c>label</c> slot.</summary>
    private bool HasLabel => Label is not null || LabelContent is not null;

    /// <summary><c>shouldClearOnEdit</c>.</summary>
    private bool ShouldClearOnEdit => ClearOnEdit ?? Type == InputType.Password;

    // ── Lifecycle ────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TextFieldHostPeer(this);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _field.Attach(e.NameScope.Find<TextBox>("PART_NativeInput"));
        _label.Attach(e.NameScope.Find<Control>("PART_Wrapper"), e.NameScope.Find<ContentPresenter>("PART_LabelContent"));
        _clearButton = e.NameScope.Find<Control>("PART_ClearButton");

        if (_field.Native is not null)
        {
            UpdateNative();
            UpdateWidth();
            _field.Sync();
        }

        if (_clearButton is not null)
        {
            // A native <button>: a click on release, Enter and Space.
            _ = new NativeButton(_clearButton, _ => ClearTextInput(), () => true, static () => { });
        }

        UpdateAutomation();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // hostContext('ion-item') and hostContext('ion-item.ion-color'), at render. Read again here, as a moved input is
        // attached again, and kept, as only an attach can change it.
        _item = this.FindAncestorOfType<AvonicItem>();
        UpdateClasses();
        UpdateWidth();
    }

    /// <summary>
    /// <c>:host-context(ion-item)[slot=start]</c> and <c>[slot=end]</c>: <c>width: auto</c>, as wide as what's in it, where the
    /// native input is as wide as Chromium makes 20 characters. Elsewhere <c>width: 100%</c>, which stretching gives.
    /// </summary>
    private void UpdateWidth()
    {
        if (_field.Native is InputNativeInput native)
        {
            native.SizesToCharacters = LabelledTextField.InItemStartOrEndSlot(this, _item);
        }
    }

    /// <inheritdoc/>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        _label.OnLoaded(Autofocus);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // Avalonia doesn't always raise an exit for a pointer over an input that leaves the tree: measured, it does when the
        // test runs alone, and not after the rest of the suite has used the mouse.
        PseudoClasses.Set(Activatable.HoverPseudoClass, false);
        _item = null;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ValueProperty)
        {
            // valueChanged: the native input shows the value, unless it's what it already shows.
            _field.Sync();
            UpdateCounter();
            UpdateClasses();
        }
        else if (change.Property == TypeProperty || change.Property == ReadonlyProperty || change.Property == MaxlengthProperty
                 || change.Property == PlaceholderProperty || change.Property == AutocapitalizeProperty
                 || change.Property == AutocorrectProperty || change.Property == EnterkeyhintProperty
                 || change.Property == InputmodeProperty)
        {
            UpdateNative();
            UpdateCounter();
            UpdateClasses();
            if (change.Property == TypeProperty)
            {
                UpdateErrorText();
            }
        }
        else if (change.Property == CounterProperty || change.Property == CounterFormatterProperty)
        {
            UpdateCounter();
            UpdateClasses();
        }
        else if (change.Property == DebounceProperty)
        {
            _field.ForgetDebounce();
        }
        else if (change.Property == LabelProperty || change.Property == LabelContentProperty || change.Property == HelperTextProperty
                 || change.Property == AutomationProperties.NameProperty)
        {
            UpdateClasses();
            UpdateAutomation();
        }
        else if (change.Property == RequiredProperty)
        {
            UpdateAutomation();
        }
        else if (change.Property == ErrorTextProperty)
        {
            UpdateErrorText();
        }
        else if (change.Property == LabelPlacementProperty || change.Property == FillProperty || change.Property == ShapeProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateClasses();
        }
    }

    /// <summary><c>render</c>'s host classes.</summary>
    private void UpdateClasses()
    {
        var item = _item;
        LabelledTextField.SetClasses(PseudoClasses, LabelPlacement, hasValue: HasValue, hasFocus: _hasFocus,
            outline: Fill == InputFill.Outline,
            solid: Fill == InputFill.Solid, round: Shape == InputShape.Round, inItem: item is not null);
        PseudoClasses.Set(":in-item-color", item?.Classes.Contains(":ion-color") == true);
        PseudoClasses.Set(":input-disabled", !IsEnabled);
        PseudoClasses.Set(":readonly", Readonly);
        PseudoClasses.Set(":label-text-wrapper-hidden", !HasLabel);

        // renderBottomContent: only with hint text or a counter.
        PseudoClasses.Set(":has-bottom", !string.IsNullOrEmpty(HelperText) || !string.IsNullOrEmpty(ShownErrorText) || CounterText is not null);
    }

    /// <summary>The error text and what follows it: the bottom row and the native input's hint.</summary>
    private void UpdateErrorText()
    {
        ShownErrorText = ValidationErrors.ShownText(this, ErrorText, masked: Type == InputType.Password);
        UpdateClasses();
        UpdateAutomation();
    }

    /// <summary>What <c>render</c> puts on the native input.</summary>
    private void UpdateNative()
    {
        if (_field.Native is not { } native)
        {
            return;
        }

        var password = Type == InputType.Password;
        native.PasswordChar = password ? NativeTextField.PasswordMask : default;
        native.IsReadOnly = Readonly;
        NativeTextField.Apply(native, Maxlength, Placeholder, NativeTextField.ContentType(Inputmode, Type), Enterkeyhint, Autocapitalize);
        TextInputOptions.SetIsSensitive(native, password);
        TextInputOptions.SetShowSuggestions(native, Autocorrect);
    }

    /// <summary><c>renderCounter</c> and <c>getCounterText</c>.</summary>
    private void UpdateCounter() => CounterText = LabelledTextField.CounterText(Counter, Maxlength, CurrentValue, CounterFormatter);

    // ── The native input ─────────────────────────────────────────────────────────────────────

    /// <summary><c>onInput</c>: the user edited the text.</summary>
    private void OnNativeEdited(string text) => _field.UserEdit(text, EmitInputChange);

    private void OnPressedTunnel(object? sender, PointerPressedEventArgs e)
    {
        if (_clearButton is not null && e.Source is Visual source && (source == _clearButton || _clearButton.IsVisualAncestorOf(source)))
        {
            KeepFocus.During(e);
        }
    }

    private void OnNativeGotFocus()
    {
        // onFocus
        _hasFocus = true;
        _focusedValue = Value;
        UpdateClasses();
        ReportException.Raise(this, new RoutedEventArgs(IonFocusEvent, this));
    }

    private void OnNativeLostFocus()
    {
        // onBlur: ionChange if the value isn't what it was at focus, or at the last change.
        _hasFocus = false;
        if (_focusedValue != Value)
        {
            EmitValueChange();
        }

        _didInputClearOnEdit = false;
        UpdateClasses();
        ReportException.Raise(this, new RoutedEventArgs(IonBlurEvent, this));
    }

    private void OnNativeKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _focusedValue != Value)
        {
            // The native change event, which Enter raises when the value has changed since focus or the last change.
            EmitValueChange();
        }

        CheckClearOnEdit(e.Key);
    }

    /// <summary><c>checkClearOnEdit</c>, on key down, before the key is typed. <see cref="Key.None"/> is text with no key.</summary>
    private void CheckClearOnEdit(Key key)
    {
        if (!ShouldClearOnEdit)
        {
            return;
        }

        var ignored = IgnoredKeys.Contains(key);
        if (!_didInputClearOnEdit && HasValue && !ignored)
        {
            _field.SetValueFromUser("");
            EmitInputChange();
        }

        if (!ignored)
        {
            _didInputClearOnEdit = true;
        }
    }

    /// <summary><c>clearTextInput</c>: the clear button's click.</summary>
    private void ClearTextInput()
    {
        if (ClearInput && !Readonly && IsEffectivelyEnabled)
        {
            SetFocus();
        }

        _field.SetValueFromUser("");
        EmitInputChange();
    }

    /// <summary><c>emitValueChange</c>.</summary>
    private void EmitValueChange()
    {
        var value = Value;
        _focusedValue = value;
        ReportException.Raise(this, new InputChangeEventArgs(IonChangeEvent, this, value));
    }

    /// <summary><c>emitInputChange</c>, through <c>debounceEvent</c> when <see cref="Debounce"/> is set.</summary>
    private void EmitInputChange()
    {
        var value = Value;
        _field.Debounced(Debounce, () => ReportException.Raise(this, new InputInputEventArgs(IonInputEvent, this, value)));
    }

    // ── Input ────────────────────────────────────────────────────────────────────────────────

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

    ItemControlType IItemControl.ItemControlType => ItemControlType.Input;

    /// <summary>Ionic's item calls <c>setFocus()</c>, then <c>click()</c>, which does nothing more here.</summary>
    void IItemControl.OnItemTap() => SetFocus();

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <summary>The native input's <c>aria-labelledby</c>, <c>aria-describedby</c> and <c>aria-required</c>.</summary>
    private void UpdateAutomation()
    {
        if (_field.Native is { } native)
        {
            _label.UpdateAutomation(native, Label, LabelContent, HelperText, ShownErrorText, Required);
        }
    }
}
