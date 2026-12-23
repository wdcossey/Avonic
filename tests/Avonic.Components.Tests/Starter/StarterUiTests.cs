using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.Services;
using Avonic.Starter.ViewModels;
using Avonic.Starter.Views;

namespace Avonic.Components.Tests.Starter;

/// <summary>The starter's pages as a user meets them: each tab with its view model, a task pushed, added, deleted and put back, and the settings' theme and colour.</summary>
public class StarterUiTests
{
    [AvaloniaFact]
    public void Each_Tab_Shows_Its_Page_With_Its_View_Model() => Run((view, model, scene, clock) =>
    {
        Assert.Equal("home", view.AppTabs.GetSelected());
        Assert.Single(view.GetVisualDescendants().OfType<HomePage>(), p => p.IsEffectivelyVisible);

        view.AppTabs.Select("tasks");
        Advance(clock, 100);
        var tasks = Assert.IsType<TasksPage>(view.Tasks.GetActive()?.Element);
        Assert.Same(model.Tasks, tasks.DataContext);
        Assert.Equal(model.Tasks.Visible.Count, tasks.GetVisualDescendants().OfType<AvonicItemSliding>().Count());
        var badge = Assert.Single(view.GetVisualDescendants().OfType<AvonicBadge>(), b => b.FindAncestorOfType<AvonicTabButton>() is not null);
        Assert.Equal(model.Tasks.Remaining, badge.Content);

        view.AppTabs.Select("settings");
        Advance(clock, 100);
        var settings = Assert.IsType<SettingsPage>(view.Settings.GetActive()?.Element);
        Assert.Same(model.Settings, settings.DataContext);
    });

