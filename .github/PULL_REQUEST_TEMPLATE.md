Closes #

## Control

`ion-…` → `Avonic…`

## Screenshot

Ionic beside Avonic, through URLs pinned to the commit. Say if it's headless or a real window.

## Review artefacts

- Plan: `docs/components/<ion-tag>/PLAN.md`
- Comparison (Ionic vs Avonic frames + behaviour table): `docs/components/<ion-tag>/COMPARISON.md`
- Docs with ticked checklist: `docs/components/<ion-tag>/README.md`

## Fidelity

- Checklist coverage: _n_ / _m_ rows ticked; omissions and why:
- Deliberate differences from Ionic (also recorded in COMPARISON.md):
- Avonic extensions (documented in the README's Extensions section):

## Review

- `/code-review` pass 1 (_level_, _n_ tokens): _n_ raised, _n_ fixed, _n_ waived (reasons below)
- `/code-review` pass 2 (_level_, _n_ tokens): _n_ raised, _n_ fixed, _n_ waived (none for docs and chores; levels in `docs/PROCESS.md` §4; tokens "not measured" if unseen)
-

## Checks

- [ ] `dotnet build Avonic.NoAndroid.slnf` — 0 warnings, 0 errors
- [ ] `dotnet test Avonic.NoAndroid.slnf` — all passing; one test per planned behaviour
- [ ] No declared property without a working implementation and a test
- [ ] No emoji / Unicode glyphs as icons; no hex colours in Themes outside `Tokens/`
- [ ] Style budget: no limit raised, or raised on purpose, with the new total here:
- [ ] Only this control's files touched (shared files are auto-discovered; the `CLAUDE.md` and `docs/ROADMAP.md` tables are rolled up separately)
- [ ] `Status:` line added under the heading of the control's README
