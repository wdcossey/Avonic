using Avalonia.Controls;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;

namespace Avonic.Starter.Views;

/// <summary>
/// What the list and a task's page both do, with overlays made in code, as Ionic's <c>modalController</c>,
/// <c>alertController</c> and <c>toastController</c> make them: the add form in a modal, a delete's alert, and a toast whose Undo
/// takes it back.
/// </summary>
public static class TaskActions
{
    /// <summary>Opens the new task form, and adds what it saves.</summary>
    public static async Task Add(Control from, TasksViewModel tasks)
    {
        if (TopLevel.GetTopLevel(from) is not { } top)
        {
            return;
        }

        var form = new NewTaskViewModel();
        var modal = new AvonicModal { Content = new NewTaskForm { DataContext = form } };
        await modal.Present(top);
        var result = await modal.OnDidDismiss();
        if (result.Role == "confirm")
        {
            tasks.Add(form.Title, form.Notes, form.PriorityValue);
            await Toast(top, "Task added");
        }
    }

    /// <summary>Deletes the task, after an alert if the setting asks for one, with Undo in a toast. True if it was deleted.</summary>
    /// <param name="confirmed">True when the caller has asked already.</param>
    public static async Task<bool> Delete(Control from, TasksViewModel tasks, TodoViewModel task, bool confirmed = false)
    {
        if (TopLevel.GetTopLevel(from) is not { } top)
        {
            return false;
        }

        if (!confirmed && tasks.ConfirmDelete())
        {
            var alert = DeleteAlert(task);
            await alert.Present(top);
            if ((await alert.OnDidDismiss()).Role != "destructive")
            {
                return false;
            }
        }

        if (tasks.Delete(task) is not { } deleted)
        {
            return false;
        }

        if (await Toast(top, "Task deleted", "Undo"))
        {
            tasks.Restore(deleted);
        }

        return true;
    }

    /// <summary>The alert that asks before a delete: its Delete button's role is <c>destructive</c>.</summary>
    public static AvonicAlert DeleteAlert(TodoViewModel task) => new()
    {
        Header = "Delete task?",
        Message = $"“{task.Title}” will be deleted.",
        Buttons = [new AlertButton { Text = "Cancel", Role = "cancel" }, new AlertButton { Text = "Delete", Role = "destructive" }],
    };

    /// <summary>A toast above the tab bar, with a button if <paramref name="action"/> is given. True if the button was tapped.</summary>
    private static async Task<bool> Toast(TopLevel top, string message, string? action = null)
    {
        var toast = new AvonicToast
        {
            Message = message,
            Duration = 2500,
            // Above the tab bar, as Ionic's docs anchor a toast in a tabs app: the name of MainView's tab bar.
            PositionAnchor = "TabBar",
            Buttons = action is null ? [] : [new ToastButton { Text = action, Role = "undo" }],
        };
        await toast.Present(top);
        return (await toast.OnDidDismiss()).Role == "undo";
    }
}
