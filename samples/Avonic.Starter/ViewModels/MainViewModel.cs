using Avonic.Starter.Services;

namespace Avonic.Starter.ViewModels;

/// <summary>The app's view models, made once by <see cref="App"/>: one for each tab, the home page reading the tasks' counts.</summary>
public sealed class MainViewModel
{
    public MainViewModel(JsonStore store, ThemeService? theme)
    {
        Settings = new SettingsViewModel(store, theme);
        Tasks = new TasksViewModel(store) { ConfirmDelete = () => Settings.ConfirmDelete };
    }

    public TasksViewModel Tasks { get; }

    public SettingsViewModel Settings { get; }
}
