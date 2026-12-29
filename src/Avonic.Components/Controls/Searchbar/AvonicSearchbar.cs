using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-searchbar</c>: a search field with a search icon, a clear button and, in md, a cancel button. The native
/// <c>&lt;input&gt;</c> is a <see cref="TextBox"/>, <c>PART_NativeInput</c>. The look is in the theme. See
/// <c>docs/components/ion-searchbar/README.md</c>.
/// </summary>
/// <remarks>
/// <see cref="Value"/> and the text box's <c>Text</c> are kept in step with a guard, so that only the user's edits raise
/// <see cref="IonInput"/>. The native <c>change</c> event, which comes on Enter or blur after the user's edit, is kept apart
/// from Ionic's own check on blur, as the two come in a different order around <see cref="IonBlur"/>.
/// </remarks>
[TemplatePart("PART_NativeInput", typeof(TextBox))]
[TemplatePart("PART_ClearButton", typeof(Control))]
[TemplatePart("PART_CancelButton", typeof(Control))]
[PseudoClasses(":has-value", ":has-focus", ":should-show-clear", ":should-show-cancel", ":searchbar-disabled")]
[PseudoClasses(":animated", ":no-animate", ":left-aligned")]
public class AvonicSearchbar : TemplatedControl, IItemControl
{
    /// <summary><c>onClearInput</c>'s <c>setTimeout</c> of <c>16 * 4</c>: four frames.</summary>
    internal static readonly TimeSpan ClearDelay = TimeSpan.FromMilliseconds(64);

    /// <summary><c>componentDidLoad</c>'s <c>setTimeout</c> before <c>noAnimate</c> turns off.</summary>
    internal static readonly TimeSpan NoAnimateTime = TimeSpan.FromMilliseconds(300);

    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>value</c>. Two-way by default, as the input sets it.</summary>
    public static readonly StyledProperty<string?> ValueProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string?>(nameof(Value), "", defaultBindingMode: BindingMode.TwoWay,
            enableDataValidation: true);

    /// <summary>Ionic <c>animated</c>. md has no rule on what it changes; see <c>:animated</c>.</summary>
    public static readonly StyledProperty<bool> AnimatedProperty =
        AvaloniaProperty.Register<AvonicSearchbar, bool>(nameof(Animated));

    /// <summary>Ionic <c>autocapitalize</c>.</summary>
    public static readonly StyledProperty<string> AutocapitalizeProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string>(nameof(Autocapitalize), "off");

    /// <summary>
    /// Ionic <c>autocorrect</c>: the soft keyboard's suggestions, off by default. A <c>boolean</c> since Ionic 9.0, which renders
    /// <c>autoCorrect: this.autocorrect ? 'on' : 'off'</c>.
    /// </summary>
    public static readonly StyledProperty<bool> AutocorrectProperty =
        AvaloniaProperty.Register<AvonicSearchbar, bool>(nameof(Autocorrect));

    /// <summary>
    /// Ionic <c>cancelButtonIcon</c>: an <see cref="AvonicIcon.Icon"/>, a name or a source. Unset, it's
    /// <see cref="AvonicConfig.BackButtonIcon"/> when the searchbar is made. Null is md's <c>arrow-back-sharp</c>, which Ionic
    /// gives as the icon's SVG, not its name, so it isn't mirrored in RTL; a name given here is, as an arrow's is.
    /// </summary>
    public static readonly StyledProperty<string?> CancelButtonIconProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string?>(nameof(CancelButtonIcon));

    /// <summary>Ionic <c>cancelButtonText</c>: in md, the cancel button's automation name.</summary>
    public static readonly StyledProperty<string?> CancelButtonTextProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string?>(nameof(CancelButtonText), "Cancel");

    /// <summary>Ionic <c>clearIcon</c>. Null is md's <c>close-sharp</c>.</summary>
    public static readonly StyledProperty<string?> ClearIconProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string?>(nameof(ClearIcon));

    /// <summary>Ionic <c>color</c>.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicSearchbar>();

