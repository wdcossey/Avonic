# ion-toggle

Status: done · [#21](https://github.com/wdcossey/Avonic/issues/21)

`AvonicToggle` is a switch: a track and a handle beside a label, flipped by a click, Space, or a drag on the track. The design
and evidence are in [PLAN.md](PLAN.md), and the comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

```xml
<av:AvonicItem>
    <av:AvonicToggle Content="Wi-Fi" Checked="{Binding WifiOn}" IonChange="OnWifiChange" />
</av:AvonicItem>

<av:AvonicToggle Content="Notifications" LabelPlacement="Stacked" Alignment="Start" Color="success"
                 HelperText="We'll only send what matters" ErrorText="Turn this on to continue" />
```

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `alignment` | `Alignment` (`ToggleAlignment?`) | `Center`, `Start`. Set, the toggle fills the width |
| [x] | `checked` | `Checked` | Two-way by default |
| [x] | `color` | `Color` | The checked track and handle. See the [colour system](../../infra/color-system/README.md) |
| [x] | `disabled` | `IsEnabled` | 0.38, as a group, and a tap goes to what's behind it. A disabled ancestor doesn't add it |
| [x] | `enableOnOffLabels` | `EnableOnOffLabels` | Unset, `AvonicConfig.ToggleOnOffLabels` (`false` by default) when the toggle is made, at style priority, so an app's own value or style wins |
| [x] | `errorText` | `ErrorText` | Shown while the toggle has both style classes `ion-touched` and `ion-invalid` |
| [x] | `helperText` | `HelperText` | Shown otherwise |
| [x] | `justify` | `Justify` (`ToggleJustify?`) | `End`, `SpaceBetween`, `Start`. Set, the toggle fills the width |
| [x] | `labelPlacement` | `LabelPlacement` (`ToggleLabelPlacement`) | `End`, `Fixed`, `Stacked`, `Start` (default) |
| [x] | `value` | `Value` | `"on"`. Carried by `IonChange` |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [ ] | `name` | — | Not applicable: HTML form |
| [ ] | `required` | — | Not applicable: Avalonia's automation can't say it |

### Events

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionChange` | `IonChange` (`ToggleChangeEventArgs`: `Checked`, `Value`), on each flip by the user, a drag's included. Not when `Checked` is set in code |
| [x] | `ionFocus` | `IonFocus` |
| [x] | `ionBlur` | `IonBlur` |

### Content and parts

The default slot is `Content`, the label: a string, or any control. Parts: `PART_Label`, `PART_HelperText` and `PART_ErrorText`
(each with the style class `supporting-text`, Ionic's part on both), `PART_Track` (the drag's element) and `PART_Handle`. Also
`PART_Wrapper` (a `LabelledControlPanel`, shared with the checkbox and the radio), `PART_LabelContent`, `PART_Bottom`, `PART_NativeWrapper`, `PART_IconWrapper`,
`PART_Focus` (the keyboard focus circle) and `PART_SwitchIcon`. Pseudoclasses for a theme include `:ion-focused` and
`:toggle-defers-indicator`.

### Resource keys

| ✓ | Ionic | Key | Type | md default |
|---|---|---|---|---|
| [x] | `--track-background` | `Avonic.Toggle.TrackBackground` | brush | Text colour at 0.39 |
| [x] | `--track-background-checked` | `Avonic.Toggle.TrackBackgroundChecked` | brush | Primary at 0.5 |
| [x] | `--border-radius` | `Avonic.Toggle.BorderRadius` | `CornerRadius`, number or CSS string | 14, clamped to the track |
| [x] | `--handle-background` | `Avonic.Toggle.HandleBackground` | brush | White |
| [x] | `--handle-background-checked` | `Avonic.Toggle.HandleBackgroundChecked` | brush | Primary |
| [x] | `--handle-border-radius` | `Avonic.Toggle.HandleBorderRadius` | as `BorderRadius` | `50%` |
| [x] | `--handle-box-shadow` | `Avonic.Toggle.HandleBoxShadow` | `BoxShadows`: write CSS through `{av:CssShadow}` ([box-shadow](../../infra/box-shadow/README.md)) | md's 1 dp elevation |
| [x] | `--handle-height` | `Avonic.Toggle.HandleHeight` | `double` | 20 |
| [x] | `--handle-max-height` | `Avonic.Toggle.HandleMaxHeight` | `double` | 20: `calc(100% + 6px)` of md's 14 px track |
| [x] | `--handle-spacing` | `Avonic.Toggle.HandleSpacing` | `double` | 0, which the focus circle follows too |
| [x] | `--handle-transition` | `Avonic.Toggle.HandleTransition` | `Transitions` | Transform and background, 160 ms `cubic-bezier(0.4, 0, 0.2, 1)` |
| [x] | `--handle-width` | `Avonic.Toggle.HandleWidth` | `double` | 20 |

A known `Color` beats the two checked keys, as its rule beats the variables in Ionic. `Avonic.Toggle.Md.*` holds what md sets
with no variable: the on/off icon's colours, the disabled fade, and the focus circle's `FocusIndicatorBackground` (text colour at
0.12) and `FocusIndicatorBackgroundChecked` (primary at 0.2).

## Behaviours

Everything is listed and measured in [PLAN.md](PLAN.md#behaviours). In short:

- **A click** anywhere on the toggle flips it, on release, every time. **Space** flips it on key down, and again on each
  repeat. Enter does nothing. `IonChange` fires for each, and not when `Checked` is set in code.
- **A handler** of `IonChange`, `IonFocus` or `IonBlur` **that throws** is logged (Avalonia's `Logger`, `Error`), and the click, the drag or the
  focus goes on, as `emit()`'s `dispatchEvent` reports a listener's exception and returns (#373).
- **A drag on the track** captures 5 px from the press, and then flips the toggle each time it's more than 10 px past the
  capture towards the other side, with `IonChange` each time. The drag focuses the toggle. A click within 300 ms of a drag's end
  is ignored. A drag that starts on the label isn't one, and a mouse still clicks on release.
- **In an item** it fills the row, and a tap on the item's padding flips it. In the start or end slot it has no margin.
- **Label placement**: start is label, then track at the far end; end is track, then label, at the start; fixed is start with a
  100 px label; stacked puts the label above at 0.75 scale. A long label is trimmed with an ellipsis. With no label, the track
  is at the start.
- **Outside an item** it's as wide as its content, unless `Justify` or `Alignment` is set.
- **Helper text** is under the label, at 12 px. With `Classes="ion-touched ion-invalid"`, or an error of the binding on
  `Checked` ([Extensions](#extensions)), the error text replaces it.
- **Transitions:** the handle slides and recolours over 160 ms, and the track recolours over 160 ms. A change of resources that
  leaves the toggle's values as they were doesn't restart them, as CSS starts a transition only when a value changes (#331).
- **RTL** is the toggle's `FlowDirection`: the handle starts at the right, and a drag left turns it on.
- **Automation:** a button with the toggle pattern, named by the label and the helper text, which beats
  `AutomationProperties.Name` as `aria-labelledby` beats `aria-label`, with the hint as its help text, and both announced when
  they change. Toggling it is a click.
- **Keyboard focus** (Ionic 8.8.17): no focus adorner (`outline: none`), and a 36 px circle behind the handle, over the track,
  centred on the handle and moving with it: the text colour at 0.12, the primary at 0.2 when checked, or a `Color`'s base at 0.2.
  The toggle is always `ion-focusable` (`FocusVisible.IsEnabled`, at style priority), so an item around it is focusable too; in a
  single-input item that isn't clickable, `:toggle-defers-indicator` hides the circle and the item draws the row's focus. A
  multi-input or clickable item, and the item changing later, end the deferring.

## Extensions

- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Checked` takes part in
  Avalonia's data validation: an error the view model gives through `INotifyDataErrorInfo`, or a setter that throws, makes the toggle
  look as `ion-touched ion-invalid` do, at once, whether or not the user has touched it. It clears with the error. No class is added or
  removed. The toggle keeps showing the user's choice when the model rejects it, as a text field keeps what was typed.
  - The text shown, and the help text for a screen reader, is the app's `ErrorText`, or where that's null or empty, the first error's (an
    exception's `Message`): `ShownErrorText`, read-only. A template of the app's own binds its `PART_ErrorText` to it.
  - A `bool?` that is null can't be converted to `Checked`, so the toggle opens unchecked with Avalonia's text for it, `Could not convert
    '(null)' (null) to 'System.Boolean'.` Say what it means in the binding: `{Binding Agreed, TargetNullValue=False}`.
  - `DataValidationErrors.SetErrors(toggle, …)` shows errors with no binding, such as a server's. An app's styles can read Avalonia's
    `:error` pseudoclass, as the theme does. Data annotations need `AppBuilder.WithDataAnnotationsValidation()`, or a model that gives them
    through `INotifyDataErrorInfo`.
  - With no label the text has no place, as Ionic's: the toggle looks as it did, and only a screen reader has it.
  - The five controls with a look for it, light and dark, headless: ![](../ion-input/compare/validation-controls.png)

A label with no text, an icon alone, is hidden, as Ionic's `textContent` check hides it, for the toggle and the radio (#155):
[compare/155-empty-label.png](compare/155-empty-label.png), headless, Ionic on the left, from
`AvonicToggleCaptureTests.Empty_Label_Page` and `node tools/ionic-ref/render.js ion-toggle --bare --html '<div style="padding:16px;font-size:16px;display:flex;flex-direction:column;align-items:flex-start;gap:8px"><ion-radio-group value="a" style="display:flex;flex-direction:column;align-items:flex-start"><ion-radio value="a"><ion-icon name="star"></ion-icon></ion-radio><ion-radio value="b">Text</ion-radio></ion-radio-group><ion-toggle checked><ion-icon name="star"></ion-icon></ion-toggle><ion-toggle>Text</ion-toggle></div>'`.

## Known gaps

| Gap | Why |
|---|---|
| A finger flips the toggle 16 px into a drag, where Chromium takes 27 | Chromium holds a finger's moves back for its 15 px slop; Avonic follows Ionic's code. See [COMPARISON.md](COMPARISON.md#deliberate-differences) |
| `required`, `aria-invalid` aren't exposed | Avalonia 12's automation has neither |
| The track's colour mid-transition | Avalonia's `BrushTransition` doesn't blend as CSS does; the ends match. See [COMPARISON.md](COMPARISON.md#gaps) |
| An item that met its toggle disabled doesn't forward a padding tap once it's enabled | `AvonicItem`'s, proposed in the PR |
| With `AvonicConfig.ToggleOnOffLabels` on, clearing an app's own `EnableOnOffLabels` gives the config's `true` back, and a setter in an app's `ControlTheme` loses to it | The config is the toggle's at style priority, as `AvonicSearchbar` takes `BackButtonIcon`. Ionic's `undefined` later shows none, and CSS can't set the prop at all |
| A `Checked` reset from the view model can leave a validation error showing | Avalonia's, as on its `TextBox`, until the user flips the toggle or the app calls `DataValidationErrors.ClearErrors`: [the case](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared) |
| No haptics on a drag's flip | `hapticSelection` is Capacitor's plugin, which does nothing in a browser |
| Not tried in a real window, or on a device | Real-window run queued |
