# ion-input — Comparison against the web component

> Ionic side: `node tools/ionic-ref/render.js ion-input --bare --html '<the snippet below>'` (Chromium, md, 390×844@2x) → [`ref/`](ref/).
> `ref/README.md` holds the exact command, and `ref/page.html` the page. The password toggle's own frame:
> `node tools/ionic-ref/render.js ion-input-password-toggle --bare --html '…'` → [`../ion-input-password-toggle/ref/`](../ion-input-password-toggle/ref/).
> Avonic side: `AVONIC_CAPTURE_DIR=… dotnet test` → `AvonicInputCaptureTests.Reference_Page` (headless Skia, 2×) → [`compare/`](compare/).
> Not tried in a real window (queued), or on a device.

```html
<ion-app style="position:static;display:block;contain:none;overflow:visible"><ion-list>
<ion-item><ion-input label="Start" placeholder="Placeholder"></ion-input></ion-item>
<ion-item><ion-input label="Floating" label-placement="floating"></ion-input></ion-item>
<ion-item><ion-input label="Floating" label-placement="floating" value="Value"></ion-input></ion-item>
<ion-item><ion-input label="Stacked" label-placement="stacked" placeholder="Placeholder"></ion-input></ion-item>
<ion-item><ion-input label="Fixed label that is long" label-placement="fixed" value="Value"></ion-input></ion-item>
<ion-item><ion-input label="Clear" clear-input value="Value"></ion-input></ion-item>
<ion-item><ion-input label="Password" type="password" value="secret"><ion-input-password-toggle slot="end"></ion-input-password-toggle></ion-input></ion-item>
</ion-list><div style="padding:0 16px;display:flex;flex-direction:column;gap:10px">
<ion-input fill="solid" label="Solid" label-placement="floating" helper-text="Helper text" counter maxlength="20"></ion-input>
<ion-input fill="outline" label="Outline" label-placement="floating" value="Value"></ion-input>
<ion-input fill="outline" shape="round" label="Round" label-placement="stacked" placeholder="Placeholder"></ion-input>
<ion-input label="No fill" label-placement="stacked" helper-text="Helper" value="Value"></ion-input>
<ion-input class="ion-touched ion-invalid" fill="solid" label="Invalid" label-placement="floating" helper-text="Helper" error-text="Error text" value="x"></ion-input>
<ion-input label="Disabled" disabled value="Value"></ion-input>
</div></ion-app>
```

(One line in the real command.) `Reference_Page` lays out the same content; the inputs outside the list sit in a 10 px
`StackPanel` with the page's 16 px Roboto.

The behaviours were measured with throwaway Playwright scripts against pages of inputs with ids (a mouse and keyboard in a
desktop context for the events, focus and hover; a mobile context for the boxes): the event order of typing, Enter, blur, a
value set in code, `clearOnEdit` with Shift, an arrow, a letter and Tab, the clear button focused and not, Tab to it and Enter,
the password toggle, a click on the label, `debounce`, the focused colours of each fill, hover, and the boxes of every
placement, fill, shape, slot and RTL. The numbers are in [PLAN.md](PLAN.md) and the tests.

## Frames

Ionic on the left, Avonic on the right:

![](compare/side.png)

| Ionic | Avonic |
|---|---|
| ![](ref/page.png) | ![](compare/avonic-page.png) |

### Ionic 9's start, control and end (#201)

`node <temp>/measure.js slots.html ionic-slots.png`, a throwaway script with `tools/ionic-ref/boxes.js`'s page and server, on
Ionic 9.0.11, a 390 px desktop page at 2×, with this body; Avonic: `AvonicInputCaptureTests.Slots_Page`.

