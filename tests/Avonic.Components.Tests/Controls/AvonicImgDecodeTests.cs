using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using SkiaSharp;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// Behaviour 19 from docs/components/ion-img/PLAN.md (#346): a picture is decoded at the size it's shown, in device pixels, and
/// keeps its own size to the layout; shown much larger later, it's decoded again; and a page's pictures are freed when it leaves.
/// A browser does this by itself, so nothing here is Ionic's: what's asserted is that the layout and the frame are the same as
/// with a picture decoded whole, which is Ionic's, and that the memory is the size shown.
/// </summary>
public class AvonicImgDecodeTests
{
    private static List<string> Record(Interactive target)
    {
        var events = new List<string>();
        target.AddHandler(AvonicImg.IonImgWillLoadEvent, (_, _) => events.Add("willLoad"));
        target.AddHandler(AvonicImg.IonImgDidLoadEvent, (_, _) => events.Add("didLoad"));
        target.AddHandler(AvonicImg.IonErrorEvent, (_, _) => events.Add("error"));
        return events;
    }

    /// <summary>A page 358 wide, as Chromium's body in a window 390 wide.</summary>
    private static StackPanel Page(params Control[] children)
    {
        var page = new StackPanel { Margin = new Thickness(16) };
        page.Children.AddRange(children);
        return page;
    }

    private static void Layout(Scene scene)
    {
        Dispatcher.UIThread.RunJobs();
        scene.Window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static ImgDecodeSize AskedFor(Control content, double scaling = 1)
    {
        using var loader = new FakeLoader();
        using var scene = new Scene(new Panel());
        scene.Window.SetRenderScaling(scaling);
        scene.Window.Content = content;
        Layout(scene);
        return Assert.Single(loader.Requests).Size;
    }

    // ── What the control asks for ────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void B19_In_An_Avatar_Or_A_Thumbnail_It_Asks_For_The_Box_In_Device_Pixels_And_Cover() => InstalledTheme.Run(_ =>
    {
        // The Pixel 8's scaling: an avatar of 64 is 168 pixels, a thumbnail of 48 is 126
        Assert.Equal(new ImgDecodeSize(168, 168, Stretch.UniformToFill),
            AskedFor(new StackPanel { Children = { new AvonicAvatar { Content = new AvonicImg { Src = "a.jpg" } } } }, 2.625));
        Assert.Equal(new ImgDecodeSize(126, 126, Stretch.UniformToFill),
            AskedFor(new StackPanel { Children = { new AvonicThumbnail { Content = new AvonicImg { Src = "a.jpg" } } } }, 2.625));
    });

    [AvaloniaFact]
    public void B19_As_Wide_As_Its_Parent_It_Asks_For_The_Width_And_The_Picture_Gives_The_Height()
    {
        Assert.Equal(new ImgDecodeSize(716, 0, Stretch.Uniform), AskedFor(Page(new AvonicImg { Src = "a.jpg" }), 2));
        // 358 × 2.625 is 939.75: a whole pixel more, not less
        Assert.Equal(new ImgDecodeSize(940, 0, Stretch.Uniform), AskedFor(Page(new AvonicImg { Src = "a.jpg" }), 2.625));
    }

    [AvaloniaFact]
    public void B19_A_Size_Of_Its_Own_Is_The_Box_On_That_Side()
    {
        Assert.Equal(new ImgDecodeSize(358, 100, Stretch.Uniform), AskedFor(Page(new AvonicImg { Src = "a.jpg", Height = 100 })));
        Assert.Equal(new ImgDecodeSize(200, 120, Stretch.Uniform),
            AskedFor(Page(new AvonicImg { Src = "a.jpg", Width = 200, Height = 120, HorizontalAlignment = HorizontalAlignment.Left })));

        // A bound on the side, too, as the layout bounds a size of its own
        Assert.Equal(new ImgDecodeSize(150, 0, Stretch.Uniform), AskedFor(Page(new AvonicImg { Src = "a.jpg", MaxWidth = 150 })));
        Assert.Equal(new ImgDecodeSize(100, 0, Stretch.Uniform),
            AskedFor(Page(new AvonicImg { Src = "a.jpg", Width = 1000, MaxWidth = 100, HorizontalAlignment = HorizontalAlignment.Left })));

        // A side the picture would size, with a maximum: as large as it can be shown there
        Assert.Equal(new ImgDecodeSize(358, 200, Stretch.Uniform), AskedFor(Page(new AvonicImg { Src = "a.jpg", MaxHeight = 200 })));
    }

