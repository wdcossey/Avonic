using Avalonia;
using Avalonia.Controls;
using Avalonia.Reactive;

namespace Avonic.Components.Behaviors;

/// <summary>
/// A CSS variable set to another one, <c>ion-buttons { --color: var(--ion-color-primary) }</c>: a resource of the element's own that
/// follows the resource of another key, looked up from the element, so that it's the one of the element's theme variant and changes
/// with it, with a palette, and with an app's own value for that key.
/// </summary>
/// <remarks>
/// For a template's part. A <c>{StaticResource}</c> in its <c>Resources</c> is looked up once, in the default variant whatever the
/// element's is, and a brush of its own there with a <c>{DynamicResource}</c> colour keeps the control alive as long as the theme
/// (#258). This listens only to the element itself, so it goes with it.
/// </remarks>
/// <example>
/// <code>
/// &lt;c:AvonicButtons b:ResourceAlias.Keys="Avonic.Button.Color=Avonic.Color.PrimaryBrush" /&gt;
/// </code>
/// </example>
public static class ResourceAlias
{
    /// <summary>The key to set on the element, <c>=</c>, and the key it follows. While that one isn't found, the first isn't set.</summary>
    public static readonly AttachedProperty<string?> KeysProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, string?>("Keys", typeof(ResourceAlias));

    private static readonly AttachedProperty<IDisposable?> SubscriptionProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, IDisposable?>("Subscription", typeof(ResourceAlias));

    static ResourceAlias() => KeysProperty.Changed.AddClassHandler<StyledElement>(OnKeysChanged);

    /// <summary>Gets the value of the <see cref="KeysProperty"/> attached property on an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    public static string? GetKeys(StyledElement element) => element.GetValue(KeysProperty);

    /// <summary>Sets the value of the <see cref="KeysProperty"/> attached property on an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetKeys(StyledElement element, string? value) => element.SetValue(KeysProperty, value);

    private static void OnKeysChanged(StyledElement element, AvaloniaPropertyChangedEventArgs e)
    {
        element.GetValue(SubscriptionProperty)?.Dispose();
        element.ClearValue(SubscriptionProperty);
        if (e.GetOldValue<string?>() is { } old)
        {
            element.Resources.Remove(Parse(old).Key);
        }

        if (e.GetNewValue<string?>() is not { } alias)
        {
            return;
        }

        var (key, follows) = Parse(alias);
        element.SetValue(SubscriptionProperty, element.GetResourceObservable(follows).Subscribe(new AnonymousObserver<object?>(value =>
        {
            if (value == AvaloniaProperty.UnsetValue)
            {
                element.Resources.Remove(key);
            }
            // Setting a resource is a change of resources, which this hears too.
            else if (!element.Resources.TryGetValue(key, out var current) || !Equals(current, value))
            {
                element.Resources[key] = value;
            }
        })));
    }

    private static (string Key, string Follows) Parse(string alias)
    {
        var parts = alias.Split('=', StringSplitOptions.TrimEntries);
        return parts is [{ Length: > 0 } key, { Length: > 0 } follows] && key != follows
            ? (key, follows)
            : throw new ArgumentException($"'{alias}' isn't two keys, 'Key=OtherKey'.", nameof(alias));
    }
}
