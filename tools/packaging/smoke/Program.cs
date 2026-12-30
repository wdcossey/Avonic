using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Fonts;

namespace Smoke;

/// <summary>
/// Installs nothing itself: tools/packaging/pack.cs restores this app from the packed packages only, then runs it. Each check
/// is something a package can lose without its own build noticing: the theme's templates and keys, the icons' embedded
/// artwork, the files an app merges by URI, and Roboto's embedded files, which the opt-in Avonic.Fonts.Roboto maps. pack.cs runs
/// it once per framework the packages target, and each run checks that NuGet gave it the lib folder of its own framework; then
/// once more published with TrimMode=full, where the files loaded by URI and the reflection in <see cref="ReflectionChecks"/>
/// have to survive the trimmer.
/// </summary>
public static class Program
{
    private static readonly List<string> Failures = [];

    public static int Main()
    {
        AppBuilder.Configure<App>()
            .UseSkia()
            // As the package's readme says, for the opt-in Avonic.Fonts.Roboto.
            .WithRoboto()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

        // The app's framework, and each library's: NuGet picks the nearest lib folder, so a package missing this framework's
        // folder would give an older one, which still runs.
        var framework = AppContext.TargetFrameworkName ?? "unknown";
        Console.WriteLine($"  on {framework}, {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
        foreach (var assembly in new[] { typeof(AvonicItem).Assembly, typeof(Avonic.Themes.AvonicTheme).Assembly, typeof(Roboto).Assembly })
        {
            var built = assembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName;
            Check($"{assembly.GetName().Name} is its {framework} build (lib folder of this framework)", built == framework);
        }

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

        // The app the readme describes is in an AvonicApp, which starts Android's Back, the keyboard's events and the rest for its
        // window. Its 16 px text is the md theme's: Avonic.Components' own template for it sets none.
        var app = view.GetVisualDescendants().OfType<AvonicApp>().FirstOrDefault();
        Check("the view is in an AvonicApp, which has started for its window", app is not null && HardwareBackButton.IsStarted(window));
        Check("the AvonicApp gives a page's text its size, 16 (Avonic.Themes)", app?.FontSize == 16);

        // AvonicTheme merges Avonic.Components' functional templates too, which have the item's parts: the item's check is
        // that the theme loaded. PART_Focus is only in the md toggle's template, in Avonic.Themes.
        Check("the item's template is applied",
            item.GetVisualDescendants().OfType<Control>().Any(c => c.Name == "PART_Inner"));
        Check("the toggle's md template (Avonic.Themes) is applied",
            toggle.GetVisualDescendants().OfType<Control>().Any(c => c.Name == "PART_Focus"));
        Check("the theme's colour keys resolve",
            Application.Current!.TryGetResource("Avonic.Color.Primary", null, out var primary) && primary is Avalonia.Media.Color);
        // The dark variant's palette, and a brush of it, which a trimmed app must keep (#390).
        Check("the theme's dark variant is Ionic's dark palette",
            Application.Current!.TryGetResource("Avonic.Color.PrimaryBrush", Avalonia.Styling.ThemeVariant.Dark, out var dark) &&
            dark is ISolidColorBrush { Color: var darkPrimary } && darkPrimary == Color.Parse("#4D8DFF"));
        Check("the item has a size", item.Bounds is { Width: > 0, Height: > 0 });
        Check("the checked toggle draws in the primary colour", HasInk(frame, toggle, window, primaryBlue: true));
        Check("the icon draws (ionicons, embedded)", HasInk(frame, icon, window, primaryBlue: false));

        // Avonic.Fonts.Roboto: the theme's Avonic.FontFamily (Roboto, Helvetica Neue, sans-serif) resolves to the package's own
        // files at each weight md uses, not to an installed Roboto or a fallback, and the item's label is drawn with them.
        var family = Application.Current!.TryGetResource("Avonic.FontFamily", null, out var familyValue) ? familyValue as FontFamily : null;
        Check("the theme's font family key resolves", family is not null);
        foreach (var (weight, file) in new[] { (FontWeight.Normal, "Roboto-Regular.ttf"), (FontWeight.Medium, "Roboto-Medium.ttf"), (FontWeight.Bold, "Roboto-Bold.ttf") })
        {
            Check($"the theme's font family at {(int)weight} is the embedded {file} (Avonic.Fonts.Roboto)",
                family is not null &&
                FontManager.Current.TryGetGlyphTypeface(new Typeface(family, FontStyle.Normal, weight), out var glyphs) &&
                IsEmbedded(glyphs, file));
        }
        var label = item.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == "Notifications");
        var run = label?.TextLayout.TextLines.SelectMany(line => line.TextRuns).OfType<ShapedTextRun>().FirstOrDefault();
        Check("the item's label is drawn with the embedded Roboto-Regular.ttf", run is not null && IsEmbedded(run.GlyphRun.GlyphTypeface, "Roboto-Regular.ttf"));

        LoadByUri();
        ReflectionChecks.Run(window, Check);

        Console.WriteLine(Failures.Count == 0 ? $"smoke ({framework}): all checks passed" : $"smoke ({framework}): {Failures.Count} failed");
        return Failures.Count == 0 ? 0 : 1;
    }

    /// <summary>
    /// The files an app merges by URI, loaded as a <c>ResourceInclude</c> made in code does: through the assembly's compiled
    /// XAML loader, found by reflection, which Avonic.Themes keeps for a trimmed app (docs/infra/packaging/README.md).
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The check: Avonic.Themes keeps its compiled XAML's loader, so a trimmed app can load its files by URI.")]
    private static void LoadByUri()
    {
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
    }

    private static void Check(string what, bool ok)
    {
        Console.WriteLine($"  {(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) Failures.Add(what);
    }

    /// <summary>
    /// Whether the typeface is the file of that name Avonic.Fonts.Roboto embeds, byte for byte, with no simulated weight.
    /// </summary>
    private static bool IsEmbedded(GlyphTypeface glyphs, string file)
    {
        if (glyphs.FontSimulations != FontSimulations.None || !glyphs.PlatformTypeface.TryGetStream(out var stream)) return false;
        using (stream)
        {
            if (stream.CanSeek) stream.Position = 0;
            using var embedded = AssetLoader.Open(new Uri($"{Roboto.Source}/{file}"));
            return SHA256.HashData(stream).SequenceEqual(SHA256.HashData(embedded));
        }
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
