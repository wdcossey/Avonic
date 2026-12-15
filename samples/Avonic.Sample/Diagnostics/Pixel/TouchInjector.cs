#if AVONIC_PERF
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Raw;

namespace Avonic.Sample.Diagnostics.Pixel;

/// <summary>
/// A finger, by code: raw touch events handed to the top level's platform input, where the platform's own go, so that Avalonia's
/// touch device, the gesture and the control see what a finger gives them. Avalonia's own internals: the constructors of
/// <see cref="TouchDevice"/> and <see cref="RawTouchEventArgs"/>, and <c>ITopLevelImpl.Input</c>, are its private API, left out of
/// its reference assemblies, and the top level's input root is internal: reached by <see cref="UnsafeAccessorAttribute"/> and, for
/// the interface's property, reflection. For the perf build's probes only; an upgrade of Avalonia may break it, and the probe then
/// says so rather than measure nothing.
/// </summary>
public sealed class TouchInjector : IDisposable
{
    private static long s_nextId = 9_000;

    private readonly TopLevel _top;
    private readonly TouchDevice _device = NewTouchDevice();
    private readonly long _id = Interlocked.Increment(ref s_nextId);

    public TouchInjector(TopLevel top) => _top = top;

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_InputRoot")]
    private static extern IInputRoot InputRoot(TopLevel top);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern TouchDevice NewTouchDevice();

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern RawTouchEventArgs NewTouch(IInputDevice device, ulong timestamp, IInputRoot root, RawPointerEventType type, Point position, RawInputModifiers modifiers, long rawPointerId);

    private static readonly System.Reflection.PropertyInfo? s_input = typeof(Avalonia.Platform.ITopLevelImpl).GetProperty("Input");

    private static ulong Now() => (ulong)(Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency);

    public void Down(Point at) => Send(RawPointerEventType.TouchBegin, at);

    public void Move(Point at) => Send(RawPointerEventType.TouchUpdate, at);

    public void Up(Point at) => Send(RawPointerEventType.TouchEnd, at);

    private void Send(RawPointerEventType type, Point at)
    {
        var input = s_input?.GetValue(_top.PlatformImpl) as Action<RawInputEventArgs>
            ?? throw new InvalidOperationException("the top level has no platform input");
        input(NewTouch(_device, Now(), InputRoot(_top), type, at, RawInputModifiers.None, _id));
    }

    public void Dispose() => ((IDisposable)_device).Dispose();
}
#endif
