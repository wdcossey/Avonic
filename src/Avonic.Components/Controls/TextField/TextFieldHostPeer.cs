using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace Avonic.Components.Controls;

/// <summary>
/// The peer of a control around a native text field, which is what a screen reader focuses: as Avalonia's default, but without the
/// validation errors on the control as its help text. Avalonia gives each by its <c>ToString()</c>, an exception's stack included, and
/// a failed conversion's quotes what was typed, a password too. The native field's help text has the error that shows.
/// </summary>
internal sealed class TextFieldHostPeer(Control owner) : NoneAutomationPeer(owner)
{
    protected override string? GetHelpTextCore() =>
        DataValidationErrors.GetHasErrors(Owner) && string.IsNullOrWhiteSpace(AutomationProperties.GetHelpText(Owner))
            ? ToolTip.GetTip(Owner) as string
            : base.GetHelpTextCore();
}
