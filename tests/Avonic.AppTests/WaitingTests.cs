using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avonic.Components.Controls;

namespace MyApp.Tests;

public class WaitingTests
{
    [AvaloniaFact]
    public async Task A_modal_opens_and_closes()
    {
        using var screen = new Screen(new TasksPage());
        var modal = new AvonicModal { Content = new TextBlock { Text = "Details" } };

        await modal.Present(screen.Window);
        Assert.True(screen.Shows("Details"));

        await modal.Dismiss("saved", "confirm");
        Assert.False(screen.Shows("Details"));
    }

    [AvaloniaFact]
    public async Task A_nav_goes_there_and_back()
    {
        var nav = new AvonicNav { Root = new TextBlock { Text = "First" } };
        using var screen = new Screen(nav);
        await Screen.Until(() => screen.Shows("First"));

        await nav.Push(new TextBlock { Text = "Second" });
        Assert.True(screen.Shows("Second"));

        await nav.Pop();
        Assert.True(screen.Shows("First"));
    }

    [AvaloniaFact]
    public async Task Clear_asks_first()
    {
        using var screen = new Screen(new TasksPage());
        var tasks = screen.Find<AvonicList>();
        tasks.Items.Add(new AvonicItem { Content = "Milk" });

        screen.Click(screen.Find<AvonicButton>(b => b.Name == "Clear"));
        await Screen.Until(() => screen.Shows("Clear every task?"));
        Assert.Single(tasks.Items);

        var gone = screen.Find<AvonicAlert>().OnDidDismiss();
        screen.Click(screen.Find<AlertActionButton>(b => b.Text == "Clear"));
        await gone;
        Assert.Empty(tasks.Items);
    }

    [AvaloniaFact]
    public async Task Add_says_so_in_a_toast()
    {
        using var screen = new Screen(new TasksPage());

        screen.Click(screen.Find<AvonicButton>(b => b.Name == "Add"));
        await Screen.Until(() => screen.Shows("Added"));

        await screen.Find<AvonicToast>().Dismiss(); // rather than wait for its 2 seconds
        Assert.False(screen.Shows("Added"));
    }

    [AvaloniaFact]
    public async Task Search_filters_the_tasks()
    {
        using var screen = new Screen(new TasksPage());
        var milk = new AvonicItem { Content = new AvonicLabel { Content = "Milk" } };
        var eggs = new AvonicItem { Content = new AvonicLabel { Content = "Eggs" } };
        screen.Find<AvonicList>().Items.Add(milk);
        screen.Find<AvonicList>().Items.Add(eggs);

        var search = screen.Find<AvonicSearchbar>();
        search.Debounce = 10; // the page has 250
        screen.Click(search);
        screen.Window.KeyTextInput("mil");

        await Screen.Until(() => !eggs.IsVisible);
        Assert.True(milk.IsVisible);
    }
}
