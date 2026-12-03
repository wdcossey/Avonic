namespace Avonic.Components.Controls;

/// <summary>
/// Ionic's <c>AlertInput</c>'s <c>type</c>: <c>TextFieldTypes</c>, <c>textarea</c>, <c>radio</c> and <c>checkbox</c>. An alert's
/// inputs are all text fields (any of the first, and <see cref="Textarea"/>), all radios, or all checkboxes.
/// </summary>
public enum AlertInputType
{
    /// <summary>Ionic's <c>"text"</c>: a text field.</summary>
    Text,

    /// <summary>Ionic's <c>"date"</c>: a plain text field, as Avalonia's <c>TextBox</c> has no date picker.</summary>
    Date,

    /// <summary>Ionic's <c>"email"</c>: a text field with the email keyboard.</summary>
    Email,

    /// <summary>Ionic's <c>"number"</c>: a text field with the number keyboard.</summary>
    Number,

    /// <summary>Ionic's <c>"password"</c>: a text field that masks what's typed.</summary>
    Password,

    /// <summary>Ionic's <c>"search"</c>: a text field with the search keyboard.</summary>
    Search,

    /// <summary>Ionic's <c>"tel"</c>: a text field with the digits keyboard.</summary>
    Tel,

    /// <summary>Ionic's <c>"url"</c>: a text field with the URL keyboard.</summary>
    Url,

    /// <summary>Ionic's <c>"time"</c>: a plain text field, as Avalonia's <c>TextBox</c> has no time picker.</summary>
    Time,

    /// <summary>Ionic's <c>"week"</c>: a plain text field, as Avalonia's <c>TextBox</c> has no week picker.</summary>
    Week,

    /// <summary>Ionic's <c>"month"</c>: a plain text field, as Avalonia's <c>TextBox</c> has no month picker.</summary>
    Month,

    /// <summary>Ionic's <c>"datetime-local"</c>: a plain text field, as Avalonia's <c>TextBox</c> has no date-time picker.</summary>
    DatetimeLocal,

    /// <summary>Ionic's <c>"textarea"</c>: a text field of several lines, two rows high.</summary>
    Textarea,

    /// <summary>Ionic's <c>"radio"</c>: a radio button; one of an alert's radios is checked.</summary>
    Radio,

    /// <summary>Ionic's <c>"checkbox"</c>: a checkbox.</summary>
    Checkbox,
}

/// <summary>
/// Ionic's <c>AlertInput</c>: an input of an <see cref="AvonicAlert"/>, plain data, as Ionic's is. The alert works on a copy, as
/// Ionic's <c>processedInputs</c> are, so an app's object isn't changed; a <see cref="Handler"/> is given the copy.
/// </summary>
public sealed class AlertInput
{
    /// <summary>Ionic <c>type</c>; null is <see cref="AlertInputType.Text"/>.</summary>
    public AlertInputType? Type { get; set; }

    /// <summary>Ionic <c>name</c>: a text field's key in the values; its index when null.</summary>
    public string? Name { get; set; }

    /// <summary>Ionic <c>placeholder</c>.</summary>
    public string? Placeholder { get; set; }

    /// <summary>Ionic <c>value</c>: a radio's or checkbox's value, or a text field's text, which an edit replaces.</summary>
    public object? Value { get; set; }

    /// <summary>Ionic <c>label</c>: a radio's or checkbox's text.</summary>
    public string? Label { get; set; }

    /// <summary>Ionic <c>checked</c>.</summary>
    public bool Checked { get; set; }

    /// <summary>Ionic <c>disabled</c>.</summary>
    public bool Disabled { get; set; }

    /// <summary>Ionic <c>id</c>: the control's <c>AutomationId</c>; <c>alert-input-&lt;overlay index&gt;-&lt;index&gt;</c> when null.</summary>
    public string? Id { get; set; }

    /// <summary>Ionic <c>handler</c>: called with the alert's copy after a radio or checkbox is clicked.</summary>
    public Action<AlertInput>? Handler { get; set; }

    /// <summary>Ionic <c>cssClass</c>: style classes on the input's control, space-separated.</summary>
    public string? CssClass { get; set; }

    /// <summary>
    /// Ionic <c>attributes</c>, spread on a text field: <c>disabled</c>, <c>class</c>, <c>maxlength</c>, <c>readonly</c>,
    /// <c>aria-label</c>, <c>inputmode</c>, <c>autocapitalize</c> and <c>id</c> (which replaces <see cref="Id"/>, as the spread
    /// comes after it) map; others have nothing to do in Avalonia, and are ignored.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Attributes { get; set; }

    internal AlertInput Copy() => (AlertInput)MemberwiseClone();
}
