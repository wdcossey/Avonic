using System.Runtime.ExceptionServices;
using Avalonia.Logging;

namespace Avonic.Components.Tests;

/// <summary>
/// The tests' log until a test puts its own in place: an exception that a control logs and carries on from, as
/// <c>ReportException</c> logs one from an app's handler, a gesture's callback or a frame's, is thrown on again. Otherwise a
/// failing assertion in a test's own handler, or a bug of Avonic's in a frame, would be logged where nobody reads it, and the test
/// would pass (#387). A test of a handler that throws catches the log (<c>ErrorLog</c>, <c>ErrorSink</c>).
/// </summary>
/// <remarks>A task's fault, logged by <c>ReportException.LogFault</c>, is in a continuation nobody awaits, so it's still lost.</remarks>
internal sealed class UncaughtErrors : ILogSink
{
    /// <summary>In place of no log at all: a log that's there already is some test's.</summary>
    public static void Install() => Logger.Sink ??= new UncaughtErrors();

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Error && area == LogArea.Control;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area) && propertyValues.OfType<Exception>().FirstOrDefault() is { } exception)
        {
            ExceptionDispatchInfo.Throw(exception);
        }
    }

    /// <summary>
    /// A failing assertion among the properties of a message a test's own log has caught, thrown on: the log is there for the
    /// exception the test throws on purpose, not for its assertions.
    /// </summary>
    public static void ThrowAssertion(object?[] propertyValues)
    {
        if (propertyValues.OfType<Exception>().FirstOrDefault(e => e is Xunit.Sdk.IAssertionException) is { } exception)
        {
            ExceptionDispatchInfo.Throw(exception);
        }
    }
}
