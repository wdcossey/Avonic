using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avonic.Components;
using Avonic.Components.Tests.Behaviors;

namespace Avonic.Components.Tests.Harness;

/// <summary>
/// <see cref="TestClock"/>, seen through <see cref="AvonicConfig"/>, as a control sees it. From CornflowerUI's tests of its copy
/// of this clock.
/// </summary>
public class TestClockTests
{
    [AvaloniaFact]
    public void Time_Starts_At_Zero_And_Moves_Only_With_At()
    {
        using var clock = new TestClock();

        Assert.Equal(TimeSpan.Zero, AvonicConfig.Now());
        Thread.Sleep(20);
        Assert.Equal(TimeSpan.Zero, AvonicConfig.Now());

        clock.At(250);

        Assert.Equal(TimeSpan.FromMilliseconds(250), AvonicConfig.Now());
    }

    [AvaloniaFact]
    public void At_Runs_Each_Due_Callback_In_Time_Order_At_Its_Own_Time()
    {
        using var clock = new TestClock();
        var ran = new List<string>();
        void Record(string name) => ran.Add($"{name}@{AvonicConfig.Now().TotalMilliseconds}");

        // Scheduled out of time order, so running them in the order they were scheduled shows.
        AvonicConfig.Schedule(() => Record("c"), TimeSpan.FromMilliseconds(30));
        AvonicConfig.Schedule(() => Record("b1"), TimeSpan.FromMilliseconds(20));
        AvonicConfig.Schedule(() => Record("a"), TimeSpan.FromMilliseconds(10));
        AvonicConfig.Schedule(() => Record("b2"), TimeSpan.FromMilliseconds(20));

        clock.At(25);

        Assert.Equal(["a@10", "b1@20", "b2@20"], ran);
        Assert.Equal(TimeSpan.FromMilliseconds(25), AvonicConfig.Now());

        clock.At(30);

        Assert.Equal(["a@10", "b1@20", "b2@20", "c@30"], ran);
    }

    // A timeline that reschedules itself, as a frame loop does, runs every step up to the target.
    [AvaloniaFact]
    public void A_Callback_Scheduled_On_The_Way_Runs_If_It_Falls_Due_By_The_Target()
    {
        using var clock = new TestClock();
        var ran = new List<double>();

        AvonicConfig.Schedule(() =>
        {
            ran.Add(AvonicConfig.Now().TotalMilliseconds);
            AvonicConfig.Schedule(() => ran.Add(AvonicConfig.Now().TotalMilliseconds), TimeSpan.FromMilliseconds(5));
            AvonicConfig.Schedule(() => ran.Add(AvonicConfig.Now().TotalMilliseconds), TimeSpan.FromMilliseconds(15));
        }, TimeSpan.FromMilliseconds(10));

        clock.At(20);

        Assert.Equal([10, 15], ran);
        Assert.Equal(1, clock.Pending);
    }

    [AvaloniaFact]
    public void A_Cancelled_Callback_Does_Not_Run()
    {
        using var clock = new TestClock();
        var ran = false;

        AvonicConfig.Schedule(() => ran = true, TimeSpan.FromMilliseconds(10)).Dispose();
        clock.At(100);

        Assert.False(ran);
        Assert.Equal(0, clock.Pending);
    }

    [AvaloniaFact]
    public void A_Frame_Is_A_Frame_Interval_After_It_Is_Requested_In_Or_Out_Of_A_Window()
    {
        using var clock = new TestClock();
        var inWindow = new Border();
        using var scene = new Scene(inWindow);
        var ran = new List<string>();

        clock.At(5);
        AvonicConfig.RequestFrame(inWindow, () => ran.Add($"window@{AvonicConfig.Now().TotalMilliseconds}"));
        AvonicConfig.RequestFrame(new Border(), () => ran.Add($"detached@{AvonicConfig.Now().TotalMilliseconds}"));

        clock.At(20);
        Assert.Empty(ran);

        clock.At(21);
        Assert.Equal(["window@21", "detached@21"], ran);
    }

