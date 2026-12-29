using Avalonia;
using Avalonia.Headless;
using Avonic.Components;

[assembly: AvaloniaTestApplication(typeof(MyApp.Tests.TestApp))]

namespace MyApp.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp()
    {
        AvonicConfig.Animated = false;
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
