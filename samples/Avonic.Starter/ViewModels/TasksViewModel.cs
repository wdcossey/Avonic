using System.Collections.ObjectModel;
using Avalonia.Threading;
using Avonic.Starter.Models;
using Avonic.Starter.Services;

namespace Avonic.Starter.ViewModels;

/// <summary>
/// The task list: every task, the ones the filter and the search leave to show, and the counts the home page shows. A change is
/// saved <see cref="SaveDelay"/> after the last one, so typing a title writes the file once, not once a key; and at once, by
/// <see cref="SaveNow"/>, when the app goes to the background or closes.
/// </summary>
public sealed class TasksViewModel : ObservableObject
{
    /// <summary>How long after the last change the tasks are saved.</summary>
    public static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly JsonStore _store;
    private readonly List<TodoViewModel> _all = [];
    private readonly DispatcherTimer _saveTimer = new() { Interval = SaveDelay };
    private Task _saving = Task.CompletedTask;
    private string _filter = "all";
    private string _search = "";
    private int _generation;

    public TasksViewModel(JsonStore store)
    {
        _store = store;
        _saveTimer.Tick += (_, _) => SaveNow();
        var saved = store.LoadTasks();
        Load(saved ?? SampleTasks());
        Refilter();
        if (saved is null)
        {
            // The first run's tasks, saved at once, so they keep the time they were added.
            store.SaveTasks(_all.Select(t => t.Model));
        }
    }

    /// <summary>What the list shows, in order: the filter's tasks whose title or notes have the search in them.</summary>
    public ObservableCollection<TodoViewModel> Visible { get; } = [];

    public IReadOnlyList<TodoViewModel> All => _all;

    /// <summary>Whether deleting a task asks first: the setting, which the settings' view model has.</summary>
    public Func<bool> ConfirmDelete { get; init; } = () => true;

