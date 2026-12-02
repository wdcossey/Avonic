using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Avonic.Starter.Views;

public partial class HomePage : UserControl
{
    /// <summary>Avonic's repository, with every component's page and docs.</summary>
    public static readonly Uri Repository = new("https://github.com/wdcossey/Avonic");

    public HomePage() => InitializeComponent();

    private void OnTasks(object? sender, RoutedEventArgs e) => this.FindAncestorOfType<AvonicTabs>()?.Select("tasks");

    private void OnSettings(object? sender, RoutedEventArgs e) => this.FindAncestorOfType<AvonicTabs>()?.Select("settings");

    private async void OnRepository(object? sender, RoutedEventArgs e)
    {
        // The system's browser, through Avalonia's launcher: on a desktop and on Android alike.
        if (TopLevel.GetTopLevel(this)?.Launcher is { } launcher)
        {
            await launcher.LaunchUriAsync(Repository);
        }
    }
}
