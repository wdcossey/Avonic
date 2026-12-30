# ion-searchbar

Status: done · [#26](https://github.com/wdcossey/Avonic/issues/26)

`AvonicSearchbar` is a search field: the native input, a search icon at its start, a clear button at its end and, in md, a cancel
button (a back arrow) that takes the search icon's place. The design and evidence are in [PLAN.md](PLAN.md), and the comparison
with real Ionic is in [COMPARISON.md](COMPARISON.md).

```xml
<av:AvonicSearchbar Placeholder="Search" Debounce="300" IonInput="OnSearch" />

<av:AvonicToolbar>
    <av:AvonicSearchbar ShowCancelButton="Focus" IonCancel="OnCancel" />
</av:AvonicToolbar>

<av:AvonicSearchbar Color="primary" ShowClearButton="Focus" />
```

The reference is Ionic 9.0.11. **Changed in the Ionic 9 migration** ([#203](https://github.com/wdcossey/Avonic/issues/203)):
`Autocorrect` is a `bool`, `false` by default, as Ionic 9.0's `autocorrect` is a `boolean`. It was the enum
`SearchbarAutocorrect` (`Off`, `On`), which is gone: `Autocorrect="On"` becomes `Autocorrect="True"`. It's the only change
9.0.11 makes to `ion-searchbar`.

## API

### Properties

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `animated` | `Animated` (`bool`): the classes `:animated`, `:no-animate`, `:left-aligned`, which md has no rule on |
| [x] | `autocapitalize` | `Autocapitalize` (`string`, `"off"`) |
| [ ] | `autocomplete` | — (no autofill in Avalonia) |
| [x] | `autocorrect` | `Autocorrect` (`bool`, `false`) |
| [x] | `cancelButtonIcon` | `CancelButtonIcon` (`string?`; unset, `AvonicConfig.BackButtonIcon` when made, as Ionic's `config.get('backButtonIcon')`; null is `arrow-back-sharp`, not mirrored in RTL) |
| [x] | `cancelButtonText` | `CancelButtonText` (`string?`, `"Cancel"`): the cancel button's automation name |
| [x] | `clearIcon` | `ClearIcon` (`string?`; null is `close-sharp`) |
| [x] | `color` | `Color` |
| [x] | `debounce` | `Debounce` (`int?`, ms) |
| [x] | `disabled` | `IsEnabled` |
| [x] | `enterkeyhint` | `Enterkeyhint` (`SearchbarEnterkeyhint?`) |
| [x] | `inputmode` | `Inputmode` (`SearchbarInputmode?`) |
| [x] | `maxlength` | `Maxlength` (`int?`) |
| [ ] | `minlength` | — (HTML form validation) |
| [ ] | `mode` | — (ADR 0001) |
| [ ] | `name` | — (HTML form) |
| [x] | `placeholder` | `Placeholder` (`string?`, `"Search"`) |
| [x] | `searchIcon` | `SearchIcon` (`string?`; null is `search-sharp`) |
| [x] | `showCancelButton` | `ShowCancelButton` (`SearchbarShowCancelButton`, `Never`) |
| [x] | `showClearButton` | `ShowClearButton` (`SearchbarShowClearButton`, `Always`) |
| [ ] | `spellcheck` | — (no spell checker in Avalonia's `TextBox`) |
| [x] | `type` | `Type` (`SearchbarType`, `Search`) |
| [x] | `value` | `Value` (`string?`, `""`, two-way) |

### Events and methods

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionInput` | `IonInput` (`SearchbarInputEventArgs.Value`) |
| [x] | `ionChange` | `IonChange` (`SearchbarChangeEventArgs.Value`) |
| [x] | `ionFocus`, `ionBlur` | `IonFocus`, `IonBlur` |
| [x] | `ionClear` | `IonClear` |
| [x] | `ionCancel` | `IonCancel` |
| [x] | `setFocus()` | `SetFocus()` |
| [x] | `getInputElement()` | `GetInputElement()`: the `TextBox` |

No slots and no parts in Ionic. Template parts: `PART_Container`, `PART_NativeInput`, `PART_CancelButton`, `PART_CancelIcon`,
`PART_SearchIcon`, `PART_ClearButton`, `PART_ClearIcon`, and `PART_Error` and `PART_ErrorIcon`, a validation error's ring and icon
([Extensions](#extensions)).

### Resource keys

Each is in `Tokens/Searchbar.axaml`.

| ✓ | Ionic | Key |
|---|---|---|
| [x] | `--background` | `Avonic.Searchbar.Background` |
| [x] | `--border-radius` | `Avonic.Searchbar.BorderRadius` |
| [x] | `--box-shadow` | `Avonic.Searchbar.BoxShadow`, CSS through `{av:CssShadow}` |
| [x] | `--cancel-button-color` | `Avonic.Searchbar.CancelButtonColor` |
| [x] | `--clear-button-color` | `Avonic.Searchbar.ClearButtonColor` |
| [x] | `--color` | `Avonic.Searchbar.Color` |
| [x] | `--icon-color` | `Avonic.Searchbar.IconColor` |
| [x] | `--placeholder-color` | `Avonic.Searchbar.PlaceholderColor` |
| [x] | `--placeholder-font-style` | `Avonic.Searchbar.PlaceholderFontStyle` |
| [x] | `--placeholder-font-weight` | `Avonic.Searchbar.PlaceholderFontWeight` |
| [x] | `--placeholder-opacity` | `Avonic.Searchbar.PlaceholderOpacity` |
| | none: an extension | `Avonic.Searchbar.Md.InvalidColor`: a validation error's ring and icon, `Avonic.Color.Danger` |

## Behaviours

Each has a test in `AvonicSearchbarTests`, named after its number in [PLAN.md](PLAN.md#behaviours).

- Typing raises `IonInput` with each value; Enter and blur commit `IonChange` once after an edit, in Chromium's order: the native
  change before `IonBlur`, Ionic's own check (a value set in code while focused) after it.
- The clear button raises `IonClear` at once and clears 64 ms later with an `IonInput`, focusing the field; a press on it never
  moves focus. It's a tab stop, at 0.5 while focused.
- The cancel button acts on the press, not the release: `IonCancel`, `IonClear`, then the clear, a commit and the blur. Enter on it
  does nothing, as in Ionic.
- Escape clears a `Search` field, as Chromium's search input does, unless a key handler handled it.
- A value set in code doesn't scroll the page to the field, focused or not; focus and typing do, as `ion-input` ([#332](https://github.com/wdcossey/Avonic/issues/332)).
  Nor its own text: unfocused, the field shows its text's start, and goes back to it on blur; Tab selects the text and shows its
  start; focus from code brings the caret into the field's text; a click puts the caret where it's clicked, as `ion-input`'s
  ([#337](https://github.com/wdcossey/Avonic/issues/337)). Its selection is kept on blur, as `ion-input`'s
  ([#340](https://github.com/wdcossey/Avonic/pull/340)).
- `Debounce`, `Maxlength`, the type and the keyboard hints, as `ion-input`.
- md's look, measured: the white card with md's shadow, the icons, the toolbar's tighter padding, `Color`, disabled at 0.4, RTL.
- An item takes it as `item-searchbar` and counts it as an input; the host is a search landmark.
- In a flex row it shrinks to its padding and the input's, 126 at md, whatever its value, as the `<input>` is `width: 100%`:
  measured in Chromium, its `min-content` is 126 with or without a value or the cancel button, and beside text that doesn't wrap in
  a row 358 wide it's 126. `MinContent` takes its field as it does the input's and the textarea's. Compared headless in
  [compare/155-flex-row.png](compare/155-flex-row.png), Ionic on the left, from `AvonicSearchbarCaptureTests.Flex_Row_Page` and
  `node tools/ionic-ref/render.js ion-searchbar --bare --html '<div style="padding:16px;font-size:16px"><div style="display:flex;width:358px"><div style="flex:none;white-space:nowrap">Text that doesn't wrap</div><ion-searchbar value="A long search value that is wider than the box"></ion-searchbar></div></div>'`.
  A value longer than the field shows its start, as Chromium's unfocused input does, since [#337](https://github.com/wdcossey/Avonic/issues/337) (it showed its end before).
- An app's handler of any of its events that throws is logged (Avalonia's `Logger`, `Error`), and the searchbar goes on, as
  `emit()`'s `dispatchEvent` reports a listener's exception and returns (#360): a throwing `IonChange` or `IonBlur` at the blur
  still blurs it and centres it again, a throwing `IonFocus` still aligns it left, and a throwing `IonClear` or `IonCancel` still
  clears it. Avalonia's route stops at it, so the handlers after it on the route aren't called, which the DOM's would be.

## Extensions

Not in Ionic's API, but needed by the theme: the converters `FieldConverters.Or` (md's default icons) and
`FieldConverters.FlipUnlessDefault` (the default cancel arrow isn't mirrored), and `AvonicSearchbar.ErrorRadius` (the corners of a
validation error's ring). The native field is shared with the input and the textarea (`Controls/TextField/`).

- **Selected text** (Avonic's, no Ionic member): Ionic leaves `::selection` to the browser, which draws the system's highlight,
  and Avonic's native text box replaces the base theme's, which set one, so the theme draws it: primary, or in a coloured searchbar, whose field is the colour, its contrast,
  whatever the colour of the toolbar around it, at
  `Avonic.TextSelectionOpacity` (0.6, as Android 15's Material fields draw their accent, measured), the text in its own colour
  (`Avonic.TextSelectionColorBrush`, unset). Both keys are in `Tokens/Global.axaml`; set the opacity to 1 and the text colour for
  a solid highlight. `TextSelectionTests` reads it from the frame.
- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Value` takes part in
  Avalonia's data validation: an error the view model gives through `INotifyDataErrorInfo`, a setter that throws, or a value that can't
  be converted to the property's type. The searchbar keeps the user's value when the model rejects it.
  - **It has a look** ([#454](https://github.com/wdcossey/Avonic/issues/454)), which Ionic's doesn't: a 2 px ring inside the box's edge
    and a filled "!" beside the clear button, or in its place while that doesn't show. Nothing moves when it comes or goes. It's red
    (`Avonic.Color.Danger`); with `Color`, whose box the red can't be read on, it's the colour's contrast, the ring 4 px in.
    ![With an error, light and dark](compare/error-look.png)
  - Only an error turns it on, at once: `ion-touched ion-invalid` do nothing, as Ionic's searchbar ignores them. With no binding, use
    `DataValidationErrors.SetErrors` (below).
  - It doesn't say what's wrong. The app shows that, from `DataValidationErrors.GetErrors(searchbar)`, where an exception's
    `ToString()` has its stack: show its `Message`.
  - To restyle it, set `Avonic.Searchbar.Md.InvalidColor`, or style the parts. A plain style beats the ring's thickness and colour and
    the icon's picture and colour; with `Color`, the two colours need `:ion-color` in the selector. To turn it off, hide both parts with
    `:error` in the selector:

    ```xml
    <Style Selector="av|AvonicSearchbar /template/ av|AvonicIcon#PART_ErrorIcon">
        <Setter Property="Icon" Value="warning-sharp" />
    </Style>
    <Style Selector="av|AvonicSearchbar:error /template/ Border#PART_Error">
        <Setter Property="IsVisible" Value="False" />
    </Style>
    ```
  - A screen reader gets, on the native field, which is what it focuses, the first error's text (an exception's
    `Message`) as its help text, unless the app gives it one. A failed conversion of a
    `type="password"` searchbar gives none, as its text quotes what was typed; the raw errors on the searchbar still have it.
    An `ErrorConverter`'s text is taken as the app's own, so one that hands on the exception's `Message` hands on the password.
  - `DataValidationErrors.SetErrors(searchbar, …)` sets errors with no binding, such as a server's. An error can stay when the model clears
    it by itself: [Avalonia's](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).

## Known gaps

See [COMPARISON.md](COMPARISON.md#deliberate-differences-and-gaps): `dir` set on the searchbar itself mirrors everything; the typed text sits 0.5 px lower; only a tunnel key handler can stop Escape's clear; a disabled searchbar's buttons can't be reached, where Ionic's still can by Tab; the buttons have no automation invoke; focus scrolls the page only to bring the field just into view, where Chromium centres it. Tried in a real window by `tools/real-window`; not with a soft
keyboard, or on a device.

Measured in Chromium in #155, and not done: the host's `width: 100%` as a flex basis, and the `<input>`'s width from its `size`
of 20 when nothing stretches it. In an item's start or end slot Chromium's searchbar is 310 wide at 390, Avonic's 176; shrunk to
fit (`display: inline-block`) it's 325, its padding, the input's and 199 for 20 characters, where Avonic's is 176; beside a label
in an item's default slot, the label keeps its narrowest, 53, and the searchbar the rest, 273. Avonic's wants its field's own
width, the text's and the padding's, and takes no more unless something stretches it.
