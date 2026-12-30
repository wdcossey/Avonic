# Avonic — CLAUDE.md

**Avonic** is a faithful recreation of [Ionic Framework](https://ionicframework.com/)'s components
for [AvaloniaUI](https://avaloniaui.net/), mobile/tablet first. Behaviour is recreated from Ionic's
implementation; visuals recreate Ionic's **md** mode as a single, fully restylable skin.

This file states **only what exists**. Plans live in `docs/ROADMAP.md`; process in
`docs/PROCESS.md`; why v1 was discarded in `docs/LESSONS_LEARNED.md`; decisions in `docs/decisions/`.

---

## Persona

Principal engineer on an AvaloniaUI control library. You care about fidelity to the reference,
correctness on touch devices, and never declaring something that doesn't work. You read the
Ionic implementation before writing a line, and you build and test before every commit.

---

## Repository

```
src/Avonic.Components/   controls: behaviour, properties, events, structure — zero visual opinion
  Controls/<Name>/       one folder per control: class, enums, functional stub ControlTheme (.axaml)
  Controls/Flex/         FlexRow, FlexSlot (display: flex and <slot>, with gap, padding, justify-content, a shrinking basis);
                         MinContent (min-content width, for FlexRow and RowPanel); LabelledControlPanel (checkbox, radio, toggle)
  Controls/TextField/    shared by input, textarea, searchbar: NativeTextField (kept in step with Value; maxlength 0, keyboard,
                         debounce), LabelledTextField (label, automation, counter), FieldConverters, IInputHost (slotted margins),
                         CaretStaysOutOfView (the caret scrolls the page and a field's own text only as Chromium's do; OTP boxes too),
                         KeptSelection (a field keeps its selection on blur, unpainted), FieldBlur (its menu's and its window's blur),
                         and the one-line native TextBox's ControlTheme
  Controls/Img/          AvonicImg; ImgLoader; ImgHeader (a picture's size, from its first bytes); ImgDecodeSize, ImgPicture (decoded
                         at the size shown)
  Controls/List/         AvonicList; AvonicList.StuckDivider.cs draws a recycled sticky divider's row
  Controls/Item/         AvonicItem, IItemControl, ItemMultipleInputsObserver (Ionic's createItemMultipleInputsObserver: a
                         checkbox, radio or toggle watching its item, and telling it when it comes or goes in a slotted wrapper)
  Controls/App/          AvonicApp and what it starts: HardwareBackButton, KeyboardAssist, InputShims, AppSafeArea, the overlay host
  Controls/Alert/        AvonicAlert; AlertClasses (cssClass, attribute values), shared with the action sheet and the loading
  Controls/SplitPane/    AvonicSplitPane; MediaQuery (window.matchMedia against the TopLevel's client size)
  Behaviors/             Ionic's utilities as attached behaviours: NativeButton, AccessibleText (a button's name, as a browser
                         gives it), TextContent (textContent), Activatable (tap-click), FocusVisible, IonStyle (`Emit`, past a handler
                         that throws), ValidationErrors, ColorPalette
                         (docs/infra/color-system/README.md), Css (var(), em, padding, transforms; NormalLine), CssLength,
                         Subscriptions (disposed as one), BorderRadius, CssBoxShadow (docs/infra/box-shadow/README.md),
                         HiddenChainWatcher, StyleValue, PropertiesByName, KeepFocus, ReportException (an app's handler that throws is logged,
                         and the control carries on), ListLike (a choice written back as the app's own list type), ComponentBuilder
                         (a page from any form of component, for the nav and the tab); the mapping rules say what the others are for
  Gestures/              Ionic's utils/gesture: Gesture.Create, GestureController (docs/infra/gesture/README.md)
  Overlays/              Ionic's utils/overlays: AvonicOverlay, OverlayTrigger, InlinePlacement, an OverlayLayer per TopLevel (on
                         Android without one, the activity's), OverlayHandler, OverlayAttributes, OverlayHost.FollowApp (#301)
                         (docs/infra/overlays/README.md)
  Animation/             Ionic's createAnimation: AvonicAnimation, CubicBezierEasing, CubicBezier (Ionic's cubic-bezier.js),
                         SmoothScroll, CssTransition, AnimationGroupOpacity
  AvonicConfig.cs        Ionic global config equivalents; internal clock/scheduler hooks for tests
  Icons/                 generated: all of ionicons, compressed, for AvonicIcon (tools/ionicons/generate.js)
  AvonicComponentsStyles.cs   every discovered Controls/**/*.axaml, as one dictionary merged at build; AvonicTheme includes it
src/Avonic.Themes/       md-mode templates + resource keys (one per Ionic CSS variable); AvonicTheme
                         has every discovered Tokens/**/*.axaml and Controls/**/*.axaml as one dictionary merged at build,
                         and includes every Styles/**/*.axaml (SlottedStyles, which a resource lookup doesn't walk)
  Tokens/Colors.axaml    Ionic's palette; Tokens/Global.axaml: global --ion-* variables
  Tokens/Palettes/       merged by the consumer, not the theme (Dark.axaml)
  Styles/                <Styles> files for ::slotted rules, which a ControlTheme can't reach
  Css/Typography.axaml   opt-in, merged by the app, not the theme: Ionic's typography.css, h1 to h6 and the headings' line
                         height (docs/infra/typography/README.md)
src/Avonic.Fonts.Roboto/ opt-in package: Roboto 400, 500, 700 (linked from tools/fonts/roboto/, OFL at licenses/roboto/) and
                         Avonic.Fonts.Roboto.WithRoboto(), which maps the family Roboto to it and makes it the default family
src/Avonic/              umbrella NuGet package — references Components and Themes, not the font package; no code
src/Avonic.Templates/    the dotnet new templates' package (not in the solution): what the starter doesn't have (common/, blank/, page/);
                         the rest is generated (tools/templates/README.md)
tests/Avonic.Components.Tests/   Avalonia.Headless (Skia) + xUnit v3 behaviour tests; frame capture for the compare step;
                                 TestClock drives AvonicConfig's clock (one at a time, never back, no negative delay);
                                 ManualRenderTimer composes a frame only on a forced tick, by reflection into Avalonia
                                 12.1.4: check it on an upgrade (docs/infra/avalonia-issues.md); Harness/ tests both;
                                 Performance/ holds the style budget
tests/Avonic.AppTests/   the examples of docs/testing-your-app.md, with Avonic's public API only; PageTests compares the page's
                         code blocks with them
samples/Avonic.Sample/   the sample library its heads share: SampleShell, one [SamplePage] per control, a device page, the showcase
                         (Pages/ShowcasePage.axaml, Pages/Showcase/; the README's pictures), the kitchen sink (Pages/KitchenSink/),
                         page costs (Diagnostics/, -p:AvonicPerf=true; docs/infra/performance/README.md)
samples/Avonic.Sample.Desktop/   the desktop head: Program.cs, opening MainWindow, a phone-sized window
samples/Avonic.Sample.Android/   the Android head, in Avonic.slnx, not in Avonic.NoAndroid.slnf; CI's android job builds it
                         (docs/infra/android/README.md)
samples/Avonic.Starter/  the starter app, an app to copy: tabs, plain MVVM, JSON saving, theme and accent
                         (samples/Avonic.Starter/README.md); its Android head as the sample's; tests in tests/…/Starter/
Directory.Build.targets  generates XamlManifest.Paths and DiscoveredResources (the dictionaries as one, MergeResourceInclude)
                         from a project's AvonicDiscoveredXaml globs
assets/icon/             the packages' icon: avonic.svg, its source, and avonic.png, 512 by 512, which every package carries
tools/                   described in tools/README.md:
  ionic-api.js           core.json → fidelity checklist (the spec for every control)
  ionic-diff.js          diffs two versions of Ionic as Avonic reads them, for moving the base version
  ionic-ref/             renders the real Ionic component in headless Chromium → docs/components/<tag>/ref/; compare-icons.js,
                         side.js, settle.js
  ionicons/              generates src/Avonic.Components/Icons/ from the ionicons package
  fonts/roboto/          Roboto 400, 500, 700 (OFL): Avonic.Fonts.Roboto embeds them (the sample, the starter's desktop head and
                         the tests call WithRoboto()), and the Chromium tools load them; the theme and the components don't ship them
                         (tools/fonts/roboto/README.md)
  breakage/              breaks each behaviour in a copy of the repo, and checks that a test notices
  page-costs/            table.js: page-cost runs as a table; kept runs in docs/infra/performance/page-costs/
  packaging/             pack.cs: the five packages, then smoke/ and templates/smoke.cs install them (docs/infra/packaging/README.md)
  templates/             generate.cs: avonic-app and avonic-blank from samples/Avonic.Starter, whose #if comments mark what each
                         leaves out; smoke.cs, host/: makes, builds and starts them (tools/templates/README.md)
  xmldocs/               fill.cs: XML doc comments from Ionic's docs; every public member needs one (tools/xmldocs/README.md)
  kitchen-sink/          compare.js: the kitchen sink beside Ionic's markup (tools/kitchen-sink/README.md)
  real-window/           drives the real sample window; takes over the PC, so ask first; uia-findall/ (#254)
                         (tools/real-window/README.md)
docs/                    PROCESS, ROADMAP, decisions, per-component plan/comparison/docs; infra/swarm-brief.md
                         for a batch of agents; infra/ionic-base/ for the Ionic version; infra/packaging/;
                         infra/accessibility/ for Avalonia's automation and Ionic's role and aria-*;
                         infra/groups-from-data/ for which groups a view model's list can fill, tested by tests/…/Groups/;
                         testing-your-app.md for an app's own headless tests;
                         infra/avalonia-issues.md and infra/ionic-issues.md for what to report, which only the maintainer files
PREVIEW.md, docs/preview/   the showcase and every sample page, from PreviewCaptureTests with AVONIC_PREVIEW_DIR set;
                         a roll-up regenerates them
.mcp.json                Claude Code MCP servers: avalonia-docs (Avalonia's hosted Build MCP — docs and API lookup)
```

A control adds only its own files; templates, tokens and sample pages are auto-discovered
([convention](docs/infra/auto-discovery/README.md)).

Stack: libraries target **net8.0**, **net9.0**, **net10.0** and **net11.0** (`AvonicLibraryTargetFrameworks` in `Directory.Build.props`;
net8.0 and net9.0 are out of support, and offered for a limited time, the maintainer's decision); tests and the sample target
**net10.0** (xunit v3 needs an apphost, and Avalonia 12 on Android needs net10.0), the Android head **net10.0-android**;
built with the **.NET 11 SDK** (`global.json`). **Avalonia 12.1.4**, **xunit v3** — versions are
central in `Directory.Packages.props`; warnings are errors. The solution is `Avonic.slnx`, every
project; `Avonic.NoAndroid.slnf` is every project but the Android heads, so it builds without the android workload: the gate
and CI's build-test job use it.

## Components

| Ionic | Avonic | Status |
|---|---|---|
| `ion-ripple-effect` | `AvonicRippleEffect` (+ `Behaviors.Activatable`, Ionic's `tap-click`; `AvonicConfig.Animated`, `.RippleEffect`) | done (signed off 2026-10-15) — [docs](docs/components/ion-ripple-effect/README.md) |
| `ion-icon` | `AvonicIcon` (`AddIcons` = `addIcons`) | done — [docs](docs/components/ion-icon/README.md) |
| `ion-item` | `AvonicItem` (+ `IItemControl`) | done — [docs](docs/components/ion-item/README.md) |
| `ion-label` | `AvonicLabel` | done — [docs](docs/components/ion-label/README.md) |
| `ion-note` | `AvonicNote` | done — [docs](docs/components/ion-note/README.md) |
| `ion-text` | `AvonicText`, `AvonicTextSpan` | done — [docs](docs/components/ion-text/README.md) |
| `ion-list` | `AvonicList` | done — [docs](docs/components/ion-list/README.md) |
| `ion-list-header` | `AvonicListHeader` | done — [docs](docs/components/ion-list-header/README.md) |
| `ion-item-divider` | `AvonicItemDivider` | done — [docs](docs/components/ion-item-divider/README.md) |
| `ion-item-group` | `AvonicItemGroup` | done — [docs](docs/components/ion-item-group/README.md) |
| `ion-button` | `AvonicButton` (+ `ButtonInner`) | done — [docs](docs/components/ion-button/README.md) |
| `ion-content` | `AvonicContent` (+ `ScrollBars`, an extension, #175) | done — [docs](docs/components/ion-content/README.md) |
| `ion-card` | `AvonicCard`, `AvonicCardHeader`, `AvonicCardTitle`, `AvonicCardSubtitle`, `AvonicCardContent` | done — [docs](docs/components/ion-card/README.md) |
| `ion-header` | `AvonicHeader` | done — [docs](docs/components/ion-header/README.md) |
| `ion-footer` | `AvonicFooter` | done — [docs](docs/components/ion-footer/README.md) |
| `ion-toolbar` | `AvonicToolbar` | done — [docs](docs/components/ion-toolbar/README.md) |
| `ion-title` | `AvonicTitle` | done — [docs](docs/components/ion-title/README.md) |
| `ion-buttons` | `AvonicButtons` | done — [docs](docs/components/ion-buttons/README.md) |
| `ion-grid` | `AvonicGrid` | done — [docs](docs/components/ion-grid/README.md) |
| `ion-row` | `AvonicRow` (+ `RowPanel`) | done — [docs](docs/components/ion-grid/README.md) |
| `ion-col` | `AvonicCol` | done — [docs](docs/components/ion-grid/README.md) |
| `ion-spinner` | `AvonicSpinner` (`AvonicConfig.Spinner`) | done — [docs](docs/components/ion-spinner/README.md) |
| `ion-badge` | `AvonicBadge` | done — [docs](docs/components/ion-badge/README.md) |
| `ion-avatar` | `AvonicAvatar` | done — [docs](docs/components/ion-avatar/README.md) |
| `ion-thumbnail` | `AvonicThumbnail` | done — [docs](docs/components/ion-thumbnail/README.md) |
| `ion-img` | `AvonicImg` | done, kept ([ADR 0004](docs/decisions/0004-keep-what-the-browser-does.md)) — [docs](docs/components/ion-img/README.md) |
| `ion-skeleton-text` | `AvonicSkeletonText` | done — [docs](docs/components/ion-skeleton-text/README.md) |
| `ion-progress-bar` | `AvonicProgressBar` | done — [docs](docs/components/ion-progress-bar/README.md) |
| `ion-chip` | `AvonicChip` | done — [docs](docs/components/ion-chip/README.md) |
| `ion-backdrop` | `AvonicBackdrop` | done — [docs](docs/components/ion-backdrop/README.md) |
| `ion-checkbox` | `AvonicCheckbox` | done — [docs](docs/components/ion-checkbox/README.md) |
| `ion-toggle` | `AvonicToggle` | done — [docs](docs/components/ion-toggle/README.md) |
| `ion-radio`, `ion-radio-group` | `AvonicRadio`, `AvonicRadioGroup` | done — [docs](docs/components/ion-radio/README.md) |
| `ion-range` | `AvonicRange` (+ `RangeValue`) | done — [docs](docs/components/ion-range/README.md) |
| `ion-input`, `ion-input-password-toggle` | `AvonicInput`, `AvonicInputPasswordToggle` | done — [docs](docs/components/ion-input/README.md) |
| `ion-segment`, `ion-segment-button`, `ion-segment-view`, `ion-segment-content` | `AvonicSegment`, `AvonicSegmentButton`, `AvonicSegmentView`, `AvonicSegmentContent` | done — [docs](docs/components/ion-segment/README.md) |
| `ion-tabs`, `ion-tab`, `ion-tab-bar`, `ion-tab-button` | `AvonicTabs`, `AvonicTab`, `AvonicTabBar`, `AvonicTabButton` (standalone, no router) | done — [docs](docs/components/ion-tabs/README.md) |
| `ion-fab`, `ion-fab-button`, `ion-fab-list` | `AvonicFab`, `AvonicFabButton`, `AvonicFabList` | done — [docs](docs/components/ion-fab/README.md) |
| `ion-accordion`, `ion-accordion-group` | `AvonicAccordion`, `AvonicAccordionGroup` | done — [docs](docs/components/ion-accordion/README.md) |
| `ion-breadcrumbs`, `ion-breadcrumb` | `AvonicBreadcrumbs`, `AvonicBreadcrumb` | done — [docs](docs/components/ion-breadcrumbs/README.md) |
| `ion-infinite-scroll`, `ion-infinite-scroll-content` | `AvonicInfiniteScroll`, `AvonicInfiniteScrollContent` | done — [docs](docs/components/ion-infinite-scroll/README.md) |
| `ion-textarea` | `AvonicTextarea` (+ `TextareaNativeInput`) | done — [docs](docs/components/ion-textarea/README.md) |
| `ion-searchbar` | `AvonicSearchbar` | done — [docs](docs/components/ion-searchbar/README.md) |
| `ion-input-otp` | `AvonicInputOtp` (+ `InputOtpBox`, `InputOtpSeparator`) | done — [docs](docs/components/ion-input-otp/README.md) |
| `ion-item-sliding`, `ion-item-options`, `ion-item-option` | `AvonicItemSliding`, `AvonicItemOptions`, `AvonicItemOption` | done — [docs](docs/components/ion-item-sliding/README.md) |
| `ion-reorder`, `ion-reorder-group` | `AvonicReorder`, `AvonicReorderGroup` | done — [docs](docs/components/ion-reorder/README.md) |
| `ion-refresher`, `ion-refresher-content` | `AvonicRefresher`, `AvonicRefresherContent` (+ `RefresherColumn`; md's native refresher only, not the legacy one) | done — [docs](docs/components/ion-refresher/README.md) |
| `ion-picker`, `ion-picker-column`, `ion-picker-column-option` | `AvonicPicker`, `AvonicPickerColumn`, `AvonicPickerColumnOption` (+ `PickerColumnPanel`) | done — [docs](docs/components/ion-picker/README.md) |
| `ion-app` | `AvonicApp` (+ `HardwareBackButton`, `KeyboardAssist`) | done — [docs](docs/components/ion-app/README.md) |
| `ion-alert` | `AvonicAlert` (+ data: `AlertButton`, `AlertInput`, `AlertDismissData`; parts: `AlertActionButton`, `AlertRadioButton`, `AlertCheckboxButton`, `AlertTextInput`, `AlertTextareaInput`) | done — [docs](docs/components/ion-alert/README.md) |
| `ion-action-sheet` | `AvonicActionSheet` (+ `ActionSheetButton`, `ActionSheetNativeButton`) | done — [docs](docs/components/ion-action-sheet/README.md) |
| `ion-modal` | `AvonicModal` (+ `ModalWrapper`, `ModalPanel`, `ModalCanDismiss`, `ModalHandle`, `ModalPagePanel`, `ModalSheet`) | done — [docs](docs/components/ion-modal/README.md) |
| `ion-popover` | `AvonicPopover` (+ `PopoverEvent`, `PopoverPanel`) | done — [docs](docs/components/ion-popover/README.md) |
| `ion-select`, `ion-select-option`, `ion-select-modal` | `AvonicSelect`, `AvonicSelectOption`, `AvonicSelectModal` (+ `AvonicSelectPopover`, Ionic's internal `ion-select-popover`; `SelectOverlayOption`; `ItemsSource`, an extension) | done — [docs](docs/components/ion-select/README.md) |
| `ion-toast` | `AvonicToast` (+ `ToastButton`, `ToastNativeButton`) | done — [docs](docs/components/ion-toast/README.md) |
| `ion-loading` | `AvonicLoading` (with the alert's `AlertPanel`, `AlertClasses`) | done — [docs](docs/components/ion-loading/README.md) |
| `ion-menu`, `ion-menu-button`, `ion-menu-toggle` | `AvonicMenu`, `AvonicMenuButton`, `AvonicMenuToggle` (+ `MenuController`, `MenuPanel`, `MenuRootPanel`) | done — [docs](docs/components/ion-menu/README.md) |
| `ion-split-pane` | `AvonicSplitPane` (+ `SplitPanePanel`, `SplitPaneBorders`, `SplitPaneWhen`) | done — [docs](docs/components/ion-split-pane/README.md) |
| `ion-nav`, `ion-nav-link` | `AvonicNav`, `AvonicNavLink` (+ Ionic's types `ViewController`, `NavOptions`, `NavComponentWithProps`, `NavTransitionOptions`, `NavDirection`, `NavLinkRouterDirection`, `TransitionDoneFn`; `NavPagesHost`, `NavSwipeGesture`) | done — [docs](docs/components/ion-nav/README.md) |
| `ion-datetime` | `AvonicDatetime` (+ `DatetimeCalendarDay`, `DatetimeCalendarMonth`, `DatetimeCalendarBodyPanel`; Ionic's types `DatetimeValue`, `DatetimeValueList`, `DatetimeHighlight`, `DatetimeHighlightStyle`, `DatetimeHighlightedDates`, `DatetimeFormatOptions`, `DateTimeFormatOptions`; `DatetimeIntl`; `CalendarRendering`, an extension) | done — [docs](docs/components/ion-datetime/README.md) |
| `ion-back-button` | `AvonicBackButton` (pops the closest `AvonicNav`) | done — [docs](docs/components/ion-back-button/README.md) |
| `ion-datetime-button` | `AvonicDatetimeButton` (+ `DatetimeButtonNative`) | done — [docs](docs/components/ion-datetime-button/README.md) |

Every row has completed every step in `docs/PROCESS.md`. Rows are added in a roll-up at the end of
each priority tier, not by the control's own PR, so a recently finished control may be missing. For
the latest, see the `Status:` line in `docs/components/<ion-tag>/README.md`
([process](docs/PROCESS.md#rolling-up-the-tables)).

---

## Ionic reference material

Fetched by `npm install` (never committed): Ionic **9.0.11** (`@ionic/core`, `@ionic/docs`) and ionicons **8.1.0**, the base
[`docs/infra/ionic-base/README.md`](docs/infra/ionic-base/README.md) records, with how it's moved.

| What | Path |
|---|---|
| **API spec** — every prop, event, method, slot, part, CSS var | `node_modules/@ionic/docs/core.json` |
| **Implementation** — readable Stencil output | `node_modules/@ionic/core/dist/collection/components/<name>/<name>.js` |
| **Base skin** we recreate | `node_modules/@ionic/core/dist/collection/components/<name>/<name>.md.css` |
| Icons | `node_modules/ionicons/dist/svg/*.svg`; `ion-icon` itself is in `node_modules/ionicons/dist/collection/components/icon/`, not `@ionic/core` or `core.json` |

`node tools/ionic-api.js <ion-tag>` prints the spec as a Markdown checklist. **Start every control
from that output.** `node tools/ionic-ref/render.js <ion-tag> [--tap]` renders the real component
and writes the evidence used in the plan and the compare step. The `src/` directory does not exist
in the published npm package — do not look for `.tsx` or `.scss` files.

---

## Mapping rules (mechanical — never improvise)

| Ionic | Avonic | Example |
|---|---|---|
| `@Prop() fooBar` | `StyledProperty` `FooBar`, same name | `pin` → `Pin` (not `ShowPin`) |
| `disabled` | `IsEnabled` (Avalonia built-in) | |
| A `disabled` for only a gesture or a layout | `Disabled`, Ionic's default; `IsEnabled` would disable descendants | `AvonicReorderGroup` |
| `name` | `<Control>Name` (`StyledElement.Name` exists) | `ion-icon` → `IconName` |
| `color` | `string? Color` (`ColorPalette.ColorProperty.AddOwner`) → `Avonic.Color.<Name>` keys | `color="danger"` → `Avonic.Color.Danger` |
| `.ion-color`, `--ion-color-base` | `:ion-color`; `ColorPalette.Base`, `Contrast`, `Shade`, `Tint` | `^:ion-color` |
| `mode` | not exposed (ADR 0001) | |
| `@Event() ionFoo` | routed `IonFooEvent`, CLR `IonFoo` (prefix kept: no clash) | `IonChange` |
| `@Method() foo()` | `Foo()`; `Promise<T>` → `T` unless truly async | `close()` → `Close()` |
| default slot | `Content` | |
| A default slot for many children that the component lays out or manages (its `.js` reads its children, or its CSS lays them out as a row, a stack or a wrap), whether `core.json` lists the slot or not | `Items` | `ion-list` → `AvonicList.Items`, `ion-row` → `AvonicRow.Items`; a slot for text or one thing (`ion-label`, `ion-card-content`) stays `Content` |
| A framework's loop over a component's data-only children (`*ngFor` on `ion-select-option`), whose host isn't an `ItemsControl` | An extension with `ItemsControl`'s names and rules: `ItemsSource` through `ItemsSourceView` (weak, UI thread), `ItemTemplate` whose root is the child, `DisplayMemberBinding`; `Items` has the children made, and refuses changes; what a set throws is logged too, as a binding drops it | `AvonicSelect` |
| named slot `foo` | `FooContent` (+ `FooContentTemplate`) | `icon-only` → `IconOnlyContent` |
| `part="foo"` | template element `PART_Foo` | `native` → `PART_Native` |
| host class from a prop | pseudoclass `:<prop>-<value>` | `button-solid` → `:fill-solid` |
| `--ion-color-primary` | `Avonic.Color.Primary` (`Color`), `Avonic.Color.PrimaryBrush` | `-contrast`, `-shade`, `-tint` kept |
| `--ion-foo` | `Avonic.Foo` | a literal colour is `Color` + `Avonic.FooBrush` |
| `--ion-foo` falling back to a variable | `Avonic.FooBrush` only, following it | `--ion-item-background` |
| `--foo-bar` on `ion-item` | `Avonic.Item.FooBar` | `Avonic.Item.InnerPaddingStart` |
| `--foo` falling back to something else | key `<b:CssUnset />`, read by `Css.Var`, the fallback next | `currentColor` is `Foreground` |
| `1.25em` | `Css.Em` on the font size | factor `1.25` |
| `color: inherit` | `$parent[Control].(TextElement.Foreground)`, last in a `Css.Var` | an empty binding gives the default, not the inherited value |
| `translateY(50%) scale(0.75)` | `Css.TranslateY` `0.5`, `Css.Scale` `0.75`, via `Css.TranslateScale` | ease those, not the transform |
| `calc(0px - var(--x))` | `Css.Negate`, the first set value; a `Thickness`'s side by `ConverterParameter` | `ion-range`'s knob |
| CSS specificity | pseudoclass or class beats none, then later wins | global `Styles` beat a `ControlTheme`; `Styles/` merges by ordinal |
| `:host-context(.foo)` | a descendant selector, in `Styles/` | `c\|AvonicItem:item-input c\|AvonicLabel` |
| `:host-context(.item)` | `:is(c\|IItemHost) c\|Foo`: a type adds no activator, so an app's plain style wins | `Styles/Label.axaml` |
| `::slotted` in both `input.md.css` and `textarea.md.css` | `:is(c\|IInputHost) /template/ ContentPresenter#PART_Start > :is(Control)`, hosts' rules after | `Styles/TextField.axaml` |
| `::slotted(ion-foo)` in `item.md.css` and `item-divider.md.css` | `:is(c\|IItemHost) /template/ ContentPresenter > c\|AvonicFoo`, in `Styles/Foo.axaml`; one setting `Margin`: a copy in each host's file, after its any-child rule | `ion-note` |
| `::slotted([slot=start])` setting one side | the child's rule in the host's `Styles/` file, after its any-child rule, no activator, so an app's plain style wins; tests merge the child's file first and last. Beside a stacked label it needs an activator: record it | [docs](docs/components/ion-item/README.md) |
| `z-index` on a slotted child over a part outside it | the part before the slots: `ZIndex` sorts siblings only | `PART_Ripple` |
| A class the app sets | a style class of the same name | `class="ion-text-wrap"` → `Classes="ion-text-wrap"` |
| `<h1>`…`<h6>`, `<p>` | `TextBlock` with that style class | `Classes="h2"` |
| A CSS rule for descendant text | `>` and `> :is(Panel) >`; a descendant selector walks every `TextBlock`'s ancestors | |
| Commas between selectors | each alternative costs every element ~30 ns: prefer fewer | `StyleBudgetTests` holds the total |
| `:host-context` in a `ControlTheme` | not possible: `c\|Host ^` applies everywhere | use `Styles/` |
| `::slotted(ion-foo[slot=start])` | `c\|AvonicHost /template/ ContentPresenter#PART_Start > c\|AvonicFoo` in `Styles/` | direct children only |
| `.ion-focusable`, `.ion-focused` | `FocusVisible.IsEnabled`, `:ion-focused` | |
| `outline: none` | `FocusAdorner` `{x:Null}` in the theme (unset: a dashed rectangle) | reads null either way: test the `AdornerLayer` |
| `.ion-activatable:hover` | `:ion-hover` (`Activatable`), mouse and pen only | not `:pointerover`, which a touch sets |
| A native `<button>`, with no Ionic member | `Behaviors/NativeButton`, and an extension `Click`, not `IonClick`: on release, every press, and an element's own DOM `click`, with no keys. A mouse has no movement limit; a finger has 15 px. A child that handles the press stops it, except a stock `Button`, and so does a handled `Click` from inside; a child's `Tapped` doesn't. `StockButtonsClick`, for a control whose click is the plain DOM `click`: a stock `Button` inside clicks it too, from a key, or once in a press; so does a control inside with its own native button, from a key or automation, after its own `Click`, counted once. A control around hears every native button's click as `NativeButton.ClickInsideEvent` | `AvonicChip`; `AvonicBreadcrumb`'s indicator (`StockButtonsClick`); the accordion's header (`ClickInsideEvent`) ([docs](docs/components/ion-chip/README.md)) |
| A button-like control's command (no Ionic member) | extensions `Command`, `CommandParameter`, as `Button`'s | `AvonicButton`; `AddOwner` on item, card, chip |
| string-union prop `'a' \| 'b'` | enum `<Component><Prop>` | `type` → `RippleEffectType` |
| A string-union value no md rule styles | Kept, Ionic's host class as pseudoclass | `TitleSize.Large` → `:size-large` |
| A prop resolved by context (`fill = inToolbar ? clear : solid`) | A `Styles/` setter on the context's pseudoclass; a local value wins | `c\|AvonicButton:in-buttons { Fill: Clear }` |
| A visual constant with no CSS variable | A literal in the theme, restylable | a card's margin, 10 |
| a constant a control's code needs | a constant in `Avonic.Components` | ripple opacity 0.16, 225 ms expand |
| `:last-of-type` | `:nth-last-child(1)`; templated: `ContentPresenter:nth-last-child(1) > c\|AvonicFoo` | no of-type |
| `:only-child` | `:nth-child(1):nth-last-child(1)` | `:nth-last-child(1)` alone is also the last of several |
| `.foo + .bar` | A pseudoclass the control works out from its parent's `Children`. As a row of a virtualising panel, whose children are only what's realised: the row before through the panel's owner's `IndexFromContainer` and `ContainerFromIndex`, read from `LayoutUpdated`, as the panel gives a row its index only at the end of the pass; a row before that isn't realised is built from its template, with its item, to read it, and not shown | `.list-inset + ion-list.list-inset` → `:after-inset`, in a `VirtualizingStackPanel` too; `ion-card-header + .card-content-md` → `:after-card-header` |
| `.foo + .bar { margin-inline-start }`, a flex row's only two parts | `FlexRow.Spacing`, between shown children | `ion-loading` |
| An `inline-block` alone in a block (`<div><ion-spinner>`), sitting on the line's baseline | The block is the child's height plus what's below the line's baseline, the descent and the larger half of the line gap, which Chromium rounds (`Css.NormalLine`): a `Border` with that padding below, worked out from the host's font family and size by a converter the theme binds | `ion-loading`'s spinner box (`AvonicLoading.SpinnerBaselineDrop`) |
| A `div` rendered unless a string is `undefined`, empty for `''` | `Border` shown if not null; in it a presenter shown if not empty | `.loading-content` |
| `position: sticky` | `RenderTransform` from `LayoutUpdated` at style priority, in the control, following the nearest `ScrollViewer`, below its top inset, `ContentUtils.GetScrollportTop` (a content's padding and fullscreen offset are on `PART_Container`, not the scroller). As a row of a virtualising panel, which recycles it once its place is above the top: the list draws a second container for the item, made by its own `PrepareContainerForItemOverride`, until the row is realised again; rows never realised are built from the template, with their item, to find the section's divider. Not for an item that is itself a control, which can be in one place only: such a list needs data and an `ItemTemplate` | `AvonicItemDivider.Sticky`; `AvonicList.StuckDivider.cs` ([docs](docs/components/ion-item-divider/README.md)) |
| `background-clip: border-box` under a translucent border | `BackgroundSizing="OuterBorderEdge"` | CSS's default, not Avalonia's |
| `hostContext('ion-foo', el)` in `render` | A pseudoclass from visual ancestors, set on attach and each prop change; rules read it, not the ancestor; a toolbar's through `ToolbarHostContext` | `AvonicButton`'s `:in-toolbar` |
| `ionStyle` to a non-item host | `IonStyleClasses`: true keys as `:<host>-<key>`, per child type; handled | `:toolbar-title-large` |
| `role` from `hostContext` | Own control: the peer; else `ControlTypeOverride` in `Styles/` | item in a list → `ListItem` |
| `role="heading"`, `aria-level` | `AutomationProperties.HeadingLevelProperty.OverrideDefaultValue<T>(n)`, `Text` peer | `ion-card-title` → 2 |
| An element inline in a sentence | `Avonic<Name>Span : Span` beside the control, in a `TextBlock` | `ion-text` → `AvonicTextSpan` |
| `display: flex`, in a row | `FlexRow`, slots as `FlexSlot` (styled as `ContentPresenter`); not `Auto`/`*` columns, which can't shrink or share | `AvonicItem` |
| `flex: 1` | `FlexRow.Flex` on the part or slotted child; 0 is `flex: initial` | `c:FlexRow.Flex` in `Styles/Label.axaml` |
| `align-items` on a flex row | `VerticalContentAlignment` on its `FlexSlot`s | `.item-label-stacked` → `Top` |
| `align-self` on a slotted child | Its `VerticalAlignment`, once set; a default by `OverrideDefaultValue`, not the theme (counts as set) | `ion-note` → `Top` |
| `overflow: hidden` on a flex item | `ClipToBounds` set explicitly, so `FlexRow` drops its minimum | `.ion-text-nowrap` |
| `@media (min-width)`, `matchMedia` | Cumulative `:breakpoint-sm` … `:breakpoint-xl` from the `TopLevel`'s width; later rules win | `ion-grid` |
| A component's own `@media` size, not a breakpoint | Pseudoclasses from the `TopLevel`'s size, named after Ionic's SCSS variables | `:inset-small` |
| `matchMedia` on an app's query (`when`) | `MediaQuery`, on the `TopLevel`'s client size | `AvonicSplitPane.When` |
| `flex-wrap: wrap` around columns | `RowPanel`, reading each `AvonicCol`'s computed size | `ion-row` |
| `:host(.foo)` setting variables for what's inside | A `ResourceDictionary` merged into `Resources` while on; an app's key wins | `ion-grid.ion-no-padding` |
| A class setting variables on an element the component makes | A theme `ResourceDictionary` of `StaticResource`s, copied into its `Resources` while on | `.item-radio-checked` |
| A class put on another component's element, styled by global CSS | The class, and a theme `ResourceDictionary` merged into `Resources`; other rules in `Styles/` | `ion-datetime-button-overlay` |
| `width: Npx; max-width: 100%; margin: auto` | `MaxWidth` on a stretched control | `ion-grid[fixed]` |
| A size variable of `%`, `px` or `auto` | A host panel, `object` properties read as CSS lengths | `ModalPanel` |
| `width: auto` in a flex box | Max-content, unbounded, then min(that, room), within min/max | `AlertPanel` |
| A slotted child with no height, in a panel | Collapses; `VerticalAlignment="Stretch"` fills | Text's background: `Grid` in a `Border` |
| `::slotted(ion-foo:not(:first-child))` | `c\|Host > :is(Panel) > c\|Foo:not(:nth-child(1))` | a panel stands for the slot |
| `ion-foo.ion-color .ion-inherit-color` | `c\|Foo:ion-color c\|Bar`, `Foreground` from `$parent[Control].(TextElement.Foreground)` | after `:ion-color` |
| `--ion-safe-area-top` | `Avonic.SafeAreaTop` (`double`), 0; `AvonicApp` fills them while `TopLevel.AutoSafeAreaPadding` is off | `Css.SafeAreaBox` adds them, RTL-aware |
| `requestAnimationFrame`, `readTask` | `AvonicConfig.RequestFrame` | `TestClock` runs it at 16 ms |
| Ionic's global config (`config.get('foo')`) | A static property on `AvonicConfig`, read when Ionic reads it: in `render()`, at the first attach and each change of a prop; as a prop's default, in the constructor, at style priority, so an app's value wins; in `componentWillLoad` or `componentDidLoad`, once, on the first load, through `ConfigOnLoad<T>` made in the constructor: `AtStylePriority`, or `IfUnset` (`SetCurrentValue` if the prop isn't set) where clearing it later must give Ionic's `undefined`. A spinner key is a `ConfigSpinner?`: null is not set, so the fallback applies; `ConfigSpinner.None` is Ionic's `null`, returned as it is | `toggleOnOffLabels` → `AvonicConfig.ToggleOnOffLabels` (constructor); `tabButtonLayout` (first attach, style priority); `infiniteLoadingSpinner` (first attach, `IfUnset`: cleared, no spinner); `refreshingSpinner` (first load, `IfUnset`); `menuIcon` (render: first attach and each prop change) |
| `overflow: hidden` on a scroller's y axis | `Hidden`, input blocked; not `Disabled`, which resets the offset | `ScrollY="False"` |
| `position: absolute`, no inset, on a slot's child | Its alignments at style priority; a slot of many: an overlapping `Panel` | `slot="fixed"` |
| `--foo`, default per host class | Key `<b:CssUnset />`; the default an `Avonic.<Name>.Md.*` key, `Css.Var`'s last | `Avonic.Button.Md.BackgroundHoverOpacitySolid` |
| `color` on a shadow part | `TextElement.Foreground` on the part, else the host's `Foreground` | `.button-native` |
| `overflow: hidden` beside `box-shadow` | A clip part in the `Border`, as its `ClipToBounds` clips its shadow; host clip off | `PART_Clip` |
| `line-height: 1` | `TextBlock.LineHeight` as `Css.Em`, `ClipToBounds="False"`, half the leading as a margin | `Css.HalfLeading` |
| `text-transform` | A property, applied by the template's converter | `TextTransform` |
| `border-radius` in `%` | A key of `CornerRadius`, number or CSS string, via `BorderRadius.ToCornerRadius`, `.ToClip` (`.VarToCornerRadius` for a fallback); physical in RTL | `ion-avatar` |
| `object-fit: cover` | `Stretch="UniformToFill"` | `::slotted(img)` in `ion-avatar` |
| A shape drawn by animated SVG | Drawn in code from its config on `AvonicConfig`'s clock | `ion-spinner` |
| `createGesture`, `GESTURE_CONTROLLER` | `Gesture.Create`, `GestureController.Instance`; capture is pointer capture | `IonGestureCaptured` |
| An overlay (`present`, `dismiss`) | Derives from `AvonicOverlay`; what some have is a protected override | `BackdropDismissEnabled` |
| `createAnimation()` | `AvonicAnimation.Create()`; CSS values as strings, `var()` read by the builder | `.FromTo("opacity", 0.01, backdropOpacity)` |
| `Promise<T>` of an overlay | `Task<T>` completed on the dispatcher, continuations asynchronous | `OnDidDismiss()` |
| An overlay's `willPresent` etc. | On `AvonicOverlay`; a control's own via the protected `ControlWillPresentEvent` etc., raised first | `IonModalWillPresent` |
| An inline overlay (`isOpen`, `trigger`) | Moved to the host while presented (`InlinePlacement`); `DataContext` kept, page `Styles`, `Resources` not | `AvonicModal` |
| A prop naming an element by id | The `Name` in the nearest name scope, then outward, when Ionic reads it | `AvonicDatetimeButton.Datetime` |
| One `part` on several elements | A `PART_` name each, the part a style class | `PART_DateButton`, class `native` |
| A prop typed `bool` or a function | A struct converting from both; `TypeConverter` from `True`/`False` | `ModalCanDismiss` |
| An overlay button's `handler` (`false` keeps it open) | `Func<…>` on the button's data, awaited by `OverlayHandler.Run` | `AlertButton.Handler` |
| An interface's `htmlAttributes` / `attributes` (spread on an element) | A dictionary, with only the keys that map to automation or a property read; others ignored and documented. Each value read as Stencil writes it, through `OverlayAttributes`: an attribute (`aria-label`, `maxlength`, `readonly`) is none for `false` and null, `""` for `true`, JavaScript's `String()` otherwise, and a boolean attribute is there for any of those; `id`, a property, is `"true"` on a part and `""` on the host; `disabled`, a button's property, by `AlertClasses.IsTrue` | `AvonicAlert.HtmlAttributes`, `AlertButton.HtmlAttributes`, `AlertInput.Attributes` |
| `interfaceOptions` | `IReadOnlyDictionary<string, object?>` set by property name (`PropertiesByName`); the rest logged | `AvonicSelect` |
| Work at `willPresent` needing the overlay shown (focus) | Posted from `WillPresent`; the overlay shows just after | `AvonicSelect` |
| An `async` method locking before its events, called in another's event | `Dispatcher.UIThread.Post` it, so its events come after | `AvonicPopover` |
| A per-call argument a base method lacks | An `AsyncLocal` keyed by the control, set around the base call for its hook | `AvonicPopover.Present` |
| `getBoundingClientRect`, `clientX` | Top-level coordinates (`TransformToVisual`), left to right even in RTL | `PopoverPanel` |
| `ionBackButton` | `HardwareBackButton.IonBackButtonEvent` on the `TopLevel`, `BackButtonEventArgs.Register` | an overlay's 100 |
| A native plugin's window event (`keyboardDidShow`) | A routed event on the `TopLevel`, from `InputPane` | `KeyboardAssist` |
| A text node beside slotted elements | Not counted for `:nth-child` (`IChildIndexProvider`) | `AvonicChip` |
| A host wrapping every item in a slot | `ContentTemplate` cleared on the slot for a control | `AvonicChip` |
| A CSS transition on a value the control computes | `Animation/CssTransition`, internal, with the timing function: on `AvonicConfig`'s clock, from the value shown, with CSS's reversing shortening factor through the timing function, and none before the control's first frame | `AvonicProgressBar` (`150ms linear`); the sliding item's `cubic-bezier(0.36, 0.66, 0.04, 1)`; the accordion's `max-height` |
| `cubic-bezier(…)` | `CubicBezierEasing`, `{a:CubicBezier …}` in XAML; not `Easing="0.4,0,0.2,1"` (`SplineEasing`, 2e-3 out) | the ripple |
| `display: none` stopping CSS animations | Stop at a hidden frame; from 0 once the hidden chain shows (`HiddenChainWatcher`), not if shown by the next frame | `AvonicProgressBar` |
| `IntersectionObserver`, no `rootMargin` | `EffectiveViewportChanged` while waiting, edges counting; arrange at start, `HiddenChainWatcher`, recheck on resize | `AvonicImg` |
| `IntersectionObserver` with a threshold, observing another element for good (`datetimeActive`) | A check on each layout pass of the window (`LayoutUpdated`, which a scroll, a present, a dismiss and a hide cause): the element in the same top level, effectively visible, and the threshold's share of its box inside the window and every ancestor that clips. A render transform alone isn't seen | `AvonicDatetimeButton` |
| An `<img src>` | `AvonicImg.Loader`, off the UI thread: `http(s)`, `data:`, `avares:`, `file:`, paths; tests replace it | `ion-img` |
| An `<img>` larger than it's shown | Decoded at the size shown (`ImgDecodeSize`, `ImgPicture`), and again when it's shown larger, unless `AvonicConfig.ImgDecodeToSize` is off | `ion-img` |
| A component Ionic deprecates for the browser's own | Kept, Ionic's names, not `[Obsolete]`, unless Avalonia or .NET does it; status ends `kept:` ([ADR 0004](docs/decisions/0004-keep-what-the-browser-does.md)) | `ion-img` |
| An `<img>` with no picture | Parts shown when Chromium shows its own; the icon as theme path data over an empty inline space | `PART_Broken` |
| `background-position` animated on a repeating gradient | A part a tile wider, moved by `RenderTransform`; physical in RTL | `PART_Shimmer` |
| `height: inherit` | `Height` bound to `$parent[Control].Height` in the theme | `AvonicSkeletonText` |
| `border-radius: inherit` | `$parent[Control].(Border.CornerRadius)`; 0 under a panel | `AvonicSkeletonText.RadiusOrInherit` |
| `::slotted(ion-foo)` in another control's CSS, when the style budget is tight | A pseudoclass the child works out from its `Parent` when it's attached, costing nothing elsewhere. A rule on it in the child's own `ControlTheme` beats an app's plain style (a pseudoclass is an activator), where `::slotted` loses; so what an app restyles, the control gives at style priority through a `StyleValue` bound before it's styled, and a part through a type of its own that binds it in its constructor | `AvonicImg`'s `:in-avatar`: `object-fit: cover` from the control (`ImgNativeImage`), so an app's plain style wins; the clip to the radius a theme rule |
| `::slotted(ion-icon) { font-size }` that changes with the host's state | `AvonicIcon.SlotFontSize`, set on the host per state by its own `ControlTheme`; an icon that is its logical child takes it at style priority, through a binding made before the icon is styled, so an app's plain style still wins. Not a pseudoclass rule in the icon's `ControlTheme`, which beats an app's plain style | `AvonicFabButton`, per state and `:in-list` |
| Vertical margins between blocks collapse | Not in Avalonia: a `StackPanel` adds both. Record it; an app sets one side | `AvonicSkeletonText` |
| A slot order unlike the DOM's (flex `order`) | Slots in visual order, each a tab group, `TabIndex` in DOM order, in a `KeyboardNavigation.TabNavigation="Local"` container | `AvonicToolbar` |
| A mutable prop the user changes (`checked`) | A `StyledProperty`, two-way by default, set from input with `SetCurrentValue` | `AvonicCheckbox.Checked` |
| A `@State` that styles the host (`checked`) | A pseudoclass and the automation peer, with no public property | `AvonicRadio`'s `:checked` |
| An `@internal` event between two of your controls (`ionValueChange`) | An internal CLR event | `AvonicRadioGroup.ValueChanged` |
| A prop whose name an Avalonia member already has | `<Control><Prop>`, as for `name` | `swipeGesture` → `SegmentSwipeGesture` |
| `role="checkbox"`, `aria-checked="mixed"` | A peer with `IToggleProvider`: `On`, `Off`, `Indeterminate`; `Toggle` is a click | `AvonicCheckbox` |
| `aria-required`, `aria-describedby` | `AutomationProperties.IsRequiredForForm` at style priority; the peer's `GetHelpTextCore`, raising `HelpTextProperty` when it changes. A text field sets `IsRequiredForForm`, `HelpText` and `Name` on its native `TextBox` through `NativeFieldAutomation`, bound in the field's constructor, before its styles, so an app's style wins; a plain `TextBox` in an app's template is bound when found, after its styles, which then lose | `AvonicCheckbox`; `AvonicInput`, `AvonicTextarea` |
| `ion-touched`, `ion-invalid`, set by the app | Style classes of the same name, followed through `Classes.CollectionChanged` | `AvonicCheckbox` |
| A binding's validation errors (no Ionic member) | `enableDataValidation: true` on the value property, and `Behaviors/ValidationErrors`: `Follow` in the static constructor (class handlers, which see an `ErrorConverter`'s errors, not the raw ones), `ShownText`, and `HelpText` in the peer, as Avalonia's default hands on the raw errors. The themes' `.ion-touched.ion-invalid` rules also match Avalonia's `:error`; no class is added, and the template isn't wrapped in `DataValidationErrors`, which draws a second text. `ShownErrorText`, read-only, where a template shows it: `ErrorText`, or where it's null or empty the first error's, an exception's `Message`. For a password or a code, `ShownText`'s `masked: true`, asked again when `Type` changes: a failed conversion then gives no text, as Avalonia's quotes what was typed | `AvonicInput`, `AvonicSelect`; `AvonicInputOtp`, with no text; `AvonicSearchbar`, a ring and an icon, as Ionic has no look for it (#454); `AvonicRange`, with no look (#379) |
| `[slot=start]` on the host, read by its own CSS | `:slot-start`, `:slot-end`, from the name of the presenter it's in | `AvonicCheckbox` |
| A CSS transition in the theme, not run by a first style | The theme's `Transitions` under `:drawn`, set from the control's first frame | `AvonicCheckbox` |
| `labelPlacement`, `justify`, `alignment` on a form control | `LabelledControlPanel` as `PART_Wrapper`, enums by name (`FromControl`) | `AvonicCheckbox` |
| `opacity` on a control whose parts overlap | `OpacityMask`, a solid brush at that alpha, not `Opacity` | `AvonicToggle` disabled, 0.38 |
| `isRTL(el)`, `isEndSide(side, el)` | The control's `FlowDirection`, inherited as `isRTL` reads the nearest `dir` | `AvonicItemSliding` |
| A native `<input>` | `NativeTextField`: `Value` syncs on `Text`'s change, not the posted `TextChanged`, so only user edits raise input | `AvonicInput` |
| Avalonia's text presenter bringing its caret into view whenever the caret moves (Chromium reveals it only for focus and the user's edits, caret moves and compositions), and asking for nothing on focus | `CaretStaysOutOfView` on the field's `TextBox`: the caret's `RequestBringIntoView` is handled while the box isn't keyboard-focused, and while its text and caret are still what a value set in code wrote (`FromCode` around the write, not around what a control writes during the user's edit) until the user changes them; a request for the box itself goes on (`BringIntoView()`, automation, a scroller on focus); by the field's state, not by timing (Avalonia raises it at once, or posted at `AfterRender`). `Follow(box, oneLine)` handles it at the template's `PART_TextPresenter`, following each template, so the field's own scroller doesn't act on it either, and keeps Chromium's own scroll: focus that isn't a click (Tab, code, a label, an item) brings the caret into view in the field's own scroller and then in each around it that scrolls on focus (`BringIntoViewOnFocusChange`), which shows it in a textarea taller than the page; not a selection, nor for the focus a window gives back; a one-line field goes back to its start on blur. `Attach(box, box)` where the box has no scroller | `NativeTextField` and `TextareaNativeInput` follow theirs (input and searchbar one-line); `InputOtpBox` attaches at the box (#328, #332, #337, #340) |
| A text field's selection when it loses focus (Chromium keeps it, unpainted) | `KeptSelection.Keep(box)`, in the field's constructor so that an app's style wins: `ClearSelectionOnLostFocus` and `IsInactiveSelectionHighlightEnabled` off at style priority, the highlight shown again while the field's own menu is open or its window isn't active. A new value in code collapses it | `InputNativeInput`, `TextareaNativeInput`, `InputOtpBox`; `NativeTextField` for the searchbar's `TextBox` |
| An `<input>` as wide as its `size`, 20 (`width: auto` on the host) | `InputNativeInput` wants Chromium's width, `ceil(ceil(20 × x) + round(xMax − xMin) − x)`, `x` the `x` glyph's advance and `xMax − xMin` from the font's `head` table, at most what's available. A `<textarea>` there is as wide as its default `cols`, 20, by the `rows`, `cols` row. Both are `width: 100%`, so compressible: `MinContent` gives an `IInputHost`'s `TextBox` only its box, and an `AvonicSearchbar`'s | `AvonicInput` in an item's start or end slot; `AvonicTextarea` |
| `<label for>` around a control | `NativeButton` with no keys on the host; a click through other focusable content does nothing | `AvonicInput` |
| `pointerdown` with `preventDefault()`: a button that takes no focus | `Behaviors/KeepFocus.During(e)` in an ancestor's tunnel handler | `AvonicInput`'s clear button |
| `mousedown`, `touchstart` with `preventDefault()`, `stopPropagation()`, acting at once | The host's `PointerPressed` tunnel handler on the part: handle, act; not if an ancestor handled it | `AvonicSearchbar`'s cancel |
| A part name parts carry in a state (`part="header expanded"`) | A pseudoclass on the host | `ion-accordion`'s `expanded` → `:expanded` |
| `max-height` animated, `overflow: hidden` | A `Decorator` clipping its child at full height; `MaxHeight` eased by a `CssTransition` | `AccordionContentClip` |
| A container setting its children's props (`breadcrumb.active = true`) | `SetCurrentValue`: an app reads it back; a later style or binding wins | `AvonicBreadcrumbs` |
| `slotchange` | Posted once for any number of changes, after the first attach; changes while detached count | `AvonicBreadcrumbs` |
| A margin as a percentage of the host's width (`calc(100% + 10px)`) | A host panel places the child; the fixed part is its `Margin` in the theme | `FabPanel` |
| `visibility: hidden` | Transparent, scaled by the theme; hit test, focus, click off at style priority; offscreen to automation | `AvonicFabButton` in a closed list |
| `background-clip: padding-box` beside a `box-shadow` | Default `BackgroundSizing` (`InnerBorderEdge` drops the shadow); an uneven border: the shadow on its own `Border` | `AvonicFabButton` |
| `z-index` over something outside the parent | `ZIndex` sorts siblings only: set it on the ancestor that is one | an edge `AvonicFab` over `AvonicHeader` |
| `scrollTo({ behavior: 'smooth' })` | `Animation/SmoothScroll`: √distance / 60 s, `cubic-bezier(0.42, 0, 0.58, 1)` | a picker column |
| A DOM `scroll` listener | `ScrollViewer.Offset` changes, checked at the next `AvonicConfig.RequestFrame`; not `ScrollChanged`, raised by extent and viewport too | `AvonicInfiniteScroll` |
| Reading `scrollHeight`, `offsetHeight` (a forced reflow) | `UpdateLayout()` first, then `Extent`, `Bounds` | `AvonicInfiniteScroll`'s checks |
| Many `::slotted` rules by host state, budget tight | Inheriting attached properties the host's theme sets per state; one rule per kind of child in `Styles/` | `TabButtonPanel.IconMargin` |
| A CSS variable a child inherits from its host (`--color` on `ion-tab-bar`) | The child's key unset, falling back to the host's | `Avonic.TabButton.Color` |
| A number-or-object union (`number \| { lower, upper }`) | A struct of Ionic's name, a `TypeConverter` from text and a number, Ionic's reading of each form | `RangeValue` |
| Per-item elements `render` makes, each a part | A part drawing them, a brush per part; given input, focus or separators, own types and `ControlTheme`s, the host's state as pseudoclasses | `RangeTicks`; `InputOtpBox` |
| `::slotted(ion-icon[slot])` on a host with slots | A host pseudoclass from each slot's content, read by its own `ControlTheme`, not `Styles/` | `AvonicRange`'s `:start-icon` |
| `rows`, `cols`, `autoGrow` on a `<textarea>` | A `TextBox` that measures `Rows` lines of its line height (2 when unset), and with `AutoGrow` as many lines as its text has, never fewer; width `ceil(Cols × c) + 4`, `c` the `x` glyph's advance, or that rounded when it rounds up, which shows when the host is as wide as its content; `AutoGrow` drops the 4 (`overflow: hidden`) and widens to its longest line | `TextareaNativeInput` |
| `line-height: normal`, where lines add up | Chromium's, through `Css.NormalLine`: the font's ascent, descent and line gap, each rounded, the gap shared as half-leading, its larger half below; at style priority on the text box, so an app's style wins and an inherited value doesn't. In a theme, `Css.NormalLineHeight` on the text's font family, weight and size, never the number Roboto gives, which cuts a taller font's text (#418) | `TextareaNativeInput`; `AvonicLoading.NormalLineHeight` |
| `display: flex; justify-content: center; gap`, a shrinking `width` basis | `FlexRow`: `Spacing`, centred content, `FlexRow.FlexBasis` (a `Width` can't shrink) | `ion-input-otp`'s group |
| `setTimeout(fn, ms)` | `AvonicConfig.Schedule`, internal, on the test clock; frames (`16 * 4`) are still ms | the searchbar's clear |
| A native `change` event (Enter, blur) | Only after a user's edit changing the text since focus or the last change; on blur, before the blur event | `AvonicSearchbar` |
| `box-shadow` | The token holds Ionic's CSS as the `.md.css` has it, through `{b:CssShadow}` (`Behaviors/CssShadowExtension`), which reads CSS's syntax and converts each blur `B` to Avalonia's `1.8426 B − 1.6399` (0 below 0.89); `CssBoxShadow.Parse` in code. Offsets and spread are CSS's already | `<b:CssShadow x:Key="Avonic.Card.BoxShadow">0 3px 1px -2px rgba(0, 0, 0, 0.2), …</b:CssShadow>`; `Value="{b:CssShadow none}"` ([docs](docs/infra/box-shadow/README.md)) |
| A class a container puts on a child | A pseudoclass on the child, styled per type; shared z-index and shadow from the container | `:reorder-selected` |
| An inline `style.transform` on a child | `RenderTransform` eased by `CssTransition`, at `Animation` priority (the app's value returns) or local, cleared at rest | `AvonicReorderGroup` |
| A module-level singleton (`let openSlidingItem`) | A static, one per process | `AvonicItemSliding`'s open item |
| `padding-left: 100%` on a flex item, transitioned | A `Decorator` in the item's template adding the width, set by the container each frame | `ItemOptionExpander` |
| `progressStart`/`Step`/`End` from a gesture | `AvonicAnimation.ProgressStart`/`Step`/`End`, as `animation.js` | `AvonicModal`'s sheet |
| `progressStep` on what `AvonicAnimation` can't drive | A pure step-to-frame function, pinned to Chromium by tests, applied at `Animation` priority; cleared at `destroy()` | `RefresherPullFrame` |
| A vertical gesture in a vertical scroller | `GestureConfig.ReleaseAgainstDirection`: a drag the other way is released at the threshold, before capture, and scrolls | `AvonicRefresher` |
| A drag the other way that acts only sometimes | `GestureConfig.ReleaseAgainstDirectionWhen`, read at the move | the modal's sheet |
| `.ion-page` with an animated `max-height` | `ModalPagePanel`: the child at the top, up to its `MaxHeight`, not centred | `AvonicModal` |
| `touchstart` with `stopPropagation()` | `Gesture.StopsTouchStart`, internal: a touch or pen press inside starts no outer `Gesture`; a mouse press does | `AvonicPicker` |
| `findClosestIonContent`, `getScrollElement` (`utils/content`) | `ContentUtils`, internal, in `Controls/Content/`: the closest `AvonicContent` or control with `AvonicContent.ScrollHostClass`, from the control itself; its `ScrollViewer`: the content's, the host if it is one, or the nearest one on the way up to it | `AvonicInfiniteScroll`; `AvonicRefresher`: `FindScrollHost` (`querySelector('.ion-content-scroll-host')`) and `GetScrollElementWithin`, looking again after each layout until it's there ([docs](docs/components/ion-refresher/README.md)) |
| `scroll-snap-type: y mandatory` | An `IScrollSnapPointsInfo` panel, a point per option's centre, `Mandatory`; the control handles the wheel | `PickerColumnPanel` |
| `elementsFromPoint` at a scroller's centre | The child whose box holds the centre; none if disabled | `AvonicPickerColumn.OptionAtCentre` |
| An opt-in global CSS file (`typography.css`) | A `ResourceDictionary` in `Css/` the app merges; per-type rules as `ControlTheme`s, so a host's global style beats them | `Css/Typography.axaml` |
| A value a host's rule leaves to an opt-in file | A key the rule reads, Chromium's value without the file; the file sets it | `Avonic.Label.HeadingLineHeight` |
| `startInputShims` | `InputShims`, from `AvonicApp`; `AvonicContent.KeyboardOffset` at animation priority as `--keyboard-offset` | Android, iOS, Windows |
| A config default by platform (`needInputShims()`) | `AvonicConfig`'s platform helper via `InputShims.IsPlatform`, which tests replace | `AvonicConfig.InputShims` |
| A desktop scroll bar, by config | `AvonicContent.ScrollBars` (default `AvonicConfig.ContentScrollBars`): docked `ScrollBar`s taking width, not the indicator | #175 |
| A press on a native scroll bar | Starts no `Gesture` | `Gesture.IsStoppedOnTheWay` (#175) |
| `createItemMultipleInputsObserver` | `ItemMultipleInputsObserver`, internal, while attached: watches the item's pseudoclasses; reports a control in a wrapper | `AvonicCheckbox` |
| `overflow: hidden` sparing the element's own `box-shadow` | A padding-box `Clip` on the part inside: `AvonicItem.PaddingBoxClipConverter` | `.item-inner` |
| `::after` focus indicator on `.ion-focused` | `PART_Focus`, shown by `:ion-focused`; negative margins; host `ClipToBounds` off | `AvonicCheckbox` |
| `Intl.DateTimeFormat`, `Intl.RelativeTimeFormat` (a locale's names, order, digits, hour cycle) | .NET's `CultureInfo` through `Controls/Datetime/DatetimeIntl`, internal: the locale's pattern that has the fields asked for, the others dropped with their literals, each field written by Avonic (hour cycles `h11`/`h24`, narrow days from `ShortestDayNames`, native digits where `DigitSubstitution` isn't `None`); `locale="default"` is `CultureInfo.CurrentCulture`; what differs from Chromium listed in `DatetimeIntlTests.Gaps` | `AvonicDatetime` ([docs](docs/components/ion-datetime/README.md)) |
| An ISO 8601 date string | Parsed by Ionic's regex: wall clock as written, zone dropped and not written back; no `DateTime` | `AvonicDatetime.Value` |
| `string \| string[]` | A struct: `TypeConverter` from text, a list, and `DateTime`, `DateOnly` and `TimeOnly` by their digits, implicit from each; `ToString()` Ionic's joined form. A value the bound type can't hold comes back from `ConvertTo` unconverted, as a reflection binding doesn't catch a converter's exception | `DatetimeValue`: `AvonicDatetime`'s `Value`, `Min`, `Max` |
| A host's variable passed to a child's (`--wheel-highlight-background`) | Copied while set into the child's `Resources` under its key; not a nested `/template/` selector | `AvonicDatetime`'s wheels |
| A block host, `width: auto` with `max-width` | `MaxWidth`, `HorizontalAlignment="Left"`, measured to the whole line | `AvonicDatetime`'s `size="fixed"` |
| `scroll-snap-align: none` on a page | Left out of the snap points; a swipe to it snaps back | `DatetimeCalendarBodyPanel` |
| `!important` inline style from a prop | Local values, cleared when the prop gives none | `DatetimeCalendarDay` |
| An animation builder's inline style set first | A local value on the part, set by the `Md*Animation` builder; the animation beats it; it stays after dismiss | `AvonicToast` |
| `white-space: var(--white-space)` | A string key read by `ToastContent.WhiteSpaceText`, `.WhiteSpaceWrapping` | `AvonicToast`'s message |
| A `tabindex="0"` part in a `tabindex="-1"` host, which Chromium skips | A tab stop (`docs/infra/ionic-issues.md`) | `AvonicToast`'s buttons |
| A component to build (`NavComponent`: a tag name, an element, a framework's function, a `ViewController`) | `object?` with Avalonia's forms, in order: a `Control` as it is; a `Type` of control, made when it's needed; a `Func<Control>`, called then; the container's own view type; anything else a view model, built by `FindDataTemplate` from the control (an app's view locator), with the object as its `DataContext` | `AvonicNav`'s pages, `AvonicNavLink.Component` (#130), `AvonicTab.Component` (#456), through `Behaviors/ComponentBuilder` |
| `componentProps` (`Object.assign(el, props)` before the element is attached) | `IReadOnlyDictionary<string, object?>`, each key the built control's Avalonia property in camelCase or PascalCase, else its public settable CLR property (reflection: trimming can strip one the app never uses), a string converted as XAML would, before it's added; what it can't set ignored and logged (`Behaviors/PropertiesByName`, as `interfaceOptions`) | `AvonicNav`'s `NavProps` |
| Lifecycle events on a child a container made | `Direct` routed events on the container's type, raised on the child; `Add<Name>Handler` helpers | `AvonicNav.IonViewWillEnterEvent` |
| `opacity` animated on overlapping parts | `AnimationGroupOpacity.IsEnabled`: a group `OpacityMask` | `AvonicNav`'s pages |
| A Stencil method called before `componentDidLoad` | Queued until first attach, after the load's own work | `AvonicNav` before `Root` |
| `.can-go-back > ion-header ion-back-button` | Follows its page's `:can-go-back` via the page's `Classes`; the header a logical child or behind panels | `AvonicBackButton` |

Avonic-only additions (touch-target enforcement, extra events) are allowed but live in a separate
"Extensions" section of the control's doc and never shadow an Ionic name.

---

## Rules

1. **Build gate.** `dotnet build Avonic.NoAndroid.slnf && dotnet test Avonic.NoAndroid.slnf` green before every commit.
2. **One control or family per PR**, through every step of `docs/PROCESS.md`. Plan is written before code and reviewed at the PR.
3. **No dead props.** Declared ⇒ works ⇒ has a test that fails without it.
4. **Tests assert Ionic behaviour** (from reading `<name>.js`), not the implementation's own pseudoclasses.
5. **No visual opinion in Components.** No hex colours or `Brushes.*` in Themes outside `Tokens/`.
6. **No emoji or Unicode glyphs as icons.** Icons come from ionicons.
7. **This file is ground truth.** If it says something exists, it exists and works. Aspirations go in `docs/ROADMAP.md`.
8. **Faithful, with deviations explained.** Avalonia doesn't offer every technique html, CSS and JS do, so a deviation it forces is allowed, if it's recorded with its measurement and the reason. It isn't a licence to skip measuring, or to deviate where Avalonia could do it ([ADR 0002](docs/decisions/0002-decisions-from-the-first-swarm.md)), except where Ionic's behaviour is a bug: then Avonic does what Ionic means, recorded in `docs/infra/ionic-issues.md` and the control's comparison ([ADR 0005](docs/decisions/0005-dont-copy-an-ionic-bug.md)).

---

## Attribution & licence

Apache-2.0. Avonic recreates the API, behaviour and Material Design visuals of
**Ionic Framework** (© Ionic, Inc., MIT). It is an independent implementation for AvaloniaUI and
is not affiliated with or endorsed by Ionic, Inc. or the AvaloniaUI team. This attribution appears
in `README.md` and the NuGet package description. The bundled artwork is **Ionicons** (MIT); its
notice ships at `src/Avonic.Components/Icons/LICENSE`. Ionic Framework's MIT notice, for what Avonic ports from it and
the API docs it takes from Ionic's, is at `licenses/ionic-framework/LICENSE`; both ship in the packages.
