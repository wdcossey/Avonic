using Avalonia.Interactivity;
using Avalonia.Logging;

namespace Avonic.Components.Behaviors;

/// <summary>
/// The browser's "report the exception": an exception from an app's code that a control calls in the middle of its own work is
/// logged (Avalonia's <see cref="Logger"/>, <see cref="LogEventLevel.Error"/>), and the control carries on, as
/// <c>dispatchEvent</c> reports a listener's exception to the console and returns. Avalonia's <see cref="Interactive.RaiseEvent"/>
/// passes a handler's exception to its caller instead, which would leave the control's work half done: a menu animating for ever,
/// a nav's stack half changed (#341).
/// </summary>
/// <remarks>
/// One difference stays: the DOM calls the listeners after the one that threw; Avalonia's route stops at it, and a control can't
/// call the rest, as Avalonia doesn't expose an element's handlers. So the handlers after a throwing one on the route aren't called.
/// Where Avonic's own listeners are known, the raiser calls those the route didn't reach itself, as <see cref="Raise"/> returns false
/// after a throw: an overlay's <c>OnWillDismiss()</c> and <c>OnDidDismiss()</c>, a split pane's side menus, and the back button's and
/// the keyboard's listeners, through <see cref="OwnListeners{TArgs}"/> (#360, #387), and the item or the toolbar around a control
/// that raises <c>ionStyle</c>, through <see cref="IonStyle.Emit"/> (#440).
/// </remarks>
internal static class ReportException
{
    /// <summary>
    /// <paramref name="e"/> raised on <paramref name="target"/>, for an app's handlers: a handler's exception is logged, and the
    /// caller carries on. Any handler's on the route, as <c>dispatchEvent</c> reports any listener's, a control's own included.
    /// </summary>
    /// <returns>False when a handler threw, and the route stopped there.</returns>
    public static bool Raise(Interactive target, RoutedEventArgs e)
    {
        try
        {
            target.RaiseEvent(e);
            return true;
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(
                target, "A handler of {Event} threw, and the handlers after it on the route weren't called: {Exception}",
                e.RoutedEvent?.Name, exception);
            return false;
        }
    }

    /// <summary>
    /// An app's callback, called: its exception is logged with <paramref name="messageTemplate"/>, whose one property is the
    /// exception, and the caller carries on.
    /// </summary>
    public static void Call(object? source, string messageTemplate, Action call)
    {
        try
        {
            call();
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(source, messageTemplate, exception);
        }
    }

    /// <summary>
    /// <see cref="Call(object?, string, Action)"/> for a callback that takes <paramref name="argument"/>, so that a call made at
    /// every move needs no closure.
    /// </summary>
    public static void Call<T>(object? source, string messageTemplate, Action<T> call, T argument)
    {
        try
        {
            call(argument);
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(source, messageTemplate, exception);
        }
    }

    /// <summary>
    /// A task nobody awaits, as one started by input: a fault is logged with <paramref name="messageTemplate"/>, whose one property
    /// is the exception, rather than lost in a task no one reads, as a browser reports an unhandled rejection. Logged on the
    /// caller's synchronization context (the UI thread's dispatcher) when it has one, as the browser reports it on its event loop.
    /// </summary>
    public static void LogFault(object? source, string messageTemplate, Task task) =>
        OnFault(task, exception => Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(source, messageTemplate, exception));

    /// <summary>
    /// <see cref="LogFault(object?, string, Task)"/> with a template of two properties: <paramref name="property"/>, then the
    /// exception.
    /// </summary>
    public static void LogFault<T>(object? source, string messageTemplate, T property, Task task) =>
        OnFault(task, exception => Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(source, messageTemplate, property, exception));

    /// <summary>The fault's one exception, or the aggregate when there are several.</summary>
    private static void OnFault(Task task, Action<Exception> log) =>
        task.ContinueWith(
            t => log(t.Exception!.InnerExceptions.Count == 1 ? t.Exception.InnerExceptions[0] : t.Exception),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            SynchronizationContext.Current is null ? TaskScheduler.Default : TaskScheduler.FromCurrentSynchronizationContext());
}
