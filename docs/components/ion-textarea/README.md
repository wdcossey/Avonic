# ion-textarea

Status: done · [#25](https://github.com/wdcossey/Avonic/issues/25)

`AvonicTextarea` is a multi-line text field with `ion-input`'s label, start and end slots, helper and error text and counter, in
md's three looks: no fill, `Solid` and `Outline`. Its field is `Rows` lines high, or grows with its lines with `AutoGrow`. The
design and evidence are in [PLAN.md](PLAN.md), and the comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

**Changed in the Ionic 9 migration** ([#201](https://github.com/wdcossey/Avonic/issues/201)): a floating label floats for focus or a
value, no longer for content in a slot. The start slot sits before the label and the field, and the end slot after them, at the
top. md's textarea is at least **72 high** in every fill and placement (it was 44, and 56 for floating, stacked, solid and outline),
so 1 and 2 rows look the same. Floating and stacked take 20 above and 6 below. The field keeps at least 2ch, and an outline's
floating label moves back over the start slot. This page describes Ionic 9.0.11.

```xml
<av:AvonicItem>
    <av:AvonicTextarea Label="Notes" Placeholder="Anything else?" />
</av:AvonicItem>

<av:AvonicTextarea Fill="Outline" Label="Comment" LabelPlacement="Floating" AutoGrow="True"
                   HelperText="Be kind" Counter="True" Maxlength="200" IonChange="OnCommentChange" />

<av:AvonicTextarea Label="Log" Rows="6" Wrap="Off" Readonly="True" />
```

The app can mark it, as in Ionic: add the style classes `ion-touched` and `ion-invalid` (`AvonicTextarea.TouchedClass`,
`InvalidClass`) to show the error text in the invalid colour, or `ion-valid` (`ValidClass`) for the valid colour.
The error of a binding on `Value` shows by itself, with no classes: see [Extensions](#extensions).

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `autoGrow` | `AutoGrow` | As many lines as the value, never fewer than `Rows` |
| [x] | `autocapitalize` | `Autocapitalize` (`string`, `"none"`) | `TextInputOptions.AutoCapitalization`, or `Uppercase` for `characters` |
| [x] | `autofocus` | `Autofocus` | Focuses the field when it's first loaded |
| [x] | `clearOnEdit` | `ClearOnEdit` | The first key after focus, Enter included, clears the value |
| [x] | `color` | `Color` | The focused highlight |
| [x] | `cols` | `Cols` (`int?`) | Without `AutoGrow`, the host is as wide as its content; in an item's start or end slot too, with 20 columns when null |
| [x] | `counter` | `Counter` | With `Maxlength` |
| [x] | `counterFormatter` | `CounterFormatter` (`Func<int, int, string>?`) | |
| [x] | `debounce` | `Debounce` (`int?`, ms) | Delays `IonInput` |
| [x] | `disabled` | `IsEnabled` | |
| [x] | `enterkeyhint` | `Enterkeyhint` (`TextareaEnterkeyhint?`) | `TextInputOptions.ReturnKeyType` |
| [x] | `errorText` | `ErrorText` | |
| [x] | `fill` | `Fill` (`TextareaFill?`) | `Outline`, `Solid` |
| [x] | `helperText` | `HelperText` | |
| [x] | `inputmode` | `Inputmode` (`TextareaInputmode?`) | `TextInputOptions.ContentType`; no `none` |
| [x] | `label` | `Label` | Beats `LabelContent` |
| [x] | `labelPlacement` | `LabelPlacement` (`TextareaLabelPlacement`) | `End`, `Fixed`, `Floating`, `Stacked`, `Start` |
| [x] | `maxlength` | `Maxlength` (`int?`) | |
| [ ] | `minlength` | — | Not applicable: HTML form validation |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [ ] | `name` | — | Not applicable: HTML form |
| [x] | `placeholder` | `Placeholder` | |
| [x] | `readonly` | `Readonly` | |
| [x] | `required` | `Required` | Said to a screen reader (`IsRequiredForForm`); no form validation |
| [x] | `rows` | `Rows` (`int?`) | Null is 2 |
| [x] | `shape` | `Shape` (`TextareaShape?`) | `Round` |
| [ ] | `spellcheck` | — | Not applicable: no spell checker |
| [x] | `value` | `Value` (`string?`) | Two-way by default |
| [x] | `wrap` | `Wrap` (`TextareaWrap?`) | `Off` doesn't wrap; `Soft`, `Hard` and null do |

### Events and methods

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionInput` | `IonInput` (`TextareaInputEventArgs.Value`) |
| [x] | `ionChange` | `IonChange` (`TextareaChangeEventArgs.Value`): on leaving the field after a change |
| [x] | `ionFocus` | `IonFocus` |
| [x] | `ionBlur` | `IonBlur` |
| [x] | `setFocus()` | `SetFocus()` |
| [x] | `getInputElement()` | `GetInputElement()`: the `TextareaNativeInput`, a `TextBox`, or null before the textarea is in a tree |

### Content

| ✓ | Ionic slot | Avonic |
|---|---|---|
| [x] | `label` | `LabelContent`, `LabelContentTemplate` |
| [x] | `start` | `StartContent`, `StartContentTemplate` |
| [x] | `end` | `EndContent`, `EndContentTemplate` |

### Resource keys

Each is in `Tokens/Textarea.axaml`. `CssUnset` ones fall back as Ionic's do; md's own default is an `Avonic.Textarea.Md.*` key.

| ✓ | Ionic | Key |
|---|---|---|
| [x] | `--background` | `Avonic.Textarea.Background` |
| [x] | `--border-color` | `Avonic.Textarea.BorderColor` |
| [x] | `--border-radius` | `Avonic.Textarea.BorderRadius` |
| [ ] | `--border-style` | — (Avalonia draws solid borders only) |
| [x] | `--border-width` | `Avonic.Textarea.BorderWidth` |
| [x] | `--color` | `Avonic.Textarea.Color` |
| [x] | `--highlight-color-focused` | `Avonic.Textarea.HighlightColorFocused` |
| [x] | `--highlight-color-invalid` | `Avonic.Textarea.HighlightColorInvalid` |
| [x] | `--highlight-color-valid` | `Avonic.Textarea.HighlightColorValid` |
| [x] | `--highlight-height` | `Avonic.Textarea.HighlightHeight` |
| [x] | `--padding-start`, `-end`, `-top`, `-bottom` | `Avonic.Textarea.PaddingStart`, `PaddingEnd`, `PaddingTop`, `PaddingBottom` |
| [x] | `--placeholder-color` | `Avonic.Textarea.PlaceholderColor` |
| [x] | `--placeholder-font-style` | `Avonic.Textarea.PlaceholderFontStyle` |
| [x] | `--placeholder-font-weight` | `Avonic.Textarea.PlaceholderFontWeight` |
| [x] | `--placeholder-opacity` | `Avonic.Textarea.PlaceholderOpacity` |

## Behaviours

Each has a test in `AvonicTextareaTests`, named after its number in [PLAN.md](PLAN.md#behaviours).

- Typing raises `IonInput` with each value; Enter types a line break. Leaving the field after a change raises `IonChange` once.
- A value set in code raises nothing; an `IonInput` handler can replace what was typed. It scrolls neither the page nor the
  field's own lines to its caret, focused or not; typing does ([#332](https://github.com/wdcossey/Avonic/issues/332)). Focus by
  Tab or from code brings the caret into the field's lines, and into the page's view if the field is taller than the page
  ([#340](https://github.com/wdcossey/Avonic/pull/340)); a click puts the caret where it's clicked; blur keeps the lines where
  they are ([#337](https://github.com/wdcossey/Avonic/issues/337)), and the selection, which isn't painted until the textarea has
  focus again ([#340](https://github.com/wdcossey/Avonic/pull/340)).
- `Debounce` raises one `IonInput`, with the last value, after the wait.
- `ClearOnEdit` clears on the first key that edits, Enter included, once per focus.
- A click on the label focuses the field; in an item, so does a tap on the item's padding.
- `Rows`, `AutoGrow`, `Cols` and `Wrap` size the field as Chromium sizes a `<textarea>`: 19 px a line for 16 px Roboto.
- In an item's start or end slot it's `width: auto`, as wide as 20 columns (164 at 16 px Roboto), or `Cols`, whatever its value.
- The five label placements, the floating label, the highlight, the solid and outline looks, the notch, round shapes, helper
  and error text, the counter, disabled and read-only, all measured against Chromium.
- The native textarea is named by the label and described by the helper or error text, at style priority, so an app's style
  for the field wins.
- An app's handler of any of its events that throws is logged (Avalonia's `Logger`, `Error`), and the textarea goes on, as
  `emit()`'s `dispatchEvent` reports a listener's exception and returns (#360): an `IonInput` from `ClearOnEdit` that throws still
  uses up the clear for that focus, and a throwing `IonChange` at the blur still blurs it. Avalonia's route stops at it, so the
  handlers after it on the route aren't called, which the DOM's would be.

## Extensions

Not in Ionic's API, but needed by the theme:

- `HighlightBrush`: Ionic's internal `--highlight-color`, which the theme works out per state.
- `CounterText`: the counter's text, or null when there's none.
- `FieldConverters.TextareaPlacement` and `FieldConverters.VerticalPadding`, for the theme, beside the input's in `FieldConverters`.
  It also uses `ion-input`'s `InputWrapperPanel`.
- `IInputHost`, which the textarea and the input implement, for the slotted margins both have.
- `TextareaNativeInput`: the native `<textarea>`, a `TextBox` with `Rows`, `Cols` and `AutoGrow`, and Chromium's `line-height: normal`.

The textarea shares its native field with the input and the searchbar (`Controls/TextField/`): the value kept in step through
`Text`, `maxlength` 0, the keyboard options, `debounce`, and, with the input, the label's activation, automation and counter.

- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Value` takes part in
  Avalonia's data validation, as a `TextBox`'s `Text` does: an error the view model gives through `INotifyDataErrorInfo`, a setter
  that throws, or text that can't be converted ("abc" into an `int`) makes the textarea look as `ion-touched ion-invalid` do, at once,
  whether or not the user has been in it. It clears with the error. No class is added or removed.
  - `ShownErrorText`, read-only, is the text under the field, and the native field's help text for a screen reader: the app's
    `ErrorText`, or where that's null or empty, the first error's (an exception's `Message`). A template of the app's own binds its
    `PART_ErrorText` to it.
  - Avalonia's text for a failed conversion is a developer's: `Could not convert 'abc' (System.String) to System.Int32.` Give
    `ErrorText`, or reword it with Avalonia's own `DataValidationErrors.ErrorConverter`, which can also drop an error by returning null.
  - `DataValidationErrors.SetErrors(textarea, …)` shows errors with no binding, such as a server's. The themes read Avalonia's `:error`
    pseudoclass, which an app's styles can too.
  - Data annotations on the model need `AppBuilder.WithDataAnnotationsValidation()`, or a model that gives them through
    `INotifyDataErrorInfo`.
- **Selected text** (Avonic's, no Ionic member): Ionic leaves `::selection` to the browser, which draws the system's highlight,
  and Avonic's native text box replaces the base theme's, which set one, so the theme draws it: the caret's colour when focused (a known colour's base, else `--highlight-color-focused`, primary), whether or not the textarea is valid, at
  `Avonic.TextSelectionOpacity` (0.6, as Android 15's Material fields draw their accent, measured), the text in its own colour
  (`Avonic.TextSelectionColorBrush`, unset). Both keys are in `Tokens/Global.axaml`; set the opacity to 1 and the text colour for
  a solid highlight. `TextSelectionTests` reads it from the frame.

## Known gaps

See [COMPARISON.md](COMPARISON.md#deliberate-differences-and-gaps): `cols` follows Chromium on Windows in a phone viewport, which
Chromium on Android would make wider; a click on the label while focused keeps focus; an icon-only button in a slot keeps its own
look; an app's background, border and top padding keys win where Ionic's host classes would; no `align-self: baseline` in an item;
the notch has no `max-width`; focus brings the field, and in one taller than the page its caret, just into the page's view, where Chromium centres it; the label's `max-width` changes at once, where Ionic 9 eases it; bottom text is 1 px taller. Tried in a real window by `tools/real-window` before Ionic 9 (#201's layout not yet); not with a soft keyboard, or on a device. A form reset from the view model can leave a validation error showing, as on Avalonia's `TextBox`, until the app calls `DataValidationErrors.ClearErrors`: [the case](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).
