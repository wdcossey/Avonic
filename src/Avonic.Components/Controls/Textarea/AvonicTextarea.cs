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
using Avalonia.Input.Platform;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Reactive;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-textarea</c>: a multi-line text field with a label, start and end slots, helper and error text and a counter.
/// The native <c>&lt;textarea&gt;</c> is a <see cref="TextareaNativeInput"/>, <c>PART_NativeInput</c>. The look is in the theme.
/// See <c>docs/components/ion-textarea/README.md</c>.
/// </summary>
/// <remarks>
/// <see cref="Value"/> and the field's <c>Text</c> are kept in step with a guard, so that only the user's edits raise
/// <see cref="IonInput"/>, as only the native <c>input</c> event does in Ionic. A click on the wrapper is the <c>&lt;label for&gt;</c>'s
/// activation, through <see cref="NativeButton"/> with no keys.
/// </remarks>
[TemplatePart("PART_NativeInput", typeof(TextareaNativeInput))]
[TemplatePart("PART_Wrapper", typeof(Control))]
[TemplatePart("PART_LabelContent", typeof(ContentPresenter))]
[PseudoClasses(":has-value", ":has-focus", ":label-floating", ":in-item", ":textarea-disabled", ":auto-grow", ":cols")]
[PseudoClasses(":fill-outline", ":fill-solid", ":shape-round", ":label-text-wrapper-hidden", ":has-bottom", ":ion-hover")]
[PseudoClasses(":label-placement-start", ":label-placement-end", ":label-placement-fixed", ":label-placement-floating", ":label-placement-stacked")]
public class AvonicTextarea : TemplatedControl, IItemControl, IInputHost
{
    /// <summary>The style class an app sets once the user has been in the field, read with <see cref="InvalidClass"/>.</summary>
    public const string TouchedClass = LabelledTextField.TouchedClass;

    /// <summary>The style class an app sets when the value is invalid.</summary>
    public const string InvalidClass = LabelledTextField.InvalidClass;

    /// <summary>The style class an app sets when the value is valid.</summary>
    public const string ValidClass = LabelledTextField.ValidClass;

    /// <summary>
    /// <c>checkClearOnEdit</c>'s <c>IGNORED_KEYS</c>: these don't edit, so they don't clear. Unlike the input's, Enter isn't one,
    /// as it types a line break.
    /// </summary>
    private static readonly HashSet<Key> IgnoredKeys =
    [
        Key.Tab, Key.LeftShift, Key.RightShift, Key.LWin, Key.RWin, Key.LeftAlt, Key.RightAlt, Key.LeftCtrl, Key.RightCtrl,
    ];

    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>value</c>. Two-way by default, as Ionic's is mutable and the textarea sets it.</summary>
    public static readonly StyledProperty<string?> ValueProperty =
        AvaloniaProperty.Register<AvonicTextarea, string?>(nameof(Value), "", defaultBindingMode: BindingMode.TwoWay,
            enableDataValidation: true);

    /// <summary>Ionic <c>label</c>. Beats <see cref="LabelContent"/>.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AvonicTextarea, string?>(nameof(Label));

    /// <summary>Ionic <c>labelPlacement</c>.</summary>
    public static readonly StyledProperty<TextareaLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvonicTextarea, TextareaLabelPlacement>(nameof(LabelPlacement));

    /// <summary>Ionic <c>fill</c>. Null is none.</summary>
    public static readonly StyledProperty<TextareaFill?> FillProperty =
        AvaloniaProperty.Register<AvonicTextarea, TextareaFill?>(nameof(Fill));

    /// <summary>Ionic <c>shape</c>. Null is the default.</summary>
    public static readonly StyledProperty<TextareaShape?> ShapeProperty =
        AvaloniaProperty.Register<AvonicTextarea, TextareaShape?>(nameof(Shape));

    /// <summary>Ionic <c>color</c>: the highlight when focused.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicTextarea>();

    /// <summary>Ionic <c>placeholder</c>.</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvonicTextarea, string?>(nameof(Placeholder));

