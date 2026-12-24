using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;

namespace Avonic.Starter.Views;

public partial class HomePage : UserControl
{
    public HomePage() => InitializeComponent();

    private void OnSettings(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            _ = this.FindAncestorOfType<AvonicNav>()?.Push(new SettingsPage { DataContext = model.Settings });
        }
    }
}
