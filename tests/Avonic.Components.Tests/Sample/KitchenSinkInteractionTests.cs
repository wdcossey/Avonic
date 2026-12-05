using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Avonic.Sample.Pages.KitchenSink;
using static Avonic.Components.Tests.Gestures.GestureTests;

namespace Avonic.Components.Tests.Sample;

/// <summary>
/// The kitchen sink used by hand, not only captured: a reorder drag completes, so the next one starts (#324); the loading, with
/// no duration, closes on a backdrop tap (#327); the full-screen modal closes from its Close button, and on Escape (#329). Each
/// section is on the page at the phone's size, in an <see cref="AvonicApp"/> and an <see cref="AvonicContent"/>, as
/// <see cref="KitchenSinkCaptureTests"/> has it, with input from the headless window on the test clock.
/// </summary>
public class KitchenSinkInteractionTests
{
    private const double Width = 390;

    private sealed class Page<T> : IDisposable
        where T : KitchenSinkSection, new()
    {
        public Page(TestClock clock, bool fullHeight = false)
        {
            Clock = clock;
            Section = new T();
            Scene = new Scene(new AvonicApp { Content = new AvonicContent { Content = Section } }, Width, 844);
            if (fullHeight)
            {
                // The whole section in the window, so that a part far down it can be hit, as the capture test sizes it.
                Scene.Window.Height = Math.Ceiling(Section.DesiredSize.Height);
            }

            Frames(4);
        }

        public TestClock Clock { get; }

        public T Section { get; }

        public Scene Scene { get; }

        public double Now => Clock.Now.TotalMilliseconds;

        /// <summary>Frames 16 ms apart on the test clock, each rendered, so that hit tests read what's shown.</summary>
        public void Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                Clock.At(Now + 16);
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Dispatcher.UIThread.RunJobs();
            }
        }

        /// <summary>A visual's centre in the window, which has to be inside it for input there to reach the visual.</summary>
        public Point Centre(Visual visual)
        {
            var centre = visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), Scene.Window)!.Value;
            Assert.True(new Rect(Scene.Window.ClientSize).Contains(centre), $"{visual} is outside the window, at {centre}");
            return centre;
        }

        /// <summary>A mouse click at a point in the window, then a second of frames.</summary>
        public void Click(Point at)
        {
            Scene.Window.MouseDown(at, MouseButton.Left);
            Scene.Window.MouseUp(at, MouseButton.Left);
            Scene.Window.MouseMove(default);
            Frames(60);
        }

        public void Key(PhysicalKey key)
        {
            Scene.Window.KeyPressQwerty(key, RawInputModifiers.None);
            Scene.Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            Frames(60);
        }

        /// <summary>Clicks the section's opener for <paramref name="opens"/>, and checks <paramref name="overlay"/> is shown.</summary>
        public void Open(string opens, AvonicOverlay overlay)
        {
            var opener = Section.GetVisualDescendants().OfType<Control>().Single(c => KitchenSinkSection.GetOpens(c) == opens);
            Click(Centre(opener));
            Assert.True(overlay.IsShown, $"A click on {opens} didn't present it");
        }

        public void Dispose() => Scene.Dispose();
    }

    private static List<string> Dismissals(AvonicOverlay overlay)
    {
        var log = new List<string>();
        overlay.DidDismiss += (_, e) => log.Add(e.Role ?? "none");
        return log;
    }

    // ── #324: the reorder completes ─────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void A_Reorder_Drag_Drops_The_Item_And_The_Next_Drag_Drops_Too() => PreviewCaptureTests.Staged(dark: false, clock =>
    {
        using var page = new Page<ListsSection>(clock, fullHeight: true);
        var group = page.Section.GetLogicalDescendants().OfType<AvonicReorderGroup>().Single();
        var starts = 0;
        group.IonReorderStart += (_, _) => starts++;
        var rows = group.ItemsPanelRoot!.Children;
        IEnumerable<string> Order() => rows.Select(c => (string)((AvonicLabel)((AvonicItem)c).Content!).Content!);
        bool Selected(Control row) => ((IPseudoClasses)row.Classes).Contains(AvonicReorderGroup.SelectedPseudoClass);
        AvonicReorder Handle(int index) => rows[index].GetVisualDescendants().OfType<AvonicReorder>().First();

        // First, by its handle, down past Second, then held, and let go.
        var from = page.Centre(Handle(0));
        var finger = new Finger(page.Scene, clock).Down(from.X, from.Y, page.Now + 16);
        var y = from.Y;
        for (var moved = 8; moved <= 72; moved += 8)
        {
            y = from.Y + moved;
            finger.Move(from.X, y, page.Now + 16);
        }

        page.Frames(12);
        Assert.Equal(1, starts);
        Assert.True(Selected(rows[0]), "The drag didn't lift First");
        finger.Up(from.X, y, page.Now + 16);
        page.Frames(2);

        // Dropped: the lifted look gone, and First where it was let go.
        Assert.DoesNotContain(rows, Selected);
        Assert.Equal(["Second", "First", "Third"], Order());

        // The group takes another drag.
        var again = page.Centre(Handle(2));
        var second = new Finger(page.Scene, clock).Down(again.X, again.Y, page.Now + 16);
        second.Move(again.X, again.Y - 8, page.Now + 16).Move(again.X, again.Y - 16, page.Now + 16);
        page.Frames(2);
        Assert.Equal(2, starts);
        Assert.True(Selected(rows[2]), "The second drag didn't lift Third");

        // Up to the top, and let go: it drops too.
        for (var moved = 24; moved <= 96; moved += 8)
        {
            y = again.Y - moved;
            second.Move(again.X, y, page.Now + 16);
        }

        page.Frames(12);
        second.Up(again.X, y, page.Now + 16);
        page.Frames(2);
        Assert.DoesNotContain(rows, Selected);
        Assert.Equal(["Third", "Second", "First"], Order());
    });

    // ── #327: the loading closes on a backdrop tap ──────────────────────────────────────────

    [AvaloniaFact]
    public void The_Loading_Closes_On_A_Backdrop_Tap() => PreviewCaptureTests.Staged(dark: false, clock =>
    {
        using var page = new Page<OverlaysSection>(clock);
        var loading = page.Section.GetLogicalDescendants().OfType<AvonicLoading>().Single();
        var dismissed = Dismissals(loading);
        page.Open("loading", loading);

        // A corner of the window, on the backdrop, away from the loading's box in the middle.
        page.Click(new Point(20, 20));

        Assert.Equal(["backdrop"], dismissed);
        Assert.False(loading.IsShown);
    });

    // ── #329: the full-screen modal closes from Close, and on Escape ────────────────────────

    [AvaloniaFact]
    public void The_Full_Screen_Modal_Closes_From_Its_Close_Button() => PreviewCaptureTests.Staged(dark: false, clock =>
    {
        using var page = new Page<OverlaysSection>(clock);
        var modal = page.Section.FindControl<AvonicModal>("KsModal")!;
        var dismissed = Dismissals(modal);
        page.Open("modal", modal);

        var close = modal.GetVisualDescendants().OfType<AvonicButton>().Single(b => Equals(b.Content, "Close"));
        page.Click(page.Centre(close));

        Assert.Equal(["none"], dismissed);
        Assert.False(modal.IsShown);
    });

    [AvaloniaFact]
    public void The_Full_Screen_Modal_Closes_On_Escape() => PreviewCaptureTests.Staged(dark: false, clock =>
    {
        using var page = new Page<OverlaysSection>(clock);
        var modal = page.Section.FindControl<AvonicModal>("KsModal")!;
        var dismissed = Dismissals(modal);
        page.Open("modal", modal);

        // Ionic's backdropDismiss defaults to true, so Escape dismisses it with the backdrop role.
        page.Key(PhysicalKey.Escape);

        Assert.Equal(["backdrop"], dismissed);
        Assert.False(modal.IsShown);
    });
}
