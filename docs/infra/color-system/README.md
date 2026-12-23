# Colour system

Status: done · [#2](https://github.com/wdcossey/Avonic/issues/2)

Ionic's palette and global `--ion-*` variables as resource keys, and the `color` property every control
uses. The design and the evidence for it are in [PLAN.md](PLAN.md).

## How a control uses it

**1. Add the property.** This is the only colour code a control needs:

```csharp
public static readonly StyledProperty<string?> ColorProperty =
    ColorPalette.ColorProperty.AddOwner<AvonicBadge>();

public string? Color
{
    get => GetValue(ColorProperty);
    set => SetValue(ColorProperty, value);
}
```

**2. Translate the CSS.** `:host(.ion-color)` becomes `^:ion-color`, and each variable becomes a
`ColorPalette` property:

| Ionic | Avonic |
|---|---|
| `.ion-color` | `:ion-color` |
| `var(--ion-color-base)` | `ColorPalette.Base` |
| `var(--ion-color-contrast)` | `ColorPalette.Contrast` |
| `var(--ion-color-shade)` | `ColorPalette.Shade` |
| `var(--ion-color-tint)` | `ColorPalette.Tint` |
| `rgba(var(--ion-color-base-rgb), a)` | `ColorPalette.BaseColor` through `ColorPalette.WithAlpha` |
| `rgba(var(--ion-color-contrast-rgb), a)` | `ColorPalette.ContrastColor` through `ColorPalette.WithAlpha` |

**Every read goes under `:ion-color`,** including in template parts. The values inherit, so a control with
no colour inside a coloured parent can see the parent's, and Ionic's rules ignore them there too. Put each
part's default in a style as well, because a style can't override a value set directly in the template.

```xml
<!-- :host(.ion-color) { background: var(ion-color-base); color: var(ion-color-contrast); } -->
<Style Selector="^:ion-color">
    <Setter Property="Background"
            Value="{Binding (b:ColorPalette.Base), RelativeSource={RelativeSource Self}}" />
    <Setter Property="Foreground"
            Value="{Binding (b:ColorPalette.Contrast), RelativeSource={RelativeSource Self},
                            Converter={x:Static b:ColorPalette.NullToUnset}}" />
</Style>

<!-- A template part -->
<Style Selector="^:ion-color /template/ Border#PART_Native">
    <Setter Property="BorderBrush" Value="{TemplateBinding (b:ColorPalette.Shade)}" />
</Style>

<!-- rgba(var(ion-color-base-rgb), 0.08) -->
<Style Selector="^:ion-color /template/ Border#PART_Native">
    <Setter Property="Background"
            Value="{Binding (b:ColorPalette.BaseColor), RelativeSource={RelativeSource Self},
                            Converter={x:Static b:ColorPalette.WithAlpha}, ConverterParameter=0.08}" />
</Style>
```

`tests/Avonic.Components.Tests/Behaviors/ColorPaletteUsage.axaml` is a complete working example.

### Rules

- **Use `NullToUnset` on text colours.** An unknown colour leaves `Contrast` null, and a null `Foreground`
  hides the text.
- **Don't use it on backgrounds.** Null is correct there. Ionic's solid button with an unknown colour has
  a transparent background.
- **Test the paint, not `:ion-color`.** Render the control with no `Color` inside a coloured ancestor, and
  assert every part keeps its default. That's the case a missed guard gets wrong.
- **Names are case-sensitive, like a CSS class.** `Danger` isn't a colour. Neither are the variants of the
  nine built-in colours, such as `danger-shade` and `dangerShade`. A custom `sea-tint` is fine.

## Unknown colours

`color="nonexistent"` doesn't keep the control's default colours. As in Ionic, `:ion-color` still applies
with nothing behind it, so a solid control loses its background. The one exception is inside a coloured
ancestor, where the ancestor's values show through.

Text can differ from Ionic. A control that uses `ColorPalette.NullToUnset` gets black rather than the parent's colour,
so on the dark palette it's close to invisible; see [PLAN.md](PLAN.md#one-known-difference-text-with-an-unknown-colour).
To inherit, as Ionic does, use `Css.Var` with `$parent[Control].(TextElement.Foreground)` as the last value.
[`ion-label`](../../components/ion-label/README.md) does.

## Tokens

| Ionic | Key | Type |
|---|---|---|
| `--ion-color-danger` | `Avonic.Color.Danger`, `Avonic.Color.DangerBrush` | `Color`, brush |
| `--ion-color-danger-contrast`, `-shade`, `-tint` | `Avonic.Color.DangerContrast`, … | `Color`, brush |
| `--ion-background-color`, `--ion-text-color` | `Avonic.BackgroundColor`, `Avonic.TextColor`, plus `…Brush` | `Color`, brush |
| `--ion-background-color-step-150` | `Avonic.BackgroundColorStep150`, plus `…Brush` | `Color`, brush |
| `--ion-text-color-step-150` | `Avonic.TextColorStep150`, plus `…Brush` | `Color`, brush |
| `--ion-border-color`, `--ion-backdrop-color` | `Avonic.BorderColor`, `Avonic.BackdropColor`, plus `…Brush` | `Color`, brush |
| `--ion-backdrop-opacity`, `--ion-placeholder-opacity` | `Avonic.BackdropOpacity`, `Avonic.PlaceholderOpacity` | `double` |
| `--ion-placeholder-color` | `Avonic.PlaceholderColorBrush` | brush |
| `--ion-overlay-background-color` | `Avonic.OverlayBackgroundColorBrush` | brush |
| `--ion-item-background`, `--ion-toolbar-background`, `--ion-tab-bar-background`, `--ion-card-background` | `Avonic.ItemBackgroundBrush`, `Avonic.ToolbarBackgroundBrush`, `Avonic.TabBarBackgroundBrush`, `Avonic.CardBackgroundBrush` | brush |
| `--ion-font-family` | `Avonic.FontFamily` | `FontFamily` |

Other global variables are deferred to the controls that read them. [PLAN.md](PLAN.md#deferred) lists them.

### Rules for control tokens

- **A literal colour gets two keys:** a `Color`, plus a `…Brush` whose `Color` is a `{DynamicResource}` on
  it. Overriding the `Color` then updates both.
- **A token that falls back to another variable is a brush that follows it.** A control's own token can do
  better: give it the value `CssUnset`, and read it through `Css.Var`, as
  [ion-item](../../components/ion-item/README.md#slotted-styles) does. Overriding the variable it falls back to
  then moves it too.
- **A fallback that differs from the global value goes in the control's own tokens.** `--ion-toolbar-color`
  falls back to `#424242`, not the global `#000`. An Avonic key always has a value, so it can't copy CSS's
  "was this variable set?" behaviour, and that control's token won't follow `Avonic.TextColor`.
- **Token files can't quote a variable with its leading dashes in a comment.** XML comments can't contain
  two hyphens in a row.

## Restyling an app

Override the `Color` key at the application, which updates its brush too:

```xml
<Application.Resources>
    <Color x:Key="Avonic.Color.Primary">#7C3AED</Color>
</Application.Resources>
```

Tokens that only have a brush, such as `Avonic.ItemBackgroundBrush`, are overridden by replacing the brush.

**Add a custom colour** by defining its keys, the equivalent of Ionic's `.ion-color-favorite`. `Color="favorite"`
then works on every control, and `my-brand` maps to `Avonic.Color.MyBrand…`:

```xml
<Color x:Key="Avonic.Color.Favorite">#69BB7B</Color>
<Color x:Key="Avonic.Color.FavoriteContrast">#000000</Color>
<Color x:Key="Avonic.Color.FavoriteShade">#5CA56C</Color>
<Color x:Key="Avonic.Color.FavoriteTint">#78C288</Color>
```

**Override for a subtree** by putting the same keys in that element's `Resources`. `Color="danger"` follows
it. A direct `{DynamicResource Avonic.Color.DangerBrush}` doesn't, because that brush is resolved at the
application, so override the brush there too. That includes a control's default colour, which differs from
Ionic; see [PLAN.md](PLAN.md#a-limit-of-the-brush-keys).

## Dark palette

Avonic follows Avalonia's theme variant ([#390](https://github.com/wdcossey/Avonic/issues/390)): `ThemeVariant.Dark` is Ionic's dark
palette, and any other variant is light. Ask for it where Avalonia has it, on the application, on one window, or around a part of a
page, and change it while the app runs:

```xml
<Application RequestedThemeVariant="Dark">          <!-- or Default, which follows the system -->
<Window RequestedThemeVariant="Dark">
<ThemeVariantScope RequestedThemeVariant="Dark">
```

<img src="theme-variant.png" alt="One window with the same list, card, buttons and chips twice: in a light scope on the left, in a dark one on the right" width="520">

Headless, one window, a light scope beside a dark one.

- **What an app sets in `Application.Resources` wins, in both variants.** For a value for each, use Avalonia's theme dictionaries. A
  `Color="sea"` and the theme's own brushes both follow them:

  ```xml
  <Application.Resources>
      <ResourceDictionary>
          <ResourceDictionary.ThemeDictionaries>
              <ResourceDictionary x:Key="Default">
                  <Color x:Key="Avonic.Color.Primary">#7C3AED</Color>
              </ResourceDictionary>
              <ResourceDictionary x:Key="Dark">
                  <Color x:Key="Avonic.Color.Primary">#B794F6</Color>
              </ResourceDictionary>
          </ResourceDictionary.ThemeDictionaries>
      </ResourceDictionary>
  </Application.Resources>
  ```

- **An app made for light only** sets `RequestedThemeVariant="Light"`. With `Default`, Avalonia's own default, it's dark on a device in
  dark mode, and a light background it set in `Application.Resources` then has the dark palette's white text on it.
- **An overlay** declared in a page has its place's variant while it's presented, as Avalonia's `Popup` has, and an `ion-select`'s
  interface has the select's. One presented from code has the `AvonicApp`'s, or without one the window's.
- **In code, say which variant.** `FindResource(key)` with no variant gives light's value; `control.FindResource(control.ActualThemeVariant, key)`
  gives the control's. `GetResourceObservable` and `{DynamicResource}` do so by themselves.
- **A brush of an app's own** in `Application.Resources` with a `{DynamicResource}` colour follows the application's variant, not a
  window's or a scope's, as [below](#how-it-follows-the-variant): put one in each theme dictionary.

**The palette by itself** can still be merged in `Application.Resources`, as apps did before this. The app is then dark whatever its
variant is, light scopes included, as an app's resources win:

```xml
<ResourceInclude Source="avares://Avonic.Themes/Tokens/Palettes/Dark.axaml" />
```

Ionic's other dark palette, `high-contrast-dark.always.css`, isn't here: Avonic has no high-contrast palette, light or dark. Its
8.8.19 change is the same new `--ion-tab-bar-background-focused`, `#353535` for md, for when one is added.

## How it follows the variant

Every file in `Tokens/` is in the theme twice: as the `Default` theme dictionary, which is light, and in the `Dark` one, under
`Tokens/Palettes/Dark.axaml`'s own values. `Directory.Build.targets` does it at build, for any project with an `AvonicPaletteXaml` item, a
file named after its variant ([auto-discovery](../auto-discovery/README.md#how-it-works)), so a token file is written once and a
control's author does nothing. A Material 3 theme gets the same from the same item. The control themes, in `Controls/`, are in it once,
outside the theme dictionaries: a `{DynamicResource}` in a template looks from its control, in the control's variant, but one inside a theme
dictionary would always look in that dictionary's.

### What Avalonia does

Avalonia 12.1.4, headless. `ThemeVariantFactsTests` holds the first five, so that an upgrade that changes one is seen.

| Tried | Result |
|---|---|
| A brush outside the theme dictionaries, `Color="{DynamicResource …}"`, the colour in both | Follows the **application's** variant, not its reader's: in a light app with a dark scope both read `#111111`, in a dark one both `#EEEEEE`. It's one brush, and its lookup starts at the dictionary's owner |
| The same brush in each theme dictionary | Follows its **reader**: `#111111` in a light scope and `#EEEEEE` in a dark one, whatever the application's is |
| `{StaticResource}` to a colour or a brush that's in both, from outside them | The `Default` one's, once, also in a template built in a dark scope |
| `{StaticResource}` to a key beside it in the same theme dictionary | That dictionary's own |
| A `Popup` opened in a dark scope | Dark: Avalonia binds its host's variant to the popup's |
| `ThemeDictionaries` filled by `MergeResourceInclude`, the same files in two of them | Works. Each file's brushes look in the variant of the dictionary they were merged into. An entry of the dictionary itself beats one merged into it, which is how the palette wins over the tokens |
| A variant of an app's own that inherits `Dark` | Dark |
| An Avonic overlay presented from a dark scope | Light, before this: it moves to the overlay host, outside the scope. `InlinePlacement` binds its variant to its place's, `OverlayHost` its own to the `AvonicApp`'s |

### What reads a variant in code

- `ColorPalette` looks up from its element with `GetResourceObservable`, so it followed the variant already.
- **An alias in a template** (`--color: var(--ion-color-primary)` on the datetime's buttons) was a `{StaticResource}`, so light for ever.
  `Behaviors/ResourceAlias` sets it from the element's own lookup: `b:ResourceAlias.Keys="Avonic.Button.Color=Avonic.Color.PrimaryBrush"`.
- **A select's checked option** has a copy of a theme's dictionary of brushes, which is made again when its variant changes.

### What it costs

On the desktop, headless: a lookup in the theme is 0.02 to 0.04 µs more, a page about 1% more in light and the same in dark, building the
theme 0.2 ms, and a switch of theme four times main's, 29 ms against 7 on the kitchen sink. It's always on, not an include to opt in
to, as a page's cost is that small. The numbers are in [Performance](../performance/README.md#the-theme-variants-dictionaries). **A phone hasn't been
measured.**

### Rejected

- **Only the colours in the theme dictionaries, the brushes outside.** Half the size, but the brushes follow the application, so a window
  or a scope of the other variant gets half of each palette: what the palette merged on a window did.
- **An opt-in include.** It would keep an app's half-and-half look the default, for the cost above.
- **A list of the brushes that need a dark copy.** Fewer entries, but a token file's author would have to know which of its brushes
  follow a colour that dark changes, and an app can make any of them do so.
- **Copying at start, in code.** Entries are built when they're first asked for, and only the XAML compiler knows how to build one for another variant.
- **Resolving each brush from its reader, in the control themes** (`Color` keys and a converter). It would allocate a brush per part per
  control, and an app could no longer override a brush key.

## Testing

Tests that read colours need the theme installed, as in `ColorTokensTests`. The brushes follow their `Color`
through `{DynamicResource}`, which gets no value on a detached `new AvonicTheme()`.
