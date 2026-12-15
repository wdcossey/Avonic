#if AVONIC_PERF
using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;

namespace Avonic.Sample.Diagnostics.Pixel;

/// <summary>
/// The switches of the Pixel session of 2026-12 (#350, #351, #346), each read once at start: from the environment on desktop, from
/// the intent's extras of the same names on Android (<c>MainActivity</c> copies them in before the shell starts). Only a
/// <c>-p:AvonicPerf=true</c> build has them. <c>tools/perf/pixel-session.mjs</c> runs every case.
/// </summary>
public static class PerfSwitches
{
    /// <summary>Which case the run is: <c>pages</c> (the page costs, the default), <c>lookup</c> (#350), <c>alloc</c> (#351), <c>img</c> (#346).</summary>
    public const string CaseVariable = "AVONIC_PERF_CASE";

    /// <summary><c>1</c>: decode each <c>AvonicImg</c>'s picture at the size it's shown at (#346's prototype).</summary>
    public const string DecodeToSizeVariable = "AVONIC_IMG_DECODE_TO_SIZE";

    /// <summary>How many avatars, and as many thumbnails, the #346 page has: 20 unless set (a desktop run with less memory to spare).</summary>
    public const string ImgCountVariable = "AVONIC_IMG_COUNT";

    public static string Case { get; set; } = Environment.GetEnvironmentVariable(CaseVariable) is { Length: > 0 } c ? c : "pages";

    public static bool Flatten { get; set; } = Environment.GetEnvironmentVariable(ThemeFlatten.Variable) == "1";

    public static bool DecodeToSize { get; set; } = Environment.GetEnvironmentVariable(DecodeToSizeVariable) == "1";

    public static int ImgCount { get; set; } = int.TryParse(Environment.GetEnvironmentVariable(ImgCountVariable), out var n) && n > 0 ? n : 20;

    /// <summary>
    /// What a head knows of the process's native memory: on Android the native heap's allocated bytes
    /// (<c>Debug.NativeHeapAllocatedSize</c>); elsewhere null, and the process's private bytes stand in.
    /// </summary>
    public static Func<long>? NativeHeap { get; set; }

    /// <summary>Where the app may write files it makes: on Android the app's cache folder. Elsewhere the temp folder.</summary>
    public static string? CacheDir { get; set; }

    public static string Line() =>
        $"switches: case {Case}, flatten {(Flatten ? "on" : "off")}, decode-to-size {(DecodeToSize ? "on" : "off")}, img count {ImgCount}";
}

/// <summary>What the probes share: their counters, frames, and the check that the app was in front.</summary>
public static class PerfProbe
{
    /// <summary>The counters at one moment, on the UI thread.</summary>
    public readonly record struct Counters(long Timestamp, long ThreadBytes, long TotalBytes, int Gen0, int Gen1, int Gen2, TimeSpan Pause, long Native)
    {
        public static Counters Take() => new(
            Stopwatch.GetTimestamp(),
            GC.GetAllocatedBytesForCurrentThread(),
            // Precise: on Mono the imprecise count lags, and read below the UI thread's own.
            GC.GetTotalAllocatedBytes(true),
            GC.CollectionCount(0),
            GC.CollectionCount(1),
            GC.CollectionCount(2),
            GC.GetTotalPauseDuration(),
            NativeBytes());

        /// <summary><c>ui thread 1.23 MB, total 1.40 MB, gc 1/0/0, gc pause 0.0 ms, native +0.12 MB</c> since <paramref name="since"/>.</summary>
        public string Since(Counters since) => string.Create(CultureInfo.InvariantCulture,
            $"ui thread {Mb(ThreadBytes - since.ThreadBytes)}, total {Mb(TotalBytes - since.TotalBytes)}, gc {Gen0 - since.Gen0}/{Gen1 - since.Gen1}/{Gen2 - since.Gen2}, gc pause {(Pause - since.Pause).TotalMilliseconds:0.0} ms, {NativeLabel} {SignedMb(Native - since.Native)}");
    }

    /// <summary>What <see cref="Counters.Native"/> is: <c>native heap</c> on Android, <c>private</c> elsewhere.</summary>
    public static string NativeLabel => PerfSwitches.NativeHeap is null ? "private" : "native heap";

