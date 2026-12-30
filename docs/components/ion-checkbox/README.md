# ion-checkbox

Status: done · [#20](https://github.com/wdcossey/Avonic/issues/20)

`AvonicCheckbox` is a box with a drawn mark and its own label, which is its content. A click anywhere on it, or Space, toggles it.
The design and evidence are in [PLAN.md](PLAN.md), and the comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

```xml
<av:AvonicCheckbox Content="Remember me" Checked="{Binding Remember}" />

<av:AvonicCheckbox Content="I agree to the terms" LabelPlacement="End" Justify="Start"
                   HelperText="Required to continue" ErrorText="You have to agree" Required="True"
                   IonChange="OnTermsChange" />

<av:AvonicItem>
    <av:AvonicCheckbox Content="In an item" />
</av:AvonicItem>
```

An app marks a field `ion-touched` and `ion-invalid` with style classes, as an Ionic form does, and the error text then replaces the
helper text:

```csharp
terms.Classes.Set("ion-touched", true);
terms.Classes.Set("ion-invalid", !terms.Checked);
```

The error of a binding on `Checked` shows by itself, with no classes: see [Extensions](#extensions).

## API

### Properties

| ✓ | Ionic | Avonic | Type | Default | Notes |
|---|---|---|---|---|---|
| [x] | `alignment` | `Alignment` | `CheckboxAlignment?` (`Start`, `Center`) | null | Cross axis. Set, the checkbox fills its width |
| [x] | `checked` | `Checked` | `bool` | false | Two-way by default. A click sets it with `SetCurrentValue` |
| [x] | `color` | `Color` | `string?` | null | The checked background, border and mark |
| [x] | `disabled` | `IsEnabled` | `bool` | true | Mapping rule |
| [x] | `errorText` | `ErrorText` | `string?` | null | Shown while it has the `ion-touched` and `ion-invalid` classes |
| [x] | `helperText` | `HelperText` | `string?` | null | Shown otherwise |
| [x] | `indeterminate` | `Indeterminate` | `bool` | false | Two-way by default. A click clears it, after `IonChange` |
| [x] | `justify` | `Justify` | `CheckboxJustify?` (`Start`, `End`, `SpaceBetween`) | null | Main axis. Set, the checkbox fills its width |
| [x] | `labelPlacement` | `LabelPlacement` | `CheckboxLabelPlacement` (`Start`, `End`, `Fixed`, `Stacked`) | `Start` | |
| [ ] | `mode` | — | | | Not exposed (ADR 0001) |
| [ ] | `name` | — | | | Not applicable: HTML form |
| [x] | `required` | `Required` | `bool` | false | `AutomationProperties.IsRequiredForForm` |
| [x] | `value` | `Value` | `object?` | `"on"` | In `IonChange` |

### Events

| ✓ | Ionic | Avonic | Args |
|---|---|---|---|
| [x] | `ionBlur` | `IonBlur` | `RoutedEventArgs` |
| [x] | `ionChange` | `IonChange` | `CheckboxChangeEventArgs` (`Checked`, `Value`): from a click, Space, an item's tap or automation, never from code |
| [x] | `ionFocus` | `IonFocus` | `RoutedEventArgs` |

### Content and parts

The default slot is `Content`, the label. With no text in it, the label and its helper text aren't shown.

| ✓ | Ionic part | Template part |
|---|---|---|
| [x] | `container` | `PART_Container` (`Border`) |
| [x] | `label` | `PART_Label` |
| [x] | `mark` | `PART_Mark` (`CheckboxMark`) |
| [x] | `supporting-text` | `PART_HelperText` and `PART_ErrorText` |
| [x] | `helper-text` | `PART_HelperText` |
| [x] | `error-text` | `PART_ErrorText` |

`LabelledControlPanel` (`PART_Wrapper`), shared with the radio and the toggle, lays out the label and the box for each placement, and `CheckboxMark` draws md's tick or bar.
Pseudoclasses for a theme: `:checked`, `:indeterminate`, `:label-placement-*`, `:justify-*`, `:alignment-*`, `:in-item`,
`:slot-start`, `:slot-end`, `:ion-color`, `:ion-focused` (from `FocusVisible`, Ionic's `ion-focused`), and `:drawn` from the
first frame, for the transition. `PART_NativeWrapper` holds the box and `PART_Focus`, the keyboard focus circle.

### Resource keys

| ✓ | Ionic | Key | Type | md default |
|---|---|---|---|---|
| [x] | `--border-color` | `Avonic.Checkbox.BorderColor` | brush | text colour at 0.6 |
| [x] | `--border-color-checked` | `Avonic.Checkbox.BorderColorChecked` | brush | unset: the colour's base, or primary |
| [x] | `--border-radius` | `Avonic.Checkbox.BorderRadius` | `CornerRadius`, number or CSS string | unset: an eighth of the size |
| [ ] | `--border-style` | — | | Not applicable: `Border` only draws solid |
| [x] | `--border-width` | `Avonic.Checkbox.BorderWidth` | `Thickness` | 2 |
| [x] | `--checkbox-background` | `Avonic.Checkbox.CheckboxBackground` | brush | unset: `Avonic.ItemBackgroundBrush` |
| [x] | `--checkbox-background-checked` | `Avonic.Checkbox.CheckboxBackgroundChecked` | brush | unset: the colour's base, or primary |
| [x] | `--checkmark-color` | `Avonic.Checkbox.CheckmarkColor` | brush | unset: the colour's contrast, or primary's |
| [x] | `--checkmark-width` | `Avonic.Checkbox.CheckmarkWidth` | `double` | 3, of 24 units |
| [x] | `--size` | `Avonic.Checkbox.Size` | `double` | 18 |
| [x] | `--transition` | `Avonic.Checkbox.Transition` | `Transitions` | background, 180 ms `cubic-bezier(0.4, 0, 0.2, 1)` |

## Behaviours

- A click anywhere on it toggles it once and raises `IonChange`; Space does on every key down, repeats too; Enter doesn't.
- Clicking an indeterminate checkbox checks it, and clears `Indeterminate` after `IonChange`.
- A tab stop. Disabled: no click, no Space, no focus, label 0.38 and box 0.63, the box as one, through an `OpacityMask`
  (`Avonic.Checkbox.Md.DisabledMask`), as its parts overlap. Restyle it through that key or an `OpacityMask` setter: an app's `Opacity` multiplies with it.
- **Keyboard focus** (Ionic 8.8.17): `ion-focusable` (`FocusVisible.IsEnabled`, at style priority, so an app's style wins) alone or
  in a multi-input item, and not in a single-input item, whose cover draws the row's focus instead. Focused by keyboard, a 36 px
  circle of the primary tint at 0.2 is drawn over the box, centred on it and past the checkbox's own bounds, whatever its colour.
  No focus adorner (`outline: none`). It follows the item turning multi-input or single again, as Ionic's
  `createItemMultipleInputsObserver` does. Its own `ion-focusable` doesn't make the item focusable: see the item's README.
- Label start, end, fixed (100 wide, ellipsis) or stacked (above at 0.75); `Justify` and `Alignment` fill the width.
- Checking draws the mark after 90 ms over 90 ms, and the background eases over 180 ms; unchecking removes the mark at once. Not
  on the first frame.
- In an item it fills the row, with 10 above and below; in a start or end slot it's its own size. The item makes itself
  activatable, and a tap on its padding toggles the checkbox.
- The label shows as soon as text arrives anywhere inside it, and hides when the last goes, with no other change (Ionic 8.8.2 and
  8.8.4's `MutationObserver`).
- Automation: a check box with `On`, `Off` or `Indeterminate`, named by its label, described by the helper or the error.
- The theme's `Transitions` sit under `:drawn`, which the checkbox sets from its first frame, so the first style runs none: a
  transition can't be taken back once it's started.
- An app's handler of any of its events that throws is logged (Avalonia's `Logger`, `Error`), and the checkbox goes on, as
  `emit()`'s `dispatchEvent` reports a listener's exception and returns (#360): a click whose `IonChange` throws still clears
  `Indeterminate`. Avalonia's route stops at it, so the handlers after it on the route aren't called, which the DOM's would be.

## Extensions

- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Checked` takes part in
  Avalonia's data validation: an error the view model gives through `INotifyDataErrorInfo`, or a setter that throws, makes the checkbox
  look as `ion-touched ion-invalid` do, at once, whether or not the user has touched it. It clears with the error. No class is added or
  removed. The checkbox keeps showing the user's choice when the model rejects it, as a text field keeps what was typed.
  - The text shown, and the help text for a screen reader, is the app's `ErrorText`, or where that's null or empty, the first error's (an
    exception's `Message`).
  - A `bool?` that is null can't be converted to `Checked`, so the checkbox opens unchecked with Avalonia's text for it, `Could not convert
    '(null)' (null) to 'System.Boolean'.` Say what it means in the binding: `{Binding Agreed, TargetNullValue=False}`.
  - `DataValidationErrors.SetErrors(checkbox, …)` shows errors with no binding, such as a server's. An app's styles can read Avalonia's
    `:error` pseudoclass, as the theme does. Data annotations need `AppBuilder.WithDataAnnotationsValidation()`, or a model that gives them
    through `INotifyDataErrorInfo`.
  - With no label the text has no place, as Ionic's: the checkbox looks as it did, and only a screen reader has it.
  - The five controls with a look for it, light and dark, headless: ![](../ion-input/compare/validation-controls.png)

## Known gaps

- `aria-invalid` has no Avalonia equivalent.
- A value reset from the view model can leave a validation error showing, as on Avalonia's `TextBox`, until the user changes it or the
  app calls `DataValidationErrors.ClearErrors`: [the case](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).
- The few pixels an `inline-block` line box adds around a standalone checkbox aren't there.
- A standalone label longer than the page ends in an ellipsis, where Ionic's `inline-block` overflows the page with its box off screen.
- A parent that arranges it narrower than it measured it clips the label without an ellipsis.
- Not tried in a real window or on a device.
