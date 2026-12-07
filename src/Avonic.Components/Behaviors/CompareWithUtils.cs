using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Logging;

namespace Avonic.Components.Behaviors;

/// <summary>
/// <c>value[compareWith]</c>, as Ionic's <c>compareOptions</c> (<c>utils/forms/compare-with-utils.js</c>) reads it when
/// <c>ion-select</c>'s or <c>ion-radio-group</c>'s <c>compareWith</c> is a property name: a dictionary's entry, or a public
/// property (an <c>IDictionary</c>, an <c>IDictionary&lt;string, object?&gt;</c> such as an <c>ExpandoObject</c>, or an
/// <c>IReadOnlyDictionary&lt;string, object?&gt;</c> is read by key). A value without it reads as null, as one without the key reads as <c>undefined</c> in Ionic, so two such values
/// compare equal, as <c>undefined === undefined</c> does. A type with no public property of the name is logged, once per type
/// and name: Ionic's examples write <c>'id'</c>, where a C# type has <c>Id</c>, and a trimmed app can lose a property no code of
/// its own reads.
/// </summary>
internal static class CompareWithUtils
{
    /// <summary>The names already logged for each type, held weakly, so that a type in a collectible context can be unloaded.</summary>
    private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, bool>> Logged = new();

    /// <summary><c>value[property]</c>, null for a null value; <paramref name="tag"/> and <paramref name="owner"/> for the log.</summary>
    public static object? Read(object? value, string property, object owner, string tag) => value switch
    {
        null => null,
        IDictionary dictionary => dictionary.Contains(property) ? dictionary[property] : null,
        IDictionary<string, object?> dictionary => dictionary.TryGetValue(property, out var entry) ? entry : null,
        IReadOnlyDictionary<string, object?> dictionary => dictionary.TryGetValue(property, out var entry) ? entry : null,
        _ => ReadProperty(value, property, owner, tag),
    };

    // The value is an app's object, so the property can't be annotated for the trimmer: a trimmed app keeps it with a
    // [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(MyValue))] (a [DynamicallyAccessedMembers] on the
    // type itself didn't keep it, measured in the packaging smoke run), or gives compareWith as a function, as
    // docs/components/ion-select/README.md says, and one that's gone is logged below.
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "An app's value comes as an object, which can't carry an annotation: a " +
        "trimmed app keeps the property, or compares with a function, as docs/components/ion-select/README.md says; a missing one is logged.")]
    private static object? ReadProperty(object value, string name, object owner, string tag)
    {
        var type = value.GetType();
        if (type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance) is { } property)
        {
            return property.GetValue(value);
        }

        // Marked as logged only once it's written, so that a sink set later still hears of it.
        if (Logger.TryGet(LogEventLevel.Warning, LogArea.Control) is { } logger && Logged.GetOrCreateValue(type).TryAdd(name, true))
        {
            var other = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            logger.Log(
                owner,
                "[{Tag}] - compareWith \"{Name}\": {Type} has no public property of that name, so it reads as undefined on both sides, " +
                "and values without it compare equal.{Hint}",
                tag,
                name,
                type,
                Hint(type, other));
        }

        return null;
    }

    /// <summary>Why the property may be missing: a name that differs in case, a value that isn't an object with properties, or the trimmer.</summary>
    private static string Hint(Type type, PropertyInfo? other) =>
        other is not null ? $" Names are case-sensitive: did you mean \"{other.Name}\"?"
        : type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) ? " The value is a plain value, with no properties to compare."
        : " A trimmed app can lose a property no code of its own reads.";
}
