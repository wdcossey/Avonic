# Filling a group from a view model's list

Most of Avonic's groups are `ItemsControl`s, so a view model's list can fill them. **Put `ItemsSource` on the group itself:**

```xml
<av:AvonicRadioGroup Value="{Binding Size}" ItemsSource="{Binding Sizes}">
    <av:AvonicRadioGroup.ItemTemplate>
        <DataTemplate x:DataType="vm:SizeOption">
            <av:AvonicItem>
                <av:AvonicRadio Value="{Binding Id}" Content="{Binding Name}" />
            </av:AvonicItem>
        </DataTemplate>
    </av:AvonicRadioGroup.ItemTemplate>
</av:AvonicRadioGroup>
```

The other way is a list inside the group: an `ItemsControl` or an `AvonicList` that has the `ItemsSource`. Ionic's own rules for
several groups look only at the group's direct children, so those don't see through it.

**Works** means that the group is right when the rows come after it's shown, and when one is added, removed, replaced or moved,
unless the row says less. Each cell is what a test in
[`GroupsFromDataTests`](../../../tests/Avonic.Components.Tests/Groups/GroupsFromDataTests.cs) checks, headless. A test whose name ends in
`_Today` holds a gap in place, so that it fails, and this page is changed, when the gap goes.

| Group | `ItemsSource` on it | A list inside it | Tests |
|---|---|---|---|
| [Radio group](../../components/ion-radio/README.md) | Works | Works | `Radio_Group` |
| [Segment](../../components/ion-segment/README.md) | Works | **Partly.** The list is one column, at most 360 wide: the buttons don't share the width, and one past the 360 takes no tap | `Segment_…` |
| [Segment view](../../components/ion-segment/README.md) | Works, with `Name="{Binding Id}"` on the content. Tried with its rows there from the start | **No:** the contents aren't pages | `A_Segment_View_…` |
| [Accordion group](../../components/ion-accordion/README.md) | Works | **Partly.** They open and close, but none is marked as the first or the last. Ionic's rules are for direct children too | `Accordion_Group` |
| [Reorder group](../../components/ion-reorder/README.md) | Works, with `e.Complete(rows)`. Tried with one drag, its rows there from the start | **No:** a drag moves no row, as the list is the group's one child | `Reorder_Group_…` |
| [Tab bar](../../components/ion-tabs/README.md) | Works | Works | `Tab_Bar` |
| [Tabs](../../components/ion-tabs/README.md) | Has none | **Partly.** An `ItemsControl` of `AvonicTab`s, with a `Panel` as its `ItemsPanel`, works for tabs there from the start and for ones added to them. If all of them come late, or the selected one is replaced or removed, none shows until the app calls `Select` | `Tabs_…` |
| [Breadcrumbs](../../components/ion-breadcrumbs/README.md) | Works | **Partly.** Works when they're added at the end, removed or replaced last. One added in the middle, or moved, is taken for the last, and becomes the active one | `Breadcrumbs`, `Breadcrumbs_…` |
| [List](../../components/ion-list/README.md), its last line when inset | Works | Works | `An_Inset_Lists_Last_Item_Has_No_Line` |
| [Buttons](../../components/ion-buttons/README.md) | Works. Tried with one added | The same | `Buttons` |
| [Row of cols](../../components/ion-grid/README.md) | Works. Tried with two added | **No:** the cols don't share the width | `Row_Of_Cols…` |
| [Item options](../../components/ion-item-sliding/README.md) | **Partly.** The options show, but none is marked as the outer one. From the code, it then has no safe-area padding, and a full swipe doesn't grow it | The same | `Item_Options_…` |
| [Picker column](../../components/ion-picker/README.md) | **Partly.** Works when `Value` is the item itself, and the template isn't an `AvonicPickerColumnOption`. The column makes the options, so a template whose root is one puts an option in an option, and none is chosen. Tried with its rows there from the start | **No** | `A_Picker_Column_…` |
| [Picker](../../components/ion-picker/README.md), its columns | **Partly.** The columns show, but don't know that they're in a picker | Not tried | `A_Pickers_Columns_…` |
| [Select](../../components/ion-select/README.md#options-from-data) | Works, with an `AvonicSelectOption` as the template's root, or no template: the value is then the item. Its `Items` can't be changed while it's set | **No:** `Items` takes options only | `AvonicSelectItemsSourceTests` |

The [chip](../../components/ion-chip/README.md) and the [fab list](../../components/ion-fab/README.md) take an `ItemsSource` too:
`AvonicChipTests`, `AvonicFabTests` and `AvonicFabListTests` have their tests.

**The value:** a radio group, a segment, an accordion group and a tab bar compare their value with each child's, so
the value can come before the row it names. Removing that row leaves the value as it is.
