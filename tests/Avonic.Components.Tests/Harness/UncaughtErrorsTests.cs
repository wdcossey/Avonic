using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;
using Avonic.Components.Tests.Behaviors;
using Avonic.Components.Tests.Gestures;
using Avonic.Components.Gestures;
using Xunit.Sdk;

namespace Avonic.Components.Tests.Harness;

/// <summary>
/// <see cref="UncaughtErrors"/>: a control logs what a handler or a callback throws and carries on, and a test that should fail
/// must still fail (#387).
/// </summary>
public class UncaughtErrorsTests
{
    private static void Fails() => Assert.Fail("a test's own assertion");

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Failing_Assertion_In_A_Frame_Fails_The_Test(bool logged)
    {
        using var clock = new TestClock();
        using var log = logged ? new ErrorLog() : null;
        var element = new Border();
        using var scene = new Scene(element);
        AvonicConfig.RequestFrame(element, Fails);

        Assert.Throws<FailException>(() => clock.At(16));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Failing_Assertion_In_An_Apps_Handler_Fails_The_Test(bool logged)
    {
        using var log = logged ? new ErrorLog() : null;
        var toggle = new AvonicToggle();
        toggle.AddHandler(AvonicToggle.IonChangeEvent, (_, _) => Fails());

        Assert.Throws<FailException>(() => ReportException.Raise(toggle, new ToggleChangeEventArgs(AvonicToggle.IonChangeEvent, toggle, true, "on")));
    }

    [AvaloniaFact]
    public void Any_Exception_A_Control_Logs_Fails_A_Test_That_Has_No_Log_Of_Its_Own()
    {
        using var clock = new TestClock();
        var element = new Border();
        using var scene = new Scene(element);
        AvonicConfig.RequestFrame(element, () => throw new InvalidOperationException("a bug"));

        Assert.Equal("a bug", Assert.Throws<InvalidOperationException>(() => clock.At(16)).Message);
    }
}
