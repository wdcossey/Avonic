using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// What <see cref="AvonicInput"/> and <see cref="AvonicTextarea"/> share around their <see cref="NativeTextField"/>: the
/// <c>&lt;label for&gt;</c> around the field, its accessible name and hint, the app's <c>ion-touched</c> and <c>ion-invalid</c>,
/// <c>autofocus</c>, the counter, and the host classes for the label, the fill and the shape. <c>input.js</c> and
/// <c>textarea.js</c> do these the same way.
/// </summary>
internal sealed class LabelledTextField
{
    /// <summary>The style class an app sets once the user has been in the field.</summary>
    public const string TouchedClass = "ion-touched";

    /// <summary>The style class an app sets when the value is invalid.</summary>
    public const string InvalidClass = "ion-invalid";

    /// <summary>The style class an app sets when the value is valid.</summary>
    public const string ValidClass = "ion-valid";

    private readonly TemplatedControl _host;
    private readonly NativeTextField _field;
    private readonly Action _setFocus;
    private readonly Action _updateAutomation;
    private Control? _wrapper;
    private ContentPresenter? _labelContent;
    private TextBox? _lateNative;
    private NativeFieldAutomation? _lateAutomation;
    private bool _autofocused;

    /// <param name="host">The input or the textarea.</param>
    /// <param name="field">Its native field.</param>
    /// <param name="setFocus">Its <c>setFocus()</c>.</param>
    /// <param name="updateAutomation">Its own <c>aria-*</c> on the native field, which calls <see cref="UpdateAutomation"/>.</param>
    public LabelledTextField(TemplatedControl host, NativeTextField field, Action setFocus, Action updateAutomation)
    {
        _host = host;
        _field = field;
        _setFocus = setFocus;
        _updateAutomation = updateAutomation;
    }

    /// <summary>Follows the app's classes: call it after the host's <see cref="NativeButton"/> for the label is made.</summary>
    public void FollowClasses() => _host.Classes.CollectionChanged += OnClassesChanged;

    /// <summary>
    /// <c>checkInvalidState</c>: the app has marked it both touched and invalid. Or, an extension, it has validation errors, which
    /// the themes read as <c>:error</c>.
    /// </summary>
    public bool IsInvalid =>
        (_host.Classes.Contains(TouchedClass) && _host.Classes.Contains(InvalidClass)) || DataValidationErrors.GetHasErrors(_host);

    /// <summary>Whether a change of <paramref name="property"/> can change <see cref="IsInvalid"/> or <see cref="ShownErrorText"/>.</summary>
    public static bool IsErrorsProperty(AvaloniaProperty property) =>
        property == DataValidationErrors.ErrorsProperty || property == DataValidationErrors.HasErrorsProperty;