```html
<ion-app style="position:static;display:block;contain:none;overflow:visible"><div style="padding:16px;display:flex;flex-direction:column;gap:10px">
<ion-input label="Floating start" label-placement="floating"><ion-icon slot="start" name="heart"></ion-icon></ion-input>
<ion-input label="Floating start" label-placement="floating" value="Value"><ion-icon slot="start" name="heart"></ion-icon></ion-input>
<ion-input label="Start" value="Value"><ion-icon slot="start" name="heart"></ion-icon><ion-icon slot="end" name="star"></ion-icon></ion-input>
<ion-input fill="outline" label="Outline start" label-placement="floating"><ion-icon slot="start" name="heart"></ion-icon></ion-input>
<ion-input fill="outline" label="Outline start" label-placement="floating" value="Value"><ion-icon slot="start" name="heart"></ion-icon></ion-input>
<ion-input fill="solid" label="Solid start" label-placement="floating" value="Value"><ion-icon slot="start" name="heart"></ion-icon></ion-input>
<ion-input label="Clear" clear-input value="Value"><ion-icon slot="end" name="star"></ion-icon></ion-input>
<div style="width:150px"><ion-input label="A long label that does not fit" value="Value"></ion-input></div>
</div></ion-app>
```

![](compare/side-slots.png)

