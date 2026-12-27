# tools/

Developer tooling. Nothing here ships in a package.

| Tool | Purpose | Step in `docs/PROCESS.md` |
|---|---|---|
| `ionic-api.js <ion-tag>` | Prints the component's complete public API from `@ionic/docs` as a Markdown checklist — the spec a control is built from. A deprecated component says so under its header, and a deprecated member leads its docs with it (`deprecation` can be `""`, as `ion-img`'s is from Ionic 9). `--list` for all tags, `--json` for raw data. | **Plan** |
| `ionic-diff.js <old> <new>` | Compares two versions of Ionic as Avonic reads them, for moving the base version: changed lines for each component's `.js` and `.md.css`, the global CSS, `utils/`, and the API in `core.json`. Stencil's per-build `key:` hashes are removed first, TypeScript's ES2017 down-levelling of `?.` and `??` (Ionic 8's build) is written back as the operators Ionic 9's ES2020 build emits, and `test/` folders and the ios skins are left out. `--show <component>`, `--show css` and `--show utils` print a diff; `--checklists` diffs `ionic-api.js`'s checklists; `--all` covers the components Avonic doesn't have yet. The packages come from the registry with `npm pack`, into the system's temp folder, so `node_modules` isn't touched. Needs `npm`, `tar` and `git`. | Moving Ionic's base version |
| `ionic-ref/render.js <ion-tag>` | Renders the real Ionic web component in headless Chromium (md mode, 390×844 phone viewport) and writes screenshots, light/shadow DOM, bounding boxes, computed layout and every resolved CSS variable to `docs/components/<tag>/ref/`. `--html` for a custom snippet, `--tap` for press/release frames. Each `ref/README.md` starts with the command that made it: run it again to regenerate. | **Plan** (baseline) and **Compare** |
| `ionic-ref/boxes.js <page.html> [shot.png] [--mobile]` | Prints one line for each `ion-item`, `ion-item-divider` and `ion-list-header` in a page of them: its height, its inner part and its wrapper as `x width height` (`.item-inner` and `.input-wrapper`, `.item-divider-inner` and `.item-divider-wrapper`, `.list-header-inner` and `-`, as a list header has no wrapper), and each element inside with an `id`, its `y` from the top of the row. A desktop page 390×844 at 2× by default; `--mobile` measures on `render.js`'s phone instead (390×844 at 2×, mobile and touch, Chrome for Android's user agent: [`ionic-ref/phone.js`](ionic-ref/phone.js)), where a `<textarea>` keeps 4 px for its scroll bar, not 15. The page isn't wrapped in `ion-app`. | **Plan** and **Compare** (layouts) |
| `kitchen-sink/compare.js [--section <name>] [--variants light,dark,rtl] [--no-avonic]` | The sample's kitchen sink (every component on one page, #293), section by section: Avonic's capture (`KitchenSinkCaptureTests`) beside the same section in Ionic's markup (`kitchen-sink/sections/*.html`), rendered as `render.js` renders, in light, dark and right to left, with an index page of every pair in `artifacts/kitchen-sink/`. [README](kitchen-sink/README.md). | Looking for niggles across the library |
| `page-costs/table.js <run.txt> [<after.txt>]` | Puts a run of the sample's `-p:AvonicPerf=true` build in a Markdown table: each page's first open, its later opens (the median of rounds 2 on) and its elements, slowest first; given two runs, their later opens side by side with the ratio. Runs are kept in [`docs/infra/performance/page-costs/`](../docs/infra/performance/page-costs/README.md). | Performance work ([#248](https://github.com/wdcossey/Avonic/issues/248)) |
| `dotnet run packaging/pack.cs -- [--suffix <s> \| --stable] [--no-smoke] [--keep] [--allow-dirty] [--release]` | A C# file-based app. `--release`: a commit not known to be on `origin` is an error. Refuses a working tree with changes (the packages name the commit), then packs `Avonic`, `Avonic.Components`, `Avonic.Themes`, `Avonic.Fonts.Roboto` and `Avonic.Templates` (generated first) into `artifacts/packages/` (emptied first), checks that exactly their `.nupkg` and `.snupkg` are there, each library's with a lib folder for each of net8.0, net9.0, net10.0 and net11.0, then the smoke run, once on each of those frameworks: `packaging/smoke/`, copied outside the repository, installs them from that folder alone, with a package cache of its own, and checks in a headless window that it has its own framework's build of each library, and that the theme's templates and keys, the embedded icons, Roboto and the files an app merges by URI work; last, `templates/smoke.cs`. `--suffix` packs another prerelease suffix, `--stable` none. CI runs it. [Packaging](../docs/infra/packaging/README.md). | Before a push to nuget.org |
| `dotnet run templates/generate.cs -- [--version <v>]` | A C# file-based app: writes the content of `Avonic.Templates`, the `dotnet new` templates `avonic-app`, `avonic-blank` and `avonic-page`, to `artifacts/templates/`, from `samples/Avonic.Starter` and `src/Avonic.Templates`. It stops, naming the file and line, where the starter has changed in a way it can't follow. `pack.cs` runs it. [Templates](templates/README.md). | Changing the starter or a template |
| `dotnet run templates/smoke.cs -- [--android] [--packages <dir>] [--frames <dir>] [--keep]` | Installs the packed `Avonic.Templates` into a hive of its own, makes an app of each template with each option outside the repository, checks what was made, builds the desktop heads with warnings as errors and starts each headless (`templates/host/`). `--android` builds the Android heads instead. `pack.cs` runs the first, CI's `android` job the second. [Templates](templates/README.md#the-smoke-run). | Before a push to nuget.org |

`render.js` and `boxes.js` load Roboto from
[`fonts/roboto/`](fonts/roboto/README.md), the files the tests and the sample embed, so that text measures the same on both sides.

For example, `ion-textarea` in an item's start slot, with no `cols` and with `cols="10"`, measures 175 and 95 wide by default, and 164
and 84 with `--mobile`, which is what `AvonicTextarea` matches.

### How the Chromium tools wait

`render.js`, `boxes.js` and `compare-icons.js` wait through [`ionic-ref/settle.js`](ionic-ref/settle.js), never a fixed delay:

1. Every `ion-*` tag in the page is defined (`customElements.whenDefined`).
2. Every lazy module of Ionic's bundle (`node_modules/@ionic/core/dist/ionic/*.entry.js`) is imported, and only then does the
   snippet go into the page, from the `<template>` that `settle.defer()` holds it in. Each component waits for its own module, so
   without this they start in whatever order their modules arrive. That order decides some layouts: an `ion-item` with two
   `ion-label`s takes the style of the one that starts last, and the stacked-label row of the item cases was 48 high in some runs
   and 55 in others (#104). With the modules in first, components start in document order, as in Ionic's custom-elements build,
   and the ids Ionic counts (`ion-cb-0`, `ion-tg-0`, `ion-r-0`) follow the document too.
3. `componentOnReady()` on every `ion-*` element, in the light DOM and in shadow roots, until no new one appears.
4. Two animation frames, for what components do in a frame after they load.
5. Frames until the page keeps still for three in a row: every element's layout box (`offset*`, which a transform doesn't move),
   scroll position and classes unchanged, the fonts loaded, every image complete, and no finite animation or transition running. Infinite ones,
   a spinner's or a skeleton's shimmer, are left out, so the moment they're captured at is still arbitrary.

If that doesn't happen within 20 s (120 s for the icons), the tool fails and names what kept changing, rather than reading early.
`page.html` holds the snippet in place, not in the `<template>`, so it opens in a browser as it is, but there the components start
in whatever order their modules arrive, as before. `side.js` waits for its two
pictures to decode.

`ion-app` isn't needed for this: wrapped in it, the stacked-label row still changed from run to run. `render.js` wraps a snippet in
`ion-app` and `ion-content` unless `--bare`; `boxes.js` doesn't, so that the page is as tall as its rows.

Both need `npm install`. `playwright-core` is pinned to the Chromium build the cloud environment
preinstalls (`PLAYWRIGHT_BROWSERS_PATH=/opt/pw-browsers`); on a machine without it, run
`npx playwright-core install chromium` once.
