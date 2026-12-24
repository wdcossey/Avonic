using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Avonic.Starter.Android;

/// <summary>Builds the app, as the desktop head's <c>Program</c> does. No font to add: Roboto is Android's own.</summary>
[Application]
public class MainApplication(nint javaReference, JniHandleOwnership transfer) : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).LogToTrace();
}