    /// <summary>Ionic <c>readonly</c>: focusable, but not editable.</summary>
    public static readonly StyledProperty<bool> ReadonlyProperty =
        AvaloniaProperty.Register<AvonicTextarea, bool>(nameof(Readonly));

    /// <summary>Ionic <c>required</c>: the native textarea says it's required to a screen reader.</summary>
    public static readonly StyledProperty<bool> RequiredProperty =
        AvaloniaProperty.Register<AvonicTextarea, bool>(nameof(Required));

    /// <summary>Ionic <c>maxlength</c>: typing stops there, and the counter counts to it.</summary>
    public static readonly StyledProperty<int?> MaxlengthProperty =
        AvaloniaProperty.Register<AvonicTextarea, int?>(nameof(Maxlength));

    /// <summary>Ionic <c>clearOnEdit</c>: the first edit after focus clears the value.</summary>
    public static readonly StyledProperty<bool> ClearOnEditProperty =
        AvaloniaProperty.Register<AvonicTextarea, bool>(nameof(ClearOnEdit));

    /// <summary>Ionic <c>counter</c>: <c>length / maxlength</c> under the field, with <see cref="Maxlength"/>.</summary>
    public static readonly StyledProperty<bool> CounterProperty =
        AvaloniaProperty.Register<AvonicTextarea, bool>(nameof(Counter));

    /// <summary>Ionic <c>counterFormatter</c>: the counter's text from the length and the limit.</summary>
    public static readonly StyledProperty<Func<int, int, string>?> CounterFormatterProperty =
        AvaloniaProperty.Register<AvonicTextarea, Func<int, int, string>?>(nameof(CounterFormatter));

    /// <summary>Ionic <c>debounce</c>, in milliseconds: how long <see cref="IonInput"/> waits after the last edit.</summary>
    public static readonly StyledProperty<int?> DebounceProperty =
        AvaloniaProperty.Register<AvonicTextarea, int?>(nameof(Debounce));

    /// <summary>Ionic <c>helperText</c>: under the field, unless it's invalid.</summary>
    public static readonly StyledProperty<string?> HelperTextProperty =
        AvaloniaProperty.Register<AvonicTextarea, string?>(nameof(HelperText));

    /// <summary>Ionic <c>errorText</c>: under the field while it has the style classes <c>ion-touched</c> and <c>ion-invalid</c>.</summary>
    public static readonly StyledProperty<string?> ErrorTextProperty =
        AvaloniaProperty.Register<AvonicTextarea, string?>(nameof(ErrorText));

    /// <summary>Ionic <c>autofocus</c>: the field takes focus when it's loaded.</summary>
    public static readonly StyledProperty<bool> AutofocusProperty =
        AvaloniaProperty.Register<AvonicTextarea, bool>(nameof(Autofocus));

    /// <summary>Ionic <c>autocapitalize</c>: <c>on</c>, <c>sentences</c>, <c>words</c>, <c>characters</c>, or none.</summary>
    public static readonly StyledProperty<string> AutocapitalizeProperty =
        AvaloniaProperty.Register<AvonicTextarea, string>(nameof(Autocapitalize), "none");

    /// <summary>Ionic <c>enterkeyhint</c>: the soft keyboard's Enter key.</summary>
    public static readonly StyledProperty<TextareaEnterkeyhint?> EnterkeyhintProperty =
        AvaloniaProperty.Register<AvonicTextarea, TextareaEnterkeyhint?>(nameof(Enterkeyhint));

    /// <summary>Ionic <c>inputmode</c>: which soft keyboard.</summary>
    public static readonly StyledProperty<TextareaInputmode?> InputmodeProperty =
        AvaloniaProperty.Register<AvonicTextarea, TextareaInputmode?>(nameof(Inputmode));

    /// <summary>Ionic <c>rows</c>: how many lines high the field is. Null is HTML's 2.</summary>
    public static readonly StyledProperty<int?> RowsProperty =
        AvaloniaProperty.Register<AvonicTextarea, int?>(nameof(Rows));

