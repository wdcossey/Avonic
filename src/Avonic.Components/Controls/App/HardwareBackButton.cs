using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic's <c>utils/hardware-back-button</c>: on a back request, the <see cref="IonBackButtonEvent"/> goes out on the
/// <see cref="TopLevel"/>, everything that wants the back press registers a handler at a priority, and the highest runs. It's
/// started by <see cref="AvonicApp"/>, as Ionic's is by <c>ion-app</c>. See <c>docs/components/ion-app/README.md</c>.
/// </summary>
/// <remarks>
/// Ionic listens to the document's <c>backbutton</c>, which Capacitor and Cordova raise for Android's back. Here it's
/// <see cref="TopLevel.BackRequested"/>, which Avalonia raises for Android's back, and on a desktop for the mouse's back button
/// and its back key gesture (Alt+Left on Windows). A request an app's own handler has already handled doesn't come.
/// </remarks>
public static class HardwareBackButton
{
    /// <summary>Ionic <c>OVERLAY_BACK_BUTTON_PRIORITY</c>: an overlay with <c>backdropDismiss</c> on top dismisses.</summary>
    public const int OverlayBackButtonPriority = 100;

    /// <summary>
    /// Ionic <c>MENU_BACK_BUTTON_PRIORITY</c>: an open menu closes. One less than an overlay's, as a menu is behind overlays.
    /// </summary>
    public const int MenuBackButtonPriority = 99;

    /// <summary>
    /// Ionic <c>ionBackButton</c>: raised on the <see cref="TopLevel"/> for each back request, while the registry is started for it,
    /// for handlers to <see cref="BackButtonEventArgs.Register(int, Action{Action})"/>. It doesn't bubble, as Ionic's
    /// <c>bubbles: false</c> on the document: listen on the top level.
    /// </summary>
    public static readonly RoutedEvent<BackButtonEventArgs> IonBackButtonEvent =
        RoutedEvent.Register<BackButtonEventArgs>("IonBackButton", RoutingStrategies.Direct, typeof(HardwareBackButton));

    private static readonly TopLevelStarts<Registry> s_started = new(
        top => new Registry(top),
        registry => registry.TopLevel.AddHandler(TopLevel.BackRequestedEvent, registry.OnBackRequested),
        registry => registry.TopLevel.RemoveHandler(TopLevel.BackRequestedEvent, registry.OnBackRequested));

    /// <summary>
    /// Avonic's own listeners of <see cref="IonBackButtonEvent"/> on each top level (the overlays', the menus', the navs'), each with
    /// the handler on the route that calls it.
    /// </summary>
    private static readonly ConditionalWeakTable<TopLevel, List<(EventHandler<BackButtonEventArgs> Listener, EventHandler<BackButtonEventArgs> OnRoute)>> s_own = new();

    /// <summary>
    /// Avonic's own listener of <see cref="IonBackButtonEvent"/> on <paramref name="topLevel"/>: a handler on the route, in its place
    /// among the app's, and one that still hears the event when an app's listener before it threw, as the DOM calls every listener,
    /// where Avalonia's route stops at the one that threw (#360). An overlay, a menu or a nav adds its listener once it's used, so after
    /// an app's added at startup.
    /// </summary>
    internal static void AddOwnListener(TopLevel topLevel, EventHandler<BackButtonEventArgs> listener)
    {
        EventHandler<BackButtonEventArgs> onRoute = (sender, e) =>
        {
            e.Heard.Add(listener);
            listener(sender, e);
        };
        s_own.GetOrCreateValue(topLevel).Add((listener, onRoute));
        topLevel.AddHandler(IonBackButtonEvent, onRoute);
    }

    /// <summary>Takes away what <see cref="AddOwnListener"/> added.</summary>
    internal static void RemoveOwnListener(TopLevel topLevel, EventHandler<BackButtonEventArgs> listener)
    {
        if (s_own.TryGetValue(topLevel, out var own) && own.FindIndex(o => o.Listener == listener) is >= 0 and var index)
        {
            topLevel.RemoveHandler(IonBackButtonEvent, own[index].OnRoute);
            own.RemoveAt(index);
        }
    }

    /// <summary>After a listener threw: Avonic's own listeners the route didn't reach hear the event, in the order they were added.</summary>
    private static void HearSkipped(TopLevel topLevel, BackButtonEventArgs e)
    {
        if (e.Handled || !s_own.TryGetValue(topLevel, out var own))
        {
            return;
        }

        foreach (var (listener, _) in own.ToArray())
        {
            if (!e.Heard.Contains(listener))
            {
                ReportException.Call(topLevel, "[AvonicApp] - Exception in a back button listener: {Exception}", () => listener(topLevel, e));
            }
        }
    }