    /// <summary>The segment's value: <c>all</c>, <c>active</c> or <c>done</c>.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value ?? "all"))
            {
                Refilter();
            }
        }
    }

    /// <summary>The searchbar's value.</summary>
    public string Search
    {
        get => _search;
        set
        {
            if (Set(ref _search, value ?? ""))
            {
                Refilter();
            }
        }
    }

    public int Total => _all.Count;

    /// <summary>How many are done: counted once a change, as the rest of the counts are worked out from it.</summary>
    public int DoneCount { get; private set; }

    public int Remaining => Total - DoneCount;

    /// <summary>Whether any task is left, for the tab's badge.</summary>
    public bool HasRemaining => Remaining > 0;

    /// <summary>The share done, 0 to 1, for a progress bar.</summary>
    public double Progress => Total == 0 ? 0 : (double)DoneCount / Total;

    public string Summary => Total == 0
        ? "No tasks yet"
        : Remaining == 0 ? $"All {Total} done" : $"{DoneCount} of {Total} done, {Remaining} to go";

    public bool IsEmpty => Visible.Count == 0;

    public string EmptyText => Total == 0
        ? "Nothing to do. Tap + to add a task."
        : Search.Length > 0 ? $"No tasks match “{Search}”." : "No tasks here.";

    public TodoViewModel Add(string title, string notes, TodoPriority priority)
    {
        var task = Wrap(new TodoItem { Title = title.Trim(), Notes = notes.Trim(), Priority = priority });
        _all.Insert(0, task);
        Changed();
        return task;
    }

    /// <summary>
    /// Takes the task out, and returns what <see cref="Restore"/> needs to put it back, or null if it wasn't in the list (deleted
    /// already).
    /// </summary>
    public DeletedTask? Delete(TodoViewModel task)
    {
        var index = _all.IndexOf(task);
        if (index < 0)
        {
            return null;
        }

        var next = index + 1 < _all.Count ? _all[index + 1] : null;
        _all.RemoveAt(index);
        Changed();
        return new DeletedTask(task, next, index, _generation);
    }

    /// <summary>
    /// Puts a deleted task back where it was, an Undo: before the task that followed it, if that's still there, else at its old
    /// place. Nothing, once the list has been started again since.
    /// </summary>
    public void Restore(DeletedTask deleted)
    {
        if (deleted.Generation != _generation || _all.Contains(deleted.Task))
        {
            return;
        }

        var at = deleted.Next is { } next && _all.IndexOf(next) is >= 0 and var nextIndex ? nextIndex : Math.Min(deleted.Index, _all.Count);
        _all.Insert(at, deleted.Task);
        Changed();
    }

    /// <summary>Replaces every task with the ones the app starts with.</summary>
    public void ResetToSamples()
    {
        _generation++;
        _all.Clear();
        Load(SampleTasks());
        Changed();
    }

    private void Load(IEnumerable<TodoItem?> tasks)
    {
        // A hand-edited file can hold a null task, or a null title or notes.
        foreach (var task in tasks.OfType<TodoItem>())
        {
            task.Title ??= "";
            task.Notes ??= "";
            _all.Add(Wrap(task));
        }

        CountDone();
    }

    private TodoViewModel Wrap(TodoItem item) => new(item, OnTaskChanged);

    private void OnTaskChanged(TodoViewModel task) => Changed();

    /// <summary>
    /// Saves the changes now, if any are waiting for <see cref="SaveDelay"/>: what the app does when it goes to the background or
    /// closes. The file is written on another thread; the task returned ends once it's written (or, with nothing waiting, once the
    /// last save is).
    /// </summary>
    public Task SaveNow()
    {
        if (!_saveTimer.IsEnabled)
        {
            return _saving;
        }

        _saveTimer.Stop();
        // Copies, taken here on the UI thread, so the edits that follow don't change what's being written.
        var tasks = _all.Select(t => t.Model.Copy()).ToList();
        // After the save before it: two never write at once, and the newest is written last.
        _saving = _saving.ContinueWith(_ => _store.SaveTasks(tasks), TaskScheduler.Default);
        return _saving;
    }

    /// <summary>Saves after <see cref="SaveDelay"/>, shows the list again and tells the counts' bindings.</summary>
    private void Changed()
    {
        // Started again at each change, so the save comes once the changes stop.
        _saveTimer.Stop();
        _saveTimer.Start();
        CountDone();
        Refilter();
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(DoneCount));
        OnPropertyChanged(nameof(Remaining));
        OnPropertyChanged(nameof(HasRemaining));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(Summary));
    }

    private void CountDone() => DoneCount = _all.Count(t => t.Done);

    private void Refilter()
    {
        var shown = _all.Where(t => Filter switch
        {
            "active" => !t.Done,
            "done" => t.Done,
            _ => true,
        }).Where(t => Search.Length == 0
                      || t.Title.Contains(Search, StringComparison.CurrentCultureIgnoreCase)
                      || t.Notes.Contains(Search, StringComparison.CurrentCultureIgnoreCase)).ToList();

        // In place, so a row the filter keeps keeps its container (and a checkbox its animation). First out with the tasks that
        // no longer show, by a set, as this runs at each key typed in the searchbar or in a task's title.
        var keep = shown.ToHashSet();
        for (var i = Visible.Count - 1; i >= 0; i--)
        {
            if (!keep.Contains(Visible[i]))
            {
                Visible.RemoveAt(i);
            }
        }

        // What's left is in the same order as what should show, as tasks are added and taken out but never change places. So where
        // the two differ, a task is missing. (An app that sorts its list has to move the ones that are there.)
        for (var i = 0; i < shown.Count; i++)
        {
            if (i >= Visible.Count || Visible[i] != shown[i])
            {
                Visible.Insert(i, shown[i]);
            }
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
    }

    /// <summary>A deleted task and where it was, for an Undo.</summary>
    public sealed record DeletedTask(TodoViewModel Task, TodoViewModel? Next, int Index, int Generation);

    /// <summary>What a first run shows, so the list has something to try a swipe on.</summary>
    public static List<TodoItem> SampleTasks()
    {
        var now = DateTimeOffset.Now;
        return
        [
            new() { Title = "Try a swipe", Notes = "Swipe a task to the left to delete it, then Undo.", Priority = TodoPriority.High, Created = now },
            new() { Title = "Pick a primary colour", Notes = "Settings, Appearance: the whole app follows it.", Created = now.AddMinutes(-5) },
            new() { Title = "Turn the lights off", Notes = "Settings, Theme: Dark, or System to follow the device.", Created = now.AddMinutes(-10) },
            new() { Title = "Add a task", Notes = "The + button opens a form in a modal.", Created = now.AddMinutes(-15) },
            new() { Title = "Pull to refresh", Notes = "Pull the list down from the top.", Priority = TodoPriority.Low, Created = now.AddMinutes(-20) },
            new() { Title = "Read the starter's README", Notes = "samples/Avonic.Starter/README.md: how to make it your own.", Priority = TodoPriority.Low, Done = true, Created = now.AddHours(-1) },
        ];
    }
}
