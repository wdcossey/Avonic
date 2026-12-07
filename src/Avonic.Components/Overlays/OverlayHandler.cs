using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia.Controls;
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
    /// <c>Task&lt;object?&gt;</c> or <c>ValueTask&lt;object?&gt;</c>. Another result type is read by reflection
    /// (<see cref="AsTask"/>, <see cref="TaskResult"/>).
    /// </remarks>
    public static async Task<object?> Run(Func<object?> handler)
    {
        switch (handler())
        {
            case Task<bool> task:
                return await task;
            case Task<object?> task:
                return await task;
            case ValueTask<bool> task:
                return await task;
            case ValueTask<object?> task:
                return await task;
            case ValueTask task:
                await task;
                return null;
            case Task task:
                await task;
                return TaskResult(task);
            case { } returned when AsTask(returned) is { } task:
                await task;
                return TaskResult(task);
            case var returned:
                return returned;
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

    /// <summary>
    /// A <c>ValueTask&lt;T&gt;</c> of another <c>T</c> as a <see cref="Task"/> (a value task is a task once asked for one), or null
    /// for anything else.
    /// </summary>
    [DynamicDependency(nameof(ValueTask<object>.AsTask), typeof(ValueTask<>))]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "The only method read is ValueTask<T>.AsTask, which the DynamicDependency keeps.")]
    private static Task? AsTask(object returned) =>
        returned.GetType() is { IsValueType: true, IsGenericType: true } type && type.GetGenericTypeDefinition() == typeof(ValueTask<>)
            ? (Task?)type.GetMethod(nameof(ValueTask<object>.AsTask), Type.EmptyTypes)!.Invoke(returned, null)
            : null;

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
        return type is not null && type.GetGenericArguments()[0].FullName != "System.Threading.Tasks.VoidTaskResult"
            ? type.GetProperty(nameof(Task<object>.Result), BindingFlags.Public | BindingFlags.Instance)?.GetValue(task)
            : null;
    }
}
