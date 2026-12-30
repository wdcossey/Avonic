# ion-item

Status: done · [#6](https://github.com/wdcossey/Avonic/issues/6)

`AvonicItem` is a row with start, default and end content, a line under it and an optional detail icon. It can be
tappable, and it's what form controls inside it report to. The design and evidence are in [PLAN.md](PLAN.md), and the
comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

The reference is Ionic 9.0.11. **Since Ionic 9.0.11** (`utils/attribute-controller.js`), a clickable item's `tabindex` moves to
its native `<button>` or `<a>`, and an `aria-label` written after load reaches it; an item that isn't clickable keeps its
`tabindex`, which makes the host a tab stop: here, `Focusable="True"` on the item, which then takes `TabIndex` as a clickable one
does. Here the host is the focusable element, so there's nothing to move: `TabIndex` and `IsTabStop` on the control are what Tab
uses (`IsTabStop="False"` for a negative `tabindex`, which Ionic leaves on the host, taking it out of the tab order), and its peer
reads `AutomationProperties.Name` and `HelpText` when it's asked, so a value set after load reaches it. Already so before Ionic 9;
pinned by `AttributeForwardingTests` (#207). Like a stock `Button`'s, the peer raises no change of the name ([Avalonia
issues](../../infra/avalonia-issues.md)). `item-rtl`, from `isRTL(el)` since 9.0.10, has no md rule; the item follows an
ancestor's direction, as `AvonicItemRtlTests` does from a panel.

```xml
<av:AvonicItem Content="A row" />

<av:AvonicItem Content="Settings" Button="True" Detail="True" Click="OnSettingsClick">
    <av:AvonicItem.StartContent>
        <av:AvonicIcon IconName="settings-outline" />
    </av:AvonicItem.StartContent>
</av:AvonicItem>

<av:AvonicItem Content="Danger" Color="danger" Lines="None" />
```

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `button` | `Button` | Tappable, with a ripple, hover and focus states, and a tab stop |
| [x] | `color` | `Color` | See the [colour system](../../infra/color-system/README.md) |
| [x] | `detail` | `Detail` | Only `true` shows it, which is md's rule |
| [x] | `detailIcon` | `DetailIcon` | A name or a source. Default `chevron-forward`, which flips in RTL |
| [x] | `disabled` | `IsEnabled` | |
| [x] | `lines` | `Lines` | `Full`, `Inset`, `None`, or null for the default |
| [ ] | `mode` | — | Not exposed (ADR 0001) |
| [ ] | `href`, `download`, `rel`, `target` | — | Out of scope: router. Use `Button` and `Click` |
| [ ] | `routerAnimation`, `routerDirection` | — | Out of scope: router |
| [ ] | `type` | — | Not applicable: HTML form |

### Slots and parts

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | default slot | `Content`, `ContentTemplate` |
| [x] | `start` | `StartContent`, `StartContentTemplate` |
| [x] | `end` | `EndContent`, `EndContentTemplate` |
| [x] | `native` | `PART_Native` |
| [x] | `inner` | `PART_Inner` |
| [x] | `container` | `PART_Container` |
| [x] | `detail-icon` | `PART_DetailIcon` |

Each slot holds one child. To put several in a slot, wrap them in a panel. Ionic's rules for slotted content apply
to direct children only, so they don't reach inside the panel, as `::slotted` doesn't.

### Layout

The parts are flex rows, as Ionic's are, and long content in any slot wraps.

- **A label in the start or default slot is `flex: 1`.** So a start label takes half the row, however short it is, and its row is shared with the default slot.
- **Anything else in a slot is as wide as its content,** down to its longest word. A long one takes all it can, and squeezes the default slot, to nothing if it has to.
- **What's in a slot is centred,** at the top beside a stacked or floating label, and stretched in a textarea item. A control that sets its own `VerticalAlignment` gets that, as `align-self` does. A note does.
- **A panel fills its slot,** and what's in it is centred, except a vertical stack, which is a group that's centred as one. So a child with no height of its own collapses, as it does in CSS, and a `Grid` holding a background behind text needs `VerticalAlignment="Stretch"` on the background, or a `Border` around the `Grid`, which isn't a panel.
- **For a long note and an icon in one slot, use a `Grid` with `*,Auto`.** A horizontal `StackPanel` gives its children all the width they ask for, so they don't wrap.

