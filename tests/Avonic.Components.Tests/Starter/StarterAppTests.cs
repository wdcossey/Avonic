using Avalonia.Headless.XUnit;

namespace Avonic.Components.Tests.Starter;

public class StarterAppTests
{
    /// <summary>
    /// An app started with no lifetime, as headless tests start it, stops before its start-up code, which would read and save the
    /// user's own data. The theme service it makes there puts its colours in the app's resources, so none there is none made.
    /// </summary>
    [AvaloniaFact]
    public void Without_a_lifetime_the_start_up_code_does_not_run()
    {
        var app = new Avonic.Starter.App();

        app.OnFrameworkInitializationCompleted();

        Assert.Null(app.ApplicationLifetime);
        Assert.Empty(app.Resources.MergedDictionaries);
    }
}
