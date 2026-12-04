# The component loop

Avonic v2 is built **one control per PR**. The loop below is the only way a control enters
the codebase. No step is skipped, a session works on one control at a time, and nothing is
"done" until the last step is signed off.

```
 ┌────────┐   ┌───────┐   ┌─────────┐   ┌────────┐   ┌──────────┐
 │  PLAN  │ → │ BUILD │ → │ COMPARE │ → │ REVIEW │ → │ DOCUMENT │ → next control
 └────────┘   └───────┘   └─────────┘   └────────┘   └──────────┘
```

## 0. Working from a GitHub issue

Every control and piece of infrastructure is a GitHub issue labelled `P0`…`P4` (priority tier)
and `component` or `infra`. Issues list what blocks them; start one only when its blockers are
closed. A fresh session needs nothing but the repo and the issue:

1. Branch `feat/<ion-tag>` (or `infra/<name>`) from `main`; `npm install`; `dotnet build Avonic.NoAndroid.slnf`.
2. Run the loop below. The plan is **not** gated on the maintainer mid-flight: write `PLAN.md`, then
   continue straight through Build → Compare → Review → Document.
3. Open a PR into `main` titled `feat: <ion-tag>` using the PR template. CI must be green.
   The maintainer's review happens **once, at the PR**: plan, comparison, diff. Only the PR merge marks
   the control done: its README's `Status:` line lands and the issue closes with `Closes #N`.
   A control's PR doesn't edit the `CLAUDE.md` or `docs/ROADMAP.md` tables; see
   [Rolling up the tables](#rolling-up-the-tables).

An issue also says what it's about, when it's filed, with one label or more:

| Label | For |
|---|---|
| `theme: md` | How Ionic's md theme (`Avonic.Themes`) looks |
| `theme: md3` | How the Material 3 theme (`Avonic.Themes.Material3`, once it exists) looks; both theme labels when it's in both |
| `behaviour` | How a control acts or lays out: `Avonic.Components`, which has no visual opinion |
| `accessibility` | What assistive technology gets: peers, names, roles, landmarks, live regions |
| `performance` | Time to open, layout, style or render cost |
| `tools` | `tools/`: the reference renderers, packaging, the real-window driver |
| `sample` | The sample, the starter app and their pages |
| `documentation` | The docs alone |

The test for a theme label: would the fix change a theme's files, or how a theme's control looks? An issue can have both a theme
label and `behaviour`, as a floating label's eased width does (#218).

Shared files are auto-discovered, so a control adds its own files and never edits another
control's. Keep it that way. Templates and tokens are found by the globs in each project file
(`Controls/**/*.axaml` in Components; `Tokens/**/*.axaml`, `Controls/**/*.axaml` and `Styles/**/*.axaml` in Themes).
Sample pages are found by `[SamplePage("<ion-tag>", Order = <issue number>)]`. See
[auto-discovery](infra/auto-discovery/README.md).

## 1. Plan

Produce `docs/components/<ion-tag>/PLAN.md` **before any code**. It is reviewed at the PR
together with the comparison, so write it to be read — decisions and omissions must be explicit.

1. Run `node tools/ionic-api.js <ion-tag>` and paste the checklist in. Every row is either
   ticked, or has a one-line reason it is omitted (`out of scope: router`, `not applicable:
   HTML form`). Unexplained gaps are a planning failure.
2. Read the implementation: `node_modules/@ionic/core/dist/collection/components/<name>/<name>.js`.
   List the **behaviours** (not props) that the control must reproduce — e.g. *"ion-item forwards
   a tap on its padding to the first interactive child"*, *"ion-toggle flips on drag past 10px
   and fires ionChange on each flip"*. These become the test list. Its `role`, `aria-*` and `tabindex` are behaviours
   too, mapped by [accessibility](infra/accessibility/README.md).
3. Read `<name>.md.css`. List the visual states and which resource keys drive them.
4. Note Avonic extensions (touch-target enforcement, etc.) in a separate section. They never
   mix with the Ionic-mapped API.
5. Note dependencies on other controls and whether they exist yet.

## 2. Build

One PR, one control, all of:

| Deliverable | Where |
|---|---|
| Control class — behaviour, properties, events, pseudoclasses, **no visual opinion** | `src/Avonic.Components/Controls/<Name>/` |
| Functional stub template (structure only) | same folder, `<Name>.axaml` |
| Styled template using only resource keys — when the control has a visual (a control whose look Ionic hard-codes with no CSS variable has none; say so in the plan) | `src/Avonic.Themes/Controls/<Name>.axaml` |
| Resource keys — one per Ionic CSS var, named by the rule in `CLAUDE.md` | `src/Avonic.Themes/Tokens/<Name>.axaml` |
| `::slotted` rules, for this control's content or how it sits in another control | `src/Avonic.Themes/Styles/<Name>.axaml` |
| `Design.PreviewWith` block | in the Themes template |
| Behaviour tests — one per behaviour listed in the plan; each must **fail** if the behaviour is removed | `tests/Avonic.Components.Tests/Controls/<Name>Tests.cs` |
| Sample page | `samples/Avonic.Sample/Pages/<Name>Page.axaml` |
| XML doc comments on every public member: `dotnet run tools/xmldocs/fill.cs` writes Ionic's text on Ionic's members; adapt it where Avonic differs, in `<remarks>` ([tools/xmldocs](../tools/xmldocs/README.md)) | the control's files |

Test fixtures that exist for this: `TestClock` replaces Avonic's clock and defer scheduler so
timelines are asserted to the millisecond; `Scene` shows a headless window and closes it when the
test ends; `window.CaptureRenderedFrame()` gives real pixels (Skia) for the compare step.

Rules that are not negotiable:
- `dotnet build` and `dotnet test` are green **before every commit**. No "it's just XAML".
- A declared property works. If it cannot be made to work yet, it is not declared.
- Icons come from ionicons via `AvonicIcon`. No emoji, no Unicode glyphs.
- No hex colours or `Brushes.*` in Themes outside `Tokens/`.

## 3. Compare

Side by side with the real web component in **md** mode at a phone viewport.
`node tools/ionic-ref/render.js <ion-tag> [--html …] [--tap]` produces the Ionic side:
screenshots (and press/release frames), the shadow DOM tree, bounding boxes, computed layout
and the resolved value of every CSS variable, under `docs/components/<ion-tag>/ref/`.

1. Every behaviour in the plan is exercised on both and the result recorded in
   `docs/components/<ion-tag>/COMPARISON.md` — match / deliberate difference / gap.
2. Visual: the Avonic rendering (headless screenshot from the test harness or the sample app)
   is placed next to the Ionic `ref/` images. Differences are listed and either fixed or
   recorded as deliberate.
3. A gap found here goes back to **Build**. If it can't be closed, because Avalonia forces it or it's out of the control's reach, it can
   stand, recorded in `COMPARISON.md` and the README's Known gaps with its measurement and why. `Status: done` means that's been
   done, not that there are no gaps ([ADR 0002](decisions/0002-decisions-from-the-first-swarm.md)). One an app would notice gets an issue.

## 4. Review

- **`/code-review`, twice** for a change in behaviour, the second pass on the fixed branch; **once** for docs, samples and
  chores. The levels are the developer's shared ways of working (copied here; on trial from 17 Nov 2026, #232). The passes
  are the costliest step, so the level follows what the pass checks:

  | Pass | Level |
  |---|---|
  | Pass 1 on code many controls share (`Overlays/`, `Gestures/`, `Animation/`, `Behaviors/`, `Controls/TextField/`, `Controls/Flex/`, `Controls/App/`, `Controls/Item/`, `Controls/List/`, `AvonicConfig.cs`, `src/Avonic.Themes/Tokens/` and `Styles/`, `Directory.Build.targets`) | `high`, always |
  | Pass 1 on a control, or other behaviour | `high`; `medium` for a small bug fix (one area, a few lines) |
  | Pass 2, which checks pass 1's fixes | `medium` |
  | The one pass for docs, samples and chores | `medium` |

  Invoke the `code-review` skill with the level, the branch and no cap: `high origin/main...<branch> --max-findings all`. Always
  write the level (left out, it reuses the last one typed) and name the branch, never `HEAD` (the review runs in the main clone), on committed work.
  Never `max` or `ultra` unless the maintainer asks. Findings are fixed or waived with a reason in the PR, which records each pass's
  level and its tokens, from the review's usage line ("not measured" if it can't be seen).