A squeezed label wraps at every character, which makes its row tall, as Ionic's does.

### Pseudoclasses

| Ionic | Avonic |
|---|---|
| `item-lines-default`, `-full`, `-inset`, `-none` | `:lines-default`, `:lines-full`, `:lines-inset`, `:lines-none` |
| `ion-color` | `:ion-color` |
| `ion-activatable` | `:ion-activatable` |
| `ion-activated` | `:activated` |
| `ion-focused` | `:ion-focused` |
| `:hover`, with `any-hover` | `:ion-hover`. Mouse and pen only |
| `item-disabled` | `:disabled` |
| `item-multiple-inputs` | `:item-multiple-inputs` |
| `item-focus-indicator-room` | `:item-focus-indicator-room`: a checkbox, radio or toggle in the default slot of a multi-input or clickable item. The theme widens `PART_Container` 12 each side, given back as padding, and clips at `PART_Inner`, so a control's focus circle isn't cut at the slot's end (Ionic 8.8.17) |
| `item-control-needs-pointer-cursor` | `:item-control-needs-pointer-cursor` |
| `item-<key>`, from `ionStyle` | `:item-<key>` |

`:button` is an addition, for the theme's cursor. Ionic's CSS matches the `<button>` element.

## Resource keys

One per Ionic variable. A key whose default is "unset" falls back as Ionic's does, so overriding `Avonic.Item.Color`
also moves the hover colour. Any brush replaces it.

| ✓ | Ionic | Key | Type | Default |
|---|---|---|---|---|
| [x] | `--background` | `Avonic.Item.Background` | brush | unset → `Avonic.ItemBackgroundBrush` |
| [x] | `--background-activated` | `Avonic.Item.BackgroundActivated` | brush | transparent |
| [x] | `--background-activated-opacity` | `Avonic.Item.BackgroundActivatedOpacity` | `double` | 0 |
| [x] | `--background-focused` | `Avonic.Item.BackgroundFocused` | brush | unset → current colour |
| [x] | `--background-focused-opacity` | `Avonic.Item.BackgroundFocusedOpacity` | `double` | 0.12 |
| [x] | `--background-hover` | `Avonic.Item.BackgroundHover` | brush | unset → current colour |
| [x] | `--background-hover-opacity` | `Avonic.Item.BackgroundHoverOpacity` | `double` | 0.04 |
| [x] | `--border-color` | `Avonic.Item.BorderColor` | brush | unset → `Avonic.ItemBorderColorBrush` |
| [x] | `--border-radius` | `Avonic.Item.BorderRadius` | `CornerRadius` | 0 |
| [ ] | `--border-style` | — | | Not applicable: `Border` only draws solid |
| [x] | `--border-width` | `Avonic.Item.BorderWidth` | `Thickness` | 0 |
| [x] | `--color` | `Avonic.Item.Color` | brush | unset → `Avonic.ItemColorBrush` |
| [x] | `--color-activated` | `Avonic.Item.ColorActivated` | brush | unset → `--color` |
| [x] | `--color-focused` | `Avonic.Item.ColorFocused` | brush | unset → `--color` |
| [x] | `--color-hover` | `Avonic.Item.ColorHover` | brush | unset → `--color` |
| [x] | `--detail-icon-color` | `Avonic.Item.DetailIconColor` | brush | unset → current colour |
| [x] | `--detail-icon-font-size` | `Avonic.Item.DetailIconFontSize` | `double`, in em | 1.25 |
| [x] | `--detail-icon-opacity` | `Avonic.Item.DetailIconOpacity` | `double` | 0.25 |
| [x] | `--inner-border-width` | `Avonic.Item.InnerBorderWidth` | `Thickness` | `0,0,0,1` |
| [x] | `--inner-box-shadow` | `Avonic.Item.InnerBoxShadow` | `BoxShadows`: write CSS through `{av:CssShadow}` ([box-shadow](../../infra/box-shadow/README.md)) | none |
| [x] | `--inner-padding-top` | `Avonic.Item.InnerPaddingTop` | `double` | 0 |
| [x] | `--inner-padding-bottom` | `Avonic.Item.InnerPaddingBottom` | `double` | 0 |
| [x] | `--inner-padding-start` | `Avonic.Item.InnerPaddingStart` | `double` | 0 |
| [x] | `--inner-padding-end` | `Avonic.Item.InnerPaddingEnd` | `double` | 16 |
| [x] | `--min-height` | `Avonic.Item.MinHeight` | `double` | 48 |
| [x] | `--padding-top` | `Avonic.Item.PaddingTop` | `double` | 0 |
| [x] | `--padding-bottom` | `Avonic.Item.PaddingBottom` | `double` | 0 |
| [x] | `--padding-start` | `Avonic.Item.PaddingStart` | `double` | 16 |
| [x] | `--padding-end` | `Avonic.Item.PaddingEnd` | `double` | 0 |
| [x] | `--ripple-color` | `Avonic.Item.RippleColor` | brush | unset → current colour |
| [x] | `--transition` | `Avonic.Item.Transition` | `Transitions` | opacity and background, 15 ms |

