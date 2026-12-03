namespace Avonic.Components.Controls;

/// <summary>
/// What a control is, for <see cref="AvonicItem"/>. Ionic's item finds these by tag name, and keeps its
/// lists of which tags do what. These are those tags.
/// </summary>
public enum ItemControlType
{
    /// <summary><c>ion-button</c>: an <see cref="AvonicButton"/>, or Avalonia's <see cref="Avalonia.Controls.Button"/>.</summary>
    Button,

    /// <summary><c>ion-checkbox</c>: an <see cref="AvonicCheckbox"/>.</summary>
    Checkbox,

    /// <summary><c>ion-datetime</c>: an <see cref="AvonicDatetime"/>.</summary>
    Datetime,

    /// <summary><c>ion-input</c>: an <see cref="AvonicInput"/>.</summary>
    Input,

    /// <summary><c>ion-radio</c>: an <see cref="AvonicRadio"/>.</summary>
    Radio,

    /// <summary><c>ion-range</c>: an <see cref="AvonicRange"/>.</summary>
    Range,

    /// <summary><c>ion-searchbar</c>: an <see cref="AvonicSearchbar"/>.</summary>
    Searchbar,

    /// <summary><c>ion-segment</c>: an <see cref="AvonicSegment"/>.</summary>
    Segment,

    /// <summary><c>ion-select</c>: an <see cref="AvonicSelect"/>.</summary>
    Select,

    /// <summary><c>ion-textarea</c>: an <see cref="AvonicTextarea"/>.</summary>
    Textarea,

    /// <summary><c>ion-toggle</c>: an <see cref="AvonicToggle"/>.</summary>
    Toggle,
}

/// <summary>
/// Implemented by a control that an <see cref="AvonicItem"/> around it needs to know about, so the
/// item doesn't need to reference it. Avalonia's own <c>Button</c> counts as
/// <see cref="ItemControlType.Button"/> without this.
/// </summary>
public interface IItemControl
{
    /// <summary>Which control this is, the tag Ionic's item would find.</summary>
    ItemControlType ItemControlType { get; }

    /// <summary>
    /// A tap landed on the item's padding, and this is the first interactive control in it. Ionic calls
    /// <c>click()</c> here, and <c>setFocus()</c> first for an input or textarea.
    /// </summary>
    void OnItemTap();
}
