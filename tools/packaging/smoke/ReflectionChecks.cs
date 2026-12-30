using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;

namespace Smoke;

/// <summary>
/// Where Avonic reads an app's types by reflection (docs/infra/packaging/README.md, "Trimming and AOT"), used as an app uses
/// them. Every smoke run has them; pack.cs also publishes this app with TrimMode=full and runs that, where a member the trimmer
/// didn't see used is gone.
/// </summary>
internal static class ReflectionChecks
{
    // What the trimmer can't follow through Avonic's object-typed properties, the app keeps, as the package's readme
    // (PACKAGE.md) says: a page's constructor, for a page given as a Type, and the properties compareWith names. Without these,
    // trimmed, the nav and the tab built no page, and every option matched (measured 2026-12-07); a
    // [DynamicallyAccessedMembers(PublicProperties)] on Fruit itself didn't keep Id.
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor, typeof(SmokePage))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(Fruit))]
    public static void Run(Window window, Action<string, bool> check)
    {
        var animated = AvonicConfig.Animated;
        AvonicConfig.Animated = false;
        try
        {
            Nav(window, check);
            Tabs(window, check);
            CompareWith(window, check);
            OptionsFromData(window, check);
            Handlers(window, check);
            Dates(window, check);
        }
        finally
        {
            AvonicConfig.Animated = animated;
        }
    }

    private static void Nav(Window window, Action<string, bool> check)
    {
        var nav = new AvonicNav { Root = typeof(SmokePage) };
        window.Content = nav;
        Until(() => nav.GetActive()?.Element is SmokePage);
        check("ion-nav: a root given as a Type is built", nav.GetActive()?.Element is SmokePage);

        var pushed = nav.Push(typeof(SmokePage));
        Until(() => pushed.IsCompleted);
        check("ion-nav: a page pushed as a Type is built",
            pushed is { IsCompletedSuccessfully: true, Result: true } && nav.GetLength() == 2 && nav.GetActive()?.Element is SmokePage);
    }

    private static void Tabs(Window window, Action<string, bool> check)
    {
        var lazy = new AvonicTab { Tab = "lazy", Component = typeof(SmokePage) };
        var tabs = new AvonicTabs { Content = new Panel { Children = { new AvonicTab { Tab = "first", Content = "First" }, lazy } } };
        window.Content = tabs;
        Pump();
        tabs.Select("lazy");
        Until(() => lazy.Content is SmokePage);
        check("ion-tab: a component given as a Type is built", lazy.Content is SmokePage);
    }

    private static void CompareWith(Window window, Action<string, bool> check)
    {
        var select = new AvonicSelect
        {
            CompareWith = "Id",
            Items =
            {
                new AvonicSelectOption { Value = new Fruit(1), Content = "Apple" },
                new AvonicSelectOption { Value = new Fruit(2), Content = "Pear" },
            },
        };
        var apple = new AvonicRadio { Value = new Fruit(1) };
        var pear = new AvonicRadio { Value = new Fruit(2) };
        var group = new AvonicRadioGroup { CompareWith = "Id", Items = { apple, pear } };
        window.Content = new StackPanel { Children = { select, group } };
        select.Value = new Fruit(2);
        group.Value = new Fruit(2);
        Pump();

        // Another instance with the same Id: only a read of the property matches it, and a property the trimmer took away
        // reads as nothing on both sides, which matches every option.
        check("ion-select: compareWith a property name reads it", select.DisplayText == "Pear");
        check("ion-radio-group: compareWith a property name reads it",
            pear.Classes.Contains(":checked") && !apple.Classes.Contains(":checked"));
    }

    /// <summary>A select's options from a view model, which only the view's compiled bindings read.</summary>
    private static void OptionsFromData(Window window, Action<string, bool> check)
    {
        var shop = new Shop();
        var view = new SelectView { DataContext = shop };
        window.Content = view;
        Pump();
        var templated = view.FindControl<AvonicSelect>("Templated")!;
        var member = view.FindControl<AvonicSelect>("Member")!;
        check("ion-select: ItemsSource with an ItemTemplate gives the value, the text and the state",
            templated.DisplayText == "Large" && templated.Items is [{ IsEnabled: true }, { IsEnabled: false }]);
        check("ion-select: ItemsSource with a DisplayMemberBinding gives the text", member.DisplayText == "Small");
        shop.Sizes.RemoveAt(1);
        check("ion-select: ItemsSource's changes are followed", templated.DisplayText == "" && member.Items.Count == 1);
    }

    /// <summary>
    /// A button's handler, awaited: false keeps the alert open, whatever it's wrapped in, and what a task finishes with is
    /// spread into the dismiss's data. Each form Avonic matches without reflection, and the reflection it falls back to.
    /// </summary>
    private static void Handlers(Window window, Action<string, bool> check)
    {
        window.Content = new Panel();
        Pump();
        foreach (var (form, handler) in new (string, Func<object?, object?>)[]
                 {
                     ("Task<bool>", _ => Task.FromResult(false)),
                     ("ValueTask<bool>", _ => new ValueTask<bool>(false)),
                     ("Task<object?>", _ => Task.FromResult<object?>(false)),
                     ("ValueTask<object?>", _ => new ValueTask<object?>(false)),
                 })
        {
            var called = false;
            var (alert, pressed, dismissed) = PressOnlyButton(window, data =>
            {
                called = true;
                return handler(data);
            });
            // The handler ran, and its false kept the alert open: an alert whose button never reached it would stay open too.
            check($"ion-alert: a handler's {form} false keeps it open", pressed && called && !dismissed.IsCompleted);
            var closing = alert.Dismiss();
            Until(() => closing.IsCompleted);
        }

        foreach (var (form, handler) in new (string, Func<object?, object?>)[]
                 {
                     ("Task<Dictionary<string, object?>>", _ => Task.FromResult(new Dictionary<string, object?> { ["smoke"] = 1 })),
                     ("ValueTask<Dictionary<string, object?>>", _ => new ValueTask<Dictionary<string, object?>>(new Dictionary<string, object?> { ["smoke"] = 1 })),
                 })
        {
            var (_, pressed, dismissed) = PressOnlyButton(window, handler);
            check($"ion-alert: a handler's {form} is spread into the dismiss's data",
                pressed && dismissed is { IsCompletedSuccessfully: true, Result.Data: AlertDismissData data } && data.TryGetValue("smoke", out var value) && Equals(value, 1));
        }
    }

    /// <summary>An alert with one button, presented, and its button invoked as automation does, if it was found.</summary>
    private static (AvonicAlert Alert, bool Pressed, Task<OverlayEventDetail> Dismissed) PressOnlyButton(Window window, Func<object?, object?> handler)
    {
        var alert = new AvonicAlert { Buttons = [new AlertButton { Text = "OK", Handler = handler }] };
        var presented = alert.Present(window);
        Until(() => presented.IsCompleted);
        var dismissed = alert.OnDidDismiss();
        var button = alert.GetVisualDescendants().OfType<AlertActionButton>().FirstOrDefault();
        // A button not found, or not invokable, never runs the handler: the check fails, rather than seeing the alert still open.
        var invoke = button is null ? null : ControlAutomationPeer.CreatePeerForElement(button).GetProvider<IInvokeProvider>();
        invoke?.Invoke();
        // A handler that keeps it open never finishes the dismiss: wait a little for one that doesn't.
        Until(() => dismissed.IsCompleted, TimeSpan.FromMilliseconds(500));
        return (alert, invoke is not null, dismissed);
    }

    /// <summary>A view model's dates, which a binding converts with the <c>TypeConverter</c> that DatetimeValue names, both ways.</summary>
    private static void Dates(Window window, Action<string, bool> check)
    {
        var model = new DatesModel();
        var view = new DatesView { DataContext = model };
        window.Content = view;
        Pump();
        var when = view.FindControl<AvonicDatetime>("When")!;
        var at = view.FindControl<AvonicDatetime>("At")!;
        check("ion-datetime: a DateTime is its value, and a DateOnly its min",
            when.Value?.ToString() == "2023-06-15T13:47:00" && when.Min?.ToString() == "2023-06-10");
        when.SetCurrentValue(AvonicDatetime.ValueProperty, "2023-06-20T09:30:00");
        at.SetCurrentValue(AvonicDatetime.ValueProperty, "09:30");
        check("ion-datetime: a value is written back as a DateTime and a TimeOnly",
            model.When == new DateTime(2023, 6, 20, 9, 30, 0) && model.At == new TimeOnly(9, 30));
    }

    private static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Runs the dispatcher until the condition holds, or the time is up.</summary>
    private static void Until(Func<bool> condition, TimeSpan? timeout = null)
    {
        var clock = Stopwatch.StartNew();
        var limit = timeout ?? TimeSpan.FromSeconds(5);
        while (true)
        {
            Pump();
            if (condition() || clock.Elapsed > limit) return;
            Thread.Sleep(10);
        }
    }
}

/// <summary>A page an app gives as a <see cref="Type"/>.</summary>
public sealed class SmokePage : Border
{
    public SmokePage() => Child = new TextBlock { Text = "A page" };
}

/// <summary>An option's value, compared by its <c>Id</c>, which no code here reads.</summary>
public sealed class Fruit(int id)
{
    public int Id { get; } = id;
}
