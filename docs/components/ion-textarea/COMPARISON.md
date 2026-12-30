# ion-textarea — Comparison against the web component

> Ionic side: `node tools/ionic-ref/render.js ion-textarea --bare --html '<the snippet below>'` (Chromium, md, 390×844@2x) → [`ref/`](ref/).
> `ref/README.md` holds the exact command, and `ref/page.html` the page.
> Avonic side: `AVONIC_CAPTURE_DIR=… dotnet test` → `AvonicTextareaCaptureTests.Reference_Page` (headless Skia, 2×) → [`compare/`](compare/).
> Not tried in a real window (queued), or on a device.

```html
<ion-app style="position:static;display:block;contain:none;overflow:visible"><ion-list>
<ion-item><ion-textarea label="Start" placeholder="Placeholder"></ion-textarea></ion-item>
<ion-item><ion-textarea label="Floating" label-placement="floating"></ion-textarea></ion-item>
<ion-item><ion-textarea label="Stacked" label-placement="stacked" value="Two&#10;lines"></ion-textarea></ion-item>
<ion-item><ion-textarea label="Fixed" label-placement="fixed" rows="3" value="A fixed label, three rows, and a value that wraps onto the next line"></ion-textarea></ion-item>
<ion-item><ion-textarea label="Auto grow" label-placement="floating" auto-grow value="One&#10;two&#10;three"></ion-textarea></ion-item>
</ion-list><div style="padding:0 16px;display:flex;flex-direction:column;gap:10px">
<ion-textarea fill="solid" label="Solid" label-placement="floating" helper-text="Helper text" counter maxlength="100"></ion-textarea>
<ion-textarea fill="outline" label="Outline" label-placement="floating" value="Value"></ion-textarea>
<ion-textarea fill="outline" shape="round" label="Round" label-placement="stacked" placeholder="Placeholder"></ion-textarea>
<ion-textarea class="ion-touched ion-invalid" fill="solid" label="Invalid" label-placement="floating" helper-text="Helper" error-text="Error text" value="x"></ion-textarea>
<ion-textarea label="Disabled" disabled value="Value"></ion-textarea>
<ion-textarea placeholder="Cols 20" cols="20"></ion-textarea>
</div></ion-app>
```

(One line in the real command.) `Reference_Page` lays out the same content; the textareas outside the list sit in a 10 px
`StackPanel` with the page's 16 px Roboto. The last one is below the 844 px frame on both sides.

The behaviours were measured with throwaway Playwright scripts against pages of textareas with ids (a mouse and keyboard in a
desktop context for the events; a mobile context, 390 wide at 2×, for the boxes): the events of typing, Enter, blur, a value
set in code while focused, `clearOnEdit` with Shift, Enter and an arrow, `maxlength`, `autoGrow` as lines are typed, deleted and
set, `rows` 1, 2 and 4, `cols` 10, 20 and 40 with and without `autoGrow`, `wrap="off"`, and the boxes of every placement, fill,
shape and a slotted button. The numbers are in [PLAN.md](PLAN.md) and the tests. The colours of focus, hover, validity and RTL
come from the same rules as `ion-input`'s, word for word in `textarea.md.css`, and their tests reuse the input's measurements.

For #155, `tools/ionic-ref/boxes.js`, run in a mobile context (`isMobile: true, hasTouch: true`, as `render.js` has; without it
the scroll bar's room is 15, not 4), measured textareas in items' start and end slots: the default, a value, a placeholder, a
label, `cols="10"`, `auto-grow` with a short line, with `cols="10"` and with a long line, a stacked label, one beside a long
label and one in each slot; and `cols` 3, 7, 10, 33 at 12.5, 13, 13.5, 14.3, 15, 16, 16.6, 17 and 19.2 px, and 20 at 16 sizes
from 12 to 32 px.

## Frames

Ionic on the left, Avonic on the right:

![](compare/side.png)

| Ionic | Avonic |
|---|---|
| ![](ref/page.png) | ![](compare/avonic-page.png) |

