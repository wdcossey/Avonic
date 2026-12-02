using Avalonia;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Threading;
using Avonic.Starter.Services;

namespace Avonic.Components.Tests.Starter;

/// <summary>
/// The application as the starter's <c>App</c> has it, around a test: <c>SimpleTheme</c>, Avonic's theme, the starter's own styles
/// and its <see cref="ThemeService"/>. Afterwards it puts back what the service changed: the requested variant, the dark palette and
/// the colour keys in the application's resources, and Avonic's global config.
/// </summary>
internal static class StarterStage
{
    public static void Run(Action<ThemeService> test)
    {
        var app = Application.Current!;
        var requested = app.RequestedThemeVariant;
        var keys = app.Resources.Keys.ToHashSet();
        var merged = app.Resources.MergedDictionaries.ToList();
        var animated = AvonicConfig.Animated;
        var ripple = AvonicConfig.RippleEffect;
        var simple = new Avalonia.Themes.Simple.SimpleTheme();
        var styles = new StyleInclude(new Uri("avares://Avonic.Starter/")) { Source = new Uri("avares://Avonic.Starter/Styles.axaml") };
        app.Styles.Insert(0, simple);
        var theme = new ThemeService(app);
        try
        {
            // The app's own styles after Avonic's theme, as App.axaml has them.
            InstalledTheme.Run(_ =>
            {
                app.Styles.Add(styles);
                test(theme);
            });
        }
        finally
        {
            theme.Dispose();
            app.Styles.Remove(styles);
            app.Styles.Remove(simple);
            app.RequestedThemeVariant = requested;
            foreach (var key in app.Resources.Keys.Where(k => !keys.Contains(k)).ToList())
            {
                app.Resources.Remove(key);
            }

            foreach (var dictionary in app.Resources.MergedDictionaries.Except(merged).ToList())
            {
                app.Resources.MergedDictionaries.Remove(dictionary);
            }

            AvonicConfig.Animated = animated;
            AvonicConfig.RippleEffect = ripple;
            Dispatcher.UIThread.RunJobs();
        }
    }

    public static bool DarkPaletteMerged =>
        Application.Current!.Resources.MergedDictionaries.OfType<ResourceInclude>()
            .Any(r => r.Source?.ToString() == "avares://Avonic.Themes/Tokens/Palettes/Dark.axaml");

    public static ThemeVariant Requested => Application.Current!.RequestedThemeVariant ?? ThemeVariant.Default;
}
