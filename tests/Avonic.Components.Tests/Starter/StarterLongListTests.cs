using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Starter.ViewModels;
using Avonic.Starter.Views;
using static Avonic.Components.Tests.Starter.StarterUiTests;

namespace Avonic.Components.Tests.Starter;

/// <summary>
/// The tasks page with 500 tasks: its list makes the rows on the screen and not the others, where it sits in the page's scroller,
/// and everything the page does still works on a row that was scrolled to (#399).
/// </summary>
public class StarterLongListTests
{
    private const int Count = 500;

    /// <summary>The screen shows eleven rows, and the panel makes half a screen more each way.</summary>
    private const int Few = 40;

    [AvaloniaFact]
    public void Only_The_Rows_Near_The_Screen_Are_Made() => Run(page =>
    {
        Assert.InRange(page.Rows().Count, 8, Few);
        // The scroller still has the whole list to scroll through: a row is 48 high at least.
        Assert.True(page.Scroller.Extent.Height > Count * 48, $"The list is {page.Scroller.Extent.Height} high");

        page.ScrollTo(page.Scroller.Extent.Height);

        Assert.Contains(page.Rows(), r => r.DataContext == page.Tasks.All[^1]);
        Assert.InRange(page.Rows().Count, 8, Few);
    });

    /// <summary>Down the whole list and back: each row shows its own task, and the scrolling changes no task.</summary>
    [AvaloniaFact]
    public void Every_Row_Shows_Its_Own_Task_After_Scrolling() => Run(page =>
    {
        var done = page.Tasks.All.Select(t => t.Done).ToList();
        var seen = new HashSet<TodoViewModel>();

        void Check()
        {
            foreach (var row in page.Rows())
            {
                var task = Assert.IsType<TodoViewModel>(row.DataContext);
                seen.Add(task);
                Assert.Equal(task.Done, row.GetVisualDescendants().OfType<AvonicCheckbox>().Single().Checked);
                var title = row.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Classes.Contains("h3"));
                Assert.Equal(task.Title, title.Text);
                Assert.Equal(task.Done, title.Classes.Contains("done"));
                Assert.Equal(task.HasNotes, row.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Classes.Contains("p")).IsVisible);
            }
        }

        for (var y = 0.0; y < page.Scroller.Extent.Height; y += page.Scroller.Viewport.Height)
        {
            page.ScrollTo(y);
            Check();
        }

