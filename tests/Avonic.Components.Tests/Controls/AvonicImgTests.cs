using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Avalonia.Themes.Simple;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// Behaviours 1–15, 17 and 19 from docs/components/ion-img/PLAN.md, read from img.js and measured in Chromium. The loader is
/// replaced by <see cref="FakeLoader"/>, which the test finishes itself, so nothing here needs the network.
/// </summary>
public class AvonicImgTests
{
    private static List<string> Record(Interactive target)
    {
        var events = new List<string>();
        target.AddHandler(AvonicImg.IonImgWillLoadEvent, (_, _) => events.Add("willLoad"));
        target.AddHandler(AvonicImg.IonImgDidLoadEvent, (_, _) => events.Add("didLoad"));
        target.AddHandler(AvonicImg.IonErrorEvent, (_, _) => events.Add("error"));
        return events;
    }

    /// <summary>A page 358 wide at 16 px, as Chromium's body, for the alt text.</summary>
    private static StackPanel Page(params Control[] children)
    {
        var page = new StackPanel { Margin = new Thickness(16) };
        TextElement.SetFontSize(page, 16);
        page.Children.AddRange(children);
        return page;
    }

    /// <summary>TestApp has no base theme, and a ScrollViewer's template comes from one.</summary>
    private static void Scrolling(Action test)
    {
        var styles = Application.Current!.Styles;
        var baseTheme = new SimpleTheme();
        styles.Insert(0, baseTheme);
        try
        {
            Dispatcher.UIThread.RunJobs();
            test();
        }
        finally
        {
            styles.Remove(baseTheme);
        }
    }

    private static T Part<T>(AvonicImg img, string name) where T : Control =>
        img.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    /// <summary>The alt text the template shows, from its runs.</summary>
    private static string AltText(AvonicImg img) =>
        string.Concat(Part<Control>(img, "PART_Alt").GetVisualDescendants().OfType<TextBlock>().Single().Inlines!.OfType<Run>().Select(run => run.Text));

    /// <summary>A pixel of the frame, at a point in <paramref name="control"/>.</summary>
    private static Color PixelIn(WriteableBitmap frame, Visual control, Window window, double x, double y)
    {
        var point = control.TranslatePoint(new Point(x, y), window)!.Value;
        return Frames.PixelAt(frame, (int)point.X, (int)point.Y);
    }

    private static readonly Color Danger = Color.Parse("#C5000F");
    private static readonly Color BorderGrey = Color.Parse("#BFBFBF");

    private static void Layout(Scene scene)
    {
        Dispatcher.UIThread.RunJobs();
        scene.Window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    // ── 1. In the viewport: willLoad, the load, didLoad ──────────────────────────────────────

    [AvaloniaFact]
    public void B1_In_View_It_Raises_WillLoad_Then_DidLoad_When_The_Picture_Is_Shown()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);

        // Not attached: nothing
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(loader.Requests);
        Assert.Empty(events);

        using var scene = new Scene(Page(img));
        Layout(scene);
        Assert.Equal(["willLoad"], events);
        Assert.Equal("a.png", Assert.Single(loader.Requests).Src);
        Assert.Null(img.Picture);

