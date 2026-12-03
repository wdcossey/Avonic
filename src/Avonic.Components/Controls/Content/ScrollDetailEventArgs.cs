using Avalonia.Interactivity;

namespace Avonic.Components.Controls;

/// <summary>Ionic <c>ScrollBaseDetail</c>: the detail of <c>ionScrollStart</c> and <c>ionScrollEnd</c>.</summary>
public class ScrollBaseDetailEventArgs(RoutedEvent routedEvent, bool isScrolling) : RoutedEventArgs(routedEvent)
{
    /// <summary>Whether the content is scrolling.</summary>
    public bool IsScrolling { get; } = isScrolling;
}

/// <summary>
/// Ionic <c>ScrollDetail</c>: the detail of <c>ionScroll</c>. Times are in milliseconds on
/// <see cref="AvonicConfig.Now"/>, and velocities in pixels per millisecond, as in Ionic.
/// </summary>
public sealed class ScrollDetailEventArgs(RoutedEvent routedEvent) : ScrollBaseDetailEventArgs(routedEvent, true)
{
    /// <summary>Always <c>scroll</c>.</summary>
    public string Type => "scroll";

    /// <summary>The vertical scroll position: <c>scrollTop</c>.</summary>
    public double ScrollTop { get; init; }

    /// <summary>The horizontal scroll position: <c>scrollLeft</c>.</summary>
    public double ScrollLeft { get; init; }

    /// <summary><see cref="ScrollLeft"/> when this scroll started.</summary>
    public double StartX { get; init; }

    /// <summary><see cref="ScrollTop"/> when this scroll started.</summary>
    public double StartY { get; init; }

    /// <summary>When this scroll started.</summary>
    public double StartTime { get; init; }

    /// <summary><see cref="ScrollLeft"/> now.</summary>
    public double CurrentX { get; init; }

    /// <summary><see cref="ScrollTop"/> now.</summary>
    public double CurrentY { get; init; }

    /// <summary>The horizontal speed: the last frame's, 0.7 of it, and the speed before, 0.3 of it.</summary>
    public double VelocityX { get; init; }

    /// <summary>The vertical speed: the last frame's, 0.7 of it, and the speed before, 0.3 of it.</summary>
    public double VelocityY { get; init; }

    /// <summary>How far it has scrolled horizontally since it started: <see cref="CurrentX"/> - <see cref="StartX"/>.</summary>
    public double DeltaX { get; init; }

    /// <summary>How far it has scrolled vertically since it started: <see cref="CurrentY"/> - <see cref="StartY"/>.</summary>
    public double DeltaY { get; init; }

    /// <summary>The time of this frame.</summary>
    public double CurrentTime { get; init; }
}