    /// <summary>Whether the registry is started for <paramref name="topLevel"/>.</summary>
    public static bool IsStarted(TopLevel topLevel) => s_started.Started(topLevel) is not null;

    /// <summary>
    /// Ionic <c>startHardwareBackButton</c>, for one top level, until the result is disposed. Starting it again counts, and it stops
    /// when every start has been disposed.
    /// </summary>
    internal static IDisposable Start(TopLevel topLevel) => s_started.Start(topLevel);

    /// <summary>Ionic's <c>backButtonCallback</c> and its <c>busy</c> flag, for one top level.</summary>
    private sealed class Registry(TopLevel topLevel)
    {
        private bool _busy;

        public TopLevel TopLevel { get; } = topLevel;

        /// <summary>
        /// Ionic's <c>backButtonCallback</c>. Handled, so Android stays in the app, as Ionic's back does nothing more when nothing
        /// takes it ("nothing will happen", and an app exits through its own handler at -1 that calls <c>App.exitApp()</c>).
        /// <see cref="AvonicConfig.HandleUnclaimedBack"/> off leaves a request that nothing registered for to the platform. While
        /// a handler's task is still running, a back request does nothing, and is handled, as Ionic's <c>busy</c> ignores it.
        /// </summary>
        public void OnBackRequested(object? sender, RoutedEventArgs e)
        {
            if (_busy)
            {
                e.Handled = true;
                return;
            }

            // Ionic's dispatchEvent reports a listener's exception and goes on, so what was registered still runs (#360).
            var ev = new BackButtonEventArgs(IonBackButtonEvent, TopLevel);
            if (!ReportException.Raise(TopLevel, ev))
            {
                HearSkipped(TopLevel, ev);
            }

            var handlers = ev.Handlers;
            if (handlers.Count == 0)
            {
                // Ionic's "nothing will happen": Capacitor's App plugin takes every back press. An extension can leave it.
                e.Handled = AvonicConfig.HandleUnclaimedBack;
                return;
            }

            // Something took it, so the platform's own back doesn't happen.
            e.Handled = true;

            void ProcessHandlers()
            {
                if (handlers.Count == 0)
                {
                    return;
                }

                // The highest priority, and of equal ones the last registered, as Ionic's >= keeps the later.
                var selected = handlers[0];
                foreach (var handler in handlers)
                {
                    if (handler.Priority >= selected.Priority)
                    {
                        selected = handler;
                    }
                }

                _busy = true;
                handlers.Remove(selected);
                _ = ExecuteAction(selected);
            }

            async Task ExecuteAction(BackButtonEventArgs.Entry entry)
            {
                try
                {
                    if (entry.Handler(ProcessHandlers) is { } task)
                    {
                        await task;
                    }
                }
                catch (Exception ex)
                {
                    Logger.TryGet(LogEventLevel.Error, "Avonic")?.Log(TopLevel, "[AvonicApp] - Exception in a back button handler: {Exception}", ex);
                }

                _busy = false;
            }

            ProcessHandlers();
        }
    }
}

/// <summary>
/// The detail of <see cref="HardwareBackButton.IonBackButtonEvent"/>, Ionic's <c>BackButtonEventDetail</c>: what to call to take
/// the back press.
/// </summary>
public sealed class BackButtonEventArgs : RoutedEventArgs
{
    internal BackButtonEventArgs(RoutedEvent routedEvent, object source)
        : base(routedEvent, source)
    {
    }

    internal readonly record struct Entry(int Priority, Func<Action, Task?> Handler);

    internal List<Entry> Handlers { get; } = [];

    /// <summary>Avonic's own listeners the route has reached (<see cref="HardwareBackButton.AddOwnListener"/>).</summary>
    internal HashSet<EventHandler<BackButtonEventArgs>> Heard { get; } = [];

    /// <summary>
    /// Ionic <c>register(priority, handler)</c>. Of everything registered for one back press, the handler with the highest
    /// priority runs, and of equal ones the last registered. It's given <c>processNextHandler</c>: calling it runs the next
    /// highest, and each call runs one more. Until the task it returns finishes, a back press does nothing.
    /// </summary>
    /// <param name="priority">Ionic's own: 100 for an overlay, 99 for a menu, 0 for its router's back.</param>
    /// <param name="handler">Given <c>processNextHandler</c>; returns what to wait for, or null.</param>
    public void Register(int priority, Func<Action, Task?> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Handlers.Add(new Entry(priority, handler));
    }

    /// <inheritdoc cref="Register(int, Func{Action, Task?})"/>
    public void Register(int priority, Action<Action> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Handlers.Add(new Entry(priority, next =>
        {
            handler(next);
            return null;
        }));
    }
}