        Assert.Equal(Count, seen.Count);
        page.ScrollTo(0);
        Check();
        Assert.Contains(page.Rows(), r => r.DataContext == page.Tasks.All[0]);
        Assert.Equal(done, page.Tasks.All.Select(t => t.Done));
    });

    [AvaloniaFact]
    public void Search_And_The_Filter_Work_From_The_Middle_Of_The_List() => Run(page =>
    {
        page.ScrollThroughTo(250);

        var searchbar = page.Page.GetVisualDescendants().OfType<AvonicSearchbar>().Single();
        searchbar.Value = "Task 49";
        page.Settle();

        // 49 and 490 to 499, all on the screen.
        Assert.Equal(11, page.Tasks.Visible.Count);
        Assert.Equal(page.Tasks.Visible, page.RowTasks());
        Assert.False(page.EmptyText.IsVisible);

        searchbar.Value = "nothing";
        page.Settle();
        Assert.Empty(page.Rows());
        Assert.True(page.EmptyText.IsEffectivelyVisible);
        Assert.InRange(page.EmptyText.TranslatePoint(default, page.Page)!.Value.Y, 0, page.Page.Bounds.Height);

        searchbar.Value = "";
        page.Tasks.Filter = "done";
        page.Settle();
        Assert.False(page.EmptyText.IsVisible);
        Assert.InRange(page.Rows().Count, 8, Few);
        Assert.Equal(page.Tasks.All.Where(t => t.Done).Take(5), page.RowTasks().Take(5));

        page.Tasks.Filter = "all";
        page.Settle();
        Assert.Equal(page.Tasks.All.Take(5), page.RowTasks().Take(5));
    });

    /// <summary>A real tap on a checkbox in the middle: it ticks that task alone, stays ticked out of sight and back, and leaves Active.</summary>
    [AvaloniaFact]
    public void A_Task_In_The_Middle_Can_Be_Completed() => Run(page =>
    {
        var row = page.ScrollThroughTo(250);
        var task = (TodoViewModel)row.DataContext!;
        var done = page.Tasks.DoneCount;
        Assert.False(task.Done);

        var checkbox = row.GetVisualDescendants().OfType<AvonicCheckbox>().Single();
        Tap(page.Scene, checkbox, checkbox.Bounds.Width / 2);
        page.Settle();

        Assert.True(task.Done);
        Assert.Equal(done + 1, page.Tasks.DoneCount);
        // The row is the same one, so its checkbox's animation runs.
        Assert.Same(row, page.RowOf(task));

        page.ScrollTo(0);
        Assert.Null(page.RowOf(task));
        row = page.ScrollThroughTo(250);
        Assert.Same(task, row.DataContext);
        Assert.True(row.GetVisualDescendants().OfType<AvonicCheckbox>().Single().Checked);

        page.Tasks.Filter = "active";
        page.Settle();
        Assert.DoesNotContain(task, page.Tasks.Visible);
        Assert.Null(page.RowOf(task));
    });

    /// <summary>A real swipe opens a row in the middle; scrolled away and back it's closed.</summary>
    [AvaloniaFact]
    public void A_Row_Left_Open_Is_Closed_When_It_Comes_Back() => Run(page =>
    {
        var row = page.ScrollThroughTo(250);
        page.SwipeOpen(row);
        Assert.True(row.GetOpenAmount() > 0, "The swipe didn't open the row");

        page.ScrollTo(0);
        Assert.All(page.Rows(), r => Assert.Equal(0, r.GetOpenAmount()));
        page.ScrollThroughTo(250);
        Assert.All(page.Rows(), r => Assert.Equal(0, r.GetOpenAmount()));
    });

    /// <summary>A swipe and a tap on Delete take out the task swiped, and Undo puts it back in its place, from the middle of the list.</summary>
    [AvaloniaFact]
    public void A_Task_In_The_Middle_Can_Be_Deleted_And_Put_Back() => Run(page =>
    {
        page.Model.Settings.ConfirmDelete = false;
        var row = page.ScrollThroughTo(250);
        var task = (TodoViewModel)row.DataContext!;
        var next = page.Tasks.All[251];
        page.SwipeOpen(row);

        var delete = row.GetVisualDescendants().OfType<AvonicItemOption>().Single();
        Tap(page.Scene, delete, delete.Bounds.Width / 2);
        page.Settle();

        Assert.Equal(Count - 1, page.Tasks.Total);
        Assert.Null(page.RowOf(task));
        // The one that followed is on the screen in its place, closed.
        Assert.Equal(0, Assert.IsType<AvonicItemSliding>(page.RowOf(next)).GetOpenAmount());

        var toast = Assert.Single(page.Scene.Window.GetVisualDescendants().OfType<AvonicToast>(), t => t.IsVisible);
        _ = toast.Dismiss(null, "undo");
        page.Settle();

        Assert.Same(task, page.Tasks.All[250]);
        Assert.Equal(0, Assert.IsType<AvonicItemSliding>(page.RowOf(task)).GetOpenAmount());
        var shown = page.RowTasks();
        Assert.Equal(shown.IndexOf(next) - 1, shown.IndexOf(task));
    });

    [AvaloniaFact]
    public void A_Task_Added_From_The_Middle_Is_At_The_Top() => Run(page =>
    {
        page.ScrollThroughTo(250);

        var added = page.Tasks.Add("New on top", "", Avonic.Starter.Models.TodoPriority.High);
        page.Settle();
        Assert.InRange(page.Rows().Count, 8, Few);
        page.ScrollTo(0);

        Assert.Equal([added, .. page.Tasks.All.Skip(1).Take(5)], page.RowTasks().Take(6));
        Assert.Equal(page.List.Padding.Top, page.RowOf(added)!.TranslatePoint(default, page.List)!.Value.Y);
    });

    /// <summary>A task opened from the middle comes back to the same place, as every row's list does.</summary>
    [AvaloniaFact]
    public void Back_From_A_Task_Returns_To_The_Same_Place() => Run(page =>
    {
        var row = page.ScrollThroughTo(250);
        var task = (TodoViewModel)row.DataContext!;
        var offset = page.Scroller.Offset;

        var label = row.GetVisualDescendants().OfType<AvonicLabel>().Single();
        Tap(page.Scene, label, label.Bounds.Width / 2);
        page.Settle();
        Assert.Same(task, page.View.Tasks.GetActive()?.Element?.DataContext);

        task.Title = "Renamed";
        _ = page.View.Tasks.Pop();
        page.Settle();
        page.View.AppTabs.Select("home");
        page.Settle();
        page.View.AppTabs.Select("tasks");
        page.Settle();

        Assert.Equal(offset, page.Scroller.Offset);
        Assert.Contains(page.RowOf(task)!.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Renamed");
    });

    /// <summary>Tab goes from row to row, each one and its checkbox, on past the rows that were there at first. (Not once the list
    /// has been scrolled up: the panel then has its rows in the order it made them.)</summary>
    [AvaloniaFact]
    public void Tab_Goes_On_Down_The_List() => Run(page =>
    {
        page.Rows()[0].GetVisualDescendants().OfType<AvonicCheckbox>().Single().Focus(NavigationMethod.Tab);
        var focused = new List<object?>();
        for (var i = 0; i < 2 * Few; i++)
        {
            page.Scene.Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Advance(page.Clock, 30);
            focused.Add((page.Scene.Window.FocusManager!.GetFocusedElement() as Control)?.DataContext);
        }

        Assert.Equal(page.Tasks.All.Skip(1).Take(Few).SelectMany(t => new object?[] { t, t }), focused);
    });

    private static void Run(Action<TasksOnScreen> test) => StarterUiTests.Run(
        (view, model, scene, clock) =>
        {
            view.AppTabs.Select("tasks");
            Advance(clock, 100);
            test(new TasksOnScreen(view, model, scene, clock));
        },
        Count);

    /// <summary>The tasks page, shown, and what the tests do to it.</summary>
    private sealed record TasksOnScreen(MainView View, MainViewModel Model, Scene Scene, TestClock Clock)
    {
        public TasksPage Page { get; } = Assert.IsType<TasksPage>(View.Tasks.GetActive()?.Element);

        public TasksViewModel Tasks => Model.Tasks;

        public AvonicList List => Page.GetVisualDescendants().OfType<AvonicList>().Single();

        public ScrollViewer Scroller => Page.GetVisualDescendants().OfType<AvonicContent>().Single().GetScrollElement()!;

        public TextBlock EmptyText => Page.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Classes.Contains("empty"));

        /// <summary>The rows made and shown, from the top.</summary>
        public List<AvonicItemSliding> Rows() => List.GetVisualDescendants().OfType<AvonicItemSliding>()
            .Where(r => r.IsEffectivelyVisible).OrderBy(r => r.TranslatePoint(default, List)!.Value.Y).ToList();

        public List<TodoViewModel> RowTasks() => Rows().Select(r => (TodoViewModel)r.DataContext!).ToList();

        public AvonicItemSliding? RowOf(TodoViewModel task) => Rows().SingleOrDefault(r => r.DataContext == task);

        public void Settle() => Advance(Clock, 700);

        public void ScrollTo(double y)
        {
            Scroller.Offset = new Vector(0, y);
            Advance(Clock, 50);
        }

        /// <summary>Scrolls down a screen at a time, as a finger does, until the task at that index is in the middle of the screen.</summary>
        public AvonicItemSliding ScrollThroughTo(int index)
        {
            var task = Tasks.Visible[index];
            while (RowOf(task) is null)
            {
                var before = Scroller.Offset.Y;
                ScrollTo(before + Scroller.Viewport.Height);
                Assert.True(Scroller.Offset.Y > before, $"Task {index} was never shown");
            }

            ScrollTo(Scroller.Offset.Y + RowOf(task)!.TranslatePoint(default, Scroller)!.Value.Y - Scroller.Viewport.Height / 2);
            // A headless hit test reads the last frame drawn.
            Scene.Window.CaptureRenderedFrame();
            return RowOf(task)!;
        }

        /// <summary>A drag to the left with the mouse, over the options' width, and let go.</summary>
        public void SwipeOpen(AvonicItemSliding row)
        {
            var from = row.TranslatePoint(new Point(row.Bounds.Width * 0.7, row.Bounds.Height / 2), Scene.Window)!.Value;
            Scene.Window.MouseDown(from, MouseButton.Left);
            for (var x = 10; x <= 120; x += 10)
            {
                Advance(Clock, 16);
                Scene.Window.MouseMove(from - new Point(x, 0), RawInputModifiers.LeftMouseButton);
            }

            Advance(Clock, 100);
            Scene.Window.MouseUp(from - new Point(120, 0), MouseButton.Left);
            Settle();
            Scene.Window.CaptureRenderedFrame();
        }
    }
}
