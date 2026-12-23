using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Avonic.Starter.Android;

/// <summary>Builds the app, as the desktop head's <c>Program</c> does, but without <c>WithRoboto()</c>: Roboto is Android's own font.</summary>
[Application]
public class StarterApplication(nint javaReference, JniHandleOwnership transfer) : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).LogToTrace();
}