    // As a real frame's (FrameCallbackTests): logged, and the frame's other callbacks run (#387).
    [AvaloniaFact]
    public void A_Frame_That_Throws_Is_Logged_And_The_Others_Run()
    {
        using var clock = new TestClock();
        using var log = new ErrorLog();
        var element = new Border();
        using var scene = new Scene(element);
        var ran = 0;
        AvonicConfig.RequestFrame(element, () => throw new InvalidOperationException("an app's handler"));
        AvonicConfig.RequestFrame(element, () => ran++);

        clock.At(16);

        Assert.Equal(1, ran);
        Assert.Equal(1, log.FrameThrew);
    }

    // A timer's isn't caught, and nor is a frame's outside a window, which is a timer.
    [AvaloniaFact]
    public void A_Timer_That_Throws_Is_Not_Caught()
    {
        using var clock = new TestClock();
        using var log = new ErrorLog();
        AvonicConfig.Schedule(() => throw new InvalidOperationException("a timer"), TimeSpan.FromMilliseconds(10));
        AvonicConfig.RequestFrame(new Border(), () => throw new InvalidOperationException("detached"));

        Assert.Equal("a timer", Assert.Throws<InvalidOperationException>(() => clock.At(10)).Message);
        Assert.Equal("detached", Assert.Throws<InvalidOperationException>(() => clock.At(16)).Message);
        Assert.Equal(0, log.FrameThrew);
    }

    [AvaloniaFact]
    public void Disposing_Puts_The_Previous_Hooks_Back()
    {
        var now = AvonicConfig.Now;
        var schedule = AvonicConfig.Schedule;
        var frame = AvonicConfig.RequestFrame;
        var eventTime = AvonicConfig.EventTime;

        new TestClock().Dispose();

        Assert.Same(now, AvonicConfig.Now);
        Assert.Same(schedule, AvonicConfig.Schedule);
        Assert.Same(frame, AvonicConfig.RequestFrame);
        Assert.Same(eventTime, AvonicConfig.EventTime);
    }

    // Two at once would leave the second's time installed when the first is disposed.
    [AvaloniaFact]
    public void A_Second_TestClock_Is_Refused()
    {
        using var clock = new TestClock();
        clock.At(10);

        Assert.Throws<InvalidOperationException>(() => new TestClock());
        Assert.Equal(TimeSpan.FromMilliseconds(10), AvonicConfig.Now());
    }

    [AvaloniaFact]
    public void A_TestClock_Can_Be_Installed_Again_Once_Disposed()
    {
        new TestClock().Dispose();

        using var clock = new TestClock();
        clock.At(10);

        Assert.Equal(TimeSpan.FromMilliseconds(10), AvonicConfig.Now());
    }

    // DispatcherTimer refuses a negative delay too; accepted, it would run in the past.
    [AvaloniaFact]
    public void A_Negative_Delay_Is_Refused()
    {
        using var clock = new TestClock();
        clock.At(100);

        Assert.Throws<ArgumentOutOfRangeException>(() => AvonicConfig.Schedule(() => { }, TimeSpan.FromMilliseconds(-10)));
    }

    [AvaloniaFact]
    public void At_Is_Refused_From_A_Callback_It_Is_Running()
    {
        using var clock = new TestClock();
        Exception? refused = null;
        AvonicConfig.Schedule(() => refused = Record.Exception(() => clock.At(200)), TimeSpan.FromMilliseconds(10));

        clock.At(20);

        Assert.IsType<InvalidOperationException>(refused);
        Assert.Equal(TimeSpan.FromMilliseconds(20), AvonicConfig.Now());
    }

    // A real dispatcher would yield between runs; At would spin for ever and hang the session.
    [AvaloniaFact]
    public void A_Timeline_Rescheduling_Itself_Without_A_Delay_Fails_Instead_Of_Hanging()
    {
        using var clock = new TestClock();
        void Step() => AvonicConfig.Schedule(Step, TimeSpan.Zero);
        AvonicConfig.Schedule(Step, TimeSpan.Zero);

        Assert.Throws<InvalidOperationException>(() => clock.At(16));
    }

    [AvaloniaFact]
    public void Time_Does_Not_Go_Back()
    {
        using var clock = new TestClock();
        clock.At(10);

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.At(5));
        Assert.Equal(TimeSpan.FromMilliseconds(10), AvonicConfig.Now());
    }
}
