using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avonic.Components;
using Avonic.Starter.Services;
using Avonic.Starter.ViewModels;
using Avonic.Starter.Views;

namespace Avonic.Starter;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // No lifetime: a headless test has started the app. It shows its own windows, and mustn't read or save the user's data.
        if (ApplicationLifetime is null)
        {
            base.OnFrameworkInitializationCompleted();
            return;
        }

        // Android's back leaves the app when nothing in it takes the press (an open overlay, a menu, a page to go back to).
        AvonicConfig.HandleUnclaimedBack = false;

        // Made once and shared by every window or activity: the saved settings apply before the first frame.
        var model = new MainViewModel(new JsonStore(JsonStore.DefaultFolder), new ThemeService(this));

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = model };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
        {
            // Android: a view for each activity, as Avalonia recommends.
            activity.MainViewFactory = () => new MainView { DataContext = model };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = new MainView { DataContext = model };
        }

        //#if (app)
        // The tasks are saved a moment after the last change: what's waiting is saved at once when the app goes to the background
        // (Android: its activity stops) or closes (the desktop). Waited for, both: once the activity has stopped, the system may
        // end the process without telling it, and on the desktop the process ends once Exit returns.
        if (this.TryGetFeature<IActivatableLifetime>() is { } activatable)
        {
            activatable.Deactivated += (_, e) =>
            {
                if (e.Kind == ActivationKind.Background)
                {
                    model.Tasks.SaveNow().Wait();
                }
            };
        }

        if (ApplicationLifetime is IControlledApplicationLifetime controlled)
        {
            controlled.Exit += (_, _) => model.Tasks.SaveNow().Wait();
        }

        //#endif
        base.OnFrameworkInitializationCompleted();
    }
}