        loader.Finish(0);
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[0].Picture, img.Picture);
        Assert.Same(img.Picture, Part<Image>(img, "PART_Image").Source);
    }

    [AvaloniaFact]
    public void B1_A_Src_Given_To_A_Laid_Out_Image_Loads_With_Nothing_Else_Asking_For_A_Layout()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg();
        using var scene = new Scene(Page(img));
        Layout(scene);

        // Only the dispatcher's own work, as in an app where nothing else changes: the observer's first callback still comes
        img.Src = "a.png";
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        Assert.Single(loader.Requests);
    }

    // ── 2. The viewport's edge, in a scroller, with no margin ────────────────────────────────

    [AvaloniaTheory]
    [InlineData(843, true)]
    [InlineData(844, true)]
    [InlineData(845, false)]
    public void B2_Below_The_Fold_Of_A_ScrollViewer_It_Loads_At_The_Edge(double top, bool loads) => Scrolling(() =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var scroll = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = top }, img, new Border { Height = 2000 } } } };
        using var scene = new Scene(scroll, 390, 844);
        Layout(scene);
        Assert.Equal(loads, loader.Requests.Count == 1);

        if (!loads)
        {
            // Measured: a scroll of 1 px brings its top to the edge
            scroll.Offset = new Vector(0, top - 844);
            Layout(scene);
            Assert.Equal(top - 844, scroll.Offset.Y);
            Assert.Single(loader.Requests);
        }
    });

    [AvaloniaFact]
    public void B2_In_AvonicContent_It_Loads_When_Scrolled_Into_View_And_Not_Before()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Alt = "Alt" };
        var content = new AvonicContent { Content = new StackPanel { Children = { new Border { Height = 1200 }, img, new Border { Height = 2000 } } } };
        using var scene = new Scene(content, 390, 844);
        Layout(scene);
        Assert.Empty(loader.Requests);

        content.ScrollToPoint(null, 300);
        Layout(scene);
        Assert.Empty(loader.Requests);

        content.ScrollToPoint(null, 1200 - 844);
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B2_A_Box_That_Grows_Into_The_Viewport_Loads_With_No_Change_Of_Viewport()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Height = 10 };
        Canvas.SetTop(img, -50);
        var clip = new Canvas { Width = 100, Height = 20, ClipToBounds = true, Children = { img } };
        using var scene = new Scene(Page(clip));
        Layout(scene);
        Assert.Empty(loader.Requests);

        // Its top stays where it is, above the clip, and its bottom comes into it
        img.Height = 60;
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    // ── 3. Clipped by an ancestor ────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(150, false)]
    [InlineData(100, true)]
    public void B3_Outside_An_Ancestors_Clip_It_Does_Not_Load_And_On_Its_Edge_It_Does(double left, bool loads)
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Width = 50 };
        Canvas.SetLeft(img, left);
        var clip = new Canvas { Width = 100, Height = 20, ClipToBounds = true, Children = { img } };
        using var scene = new Scene(Page(clip));
        Layout(scene);
        Assert.Equal(loads, loader.Requests.Count == 1);
    }

    [AvaloniaFact]
    public void B3_A_Viewport_Clipped_Away_Entirely_Intersects_Nothing_Even_At_The_Origin()
    {
        // What Avalonia gives a control at the origin of an ancestor that's clipped out of view
        Assert.False(AvonicImg.Intersects(new Rect(0, 0, 0, 0), new Size(50, 20)));
        // A clip of no height in view, as Chromium's b, still has a width, and an edge counts
        Assert.True(AvonicImg.Intersects(new Rect(0, 0, 358, 0), new Size(358, 0)));
        Assert.True(AvonicImg.Intersects(new Rect(-100, 0, 100, 20), new Size(50, 20)));
        Assert.False(AvonicImg.Intersects(new Rect(-150, 0, 100, 20), new Size(50, 20)));
    }

    // ── 4. Hidden ────────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B4_Under_A_Hidden_Ancestor_It_Does_Not_Load_And_Shown_It_Does()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var wrap = new Panel { IsVisible = false, Children = { img } };
        using var scene = new Scene(Page(wrap));
        Layout(scene);
        Assert.Empty(loader.Requests);

        wrap.IsVisible = true;
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B4_Hidden_Itself_After_It_Was_Laid_Out_It_Does_Not_Load_And_Shown_It_Does()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg();
        using var scene = new Scene(Page(img));
        Layout(scene);

        // Hidden in a laid-out tree, and then given a src: the viewport doesn't move when it's shown again
        img.IsVisible = false;
        img.Src = "a.png";
        Layout(scene);
        Assert.Empty(loader.Requests);

        img.IsVisible = true;
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B4_Removed_While_Hidden_It_Stops_Watching()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var hidden = new Panel { IsVisible = false, Children = { img } };
        var page = Page(hidden);
        using var scene = new Scene(page);
        Layout(scene);
        Assert.True(img.IsWaitingUntilShown);

        // Out of the document, showing what was around it loads nothing, and holds nothing of it.
        hidden.Children.Remove(img);
        Assert.False(img.IsWaitingUntilShown);
        hidden.IsVisible = true;
        Layout(scene);
        Assert.Empty(loader.Requests);
    }

    // ── 5. Detached before it loaded ─────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B5_Removed_Before_It_Loaded_It_Loads_When_Attached_Again_In_View()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var hidden = new Panel { IsVisible = false, Children = { img } };
        var page = Page(hidden);
        using var scene = new Scene(page);
        Layout(scene);
        Assert.Empty(loader.Requests);

        hidden.Children.Remove(img);
        Layout(scene);
        page.Children.Add(img);
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    // ── 6. Once ──────────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B6_It_Loads_Once_And_Then_Watches_Nothing() => Scrolling(() =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var scroll = new ScrollViewer { Content = new StackPanel { Children = { img, new Border { Height = 3000 } } } };
        using var scene = new Scene(scroll, 390, 844);
        Layout(scene);
        Assert.False(img.IsWatching);
        loader.Finish(0);

        scroll.Offset = new Vector(0, 2000);
        Layout(scene);
        Assert.Equal(2000, scroll.Offset.Y);
        scroll.Offset = new Vector(0, 0);
        Layout(scene);
        Assert.Single(loader.Requests);
    });

    // ── 7. Size ──────────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B7_Loaded_It_Is_As_Wide_As_Its_Parent_And_As_Tall_As_The_Pictures_Aspect_Ratio()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        using var scene = new Scene(Page(img));
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);

        // Measured: 358 × 238.66
        Assert.Equal(358, img.Bounds.Width);
        // Avalonia rounds layout to whole pixels at a scale of 1
        Assert.Equal(358 * 200 / 300.0, img.Bounds.Height, 0.5);
    }

    [AvaloniaFact]
    public void B7_In_A_Box_Of_Its_Own_Size_The_Picture_Is_Contained_And_Centred() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Width = 200, Height = 200, HorizontalAlignment = HorizontalAlignment.Left };
        using var scene = new Scene(new Panel { Background = Brushes.White, Children = { img } }, 390, 300);
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);

        // object-fit: contain: 200 × 133.33, from y 33.33. Red top left, blue bottom left, white above and below
        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(Colors.White, Frames.PixelAt(frame, 50, 30));
        Assert.Equal(TestPicture.Red, Frames.PixelAt(frame, 50, 37));
        Assert.Equal(TestPicture.Blue, Frames.PixelAt(frame, 50, 163));
        Assert.Equal(Colors.White, Frames.PixelAt(frame, 50, 170));
    });

    [AvaloniaFact]
    public void B7_In_A_Taller_Box_It_Is_At_The_Top_As_Tall_As_The_Picture()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        using var scene = new Scene(Page(new Panel { MinHeight = 400, Children = { img } }));
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);

        // A block with height auto, at the top of a div that something else makes taller
        Assert.Equal(0, img.Bounds.Y);
        Assert.Equal(238.67, img.Bounds.Height, 0.5);
    }

    // ── 8. Before and while loading ──────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B8_With_No_Picture_It_Shows_The_Alt_Text_And_With_No_Alt_It_Is_Empty() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var alt = new AvonicImg { Alt = "No src" };
        var none = new AvonicImg();
        using var scene = new Scene(Page(alt, none));
        Layout(scene);

        // Measured: 19 high at 16 px Roboto, the text in the inherited font
        Assert.True(Part<Control>(alt, "PART_Alt").IsEffectivelyVisible);
        Assert.Equal("No src", AltText(alt));
        Assert.InRange(alt.Bounds.Height, 18, 19.5);
        Assert.Equal(358, alt.Bounds.Width);
        Assert.Equal(0, none.Bounds.Height);
        Assert.Empty(loader.Requests);
    });

    [AvaloniaFact]
    public void B8_While_A_First_Picture_Loads_Nothing_Shows_And_Then_The_Picture_Does() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Alt = "Loading", Src = "a.png" };
        using var scene = new Scene(Page(img));
        Layout(scene);

        Assert.Single(loader.Requests);
        Assert.False(Part<Control>(img, "PART_Alt").IsVisible);
        Assert.Equal(0, img.Bounds.Height);

        loader.Finish(0);
        Layout(scene);
        Assert.False(Part<Control>(img, "PART_Alt").IsVisible);
        Assert.Equal(238.67, img.Bounds.Height, 0.5);
    });

    // ── 18. The broken image ─────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B18_With_An_Alt_Text_And_No_Picture_The_Icon_Is_At_The_Top_Left_And_The_Text_Starts_16_To_Its_Right() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var failed = new AvonicImg { Alt = "Missing picture", Src = "missing.png" };
        var noSrc = new AvonicImg { Alt = "No src yet" };
        using var scene = new Scene(Page(failed, noSrc));
        Layout(scene);
        loader.Fail(0);
        Layout(scene);

        // Measured in Chromium: the icon 16 × 16 at the top left, the text from x 16, the line 19 high, no box
        var frame = scene.Window.CaptureRenderedFrame()!;
        foreach (var img in new[] { failed, noSrc })
        {
            Assert.Equal(Danger, PixelIn(frame, img, scene.Window, 0, 8));
            Assert.Equal(Danger, PixelIn(frame, img, scene.Window, 15, 8));
            Assert.Equal(Colors.White, PixelIn(frame, img, scene.Window, 8, 3));
            Assert.False(Part<Control>(img, "PART_Broken").IsVisible);
            var text = Part<Control>(img, "PART_Alt").GetVisualDescendants().OfType<TextBlock>().Single();
            // The first character after the space the icon keeps
            var first = text.TextLayout.HitTestTextPosition(1);
            Assert.Equal(16, first.X);
            Assert.Equal(19, img.Bounds.Height, 0.5);
        }
    });

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData("")]
    public void B18_With_No_Alt_Text_A_Failure_Is_A_Box_With_The_Icon_In_It(string? alt) => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Alt = alt, Src = "missing.png" };
        using var scene = new Scene(Page(img));
        Layout(scene);
        Assert.Equal(0, img.Bounds.Height);
        loader.Fail(0);
        Layout(scene);

        // Measured in Chromium: the line 24 high, the box 358 × 20 at its top with a 1 px border, the icon in it at 2, 2
        Assert.Equal(new Size(358, 24), img.Bounds.Size);
        var box = Part<Control>(img, "PART_Broken");
        Assert.True(box.IsVisible);
        Assert.Equal(new Rect(0, 0, 358, 20), box.Bounds);
        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(BorderGrey, PixelIn(frame, img, scene.Window, 100, 0));
        Assert.Equal(BorderGrey, PixelIn(frame, img, scene.Window, 100, 19));
        Assert.Equal(Colors.White, PixelIn(frame, img, scene.Window, 100, 21));
        Assert.Equal(Danger, PixelIn(frame, img, scene.Window, 2, 10));
        Assert.Equal(Danger, PixelIn(frame, img, scene.Window, 17, 10));
        Assert.Equal(Colors.White, PixelIn(frame, img, scene.Window, 1, 10));
    });

    [AvaloniaFact]
    public void B18_With_No_Alt_Text_And_No_Src_Only_A_Box_Of_Its_Own_Size_Shows_And_Without_The_Icon() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var bare = new AvonicImg();
        var sized = new AvonicImg { Width = 120, Height = 60, HorizontalAlignment = HorizontalAlignment.Left };
        var failedSized = new AvonicImg { Src = "missing.png", Width = 120, Height = 60, HorizontalAlignment = HorizontalAlignment.Left };
        using var scene = new Scene(Page(bare, sized, failedSized));
        Layout(scene);
        loader.Fail(0);
        Layout(scene);

        // Measured in Chromium: nothing at all; a box 120 × 60 with no icon; the same box with the icon at 2, 2
        Assert.Equal(0, bare.Bounds.Height);
        Assert.False(Part<Control>(bare, "PART_Broken").IsVisible);
        Assert.Equal(new Rect(0, 0, 120, 60), Part<Control>(sized, "PART_Broken").Bounds);
        Assert.True(Part<Control>(sized, "PART_Broken").IsVisible);
        Assert.False(Part<Control>(sized, "PART_BrokenIcon").IsVisible);
        Assert.Equal(new Rect(0, 0, 120, 60), Part<Control>(failedSized, "PART_Broken").Bounds);
        Assert.True(Part<Control>(failedSized, "PART_BrokenIcon").IsVisible);

        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(BorderGrey, PixelIn(frame, sized, scene.Window, 60, 59));
        Assert.Equal(Colors.White, PixelIn(frame, sized, scene.Window, 2, 10));
        Assert.Equal(Danger, PixelIn(frame, failedSized, scene.Window, 2, 10));
    });

    [AvaloniaFact]
    public void B18_While_It_Loads_Nothing_Shows_Even_In_A_Box_Of_Its_Own_Size() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Width = 120, Height = 60, HorizontalAlignment = HorizontalAlignment.Left };
        var alt = new AvonicImg { Src = "b.png", Alt = "Alt", Width = 120, Height = 60, HorizontalAlignment = HorizontalAlignment.Left };
        using var scene = new Scene(Page(img, alt));
        Layout(scene);

        // Measured in Chromium: a sized picture that's loading shows nothing, with or without an alt text
        Assert.Equal(2, loader.Requests.Count);
        foreach (var image in new[] { img, alt })
        {
            Assert.False(Part<Control>(image, "PART_Broken").IsVisible);
            Assert.False(Part<Control>(image, "PART_Alt").IsVisible);
        }

        // And a failure, then a new src, takes the box away again while that loads
        loader.Fail(0);
        Layout(scene);
        Assert.True(Part<Control>(img, "PART_Broken").IsVisible);
        img.Src = "c.png";
        Layout(scene);
        Assert.False(Part<Control>(img, "PART_Broken").IsVisible);
    });

    [AvaloniaFact]
    public void B18_In_An_Avatar_With_No_Src_And_No_Alt_The_Box_Fills_It() => InstalledTheme.Run(_ =>
    {
        var img = new AvonicImg();
        var avatar = new AvonicAvatar { Content = img, VerticalAlignment = VerticalAlignment.Top };
        using var scene = new Scene(Page(avatar));
        Layout(scene);

        // height: 100% gives it the avatar's size, so the box shows, as with a size of its own, cut to the circle as Chromium cuts it
        Assert.True(Part<Control>(img, "PART_Broken").IsVisible);
        Assert.Equal(new Size(64, 64), Part<Control>(img, "PART_Broken").Bounds.Size);
        var frame = scene.Window.CaptureRenderedFrame()!;
        // The left border at mid-height is inside the circle, and at the top quarter it's outside it
        Assert.NotEqual(Colors.White, PixelIn(frame, img, scene.Window, 0, 32));
        Assert.Equal(Colors.White, PixelIn(frame, img, scene.Window, 0, 10));
    });

    [AvaloniaFact]
    public void B18_At_A_Small_Font_The_Alt_Text_Is_At_Least_As_Tall_As_The_Icon() => InstalledTheme.Run(_ =>
    {
        var img = new AvonicImg { Alt = "Small" };
        var page = Page(img);
        TextElement.SetFontSize(page, 10);
        using var scene = new Scene(page);
        Layout(scene);

        // The icon's height holds the line open, so the icon stays inside the image
        Assert.Equal(16, img.Bounds.Height);
    });

    [AvaloniaFact]
    public void B18_A_Height_Given_Later_Shows_The_Empty_Box_And_Taking_It_Away_Hides_It() => InstalledTheme.Run(_ =>
    {
        var img = new AvonicImg { HorizontalAlignment = HorizontalAlignment.Left, Width = 120 };
        using var scene = new Scene(Page(img));
        Layout(scene);
        Assert.False(Part<Control>(img, "PART_Broken").IsVisible);

        img.Height = 60;
        Layout(scene);
        Assert.True(Part<Control>(img, "PART_Broken").IsVisible);
        Assert.Equal(new Size(120, 60), Part<Control>(img, "PART_Broken").Bounds.Size);

        img.Height = double.NaN;
        Layout(scene);
        Assert.False(Part<Control>(img, "PART_Broken").IsVisible);
        Assert.Equal(0, img.Bounds.Height);
    });

    [AvaloniaFact]
    public void B18_A_Load_With_No_Src_After_A_Failure_Is_No_Src_Again_Not_A_Failure() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "missing.png" };
        var wrap = new Panel { Children = { img } };
        using var scene = new Scene(Page(wrap));
        Layout(scene);
        loader.Fail(0);
        Layout(scene);
        Assert.True(Part<Control>(img, "PART_Broken").IsVisible);

        // A watch that's still waiting when the src is taken away loads nothing: an <img> without a src, which isn't broken
        wrap.IsVisible = false;
        img.Src = "b.png";
        img.Src = null;
        Layout(scene);
        wrap.IsVisible = true;
        Layout(scene);
        Assert.Single(loader.Requests);
        Assert.False(Part<Control>(img, "PART_Broken").IsVisible);
        Assert.Equal(0, img.Bounds.Height);
    });

    // ── 9. Failure ───────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B9_A_Failure_Raises_IonError_And_No_DidLoad_And_Shows_The_Alt_Text() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Alt = "Missing picture", Src = "missing.png" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);

        loader.Fail(0);
        Layout(scene);
        Assert.Equal(["willLoad", "error"], events);
        Assert.Null(img.Picture);
        Assert.True(Part<Control>(img, "PART_Alt").IsVisible);
        Assert.InRange(img.Bounds.Height, 18, 19.5);
    });

    // ── 10. A change of src ──────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B10_A_Change_Of_Src_Loads_Again_Keeping_The_Old_Picture_Until_The_New_One_Shows()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);
        var first = img.Picture;

        img.Src = "b.png";
        Layout(scene);
        Assert.Equal(["willLoad", "didLoad", "willLoad"], events);
        Assert.Equal("b.png", loader.Requests[1].Src);
        Assert.Same(first, img.Picture);
        Assert.Equal(238.67, img.Bounds.Height, 0.5);

        loader.Finish(1, 200, 200);
        Layout(scene);
        Assert.Equal(["willLoad", "didLoad", "willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[1].Picture, img.Picture);
        Assert.Equal(358, img.Bounds.Height);

        // The old picture is freed, and the new one is drawn
        Assert.Throws<ObjectDisposedException>(() => ((WriteableBitmap)first!).Lock().Dispose());
        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(TestPicture.Red, Frames.PixelAt(frame, 16 + 50, 16 + 50));
        Assert.Equal(TestPicture.Yellow, Frames.PixelAt(frame, 16 + 300, 16 + 300));
    }

    [AvaloniaFact]
    public void B10_A_Src_Set_By_A_WillLoad_Handler_Is_Dropped_And_The_First_Loads()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        img.IonImgWillLoad += (_, _) =>
        {
            if (img.Src == "a.png")
            {
                img.Src = "b.png";
            }
        };
        using var scene = new Scene(Page(img));
        Layout(scene);
        Layout(scene);

        // Measured: load() then removeIO(), which ends the watch the new src started, so the first one loads
        Assert.Equal("a.png", Assert.Single(loader.Requests).Src);
        Assert.False(img.IsWatching);
        loader.Finish(0);
        Assert.Equal(["willLoad", "didLoad"], events);
    }

    [AvaloniaFact]
    public void B10_A_Layout_Caused_By_A_WillLoad_Handler_Loads_Nothing_More()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Alt = "Alt" };
        var wrap = new Panel { IsVisible = false, Children = { img } };
        var events = Record(img);
        using var scene = new Scene(Page(wrap));
        Layout(scene);

        // Shown, it loads from the check after the layout, and the handler moves it and lays it out again, at once
        img.IonImgWillLoad += (_, _) =>
        {
            img.Margin = new Thickness(0, events.Count, 0, 0);
            scene.Window.UpdateLayout();
        };
        wrap.IsVisible = true;
        Layout(scene);
        Assert.Equal(["willLoad"], events);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B10_A_Change_To_A_Picture_That_Fails_Keeps_The_Old_One_Until_It_Fails_Then_Shows_The_Alt_Text() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Alt = "Alt" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);
        loader.Finish(0);
        var first = img.Picture;

        img.Src = "missing.png";
        Layout(scene);
        Assert.Same(first, img.Picture);
        Assert.False(Part<Control>(img, "PART_Alt").IsVisible);

        loader.Fail(1);
        Layout(scene);
        Assert.Equal(["willLoad", "didLoad", "willLoad", "error"], events);
        Assert.Null(img.Picture);
        Assert.True(Part<Control>(img, "PART_Alt").IsVisible);
        Assert.InRange(img.Bounds.Height, 18, 19.5);
    });

    // ── 11. Two changes in a row ─────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B11_Of_Two_Changes_In_A_Row_Only_The_Last_Ones_Result_Shows_Or_Is_Raised()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);

        img.Src = "b.png";
        Layout(scene);
        Assert.True(loader.Requests[0].Token.IsCancellationRequested);

        // Cancelled, the first one ended at once, inside the change, and raised nothing. Then the last one, then the dropped
        // one, which can't change now: nothing more
        Assert.Equal(["willLoad", "willLoad"], events);
        loader.Finish(1);
        loader.Finish(0);
        Assert.Equal(["willLoad", "willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[1].Picture, img.Picture);

        // And a failure of a dropped one raises nothing
        img.Src = "c.png";
        Layout(scene);
        img.Src = "d.png";
        Layout(scene);
        loader.Fail(2);
        loader.Finish(3);
        Assert.Equal(["willLoad", "willLoad", "didLoad", "willLoad", "willLoad", "didLoad"], events);
    }

    // ── 12. A null src ───────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B11_A_Picture_That_Arrives_After_A_Change_Is_Dropped()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);

        // a's picture is ready, but its continuation hasn't run when b takes over: it finished before it could be cancelled
        var late = TestPicture.Create(300, 200);
        // From another thread, as a real fetch finishes, so that its continuation waits for the UI thread. A thread of its own,
        // as Task.Wait can run a task that hasn't started inline, here, which would run the continuation at once
        // Taken here, as an exception on that thread would end the test run, not fail the test
        var completion = Assert.Single(loader.Requests).Completion;
        var finisher = new Thread(() => completion.TrySetResult(late));
        finisher.Start();
        finisher.Join();
        img.Src = "b.png";
        scene.Window.UpdateLayout();
        Assert.Equal("b.png", loader.Requests[1].Src);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["willLoad", "willLoad"], events);
        Assert.Null(img.Picture);
        Assert.Throws<ObjectDisposedException>(() => late.Lock().Dispose());
    }

    [AvaloniaFact]
    public void B11_A_Change_While_Another_Loads_Keeps_The_Picture_Shown_And_Raises_No_Error()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);
        loader.Finish(0);
        var shown = img.Picture;

        img.Src = "b.png";
        Layout(scene);
        img.Src = "c.png";
        Layout(scene);

        // b's fetch, cancelled by c, ends inside the change: it isn't a failure, and the picture shown stays
        Assert.Equal(["willLoad", "didLoad", "willLoad", "willLoad"], events);
        Assert.Same(shown, img.Picture);
    }

    [AvaloniaFact]
    public void B12_Src_Set_To_Null_Changes_Nothing_And_The_Picture_Stays()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);
        loader.Finish(0);
        var picture = img.Picture;

        img.Src = null;
        Layout(scene);
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(picture, img.Picture);
        Assert.Single(loader.Requests);

        // The same src again is no change at all
        img.Src = "a.png";
        Layout(scene);
        img.Src = "a.png";
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
    }

    [AvaloniaFact]
    public void B12_With_No_Src_At_First_Nothing_Is_Raised_Until_One_Is_Set()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg();
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);
        Assert.Empty(events);
        Assert.False(img.IsWatching);

        img.Src = "a.png";
        Layout(scene);
        Assert.Equal(["willLoad"], events);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B12_A_Src_Set_And_Taken_Away_Before_It_Was_Ever_Attached_Loads_Nothing()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        img.Src = null;
        var events = Record(img);
        using var scene = new Scene(Page(img));
        Layout(scene);
        Assert.Empty(events);
        Assert.Empty(loader.Requests);
    }

    // ── 13. Automation ───────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B13_It_Is_An_Image_Named_By_Alt_And_An_Empty_Alt_Leaves_It_Out()
    {
        var img = new AvonicImg { Alt = "Four quarters" };
        var empty = new AvonicImg { Alt = "" };
        using var scene = new Scene(Page(img, empty));

        var peer = ControlAutomationPeer.CreatePeerForElement(img);
        Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
        Assert.Equal("Four quarters", peer.GetName());
        Assert.True(peer.IsControlElement());

        var decorative = ControlAutomationPeer.CreatePeerForElement(empty);
        Assert.False(decorative.IsControlElement());
        Assert.False(decorative.IsContentElement());
    }

    // ── 14. In an avatar or a thumbnail ──────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B14_In_An_Avatar_It_Fills_And_Covers_It_And_Is_Cut_To_A_Circle() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var avatar = new AvonicAvatar { Content = img, VerticalAlignment = VerticalAlignment.Top };
        using var scene = new Scene(new Panel { Background = Brushes.White, Children = { avatar } }, 390, 200);
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);

        Assert.Equal(new Size(64, 64), img.Bounds.Size);
        var frame = scene.Window.CaptureRenderedFrame()!;
        // Cover crops the sides: the quarters meet at the middle, and the corners are cut away
        Assert.Equal(TestPicture.Red, Frames.PixelAt(frame, 20, 20));
        Assert.Equal(TestPicture.Yellow, Frames.PixelAt(frame, 44, 44));
        Assert.Equal(Colors.White, Frames.PixelAt(frame, 2, 2));
        Assert.Equal(Colors.White, Frames.PixelAt(frame, 61, 61));
    });

    // ::slotted(ion-img) loses to a page's rule in CSS, so an app's plain style for the fill and the fit wins, in an avatar and in a
    // thumbnail. Measured before: the theme's rules with :in-avatar beat it, Stretch and UniformToFill over the app's Top and Uniform.
    [AvaloniaFact]
    public void B14_An_Apps_Plain_Style_Beats_The_Avatars_And_The_Thumbnails_Fill_And_Fit() => InstalledTheme.Run(_ =>
    {
        static ImgNativeImage Picture(AvonicImg img) => img.GetVisualDescendants().OfType<ImgNativeImage>().Single();
        AvonicImg ownAvatar = new(), ownThumbnail = new(), inAvatar = new(), inThumbnail = new(), plain = new();
        var own = new StackPanel { Children = { new AvonicAvatar { Content = ownAvatar }, new AvonicThumbnail { Content = ownThumbnail } } };
        var styled = new StackPanel
        {
            Children = { new AvonicAvatar { Content = inAvatar }, new AvonicThumbnail { Content = inThumbnail }, plain },
            Styles =
            {
                new Style(x => x.OfType<AvonicImg>()) { Setters = { new Setter(Layoutable.VerticalAlignmentProperty, VerticalAlignment.Center) } },
                new Style(x => x.OfType<AvonicImg>().Template().OfType<ImgNativeImage>().Name("PART_Image"))
                {
                    Setters = { new Setter(Image.StretchProperty, Stretch.Fill) },
                },
            },
        };
        using var scene = new Scene(new StackPanel { Children = { own, styled } }, 390, 400);
        Layout(scene);

        Assert.All([ownAvatar, ownThumbnail], img => Assert.Equal(VerticalAlignment.Stretch, img.VerticalAlignment));
        Assert.All([ownAvatar, ownThumbnail], img => Assert.Equal(Stretch.UniformToFill, Picture(img).Stretch));
        Assert.All([inAvatar, inThumbnail, plain], img => Assert.Equal(VerticalAlignment.Center, img.VerticalAlignment));
        Assert.All([inAvatar, inThumbnail, plain], img => Assert.Equal(Stretch.Fill, Picture(img).Stretch));
    });

    // A page's img rule doesn't reach into ion-img's shadow root: an app's style for every Image leaves PART_Image alone, which is
    // a type of its own to styles, in an avatar and out of one.
    [AvaloniaFact]
    public void B14_An_Apps_Style_For_Every_Image_Does_Not_Reach_The_Picture() => InstalledTheme.Run(_ =>
    {
        AvonicImg inAvatar = new(), plain = new();
        var page = new StackPanel
        {
            Children = { new AvonicAvatar { Content = inAvatar }, plain },
            Styles = { new Style(x => x.OfType<Image>()) { Setters = { new Setter(Image.StretchProperty, Stretch.Fill) } } },
        };
        using var scene = new Scene(page, 390, 300);
        Layout(scene);

        Assert.Equal(Stretch.UniformToFill, inAvatar.GetVisualDescendants().OfType<ImgNativeImage>().Single().Stretch);
        Assert.Equal(Stretch.Uniform, plain.GetVisualDescendants().OfType<ImgNativeImage>().Single().Stretch);
    });

    // An app's own template with a plain Image as PART_Image still covers an avatar, as the theme's rule did.
    [AvaloniaFact]
    public void B14_A_Plain_Image_In_An_Apps_Own_Template_Still_Covers_An_Avatar() => InstalledTheme.Run(_ =>
    {
        var img = new AvonicImg
        {
            Template = new Avalonia.Controls.Templates.FuncControlTemplate<AvonicImg>((_, scope) =>
                new Panel { Children = { new Image { Name = "PART_Image" }.RegisterInNameScope(scope) } }),
        };
        var plain = new AvonicImg { Template = img.Template };
        using var scene = new Scene(new StackPanel { Children = { new AvonicAvatar { Content = img }, plain } }, 390, 300);
        Layout(scene);

        Assert.Equal(Stretch.UniformToFill, img.GetVisualDescendants().OfType<Image>().Single().Stretch);
        Assert.Equal(Stretch.Uniform, plain.GetVisualDescendants().OfType<Image>().Single().Stretch);
    });

    [AvaloniaFact]
    public void B14_In_A_Thumbnail_It_Fills_And_Covers_It_With_Square_Corners_And_Not_Deeper_Down() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var nested = new AvonicImg { Src = "b.png" };
        var thumbnail = new AvonicThumbnail { Content = img };
        var deeper = new AvonicThumbnail { Content = new Panel { Children = { nested } } };
        using var scene = new Scene(new StackPanel { Background = Brushes.White, Children = { thumbnail, deeper } }, 390, 200);
        Layout(scene);
        loader.Finish(0, 300, 200);
        loader.Finish(1, 300, 200);
        Layout(scene);

        Assert.Equal(new Size(48, 48), img.Bounds.Size);
        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(TestPicture.Red, Frames.PixelAt(frame, 1, 1));
        Assert.Equal(TestPicture.Yellow, Frames.PixelAt(frame, 46, 46));

        // ::slotted is a direct child only: one inside a panel in a thumbnail is contained, 48 × 32, at the top
        Assert.Equal(new Size(48, 32), nested.Bounds.Size);
    });

    [AvaloniaFact]
    public void B14_In_Right_To_Left_A_Round_Top_Left_Corner_Stays_At_The_Top_Left() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var thumbnail = new AvonicThumbnail { Content = img, VerticalAlignment = VerticalAlignment.Top };
        var page = new Panel { Background = Brushes.White, FlowDirection = FlowDirection.RightToLeft, Children = { thumbnail } };
        page.Resources["Avonic.Thumbnail.BorderRadius"] = "20px 0 0 0";
        using var scene = new Scene(page, 390, 200);
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);

        // border-radius is physical: the round corner is at the top left in right-to-left too
        var a = img.TranslatePoint(new Point(0, 0), scene.Window)!.Value;
        var b = img.TranslatePoint(new Point(48, 0), scene.Window)!.Value;
        var left = (int)Math.Min(a.X, b.X);
        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(Colors.White, Frames.PixelAt(frame, left + 1, 1));
        Assert.NotEqual(Colors.White, Frames.PixelAt(frame, left + 46, 1));
    });

    // ── 15. Bubbling ─────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B15_The_Events_Bubble()
    {
        using var loader = new FakeLoader();
        var ok = new AvonicImg { Src = "a.png" };
        var bad = new AvonicImg { Src = "b.png" };
        var page = Page(ok, bad);
        var events = Record(page);
        using var scene = new Scene(page);
        Layout(scene);
        loader.Finish(0);
        loader.Fail(1);
        Assert.Equal(["willLoad", "willLoad", "didLoad", "error"], events);
    }

    // ── 17. Off the UI thread ────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B17_The_Picture_Is_Decoded_Off_The_UI_Thread()
    {
        var previous = ImgLoader.Decode;
        var thread = -1;
        ImgLoader.Decode = bytes =>
        {
            thread = Environment.CurrentManagedThreadId;
            return previous(bytes);
        };
        try
        {
            var src = "data:image/png;base64," + Convert.ToBase64String(TestPicture.Png(30, 20));
            var bitmap = ImgLoader.LoadAsync(src, CancellationToken.None).GetAwaiter().GetResult();
            Assert.Equal(new PixelSize(30, 20), bitmap.PixelSize);
            Assert.NotEqual(-1, thread);
            Assert.NotEqual(Environment.CurrentManagedThreadId, thread);
        }
        finally
        {
            ImgLoader.Decode = previous;
        }
    }

    // ── 19. Removed while it loads ───────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B19_Removed_While_It_Loads_Its_Fetch_Is_Cancelled_And_Nothing_Is_Raised_Or_Shown()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        var request = Assert.Single(loader.Requests);

        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();
        Assert.True(request.Token.IsCancellationRequested);
        Assert.Equal(["willLoad"], events);
        Assert.Null(img.Picture);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B19_Moved_Out_And_Back_In_One_Turn_It_Keeps_Its_Fetch()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var other = new Border();
        var page = Page(img, other);
        using var scene = new Scene(page);
        Layout(scene);

        page.Children.Remove(img);
        page.Children.Add(img);
        Layout(scene);
        var request = Assert.Single(loader.Requests);
        Assert.False(request.Token.IsCancellationRequested);

        loader.Finish(0);
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(request.Picture, img.Picture);
    }

    [AvaloniaFact]
    public void B19_A_Picture_That_Arrived_Before_The_Fetch_Was_Stopped_Shows_As_In_Ionic()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);

        // Finished on another thread before the removal, its continuation still waiting for the UI thread: see B11
        var late = TestPicture.Create(300, 200);
        var completion = Assert.Single(loader.Requests).Completion;
        var finisher = new Thread(() => completion.TrySetResult(late));
        finisher.Start();
        finisher.Join();
        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();

        // Its result was there before the stop ran: taken, and raised on the detached control, as Ionic's <img> does
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(late, img.Picture);

        page.Children.Add(img);
        Layout(scene);
        Assert.Single(loader.Requests);
        Assert.Equal(["willLoad", "didLoad"], events);
    }

    [AvaloniaFact]
    public void B19_Added_Back_It_Fetches_Again_With_No_Second_WillLoad_And_Shows_The_Picture()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        page.Children.Remove(img);
        Layout(scene);

        // Ionic's load() ran once, and its <img> still has the src: back, the fetch starts again, and only its result is raised
        page.Children.Add(img);
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
        Assert.Equal("a.png", loader.Requests[1].Src);
        Assert.Equal(["willLoad"], events);

        loader.Finish(1);
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[1].Picture, img.Picture);
        Assert.Same(img.Picture, Part<Image>(img, "PART_Image").Source);
    }

    [AvaloniaFact]
    public void B19_Added_Back_A_Fetch_That_Fails_Raises_IonError()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();
        page.Children.Add(img);
        Layout(scene);

        loader.Fail(1);
        Assert.Equal(["willLoad", "error"], events);
    }

    [AvaloniaFact]
    public void B19_Added_Back_Hidden_It_Fetches_As_An_Img_Whose_Src_Is_Set_Does()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();

        // Ionic's <img> isn't lazy: once load() has set its src, it loads in view or not
        var hidden = new Panel { IsVisible = false };
        page.Children.Add(hidden);
        hidden.Children.Add(img);
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
    }

    [AvaloniaFact]
    public void B19_Removed_And_Added_Back_After_It_Loaded_It_Fetches_Nothing_And_Keeps_The_Picture()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        loader.Finish(0);
        var picture = img.Picture;

        page.Children.Remove(img);
        Layout(scene);
        Assert.Same(picture, img.Picture);
        page.Children.Add(img);
        Layout(scene);

        Assert.Single(loader.Requests);
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(picture, img.Picture);
    }

    [AvaloniaFact]
    public void B19_Removed_By_A_WillLoad_Handler_It_Fetches_Only_When_Added_Back()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var page = Page(img);
        img.IonImgWillLoad += (_, _) => page.Children.Remove(img);
        var events = Record(img);
        using var scene = new Scene(page);
        Layout(scene);
        Assert.Equal(["willLoad"], events);
        Assert.Empty(loader.Requests);

        page.Children.Add(img);
        Layout(scene);
        loader.Finish(0);
        Assert.Equal(["willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[0].Picture, img.Picture);
    }

    [AvaloniaFact]
    public void B19_Removed_While_A_New_Src_Loads_It_Keeps_The_Old_Picture_And_Shows_The_New_One_When_Back()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        loader.Finish(0);
        var old = img.Picture;

        img.Src = "b.png";
        Layout(scene);
        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();
        Assert.True(loader.Requests[1].Token.IsCancellationRequested);
        Assert.Same(old, img.Picture);

        page.Children.Add(img);
        Layout(scene);
        Assert.Equal("b.png", loader.Requests[2].Src);
        loader.Finish(2);
        Assert.Equal(["willLoad", "didLoad", "willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[2].Picture, img.Picture);
    }

    [AvaloniaFact]
    public void B19_A_New_Src_While_It_Is_Away_Is_Fetched_And_The_Stopped_One_Is_Not()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();

        // Back out of view: nothing at all until b is in view
        img.Src = "b.png";
        var hidden = new Panel { IsVisible = false };
        page.Children.Add(hidden);
        hidden.Children.Add(img);
        Layout(scene);
        Assert.Single(loader.Requests);

        hidden.IsVisible = true;
        Layout(scene);
        Assert.Equal(["a.png", "b.png"], loader.Requests.Select(request => request.Src));
        loader.Finish(1);
        Assert.Equal(["willLoad", "willLoad", "didLoad"], events);
        Assert.Same(loader.Requests[1].Picture, img.Picture);
    }

    [AvaloniaFact]
    public void B19_Added_Back_Its_Fetch_Starts_After_The_Attach_So_A_Result_At_Once_Is_Raised_After_It()
    {
        var previous = AvonicImg.Loader;
        var requests = 0;
        try
        {
            var img = new AvonicImg { Src = "a.png" };
            var events = Record(img);
            var page = Page(img);
            var pending = new TaskCompletionSource<Bitmap>();
            AvonicImg.Loader = (_, token) =>
            {
                // The first waits, and is stopped; the one made on the way back is ready at once, as a cache's would be
                if (requests++ == 0)
                {
                    token.Register(() => pending.TrySetCanceled(token));
                    return pending.Task;
                }

                return Task.FromResult<Bitmap>(TestPicture.Create(30, 20));
            };
            using var scene = new Scene(page);
            Layout(scene);
            page.Children.Remove(img);
            Dispatcher.UIThread.RunJobs();

            img.AttachedToVisualTree += (_, _) => events.Add("attached");
            page.Children.Add(img);
            Layout(scene);
            Assert.Equal(2, requests);
            Assert.Equal(["willLoad", "attached", "didLoad"], events);
        }
        finally
        {
            AvonicImg.Loader = previous;
        }
    }

    [AvaloniaFact]
    public void B19_A_New_Src_In_The_Turn_It_Is_Removed_Drops_The_Stopped_One_And_The_Alt_Text_Shows() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png", Alt = "Alt" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        Assert.False(Part<Control>(img, "PART_Alt").IsVisible);

        // As a recycled row given a new item: removed, and the new src, before the stop runs
        page.Children.Remove(img);
        img.Src = "b.png";
        Dispatcher.UIThread.RunJobs();
        Assert.True(loader.Requests[0].Token.IsCancellationRequested);

        // Nothing loads now, so what shows with no picture does, until b comes into view
        Assert.True(Part<Control>(img, "PART_Alt").IsVisible);
        var hidden = new Panel { IsVisible = false };
        page.Children.Add(hidden);
        hidden.Children.Add(img);
        Layout(scene);
        Assert.Single(loader.Requests);

        hidden.IsVisible = true;
        Layout(scene);
        Assert.Equal(["a.png", "b.png"], loader.Requests.Select(request => request.Src));
        Assert.Equal(["willLoad", "willLoad"], events);
    });

    [AvaloniaFact]
    public void B19_A_Null_Src_While_It_Is_Away_Changes_Nothing_And_The_Stopped_One_Is_Fetched_Again()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.png" };
        var events = Record(img);
        var page = Page(img);
        using var scene = new Scene(page);
        Layout(scene);
        page.Children.Remove(img);
        Dispatcher.UIThread.RunJobs();

        img.Src = null;
        page.Children.Add(img);
        Layout(scene);
        Assert.Equal(["a.png", "a.png"], loader.Requests.Select(request => request.Src));
        loader.Finish(1);
        Assert.Equal(["willLoad", "didLoad"], events);
    }
}

