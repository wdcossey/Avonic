using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Tests.Behaviors;

/// <summary>
/// <see cref="OwnListeners{TArgs}"/>: Avonic's listeners among an app's on one event, each hearing it once whatever the app's do, as
/// the DOM's <c>dispatchEvent</c> calls every listener (#360, #387). Used by the back button and the keyboard's events, whose own
/// tests hold what follows from it (B9, K4 and W14 in <c>AvonicAppTests</c>).
/// </summary>
public class OwnListenersTests
{
    private static readonly RoutedEvent<RoutedEventArgs> ProbeEvent =
        RoutedEvent.Register<RoutedEventArgs>("OwnListenersProbe", RoutingStrategies.Direct, typeof(OwnListenersTests));

    private readonly OwnListeners<RoutedEventArgs> _own = new(ProbeEvent, "A probe's listener threw: {Exception}");
    private readonly List<string> _heard = [];
    private readonly Border _target = new();

    private EventHandler<RoutedEventArgs> Hears(string name) => (_, _) => _heard.Add(name);

    private void AppThrows() => _target.AddHandler(ProbeEvent, (_, _) => throw new InvalidOperationException("an app's handler"));

    private void Raise() => _own.Raise(_target, new RoutedEventArgs(ProbeEvent));

    [AvaloniaFact]
    public void With_No_Throw_Each_Hears_It_In_Its_Place_On_The_Route()
    {
        _own.Add(_target, Hears("first"));
        _target.AddHandler(ProbeEvent, Hears("app"));
        _own.Add(_target, Hears("last"));

        Raise();

        Assert.Equal(["first", "app", "last"], _heard);
    }

    [AvaloniaFact]
    public void After_A_Throw_Those_The_Route_Did_Not_Reach_Hear_It_Each_Once_And_One_That_Throws_Does_Not_Stop_The_Next()
    {
        using var log = new ErrorLog();
        _own.Add(_target, Hears("before"));
        AppThrows();
        _own.Add(_target, (_, _) =>
        {
            _heard.Add("throws");
            throw new InvalidOperationException("an own listener");
        });
        _own.Add(_target, Hears("after"));

        Raise();
        Assert.Equal(["before", "throws", "after"], _heard);
        Assert.Equal(1, log.HandlerThrew);

        // And the next time.
        Raise();
        Assert.Equal(6, _heard.Count);
    }

    [AvaloniaFact]
    public void An_Event_A_Handler_Marked_Handled_Before_The_Throw_Is_Not_Heard()
    {
        using var log = new ErrorLog();
        _target.AddHandler(ProbeEvent, (_, e) =>
        {
            e.Handled = true;
            throw new InvalidOperationException("an app's handler");
        });
        _own.Add(_target, Hears("after"));

        Raise();

        Assert.Empty(_heard);
    }

    // The input shims' password field takes its first listener away and adds its second, which waits for the next show.
    [AvaloniaFact]
    public void One_Added_During_The_Event_Does_Not_Hear_It_And_Nor_Does_One_Taken_Away()
    {
        using var log = new ErrorLog();
        var gone = Hears("gone");
        _own.Add(_target, (_, _) =>
        {
            _own.Add(_target, Hears("added"));
            _own.Remove(_target, gone);
        });
        AppThrows();
        _own.Add(_target, gone);

        Raise();
        Assert.Empty(_heard);

        Raise();
        Assert.Equal(["added"], _heard);
    }

    [AvaloniaFact]
    public void One_Raised_Again_From_A_Handler_Keeps_What_The_First_Has_Reached()
    {
        using var log = new ErrorLog();
        var raised = false;
        _own.Add(_target, Hears("before"));
        _target.AddHandler(ProbeEvent, (_, _) =>
        {
            if (!raised)
            {
                raised = true;
                Raise();
            }
        });
        _own.Add(_target, Hears("between"));
        AppThrows();
        _own.Add(_target, Hears("after"));

        Raise();

        // The raise inside, whole, then the rest of the one outside, which has "between" from its route and "after" past the throw.
        Assert.Equal(["before", "before", "between", "after", "between", "after"], _heard);
    }
}