    /// <summary>Ionic <c>cols</c>: without <see cref="AutoGrow"/>, the host is as wide as its content, the field this many columns.</summary>
    public static readonly StyledProperty<int?> ColsProperty =
        AvaloniaProperty.Register<AvonicTextarea, int?>(nameof(Cols));

    /// <summary>Ionic <c>autoGrow</c>: the field grows and shrinks with its lines.</summary>
    public static readonly StyledProperty<bool> AutoGrowProperty =
        AvaloniaProperty.Register<AvonicTextarea, bool>(nameof(AutoGrow));

    /// <summary>Ionic <c>wrap</c>. Null wraps, as <c>Soft</c> does.</summary>
    public static readonly StyledProperty<TextareaWrap?> WrapProperty =
        AvaloniaProperty.Register<AvonicTextarea, TextareaWrap?>(nameof(Wrap));

    /// <summary>Ionic's <c>label</c> slot. Shown only when <see cref="Label"/> is null.</summary>
    public static readonly StyledProperty<object?> LabelContentProperty =
        AvaloniaProperty.Register<AvonicTextarea, object?>(nameof(LabelContent));

    /// <summary>Defines the <see cref="LabelContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> LabelContentTemplateProperty =
        AvaloniaProperty.Register<AvonicTextarea, IDataTemplate?>(nameof(LabelContentTemplate));

    /// <summary>Ionic's <c>start</c> slot, before the field.</summary>
    public static readonly StyledProperty<object?> StartContentProperty =
        AvaloniaProperty.Register<AvonicTextarea, object?>(nameof(StartContent));

    /// <summary>Defines the <see cref="StartContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> StartContentTemplateProperty =
        AvaloniaProperty.Register<AvonicTextarea, IDataTemplate?>(nameof(StartContentTemplate));

    /// <summary>Ionic's <c>end</c> slot, after the field.</summary>
    public static readonly StyledProperty<object?> EndContentProperty =
        AvaloniaProperty.Register<AvonicTextarea, object?>(nameof(EndContent));

    /// <summary>Defines the <see cref="EndContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> EndContentTemplateProperty =
        AvaloniaProperty.Register<AvonicTextarea, IDataTemplate?>(nameof(EndContentTemplate));

    /// <summary>
    /// Ionic's internal <c>--highlight-color</c>: the focused, valid or invalid colour, which the theme works out per state, so
    /// that the highlight, the caret, the label and the borders read one value.
    /// </summary>
    public static readonly StyledProperty<IBrush?> HighlightBrushProperty =
        AvaloniaProperty.Register<AvonicTextarea, IBrush?>(nameof(HighlightBrush));

    /// <summary><c>renderCounter</c>'s text, or null when there's no counter. For the template.</summary>
    public static readonly DirectProperty<AvonicTextarea, string?> CounterTextProperty =
        AvaloniaProperty.RegisterDirect<AvonicTextarea, string?>(nameof(CounterText), textarea => textarea.CounterText);

