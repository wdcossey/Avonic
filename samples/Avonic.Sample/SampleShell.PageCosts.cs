#if AVONIC_PERF
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Sample.Diagnostics;
using Avonic.Sample.Diagnostics.Pixel;

namespace Avonic.Sample;

/// <summary>
/// A build with <c>-p:AvonicPerf=true</c> (with <c>-c Release</c>, the build an app ships) opens every page by itself, a few rounds,
/// and writes each page's cost line, prefixed <c>AVONIC-PERF</c>, to the console: logcat's <c>DOTNET</c> tag on Android. The pages
/// are <see cref="PageCostSet"/>'s: the sample's, and perf-only pages of 1, 2 and 4 datetimes, scrolled and as a single grid, on the
/// first of each of which the month changes are timed too (<see cref="MonthChangeTiming"/>). With <c>AVONIC_PERF_ONLY</c> set (on Android, the intent extra of that
/// name, which the head copies into <see cref="PageCostsOnly"/>) only the pages it names. With <c>AVONIC_PERF_OUT</c> set, it also
/// appends the lines to that file, and with <c>AVONIC_PERF_EXIT=1</c> a desktop app closes after.
/// docs/infra/performance/README.md, "Page costs on a device".
/// </summary>
public partial class SampleShell
{
    private const int PageCostRounds = 3;

    /// <summary>Changes of month timed each round, forward and then back.</summary>
    private const int MonthChanges = 10;

    private static bool _pageCostsStarted;
    private static bool _pageCostsRunning;
    private TaskCompletionSource<string>? _pendingReport;

    // The open's counters, for DeviceProbe's figures on its line.
    private DeviceProbe.Snapshot _openBefore;
    private DeviceProbe.LayoutPasses? _openPasses;

    /// <summary>
    /// Which pages the rounds open (<see cref="PageCostSet.Select"/>): <c>AVONIC_PERF_ONLY</c>, or what an Android head sets from
    /// its intent before the shell starts. Null or empty is every page.
    /// </summary>
    public static string? PageCostsOnly { get; set; } = Environment.GetEnvironmentVariable(PageCostSet.OnlyVariable);

    /// <summary>
    /// What a head knows of its platform's state that can slow the app, logged at the start and in each round's check: on Android,
    /// whether accessibility is on and which services are, as Avalonia's accessibility bridge answers them on the UI thread.
    /// </summary>
    public static Func<string>? PageCostsPlatform { get; set; }

    /// <summary>
    /// What a head knows of whether the app is in front, which a run needs: null when it is, else what isn't (the screen off, the
    /// keyguard, the activity paused). With <see cref="PerfChecks.Cpuset"/>, each round's check says it, and warns.
    /// </summary>
    public static Func<string?>? PageCostsForeground { get; set; }

    private static ThemeFlatten.Result? _flattened;

    /// <summary>
    /// #350's flatten (<see cref="ThemeFlatten"/>), once, before the first shell looks a resource up, when <c>AVONIC_FLATTEN=1</c>
    /// (on Android the intent extra, which the head reads first). Its line follows the run's first lines.
    /// </summary>
    partial void BeforeShell()
    {
        if (PerfSwitches.Flatten && _flattened is null && Application.Current is { } app)
        {
            _flattened = ThemeFlatten.Apply(app.Styles);
        }
    }

    partial void Reported(string line)
    {
        if (_openPasses is { } passes)
        {
            _openPasses = null;
            passes.Dispose();
            line += DeviceProbe.PageExtras(_openBefore, passes.Count, TopLevel.GetTopLevel(this));
        }

        Write(line);
        _pendingReport?.TrySetResult(line);
    }

    /// <summary>
    /// A line for what took the page away from the rounds, a back request or the activity, while they run: the baseline's round 1
    /// lost its calendar in the middle of a change ("the calendar left the tree"), and nothing in the rounds says why.
    /// </summary>
    partial void PageCostsNote(string what)
    {
        if (_pageCostsRunning)
        {
            Write($"note: {what}");
        }
    }

    partial void StartPageCosts()
    {
        if (_pageCostsStarted)
        {
            return;
        }

        _pageCostsStarted = true;
        Dispatcher.UIThread.Post(() => _ = RunPageCosts(), DispatcherPriority.Background);
    }

