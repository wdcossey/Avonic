# ion-title

Status: done · [#12](https://github.com/wdcossey/Avonic/issues/12)

`AvonicTitle` is a toolbar's title, on one line with an ellipsis. It's part of the toolbar family, built and documented together: see
[`ion-toolbar`](../ion-toolbar/README.md) for its API, resource keys, behaviours and known gaps, [PLAN.md](../ion-toolbar/PLAN.md) for the
design and evidence, and [COMPARISON.md](../ion-toolbar/COMPARISON.md) for the comparison with real Ionic.

`Size="Large"` changes nothing in md, as in Ionic, and is kept so that Ionic's values map across: the title gets Ionic's host
class as `:size-large`, with no md rule on it, and its toolbar `:toolbar-title-large`, which an app can style.

An app's handler of the title's `ionStyle` that throws is logged, and the page goes on being attached, as `dispatchEvent`
reports a listener's exception and returns (#420). The event then goes on from the next element up, so the
toolbar around the title is still told, once (#440).

The reference is Ionic 9.0.11. **Since Ionic 9.0.10**, `title-rtl` is `isRTL(this.el)`, the nearest ancestor's `dir`, where it was
`document.dir`. Only `title.ios.css` reads it (a large title's origin), so md has nothing to change, and the title follows an
ancestor's `FlowDirection` as any control does ([#207](https://github.com/wdcossey/Avonic/issues/207)).
