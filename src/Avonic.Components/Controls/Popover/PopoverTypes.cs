namespace Avonic.Components.Controls;

/// <summary>Ionic's popover <c>side</c>: which side of the reference it's on. <see cref="Start"/> and <see cref="End"/> follow the direction.</summary>
public enum PopoverSide
{
    /// <summary>Ionic's <c>"top"</c>.</summary>
    Top,
    /// <summary>Ionic's <c>"right"</c>.</summary>
    Right,
    /// <summary>Ionic's <c>"bottom"</c>.</summary>
    Bottom,
    /// <summary>Ionic's <c>"left"</c>.</summary>
    Left,
    /// <summary>Ionic's <c>"start"</c>.</summary>
    Start,
    /// <summary>Ionic's <c>"end"</c>.</summary>
    End,
}

/// <summary>Ionic's popover <c>alignment</c>: how it lines up along the reference.</summary>
public enum PopoverAlignment
{
    /// <summary>Ionic's <c>"start"</c>.</summary>
    Start,
    /// <summary>Ionic's <c>"center"</c>.</summary>
    Center,
    /// <summary>Ionic's <c>"end"</c>.</summary>
    End,
}

/// <summary>Ionic's popover <c>size</c>: <see cref="Auto"/> is <c>--width</c>, <see cref="Cover"/> the reference's width.</summary>
public enum PopoverSize
{
    /// <summary>Ionic's <c>"auto"</c>.</summary>
    Auto,
    /// <summary>Ionic's <c>"cover"</c>.</summary>
    Cover,
}

/// <summary>Ionic's popover <c>reference</c>: the trigger's box, or the event's point.</summary>
public enum PopoverReference
{
    /// <summary>Ionic's <c>"event"</c>.</summary>
    Event,
    /// <summary>Ionic's <c>"trigger"</c>.</summary>
    Trigger,
}

/// <summary>Ionic's popover <c>triggerAction</c>: what on the trigger presents it.</summary>
public enum PopoverTriggerAction
{
    /// <summary>Ionic's <c>"click"</c>.</summary>
    Click,
    /// <summary>Ionic's <c>"hover"</c>.</summary>
    Hover,
    /// <summary>Ionic's <c>"context-menu"</c>.</summary>
    ContextMenu,
}
