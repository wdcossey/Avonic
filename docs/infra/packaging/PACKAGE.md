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

Targets .NET 8, 9, 10 and 11, and Avalonia 12. .NET 8 and 9 are out of support, and offered for a limited time.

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