The rows line up to a pixel down to the solid field's bottom text: every box is the same height, as the field's lines are
Chromium's `line-height: normal` (19 px for 16 px Roboto, where Avalonia's own is 18.75; see `TextareaNativeInput`). From
there Avonic is 1 px lower: a 12 px line under a field is 15 high in Avalonia and 14 in Chromium, as for `ion-input`.

### Ionic 9's start, control and end (#201)

`node <temp>/measure.js tslots.html ionic-slots.png`, a throwaway script with `tools/ionic-ref/boxes.js`'s page and server, on
Ionic 9.0.11, a 390 px desktop page at 2×; Avonic: `AvonicTextareaCaptureTests.Slots_Page`.

```html
<ion-app style="position:static;display:block;contain:none;overflow:visible"><div style="padding:16px;display:flex;flex-direction:column;gap:10px">
<ion-textarea label="Floating start" label-placement="floating"><ion-icon slot="start" name="heart"></ion-icon></ion-textarea>
<ion-textarea label="Start" value="Value"><ion-chip slot="start">Chip</ion-chip><ion-button slot="end">Go</ion-button></ion-textarea>
<ion-textarea label="Stacked" label-placement="stacked" value="Value"><ion-icon slot="start" name="heart"></ion-icon><ion-button slot="end" fill="clear">Go</ion-button></ion-textarea>
<ion-textarea fill="outline" label="Outline start" label-placement="floating" value="Value"><ion-icon slot="start" name="heart"></ion-icon></ion-textarea>
<ion-textarea fill="solid" label="Solid start" label-placement="floating" value="Value"><ion-icon slot="start" name="heart"></ion-icon></ion-textarea>
<ion-textarea label="Rows 1" rows="1" value="v"></ion-textarea>
</div></ion-app>
```

![](compare/side-slots.png)

Each row lines up, to the tests' tolerances.

## Behaviours

