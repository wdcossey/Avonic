# ion-datetime — Comparison

Ionic 9.0.11, md, headless Chromium, beside Avonic headless (Skia) at the same size and 2x. `ion-datetime` reads today's date, and
several of its props are JavaScript (`isDateEnabled`, `highlightedDates`, `titleSelectedDatesFormatter`), which `render.js --html`
can neither pin nor set, so the Ionic side comes from four measurement scripts on `render.js`'s phone (390 x 844 at 2x, mobile and
touch, Roboto from `tools/fonts/roboto/`) that wait as `render.js` does (`tools/ionic-ref/settle.js`), with the clock pinned to
2023-06-20 10:00 UTC (Playwright's `clock.setFixedTime`), the time zone UTC and the locale `en-US` unless a case names another. Each
page is an `ion-app` with the datetime 16 in from the top left. The raw output is [`ref/layout.json`](ref/layout.json) (29 layouts:
every part's box and text, the days, the columns and their options, the buttons), [`ref/behaviour.json`](ref/behaviour.json) (34
cases: events with their times and details, the state after each step, scroll positions frame by frame, real keys and clicks),
[`ref/intl.json`](ref/intl.json) (every `Intl` call Ionic makes, in 20 locales) and [`ref/locales.json`](ref/locales.json) (Arabic in
RTL, Japanese, British English, German, Korean, and a read-only calendar with adjacent days), with a frame of each case in
[`ref/`](ref/). The scripts aren't in the repo, as the swarm brief asks; their cases are the `M` rows and the numbered behaviours of
PLAN.md.

Avonic's frames are `AvonicDatetimeCaptureTests`, which assert each host's box against Chromium's (every one matches to 0.5 px but
Arabic's height, below), saved in [`compare/`](compare/) beside Ionic's. Not tried in a real window: `tools/real-window/drive.ps1` has
an `ion-datetime` section for the batch's runner.

| `date-time`, the default | A header, default buttons and Clear | `color="danger"` |
|---|---|---|
| ![](compare/side-dateTime.png) | ![](compare/side-title.png) | ![](compare/side-color.png) |

| Disabled | Read-only | `min` and `max` |
|---|---|---|
| ![](compare/side-disabled.png) | ![](compare/side-readonly.png) | ![](compare/side-minMax.png) |

| Adjacent days | The month/year wheel open | The time popover (the page) |
|---|---|---|
| ![](compare/side-adjacent.png) | ![](compare/side-monthYearOpen.png) | ![](compare/side-timePopover.png) |

| `preferWheel`, `date-time` | `time` | `month-year` |
|---|---|---|
| ![](compare/side-wheelDateTime.png) | ![](compare/side-time.png) | ![](compare/side-monthYear.png) |

| `ar-EG`, RTL | `ja-JP` | `ja-JP` wheel (year first) |
|---|---|---|
| ![](compare/side-localeArRtl.png) | ![](compare/side-localeJa.png) | ![](compare/side-localeJaWheel.png) |

| `en-GB` wheel (day first) | `de-DE`, Monday first | `ko-KR` time (AM/PM first) |
|---|---|---|
| ![](compare/side-localeEnGbWheel.png) | ![](compare/side-localeDe.png) | ![](compare/side-localeKoTime.png) |

| A clicked day, selected and focused (#326) | Down to the 22nd, focused alone | The clicked day, closer |
|---|---|---|
| ![](compare/side-focusedDay.png) | ![](compare/side-focusedDayKey.png) | ![](compare/side-focusedDayZoom.png) |

## Layout

Every host box is Chromium's (`Near` in each capture test): `date-time` 350 x 391, `date` 344, the wheels 200, the header 124, the
footer 52, `cover` 358, the month/year wheel open 248, and the time popover's content at (128, 389) 250 x 200 within 1 px. The parts
inside are Chromium's too (the days 42 x 42, 47.14 apart from 12.57; the month/year button 131 x 48; the arrows 48 x 48 at 254 and 302;
the time button 83 x 31 at 251).

| | Ionic | Avonic | |
|---|---|---|---|
| Arabic text | Chromium's fallback for Arabic | Avalonia's fallback, taller lines | **gap**: Roboto has no Arabic, and Avalonia's fallback font gives the header and the days taller lines, so the RTL page is 523.5 high, not 515. The positions are mirrored as Chromium's (the host 24 in, the arrows at the left) |
| The chevrons | ionicons' `chevron-back` | the same artwork | match: the stroke looks a little thinner at 2x, as every icon does (`compare-icons.js`) |
| A focused day's ring | a circle 50 across: `box-shadow: 0 0 0 4px` around the 42 px circle, its edge on the diagonal 25 from the centre; inside and in the ring one colour, rgb(204, 221, 251) on white | the same, by pixel | match, since [#326](https://github.com/wdcossey/Avonic/issues/326) (below) |

### Found after sign-off: the focused day's ring ([#326](https://github.com/wdcossey/Avonic/issues/326))

The ring was a rounded square, in two ways at once. The day clipped to its 42 x 42 box (a `Button` clips by default, where CSS's
`overflow` is `visible`), so the ring, a 50 x 50 `Border` 4 outside it, showed only in the day's corners; and that `Border` kept the
day's radius, 21, where a 50 px circle's is 25. And the ring was filled, under the day's own background, so a day focused but not
selected was darker inside (rgb(163, 194, 248), the accent at 0.36) than its ring; CSS draws an outer shadow outside the box only.

Measured in Chromium (the 15th clicked, then Down to the 22nd, as above; the frames are `ref/focusedDay.png` and
`ref/focusedDayKey.png`, from a measurement script on `render.js`'s phone with the clock pinned, not in the repo): the ring reaches
25 px from the day's centre across, down and along the diagonal, and Chromium draws a spread shadow's corner as CSS Backgrounds 3
says, the box's radius plus the spread, or `r + s(1 + (r/s - 1)^3)` for a radius under the spread (a 20 px spread: radius 0 → 0,
2 → 7.7, 5 → 16.2, 10 → 27.3, 21 → 41, 30 → 50.4, against the formula's 0, 7.4, 16.6, 27.5, 41, 50).

Now the day doesn't clip; its radius is `border-radius: 50%` of its own size (`BorderRadius.ToCornerRadius`), so a day restyled to
another square size is still a circle; and the ring is a border as wide as the spread, its corners a spread shadow's, from the day's
radius (`DatetimeCalendarDay.SpreadRadius`), so its inside edge is the day's and the day's own background fills the rest, as CSS's.
Avonic's ring reaches 25 px (49 to 50 device pixels at 2x, as Chromium's) and is rgb(204, 221, 251), inside and out. Both draw the
same faint seam where the ring meets the day, a unit or two in 255 along the row and the diagonal. The ring staying while the day
has focus, and the day having no ripple, are Ionic's and unchanged.

Two **deliberate differences**, reached only by restyling the day, which Avalonia's `Border` forces (worked out from the formulas,
not measured):

