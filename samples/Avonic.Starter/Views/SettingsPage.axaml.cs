using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;

namespace Avonic.Starter.Views;

public partial class SettingsPage : UserControl
{
    public SettingsPage() => InitializeComponent();

    private SettingsViewModel? Model => DataContext as SettingsViewModel;

    private void OnAbout(object? sender, RoutedEventArgs e) => _ = this.FindAncestorOfType<AvonicNav>()?.Push(new AboutPage { DataContext = Model });

    private async void OnResetSettings(object? sender, RoutedEventArgs e)
    {
        if (Model is { } model && await Confirm("Reset settings?", "The theme, the colour and every toggle go back to how they started.", "Reset"))
        {
            model.Reset();
        }
    }

    //#if (app)
    private async void OnResetTasks(object? sender, RoutedEventArgs e)
    {
        // The tasks' view model is the main view's, beside this one.
        if (this.FindAncestorOfType<MainView>()?.DataContext is MainViewModel main
            && await Confirm("Start the tasks again?", "Every task is replaced by the ones the app starts with.", "Start again"))
        {
            main.Tasks.ResetToSamples();
        }
    }

    //#endif
    /// <summary>An alert with Cancel and a destructive button: true if that was tapped.</summary>
    private async Task<bool> Confirm(string header, string message, string action)
    {
        if (TopLevel.GetTopLevel(this) is not { } top)
        {
            return false;
        }

        var alert = new AvonicAlert
        {
            Header = header,
            Message = message,
            Buttons = [new AlertButton { Text = "Cancel", Role = "cancel" }, new AlertButton { Text = action, Role = "destructive" }],
        };
        await alert.Present(top);
        return (await alert.OnDidDismiss()).Role == "destructive";
    }
}