    [AvaloniaFact]
    public void B19_A_Size_Is_Rounded_Up_To_A_Whole_Pixel_But_Not_For_A_Rounding_Error()
    {
        Assert.Equal(101, AskedFor(Page(new AvonicImg { Src = "a.jpg", Width = 100.5, HorizontalAlignment = HorizontalAlignment.Left })).Width);
        Assert.Equal(100, AskedFor(Page(new AvonicImg { Src = "a.jpg", Width = 100.004, HorizontalAlignment = HorizontalAlignment.Left })).Width);
    }

    [AvaloniaFact]
    public void B19_Its_Margin_Is_Not_The_Pictures()
    {
        Assert.Equal(new ImgDecodeSize(338, 0, Stretch.Uniform), AskedFor(Page(new AvonicImg { Src = "a.jpg", Margin = new Thickness(10) })));
    }

    [AvaloniaFact]
    public void B19_Stretched_In_A_Column_The_Picture_Widens_It_Asks_For_What_It_Was_Given()
    {
        // The column is as wide as its widest child: 300 before the picture, 358 after it, which the picture fills
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.jpg" };
        var column = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, Children = { new Border { Width = 300, Height = 10 }, img } };
        using var scene = new Scene(Page(column));
        Layout(scene);
        Assert.Equal(300, img.Bounds.Width);
        Assert.Equal(new ImgDecodeSize(358, 0, Stretch.Uniform), loader.Requests[0].Size);

        loader.Finish(0, new PixelSize(3000, 2000), new PixelSize(358, 238));
        Layout(scene);
        Assert.Equal(358, img.Bounds.Width);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B19_Not_Stretched_It_Asks_For_The_Size_It_Is_Given_Which_The_Picture_Fills()
    {
        // At the left, the alt text is narrower than the page, but the picture fills the page's width, as an Image does: B7
        Assert.Equal(new ImgDecodeSize(358, 0, Stretch.Uniform),
            AskedFor(Page(new AvonicImg { Src = "a.jpg", Alt = "A view", HorizontalAlignment = HorizontalAlignment.Left })));

        // At the top of a cell 120 high, the picture is contained in it, so the height counts
        Assert.Equal(new ImgDecodeSize(390, 120, Stretch.Uniform),
            AskedFor(new Grid { RowDefinitions = new RowDefinitions("120,*"), Children = { new AvonicImg { Src = "a.jpg" } } }));
    }

    [AvaloniaFact]
    public void B19_Sized_By_The_Picture_On_Both_Sides_It_Decodes_Whole()
    {
        // A canvas gives it all the room it asks for, both ways
        Assert.Equal(ImgDecodeSize.Whole, AskedFor(new Canvas { Children = { new AvonicImg { Src = "a.jpg", Alt = "A view" } } }));

        // A row gives it all the width it asks for, and the window's height, which the picture is then shown at
        Assert.Equal(new ImgDecodeSize(0, 844, Stretch.Uniform),
            AskedFor(new StackPanel { Orientation = Orientation.Horizontal, Children = { new AvonicImg { Src = "a.jpg", Alt = "A view" } } }));
    }

    [AvaloniaFact]
    public void B19_Turned_Off_It_Decodes_Every_Picture_Whole() => InstalledTheme.Run(_ =>
    {
        AvonicConfig.ImgDecodeToSize = false;
        try
        {
            Assert.Equal(ImgDecodeSize.Whole,
                AskedFor(new StackPanel { Children = { new AvonicAvatar { Content = new AvonicImg { Src = "a.jpg" } } } }, 2.625));
            Assert.Equal(ImgDecodeSize.Whole, AskedFor(Page(new AvonicImg { Src = "a.jpg" })));
        }
        finally
        {
            AvonicConfig.ImgDecodeToSize = true;
        }
    });

