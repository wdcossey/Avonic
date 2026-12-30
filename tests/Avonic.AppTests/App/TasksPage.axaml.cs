using Avalonia.Controls;
using Avalonia.Interactivity;
using Avonic.Components.Controls;

namespace MyApp;

public partial class TasksPage : UserControl
{
    public TasksPage() => InitializeComponent();

    private void OnAdd(object? sender, RoutedEventArgs e)
    {
        Tasks.Items.Add(new AvonicItem { Content = new AvonicLabel { Content = NewTask.Value } });
        _ = new AvonicToast { Message = "Added", Duration = 2000 }.Present(TopLevel.GetTopLevel(this)!);
    }

    private void OnClear(object? sender, RoutedEventArgs e)
    {
        var alert = new AvonicAlert
        {
            Header = "Clear every task?",
            Buttons =
            [
                new AlertButton { Text = "Cancel", Role = "cancel" },
                new AlertButton { Text = "Clear", Handler = _ => { Tasks.Items.Clear(); return true; } },
            ],
        };
        _ = alert.Present(TopLevel.GetTopLevel(this)!);
    }

    private void OnSearch(object? sender, RoutedEventArgs e)
    {
        foreach (var item in Tasks.Items.OfType<AvonicItem>())
        {
            item.IsVisible = item.Content is AvonicLabel { Content: string task }
                && task.Contains(Search.Value ?? "", StringComparison.OrdinalIgnoreCase);
        }
    }
}
