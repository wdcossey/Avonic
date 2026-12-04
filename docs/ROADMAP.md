# Roadmap

Ionic 9.0.11 has **94** components (`node tools/ionic-api.js --list`). Avonic v2 targets **89** of them,
all but the five of the router family under "Out of scope" (picker legacy, listed there too, Ionic 9 removed); with
`ion-icon`, from ionicons and not in `core.json`, that is the 90 elements the README counts. This file is the map; the issues
are the work. `CLAUDE.md` lists only what *exists*.

Process per issue: `docs/PROCESS.md` §0. Start an issue only when its blockers are merged.

## Done

Every priority tier, P0 to P4, is done (rolled up on 2026-11-22): each tier's issues are closed, and every in-scope component
is a row in `CLAUDE.md`'s Components table. Each component's plan, comparison and docs are under `docs/components/<ion-tag>/`,
from the first two signed off ([`ion-ripple-effect`](components/ion-ripple-effect/COMPARISON.md),
[`ion-icon`](components/ion-icon/COMPARISON.md)) on. For the latest, see the `Status:` line in each `README.md` under
`docs/components/` and `docs/infra/`.

The shared infrastructure the components stand on, each with its docs:

- [#1](https://github.com/wdcossey/Avonic/issues/1) [auto-discovery](infra/auto-discovery/README.md) of templates, tokens and sample pages ([plan](infra/auto-discovery/PLAN.md))
- [#2](https://github.com/wdcossey/Avonic/issues/2) [colour system](infra/color-system/README.md): Ionic's palette, global `--ion-*` tokens, the `color` prop ([plan](infra/color-system/PLAN.md))
- [#4](https://github.com/wdcossey/Avonic/issues/4) [gesture utility](infra/gesture/README.md): `createGesture`, the gesture controller
- [#5](https://github.com/wdcossey/Avonic/issues/5), [#114](https://github.com/wdcossey/Avonic/issues/114) [overlay system](infra/overlays/README.md), `createAnimation` and `ion-backdrop`; overlays under Android's `MainViewFactory`
- [#66](https://github.com/wdcossey/Avonic/issues/66) [an Android project](infra/android/README.md) for the sample, run on a Pixel 8
- [#70](https://github.com/wdcossey/Avonic/issues/70) [opt-in typography](infra/typography/README.md), Ionic's `typography.css`
- [#100](https://github.com/wdcossey/Avonic/issues/100) [Roboto on both sides](infra/roboto/README.md), for the tests, the tools and the sample
- [#139](https://github.com/wdcossey/Avonic/issues/139) [`box-shadow`](infra/box-shadow/README.md) on Avalonia's `BoxShadow`, its blur converted
- [#188](https://github.com/wdcossey/Avonic/issues/188), [#190](https://github.com/wdcossey/Avonic/issues/190) [Ionic's base](infra/ionic-base/README.md), moved from 8.8.1 to 8.8.19, then to 9.0.11
- [#191](https://github.com/wdcossey/Avonic/issues/191) a component Ionic drops for a browser feature is kept ([ADR 0004](decisions/0004-keep-what-the-browser-does.md))
- [#196](https://github.com/wdcossey/Avonic/issues/196) screenshots for the README and [`PREVIEW.md`](../PREVIEW.md)
- [#248](https://github.com/wdcossey/Avonic/issues/248) [performance](infra/performance/README.md): a style budget, page costs in a Debug build and on a device
- [accessibility](infra/accessibility/README.md) in Avalonia, and Ionic's ARIA in Avonic
- [a real-window driver](../tools/real-window/README.md)

## Follow-ups

The rest is in open issues: shared code the PRs proposed ([#242](https://github.com/wdcossey/Avonic/issues/242), and [#266](https://github.com/wdcossey/Avonic/issues/266) for
the last tier), the datetime's performance ([#260](https://github.com/wdcossey/Avonic/issues/260)), and each control's known gaps.

- **`ion-datetime`'s single grid: the fade and the swipe settable in `AvonicConfig`** (#248, [#258](https://github.com/wdcossey/Avonic/pull/258)).
  `DatetimeCalendarRendering.SingleGrid`'s fade is md's fade through, 90 ms out and 210 ms in, and its swipe changes the month past
  50 px or a flick of 20 px at 0.3 px/ms, all constants in `AvonicDatetime.SingleGrid.cs`. Make the two durations and the swipe's
  distance (and the flick's) static properties of `AvonicConfig`, read when a change starts, with today's values as their defaults.

## After the tiers

**A Material 3 theme** (`Avonic.Themes.Material3`), as a second theme over the same components. It was on hold until P3 and P4
were done, which they are now (2026-11-22); no work has started, not even its spike of Content, Card and Button, and it starts
after the shared-code clean-up ([#266](https://github.com/wdcossey/Avonic/issues/266)), as the maintainer decided on 2026-11-22. What was measured, the nine decisions and
the controls with no Material 3 counterpart are in [ADR 0003](decisions/0003-material-3-as-a-second-theme.md).

**NuGet packages with a first release**: packed and checked by `tools/packaging/pack.cs` since 2026-12-01; 0.0.1-alpha is pushed
by hand, then each version through the release workflow (`.github/workflows/release.yml`, approved by the owner), on to 0.1.0-beta
and a 1.0.0-rc; Roboto is documented for apps to embed, and a package of it comes later
([packaging](infra/packaging/README.md#not-yet)).

**iOS and macOS heads** for the sample, beside the desktop and Android ones. Not started, and no date.

## Out of scope

`ion-router`, `ion-route`, `ion-route-redirect`, `ion-router-link`, `ion-router-outlet`, `ion-picker-legacy`.
Reason: the router family is bound to the browser's history (`window.history`, `window.location`), and Ionic uses it only in
plain web-component apps, leaving routing to Angular's, React's and Vue's own routers; an Avalonia app routes with its own
(ReactiveUI, Prism, or none). Without the router, `ion-router-outlet` is one page swapped in, which `ion-nav` covers. Picker
legacy is a legacy component, and Ionic 9 removed it. `Href`, which only a router follows, is declared only where it makes a link a link: the
breadcrumb.
(`ion-nav` and `ion-nav-link` were here too, as web routing. They aren't: `nav.js` never reads the browser's location or
history, and is a stack of pages with a transition. They're in scope since 2026-11-11, as
[#130](https://github.com/wdcossey/Avonic/issues/130).)
(`ion-split-pane`, `ion-menu-button`, `ion-menu-toggle` and `ion-datetime-button` were here too, as desktop-shell or
router-era concerns. They aren't: a split pane is what a tablet in landscape wants, the menu button and toggle only need the
menu controller, and the datetime button is the compact way to show a datetime on a phone. They're in scope since
2026-11-08, as [#44](https://github.com/wdcossey/Avonic/issues/44), [#78](https://github.com/wdcossey/Avonic/issues/78) and
[#79](https://github.com/wdcossey/Avonic/issues/79).)
(`ion-app` was here, and it's in scope now as [#65](https://github.com/wdcossey/Avonic/issues/65), for hardware back, keyboard assist and status tap. See [ADR 0002](decisions/0002-decisions-from-the-first-swarm.md).)
(`ion-back-button`, #47, pops the closest `ion-nav`, so it waited on [#130](https://github.com/wdcossey/Avonic/issues/130); both are done.)