    /// <summary>A tap on a task pushes its page, as its view model through the nav's data template, with a back button.</summary>
    [AvaloniaFact]
    public void A_Tapped_Task_Is_Pushed_And_An_Edit_There_Shows_In_The_List() => Run((view, model, scene, clock) =>
    {
        view.AppTabs.Select("tasks");
        Advance(clock, 100);
        var first = model.Tasks.Visible[0];
        var item = view.Tasks.GetVisualDescendants().OfType<AvonicItem>().First(i => i.DataContext == first);

        item.RaiseEvent(new RoutedEventArgs(AvonicItem.ClickEvent));
        Advance(clock, 600);

        Assert.Equal(2, view.Tasks.GetLength());
        var page = Assert.IsType<TaskPage>(view.Tasks.GetActive()?.Element);
        Assert.Same(first, page.DataContext);
        Assert.True(page.GetVisualDescendants().OfType<AvonicBackButton>().Single().IsEffectivelyVisible, "No back button");

        var title = page.GetVisualDescendants().OfType<AvonicInput>().First();
        title.Value = "Try two swipes";
        Assert.Equal("Try two swipes", first.Title);

        _ = view.Tasks.Pop();
        Advance(clock, 600);
        var row = view.Tasks.GetVisualDescendants().OfType<AvonicItem>().First(i => i.DataContext == first);
        Assert.Contains(row.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Try two swipes");
    });

    /// <summary>
    /// A task's row is a button item with a checkbox in its start slot: a tap on the checkbox ticks the task, and stays on the list;
    /// a tap on the rest of the row opens it. Ionic counts such an item as having more than one input, so neither takes the other's.
    /// </summary>
    [AvaloniaFact]
    public void A_Tap_On_The_Checkbox_Ticks_The_Task_And_One_Beside_It_Opens_It() => Run((view, model, scene, clock) =>
    {
        view.AppTabs.Select("tasks");
        Advance(clock, 100);
        var first = model.Tasks.Visible[0];
        var item = view.Tasks.GetVisualDescendants().OfType<AvonicItem>().First(i => i.DataContext == first);
        var checkbox = item.GetVisualDescendants().OfType<AvonicCheckbox>().Single();
        Assert.False(first.Done);

        Tap(scene, checkbox, checkbox.Bounds.Width / 2);
        Advance(clock, 600);

        Assert.True(first.Done);
        Assert.Equal(1, view.Tasks.GetLength());

        var label = item.GetVisualDescendants().OfType<AvonicLabel>().Single();
        Tap(scene, label, label.Bounds.Width / 2);
        Advance(clock, 600);

        Assert.True(first.Done);
        Assert.Equal(2, view.Tasks.GetLength());
        Assert.Same(first, view.Tasks.GetActive()?.Element?.DataContext);
    });

    internal static void Tap(Scene scene, Control control, double x)
    {
        var point = control.TranslatePoint(new Point(x, control.Bounds.Height / 2), scene.Window)!.Value;
        scene.Window.MouseDown(point, MouseButton.Left);
        scene.Window.MouseUp(point, MouseButton.Left);
    }

    /// <summary>The fab opens the form in a modal; Save with no title shows the error, with one adds the task with a toast.</summary>
    [AvaloniaFact]
    public void The_Fab_Adds_A_Task_Through_A_Modal() => Run((view, model, scene, clock) =>
    {
        view.AppTabs.Select("tasks");
        Advance(clock, 100);
        var count = model.Tasks.Total;
        var fab = Assert.Single(view.Tasks.GetVisualDescendants().OfType<AvonicFabButton>());

        fab.RaiseEvent(new RoutedEventArgs(AvonicFabButton.ClickEvent));
        Advance(clock, 700);

        var modal = Assert.Single(scene.Window.GetVisualDescendants().OfType<AvonicModal>(), m => m.IsVisible);
        var form = Assert.Single(modal.GetVisualDescendants().OfType<NewTaskForm>());
        var save = form.GetVisualDescendants().OfType<AvonicButton>().Single(b => b.Name == "SaveButton");
        var input = form.GetVisualDescendants().OfType<AvonicInput>().Single(i => i.Name == "TitleInput");

        save.RaiseEvent(new RoutedEventArgs(AvonicButton.ClickEvent));
        Advance(clock, 100);
        Assert.True(input.Classes.Contains("ion-invalid") && input.Classes.Contains("ion-touched"));
        Assert.True(modal.IsVisible);

        input.Value = "Water the plants";
        Dispatcher.UIThread.RunJobs();
        // A title takes the error away at once, before the next Save.
        Assert.DoesNotContain("ion-invalid", input.Classes);
        save.RaiseEvent(new RoutedEventArgs(AvonicButton.ClickEvent));
        Advance(clock, 700);

        Assert.Null(TopLevel.GetTopLevel(modal));
        Assert.Equal(count + 1, model.Tasks.Total);
        Assert.Equal("Water the plants", model.Tasks.Visible[0].Title);
        var toast = Assert.Single(scene.Window.GetVisualDescendants().OfType<AvonicToast>(), t => t.IsVisible);
        Assert.Equal("Task added", toast.Message);
    });

    /// <summary>Delete asks first, as the setting is on by default; the toast's Undo puts the task back where it was.</summary>
    [AvaloniaFact]
    public void Delete_Asks_And_Undo_Puts_The_Task_Back() => Run((view, model, scene, clock) =>
    {
        view.AppTabs.Select("tasks");
        Advance(clock, 100);
        var second = model.Tasks.Visible[1];
        var sliding = view.Tasks.GetVisualDescendants().OfType<AvonicItemSliding>().First(s => s.DataContext == second);
        sliding.Open(ItemOptionsSide.End);
        Advance(clock, 500);
        var delete = Assert.Single(sliding.GetVisualDescendants().OfType<AvonicItemOption>());

        delete.RaiseEvent(new RoutedEventArgs(AvonicItemOption.ClickEvent));
        Advance(clock, 500);

        var alert = Assert.Single(scene.Window.GetVisualDescendants().OfType<AvonicAlert>(), a => a.IsVisible);
        Assert.Equal("Delete task?", alert.Header);
        Assert.Contains(second, model.Tasks.Visible);

        _ = alert.Dismiss(null, "destructive");
        Advance(clock, 700);

        Assert.DoesNotContain(second, model.Tasks.Visible);
        var toast = Assert.Single(scene.Window.GetVisualDescendants().OfType<AvonicToast>(), t => t.IsVisible);
        Assert.Equal(["Undo"], toast.Buttons!.Select(b => b.Text));

        _ = toast.Dismiss(null, "undo");
        Advance(clock, 700);

        Assert.Same(second, model.Tasks.Visible[1]);
    });

    /// <summary>With the setting off, a delete goes at once, with the toast.</summary>
    [AvaloniaFact]
    public void Delete_Without_Asking_When_The_Setting_Is_Off() => Run((view, model, scene, clock) =>
    {
        model.Settings.ConfirmDelete = false;
        view.AppTabs.Select("tasks");
        Advance(clock, 100);
        var first = model.Tasks.Visible[0];
        var sliding = view.Tasks.GetVisualDescendants().OfType<AvonicItemSliding>().First(s => s.DataContext == first);
        sliding.Open(ItemOptionsSide.End);
        Advance(clock, 500);

        sliding.GetVisualDescendants().OfType<AvonicItemOption>().Single().RaiseEvent(new RoutedEventArgs(AvonicItemOption.ClickEvent));
        Advance(clock, 500);

        Assert.DoesNotContain(scene.Window.GetVisualDescendants().OfType<AvonicAlert>(), a => a.IsVisible);
        Assert.DoesNotContain(first, model.Tasks.Visible);
        Assert.Single(scene.Window.GetVisualDescendants().OfType<AvonicToast>(), t => t.IsVisible);
    });

    /// <summary>A swatch is a button in its own colour; a tap on it makes it the primary, which the selected tab follows.</summary>
    [AvaloniaFact]
    public void A_Swatch_Tapped_Becomes_The_Primary() => Run((view, model, scene, clock) =>
    {
        view.AppTabs.Select("settings");
        Advance(clock, 100);
        var page = Assert.IsType<SettingsPage>(view.Settings.GetActive()?.Element);
        var swatches = page.GetVisualDescendants().OfType<AvonicButton>().Where(b => b.Classes.Contains("swatch")).ToList();
        Assert.Equal(AccentPalette.Swatches.Count, swatches.Count);
        var purple = swatches.Single(b => b.Color == "swatch-purple");
        Assert.Equal(AccentPalette.Find("purple").Light, Avonic.Components.Behaviors.ColorPalette.GetBaseColor(purple));

        // A real click, through the button's native button, which runs its Command.
        Tap(scene, purple, purple.Bounds.Width / 2);
        Advance(clock, 400);

        Assert.Equal("purple", model.Settings.PrimaryColor);
        Assert.Equal(AccentPalette.Find("purple").Light, ((ISolidColorBrush)Application.Current!.FindResource("Avonic.Color.PrimaryBrush")!).Color);
        var ticks = swatches.Select(b => b.GetVisualDescendants().OfType<AvonicIcon>().Single().IsVisible).ToList();
        Assert.Equal(swatches.Select(b => b == purple), ticks);
    });

    /// <summary>The theme's segment turns the app dark, and back.</summary>
    [AvaloniaFact]
    public void The_Theme_Segment_Turns_The_App_Dark() => Run((view, model, scene, clock) =>
    {
        view.AppTabs.Select("settings");
        Advance(clock, 100);
        var segment = Assert.Single(view.Settings.GetVisualDescendants().OfType<AvonicSegment>(), s => s.Name == "ThemeSegment");

        segment.Value = "dark";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("dark", model.Settings.Theme);
        Assert.True(StarterStage.DarkPaletteOn);

        segment.Value = "light";
        Dispatcher.UIThread.RunJobs();

        Assert.False(StarterStage.DarkPaletteOn);
    });

    internal static void Run(Action<MainView, MainViewModel, Scene, TestClock> test, int? tasks = null, double width = 390, double height = 844) => StarterStage.Run(theme =>
    {
        using var data = new StarterTestData();
        if (tasks is { } count)
        {
            data.Store.SaveTasks(StarterTestData.ManyTasks(count));
        }

        using var clock = new TestClock();
        var model = data.Main(theme);
        var view = new MainView { DataContext = model };
        using var scene = new Scene(view, width, height);
        Dispatcher.UIThread.RunJobs();
        Advance(clock, 100);
        test(view, model, scene, clock);
    });

    internal static void Advance(TestClock clock, double by)
    {
        var to = clock.Now.TotalMilliseconds + by;
        while (clock.Now.TotalMilliseconds < to)
        {
            clock.At(clock.Now.TotalMilliseconds + 1);
            Dispatcher.UIThread.RunJobs();
        }
    }
}
