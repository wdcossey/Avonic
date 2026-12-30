using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avonic.Starter.Models;
using Avonic.Starter.Services;
using Avonic.Starter.ViewModels;

namespace Avonic.Components.Tests.Starter;

/// <summary>The starter's view models: what the pages bind to, and what's saved.</summary>
public class StarterViewModelTests
{
    [AvaloniaFact]
    public void Settings_Are_Saved_And_Read_Back() => StarterStage.Run(theme =>
    {
        using var data = new StarterTestData();
        var settings = new SettingsViewModel(data.Store, theme)
        {
            Theme = "dark",
            PrimaryColor = "green",
            ConfirmDelete = false,
            RippleEffect = false,
        };

        var again = new SettingsViewModel(data.Store, theme);

        Assert.Equal("dark", again.Theme);
        Assert.Equal("green", again.PrimaryColor);
        Assert.Equal("Green", again.PrimaryColorName);
        Assert.False(again.ConfirmDelete);
        Assert.False(again.RippleEffect);
        Assert.True(again.Animated);
        Assert.Equal("green", Assert.Single(again.Swatches, s => s.IsSelected).Swatch.Key);
        Assert.Contains("\"Theme\": \"Dark\"", File.ReadAllText(Path.Combine(data.Folder, "settings.json")));
        _ = settings;
    });

    /// <summary>Animations and the ripple are Avonic's global config, set as the toggles change.</summary>
    [AvaloniaFact]
    public void Animations_And_Ripple_Go_To_AvonicConfig() => StarterStage.Run(theme =>
    {
        using var data = new StarterTestData();
        var settings = new SettingsViewModel(data.Store, theme);

        settings.Animated = false;
        settings.RippleEffect = false;

        Assert.False(AvonicConfig.Animated);
        Assert.False(AvonicConfig.RippleEffect);

        settings.Reset();

        Assert.True(AvonicConfig.Animated);
        Assert.True(AvonicConfig.RippleEffect);
        Assert.Equal("system", settings.Theme);
        Assert.Equal(AccentPalette.DefaultKey, settings.PrimaryColor);
    });

    /// <summary>
    /// Only the primary colour changes the application's resources, and the theme its variant: the other settings leave them alone,
    /// so a toggle's slide isn't restarted by them (#331).
    /// </summary>
    [AvaloniaFact]
    public void Only_The_Colour_Changes_The_Resources_And_The_Theme_The_Variant() => StarterStage.Run(theme =>
    {
        using var data = new StarterTestData();
        var settings = new SettingsViewModel(data.Store, theme);

        var variant = Application.Current!.ActualThemeVariant;
        var variants = 0;
        void Count(object? sender, EventArgs e) => variants++;
        Application.Current.ActualThemeVariantChanged += Count;
        Assert.Equal(0, StarterStage.ResourceChanges(() =>
        {
            settings.Animated = false;
            settings.RippleEffect = false;
            settings.ConfirmDelete = false;
            settings.Reset(); // Every setting back, the theme and the colour as they were.
        }));
        Application.Current.ActualThemeVariantChanged -= Count;
        Assert.Equal((0, variant), (variants, Application.Current.ActualThemeVariant));
        Assert.Equal(1, StarterStage.ResourceChanges(() => settings.PrimaryColor = "green"));
        Assert.Equal(0, StarterStage.ResourceChanges(() => settings.Theme = "dark"));
        Assert.True(theme.IsDark);
    });

    /// <summary>A swatch's command selects it: the primary changes, and only it is ticked.</summary>
    [AvaloniaFact]
    public void A_Swatch_Selects_Itself() => StarterStage.Run(theme =>
    {
        using var data = new StarterTestData();
        var settings = new SettingsViewModel(data.Store, theme);
        var orange = settings.Swatches.Single(s => s.Swatch.Key == "orange");

        orange.Select.Execute(null);

        Assert.Equal("orange", settings.PrimaryColor);
        Assert.Same(orange, Assert.Single(settings.Swatches, s => s.IsSelected));
    });

    /// <summary>A settings file that can't be read gives the defaults, and is saved over at the next change.</summary>
    [AvaloniaFact]
    public void A_Broken_Settings_File_Gives_The_Defaults() => StarterStage.Run(theme =>
    {
        using var data = new StarterTestData();
        File.WriteAllText(Path.Combine(data.Folder, "settings.json"), "{ not json");

        var settings = new SettingsViewModel(data.Store, theme);

        Assert.Equal("system", settings.Theme);
        settings.Theme = "light";
        Assert.Equal(ThemeMode.Light, data.Store.LoadSettings().Theme);
    });

