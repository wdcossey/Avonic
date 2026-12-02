using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace Avonic.Starter.Android;

/// <summary>
/// The app's only activity. It declares the configuration changes that would otherwise recreate it, so that rotating, a change of
/// display size, dark mode or a keyboard keeps the view it's showing.
/// </summary>
[Activity(
    Label = "Avonic Starter",
    Theme = "@style/Avonic.Starter.Theme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout
                           | ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode | ConfigChanges.Density
                           | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
public class MainActivity : AvaloniaMainActivity;
