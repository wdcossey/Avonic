using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;

namespace Avonic.Starter.Views;

public partial class TaskPage : UserControl
{
    public TaskPage() => InitializeComponent();

    /// <summary>Deletes the task, and goes back to the list once it's gone.</summary>
    private async void OnDelete(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TodoViewModel task || this.FindAncestorOfType<AvonicNav>() is not { } nav
            || nav.DataContext is not TasksViewModel tasks)
        {
            return;
        }

        // Back first, so the toast's Undo shows over the list it puts the task back in.
        if (!tasks.ConfirmDelete() || await ConfirmFirst(task))
        {
            await nav.Pop();
            await TaskActions.Delete(nav, tasks, task, confirmed: true);
        }
    }

    private async Task<bool> ConfirmFirst(TodoViewModel task)
    {
        if (TopLevel.GetTopLevel(this) is not { } top)
        {
            return false;
        }

        var alert = TaskActions.DeleteAlert(task);
        await alert.Present(top);
        return (await alert.OnDidDismiss()).Role == "destructive";
    }
}
