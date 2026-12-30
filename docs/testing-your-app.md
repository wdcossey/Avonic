# Testing your app

How an app that uses Avonic tests its pages: clicks, typing, overlays, navigation and toasts, with no screen, on your machine or
in CI. It uses [Avalonia's headless platform](https://docs.avaloniaui.net/docs/testing/) and
[xunit](https://xunit.net/) v3, and nothing of Avonic's but its public API.

Every C# and XAML example here is compiled and run by Avonic's own CI
([`tests/Avonic.AppTests`](https://github.com/wdcossey/Avonic/tree/main/tests/Avonic.AppTests)), which also checks that this page
still says the same as the code.

- [The project](#the-project)
- [A first test](#a-first-test)
- [Waiting](#waiting)
- [Traps](#traps)

## The project

A test project beside your app's, `MyApp.Tests/MyApp.Tests.csproj`. The app's project brings Avonic and the theme:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <IsTestProject>true</IsTestProject>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Avalonia.Headless.XUnit" Version="12.1.4" />
    <PackageReference Include="Avalonia.Skia" Version="12.1.4" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
    <PackageReference Include="xunit.v3" Version="3.2.2" />
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\MyApp\MyApp.csproj" />
  </ItemGroup>

</Project>
```

Give `Avalonia.Headless.XUnit` and `Avalonia.Skia` the version of the app's other Avalonia packages.

`TestApp.cs` starts your app's own `App`, so the tests have its themes and styles. **`AvonicConfig.Animated = false`** turns off
the overlays', the pages' and the menus' transitions, so a test doesn't wait for them:

```csharp
using Avalonia;
using Avalonia.Headless;
using Avonic.Components;

[assembly: AvaloniaTestApplication(typeof(MyApp.Tests.TestApp))]

namespace MyApp.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp()
    {
        AvonicConfig.Animated = false;
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
```

If the app's own `AppBuilder` has more, such as `.WithRoboto()`, put it here too.

`Screen.cs` is a small helper that the tests below use. Copy it, and change it as you like:

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace MyApp.Tests;

/// <summary>A page in a phone-sized window, closed at the end of the test.</summary>
public sealed class Screen : IDisposable
{
    public Screen(Control page)
    {
        Window = new Window { Width = 390, Height = 844, Content = new AvonicApp { Content = page } };
        Window.Show();
    }

    public Window Window { get; }

    /// <summary>The first control of a type, in the page or in an overlay over it.</summary>
    public T Find<T>(Func<T, bool>? which = null) where T : Control =>
        Window.GetVisualDescendants().OfType<T>().First(which ?? (_ => true));

    /// <summary>Whether a text can be seen, in the page or in an overlay over it.</summary>
    public bool Shows(string text) =>
        Window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsEffectivelyVisible);

    /// <summary>A click in the middle of a control, where the mouse really is.</summary>
    public void Click(Control target)
    {
        var middle = new Point(target.Bounds.Width / 2, target.Bounds.Height / 2);
        var point = target.TranslatePoint(middle, Window)!.Value;
        Window.MouseDown(point, MouseButton.Left);
        Window.MouseUp(point, MouseButton.Left);
    }

    /// <summary>Waits until something is so, and fails if it isn't within ten seconds.</summary>
    public static async Task Until(Func<bool> condition)
    {
        var deadline = Environment.TickCount64 + 10_000;
        while (!condition())
        {
            Assert.True(Environment.TickCount64 < deadline, "It wasn't so within ten seconds.");
            await Task.Delay(1);
        }
    }

    public void Dispose() => Window.Close();
}
```

## A first test

Mark a test `[AvaloniaFact]`, not `[Fact]`, so that it runs on Avalonia's UI thread. This one is of a page with an input, an "Add"
button and a list:

```xml
<StackPanel>
    <c:AvonicSearchbar Name="Search" Debounce="250" IonInput="OnSearch" />
    <c:AvonicInput Name="NewTask" Label="New task" />
    <c:AvonicButton Name="Add" Content="Add" Click="OnAdd" />
    <c:AvonicButton Name="Clear" Content="Clear" Click="OnClear" />
    <c:AvonicList Name="Tasks" />
</StackPanel>
```

```csharp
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
```

Run it with `dotnet test`.

## Waiting

**If it returns a task, await it.** Every overlay's `Present`, `Dismiss` and `OnDidDismiss` does, as do a nav's `Push` and `Pop` and a
menu's `Open` and `Close`. When the task is done, so is what it did:

```csharp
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
```

```csharp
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
```

**If it doesn't, wait for what you expect to see,** with a deadline. That's what `Screen.Until` does. Here the page opens the alert
itself, from its button, so the test has no task to await until the alert is up:

```csharp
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
```

**A toast's `Duration` and an input's `Debounce` take real time,** whatever `Animated` is. Don't wait for the page's own: dismiss the
toast, and give the field a short debounce.

```csharp
[AvaloniaFact]
public async Task Add_says_so_in_a_toast()
{
    using var screen = new Screen(new TasksPage());

    screen.Click(screen.Find<AvonicButton>(b => b.Name == "Add"));
    await Screen.Until(() => screen.Shows("Added"));

    await screen.Find<AvonicToast>().Dismiss(); // rather than wait for its 2 seconds
    Assert.False(screen.Shows("Added"));
}
```

```csharp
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
```

If a test is about the toast going by itself, give it a short `Duration` and await its `OnDidDismiss()`, whose `Role` is then `timeout`.

## Traps

**`.Wait()` and `.Result` on a task that isn't done never finish.** The test is on the UI thread, which the task needs. Make the test `async Task`, and await.

**A fixed number of render ticks, or `Dispatcher.UIThread.RunJobs()` and then an assertion, fails now and then.** Transitions and
timers follow the real clock, so how much is enough changes from run to run. Await the task, or use `Screen.Until`.

**An assertion inside an event handler can't fail the test.** Avonic logs an exception that a handler throws and carries on, as a
browser does, so the test passes. Keep what the handler was given, and assert it afterwards:

```csharp
[AvaloniaFact]
public void A_handler_is_given_the_text()
{
    string? text = null;
    var input = new AvonicInput { Label = "Name" };
    input.IonInput += (_, _) => text = input.Value; // keep it here, assert it below
    using var screen = new Screen(input);

    screen.Click(input);
    screen.Window.KeyTextInput("Ada");

    Assert.Equal("Ada", text);
}
```

**An alert button's text is drawn in capitals,** so a `TextBlock` with its text as you wrote it isn't there. Find the button by the text
you gave it: `screen.Find<AlertActionButton>(b => b.Text == "Clear")`.

**An overlay made in code and shown with `Present()` never appears.** With no window given, Avonic asks the app's `ApplicationLifetime` for
one, and a test has none. The error is in the task, which a page that shows an overlay from a click usually ignores. Give it the page's
window, which works in the app too, and is right when the app has several:

```csharp
_ = alert.Present(TopLevel.GetTopLevel(this)!);
```

An overlay that is in the page's XAML finds its window itself, so `Present()`, `IsOpen` and `Trigger` work.

**Your `App`'s own start-up code runs in the tests too.** If `OnFrameworkInitializationCompleted` reads or saves the user's data, the tests
read and save it as well. With no `ApplicationLifetime`, stop there. The starter does, and so does an app made from it with `avonic-app` or
`avonic-blank`; one made before these lines were added needs them:

```csharp
if (ApplicationLifetime is null)
{
    base.OnFrameworkInitializationCompleted();
    return;
}
```
