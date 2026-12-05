using Avalonia;
using Avonic.Fonts;

namespace Avonic.Starter.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>Also what Avalonia's previewer calls, so keep its name.</summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithRoboto()
            .LogToTrace();
}
