using Avalonia.Headless;
using Avalonia.Threading;

namespace Avonic.Components.Tests;

/// <summary>
/// The leak checks' shared shape (#343): a control made, used and let go of in a method of its own, so that no local of the test
/// holds it, then collected here until a <see cref="WeakReference"/> to it is dead.
/// </summary>
internal static class Leaks
{
    /// <summary>
    /// Collects until <paramref name="weak"/>'s object is gone, for up to 10 s, which only a failure waits out. Each round is a
    /// fresh turn of the dispatcher and a frame first, so that what's only queued or drawn lets go: Mono, Android's runtime, scans
    /// stacks conservatively, so a collection on the stack that did the work can see the object alive (swarm-brief, #258).
    /// </summary>
    public static bool Collected(WeakReference weak)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            Dispatcher.UIThread.Post(() => { });
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            if (!weak.IsAlive)
            {
                return true;
            }

            if (DateTime.UtcNow > until)
            {
                return false;
            }

            Thread.Sleep(20);
        }
    }
}
