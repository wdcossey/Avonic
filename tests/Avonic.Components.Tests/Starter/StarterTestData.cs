using Avonic.Starter.Models;
using Avonic.Starter.Services;
using Avonic.Starter.ViewModels;

namespace Avonic.Components.Tests.Starter;

/// <summary>
/// A folder of its own for a test's settings and tasks, deleted when it's done. The task lists made by <see cref="Tasks"/> and
/// <see cref="Main"/> save what's waiting first, as the app does when it closes, so no save comes after the folder is gone.
/// </summary>
internal sealed class StarterTestData : IDisposable
{
    private readonly List<TasksViewModel> _tasks = [];

    public StarterTestData() => Directory.CreateDirectory(Folder);

    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "avonic-starter-tests", Guid.NewGuid().ToString("N"));

    public JsonStore Store => new(Folder);

    /// <summary>A task list on this folder.</summary>
    public TasksViewModel Tasks() => Track(new TasksViewModel(Store));

    /// <summary>The app's view models on this folder.</summary>
    public MainViewModel Main(ThemeService? theme)
    {
        var model = new MainViewModel(Store, theme);
        Track(model.Tasks);
        return model;
    }

    /// <summary>Tasks named <c>Task 0</c> on: every third done, every second with notes, so the rows have two heights.</summary>
    public static List<TodoItem> ManyTasks(int count) => Enumerable.Range(0, count)
        .Select(i => new TodoItem { Title = $"Task {i}", Notes = i % 2 == 0 ? $"Notes {i}" : "", Done = i % 3 == 0 })
        .ToList();

    /// <summary>The tasks as saved, once what's waiting is written.</summary>
    public List<TodoItem> Saved(TasksViewModel tasks)
    {
        tasks.SaveNow().Wait();
        return Store.LoadTasks()!;
    }

    public void Dispose()
    {
        foreach (var tasks in _tasks)
        {
            tasks.SaveNow().Wait();
        }

        try
        {
            Directory.Delete(Folder, recursive: true);
        }
        catch (IOException)
        {
            // Left for the system's temp cleaning.
        }
    }

    private TasksViewModel Track(TasksViewModel tasks)
    {
        _tasks.Add(tasks);
        return tasks;
    }
}
