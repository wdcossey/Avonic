# Avonic

[![build & tests](https://img.shields.io/github/actions/workflow/status/wdcossey/Avonic/ci.yml?branch=main&label=build%20%26%20tests&logo=github)](https://github.com/wdcossey/Avonic/actions/workflows/ci.yml)
[![tests](https://img.shields.io/badge/tests-5%2C900%2B-2EA44F)](https://github.com/wdcossey/Avonic/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Avonic?label=NuGet&logo=nuget)](https://www.nuget.org/packages/Avonic)
[![downloads](https://img.shields.io/nuget/dt/Avonic?label=downloads&logo=nuget)](https://www.nuget.org/packages/Avonic)
[![.NET 8 | 9 | 10 | 11](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Avalonia 12](https://img.shields.io/badge/Avalonia-12-8B44AC?logo=avaloniaui)](https://avaloniaui.net/)
[![Ionic 9 (md)](https://img.shields.io/badge/Ionic-9%20(md)-3880FF?logo=ionic&logoColor=white)](https://ionicframework.com/)
[![license](https://img.shields.io/github/license/wdcossey/Avonic)](LICENSE)

A faithful recreation of [Ionic Framework](https://ionicframework.com/)'s components for
[AvaloniaUI](https://avaloniaui.net/) — mobile and tablet first, desktop supported.

<table>
  <tr>
    <td><img src="docs/preview/showcase-inbox-light.png" width="190" alt="An inbox: a searchbar, messages with avatars, notes and badges, one swiped open" /></td>
    <td><img src="docs/preview/showcase-discover-dark.png" width="190" alt="A feed of cards with pictures, chips and a fab, in dark" /></td>
    <td><img src="docs/preview/showcase-profile-light.png" width="190" alt="A form: a segment, inputs, a datetime button, a textarea, radios, a checkbox and a button" /></td>
    <td><img src="docs/preview/showcase-settings-dark.png" width="190" alt="Settings: toggles, a range, a select, notes and a progress bar, in dark" /></td>
  </tr>
</table>

Built only from Avonic controls, rendered by Avalonia, in light and Ionic's dark palette. More in **[PREVIEW.md](PREVIEW.md)**:
every screen in both, and a page for each control.

**Starting an app?** [`samples/Avonic.Starter`](samples/Avonic.Starter/README.md) is a small one to copy: three tabs, a task
list and a settings page with light, dark or the system's theme and a choice of primary colour, in plain MVVM, on desktop and
Android.

<table>
  <tr>
    <td><img src="docs/preview/starter-home-light.png" width="150" alt="The starter's home: a welcome card and the tasks' progress" /></td>
    <td><img src="docs/preview/starter-colour-dark.png" width="150" alt="The starter's tasks in dark, with purple as the primary colour" /></td>
    <td><img src="docs/preview/starter-settings-light.png" width="150" alt="The starter's settings: the theme, colour swatches and toggles" /></td>
  </tr>
</table>

> **Status: in development, with a first alpha on NuGet.** Every in-scope component of Ionic 9 is done: 90 elements. The router family
> is out of scope, as an Avalonia app routes with its own. Each component's state is in [Status](#status) below; what comes next is
> in [`docs/ROADMAP.md`](docs/ROADMAP.md). v1 was reviewed and discarded; see [`docs/LESSONS_LEARNED.md`](docs/LESSONS_LEARNED.md).

## What "faithful" means here

- **Behaviour** is recreated from Ionic's implementation — gestures, state, events, methods.
- **API** mirrors Ionic's: every prop, event, method and slot from `@ionic/docs` is present or has
  a written reason it isn't (`node tools/ionic-api.js <ion-tag>` generates the checklist).
- **Visuals** recreate Ionic's Material Design (`md`) mode as one skin. Every Ionic CSS variable is
  an `Avonic.*` resource key, so you can restyle without forking templates.
  ([ADR 0001](docs/decisions/0001-single-md-skin.md))

## Status

✅ done · 🚧 in progress · 📋 planned · ❌ won't do. Done means through every step of [`docs/PROCESS.md`](docs/PROCESS.md);
each name links to that component's docs, and its known gaps are in the [open issues](https://github.com/wdcossey/Avonic/issues).

| Component | Done | In progress | Planned | Won't do |
|---|:-:|:-:|:-:|:-:|
| [`ion-ripple-effect`](docs/components/ion-ripple-effect/README.md) | ✅ |  |  |  |
| [`ion-icon`](docs/components/ion-icon/README.md) | ✅ |  |  |  |
| [`ion-label`](docs/components/ion-label/README.md) | ✅ |  |  |  |
| [`ion-note`](docs/components/ion-note/README.md) | ✅ |  |  |  |
| [`ion-text`](docs/components/ion-text/README.md) | ✅ |  |  |  |
| [`ion-badge`](docs/components/ion-badge/README.md) | ✅ |  |  |  |
| [`ion-avatar`](docs/components/ion-avatar/README.md) | ✅ |  |  |  |
| [`ion-thumbnail`](docs/components/ion-thumbnail/README.md) | ✅ |  |  |  |
| [`ion-img`](docs/components/ion-img/README.md) | ✅ |  |  |  |
| [`ion-skeleton-text`](docs/components/ion-skeleton-text/README.md) | ✅ |  |  |  |
| [`ion-spinner`](docs/components/ion-spinner/README.md) | ✅ |  |  |  |
| [`ion-progress-bar`](docs/components/ion-progress-bar/README.md) | ✅ |  |  |  |
| [`ion-chip`](docs/components/ion-chip/README.md) | ✅ |  |  |  |
| [`ion-app`](docs/components/ion-app/README.md) | ✅ |  |  |  |
| [`ion-content`](docs/components/ion-content/README.md) | ✅ |  |  |  |
| [`ion-header`](docs/components/ion-header/README.md) | ✅ |  |  |  |
| [`ion-footer`](docs/components/ion-footer/README.md) | ✅ |  |  |  |
| [`ion-toolbar`](docs/components/ion-toolbar/README.md) | ✅ |  |  |  |
| [`ion-title`](docs/components/ion-title/README.md) | ✅ |  |  |  |
| [`ion-buttons`](docs/components/ion-buttons/README.md) | ✅ |  |  |  |
| [`ion-grid`, `ion-row`, `ion-col`](docs/components/ion-grid/README.md) | ✅ |  |  |  |
| [`ion-card`, `ion-card-header`, `ion-card-title`, `ion-card-subtitle`, `ion-card-content`](docs/components/ion-card/README.md) | ✅ |  |  |  |
| [`ion-split-pane`](docs/components/ion-split-pane/README.md) | ✅ |  |  |  |
| [`ion-list`](docs/components/ion-list/README.md) | ✅ |  |  |  |
| [`ion-list-header`](docs/components/ion-list-header/README.md) | ✅ |  |  |  |
| [`ion-item`](docs/components/ion-item/README.md) | ✅ |  |  |  |
| [`ion-item-divider`](docs/components/ion-item-divider/README.md) | ✅ |  |  |  |
| [`ion-item-group`](docs/components/ion-item-group/README.md) | ✅ |  |  |  |
| [`ion-item-sliding`, `ion-item-options`, `ion-item-option`](docs/components/ion-item-sliding/README.md) | ✅ |  |  |  |
| [`ion-reorder`, `ion-reorder-group`](docs/components/ion-reorder/README.md) | ✅ |  |  |  |
| [`ion-refresher`, `ion-refresher-content`](docs/components/ion-refresher/README.md) | ✅ |  |  |  |
| [`ion-infinite-scroll`, `ion-infinite-scroll-content`](docs/components/ion-infinite-scroll/README.md) | ✅ |  |  |  |
| [`ion-accordion`, `ion-accordion-group`](docs/components/ion-accordion/README.md) | ✅ |  |  |  |
| [`ion-button`](docs/components/ion-button/README.md) | ✅ |  |  |  |
| [`ion-fab`, `ion-fab-button`, `ion-fab-list`](docs/components/ion-fab/README.md) | ✅ |  |  |  |
| [`ion-checkbox`](docs/components/ion-checkbox/README.md) | ✅ |  |  |  |
| [`ion-toggle`](docs/components/ion-toggle/README.md) | ✅ |  |  |  |
| [`ion-radio`, `ion-radio-group`](docs/components/ion-radio/README.md) | ✅ |  |  |  |
| [`ion-range`](docs/components/ion-range/README.md) | ✅ |  |  |  |
| [`ion-input`, `ion-input-password-toggle`](docs/components/ion-input/README.md) | ✅ |  |  |  |
| [`ion-textarea`](docs/components/ion-textarea/README.md) | ✅ |  |  |  |
| [`ion-searchbar`](docs/components/ion-searchbar/README.md) | ✅ |  |  |  |
| [`ion-input-otp`](docs/components/ion-input-otp/README.md) | ✅ |  |  |  |
| [`ion-select`, `ion-select-option`, `ion-select-modal`](docs/components/ion-select/README.md) | ✅ |  |  |  |
| [`ion-segment`, `ion-segment-button`, `ion-segment-view`, `ion-segment-content`](docs/components/ion-segment/README.md) | ✅ |  |  |  |
| [`ion-picker`, `ion-picker-column`, `ion-picker-column-option`](docs/components/ion-picker/README.md) | ✅ |  |  |  |
| [`ion-datetime`](docs/components/ion-datetime/README.md) | ✅ |  |  |  |
| [`ion-datetime-button`](docs/components/ion-datetime-button/README.md) | ✅ |  |  |  |
| [`ion-tabs`, `ion-tab`, `ion-tab-bar`, `ion-tab-button`](docs/components/ion-tabs/README.md) | ✅ |  |  |  |
| [`ion-breadcrumbs`, `ion-breadcrumb`](docs/components/ion-breadcrumbs/README.md) | ✅ |  |  |  |
| [`ion-menu`, `ion-menu-button`, `ion-menu-toggle`](docs/components/ion-menu/README.md) | ✅ |  |  |  |
| [`ion-nav`, `ion-nav-link`](docs/components/ion-nav/README.md) | ✅ |  |  |  |
| [`ion-back-button`](docs/components/ion-back-button/README.md) | ✅ |  |  |  |
| [`ion-backdrop`](docs/components/ion-backdrop/README.md) | ✅ |  |  |  |
| [`ion-alert`](docs/components/ion-alert/README.md) | ✅ |  |  |  |
| [`ion-action-sheet`](docs/components/ion-action-sheet/README.md) | ✅ |  |  |  |
| [`ion-modal`](docs/components/ion-modal/README.md) | ✅ |  |  |  |
| [`ion-popover`](docs/components/ion-popover/README.md) | ✅ |  |  |  |
| [`ion-toast`](docs/components/ion-toast/README.md) | ✅ |  |  |  |
| [`ion-loading`](docs/components/ion-loading/README.md) | ✅ |  |  |  |
| `ion-router`, `ion-route`, `ion-route-redirect`, `ion-router-link`, `ion-router-outlet` ([why](docs/ROADMAP.md#out-of-scope)) |  |  |  | ❌ |
| `ion-picker-legacy` (removed in Ionic 9) |  |  |  | ❌ |

| Work | Done | In progress | Planned | Won't do |
|---|:-:|:-:|:-:|:-:|
| Shared code the PRs copied ([#266](https://github.com/wdcossey/Avonic/issues/266), [#242](https://github.com/wdcossey/Avonic/issues/242)) |  |  | 📋 |  |
| A Material 3 theme ([ADR 0003](docs/decisions/0003-material-3-as-a-second-theme.md)) |  |  | 📋 |  |
| iOS and macOS heads for the sample |  |  | 📋 |  |
| The sample on desktop and Android | ✅ |  |  |  |
| NuGet packages and a first release, 0.0.1-alpha ([packaging](docs/infra/packaging/README.md)) | ✅ |  |  |  |
| Ionic's `ios` mode as a skin ([ADR 0001](docs/decisions/0001-single-md-skin.md)) |  |  |  | ❌ |

## Packages

| Package | NuGet | Contents |
|---|---|---|
| `Avonic` | [![Avonic](https://img.shields.io/nuget/vpre/Avonic?label=)](https://www.nuget.org/packages/Avonic) | Everything — the one most apps want |
| `Avonic.Components` | [![Avonic.Components](https://img.shields.io/nuget/vpre/Avonic.Components?label=)](https://www.nuget.org/packages/Avonic.Components) | Controls only, no visual opinion — bring your own theme |
| `Avonic.Themes` | [![Avonic.Themes](https://img.shields.io/nuget/vpre/Avonic.Themes?label=)](https://www.nuget.org/packages/Avonic.Themes) | The md-mode theme and resource keys |
| `Avonic.Fonts.Roboto` | [![Avonic.Fonts.Roboto](https://img.shields.io/nuget/vpre/Avonic.Fonts.Roboto?label=)](https://www.nuget.org/packages/Avonic.Fonts.Roboto) | Opt-in: Roboto, md's font, and `WithRoboto()` to map it; `Avonic` doesn't bring it |
| `Avonic.Templates` | Not yet | The `dotnet new` templates `avonic-app`, `avonic-blank` and `avonic-page`, from the next release on ([docs](tools/templates/README.md)) |

Targets .NET 8, 9, 10 and 11 (8 and 9 are out of support, and offered for a limited time), Avalonia 12. The first, 0.0.1-alpha, was pushed by hand on 2026-12-05
and has net8.0 only; the next adds net9.0 to net11.0, through the release workflow ([packaging](docs/infra/packaging/README.md)).

## Getting started

**A new app:** once `Avonic.Templates` is on nuget.org, from the next release on, `dotnet new` makes one, for desktop and Android:

```sh
dotnet new install "Avonic.Templates@*-*"
dotnet new avonic-app -n MyApp             # or avonic-blank, one page and the settings
```

Until then, copy the [starter](samples/Avonic.Starter/README.md#making-it-your-own), which `avonic-app` is made from; with 0.0.1-alpha,
its XAML needs the change that page gives.

**An app you have:** add Avonic, and a base theme for Avalonia's own controls, in the version of the app's other Avalonia packages:

```sh
dotnet add package Avonic --prerelease
dotnet add package Avalonia.Themes.Simple --version <version>
```

Then put `<SimpleTheme />`, in place of the `<FluentTheme />` Avalonia's template has, and `<av:AvonicTheme />` in the app's
styles, with `xmlns:av="https://github.com/wdcossey/Avonic"`, the one XAML namespace for everything in Avonic (0.0.1-alpha, the
only version on nuget.org so far, doesn't have it: `using:Avonic.Themes` and `using:Avonic.Components.Controls` there), and its
view in an `AvonicApp`: [Getting started](docs/infra/packaging/PACKAGE.md#getting-started), the page nuget.org shows, has the
code, with Android's Back, the dark palette and Roboto.

**A radio group, a segment, tabs or another group filled from a view model's list:**
[which ways work](docs/infra/groups-from-data/README.md).

## Building

Needs the .NET 11 SDK (`global.json`), and the .NET 10 runtime for the tests, and Node for the reference material.

```sh
npm install                   # Ionic reference material (not committed)
dotnet build Avonic.NoAndroid.slnf
dotnet test  Avonic.NoAndroid.slnf
```

`Avonic.slnx` is every project, the Android heads too, which need the android workload (`dotnet workload install android`).
`Avonic.NoAndroid.slnf` leaves them out.

## Testing your app

[`docs/testing-your-app.md`](docs/testing-your-app.md) has a test project to copy, which clicks, types and waits for overlays with no
screen, on your machine or in CI.

## Attribution

Avonic recreates the API, behaviour and Material Design visuals of **Ionic Framework**
(© Ionic, Inc., MIT licensed). It is an independent implementation for the AvaloniaUI ecosystem and
is not affiliated with or endorsed by Ionic, Inc. or the AvaloniaUI team.

Icons are [Ionicons](https://ionic.io/ionicons) (© Ionic, MIT licensed), bundled unmodified. The notice is
in [`src/Avonic.Components/Icons/LICENSE`](src/Avonic.Components/Icons/LICENSE). Ionic Framework's notice, for what Avonic ports
from it and the API docs it takes from Ionic's, is in [`licenses/ionic-framework/LICENSE`](licenses/ionic-framework/LICENSE),
and ships in the packages.

## Licence

Apache License 2.0 — see [LICENSE](LICENSE).
