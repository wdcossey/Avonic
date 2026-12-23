using System.Runtime.CompilerServices;
using Avalonia.Interactivity;

namespace Avonic.Components.Behaviors;

/// <summary>
/// Avonic's own listeners of one <c>Direct</c> event that is raised on the <see cref="Interactive"/> they're added to, among an app's:
/// each is a handler on the route, in its place, and one that still hears the event when an app's handler before it threw, as the
/// DOM calls every listener, where Avalonia's route stops at the one that threw (#360, #387).
/// </summary>
/// <param name="routedEvent">The event.</param>
/// <param name="threw">What's logged when a listener called after the route threw: a template of one property, the exception.</param>
internal sealed class OwnListeners<TArgs>(RoutedEvent<TArgs> routedEvent, string threw)
    where TArgs : RoutedEventArgs
{
    private readonly ConditionalWeakTable<Interactive, List<(EventHandler<TArgs> Listener, EventHandler<TArgs> OnRoute)>> _own = new();

    /// <summary>The listeners reached by the route of the event being raised, while <see cref="Raise"/> raises one.</summary>
    private HashSet<EventHandler<TArgs>>? _heard;

    /// <summary>Adds a listener. Taken away by <see cref="Remove"/>, given an equal delegate.</summary>
    public void Add(Interactive target, EventHandler<TArgs> listener)
    {
        EventHandler<TArgs> onRoute = (sender, e) =>
        {
            _heard?.Add(listener);
            listener(sender, e);
        };
        _own.GetOrCreateValue(target).Add((listener, onRoute));
        target.AddHandler(routedEvent, onRoute);
    }

    /// <summary>Takes away what <see cref="Add"/> added; nothing if it wasn't.</summary>
    public void Remove(Interactive target, EventHandler<TArgs> listener)
    {
        if (_own.TryGetValue(target, out var own) && own.FindIndex(o => o.Listener == listener) is >= 0 and var index)
        {
            target.RemoveHandler(routedEvent, own[index].OnRoute);
            own.RemoveAt(index);
        }
    }

    /// <summary>
    /// Raises the event on <paramref name="target"/>. After a handler threw, which is logged, the listeners here that the route
    /// didn't reach hear it, in the order they were added, unless a handler marked it handled, as the route would leave them out.
    /// As in the DOM, one added while it's raised doesn't hear it, and nor does one taken away before its turn.
    /// </summary>
    public void Raise(Interactive target, TArgs e)
    {
        var listeners = _own.TryGetValue(target, out var own) ? own.ToArray() : [];

        // A handler may raise it again, so this one's is put back after it.
        var outer = _heard;
        var heard = _heard = [];
        try
        {
            if (ReportException.Raise(target, e) || e.Handled)
            {
                return;
            }

            foreach (var (listener, onRoute) in listeners)
            {
                if (!heard.Contains(listener) && own!.Contains((listener, onRoute)))
                {
                    ReportException.Call(target, threw, args => listener(target, args), e);
                }
            }
        }
        finally
        {
            _heard = outer;
        }
    }
}
