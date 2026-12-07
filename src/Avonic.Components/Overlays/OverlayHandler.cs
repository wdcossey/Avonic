using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Avalonia.Controls;
using Avalonia.Logging;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Overlays;

/// <summary>What the alert and the action sheet share: running a button's handler, and reading <c>var(--backdrop-opacity)</c>.</summary>
internal static class OverlayHandler
{
    /// <summary><c>--backdrop-opacity</c>'s md fallback, <c>var(--ion-backdrop-opacity, 0.32)</c>.</summary>
    internal const double DefaultBackdropOpacity = 0.32;

    /// <summary>
    /// Ionic's <c>safeCall</c> awaited, as an overlay's <c>callButtonHandler</c> does: what the handler returned, and when it
    /// returned a <see cref="Task"/> or a <see cref="ValueTask"/>, what that finished with (null for one with no result).
    /// </summary>
    /// <remarks>
    /// The forms a handler most often returns are read as they are, which a trimmed or AOT app can always do: a
    /// <c>Task&lt;bool&gt;</c> or <c>ValueTask&lt;bool&gt;</c> for <c>false</c>, which keeps the overlay open, and a
    /// <c>Task&lt;object?&gt;</c> or <c>ValueTask&lt;object?&gt;</c>; a plain <see cref="ValueTask"/> by the task it wraps. Another
    /// result type is read by reflection (<see cref="AsTask"/>, <see cref="TaskResult"/>): where that fails (NativeAOT can lack the
    /// code for a value type's instantiation), it's logged and read as nothing.
    /// </remarks>
    public static async Task<object?> Run(Func<object?> handler)
    {
        switch (handler())
        {
            case ValueTask<bool> task:
                return await task;
            case ValueTask<object?> task:
                return await task;
            case ValueTask task:
                return await Finished(task.AsTask());
            case Task task:
                return await Finished(task);
            case { } returned when IsValueTaskOfT(returned):
                return AsTask(returned) is { } wrapped ? await Finished(wrapped) : null;
            case var returned:
                return returned;
        }
    }

    /// <summary>What the task finished with, once it has.</summary>
    private static async Task<object?> Finished(Task task)
    {
        switch (task)
        {
            case Task<bool> result:
                return await result;
            case Task<object?> result:
                return await result;
            default:
                await task;
                return TaskResult(task);
        }
    }

    /// <summary>
    /// <c>var(--backdrop-opacity)</c>: the control's own key, falling back to <c>Avonic.BackdropOpacity</c>
    /// (<c>--ion-backdrop-opacity</c>), then 0.32.
    /// </summary>
    public static double BackdropOpacity(Control control, string key)
    {
        foreach (var name in (string[])[key, "Avonic.BackdropOpacity"])
        {
            if (control.TryFindResource(name, control.ActualThemeVariant, out var value) && Css.IsSet(value) && value is double or float or int)
            {
                return Convert.ToDouble(value);
            }
        }

        return DefaultBackdropOpacity;
    }

    private static bool IsValueTaskOfT(object returned) =>
        returned.GetType() is { IsGenericType: true } type && type.GetGenericTypeDefinition() == typeof(ValueTask<>);

    /// <summary>
    /// A <c>ValueTask&lt;T&gt;</c> of another <c>T</c> as a <see cref="Task"/> (a value task is a task once asked for one); null,
    /// logged, where reflection can't call it.
    /// </summary>
    [DynamicDependency(nameof(ValueTask<object>.AsTask), typeof(ValueTask<>))]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The only method read is ValueTask<T>.AsTask, which the DynamicDependency keeps.")]
    private static Task? AsTask(object returned)
    {
        try
        {
            if (returned.GetType().GetMethod(nameof(ValueTask<object>.AsTask), Type.EmptyTypes)?.Invoke(returned, null) is Task task)
            {
                return task;
            }
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            // What the member itself threw, as the matched forms throw it.
            ExceptionDispatchInfo.Throw(inner);
            throw;
        }
        catch (Exception exception) when (exception is NotSupportedException or MemberAccessException)
        {
            Unread(returned.GetType(), exception);
            return null;
        }

        Unread(returned.GetType(), null);
        return null;
    }

    /// <summary>A <c>Task&lt;T&gt;</c>'s result, or null for a plain <see cref="Task"/>.</summary>
    [DynamicDependency(nameof(Task<object>.Result), typeof(Task<>))]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The only property read is Task<T>.Result, which the DynamicDependency keeps.")]
    private static object? TaskResult(Task task)
    {
        var type = task.GetType();
        while (type is not null && !(type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>)))
        {
            type = type.BaseType;
        }

        // An async method's plain Task is a Task<VoidTaskResult>: nothing to read.
        if (type is null || type.GetGenericArguments()[0].FullName == "System.Threading.Tasks.VoidTaskResult")
        {
            return null;
        }

        try
        {
            if (type.GetProperty(nameof(Task<object>.Result), BindingFlags.Public | BindingFlags.Instance) is { } result)
            {
                return result.GetValue(task);
            }
        }
        catch (TargetInvocationException exception) when (exception.InnerException is { } inner)
        {
            // What the member itself threw, as the matched forms throw it.
            ExceptionDispatchInfo.Throw(inner);
            throw;
        }
        catch (Exception exception) when (exception is NotSupportedException or MemberAccessException)
        {
            Unread(type, exception);
            return null;
        }

        Unread(type, null);
        return null;
    }

    /// <summary>
    /// A handler's result that reflection couldn't read, read as nothing: an overlay then goes on as for no result. Logged once per
    /// type, once a logger listens.
    /// </summary>
    private static void Unread(Type type, Exception? exception)
    {
        if (Logger.TryGet(LogEventLevel.Warning, LogArea.Control) is not { } logger || UnreadLogged.TryGetValue(type, out _))
        {
            return;
        }

        UnreadLogged.AddOrUpdate(type, type);
        logger.Log(
            null,
            "A button handler's {Type} couldn't be read ({Reason}), so it's read as nothing: return a Task<bool>, a ValueTask<bool>, a " +
            "Task<object?> or a ValueTask<object?>, which are read without reflection.",
            type,
            exception?.Message ?? "its member is gone");
    }

    /// <summary>The result types already logged as unread, held weakly.</summary>
    private static readonly ConditionalWeakTable<Type, Type> UnreadLogged = new();
}
