using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Logging;

namespace Avonic.Components.Behaviors;

/// <summary>
/// Ionic's internal <c>ionStyle</c> event: how a child tells a host control about itself. A label or
/// select raises it, and an <c>ion-item</c> turns each true key into a pseudoclass. It stops at the
/// first control that handles it.
/// </summary>
public static class IonStyle
{
    /// <summary>Defines the IonStyle routed event.</summary>
    public static readonly RoutedEvent<IonStyleEventArgs> IonStyleEvent =
        RoutedEvent.Register<IonStyleEventArgs>("IonStyle", RoutingStrategies.Bubble, typeof(IonStyle));

    // Called on each element of the route before its own handlers, and first of the class handlers.
    static IonStyle() => IonStyleEvent.AddClassHandler<Interactive>(static (on, e) => e.Reach(on));

    /// <summary>
    /// <c>ionStyle.emit()</c>: raises the event on <paramref name="source"/>, for the nearest host around it. The DOM reports a
    /// listener's exception and calls the rest, where Avalonia's route stops at the handler that threw: so it's logged, and the
    /// event goes on from the element after that one, to what would have heard it, unless it was handled (#440). On the element
    /// itself Avalonia doesn't expose the handlers left, so only a host's own is called.
    /// </summary>
    internal static void Emit(Interactive source, IReadOnlyDictionary<string, bool> styles)
    {
        var e = new IonStyleEventArgs(styles);
        for (var from = source; from is not null;)
        {
            e.Restart(source);
            try
            {
                from.RaiseEvent(e);
                return;
            }
            catch (Exception exception)
            {
                Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(
                    e.Reached, "A handler of {Event} threw, and those after it on the same element weren't called: {Exception}",
                    e.RoutedEvent?.Name, exception);
            }

            // On the host itself, its own handler, which handles the event.
            if (!e.Handled && e.Reached is IIonStyleHost host)
            {
                ReportException.Call(host, "A host told of an IonStyle threw: {Exception}", host.Hear, e);
            }

            if (e.Handled)
            {
                return;
            }

            from = e.Reached?.GetInteractiveParent();
        }
    }
}

/// <summary>
/// A control that listens for <see cref="IonStyle.IonStyleEvent"/> and handles it: <c>AvonicItem</c> and <c>AvonicToolbar</c>.
/// </summary>
internal interface IIonStyleHost
{
    /// <summary>What its handler does with the event, for <see cref="IonStyle.Emit"/> when one before it on the host threw.</summary>
    void Hear(IonStyleEventArgs e);
}

/// <summary>The event's detail, such as <c>{ "label": true, "label-stacked": false }</c>.</summary>
public sealed class IonStyleEventArgs(IReadOnlyDictionary<string, bool> styles) : RoutedEventArgs(IonStyle.IonStyleEvent)
{
    /// <summary>Each key the child sends, and whether it is on.</summary>
    public IReadOnlyDictionary<string, bool> Styles { get; } = styles;

    private Interactive? _emittedBy;

    /// <summary>The last element the route got to, when <see cref="IonStyle.Emit"/> raised it.</summary>
    internal Interactive? Reached { get; private set; }

    /// <summary>Before each raise by <see cref="IonStyle.Emit"/>.</summary>
    internal void Restart(Interactive emittedBy)
    {
        _emittedBy = emittedBy;
        Reached = null;
    }

    /// <summary>The route is at <paramref name="on"/>. Avalonia makes the source where it's raised, so a raise further up puts it back.</summary>
    internal void Reach(Interactive on)
    {
        if (_emittedBy is not null && Reached is null)
        {
            Source = _emittedBy;
        }

        Reached = on;
    }
}

/// <summary>
/// What a host has been told by <c>ionStyle</c>, per type of child, as Ionic keeps it by tag name: each true key becomes
/// <c>:&lt;prefix&gt;-key</c>, and a key that no child sends any more is removed. <c>AvonicItem</c>'s <c>itemStyle</c> and
/// <c>AvonicToolbar</c>'s <c>childrenStyle</c>.
/// </summary>
internal sealed class IonStyleClasses(string prefix)
{
    private readonly Dictionary<Type, HashSet<string>> _byChild = [];
    private readonly HashSet<string> _applied = [];

    /// <summary>Handles the event, as Ionic's host stops it, and applies it. False if it has no source to keep it by.</summary>
    public bool Apply(IPseudoClasses pseudoClasses, IonStyleEventArgs e)
    {
        e.Handled = true;
        if (e.Source is null)
        {
            return false;
        }

        _byChild[e.Source.GetType()] = e.Styles.Where(style => style.Value).Select(style => style.Key).ToHashSet();

        var styles = _byChild.Values.SelectMany(keys => keys).ToHashSet();
        foreach (var removed in _applied.Except(styles))
        {
            pseudoClasses.Remove(prefix + removed);
        }

        foreach (var added in styles.Except(_applied))
        {
            pseudoClasses.Add(prefix + added);
        }

        _applied.Clear();
        _applied.UnionWith(styles);
        return true;
    }
}
