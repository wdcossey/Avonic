using Avalonia;
using Avalonia.Markup.Xaml;

namespace MyApp;

public partial class App : Application
{
    /// <summary>Whether the app's start-up code ran, such as reading what the user saved.</summary>
    public static bool Started { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is null)
        {
            base.OnFrameworkInitializationCompleted();
            return;
        }

        Started = true;
        base.OnFrameworkInitializationCompleted();
    }
}
