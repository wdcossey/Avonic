#if AVONIC_PERF
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Avonic.Components;
using Avonic.Components.Controls;
using SkiaSharp;

namespace Avonic.Sample.Diagnostics.Pixel;

/// <summary>
/// #346: a page of 20 <see cref="AvonicAvatar"/>s and 20 <see cref="AvonicThumbnail"/>s, each with an <see cref="AvonicImg"/> of a
/// 4000 x 3000 JPEG made at start in the app's cache folder and loaded by <c>file:</c> path, so no picture is committed. Memory is
/// read once every picture has loaded, managed here and native by the script (<c>dumpsys meminfo</c>, at each <c>meminfo-mark</c>
/// line: the app waits <see cref="MarkWait"/> for it). With <c>AVONIC_IMG_DECODE_TO_SIZE=1</c>, the prototype: each picture decoded
/// at its arranged size times the render scaling, by <see cref="Bitmap.DecodeToWidth"/> or <see cref="Bitmap.DecodeToHeight"/>,
/// the larger of the two by <c>object-fit</c> (cover takes the larger scale, contain the smaller), through the control's internal
/// <c>Loader</c> hook, so the library is unchanged.
/// </summary>
public static class ImgProbe
{
    private const int Width = 4000;
    private const int Height = 3000;
    private const int Files = 4;
    private static int Each => PerfSwitches.ImgCount;
    private const int Rounds = 2;

    /// <summary>How long the app waits at a <c>meminfo-mark</c>, for the script's <c>dumpsys meminfo</c>.</summary>
    public static readonly TimeSpan MarkWait = TimeSpan.FromSeconds(4);

    private static readonly TimeSpan LoadLimit = TimeSpan.FromSeconds(120);

