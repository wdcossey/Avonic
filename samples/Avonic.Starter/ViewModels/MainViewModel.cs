using Avonic.Starter.Services;

namespace Avonic.Starter.ViewModels;

/// <summary>The app's view models, made once by <see cref="App"/>.</summary>
public sealed class MainViewModel
{
    public MainViewModel(JsonStore store, ThemeService? theme)
    {
        Settings = new SettingsViewModel(store, theme);
        //#if (app)
        Tasks = new TasksViewModel(store) { ConfirmDelete = () => Settings.ConfirmDelete };
        //#endif
    }

    //#if (app)
    /// <summary>The tasks, whose counts the home page reads too.</summary>
    public TasksViewModel Tasks { get; }

    //#endif
    public SettingsViewModel Settings { get; }
}
