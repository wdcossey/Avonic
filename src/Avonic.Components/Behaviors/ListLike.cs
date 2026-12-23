using System.Collections.ObjectModel;
#if !NET9_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif

namespace Avonic.Components.Behaviors;

/// <summary>
/// The values a user chose, as a new list of the current value's own type, so that a two-way binding can write them to a view
/// model's typed property: Avalonia's binding assigns a list only to a property whose type it is, and converts none (#380). A type
/// is copied only if it's named here, or is an array, so that a trimmed app needs nothing kept.
/// </summary>
internal static class ListLike
{
    /// <summary>
    /// <paramref name="values"/> in a new array, <see cref="List{T}"/> or <see cref="ObservableCollection{T}"/>, as
    /// <paramref name="current"/> is: an array of any type, or a list of strings, integers or objects. Another list of one of those
    /// is an array of them, which a property typed as an interface takes. With no list to go by, strings are a <c>string[]</c>;
    /// otherwise, and where a value isn't of the list's type, it's <paramref name="values"/> as they are.
    /// </summary>
    public static object From(object? current, object?[] values) =>
        OfArray(current, values)
        ?? Of<string>(current, values)
        ?? Of<int>(current, values)
        ?? Of<object>(current, values)
        ?? (values.Length > 0 && Cast<string>(values) is { } strings ? strings.ToArray() : values);

    private static object? Of<T>(object? current, object?[] values)
    {
        if (current is not IEnumerable<T> || Cast<T>(values) is not { } list)
        {
            return null;
        }

        return current switch
        {
            List<T> => list,
            ObservableCollection<T> => new ObservableCollection<T>(list),
            _ => list.ToArray(),
        };
    }

    /// <summary>The values as a list of <typeparamref name="T"/>, or null if one isn't.</summary>
    private static List<T>? Cast<T>(object?[] values)
    {
        var list = new List<T>(values.Length);
        foreach (var value in values)
        {
            if (value is not T && (value is not null || default(T) is not null))
            {
                return null;
            }

            list.Add((T)value!);
        }

        return list;
    }

    private static Array? OfArray(object? current, object?[] values)
    {
        if (current is not Array { Rank: 1 } array)
        {
            return null;
        }

        var type = array.GetType();
        var element = type.GetElementType()!;
        var takesNull = !element.IsValueType || Nullable.GetUnderlyingType(element) is not null;
        if (!values.All(value => value is null ? takesNull : element.IsInstanceOfType(value)))
        {
            return null;
        }

        var copy = NewArray(type, element, values.Length);
        Array.Copy(values, copy, values.Length);
        return copy;
    }

#if NET9_0_OR_GREATER
    private static Array NewArray(Type type, Type element, int length) => Array.CreateInstanceFromArrayType(type, length);
#else
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "The array type exists: the current value is one.")]
    private static Array NewArray(Type type, Type element, int length) => Array.CreateInstance(element, length);
#endif
}
