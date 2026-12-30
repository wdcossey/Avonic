# ion-input-otp

Status: done · [#27](https://github.com/wdcossey/Avonic/issues/27)

`AvonicInputOtp` is a row of one-character boxes for a one-time code. Typing fills a box and moves on, Backspace walks back, a
paste or a soft keyboard's suggested code spreads over the boxes, and `Value` is the boxes joined. Its content is the description
under the boxes. The design and evidence are in [PLAN.md](PLAN.md), and the comparison with real Ionic is in
[COMPARISON.md](COMPARISON.md).

The reference is Ionic 9.0.11. **Since Ionic 9.0.7** ([#205](https://github.com/wdcossey/Avonic/issues/205)), a change of `Length`
reads the boxes from `Value` again, so a shorter one cuts `Value`, with no event, and a longer one doesn't bring back what was cut
(behaviour 22). Before, the boxes kept their values and `Value` stayed as it was.

```xml
<av:AvonicInputOtp Length="6" Separators="3" IonComplete="OnCodeComplete">
    Didn't get a code? Resend
</av:AvonicInputOtp>

<av:AvonicInputOtp Fill="Solid" Shape="Soft" Size="Small" Type="Text" Value="{Binding Code}" />
```

The app can mark it, as in Ionic: add the style classes `ion-touched` and `ion-invalid` (`AvonicInputOtp.TouchedClass`,
`InvalidClass`) to border every box in the invalid colour, or `ion-valid` (`ValidClass`) for the valid colour while it's focused.
The error of a binding on `Value` shows by itself, with no classes: see [Extensions](#extensions).

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `autocapitalize` | `Autocapitalize` (`string`, `"off"`) | `TextInputOptions.AutoCapitalization`, or `Uppercase` for `characters`, on each box |
| [x] | `color` | `Color` | The focused highlight, and the outline's border |
| [x] | `disabled` | `IsEnabled` | |
| [x] | `fill` | `Fill` (`InputOtpFill`) | `Outline` (default), `Solid` |
| [x] | `inputmode` | `Inputmode` (`InputOtpInputmode?`) | `TextInputOptions.ContentType`; null is numeric for `Number`, text for `Text`. No `none` |
| [x] | `length` | `Length` (`int`, 4) | A change reads the boxes from `Value` again, and cuts it (9.0.7) |
| [x] | `pattern` | `Pattern` (`string?`) | One character's regular expression, .NET's syntax; null is `[\p{N}]` or `[\p{L}\p{N}]` by type |
| [x] | `readonly` | `Readonly` | Typing, Backspace and paste do nothing, as in Ionic since 8.8.3; the arrows still move |
| [x] | `separators` | `Separators` (`string?`) | `"all"` or positions such as `"1,3"`; Ionic's array is the same numbers with commas |
| [x] | `shape` | `Shape` (`InputOtpShape`) | `Rectangular`, `Round` (default), `Soft` |
| [x] | `size` | `Size` (`InputOtpSize`) | `Large`, `Medium` (default), `Small` |
| [x] | `type` | `Type` (`InputOtpType`) | `Number` (default), `Text` |
| [x] | `value` | `Value` (`string?`, `""`) | Two-way by default; rewritten to what the boxes hold |

### Events, methods, slots

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionInput` | `IonInput` (`InputOtpInputEventArgs.Value`), each edit |
| [x] | `ionChange` | `IonChange` (`InputOtpChangeEventArgs.Value`), after `IonBlur`, if the value changed since focus |
| [x] | `ionComplete` | `IonComplete` (`InputOtpCompleteEventArgs.Value`), each edit that leaves every box filled |
| [x] | `ionFocus` | `IonFocus`, when focus enters the group |
| [x] | `ionBlur` | `IonBlur`, when it leaves |
| [x] | `setFocus(index?)` | `SetFocus(int? index = null)` |
| [x] | default slot | `Content`, `ContentTemplate`: the description |

### Template parts

`PART_Group` (a `FlexRow`, centred with a gap, which the control fills with an `InputOtpBox` and an `InputOtpSeparator` per box) and
`PART_Description` (a `ContentPresenter`). The box and the separator have `ControlTheme`s of their own, and each box carries the
host's state as pseudoclasses (`:fill-*`, `:shape-*`, `:size-*`, `:has-focus`, `:readonly`, `:ion-color`, `:ion-valid`,
`:ion-invalid`, `:ion-touched`) beside its own `:focus` and `:disabled`, so a theme styles it as `input-otp.md.css` does.

## Behaviours

Each has a test in `AvonicInputOtpTests`, named by its number:

1. The boxes show `Value` cut to `Length`, with refused characters dropped, and `Value` is rewritten to match.
2. Typing in an empty box fills it, raises `IonInput` and focuses the next box.
3. A character the pattern refuses changes nothing.
4. `IonComplete` follows `IonInput` whenever an edit leaves every box filled.
5. Typing in a filled box inserts and shifts right while the last box is empty, and otherwise replaces it.
6. Backspace removes a filled box's character and shifts the rest left; in an empty box it moves back and deletes there.
7. Right moves on only from a filled box, Left moves back, swapped in RTL, which an ancestor's `FlowDirection` gives too, as `dir` on
   an ancestor does in Ionic 8.8.19.
8. A click or `SetFocus` lands on the box if it's filled, else the first empty box; not after Tab was pressed in a box.
9. One box is the tab stop; empty boxes past it are hidden from automation.
10. `IonFocus` and `IonBlur` are the group's; `IonChange` follows `IonBlur` when the value changed.
11. Paste fills from the first box and focuses the next empty one.
12. An autofill (several characters at once) spreads from the first box, and focus follows 20 ms later.
13. `SetFocus(index)` clamps; `SetFocus()` focuses the tab stop.
14. A value set in code raises nothing.
15. Separators show after the listed boxes, never after the last.
16. Disabled boxes can't be focused, and disabling moves focus out; read-only ones can, and ignore typing, Backspace and paste.
17. `Type`, `Inputmode` and `Autocapitalize` reach each box.
18. The group is named "One-time password input", or by the host's `AutomationProperties.Name`; each box "Input n of length",
    and an empty box past the tab stop is `Raw`, as Ionic's `aria-hidden`. Both at style priority, bound as the box is made, so an
    app's style for `InputOtpBox` wins.
19. The description shows only with content.
20. The layout by size, the gap, shrinking and overflow, and the separators, measured.
21. The colours of each state, measured.
22. A change of `Length` reads the boxes from `Value` again, as 1 does: a shorter one cuts `Value`, raising nothing, and a
    longer one adds empty boxes; the tab stop and the hidden boxes follow (Ionic 9.0.7).
23. A box that isn't focused never scrolls the content around it, when it's shown or when `Value` or `Length` is set in code
    ([#328](https://github.com/wdcossey/Avonic/issues/328)), and neither does a focused one for a value set in code, or for
    Backspace in a filled box, which Ionic writes itself ([#332](https://github.com/wdcossey/Avonic/issues/332)). A focused box
    is still brought into view by its focus and by typing, and any box by `BringIntoView()` or automation, as
    `scrollIntoView()` does.
24. An app's handler of any of its events that throws is logged (Avalonia's `Logger`, `Error`), and the OTP goes on, as `emit()`'s
    `dispatchEvent` reports a listener's exception and returns (#360): typing still moves to the next box and completes, focus
    still lands on the first empty box with the value at focus recorded, and `IonChange` still follows a throwing `IonBlur`.
    Avalonia's route stops at it, so the handlers after it on the route aren't called, which the DOM's would be.

## Resource keys

| Key | md default |
|---|---|
| `Avonic.InputOtp.Background` | unset: transparent (outline), step 50 (solid, or outline disabled or read-only), step 100 (solid disabled or read-only) |
| `Avonic.InputOtp.BorderColor` | unset: step 300 (outline), step 50 (solid), step 100 (disabled; solid read-only) |
| `Avonic.InputOtp.BorderRadius` | unset: 16 round, 8 soft, 0 rectangular. A `CornerRadius`, number or CSS string such as `"50%"` |
| `Avonic.InputOtp.BorderWidth` | 1 (2 on the focused box) |
| `Avonic.InputOtp.Color` | unset: the inherited text colour; text step 650 disabled |
| `Avonic.InputOtp.Height`, `Avonic.InputOtp.Width` | unset: 40 small, 48 medium, 56 large |
| `Avonic.InputOtp.HighlightColorFocused` | unset: `Avonic.Color.PrimaryBrush`; a `Color`'s base beats it |
| `Avonic.InputOtp.HighlightColorInvalid` | unset: `Avonic.Color.DangerBrush` |
| `Avonic.InputOtp.HighlightColorValid` | unset: `Avonic.Color.SuccessBrush` |
| `Avonic.InputOtp.MarginTop`, `…End`, `…Bottom`, `…Start` | 0 |
| `Avonic.InputOtp.MinWidth` | 40 |
| `Avonic.InputOtp.PaddingTop`, `…End`, `…Bottom`, `…Start` | 16, 0, 16, 0 |
| `Avonic.InputOtp.SeparatorBorderRadius` | 999 |
| `Avonic.InputOtp.SeparatorColor` | unset: `Avonic.BackgroundColorStep150Brush` |
| `Avonic.InputOtp.SeparatorHeight` | unset: the separator's width |
| `Avonic.InputOtp.SeparatorWidth` | 8 |

The per-size, per-shape and outline defaults are `Avonic.InputOtp.Md.SizeSmall`, `SizeMedium`, `SizeLarge`, `BorderRadiusRound`,
`BorderRadiusSoft`, `BorderRadiusRectangular` and `Background`.

## Extensions

- `HighlightBrush` (`IBrush?`): Ionic's private `--highlight-color`, public so that the theme can set it per state and each
  box can read it, as `AvonicInput`'s is. Ionic has no such member.

- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Value` takes part in
  Avalonia's data validation: an error the view model gives through `INotifyDataErrorInfo`, a setter that throws, or a code that can't
  be converted ("a1" into an `int`) makes the boxes look as `ion-touched ion-invalid` do, at once, whether or not the user has been in
  one. It clears with the error. No class is added or removed on the OTP; each box's `:ion-invalid` and `:ion-touched` are on for it.
  - An OTP shows no error text, as Ionic gives it no `errorText`: the app puts one in the description, or beside it. The group's help
    text for a screen reader is the first error's (an exception's `Message`), but nothing for a failed conversion, whose text quotes the
    code: set `AutomationProperties.HelpText`.
  - A code longer than the model's type holds, such as ten nines into an `int`, and an empty one into an `int?`, are failed conversions
    too: a `string` is the type for a code.
  - `DataValidationErrors.SetErrors(otp, …)` shows errors with no binding, such as a server's. An app's styles can read Avalonia's
    `:error` pseudoclass on the OTP, as the theme does. Data annotations need `AppBuilder.WithDataAnnotationsValidation()`, or a model that
    gives them through `INotifyDataErrorInfo`.
  - The five controls with a look for it, light and dark, headless: ![](../ion-input/compare/validation-controls.png)
- **Selected text** (Avonic's, no Ionic member): Ionic leaves `::selection` to the browser, which draws the system's highlight,
  and Avonic's native text box replaces the base theme's, which set one, so the theme draws it: in each box, the caret's colour when focused (a known colour's base, else `--highlight-color-focused`, primary), at
  `Avonic.TextSelectionOpacity` (0.6, as Android 15's Material fields draw their accent, measured), the text in its own colour
  (`Avonic.TextSelectionColorBrush`, unset). Both keys are in `Tokens/Global.axaml`; set the opacity to 1 and the text colour for
  a solid highlight. `TextSelectionTests` reads it from the frame.

## Known gaps

- `autocomplete="one-time-code"`: Avalonia 12 has no content type for it, so a phone won't offer a code from a message by itself.
- A value reset from the view model can leave a validation error showing, as on Avalonia's `TextBox`, until the user changes it or the
  app calls `DataValidationErrors.ClearErrors`: [the case](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).
- The raw errors stay on the OTP, as Avalonia puts them there: a failed conversion's has the code, which `DataValidationErrors.GetErrors`
  returns.
- A paste reads the clipboard asynchronously, so a key typed during a slow read comes first.
- Typing in a filled box that keeps focus, such as the first of `"123"`, doesn't bring it into view, where Chromium does: the box
  writes the key over its character, which leaves the caret where it was, so nothing asks to scroll (#332).
- Tried in a real window with keys and the mouse by `tools/real-window`; not on a device.
