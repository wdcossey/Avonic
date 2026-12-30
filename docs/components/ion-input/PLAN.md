# ion-input + ion-input-password-toggle — Plan

A one-line text field: a label in one of five placements, an Avalonia `TextBox` as the native `<input>`, start and end slots, a
clear button, helper and error text, a counter, and md's three looks (no fill, `solid`, `outline` with a notch). The password
toggle is a round clear `ion-button` in the end slot that flips the input between `password` and `text`. Measurements are from
real Ionic 8.8.19 in Chromium, md, at 390 px wide, wrapped in `ion-app`, with throwaway Playwright scripts (a mouse and keyboard
in a desktop context; the frame in a mobile one). The commands are at the top of [COMPARISON.md](COMPARISON.md).

**Ionic 9.0.11 (#201).** What `node tools/ionic-diff.js 8.8.19 9.0.11 --show input` changes was read and measured in Chromium on
9.0.11 (`a` to `o` and `s1` to `s8` below are those pages' inputs; the slots page is in COMPARISON): behaviours 11, 13, 20 and 21
changed, and 29 to 32 are new. The rest holds on 9.0.11. `autocorrect` was #203.

## Fidelity checklist: ion-input

`node tools/ionic-api.js ion-input`.

### Props (35)

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `autocapitalize` | `Autocapitalize` (`string`, `"off"`) | Ionic's type is `string`, so it stays one. `on`, `sentences`, `words` → `TextInputOptions.AutoCapitalization`; `characters` → `TextInputOptions.Uppercase`; `off`, `none` and anything else → neither. Avalonia has no words-only mode |
| [ ] | `autocomplete` | — | Not applicable: the browser's autofill. Avalonia has none |
| [x] | `autocorrect` | `Autocorrect` (`bool`, `false`) | → `TextInputOptions.ShowSuggestions`, which is what Android's autocorrect is. A `boolean` since Ionic 9.0 (`autoCorrect: this.autocorrect ? 'on' : 'off'`); it was `'on' \| 'off'`, the enum `InputAutocorrect` here until #203 |
| [x] | `autofocus` | `Autofocus` (`bool`) | The native input takes focus when it's first loaded, as Chromium focuses an inserted `autofocus` element |
| [x] | `clearInput` | `ClearInput` (`bool`) | |
| [x] | `clearInputIcon` | `ClearInputIcon` (`string?`) | An `AvonicIcon.Icon`: a name or a source. Null is md's `close-sharp` |
| [x] | `clearOnEdit` | `ClearOnEdit` (`bool?`) | Null is `Type == Password` |
| [x] | `color` | `Color` | `ColorPalette.ColorProperty.AddOwner`. Only the focused highlight reads it |
| [x] | `counter` | `Counter` (`bool`) | Only with `Maxlength` |
| [x] | `counterFormatter` | `CounterFormatter` (`Func<int, int, string>?`) | An exception falls back to the default text, as Ionic's `try` does |
| [x] | `debounce` | `Debounce` (`int?`, ms) | Delays `IonInput` only, on `AvonicConfig.Schedule`, as `setTimeout`. 0 is still a delay, as in Ionic |
| [x] | `disabled` | `IsEnabled` | Mapping rule |
| [x] | `enterkeyhint` | `Enterkeyhint` (`InputEnterkeyhint?`) | → `TextInputOptions.ReturnKeyType`: `Done`, `Enter` (`Return`), `Go`, `Next`, `Previous`, `Search`, `Send` |
| [x] | `errorText` | `ErrorText` (`string?`) | Shown instead of the helper text while the input has both style classes `ion-touched` and `ion-invalid` |
| [x] | `fill` | `Fill` (`InputFill?`) | `Outline`, `Solid`; null is the default |
| [x] | `helperText` | `HelperText` (`string?`) | |
| [x] | `inputmode` | `Inputmode` (`InputInputmode?`) | → `TextInputOptions.ContentType`, beating `Type`'s: `Decimal` (`Number`), `Email`, `Numeric` (`Digits`), `Search`, `Tel` (`Digits`), `Text` (`Normal`), `Url`. `none` isn't declared: Avalonia can't keep the soft keyboard away from a focused `TextBox` |
| [x] | `label` | `Label` (`string?`) | Beats `LabelContent`, as Ionic renders the slot only when `label` is undefined. `""` still counts as a label, as in Ionic |
| [x] | `labelPlacement` | `LabelPlacement` (`InputLabelPlacement`, `Start`) | `End`, `Fixed`, `Floating`, `Stacked`, `Start` |
| [ ] | `max`, `min`, `step` | — | Not applicable: only for `type="number"` and the date types, as form constraints and the spin buttons, which a phone doesn't show. See `Type` |
| [x] | `maxlength` | `Maxlength` (`int?`) | `TextBox.MaxLength`: typing stops there. Also the counter's limit |
| [ ] | `minlength`, `multiple`, `pattern` | — | Not applicable: HTML form constraint validation, which only sets `:invalid` (`box-shadow: none` in md) and `validity`. Ionic's own validity is the app's `ion-invalid` class |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [ ] | `name` | — | Not applicable: HTML form |
| [x] | `placeholder` | `Placeholder` (`string?`) | `TextBox.PlaceholderText` |
| [x] | `readonly` | `Readonly` (`bool`) | `TextBox.IsReadOnly`; also hides the clear button and the password toggle |
| [x] | `required` | `Required` (`bool`) | `AutomationProperties.IsRequiredForForm` on the native input at style priority, as the mapping rule for `aria-required` says, and as `AvonicTextarea`; form validation isn't here. Nothing in Avalonia 12.1.4 reads it yet ([avalonia-issues](../../infra/avalonia-issues.md)) |
| [x] | `shape` | `Shape` (`InputShape?`) | `Round`; null is the default |
| [ ] | `spellcheck` | — | Not applicable: Avalonia's `TextBox` has no spell checker to turn on |
| [x] | `type` | `Type` (`InputType`, `Text`) | `Email`, `Number`, `Password`, `Search`, `Tel`, `Text`, `Url`: the soft keyboard's `ContentType`, and `Password` masks with `•` and sets `IsSensitive`. The date and time types (`date`, `datetime-local`, `month`, `time`, `week`) aren't declared: Chromium gives them its own picker and segmented field, which is `ion-datetime`'s job here. Chromium also drops a non-number from a `number` input; this doesn't (a known gap) |
| [x] | `value` | `Value` (`string?`, `""`) | Two-way by default, as Ionic's is `mutable` and the input sets it. A number is the app's to format |

### Events (4), methods (2), slots (3)

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionInput` | `IonInputEvent`, `IonInput`, with `InputInputEventArgs` (`Value`) |
| [x] | `ionChange` | `IonChangeEvent`, `IonChange`, with `InputChangeEventArgs` (`Value`) |
| [x] | `ionFocus` | `IonFocusEvent`, `IonFocus` |
| [x] | `ionBlur` | `IonBlurEvent`, `IonBlur` |
| [x] | `setFocus()` | `SetFocus()` |
| [x] | `getInputElement()` | `GetInputElement()`, which returns the `TextBox` (`PART_NativeInput`), applying the template first if it hasn't been |
| [x] | `label` | `LabelContent`, `LabelContentTemplate` |
| [x] | `start` | `StartContent`, `StartContentTemplate` |
| [x] | `end` | `EndContent`, `EndContentTemplate` |

No shadow parts (it's scoped). Template parts, by Ionic's class: `PART_Wrapper` (`.input-wrapper`, a `Border`), `PART_Layout`
(`.input-control`, an `InputWrapperPanel`), `PART_Label` (`.label-text-wrapper`), `PART_LabelText` (`.label-text`),
`PART_LabelContent` (the `label` slot), `PART_Start` (`.input-start` and the slot), `PART_InputEnd` (`.input-end`), `PART_End`,
`PART_NativeInput` (the `<input>`, a `TextBox`; since Ionic 9 `.native-wrapper` holds only it, so it has no part of its own), `PART_ClearButton` (`.input-clear-icon`), `PART_Highlight` (`.input-highlight`),
`PART_OutlineStart`, `PART_OutlineNotch`, `PART_NotchSpacer`, `PART_OutlineEnd` (`.input-outline-*`), `PART_Bottom`
(`.input-bottom`), `PART_HelperText`, `PART_ErrorText` and `PART_Counter`.

### CSS variables (18)

| ✓ | Ionic | Key | Type | md default |
|---|---|---|---|---|
| [x] | `--background` | `Avonic.Input.Background` | brush | `CssUnset`. Falls back to transparent; solid: step 50 (`#f2f2f2`), hover step 100, focus step 150 |
| [x] | `--border-color` | `Avonic.Input.BorderColor` | brush | `CssUnset`. Falls back to `--ion-item-border-color` → `--ion-border-color` → step 150 (`rgba(0,0,0,.13)`); solid step 500, outline step 300, hover and solid focus step 750; the highlight colour when focused and valid, or touched and invalid |
| [x] | `--border-radius` | `Avonic.Input.BorderRadius` | `double` | `CssUnset`. Falls back to 0; solid and outline 4, outline round 28, round 16 |
| [ ] | `--border-style` | — | — | Not declared: Avalonia draws only a solid border |
| [x] | `--border-width` | `Avonic.Input.BorderWidth` | `double` | 1; outline focused: `--highlight-height` |
| [x] | `--color` | `Avonic.Input.Color` | brush | `CssUnset`: `initial` falls back to the inherited text colour |
| [x] | `--highlight-color-focused` | `Avonic.Input.HighlightColorFocused` | brush | `CssUnset`, falling back to `Avonic.Color.PrimaryBrush`; a known `Color`'s base beats it |
| [x] | `--highlight-color-invalid` | `Avonic.Input.HighlightColorInvalid` | brush | `Avonic.Color.DangerBrush` |
| [x] | `--highlight-color-valid` | `Avonic.Input.HighlightColorValid` | brush | `Avonic.Color.SuccessBrush` |
| [x] | `--highlight-height` | `Avonic.Input.HighlightHeight` | `double` | 2 |
| [x] | `--padding-bottom`, `--padding-end`, `--padding-start`, `--padding-top` | `Avonic.Input.Padding*` | `double` | `CssUnset`, falling back to 0; solid and outline 16 at the start and end, outline round 32 |
| [x] | `--placeholder-color` | `Avonic.Input.PlaceholderColor` | brush | `CssUnset`: `initial` falls back to the input's own colour (measured black) |
| [x] | `--placeholder-font-style` | `Avonic.Input.PlaceholderFontStyle` | `FontStyle` | `CssUnset`: inherited |
| [x] | `--placeholder-font-weight` | `Avonic.Input.PlaceholderFontWeight` | `FontWeight` | `CssUnset`: inherited |
| [x] | `--placeholder-opacity` | `Avonic.Input.PlaceholderOpacity` | `double` | `--ion-placeholder-opacity`, 0.6 |

md's literals with no variable are in the theme: min heights 44 and 56, the label's 16 px gap, 200 px max and 100 px fixed width,
the transforms and their 150 ms `cubic-bezier(0.4, 0, 0.2, 1)`, the highlight's 200 ms `ease`, the wrapper's 15 ms background
transition, the clear button's 30 px, 22 px icon, step 600 colour and 0.5 focused opacity, the bottom's 5 px, 12 px text and
step 700 colour, the counter's 16 px gap and letter spacing, the notch's 4 px and 8 px, and 0.38 opacity when disabled, as one (an `OpacityMask`, `Avonic.Input.Md.DisabledMask`, as the parts overlap).

## Fidelity checklist: ion-input-password-toggle

`node tools/ionic-api.js ion-input-password-toggle`.

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `color` | `Color` | Passed to the button |
| [x] | `hideIcon` | `HideIcon` (`string?`) | Null is `eye-off` |
| [x] | `showIcon` | `ShowIcon` (`string?`) | Null is `eye` |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [x] | `type` (internal) | internal | Read from the input around it, as Ionic's `connectedCallback` and the input's `onTypeChange` set it |

No events, methods, slots, parts or variables. Template part: `PART_Button` (the `ion-button`) with `PART_Icon`.

## Behaviours

From `input.js`, `input.md.css`, `input-password-toggle.js` and `utils/forms`, each checked in Chromium. Each becomes a test.

| # | Behaviour | Source |
|---|---|---|
| 1 | Typing sets `Value` and raises `IonInput` with it, each edit. Focus raises `IonFocus` first | `onInput`; measured `type`: `ionFocus`, `ionInput "h"`, `ionInput "hi"` |
| 2 | Enter raises `IonChange` with the value if it changed since focus or the last change; again, nothing | native `change`, `onChange`; measured `enter`, `enter2` |
| 3 | Blur raises `IonChange` if the value differs from the value at focus (or the last change), then `IonBlur`. A focus and blur with no edit raises only `IonFocus` and `IonBlur` | `onBlur`, `focusedValue`; measured `blur`, `focusBlurNoChange` |
| 4 | Setting `Value` in code raises nothing, and shows in the field, without scrolling the page to it, focused or not ([#332](https://github.com/wdcossey/Avonic/issues/332)), nor the field's own text to its caret: an unfocused input shows its text's start, and goes back to it on blur; focus by Tab selects the text and shows its start, focus from code, its label or an item brings the caret into the field's text, and a click puts the caret where it's clicked ([#337](https://github.com/wdcossey/Avonic/issues/337)). A selection is kept on blur, not painted, and focus from code has it back, not scrolled to ([#340](https://github.com/wdcossey/Avonic/pull/340)). A value set in an `IonInput` handler replaces what was typed | `valueChanged`; measured `prog`; Chromium reveals a caret only for focus and the user's own edits, caret moves and compositions (#332); an `<input>`'s `scrollLeft` measured in #337 |
| 5 | `Debounce`: `IonInput` waits that long after the last edit, and is raised once with the last value | `debounceEvent`; measured `debounce`: one `ionInput "abc"` |
| 6 | `ClearOnEdit` (default on for `Password`): the first key that isn't Enter, Tab, Shift, Meta, Alt or Control after focus clears the value (an `IonInput` with `""`) and then types; once per focus. An ignored key first doesn't use it up | `checkClearOnEdit`; measured `pShift`, `pArrow`, `pz`, `pTab` |
| 7 | `ClearInput`: a button shown only while there's a value, and not when read-only or disabled. A click clears the value, raises `IonInput` with `""`, and focuses the input (`IonFocus` first if it wasn't focused); a press on it doesn't take focus. Enter on it clears too; with keyboard focus it's at 0.5 opacity | `clearTextInput`, `onPointerDown`; measured `clear`, `clearBlur`, `clearUnfocused`, `tabTo`, `enterOnClear` |
| 8 | A click on the label or anywhere in the wrapper focuses the input. Not on the bottom text, and not on a button in a slot | `<label for>`, `onLabelClick`; measured `labelFocus` |
| 9 | `SetFocus()` focuses the native input; `GetInputElement()` returns it | `setFocus`, `getInputElement` |
| 10 | In an item, a tap on the item's padding focuses the input. The item counts it as an input | `ion-item`'s `getFirstInteractive`; measured `itemPadTap` |
| 11 | Label placements: start (label, 16 px, field), end (mirrored), fixed (label 100 px), each label at most 200 px and trimmed with an ellipsis; stacked and floating are a column, the label above at 0.75 scale and `translateY(50%)`; floating sits on the field (`translateY(100%)`, scale 1) until it has a value or focus. **Ionic 9:** no longer for anything in a slot (`hasStartEndSlots` is gone). In a column the field fills what the label leaves, its text in the middle. No label hides the label part and its gap | md.css; measured `scene1`, `scene3`; 9.0.11: `a`, `b`, `j` (below) |
| 12 | Floating: the field is transparent until the label floats (opacity, 150 ms) | `.input-label-placement-floating input { opacity: 0 }` |
| 13 | Heights: 44 at least; 56 for floating, stacked, solid and outline. **Ionic 9:** no 1 px above a stacked or floating input, and no 6 px around an outline's: at 40 px, 94 stacked (47 + 47) and 56 outline, where 8.8.19 gave 95 and 59 | md.css; measured; 9.0.11: `g`, `h` |
| 14 | Focus outside an item, and not outline: a 2 px highlight at the bottom grows from the centre over 200 ms in the highlight colour. Not in an item, and not with `outline` | `shouldRenderHighlight`, `.input-highlight`; measured `focus_s`, `focus_n`, `focus_sep`, `focus_f` |
| 15 | The highlight colour is primary, or a known `Color`'s base; `ion-valid` makes it success, and `ion-touched` + `ion-invalid` danger, which wins. Focused floating or stacked labels take it, as do the caret, the bottom border (focused and valid, or invalid), and the outline when focused | md.css; measured `focus_*`, `l` |
| 16 | Solid: background step 50, a 1 px bottom border step 500, top corners 4. Hover (mouse): step 100 and step 750. Focused: step 150 and step 750 | md.css; measured `f`, `focus_s`, `hoverSolid` |
| 17 | Outline: a 1 px border step 300 with radius 4 (round 28, padding 32), drawn as start, notch and end; when the label floats, the notch's top border goes, and the notch is as wide as the label at 0.75 plus 8. The floating label sits on the border (`translateY(-32%)`) and takes no room. Focused: 2 px in the highlight colour. Hover: step 750 | md.css, `createNotchController`; measured `g`, `h`, `j`, `k`, `l`, `focus_o`, `hoverOutline` |
| 18 | Round shape: radius 16 (solid: top corners only), 28 with outline | md.css; measured `n`, `h` |
| 19 | Bottom: shown only with helper text, error text or a counter. 5 px above 12 px text; a top border with no fill; helper step 700; while touched and invalid the error text in the invalid colour replaces the helper. The counter `len / max` at the end, 16 px from the text | `renderBottomContent`, `getCounterText`; measured `f`, `i`, `k`, `l` |
| 20 | The clear button is first in `.input-end`, 30 × 30, a 22 px `close-sharp` (`font-size: 22px` since 9.0, the same box) in step 600, or the item's colour in a coloured item | md.css; measured `j`; 9.0.11: `l` |
| 21 | **Ionic 9:** the start slot is in `.input-start`, before `.input-control` (the label and the field), and the end slot in `.input-end`, after the clear button; both centred in the wrapper's height and never shrinking, 16 px from what's beside them. With the start placement: start, label, field, end | md.css `::slotted`, `.input-start`, `.input-end`; 9.0.11: `c`, `l` |
| 22 | Disabled: 0.38 opacity, as one (an `OpacityMask`, as the parts overlap), no focus, no clear button, the password toggle hidden. Read-only: focusable, not editable, no clear button, the toggle hidden | `input-disabled`, md.css; measured `m` |
| 23 | Placeholder: the input's colour at 0.6 | `::placeholder`; measured `ph` |
| 24 | Type and the hints reach the platform: `Password` masks and is sensitive; `Type`, `Inputmode`, `Enterkeyhint`, `Autocapitalize`, `Autocorrect` set `TextInputOptions` | `type`, `inputmode`, `enterKeyHint`, ... on `<input>` |
| 25 | `Autofocus` focuses the field when it's loaded | `autoFocus` |
| 26 | Automation: the native input is named by the label (or the host's `AutomationProperties.Name`, which beats it, as `aria-label` does), and described by the error text when invalid and set, else the helper text; `Required` says it's required | `getLabelledById`, `getHintTextID`, `inheritAriaAttributes`, `required` |
| 27 | Password toggle: a click flips the input between `Password` and `Text` (setting `Type`), and the icon between `eye` and `eye-off`, named "Show password" / "Hide password". A press on it doesn't take focus from the field. A change of the input's `Type` in code updates it | `togglePasswordVisibility`, `onTypeChange`; measured `toggle0`, `toggle1` |
| 28 | RTL mirrors the row, the label's origin and the notch | measured `q` |
| 29 | **Ionic 9:** `min-width: 2ch` on the native input, and `min-width: 0` on the label: in too little room the label gives way and the field keeps 2ch, 17.98 at 16 px Roboto, 44.96 at 40 px | `.native-input`, `.label-text-wrapper`; 9.0.11: `i` |
| 30 | **Ionic 9:** the outline's floating label moves back over the start slot by its width (`--internal-start-container-adjustment`, -32 for an icon and its margin), so it sits 16 from the host as without one; at rest it's on the field. A change of the slot moves it at once (`skip-label-transition`) | `createStartEndContainerController`; 9.0.11: `d`, `e` |
| 31 | **Ionic 9:** the outline's floating label's room is `(control + start + end − 8) / 0.75`, as the notch spans the whole outline | md.css; 9.0.11: `f` |
| 32 | **Ionic 9.0.4:** one click for slotted content (`createClickController`). Avonic raises no click from the host, and a slotted control's own click is raised once (B08), so nothing changes | `click-controller.js` |

### Not reproduced

- **The native date and time pickers**, and number filtering: see `Type`.
- **`ionInputDidLoad` / `ionInputDidUnload`**: internal document events for Ionic's scroll assist, which isn't here.
- **The password toggle's warning** for a type other than text or password, and **`aria-pressed`**: Avalonia's automation has
  no pressed state for a plain button.
- **Composition**: `isComposing` stops Ionic writing the value back mid-IME; Avalonia's `TextBox` owns its composition.
- **A click on the label while focused**: Chromium blurs and focuses again (measured `labelClickFocused`: `ionBlur`, `ionFocus`,
  and an `ionChange` if edited); here the field keeps focus.

## Design

`AvonicInput : TemplatedControl, IItemControl`. Three slots, so a `TemplatedControl` with plain `ContentPresenter`s. The native
input is a `TextBox` with its own minimal `ControlTheme` (`Avonic.Input.NativeInput`, functional in Components, so a test with no
base theme can type into it): no border, no padding, no background, the placeholder and the presenter. The control keeps
`Value` and the `TextBox`'s `Text` in step with a guard, so only the user's edits raise `IonInput`.

```
Panel (root)
├─ Border PART_Wrapper                 .input-wrapper: padding, background, bottom border, radius
│  └─ Panel
│     ├─ Grid (outline only)            .input-outline-container: PART_OutlineStart, PART_OutlineNotch (PART_NotchSpacer), PART_OutlineEnd
│     └─ Grid (Auto, *, Auto)            Ionic 9's three containers
│        ├─ ContentPresenter PART_Start   .input-start
│        ├─ InputWrapperPanel PART_Layout .input-control: row, row-reverse, column, or column with the label taking no room (outline)
│        │  ├─ Border PART_Label          .label-text-wrapper: TextBlock PART_LabelText or ContentPresenter PART_LabelContent
│        │  └─ InputNativeInput PART_NativeInput
│        └─ Grid PART_InputEnd            .input-end: PART_ClearButton, PART_End
│     └─ Border PART_Highlight          .input-highlight, 1 px below the wrapper
└─ DockPanel PART_Bottom                .input-bottom: PART_Counter, PART_HelperText, PART_ErrorText
```

**Ionic 9 (#201).** `.input-start` and `.input-end` don't shrink and `.input-control` has `min-width: 0`, which `Auto`, `*`, `Auto`
columns give. `createStartEndContainerController` measures the containers with a `ResizeObserver` for the outline: here
`InputWrapperPanel.StartWidth` and `EndWidth` are bound to the parts' arranged widths. The label's X is
`InputWrapperPanel.StartShift` (0 to 1, eased with the float) times the start width, so a change of the slot moves it at once, as
`skip-label-transition` does, and the float eases it. `min-width: 2ch` is the native field's `MinWidth` at style priority, from the
`0` glyph's advance (`TextField/TwoCh`).

`InputWrapperPanel` is the flex box of `.input-control` for the five placements, each measured: in a row the label takes its
width up to its `MaxWidth` and the field the rest; in a column the label's available width is `(width − inset) / scale`, as the
`max-width: calc(100% / 0.75)` and the outline's `calc((100% − padding − 8px) / 0.75)` say. `FlexRow` has neither a column nor
`max-width`.

Host classes become pseudoclasses: `:has-value`, `:has-focus`, `:label-floating`, `:fill-solid`, `:fill-outline`, `:shape-round`,
`:label-placement-*`, `:in-item`, `:in-item-color`, `:input-disabled`, `:label-text-wrapper-hidden`, and `:ion-hover` (a mouse or
pen over it, for `@media (any-hover: hover)`). `ion-touched`, `ion-invalid` and `ion-valid` are the app's style classes, read as they
are. `--highlight-color`, which the theme works out per state, is `HighlightBrush` on the control, so each part reads one value.

A click on the wrapper is `NativeButton` with no keys (a `<label>`'s activation on release); a press on a slotted button or the
clear button is that button's, which `NativeButton` already arranges. The clear button is a `Border` with its own
`NativeButton` (Enter and Space), as Ionic's is a native `<button>`.

## Validation errors (#379)

An extension, for the input and the textarea, through what they share (`Controls/TextField/LabelledTextField`). Ionic has no
counterpart: its field is invalid when the app puts `ion-touched` and `ion-invalid` on it. An Avalonia app expects a binding's
errors to show by themselves, as on Avalonia's `TextBox`: a model's `INotifyDataErrorInfo`, a setter that throws, a value that
can't be converted. The other form controls come after, [below](#validation-errors-the-other-form-controls-379).

**What Avalonia 12.1.4 does,** read in its decompiled source and tried in a headless app:

- A binding validates only for a property registered with `enableDataValidation: true`. For another one, a failed conversion and a
  setter that throws are dropped, and nothing is logged.
- `Control.UpdateDataValidation` gives the error to `DataValidationErrors.SetError(this, error)`, which sets the attached `Errors`
  and `HasErrors` on the control, and `:error` from those. Nothing has to be in the template for that.
- The `DataValidationErrors` control only draws the errors of the control whose template it's in. Around a part it shows a second
  error text with `FluentTheme`, and nothing with no base theme. So the template isn't wrapped in one: `PART_ErrorText` is the place.
- `ControlAutomationPeer` gives the errors as help text only where `AutomationProperties.HelpText` is empty, each by `ToString()`:
  for an exception a setter threw, its stack trace too.
- Data annotations need `AppBuilder.WithDataAnnotationsValidation()`, or a model that gives them through `INotifyDataErrorInfo`, as
  CommunityToolkit's `ObservableValidator` does. They aren't validated by default.
- A `TextBox` shows an error it has from the start at once, before anyone has been in it.

**What it does here:**

| # | Behaviour |
|---|---|
| V01 | An error shows at once, touched or not, as on a `TextBox`: the look and the error text of `ion-touched ion-invalid`, once, and the native field's help text, as the native field is what a screen reader focuses |
| V02 | An edit the model rejects shows its error; another error takes its place; a value it accepts clears it, and the helper text is back |
| V03 | A failed conversion shows, the field keeps what was typed and the model its value; a good value clears it, even the one the model has |
| V04 | A setter that throws: the exception's `Message` |
| V05 | Several errors: the first one with a text |
| V06 | The app's `ErrorText` beats the error's own; null or empty, the error's shows |
| V07 | The app's classes work as they did; an error doesn't add or remove one, and clearing it leaves a field the app marked invalid |
| V08 | `DataValidationErrors.ErrorConverter` rewords an error, or drops it |
| V09 | Errors the app sets with `DataValidationErrors.SetErrors` show, with no binding |
| V10 | `Value` set in code, and a value from the model, are validated too |
| V11 | `Debounce` delays `IonInput`, not the binding, so not the error |
| V12 | Out of the page and back, it shows the error its data context gives then |
| V13 | A binding in the first one's place brings its own errors, and none of the first's; with the binding disposed there are none |
| V14 | The bottom row is there for an error with no other text, and goes with it |
| V15 | Each fill and placement looks as it does with the two classes, pixel for pixel |
| V16 | While the input is a password, a failed conversion shows no text of its own, as Avalonia's quotes what was typed |
| V17 | An error the model cleared by itself can stay, as on a `TextBox`: Avalonia's, [recorded](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared) |
| V18 | The control's own peer, around the native field's, doesn't give the raw errors as help text, as Avalonia's default does |

**How.** `ValueProperty` gets `enableDataValidation: true`. The themes' `.ion-touched.ion-invalid` rules also match `:error`,
Avalonia's own pseudoclass: a pseudoclass of ours for "either" would have to change the class list from inside its own change, which
breaks Avalonia's `Classes.Clear()`. The text is a new read-only `ShownErrorText`, for the template, as `CounterText` is:
`ErrorText`, or the first error's text. `ErrorText` itself isn't set, so an app reads back only what it set. No reflection is used.

## Validation errors: the other form controls (#379)

The maintainer has agreed to the mapping (28 Dec 2026), and it holds for every control: an error shows at once, not only once the
user has been in the control, and a failed conversion shows Avalonia's own text unless the app sets `ErrorText`. So the rest do as the
input does, with what's common in `Behaviors/ValidationErrors`, moved there from `LabelledTextField` with no change to the two text fields.

**With an invalid look in Ionic,** in one PR:

| Control | Validated | The look and the text | Who tells a screen reader |
|---|---|---|---|
| `AvonicCheckbox` | `Checked` | the error text under the label; the control writes its parts itself, so it needs no `ShownErrorText` | its own peer |
| `AvonicToggle` | `Checked` | the error text under the label | its own peer |
| `AvonicRadioGroup` | `Value` | the error text at the top; the radios have none of it | the group's peer |
| `AvonicSelect` | `Value` | the text, and the invalid colour on the border, the label and the icon | its own peer |
| `AvonicInputOtp` | `Value` | every box's border. Ionic gives it no `errorText`, so it shows no text | the group's peer, never quoting the code |

`Indeterminate` isn't validated, though it binds two-way: a control keeps one set of errors, so a second validated property would
clear the first one's.

**With none,** in a second PR: `AvonicSearchbar`, `AvonicRange`, `AvonicSegment`, `AvonicDatetime` and `AvonicPickerColumn`, all on
`Value`. Neither `<name>.md.css` nor `<name>.js` reads `ion-invalid`, so no look and no text is made up. They take the errors, have
Avalonia's `:error` for an app to style, and a screen reader gets the text: from the control's peer, or from what it focuses inside,
the searchbar's native field and the range's knobs. Since then the searchbar has a look, Avonic's own
([#454](https://github.com/wdcossey/Avonic/issues/454), [its plan](../ion-searchbar/PLAN.md#the-look-of-a-validation-error)).

| # | Behaviour, of the five with a look |
|---|---|
| W01 | A model's error shows as soon as the control does, once, in place of the helper text, and is the peer's help text; without it the helper text is back |
| W02 | A choice the model takes and calls wrong shows the error and stays chosen; one it accepts clears it |
| W03 | A choice the model's setter throws on: the exception's `Message`; the control keeps showing the user's choice, as a text field keeps what was typed, and the model its last good value |
| W04 | A value that can't be converted: a radio's or an option's that isn't the model's type, and a `bool?` that is null, for which the binding's `TargetNullValue` says what it is. A null on the way to the value is no error |
| W05 | The app's `ErrorText` beats the error's own; null or empty, the error's shows |
| W06 | The app's classes work as they did; an error doesn't add or remove one |
| W07 | Errors with no binding (`DataValidationErrors.SetErrors`): the first with a text; `ErrorConverter` rewords or drops one |
| W08 | Out of the page and back, it shows the error its data context gives then |
| W09 | The error is on the control alone: not on a radio, an item inside the group or around the control, or any part |
| W10 | A screen reader is told of each new help text once, and not while the app's own comes first, which a tip doesn't, and of the checkbox's and the toggle's name, which has the helper text only while it shows. What an `ErrorConverter` rewords or drops is never said, though Avalonia sets the raw error first |
| W11 | The peer never gives the raw errors, which have an exception's stack |
| W12 | The error's room goes with it. A checkbox or a toggle with no label has no place for the text, as Ionic's is in the label |
| W13 | A choice rejected while the select's popover is open: the error is on the select, and the popover stays open with the choice in it |
| W14 | The OTP's error is its group's help text, with nothing for a failed conversion, whose text quotes the code; the boxes have the look and no error of their own |
| W15 | Each arrangement the themes tell apart, in an item and not, looks as it does with the two classes, pixel for pixel |
| W16 | An error the model cleared by itself can stay, as V17 |
| W17 | The five on a page, for the picture |
| W18 | A long error wraps, in the group too, whose text had no wrapping of its own |

| # | Behaviour, of the five with no look in Ionic (the second PR) |
|---|---|
| X01 | A model's error is on the control at once, `:error`, and its text is the help text, each change of it raised once, and never the raw error an `ErrorConverter` rewords or drops |
| X02 | A value the model takes and calls wrong stays, with the error; one it accepts clears it |
| X03 | A value the model's setter throws on stays, with the exception's `Message` and not its stack |
| X04 | A value that can't be converted gives Avalonia's text; a range bound to a null number too, unless the binding has a `TargetNullValue` |
| X05 | Errors with no binding; the first with a text is said |
| X06 | The error is on the control alone, in an item too, and one element says it: no segment button, day or wheel, nor the group around the searchbar's native field |
| X07 | Both of a range's knobs say it |
| X08 | The app's help text comes first, a tip last |
| X09 | A password searchbar's failed conversion isn't said, as its text quotes the password |
| X10 | An app's style for the searchbar's native field wins while it applies, and the error is said when it goes |
| X11 | The theme gives no look, pixel for pixel, but on the searchbar since [#454](https://github.com/wdcossey/Avonic/issues/454), and an app's `:error` style works |
| X12 | A datetime's error isn't on its wheels |

## Dependencies

`ion-item` (#6), `ion-label` (#7), `ion-button` (#10), `ion-icon` (#3): all merged.
