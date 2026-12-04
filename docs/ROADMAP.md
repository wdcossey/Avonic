# Roadmap

Ionic 9.0.11 has **94** components (`node tools/ionic-api.js --list`). Avonic v2 targets **89** of them,
all but the five of the router family under "Out of scope" (picker legacy, listed there too, Ionic 9 removed); with
`ion-icon`, from ionicons and not in `core.json`, that is the 90 elements the README counts. They are in the issues listed by tier (families that can only be built and compared together
share one issue), plus the shared infrastructure they stand on. This file is the map; the issues are the work.
`CLAUDE.md` lists only what *exists*.

Process per issue: `docs/PROCESS.md` §0. Start an issue only when its blockers are merged.

## Priority tiers

Every tier is done (rolled up on 2026-11-22): each issue below is closed, and every in-scope component has a row in
`CLAUDE.md`'s table and in Done below. What's left is in the open issues, the follow-ups below, and after the tiers.

| Tier | Meaning | Issues | Status |
|---|---|---|---|
| **P0** | Foundation — sequential, must land before any parallel work | [#1](https://github.com/wdcossey/Avonic/issues/1) swarm-safe repo · [#2](https://github.com/wdcossey/Avonic/issues/2) colour system · [#3](https://github.com/wdcossey/Avonic/issues/3) ion-icon | **done** |
| **P1** | Foundations the rest sits on — parallel once P0 is merged | [#4](https://github.com/wdcossey/Avonic/issues/4) gesture utility · [#5](https://github.com/wdcossey/Avonic/issues/5) overlay system + backdrop · [#6](https://github.com/wdcossey/Avonic/issues/6) item · [#7](https://github.com/wdcossey/Avonic/issues/7) label · [#8](https://github.com/wdcossey/Avonic/issues/8) note + text · [#9](https://github.com/wdcossey/Avonic/issues/9) list family · [#10](https://github.com/wdcossey/Avonic/issues/10) button · [#11](https://github.com/wdcossey/Avonic/issues/11) content · [#12](https://github.com/wdcossey/Avonic/issues/12) toolbar family · [#13](https://github.com/wdcossey/Avonic/issues/13) card family · [#14](https://github.com/wdcossey/Avonic/issues/14) grid family · [#15](https://github.com/wdcossey/Avonic/issues/15) spinner · [#16](https://github.com/wdcossey/Avonic/issues/16) badge/avatar/thumbnail · [#17](https://github.com/wdcossey/Avonic/issues/17) img + skeleton-text · [#18](https://github.com/wdcossey/Avonic/issues/18) progress-bar · [#19](https://github.com/wdcossey/Avonic/issues/19) chip · [#71](https://github.com/wdcossey/Avonic/issues/71) item's layout · [#72](https://github.com/wdcossey/Avonic/issues/72) item's press handling, `Command` and the rest | **done** |
| **P2** | Form controls and composites — parallel once their blockers are merged | [#20](https://github.com/wdcossey/Avonic/issues/20) checkbox · [#21](https://github.com/wdcossey/Avonic/issues/21) toggle · [#22](https://github.com/wdcossey/Avonic/issues/22) radio · [#23](https://github.com/wdcossey/Avonic/issues/23) range · [#24](https://github.com/wdcossey/Avonic/issues/24) input (+ password toggle) · [#25](https://github.com/wdcossey/Avonic/issues/25) textarea · [#26](https://github.com/wdcossey/Avonic/issues/26) searchbar · [#27](https://github.com/wdcossey/Avonic/issues/27) input-otp · [#28](https://github.com/wdcossey/Avonic/issues/28) segment family · [#29](https://github.com/wdcossey/Avonic/issues/29) tabs family · [#30](https://github.com/wdcossey/Avonic/issues/30) fab family · [#31](https://github.com/wdcossey/Avonic/issues/31) item-sliding family · [#32](https://github.com/wdcossey/Avonic/issues/32) accordion · [#33](https://github.com/wdcossey/Avonic/issues/33) breadcrumbs · [#34](https://github.com/wdcossey/Avonic/issues/34) reorder · [#35](https://github.com/wdcossey/Avonic/issues/35) refresher · [#36](https://github.com/wdcossey/Avonic/issues/36) infinite-scroll · [#37](https://github.com/wdcossey/Avonic/issues/37) picker family · [#65](https://github.com/wdcossey/Avonic/issues/65) `ion-app` · [#66](https://github.com/wdcossey/Avonic/issues/66) an Android project for the sample · [#67](https://github.com/wdcossey/Avonic/issues/67) content's keyboard scrolling and scroll indicator · [#68](https://github.com/wdcossey/Avonic/issues/68) list gaps in a virtualising panel · [#70](https://github.com/wdcossey/Avonic/issues/70) opt-in typography | **done** |
| **P3** | Overlays — need the overlay system | [#38](https://github.com/wdcossey/Avonic/issues/38) toast · [#39](https://github.com/wdcossey/Avonic/issues/39) alert · [#40](https://github.com/wdcossey/Avonic/issues/40) action-sheet · [#41](https://github.com/wdcossey/Avonic/issues/41) loading · [#42](https://github.com/wdcossey/Avonic/issues/42) modal (+ sheet) · [#43](https://github.com/wdcossey/Avonic/issues/43) popover · [#44](https://github.com/wdcossey/Avonic/issues/44) menu family (menu, menu-button, menu-toggle) · [#78](https://github.com/wdcossey/Avonic/issues/78) split-pane · [#130](https://github.com/wdcossey/Avonic/issues/130) nav + nav-link (the navigation contract #47 binds to) · [#131](https://github.com/wdcossey/Avonic/issues/131) P2 follow-ups | **done** |
| **P4** | Compound — need overlays / pickers / a navigation contract | [#45](https://github.com/wdcossey/Avonic/issues/45) select family · [#46](https://github.com/wdcossey/Avonic/issues/46) datetime · [#47](https://github.com/wdcossey/Avonic/issues/47) back-button · [#79](https://github.com/wdcossey/Avonic/issues/79) datetime-button | **done** |

Priorities were derived from `core.json`'s dependency graph (`ion-ripple-effect` is depended on by
13 components, `ion-backdrop` by 6, `ion-button`/`ion-spinner` by 3) plus the shared infrastructure
that the graph does not record (colour system, icons, gestures, overlays).

## Done

Rolled up at the end of each priority tier, so recently finished work may be missing. For the
latest, see the `Status:` line in each `README.md` under `docs/components/` and `docs/infra/`
([process](PROCESS.md#rolling-up-the-tables)).

| # | Ionic | Status |
|---|---|---|
| — | `ion-ripple-effect` (+ the `tap-click` activatable behaviour) | **done** (signed off 2026-10-15) — [docs](components/ion-ripple-effect/README.md) · [comparison](components/ion-ripple-effect/COMPARISON.md) |
| [#1](https://github.com/wdcossey/Avonic/issues/1) | infra: auto-discovery of templates, tokens and sample pages | **done** — [docs](infra/auto-discovery/README.md) · [plan](infra/auto-discovery/PLAN.md) |
| [#2](https://github.com/wdcossey/Avonic/issues/2) | infra: colour system (Ionic palette, global `--ion-*` tokens, the `color` prop) | **done** — [docs](infra/color-system/README.md) · [plan](infra/color-system/PLAN.md) |
| [#3](https://github.com/wdcossey/Avonic/issues/3) | `ion-icon` (all of ionicons bundled) | **done** — [docs](components/ion-icon/README.md) · [comparison](components/ion-icon/COMPARISON.md) |
| [#4](https://github.com/wdcossey/Avonic/issues/4) | infra: gesture utility (`createGesture`, the gesture controller) | **done** — [docs](infra/gesture/README.md) |
| [#5](https://github.com/wdcossey/Avonic/issues/5) | infra: overlay system and `createAnimation`, and `ion-backdrop` | **done** — [docs](infra/overlays/README.md) |
| [#6](https://github.com/wdcossey/Avonic/issues/6) | `ion-item` | **done** — [docs](components/ion-item/README.md) |
| [#7](https://github.com/wdcossey/Avonic/issues/7) | `ion-label` | **done** — [docs](components/ion-label/README.md) |
| [#8](https://github.com/wdcossey/Avonic/issues/8) | `ion-note`, `ion-text` | **done** — [docs](components/ion-note/README.md) |
| [#9](https://github.com/wdcossey/Avonic/issues/9) | `ion-list`, `ion-list-header`, `ion-item-divider`, `ion-item-group` | **done** — [docs](components/ion-list/README.md) |
| [#10](https://github.com/wdcossey/Avonic/issues/10) | `ion-button` | **done** — [docs](components/ion-button/README.md) |
| [#11](https://github.com/wdcossey/Avonic/issues/11) | `ion-content` | **done** — [docs](components/ion-content/README.md) |
| [#12](https://github.com/wdcossey/Avonic/issues/12) | `ion-header`, `ion-footer`, `ion-toolbar`, `ion-title`, `ion-buttons` | **done** — [docs](components/ion-toolbar/README.md) |
| [#13](https://github.com/wdcossey/Avonic/issues/13) | `ion-card` family | **done** — [docs](components/ion-card/README.md) |
| [#14](https://github.com/wdcossey/Avonic/issues/14) | `ion-grid`, `ion-row`, `ion-col` | **done** — [docs](components/ion-grid/README.md) |
| [#15](https://github.com/wdcossey/Avonic/issues/15) | `ion-spinner` | **done** — [docs](components/ion-spinner/README.md) |
| [#16](https://github.com/wdcossey/Avonic/issues/16) | `ion-badge`, `ion-avatar`, `ion-thumbnail` | **done** — [docs](components/ion-badge/README.md) |
| [#17](https://github.com/wdcossey/Avonic/issues/17) | `ion-img`, `ion-skeleton-text` | **done** — [docs](components/ion-img/README.md) |
| [#18](https://github.com/wdcossey/Avonic/issues/18) | `ion-progress-bar` | **done** — [docs](components/ion-progress-bar/README.md) |
| [#19](https://github.com/wdcossey/Avonic/issues/19) | `ion-chip` | **done** — [docs](components/ion-chip/README.md) |
| [#20](https://github.com/wdcossey/Avonic/issues/20) | `ion-checkbox` | **done** — [docs](components/ion-checkbox/README.md) |
| [#21](https://github.com/wdcossey/Avonic/issues/21) | `ion-toggle` | **done** — [docs](components/ion-toggle/README.md) |
| [#22](https://github.com/wdcossey/Avonic/issues/22) | `ion-radio`, `ion-radio-group` | **done** — [docs](components/ion-radio/README.md) |
| [#23](https://github.com/wdcossey/Avonic/issues/23) | `ion-range` | **done** — [docs](components/ion-range/README.md) |
| [#24](https://github.com/wdcossey/Avonic/issues/24) | `ion-input`, `ion-input-password-toggle` | **done** — [docs](components/ion-input/README.md) |
| [#25](https://github.com/wdcossey/Avonic/issues/25) | `ion-textarea` | **done** — [docs](components/ion-textarea/README.md) |
| [#26](https://github.com/wdcossey/Avonic/issues/26) | `ion-searchbar` | **done** — [docs](components/ion-searchbar/README.md) |
| [#27](https://github.com/wdcossey/Avonic/issues/27) | `ion-input-otp` | **done** — [docs](components/ion-input-otp/README.md) |
| [#28](https://github.com/wdcossey/Avonic/issues/28) | `ion-segment` family | **done** — [docs](components/ion-segment/README.md) |
| [#29](https://github.com/wdcossey/Avonic/issues/29) | `ion-tabs` family (standalone, with no router) | **done** — [docs](components/ion-tabs/README.md) |
| [#30](https://github.com/wdcossey/Avonic/issues/30) | `ion-fab` family | **done** — [docs](components/ion-fab/README.md) |
| [#31](https://github.com/wdcossey/Avonic/issues/31) | `ion-item-sliding`, `ion-item-options`, `ion-item-option` | **done** — [docs](components/ion-item-sliding/README.md) |
| [#32](https://github.com/wdcossey/Avonic/issues/32) | `ion-accordion`, `ion-accordion-group` | **done** — [docs](components/ion-accordion/README.md) |
| [#33](https://github.com/wdcossey/Avonic/issues/33) | `ion-breadcrumbs`, `ion-breadcrumb` | **done** — [docs](components/ion-breadcrumbs/README.md) |
| [#34](https://github.com/wdcossey/Avonic/issues/34) | `ion-reorder`, `ion-reorder-group` | **done** — [docs](components/ion-reorder/README.md) |
| [#35](https://github.com/wdcossey/Avonic/issues/35) | `ion-refresher`, `ion-refresher-content` | **done** — [docs](components/ion-refresher/README.md) |
| [#36](https://github.com/wdcossey/Avonic/issues/36) | `ion-infinite-scroll`, `ion-infinite-scroll-content` | **done** — [docs](components/ion-infinite-scroll/README.md) |
| [#37](https://github.com/wdcossey/Avonic/issues/37) | `ion-picker` family (the inline wheel picker) | **done** — [docs](components/ion-picker/README.md) |
| [#66](https://github.com/wdcossey/Avonic/issues/66) | infra: an Android project for the sample, run on a Pixel 8 | **done** — [docs](infra/android/README.md) |
| [#68](https://github.com/wdcossey/Avonic/issues/68) | `ion-list`: sticky dividers and inset lists as rows of a virtualising panel | **done** — [docs](components/ion-list/README.md) |
| [#70](https://github.com/wdcossey/Avonic/issues/70) | infra: opt-in typography (Ionic's `typography.css`) | **done** — [docs](infra/typography/README.md) |
| [#114](https://github.com/wdcossey/Avonic/issues/114) | infra: overlays under Android's `MainViewFactory`, with no `TopLevel` given | **done** — [docs](infra/overlays/README.md) |
| [#71](https://github.com/wdcossey/Avonic/issues/71) | `ion-item`: a flex-like layout for long content | **done** — [docs](components/ion-item/README.md) |
| [#72](https://github.com/wdcossey/Avonic/issues/72) | `ion-item`: shared press handling, `Command`, ripple and automation | **done** — [docs](components/ion-item/README.md) |
| [#100](https://github.com/wdcossey/Avonic/issues/100) | infra: Roboto on both sides, for the tests, the tools and the sample | **done** — [docs](infra/roboto/README.md) |
| [#65](https://github.com/wdcossey/Avonic/issues/65) | `ion-app` | **done** — [docs](components/ion-app/README.md) |
| [#67](https://github.com/wdcossey/Avonic/issues/67) | `ion-content`: keyboard scrolling and a scroll indicator | **done** — [docs](components/ion-content/README.md) |
| [#175](https://github.com/wdcossey/Avonic/issues/175) | `ion-content`: a draggable scroll bar, by config | **done** — [docs](components/ion-content/README.md) |
| [#189](https://github.com/wdcossey/Avonic/issues/189) | `ion-app`: input shims on Windows, following the touch keyboard | **done** — [docs](components/ion-app/README.md) |
| [#139](https://github.com/wdcossey/Avonic/issues/139) | infra: CSS's `box-shadow` on Avalonia's `BoxShadow`, its blur converted | **done** — [docs](infra/box-shadow/README.md) |
| [#188](https://github.com/wdcossey/Avonic/issues/188), [#190](https://github.com/wdcossey/Avonic/issues/190) | infra: Ionic's base moved from 8.8.1 to 8.8.19, then to 9.0.11, with what 9.0 changes in each component (#201 to #207) | **done** — [docs](infra/ionic-base/README.md) |
| [#204](https://github.com/wdcossey/Avonic/issues/204) | `ion-icon`: font icons in the default slot (ionicons 8.1.0) | **done** — [docs](components/ion-icon/README.md) |
| [#191](https://github.com/wdcossey/Avonic/issues/191) | a component Ionic drops for a browser feature is kept | **done** — [ADR 0004](decisions/0004-keep-what-the-browser-does.md) |
| [#196](https://github.com/wdcossey/Avonic/issues/196) | screenshots for the README and `PREVIEW.md` | **done** — [preview](../PREVIEW.md) |
| [#39](https://github.com/wdcossey/Avonic/issues/39) | `ion-alert` | **done** — [docs](components/ion-alert/README.md) |
| [#40](https://github.com/wdcossey/Avonic/issues/40) | `ion-action-sheet` | **done** — [docs](components/ion-action-sheet/README.md) |
| [#42](https://github.com/wdcossey/Avonic/issues/42) | `ion-modal` (+ sheet), with `isOpen`, `trigger` and inline overlays in the overlay system | **done** — [docs](components/ion-modal/README.md) |
| [#43](https://github.com/wdcossey/Avonic/issues/43) | `ion-popover` | **done** — [docs](components/ion-popover/README.md) |
| [#45](https://github.com/wdcossey/Avonic/issues/45) | `ion-select`, `ion-select-option`, `ion-select-modal` (all four interfaces) | **done** — [docs](components/ion-select/README.md) |
| [#38](https://github.com/wdcossey/Avonic/issues/38) | `ion-toast` | **done** — [docs](components/ion-toast/README.md) |
| [#41](https://github.com/wdcossey/Avonic/issues/41) | `ion-loading` | **done** — [docs](components/ion-loading/README.md) |
| [#44](https://github.com/wdcossey/Avonic/issues/44) | `ion-menu`, `ion-menu-button`, `ion-menu-toggle` (and `menuController`) | **done** — [docs](components/ion-menu/README.md) |
| [#78](https://github.com/wdcossey/Avonic/issues/78) | `ion-split-pane` | **done** — [docs](components/ion-split-pane/README.md) |
| [#130](https://github.com/wdcossey/Avonic/issues/130) | `ion-nav`, `ion-nav-link` (the navigation contract the back button binds to) | **done** — [docs](components/ion-nav/README.md) |
| [#46](https://github.com/wdcossey/Avonic/issues/46) | `ion-datetime` | **done** — [docs](components/ion-datetime/README.md) |
| [#47](https://github.com/wdcossey/Avonic/issues/47) | `ion-back-button` | **done** — [docs](components/ion-back-button/README.md) |
| [#79](https://github.com/wdcossey/Avonic/issues/79) | `ion-datetime-button` | **done** — [docs](components/ion-datetime-button/README.md) |
| [#248](https://github.com/wdcossey/Avonic/issues/248) | infra: page costs in a Release build on a device, and the datetime's two spikes (the single grid, an extension; the months either side made later) | **done** — [docs](infra/performance/README.md) |
| — | infra: accessibility in Avalonia, and Ionic's ARIA in Avonic | **done** — [docs](infra/accessibility/README.md) |
| — | infra: a style budget, and what a page costs in a Debug build | **done** — [docs](infra/performance/README.md) |
| — | infra: a real-window driver | **done** — [docs](../tools/real-window/README.md) |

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
