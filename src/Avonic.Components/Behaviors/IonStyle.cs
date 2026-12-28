using Avalonia.Controls;
using Avalonia.Interactivity;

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

    /// <summary>
    /// <c>ionStyle.emit()</c>: raises the event on <paramref name="source"/>, for the nearest host around it. The DOM calls every
    /// listener, so a host still hears it when an app's handler before it on the route threw, where Avalonia's route stops: then
    /// the host is told here, unless a handler had already marked the event handled, as the host does (#440).
    /// </summary>
    internal static void Emit(Interactive source, IReadOnlyDictionary<string, bool> styles)
    {
        var e = new IonStyleEventArgs(styles);
        if (ReportException.Raise(source, e) || e.Handled)
        {
            return;
        }

        // The route's own parents, which go from a popup to where it's declared. Only the nearest host, as it stops the event.
        for (var on = source; on is not null; on = on.GetInteractiveParent())
        {
            if (on is IIonStyleHost host)
            {
                ReportException.Call(host, "A host told of an IonStyle threw: {Exception}", host.Hear, e);
                return;
            }
        }
    }
}

/// <summary>
/// A control that listens for <see cref="IonStyle.IonStyleEvent"/> and handles it: <c>AvonicItem</c> and <c>AvonicToolbar</c>.
/// </summary>
internal interface IIonStyleHost
{
    /// <summary>What its handler does with the event, for <see cref="IonStyle.Emit"/> when the route didn't reach it.</summary>
    void Hear(IonStyleEventArgs e);
}

/// <summary>The event's detail, such as <c>{ "label": true, "label-stacked": false }</c>.</summary>
public sealed class IonStyleEventArgs(IReadOnlyDictionary<string, bool> styles) : RoutedEventArgs(IonStyle.IonStyleEvent)
{
    /// <summary>Each key the child sends, and whether it is on.</summary>
    public IReadOnlyDictionary<string, bool> Styles { get; } = styles;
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
