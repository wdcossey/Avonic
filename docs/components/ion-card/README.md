# ion-card

Status: done · [#13](https://github.com/wdcossey/Avonic/issues/13)

The card family: `AvonicCard`, `AvonicCardHeader`, `AvonicCardTitle`, `AvonicCardSubtitle` and `AvonicCardContent`. A
card is a raised box for content, and it can be tappable. The design and evidence are in [PLAN.md](PLAN.md), and the
comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

The reference is Ionic 9.0.11. **Since Ionic 9.0.11** (`utils/attribute-controller.js`), a clickable card's `tabindex` moves to
its native `<button>` or `<a>`, and an `aria-label` written after load reaches it; a card that isn't clickable keeps its
`tabindex`, which makes the host a tab stop: here, `Focusable="True"` on the card, which then takes `TabIndex` as a clickable one
does. Here the host is the focusable element, so there's nothing to move: `TabIndex` and `IsTabStop` on the control are what Tab
uses (`IsTabStop="False"` for a negative `tabindex`, which Ionic leaves on the host, taking it out of the tab order), and its peer
reads `AutomationProperties.Name` and `HelpText` when it's asked, so a value set after load reaches it. Already so before Ionic 9;
pinned by `AttributeForwardingTests` (#207). Like a stock `Button`'s, the peer raises no change of the name ([Avalonia
issues](../../infra/avalonia-issues.md)).

```xml
<av:AvonicCard>
    <StackPanel>
        <av:AvonicCardHeader>
            <StackPanel>
                <av:AvonicCardTitle Content="Title" />
                <av:AvonicCardSubtitle Content="Subtitle" />
            </StackPanel>
        </av:AvonicCardHeader>
        <av:AvonicCardContent Content="Text wraps, and the card grows to fit it." />
    </StackPanel>
</av:AvonicCard>

<av:AvonicCard Button="True" Click="OnCardClick" Color="danger">
    <av:AvonicCardContent>
        <StackPanel>
            <TextBlock Classes="h2" Text="Heading" />
            <TextBlock Classes="p" Text="Paragraph" />
        </StackPanel>
    </av:AvonicCardContent>
</av:AvonicCard>

<!-- CSS collapses the margins between cards to 10. Avalonia adds them up to 20, so take the difference off. -->
<StackPanel Spacing="-10">
    <av:AvonicCard Content="One" />
    <av:AvonicCard Content="Two" />
</StackPanel>
```

## API

### `AvonicCard`

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `button` | `Button` | Activatable, with a ripple, a `Hand` cursor and a tab stop |
| [x] | `color` | `Color` | See the [colour system](../../infra/color-system/README.md) |
| [x] | `disabled` | `IsEnabled` | Opacity 0.3, no input. It also disables what's inside, as `IsEnabled` does |
| [ ] | `href`, `routerAnimation`, `routerDirection` | — | Out of scope: router. Use `Button` and `Click` |
| [ ] | `download`, `rel`, `target` | — | Not applicable: only apply with `href` |
| [ ] | `type` | — | Not applicable: HTML form |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [x] | `native` part | `PART_Native` | Other parts: `PART_Host` draws the shadow outside the clip, `PART_Ripple`, and `PART_Focus` shows keyboard focus (see Extensions) |

### `AvonicCardHeader`, `AvonicCardTitle`, `AvonicCardSubtitle`, `AvonicCardContent`

| ✓ | Control | Ionic | Avonic | Notes |
|---|---|---|---|---|
| [x] | header, title, subtitle | `color` | `Color` | A header paints base and contrast, and the others paint base |
| [ ] | header | `translucent` | — | Not applicable: only applies in ios |
| [ ] | all | `mode` | — | Not exposed (ADR 0001) |

### Content

All five have one slot, `Content` and `ContentTemplate`. A slot holds one child, so to have several, wrap them in a panel.
A panel directly inside stands for the slot, which matters in two places:

