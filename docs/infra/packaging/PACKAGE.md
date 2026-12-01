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
- **Font:** the theme asks for `Roboto, Helvetica Neue, sans-serif`, as Ionic's md mode does, and doesn't ship Roboto, as Ionic
  doesn't. Without it installed or embedded by the app, text falls back to the system's font.

Each control's docs, with what differs from Ionic and why, are on
[GitHub](https://github.com/wdcossey/Avonic#status); the sample app shows every one.

## Licence and attribution

Apache-2.0. Avonic recreates the API, behaviour and Material Design visuals of **Ionic Framework** (© Ionic, Inc., MIT). It is an
independent implementation for AvaloniaUI and is not affiliated with or endorsed by Ionic, Inc. or the AvaloniaUI team. The
bundled artwork is **Ionicons** (MIT); its notice ships in the `Avonic.Components` package at `licenses/ionicons/LICENSE`.
