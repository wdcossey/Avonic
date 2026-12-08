using System.Diagnostics;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avonic.Starter.Models;
using Avonic.Starter.ViewModels;

namespace Avonic.Components.Tests.Starter;

/// <summary>
/// When the task list writes <c>tasks.json</c> (#353): once the changes stop for <see cref="TasksViewModel.SaveDelay"/>, not at each
/// key typed in a task; at once when the app leaves; on another thread, one save after the other, the newest last.
/// </summary>
public class StarterSavingTests
{
    private static readonly TimeSpan Delay = TasksViewModel.SaveDelay;

    [AvaloniaFact]
    public void Typing_A_Title_Saves_Once_After_The_Delay_Not_Once_A_Key()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();
        var path = Path.Combine(data.Folder, "tasks.json");
        File.Delete(path); // The first run's tasks, saved at once: from here, a file is a save.
        var task = tasks.All[0];

        const string title = "Buy oat milk";
        for (var length = 1; length <= title.Length; length++)
        {
            task.Title = title[..length];
            Assert.False(File.Exists(path)); // Not written at the key.
        }

        // A change starts the wait again: a key each 250 ms or so, a second in all, and nothing written yet.
        for (var i = 0; i < 4; i++)
        {
            Thread.Sleep(Delay * 0.3);
            task.Notes += "x";
            RunTimers();
            Thread.Sleep(Delay * 0.2); // Time for a save the timer started, which writes on another thread.
            Assert.False(File.Exists(path));
        }

        Assert.True(WaitFor(() => File.Exists(path)), "saved after the delay");
        var saved = data.Store.LoadTasks()!;
        Assert.Equal(title, saved[0].Title);
        Assert.EndsWith("Undo.xxxx", saved[0].Notes, StringComparison.Ordinal);

        // Once: nothing more is written while nothing changes.
        File.Delete(path);
        Thread.Sleep(Delay * 2);
        RunTimers();
        tasks.SaveNow().Wait();
        Assert.False(File.Exists(path));
    }

    /// <summary>What the app does when it goes to the background or closes: a save waiting for the delay is written at once.</summary>
    [AvaloniaFact]
    public void A_Waiting_Save_Is_Written_At_Once_By_SaveNow()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();
        var task = tasks.All[0];

        task.Title = "Changed";
        Assert.NotEqual("Changed", data.Store.LoadTasks()![0].Title); // Waiting for the delay.

        var save = tasks.SaveNow();
        task.Title = "Changed again"; // After the save's copy: left for the next save.
        save.Wait();

        Assert.Equal("Changed", data.Store.LoadTasks()![0].Title);
        tasks.SaveNow().Wait();
        Assert.Equal("Changed again", data.Store.LoadTasks()![0].Title);

        // Saved, so the delay's save doesn't come as well.
        var path = Path.Combine(data.Folder, "tasks.json");
        File.Delete(path);
        Thread.Sleep(Delay * 2);
        RunTimers();
        tasks.SaveNow().Wait(); // Nothing waits: the last save, which a tick would have started.
        Assert.False(File.Exists(path));
    }

    /// <summary>Saves asked for one after another, quicker than each writes: none overlaps another, and the last one asked for wins.</summary>
    [AvaloniaFact]
    public void Saves_Never_Overlap_And_The_Newest_Is_Written_Last()
    {
        using var data = new StarterTestData();
        // Enough tasks that each save takes a while to write.
        data.Store.SaveTasks(Enumerable.Range(0, 2000).Select(i => new TodoItem { Title = $"Task {i}", Notes = new string('n', 200) }));
        var tasks = data.Tasks();
        tasks.Search = "matches none"; // An empty list to show again at each edit, so the edits come quicker than the saves.
        using var warnings = new Warnings(data.Folder);

        var saves = new List<Task>();
        for (var i = 0; i < 20; i++)
        {
            tasks.All[0].Title = $"Edit {i}";
            saves.Add(tasks.SaveNow());
        }

        Task.WaitAll(saves);

        Assert.Equal("Edit 19", data.Store.LoadTasks()![0].Title);
        Assert.Empty(warnings.Messages); // No save found the file in use by another.
        Assert.False(File.Exists(Path.Combine(data.Folder, "tasks.json.tmp")));
    }

    /// <summary>Runs the dispatcher's timers that are due: <c>RunJobs</c> looks at them only after running a job.</summary>
    private static void RunTimers()
    {
        Dispatcher.UIThread.Post(() => { });
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Runs the dispatcher until the condition holds, up to ten times the delay.</summary>
    private static bool WaitFor(Func<bool> condition)
    {
        var until = Stopwatch.StartNew();
        while (until.Elapsed < Delay * 10)
        {
            RunTimers();
            if (condition())
            {
                return true;
            }

            Thread.Sleep(10);
        }

        return false;
    }

    /// <summary>The warnings the store writes to <see cref="Trace"/> about files in one folder, while it's listening.</summary>
    private sealed class Warnings : TraceListener
    {
        private readonly string _folder;
        private readonly List<string> _messages = [];

        public Warnings(string folder)
        {
            _folder = folder;
            Trace.Listeners.Add(this);
        }

        public IReadOnlyList<string> Messages
        {
            get
            {
                lock (_messages)
                {
                    return _messages.ToList();
                }
            }
        }

        public override void Write(string? message) => WriteLine(message);

        public override void WriteLine(string? message)
        {
            if (message is not null && message.Contains(_folder, StringComparison.Ordinal))
            {
                lock (_messages)
                {
                    _messages.Add(message);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            Trace.Listeners.Remove(this);
            base.Dispose(disposing);
        }
    }
}
