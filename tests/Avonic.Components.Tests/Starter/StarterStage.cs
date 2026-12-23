using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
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

    /// <summary>Whether the starter shows Ionic's dark palette, in the variant it's in: its step 50, which only that palette sets to this.</summary>
    public static bool DarkPaletteOn => Application.Current!.FindResource(Application.Current!.ActualThemeVariant, "Avonic.BackgroundColorStep50") is Color { R: 0x1E };

    /// <summary>How many times <paramref name="act"/> changes the application's resources: each goes through the whole UI.</summary>
    public static int ResourceChanges(Action act)
    {
        var changes = 0;
        void Count(object? sender, ResourcesChangedEventArgs e) => changes++;
        Application.Current!.ResourcesChanged += Count;
        try
        {
            act();
            return changes;
        }
        finally
        {
            Application.Current.ResourcesChanged -= Count;
        }
    }

    public static ThemeVariant Requested => Application.Current!.RequestedThemeVariant ?? ThemeVariant.Default;
}