- **A day's corner radius under the 4 px spread:** a `Border` rounds its inside edge at the outer radius less its thickness, where
  CSS clips the shadow to the box's own edge. Under 4 px the formula's outer radius less 4 is smaller than the day's (`r - 4(1 -
  r/4)^3`: 1.5 for 2, 0 for 1, 2.94 for 3), so a sliver up to about half a pixel thick across each corner's diagonal is neither
  day nor ring. From 4 up, and at 0, the edges meet exactly. Ionic's default is 21.
- **A day restyled to a rectangle:** CSS's 50% is an ellipse at each corner; a `CornerRadius` has one radius per corner, so
  `BorderRadius.ToCornerRadius` takes the smaller (a 48 x 36 day is a pill of radius 18, not 24 by 18), and the ring follows it.

## Behaviour

| # | Behaviour | Result |
|---|---|---|
| B1 | Working, active, default and today parts | match (the utilities ported one for one; `DatetimeUtilsTests`) |
| B2 | A value in code: its month, its day, no `ionChange`; an unparsable one changes nothing; a list shows its last date's month | match (`valueProgrammatic`, `multipleValue`); null is **deliberate**, below |
| B3 | Time zones dropped, the wall clock kept | match (read from `parseDate`; Avonic parses with Ionic's own regex) |
| B4 | The value written; no value takes today's time | match (`clickDayNoValue`: `2023-06-22T10:00:00`) |
| B5 | A selection confirms at once without buttons, again on the same day; nothing when read-only | match (`clickDay`, `readonly`) |
| B6 | Confirm, the default buttons and the buttons slot; nothing chosen gives no value in the grid, the working parts with `preferWheel`; the parent overlay closes with `datetime-confirm` | match (`buttonsConfirm`, `confirmNoSelection`, `confirmNoSelectionWheel`, `inPopover`) |
| B7 | Cancel: `ionCancel`, the selection discarded, the month back; `datetime-cancel` | match (`cancelRevert`, `inPopover`) |
| B8 | Reset | match (`reset`) |
| B9 | The parent overlay's present discards an unconfirmed selection | match (`unconfirmedInPopover`) |
| B10 | Clear | match (`clear`) |
| B11 | The grid: 7 columns from `firstDayOfWeek`, blanks or adjacent days | match (`firstDay`, `adjacent`) |
| B12 | The month changes 50 ms after the scroll rests on the first or last month; a month outside min and max isn't snapped to | match in the logic. **Deliberate**: Avalonia's snapping after a touch swipe is its own (it jumps or aims a fling at the snap point, where Chromium eases), as for the picker and the segment view |
| B13 | Previous and next scroll smoothly (√distance / 60 s, measured 300 ms for 350 px), at once with `AvonicConfig.Animated` off; disabled outside min and max | match (`nextPrev`, `minMax`) |
| B14 | A value in another month is drawn in place of the next one and scrolled to | match (`valueProgrammatic`: one 300 ms scroll to September) |
| B15 | Today, the selected day, disabled days, `isDateEnabled` given `"2023-05-01"` for three months, the days' names | match (`isDateEnabled`, `isDateEnabledIso`: 92 calls) |
| B16 | Multiple: add, remove, the header's count and formatter | match (`multiple`) |
| B17 | Highlighted dates, never on the selected day | match (`highlighted`) |
| B18 | The month/year button and wheel; a month there is a selection | match (`monthYear`) |
| B19 | The keyboard: Tab to the working day, the arrows, Home, End, the pages, a disabled day, Enter | match (`keyboard`, `keyboardFirstDay`, `keyboardMin`). Followed, though odd: the arrows aren't mirrored in RTL (`keyboardRtl`) |
| B20 | The time button and its popover | match (`timeButton`, M9) |
| B21 | The time wheels: the cycles, the lists, min and max on their day, AM/PM | match (`minMaxTime`) |
| B22 | `presentation="time"` | match (`time`) |
| B23 | The date wheels and the combined date column with "Today" | match (`wheelChange`, `wheelDateTimeChange`) |
| B24 | The day wheel follows the month | match (`wheelChange`: 28 for February) |
| B25 | The header, its title and the selected date; `formatOptions` | match (`title`, `titleSlot`) |
| B26 | The footer buttons, disabled when read-only at full opacity | match (`title`, `readonly`) |
| B27 | Disabled | match (`disabledClick`) |
| B28 | Read-only browses but doesn't select | match (`readonly`, `readonlyAdjacent`) |
| B29 | In an item: `item-interactive`, `item-datetime` | match (`inItem`) |
| B30 | `size` | match (`cover`: 358) |
| B31 | Hidden in an overlay, the month/year wheel closes | **deliberate**: closed at the parent overlay's next present, as Avalonia doesn't say when an ancestor hides; the same as the picker's known gap |
| B32 | The locale | see below |
| B33 | An adjacent day with the default buttons | **deliberate** ([ADR 0005](../../decisions/0005-dont-copy-an-ionic-bug.md)): Ionic confirms at once (`adjacent`), Avonic waits for Done; `docs/infra/ionic-issues.md` |
| B35 | A date clamped to `max` and then cut to the month asked for | **deliberate** (ADR 0005, read in `manipulation.js`): Ionic can write a date past max (2021-01-28 for max 2021-01-15) and move max itself; Avonic cuts only a date that wasn't clamped; `docs/infra/ionic-issues.md` |
| B34 | Done with nothing chosen on a `time`, `month` or `year` wheel | **deliberate** (ADR 0005): Ionic writes no value (`confirmNoSelectionTime`), Avonic the time shown, as Ionic's comment means; `docs/infra/ionic-issues.md` |

Two inputs Ionic draws as garbage, which Avonic shows sensibly (read in `datetime.js`, not measured): a time alone (`"13:47"`) in a
grid presentation, which has no month for the calendar (Ionic renders `NaN` months and "Invalid Date"; Avonic shows the default
parts' month, today's, with the time), and a negative `firstDayOfWeek`, which JavaScript's `%` keeps negative (Avonic reads it in 0 to 6).
A month before year 1 or after 9999, beside a value at either end, has no days, as `DateTime` can't hold it.

`ionFocus` and `ionBlur` come once as focus enters and leaves the datetime, not as it moves between its parts (`keyboard`: one of
each); the inner buttons' own stop at the datetime. Match.

**`Value` set to null (#470), a deliberate difference**, the maintainer's decision: Ionic's `valueChanged` calls `processValue` only for a
value that isn't null, so the old day stays selected, and `confirm()` then writes it back (measured in 9.0.11: March 10, null, the
10th still selected, `confirm()`, March 10 again; the same for `undefined`, and for a list with `multiple`). A view model's null is meant to be no date, so Avonic clears the selection as `reset()` does, and shows today's month, as `reset()` and Clear do, and as
Ionic does for `''` and `[]` (measured). Before and after, headless: the 15th set to null, today the 20th.

![](compare/null-before-after.png)

- `confirm()` with nothing selected writes null in both, and the month stays (measured: the last of several dates tapped away). An empty list that a binding answers that null with (a
  view model that keeps its list from being null) leaves it too; set by an `ionChange` handler, it goes to today's month, as Ionic's code does.
- A date in the month shown, while the calendar still scrolls to another value's month or to today's, drops the scroll and stays:
  **deliberate** ([ADR 0005](../../decisions/0005-dont-copy-an-ionic-bug.md)), as Ionic ends on the other month; `docs/infra/ionic-issues.md`. No value
  drops the previous and next buttons' scroll too, as it shows today's month; a date in the month shown doesn't, as Ionic's
  (measured). Null during a touch fling isn't handled: from reading, the fling can go on to the month beside today's (not tried).
- A value in another month, or none, brings its time to the time wheel's hours too: **deliberate** (ADR 0005), as Ionic leaves the
  hours of the old value's half of the day, with none chosen; `docs/infra/ionic-issues.md`.

**Dates as values (#455), Avonic's own**: Ionic's `value`, `min` and `max` are strings, and Avonic's also take a view model's
`DateTime`, `DateOnly` and `TimeOnly`, read and written as the string of their digits, so everything above holds for them. Text is
read for them by the pattern `parse.js` uses, and its zone dropped, as `parseDate` drops it.

## Locale

ADR 0004's note for #46: .NET's `CultureInfo` does `Intl`'s job, measured against Chromium. `DatetimeIntlTests` compares every
`Intl` call Ionic makes (25 per locale) with `ref/intl.json` in 20 locales: **`en-US`, `pt-BR`, `ar-EG`, `he-IL`, `hi-IN`, `nl-NL`,
`pl-PL` and `fr-FR` match in every one**; the rest match except what `DatetimeIntlTests.Gaps` lists:

| Locale | What | Chromium | Avonic | Why |
|---|---|---|---|---|
| `en-GB` | a day's name, a full date | `Thursday 15 June` | `Thursday, 15 June` | .NET's long date has a comma CLDR's skeleton hasn't |
| `fa-IR` | the date column, a day's name, a long date | `پنجشنبه ۲۵ خرداد` | `خرداد ۲۵, پنجشنبه` | .NET's Persian long date is year first |
| `ru-RU` | the month and year | `июнь 2023 г.` (a no-break space) | `июнь 2023 г.` | .NET's pattern has a plain space |
| `ja-JP`, `ko-KR`, `de-DE`, `es-ES`, `th-TH` | the date column, the header | `6月15日(木)`, `6월 15일 (목)`, `Do., 15. Juni`, `jue, 15 jun`, `พฤ. 15 มิ.ย.` | `6月15日木`, `6월 15일 목`, `Do, 15. Juni`, `jue, 15 de jun`, `พฤ.ที่ 15 มิ.ย.` | Intl's short skeleton (`MMMEd`), which .NET hasn't; Avonic cuts down the long date |
| `sv-SE` | which comes first of day and month | day | month | .NET's short date is `yyyy-MM-dd` |
| `tr-TR`, `zh-CN`, `ja-JP` | a 12-hour time asked of a 24-hour locale | `ÖS 1:47`, `下午1:47`, `午後1:47` | `1:47 ÖS`, `1:47 下午`, `1:47 午後` | .NET has no 12-hour pattern for them, so AM/PM goes after |
| `ar-SA`, `th-TH` | the era | `١٤٤٤ هـ`, `2566` | `١٤٤٤ بعد الهجرة`, `พ.ศ. 2566` | .NET's era names and where it puts them |

What .NET doesn't do and Avonic does, all matching Chromium: Arabic-Indic and Persian digits (`DigitSubstitution`), the `h11` and
`h24` cycles, narrow day names, a day alone with its suffix (`15日`), and AM/PM as `AM`/`PM` in a 24-hour locale. "Today"
(`Intl.RelativeTimeFormat`) is a table of the 20 measured languages and Italian, and English otherwise. Measured on Windows, whose
.NET uses ICU. **Linux's .NET differs** (CI, Ubuntu's ICU 74): its `ShortestDayNames` are the short names (`Su`, `Mo`), which
Avonic cuts to their first letter in a cased script (so `S M T W T F S` as Chromium); it writes a narrow no-break space before AM
and PM, which Avonic writes as a space, as V8 does; and some locales' AM and PM come out in English (Korean, Hebrew, Thai), Hindi's
October is a later CLDR's, and `ar-SA` is Gregorian. `DatetimeIntlTests` compares every call on Windows and en-US and the narrow
days of the Latin and Cyrillic locales elsewhere. Android, iOS and macOS use their own ICU, and weren't measured.

## Deviation: the single grid (an option)

`CalendarRendering="SingleGrid"` (README, Extensions; #248, spike A) isn't Ionic's, and isn't the default: an app opts in, through
`AvonicConfig.DatetimeCalendarRendering` or a datetime's `CalendarRendering`. Ionic's calendar is three
months in a horizontally snapping scroller; the single grid is one month drawn again in place. What it shows is the same: its frame of
June 2023 (`AvonicDatetimeSingleGridTests.Capture_Single_Grid`) is pixel for pixel the scrolled calendar's
(`AvonicDatetimeCaptureTests.Reference_DateTime`), and each day's text, state, automation name and pseudoclasses equal the scrolled
calendar's working month in six cases (four locales, four first days, adjacent days, `Min`, `Max`, `IsDateEnabled` and
`HighlightedDates`). What differs, by design:

| | Ionic (and `ScrolledMonths`) | `SingleGrid` |
|---|---|---|
| A change of month | a smooth scroll of about 330 ms, then the month 50 ms after it rests (a `Background` timer in Avonic) | a fade: out 90 ms, the month, in 210 ms, on frames only |
| The heading | when the scroll rests (Pixel 8: 383 ms median) | at the end of the fade out (about 100 ms) |
| `animated: false` | the scroll jumps | the month changes at once |
| A swipe | drags the months with the finger, then snaps | changes the month once, at its end, past 50 px or a flick |
| A key to another month | the month drawn at once, the day focused on the next frame | the same fade, the key's day focused at the swap, so its ring fades in with the days |
| Days made | 126 (103 shown and templated in June 2023's three months) | 42 (34 shown) |

The swipe that doesn't follow the finger is the deliberate deviation. Elements on the `datetime-x1` perf page (one default datetime),
headless: 726 scrolled (725 before the grid's part, empty in this rendering, was added) and 292 as a single grid, as the two hidden
months' days were most of the calendar.

## The months either side, made later (#248, spike B)

Ionic renders the working month and the two either side at once, 126 days. Avonic's scrolled calendar makes only the working month's
42 at its first layout, and the others' when first needed (`AvonicDatetimeNeighbourMonthsTests`):

- **after its first two frames**, two weeks of days a frame, the next month then the previous, one datetime at a time (a page of
  several takes turns), so no frame makes much: six frames for one calendar;
- **at once**, before they can be seen, if anything needs them sooner: a touch or a pen pressed on the calendar (both, before it moves; not a mouse, which doesn't drag the scroller), the
  next or previous button and a value or an adjacent day in another month (that month, at the click, before the scroll), and any
  change of the scroller's offset toward one (a wheel, a key on the scroller, automation's `ScrollPattern`), in the same layout
  pass, so before it's drawn.

Meanwhile a month without its days is an empty page of the calendar's width and height, so the scroller has the same three pages,
offset and snap points, and a month outside `Min` and `Max` still isn't snapped to. **What a user sees and does is Ionic's**: the
swipe follows the finger and snaps, the buttons scroll, the keys change the month at once (they never needed the months either
side), and the today ring, the selection, `Min`, `Max`, `IsDateEnabled` and `HighlightedDates` are drawn as before when a month is made.

What can be told apart, measured headless, none of it on screen:

| | Ionic (and Avonic before) | Avonic now |
|---|---|---|
| Days made at the first draw | 126 | 42 |
| Elements on the `datetime-x1` perf page at the first layout | 725 | 296 |
| `IsDateEnabled` and a `HighlightedDates` function, at the first draw | called for the three months' days (B15: 92 calls) | for the working month's; the others' when each is made, a few frames later |
| The days of the months either side in the automation tree | from the first draw | from when they're made (Ionic hides those months from assistive technology, `aria-hidden`, so a reader skips them in both) |

So the scrolled calendar stays Ionic's rendering, with no new option. Headless and Pixel 8 numbers are in
`docs/infra/performance/README.md`, "The months either side".

## Not in Avonic

- `name` (an HTML form's hidden input) and `mode`, as the plan says.
- The iOS rubber-band fix, md has none.
