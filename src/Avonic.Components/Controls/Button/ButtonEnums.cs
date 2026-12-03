namespace Avonic.Components.Controls;

/// <summary>Ionic <c>ion-button</c> <c>expand</c>.</summary>
public enum ButtonExpand
{
    /// <summary>Ionic's <c>"block"</c>.</summary>
    Block,
    /// <summary>Ionic's <c>"full"</c>.</summary>
    Full,
}

/// <summary>Ionic <c>ion-button</c> <c>fill</c>.</summary>
public enum ButtonFill
{
    /// <summary>Ionic's <c>"clear"</c>.</summary>
    Clear,
    /// <summary>Ionic's <c>"default"</c>.</summary>
    Default,
    /// <summary>Ionic's <c>"outline"</c>.</summary>
    Outline,
    /// <summary>Ionic's <c>"solid"</c>.</summary>
    Solid,
}

/// <summary>Ionic <c>ion-button</c> <c>shape</c>.</summary>
public enum ButtonShape
{
    /// <summary>Ionic's <c>"round"</c>.</summary>
    Round,
}

/// <summary>Ionic <c>ion-button</c> <c>size</c>.</summary>
public enum ButtonSize
{
    /// <summary>Ionic's <c>"default"</c>.</summary>
    Default,
    /// <summary>Ionic's <c>"large"</c>.</summary>
    Large,
    /// <summary>Ionic's <c>"small"</c>.</summary>
    Small,
}

/// <summary>Avonic extension: CSS's <c>text-transform</c>, for text given to a button as a string.</summary>
public enum ButtonTextTransform
{
    /// <summary>The text as it's given: <c>text-transform: none</c>.</summary>
    None,
    /// <summary>The text in capitals, as md's theme sets it: <c>text-transform: uppercase</c>.</summary>
    Uppercase,
}
