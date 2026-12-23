using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Tests.Controls;
using Avonic.Starter.Models;
using Avonic.Starter.ViewModels;
using Avonic.Starter.Views;

namespace Avonic.Components.Tests.Starter;

/// <summary>
/// The starter edge to edge (#417): MainView turns Avalonia's padding of the root off, so the toolbar and the tab bar fill the bands
/// behind Android's status and navigation bars, as an Ionic app's do, and what's in them, and the overlays, stay clear of the bars.
/// </summary>
public class StarterSafeAreaTests
{
    // Measured on a Pixel 8 (docs/infra/android/COMPARISON.md): portrait, and landscape with the camera on the left.
    private static readonly Thickness s_portrait = new(0, 50.3, 0, 24);
    private static readonly Thickness s_landscape = new(50.3, 28.2, 0, 24);

    /// <summary>The camera's side in whole pixels, as layout rounds it.</summary>
    private const double Left = 50;

    /// <summary>On every page, the header reaches the top of the window with its title below the status bar, and the tab bar the bottom with its buttons above the navigation bar.</summary>
    [AvaloniaTheory]
    [InlineData("home")]
    [InlineData("tasks")]
    [InlineData("task")]
    [InlineData("settings")]
    [InlineData("about")]
    public void The_Toolbar_And_The_Tab_Bar_Fill_The_Bands(string page) => Run(s_portrait, (view, model, scene, clock) =>
    {
        Open(page, view, model, clock);

        var header = Visible<AvonicHeader>(view);
        Assert.Equal(0, Box(header).Top, 0.01);
        Assert.Equal(390, Box(header).Width, 0.01);
        Assert.InRange(Box(Visible<AvonicTitle>(header)).Top, 50.3, 80);

        var bar = Visible<AvonicTabBar>(view);
        Assert.Equal(844, Box(bar).Bottom, 0.01);
        var buttons = bar.GetVisualDescendants().OfType<AvonicTabButton>().ToList();
        Assert.Equal(3, buttons.Count);
        Assert.All(buttons, b => Assert.Equal(844 - 24, Box(b).Bottom, 0.01));

        // The page is between the two, so nothing in it is under a bar.
        var content = Visible<AvonicContent>(view);
        Assert.Equal(Box(header).Bottom, Box(content).Top, 0.01);
        Assert.Equal(Box(bar).Top, Box(content).Bottom, 0.01);
    });

    /// <summary>In landscape the bars still span the window, and what's in them and in the rows is clear of the camera's side.</summary>
    [AvaloniaFact]
    public void In_Landscape_The_Camera_Side_Is_Filled_Too() => Run(s_landscape, (view, model, scene, clock) =>
    {
        Open("tasks", view, model, clock);

        var header = Visible<AvonicHeader>(view);
        Assert.Equal(new Rect(0, 0, 844, Box(header).Height), Box(header));
        Assert.InRange(Box(Visible<AvonicTitle>(header)).Left, Left, 80);
        Assert.InRange(Box(view.GetVisualDescendants().OfType<AvonicCheckbox>().First()).Left, Left, 80);

        var bar = Visible<AvonicTabBar>(view);
        Assert.Equal(0, Box(bar).Left, 0.01);
        Assert.Equal(844, Box(bar).Width, 0.01);
        Assert.True(Box(bar.GetVisualDescendants().OfType<AvonicTabButton>().First()).Left >= Left);
    }, 844, 390);

    /// <summary>A card has no safe area of its own, as Ionic's hasn't, so the pages with cards keep them clear of the sides, whichever way the phone is turned.</summary>
    [AvaloniaTheory]
    [InlineData("home", 2)]
    [InlineData("about", 1)]
    public void In_Landscape_The_Cards_Are_Clear_Of_Both_Sides(string page, int count) => Run(new Thickness(50, 28, 48, 24), (view, model, scene, clock) =>
    {
        Open(page, view, model, clock);

        var cards = view.GetVisualDescendants().OfType<AvonicCard>().Where(c => c.IsEffectivelyVisible).ToList();
        Assert.Equal(count, cards.Count);
        Assert.All(cards, card =>
        {
            Assert.Equal(50 + 10, Box(card).Left, 0.01);
            Assert.Equal(844 - 48 - 10, Box(card).Right, 0.01);
        });
    }, 844, 390);

    /// <summary>The overlays are outside MainView, in the window's overlay layer: the modal's toolbar and the toast are clear of the bars there too.</summary>
    [AvaloniaFact]
    public void The_Modal_And_The_Toast_Are_Clear_Of_The_Bars() => Run(s_portrait, (view, model, scene, clock) =>
    {
        Open("tasks", view, model, clock);
        view.Tasks.GetVisualDescendants().OfType<AvonicFabButton>().Single().RaiseEvent(new RoutedEventArgs(AvonicFabButton.ClickEvent));
        StarterUiTests.Advance(clock, 700);

        var form = Assert.Single(scene.Window.GetVisualDescendants().OfType<NewTaskForm>());
        Assert.Equal(0, Box(Visible<AvonicHeader>(form)).Top, 0.01);
        Assert.InRange(Box(Visible<AvonicTitle>(form)).Top, 50.3, 80);

        form.GetVisualDescendants().OfType<AvonicInput>().Single(i => i.Name == "TitleInput").Value = "Water the plants";
        form.GetVisualDescendants().OfType<AvonicButton>().Single(b => b.Name == "SaveButton").RaiseEvent(new RoutedEventArgs(AvonicButton.ClickEvent));
        StarterUiTests.Advance(clock, 1200);

        var toast = Assert.Single(scene.Window.GetVisualDescendants().OfType<AvonicToast>(), t => t.IsVisible);
        var message = toast.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Task added");
        Assert.InRange(Box(message).Bottom, 700, Box(Visible<AvonicTabBar>(view)).Top);
    });

    private static void Open(string page, MainView view, MainViewModel model, TestClock clock)
    {
        view.AppTabs.Select(page switch { "task" => "tasks", "about" => "settings", _ => page });
        StarterUiTests.Advance(clock, 100);
        if (page == "task")
        {
            _ = view.Tasks.Push(model.Tasks.Visible[0]);
        }
        else if (page == "about")
        {
            _ = view.Settings.Push(typeof(AboutPage));
        }

        StarterUiTests.Advance(clock, 600);
    }

    private static T Visible<T>(Visual within)
        where T : Visual => within.GetVisualDescendants().OfType<T>().Single(v => v.IsEffectivelyVisible);

    /// <summary>Where it is in the window.</summary>
    private static Rect Box(Visual visual) =>
        new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(TopLevel.GetTopLevel(visual)!)!.Value);

    private static void Run(Thickness insets, Action<MainView, MainViewModel, Scene, TestClock> test, double width = 390, double height = 844)
    {
        var fake = new AvonicAppTests.FakeInsets();
        fake.Set(insets);
        var previous = AppSafeArea.InsetsOf;
        AppSafeArea.InsetsOf = _ => fake.Insets;
        try
        {
            StarterUiTests.Run(test, width: width, height: height);
        }
        finally
        {
            AppSafeArea.InsetsOf = previous;
        }
    }
}
