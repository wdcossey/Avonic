# Ionic issues

Things in Ionic that looked wrong while building Avonic, which Avonic doesn't copy, kept here for an upstream report later. **None
has been reported.** Add to this as they're found, with a minimal page, the versions, what happens and what Avonic does, and say
how sure it is. Check each against the current Ionic before submitting ([#221](https://github.com/wdcossey/Avonic/issues/221)).

## `ion-action-sheet`: an inline sheet with radios loses its checked one when it's presented

**Measured in Ionic 9.0.11, md, headless Chromium (#40), and the cause read in `action-sheet.js`.** A minimal page:

```html
<ion-app>
  <ion-button id="open">Open</ion-button>
  <ion-action-sheet trigger="open"></ion-action-sheet>
</ion-app>
<script>
  document.querySelector('ion-action-sheet').buttons = ['Apple', 'Banana', 'Cherry'].map((text, i) => ({
    text, htmlAttributes: { role: 'radio', 'aria-checked': i === 1 ? 'true' : 'false' },
  }));
</script>
```

After a tap on Open, every radio has `aria-checked="false"` and `tabindex="-1"`, none is `.action-sheet-selected`, and Tab from the
sheet skips all of them to the next button (`docs/components/ion-action-sheet/ref/radios-inline.png`, `ref/layout.json`
`"radios-inline"`). The same buttons in a sheet from `actionSheetController.create`, as `ion-select` makes it, show Banana checked
(`ref/radios.png`).

`buttonsChanged` stores the checked button's id, `action-sheet-button-${overlayIndex}-${index}`. `present()` then moves an inline
sheet to the app root (`delegateController.attachViewToDom`), whose `connectedCallback` runs `prepareOverlay` again and gives the
sheet a new `overlayIndex`, so the render's ids no longer match the stored one. A sheet made by the controller isn't moved.

A second, read and not measured: `buttonsChanged` and `selectRadioButton` count a button's index in all the buttons, the cancel
button included (`getButtons().indexOf`), and `renderActionSheetButtons` counts it in the buttons it renders, without the cancel
button. A cancel button before the radios would shift every radio's id by one.

**Avonic** keys the checked radio by the button's `Id`, or its place among the rendered buttons, so an inline sheet and a sheet made
in code both show it, and the cancel button's place doesn't matter. Recorded in `docs/components/ion-action-sheet/PLAN.md` and
`COMPARISON.md`.

## `ion-menu`: the focus trap's `lastFocus` isn't cached, so focus leaving the menu always lands on its last element

**Measured in Ionic 9.0.11, md, headless Chromium (#44), and the cause read in `menu.js`.** A minimal page:

```html
<ion-app>
  <ion-menu content-id="main"><ion-content><button id="a">A</button><button id="b">B</button><button id="c">C</button></ion-content></ion-menu>
  <div class="ion-page" id="main"><ion-content><button id="m">Main</button></ion-content></div>
</ion-app>
<script>document.querySelector('ion-menu').open();</script>
```

Once it's open, Tab goes `ion-menu`, A, B, C, then C again and again; `document.getElementById('m').focus()` lands on C, not A
(`docs/components/ion-menu/ref/focus.txt`, mobile and desktop alike). Shift+Tab from A goes to `ion-menu`, then `body`, then C.

`trapKeyboardFocus`'s comment says "We cache the value here to avoid that": `focusFirstDescendant(el)` raises a `focus` event that
sets `this.lastFocus` to the first element before the check `this.lastFocus === doc.activeElement` runs. But nothing is cached, so the
check is always true, and every focus that leaves goes to the first element and then at once to the last. Tab past the last element
should wrap to the first. A fix: `const lastFocus = this.lastFocus;` before `focusFirstDescendant(el)`, and compare that.

**Avonic** copies what Ionic does, as it's what an app sees today (`AvonicMenu.TrapKeyboardFocus`, test
`B12_Focus_Leaving_The_Menu_Lands_On_Its_Last_Element_As_Ionics_Trap_Does`); if Ionic fixes it, so should Avonic. Fairly sure: the
measurement and the code agree.

## `menuController`: two menus asked to open in the same tick both open

**Measured in Ionic 9.0.11, md, headless Chromium (#44), the cause read in `utils/menu-controller/index.js`.** With two closed menus, `a`
at the start and `b` at the end, `Promise.all([a.open(), a.close(), b.open()])`, called in one tick, resolves `[true, false, true]`
with two `ionWillOpen`s and two `ionDidOpen`s, and leaves both menus open (`docs/components/ion-menu/ref/measurements.txt`, `double`).

`_setOpen` checks `isAnimatingSync()` and then `await this.getOpen()` before the open menu is closed and the new one starts: two calls
in one tick both pass the check before either has started, so the controller's one-open-at-a-time rule doesn't hold.

**Avonic** checks and starts in one synchronous step, so the second open returns false (`docs/components/ion-menu/COMPARISON.md`,
deliberate differences). Fairly sure of the cause; the measurement is direct.

## `ion-menu`: ways to leave a menu "animating" for good, after which no menu opens

**Read in `menu.js` (Ionic 9.0.11), not measured in Chromium (#44).** `menuController._setOpen` refuses every menu while any menu's
`isAnimating` is true, so a menu left with it set stops them all:

- **Disabled during a swipe.** `updateState` sets `operationCancelled` when a menu is disabled while animating. Only `_setOpen`
  clears it, after its own animation, and a swipe never goes through `_setOpen`. Enabled again, the next `open()` plays, finds the
  flag, returns false and never calls `afterAnimation`: `isAnimating` stays true.
- **A type with no animation.** `beforeAnimation` sets `isAnimating`, then `loadAnimation` throws "animation not registered" (a
  type cleared, or a builder that throws), and nothing sets it back.
- **Removed while it plays.** `disconnectedCallback`'s `close(false)` returns false while it animates, then `animation.destroy()`
  clears its finish callbacks, so the `play()` the open awaits never resolves. The element is unregistered, so this matters only if
  it's attached again (a framework moving it), when it registers still animating.

**Avonic** clears the cancel at the start of each operation, puts the menu back when no animation can be made, and closes a menu
detached mid-play at once, ending its play (`docs/components/ion-menu/COMPARISON.md`, deliberate differences, with tests).

## `ion-toast`: Tab never reaches a toast's buttons

**Measured in Ionic 9.0.11, md, headless Chromium, mobile and desktop (#38).** A minimal page:

```html
<ion-app>
  <button id="a">A</button>
</ion-app>
<script>
  const t = document.createElement('ion-toast');
  t.message = 'Saved';
  t.buttons = ['Undo', { text: 'Dismiss', role: 'cancel' }];
  document.querySelector('ion-app').appendChild(t);
  t.present();
</script>
```

With the toast shown, Tab from A goes to `body` and back to A, and Shift+Tab the other way: neither reaches Undo or Dismiss
(`docs/components/ion-toast/ref/extra.json`, `"tab"`). A button focused another way (a tap, `focus()`) does Tab to the next one, then
out of the toast.

`render()` gives the host `tabindex="-1"`, and Chromium leaves everything in the shadow tree of a host with a negative `tabindex` out
of sequential navigation, so the buttons' own `tabIndex: 0` and `ion-focusable` never count. A keyboard user can't reach an Undo.
Moving `tabindex="-1"` off the host (it's there so that `keyboardClose` can focus it) or onto the wrapper would fix it.

**Avonic** doesn't copy it: the buttons are tab stops after the page's last, as their `tabindex="0"` asks
(`B21_Buttons_Are_Named_And_Invokable_And_Tab_Reaches_Them_After_The_Page`). Sure of the measurement; the cause is the HTML
spec's rule for a shadow host with a negative `tabindex`.

## Overlays: a toast on top stops Escape and the hardware back button dismissing the overlay under it

**Measured in Ionic 9.0.11, md, headless Chromium (#38), and the cause read in `utils/overlays.js`.** Present an `ion-alert`, then an
`ion-toast` over it, and press Escape: nothing is dismissed (`docs/components/ion-toast/ref/behaviour.json`, `"overAlert"`). Once the
toast has gone, Escape dismisses the alert.

`connectListeners` adds the close watcher's condition with `NON_TOAST_OVERLAYS` ("Every overlay except toast, which doesn't trap focus
or close on back"), but its `keydown` and `ionBackButton` listeners take `getPresentedOverlay(doc)`, of every kind: the toast is on
top, it has no `backdropDismiss`, and nothing happens. On Android the back press then falls through to the next handler, such as the
router's, which navigates while the alert or modal stays. Passing `NON_TOAST_OVERLAYS` to those two `getPresentedOverlay` calls
would fix it.

**Avonic** doesn't copy it: `OverlayHost`'s Escape and back take the top overlay that isn't a toast
(`B12_A_Toast_On_Top_Doesnt_Stop_Escape_Dismissing_The_Alert_Under_It`). Sure: the measurement and the code agree.

## `ion-toast`: a toast presented again at another position keeps the old one's inline style

**Read in `animations/md.enter.js` (#38); not measured.** The md enter sets the wrapper's inline `transform` at the top and the bottom,
and its inline `top` in the middle, and neither clears the other. An inline toast (`isOpen`, `trigger`) presented in the middle and
then, after `position = 'bottom'`, again has `top: 398px` from the first and `bottom: 0` from its class, so CSS ignores `bottom` and
it shows at 398 with `translateY(-8px)`. Presented at the bottom and then in the middle, it keeps the bottom's `translateY`.

**Avonic** clears the transform for the middle, and its panel reads the middle's offset only in the middle
(`B1_Top_Is_8_Down_And_The_Middle_Is_Floor_Of_Half_The_Rest_With_No_Transform`). Fairly sure, from the code.

## `ion-datetime`: an adjacent day ignores the default buttons and the buttons slot

**Measured in Ionic 9.0.11, md, headless Chromium (#46), and the cause read in `datetime.js`.** A minimal page:

```html
<ion-datetime presentation="date" show-adjacent-days="true" show-default-buttons="true" value="2023-06-15T13:47:00"></ion-datetime>
```

A click on an adjacent day, July 3 in June's grid, raises `ionChange` with `2023-07-03T13:47:00` at once, before Done
(`docs/components/ion-datetime/ref/behaviour.json`, `"adjacent"`). A day of the month itself waits for Done.

`renderMonth`'s click handler for an adjacent day sets `activeParts` itself and calls `this.confirm()`, where every other selection
goes through `setActiveParts`, which returns early with `showDefaultButtons` or a `buttons` slot, and sets `hasUnconfirmedSelection`.
Ionic's own docs say the default buttons are what update the value. Calling `setActiveParts` (and then `animateToDate`) instead would
fix it, and also let the parent overlay's present discard the selection as it does for any other.

**Avonic** doesn't copy it: an adjacent day is selected as any other, then its month is shown
(`B33_An_Adjacent_Day_Waits_For_Done_And_Shows_Its_Month`). Sure: the measurement and the code agree.

## `ion-datetime`: Done with nothing chosen clears the value of a time, month or year wheel

**Measured in Ionic 9.0.11, md, headless Chromium (#46), and the cause read in `datetime.js`.** A minimal page:

```html
<ion-datetime presentation="time" show-default-buttons="true"></ion-datetime>
```

Done, with the wheel untouched, raises `ionChange` with no value, and the value stays unset, though the wheel shows a time
(`ref/behaviour.json`, `"confirmNoSelectionTime"`). With `presentation="date" prefer-wheel="true"` the same Done writes the time
shown, `2023-06-20T10:00:00` (`"confirmNoSelectionWheel"`).

`confirm()` writes the working parts when nothing is selected only `if (preferWheel)`, under the comment "If the datetime is using a
wheel picker, but the active parts are empty, then the user has confirmed the initial value (working parts) presented to them." The
`time`, `month`, `month-year` and `year` presentations always show a wheel (the `preferWheel` docs say so), so the comment's case is
theirs too. `!this.isGridStyle` in place of `preferWheel` would fix it.

**Avonic** writes the working parts for every wheel presentation (`B34_Done_With_Nothing_Chosen_On_A_Time_Wheel_Writes_What_It_Shows`).
Fairly sure: the comment says what's meant, but an app could rely on no value.

## `ion-datetime`: a wheel can write a date past `max`

**Read in `utils/manipulation.js` (#46); not measured.** `validateParts` clamps the parts to `min` and `max` (`clampDate` returns
`maxParts` itself), and then, if the day asked for is past the end of the month asked for, sets the day of that clamped copy, which is
`maxParts`, to the length of the month asked for. With `max="2021-01-15"` on a date wheel, the 29th of February 2020 moved to 2021
gives 2021-02-29, past max, so it's clamped to 2021-01-15, and then cut to February's 28 days: the value is `2021-01-28T23:59:00`,
13 days past max, and `maxParts` itself is now the 28th, so max has moved for the rest of the datetime's life. Cutting the day only
when the parts weren't clamped would fix both.

**Avonic** cuts the day only when the date wasn't clamped (`ValidateParts_Keeps_A_Date_Clamped_To_Max_Whole`), and its parts are
values, so max can't move. Fairly sure, from the code.

## `ion-datetime`: two values set quickly can end on the first one's month

**Measured in Ionic 9.0.11, md, headless Chromium (#470), and the cause read in `datetime.js`.** A minimal page:

```html
<ion-datetime presentation="date" value="2023-03-10"></ion-datetime>
<script>
  const datetime = document.querySelector('ion-datetime');
  setTimeout(() => {
    datetime.value = '2023-06-20';
    setTimeout(() => datetime.value = '2023-03-12', 20);
  }, 1000);
</script>
```

It ends showing June with nothing selected in it, and its value is March 12 (the same with 1, 20, 40 and 60 ms between the two).

The first value's `animateToDate` scrolls to June, and `workingParts` stays March until the scroll rests. The second value's month is
then the working month, so `processValue` sets the working parts at once and leaves the scroll and `forceRenderDate` as they are, and
the scroll ends in June.

**Avonic** drops the scroll, and the value's month stays (`DatetimeClearedValueTests`). Null and then a date does it too, as Avonic's
null goes to today's month.

## `ion-datetime`: after a value in another month, the time wheel's hours are the old value's half of the day

**Measured in Ionic 9.0.11, md, headless Chromium (#470), and the cause read in `datetime.js`.** A minimal page:

```html
<ion-datetime value="2023-03-10T13:47:00"></ion-datetime>
<script>
  setTimeout(() => document.querySelector('ion-datetime').value = '2023-06-20T09:00:00', 1000);
</script>
```

The time button then opens a wheel whose hours are 12 to 23, with the value 9, so none is chosen, beside AM. A value in the same month
(`2023-03-20T09:00:00`) gives 0 to 11. An empty value (`''`), and so `reset()` and Clear, which take the same path, does it too when
the old time was in the other half of the day.

`animateToDate` moves only the month, day and year of `workingParts`, as the scroll rests, and `getTimeColumnsData` makes the hours
from `workingParts`, while the chosen hour is the active part's.

**Avonic** gives the working parts the value's time as the scroll starts (`DatetimeClearedValueTests`).

## `ion-datetime-button`: the `month` and `year` presentations are formatted by `formatOptions.time`

**Measured in Ionic 9.0.11, md, headless Chromium (#79), and read in `datetime-button.js`.** A minimal page:

```html
<ion-app>
  <ion-datetime-button datetime="dt"></ion-datetime-button>
  <ion-modal keep-contents-mounted="true"><ion-datetime id="dt" presentation="month"></ion-datetime></ion-modal>
</ion-app>
<script>
  const dt = document.getElementById('dt');
  dt.formatOptions = { date: { month: 'short' }, time: { hour: '2-digit', minute: '2-digit' } };
  dt.value = '2024-07-15T13:47:00';
</script>
```

The button reads `01:47 PM`, a time, for a month picker (`docs/components/ion-datetime-button/ref/behaviour.json`, `x_fo0_month`).
With only `{ date: { month: 'short' } }` it reads `July`, the date's options ignored (`x_fo1_month`); `presentation="year"` with
`{ date: { year: '2-digit' } }` reads `2024` (`x_fo2_year`), and with `{ time: { hour: '2-digit' } }`, `01 PM` (`x_fo3_year`).
`setDateTimeText` formats `month` with `formatOptions?.time ?? { month: 'long' }` and `year` with `formatOptions?.time ?? { year:
'numeric' }`, where the `month-year` case just above it reads `formatOptions?.date`. The datetime itself formats those presentations by
`formatOptions.date` and warns when it's missing ("The 'month' presentation requires a date object in formatOptions"), so `time` looks
like a copy of the wrong line.

**Avonic** formats both by `formatOptions.date` (`Jul`, `24`), `B13_Month_And_Year_Are_Formatted_By_The_Date_Options`. Sure, from the
code and the measurement.

## `ion-loading`: a second `present()` starts a second duration timer, which can dismiss a later presentation

**Read in `loading.js` (#41), and its parts measured in Ionic 9.0.11, md, headless Chromium.** A minimal page:

```html
<ion-app>
  <script>
    const loading = document.createElement('ion-loading');
    loading.message = 'Loading...';
    loading.duration = 1000;
    document.querySelector('ion-app').appendChild(loading);
    loading.present();
    setTimeout(() => loading.present(), 500);   // already presented: the shared present() returns at once
    setTimeout(() => loading.present(), 1300);  // after the first timer's dismiss: presented again
  </script>
</ion-app>
```

`present()` runs `await present(this, …)`, which returns at once when the loading is already presented, and then always sets
`this.durationTimeout = setTimeout(() => this.dismiss(), this.duration + 10)`. The second call starts a timer for 1510 ms and loses the
first one's handle; the first still dismisses at about 1230 (200 ms of enter, then 1010) (measured: `willDismiss` 516 ms after `didPresent` for a duration of 500),
and the second then dismisses the presentation made at 1300 only 210 ms in, where its own timer would have run to about 2530. `dismiss()`
clears only the last handle, so a dismiss by hand doesn't stop the earlier one either.

**Avonic** starts the timer only when a present presents it (`OnPresented`), so a second `Present()` does nothing, and each
presentation has one timer, which its dismiss clears (`B7_A_Second_Present_Starts_No_Second_Timer`). Fairly sure, from the code; the
whole sequence hasn't been run in Chromium.

## `ion-loading`, `ion-toast`: a `duration` past 2^31 - 1 ms dismisses at once

**Measured in headless Chromium (#41); the cause is the browser's `setTimeout`.** Both pass `duration` (plus 10 for the loading) to
`setTimeout`, whose delay is a 32-bit integer: `setTimeout(fn, Infinity + 10)` and `setTimeout(fn, 3e9 + 10)` fire after 0 ms, while
`setTimeout(fn, 2147483647)` doesn't fire within 3 s. So `duration: Infinity`, which an app means as "until it's dismissed", shows the
overlay and dismisses it as soon as it's presented. **Avonic** never dismisses one that long by itself
(`AvonicLoadingTests.B7_A_Duration_Too_Long_For_A_Timer_Never_Comes`, and the toast's `B7_A_Duration_Too_Long_For_A_Timer_Never_Comes`).
Sure: measured.

## `ion-nav`: a string in `insertPages` or `setPages` throws a `TypeError`

**Measured in Ionic 9.0.11, md, headless Chromium (#130; `docs/components/ion-nav/ref/measurements.txt`, M8).** With a nav loaded,
`nav.insertPages(-1, ['page-three'])` rejects with `TypeError: Cannot use 'in' operator to search for 'component' in page-three`, and so
does `setPages(['page-one', 'page-two'])`. Their type is `NavComponent[] | NavComponentWithProps[]`, and a tag name is a
`NavComponent`: `convertToViews` tests `'component' in page`, which throws on a string. `{ component: 'page-three' }` works.

**Avonic** takes any page form in the list (`N22_InsertPages_and_SetPages_take_a_bare_page_form`). Sure: measured.

## `ion-nav`: a failed transition drops the calls queued behind it, which never settle

**Measured in Ionic 9.0.11, md, headless Chromium (#130; `ref/extra.txt`, X1b).** A minimal page:

```html
<ion-app><ion-nav root="page-one"></ion-nav></ion-app>
<script>
  const nav = document.querySelector('ion-nav');
  nav.push('page-two');      // resolves true
  nav.pop();                 // resolves true
  nav.pop();                 // rejects: navigation stack needs at least one root page
  nav.push('page-three');    // never resolves or rejects, and never runs
</script>
```

`failed()` empties `transInstr` (`this.transInstr.length = 0`) and settles only the failed call; the others are dropped without
calling their `resolve`, `reject` or `done`, so an `await` on one waits for ever. **Avonic** drops them too, and completes each with
false (and `done(false, false)`) (`N21_A_failure_drops_the_calls_queued_behind_it_and_each_completes_false`). Sure: measured.

## `ion-nav`: moving the nav in the DOM empties it, and a nav in an inline `ion-modal` shows nothing

**Measured in Ionic 9.0.11, md, headless Chromium (#130; `ref/extra.txt`, X7 and X8).**

```html
<ion-app>
  <ion-button id="open">Open</ion-button>
  <ion-modal trigger="open"><ion-nav root="page-one"></ion-nav></ion-modal>
</ion-app>
```

After a click on Open the modal is empty: `getLength()` is 0 and the nav has no children. `disconnectedCallback` unloads and removes
every view, and `componentDidLoad`, which sets `root`, runs once, so when `present()` moves the inline modal to `ion-app` (its delegate's
`attachViewToDom`) the nav comes back with nothing. The same with any nav moved to another parent (X8). Frameworks that mount the
modal's content only when it's presented don't meet it; core's inline modal does.

**Avonic** keeps the stack across a detach: Avalonia moves controls routinely (`InlinePlacement` moves an inline overlay at every
present) and has no "destroyed" (`N20_A_nav_moved_to_another_parent_keeps_its_stack`,
`N20_A_nav_in_an_inline_modal_keeps_its_stack_through_present_and_dismiss`). Sure: measured.

## `ion-nav`: a call from an `ionNavWillChange` handler runs alongside the transition that raised it

**Read from `nav.js` in Ionic 9.0.11 (#130), not run.** `runTransition` emits `ionNavWillChange` and only then sets
`isTransitioning = true`. A handler that calls `push()` (even with `skipIfBusy`) finds the nav not busy, so `nextTrns` starts a second
`runTransition` while the first is still on its way: both read the active view and change the stack, and the first's end clears
`isTransitioning` while the second runs. A handler that pushes each time recurses. **Avonic** marks the nav busy before the event, so
such a call is skipped (`skipIfBusy`) or queued behind
(`AvonicNavTests.N10_A_call_from_an_IonNavWillChange_handler_waits_its_turn`). Fairly sure, from the code.

## `ion-nav`: a `done` callback that throws is called again, and then the nav stays busy for good

**Read from `nav.js` in Ionic 9.0.11 (#341), not run.** `runTransition` calls `success(result, ti)`, which calls `ti.done(...)` before
`ti.resolve`, inside the `try` whose `catch` calls `failed(rejectReason, ti)`. So a `done` that throws is called a second time, from
`fireError`, as `ti.done(false, false, rejectReason)`: the exception in the third place, `enteringView`, not as a reason (a quirk of
its own; Avonic passes it as `error`); when it throws again, as the same callback usually does, the exception leaves the
`catch`, so `this.isTransitioning = false` and `nextTrns()` never run: the call never settles, and every later call is queued
behind a transition that never ends (or skipped, with `skipIfBusy`). A minimal page:

```html
<ion-app><ion-nav root="page-one"></ion-nav></ion-app>
<script>
  const nav = document.querySelector('ion-nav');
  nav.push('page-two', null, null, () => { throw new Error('app'); }); // done called twice; never settles
  nav.push('page-three');                                              // never runs
</script>
```

**Avonic** calls `done` once and logs its exception, as the DOM reports a listener's; the call settles and the queue goes on
(`AvonicNavTests.N25_A_throwing_done_callback_is_called_once_and_the_call_settles_and_the_queue_runs`). Fairly sure, from the code.

## `createAnimation`: an `onFinish` that throws leaves `play()` waiting for good

`afterAnimation` calls the `afterAddRead`, `afterAddWrite` and `onFinish` callbacks in plain loops, and `play()` resolves through a
one-time `onFinish` of its own, which comes last. So a callback of an app's that throws, in a custom `leaveAnimation` say, stops the
loop: the promise never settles, `parentAnimation.animationFinish()` isn't called, and an overlay's `dismiss()` waits for ever, the
overlay still there and its lock held. Read from `utils/animation/animation.js`, not run.

**Avonic** logs each callback's exception and runs the rest, so the play completes (#387).

## `ion-split-pane`: the old main keeps its mark when `contentId` changes, so two children share the room

**Measured in Ionic 9.0.11, md, headless Chromium (#78; `docs/components/ion-split-pane/ref/measurements.txt`, S20).**
`styleMainElement` adds `split-pane-main` to the child whose `id` is `contentId` at each `connectedCallback`, and never takes it off
another. With a visible pane at 390 wide, `contentId` changed from `main` to `main2` and the split pane attached again, both `#main`
and `#main2` have `split-pane-main`, and they share what the side leaves (60 px each, where `#main` had 112 alone). Ionic itself warns
that there can only be one main (`[ion-split-pane] - Cannot have more than one main node.`), and only when two children have the same
`id`. **Avonic** takes the mark off the old main
(`AvonicSplitPaneTests.B7_The_Mark_Moves_When_It_Is_Attached_Again_With_Another_ContentId`). Sure: measured.

## `ion-menu`: `display: hidden` on the backdrop in a visible split pane is invalid CSS

**Read in `menu.md.css`, Ionic 9.0.11 (#78).** `:host(.menu-pane-visible) ion-backdrop { display: hidden !important; }`: `hidden` isn't
a value of `display`, so the declaration is dropped, `!important` and all. Nothing shows for it: the backdrop measured
`display: none` in a visible pane all the same (S20), so the rule is dead rather than wrong to the eye; `none` is most likely what was
meant. **Avonic** shows the menu's backdrop only while the menu is open, which a side in a visible pane never is (its `IsActive()`
is false there, as Ionic's `isActive()`), so it has nothing to copy. Sure: read, and measured.

## `ion-popover` and others: listeners and caches that outlive their element

**Read in Ionic 9.0.11's and ionicons 8.1.0's code, not measured (#343).** Each keeps an element, and what it holds (often its page),
after the app has let go of it, and some do work for it. Avonic does what each means, without the leak
([ADR 0005](../decisions/0005-dont-copy-an-ionic-bug.md)). Sure of the code; the leaks themselves weren't measured in Chromium.

- **`ion-popover`** (`popover.js`): `componentWillLoad` finds the parent once (`el.closest('ion-popover:not(#id)')`), and
  `componentDidLoad` adds a listener to its `ionPopoverWillDismiss` that `disconnectedCallback` never removes. A parent whose content
  makes its items again, each with a nested popover, keeps every child it ever had, and dismisses each again on every dismiss; a child
  moved to another parent keeps following the first, and isn't dismissed with the new one. A minimal page: an `ion-popover` whose
  content is rebuilt (an `*ngFor`, a `map`) with an `ion-popover` per item. **Avonic** finds the parent at each attach and listens to
  it only while the child is in a tree (or moved out for its presentation).
- **`ion-footer`** (`utils/keyboard/keyboard-controller.js`): `createResizePromiseIfNeeded` observes the resize container with a
  `ResizeObserver` that's disconnected only when the container is back at its first height, and `destroy` leaves it. After a rotation
  with the keyboard up, that height may never come back, so the app's root keeps the footer and its page after the page is gone.
  **Avonic** drops the wait when the controller is destroyed, and a footer put back waits for that height again.
- **`ion-item-sliding`** (`item-sliding.js`): `open()` sets the module's `openSlidingItem` in a `requestAnimationFrame` it doesn't
  keep, after `disconnectedCallback` has cleared it if the item was removed within the frame, so the variable keeps the removed item
  until another opens. **Avonic** skips the frame's work for an item no longer in a tree.
- **`ion-datetime-button`** (`datetime-button.js`): the `IntersectionObserver` on the datetime and the `ionValueChange` listener are
  never removed, so a long-lived datetime keeps every button made for it. **Avonic**'s listeners on the datetime and its overlay
  are there only while the button is in a tree.
- **ionicons** (`request.js`): `ioniconContent` and `requests` keep every URL's content for the life of the page, a failed load's
  blank included, so an app binding `src` to generated `data:` URLs grows them for good, and a source that failed once stays blank.
  **Avonic** keeps a name's artwork for good, a source's among the 256 used last, and doesn't keep a failed load.

## `ion-refresher`: a pull held when the refresher leaves the DOM stays pulling

**Measured in Ionic 9.0.11, md, headless Chromium (#352; `docs/components/ion-refresher/ref/detach.js.txt`, case H).** The page of
`ref/page.html`, an `ion-content` with `<ion-refresher slot="fixed">`: pull down past 0.4, and with the finger still down remove the
`ion-content`. `disconnectedCallback` destroys the gesture, which calls no `onEnd`, so nothing ends the pull: no `ionPullEnd` when
the finger lifts, and the refresher keeps `refresher-active refresher-pulling` and the pulling animation, held, until a later pull
ends it. Put back in the DOM, it shows the held icon. **Avonic** ends the pull as a cancel when it leaves the tree, however far it
went: at once, with `ionPullEnd` `cancel` and the icon at rest, and it never refreshes, as Ionic's never does
(`AvonicRefresherTests.R1_Removed_Mid_Pull_And_Back_An_Upward_Drag_Still_Scrolls`, `R8_A_Pull_Held_Past_The_Threshold_When_The_Page_Goes_Does_Not_Refresh`).
Sure: measured. A pull let go before the removal is another matter, and isn't a bug: its `writeTask` and snap back go on, and
`ionRefresh` comes from the detached refresher, followed by a `TypeError` from `this.gesture.enable` on the destroyed gesture
(`ref/detach.json`'s cases `R0` to `R100`, removed 0 to 100 ms after the release); Avonic raises it the same way, without the error
(`R7_A_Pull_Let_Go_Past_The_Threshold_Still_Refreshes_If_The_Page_Goes_During_The_Snap_Back`).

## `ion-radio-group`: radios that come, go or change after the load leave the group out of the Tab order

**Measured in Ionic 9.0.11, md, headless Chromium (#457), and the cause read in `radio-group.js`.** A minimal page:

```html
<ion-app><button id="before">before</button><ion-radio-group value="b"></ion-radio-group></ion-app>
<script type="module">
  const group = document.querySelector('ion-radio-group');
  await customElements.whenDefined('ion-radio-group');
  await group.componentOnReady();
  setTimeout(() => {
    group.innerHTML = ['a', 'b', 'c'].map((v) => `<ion-radio value="${v}">${v}</ion-radio>`).join('');
  }, 500);
</script>
```

Every radio has `tabindex="-1"`, the checked `b` too, and Tab from the button skips the group. `setRadioTabindex` runs only from
`componentDidLoad` and when the group's `value` changes, and nothing watches its radios. Each on a group that has loaded:

| Change | `tabindex` after it | Tab goes to |
|---|---|---|
| The radios come late, with a value or without | all `-1` | past the group |
| The checked one is removed, or replaced by an equal one | all `-1` | past the group |
| The value's radio is added last | `0` on the first, `-1` on the checked | the first |
| A radio's `value` becomes the group's | the same | the first |
| The checked one, or the first with no value, is disabled | `0` stays on the disabled one | the disabled one |

An app that fills the group from a request sees it: the keyboard can't get in until something changes the value.

**Avonic** finds the tab stop again when a radio of the group comes, goes, or changes its value or `IsEnabled`, once for any number
of them (`AvonicRadioGroup.RadiosChanged`, tests `AvonicRadioTests.R7_Late_Radios_Are_In_The_Tab_Order`,
`R7_The_Tab_Stop_Follows_Late_Changes_Of_The_Radios`). Sure: measured.

## `ion-tab-bar`: a tab button that comes after the load isn't marked selected

**Measured in Ionic 9.0.11, md, headless Chromium (#457), and the cause read in `tab-bar.js` and `tab-button.js`.** A minimal page:

```html
<ion-app><ion-tab-bar selected-tab="b"><ion-tab-button tab="a">a</ion-tab-button></ion-tab-bar></ion-app>
<script type="module">
  setTimeout(() => document.querySelector('ion-tab-bar')
    .insertAdjacentHTML('beforeend', '<ion-tab-button tab="b">b</ion-tab-button>'), 1000);
</script>
```

The new button's `selected` stays false, though the bar's `selectedTab` is its `tab`. The same goes for a button whose `tab` is set
later, and for a button added in `ion-tabs` for the tab that shows. The bar emits `ionTabBarChanged` in `componentDidLoad` and when
`selectedTab` changes, and a button learns of the selection only from that event.

**Avonic** tells a button when it joins a bar that has loaded, and when its `Tab` changes, so one renamed away from the selected tab
is unmarked too, where Ionic's stays selected. In `AvonicTabs` the bar follows the shown tab's own `Tab`, so renaming the tab and its
button leaves the button selected, as in Ionic (`AvonicTabBar.TellLate`, tests
`AvonicTabBarTests.B1_A_Late_Button_Is_Marked_When_Its_Tab_Is_The_Bars`,
`B1_A_Button_Whose_Tab_Comes_Late_From_A_Binding_Is_Marked`). Sure: measured.

## Docs: typos in `core.json`'s component docs (Ionic 9.0.11)

**Read in `@ionic/docs/core.json`, Ionic 9.0.11 (#291).** Found while carrying Ionic's docs into Avonic's XML docs: the props',
events', methods' and slots' text of every component Avonic has. **Avonic's** comments have them fixed, and keep Ionic's wording
otherwise; the ones marked \* are in text Avonic adapted, so it doesn't carry them. Besides these, 18 sentences end with no full stop
(`ion-img`'s three events, `ion-nav`'s `root`, `rootParams`, `ionNavWillChange` and `ionNavDidChange`, `ion-tab-bar`'s
`selectedTab`, ...) and 42 slots read just `The default slot`, and five `value` props start with a small letter (`the value of the
radio.`, and the radio group's, range's, searchbar's and segment's); Avonic's comments fix those too, where they carry them. Sure:
read.

| Component | Member | Ionic's text | Fix |
|---|---|---|---|
| `ion-backdrop` | `tappable` | the backdrop will can be clicked | the backdrop can be clicked |
| `ion-fab-button` | `activated` | the fab button will be show a close icon | will show |
| `ion-alert` | `inputs` | Array of input to show in the alert. | Array of inputs |
| `ion-menu-toggle` | `autoHide` | regardless the state of the menu | regardless of the state |
| `ion-nav` | `animation` | animates transition between pages based in the mode | based on the mode |
| `ion-nav` | `animation` | this property allows to create custom transition | allows creating a custom transition |
| `ion-input`, `ion-select`, `ion-textarea` | `labelPlacement` | will appear smaller and above the input regardless even when the input is blurred | even when, without regardless |
| `ion-datetime` | `yearValues` | or string of comma separated numbers | or a string |
| `ion-datetime` | `max` | following the ISO 8601 datetime format standard, `1996-12-19` | standard, such as `1996-12-19`, as `min` has |
| `ion-toggle` | `value` | analogous to the value of a `<input type="checkbox">` | an, as `ion-checkbox` has |
| `ion-toggle` | `labelPlacement` | Where to place the label relative to the input. | relative to the toggle |
| `ion-input`, `ion-select`, `ion-textarea` | `fill` | The fill for the item. If "solid" the item will have a background. | the input, the select, the textarea (copied from the item) |
| `ion-menu` | `side` | Which side of the view the menu should be placed. | placed on |
| `ion-datetime` | `yearValues` | to show upcoming and recent leap years, then this input's value would be | without then |
| `ion-action-sheet`, `ion-alert`, `ion-loading`, `ion-popover`, `ion-toast` | `didPresent` \* | Shorthand for ionAlertWillDismiss. (each its own) | ionAlertDidPresent, as `ion-modal` has |
| `ion-menu` | `isOpen()` \* | Returns `true` is the menu is open. | if the menu |
| `ion-menu` | `isActive()` \* | it's not part of a `ion-split-pane` | an |
| `ion-item-divider` | `sticky` \* | This feature relies in `position:sticky` | relies on |
| `ion-refresher` | `pullMax` \* | Does not apply when&nbsp;&nbsp;the refresher (two spaces) | one space |
| `ion-refresher` | `pullFactor` \* | For example, If the value passed is `1.2` | if |
| `ion-refresher` | `getProgress()` \* | the content will return to it's original position | its |
| `ion-tabs` | `getTab()`'s `tab` \* | The tab instance to select. | to get |
