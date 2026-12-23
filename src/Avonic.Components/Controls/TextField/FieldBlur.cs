using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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

    /// <summary>
    /// Whether <paramref name="field"/>'s window isn't active. Then <paramref name="activated"/> runs once it's active again, and
    /// after the focus it gives back.
    /// </summary>
    public static bool WaitForWindow(TextBox field, Action activated)
    {
        if (InactiveWindow(field) is not { } window)
        {
            return false;
        }

        window.Activated += OnActivated;
        return true;

        void OnActivated(object? sender, EventArgs e)
        {
            window.Activated -= OnActivated;
            Dispatcher.UIThread.Post(activated, DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// The window <paramref name="field"/> is in, if it isn't active. For a field in a popup, the window it's over: a popup's own is
    /// never active.
    /// </summary>
    public static WindowBase? InactiveWindow(TextBox field)
    {
        var topLevel = TopLevel.GetTopLevel(field);
        while (topLevel is PopupRoot popup)
        {
            topLevel = popup.ParentTopLevel;
        }

        return topLevel is WindowBase { IsActive: false } window ? window : null;
    }
}
