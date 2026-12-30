# Avonic

A faithful recreation of [Ionic Framework](https://ionicframework.com/)'s components for
[AvaloniaUI](https://avaloniaui.net/): mobile and tablet first, desktop supported. Behaviour, API and events follow Ionic 9's
implementation; the look is Ionic's Material Design (`md`) mode, with every Ionic CSS variable as an `Avonic.*` resource key.

> **Prerelease.** The 0.0.x alphas are the first packages: every in-scope component of Ionic 9 is done, but the API can still
> change between versions. Known gaps are in the [open issues](https://github.com/wdcossey/Avonic/issues).

## Packages

| Package | Contents |
|---|---|
| `Avonic` | Everything: the one most apps want |
| `Avonic.Components` | Controls only, no visual opinion: bring your own theme |
| `Avonic.Themes` | The md-mode theme and its resource keys |
| `Avonic.Fonts.Roboto` | Opt-in: [Roboto](#roboto), md's font |
| `Avonic.Templates` | `dotnet new` templates (from the first release after 0.0.1-alpha) |

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and offered for a limited time.

## Getting started

**A new app,** once `Avonic.Templates` is listed on [nuget.org](https://www.nuget.org/packages/Avonic.Templates):

```sh
dotnet new install "Avonic.Templates@*-*"   # the newest, prereleases too
dotnet new avonic-app -n MyApp             # tabs, a task list and settings, for desktop and Android
dotnet run --project MyApp/MyApp.Desktop
```

`avonic-blank` has one page and the settings. `--android false` leaves out the Android head, `--roboto false` the font, and `--app-id`
sets the Android id. In the app's shared project, `dotnet new avonic-page -n Profile` adds a page and its view model.

**An app you have:**

In an Avalonia app, add Avonic, and a base theme for Avalonia's own controls, which Avonic doesn't style. `Avalonia.Themes.Simple`
is the one Avonic is developed with; give it the version of the app's other Avalonia packages:

```sh
dotnet add package Avonic --prerelease
dotnet add package Avalonia.Themes.Simple --version <version>
```

In `App.axaml`, the base theme, in place of the `<FluentTheme />` Avalonia's template puts there, then Avonic's:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:av="https://github.com/wdcossey/Avonic"
             RequestedThemeVariant="Light" ...>
    <Application.Styles>
        <SimpleTheme />
        <av:AvonicTheme />
    </Application.Styles>
</Application>
```

`https://github.com/wdcossey/Avonic` is the one XAML namespace for the theme, the controls and what a style of your own uses. The
.NET namespaces work too (`using:Avonic.Components.Controls`), and are what C# uses. An `AvonicApp`, Ionic's `ion-app`, goes around the whole view, once in each
window:

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:av="https://github.com/wdcossey/Avonic" ...>
    <av:AvonicApp>
        <DockPanel>
            <av:AvonicHeader DockPanel.Dock="Top">
                <av:AvonicToolbar>
                    <av:AvonicTitle Content="Settings" />
                </av:AvonicToolbar>
            </av:AvonicHeader>
            <av:AvonicContent>
                <av:AvonicList>
                    <av:AvonicItem>
                        <av:AvonicLabel Content="Notifications" />
                        <av:AvonicItem.EndContent>
                            <av:AvonicToggle Checked="True" />
                        </av:AvonicItem.EndContent>
                    </av:AvonicItem>
                </av:AvonicList>
            </av:AvonicContent>
        </DockPanel>
    </av:AvonicApp>
</UserControl>
```

- **Without an [`AvonicApp`](https://github.com/wdcossey/Avonic/blob/main/docs/components/ion-app/README.md)** the controls work,
  but a phone's keyboard can cover the focused field, and plain text, in a page or an overlay, has the base theme's size, not 16.
- **Android's Back** closes an overlay or a menu, or goes back a page in an `AvonicNav`. With nothing to close it does nothing, as
  in Ionic. For it to leave the app then, set `AvonicConfig.HandleUnclaimedBack = false` (in `Avonic.Components`) as the app starts.
- **Dark:** merge Ionic's dark palette, `avares://Avonic.Themes/Tokens/Palettes/Dark.axaml`, into the app's `Resources`, and set
  `RequestedThemeVariant` to `Dark` for Avalonia's own controls. The palette doesn't follow the variant by itself.
- **Roboto,** md's font, is a package of its own, except on Android, which has it: see [Roboto](#roboto) below.
- **Typography:** Ionic's `typography.css` is opt-in, as in Ionic: `avares://Avonic.Themes/Css/Typography.axaml`, in the app's
  `Resources`.
- **`FluentTheme`** as the base theme isn't tested by the project. Tried once, headless: a page of common controls, an alert, a
  modal, a toast and a select drew the same as with `SimpleTheme`.
- **`Avonic.Components` alone,** with a theme of your own: add `<av:AvonicComponentsStyles />` to the app's
  styles before it, for the controls' plain templates. `AvonicTheme` adds it itself.

The [starter app](https://github.com/wdcossey/Avonic/tree/main/samples/Avonic.Starter) is a whole app to copy, for desktop and
Android: tabs, pages, saving, and light, dark or the system's theme.

**Testing your app:** [a test project to copy](https://github.com/wdcossey/Avonic/blob/main/docs/testing-your-app.md), which clicks,
types and waits for overlays with no screen, on your machine or in CI.

**Trimming:** the packages are trimmable. Where an app hands Avonic a type it reads by reflection, an app that trims fully
(`TrimMode=full`, NativeAOT) keeps what's read, as the trimmer can't see it:

- a page given to `AvonicNav` or `AvonicTab` as a `Type`: keep its constructor,
  `[DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor, typeof(MyPage))]` on code that runs, or give
  the nav a control or a `Func<Control>`;
- `CompareWith` as a property name on `AvonicSelect` or `AvonicRadioGroup`: keep the property,
  `[DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(MyValue))]`, or compare with a function.

Each control's docs, with what differs from Ionic and why, are on
[GitHub](https://github.com/wdcossey/Avonic#status); the sample app shows every one.

## Roboto

The theme asks for `Roboto, Helvetica Neue, sans-serif`, as Ionic's md mode does, and doesn't ship Roboto, as Ionic doesn't.
On Android, Roboto is the system font. Elsewhere, unless it's installed, text falls back to the system's font, so an app that
wants md's look installs `Avonic.Fonts.Roboto`, which `Avonic` doesn't bring:

```sh
dotnet add package Avonic.Fonts.Roboto --prerelease
```

and calls `WithRoboto()` where it builds its `AppBuilder` (`Program.cs` on a desktop):

```csharp
using Avonic.Fonts;

AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .WithRoboto();
```

It holds Roboto 3.015 (static, unhinted) at 400, 500 and 700, the weights md uses, under the SIL Open Font License 1.1.
`WithRoboto()` maps the name `Roboto` to those files, so the theme finds them unchanged, and makes them the default family, as
Ionic sets its font on `<html>`. A mapping is applied before the system's fonts are asked, so these files win over an installed
Roboto. `WithRoboto()` replaces any `FontManagerOptions` the app set before.

To bring your own fonts instead, embed them (`<AvaloniaResource Include="Assets/Fonts/**" />`) and map the name `Roboto` to them
with `FontManagerOptions.FontFamilyMappings` and `ConfigureFonts`, or set `Avonic.FontFamily` to another family in the app's
`Resources`.

## Licence and attribution

Apache-2.0. Avonic recreates the API, behaviour and Material Design visuals of **Ionic Framework** (© Ionic, Inc., MIT). It is an
independent implementation for AvaloniaUI and is not affiliated with or endorsed by Ionic, Inc. or the AvaloniaUI team. The
bundled artwork is **Ionicons** (MIT); its notice ships in the `Avonic.Components` package at `licenses/ionicons/LICENSE`, and
Ionic Framework's, for what Avonic ports from it and the docs it carries from Ionic's, in `Avonic.Components` and `Avonic.Themes`
at `licenses/ionic-framework/LICENSE`. Roboto, in `Avonic.Fonts.Roboto`, is under the SIL Open Font License 1.1, its notice in
that package at `licenses/roboto/OFL.txt`.

The code of an app or a page made with `Avonic.Templates` is yours, to license as you like, with no notice of Avonic's to keep. The
packages the app uses keep their own licences.
