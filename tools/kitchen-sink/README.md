# Kitchen sink

The sample's **kitchen sink** page (`samples/Avonic.Sample/Pages/KitchenSink/`, #293) holds every component on one page, in its
usual states, to look through for what's off. Its toolbar turns on the dark palette, right to left, and a `color` for every
component that takes one; a chip for each section jumps to it.

Each section is a control of its own (`Sections/<Name>Section.axaml`, a `KitchenSinkSection` with a `Title`), and has **the same
content in Ionic's markup** here, in `sections/<name>.html`. `compare.js` puts the two side by side:

```sh
node tools/kitchen-sink/compare.js                    # every section, in light, dark and right to left
node tools/kitchen-sink/compare.js --section forms    # one section
node tools/kitchen-sink/compare.js --no-avonic        # don't run the capture tests again
```

It runs `KitchenSinkCaptureTests` with `AVONIC_KITCHEN_SINK_DIR` set, for Avonic's frames (each section alone, 390 wide and as tall
as it is, at 2×, in an `AvonicContent`); renders each `sections/*.html` in headless Chromium as `tools/ionic-ref/render.js` does
(md, the 390-wide phone at 2×, Roboto, `settle.js`), in an `ion-content` with Ionic's `dark.always.css` for dark and `dir="rtl"`
for right to left; and writes `artifacts/kitchen-sink/` (git-ignored): `ionic/`, `avonic/`, `side/` (Ionic left, Avonic right)
and `index.html`, every pair on one page.

## Overlays, opened

A control in a section marked `ks:KitchenSinkSection.Opens="<name>"` opens an overlay, as its counterpart in the markup marked
`data-opens="<name>"` does (the overlays section: each overlay, the menu, the select's four interfaces, the datetime button). For
each, both sides take the page at the phone's size, 390 × 844, with the section at the top of its content; click the opener at its
centre (Playwright's click; the headless window's mouse, then moved to the corner, as Chromium's phone has no hover); let a second
go by and settle; and take the frame, as `<section>-<name>-<variant>.png`. `KitchenSinkCaptureTests` checks the two sides have the
same openers in the same order, and that each click opened something. The overlays are inline, opened by their `Trigger`, as
the markup's `trigger` attributes; what Ionic takes only as a property (an alert's buttons, a sheet's breakpoints) a `<script>` at
the end of the markup sets.

## Keeping the two in step

- A section's XAML and its HTML hold the same things in the same order: an `AvonicItem` with a label in its start slot is an
  `ion-item` with the same text in `slot="start"`. Mapping is by `CLAUDE.md`'s rules.
- Plain layout around the components (a `StackPanel` of a row of badges) is a `div` with the same flex direction, gap and margin.
  Text outside a component is a `TextBlock` and a `div`.
- `KitchenSinkCaptureTests` fails for a section with no HTML file, and for a section type that isn't on the page.
- What differs is a niggle, not a reason to change either side: tell the maintainer, check it against Ionic's source, and file it.

`pictures/` keeps a few crops of the first comparison, which #293's pull request and the issues it found link to.