- **A title or subtitle has 8 above it unless it's first** in a panel directly in the header.
- **`h1`–`h6` and `p`** are style classes on a `TextBlock`, directly in the content or in a panel directly in it. Deeper
  down, set the values yourself. See the [plan](PLAN.md#deliberate-differences).

**Content straight after a header has no top padding,** when both are in the same panel. `:after-card-header` is that state.
A hidden header still counts, as it does in CSS.

**Inside a coloured card or coloured header,** a header, title or subtitle inherits the text colour, at any depth, even
over its own `Color`. A coloured header keeps its background. This is Ionic's `.ion-inherit-color`.

### Resource keys

| Ionic | Key | Type | md default |
|---|---|---|---|
| `ion-card` `--background` | `Avonic.Card.Background` | brush | Unset → `Avonic.CardBackgroundBrush` |
| `ion-card` `--color` | `Avonic.Card.Color` | brush | Unset → `Avonic.CardColorBrush` |
| `ion-card-title` `--color` | `Avonic.CardTitle.Color` | brush | Unset → `Avonic.TextColorStep150Brush` |
| `ion-card-subtitle` `--color` | `Avonic.CardSubtitle.Color` | brush | Unset → `Avonic.TextColorStep450Brush` |
| `--ion-card-background` | `Avonic.CardBackgroundBrush` | brush | Unset → `Avonic.ItemBackgroundBrush` |
| `--ion-card-color` | `Avonic.CardColorBrush` | brush | Follows `Avonic.TextColorStep450` |
| `ion-card` `--ion-safe-area-left`, `--ion-safe-area-right` | `Avonic.SafeAreaLeft`, `Avonic.SafeAreaRight` | `double` | 0 for the card and what's inside it, from the resources of a `Styles` the card adds to its own `Styles`, read after its `Resources`, so an app's own key there wins, and a dictionary the app sets as the card's `Resources` doesn't lose them. `Avonic.SafeAreaTop` and `Avonic.SafeAreaBottom` pass through |
| none: `box-shadow` | `Avonic.Card.BoxShadow` | `BoxShadows`: write CSS through `{av:CssShadow}` ([box-shadow](../../infra/box-shadow/README.md)) | CSS's three layers. See [COMPARISON.md](COMPARISON.md) for how they draw above 1× |

`Background` and `CornerRadius` are the card's own properties, and `Foreground` is what CSS calls `color`, so all can be
set directly.

## Behaviours

These are in [PLAN.md](PLAN.md#behaviours), numbered, each with tests named after its number. The ones that surprise:

- A `Button` card has **no hover state**, as in Ionic.
- **What's inside a card has no left or right safe area,** as Ionic's `:host` sets both to 0: an item, divider or list header in a card isn't pushed in by a landscape cutout, where one outside it is (#383).
- **Keyboard focus shows on a `Button` card, which it doesn't in Ionic.** See [Extensions](#extensions).
- **Cards in a column are 20 apart unless the panel has `Spacing="-10"`,** where CSS collapses their margins to 10. For bound cards, put it on the `StackPanel` in `ItemsPanel`.
- A tap on a child also clicks a `Button` card. A nested `Button` card raises one `Click` that reaches both.
- `Click` comes on release, every time, and not with the secondary button. A mouse can move as far as it likes, and a finger 15 px. A child that handles `PointerPressed` stops it, and a button inside that sets `Handled` on its `Click`. Handling `Tapped` doesn't. It's the same press as [`ion-item`'s](../ion-item/README.md#pressing-it).

## Extensions

Not in Ionic, and named so that they can't collide with it:

- **`Click`** on `AvonicCard`, a routed event. A native `<button>` gives Ionic this for free. It's only raised by a `Button`
  card, so use `Tapped` for others.
- **`Command`, `CommandParameter`** run on a click, unless a `Click` handler set `Handled`. A command that can't execute disables the card. They do nothing without `Button`.

- **Keyboard focus** on a `Button` card itself shows the text colour at 0.12 over the card, and clears as an item's does. In Ionic it's invisible, which is an accessibility cost. `PART_Focus` is that overlay, and it's only in the theme.

`Command` isn't included. It follows #10.

## Known gaps

- **An item around a `Button` card, at any depth, also reacts to focus,** where Ionic's doesn't.
- **The shadow's offset doesn't scale above 1×,** which is Avalonia's rendering and accepted as best effort. See [COMPARISON.md](COMPARISON.md).
- **`--ion-item-color`** doesn't move a card. See the [plan](PLAN.md#deliberate-differences).