    /// <summary>Ionic <c>debounce</c>, in milliseconds: how long <see cref="IonInput"/> waits after each edit.</summary>
    public static readonly StyledProperty<int?> DebounceProperty =
        AvaloniaProperty.Register<AvonicSearchbar, int?>(nameof(Debounce));

    /// <summary>Ionic <c>enterkeyhint</c>.</summary>
    public static readonly StyledProperty<SearchbarEnterkeyhint?> EnterkeyhintProperty =
        AvaloniaProperty.Register<AvonicSearchbar, SearchbarEnterkeyhint?>(nameof(Enterkeyhint));

    /// <summary>Ionic <c>inputmode</c>.</summary>
    public static readonly StyledProperty<SearchbarInputmode?> InputmodeProperty =
        AvaloniaProperty.Register<AvonicSearchbar, SearchbarInputmode?>(nameof(Inputmode));

    /// <summary>Ionic <c>maxlength</c>.</summary>
    public static readonly StyledProperty<int?> MaxlengthProperty =
        AvaloniaProperty.Register<AvonicSearchbar, int?>(nameof(Maxlength));

    /// <summary>Ionic <c>placeholder</c>.</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string?>(nameof(Placeholder), "Search");

    /// <summary>Ionic <c>searchIcon</c>. Null is md's <c>search-sharp</c>.</summary>
    public static readonly StyledProperty<string?> SearchIconProperty =
        AvaloniaProperty.Register<AvonicSearchbar, string?>(nameof(SearchIcon));

    /// <summary>Ionic <c>showCancelButton</c>.</summary>
    public static readonly StyledProperty<SearchbarShowCancelButton> ShowCancelButtonProperty =
        AvaloniaProperty.Register<AvonicSearchbar, SearchbarShowCancelButton>(nameof(ShowCancelButton), SearchbarShowCancelButton.Never);

    /// <summary>Ionic <c>showClearButton</c>.</summary>
    public static readonly StyledProperty<SearchbarShowClearButton> ShowClearButtonProperty =
        AvaloniaProperty.Register<AvonicSearchbar, SearchbarShowClearButton>(nameof(ShowClearButton));

    /// <summary>Ionic <c>type</c>.</summary>
    public static readonly StyledProperty<SearchbarType> TypeProperty =
        AvaloniaProperty.Register<AvonicSearchbar, SearchbarType>(nameof(Type), SearchbarType.Search);