Each row lines up, to the tests' tolerances (B11, B23 to B26). The last row's 2ch field shows the start of its value (`Va`), as
Chromium does, since [#337](https://github.com/wdcossey/Avonic/issues/337); it showed the end (`ue`) before.

The rows line up to a pixel down to the password row. From there Avonic drifts by 1 to 2 px: the password row is 49 in both,
but each 12 px line under a field is 15 px high in Avalonia and 14 in Chromium (Roboto's line height is 14.06 px, which
Chromium lays out at 14 and Avalonia rounds up), so each bottom is 1 px taller.

## Behaviours

| # | Behaviour | Result |
|---|---|---|
| 1 | `IonFocus`, then `IonInput` per edit with the value | Match |
| 2 | Enter commits `IonChange` once | Match |
| 3 | Blur commits `IonChange` if edited, then `IonBlur`; none without an edit, or after Enter committed it | Match |
| 4 | A value set in code raises nothing; an `IonInput` handler can replace the value | Match. Since [#332](https://github.com/wdcossey/Avonic/issues/332) it doesn't scroll the page to the input, focused or not: measured on 9.0.11, an `ion-input` 3,000 px down an `ion-content`, focused (2600), scrolled back to 0, then `value` set in code, 0; End with the caret already at the end, 0; ArrowLeft, 2186; typing, 2186; Backspace, 2186; an IME composition starting, 2186; typing with an `ionInput` handler that sets the value upper case, 2230 (a throwaway script). Until then a focused input scrolled back to its caret (`R12_*`). Since [#337](https://github.com/wdcossey/Avonic/issues/337) the input's own text scrolls as Chromium's: measured on 9.0.11, the native input's `scrollLeft` with an 82-character value set in code: unfocused, 0; focused by Tab, the text selected, 0; by a click in its middle, the caret there and 0; by `setFocus()` or `focus()`, 191, the caret at the end; by a click on its label, 250; focused with the caret and `scrollLeft` at 0, a longer value in code, 0, then End, the caret already there, 0; End from the caret at 0, 234; typing, 242; blurred, 0 again; dir="rtl", unfocused and by Tab, 0. Avonic, headless, `R12_*` (#337): 0, 0, 0, at the end (110.6 of 111), at the end, 0, 0, at the end, at the end, and 0; right to left, 0 and 0 (a throwaway probe). With the input in view the page stays at 0, and below the fold focus scrolls the page only to the input, as before (`measure.js`, a throwaway script) |
| 5 | `Debounce`: one `IonInput` with the last value, after the wait | Match, on `AvonicConfig`'s clock |
| 6 | `ClearOnEdit` on the first editing key, once per focus; ignored keys don't use it | Match. Text with no key down (a soft keyboard) also clears, where Chromium's `keydown` is `Unidentified` |
| 7 | The clear button: shown with a value, clears, keeps or takes focus; a press doesn't move focus; Tab and Enter reach it | Match |
| 8 | A click in the label focuses the field; not on the bottom or on a button in a slot | Match. **Difference:** while focused, Chromium blurs and refocuses (`ionBlur`, `ionFocus`, and an `ionChange` if edited); Avalonia keeps focus, so none of those |
| 9 | `SetFocus()`, `GetInputElement()` | Match. `GetInputElement()` is null before the input is in a tree, where Ionic's promise waits |
| 10 | An item's padding tap focuses the input | Match |
| 11 | Placements, measured | Match to 0.6 px: start, end, fixed, a long start label at 200, stacked's 377 px room, floating at rest and raised. Ionic 9: a slot no longer floats the label; the field fills what the label leaves (19 down, 37 tall) |
| 12 | A floating field is transparent until focus or a value | Match |
| 13 | 44 and 56 high | Match; a field with bottom text is 1 px taller (above). Ionic 9's dropped 1 px and 6 px margins: 94 and 56 at 40 px, as measured |
| 14 | The highlight: 2 px, grows from the centre over 200 ms, not in an item or with the outline | Match |
| 15 | Highlight colours: primary, a colour's base, valid, invalid; the label, caret and borders take it | Match |
| 16 | Solid: rest, hover (mouse and pen only), focus | Match |
| 17 | Outline: start, notch and end; the notch opens for a floating label; 2 px focused | Match; the notch for a slotted label is its width × 0.75 + 8 |
| 18 | Round shapes | Match |
| 19 | The bottom, the error replacing the helper, the counter and its formatter | Match |
| 20 | The clear button's box, icon and colour | Match |
| 21 | Ionic 9's start, control and end: the start slot before the label, the end after the clear button, 16 px from each | Match, to 1 px (B21, B23) |
| 22 | Disabled (0.38 as one, through an `OpacityMask`) and read-only | Match |
| 23 | Placeholder at 0.6 | Match |
| 24 | Type, inputmode, enterkeyhint, autocapitalize, autocorrect reach `TextInputOptions`; password masks | Set and tested on the `TextBox`. **Not tried with a soft keyboard**: there's no device |
| 25 | Autofocus | Match |
| 26 | Automation name, help text and required | Match; `Required` is set on the native input and tested, but nothing in Avalonia 12.1.4 reads `IsRequiredForForm`, and no screen reader was tried |
| 27 | The password toggle | Match; it doesn't take focus. 44 × 48 at the end of an item, as measured |
| 28 | RTL | Match: the row, the outline's start on the right, the label scaled from its top right |
| 29 | `min-width: 2ch`, the label giving way | Match: 17.98 from 132.02 in 150 px; the label 1 px wider from layout rounding (B24) |
| 30 | The outline label floated back over the start slot, at once on a change of the slot | Match: 16 from the host floating, 48 at rest (B25) |
| 31 | The outline floating label's room adds the slots back | Match (B26) |
| 32 | One click for slotted content | Nothing to do: no click from the host (B08) |

## Deliberate differences and gaps

- **A binding's validation error shows at once** (#379, an extension). Measured in Chromium on 9.0.11, a solid input with an
  `error-text`: `ion-invalid` alone looks as a valid one does, and so does an empty `required` one; the red and the text need
  `ion-touched` too. Avalonia's `TextBox` has `:error` as soon as it's shown, for a model with an error from the start, and with
  `FluentTheme` the error's text under it. The input does as the `TextBox` does, so a form whose model validates before anything
  is typed opens with its fields in red. The app's own classes still wait for both.
  ![As the form opens, and waiting for touched](compare/validation-when.png)
- **Where focus scrolls the page** is Avalonia's `ScrollViewer.BringIntoViewOnFocusChange`: the text box just into view, where
  Chromium centres it (an input 3,000 px down an 844 px `ion-content`: Tab 2588, `focus()` 2618). In a field taller than the
  page, which only a textarea is, focus brings the caret's line into the page's view too
  ([#340](https://github.com/wdcossey/Avonic/pull/340), `ion-textarea/COMPARISON.md`).
- **The highlight in an inactive window keeps its colour.** The selection is kept on blur and not painted, as Chromium's, since
  [#340](https://github.com/wdcossey/Avonic/pull/340)'s follow-up: measured on 9.0.11, all of an input's text
  selected, then focus to a button, `blur()` or the same value set in code: still selected, the highlight's colour in none of the
  field's pixels (28 % while focused); `setFocus()`: selected and painted, `scrollLeft` 0, as `focus()` reveals a caret but
  never a selection; a new value while blurred: the caret at its end. With another tab in front, Chromium paints the selection in
  grey, `(200, 200, 200)`; here it's the field's own colour, as Avonic has no second selection colour. The tab in front again, an
  input whose caret was at the end of its text shows its start (`scrollLeft` 0), here too. `KeptSelectionTests` reads
  each from the frame.
- **Selected text on its own colour can't be seen.** The highlight is the field's colour at 0.6 (the README's Extensions), whatever
  the host's `Color` ([#461](https://github.com/wdcossey/Avonic/issues/461); a coloured host's own was used before), so an input with
  no `Color` in a `primary` toolbar or item draws primary on primary, as a `danger` one does in a `danger` item. Chromium's highlight
  is the system's in every host, and faint on Ionic's primary: measured on 9.0.11, light, `(0, 84, 233)` to `(0, 69, 205)`, and on
  danger `(197, 0, 15)` to `(40, 52, 161)`. Ionic's caret, the same colour, can't be seen there either. An app gives the input another
  `Color`, or sets `Avonic.Input.HighlightColorFocused`, which the caret and the focused line take too. The
  [frames](../ion-searchbar/compare/461-selection-in-coloured-hosts.png), in a danger host.
- **A right press on an unfocused field** doesn't focus it, as Avalonia's doesn't focus any control; Chromium's does. It clears a
  selection that was kept, which isn't seen, so that a menu can't copy it; Chromium's puts the caret where it's pressed, which
  Avalonia's does on release.
- **Right to left, the caret at the end of a left-to-right value** (Latin text in a `dir="rtl"` field) is drawn at the end of the
  text, where Chromium draws it at the end of the line, its left. So focus from code reveals the other end of such a value
  (Chromium `scrollLeft` −249, here 0). An unfocused field and Tab show the start of the line in both (#337).
- **A click on the label while the field has focus** keeps focus; Chromium blurs and focuses again (above).
- **The date and time types** aren't declared, and a `number` field doesn't drop what isn't a number, as Chromium does.
- **An icon-only `ion-button` in a slot**: `input.md.css` makes it 40 px round with 8 px padding. That needs the button's own
  padding and radius keys per instance, which a `::slotted` rule can't set here; the button keeps its own look. Not measured
  further.
- **An app's `--background` and `--border-color` with a fill.** ion-input is scoped, not shadow DOM, so `:host(.input-fill-solid)`
  is `.sc-ion-input-md-h.input-fill-solid` in the page, and beats `ion-input.custom { --background: red }`: measured, the solid
  input stays `#f2f2f2` at rest, `#e6e6e6` hovered and `#d9d9d9` focused. A resource key has no specificity, so here the app's key
  wins at rest, which is the only way to set it, and the hover and focus colours beat it, as in Ionic.
- **`:host-context(ion-item)[slot=start|end] { width: auto }`** now matches (#131): the input is as wide as its content, where
  the native input wants Chromium's width for 20 characters, `ceil(ceil(20 × x) + round(xMax − xMin) − x)`, where `x` is the
  `x` glyph's advance and `xMax − xMin` is from the font's `head` table. Measured in Chromium at 16 px Roboto: 199 wide whatever
  the value, the label's 34.48 and 16 more. Fitted at 14 sizes from 12 to 32 px: the same at 11 (161, 186, 199, 211, 229, 249
  and 298 at 13, 15, 16, 17, 18.5, 20 and 24 px are tested), and 1 px out at 12, 28 and 32 px (150, 347, 397 against 149, 348,
  398), where Chromium's own advance seems to be whole. That's Chromium on Windows, which takes the `x` glyph as the character;
  Chromium on Android may take the font's average width, which isn't measured. Elsewhere, a container that sizes to its content
  still gives the input its text's width. The native input is `width: 100%`, which makes it compressible: with too little room
  an end slot's input gives way to a start slot's, 127 beside a 199, as in Chromium (#155), where it used to keep its 199.
- **The notch's `max-width`** for a label wider than the field isn't applied.
- **Ionic 9 eases the label's `max-width` with the float** (150 ms), so a long label doesn't show its floating width at full size.
  Here the room changes at once and only the transform eases: visible only for a floating label wider than the field, for 150 ms.
- **Bottom text** is 1 px taller (Avalonia's line height for 12 px Roboto).
- **A slotted label's text is read when it's set**, and when the slot's element is made, not each time its text changes, where
  Ionic's `aria-labelledby` follows the element. The field's own `Label` is always current.
- **The soft keyboard, IME composition, and haptics** are untested: there's no device here. A value set during composition waits,
  as Ionic's `isComposing` check does; that's tested with a preedit set by hand.
