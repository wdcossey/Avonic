# ion-list

Status: done · [#9](https://github.com/wdcossey/Avonic/issues/9)

`AvonicList` is a block of [`AvonicItem`](../ion-item/README.md)s that can share their lines and sit inset from the page, usually
with an [`AvonicListHeader`](../ion-list-header/README.md), [`AvonicItemDivider`](../ion-item-divider/README.md)s and
[`AvonicItemGroup`](../ion-item-group/README.md)s. The design and evidence are in [PLAN.md](PLAN.md), and the comparison
with real Ionic is in [COMPARISON.md](COMPARISON.md).

```xml
<av:AvonicList Lines="Full">
    <av:AvonicListHeader Content="Settings" />
    <av:AvonicItem Content="Takes the list's lines" />
    <av:AvonicItem Content="Its own lines win" Lines="None" />
</av:AvonicList>

<av:AvonicList Inset="True">
    <av:AvonicItem Button="True" Detail="True" Content="Rounded, with a margin" />
    <av:AvonicItem Content="The last item has no border" />
</av:AvonicList>

<!-- A long list. It doesn't scroll by itself, so it goes in what does. -->
<ScrollViewer>
    <av:AvonicList ItemsSource="{Binding People}">
        <av:AvonicList.ItemsPanel>
            <ItemsPanelTemplate>
                <VirtualizingStackPanel />
            </ItemsPanelTemplate>
        </av:AvonicList.ItemsPanel>
        <av:AvonicList.ItemTemplate>
            <DataTemplate>
                <av:AvonicItem Content="{Binding Name}" />
            </DataTemplate>
        </av:AvonicList.ItemTemplate>
    </av:AvonicList>
</ScrollViewer>
```

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `inset` | `Inset` (`bool`) | Margin 16, radius 2, and the last item loses its border |
| [x] | `lines` | `Lines` (`ListLines?`) | `Full`, `Inset`, `None`. An item's own `Lines` beats it |
| [ ] | `mode` | — | Not exposed (ADR 0001) |

`Items`, `ItemsSource`, `ItemTemplate` and `ItemsPanel` come from `ItemsControl`. As the list inside another group, it fills some of them
([groups from data](../../infra/groups-from-data/README.md)).

### Methods

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `closeSlidingItems()` | `CloseSlidingItems()` → `bool` | Closes the open `AvonicItemSliding`, wherever it is, if the list holds one at any depth, as Ionic's calls `closeOpened()` on its first; true if one closed. Synchronous |

No events, slots, parts or CSS variables.

### Pseudoclasses

`:lines-full`, `:lines-inset`, `:lines-none`, `:inset`, and `:after-inset` for an inset list straight after another.

## Behaviours

Each has a test in `AvonicListTests`. See the [plan](PLAN.md#behaviours) for the source of each.

- Items stack at full width in 8 of padding, on `Avonic.ItemBackgroundBrush`.
- `Lines` reaches items at any depth, unless they set their own, and beats their other borders.
- Between nested lists, inset beats full, which beats none, whichever is inside.
- `Inset` adds a margin and rounded corners that clip, and takes the border off the last item in each parent, whatever
  its lines, and off the item in the last `AvonicItemSliding`; an item last inside a sliding item that isn't the last keeps it.
  An inset list straight after one has no top margin.
- Any list clips what overflows it, as `contain: content` does, an item lifted by a reorder group included.
- Each button item is its own tab stop, and the arrow keys do nothing.
- It's a `List` to automation, and a plain item in it is a `ListItem`.

## Differences from Ionic

The full list is in the [plan](PLAN.md#deliberate-differences). The ones you may notice:

- **The last item is the last child, not the last of its type.** `[header, item]` loses the border here and keeps it in Ionic.
- **A button item is a `Button` to automation,** not a `ListItem`.
- **`role="listitem"` is in the theme,** so it goes if you replace the theme.
- **Margins don't collapse.**
- **Inset lists as rows of a `VirtualizingStackPanel`** are 16 apart, as in Ionic. A row whose item before isn't realised makes
  that item from its template, with the item as its data, to read it, without showing it; an `Inset` set there by a style isn't seen.
- **A last item in a `Border` keeps its border.** A `StackPanel` works.

## Extensions

None. Virtualising comes from `ItemsControl`.

## Resource keys

None of its own, as in Ionic. It reads `Avonic.ItemBackgroundBrush`.
