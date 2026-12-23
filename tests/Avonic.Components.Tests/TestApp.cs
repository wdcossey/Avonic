using Avalonia;
using Avalonia.Headless;
using Avonic.Components;
using Avonic.Fonts;

[assembly: AvaloniaTestApplication(typeof(Avonic.Components.Tests.TestApp))]

namespace Avonic.Components.Tests;

/// <summary>
/// Headless application used by every <c>[AvaloniaFact]</c> test. Renders with Skia so tests
/// can capture real frames for the compare step; loads the Components stub templates only.
/// Frames are composed only on a forced render tick (<see cref="ManualRenderTimer"/>), and an exception a control logs, with no
/// log of the test's to catch it, fails the test (<see cref="UncaughtErrors"/>).
/// </summary>
public class TestApp : Application
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>()
            .UseSkia()
            .WithRoboto()
            .ConfigureFonts(fonts => fonts.AddFontCollection(new TallRoboto()))
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .AfterSetup(_ =>
            {
                ManualRenderTimer.Install();
                UncaughtErrors.Install();
            });

    public override void Initialize()
    {
        Styles.Add(new AvonicComponentsStyles());
    }
}