    // ── Shown as a picture decoded whole is ──────────────────────────────────────────────────

    [AvaloniaFact]
    public void B19_Decoded_Smaller_It_Is_As_Large_As_The_Picture_Decoded_Whole()
    {
        using var loader = new FakeLoader();
        var wide = new AvonicImg { Src = "a.jpg" };
        var own = new AvonicImg { Src = "b.jpg" };
        using var scene = new Scene(Page(wide, new Canvas { Height = 300, Children = { own } }));
        Layout(scene);
        loader.Finish(0, new PixelSize(3000, 2000), new PixelSize(358, 238));
        loader.Finish(1, new PixelSize(300, 200), new PixelSize(30, 20));
        Layout(scene);

        // As B7: 358 × 238.66, from the picture's own aspect ratio, not the decoded one's 238 / 358
        Assert.Equal(358, wide.Bounds.Width);
        Assert.Equal(238.67, wide.Bounds.Height, 0.5);

        // Sized by the picture: its own size, not the 30 × 20 it was decoded at
        Assert.Equal(new Size(300, 200), own.Bounds.Size);
    }

    [AvaloniaFact]
    public void B19_Decoded_Smaller_Cover_Crops_The_Same_Part_Of_The_Picture() => InstalledTheme.Run(_ =>
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.jpg" };
        var avatar = new AvonicAvatar { Content = img, VerticalAlignment = VerticalAlignment.Top };
        using var scene = new Scene(new Panel { Background = Brushes.White, Children = { avatar } }, 390, 200);
        Layout(scene);

        // Cover by the height, as the loader decodes it: 96 × 64 of a picture of 300 × 200
        loader.Finish(0, new PixelSize(300, 200), new PixelSize(96, 64));
        Layout(scene);

        // As B14: the quarters meet at the middle. Drawn from the bitmap's own pixels for the picture's middle, it's red at the top
        // left; from the picture's (50, 0) read as the bitmap's, it would be green
        var frame = scene.Window.CaptureRenderedFrame()!;
        Assert.Equal(TestPicture.Red, Frames.PixelAt(frame, 20, 20));
        Assert.Equal(TestPicture.Green, Frames.PixelAt(frame, 44, 20));
        Assert.Equal(TestPicture.Blue, Frames.PixelAt(frame, 20, 44));
        Assert.Equal(TestPicture.Yellow, Frames.PixelAt(frame, 44, 44));
    });

    // ── A later resize ───────────────────────────────────────────────────────────────────────

    /// <summary>An image as wide as a box of <paramref name="width"/>, loaded and decoded at that width from a picture of 3000 × 2000,
    /// or 3000 × 1500 when <paramref name="wholeHeight"/>: as tall as half its width, a height that layout rounding moves at no
    /// scaling, so that a change of scaling changes no size.</summary>
    private static (Scene Scene, Border Box, AvonicImg Img, List<string> Events) Decoded(FakeLoader loader, double width = 200, bool wholeHeight = false)
    {
        var img = new AvonicImg { Src = "a.jpg" };
        var box = new Border { Width = width, HorizontalAlignment = HorizontalAlignment.Left, Child = img };
        var events = Record(img);
        var scene = new Scene(box);
        Layout(scene);
        // The window's height too, which a landscape picture as wide as the box doesn't reach
        Assert.Equal(new ImgDecodeSize((int)width, 844, Stretch.Uniform), loader.Requests[0].Size);
        var height = wholeHeight ? 1500 : 2000;
        loader.Finish(0, new PixelSize(3000, height), new PixelSize((int)width, (int)(width * height / 3000)));
        Layout(scene);
        return (scene, box, img, events);
    }

    [AvaloniaFact]
    public void B19_Shown_More_Than_A_Quarter_Larger_It_Is_Decoded_Again_With_No_Event()
    {
        using var loader = new FakeLoader();
        var (scene, box, img, events) = Decoded(loader);
        using var _ = scene;
        var first = img.Picture!;

        // Up to a quarter larger: drawn a little enlarged, nothing fetched
        box.Width = 249;
        Layout(scene);
        Assert.Single(loader.Requests);

        // More: decoded again at the new size, and the picture shown stays until it's ready
        box.Width = 251;
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
        Assert.Equal("a.jpg", loader.Requests[1].Src);
        Assert.Equal(251, loader.Requests[1].Size.Width);
        Assert.Same(first, img.Picture);

        loader.Finish(1, new PixelSize(3000, 2000), new PixelSize(251, 167));
        Assert.Same(loader.Requests[1].Picture, img.Picture);
        Assert.Same(img.Picture, img.GetVisualDescendants().OfType<Image>().Single().Source);
        Assert.Throws<ObjectDisposedException>(() => ((WriteableBitmap)first.Bitmap).Lock().Dispose());

        // A browser's decoding raises nothing
        Assert.Equal(["willLoad", "didLoad"], events);
    }

    [AvaloniaFact]
    public void B19_Shown_Smaller_It_Is_Kept_And_Growing_While_A_Decode_Runs_Waits_For_A_Quarter_More_Than_It()
    {
        using var loader = new FakeLoader();
        var (scene, box, img, _) = Decoded(loader);
        using var __ = scene;

        box.Width = 100;
        Layout(scene);
        Assert.Single(loader.Requests);

        box.Width = 300;
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);

        // Against the 300 asked for, not the 200 shown
        box.Width = 374;
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);

        // Past it, the decode that runs is cancelled for one at the new size
        box.Width = 376;
        Layout(scene);
        Assert.Equal(3, loader.Requests.Count);
        Assert.True(loader.Requests[1].Token.IsCancellationRequested);
        Assert.Equal(376, loader.Requests[2].Size.Width);
        loader.Finish(2, new PixelSize(3000, 2000), new PixelSize(376, 250));
        Assert.Same(loader.Requests[2].Picture, img.Picture);
    }

    [AvaloniaFact]
    public void B19_A_Decode_Again_That_Fails_Keeps_The_Picture_And_Raises_Nothing()
    {
        using var loader = new FakeLoader();
        var (scene, box, img, events) = Decoded(loader);
        using var _ = scene;
        var first = img.Picture;

        box.Width = 400;
        Layout(scene);
        loader.Fail(1);
        Assert.Same(first, img.Picture);
        Assert.Equal(["willLoad", "didLoad"], events);

        // Not asked for again at each step of a resize, but a quarter past the size that failed
        box.Width = 490;
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
        box.Width = 510;
        Layout(scene);
        Assert.Equal(3, loader.Requests.Count);
        Assert.Equal(510, loader.Requests[2].Size.Width);
    }

    [AvaloniaFact]
    public void B19_A_Larger_Render_Scaling_At_The_Same_Size_Is_Decoded_Again()
    {
        using var loader = new FakeLoader();
        var (scene, _, img, _) = Decoded(loader, wholeHeight: true);
        using var __ = scene;
        var size = img.Bounds.Size;

        // A window moved to a screen of twice the scaling
        scene.Window.SetRenderScaling(2);
        Layout(scene);
        Assert.Equal(size, img.Bounds.Size);
        Assert.Equal(2, loader.Requests.Count);
        Assert.Equal(400, loader.Requests[1].Size.Width);
    }

    [AvaloniaFact]
    public void B19_A_New_Src_Drops_A_Decode_Again()
    {
        using var loader = new FakeLoader();
        var (scene, box, img, events) = Decoded(loader);
        using var _ = scene;

        box.Width = 400;
        Layout(scene);
        img.Src = "b.jpg";
        Layout(scene);
        Assert.True(loader.Requests[1].Token.IsCancellationRequested);
        Assert.Equal("b.jpg", loader.Requests[2].Src);

        loader.Finish(2, new PixelSize(3000, 2000), new PixelSize(400, 266));
        Assert.Same(loader.Requests[2].Picture, img.Picture);
        Assert.Equal(["willLoad", "didLoad", "willLoad", "didLoad"], events);
    }

    [AvaloniaFact]
    public void B19_A_Box_That_Grew_While_It_Loaded_Is_Decoded_Again_Once_The_Picture_Shows()
    {
        // Filling a box, as in an avatar, it's as large before the picture as after it: the picture coming changes no size
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.jpg", VerticalAlignment = VerticalAlignment.Stretch };
        var box = new Border { Width = 200, Height = 200, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = img };
        using var scene = new Scene(box);
        Layout(scene);
        Assert.Equal(new ImgDecodeSize(200, 200, Stretch.Uniform), loader.Requests[0].Size);
        box.Width = box.Height = 400;
        Layout(scene);
        Assert.Single(loader.Requests);

        loader.Finish(0, new PixelSize(2000, 2000), new PixelSize(200, 200));
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
        Assert.Equal(new ImgDecodeSize(400, 400, Stretch.Uniform), loader.Requests[1].Size);
    }

    [AvaloniaFact]
    public void B19_Removed_A_Decode_Again_Stops_And_Back_Shown_Larger_It_Is_Decoded_Again()
    {
        using var loader = new FakeLoader();
        var (scene, box, img, events) = Decoded(loader, wholeHeight: true);
        using var _ = scene;
        box.Width = 300;
        Layout(scene);
        Assert.Equal(2, loader.Requests.Count);
        var size = img.Bounds.Size;

        box.Child = null;
        Layout(scene);
        Assert.True(loader.Requests[1].Token.IsCancellationRequested);

        // Back, as large as it was, in a window of twice the scaling: no change of its size, nor of that window's scaling, says so
        using var other = new Scene(new Panel());
        other.Window.SetRenderScaling(2);
        other.Window.Content = new Border { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, Child = img };
        Layout(other);
        Assert.Equal(size, img.Bounds.Size);
        Assert.Equal(3, loader.Requests.Count);
        Assert.Equal(600, loader.Requests[2].Size.Width);
        Assert.Equal(["willLoad", "didLoad"], events);
    }

    [AvaloniaFact]
    public void B19_A_Change_Of_Fit_That_Shows_It_Larger_Is_Decoded_Again()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.jpg", Width = 200, Height = 200, HorizontalAlignment = HorizontalAlignment.Left };
        using var scene = new Scene(new Panel { Children = { img } });
        Layout(scene);

        // A wide picture contained: by its width, 200 × 50
        loader.Finish(0, new PixelSize(4000, 1000), new PixelSize(200, 50));
        Layout(scene);
        Assert.Single(loader.Requests);

        // Covering the same box, it's shown at the height's scale, four times larger
        img.GetVisualDescendants().OfType<ImgNativeImage>().Single().Stretch = Stretch.UniformToFill;
        Layout(scene);
        Assert.Equal(new ImgDecodeSize(200, 200, Stretch.UniformToFill), loader.Requests[1].Size);
    }

    [AvaloniaFact]
    public void B19_The_Scale_It_Was_Decoded_At_Is_The_Side_It_Was_Decoded_To()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.jpg" };
        var box = new Border { Width = 200, HorizontalAlignment = HorizontalAlignment.Left, Child = img };
        using var scene = new Scene(box);
        Layout(scene);

        // A strip of 3000 × 20 decoded to a width of 200: its height, 1.33, is cut to 1, a smaller scale than the width's
        loader.Finish(0, new PixelSize(3000, 20), new PixelSize(200, 1));
        Layout(scene);
        box.Width = 240;
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    [AvaloniaFact]
    public void B19_A_Picture_Decoded_Whole_Is_Never_Decoded_Again()
    {
        using var loader = new FakeLoader();
        var img = new AvonicImg { Src = "a.jpg" };
        var box = new Border { Width = 200, HorizontalAlignment = HorizontalAlignment.Left, Child = img };
        using var scene = new Scene(box);
        Layout(scene);
        loader.Finish(0, 300, 200);
        Layout(scene);

        box.Width = 380;
        Layout(scene);
        Assert.Single(loader.Requests);
    }

    // ── Freed when the page leaves ───────────────────────────────────────────────────────────

    private static string Jpeg(int width, int height)
    {
        var path = Path.Combine(Path.GetTempPath(), $"avonic-img-{Guid.NewGuid():N}.jpg");
        File.WriteAllBytes(path, AvonicImgLoaderTests.Encoded(SKEncodedImageFormat.Jpeg, width, height));
        return path;
    }

    /// <summary>
    /// Avalonia.Skia 12.1.4's bitmap behind a <see cref="Bitmap"/>, whose <c>SKImage</c>, in its <c>_image</c>, holds the pixels:
    /// its handle is zero once it's freed. Read by reflection, so check it on an upgrade, as <see cref="ManualRenderTimer"/>.
    /// </summary>
    private static object PlatformBitmap(Bitmap bitmap)
    {
        var reference = typeof(Bitmap).GetProperty("PlatformImpl", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(bitmap)!;
        return reference.GetType().GetProperty("Item")!.GetValue(reference)!;
    }

    private static bool Freed(object platformBitmap) =>
        platformBitmap.GetType().GetField("_image", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(platformBitmap) is SKImage image
            ? image.Handle == IntPtr.Zero
            : throw new InvalidOperationException("Avalonia.Skia's bitmap has no SKImage _image: see PlatformBitmap");

    /// <summary>
    /// A page of 8 avatars and 8 thumbnails loaded through the real loader, decoded to size and drawn, then taken away, in a method
    /// of its own so that no local holds it.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (List<WeakReference> Weak, List<object> Native) ShowAndLeave(Scene scene, Panel host, string path)
    {
        var images = new List<AvonicImg>();
        var page = new WrapPanel();
        for (var i = 0; i < 16; i++)
        {
            var img = new AvonicImg { Src = path };
            images.Add(img);
            page.Children.Add(i < 8 ? new AvonicAvatar { Content = img } : new AvonicThumbnail { Content = img });
        }

        host.Children.Add(page);
        var until = DateTime.UtcNow.AddSeconds(20);
        while (images.Any(img => img.Picture is null) && DateTime.UtcNow < until)
        {
            Dispatcher.UIThread.RunJobs();
            scene.Window.UpdateLayout();
            Thread.Sleep(5);
        }

        // Decoded to size, 85 × 64 for an avatar of a picture of 1200 × 900, and drawn
        Assert.All(images, img => Assert.Equal(img.Parent is AvonicAvatar ? new PixelSize(85, 64) : new PixelSize(64, 48), img.Picture!.Bitmap.PixelSize));
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();

        var weak = images.SelectMany(img => new WeakReference[] { new(img), new(img.Picture), new(img.Picture!.Bitmap) }).ToList();
        var native = images.Select(img => PlatformBitmap(img.Picture!.Bitmap)).ToList();
        Assert.DoesNotContain(native, Freed);
        host.Children.Clear();
        return (weak, native);
    }

    [AvaloniaFact]
    public void B19_A_Pages_Pictures_Are_Collected_And_Freed_After_It_Leaves() => InstalledTheme.Run(_ =>
    {
        var path = Jpeg(1200, 900);
        try
        {
            var host = new Panel();
            using var scene = new Scene(host);
            var (weak, native) = ShowAndLeave(scene, host, path);

            // Each round of the check draws a frame, which lets the compositor go of what it drew: the pixels are then freed with
            // the bitmap, which nothing of the control's keeps
            Assert.All(weak, reference => Assert.True(Leaks.Collected(reference)));
            Assert.All(native, bitmap => Assert.True(Freed(bitmap)));
        }
        finally
        {
            File.Delete(path);
        }
    });
}