    private async Task RunPageCosts()
    {
        Write(string.Create(CultureInfo.InvariantCulture,
            $"start: {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}, {Environment.ProcessorCount} cores, {RuntimeInformation.FrameworkDescription}"));
        var pages = PageCostSet.Select(Pages, PageCostsOnly);
        if (!string.IsNullOrWhiteSpace(PageCostsOnly))
        {
            Write($"only: {PageCostsOnly}: {string.Join(", ", pages.Select(p => p.Title))}");
        }

        if (pages.Count == 0)
        {
            Write("no page matches");
        }

        if (Platform() is { Length: > 0 } platform)
        {
            Write($"platform: {platform}");
        }

        Write(PerfSwitches.Line());
        if (_flattened is { } flattened)
        {
            Write(flattened.Line());
        }

        // Past the first frames and the start-up work.
        await Task.Delay(TimeSpan.FromSeconds(3));
        _pageCostsRunning = true;
        try
        {
            switch (PerfSwitches.Case)
            {
                case "pages":
                    await RunRounds(pages);
                    break;
                case "lookup":
                    await LookupBench.Run(BenchmarkHost, Write, PageCostsForeground);
                    break;
                case "alloc":
                    await AllocProbes.Run(ShowProbe, () => TopLevel.GetTopLevel(this), Write, PageCostsForeground);
                    break;
                case "img":
                    await ImgProbe.Run(ShowProbe, Write, PageCostsForeground);
                    break;
                default:
                    Write($"no such case: {PerfSwitches.Case} (pages, lookup, alloc, img)");
                    break;
            }
        }
        catch (Exception ex)
        {
            Write($"{PerfSwitches.Case}: failed: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            _pageCostsRunning = false;
        }

        _pendingReport = null;
        Write("done");
        if (Environment.GetEnvironmentVariable("AVONIC_PERF_EXIT") == "1"
            && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }

    /// <summary>A probe's content, shown as a page is but not timed.</summary>
    private void ShowProbe(Control content)
    {
        PageTitle.Text = PerfSwitches.Case;
        BackButton.IsVisible = true;
        Host.Content = content;
    }

    /// <summary>The rounds: each page opened and left, and the month changes on their pages.</summary>
    private async Task RunRounds(IReadOnlyList<SamplePageEntry> pages)
    {
        for (var round = 1; round <= PageCostRounds && pages.Count > 0; round++)
        {
            foreach (var (title, create) in pages)
            {
                _pendingReport = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                Control? page;
                try
                {
                    _openPasses?.Dispose();
                    _openPasses = new DeviceProbe.LayoutPasses(TopLevel.GetTopLevel(this));
                    _openBefore = DeviceProbe.Snapshot.Take();
                    BeginTiming();
                    page = create();
                    ShowPage(title, page);
                }
                catch (Exception ex)
                {
                    Write($"{title}: failed to open: {ex.GetType().Name}: {ex.Message}");
                    ShowIndex();
                    continue;
                }

                if (await Task.WhenAny(_pendingReport.Task, Task.Delay(TimeSpan.FromSeconds(30))) != _pendingReport.Task)
                {
                    Write($"{title}: no report in 30 s");
                }

                // Let it draw, then back to the list, as a user would go.
                await Task.Delay(400);
                if (PageCostSet.MonthChangeLabelOf(title) is not { } label)
                {
                    var left = new WeakReference(page);
                    page = null;
                    ShowIndex();
                    await Task.Delay(400);
                    Write(await DeviceProbe.Busy($"{title}: round {round}, after", TopLevel.GetTopLevel(this), left));
                    continue;
                }

                // The month changes, then what they may have left behind, once their page is gone: a frame loop, the page itself,
                // or no idle time.
                var before = await PerfChecks.BackgroundPostMs(TimeSpan.FromSeconds(10));
                await TimeMonthChanges(page, round, label);
                var timed = new WeakReference(page);
                page = null;
                ShowIndex();
                await Task.Delay(400);
                var after = await PerfChecks.BackgroundPostMs(TimeSpan.FromSeconds(10));
                foreach (var line in PerfChecks.Lines(label, round, MonthChangeTiming.PendingFrames, await PerfChecks.CollectedAsync(timed), before, after, Platform(), PerfChecks.Cpuset(), NotInFront()))
                {
                    Write(line);
                }

                Write(await DeviceProbe.Busy($"{label}: round {round}, after", TopLevel.GetTopLevel(this), timed));

                // Past the collections, before the next page's timing.
                await Task.Delay(400);
            }

            Write($"round {round} done");
        }
    }

    /// <summary>Ten months forward and ten back on the page's datetime, each change a line, then the round's.</summary>
    private static async Task TimeMonthChanges(Control page, int round, string label)
    {
        try
        {
            var datetime = page.GetVisualDescendants().OfType<AvonicDatetime>().First();
            var changes = await new MonthChangeTiming(datetime).Run(MonthChanges, MonthChanges, change => Write(change.Line(label, round)));
            Write(MonthChangeTiming.Summary(label, round, changes));
        }
        catch (Exception ex)
        {
            Write($"{label}: round {round}, failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static string? NotInFront()
    {
        try
        {
            return PageCostsForeground?.Invoke();
        }
        catch (Exception ex)
        {
            return $"foreground unknown: {ex.GetType().Name}";
        }
    }

    private static string? Platform()
    {
        try
        {
            return PageCostsPlatform?.Invoke();
        }
        catch (Exception ex)
        {
            return $"platform unknown: {ex.GetType().Name}";
        }
    }

    private static void Write(string line)
    {
        Console.WriteLine("AVONIC-PERF " + line);
        if (Environment.GetEnvironmentVariable("AVONIC_PERF_OUT") is { Length: > 0 } path)
        {
            File.AppendAllText(path, line + Environment.NewLine);
        }
    }
}
#endif