    /// <summary>
    /// The error text to show while <see cref="IsInvalid"/>: the app's, or where it has none, the first validation error's that has
    /// one. An exception's is its message, as its <c>ToString()</c> has the stack.
    /// </summary>
    /// <param name="errorText">The app's <c>errorText</c>.</param>
    /// <param name="masked">The field hides what's typed: a failed conversion has no text of its own then, as Avalonia's quotes what
    /// was typed.</param>
    public string? ShownErrorText(string? errorText, bool masked)
    {
        if (!string.IsNullOrEmpty(errorText) || !DataValidationErrors.GetHasErrors(_host))
        {
            return errorText;
        }

        return DataValidationErrors.GetErrors(_host)?
            .Where(error => !masked || error is not InvalidCastException)
            .Select(error => error is Exception exception ? exception.Message : error.ToString())
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));
    }

    /// <summary>
    /// Follows the template's wrapper, the <c>&lt;label&gt;</c>, and the presenter of the <c>label</c> slot. Call it after the
    /// <see cref="NativeTextField"/>'s own <c>Attach</c>: a field of the last template that this bound is let go.
    /// </summary>
    public void Attach(Control? wrapper, ContentPresenter? labelContent)
    {
        ReleaseLateUnless(_field.Native);
        _wrapper = wrapper;
        if (_labelContent is not null)
        {
            _labelContent.PropertyChanged -= OnLabelContentPropertyChanged;
        }

        _labelContent = labelContent;
        if (_labelContent is not null)
        {
            // A templated label's element is made after the template's applied: name the field again then.
            _labelContent.PropertyChanged += OnLabelContentPropertyChanged;
        }
    }

    /// <summary>
    /// The <c>&lt;label for&gt;</c>'s activation: a click in the wrapper that isn't on the native field focuses it. A slotted
    /// button's click, or the input's clear button's, is its own, as <see cref="NativeButton"/> arranges. The bottom text is
    /// outside the label.
    /// </summary>
    public void OnLabelClick(object? source)
    {
        if (source is not Visual visual || _wrapper is null || (visual != _wrapper && !_wrapper.IsVisualAncestorOf(visual)))
        {
            return;
        }

        // A label does nothing when the click is on interactive content inside it, other than its own control.
        var native = _field.Native;
        for (var at = visual; at is not null && at != _wrapper && at != _host; at = at.GetVisualParent())
        {
            if (at is InputElement { Focusable: true } element && element != native && !(native?.IsVisualAncestorOf(element) ?? false))
            {
                return;
            }
        }

        _setFocus();
    }

    /// <summary>
    /// <c>autoFocus</c> on the native field: Chromium focuses it once, when it's first in the document, unless something else
    /// already has focus. Not again when it's loaded again.
    /// </summary>
    public void OnLoaded(bool autofocus)
    {
        if (autofocus && !_autofocused)
        {
            _autofocused = true;
            if (TopLevel.GetTopLevel(_host)?.FocusManager?.GetFocusedElement() is null)
            {
                _setFocus();
            }
        }
    }

    /// <summary>
    /// The native field's <c>aria-labelledby</c>: the label, or the slotted label's text, unless the host has an
    /// <c>aria-label</c>, which <c>inheritAriaAttributes</c> moves to the field. <c>aria-describedby</c>: <c>getHintTextID</c>.
    /// <c>aria-required</c>: <c>required</c> on the native field, to a screen reader; form validation isn't here. All at style
    /// priority, through <see cref="NativeFieldAutomation"/>, so that an app's style for the field wins.
    /// </summary>
    public void UpdateAutomation(TextBox native, string? label, object? labelContent, string? helperText, string? errorText,
        bool required)
    {
        var automation = AutomationOf(native);
        var name = AutomationProperties.GetName(_host);
        if (string.IsNullOrEmpty(name))
        {
            name = label ?? labelContent switch
            {
                Control control => AccessibleText.Of(control),
                string text => text,
                _ => _labelContent?.Child is { } child ? AccessibleText.Of(child) : null,
            };
        }

        automation.Name.SetWhen(name is not null, name);

        var hint = IsInvalid && !string.IsNullOrEmpty(errorText) ? errorText
            : !string.IsNullOrEmpty(helperText) ? helperText
            : null;
        automation.HelpText.SetWhen(hint is not null, hint);
        automation.IsRequiredForForm.Set(required);
    }

    /// <summary>
    /// The field's own <see cref="NativeFieldAutomation"/>, bound before its styles. A plain <see cref="TextBox"/> in an app's
    /// own template has none: it's bound now, after its styles, which then lose to it, and let go when a new template comes.
    /// </summary>
    private NativeFieldAutomation AutomationOf(TextBox native)
    {
        ReleaseLateUnless(native);
        if (native is INativeFieldAutomation field)
        {
            return field.Automation;
        }

        _lateNative = native;
        return _lateAutomation ??= new NativeFieldAutomation(native);
    }

    /// <summary>Lets go of a plain field bound late, unless it's <paramref name="native"/>.</summary>
    private void ReleaseLateUnless(TextBox? native)
    {
        if (_lateNative is not null && _lateNative != native)
        {
            _lateAutomation?.Dispose();
            _lateAutomation = null;
            _lateNative = null;
        }
    }

    /// <summary>
    /// <c>:host-context(ion-item)[slot=start]</c> and <c>[slot=end]</c>, which <c>input.md.css</c> and <c>textarea.md.css</c> both
    /// make <c>width: auto</c>: the host is in an item's start or end slot.
    /// </summary>
    public static bool InItemStartOrEndSlot(Control host, AvonicItem? item) =>
        item is not null && (host.Parent as StyledElement)?.Name is "PART_Start" or "PART_End";

    /// <summary><c>renderCounter</c> and <c>getCounterText</c>: null when there's no counter.</summary>
    public static string? CounterText(bool counter, int? maxlength, string value, Func<int, int, string>? formatter)
    {
        if (!counter || maxlength is not { } max)
        {
            return null;
        }

        var length = value.Length;
        var fallback = $"{length} / {max}";
        if (formatter is null)
        {
            return fallback;
        }

        try
        {
            return formatter(length, max);
        }
        catch (Exception)
        {
            // printIonError, then the default text.
            return fallback;
        }
    }

    /// <summary>
    /// <c>render</c>'s host classes that the input and the textarea share, in the order both set them, up to <c>:in-item</c>.
    /// The label floats when stacked, or floating with a value or focus. Since Ionic 9, no longer for anything in a slot
    /// (<c>hasStartEndSlots</c> is gone).
    /// </summary>
    public static void SetClasses(IPseudoClasses classes, InputLabelPlacement placement, bool hasValue, bool hasFocus,
        bool outline, bool solid, bool round, bool inItem)
    {
        classes.Set(":has-value", hasValue);
        classes.Set(":has-focus", hasFocus);
        classes.Set(":label-floating",
            placement == InputLabelPlacement.Stacked
            || (placement == InputLabelPlacement.Floating && (hasValue || hasFocus)));

        classes.Set(":fill-outline", outline);
        classes.Set(":fill-solid", solid);
        classes.Set(":shape-round", round);
        classes.Set(":label-placement-start", placement == InputLabelPlacement.Start);
        classes.Set(":label-placement-end", placement == InputLabelPlacement.End);
        classes.Set(":label-placement-fixed", placement == InputLabelPlacement.Fixed);
        classes.Set(":label-placement-floating", placement == InputLabelPlacement.Floating);
        classes.Set(":label-placement-stacked", placement == InputLabelPlacement.Stacked);
        classes.Set(":in-item", inItem);
    }

    /// <summary>The textarea's placement as the input's, which <see cref="InputWrapperPanel"/> takes: the same five.</summary>
    public static InputLabelPlacement Placement(TextareaLabelPlacement placement) => placement switch
    {
        TextareaLabelPlacement.End => InputLabelPlacement.End,
        TextareaLabelPlacement.Fixed => InputLabelPlacement.Fixed,
        TextareaLabelPlacement.Floating => InputLabelPlacement.Floating,
        TextareaLabelPlacement.Stacked => InputLabelPlacement.Stacked,
        _ => InputLabelPlacement.Start,
    };

    private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // The MutationObserver on class: a new aria-describedby. Only the two classes checkInvalidState reads, as the list
        // also holds every pseudoclass.
        if (Mentions(e.NewItems) || Mentions(e.OldItems) || e.Action == NotifyCollectionChangedAction.Reset)
        {
            _updateAutomation();
        }
    }

    private static bool Mentions(System.Collections.IList? classes) =>
        classes?.OfType<string>().Any(name => name is TouchedClass or InvalidClass) == true;

    private void OnLabelContentPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty)
        {
            _updateAutomation();
        }
    }
}
