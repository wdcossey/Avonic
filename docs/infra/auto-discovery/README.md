# Auto-discovery

Status: done · [#1](https://github.com/wdcossey/Avonic/issues/1)

A control adds its own files and is picked up automatically, so parallel PRs don't conflict on
registrations. The table in `CLAUDE.md` is handled separately, by a
[roll-up](../../PROCESS.md#rolling-up-the-tables).

## How a control uses it

| Add this file | Picked up by | Mechanism |
|---|---|---|
| `src/Avonic.Components/Controls/<Name>/<Name>.axaml` | `AvonicComponentsStyles` | `Controls/**/*.axaml` glob |
| `src/Avonic.Themes/Tokens/<Name>.axaml` | `AvonicTheme` | `Tokens/**/*.axaml` glob, except `Tokens/Palettes/` |
| `src/Avonic.Themes/Tokens/Palettes/<Variant>.axaml` | `AvonicTheme`, as that theme variant | `Tokens/Palettes/*.axaml` glob, `AvonicPaletteXaml` |
| `src/Avonic.Themes/Controls/<Name>.axaml` | `AvonicTheme` | `Controls/**/*.axaml` glob |
| `src/Avonic.Themes/Styles/<Name>.axaml` | `AvonicTheme` | `Styles/**/*.axaml` glob |
| `samples/Avonic.Sample/Pages/<Name>Page.axaml` | The sample's index | `[SamplePage]` on the page class |

A page gets the height of the window and no more, as a page in an app does, so a tall page needs its own `ScrollViewer`. A test
checks this. Mark each sample page with its Ionic tag, using the control's issue number as `Order`:

```csharp
[SamplePage("ion-chip", Order = 19)]
public partial class ChipPage : UserControl
```

The index sorts by `Order`, then by title. A page with no `Order` sorts last. The ripple page uses
`Order = 1` because it predates the issues and has no number of its own.

## Rules

- **Root element.** Every discovered `.axaml` must have a `ResourceDictionary` root, itself and not a class
  of its own (no `x:Class`), except under `Styles/`, where it must be `Styles`. Another root outside
  `Styles/` fails the build ("MergeResourceInclude can only include another ResourceDictionary"); under
  `Styles/` it throws when the file loads, and `DiscoveryTests` fails.
- **`Styles/` is for `::slotted` rules.** A `ControlTheme`'s styles only reach the control and its template,
  so they can't style slotted content. See [ion-item](../../components/ion-item/README.md#slotted-styles).
- **Page classes.** A sample page's class name ends in `Page`, and it needs a public parameterless
  constructor. `DiscoveryTests` shows every page in a window under the theme, and fails if `[SamplePage]`
  or the constructor is missing or the page throws. A page with any other class name that also lacks
  `[SamplePage]` isn't caught.
- **Themes overrides the stubs.** `AvonicTheme` looks in its own dictionary before
  `AvonicComponentsStyles`, so a Themes `ControlTheme` with the same key replaces the stub.
- **One dictionary per project.** Each project's discovered dictionaries are merged into one at build
  (below), so a lookup asks one dictionary per project, not one per file (#350). An entry is still built
  on first use. `ThemeResourcesTests` fails if a lookup can reach a dictionary per file again.
- **Merge order.** `Styles/` files are included in ordinal order, as a later rule of the same specificity
  wins. The dictionaries' order doesn't matter: keys are unique.
- **A `{StaticResource}` names only a key of its own file.** It looks in the dictionary it was built in
  first, which is now the project's one dictionary, so a key of another file would be found there before
  an app's own value for it. For another file's key, use `{DynamicResource}`, which looks from the control
  and finds the app's first, in the control's theme variant. `DiscoveryTests` fails otherwise. For a part's
  alias to another file's brush, use `b:ResourceAlias.Keys`: a brush of the part's own following the Color key
  keeps the control alive after it left (#258).
- **Keys are unique within a project**, per theme variant: two files with the same key make the project's
  one dictionary throw when it's built, naming the key, so every test that installs the theme fails, and
  `DiscoveryTests` names the key too.
- **`Styles/` files have no resources.** Avalonia asks every rule under a `Styles` for a key, so the theme
  keeps them behind `SlottedStyles`, which a lookup doesn't walk (#350). `ThemeResourcesTests` fails if one
  gets a resource.
- **Every resource must build.** Entries are built on first lookup, so `DiscoveryTests` looks up every
  discovered key with the theme installed. A mistyped `{StaticResource}` token fails there rather than
  when the control is first themed.
- **Test Themes templates with the theme installed.** A template resolves tokens from
  `Application.Styles`, and `TestApp` loads only the stubs. Add the theme to `Application.Current.Styles`
  and remove it afterwards. On a detached `new AvonicTheme()`, looking up a template that uses
  `{StaticResource}` throws, and one using `{DynamicResource}` silently gets no value. Both work once
  installed.

## How it works

`Directory.Build.targets` runs before each compile. It turns the `AvonicDiscoveredXaml` globs in the
project file into two things in `obj/<Configuration>/<framework>/`, each rewritten only when the list changes, so builds stay
incremental:

- `XamlManifest.g.cs`, an internal `XamlManifest.Paths` array. `AvonicTheme` includes the `Styles/` files
  from it, and the tests load each file from it.
- `DiscoveredResources.g.axaml` and `DiscoveredResources.g.cs`: one `ResourceDictionary` with a
  `MergeResourceInclude` for each discovered file outside `Styles/`, which `DiscoveredResources.Build()`
  returns, with no reflection. Avalonia's XAML compiler copies each file's entries into that dictionary, so
  it's one dictionary when the app runs. `AvonicComponentsStyles` and `AvonicTheme` each merge their
  project's one into their `Resources`. Each file is still compiled on its own as well, so it can be loaded
  by URI.

  With an `AvonicPaletteXaml` item, the `Tokens/` files are in its `ThemeDictionaries` instead: once as `Default`, and once for each palette, under the palette's own
  values, with the file's name as the variant's. `Controls/` stays outside them
  ([why](../color-system/README.md#how-it-follows-the-variant)).

The file's root is a `Styles` (`x:Class="…DiscoveredResources"`), with the dictionary as its `Resources`,
because the compiler merges only into a dictionary whose type is `ResourceDictionary` itself, never a class
of its own: with the dictionary as the root, every file stayed a separate merged dictionary.

`AssetLoader.GetAssets` can't do this job, because compiled `.axaml` isn't in the asset index. The
evidence is in [PLAN.md](PLAN.md).

## If something goes wrong

- **A control renders nothing.** Check that the file matches a glob above, then look at
  `obj/<Configuration>/<framework>/XamlManifest.g.cs` and `DiscoveredResources.g.axaml` in that project (a library has them for
  each framework it targets).
- **`An item with the same key has already been added`** when the theme is built: two files of a project
  have that key. `DiscoveryTests` names it.
- **A page isn't on the index.** It's missing `[SamplePage]`, which
  `Sample_Every_Page_Is_Marked_For_Discovery` also catches for classes named `*Page`.
