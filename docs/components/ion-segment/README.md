# ion-segment, ion-segment-button, ion-segment-view and ion-segment-content

Status: done · [#28](https://github.com/wdcossey/Avonic/issues/28)

`AvonicSegment` is a row of `AvonicSegmentButton`s, one of them checked: the one whose `Value` is the segment's. A tap, a drag of
the indicator, or the keys change it and raise `IonChange`, and the indicator slides over from the last one. Buttons with a
`ContentId` page an `AvonicSegmentView` of `AvonicSegmentContent`s, which a finger can page too, and the segment follows. The design
and the evidence are in [PLAN.md](PLAN.md), and the comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

The reference is Ionic 9.0.11. **Since Ionic 9.0.1** ([#206](https://github.com/wdcossey/Avonic/issues/206)), the guard that enables
a disabled button with a `ContentId` runs once, on the button's first attach, and leaves it disabled when its segment is disabled.
**Since Ionic 9.0.11** (`utils/attribute-controller.js`), an `ion-segment-button`'s `tabindex` moves to its native `<button>`. Here
the host is the focusable element, so there's nothing to move: `TabIndex` and `IsTabStop` on the button are what Tab uses
(`IsTabStop="False"` for a negative `tabindex`, which Ionic leaves on the host), and its peer reads `AutomationProperties.Name` and
`HelpText` when it's asked. Already so before Ionic 9; pinned by `AttributeForwardingTests`
([#207](https://github.com/wdcossey/Avonic/issues/207)).

```xml
<av:AvonicSegment Value="photos" IonChange="OnSegmentChange">
    <av:AvonicSegmentButton Value="photos" ContentId="photos">
        <av:AvonicLabel Content="Photos" />
    </av:AvonicSegmentButton>
    <av:AvonicSegmentButton Value="music" ContentId="music">
        <av:AvonicLabel Content="Music" />
        <av:AvonicIcon IconName="musical-notes" />
    </av:AvonicSegmentButton>
</av:AvonicSegment>
<av:AvonicSegmentView Height="200">
    <av:AvonicSegmentContent Name="photos">…</av:AvonicSegmentContent>
    <av:AvonicSegmentContent Name="music">…</av:AvonicSegmentContent>
</av:AvonicSegmentView>
```

## API

### ion-segment: `AvonicSegment`, an `ItemsControl`

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `color` | `Color` | Its buttons' checked text, indicator and ripple |
| [x] | `disabled` | `IsEnabled` | Writes every button's `IsEnabled`, or its view's, as Ionic writes their `disabled` |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [x] | `scrollable` | `Scrollable` | Buttons at their content's width, scrolling sideways, the checked one centred; no drag |
| [x] | `selectOnFocus` | `SelectOnFocus` | The arrows, Home and End check what they focus |
| [x] | `swipeGesture` | `SegmentSwipeGesture` (`true`) | The drag. Prefixed, as `InputElement.SwipeGesture` is Avalonia's event |
| [x] | `value` | `Value` (`object?`, two-way) | Matched to a button's by `Equals`, as `===`. Null is `undefined` |
| [x] | `ionChange` | `IonChange` (`SegmentChangeEventArgs.Value`) | A user's change only, after the release |
| [x] | `--background` | `Avonic.Segment.Background` | transparent |

Its buttons are its `Items`, as `core.json` lists no slot, or come from its own `ItemsSource`, not a list's inside it
([groups from data](../../infra/groups-from-data/README.md)). Pseudoclasses: `:in-toolbar`, `:in-toolbar-color`, `:scrollable`,
`:segment-activated` (the indicator held).

### ion-segment-button: `AvonicSegmentButton`, an `ItemsControl`

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `contentId` | `ContentId` | The `Name` of an `AvonicSegmentContent`. Such a button is enabled, with a warning, on its first attach, unless its segment is disabled |
| [x] | `disabled` | `IsEnabled` | 0.3, no input, skipped by the keys and the drag |
| [x] | `layout` | `Layout` (`SegmentButtonLayout`, `IconTop`) | `IconTop`, `IconBottom`, `IconStart`, `IconEnd`, `IconHide`, `LabelHide` |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [ ] | `type` | — | Not applicable: HTML form |
| [x] | `value` | `Value` (`object?`) | `ion-sb-N` until set |
| [x] | `native`, `indicator`, `indicator-background` parts | `PART_Native`, `PART_Indicator`, `PART_IndicatorBackground` | Also `PART_Overlay` (`::after`), `PART_Ripple` |

Its label and icon are its `Items`. Pseudoclasses: `:checked`, `:after-checked`, `:segment-button-activated`, `:in-segment`,
`:in-segment-color`, `:in-segment-scrollable`, `:in-toolbar`, `:in-toolbar-color`, `:has-label`, `:has-icon`, `:has-label-only`,
`:has-icon-only`, `:layout-icon-top` and the other five layouts. It's a tab item to automation, selected when checked.

Its 28 CSS variables are `Avonic.SegmentButton.<Name>` keys in `Tokens/Segment.axaml`, listed with their md values in
[PLAN.md](PLAN.md#ion-segment-button-css-variables-28); all are mapped but `--border-style`. `--indicator-transition` is a
`Transitions` whose first transition's `Duration`, `Delay` and `Easing` the segment runs on `AvonicConfig`'s clock.

### ion-segment-view: `AvonicSegmentView`, an `ItemsControl`

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `disabled` | `IsEnabled` | No swiping, 0.3. Its contents' controls are disabled too, which Ionic's aren't: see COMPARISON.md |
| [x] | `swipeGesture` | `SegmentViewSwipeGesture` (`true`) | `false`: no swiping or wheel; code still pages it |
| [x] | `ionSegmentViewScroll` | `IonSegmentViewScroll` (`SegmentViewScrollEventArgs`: `ScrollRatio`, `IsManualScroll`) | On every scroll |

### ion-segment-content: `AvonicSegmentContent`, a `ContentControl`

No props. A page the view's size, scrolling vertically with no bar. Its `Name` is what a button's `ContentId` names.

## Behaviours

Each has a test, in `AvonicSegmentTests`, `AvonicSegmentFamilyTests` and `AvonicSegmentViewTests`; the list with its sources is in
[PLAN.md](PLAN.md#behaviours):

- A tap checks the button under the release, at the checked button's height, with one `IonChange`. A press on the checked button
  holds the indicator, which a drag moves past each edge, never onto a disabled button.
- The indicator slides from the last button's place and width, 250 ms, `cubic-bezier(0.4, 0, 0.2, 1)`.
- The arrows, Home and End move the focus, wrapping, and Enter and Space check; with `SelectOnFocus` the moves check too.
- Not scrollable, columns start at each button's `MinWidth` (90) and grow equally to 360, centred. Scrollable, they're at least their
  content's width, sharing what's left, and the checked one is centred, smoothly when it changes: √distance / 60 s, eased in and out,
  as Chromium.
- With a view: the view jumps to the checked content at load and scrolls to it on every change, with no hit testing until 100 ms
  after; a person's scroll moves the checked button.
- An app's handler of any of the segment's or the view's events that throws is logged (Avalonia's `Logger`, `Error`), and the
  control goes on, as `emit()`'s `dispatchEvent` reports a listener's exception and returns (#360): a click whose `IonChange`
  throws still checks the button and slides the indicator, a drag's release still ends it, a throwing `ionStyle` handler at load
  doesn't stop the segment finding its view, and a throwing `IonSegmentViewScroll` doesn't stop the view's scroll end, so hit
  testing comes back. Avalonia's route stops at it, so the handlers after it on the route aren't called, which the DOM's would
  be; but after a throwing `IonSegmentViewScroll` the view raises it again on the window, where a segment listens for a person's
  scroll, as Ionic's does on `body`; and after a throwing `ionStyle` handler the item or the toolbar around is still told (#440).

## Extensions

- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Value` takes part in
  Avalonia's data validation: an error the view model gives through `INotifyDataErrorInfo`, a setter that throws, or a value that can't
  be converted to the property's type. The segment keeps the user's value when the model rejects it.
  - Ionic gives it no invalid look and no error text, so neither does the theme: style Avalonia's `:error` pseudoclass, and put the text
    beside it, from `DataValidationErrors.GetErrors(segment)`, where an exception's `ToString()` has its stack: show its `Message`.
  - The segment's help text, for a screen reader, is the first error's text (an exception's `Message`), unless the app gives it one. The
    buttons, which take the focus, don't have it, so it depends on the screen reader reading the group. Not tried with one.
  - `DataValidationErrors.SetErrors(segment, …)` sets errors with no binding, such as a server's. An error can stay when the model clears
    it by itself: [Avalonia's](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).

## Known gaps

- **A vertical drag that starts on a segment doesn't scroll the page around it,** as the gesture captures at the press. See
  [COMPARISON.md](COMPARISON.md#deliberate-differences), with the other deliberate differences.
- **`--ion-toolbar-segment-*` aren't mapped,** nor **`--border-style`**.
- **Not tried in a real window or on a device.**
