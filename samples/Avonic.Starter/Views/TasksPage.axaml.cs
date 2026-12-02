using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;

namespace Avonic.Starter.Views;

public partial class TasksPage : UserControl
{
    public TasksPage() => InitializeComponent();

    private TasksViewModel? Model => DataContext as TasksViewModel;

    /// <summary>The task tapped, pushed on the nav as its view model: the nav's data template makes its page.</summary>
    private void OnOpen(object? sender, RoutedEventArgs e)
    {
        if (sender is AvonicItem { DataContext: TodoViewModel task } && this.FindAncestorOfType<AvonicNav>() is { } nav)
        {
            _ = nav.Push(task);
        }
    }

    /// <summary>
    /// A press on a task's checkbox stops there, so the row around it, a button item, doesn't open the task as well: the checkbox
    /// still ticks. In Ionic a click on a checkbox in a button item reaches the item too, and an app stops it the same way, with
    /// <c>(click)="$event.stopPropagation()"</c> on the checkbox.
    /// </summary>
    private void OnCheckboxPressed(object? sender, PointerPressedEventArgs e) => e.Handled = true;

    private async void OnDelete(object? sender, RoutedEventArgs e)
    {
        if (sender is not AvonicItemOption { DataContext: TodoViewModel task } option || Model is not { } model)
        {
            return;
        }

        option.FindAncestorOfType<AvonicItemSliding>()?.Close();
        await TaskActions.Delete(this, model, task);
    }

    private async void OnAdd(object? sender, RoutedEventArgs e)
    {
        if (Model is { } model)
        {
            await TaskActions.Add(this, model);
        }
    }

    /// <summary>
    /// A refresh: where an app would fetch its data again. The tasks are on the device already, so this waits a moment, for the
    /// spinner to show, and completes.
    /// </summary>
    private async void OnRefresh(object? sender, RefresherEventArgs e)
    {
        await Task.Delay(800);
        e.Complete();
    }
}