/// <summary>
/// Replaces <see cref="AvonicImg.Loader"/> for a test: each request waits until the test finishes it, with a picture or a
/// failure, and runs the dispatcher so that the result arrives.
/// </summary>
internal sealed class FakeLoader : IDisposable
{
    private readonly Func<string, CancellationToken, Task<Bitmap>> _previous = AvonicImg.Loader;

    public sealed class Request(string src, CancellationToken token)
    {
        public string Src { get; } = src;
        public CancellationToken Token { get; } = token;
        public TaskCompletionSource<Bitmap> Completion { get; } = new();
        public Bitmap? Picture { get; set; }
    }

    public List<Request> Requests { get; } = [];

    public FakeLoader()
    {
        AvonicImg.Loader = (src, token) =>
        {
            var request = new Request(src, token);
            Requests.Add(request);

            // As a real fetch does: cancelled, its task ends at once, inside Cancel
            token.Register(() => request.Completion.TrySetCanceled(token));
            return request.Completion.Task;
        };
    }

    public void Finish(int index, int width = 300, int height = 200)
    {
        var request = Requests[index];
        request.Picture = TestPicture.Create(width, height);
        request.Completion.TrySetResult(request.Picture);
        Dispatcher.UIThread.RunJobs();
    }

    public void Fail(int index)
    {
        Requests[index].Completion.TrySetException(new FileNotFoundException(Requests[index].Src));
        Dispatcher.UIThread.RunJobs();
    }