Global variables only an item reads: `Avonic.ItemColorBrush` (`--ion-item-color`) and `Avonic.ItemBorderColorBrush`
(`--ion-item-border-color`). `Avonic.ItemBackgroundBrush` is in the [colour system](../../infra/color-system/README.md).

An explicit `Lines` beats `BorderWidth` and `InnerBorderWidth`, which are the default for an item without one. In CSS
a variable set by the app would win. [PLAN.md](PLAN.md#deliberate-differences) says why it doesn't here.

## Extensions

| Member | What it's for |
|---|---|
| `Click`, `ClickEvent` | Raised when a `Button` item is clicked or activated by keyboard. A native `<button>` gives Ionic this. `Tapped` works on any item |
| `Command`, `CommandParameter` | Run on a click, unless a `Click` handler set `Handled`. A command that can't execute disables the item. They do nothing without `Button` |

## Pressing it

The press is a native `<button>`'s, shared with `AvonicButton` and `AvonicCard`:

- **It clicks on release, on every press,** if the press and release both landed on it. With a mouse it can move as far as it likes. A finger that moves more than 15 px is scrolling, not tapping. A second finger anywhere, or a context menu opening, means no click.
- **A button inside clicks both.** To stop a button in a row from also tapping the row, set `Handled` in its `Click`, which is `click.stopPropagation()`.
- **A `Click` handler that throws** is logged (Avalonia's `Logger`, `Error`), and the click goes on, as the DOM's `click` reports a listener's exception: the command runs, a control around hears it, and the item still clicks its first control (#360). The handlers after it on the route aren't called.
- **A child that handles `PointerPressed` stops the click,** as it stops `AvonicButton`'s. Handling `Tapped` doesn't.

## For control authors

### Knowing about the item

A control the item should know about implements `IItemControl`, so the item doesn't need a reference to it:

```csharp
public class AvonicToggle : TemplatedControl, IItemControl
{
    public ItemControlType ItemControlType => ItemControlType.Toggle;

    // A tap on the item's padding, when this is the first interactive control in it.
    public void OnItemTap() => Toggle();
}
```

| The type | Effect in an item |
|---|---|
| `Checkbox`, `Datetime`, `Select`, `Radio` | One of these alone makes the item activatable |
| `Toggle`, `Checkbox`, `Radio`, `Select`, `Input`, `Textarea` | Can receive a tap on the padding |
| `Input`, `Textarea` | Don't get a pointer cursor over the item |
| `Button` | Avalonia's `Button` counts without implementing this |

A control with `FocusVisible.IsEnabled` makes an item around it focusable too, so the item shows `:ion-focused` when
focus reaches the control by keyboard. A toggle always is (Ionic 8.8.17), so an item with one shows focus. A checkbox's or a
radio's doesn't count, as Ionic's item reads `.ion-focusable` once, in the frame after load, before they have it: they're
focusable only in a multi-input item, which isn't focusable through them.

A checkbox, radio or toggle in an item watches the item's pseudoclasses through `ItemMultipleInputsObserver` (Ionic's
`createItemMultipleInputsObserver`, internal), which also tells the item when one of them comes or goes, even inside a wrapper in
a slot, as Ionic's item watches its light DOM for them.

### Telling the item about yourself

Raise `IonStyle`, Ionic's internal `ionStyle`. Each true key sets `:item-<key>`. Keys are kept per type of control, so
this replaces the keys from the last time a control of this type raised it:

```csharp
RaiseEvent(new IonStyleEventArgs(new Dictionary<string, bool>
{
    ["interactive"] = true,
    ["interactive-disabled"] = !IsEnabled,
}));
```

The item's own rules read `interactive`, `interactive-disabled`, `label-stacked`, `label-floating` and `textarea`. It also
works out which control is the first interactive one again, so raise this when a control's `IsEnabled` changes. Ionic's item
works it out as it renders, and a toggle, a checkbox or a radio raises nothing when it's enabled, so one enabled after the item
rendered takes no tap on the padding until something else makes the item look again.

Avonic's own controls tell the item even when an app's handler of `IonStyle` before it on the route throws, which is logged (#440).
`RaiseEvent` in a control of yours stops at that handler, and its exception comes to you.

### Roles

The item's peer is a list item in an `AvonicList`, but not in an `AvonicRadioGroup` (`inList` in `item.js`), and a group
otherwise; a button item is a button. As an `AvonicAccordion`'s header, it has `ExpandCollapse`, for the `aria-expanded` the
accordion sets on its button.

### Slotted styles

`::slotted([slot=start])` and `::slotted([slot=end])` set one side in CSS, and the rest of a slotted control's margin stays.
Here `Styles/Item.axaml` sets the whole `Margin` for any child in a slot, as Avalonia has no single side. So a control's own
margin in a slot is a rule of its own, **in `Styles/Item.axaml`, after that one, with no activator**, and the same in
`Styles/ItemDivider.axaml` for a divider:

```xml
<!-- ::slotted(ion-avatar[slot=start]) { margin-inline-end: 16px }, with its 8 above and below -->
<Style Selector="c|AvonicItem /template/ ContentPresenter#PART_Start > c|AvonicAvatar, c|AvonicItem /template/ ContentPresenter#PART_Start > c|AvonicThumbnail">
    <Setter Property="Margin" Value="0,8,16,8" />
</Style>
```

It beats the rule for any child by coming later in the same file, whatever order the files merge in, and an app's plain
`Margin` style beats it, as a page's rule beats `::slotted` in CSS. Not beside a stacked or floating label: that rule depends on
the item's state, a pseudoclass, and an activator beats a plain style. In the control's own file it would win or lose by where
that file merges, and with an activator it would beat the app's style too. The avatar's, the thumbnail's, the chip's and the
label's are there. A chip has no rule in `item.md.css`: its own 4 stays on the other three sides, so its rule is `4,4,16,4`
at the start and `16,4,4,4` at the end, and `16,7,4,7` beside a stacked or floating label. A button's own 2 and 4 stay the same
way: `2,4,16,4`, `16,4,2,4` and `16,7,2,7`. A rule that doesn't set `Margin`, such as a note's size
or a label's `flex: 1` in the default slot, can stay in the control's own file, as nothing in the host's file fights it.

`FlexRow` and `FlexSlot` in `Controls/Flex/` are `display: flex` and `<slot>`, for a host with parts like these. `FlexRow.Flex` is `flex`, as one
number, so a slotted control's file can say `<Setter Property="c:FlexRow.Flex" Value="1" />`.

`Css.Var`, `Css.Em`, `Css.Box` and `CssUnset` in `Behaviors/Css.cs` translate the CSS values Avalonia has no equivalent
for. `src/Avonic.Themes/Controls/AvonicItem.axaml` uses all of them.
