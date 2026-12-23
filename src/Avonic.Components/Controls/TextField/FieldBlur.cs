using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Avonic.Components.Controls;

/// <summary>
/// Where Avalonia takes the focus from a text field and a browser doesn't, or does it differently: for the field's own context
/// menu, which isn't a blur in Chromium, and for its window, whose focus comes back with it.
/// </summary>
internal static class FieldBlur
{
    /// <summary>
    /// Whether <paramref name="field"/>'s own context menu is open. Then <paramref name="closed"/> runs once it has closed, and
    /// after the focus it gives back, if it does.
    /// </summary>
    public static bool WaitForMenu(TextBox field, Action closed)
    {
        if (field.ContextFlyout is { IsOpen: true } flyout)
        {
            flyout.Closed += OnFlyoutClosed;
            return true;
        }

        if (field.ContextMenu is { IsOpen: true } menu)
        {
            menu.Closed += OnMenuClosed;
            return true;
        }

        return false;

        void OnFlyoutClosed(object? sender, EventArgs e)
        {
            flyout.Closed -= OnFlyoutClosed;
            Dispatcher.UIThread.Post(closed, DispatcherPriority.Loaded);
        }

        void OnMenuClosed(object? sender, RoutedEventArgs e)
        {
            menu.Closed -= OnMenuClosed;
            Dispatcher.UIThread.Post(closed, DispatcherPriority.Loaded);
        }
    }

    /// <summary>Whether <paramref name="field"/> is in a window that isn't active.</summary>
    public static bool WindowIsInactive(TextBox field) => TopLevel.GetTopLevel(field) is WindowBase { IsActive: false };
}
