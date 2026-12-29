using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace Avonic.Components.Behaviors;

/// <summary>
/// Avalonia's data validation on a form control (#379), an extension: a binding's errors count as Ionic's <c>ion-touched</c> and
/// <c>ion-invalid</c> do, and their text goes where the control's error text does. The themes read the errors as <c>:error</c>,
/// which <see cref="DataValidationErrors"/> sets. Ionic has only the app's two classes.
/// </summary>
internal static class ValidationErrors
{
    /// <summary>The style class an app sets once the user has been in the field.</summary>
    public const string TouchedClass = "ion-touched";

    /// <summary>The style class an app sets when the value is invalid.</summary>
    public const string InvalidClass = "ion-invalid";

    /// <summary>
    /// <c>checkInvalidState</c>: the app has marked it both touched and invalid. Or, an extension, it has validation errors.
    /// </summary>
    public static bool IsInvalid(Control host) =>
        (host.Classes.Contains(TouchedClass) && host.Classes.Contains(InvalidClass)) || DataValidationErrors.GetHasErrors(host);

    /// <summary>
    /// Calls <paramref name="changed"/> whenever what the others here give can have changed: from the control's static constructor.
    /// A class handler, not <c>OnPropertyChanged</c>: with an <c>ErrorConverter</c>, Avalonia sets the raw errors, and then the
    /// converted ones from its own class handler, which this comes after, so the raw ones are never seen. When the first error comes
    /// and when the last goes, <c>Errors</c> changes and then <c>HasErrors</c>: only the second counts, so that a screen reader
    /// isn't told of the moment between them.
    /// </summary>
    public static void Follow<T>(Action<T> changed)
        where T : Control
    {
        DataValidationErrors.HasErrorsProperty.Changed.AddClassHandler<T>((host, _) => changed(host));
        DataValidationErrors.ErrorsProperty.Changed.AddClassHandler<T>((host, _) =>
        {
            if (DataValidationErrors.GetHasErrors(host) && DataValidationErrors.GetErrors(host)?.Any() == true)
            {
                changed(host);
            }
        });
    }

    /// <summary>
    /// The error text to show while <see cref="IsInvalid"/>: the app's, or where it has none, the first validation error's that has
    /// one. An exception's is its message, as its <c>ToString()</c> has the stack.
    /// </summary>
    /// <param name="host">The control the errors are on.</param>
    /// <param name="errorText">The app's <c>errorText</c>, or null for a control that has none.</param>
    /// <param name="masked">What's typed isn't to be repeated: a failed conversion has no text of its own then, as Avalonia's quotes
    /// it.</param>
    public static string? ShownText(Control host, string? errorText, bool masked = false)
    {
        if (!string.IsNullOrEmpty(errorText) || !DataValidationErrors.GetHasErrors(host))
        {
            return errorText;
        }

        return DataValidationErrors.GetErrors(host)?
            .Where(error => !masked || error is not InvalidCastException)
            .Select(error => error is Exception exception ? exception.Message : error.ToString())
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));
    }

    /// <summary>
    /// A peer's help text: the app's own, or else <paramref name="hint"/>, or else Avalonia's default, a tip or a placeholder: as a
    /// browser describes an element, by <c>aria-describedby</c> before <c>title</c>. While there are errors that default is the raw
    /// ones, each by its <c>ToString()</c>, an exception's stack included, so then it's only the tip.
    /// </summary>
    /// <param name="host">The control the errors are on.</param>
    /// <param name="given">The base peer's <c>GetHelpTextCore()</c>.</param>
    /// <param name="hint">What the control says: the error text that shows, or its helper text.</param>
    public static string? HelpText(Control host, string? given, string? hint)
    {
        if (AutomationProperties.GetHelpText(host) is { } own && !string.IsNullOrWhiteSpace(own))
        {
            return own;
        }

        return !string.IsNullOrEmpty(hint) ? hint
            : DataValidationErrors.GetHasErrors(host) ? ToolTip.GetTip(host) as string
            : given;
    }

    /// <summary>Keeps a control's hint, and tells assistive technology when it changes, if it has made a peer.</summary>
    /// <param name="host">The control the errors are on.</param>
    /// <param name="hint">The hint the control keeps, which its peer gives to <see cref="HelpText"/>.</param>
    /// <param name="now">What it is now.</param>
    public static void SetHint(Control host, ref string? hint, string? now)
    {
        if (hint == now)
        {
            return;
        }

        var old = hint;
        hint = now;

        // The app's own help text comes before the hint, so then nothing has changed; and a tip is said once there's no hint.
        if (string.IsNullOrWhiteSpace(AutomationProperties.GetHelpText(host)) && ControlAutomationPeer.FromElement(host) is { } peer)
        {
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, old, peer.GetHelpText());
        }
    }
}
