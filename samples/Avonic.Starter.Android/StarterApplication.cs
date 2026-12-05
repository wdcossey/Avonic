using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Avonic.Fonts;

namespace Avonic.Starter.Android;

/// <summary>Builds the app, as the desktop head's <c>Program</c> does. Roboto is Android's own font, but the mapping costs nothing.</summary>
[Application]
public class StarterApplication(nint javaReference, JniHandleOwnership transfer) : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).WithRoboto().LogToTrace();
}
