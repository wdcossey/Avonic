using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;

namespace Avonic.Starter.Views;

public partial class NewTaskForm : UserControl
{
    public NewTaskForm() => InitializeComponent();

    private void OnCancel(object? sender, RoutedEventArgs e) => _ = this.FindAncestorOfType<AvonicModal>()?.Dismiss(null, "cancel");

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not NewTaskViewModel form)
        {
            return;
        }

        if (form.TrySave())
        {
            _ = this.FindAncestorOfType<AvonicModal>()?.Dismiss(form, "confirm");
        }
    }
}
