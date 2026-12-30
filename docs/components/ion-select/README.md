# ion-select

Status: done · [#45](https://github.com/wdcossey/Avonic/issues/45)

`AvonicSelect`, `AvonicSelectOption`, `AvonicSelectModal` and `AvonicSelectPopover`: Ionic's `ion-select`, `ion-select-option`,
`ion-select-modal` and its internal `ion-select-popover`, md. A field that shows the chosen option's text, and opens an interface to
choose: an [`AvonicAlert`](../ion-alert/README.md), an [`AvonicActionSheet`](../ion-action-sheet/README.md), an
[`AvonicPopover`](../ion-popover/README.md) or an [`AvonicModal`](../ion-modal/README.md). Plan: [PLAN.md](PLAN.md); comparison:
[COMPARISON.md](COMPARISON.md).

![Ionic's popover interface beside Avonic's, headless](compare/side-by-side-popover.png)

## Usage

```xml
<av:AvonicItem>
    <av:AvonicSelect Label="Fruit" Placeholder="Pick one" Interface="Popover" IonChange="OnFruit">
        <av:AvonicSelectOption Value="apple">Apple</av:AvonicSelectOption>
        <av:AvonicSelectOption Value="banana" Description="Yellow and long">Banana</av:AvonicSelectOption>
        <av:AvonicSelectOption Value="cherry" IsEnabled="False">Cherry</av:AvonicSelectOption>
    </av:AvonicSelect>
</av:AvonicItem>

<av:AvonicSelect Label="Toppings" LabelPlacement="Floating" Fill="Outline" Multiple="True" />
```

Options from a view model's collection are [`ItemsSource`](#options-from-data).

```csharp
toppings.ItemsSource = models;                               // or Items.Add(new AvonicSelectOption { Value = 1, Content = "Olives" })
toppings.CompareWith = "Id";                                 // or a Func<object?, object?, bool>: current value, then the option's
toppings.InterfaceOptions = new Dictionary<string, object?> { ["header"] = "Toppings", ["cssClass"] = "mine" };
toppings.IonChange += (_, e) => Save((object?[])e.Value!);    // with Multiple, the event has an object?[]; Value, see below

var overlay = await select.Open(PopoverEvent.From(e));       // the interface, presented; null if disabled or open
```

**`CompareWith` as a property name** reads a dictionary's entry, or a public property, as Ionic's `currentValue[compareWith]`
does: a value without it reads as nothing on both sides, and those compare equal, as `undefined === undefined` does (a type
without the property is logged: see Extensions). An app that trims fully keeps the property, as the property is read by
reflection: `[DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(MyValue))]`, or a function instead
([trimming](../../infra/packaging/README.md#trimming-and-aot)).

`Value` is two-way and set with `SetCurrentValue` when the user chooses; `IonChange` is raised only then, and only when the value
isn't equal to what it was. An option with no `Value` has its text as its value. Its text is its `Content`: a string, or the text of
the controls in it, white space collapsed.

**With `Multiple`, `Value` can be bound to a view model's own list** (#380). The user's choice is written as a new list of the type
the app gave, as Avalonia's binding doesn't convert one kind of list to another:

| The property | Written |
|---|---|
| An array, `T[]`, of any type | A new `T[]` |
| `List<T>` or `ObservableCollection<T>` of `string`, `int` or `object` | A new one of the same |
| `IList<T>`, `IReadOnlyList<T>`, `IEnumerable<T>` of `string` or `int`; `IList`; `object` | A new one of the list it holds, if that's in the rows above; otherwise a `T[]` |
| Null | A `string[]` if every value is a string (an `object?[]` property takes that too, but then only strings can be stored in it), else an `object?[]` |

So start a `List<string>` or an `ObservableCollection<string>` property empty, not null, and give it a setter: the list is replaced,
not changed in place. For any other list (an `ImmutableList<T>`, a `List<MyModel>`), use an array, or a converter on the binding.
What the property can't take isn't written: the view model keeps its old list, and the select shows the new choice. `IonChange`
always has the values as an `object?[]`.

**Interfaces.** `Alert` (the default): radios, or checkboxes with `Multiple`, and Cancel and OK. `ActionSheet`: a radio button per
option and Cancel; with `Multiple`, the alert. `Popover`: at the select, or as wide as it with a fill or a floating or stacked label;
from `Open()` with no event, the alert. `Modal`: full screen, with a Close button (`CancelText`). Cancel on the alert and the action
sheet (its button, the backdrop, Escape, back) raises `IonCancel`; every dismiss raises `IonDismiss`, and focus comes back.

**`InterfaceOptions`** sets the overlay's properties by name, in Ionic's camelCase or Avonic's PascalCase (`"size"`, `"Side"`); a
string converts as XAML would (`"cover"`). `header` is the alert's header (else the label), the popover's list header and the
modal's title; `subHeader` and `message` the popover's too; `cssClass`, a string or a list, adds classes. A key with no property is
ignored; a value the property can't take, and a dotted key (`grid.row`: an attached property), are ignored and logged.

## Checklist

From `node tools/ionic-api.js ion-select`, `ion-select-option`, `ion-select-modal`; the reasons for each row are in
[PLAN.md](PLAN.md).

### ion-select props

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `cancelText`, `okText` | `CancelText`, `OkText` |
| [x] | `color` | `Color` |
| [x] | `compareWith` | `CompareWith` |
| [x] | `disabled` | `IsEnabled` |
| [x] | `errorText`, `helperText` | `ErrorText`, `HelperText` |
| [x] | `expandedIcon`, `toggleIcon` | `ExpandedIcon`, `ToggleIcon` |
| [x] | `fill`, `shape` | `Fill` (`SelectFill`), `Shape` (`SelectShape`) |
| [x] | `interface`, `interfaceOptions` | `Interface` (`SelectInterface`), `InterfaceOptions` |
| [x] | `justify` | `Justify` (`SelectJustify`) |
| [x] | `label`, `labelPlacement` | `Label`, `LabelPlacement` (`SelectLabelPlacement`) |
| [ ] | `mode` | not exposed (ADR 0001) |
| [x] | `multiple` | `Multiple` |
| [ ] | `name` | not applicable: an HTML form's hidden input |
| [x] | `placeholder`, `selectedText` | `Placeholder`, `SelectedText` |
| [x] | `required` | `Required` |
| [x] | `value` | `Value` |

### ion-select events, methods, slots

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `ionChange` | `IonChange`, `SelectChangeEventArgs.Value` |
| [x] | `ionCancel`, `ionDismiss`, `ionFocus`, `ionBlur` | `IonCancel`, `IonDismiss`, `IonFocus`, `IonBlur` |
| [x] | `open(event)` | `Task<AvonicOverlay?> Open(PopoverEvent? ev = null)` |
| [x] | `label`, `start`, `end` slots | `LabelContent`, `StartContent`, `EndContent` (+ templates) |
| [x] | the `ion-select-option` children | `Items`; from data, `ItemsSource`, an [extension](#options-from-data) |

### ion-select CSS custom properties

| ✓ | Ionic | Avonic resource key | md default |
|---|---|---|---|
| [x] | `--background` | `Avonic.Select.Background` | unset: transparent; the fill's steps |
| [x] | `--border-color` | `Avonic.Select.BorderColor` | unset: the item border colour; step 500 solid, 300 outline |
| [x] | `--border-radius` | `Avonic.Select.BorderRadius` | unset: 4 with a fill, 16 round, 28 outline round |
| [ ] | `--border-style` | none | not applicable: Avalonia's borders are solid |
| [x] | `--border-width` | `Avonic.Select.BorderWidth` | 1 |
| [x] | `--highlight-color-focused`, `-valid`, `-invalid` | `Avonic.Select.HighlightColorFocused`, `…Valid`, `…Invalid` | unset (primary or the colour), success, danger |
| [x] | `--highlight-height` | `Avonic.Select.HighlightHeight` | 2 |
| [x] | `--padding-top`, `-end`, `-bottom`, `-start` | `Avonic.Select.PaddingTop` and the rest | unset: 0, or 16 at the sides with a fill, 32 outline round |
| [x] | `--placeholder-color`, `--placeholder-opacity` | `Avonic.Select.PlaceholderColor`, `…Opacity` | unset: the text's colour, `Avonic.PlaceholderOpacity` 0.6 |
| [ ] | `--ripple-color` | none | not applicable: md's select has no ripple |
| [ ] | `--select-text-gap`, `--select-text-media-*` | none | not applicable: only with `innerHTMLTemplatesEnabled` |

Not Ionic variables: `Avonic.Select.Md.*` (the fill's and shape's defaults, the disabled mask), `Avonic.SelectPopover.Md.RichContent*`
(the rich popover's `clamp`), and `Avonic.SelectOption.Md.*`, the item rules of the popover's and the modal's options.

### ion-select-option

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `value` | `Value` |
| [x] | `disabled` | `IsEnabled` |
| [x] | `description` | `Description` (the popover and the modal) |
| [x] | `labelPlacement`, `justify` | `LabelPlacement` (`SelectOptionLabelPlacement`), `Justify` (`SelectOptionJustify`) (the popover and the modal) |
| [x] | default slot | `Content` |
| [ ] | `start`, `end` slots | not applicable: only with `innerHTMLTemplatesEnabled` |
| [ ] | `mode` | not exposed (ADR 0001) |

### ion-select-modal

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `cancelText` | `CancelText`, `"Close"` |
| [x] | `header` | `Header` |
| [x] | `multiple` | `Multiple` |
| [x] | `options` | `Options`, `IList<SelectOverlayOption>` |

`AvonicSelectPopover` (`ion-select-popover`, `@internal`): `Header`, `SubHeader`, `Message`, `Multiple`, `Options`.
`SelectOverlayOption`: `Text`, `Value`, `Disabled`, `Checked`, `CssClass`, `Handler`, `Description`, `LabelPlacement`, `Justify`.

## Behaviours

B1 to B25 in [PLAN.md](PLAN.md), each tested in `AvonicSelectTests`, `AvonicSelectInterfaceTests` and `AvonicSelectCaptureTests`:
the text, the options, `compareWith`, opening and its guards, the interface choice, the expanded state, `setValue`, focus, the label,
disabled, validation, the layout, the fills, the highlight, automation, the item, each interface's options and buttons, the
popover's and the modal's content and keys, focus at present, interface options, and changes while open.

An app's handler of any of its events that throws is logged (Avalonia's `Logger`, `Error`), and the select goes on, as `emit()`'s
`dispatchEvent` reports a listener's exception and returns (#360): a throwing `IonChange` from OK or `IonCancel` from Cancel still
dismisses its interface, as Ionic's handlers can't fail on the event, and a throwing `IonDismiss` still focuses the select again.
Avalonia's route stops at it, so the handlers after it on the route aren't called, which the DOM's would be. A dismiss of its
interface that fails is logged too, as nothing awaits it (#387).

## The parts

`PART_Wrapper` (`.select-wrapper`), `PART_Start` and `PART_End` (the slots), `PART_Control` (`SelectControlPanel`,
`.select-control`), `PART_Label`, `PART_LabelText`, `PART_LabelContent`, `PART_Container` (`.native-wrapper`), `PART_Text`
(`SelectTextBlock`, the text or the placeholder), `PART_Icon` and `PART_EndIcon` (the icon, in `.native-wrapper` or `.select-end`),
`PART_SelectEnd`, `PART_OutlineContainer`, `PART_OutlineStart`, `PART_OutlineNotch`, `PART_NotchSpacer`, `PART_OutlineEnd`,
`PART_Highlight`, `PART_Bottom`, `PART_HelperText`, `PART_ErrorText`. Pseudoclasses: `:select-expanded`, `:has-value`,
`:has-placeholder`, `:has-placeholder-shown`, `:has-focus`, `:label-floating`, `:label-placement-*`, `:fill-*`, `:justify-*`,
`:shape-round`, `:has-expanded-icon`, `:select-disabled`, `:in-item`, `:in-item-color`, `:label-text-wrapper-hidden`,
`:has-bottom`, `:ion-hover`. The popover's and the modal's content: `PART_List`, and the modal's `PART_Cancel`; each option's item
has `select-interface-option` and its option's classes, and `item-radio-checked` or `item-checkbox-checked`.

`item-radio-checked` on an option's item is `Avonic.SelectOption.Md.ItemRadioChecked`, a theme `ResourceDictionary` copied into
the item's `Resources` while the class is on. Its entries are `StaticResource`s of top-level brushes, as a brush with a
`DynamicResource` inside a nested dictionary has no host to resolve it.

## Extensions

- **A `CompareWith` property a value's type doesn't have is logged** as a warning, once per type and name, with the name that
  differs only in case if there is one (Ionic's examples write `'id'`, a C# type has `Id`), or else that a trimmed app can lose a
  property no code of its own reads. Ionic says nothing. The comparison is still Ionic's: nothing on both sides, equal (#349).
- **A binding's validation errors** ([#379](https://github.com/wdcossey/Avonic/issues/379); no Ionic member). `Value` takes part in
  Avalonia's data validation: an error the view model gives through `INotifyDataErrorInfo`, or a setter that throws, makes the select
  look as `ion-touched ion-invalid` do, at once, whether or not the user has touched it. It clears with the error. No class is added or
  removed. The select keeps showing the user's choice when the model rejects it, as a text field keeps what was typed.
  - The text shown, and the help text for a screen reader, is the app's `ErrorText`, or where that's null or empty, the first error's (an
    exception's `Message`): `ShownErrorText`, read-only. A template of the app's own binds its `PART_ErrorText` to it.
  - A value that can't be converted to the property's type, such as `"x"` into an `int`, shows Avalonia's text, `Could not convert 'x'
    (System.String) to System.Int32.` Give `ErrorText`, or reword it with Avalonia's own `DataValidationErrors.ErrorConverter`.
  - `DataValidationErrors.SetErrors(select, …)` shows errors with no binding, such as a server's. An app's styles can read Avalonia's
    `:error` pseudoclass, as the theme does. Data annotations need `AppBuilder.WithDataAnnotationsValidation()`, or a model that gives them
    through `INotifyDataErrorInfo`.
  - The interface has none of it: an error that comes while it's open shows on the select, and the interface stays as it is.
  - The five controls with a look for it, light and dark, headless: ![](../ion-input/compare/validation-controls.png)

### Options from data

![The sample's select from a view model, open, headless](compare/from-data.png)

[#389](https://github.com/wdcossey/Avonic/issues/389); no Ionic member. In Ionic a framework's loop makes the options; here it's
`ItemsSource`, with an `ItemTemplate` whose root is an `AvonicSelectOption` ([the other groups](../../infra/groups-from-data/README.md)):

```xml
<av:AvonicSelect Label="Country" ItemsSource="{Binding Countries}" Value="{Binding CountryCode}">
    <av:AvonicSelect.ItemTemplate>
        <DataTemplate>
            <av:AvonicSelectOption Value="{Binding Code}" Content="{Binding Name}" IsEnabled="{Binding ShipsTo}" />
        </DataTemplate>
    </av:AvonicSelect.ItemTemplate>
</av:AvonicSelect>
```

```csharp
public sealed record Country(string Code, string Name, bool ShipsTo);

public ObservableCollection<Country> Countries { get; } = [new("no", "Norway", true), new("pe", "Peru", false)];
public string? CountryCode { get; set; }    // raise PropertyChanged too, if the view model sets it
```

Or with no template, where the value is the item itself, and `DisplayMemberBinding` its text (without one, the item's `ToString()`):

```xml
<av:AvonicSelect Label="Country" ItemsSource="{Binding Countries}" DisplayMemberBinding="{Binding Name}" Value="{Binding Country}" />
```

- **The collection is followed** if it's an `INotifyCollectionChanged`, also while an interface is open, and so are an item's own changes
  through the template's bindings. A change made on another thread is followed on the UI thread. The subscription is weak, as
  `ItemsControl`'s is: a collection that outlives the select doesn't keep it.
- **`Value` is never changed by it,** as `select.js` never sets its value for its options, where Avalonia's `ComboBox` clears its
  selection. A value whose option isn't there yet, or no longer is, shows no text (or the placeholder), and its text when the option
  comes. `IonChange` isn't raised.
- **`Items` has the options made,** and can't be changed while there's a source: it throws, as does setting `ItemsSource` with options
  written in `Items`, or `ItemTemplate` with `DisplayMemberBinding`. These are `ItemsControl`'s rules. Avalonia's binding drops an exception
  that setting a property throws, so it's logged too (`Logger`, `Error`): look there if a bound select stays empty.
- **A template that throws** for an item is logged, and the item has a disabled option with its `ToString()`. The others have theirs.
- **Values are compared by equality,** so a number, a string, an enum or a record matches another of the same value; a class of your own
  needs the same instance, or `CompareWith`. An item that is itself a list needs a template with a `Value` that isn't: the select reads a
  list as several values, as Ionic reads an array.
- **A null item** with no template is a choice of nothing: it writes null. Give it a text with `DisplayMemberBinding="{Binding Name,
  FallbackValue=None}"`. In a template, an option whose `Value` is null has its text as its value, as a written one has.
- **With `Multiple`** and no template the value is a list of the items: use an array, `Country[]`, for the property
  ([above](#usage)).
- The option's `DataContext` is the item: one the template sets on its root is replaced, so bind `{Binding Country.Code}`, not
  `DataContext="{Binding Country}"`. An option isn't in the visual tree, where such a binding looks for its parent, a written one neither.
- An item that a typed template doesn't match gets the option it would have with no template. A template whose root is another control is
  the content of such an option: its text is read, and the value is the item. An item that is an `AvonicSelectOption` is its own option.
- Every item has its option at once, as written ones do, and an open interface has a row for each: there's no virtualising
  ([measured](COMPARISON.md#a-thousand-options)).
- Nothing is found by reflection, so a trimmed app needs nothing kept, with compiled bindings.

## Known gaps

From [COMPARISON.md](COMPARISON.md#known-gaps):

- The option's `Description`, `LabelPlacement` and `Justify` show in the popover and the modal, not the alert and the action sheet,
  whose `AlertInput` and `ActionSheetButton` have no such fields yet.
- `aria-haspopup` and `aria-invalid` have no Avalonia counterpart.
- A value reset from the view model can leave a validation error showing, as on Avalonia's `TextBox`, until the user changes it or the
  app calls `DataValidationErrors.ClearErrors`: [the case](../../infra/avalonia-issues.md#a-two-way-binding-can-keep-a-validation-error-its-model-has-cleared).
- The select's own text follows an option's `Content`, and the `Text` or `Content` of a control directly in it, but not of one deeper,
  such as a `TextBlock` in a `StackPanel` whose bound text changes: it's read again at the option's next change, and when it opens.
- A held Enter is told from a new press without a repeat flag; the rich popover's width doesn't follow the window while it's open.
- Not tried in a real window yet: `tools/real-window/drive.ps1` has an `ion-select` section.
