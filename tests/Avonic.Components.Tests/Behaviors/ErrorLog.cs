using Avalonia.Logging;
using Avonic.Components.Tests.Controls;

namespace Avonic.Components.Tests.Behaviors;

/// <summary>
/// Avalonia's log, caught while it's in use, for tests of an app's handler that throws (#360): <c>ReportException</c> logs the
/// exception, and the control carries on.
/// </summary>
internal sealed class ErrorLog : IDisposable
{
    private readonly ILogSink? _previous = Logger.Sink;
    private readonly AvonicNavTests.ErrorSink _sink = new();

    public ErrorLog() => Logger.Sink = _sink;

    /// <summary>How many times a handler's exception was reported, as <c>ReportException.Raise</c> logs it.</summary>
    public int HandlerThrew => _sink.Messages.Count(message => message.StartsWith("A handler of {Event} threw", StringComparison.Ordinal));

    /// <summary>How many times an exception out of a frame's callback was reported, as <c>AvonicConfig.RequestFrame</c> logs it.</summary>
    public int FrameThrew => _sink.Messages.Count(message => message.StartsWith("A frame's callback threw", StringComparison.Ordinal));

    /// <summary>How many times an exception out of a gesture's <paramref name="callback"/> was reported, as <c>Gesture</c> logs it.</summary>
    public int GestureThrew(string callback) =>
        _sink.Messages.Count(message => message.StartsWith($"The gesture's {callback} threw", StringComparison.Ordinal));

    /// <summary>How many times a message with this template, or one that starts with it, was logged.</summary>
    public int Logged(string template) => _sink.Messages.Count(message => message.StartsWith(template, StringComparison.Ordinal));

    public void Dispose() => Logger.Sink = _previous;
}