    /// <summary>
    /// For the theme: the corners of a validation error's ring, an extension (#454), so that its outer edge is the box's. Avalonia
    /// rounds the middle of a border's line, so a ring with the box's own radius is rounder than the box, whose corners show past
    /// it. The values are the box's <see cref="CornerRadius"/> and the ring's <see cref="Thickness"/>; each corner is less by half
    /// of its two sides' mean, and never below 0.
    /// </summary>
    public static readonly IMultiValueConverter ErrorRadius = new FuncMultiValueConverter<object?, CornerRadius>(values =>
    {
        var parts = values.ToList();
        if (parts.ElementAtOrDefault(0) is not CornerRadius box)
        {
            return default;
        }

        var ring = parts.ElementAtOrDefault(1) is Thickness thickness ? thickness : default;
        static double Corner(double radius, double side, double other) => Math.Max(0, radius - (side + other) / 4);
        return new CornerRadius(
            Corner(box.TopLeft, ring.Left, ring.Top),
            Corner(box.TopRight, ring.Right, ring.Top),
            Corner(box.BottomRight, ring.Right, ring.Bottom),
            Corner(box.BottomLeft, ring.Left, ring.Bottom));
    });

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>ionInput</c>.</summary>
    public static readonly RoutedEvent<SearchbarInputEventArgs> IonInputEvent =
        RoutedEvent.Register<AvonicSearchbar, SearchbarInputEventArgs>(nameof(IonInput), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionChange</c>.</summary>
    public static readonly RoutedEvent<SearchbarChangeEventArgs> IonChangeEvent =
        RoutedEvent.Register<AvonicSearchbar, SearchbarChangeEventArgs>(nameof(IonChange), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionFocus</c>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonFocusEvent =
        RoutedEvent.Register<AvonicSearchbar, RoutedEventArgs>(nameof(IonFocus), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionBlur</c>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonBlurEvent =
        RoutedEvent.Register<AvonicSearchbar, RoutedEventArgs>(nameof(IonBlur), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionClear</c>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonClearEvent =
        RoutedEvent.Register<AvonicSearchbar, RoutedEventArgs>(nameof(IonClear), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionCancel</c>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonCancelEvent =
        RoutedEvent.Register<AvonicSearchbar, RoutedEventArgs>(nameof(IonCancel), RoutingStrategies.Bubble);

    private readonly NativeTextField _field;
    private Control? _clearButton;
    private Control? _cancelButton;
    private bool _focused;
    private string? _focusedValue;
    private bool _userEdited;
    private string _textAtLastChange = "";
    private bool _leftAligned = true;
    private bool _noAnimate = true;
    private bool _loaded;
    private IDisposable? _clearTimeout;
    private IDisposable? _loadTimeout;
    private IDisposable? _positionFrame;
    private IDisposable? _hint;
    private bool _updatingHint;

    static AvonicSearchbar()
    {
        ValidationErrors.Follow<AvonicSearchbar>(searchbar => searchbar.UpdateHint());

        // The host isn't a tab stop: the native input inside it is.
        FocusableProperty.OverrideDefaultValue<AvonicSearchbar>(false);

        // role="search"
        AutomationProperties.LandmarkTypeProperty.OverrideDefaultValue<AvonicSearchbar>(AutomationLandmarkType.Search);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicSearchbar"/> class.</summary>
    public AvonicSearchbar()
    {
        // Enter's change and Escape's clear are default actions, after the key's listeners, and not if one handled it, as
        // preventDefault() stops them. The text box itself handles neither. Unlike ion-input's, valueChanged doesn't wait for
        // an IME's composition: searchbar.js's doesn't check isComposing.
        _field = new NativeTextField(this, ValueProperty, MaxlengthProperty)
        {
            StaysOutOfView = true,
            Edited = OnUserEdit,
            Focused = OnNativeGotFocus,
            Blurred = OnNativeLostFocus,
            KeyDown = OnNativeKeyDown,
        };

        // The clear button's onPointerDown preventDefault, and the cancel button's onMouseDown and onTouchStart: on the way
        // down, before the press reaches either.
        AddHandler(PointerPressedEvent, OnPressedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);

        // cancelButtonIcon's default, config.get('backButtonIcon', arrowBackSharp), read once here as Ionic reads it. At style
        // priority, and before any style, so that an app's value, set or in a style, wins, as an attribute does in Ionic. A
        // setter in a ControlTheme that replaces the searchbar's doesn't: CSS can't set the prop at all.
        if (AvonicConfig.BackButtonIcon is { } backButtonIcon)
        {
            SetValue(CancelButtonIconProperty, backButtonIcon, Avalonia.Data.BindingPriority.Style);
        }
        UpdateClasses();
    }

    /// <summary>The value of the searchbar.</summary>
    /// <remarks>
    /// Two-way by default, as the input sets it.
    /// </remarks>
    public string? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>If <see langword="true"/>, enable searchbar animation.</summary>
    /// <remarks>
    /// Md has no rule on what it changes; see <c>:animated</c>.
    /// </remarks>
    public bool Animated
    {
        get => GetValue(AnimatedProperty);
        set => SetValue(AnimatedProperty, value);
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

    /// <summary>Set the input's autocorrect property.</summary>
    /// <remarks>
    /// The soft keyboard's suggestions (<see cref="TextInputOptions.ShowSuggestionsProperty"/>). A <c>boolean</c> since Ionic
    /// 9.0, which renders <c>autoCorrect: this.autocorrect ? 'on' : 'off'</c>.
    /// </remarks>
    public bool Autocorrect
    {
        get => GetValue(AutocorrectProperty);
        set => SetValue(AutocorrectProperty, value);
    }

    /// <summary>Set the cancel button icon. Only applies to <c>md</c> mode. Defaults to <c>arrow-back-sharp</c>.</summary>
    /// <remarks>
    /// Unset, it's <see cref="AvonicConfig.BackButtonIcon"/> when the searchbar is made. Null is md's <c>arrow-back-sharp</c>,
    /// which Ionic gives as the icon's SVG, not its name, so it isn't mirrored in RTL; a name given here is, as an arrow's is.
    /// </remarks>
    public string? CancelButtonIcon
    {
        get => GetValue(CancelButtonIconProperty);
        set => SetValue(CancelButtonIconProperty, value);
    }

    /// <summary>Set the cancel button text. Only applies to <c>ios</c> mode.</summary>
    /// <remarks>
    /// Avonic is md only, where the cancel button is an icon: this is its automation name.
    /// </remarks>
    public string? CancelButtonText
    {
        get => GetValue(CancelButtonTextProperty);
        set => SetValue(CancelButtonTextProperty, value);
    }

    /// <summary>Set the clear icon. Defaults to <c>close-sharp</c>.</summary>
    /// <remarks>
    /// An <see cref="AvonicIcon.Icon"/>. Ionic's <c>ios</c> default, <c>close-circle</c>, isn't in Avonic, which is md only.
    /// </remarks>
    public string? ClearIcon
    {
        get => GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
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
    /// Set the amount of time, in milliseconds, to wait to trigger the <see cref="IonInput"/> event after each keystroke.
    /// </summary>
    public int? Debounce
    {
        get => GetValue(DebounceProperty);
        set => SetValue(DebounceProperty, value);
    }

    /// <summary>
    /// A hint to the soft keyboard for which enter key to display. Possible values: <see cref="SearchbarEnterkeyhint.Enter"/>,
    /// <see cref="SearchbarEnterkeyhint.Done"/>, <see cref="SearchbarEnterkeyhint.Go"/>,
    /// <see cref="SearchbarEnterkeyhint.Next"/>, <see cref="SearchbarEnterkeyhint.Previous"/>,
    /// <see cref="SearchbarEnterkeyhint.Search"/>, and <see cref="SearchbarEnterkeyhint.Send"/>.
    /// </summary>
    /// <remarks>
    /// The native text box's <see cref="TextInputOptions.ReturnKeyTypeProperty"/>. Null is the platform's.
    /// </remarks>
    public SearchbarEnterkeyhint? Enterkeyhint
    {
        get => GetValue(EnterkeyhintProperty);
        set => SetValue(EnterkeyhintProperty, value);
    }

    /// <summary>
    /// A hint to the soft keyboard for which keyboard to display. Possible values: <see cref="SearchbarInputmode.Text"/>,
    /// <see cref="SearchbarInputmode.Tel"/>, <see cref="SearchbarInputmode.Url"/>, <see cref="SearchbarInputmode.Email"/>,
    /// <see cref="SearchbarInputmode.Numeric"/>, <see cref="SearchbarInputmode.Decimal"/>, and
    /// <see cref="SearchbarInputmode.Search"/>.
    /// </summary>
    /// <remarks>
    /// The native text box's <see cref="TextInputOptions.ContentTypeProperty"/>, beating <see cref="Type"/>'s; null leaves it to
    /// the type. Avonic has no <c>"none"</c>: Avalonia can't keep the keyboard away from a focused text box.
    /// </remarks>
    public SearchbarInputmode? Inputmode
    {
        get => GetValue(InputmodeProperty);
        set => SetValue(InputmodeProperty, value);
    }

    /// <summary>This attribute specifies the maximum number of characters that the user can enter.</summary>
    public int? Maxlength
    {
        get => GetValue(MaxlengthProperty);
        set => SetValue(MaxlengthProperty, value);
    }

    /// <summary>Set the input's placeholder.</summary>
    /// <remarks>
    /// Plain text: where Ionic's can hold HTML, Avonic shows the string as it is, so nothing needs escaping.
    /// </remarks>
    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <summary>The icon to use as the search icon. Defaults to <c>search-sharp</c>.</summary>
    /// <remarks>
    /// An <see cref="AvonicIcon.Icon"/>. Ionic's <c>ios</c> default, <c>search-outline</c>, isn't in Avonic, which is md only.
    /// </remarks>
    public string? SearchIcon
    {
        get => GetValue(SearchIconProperty);
        set => SetValue(SearchIconProperty, value);
    }

    /// <summary>
    /// Sets the behavior for the cancel button. Defaults to <see cref="SearchbarShowCancelButton.Never"/>. Setting to
    /// <see cref="SearchbarShowCancelButton.Focus"/> shows the cancel button on focus. Setting to
    /// <see cref="SearchbarShowCancelButton.Never"/> hides the cancel button. Setting to
    /// <see cref="SearchbarShowCancelButton.Always"/> shows the cancel button regardless of focus state.
    /// </summary>
    public SearchbarShowCancelButton ShowCancelButton
    {
        get => GetValue(ShowCancelButtonProperty);
        set => SetValue(ShowCancelButtonProperty, value);
    }

    /// <summary>
    /// Sets the behavior for the clear button. Defaults to <see cref="SearchbarShowClearButton.Focus"/>. Setting to
    /// <see cref="SearchbarShowClearButton.Focus"/> shows the clear button on focus if the input is not empty. Setting to
    /// <see cref="SearchbarShowClearButton.Never"/> hides the clear button. Setting to
    /// <see cref="SearchbarShowClearButton.Always"/> shows the clear button regardless of focus state, but only if the input is
    /// not empty.
    /// </summary>
    /// <remarks>
    /// The default is <see cref="SearchbarShowClearButton.Always"/>, as in Ionic's code, whose docs say focus.
    /// </remarks>
    public SearchbarShowClearButton ShowClearButton
    {
        get => GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    /// <summary>Set the type of the input.</summary>
    public SearchbarType Type
    {
        get => GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>Emitted when the <see cref="Value"/> of the <see cref="AvonicSearchbar"/> element has changed.</summary>
    public event EventHandler<SearchbarInputEventArgs>? IonInput
    {
        add => AddHandler(IonInputEvent, value);
        remove => RemoveHandler(IonInputEvent, value);
    }

    /// <summary>
    /// <para>
    /// The <see cref="IonChange"/> event is fired for <see cref="AvonicSearchbar"/> elements when the user modifies the
    /// element's value. Unlike the <see cref="IonInput"/> event, the <see cref="IonChange"/> event is not necessarily fired for
    /// each alteration to an element's value.
    /// </para>
    /// <para>
    /// The <see cref="IonChange"/> event is fired when the value has been committed by the user. This can happen when the
    /// element loses focus or when the "Enter" key is pressed. <see cref="IonChange"/> can also fire when clicking the clear or
    /// cancel buttons.
    /// </para>
    /// <para>
    /// This event will not emit when programmatically setting the <see cref="Value"/> property.
    /// </para>
    /// </summary>
    public event EventHandler<SearchbarChangeEventArgs>? IonChange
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

    /// <summary>Emitted when the clear input button is clicked.</summary>
    public event EventHandler<RoutedEventArgs>? IonClear
    {
        add => AddHandler(IonClearEvent, value);
        remove => RemoveHandler(IonClearEvent, value);
    }

    /// <summary>Emitted when the cancel button is clicked.</summary>
    public event EventHandler<RoutedEventArgs>? IonCancel
    {
        add => AddHandler(IonCancelEvent, value);
        remove => RemoveHandler(IonCancelEvent, value);
    }

    // ── Methods ──────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>setFocus()</c>: focuses the native input.</summary>
    public void SetFocus() => GetInputElement()?.Focus();

    /// <summary>
    /// Ionic <c>getInputElement()</c>: the native input, a <see cref="TextBox"/>. Ionic waits for the component to load; this
    /// applies the template if it hasn't been. Null before it can be, or if the template has no <c>PART_NativeInput</c>.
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

    /// <summary><c>shouldShowCancelButton</c>.</summary>
    private bool ShouldShowCancel =>
        ShowCancelButton != SearchbarShowCancelButton.Never && (ShowCancelButton != SearchbarShowCancelButton.Focus || _focused);

    /// <summary><c>shouldShowClearButton</c>.</summary>
    private bool ShouldShowClear =>
        ShowClearButton != SearchbarShowClearButton.Never && (ShowClearButton != SearchbarShowClearButton.Focus || _focused);

    // ── Lifecycle ────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_field.Native is { } last)
        {
            last.PropertyChanged -= OnNativePropertyChanged;
        }

        _field.Attach(e.NameScope.Find<TextBox>("PART_NativeInput"));
        _clearButton = e.NameScope.Find<Control>("PART_ClearButton");
        _cancelButton = e.NameScope.Find<Control>("PART_CancelButton");

        if (_field.Native is not null)
        {
            UpdateNative();
            _field.Native.PropertyChanged += OnNativePropertyChanged;
            _field.Sync();
        }

        if (_clearButton is not null)
        {
            // A native <button>: a click on release, Enter and Space. onClick: onClearInput(true).
            _ = new NativeButton(_clearButton, _ => OnClearInput(shouldFocus: true, then: null), () => true, static () => { });
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // connectedCallback: emitStyle, which an item or a toolbar takes as a class.
        IonStyle.Emit(this, new Dictionary<string, bool> { ["searchbar"] = true });
        UpdateClasses();
    }

    /// <inheritdoc/>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // componentDidLoad, once: positionElements, and noAnimate off after 300 ms.
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        PositionElements();
        _loadTimeout = AvonicConfig.Schedule(() =>
        {
            _loadTimeout = null;
            _noAnimate = false;
            UpdateClasses();
        }, NoAnimateTime);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // disconnectedCallback: the timeouts are cleared. A pending clear never happens, and a cancel waiting on it never ends.
        // A requested frame isn't, so positionElements still runs.
        _loadTimeout?.Dispose();
        _loadTimeout = null;
        _clearTimeout?.Dispose();
        _clearTimeout = null;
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
            UpdateClasses();
        }
        else if (change.Property == TypeProperty || change.Property == MaxlengthProperty || change.Property == PlaceholderProperty
                 || change.Property == AutocapitalizeProperty || change.Property == AutocorrectProperty
                 || change.Property == EnterkeyhintProperty || change.Property == InputmodeProperty)
        {
            UpdateNative();
        }
        else if (change.Property == DebounceProperty)
        {
            _field.ForgetDebounce();
        }
        else if (change.Property == ShowCancelButtonProperty)
        {
            // showCancelButtonChanged: positionElements on the next frame.
            UpdateClasses();
            _positionFrame?.Dispose();
            _positionFrame = AvonicConfig.RequestFrame(this, () =>
            {
                _positionFrame = null;
                PositionElements();
            });
        }
        else if (change.Property == ShowClearButtonProperty || change.Property == AnimatedProperty
                 || change.Property == IsEnabledProperty)
        {
            UpdateClasses();
        }
    }

    /// <summary><c>render</c>'s host classes.</summary>
    private void UpdateClasses()
    {
        var animated = Animated && AvonicConfig.Animated;
        PseudoClasses.Set(":animated", animated);
        PseudoClasses.Set(":no-animate", animated && _noAnimate);
        PseudoClasses.Set(":has-value", CurrentValue.Length > 0);
        PseudoClasses.Set(":left-aligned", _leftAligned);
        PseudoClasses.Set(":has-focus", _focused);
        PseudoClasses.Set(":should-show-clear", ShouldShowClear);
        PseudoClasses.Set(":should-show-cancel", ShouldShowCancel);
        PseudoClasses.Set(":searchbar-disabled", !IsEnabled);
    }

    /// <summary><c>positionElements</c>: in md, only <c>shouldAlignLeft</c>, which the next render shows.</summary>
    private void PositionElements()
    {
        _leftAligned = !Animated || CurrentValue.Trim().Length > 0 || _focused;
        UpdateClasses();
    }

    /// <summary>What <c>render</c> puts on the native input.</summary>
    private void UpdateNative()
    {
        if (_field.Native is not { } native)
        {
            return;
        }

        var password = Type == SearchbarType.Password;
        native.PasswordChar = password ? NativeTextField.PasswordMask : default;

        // autocapitalize === 'default' is no attribute, which is off.
        NativeTextField.Apply(native, Maxlength, Placeholder, NativeTextField.ContentType(Inputmode, Type), Enterkeyhint, Autocapitalize);
        TextInputOptions.SetIsSensitive(native, password);
        TextInputOptions.SetShowSuggestions(native, Autocorrect);
        UpdateHint();
    }

    /// <summary>
    /// A validation error's text, an extension (#379), as Ionic's searchbar has no error text: the native input's help text, as a
    /// screen reader focuses that. An app's own, from a style say, is left as it is, and when that goes the error's takes its place.
    /// A password's failed conversion gives none, as its text quotes the password.
    /// </summary>
    private void UpdateHint()
    {
        if (_field.Native is not { } native)
        {
            return;
        }

        var old = AutomationProperties.GetHelpText(native);
        _updatingHint = true;
        _hint?.Dispose();
        _hint = null;
        if (string.IsNullOrEmpty(AutomationProperties.GetHelpText(native))
            && ValidationErrors.ShownText(this, null, masked: Type == SearchbarType.Password) is { Length: > 0 } text)
        {
            _hint = native.SetValue(AutomationProperties.HelpTextProperty, text, BindingPriority.Style);
        }

        _updatingHint = false;

        // Avalonia's peer doesn't raise it.
        var now = AutomationProperties.GetHelpText(native);
        if (now != old)
        {
            ControlAutomationPeer.FromElement(native)?.RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, old, now);
        }
    }

    private void OnNativePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == AutomationProperties.HelpTextProperty && !_updatingHint && string.IsNullOrEmpty(e.GetNewValue<string?>()))
        {
            UpdateHint();
        }
    }

    // ── The native input ─────────────────────────────────────────────────────────────────────

    /// <summary><c>onInput</c>: the user edited the text, which the native change event follows.</summary>
    private void OnUserEdit(string text)
    {
        _userEdited = true;
        _field.UserEdit(text, EmitInputChange);
    }

    private void OnNativeKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            // The native change event, which Enter raises after the user's edit.
            NativeChange();
        }
        else if (e.Key == Key.Escape && Type == SearchbarType.Search && CurrentValue.Length > 0 && _field.Native is { IsReadOnly: false })
        {
            // Chromium's search field: Escape clears it, as an edit. The key goes on, as it does in the page.
            OnUserEdit("");
        }
    }

    private void OnNativeGotFocus()
    {
        // The native input's own record for its change event.
        _userEdited = false;
        _textAtLastChange = CurrentValue;

        // onFocus
        _focused = true;
        _focusedValue = Value;
        ReportException.Raise(this, new RoutedEventArgs(IonFocusEvent, this));
        PositionElements();
    }

    private void OnNativeLostFocus()
    {
        // Chromium raises the native change before blur.
        NativeChange();

        // onBlur: ionBlur, then ionChange if the value isn't what it was at focus, or at the last change.
        _focused = false;
        ReportException.Raise(this, new RoutedEventArgs(IonBlurEvent, this));
        PositionElements();
        if (_focusedValue != Value)
        {
            EmitValueChange();
        }

        _focusedValue = null;
    }

    /// <summary>
    /// The native <c>change</c> event, then <c>onChange</c>: on Enter or blur, once the user has edited, if the text isn't what
    /// it was at focus or at the last change. Measured: a value set in code with no edit raises none, and an edit undone none.
    /// </summary>
    private void NativeChange()
    {
        if (!_userEdited || CurrentValue == _textAtLastChange)
        {
            return;
        }

        _userEdited = false;
        _textAtLastChange = CurrentValue;
        EmitValueChange();
    }

    /// <summary><c>emitValueChange</c>.</summary>
    private void EmitValueChange()
    {
        var value = Value;
        _focusedValue = value;
        ReportException.Raise(this, new SearchbarChangeEventArgs(IonChangeEvent, this, value));
    }

    /// <summary><c>emitInputChange</c>, through <c>debounceEvent</c> when <see cref="Debounce"/> is set.</summary>
    private void EmitInputChange()
    {
        var value = Value;
        _field.Debounced(Debounce, () => ReportException.Raise(this, new SearchbarInputEventArgs(IonInputEvent, this, value)));
    }

    // ── The buttons ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>onClearInput</c>: <c>ionClear</c> at once, then, four frames later, the value cleared with an <c>ionInput</c>, and the
    /// input focused if <paramref name="shouldFocus"/>. A second call restarts the wait. <paramref name="then"/> is the promise's
    /// continuation, which a detach drops with the timeout.
    /// </summary>
    private void OnClearInput(bool shouldFocus, Action? then)
    {
        _clearTimeout?.Dispose();
        _clearTimeout = null;
        ReportException.Raise(this, new RoutedEventArgs(IonClearEvent, this));

        _clearTimeout = AvonicConfig.Schedule(() =>
        {
            _clearTimeout = null;
            var value = CurrentValue;
            if (value != "")
            {
                SetCurrentValue(ValueProperty, "");
                EmitInputChange();
                if (shouldFocus && !_focused)
                {
                    SetFocus();
                    _focusedValue = value;
                }
            }

            then?.Invoke();
        }, ClearDelay);
    }

    /// <summary><c>onCancelSearchbar</c>, on a press of the cancel button.</summary>
    private void OnCancelSearchbar()
    {
        ReportException.Raise(this, new RoutedEventArgs(IonCancelEvent, this));

        // The values before the input is cleared.
        var value = CurrentValue;
        var focused = _focused;
        OnClearInput(shouldFocus: false, then: () =>
        {
            if (value != "" && !focused)
            {
                EmitValueChange();
            }

            // nativeInput.blur()
            if (_field.Native is { IsFocused: true } && TopLevel.GetTopLevel(this)?.FocusManager is { } focusManager)
            {
                focusManager.Focus(null);
            }
        });
    }

    private void OnPressedTunnel(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not Visual source)
        {
            return;
        }

        if (_clearButton is not null && (source == _clearButton || _clearButton.IsVisualAncestorOf(source)))
        {
            // onPointerDown: preventDefault, so the field keeps focus, or doesn't take it.
            KeepFocus.During(e);
        }
        else if (!e.Handled && _cancelButton is not null && (source == _cancelButton || _cancelButton.IsVisualAncestorOf(source)))
        {
            // onMouseDown, onTouchStart: preventDefault and stopPropagation, then cancel. Any button, as mousedown is. A handled
            // press moves no focus, which is preventDefault's part. Not if an ancestor stopped the press on its way down.
            e.Handled = true;
            OnCancelSearchbar();
        }
    }

    // ── Item ─────────────────────────────────────────────────────────────────────────────────

    ItemControlType IItemControl.ItemControlType => ItemControlType.Searchbar;

    /// <summary>Never called: Ionic's <c>getFirstInteractive</c> doesn't look for a searchbar.</summary>
    void IItemControl.OnItemTap()
    {
    }

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <summary><c>role="search"</c>: a landmark around the input and its buttons, where a control's default peer is none.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new SearchbarAutomationPeer(this);

    private sealed class SearchbarAutomationPeer(AvonicSearchbar owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

        /// <summary>Without the validation errors, whose text the native input has: Avalonia's default is the raw ones.</summary>
        protected override string? GetHelpTextCore() => ValidationErrors.HelpText(owner, base.GetHelpTextCore(), hint: null);

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }
}