    // Android's bionic: mallopt(M_PURGE_ALL, 0) returns the allocator's cached free blocks to the system (API 34+), to tell what
    // the app still holds from what scudo keeps (#346's "left" puzzle).
    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "mallopt")]
    private static extern int Mallopt(int param, int value);
    private const int MPurgeAll = -104;

    /// <summary>The control whose load is starting: its <c>IonImgWillLoad</c> is raised just before it calls the loader, on the UI thread.</summary>
    private static AvonicImg? s_starting;


    public static async Task Run(Action<Control> show, Action<string> write, Func<string?>? foreground)
    {
        var folder = Path.Combine(PerfSwitches.CacheDir ?? Path.GetTempPath(), "avonic-perf-img");
        var made = Stopwatch.GetTimestamp();
        var paths = await Task.Run(() => MakeJpegs(folder));
        write(string.Create(CultureInfo.InvariantCulture,
            $"img: {Files} pictures of {Width}x{Height} in {folder}, {new FileInfo(paths[0]).Length / 1024} KB each, ready in {Stopwatch.GetElapsedTime(made).TotalMilliseconds:0} ms"));

        // The library's own decode to size (#346, PR #376), on by default there: the switch picks it, so off is the whole decode.
        AvonicConfig.ImgDecodeToSize = PerfSwitches.DecodeToSize;

        for (var round = 1; round <= Rounds; round++)
        {
            show(new Panel());
            await Memory($"img: round {round}, before", write);

            var loads = new Dictionary<AvonicImg, (long Start, long End, bool Failed)>();
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var page = Page(paths);
            page.AddHandler(AvonicImg.IonImgWillLoadEvent, (_, e) =>
            {
                if (e.Source is AvonicImg img)
                {
                    s_starting = img;
                    loads[img] = (Stopwatch.GetTimestamp(), 0, false);
                }
            });
            void Ended(RoutedEventArgs e, bool failed)
            {
                if (e.Source is AvonicImg img && loads.TryGetValue(img, out var load))
                {
                    loads[img] = (load.Start, Stopwatch.GetTimestamp(), failed);
                    if (loads.Count == Each * 2 && loads.Values.All(l => l.End != 0))
                    {
                        done.TrySetResult();
                    }
                }
            }

            page.AddHandler(AvonicImg.IonImgDidLoadEvent, (_, e) => Ended(e, false));
            page.AddHandler(AvonicImg.IonErrorEvent, (_, e) => Ended(e, true));
            var shown = Stopwatch.GetTimestamp();
            show(page);
            var finished = await Task.WhenAny(done.Task, Task.Delay(LoadLimit)) == done.Task;

            var times = loads.Values.Where(l => l.End != 0).Select(l => Stopwatch.GetElapsedTime(l.Start, l.End).TotalMilliseconds).ToList();
            var all = loads.Values.Where(l => l.End != 0).Select(l => l.End).DefaultIfEmpty(Stopwatch.GetTimestamp()).Max();
            write(string.Create(CultureInfo.InvariantCulture,
                $"img: round {round}, {(finished ? "every picture loaded" : $"NOT ALL LOADED in {LoadLimit.TotalSeconds:0} s")}: {loads.Values.Count(l => l.End != 0 && !l.Failed)} loaded, {loads.Values.Count(l => l.Failed)} failed, {loads.Count} started of {Each * 2}, all within {Stopwatch.GetElapsedTime(shown, all).TotalMilliseconds:0} ms of the page, each from its start to its did-load median {PerfProbe.Median(times):0} ms, min {(times.Count > 0 ? times.Min() : 0):0}, max {(times.Count > 0 ? times.Max() : 0):0} ms, decode-to-size {(PerfSwitches.DecodeToSize ? "on (library)" : "off")}"));

            // Drawn at least once, so the pictures are on the GPU as a user would see them.
            await Task.Delay(1000);
            await Memory($"img: round {round}, loaded", write);
            if (PerfProbe.NotInFront($"img: round {round}", foreground) is { } warning)
            {
                write(warning);
            }

            show(new Panel());
            page = null;
            s_starting = null;
            loads.Clear();
            await Task.Delay(500);
            await Memory($"img: round {round}, left", write);
            if (OperatingSystem.IsAndroid())
            {
                var purged = Mallopt(MPurgeAll, 0);
                write($"img: round {round}, mallopt(M_PURGE_ALL) returned {purged}");
                await Memory($"img: round {round}, left, purged", write);
            }
        }
    }

    /// <summary>Managed memory after a full collection, the collector's view, and native; then the mark for the script's meminfo.</summary>
    private static async Task Memory(string label, Action<string> write)
    {
        PerfProbe.Collect();

        // Mono, the runtime on Android, has no GC.GetGCMemoryInfo: it throws PlatformNotSupportedException there.
        string heap;
        try
        {
            var info = GC.GetGCMemoryInfo(GCKind.Any);
            heap = $"gc heap {PerfProbe.Mb(info.HeapSizeBytes)}, committed {PerfProbe.Mb(info.TotalCommittedBytes)}";
        }
        catch (PlatformNotSupportedException)
        {
            heap = "gc heap n/a, committed n/a";
        }

        write(string.Create(CultureInfo.InvariantCulture,
            $"{label}: managed {PerfProbe.Mb(GC.GetTotalMemory(true))}, {heap}, {PerfProbe.NativeLabel} {PerfProbe.Mb(PerfProbe.NativeBytes())}"));
        write($"meminfo-mark {label}");
        await Task.Delay(MarkWait);
    }

    private static Control Page(IReadOnlyList<string> paths)
    {
        var panel = new WrapPanel { Margin = new Thickness(8) };
        for (var i = 0; i < Each; i++)
        {
            panel.Children.Add(new AvonicAvatar { Margin = new Thickness(4), Content = new AvonicImg { Src = Uri(paths[i % paths.Count]), Alt = $"avatar {i}" } });
        }

        for (var i = 0; i < Each; i++)
        {
            panel.Children.Add(new AvonicThumbnail { Margin = new Thickness(4), Content = new AvonicImg { Src = Uri(paths[i % paths.Count]), Alt = $"thumbnail {i}" } });
        }

        return new ScrollViewer { Content = panel };
    }

    private static string Uri(string path) => new Uri(path).AbsoluteUri;

    /// <summary>The JPEGs, made once and kept in the cache folder: a gradient with noise, so that they compress as photos do.</summary>
    private static List<string> MakeJpegs(string folder)
    {
        Directory.CreateDirectory(folder);
        var paths = new List<string>();
        for (var n = 0; n < Files; n++)
        {
            var path = Path.Combine(folder, $"photo-{n}-{Width}x{Height}-v2.jpg");
            paths.Add(path);
            if (File.Exists(path) && new FileInfo(path).Length > 0)
            {
                continue;
            }

            using var bitmap = new SKBitmap(Width, Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
            using (var canvas = new SKCanvas(bitmap))
            using (var paint = new SKPaint())
            {
                paint.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(Width, Height),
                    [new SKColor((byte)(40 * n), 120, 200), new SKColor(250, (byte)(60 * n), 80)], SKShaderTileMode.Clamp);
                canvas.DrawRect(0, 0, Width, Height, paint);
                paint.Shader = SKShader.CreatePerlinNoiseFractalNoise(0.01f, 0.01f, 3, n);
                paint.BlendMode = SKBlendMode.Overlay;
                canvas.DrawRect(0, 0, Width, Height, paint);

                // Fine grain, so that a file is about 1.5 MB, nearer a photo's than a smooth gradient's 0.5.
                paint.Shader = SKShader.CreatePerlinNoiseTurbulence(0.6f, 0.6f, 1, n + 7);
                paint.BlendMode = SKBlendMode.SoftLight;
                canvas.DrawRect(0, 0, Width, Height, paint);
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 85);
            var temp = path + ".part";
            using (var file = File.Create(temp))
            {
                data.SaveTo(file);
            }

            File.Move(temp, path, overwrite: true);
        }

        return paths;
    }
}
#endif
