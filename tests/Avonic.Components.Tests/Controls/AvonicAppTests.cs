using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Avonic.Components.Tests.Overlays;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// Ionic's <c>ion-app</c> and the utilities it starts. The measured cases (M1 and the rest) are from real Ionic 8 in Chromium, md,
/// 390 x 844, with Capacitor's events dispatched by hand: see docs/components/ion-app/PLAN.md.
/// </summary>
public class AvonicAppTests
{
    private static readonly string Focused = FocusVisible.FocusedPseudoClass;

    private static RoutedEventArgs Back(Window window)
    {
        var e = new RoutedEventArgs(TopLevel.BackRequestedEvent);
        window.RaiseEvent(e);
        Dispatcher.UIThread.RunJobs();
        return e;
    }

    private static Scene InApp(out AvonicApp app, Control? content = null)
    {
        app = new AvonicApp { Content = content ?? new Panel() };
        return new Scene(app);
    }

    // ── B: the hardware back button ──────────────────────────────────────────────────────────

    // Measured M1: handlers at 0, 100, 100, 99, -1: the second 100 runs, and its next() runs the first 100, which stops.
    [AvaloniaFact]
    public void B1_The_Highest_Priority_Runs_And_Of_Equal_Ones_The_Last_Registered_And_Next_Runs_The_Next()
    {
        using var scene = InApp(out _);
        var log = new List<string>();
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) =>
        {
            e.Register(0, next => { log.Add("p0"); next(); });
            e.Register(100, _ => log.Add("p100-first"));
            e.Register(100, next => { log.Add("p100-second"); next(); });
            e.Register(99, next => { log.Add("p99"); next(); });
            e.Register(-1, _ => log.Add("p-1"));
        });

        Back(scene.Window);
        Assert.Equal(["p100-second", "p100-first"], log);
    }

    // Measured M2d: a handler at 5 that calls next() twice runs 4 and then 3.
    [AvaloniaFact]
    public void B1_Each_Call_Of_Next_Runs_One_More()
    {
        using var scene = InApp(out _);
        var log = new List<string>();
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) =>
        {
            e.Register(5, next => { log.Add("5"); next(); next(); });
            e.Register(4, _ => log.Add("4"));
            e.Register(3, _ => log.Add("3"));
        });

        Back(scene.Window);
        Assert.Equal(["5", "4", "3"], log);
    }

    // Measured M2: a handler's 300 ms promise: a back press at 100 ms is ignored, one at 400 runs.
    [AvaloniaFact]
    public void B2_While_A_Handler_Is_Still_Running_A_Back_Press_Does_Nothing()
    {
        using var scene = InApp(out _);
        var runs = 0;
        TaskCompletionSource? pending = null;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) => e.Register(10, _ =>
        {
            runs++;
            pending = new TaskCompletionSource();
            return pending.Task;
        }));

        Back(scene.Window);
        var busy = Back(scene.Window);
        Assert.Equal(1, runs);
        Assert.True(busy.Handled);

        pending!.SetResult();
        Dispatcher.UIThread.RunJobs();
        Back(scene.Window);
        Assert.Equal(2, runs);
    }

    // Measured M2b: a handler that throws doesn't leave it busy.
    [AvaloniaFact]
    public void B2_A_Handler_That_Throws_Does_Not_Leave_It_Busy()
    {
        using var scene = InApp(out _);
        var log = new List<string>();
        var throws = true;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) => e.Register(20, _ =>
        {
            log.Add(throws ? "throws" : "after");
            if (throws)
            {
                throws = false;
                throw new InvalidOperationException("x");
            }
        }));

        Back(scene.Window);
        Back(scene.Window);
        Assert.Equal(["throws", "after"], log);
    }

    // Ionic's docs: "If no previous view exists in the navigation stack, nothing will happen." Capacitor's App plugin takes every
    // back press, so the app stays.
    [AvaloniaFact]
    public void B3_The_Back_Request_Is_Handled_Even_When_Nothing_Registers_Unless_The_Extension_Says_Not()
    {
        using var scene = InApp(out _);
        var raised = 0;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => raised++);
        Assert.True(Back(scene.Window).Handled);

        var before = AvonicConfig.HandleUnclaimedBack;
        AvonicConfig.HandleUnclaimedBack = false;
        try
        {
            Assert.False(Back(scene.Window).Handled);
            scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) => e.Register(0, _ => { }));
            Assert.True(Back(scene.Window).Handled);
        }
        finally
        {
            AvonicConfig.HandleUnclaimedBack = before;
        }

        Assert.Equal(3, raised);
    }

    // Measured M3b: hardwareBackButton true, no ion-app: no ionBackButton.
    [AvaloniaFact]
    public void B4_Without_An_App_Nothing_Is_Raised()
    {
        using var scene = new Scene(new Panel());
        var raised = 0;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => raised++);

        Back(scene.Window);
        Assert.Equal(0, raised);
    }

    // Measured M8: an alert with backdropDismiss takes the back press at 100 over the app's 0; one without leaves it to the app.
    [AvaloniaFact]
    public void B4_In_An_App_An_Overlay_Takes_The_Back_Press_At_100_And_One_That_Cannot_Leaves_It()
    {
        using var stage = new AvonicOverlayTests.Stage();
        var app = new AvonicApp();
        var content = stage.Window.Content;
        stage.Window.Content = null;
        app.Content = content;
        stage.Window.Content = app;
        AvonicOverlayTests.Stage.Settle();
        Assert.True(HardwareBackButton.IsStarted(stage.Window));

        var log = new List<string>();
        stage.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) => e.Register(0, _ => log.Add("app@0")));
        var overlay = stage.Watch(new TestOverlay());
        overlay.Present(stage.Window);
        stage.At(200);

        stage.Window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        stage.At(400);
        Assert.Contains("didDismiss(,backdrop)@376", stage.Log);
        Assert.Empty(log);

        var stays = stage.Watch(new TestOverlay { BackdropDismiss = false }, "b");
        stays.Present(stage.Window);
        stage.At(600);
        stage.Window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        stage.At(800);
        Assert.Equal(["app@0"], log);
        Assert.DoesNotContain(stage.Log, entry => entry.StartsWith("bwillDismiss", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void B4_An_Overlay_Shown_Before_The_App_Was_Attached_Still_Goes_Through_The_Registry()
    {
        using var stage = new AvonicOverlayTests.Stage();
        var first = stage.Watch(new TestOverlay(), "first");
        first.Present(stage.Window);
        stage.At(200);
        _ = first.Dismiss();
        stage.At(400);

        var content = stage.Window.Content;
        stage.Window.Content = null;
        stage.Window.Content = new AvonicApp { Content = content };
        AvonicOverlayTests.Stage.Settle();
        var log = new List<string>();
        stage.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) => e.Register(200, _ => log.Add("app@200")));
        var overlay = stage.Watch(new TestOverlay(), "b");
        overlay.Present(stage.Window);
        stage.At(600);

        stage.Window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        stage.At(800);
        Assert.Equal(["app@200"], log);
        Assert.DoesNotContain(stage.Log, entry => entry.StartsWith("bwillDismiss", StringComparison.Ordinal));
    }

    // Measured M7: hardwareBackButton false: no ionBackButton.
    [AvaloniaFact]
    public void B5_With_The_Config_Off_Nothing_Is_Raised_And_An_Overlay_Stays()
    {
        var before = AvonicConfig.HardwareBackButton;
        AvonicConfig.HardwareBackButton = false;
        try
        {
            using var stage = new AvonicOverlayTests.Stage();
            var content = stage.Window.Content;
            stage.Window.Content = null;
            stage.Window.Content = new AvonicApp { Content = content };
            AvonicOverlayTests.Stage.Settle();
            var raised = 0;
            stage.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => raised++);
            var overlay = stage.Watch(new TestOverlay());
            overlay.Present(stage.Window);
            stage.At(200);

            var e = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            stage.Window.RaiseEvent(e);
            stage.At(400);
            Assert.Equal(0, raised);
            Assert.False(e.Handled);
            Assert.DoesNotContain(stage.Log, entry => entry.Contains("Dismiss", StringComparison.Ordinal));
        }
        finally
        {
            AvonicConfig.HardwareBackButton = before;
        }
    }

    [AvaloniaFact]
    public void B6_An_App_Taken_Out_Stops_Raising_It()
    {
        using var scene = InApp(out _);
        var raised = 0;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => raised++);
        Back(scene.Window);

        scene.Window.Content = new Panel();
        Dispatcher.UIThread.RunJobs();
        Back(scene.Window);
        Assert.Equal(1, raised);
        Assert.False(HardwareBackButton.IsStarted(scene.Window));
    }

    [AvaloniaFact]
    public void B7_A_Back_Request_The_App_Has_Already_Handled_Is_Left_Alone()
    {
        var inner = new Button();
        using var scene = InApp(out _, inner);
        var raised = 0;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => raised++);
        inner.AddHandler(TopLevel.BackRequestedEvent, (_, e) => e.Handled = true);

        inner.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, raised);
    }

    [AvaloniaFact]
    public void B8_Alt_Left_Is_A_Back_Press_On_Desktop()
    {
        using var scene = InApp(out _);
        var raised = 0;
        scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => raised++);

        scene.Window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        scene.Window.KeyReleaseQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, raised);
    }

    // Ionic raises ionBackButton with dispatchEvent, which reports a listener's exception and goes on: every other listener registers,
    // and the press stays in the app. Avalonia's route stops at the listener that threw: an app's after it don't hear it, but
    // Avonic's own, which an overlay adds at its first present, after an app's added at startup, still do (#360).
    [AvaloniaFact]
    public void B9_A_Listener_That_Throws_Is_Logged_And_The_Overlays_Own_Still_Registers()
    {
        var sink = new AvonicNavTests.ErrorSink();
        var previous = Avalonia.Logging.Logger.Sink;
        Avalonia.Logging.Logger.Sink = sink;
        try
        {
            using var stage = new AvonicOverlayTests.Stage();
            var app = new AvonicApp();
            var content = stage.Window.Content;
            stage.Window.Content = null;
            app.Content = content;
            stage.Window.Content = app;
            AvonicOverlayTests.Stage.Settle();

            var log = new List<string>();
            stage.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, e) => e.Register(0, _ => log.Add("app@0")));
            stage.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => throw new InvalidOperationException("an app's listener"));
            var overlay = stage.Watch(new TestOverlay());
            overlay.Present(stage.Window);
            stage.At(200);

            // The overlay's listener, after the one that threw, still registers at 100: it dismisses, and the request is handled.
            var e = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            stage.Window.RaiseEvent(e);
            stage.At(400);
            Assert.True(e.Handled);
            Assert.Contains("didDismiss(,backdrop)@376", stage.Log);
            Assert.Empty(log);
            Assert.Contains(sink.Messages, m => m.Contains("threw", StringComparison.Ordinal));

            // With no overlay, the app's own handler runs, and the next press too.
            Assert.True(Back(stage.Window).Handled);
            Assert.True(Back(stage.Window).Handled);
            Assert.Equal(["app@0", "app@0"], log);
        }
        finally
        {
            Avalonia.Logging.Logger.Sink = previous;
        }
    }

    [AvaloniaFact]
    public void B9_An_Own_Listener_The_Route_Reached_Before_The_Throw_Hears_It_Once()
    {
        var sink = new AvonicNavTests.ErrorSink();
        var previous = Avalonia.Logging.Logger.Sink;
        Avalonia.Logging.Logger.Sink = sink;
        try
        {
            using var scene = InApp(out _);
            var heard = new List<string>();
            EventHandler<BackButtonEventArgs> before = (_, _) => heard.Add("before");
            EventHandler<BackButtonEventArgs> after = (_, _) => heard.Add("after");
            HardwareBackButton.AddOwnListener(scene.Window, before);
            scene.Window.AddHandler(HardwareBackButton.IonBackButtonEvent, (_, _) => throw new InvalidOperationException("an app's listener"));
            HardwareBackButton.AddOwnListener(scene.Window, after);

            Back(scene.Window);
            Assert.Equal(["before", "after"], heard);

            // Taken away, neither hears it.
            HardwareBackButton.RemoveOwnListener(scene.Window, before);
            HardwareBackButton.RemoveOwnListener(scene.Window, after);
            heard.Clear();
            Back(scene.Window);
            Assert.Empty(heard);
        }
        finally
        {
            Avalonia.Logging.Logger.Sink = previous;
        }
    }

    // ── K: keyboard assist ───────────────────────────────────────────────────────────────────

    internal sealed class FakePane
    {
        private EventHandler<InputPaneStateEventArgs>? _stateChanged;

        public FakePane()
        {
            Pane = DispatchProxy.Create<IInputPane, Proxy>();
            ((Proxy)(object)Pane).Owner = this;
        }

        public IInputPane Pane { get; }

        public InputPaneState State { get; private set; }

        public Rect OccludedRect { get; private set; }

        /// <summary>A phone's pane: at the bottom of a 390 by 844 top level.</summary>
        public void Set(InputPaneState state, double height, double durationMs) =>
            Set(state, state == InputPaneState.Open ? new Rect(0, 844 - height, 390, height) : default, durationMs);

        /// <summary>
        /// A pane at <paramref name="occluded"/>, in the top level's coordinates. Windows' reaches wherever the touch keyboard is on the
        /// screen, inside the window or not, with no animation; closed, it's an empty rect.
        /// </summary>
        public void Set(InputPaneState state, Rect occluded, double durationMs = 0)
        {
            var start = OccludedRect;
            State = state;
            OccludedRect = occluded;
            _stateChanged?.Invoke(Pane, new InputPaneStateEventArgs(state, start, OccludedRect, TimeSpan.FromMilliseconds(durationMs), null));
            Dispatcher.UIThread.RunJobs();
        }

        public class Proxy : DispatchProxy
        {
            public FakePane? Owner { get; set; }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                var owner = Owner!;
                switch (targetMethod?.Name)
                {
                    case "get_State":
                        return owner.State;
                    case "get_OccludedRect":
                        return owner.OccludedRect;
                    case "add_StateChanged":
                        owner._stateChanged += (EventHandler<InputPaneStateEventArgs>)args![0]!;
                        return null;
                    case "remove_StateChanged":
                        owner._stateChanged -= (EventHandler<InputPaneStateEventArgs>)args![0]!;
                        return null;
                    default:
                        throw new NotSupportedException(targetMethod?.Name);
                }
            }
        }
    }

    /// <summary>A window in an app, given a fake input pane before the app is attached.</summary>
    private sealed class KeyboardStage : IDisposable
    {
        private readonly Func<TopLevel, IInputPane?> _previous = KeyboardController.InputPaneOf;

        public KeyboardStage(bool inApp = true)
        {
            Clock = new TestClock();
            Window = new Window { Width = 390, Height = 844 };
            var pane = Pane.Pane;
            var window = Window;
            var previous = _previous;
            KeyboardController.InputPaneOf = candidate => ReferenceEquals(candidate, window) ? pane : previous(candidate);
            Window.Content = inApp ? new AvonicApp() : new Panel();
            Window.AddHandler(KeyboardAssist.IonKeyboardDidShowEvent, (_, e) => Log.Add($"show {e.KeyboardHeight}@{Clock.Now.TotalMilliseconds}"));
            Window.AddHandler(KeyboardAssist.IonKeyboardDidHideEvent, (_, _) => Log.Add($"hide@{Clock.Now.TotalMilliseconds}"));
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public TestClock Clock { get; }

        public FakePane Pane { get; } = new();

        public Window Window { get; }

        public List<string> Log { get; } = [];

        public void Dispose()
        {
            Window.Close();
            Dispatcher.UIThread.RunJobs();
            KeyboardController.InputPaneOf = _previous;
            Clock.Dispose();
        }
    }

    // Measured M5: keyboardDidShow 300, keyboardDidShow 320, keyboardDidHide twice: show 300, show 320, hide, hide.
    [AvaloniaFact]
    public void K1_Each_Opening_And_Closing_Raises_Its_Event_With_The_Height_Once_The_Pane_Has_Moved()
    {
        using var stage = new KeyboardStage();
        stage.Pane.Set(InputPaneState.Open, 300, 250);
        stage.Clock.At(249);
        Assert.Empty(stage.Log);
        stage.Clock.At(250);
        Assert.Equal(["show 300@250"], stage.Log);

        stage.Pane.Set(InputPaneState.Open, 320, 0);
        stage.Clock.At(250);
        stage.Pane.Set(InputPaneState.Closed, 0, 200);
        stage.Clock.At(450);
        stage.Pane.Set(InputPaneState.Closed, 0, 0);
        stage.Clock.At(450);
        Assert.Equal(["show 300@250", "show 320@250", "hide@450", "hide@450"], stage.Log);
    }

    [AvaloniaFact]
    public void K2_A_Change_Before_The_Last_Has_Finished_Replaces_It()
    {
        using var stage = new KeyboardStage();
        stage.Pane.Set(InputPaneState.Open, 300, 250);
        stage.Clock.At(100);
        stage.Pane.Set(InputPaneState.Closed, 0, 150);
        stage.Clock.At(400);
        Assert.Equal(["hide@250"], stage.Log);
    }

    [AvaloniaFact]
    public void K3_Without_An_App_Nothing_Is_Raised()
    {
        using var stage = new KeyboardStage(inApp: false);
        stage.Pane.Set(InputPaneState.Open, 300, 0);
        stage.Clock.At(100);
        Assert.Empty(stage.Log);
    }

    /// <summary>
    /// Ionic raises both with <c>dispatchEvent</c>, which reports a listener's exception and returns: it's logged, and the next change
    /// of the keyboard is heard (#387).
    /// </summary>
    [AvaloniaFact]
    public void K4_A_Throwing_Handler_Is_Logged_And_The_Next_Change_Is_Raised()
    {
        using var log = new Behaviors.ErrorLog();
        using var stage = new KeyboardStage();
        stage.Window.AddHandler(KeyboardAssist.IonKeyboardDidShowEvent, (_, _) => throw new InvalidOperationException("an app's handler"));
        stage.Window.AddHandler(KeyboardAssist.IonKeyboardDidHideEvent, (_, _) => throw new InvalidOperationException("an app's handler"));

        stage.Pane.Set(InputPaneState.Open, 300, 0);
        stage.Clock.At(10);
        stage.Pane.Set(InputPaneState.Closed, 0, 0);
        stage.Clock.At(20);

        Assert.Equal(["show 300@0", "hide@10"], stage.Log);
        Assert.Equal(2, log.HandlerThrew);
    }

    // ── F: setFocus ──────────────────────────────────────────────────────────────────────────

    private static bool Shows(Control control) => ((IPseudoClasses)control.Classes).Contains(Focused);

    private sealed class FocusStage : IDisposable
    {
        public FocusStage()
        {
            A = new Border { Width = 50, Height = 50, Background = Avalonia.Media.Brushes.Transparent };
            B = new Border { Width = 50, Height = 50 };
            C = new Border { Width = 50, Height = 50 };
            First = new Button { Content = "1" };
            Second = new Button { Content = "2" };
            FocusVisible.SetIsEnabled(Second, true);
            App = new AvonicApp { Content = new StackPanel { Children = { A, B, C, First, Second } } };
            Scene = new Scene(App);
        }

        public AvonicApp App { get; }

        public Border A { get; }

        public Border B { get; }

        public Border C { get; }

        public Button First { get; }

        public Button Second { get; }

        public Scene Scene { get; }

        public Window Window => Scene.Window;

        public void Key(PhysicalKey key)
        {
            Window.KeyPressQwerty(key, RawInputModifiers.None);
            Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose() => Scene.Dispose();
    }

    // Measured M6: setFocus([a, b]) a and b; setFocus([cc]) only cc; setFocus([]) none.
    [AvaloniaFact]
    public void F1_SetFocus_Shows_The_Ring_On_Exactly_Those_Elements()
    {
        using var stage = new FocusStage();
        stage.App.SetFocus(stage.A, stage.B);
        Assert.True(Shows(stage.A));
        Assert.True(Shows(stage.B));
        Assert.False(Shows(stage.C));

        stage.App.SetFocus(stage.C);
        Assert.False(Shows(stage.A));
        Assert.False(Shows(stage.B));
        Assert.True(Shows(stage.C));

        stage.App.SetFocus();
        Assert.False(Shows(stage.C));
    }

    // Measured M6: Tab keeps it, 'a' clears it; a mousedown or touchstart clears it.
    [AvaloniaFact]
    public void F2_A_Focus_Key_Keeps_It_And_Any_Other_Key_Or_A_Press_Clears_It()
    {
        using var stage = new FocusStage();
        stage.App.SetFocus(stage.C);
        stage.Window.KeyPressQwerty(PhysicalKey.ShiftLeft, RawInputModifiers.None);
        stage.Window.KeyReleaseQwerty(PhysicalKey.ShiftLeft, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shows(stage.C));

        stage.Key(PhysicalKey.A);
        Assert.False(Shows(stage.C));

        stage.App.SetFocus(stage.A);
        stage.Window.MouseDown(new Point(380, 830), MouseButton.Left);
        stage.Window.MouseUp(new Point(380, 830), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.A));
    }

    // Measured M6: after a touch, with nothing focused, b1.focus() leaves a (a focusin outside keyboard mode, and no focusout); after
    // Tab, focus on b1 clears a and shows b1's; a blur to the body clears it.
    [AvaloniaFact]
    public void F3_Focus_By_Code_From_Nothing_Keeps_It_Focus_By_Keyboard_Or_Focus_Leaving_Everything_Clears_It()
    {
        using var stage = new FocusStage();
        stage.App.SetFocus(stage.A);
        stage.First.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shows(stage.A));

        stage.Second.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.A));
        Assert.True(Shows(stage.Second));

        stage.App.SetFocus(stage.A);
        Assert.False(Shows(stage.Second));
        // The focused button is turned off, and Avalonia leaves nothing focused, as a blur leaves the body.
        stage.Second.IsEnabled = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Window.FocusManager!.GetFocusedElement());
        Assert.False(Shows(stage.A));
    }

    [AvaloniaFact]
    public void F4_SetFocus_On_The_Element_With_Keyboard_Focus_Keeps_It_Until_Focus_Moves_On()
    {
        using var stage = new FocusStage();
        stage.Second.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        stage.App.SetFocus(stage.Second);
        Assert.True(Shows(stage.Second));

        stage.First.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.Second));

        // Given while focus is elsewhere, and then reached by Tab: it shows, as Ionic's focusin gives it its own.
        stage.App.SetFocus(stage.Second);
        stage.Second.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shows(stage.Second));
    }

    // ── I: input shims (scroll assist and scroll padding) ────────────────────────────────────

    /// <summary>
    /// The measured page: a 56 high header, then a content with 11 rows of 48, the field's item, and <paramref name="after"/> more
    /// rows, in 390 by 844, in an app with the shims on.
    /// </summary>
    private sealed class ShimStage : IDisposable
    {
        private readonly bool _shims = AvonicConfig.InputShims;
        private readonly Func<TopLevel, IInputPane?> _paneOf = KeyboardController.InputPaneOf;
        private readonly Func<string, bool> _isPlatform = InputShims.IsPlatform;

        /// <param name="pane">The top level's input pane, as on Windows, Android and iOS; none by default.</param>
        /// <param name="platform">The platform, as <see cref="OperatingSystem.IsOSPlatform"/> names it: Android by default.</param>
        /// <param name="before">How many rows of 48 are before the field's item: 11 by default, 1 with <paramref name="safe"/>.</param>
        public ShimStage(int after = 11, bool inApp = true, bool safe = false, bool shims = true, FakePane? pane = null,
            string platform = "android", int? before = null)
        {
            AvonicConfig.InputShims = shims;
            InputShims.IsPlatform = os => os == platform;
            Clock = new TestClock();
            var rows = new StackPanel();
            for (var i = 0; i < (before ?? (safe ? 1 : 11)); i++)
            {
                rows.Children.Add(new Border { Height = 48 });
            }

            Input = new AvonicInput();
            Item = new AvonicItem { Content = Input, Height = 48 };
            rows.Children.Add(Item);
            for (var i = 0; i < after; i++)
            {
                rows.Children.Add(new Border { Height = 48 });
            }

            Content = new AvonicContent { Content = rows };
            var header = Other;
            DockPanel.SetDock(header, Dock.Top);
            var page = new DockPanel { Children = { header, Content } };
            Control root = inApp ? new AvonicApp { Content = page } : page;
            if (pane is not null)
            {
                var previous = _paneOf;
                KeyboardController.InputPaneOf = top => ReferenceEquals(top.Content, root) ? pane.Pane : previous(top);
            }

            Scene = new Scene(root);
            Dispatcher.UIThread.RunJobs();
        }

        public TestClock Clock { get; }

        public AvonicInput Input { get; }

        public AvonicItem Item { get; }

        /// <summary>The header: a button, to move focus to.</summary>
        public Button Other { get; } = new() { Height = 56, Content = "Other" };

        public AvonicContent Content { get; }

        public Scene Scene { get; }

        public double Offset => Content.GetScrollElement()!.Offset.Y;

        public TextBox Native => Input.GetVisualDescendants().OfType<TextBox>().First();

        public void At(double ms)
        {
            while (Clock.Now.TotalMilliseconds < ms)
            {
                Clock.At(Math.Min(Math.Floor(Clock.Now.TotalMilliseconds) + 1, ms));
                Dispatcher.UIThread.RunJobs();
            }
        }

        public void Dispose()
        {
            Scene.Dispose();
            Clock.Dispose();
            AvonicConfig.InputShims = _shims;
            KeyboardController.InputPaneOf = _paneOf;
            InputShims.IsPlatform = _isPlatform;
        }
    }

    // Measured: the item at 584 to 632 in a content from 56, 844 high: --keyboard-offset 290px at once, scrollTop 15 in the next
    // frame, 128 by 408 ms (min(400, 128 / 0.3)), and 0px about 120 ms after the blur.
    [AvaloniaFact]
    public void I1_A_Field_The_Keyboard_Would_Cover_Pads_The_Content_And_Scrolls_It_Above_The_Keyboard()
    {
        using var stage = new ShimStage();
        Assert.Equal(new Rect(0, 584, 390, 48), new Rect(stage.Item.TranslatePoint(default, stage.Scene.Window)!.Value, stage.Item.Bounds.Size));
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(290, stage.Content.KeyboardOffset);
        Assert.Equal(0, stage.Offset);

        stage.At(100);
        Assert.InRange(stage.Offset, 1, 127);
        stage.At(450);
        Assert.Equal(128, stage.Offset);

        stage.Other.Focus();
        Dispatcher.UIThread.RunJobs();
        var blurred = stage.Clock.Now.TotalMilliseconds;
        stage.At(blurred + 119);
        Assert.Equal(290, stage.Content.KeyboardOffset);
        stage.At(blurred + 120);
        Assert.Equal(0, stage.Content.KeyboardOffset);
    }

    // Measured on the short page: room for 78 only, so it waits a second for the keyboard, then scrolls as far as it can.
    [AvaloniaFact]
    public void I2_With_Too_Little_Room_It_Waits_For_The_Keyboard_Or_A_Second()
    {
        using var stage = new ShimStage(after: 0);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(290, stage.Content.KeyboardOffset);
        stage.At(999);
        Assert.Equal(0, stage.Offset);
        stage.At(1500);
        Assert.Equal(78, stage.Offset);
    }

    private static void KeyboardShows(Window window, double height) =>
        window.RaiseEvent(new KeyboardDidShowEventArgs(KeyboardAssist.IonKeyboardDidShowEvent, window, height));

    [AvaloniaFact]
    public void I2_The_Keyboard_Showing_Ends_The_Wait()
    {
        using var stage = new ShimStage(after: 0);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(300);
        KeyboardShows(stage.Scene.Window, 290);
        stage.At(350);
        Assert.InRange(stage.Offset, 1, 77);
        stage.At(800);
        Assert.Equal(78, stage.Offset);
    }

    // scroll-assist.js: a later ionKeyboardDidShow is the keyboard changing, and runs it again with the keyboard's own height,
    // without waiting. Here the first does too, once the focus's scroll has ended (a deviation: see I8). With 300 after the
    // scroll to 128, the item's bottom at 504 is 10 below 844 - 300 - 50; with 400 after that, the bottom at 494 is 100 below 394.
    [AvaloniaFact]
    public void I5_A_Later_Keyboard_Show_Runs_It_Again_With_The_Keyboard_s_Height()
    {
        using var stage = new ShimStage();
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(450);
        KeyboardShows(stage.Scene.Window, 300);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(900);
        Assert.Equal(138, stage.Offset);

        KeyboardShows(stage.Scene.Window, 400);
        Assert.Equal(400, stage.Content.KeyboardOffset);
        stage.At(1400);
        Assert.Equal(238, stage.Offset);
    }

    // Measured on a Pixel 8: the keyboard is about 355, and Ionic's 290 left the field under it, as Avalonia doesn't scroll a
    // focused field into what the keyboard leaves, as Chrome does. A first show of 355 during the focus's scroll runs it again when
    // that ends: the item's bottom at 504 is 65 below 844 - 355 - 50.
    [AvaloniaFact]
    public void I8_The_Keyboard_s_Own_Height_Runs_It_Again_When_The_Scroll_Ends()
    {
        using var stage = new ShimStage();
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(200);
        KeyboardShows(stage.Scene.Window, 355);
        Assert.Equal(290, stage.Content.KeyboardOffset);
        stage.At(450);
        Assert.Equal(355, stage.Content.KeyboardOffset);
        stage.At(1000);
        Assert.Equal(193, stage.Offset);
    }

    // Measured on a Pixel 8: the keyboard's 354.3 is above the 24 high navigation bar, which the top level reaches under, edge to
    // edge. Without the bar taken off, the item ended 26 above the keyboard. With it, the bottom at 632 is 152 below
    // 844 - 24 - 290 - 50.
    [AvaloniaFact]
    public void I9_The_Navigation_Bar_Under_The_Keyboard_Is_Not_Room()
    {
        var previous = AppSafeArea.InsetsOf;
        var fake = new FakeInsets();
        fake.Set(new Thickness(0, 50.3, 0, 24));
        AppSafeArea.InsetsOf = _ => fake.Insets;
        try
        {
            using var stage = new ShimStage();
            stage.Native.Focus();
            Dispatcher.UIThread.RunJobs();
            stage.At(600);
            Assert.Equal(152, stage.Offset);
        }
        finally
        {
            AppSafeArea.InsetsOf = previous;
        }
    }

    // The same height as the estimate changes nothing.
    [AvaloniaFact]
    public void I8_A_Keyboard_Of_The_Estimated_Height_Changes_Nothing()
    {
        using var stage = new ShimStage();
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(200);
        KeyboardShows(stage.Scene.Window, 290);
        stage.At(1000);
        Assert.Equal(128, stage.Offset);
        Assert.Equal(290, stage.Content.KeyboardOffset);
    }

    // input-shims.js: scrollAssist, scrollPadding and keyboardHeight from the config.
    [AvaloniaFact]
    public void I6_ScrollAssist_ScrollPadding_And_KeyboardHeight_Come_From_The_Config()
    {
        var (assist, padding, height) = (AvonicConfig.ScrollAssist, AvonicConfig.ScrollPadding, AvonicConfig.KeyboardHeight);
        try
        {
            AvonicConfig.ScrollAssist = false;
            using (var off = new ShimStage())
            {
                off.Native.Focus();
                Dispatcher.UIThread.RunJobs();
                off.At(500);
                Assert.Equal(0, off.Content.KeyboardOffset);
                Assert.Equal(0, off.Offset);
            }

            // Without padding there's still room on this page, 1104 - 788, so it scrolls the same.
            AvonicConfig.ScrollAssist = true;
            AvonicConfig.ScrollPadding = false;
            using (var unpadded = new ShimStage())
            {
                unpadded.Native.Focus();
                Dispatcher.UIThread.RunJobs();
                unpadded.At(500);
                Assert.Equal(0, unpadded.Content.KeyboardOffset);
                Assert.Equal(128, unpadded.Offset);
            }

            // A 400 keyboard: the item's bottom, 632, is 238 below 844 - 400 - 50.
            AvonicConfig.ScrollPadding = true;
            AvonicConfig.KeyboardHeight = 400;
            using var taller = new ShimStage();
            taller.Native.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(400, taller.Content.KeyboardOffset);
            taller.At(500);
            Assert.Equal(238, taller.Offset);
        }
        finally
        {
            (AvonicConfig.ScrollAssist, AvonicConfig.ScrollPadding, AvonicConfig.KeyboardHeight) = (assist, padding, height);
        }
    }

    // scroll-assist.js: a password field with too little room waits for a second ionKeyboardDidShow, for iOS's passwords bar.
    [AvaloniaFact]
    public void I7_A_Password_Field_Waits_For_A_Second_Keyboard_Show()
    {
        using var stage = new ShimStage(after: 0);
        stage.Input.Type = InputType.Password;
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(200);
        KeyboardShows(stage.Scene.Window, 290);
        stage.At(500);
        Assert.Equal(0, stage.Offset);
        KeyboardShows(stage.Scene.Window, 290);
        stage.At(950);
        Assert.Equal(78, stage.Offset);
    }

    // The scroll that waits for the keyboard hears it past an app's handler that throws, so it doesn't wait out its second (#387).
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void I7_A_Throwing_App_Handler_Does_Not_Keep_The_Scroll_Waiting(bool password)
    {
        using var log = new Behaviors.ErrorLog();
        var pane = new FakePane();
        using var stage = new ShimStage(after: 0, pane: pane);
        stage.Scene.Window.AddHandler(KeyboardAssist.IonKeyboardDidShowEvent, (_, _) => throw new InvalidOperationException("an app's handler"));
        stage.Input.Type = password ? InputType.Password : InputType.Text;
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(200);
        Assert.Equal(0, stage.Offset);

        pane.Set(InputPaneState.Open, 290, 0);
        stage.At(210);
        if (password)
        {
            // Its second show: the passwords bar.
            stage.At(400);
            Assert.Equal(0, stage.Offset);
            pane.Set(InputPaneState.Open, 290, 0);
            stage.At(410);
        }

        // To the end of the page, as in I7 above.
        stage.At(900);
        Assert.Equal(78, stage.Offset);
        Assert.Equal(password ? 2 : 1, log.HandlerThrew);
    }

    [AvaloniaFact]
    public void I3_A_Field_Already_Clear_Of_The_Keyboard_Neither_Pads_Nor_Scrolls()
    {
        using var stage = new ShimStage(safe: true);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(500);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.Equal(0, stage.Offset);
    }

    [AvaloniaFact]
    public void I4_Nothing_With_The_Shims_Off_Or_Without_An_App()
    {
        foreach (var make in new Func<ShimStage>[] { () => new ShimStage(shims: false), () => new ShimStage(inApp: false) })
        {
            using (var stage = make())
            {
                stage.Native.Focus();
                Dispatcher.UIThread.RunJobs();
                stage.At(500);
                Assert.Equal(0, stage.Content.KeyboardOffset);
                Assert.Equal(0, stage.Offset);
            }
        }
    }

    // Second review: a field that can't reach its place doesn't run the assist again and again. With 355 the rerun pads by 355,
    // which gives room for 143 (576 + 355 - 788), short of the 193 it wants: it scrolls that far, once, and everything stops.
    [AvaloniaFact]
    public void I10_A_Field_That_Cannot_Reach_Its_Place_Stops()
    {
        using var stage = new ShimStage(after: 0);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(300);
        KeyboardShows(stage.Scene.Window, 355);
        stage.At(3000);
        Assert.Equal(143, stage.Offset);
        Assert.Equal(0, stage.Clock.Pending);
    }

    /// <summary>Fields with <paramref name="rowsBefore"/> 48 rows before each, then 11 more, under a 56 header, in an app.</summary>
    private sealed class FieldsStage : IDisposable
    {
        private readonly bool _shims = AvonicConfig.InputShims;
        private readonly Func<string, bool> _isPlatform = InputShims.IsPlatform;

        /// <summary>On Android, as Ionic's flow is a phone's.</summary>
        public FieldsStage(params int[] rowsBefore)
        {
            AvonicConfig.InputShims = true;
            InputShims.IsPlatform = os => os == "android";
            Clock = new TestClock();
            var rows = new StackPanel();
            foreach (var count in rowsBefore)
            {
                for (var i = 0; i < count; i++)
                {
                    rows.Children.Add(new Border { Height = 48 });
                }

                var input = new AvonicInput();
                Inputs.Add(input);
                rows.Children.Add(new AvonicItem { Content = input, Height = 48 });
            }

            for (var i = 0; i < 11; i++)
            {
                rows.Children.Add(new Border { Height = 48 });
            }

            Content = new AvonicContent { Content = rows };
            var header = new Button { Height = 56, Content = "Other" };
            DockPanel.SetDock(header, Dock.Top);
            App = new AvonicApp { Content = new DockPanel { Children = { header, Content } } };
            Other = header;
            Scene = new Scene(App);
            Dispatcher.UIThread.RunJobs();
        }

        public TestClock Clock { get; }

        public List<AvonicInput> Inputs { get; } = [];

        public AvonicContent Content { get; }

        public AvonicApp App { get; }

        public Button Other { get; }

        public Scene Scene { get; }

        public double Offset => Content.GetScrollElement()!.Offset.Y;

        public void Focus(int field)
        {
            Inputs[field].GetVisualDescendants().OfType<TextBox>().First().Focus();
            Dispatcher.UIThread.RunJobs();
        }

        public void At(double ms)
        {
            while (Clock.Now.TotalMilliseconds < ms)
            {
                Clock.At(Math.Min(Math.Floor(Clock.Now.TotalMilliseconds) + 1, ms));
                Dispatcher.UIThread.RunJobs();
            }
        }

        public void Dispose()
        {
            Scene.Dispose();
            Clock.Dispose();
            AvonicConfig.InputShims = _shims;
            InputShims.IsPlatform = _isPlatform;
        }
    }

    // Second review: a field focused while the keyboard is already open reckons with its own height, as no show comes for it.
    // A at 488 to 536: 32 with 290, then 65 more with 355, 97. B at 584 to 632, so 535 at 97: with 355, 96 more, 193.
    [AvaloniaFact]
    public void I11_A_Second_Field_With_The_Keyboard_Open_Reckons_With_Its_Height()
    {
        using var stage = new FieldsStage(9, 1);
        stage.Focus(0);
        stage.At(300);
        KeyboardShows(stage.Scene.Window, 355);
        stage.At(1000);
        Assert.Equal(97, stage.Offset);

        stage.Focus(1);
        Assert.Equal(355, stage.Content.KeyboardOffset);
        stage.At(1600);
        Assert.Equal(193, stage.Offset);

        // Closed, the next field reckons with the estimate again.
        stage.Scene.Window.RaiseEvent(new RoutedEventArgs(KeyboardAssist.IonKeyboardDidHideEvent, stage.Scene.Window));
        stage.Other.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(2000);
        stage.Content.GetScrollElement()!.Offset = default;
        Dispatcher.UIThread.RunJobs();
        stage.Focus(1);
        Assert.Equal(290, stage.Content.KeyboardOffset);
    }

    // Second review: an app taken out with a padding pending forgets it, so a field clear of the keyboard in the next one isn't
    // padded by it. Field 0 at 104 to 152 is clear; field 1 at 632 to 680 isn't.
    [AvaloniaFact]
    public void I12_An_App_Taken_Out_Forgets_Its_Padding()
    {
        using var stage = new FieldsStage(1, 10);
        stage.Focus(1);
        stage.At(600);
        Assert.Equal(290, stage.Content.KeyboardOffset);
        stage.Other.Focus();
        Dispatcher.UIThread.RunJobs();

        stage.Scene.Window.Content = null;
        Dispatcher.UIThread.RunJobs();
        stage.Scene.Window.Content = stage.App;
        Dispatcher.UIThread.RunJobs();
        stage.Content.GetScrollElement()!.Offset = default;
        Dispatcher.UIThread.RunJobs();

        stage.Focus(0);
        stage.At(1500);
        Assert.Equal(0, stage.Content.KeyboardOffset);
    }

    // Second review: a SetFocus ring that Tab then reaches stays, now the keyboard's, as Ionic's keyboard-mode focusin replaces the
    // set; then focus moved by code takes it off. Since #303 any focus leaving it would (F7), whichever kind of ring it is.
    [AvaloniaFact]
    public void F6_A_Ring_From_SetFocus_Reached_By_Tab_Goes_When_Code_Moves_Focus()
    {
        using var stage = new FocusStage();
        stage.App.SetFocus(stage.Second);
        stage.Second.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shows(stage.Second));

        stage.First.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.Second));
    }

    // #303, measured in Chromium: with b0 focused (by script or by a tap), setFocus([a]), then b1.focus(): the focusout from b0
    // clears a, as Chromium's activeElement is the body during every focusout, and the focusin outside keyboard mode gives b1
    // nothing. So does a focus move to a plain element (a tabindex=-1 div).
    [AvaloniaFact]
    public void F7_A_Ring_From_SetFocus_Goes_When_Code_Moves_Focus_From_An_Element()
    {
        using var stage = new FocusStage();
        stage.First.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.App.SetFocus(stage.A);
        Assert.True(Shows(stage.A));

        stage.Second.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.A));
        Assert.False(Shows(stage.Second));

        // A ring given to the focused element itself goes as well when focus leaves it for another, by code.
        stage.App.SetFocus(stage.Second);
        stage.First.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.Second));
    }

    // scroll-data.js rounds with Math.round, which takes a half up: 12.5 above the safe top is -12, not -13.
    [AvaloniaFact]
    public void I13_The_Scroll_Amount_Rounds_A_Half_Up_As_Math_Round_Does()
    {
        var (amount, _, _) = InputShims.ScrollData(new Rect(0, 58.5, 390, 48), new Rect(0, 56, 390, 788), 290, 844);
        Assert.Equal(-12, amount);
    }

    // input-shims.js reads scrollAssist, scrollPadding and keyboardHeight once, when ion-app starts the shims.
    [AvaloniaFact]
    public void I14_The_Config_Is_Read_When_The_App_Is_Attached()
    {
        var before = AvonicConfig.ScrollAssist;
        try
        {
            using var stage = new ShimStage();
            AvonicConfig.ScrollAssist = false;
            stage.Native.Focus();
            Dispatcher.UIThread.RunJobs();
            stage.At(500);
            Assert.Equal(128, stage.Offset);
        }
        finally
        {
            AvonicConfig.ScrollAssist = before;
        }
    }

    // #189's review: the keyboard already open when the first field takes focus, as after a plain TextBox opened it. The page's height
    // is taken then, so the item's bottom, 632, goes to 844 - 300 - 50: 138, where with none taken it went to the content's top, 528.
    [AvaloniaFact]
    public void I15_A_First_Field_Focused_With_The_Keyboard_Open_Takes_The_Page_s_Height()
    {
        using var stage = new ShimStage();
        KeyboardShows(stage.Scene.Window, 300);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(500);
        Assert.Equal(138, stage.Offset);
    }

    // ── W: the input shims on Windows, following the touch keyboard (#189) ───────────────────

    // A deviation: Ionic's needInputShims() is iOS and Chrome on Android, and off in a desktop browser; Windows' touch keyboard covers
    // the window as a phone's does.
    [Fact]
    public void W1_The_Shims_Are_On_By_Default_On_Android_iOS_And_Windows()
    {
        foreach (var on in new[] { "android", "ios", "windows" })
        {
            Assert.True(AvonicConfig.InputShimsByDefault(os => os == on), on);
        }

        foreach (var off in new[] { "linux", "macos", "freebsd", "browser" })
        {
            Assert.False(AvonicConfig.InputShimsByDefault(os => os == off), off);
        }
    }

    // Windows' pane (Avalonia's WindowsInputPane) is there in every window, keyboard or not, and reports the touch keyboard with no
    // animation. Focus alone does nothing; the pane opening, 300 high, pads by 300 and scrolls the item's bottom, 632, to
    // 844 - 300 - 50: 138.
    [AvaloniaFact]
    public void W2_On_Windows_A_Field_s_Focus_Waits_For_The_Pane_And_Reckons_With_Its_Height()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(1500);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.Equal(0, stage.Offset);

        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(1501);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(2000);
        Assert.Equal(138, stage.Offset);
    }

    // With the touch keyboard already open, focus runs it at once with the pane's height, as a phone's next field does (I11).
    [AvaloniaFact]
    public void W3_On_Windows_A_Field_Focused_With_The_Pane_Open_Runs_At_Once()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(1);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(500);
        Assert.Equal(138, stage.Offset);
    }

    // Windows gives the keyboard's place on the screen, in the window's coordinates, so a window that ends above the bottom of the
    // screen is covered by part of it: a 400 high keyboard from 600, in a window 844 high, covers 244.
    [AvaloniaFact]
    public void W4_The_Keyboard_s_Height_Is_What_It_Covers_Of_The_Top_Level()
    {
        using (var keyboard = new KeyboardStage())
        {
            keyboard.Pane.Set(InputPaneState.Open, new Rect(0, 600, 390, 400));
            keyboard.Clock.At(0);
            keyboard.Pane.Set(InputPaneState.Open, new Rect(0, 900, 390, 300));
            keyboard.Clock.At(0);
            Assert.Equal(["show 244@0", "hide@0"], keyboard.Log);
        }

        // Where the keyboard is the only one, the pane's own height, as before: iOS's rect is UIKit's frame in the screen's
        // coordinates, which an iPad's window in Split View doesn't share.
        var platform = InputShims.IsPlatform;
        InputShims.IsPlatform = os => os == "ios";
        try
        {
            using var phone = new KeyboardStage();
            phone.Pane.Set(InputPaneState.Open, new Rect(0, 900, 390, 300));
            phone.Clock.At(0);
            Assert.Equal(["show 300@0"], phone.Log);
        }
        finally
        {
            InputShims.IsPlatform = platform;
        }

        // The item's bottom, 632, to 844 - 244 - 50: 82.
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, new Rect(0, 600, 390, 400));
        stage.At(1);
        Assert.Equal(244, stage.Content.KeyboardOffset);
        stage.At(500);
        Assert.Equal(82, stage.Offset);
    }

    // A touch keyboard that doesn't reach the window is no keyboard: the item at 776 to 824 would otherwise scroll 30, to 50 above
    // the window's bottom.
    [AvaloniaFact]
    public void W5_On_Windows_A_Keyboard_Below_The_Window_Changes_Nothing()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows", before: 15);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, new Rect(0, 900, 390, 300));
        stage.At(1500);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.Equal(0, stage.Offset);
    }

    // The keyboard closed and the field left, then focused again and the keyboard opened at the same height: it runs again, as the
    // last run's height belongs to the last focus.
    [AvaloniaFact]
    public void W7_On_Windows_Each_Focus_Runs_When_The_Pane_Opens_Even_At_The_Same_Height()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(500);
        Assert.Equal(138, stage.Offset);

        pane.Set(InputPaneState.Closed, default);
        stage.Other.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(1000);
        stage.Content.GetScrollElement()!.Offset = default;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, stage.Content.KeyboardOffset);

        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(1001);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(1500);
        Assert.Equal(138, stage.Offset);
    }

    // On a phone the pane is there too, and focus still reckons with Ionic's estimate at once, as the keyboard comes with it.
    [AvaloniaFact]
    public void W6_On_A_Phone_Focus_Reckons_With_The_Estimate_Before_The_Pane_Opens()
    {
        using var stage = new ShimStage(pane: new FakePane());
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(290, stage.Content.KeyboardOffset);
        stage.At(500);
        Assert.Equal(128, stage.Offset);
    }

    // A Windows top level with no pane (a hosted one, or Windows before 10) hears no keyboard, and so does nothing, where a phone's
    // estimate would pad and scroll on every focus of a PC with a keyboard of its own.
    [AvaloniaFact]
    public void W8_On_Windows_With_No_Pane_Focus_Does_Nothing()
    {
        using var stage = new ShimStage(platform: "windows");
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(1500);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.Equal(0, stage.Offset);
    }

    // A deviation: Ionic's padding stays until the field loses focus, as a phone's keyboard closes with it. Windows' touch keyboard
    // can be closed with the field still focused, or undocked, or end off the window: each takes the padding away 120 ms later, and
    // the next opening runs it again.
    [AvaloniaFact]
    public void W9_On_Windows_The_Padding_Goes_With_The_Keyboard_And_Comes_Back_With_It()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(500);
        Assert.Equal(300, stage.Content.KeyboardOffset);

        pane.Set(InputPaneState.Closed, default);
        stage.At(619);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(620);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.True(stage.Native.IsFocused);

        stage.Content.GetScrollElement()!.Offset = default;
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(621);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(1100);
        Assert.Equal(138, stage.Offset);

        pane.Set(InputPaneState.Open, new Rect(0, 900, 390, 300));
        stage.At(1219);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(1220);
        Assert.Equal(0, stage.Content.KeyboardOffset);
    }

    // With the keyboard already open no show is coming, so a field without room yet doesn't wait a second for one: on the short
    // page the padding gives 88 (576 + 300 - 788), and it scrolls that far at once.
    [AvaloniaFact]
    public void W10_On_Windows_A_Field_Focused_With_The_Pane_Open_Does_Not_Wait()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(after: 0, pane: pane, platform: "windows");
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(1);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.At(500);
        Assert.Equal(88, stage.Offset);
    }

    // The window as it is when the keyboard opens, not at the focus: resized from 844 to 600, with a 200 keyboard from 400, the
    // item's bottom, 632, goes to 600 - 200 - 50: 282. With 844, it would be 82, under the keyboard.
    [AvaloniaFact]
    public void W11_On_Windows_The_Window_s_Height_Is_Read_When_The_Keyboard_Opens()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        stage.Scene.Window.Height = 600;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(600, stage.Scene.Window.ClientSize.Height);

        pane.Set(InputPaneState.Open, new Rect(0, 400, 390, 200));
        stage.At(1);
        Assert.Equal(200, stage.Content.KeyboardOffset);
        stage.At(500);
        Assert.Equal(282, stage.Offset);
    }

    // Second review: the keyboard open over 300 of 844, then the window resized to 600, where it covers 56, and a field focused:
    // it reckons with 56, what the pane covers now, and the item's bottom, 632, goes to 600 - 56 - 50: 138. With the 300 from the
    // show, it would go to 250: 382.
    [AvaloniaFact]
    public void W12_On_Windows_A_Field_Focused_With_The_Pane_Open_Reckons_With_What_It_Covers_Now()
    {
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        pane.Set(InputPaneState.Open, new Rect(0, 544, 390, 300));
        stage.At(1);
        stage.Scene.Window.Height = 600;
        Dispatcher.UIThread.RunJobs();

        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(56, stage.Content.KeyboardOffset);
        stage.At(500);
        Assert.Equal(138, stage.Offset);
    }

    /// <summary>
    /// An app's handlers of both keyboard events, added before the app is attached, so before the shims', and throwing: the DOM's
    /// other listeners still hear them, so the field is padded for the keyboard, and the padding goes with it, as in W2 (#387).
    /// </summary>
    [AvaloniaFact]
    public void W14_A_Throwing_App_Handler_Does_Not_Keep_The_Shims_From_Hearing_The_Keyboard()
    {
        using var log = new Behaviors.ErrorLog();
        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows");
        var window = stage.Scene.Window;
        var app = window.Content;
        window.Content = null;
        Dispatcher.UIThread.RunJobs();
        window.AddHandler(KeyboardAssist.IonKeyboardDidShowEvent, (_, _) => throw new InvalidOperationException("an app's handler"));
        window.AddHandler(KeyboardAssist.IonKeyboardDidHideEvent, (_, _) => throw new InvalidOperationException("an app's handler"));
        window.Content = app;
        Dispatcher.UIThread.RunJobs();

        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, stage.Content.KeyboardOffset);
        pane.Set(InputPaneState.Open, 300, 0);
        stage.At(10);
        Assert.Equal(300, stage.Content.KeyboardOffset);
        stage.At(600);
        Assert.NotEqual(0, stage.Offset);

        pane.Set(InputPaneState.Closed, 0, 0);
        stage.At(800);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.Equal(2, log.HandlerThrew);
    }

    // Measured on Windows 11 at 125% (#189): ITipInvocation's floating keyboard at 547.2, 797.6, 1194.4 x 488 in the client's DIPs, just
    // under the caret and right of a 389.6 wide window. Its height reaches 46 into the window, but it's beside it, so it covers none:
    // a hide, and nothing padded or scrolled. Taking the heights alone, the item at 776 to 824 would scroll 76 and pad 46.
    [AvaloniaFact]
    public void W13_On_Windows_A_Keyboard_Beside_The_Window_Covers_None_Of_It()
    {
        var measured = new Rect(547.2, 797.6, 1194.4, 488);
        using (var keyboard = new KeyboardStage())
        {
            keyboard.Pane.Set(InputPaneState.Open, measured);
            keyboard.Clock.At(0);
            Assert.Equal(["hide@0"], keyboard.Log);
        }

        var pane = new FakePane();
        using var stage = new ShimStage(pane: pane, platform: "windows", before: 15);
        stage.Native.Focus();
        Dispatcher.UIThread.RunJobs();
        pane.Set(InputPaneState.Open, measured);
        stage.At(1500);
        Assert.Equal(0, stage.Content.KeyboardOffset);
        Assert.Equal(0, stage.Offset);
    }

    // ── T: the text a page gets from html and body ──────────────────────────────────────────

    // Measured H: font-size 16px in ion-app, the browser's default; html's font-family and body's colours are Ionic's core.css.
    [AvaloniaFact]
    public void T1_Text_In_An_App_Is_16_In_Avonic_s_Font_And_Text_Colour_On_Its_Background() => InstalledTheme.Run(_ =>
    {
        var text = new TextBlock { Text = "Text" };
        var outside = new TextBlock { Text = "Outside" };
        var app = new AvonicApp { Content = text };
        using var scene = new Scene(new StackPanel { Children = { app, outside } });

        Assert.Equal(16, text.FontSize);
        Assert.Equal(app.FindResource("Avonic.FontFamily"), text.FontFamily);
        Assert.Equal(((Avalonia.Media.ISolidColorBrush)app.FindResource("Avonic.TextColorBrush")!).Color,
            ((Avalonia.Media.ISolidColorBrush)text.Foreground!).Color);
        Assert.Equal(((Avalonia.Media.ISolidColorBrush)app.FindResource("Avonic.BackgroundColorBrush")!).Color,
            ((Avalonia.Media.ISolidColorBrush)app.Background!).Color);
        Assert.NotEqual(16, outside.FontSize);
        Assert.False(app.ClipToBounds);

        // Avonic's text colour is black, as Avalonia's default is, so a colour of its own shows the key is what's read.
        app.Resources["Avonic.TextColorBrush"] = Avalonia.Media.Brushes.Red;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Avalonia.Media.Colors.Red, ((Avalonia.Media.ISolidColorBrush)text.Foreground!).Color);
    });

    [AvaloniaFact]
    public void T1_An_App_s_Own_Style_Wins() => InstalledTheme.Run(_ =>
    {
        var text = new TextBlock { Text = "Text" };
        using var scene = Scene.Styled(new AvonicApp { Content = text }, Scene.AppStyle<AvonicApp>(TemplatedControl.FontSizeProperty, 20d));
        Assert.Equal(20, text.FontSize);
    });

    // ── A: the safe area ─────────────────────────────────────────────────────────────────────

    /// <summary>A platform's insets, which a headless window has none of. The starter's tests use it too.</summary>
    internal sealed class FakeInsets
    {
        private EventHandler<SafeAreaChangedArgs>? _changed;

        public FakeInsets()
        {
            Insets = DispatchProxy.Create<IInsetsManager, Proxy>();
            ((Proxy)(object)Insets).Owner = this;
        }

        public IInsetsManager Insets { get; }

        public Thickness Padding { get; private set; }

        public void SetWithoutRaising(Thickness padding) => Padding = padding;

        public void Set(Thickness padding)
        {
            Padding = padding;
            _changed?.Invoke(Insets, new SafeAreaChangedArgs(padding));
            Dispatcher.UIThread.RunJobs();
        }

        public class Proxy : DispatchProxy
        {
            public FakeInsets? Owner { get; set; }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                var owner = Owner!;
                switch (targetMethod?.Name)
                {
                    case "get_SafeAreaPadding":
                        return owner.Padding;
                    case "add_SafeAreaChanged":
                        owner._changed += (EventHandler<SafeAreaChangedArgs>)args![0]!;
                        return null;
                    case "remove_SafeAreaChanged":
                        owner._changed -= (EventHandler<SafeAreaChangedArgs>)args![0]!;
                        return null;
                    default:
                        return targetMethod?.ReturnType is { IsValueType: true } type && type != typeof(void) ? Activator.CreateInstance(type) : null;
                }
            }
        }
    }

    private sealed class SafeAreaStage : IDisposable
    {
        private readonly Func<TopLevel, IInsetsManager?> _previous = AppSafeArea.InsetsOf;
        private readonly Avalonia.Themes.Simple.SimpleTheme _theme = new();

        public SafeAreaStage(bool padded)
        {
            // A base theme, whose window has the overlay layer.
            Application.Current!.Styles.Insert(0, _theme);
            Fake.Set(new Thickness(0, 50.3, 0, 24));
            Root = new Panel();
            TopLevel.SetAutoSafeAreaPadding(Root, padded);
            App = new AvonicApp { Content = new Border() };
            Root.Children.Add(App);
            Window = new Window { Width = 390, Height = 844, Content = Root };
            var insets = Fake.Insets;
            var window = Window;
            var previous = _previous;
            AppSafeArea.InsetsOf = candidate => ReferenceEquals(candidate, window) ? insets : previous(candidate);
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public FakeInsets Fake { get; } = new();

        public Panel Root { get; }

        public AvonicApp App { get; }

        public Window Window { get; }

        public double? Key(Control from, string side) => from.FindResource("Avonic.SafeArea" + side) as double?;

        public void Dispose()
        {
            Window.Close();
            Dispatcher.UIThread.RunJobs();
            AppSafeArea.InsetsOf = _previous;
            Application.Current!.Styles.Remove(_theme);
        }
    }

    // Measured on a Pixel 8 (docs/infra/android/COMPARISON.md): top 50.3, bottom 24 in portrait.
    [AvaloniaFact]
    public void A1_With_The_Root_Not_Padded_By_Avalonia_The_Keys_Are_The_Insets_For_The_App_And_Its_Overlays()
    {
        using var stage = new SafeAreaStage(padded: false);
        Assert.Equal(50.3, stage.Key(stage.App, "Top"));
        Assert.Equal(24, stage.Key(stage.App, "Bottom"));
        Assert.Equal(0, stage.Key(stage.App, "Left"));

        // What's in the window's overlay layer, outside the app, as an overlay is.
        var layer = Avalonia.Controls.Primitives.OverlayLayer.GetOverlayLayer(stage.Window)!;
        var inLayer = new Border();
        layer.Children.Add(inLayer);
        Assert.Equal(50.3, stage.Key(inLayer, "Top"));
        layer.Children.Remove(inLayer);

        stage.Fake.Set(new Thickness(50.3, 28.2, 0, 24));
        Assert.Equal(28.2, stage.Key(stage.App, "Top"));
        Assert.Equal(50.3, stage.Key(stage.App, "Left"));
    }

    // Measured on Android 15 (#417): the insets come first with the scaling still 1, so 132 and 63 pixels, then the scaling, 2.625,
    // with no change of the insets raised, though they now read 50.3 and 24.
    [AvaloniaFact]
    public void A1_The_Keys_Follow_The_Scaling_Which_Android_Gives_After_The_Insets()
    {
        using var stage = new SafeAreaStage(padded: false);
        stage.Fake.Set(new Thickness(0, 132, 0, 63));
        Assert.Equal(132, stage.Key(stage.App, "Top"));

        stage.Fake.SetWithoutRaising(new Thickness(0, 132 / 2.625, 0, 24));
        stage.Window.SetRenderScaling(2.625);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(132 / 2.625, stage.Key(stage.App, "Top"));
        Assert.Equal(24, stage.Key(stage.App, "Bottom"));
    }

    [AvaloniaFact]
    public void A2_While_Avalonia_Pads_The_Root_The_Keys_Are_Left_To_The_Theme()
    {
        using var stage = new SafeAreaStage(padded: true);
        Assert.Null(stage.Key(stage.App, "Top"));

        TopLevel.SetAutoSafeAreaPadding(stage.Root, false);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(50.3, stage.Key(stage.App, "Top"));

        TopLevel.SetAutoSafeAreaPadding(stage.Root, true);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Key(stage.App, "Top"));
    }

    [AvaloniaFact]
    public void A1_A_Key_The_App_Sets_On_The_Top_Level_Itself_Wins()
    {
        using var stage = new SafeAreaStage(padded: false);
        stage.Window.Resources["Avonic.SafeAreaTop"] = 12d;
        Assert.Equal(12, stage.Key(stage.App, "Top"));
        Assert.Equal(24, stage.Key(stage.App, "Bottom"));

        stage.Root.Children.Remove(stage.App);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(12, stage.Key(stage.Root, "Top"));
    }

    [AvaloniaFact]
    public void A3_An_App_Taken_Out_Leaves_The_Keys_To_The_Theme()
    {
        using var stage = new SafeAreaStage(padded: false);
        stage.Root.Children.Remove(stage.App);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Key(stage.Root, "Top"));
        stage.Fake.Set(new Thickness(0, 10, 0, 0));
        Assert.Null(stage.Key(stage.Root, "Top"));
    }

    /// <summary>What's in the overlay layer of the stage's window, outside the app, as an overlay is.</summary>
    private static Border InOverlayLayer(SafeAreaStage stage)
    {
        var inLayer = new Border();
        OverlayLayer.GetOverlayLayer(stage.Window)!.Children.Add(inLayer);
        return inLayer;
    }

    // #448. An app's Resources="..." on its window comes after the app is attached when a view model or a theme switch sets it.
    [AvaloniaTheory]
    [InlineData("empty")]
    [InlineData("with keys")]
    [InlineData("cleared")]
    public void A1_The_Keys_Stay_When_The_App_Replaces_The_Window_s_Resources(string how)
    {
        using var stage = new SafeAreaStage(padded: false);
        var inLayer = InOverlayLayer(stage);
        object? bound = null;
        using var binding = stage.App.GetResourceObservable("Avonic.SafeAreaTop").Subscribe(new Avalonia.Reactive.AnonymousObserver<object?>(v => bound = v));
        Assert.Equal(50.3, bound);

        switch (how)
        {
            case "empty":
                stage.Window.Resources = new ResourceDictionary();
                break;
            case "with keys":
                stage.Window.Resources = new ResourceDictionary { ["Mine"] = 1 };
                break;
            default:
                stage.Window.Resources.MergedDictionaries.Clear();
                break;
        }

        // At once, before the dispatcher runs: a control that's laid out or an overlay that's presented next reads it.
        Assert.Equal(50.3, stage.Key(stage.App, "Top"));
        Assert.Equal(24, stage.Key(inLayer, "Bottom"));
        Assert.Equal(50.3, bound);

        stage.Fake.Set(new Thickness(50.3, 28.2, 0, 24));
        Assert.Equal(28.2, stage.Key(stage.App, "Top"));
        Assert.Equal(50.3, stage.Key(inLayer, "Left"));
        Assert.Equal(28.2, bound);

        TopLevel.SetAutoSafeAreaPadding(stage.Root, true);
        Assert.Null(stage.Key(stage.App, "Top"));
        TopLevel.SetAutoSafeAreaPadding(stage.Root, false);
        Assert.Equal(28.2, stage.Key(stage.App, "Top"));

        stage.Root.Children.Remove(stage.App);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Key(stage.Root, "Top"));
        Assert.Null(stage.Key(inLayer, "Left"));
    }

    // The window's Styles are the app's too: none of Avonic's is in them, for an app that reads them by index, and clearing them, or
    // a theme added there later, whose keys are 0, leaves the insets.
    [AvaloniaFact]
    public void A1_The_Keys_Stay_Whatever_The_App_Does_To_The_Window_s_Styles()
    {
        using var stage = new SafeAreaStage(padded: false);
        Assert.Empty(stage.Window.Styles);

        stage.Window.Styles.Add(new Avonic.Themes.AvonicTheme());
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(50.3, stage.Key(stage.App, "Top"));

        stage.Window.Styles.Clear();
        Assert.Equal(50.3, stage.Key(stage.App, "Top"));
        stage.Fake.Set(new Thickness(0, 10, 0, 0));
        Assert.Equal(10, stage.Key(stage.App, "Top"));

        stage.Root.Children.Remove(stage.App);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Key(stage.Root, "Top"));
    }

    [AvaloniaFact]
    public void A1_The_App_s_Own_Key_Wins_In_The_Window_s_New_Resources_And_Not_In_The_Application_s()
    {
        using var stage = new SafeAreaStage(padded: false);
        var application = Application.Current!.Resources;
        application["Avonic.SafeAreaTop"] = 7d;
        try
        {
            Assert.Equal(50.3, stage.Key(stage.App, "Top"));

            stage.Window.Resources = new ResourceDictionary { ["Avonic.SafeAreaTop"] = 12d };
            Assert.Equal(12, stage.Key(stage.App, "Top"));
            Assert.Equal(24, stage.Key(stage.App, "Bottom"));

            // In a dictionary merged there too, wherever it is among them.
            var merged = new ResourceDictionary { ["Avonic.SafeAreaTop"] = 13d };
            stage.Window.Resources = new ResourceDictionary();
            stage.Window.Resources.MergedDictionaries.Insert(0, merged);
            Assert.Equal(13, stage.Key(stage.App, "Top"));
            stage.Window.Resources.MergedDictionaries.Remove(merged);
            Assert.Equal(50.3, stage.Key(stage.App, "Top"));

            stage.Root.Children.Remove(stage.App);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(7, stage.Key(stage.Root, "Top"));
        }
        finally
        {
            application.Remove("Avonic.SafeAreaTop");
        }
    }

    [AvaloniaFact]
    public void A3_The_Keys_Go_With_The_Last_App_And_Come_Back_With_One_After_The_Resources_Were_Replaced()
    {
        using var stage = new SafeAreaStage(padded: false);
        var second = new AvonicApp { Content = new Border() };
        stage.Root.Children.Add(second);
        Dispatcher.UIThread.RunJobs();
        stage.Window.Resources = new ResourceDictionary();

        stage.Root.Children.Remove(stage.App);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(50.3, stage.Key(second, "Top"));

        stage.Root.Children.Remove(second);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Key(stage.Root, "Top"));

        stage.Fake.Set(new Thickness(0, 10, 0, 0));
        stage.Root.Children.Add(stage.App);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(10, stage.Key(stage.App, "Top"));

        stage.Window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(stage.Key(stage.Window, "Top"));
    }

    // In an app: the header's toolbar and a presented overlay, which reads the keys through the app (#301), keep clear of the bars.
    [AvaloniaFact]
    public void A1_A_Toolbar_And_The_Overlays_Keep_Clear_Of_The_Bars_After_The_Resources_Were_Replaced() => InstalledTheme.Run(theme =>
    {
        using var stage = new SafeAreaStage(padded: false);
        var toolbar = new AvonicToolbar { Content = new AvonicTitle { Content = "Title" } };
        stage.App.Content = new AvonicHeader { Items = { toolbar }, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        Dispatcher.UIThread.RunJobs();
        var height = toolbar.Bounds.Height;
        Assert.InRange(height, 56 + 50, 56 + 51);

        // New ones with a key of their own: replaced by empty ones, a control isn't told to read again, and keeps its value for now.
        stage.Window.Resources = new ResourceDictionary { ["Mine"] = 1 };
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(height, toolbar.Bounds.Height);

        foreach (var overlay in new AvonicOverlay[]
        {
            new AvonicModal { Content = new Border() }, new AvonicPopover { Content = new Border() },
            new AvonicActionSheet { Header = "Sheet" }, new AvonicToast { Message = "Toast", Position = ToastPosition.Top },
        })
        {
            overlay.Animated = false;
            _ = overlay.Present(stage.Window);
            Dispatcher.UIThread.RunJobs();
            Assert.True(overlay.IsShown, overlay.GetType().Name);
            Assert.Equal(50.3, stage.Key((Control)overlay.Parent!, "Top"));
            if (overlay is AvonicModal modal)
            {
                Assert.Equal(50.3, stage.Key((Control)modal.Content!, "Top"));
            }

            _ = overlay.Dismiss();
            Dispatcher.UIThread.RunJobs();
        }
    });

    // Measured M6: after a touch, with nothing focused, a scripted focus() keeps the ring setFocus gave. #303, measured in Chromium
    // (a tap on nothing, setFocus([b0]), b0.focus(), b1.focus()): b0 keeps it until focus leaves it, by code too, as the focusout
    // from b0 has the body as activeElement.
    [AvaloniaFact]
    public void F5_On_A_Focusable_Surface_It_Stays_Until_Focus_Leaves_It()
    {
        using var stage = new FocusStage();
        stage.App.SetFocus(stage.Second);
        stage.Second.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shows(stage.Second));

        stage.First.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.Second));

        stage.Second.Focus();
        stage.App.SetFocus(stage.Second);
        Assert.True(Shows(stage.Second));
        stage.First.Focus(NavigationMethod.Tab);
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shows(stage.Second));
    }

    // ── P: the page ──────────────────────────────────────────────────────────────────────────

    // Measured: ion-app's host is "md ion-page hydrated", position absolute, inset 0, overflow visible.
    [AvaloniaFact]
    public void P1_It_Is_A_Page_That_Fills_What_It_Is_In_And_Does_Not_Clip()
    {
        var child = new Border();
        using var scene = InApp(out var app, child);
        Assert.Contains(AvonicApp.PageClass, app.Classes);
        Assert.Equal(new Rect(0, 0, 390, 844), app.Bounds);
        Assert.Equal(new Rect(0, 0, 390, 844), child.Bounds);
        Assert.False(app.ClipToBounds);
    }

    // ── T: an overlay's text is the app's (#301) ─────────────────────────────────────────────────────────────────────
    // An Ionic overlay is in ion-app (a controller's is appended there) or in its page (an inline one), so its text inherits the
    // document's: the browser's 16, html's font-family, body's colour and the dir. Avonic's are in the overlay layer, out of the app.

    /// <summary>
    /// The overlay stage with <see cref="Themes.AvonicTheme"/>, its page (an <see cref="AvonicContent"/> around a
    /// <see cref="StackPanel"/>) in an <see cref="AvonicApp"/> or not.
    /// </summary>
    private static void InTextStage(bool inApp, Action<AvonicOverlayTests.Stage, AvonicApp?> test) => InstalledTheme.Run(_ =>
    {
        using var stage = new AvonicOverlayTests.Stage();
        AvonicApp? app = null;
        if (inApp)
        {
            app = WrapInApp(stage);
        }

        test(stage, app);
    });

    private static AvonicApp WrapInApp(AvonicOverlayTests.Stage stage)
    {
        var content = stage.Window.Content;
        stage.Window.Content = null;
        var app = new AvonicApp { Content = content };
        stage.Window.Content = app;
        AvonicOverlayTests.Stage.Settle();
        return app;
    }

    private static StackPanel PageOf(AvonicOverlayTests.Stage stage) =>
        (StackPanel)stage.Window.GetVisualDescendants().OfType<AvonicContent>().First().Content!;

    /// <summary>A plain <see cref="TextBlock"/> in a <see cref="TestOverlay"/>, which sets no text of its own, presented.</summary>
    private static TextBlock PresentTestOverlay(AvonicOverlayTests.Stage stage)
    {
        var text = new TextBlock { Text = "In the overlay" };
        _ = new TestOverlay(text).Present(stage.Window);
        stage.At(stage.Clock.Now.TotalMilliseconds + 200);
        Assert.NotNull(text.FindAncestorOfType<OverlayLayer>());
        return text;
    }

    [AvaloniaFact]
    public void T2a_Text_In_An_Inline_Modal_Presented_In_An_App_Is_16_In_The_Apps_Font() => InTextStage(true, (stage, app) =>
    {
        var text = new TextBlock { Text = "In the modal" };
        var modal = new AvonicModal { Content = text };
        PageOf(stage).Children.Add(modal);
        AvonicOverlayTests.Stage.Settle();
        _ = modal.Present();
        stage.At(1000);
        Assert.NotNull(text.FindAncestorOfType<OverlayLayer>());

        Assert.Equal(16, text.FontSize);
        Assert.Same(app!.FontFamily, text.FontFamily);
        Assert.Equal("Roboto", text.FontFamily.FamilyNames[0]);
    });

    [AvaloniaFact]
    public void T2b_Without_An_App_An_Overlays_Text_Keeps_The_Top_Levels() => InTextStage(false, (stage, _) =>
    {
        var text = PresentTestOverlay(stage);
        Assert.NotEqual(16, text.FontSize);
        Assert.Equal(stage.Window.FontSize, text.FontSize);
        Assert.Equal(stage.Window.FontFamily, text.FontFamily);
        Assert.Equal(stage.Window.Foreground, text.Foreground);
    });

    [AvaloniaFact]
    public void T2c_The_Apps_Own_Values_And_Its_Text_Colour_Reach_Its_Overlays_Text() => InTextStage(true, (stage, app) =>
    {
        var text = PresentTestOverlay(stage);
        Assert.Equal(16, text.FontSize);
        Assert.Same(app!.Foreground, text.Foreground);
        Assert.Equal(Avalonia.Media.FlowDirection.LeftToRight, text.FlowDirection);

        // An app that restyles its AvonicApp, and a text colour set in its resources, as Ionic's overlays follow the page.
        app.FontSize = 18;
        app.FontWeight = Avalonia.Media.FontWeight.Bold;
        app.FlowDirection = Avalonia.Media.FlowDirection.RightToLeft;
        var dark = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.White);
        app.Resources["Avonic.TextColorBrush"] = dark;
        AvonicOverlayTests.Stage.Settle();
        Assert.Equal(18, text.FontSize);
        Assert.Equal(Avalonia.Media.FontWeight.Bold, text.FontWeight);
        Assert.Equal(Avalonia.Media.FlowDirection.RightToLeft, text.FlowDirection);
        Assert.Same(dark, text.Foreground);
    });

    [AvaloniaFact]
    public void T2d_An_App_Attached_After_The_Overlay_Gives_It_Its_Text_And_Taken_Out_Takes_It_Back() => InTextStage(false, (stage, _) =>
    {
        var text = PresentTestOverlay(stage);
        var before = text.FontSize;
        Assert.NotEqual(16, before);

        var app = WrapInApp(stage);
        Assert.Equal(16, text.FontSize);
        Assert.Same(app.FontFamily, text.FontFamily);

        stage.Window.Content = null;
        AvonicOverlayTests.Stage.Settle();
        Assert.Equal(before, text.FontSize);
    });

    [AvaloniaFact]
    public void T2e_Of_Two_Apps_The_First_Attached_Gives_It_Then_The_Other_Once_It_Goes() => InTextStage(true, (stage, first) =>
    {
        // Two apps side by side in the window, the page's first.
        var second = new AvonicApp { FontSize = 20 };
        stage.Window.Content = null;
        var both = new Panel();
        both.Children.Add(first!);
        both.Children.Add(second);
        stage.Window.Content = both;
        AvonicOverlayTests.Stage.Settle();
        var text = PresentTestOverlay(stage);
        Assert.Equal(16, text.FontSize);

        // The first goes, and the second, still there, gives it.
        both.Children.Remove(first!);
        AvonicOverlayTests.Stage.Settle();
        Assert.Equal(20, text.FontSize);
    });

    /// <summary>
    /// Resources an app sets on its <see cref="AvonicApp"/> reach its overlays, as CSS variables set on <c>ion-app</c> reach the
    /// overlays in it: with a dark background and a light text colour in the app's <c>Resources</c>, an inline modal's background
    /// and its text are both the app's, so a light text never lands on the theme's light background; and a later change of the
    /// app's resources follows (#301, review).
    /// </summary>
    [AvaloniaFact]
    public void T2f_The_Apps_Resources_Reach_Its_Overlays() => InTextStage(true, (stage, app) =>
    {
        static Avalonia.Media.Color ColorOf(Avalonia.Media.IBrush? brush) => Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(brush).Color;
        var darkBackground = Avalonia.Media.Color.Parse("#121212");
        var lightText = Avalonia.Media.Colors.White;
        app!.Resources["Avonic.BackgroundColorBrush"] = new Avalonia.Media.SolidColorBrush(darkBackground);
        app.Resources["Avonic.TextColorBrush"] = new Avalonia.Media.SolidColorBrush(lightText);
        AvonicOverlayTests.Stage.Settle();

        var text = new TextBlock { Text = "In the modal" };
        var modal = new AvonicModal { Content = text };
        PageOf(stage).Children.Add(modal);
        AvonicOverlayTests.Stage.Settle();
        _ = modal.Present();
        stage.At(1000);
        var wrapper = modal.GetVisualDescendants().OfType<ModalWrapper>().Single(w => w.Name == "PART_Content");
        Assert.NotNull(text.FindAncestorOfType<OverlayLayer>());
        Assert.Equal(darkBackground, ColorOf(wrapper.Background));
        Assert.Equal(lightText, ColorOf(text.Foreground));

        // A text with no colour of its own, in an overlay that sets none, is the app's too.
        var plain = PresentTestOverlay(stage);
        Assert.Equal(lightText, ColorOf(plain.Foreground));

        // The app's resources changing: a new background, then the keys taken out, and the theme's values come back.
        var other = Avalonia.Media.Color.Parse("#202020");
        app.Resources["Avonic.BackgroundColorBrush"] = new Avalonia.Media.SolidColorBrush(other);
        AvonicOverlayTests.Stage.Settle();
        Assert.Equal(other, ColorOf(wrapper.Background));
        app.Resources.Remove("Avonic.BackgroundColorBrush");
        app.Resources.Remove("Avonic.TextColorBrush");
        AvonicOverlayTests.Stage.Settle();
        Assert.Equal(Avalonia.Media.Colors.White, ColorOf(wrapper.Background));
        Assert.NotEqual(lightText, ColorOf(text.Foreground));
        Assert.NotEqual(lightText, ColorOf(plain.Foreground));
    });

    /// <summary>
    /// A host left on a layer the top level no longer has (its template applied again, as for a new theme) stops following the
    /// app once the new host is made, and the new one follows it (#301, review). An app in the window is detached by the new
    /// template and stops on its own, so this follows one that stays followed while the layer changes.
    /// </summary>
    [AvaloniaFact]
    public void T2g_A_Host_Replaced_With_A_New_Layer_Stops_Following_The_App() => InTextStage(false, (stage, _) =>
    {
        var text = PresentTestOverlay(stage);
        var old = text.FindAncestorOfType<OverlayHost>()!;
        var app = new AvonicApp { FontSize = 20 };
        using var following = OverlayHost.FollowApp(stage.Window, app);
        Assert.Equal(20, old.GetValue(Avalonia.Controls.Documents.TextElement.FontSizeProperty));

        stage.ApplyANewTemplate();

        var host = OverlayHost.For(stage.Window);
        Assert.NotSame(old, host);
        Assert.False(old.IsSet(Avalonia.Controls.Documents.TextElement.FontSizeProperty));
        Assert.Equal(20, host.GetValue(Avalonia.Controls.Documents.TextElement.FontSizeProperty));
    });

    /// <summary>
    /// An app in a presented overlay, with none in the window, isn't followed: it inherits from the host, so following it would go
    /// round, in its text and in each change of its resources, which ends (#301, second review).
    /// </summary>
    [AvaloniaFact]
    public void T2h_An_App_In_An_Overlay_Is_Not_Followed() => InTextStage(false, (stage, none) =>
    {
        Assert.Null(none);
        var text = new TextBlock { Text = "In the app in the overlay" };
        var inner = new AvonicApp { FontSize = 20, Content = text };
        _ = new TestOverlay(inner).Present(stage.Window);
        stage.At(stage.Clock.Now.TotalMilliseconds + 200);
        var host = inner.FindAncestorOfType<OverlayHost>()!;
        Assert.NotNull(host);

        Assert.False(host.IsSet(Avalonia.Controls.Documents.TextElement.FontSizeProperty));
        Assert.Equal(20, text.FontSize);

        var brush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Red);
        inner.Resources["Avonic.TextColorBrush"] = brush;
        AvonicOverlayTests.Stage.Settle();
        Assert.Same(brush, text.Foreground);
        Assert.False(host.IsSet(Avalonia.Controls.Documents.TextElement.ForegroundProperty));
    });

    /// <summary>
    /// A change of resources that comes down from the application reaches the host and its overlays once, as it reaches the app
    /// too; one that starts at the app reaches them once as well (#301, second review).
    /// </summary>
    [AvaloniaFact]
    public void T2i_A_Change_Of_Resources_Reaches_The_Overlays_Once() => InTextStage(true, (stage, app) =>
    {
        var text = PresentTestOverlay(stage);
        var changes = 0;
        text.ResourcesChanged += (_, _) => changes++;

        const string key = "Avonic.Test.T2i";
        try
        {
            Application.Current!.Resources[key] = 1d;
            AvonicOverlayTests.Stage.Settle();
            Assert.Equal(1, changes);

            app!.Resources[key] = 2d;
            AvonicOverlayTests.Stage.Settle();
            Assert.Equal(2, changes);
            Assert.Equal(2d, text.FindResource(key));
        }
        finally
        {
            Application.Current!.Resources.Remove(key);
        }
    });

    /// <summary>
    /// An app that goes while the host is on a layer the top level no longer has leaves that host following nothing (#301, second
    /// review). A template with a layer replaces the host at once (#344), so this is one with none.
    /// </summary>
    [AvaloniaFact]
    public void T2j_An_App_That_Goes_Leaves_A_Host_On_An_Old_Layer_Following_Nothing() => InTextStage(false, (stage, _) =>
    {
        var text = PresentTestOverlay(stage);
        var old = text.FindAncestorOfType<OverlayHost>()!;
        var app = new AvonicApp { FontSize = 20 };
        var following = OverlayHost.FollowApp(stage.Window, app);
        Assert.Equal(20, old.GetValue(Avalonia.Controls.Documents.TextElement.FontSizeProperty));

        AvonicOverlayTests.ApplyANewTemplate(stage.Window, withLayer: false);
        following.Dispose();
        Assert.False(old.IsSet(Avalonia.Controls.Documents.TextElement.FontSizeProperty));
    });
}
