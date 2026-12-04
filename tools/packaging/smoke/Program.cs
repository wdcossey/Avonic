using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Smoke;

/// <summary>
/// Installs nothing itself: tools/packaging/pack.cs restores this app from the packed packages only, then runs it. Each check
/// is something a package can lose without its own build noticing: the theme's templates and keys, the icons' embedded
/// artwork, and the files an app merges by URI.
/// </summary>
public static class Program
{
    private static readonly List<string> Failures = [];

    public static int Main()
    {
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

        var view = new MainView();
        var window = new Window { Width = 400, Height = 300, Content = view };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        using var frame = window.CaptureRenderedFrame()
            ?? throw new InvalidOperationException("No frame was rendered.");

        var item = view.FindControl<AvonicItem>("Item")!;
        var toggle = view.FindControl<AvonicToggle>("Toggle")!;
        var icon = view.FindControl<AvonicIcon>("Icon")!;

        // AvonicTheme merges Avonic.Components' functional templates too, which have the item's parts: the item's check is
        // that the theme loaded. PART_Focus is only in the md toggle's template, in Avonic.Themes.
        Check("the item's template is applied",
            item.GetVisualDescendants().OfType<Control>().Any(c => c.Name == "PART_Inner"));
        Check("the toggle's md template (Avonic.Themes) is applied",
            toggle.GetVisualDescendants().OfType<Control>().Any(c => c.Name == "PART_Focus"));
        Check("the theme's colour keys resolve",
            Application.Current!.TryGetResource("Avonic.Color.Primary", null, out var primary) && primary is Avalonia.Media.Color);
        Check("the item has a size", item.Bounds is { Width: > 0, Height: > 0 });
        Check("the checked toggle draws in the primary colour", HasInk(frame, toggle, window, primaryBlue: true));
        Check("the icon draws (ionicons, embedded)", HasInk(frame, icon, window, primaryBlue: false));

        foreach (var uri in new[]
                 {
                     "avares://Avonic.Themes/Tokens/Palettes/Dark.axaml",
                     "avares://Avonic.Themes/Css/Typography.axaml",
                 })
        {
            try
            {
                var include = new ResourceInclude((Uri?)null) { Source = new Uri(uri) };
                Check($"{uri} loads", include.Loaded.Count > 0);
            }
            catch (Exception e)
            {
                Check($"{uri} loads ({e.GetType().Name}: {e.Message})", false);
            }
        }

        Console.WriteLine(Failures.Count == 0 ? "smoke: all checks passed" : $"smoke: {Failures.Count} failed");
        return Failures.Count == 0 ? 0 : 1;
    }

    private static void Check(string what, bool ok)
    {
        Console.WriteLine($"  {(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) Failures.Add(what);
    }

    /// <summary>
    /// Whether any pixel inside the control's box differs from the white page behind it; with <paramref name="primaryBlue"/>,
    /// whether one is md's primary, #0054E9, by its hue: blue well over red and green, which a grey unchecked track isn't.
    /// </summary>
    private static bool HasInk(WriteableBitmap frame, Control control, Window window, bool primaryBlue)
    {
        if (control.TransformToVisual(window) is not { } transform) return false;
        var box = new Rect(control.Bounds.Size).TransformToAABB(transform);
        using var buffer = frame.Lock();
        var bgra = buffer.Format == PixelFormat.Bgra8888;
        if (!bgra && buffer.Format != PixelFormat.Rgba8888)
            throw new NotSupportedException($"The frame is {buffer.Format}, which this check doesn't read.");
        var pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        System.Runtime.InteropServices.Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);
        var scale = buffer.Size.Width / window.Bounds.Width;
        for (var y = (int)(box.Top * scale); y < Math.Min(buffer.Size.Height, (int)(box.Bottom * scale)); y++)
        for (var x = (int)(box.Left * scale); x < Math.Min(buffer.Size.Width, (int)(box.Right * scale)); x++)
        {
            var i = y * buffer.RowBytes + x * 4;
            int r = pixels[bgra ? i + 2 : i], g = pixels[i + 1], b = pixels[bgra ? i : i + 2];
            if (primaryBlue ? b - r > 120 && b - g > 80 : r < 200 || g < 200 || b < 200) return true;
        }
        return false;
    }
}
