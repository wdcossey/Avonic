# Avonic Starter

An [Avalonia](https://avaloniaui.net/) app made with [Avonic](https://github.com/wdcossey/Avonic), Ionic's components for Avalonia.

## Running it

```sh
dotnet run --project Avonic.Starter.Desktop
```

The window is phone-sized and can be resized.
<!--#if (android) -->

The Android head needs the android workload (`dotnet workload install android`), an Android SDK and a JDK. It builds an APK to
install with `adb install`, in `Avonic.Starter.Android/bin/Release/net10.0-android/`:

```sh
dotnet build Avonic.Starter.Android -c Release
```

The solution, `Avonic.Starter.slnx`, holds this head too, so without the workload build the desktop head's folder, not the solution.
<!--#endif -->

## What's where

| Path | What it is |
|---|---|
| `Avonic.Starter/App.axaml(.cs)` | The themes, and the view models, made once for every window or activity |
| `Avonic.Starter/Styles.axaml` | Your own styles: restyle Avonic's controls here |
| `Avonic.Starter/MainWindow.axaml` | The desktop's window |
<!--#if (app) -->
| `Avonic.Starter/Views/` | `MainView`, the tabs, and one page per screen; `TaskActions`, the overlays made in code |
| `Avonic.Starter/ViewModels/` | One per page, with a small `ObservableObject` and `RelayCommand` |
| `Avonic.Starter/Models/` | `AppSettings` and `TodoItem`, as they're saved |
<!--#endif -->
<!--#if (!app) -->
| `Avonic.Starter/Views/` | `MainView`, an `AvonicNav` around the pages; `HomePage`, the settings and About |
| `Avonic.Starter/ViewModels/` | The settings', and a small `ObservableObject` and `RelayCommand` for your own |
| `Avonic.Starter/Models/` | `AppSettings`, as it's saved |
<!--#endif -->
| `Avonic.Starter/Services/` | `JsonStore`, saving; `ThemeService`, light, dark and the primary colour; `AccentPalette`, the colours to choose from |
| `Avonic.Starter.Desktop/` | `Program.cs`, the desktop's entry point |
<!--#if (android) -->
| `Avonic.Starter.Android/` | The activity and the application class |
<!--#endif -->

What it saves goes in `Avonic.Starter` under the user's local application data, as JSON (`Services/JsonStore.cs`).

## Adding a page

In the `Avonic.Starter` folder, where the project is:

```sh
dotnet new avonic-page -n Profile
```

makes `Views/ProfilePage.axaml` and `ViewModels/ProfileViewModel.cs`. Push it on an `AvonicNav`, and its back button comes back:

```csharp
nav.Push(new ProfilePage { DataContext = new ProfileViewModel() });
```

From a page's own code, the nav is `this.FindAncestorOfType<AvonicNav>()`.

## Making it yours

- **Version:** `<Version>` in `Avonic.Starter.csproj`, which About shows.
<!--#if (android) -->
- **Android:** the app's id is `AVONIC_APP_ID`, `ApplicationId` in `Avonic.Starter.Android.csproj`. Change it before you publish, as a
  store never lets you change it after. `ApplicationVersion` goes up with each release.
<!--#endif -->
- **A fixed brand colour:** set `Avonic.Color.Primary` in `App.axaml`'s resources; the comment there shows how.
- **Every control's docs:** [Avonic's components](https://github.com/wdcossey/Avonic#status).
- **Tests:** [a test project to copy](https://github.com/wdcossey/Avonic/blob/main/docs/testing-your-app.md), which clicks, types and
  waits for overlays with no screen.

## Licence

This app's code is yours, to license as you like: the files the template made need neither Avonic's licence nor a notice of it. The
packages the app uses keep their own licences.

## Credits

What the app is made of, which its About page credits too:

- Avonic, Apache-2.0
- Avalonia, MIT
- Ionicons, MIT
<!--#if (roboto) -->
- Roboto, SIL Open Font License 1.1
<!--#endif -->

Avonic recreates the API, behaviour and Material Design look of Ionic Framework (© Ionic, Inc., MIT), and isn't affiliated with or
endorsed by Ionic, Inc. or the AvaloniaUI team.