    [AvaloniaFact]
    public void The_First_Run_Has_The_Sample_Tasks_And_Saves_What_Changes()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();

        Assert.Equal(TasksViewModel.SampleTasks().Count, tasks.Total);
        Assert.Equal(1, tasks.DoneCount);
        // Saved on the first run, so their times stay.
        Assert.Equal(tasks.All.Select(t => t.Model.Created), data.Store.LoadTasks()!.Select(t => t.Created));

        var added = tasks.Add("  Buy milk ", "", TodoPriority.High);
        tasks.All[1].Done = true;

        Assert.Same(added, tasks.Visible[0]);
        Assert.Equal("Buy milk", added.Title);
        var saved = data.Saved(tasks);
        Assert.Equal(tasks.Total, saved.Count);
        Assert.Equal("Buy milk", saved[0].Title);
        Assert.Equal(TodoPriority.High, saved[0].Priority);
        Assert.True(saved[1].Done);
        Assert.Equal(tasks.Total, data.Tasks().Total);
    }

    [AvaloniaFact]
    public void Filter_And_Search_Choose_What_Shows()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();

        tasks.Filter = "done";
        Assert.All(tasks.Visible, t => Assert.True(t.Done));
        Assert.Single(tasks.Visible);

        tasks.Filter = "active";
        Assert.Equal(tasks.Remaining, tasks.Visible.Count);

        tasks.Search = "swipe";
        var swipe = Assert.Single(tasks.Visible);
        Assert.Equal("Try a swipe", swipe.Title);

        // A task that stops matching the filter leaves the list at once.
        swipe.Done = true;
        Assert.Empty(tasks.Visible);
        Assert.True(tasks.IsEmpty);
        Assert.Equal("No tasks match “swipe”.", tasks.EmptyText);

        tasks.Filter = "all";
        tasks.Search = "";
        Assert.Equal(tasks.Total, tasks.Visible.Count);
        Assert.Equal(tasks.All, tasks.Visible);
    }

    /// <summary>
    /// Whatever changes, the list shows the tasks the filter and the search leave, in the tasks' order, and a task it still shows
    /// is never taken out and put back, so its row stays the same one.
    /// </summary>
    [AvaloniaFact]
    public void The_List_Changes_Only_By_The_Tasks_That_Come_And_Go()
    {
        using var data = new StarterTestData();
        data.Store.SaveTasks(StarterTestData.ManyTasks(60));
        var tasks = data.Tasks();
        var random = new Random(399);
        var changed = new List<TodoViewModel>();
        tasks.Visible.CollectionChanged += (_, e) =>
        {
            changed.AddRange((e.NewItems ?? Array.Empty<object>()).Cast<TodoViewModel>());
            changed.AddRange((e.OldItems ?? Array.Empty<object>()).Cast<TodoViewModel>());
        };
        var deleted = new Stack<TasksViewModel.DeletedTask>();

        for (var step = 0; step < 400; step++)
        {
            var before = tasks.Visible.ToList();
            changed.Clear();
            switch (random.Next(6))
            {
                case 0:
                    tasks.Filter = random.Next(3) switch { 0 => "all", 1 => "active", _ => "done" };
                    break;
                case 1:
                    tasks.Search = random.Next(3) switch { 0 => "", 1 => "notes", _ => $"{random.Next(10)}" };
                    break;
                case 2:
                    tasks.Add($"Added {step}", "", TodoPriority.Normal);
                    break;
                case 3:
                    deleted.Push(tasks.Delete(tasks.All[random.Next(tasks.Total)])!);
                    break;
                case 4 when deleted.Count > 0:
                    tasks.Restore(deleted.Pop());
                    break;
                default:
                    var task = tasks.All[random.Next(tasks.Total)];
                    task.Done = !task.Done;
                    break;
            }

            var expected = tasks.All
                .Where(t => tasks.Filter == "all" || t.Done == (tasks.Filter == "done"))
                .Where(t => t.Title.Contains(tasks.Search, StringComparison.CurrentCultureIgnoreCase)
                            || t.Notes.Contains(tasks.Search, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
            Assert.Equal(expected, tasks.Visible);
            Assert.Equal(before.Except(expected).Concat(expected.Except(before)).ToHashSet(), changed.ToHashSet());
            Assert.Equal(changed.Count, changed.Distinct().Count());
            Assert.Equal(tasks.All.Count(t => t.Done), tasks.DoneCount);
            Assert.Equal(tasks.Total - tasks.DoneCount, tasks.Remaining);
        }
    }

    [AvaloniaFact]
    public void Delete_And_Undo_Put_A_Task_Back_Where_It_Was()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();
        var third = tasks.All[2];

        var deleted = tasks.Delete(third);

        Assert.NotNull(deleted);
        Assert.DoesNotContain(third, tasks.Visible);
        Assert.Equal(TasksViewModel.SampleTasks().Count - 1, data.Saved(tasks).Count);
        // A second delete of the same task, as a double tap gives, finds nothing, and offers no Undo.
        Assert.Null(tasks.Delete(third));

        tasks.Restore(deleted);

        Assert.Same(third, tasks.All[2]);
        Assert.Same(third, tasks.Visible[2]);
        Assert.Equal(TasksViewModel.SampleTasks().Count, data.Saved(tasks).Count);
    }

    /// <summary>An Undo after the list has changed puts the task back before the one that followed it.</summary>
    [AvaloniaFact]
    public void Undo_After_Other_Changes_Goes_Before_The_Task_That_Followed()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();
        var third = tasks.All[2];
        var fourth = tasks.All[3];

        var deleted = tasks.Delete(third)!;
        tasks.Add("New on top", "", TodoPriority.Normal);
        tasks.Delete(tasks.All[1]);

        tasks.Restore(deleted);

        var order = tasks.All.ToList();
        Assert.Equal(order.IndexOf(fourth) - 1, order.IndexOf(third));
    }

    /// <summary>Once the tasks are started again, an Undo from before puts nothing back.</summary>
    [AvaloniaFact]
    public void Undo_After_Starting_Again_Does_Nothing()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();
        var deleted = tasks.Delete(tasks.All[0])!;

        tasks.ResetToSamples();
        tasks.Restore(deleted);

        Assert.Equal(TasksViewModel.SampleTasks().Count, tasks.Total);
        Assert.DoesNotContain(deleted.Task, tasks.All);
    }

    /// <summary>A hand-edited file with a null task or a null title loads, without them.</summary>
    [AvaloniaFact]
    public void Nulls_In_The_Tasks_File_Are_Read_As_Nothing()
    {
        using var data = new StarterTestData();
        File.WriteAllText(Path.Combine(data.Folder, "tasks.json"), """[ null, { "Title": null, "Notes": null }, { "Title": "Kept" } ]""");

        var tasks = data.Tasks();

        Assert.Equal(2, tasks.Total);
        Assert.Equal("", tasks.All[0].Title);
        Assert.Equal("Untitled", tasks.All[0].ListTitle);
        Assert.Equal("Kept", tasks.All[1].ListTitle);
        tasks.Search = "kept";
        Assert.Single(tasks.Visible);
    }

    [AvaloniaFact]
    public void Counts_Follow_The_Tasks()
    {
        using var data = new StarterTestData();
        var tasks = data.Tasks();
        var changed = new List<string?>();
        tasks.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        foreach (var task in tasks.All)
        {
            task.Done = true;
        }

        Assert.Equal(1.0, tasks.Progress);
        Assert.Equal(0, tasks.Remaining);
        Assert.False(tasks.HasRemaining);
        Assert.Equal($"All {tasks.Total} done", tasks.Summary);
        Assert.Contains(nameof(TasksViewModel.Progress), changed);
        Assert.Contains(nameof(TasksViewModel.HasRemaining), changed);
    }

    [AvaloniaFact]
    public void The_New_Task_Form_Shows_Its_Error_Only_Once_Saved_Without_A_Title()
    {
        var form = new NewTaskViewModel();

        Assert.False(form.ShowError);
        Assert.False(form.TrySave());
        Assert.True(form.ShowError);

        form.Title = "Call Sam";
        form.Priority = "high";

        Assert.False(form.ShowError);
        Assert.True(form.TrySave());
        Assert.Equal(TodoPriority.High, form.PriorityValue);
    }
}