| # | Behaviour | Result |
|---|---|---|
| 1 | `IonFocus`, then `IonInput` per edit | Match |
| 2 | Enter types `\n` and raises only `IonInput` | Match. The line break is a line feed on every platform, as in Chromium: the text box's `NewLine` defaults to `\n` (an app's value wins, and its `\r\n` still becomes one line feed, though rewriting the text box's text for it clears its undo history), where Avalonia's `TextBox` would type `\r\n` on Windows, which `MaxLength` counts as two (#347; not run on Windows) |
| 3 | Blur raises `IonChange` when the value isn't what it was at focus, also when set in code meanwhile, then `IonBlur` | Match |
| 4 | A value in code raises nothing; an `IonInput` handler can replace it | Match. Since [#332](https://github.com/wdcossey/Avonic/issues/332) it scrolls neither the page nor the textarea's lines, focused or not: measured on 9.0.11, an `ion-textarea` `rows="2"` 3,000 px down an `ion-content`, focused, its caret and lines at the top, the page back at 0, then thirteen lines set in code: the page 0 and the textarea's `scrollTop` 0, the caret at the end; then typing, 2308 and 187 (a throwaway script). Until then a focused textarea scrolled to its caret (`R04_*`). Since [#337](https://github.com/wdcossey/Avonic/issues/337) focus brings the caret into its lines: measured on 9.0.11, `rows="2"` with thirteen lines set in code, its lines at the top: focused by `setFocus()`, `focus()` or Tab, `scrollTop` 188, the last line; by a click on its first lines, 0, the caret where clicked; blurred, the lines stay. Avonic, headless, `R04_*`: at the end (136 of 136) for code and Tab, 0 for a click, kept on blur; focused with the caret at 0, Control+End, at the end (Chromium 205, the end). With the textarea in view the page stays at 0 (`measure.js`, a throwaway script). Since [#340](https://github.com/wdcossey/Avonic/pull/340)'s follow-up, focus in a textarea taller than the page scrolls the page to the caret too: measured on 9.0.11, `rows="60"` with 50 lines, 1080 high in an 844 px `ion-content`, the caret on the last line: `setFocus()`, Tab, Shift+Tab or a click on the label, the page from 0 to 513; the caret on line 10, in view, it stays at 0 or 60; the caret at 0 and the page at 400, to 0; a click in the textarea, 0; a selection, below the fold or all of it, 0; another tab in front and this one back, 0, also with `setFocus()` called meanwhile. Avonic, headless, `R04_*`: the caret's line just into view for the same four, the page unmoved in the others but for the selection, below |
| 5 | `Debounce` | Match, on `AvonicConfig`'s clock |
| 6 | `ClearOnEdit`: Shift doesn't count; Enter clears and then types; an arrow clears; once per focus | Match. Text with no key down (a soft keyboard) also clears, as for the input |
| 7 | A click in the label focuses the field; not on the bottom or a slotted button | Match. **Difference** as the input's: while focused, Chromium blurs and refocuses |
| 8 | `SetFocus()`, `GetInputElement()` | Match |
| 9 | An item's padding tap focuses the textarea | Match |
| 10 | Rows: 72, 72, 102 for 1, 2, 4 (Ionic 9's 72 minimum); the field 46 in 72; a longer value scrolls inside | Match to 0.5 px |
| 11 | `AutoGrow`: 72, 72, 83, back to 72, 102 when set in code; never under `Rows` | Match |
| 12 | `Cols`: 84, 164, 324; full width with `AutoGrow`; 133 for 20 columns of 13 px, and 10 more sizes and counts (#155) | Match in a phone viewport. See the gaps for other platforms |
| 12a | In an item's start or end slot, `width: auto` (#155): 164 (20 columns) whatever the value or placeholder, the label's 58.52 more, `cols` 10 84; with `AutoGrow` 160 (no scroll bar's room), 80 for 10 columns, and a long line 342, what's left; an end one gives way to a start one, 162 | Match |
| 13 | `Wrap="Off"`; line breaks as line feeds; an unfocused field at its first lines | Match: one line, scrolling sideways. A pasted CR LF or CR becomes LF, with the caret after it, before the text box sees it, so it counts as one against `maxlength`: measured in Chromium 141, `a\r\nb` pasted into 7 characters of `maxlength="10"` keeps all three (#347). The textarea takes the paste over once its route is over, so any handler on the route that handles `TextBox.PastingFromClipboardEvent`, from the text box out to the window, still cancels it, as `preventDefault()` on Chromium's `paste` does. A value set in code leaves an unfocused field at its first lines, though the caret is at the end |
| 14 | Row placements: the label and the field 18 down (the control's padding), 16 apart; end; fixed 100; at most 200; an app's padding keys | Match to 0.8 px |
| 15 | Column placements: 72 high, the label on the field and raised, the field 8 under it and 39 high (19 down and 47 with the outline); hidden until focus or a value; a slot doesn't float it | Match to 0.8 px |
| 16 | Ionic 9's 72 minimum, in every fill and placement | Match |
| 17 | The highlight | Match |
| 18 | Highlight colours on the highlight, caret, label and bottom border | Match |
| 19 | Solid: rest, hover (mouse and pen only), focus | Match |
| 20 | Outline and round shapes | Match |
| 21 | The bottom, error text, the counter and its formatter | Match; the bottom's text 1 px taller |
| 22 | Ionic 9's slots: before the label and after the field, `--padding-top` down (18, 20 in a column); a button 7 down | Match |
| 23 | Disabled (0.38 as one, through an `OpacityMask`) and read-only | Match |
| 24 | Placeholder at 0.6 | Match |
| 25 | `Inputmode`, `Enterkeyhint`, `Autocapitalize`, multi-line, `Maxlength` | Set and tested on the `TextBox`. **Not tried with a soft keyboard**: there's no device |
| 26 | Autofocus | Match |
| 27 | Automation name, help text and required | Set on the native textarea and tested; no screen reader tried |
| 28 | RTL | Match, by the input's numbers (the same rules) |
| 29 | Start, control and end side by side | Match to 0.6 px (B29) |
| 30 | 2ch | Match: 17.98 (B30) |
| 31 | The outline label over the start slot | Match: 16 from the host, the field at 48, 19 down (B31) |

## Deliberate differences and gaps

- **A binding's validation error shows at once** (#379, an extension), as the input's does, where Ionic waits for `ion-touched`:
  [measured there](../ion-input/COMPARISON.md#deliberate-differences-and-gaps).
- **Where focus scrolls the page.** Chromium centres the caret's line; Avalonia's least scroll brings it just into view, as it
  brings the text box (`ion-input`'s [comparison](../ion-input/COMPARISON.md#deliberate-differences-and-gaps)). `compare/side-tall-focus.png` has
  both, after `setFocus()` on a textarea of 30 rows in a 300 px page, Ionic's on the left. With a selection
  rather than a caret, Chromium's `focus()` doesn't scroll the page at all, even to a textarea wholly above it (measured on 9.0.11,
  the page at 1500 stays); here the page's scroller brings the text box into view, as any control given focus.
- **A selection in an inactive window**, **one on its own colour** (in a `primary` toolbar or item), and **a right press on an
  unfocused textarea**, are as `ion-input`'s (the same
  comparison). A selection kept on blur matches: measured, all of thirteen lines selected and blurred, still selected, none of its
  colour in the field; Tab or `setFocus()` has it back, painted, and doesn't scroll the lines to it (`scrollTop` 0 stays).
- **`cols` on other platforms.** The width is `ceil(cols × c) + 4`, where `c` is the `x` glyph's advance, or that rounded when
  it rounds up, which is what Chromium on Windows does in a phone viewport (it takes `x` when the font reports no average width,
  and keeps 4 px for a mobile overlay scroll bar; 15 in a desktop context). The rounding is fitted, not read from Chromium's
  source: it matches all 36 widths measured at 9 sizes (12.5 to 19.2 px) of 3, 7, 10 and 33 columns, and 16 sizes (12 to 32 px)
  of 20, where rounding `c` always, as before #155, was 9 px narrow at 13 px. Chromium on Android reads the font's own average
  width (Roboto's is 9.07 px at 16 px), so a real phone would be wider. Not measured on a phone.
- **A click on the label while the field has focus** keeps focus; Chromium blurs and focuses again, as for the input.
- **An icon-only `ion-button` in a slot**: `textarea.md.css` makes it 40 px round with 8 px padding; it keeps its own look, as in
  `ion-input` (Chromium's slotted button in the reference is 40 × 40; Avonic's is the default button's size).
- **An app's `--background` and `--border-color` with a fill**, and **`--padding-top` when floating or stacked**: a resource key
  has no specificity, so the app's key wins at rest, where Ionic's host-class rule would beat `ion-textarea { … }`.
- **`:host-context(ion-item) { align-self: baseline }`** isn't applied: the textarea sits in an item as any child does. Alone in
  an item, as measured, the box is the same.
- **The notch's `max-width`** for a label wider than the field isn't applied.
- **Ionic 9 eases the label's `max-width` with the float**; here the room changes at once and only the transform eases, as for
  the input.
- **`--padding-top` and `--padding-bottom` floating or stacked**: Ionic 9's `:host(.textarea-label-placement-stacked)` sets 20 and
  6, which beat an app's plain `ion-textarea { --padding-top }` by specificity; here the app's key wins, as for the other keys.
- **Bottom text** is 1 px taller (Avalonia's line height for 12 px Roboto); a row's label text is 18.75 high, not 19, as the label
  isn't the field and keeps Avalonia's own line height. Neither changes a box above.
- **Touch scrolling** inside a textarea that's inside a page that scrolls is untried: there's no device here.
- **The soft keyboard, IME composition, and haptics** are untested. A value set during composition is written at once, as
  `textarea.js` does (it has no `isComposing` check, unlike `input.js`), tested with a preedit set by hand.