    public static long NativeBytes()
    {
        try
        {
            if (PerfSwitches.NativeHeap is { } heap)
            {
                return heap();
            }

            using var process = Process.GetCurrentProcess();
            return process.PrivateMemorySize64;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    public static string Mb(long bytes) => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1048576.0:0.00} MB");

    public static string SignedMb(long bytes) => string.Create(CultureInfo.InvariantCulture, $"{(bytes >= 0 ? "+" : "")}{bytes / 1048576.0:0.00} MB");

    /// <summary>A full, blocking collection, finalizers run, and another, so that a window starts clean.</summary>
    public static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>
    /// The app's state as the page costs' round check reads it: a warning line, in the same words, when the app wasn't in front (the
    /// screen off, the keyguard, the activity paused, or a cpuset other than <c>/top-app</c>); null when it was.
    /// </summary>
    public static string? NotInFront(string label, Func<string?>? foreground)
    {
        var cpuset = PerfChecks.Cpuset();
        string? notInFront;
        try
        {
            notInFront = foreground?.Invoke();
        }
        catch (Exception ex)
        {
            notInFront = $"foreground unknown: {ex.GetType().Name}";
        }

        return (cpuset is not null && cpuset != "/top-app") || notInFront is not null
            ? $"{label}, warning: the app wasn't in front ({string.Join(", ", new[] { cpuset is null ? null : "cpuset " + cpuset, notInFront }.OfType<string>())}): Android gives it the little cores, and every time is slower; keep the screen on (docs/infra/performance/README.md)"
            : null;
    }

    /// <summary>
    /// The top level's frames from <see cref="Start"/> until <see cref="Stop"/>: each one asks for the next, as an animation does, so
    /// a frame the UI thread was too busy to give shows as a long gap. Its delegate is made once, so the watch allocates only its list.
    /// </summary>
    public sealed class FrameWatch
    {
        private readonly TopLevel? _top;
        private readonly List<long> _frames = new(4096);
        private readonly Action<TimeSpan> _onFrame;
        private bool _running;

        public FrameWatch(TopLevel? top)
        {
            _top = top;
            _onFrame = OnFrame;
        }

        public FrameWatch Start()
        {
            _frames.Clear();
            _running = true;
            _top?.RequestAnimationFrame(_onFrame);
            return this;
        }

        /// <summary>
        /// Waits for the next frame, or a second at most: with no frames (no surface, the display off) a probe goes on, slowly,
        /// rather than wait for ever, and its frame count shows it.
        /// </summary>
        public static Task Next(TopLevel? top)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            if (top is null)
            {
                done.SetResult();
                return done.Task;
            }

            top.RequestAnimationFrame(_ => done.TrySetResult());
            return Task.WhenAny(done.Task, Task.Delay(1000));
        }

        private void OnFrame(TimeSpan _)
        {
            if (!_running)
            {
                return;
            }

            _frames.Add(Stopwatch.GetTimestamp());
            _top!.RequestAnimationFrame(_onFrame);
        }

        /// <summary><c>frames 600, gap median 16.7 ms, longest 20.1 ms, 2 over 16.7 ms, 0 over 33 ms</c>.</summary>
        public string Stop()
        {
            _running = false;
            if (_frames.Count < 2)
            {
                return $"frames {_frames.Count}";
            }

            var gaps = new List<double>(_frames.Count);
            for (var i = 1; i < _frames.Count; i++)
            {
                gaps.Add(Stopwatch.GetElapsedTime(_frames[i - 1], _frames[i]).TotalMilliseconds);
            }

            return string.Create(CultureInfo.InvariantCulture,
                $"frames {_frames.Count}, gap median {MonthChangeTiming.Median(gaps):0.0} ms, longest {gaps.Max():0.0} ms, {gaps.Count(g => g > 16.7)} over 16.7 ms, {gaps.Count(g => g > 33)} over 33 ms");
        }
    }

    public static double Median(IReadOnlyList<double> values) => values.Count == 0 ? double.NaN : MonthChangeTiming.Median([.. values]);
}
#endif
