# ion-input

Status: done · [#24](https://github.com/wdcossey/Avonic/issues/24)

`AvonicInput` is a one-line text field with a label, start and end slots, a clear button, helper and error text and a counter,
in md's three looks: no fill, `Solid` and `Outline`. `AvonicInputPasswordToggle` ([its page](../ion-input-password-toggle/README.md))
goes in the end slot to show or hide a password. The design and evidence are in [PLAN.md](PLAN.md), and the comparison with real
Ionic is in [COMPARISON.md](COMPARISON.md).

```xml
<av:AvonicItem>
    <av:AvonicInput Label="Email" Type="Email" Placeholder="you@example.com" />
</av:AvonicItem>

<av:AvonicInput Fill="Outline" Label="Name" LabelPlacement="Floating" HelperText="As on your card"
                Counter="True" Maxlength="40" ClearInput="True" IonChange="OnNameChange" />

<av:AvonicInput Label="Password" Type="Password">
    <av:AvonicInput.EndContent>
        <av:AvonicInputPasswordToggle />
    </av:AvonicInput.EndContent>
</av:AvonicInput>
```

**Changed in the Ionic 9 migration** ([#203](https://github.com/wdcossey/Avonic/issues/203)): `Autocorrect` is a `bool`, `false`
by default, as Ionic 9.0's `autocorrect` is a `boolean`. It was the enum `InputAutocorrect` (`Off`, `On`), which is gone:
`Autocorrect="On"` becomes `Autocorrect="True"`.

**Changed in the Ionic 9 migration** ([#201](https://github.com/wdcossey/Avonic/issues/201)): a floating label floats for focus or a
value, **no longer for content in a slot**. The start slot sits before the label and the field (`.input-start`), and the end slot
after the clear button (`.input-end`). The field keeps at least 2ch, and the label gives way first. An outline's floating label
moves back over the start slot. The 1 px above a stacked field and the outline's 6 px are gone. This page describes Ionic 9.0.11.

The app can mark it, as in Ionic: add the style classes `ion-touched` and `ion-invalid` (`AvonicInput.TouchedClass`,
`InvalidClass`) to show the error text in the invalid colour, or `ion-valid` (`ValidClass`) for the valid colour.
The error of a binding on `Value` shows by itself, with no classes: see [Extensions](#extensions).

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `autocapitalize` | `Autocapitalize` (`string`) | `TextInputOptions.AutoCapitalization`, or `Uppercase` for `characters` |
| [ ] | `autocomplete` | — | Not applicable: the browser's autofill |
| [x] | `autocorrect` | `Autocorrect` (`bool`) | `TextInputOptions.ShowSuggestions` |
| [x] | `autofocus` | `Autofocus` | Focuses the field when it's loaded |
| [x] | `clearInput` | `ClearInput` | |
| [x] | `clearInputIcon` | `ClearInputIcon` | An icon name or source; null is `close-sharp` |
| [x] | `clearOnEdit` | `ClearOnEdit` (`bool?`) | Null is on for `Password` |
| [x] | `color` | `Color` | The focused highlight |
| [x] | `counter` | `Counter` | With `Maxlength` |
| [x] | `counterFormatter` | `CounterFormatter` (`Func<int, int, string>?`) | |
| [x] | `debounce` | `Debounce` (`int?`, ms) | Delays `IonInput` |
| [x] | `disabled` | `IsEnabled` | |
| [x] | `enterkeyhint` | `Enterkeyhint` | `TextInputOptions.ReturnKeyType` |
| [x] | `errorText` | `ErrorText` | |
| [x] | `fill` | `Fill` (`InputFill?`) | `Outline`, `Solid` |
| [x] | `helperText` | `HelperText` | |
| [x] | `inputmode` | `Inputmode` (`InputInputmode?`) | `TextInputOptions.ContentType`; no `none` |
| [x] | `label` | `Label` | Beats `LabelContent` |
| [x] | `labelPlacement` | `LabelPlacement` (`InputLabelPlacement`) | `End`, `Fixed`, `Floating`, `Stacked`, `Start` |
| [ ] | `max`, `min`, `step` | — | Not applicable: number and date constraints and spin buttons |
| [x] | `maxlength` | `Maxlength` (`int?`) | |
| [ ] | `minlength`, `multiple`, `pattern` | — | Not applicable: HTML form validation |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [ ] | `name` | — | Not applicable: HTML form |
| [x] | `placeholder` | `Placeholder` | |
| [x] | `readonly` | `Readonly` | |
| [x] | `required` | `Required` | `IsRequiredForForm` on the native input, for a screen reader, though nothing in Avalonia 12.1.4 reads it yet; no form validation |
| [x] | `shape` | `Shape` (`InputShape?`) | `Round` |
| [ ] | `spellcheck` | — | Not applicable: no spell checker |
| [x] | `type` | `Type` (`InputType`) | `Email`, `Number`, `Password`, `Search`, `Tel`, `Text`, `Url`; no date or time types |
| [x] | `value` | `Value` (`string?`) | Two-way by default |

### Events and methods

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionInput` | `IonInput` (`InputInputEventArgs.Value`) |
| [x] | `ionChange` | `IonChange` (`InputChangeEventArgs.Value`) |
| [x] | `ionFocus` | `IonFocus` |
| [x] | `ionBlur` | `IonBlur` |
| [x] | `setFocus()` | `SetFocus()` |
| [x] | `getInputElement()` | `GetInputElement()`: the `TextBox`, or null before the input is in a tree |

### Content

| ✓ | Ionic slot | Avonic |
|---|---|---|
| [x] | `label` | `LabelContent`, `LabelContentTemplate` |
| [x] | `start` | `StartContent`, `StartContentTemplate` |
| [x] | `end` | `EndContent`, `EndContentTemplate` |

### Resource keys

Each is in `Tokens/Input.axaml`. `CssUnset` ones fall back as Ionic's do; the fill's own default is an `Avonic.Input.Md.*` key.

| ✓ | Ionic | Key |
|---|---|---|
| [x] | `--background` | `Avonic.Input.Background` |
| [x] | `--border-color` | `Avonic.Input.BorderColor` |
| [x] | `--border-radius` | `Avonic.Input.BorderRadius` |
| [ ] | `--border-style` | — (Avalonia draws solid borders only) |
| [x] | `--border-width` | `Avonic.Input.BorderWidth` |
| [x] | `--color` | `Avonic.Input.Color` |
| [x] | `--highlight-color-focused` | `Avonic.Input.HighlightColorFocused` |
| [x] | `--highlight-color-invalid` | `Avonic.Input.HighlightColorInvalid` |
| [x] | `--highlight-color-valid` | `Avonic.Input.HighlightColorValid` |
| [x] | `--highlight-height` | `Avonic.Input.HighlightHeight` |
| [x] | `--padding-start`, `-end`, `-top`, `-bottom` | `Avonic.Input.PaddingStart`, `PaddingEnd`, `PaddingTop`, `PaddingBottom` |
| [x] | `--placeholder-color` | `Avonic.Input.PlaceholderColor` |
| [x] | `--placeholder-font-style` | `Avonic.Input.PlaceholderFontStyle` |
| [x] | `--placeholder-font-weight` | `Avonic.Input.PlaceholderFontWeight` |
| [x] | `--placeholder-opacity` | `Avonic.Input.PlaceholderOpacity` |

## Behaviours

Each has a test in `AvonicInputTests`, named after its number in [PLAN.md](PLAN.md#behaviours).

- Typing raises `IonInput` with each value; Enter, and leaving the field after an edit, raise `IonChange` once.
- A value set in code raises nothing; an `IonInput` handler can replace what was typed (masking, trimming). It leaves the caret at
  the end, as Chromium does, and doesn't scroll the page to the input, focused or not; focus, typing, a composition and moving
  the caret do ([#332](https://github.com/wdcossey/Avonic/issues/332)). Nor does it scroll the input's own text: an unfocused input
  shows the start of its text, and goes back to it on blur; focus by Tab selects the text and shows its start; focus from code,
  the label or an item brings the caret into view in the field's text, not the page; a click puts the caret where it's clicked
  ([#337](https://github.com/wdcossey/Avonic/issues/337)).
- A selection is kept when the input loses focus, and isn't painted until it has focus again; a new value set in code collapses it.
  It stays painted while the input's own context menu is open or its window isn't active
  ([#340](https://github.com/wdcossey/Avonic/pull/340)).
- `Debounce` raises one `IonInput`, with the last value, after the wait.
- `ClearOnEdit` (on for passwords) clears on the first key that edits, once per focus.
- The clear button shows with a value, clears, raises `IonInput` with `""`, and leaves the field focused.
- A click on the label focuses the field; in an item, so does a tap on the item's padding.
- Ionic 9's start, control and end: a slot doesn't float the label; the field keeps 2ch; an outline's floating label sits over
  the start slot.
- The five label placements, the floating label, the highlight, the solid and outline looks, the notch, round shapes, helper
  and error text, the counter, disabled and read-only, all measured against Chromium.
- The native input is named by the label and described by the helper or error text, and is marked required to automation when `Required`.
- Disabled fades the input as one, at 0.38, through an `OpacityMask` (`Avonic.Input.Md.DisabledMask`), as its parts overlap.
- The clear button and `AvonicInputPasswordToggle` take no focus through `KeepFocus.During(e)`, from an ancestor's tunnel handler:
  every focusable element on the press's path is unfocusable until the press is handled, as Avalonia focuses in a class handler,
  before the element's own handlers.
- An app's handler of any of its events that throws is logged (Avalonia's `Logger`, `Error`), and the input goes on, as `emit()`'s
  `dispatchEvent` reports a listener's exception and returns (#360): an `IonInput` from `ClearOnEdit` that throws still uses up
  the clear for that focus, and a throwing `IonChange` at the blur still blurs it. Avalonia's route stops at it, so the handlers
  after it on the route aren't called, which the DOM's would be.

## Extensions

Not in Ionic's API, but needed by the theme:

- `HighlightBrush`: Ionic's internal `--highlight-color`, which the theme works out per state (focused, a colour, valid, invalid).
- `CounterText`: the counter's text, or null when there's none.
- The converters in `FieldConverters`, which the textarea's and the searchbar's themes share: `Padding`, `BottomPadding`, `Radius`,
  `Sides`, `OutlineStartWidth`, `NotchWidth` and `Or`.
- `InputWrapperPanel`: `.input-control`'s flex box, in a row, a column, or with the outline's label out of the flow; its
  `StartWidth`, `EndWidth`, `LabelSpansSlots` and `StartShift` are Ionic 9's `--internal-start-container-adjustment` and
  `--internal-start-end-container-width`.
- `FieldConverters.LabelTransform`: the label's `translate(X, Y%) scale(S)`.
- `InputNativeInput`: the native `<input>`, a `TextBox` that wants the width Chromium gives 20 characters while the input is
  `width: auto`, in an item's start or end slot: 199 at 16 px Roboto, as measured.
- `IInputHost`, which the input and the textarea implement, for the slotted margins both have.

The input shares its native field with the textarea and the searchbar (`Controls/TextField/`): the value kept in step through
`Text`, `maxlength` 0, the keyboard options, `debounce`, and, with the textarea, the label's activation, automation and counter.

- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Value` takes part in
  Avalonia's data validation, as a `TextBox`'s `Text` does: an error the view model gives through `INotifyDataErrorInfo`, a setter
  that throws, or text that can't be converted ("abc" into an `int`) makes the input look as `ion-touched ion-invalid` do, at once,
  whether or not the user has been in it. It clears with the error. No class is added or removed.
  - `ShownErrorText`, read-only, is the text under the field, and the native field's help text for a screen reader: the app's
    `ErrorText`, or where that's null or empty, the first error's (an exception's `Message`). A template of the app's own binds its
    `PART_ErrorText` to it.
  - Avalonia's text for a failed conversion is a developer's: `Could not convert 'abc' (System.String) to System.Int32.` Give
    `ErrorText`, or reword it with Avalonia's own `DataValidationErrors.ErrorConverter`, which can also drop an error by returning null.
    While `Type` is `Password` that text isn't shown, as it quotes what was typed: the field is red with no text, so give one.
  - `DataValidationErrors.SetErrors(input, …)` shows errors with no binding, such as a server's. The themes read Avalonia's `:error`
    pseudoclass, which an app's styles can too.
  - The sample's page, light and dark: ![](compare/validation-light.png) ![](compare/validation-dark.png)
  - Data annotations on the model need `AppBuilder.WithDataAnnotationsValidation()`, or a model that gives them through
    `INotifyDataErrorInfo`.
- **Selected text** (Avonic's, no Ionic member): Ionic leaves `::selection` to the browser, which draws the system's highlight,
  and Avonic's native text box replaces the base theme's, which set one, so the theme draws it: the caret's colour when focused (a known colour's base, else `--highlight-color-focused`, primary), whether or not the input is valid, at
  `Avonic.TextSelectionOpacity` (0.6, as Android 15's Material fields draw their accent, measured), the text in its own colour
  (`Avonic.TextSelectionColorBrush`, unset). Both keys are in `Tokens/Global.axaml`; set the opacity to 1 and the text colour for
  a solid highlight. `TextSelectionTests` reads it from the frame.

## Known gaps

See [COMPARISON.md](COMPARISON.md#deliberate-differences-and-gaps): a click on the label while focused keeps focus, where
Chromium blurs and refocuses; no date or time types and no number filtering; an icon-only button in a slot keeps its own look;
an app's background and border keys win at rest with a fill, where Ionic's fill wins; outside an item's start or end slot, a
container that sizes to its content gives the input its text's width, where Chromium gives it 20 characters; the notch has no
`max-width`; focus scrolls the page only to bring the field just into view, where Chromium centres it; an inactive window's selection keeps its colour, where Chromium's turns grey; a right press on an unfocused input doesn't focus it; right to left, the caret at the end of a left-to-right value is at the text's end, where Chromium's is at the line's; the label's `max-width` changes at once, where Ionic 9 eases it; bottom text is 1 px taller; a slotted label's text isn't followed live for the screen reader; `Required` is set for automation, but nothing in Avalonia 12.1.4 reads it. Not tried in a real window, with a soft keyboard, or on a device. A form reset from the view model can leave a validation error showing, as on Avalonia's `TextBox`, until the app calls `DataValidationErrors.ClearErrors`: [the case](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).
