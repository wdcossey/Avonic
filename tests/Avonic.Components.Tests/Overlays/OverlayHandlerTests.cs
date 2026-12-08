using Avonic.Components.Overlays;

namespace Avonic.Components.Tests.Overlays;

/// <summary>
/// An overlay button's handler, awaited as Ionic's <c>safeCall</c> result is (<c>callButtonHandler</c>): what a task or a value
/// task finishes with is what the overlay reads, so a <c>false</c> in any of them keeps the alert, the action sheet or the toast
/// open, and an alert spreads an object into its dismiss's data. The common forms are read without reflection, which a trimmed
/// or AOT app may not have (#349); the rest through it.
/// </summary>
public class OverlayHandlerTests
{
    public static TheoryData<string, Func<object?>, object?> Forms() => new()
    {
        { "a value", () => false, false },
        { "null", () => null, null },
        { "Task<bool>", () => Task.FromResult(false), false },
        { "ValueTask<bool>", () => new ValueTask<bool>(false), false },
        { "Task<object?>", () => Task.FromResult<object?>(false), false },
        { "ValueTask<object?>", () => new ValueTask<object?>(false), false },
        { "Task<object?> of another value", () => Task.FromResult<object?>("data"), "data" },
        { "Task<string>", () => Task.FromResult("data"), "data" },
        { "ValueTask<int>", () => new ValueTask<int>(3), 3 },
        { "Task", () => Task.CompletedTask, null },
        { "ValueTask", () => ValueTask.CompletedTask, null },
        { "a ValueTask of a Task<bool>", () => new ValueTask(Task.FromResult(false)), false },
        { "a ValueTask of a Task<string>", () => new ValueTask(Task.FromResult("data")), "data" },
        { "an async method's Task", () => Finished(), null },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public async Task What_A_Handler_Returned_Or_Its_Task_Finished_With(string form, Func<object?> handler, object? expected)
    {
        var run = OverlayHandler.Run(handler);
        Assert.True(run.IsCompletedSuccessfully, form);
        Assert.Equal(expected, await run);
    }

    [Fact]
    public async Task A_Dictionary_A_Task_Finishes_With_Is_Read_Whatever_Its_Type()
    {
        var data = new Dictionary<string, object?> { ["key"] = 1 };
        foreach (var handler in new Func<object?>[] { () => Task.FromResult(data), () => new ValueTask<Dictionary<string, object?>>(data) })
        {
            var run = OverlayHandler.Run(handler);
            Assert.True(run.IsCompletedSuccessfully);
            Assert.Same(data, await run);
        }
    }

    [Fact]
    public async Task A_Task_Not_Yet_Finished_Is_Awaited()
    {
        var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var run = OverlayHandler.Run(() => source.Task);
        Assert.False(run.IsCompleted);
        source.SetResult(false);
        Assert.Same(run, await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)));
        Assert.Equal(false, await run);
    }

    [Fact]
    public void A_Faulted_Task_Throws_Its_Exception()
    {
        var run = OverlayHandler.Run(() => Task.FromException<bool>(new InvalidOperationException("handler")));
        Assert.True(run.IsFaulted);
        Assert.IsType<InvalidOperationException>(run.Exception!.InnerException);
    }

    [Fact]
    public void What_A_Value_Task_Read_By_Reflection_Throws_Is_Thrown_As_It_Is()
    {
        var run = OverlayHandler.Run(() => new ValueTask<int>(new ThrowingSource(), 0));
        Assert.True(run.IsFaulted);
        Assert.IsType<InvalidOperationException>(run.Exception!.InnerException);
    }

    /// <summary>A value task's source that has already been read: asked anything, it throws, as a consumed one does.</summary>
    private sealed class ThrowingSource : System.Threading.Tasks.Sources.IValueTaskSource<int>
    {
        public int GetResult(short token) => throw new InvalidOperationException("consumed");

        public System.Threading.Tasks.Sources.ValueTaskSourceStatus GetStatus(short token) => throw new InvalidOperationException("consumed");

        public void OnCompleted(Action<object?> continuation, object? state, short token, System.Threading.Tasks.Sources.ValueTaskSourceOnCompletedFlags flags) =>
            throw new InvalidOperationException("consumed");
    }

    /// <summary>An async method that finishes at once: its task is a <c>Task&lt;VoidTaskResult&gt;</c>, with nothing to read.</summary>
    private static async Task Finished() => await Task.CompletedTask;
}
