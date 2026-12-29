using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avonic.Components.Controls;

namespace MyApp.Tests;

public class TasksPageTests
{
    [AvaloniaFact]
    public void Add_puts_the_task_in_the_list()
    {
        using var screen = new Screen(new TasksPage());

        var newTask = screen.Find<AvonicInput>(i => i.Name == "NewTask");
        screen.Click(newTask);
        screen.Window.KeyTextInput("Milk");
        Assert.Equal("Milk", newTask.Value);

        screen.Click(screen.Find<AvonicButton>(b => b.Name == "Add"));
        Assert.Single(screen.Find<AvonicList>().Items);
    }
}