- **Prove the tests can fail,** with [`tools/breakage`](../tools/breakage/run.js). A new test for a bug has to fail on that bug.
- **A PR that changes a component or anything visual has a screenshot** in its description: Ionic's frame beside Avonic's, through
  URLs pinned to the commit, saying whether it's headless or a real window.
- **Before calling a batch ready to merge,** run [the real window](../tools/real-window/README.md) and look at its frames. It takes
  over the PC for about a minute, so ask first. It found a bug that 1,486 tests had missed.
- If `StyleBudgetTests` goes over, the failure lists the largest rules. See whether the commas can go, or raise the limit
  and say so in the PR, with the new total. See [performance](infra/performance/README.md).
- The maintainer reads `PLAN.md`, `COMPARISON.md` and the diff at the PR, and merges or requests changes.

## 5. Document

`docs/components/<ion-tag>/README.md`: usage, the final ticked checklist, behaviours,
extensions, resource keys. Directly under its heading goes the status line, written only now:

```markdown
Status: done · [#N](https://github.com/wdcossey/Avonic/issues/N)
```

---

**Then** that session's next control starts. Not before.

## Rolling up the tables

The component table in `CLAUDE.md` and the Done table in `docs/ROADMAP.md` are shared files, so a
control's PR leaves them alone and parallel PRs can't conflict on them. When every issue in a
priority tier is closed, or sooner if the maintainer asks, one session raises a single PR that adds the
finished rows to both tables. Only one roll-up PR is open at a time.

The same PR brings the pictures in `README.md` and `PREVIEW.md` up to date, as the maintainer asked (#196):

1. Regenerate them with the command in [`PREVIEW.md`](../PREVIEW.md#regenerating), and look at every one: clipped text, empty
   areas, broken pictures, half-finished animations, wrong colours in dark. Fix the page, not the capture.
2. Add each new control's sample page to `PREVIEW.md`'s gallery, linked to its `docs/components/<ion-tag>/README.md`. The
   picture of a new page is captured by itself; only the table is by hand.
3. Use the new controls in the showcase (`samples/Avonic.Sample/Pages/Showcase/`) where an app would: in a screen that has a
   place for them, or a screen of their own, added to `ShowcasePage.Screens` and to `PREVIEW.md`. Swap a screen in
   `README.md`'s strip if a new one shows more.
4. Update the counts in `README.md`'s status, and its Status table: a row for each new component, linked to its docs, and the
   marks of the work beyond the components.

The tables lag between roll-ups, so don't read a missing row as "not built". The current record is
the status lines, which `git grep -l "^Status: done" docs/components docs/infra` lists, and blockers
are checked against closed issues.