    public void Dispose() => AvonicImg.Loader = _previous;
}

/// <summary>The picture Chromium was given: four quarters, red, green, blue and yellow, as the measuring script drew it.</summary>
internal static class TestPicture
{
    public static readonly Color Red = Color.FromRgb(220, 40, 40);
    public static readonly Color Green = Color.FromRgb(40, 160, 40);
    public static readonly Color Blue = Color.FromRgb(40, 40, 220);
    public static readonly Color Yellow = Color.FromRgb(230, 200, 30);

    public static unsafe WriteableBitmap Create(int width, int height)
    {
        var bitmap = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var buffer = bitmap.Lock();
        for (var y = 0; y < height; y++)
        {
            var row = (uint*)((byte*)buffer.Address + y * buffer.RowBytes);
            for (var x = 0; x < width; x++)
            {
                var color = y < height / 2.0 ? (x < width / 2.0 ? Red : Green) : (x < width / 2.0 ? Blue : Yellow);
                row[x] = 0xFF000000u | (uint)color.R << 16 | (uint)color.G << 8 | color.B;
            }
        }

        return bitmap;
    }

    public static byte[] Png(int width, int height)
    {
        using var stream = new MemoryStream();
        Create(width, height).Save(stream, PngBitmapEncoderOptions.Default);
        return stream.ToArray();
    }

}