    /// <summary>Defines the <see cref="ShownErrorText"/> property. For the template.</summary>
    public static readonly DirectProperty<AvonicTextarea, string?> ShownErrorTextProperty =
        AvaloniaProperty.RegisterDirect<AvonicTextarea, string?>(nameof(ShownErrorText), textarea => textarea.ShownErrorText);

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>ionInput</c>: each edit by the user, after <see cref="Debounce"/>. Not when <see cref="Value"/> is set in code.</summary>
    public static readonly RoutedEvent<TextareaInputEventArgs> IonInputEvent =
        RoutedEvent.Register<AvonicTextarea, TextareaInputEventArgs>(nameof(IonInput), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionChange</c>: the user changed the value and left the field.</summary>
    public static readonly RoutedEvent<TextareaChangeEventArgs> IonChangeEvent =
        RoutedEvent.Register<AvonicTextarea, TextareaChangeEventArgs>(nameof(IonChange), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionFocus</c>: the field has focus.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonFocusEvent =
        RoutedEvent.Register<AvonicTextarea, RoutedEventArgs>(nameof(IonFocus), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionBlur</c>: the field lost focus.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonBlurEvent =
        RoutedEvent.Register<AvonicTextarea, RoutedEventArgs>(nameof(IonBlur), RoutingStrategies.Bubble);

    private readonly NativeTextField _field;
    private readonly LabelledTextField _label;
    private AvonicItem? _item;
    private bool _hasFocus;
    private bool _didTextareaClearOnEdit;
    private string? _focusedValue;
    private string? _counterText;
    private string? _shownErrorText;

    static AvonicTextarea()
    {
        ValidationErrors.Follow<AvonicTextarea>(textarea => textarea.UpdateErrorText());

        // The host isn't a tab stop: the native textarea inside it is.
        FocusableProperty.OverrideDefaultValue<AvonicTextarea>(false);

        // Once a paste's route is over, before the text box reads whether it was handled.
        TextBox.PastingFromClipboardEvent.RouteFinished.Subscribe(new AnonymousObserver<RoutedEventArgs>(OnPasteRouteFinished));
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicTextarea"/> class.</summary>
    public AvonicTextarea()
    {
        // Unlike ion-input's, valueChanged doesn't wait for an IME's composition: textarea.js has no isComposing check. A
        // caret moved into view while unfocused isn't held back either.
        _field = new NativeTextField(this, ValueProperty, MaxlengthProperty)
        {
            KeyDownFirst = true,
            Edited = OnNativeEdited,
            Focused = OnNativeGotFocus,
            Blurred = OnNativeLostFocus,
            KeyDown = OnNativeKeyDown,
            Typing = () => CheckClearOnEdit(Key.None),
        };
        _label = new LabelledTextField(this, _field, SetFocus, UpdateAutomation);

        // The <label for> around the field: a click on it focuses the textarea, on release, with no keys.
        _ = new NativeButton(this, _label.OnLabelClick, () => false, UpdateIsEffectivelyEnabled);

        _label.FollowClasses();
        UpdateClasses();
    }

    /// <summary>The value of the textarea.</summary>
    /// <remarks>
    /// Two-way by default, as Ionic's is mutable and the textarea sets it.
    /// </remarks>
    public string? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// <para>
    /// The visible label associated with the textarea.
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
    /// Where to place the label relative to the textarea. <see cref="TextareaLabelPlacement.Start"/>: The label will appear to
    /// the left of the textarea in LTR and to the right in RTL. <see cref="TextareaLabelPlacement.End"/>: The label will appear
    /// to the right of the textarea in LTR and to the left in RTL. <see cref="TextareaLabelPlacement.Floating"/>: The label
    /// will appear smaller and above the textarea when the textarea is focused or it has a value. Otherwise it will appear on
    /// top of the textarea. <see cref="TextareaLabelPlacement.Stacked"/>: The label will appear smaller and above the textarea
    /// even when the textarea is blurred or has no value. <see cref="TextareaLabelPlacement.Fixed"/>: The label has
    /// the same behavior as <see cref="TextareaLabelPlacement.Start"/> except it also has a fixed width. Long text will be
    /// truncated with ellipses ("...").
    /// </summary>
    public TextareaLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <summary>
    /// The fill for the textarea. If <see cref="TextareaFill.Solid"/> the textarea will have a background. If
    /// <see cref="TextareaFill.Outline"/> the textarea will be transparent with a border. Only available in <c>md</c> mode.
    /// </summary>
    /// <remarks>
    /// Null is none.
    /// </remarks>
    public TextareaFill? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>
    /// The shape of the textarea. If <see cref="TextareaShape.Round"/> it will have an increased border radius.
    /// </summary>
    /// <remarks>
    /// Null is the default.
    /// </remarks>
    public TextareaShape? Shape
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

    /// <summary>Instructional text that shows before the input has a value.</summary>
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
    /// (<see cref="Avalonia.Automation.AutomationProperties.IsRequiredForFormProperty"/>), for a screen reader.
    /// </remarks>
    public bool Required
    {
        get => GetValue(RequiredProperty);
        set => SetValue(RequiredProperty, value);
    }

    /// <summary>This attribute specifies the maximum number of characters that the user can enter.</summary>
    /// <remarks>
    /// 0 allows nothing to be typed; a negative value is no limit.
    /// </remarks>
    public int? Maxlength
    {
        get => GetValue(MaxlengthProperty);
        set => SetValue(MaxlengthProperty, value);
    }

    /// <summary>If <see langword="true"/>, the value will be cleared after focus upon edit.</summary>
    /// <remarks>
    /// The first key after focus that edits, Enter included, clears it, once per focus.
    /// </remarks>
    public bool ClearOnEdit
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

    /// <summary>Text that is placed under the textarea and displayed when no error is detected.</summary>
    public string? HelperText
    {
        get => GetValue(HelperTextProperty);
        set => SetValue(HelperTextProperty, value);
    }

    /// <summary>Text that is placed under the textarea and displayed when an error is detected.</summary>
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
    /// In Avonic, the native text box takes focus when the textarea is first loaded, if nothing in the window has focus yet.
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

    /// <summary>
    /// A hint to the soft keyboard for which enter key to display. Possible values: <see cref="TextareaEnterkeyhint.Enter"/>,
    /// <see cref="TextareaEnterkeyhint.Done"/>, <see cref="TextareaEnterkeyhint.Go"/>, <see cref="TextareaEnterkeyhint.Next"/>,
    /// <see cref="TextareaEnterkeyhint.Previous"/>, <see cref="TextareaEnterkeyhint.Search"/>, and
    /// <see cref="TextareaEnterkeyhint.Send"/>.
    /// </summary>
    /// <remarks>
    /// The native text box's <see cref="TextInputOptions.ReturnKeyTypeProperty"/>. Null is the platform's.
    /// </remarks>
    public TextareaEnterkeyhint? Enterkeyhint
    {
        get => GetValue(EnterkeyhintProperty);
        set => SetValue(EnterkeyhintProperty, value);
    }

    /// <summary>
    /// A hint to the soft keyboard for which keyboard to display. Possible values: <see cref="TextareaInputmode.Text"/>,
    /// <see cref="TextareaInputmode.Tel"/>, <see cref="TextareaInputmode.Url"/>, <see cref="TextareaInputmode.Email"/>,
    /// <see cref="TextareaInputmode.Numeric"/>, <see cref="TextareaInputmode.Decimal"/>, and
    /// <see cref="TextareaInputmode.Search"/>.
    /// </summary>
    /// <remarks>
    /// The native text box's <see cref="TextInputOptions.ContentTypeProperty"/>. Avonic has no <c>"none"</c>.
    /// </remarks>
    public TextareaInputmode? Inputmode
    {
        get => GetValue(InputmodeProperty);
        set => SetValue(InputmodeProperty, value);
    }

    /// <summary>The number of visible text lines for the control.</summary>
    /// <remarks>
    /// Null is HTML's 2.
    /// </remarks>
    public int? Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    /// <summary>
    /// The visible width of the text control, in average character widths. If it is specified, it must be a positive integer.
    /// </summary>
    public int? Cols
    {
        get => GetValue(ColsProperty);
        set => SetValue(ColsProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, the textarea container will grow and shrink based on the contents of the textarea.
    /// </summary>
    public bool AutoGrow
    {
        get => GetValue(AutoGrowProperty);
        set => SetValue(AutoGrowProperty, value);
    }

    /// <summary>Indicates how the control wraps text.</summary>
    /// <remarks>
    /// Null wraps, as <c>Soft</c> does.
    /// </remarks>
    public TextareaWrap? Wrap
    {
        get => GetValue(WrapProperty);
        set => SetValue(WrapProperty, value);
    }

    /// <summary>
    /// The label text to associate with the textarea. Use the <see cref="LabelPlacement"/> property to control where the label
    /// is placed relative to the textarea. Use this if you need to render a label with custom content.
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

    /// <summary>Content to display at the leading edge of the textarea.</summary>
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

    /// <summary>Content to display at the trailing edge of the textarea.</summary>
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
    /// The error text the template shows while the textarea is invalid: <see cref="ErrorText"/>, or where that's null or empty, the first
    /// error's that <see cref="Value"/>'s binding, or the app, has given it (<see cref="DataValidationErrors"/>). An extension.
    /// </summary>
    public string? ShownErrorText
    {
        get => _shownErrorText;
        private set => SetAndRaise(ShownErrorTextProperty, ref _shownErrorText, value);
    }

    /// <summary>
    /// <para>
    /// The <see cref="IonInput"/> event is fired each time the user modifies the textarea's value. Unlike the
    /// <see cref="IonChange"/> event, the <see cref="IonInput"/> event is fired for each alteration to the textarea's value.
    /// This typically happens for each keystroke as the user types.
    /// </para>
    /// <para>
    /// When <see cref="ClearOnEdit"/> is enabled, the <see cref="IonInput"/> event will be fired when the user clears the
    /// textarea by pressing a key.
    /// </para>
    /// </summary>
    public event EventHandler<TextareaInputEventArgs>? IonInput
    {
        add => AddHandler(IonInputEvent, value);
        remove => RemoveHandler(IonInputEvent, value);
    }

    /// <summary>
    /// <para>
    /// The <see cref="IonChange"/> event is fired when the user modifies the textarea's value. Unlike the
    /// <see cref="IonInput"/> event, the <see cref="IonChange"/> event is fired when the element loses focus after its value
    /// has been modified.
    /// </para>
    /// <para>
    /// This event will not emit when programmatically setting the <see cref="Value"/> property.
    /// </para>
    /// </summary>
    public event EventHandler<TextareaChangeEventArgs>? IonChange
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

    /// <summary>Ionic <c>setFocus()</c>: focuses the native textarea.</summary>
    public void SetFocus() => GetInputElement()?.Focus();

    /// <summary>
    /// Ionic <c>getInputElement()</c>: the native textarea. Ionic waits for the component to load; this applies the template if it
    /// hasn't been, which needs the textarea in a tree that has its theme. Null before then, or if the template has no
    /// <c>PART_NativeInput</c>.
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

    // ── Lifecycle ────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TextFieldHostPeer(this);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _field.Attach(e.NameScope.Find<TextareaNativeInput>("PART_NativeInput"));
        _label.Attach(e.NameScope.Find<Control>("PART_Wrapper"), e.NameScope.Find<ContentPresenter>("PART_LabelContent"));
        if (_field.Native is not null)
        {
            UpdateNative();
            UpdateWidth();
            _field.Sync();
        }

        UpdateAutomation();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // hostContext('ion-item'), at render: read again on each attach, as only an attach can change it.
        _item = this.FindAncestorOfType<AvonicItem>();
        UpdateClasses();
        UpdateWidth();
    }

    /// <summary>
    /// <c>:host-context(ion-item)[slot=start]</c> and <c>[slot=end]</c>: <c>width: auto</c>, as wide as what's in it, where the
    /// native textarea is as wide as Chromium makes 20 columns, or <see cref="Cols"/>. Elsewhere <c>width: 100%</c>, which
    /// stretching gives.
    /// </summary>
    private void UpdateWidth()
    {
        if (_field.Native is TextareaNativeInput native)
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
        // Avalonia doesn't always raise an exit for a pointer over a control that leaves the tree.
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
            // valueChanged: the native textarea shows the value, unless it's what it already shows. runAutoGrow is the field's
            // own measure.
            _field.Sync();
            UpdateCounter();
            UpdateClasses();
        }
        else if (change.Property == ReadonlyProperty || change.Property == MaxlengthProperty || change.Property == PlaceholderProperty
                 || change.Property == AutocapitalizeProperty || change.Property == EnterkeyhintProperty
                 || change.Property == InputmodeProperty || change.Property == RowsProperty || change.Property == ColsProperty
                 || change.Property == AutoGrowProperty || change.Property == WrapProperty)
        {
            UpdateNative();
            UpdateCounter();
            UpdateClasses();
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
                 || change.Property == AutomationProperties.NameProperty
                 || change.Property == RequiredProperty)
        {
            UpdateClasses();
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

    /// <summary>The error text that shows: the app's, or a validation error's.</summary>
    private void UpdateErrorText()
    {
        ShownErrorText = ValidationErrors.ShownText(this, ErrorText);
        UpdateClasses();
        UpdateAutomation();
    }

    /// <summary><c>render</c>'s host classes, and the reflected <c>cols</c> and <c>auto-grow</c> attributes.</summary>
    private void UpdateClasses()
    {
        LabelledTextField.SetClasses(PseudoClasses, LabelledTextField.Placement(LabelPlacement), hasValue: HasValue,
            hasFocus: _hasFocus,
            outline: Fill == TextareaFill.Outline, solid: Fill == TextareaFill.Solid, round: Shape == TextareaShape.Round,
            inItem: _item is not null);
        PseudoClasses.Set(":textarea-disabled", !IsEnabled);
        PseudoClasses.Set(":auto-grow", AutoGrow);
        PseudoClasses.Set(":cols", Cols is not null);
        PseudoClasses.Set(":label-text-wrapper-hidden", !HasLabel);

        // renderBottomContent: only with hint text or a counter.
        PseudoClasses.Set(":has-bottom", !string.IsNullOrEmpty(HelperText) || !string.IsNullOrEmpty(ShownErrorText) || (Counter && Maxlength is not null));
    }

    /// <summary>What <c>render</c> puts on the native textarea.</summary>
    private void UpdateNative()
    {
        if (_field.Native is not TextareaNativeInput native)
        {
            return;
        }

        native.IsReadOnly = Readonly;
        native.Rows = Rows;
        native.Cols = Cols;
        native.AutoGrow = AutoGrow;
        native.TextWrapping = Wrap == TextareaWrap.Off ? TextWrapping.NoWrap : TextWrapping.Wrap;

        TextInputOptions.SetMultiline(native, true);
        NativeTextField.Apply(native, Maxlength, Placeholder, NativeTextField.ContentType(Inputmode, null), Enterkeyhint, Autocapitalize);
    }

    /// <summary><c>renderCounter</c> and <c>getCounterText</c>.</summary>
    private void UpdateCounter() => CounterText = LabelledTextField.CounterText(Counter, Maxlength, CurrentValue, CounterFormatter);

    // ── The native textarea ──────────────────────────────────────────────────────────────────

    /// <summary><c>onInput</c>: the user edited the text.</summary>
    private void OnNativeEdited(string text)
    {
        // A <textarea>'s value keeps a line break as a line feed: a pasted CR LF or CR is one. The field's own text is fixed once
        // the text box has placed its caret, which is in the text's own terms until then.
        var normal = Normalise(text);
        if (normal != text && _field.Native is { } native)
        {
            _field.IsHeld = true;
            Dispatcher.UIThread.Post(() => NormaliseNative(native, text), DispatcherPriority.Send);
        }

        _field.UserEdit(normal, EmitInputChange);
    }

    /// <summary>A textarea's line breaks: CR LF and CR are each a line feed.</summary>
    private static string Normalise(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    private static void OnPasteRouteFinished(RoutedEventArgs e)
    {
        // Chromium counts a pasted line break as one against maxlength, where the text box would cut the pasted text to MaxLength
        // counting a CR LF as two, before OnNativeEdited makes it one: the text box is given the text with its line breaks as line
        // feeds instead. Taken over once the route is over, so not for a paste any handler on it has handled: the field's at
        // maxlength 0, or an app's anywhere from the text box out, through a popup to its window, as Chromium's paste event can
        // be cancelled.
        if (e.Handled || e.Source is not TextareaNativeInput native || native.TemplatedParent is not AvonicTextarea textarea
            || textarea._field.Native != native)
        {
            return;
        }

        e.Handled = true;
        textarea.PasteFromClipboard(native);
    }

    private async void PasteFromClipboard(TextBox native)
    {
        string? text;
        try
        {
            text = TopLevel.GetTopLevel(native)?.Clipboard is { } clipboard ? await clipboard.TryGetTextAsync() : null;
        }
        catch (Exception exception)
        {
            // A platform that can't read its clipboard now: nothing is pasted, and a warning is logged, as the input OTP does. The
            // text box's own paste logs only the exceptions it expects.
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(this, "[AvonicTextarea] The clipboard couldn't be read: {Error}",
                exception);
            return;
        }

        // What the text box's own paste does with it: put it in for the selection, cut to MaxLength, through its undo.
        if (!string.IsNullOrEmpty(text) && _field.Native == native)
        {
            native.SelectedText = Normalise(text);
        }
    }

    private void NormaliseNative(TextBox native, string text)
    {
        _field.IsHeld = false;
        if (native.Text != text)
        {
            _field.Sync();
            return;
        }

        var caret = Math.Clamp(native.CaretIndex, 0, text.Length);
        var removed = 0;
        for (var i = 0; i + 1 < caret; i++)
        {
            if (text[i] == '\r' && text[i + 1] == '\n')
            {
                removed++;
            }
        }

        // Where the text box put it, or at the end of a value an ionInput handler replaced, as Chromium leaves it.
        var replaced = CurrentValue != Normalise(text);
        _field.SetText(CurrentValue, replaced ? CurrentValue.Length : Math.Min(caret - removed, CurrentValue.Length));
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
        // The native change event, then onBlur, which finds the value already committed: one ionChange, if the value isn't what
        // it was at focus.
        _hasFocus = false;
        if (_focusedValue != Value)
        {
            EmitValueChange();
        }

        _didTextareaClearOnEdit = false;
        UpdateClasses();
        ReportException.Raise(this, new RoutedEventArgs(IonBlurEvent, this));
    }

    private void OnNativeKeyDown(KeyEventArgs e)
    {
        CheckClearOnEdit(e.Key);

        // maxlength="0": not a line break either, which the text box types from Enter with no text input.
        if (Maxlength == 0 && e.Key == Key.Enter)
        {
            e.Handled = true;
        }
    }

    /// <summary><c>checkClearOnEdit</c>, on key down, before the key is typed. <see cref="Key.None"/> is text with no key.</summary>
    private void CheckClearOnEdit(Key key)
    {
        if (!ClearOnEdit)
        {
            return;
        }

        var ignored = IgnoredKeys.Contains(key);
        if (!_didTextareaClearOnEdit && HasValue && !ignored)
        {
            _field.SetValueFromUser("");
            EmitInputChange();
        }

        if (!ignored)
        {
            _didTextareaClearOnEdit = true;
        }
    }

    /// <summary><c>emitValueChange</c>. Ionic's also sets the value at focus, which only the blur after it reads; here the blur raises it.</summary>
    private void EmitValueChange() => ReportException.Raise(this, new TextareaChangeEventArgs(IonChangeEvent, this, Value));

    /// <summary><c>emitInputChange</c>, through <c>debounceEvent</c> when <see cref="Debounce"/> is set.</summary>
    private void EmitInputChange()
    {
        var value = Value;
        _field.Debounced(Debounce, () => ReportException.Raise(this, new TextareaInputEventArgs(IonInputEvent, this, value)));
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

    ItemControlType IItemControl.ItemControlType => ItemControlType.Textarea;

    /// <summary>Ionic's item calls <c>setFocus()</c>, then <c>click()</c>, which does nothing more here.</summary>
    void IItemControl.OnItemTap() => SetFocus();

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <summary>The native textarea's <c>aria-labelledby</c>, <c>aria-describedby</c> and <c>aria-required</c>.</summary>
    private void UpdateAutomation()
    {
        if (_field.Native is { } native)
        {
            _label.UpdateAutomation(native, Label, LabelContent, HelperText, ShownErrorText, Required);
        }
    }
}
