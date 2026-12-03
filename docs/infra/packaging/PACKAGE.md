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

Targets .NET 8 and Avalonia 12.

```sh
dotnet add package Avonic --prerelease
```

## Getting started

Add the theme after a base theme for Avalonia's own controls, which Avonic doesn't style:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:themes="using:Avonic.Themes" ...>
    <Application.Styles>
        <SimpleTheme />
        <themes:AvonicTheme />
    </Application.Styles>
</Application>
```

The controls are in `Avonic.Components.Controls`:

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:c="using:Avonic.Components.Controls" ...>
    <c:AvonicList>
        <c:AvonicItem>
            <c:AvonicLabel Content="Notifications" />
            <c:AvonicItem.EndContent>
                <c:AvonicToggle Checked="True" />
            </c:AvonicItem.EndContent>
        </c:AvonicItem>
    </c:AvonicList>
</UserControl>
```

- **Dark:** merge Ionic's dark palette, `avares://Avonic.Themes/Tokens/Palettes/Dark.axaml`, into the app's `Resources`.
- **Typography:** Ionic's `typography.css` is opt-in, as in Ionic: `avares://Avonic.Themes/Css/Typography.axaml`, in the app's
  `Resources`.

Each control's docs, with what differs from Ionic and why, are on
[GitHub](https://github.com/wdcossey/Avonic#status); the sample app shows every one.

## Roboto

The theme asks for `Roboto, Helvetica Neue, sans-serif`, as Ionic's md mode does, and doesn't ship Roboto, as Ionic doesn't.
On Android, Roboto is the system font. Elsewhere, unless it's installed, text falls back to the system's font, so an app that
wants md's look embeds it:

1. Get the static Roboto files: Avalonia can't load the variable font Google Fonts serves. They are in
   [`Roboto_v3.015.zip`](https://github.com/googlefonts/roboto-3-classic/releases/tag/v3.015), under `unhinted/static/`: Regular,
   Medium and Bold, the three weights md uses. Roboto is under the SIL Open Font License 1.1.
2. Embed them in the app: `<AvaloniaResource Include="Assets/Fonts/Roboto/*.ttf" />`.
3. Map the name `Roboto` to them where the app builds its `AppBuilder` (`Program.cs` on a desktop), so the theme finds them
   unchanged:

```csharp
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

var roboto = new Uri("fonts:MyApp.Roboto", UriKind.Absolute);
AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .With(new FontManagerOptions
    {
        // Ionic sets the font on <html>, so text outside Avonic's controls is Roboto too.
        DefaultFamilyName = roboto + "#Roboto",
        FontFamilyMappings = new Dictionary<string, FontFamily> { ["Roboto"] = new(roboto + "#Roboto") },
    })
    .ConfigureFonts(fonts => fonts.AddFontCollection(
        new EmbeddedFontCollection(roboto, new Uri("avares://MyApp/Assets/Fonts/Roboto", UriKind.Absolute))));
```

Replace `MyApp` with the app's assembly name. A mapping is applied before the system's fonts are asked, so these files win
over an installed Roboto. `FontManagerOptions` replaces any the app set before. A later version may offer Roboto as a package
of its own.

## Licence and attribution

Apache-2.0. Avonic recreates the API, behaviour and Material Design visuals of **Ionic Framework** (© Ionic, Inc., MIT). It is an
independent implementation for AvaloniaUI and is not affiliated with or endorsed by Ionic, Inc. or the AvaloniaUI team. The
bundled artwork is **Ionicons** (MIT); its notice ships in the `Avonic.Components` package at `licenses/ionicons/LICENSE`, and
Ionic Framework's, for what Avonic ports from it and the docs it carries from Ionic's, in `Avonic.Components` and `Avonic.Themes`
at `licenses/ionic-framework/LICENSE`.
