# Avonic Starter

A small app to start from: three tabs (Home, Tasks and Settings), built from Avonic's controls with plain MVVM. Copy it, rename it,
and replace its pages with your own. The settings page shows how to theme an Avonic app: light, dark or the system's, and a primary
colour chosen from a list.

<table>
  <tr>
    <th>Home</th>
    <th>Tasks</th>
    <th>A task</th>
    <th>New task</th>
    <th>Settings</th>
  </tr>
  <tr>
    <td><img src="../../docs/preview/starter-home-light.png" width="160" alt="Home: a welcome card, a card with the tasks' progress, and where to start in the code" /></td>
    <td><img src="../../docs/preview/starter-tasks-light.png" width="160" alt="Tasks: a searchbar, a segment and a list of tasks with checkboxes and badges, and a fab" /></td>
    <td><img src="../../docs/preview/starter-task-light.png" width="160" alt="A task pushed from the list: its title and notes, a toggle, a select and its date" /></td>
    <td><img src="../../docs/preview/starter-new-light.png" width="160" alt="The new task form in a modal: an input with a counter, a textarea and a select" /></td>
    <td><img src="../../docs/preview/starter-settings-light.png" width="160" alt="Settings: the theme in a segment, eight colour swatches, toggles and more" /></td>
  </tr>
  <tr>
    <td><img src="../../docs/preview/starter-home-dark.png" width="160" alt="Home, dark" /></td>
    <td><img src="../../docs/preview/starter-colour-dark.png" width="160" alt="Tasks, dark, with purple as the primary colour" /></td>
    <td><img src="../../docs/preview/starter-task-dark.png" width="160" alt="A task, dark" /></td>
    <td><img src="../../docs/preview/starter-new-dark.png" width="160" alt="New task, dark" /></td>
    <td><img src="../../docs/preview/starter-settings-dark.png" width="160" alt="Settings, dark" /></td>
  </tr>
</table>

These are headless frames rendered by the tests (`PreviewCaptureTests.Starter_Screen`), at 390 × 844 and a scale of 2.

## Running it

```sh
dotnet run --project samples/Avonic.Starter.Desktop
```

The window is phone-sized and can be resized. The Android head, `samples/Avonic.Starter.Android`, needs the android workload
(`dotnet workload install android`), and builds an APK to install with `adb install`:

```sh
dotnet build samples/Avonic.Starter.Android -c Release
```

## What it shows

- **Home:** an `ion-card` welcome with clear `ion-button`s, a second card with an `ion-progress-bar` bound to the tasks, and a
  list of items under an `ion-list-header`.
- **Tasks:** the root of an `ion-nav`. An `ion-searchbar` and an `ion-segment` (All, Active, Done) in the header, both bound to
  the view model. An `ion-list` from an `ItemsSource`, each task an `ion-item-sliding` with an `ion-checkbox` and an `ion-badge`.
  Its panel is a `VirtualizingStackPanel`, so only the rows near the screen are made, and a list of hundreds opens as one of a dozen.
  What that costs: once a list longer than about two screens has been scrolled back up, Tab goes through the rows in the order the
  panel made them, not the list's. If your list stays short, leave the panel out.
  A tap on a task pushes its page; a swipe to the left deletes it, after an `ion-alert` if the setting asks for one, with an
  `ion-toast` whose Undo puts it back. Pull the list down for the `ion-refresher`. The `ion-fab` opens the new task form in an
  `ion-modal`.
- **A task:** pushed as its view model, which the nav turns into a `TaskPage` by a data template, with an `ion-back-button`. An
  `ion-input`, an `ion-textarea` that grows, an `ion-toggle` and an `ion-select` as an action sheet, all bound both ways, so an
  edit shows in the list at once.
- **New task:** an `ion-input` with a counter and an error text, which shows when you save with no title; an `ion-textarea`; an
  `ion-select` in a popover.
- **Settings:** the theme in an `ion-segment`, the primary colour as round `ion-button`s each in a colour of its own, `ion-toggle`s
  for animations, the ripple and the delete's alert, and items that open About, start the tasks again or reset the settings.
- `ion-app` around it all, and `ion-tabs` with a badge on a tab button. Android's back button pops a page, closes an overlay, and
  otherwise leaves the app (`AvonicConfig.HandleUnclaimedBack = false`).

## How it's put together

```
Avonic.Starter/            the app, shared by its heads
  App.axaml(.cs)           the themes, and the view models made once for every window or activity
  Styles.axaml             the app's own styles: restyle Avonic's controls here
  MainWindow.axaml         the desktop's window
  Models/                  AppSettings and TodoItem, as they're saved
  Services/                JsonStore (saving), ThemeService (theme and colour), ThemeColors (the app's
                           colour keys), AccentPalette (the primary colours)
  ViewModels/              one per page, and a small ObservableObject and RelayCommand
  Views/                   MainView (the tabs) and one page per screen; TaskActions, the overlays made in code
Avonic.Starter.Desktop/    Program.cs, with WithRoboto(): md's font, from Avonic.Fonts.Roboto
Avonic.Starter.Android/    MainActivity and the Application class; the font is Android's own Roboto
```

- **Pages** are an `AvonicHeader` and an `AvonicContent` in a `Grid`, as an Ionic page is a header and a content. A tab that pushes
  pages holds an `AvonicNav`, whose `Root` is the first page.
- **Edge to edge.** `MainView.axaml` sets `TopLevel.AutoSafeAreaPadding="False"`. Avalonia would otherwise pad the whole view by a
  phone's status and navigation bars, and the bands behind them would show the window's background, a different grey in dark. With
  it off, the toolbar and the tab bar fill the bands, as in an Ionic app, and `AvonicApp` fills the `Avonic.SafeArea*` keys, by which
  toolbars, items, the fab and the overlays keep clear ([ion-app](../../docs/components/ion-app/README.md#the-safe-area)). A card
  doesn't, so the pages with cards leave the two sides free themselves. Android 15 and later draw every app edge to edge; on an
  earlier one the system still keeps the app between its bars, unless you also set `InsetsManager.DisplayEdgeToEdgePreference`. On the
  desktop there are no bars and nothing changes.
- **Android's three navigation buttons,** for those who don't use gestures. `Resources/values-v35/styles.xml` in the Android head is
  the activity's theme once more, for Android 15 and later, with a transparent `android:navigationBarColor`. The tab bar then shows
  behind the buttons, and they're light or dark with the app's theme. Without it, Android takes the bar's colour from the window's
  background, which Avalonia makes white, so a dark app has a light grey bar with dark buttons. Android 15 still draws a faint tint
  over the bar, which would show more on a coloured tab bar; `InsetsManager.SystemBarColor = Colors.Transparent`, set on Android 15
  alone, takes it off. Its launcher can also colour the buttons by the system's theme, in any app, so they're hard to see while the
  app's theme isn't the system's.
- **View models** are plain `INotifyPropertyChanged`, with compiled bindings. Avonic's controls take two-way bindings by default
  where the user changes a value (`Checked`, `Value`). For a bigger app, use CommunityToolkit.Mvvm or ReactiveUI.
- **Overlays** (the modal, the alerts, the toasts) are made in code and presented, as Ionic's controllers make them, and their
  results are awaited: `await modal.OnDidDismiss()`.
- **Saving:** `JsonStore` writes `settings.json` and `tasks.json` to `Avonic.Starter` under the local application data folder: on
  Windows `%LOCALAPPDATA%`, on Linux `~/.local/share`, on macOS `~/Library/Application Support`, and on Android the app's private
  files. The serialiser is generated at build, so trimming on Android keeps it. A setting is saved as it changes. The tasks are
  saved half a second after the last change (`TasksViewModel.SaveDelay`), so typing a title writes the file once, not once a key:
  from copies of the tasks, taken on the UI thread, written on another thread, one save after the other so the newest is written
  last, and through a temporary file moved over the old one, so a crash mid-write leaves it whole. What's waiting is saved at once
  (`TasksViewModel.SaveNow`) when the app goes to the background (on Android, as its activity stops: the system may then end the
  process without telling it) or closes, and waited for; `App.axaml.cs` asks for it, through Avalonia's `IActivatableLifetime` and
  the desktop's `Exit`.

## Theming

`Services/ThemeService.cs` puts the settings on the application:

- **Light, dark or system.** The theme sets Avalonia's `RequestedThemeVariant`, `Default` for the system's. Whenever the actual
  variant is dark, Ionic's dark palette, `avares://Avonic.Themes/Tokens/Palettes/Dark.axaml`, is on in the application's
  resources ([colour system](../../docs/infra/color-system/README.md#dark-palette)). So the app turns dark with the system while it
  runs, too.
- **The primary colour.** `Services/AccentPalette.cs` sets `Avonic.Color.Primary`, `PrimaryContrast`, `PrimaryShade` and
  `PrimaryTint`, which win over the dark palette's own. They're worked out as Ionic's color generator works them
  out: the shade is 12% towards black, the tint 10% towards white, the contrast black or white, whichever reads better (the tests
  check this against Ionic's own palettes). Each colour has a base for light and a lighter one for dark, as Ionic's primary has.
  Every control that is primary by default follows: the selected tab, the segment, the checkboxes, toggles, badges and the fab.
- **One change for a switch.** Each change of the application's resources goes through the whole UI, and a dictionary makes one
  for every key set and every dictionary merged or taken out. So the palette and the primary colour are in one resource provider,
  `Services/ThemeColors.cs`, merged once when the app starts, which tells the app once a switch, and not at all for the settings
  that have nothing to do with colour.
- **A fixed brand colour** needs none of this. Set the key in `App.axaml`:

  ```xml
  <Application.Resources>
      <Color x:Key="Avonic.Color.Primary">#7C3AED</Color>
  </Application.Resources>
  ```

- **Animations and the ripple** are Avonic's global config, `AvonicConfig.Animated` and `AvonicConfig.RippleEffect`.

## Making it your own

`dotnet new avonic-app` does all of this but the last step, once the package `Avonic.Templates` is on nuget.org, from the next release on
([the templates](../../tools/templates/README.md), which are made from this folder). By hand:

1. Copy `Avonic.Starter`, `Avonic.Starter.Desktop` and `Avonic.Starter.Android` out of the repository, and rename the projects
   and the `Avonic.Starter` namespace.
   Delete the comments `#if (…)` and `#endif`: they tell the templates what to leave out, and do nothing here.
   The projects set `Nullable` and `ImplicitUsings` themselves, as the repository's `Directory.Build.props` does, so a copy
   builds the same outside it.
2. Replace the project references to `src/Avonic/Avonic.csproj` and `src/Avonic.Fonts.Roboto/Avonic.Fonts.Roboto.csproj` with the
   packages:

   ```xml
   <!-- In Avonic.Starter -->
   <PackageReference Include="Avonic" Version="0.0.1-alpha" />
   <!-- In Avonic.Starter.Desktop -->
   <PackageReference Include="Avonic.Fonts.Roboto" Version="0.0.1-alpha" />
   ```

   0.0.1-alpha doesn't have the XAML namespace the views use. Until the next release is on nuget.org, write `using:Avonic.Themes` in
   place of `https://github.com/wdcossey/Avonic` in `App.axaml`, and `using:Avonic.Components.Controls` in the other `.axaml` files.

   `Avonic.Fonts.Roboto` is Roboto, md's font, for the desktop head alone, which maps it with `WithRoboto()` ([PACKAGE.md](../../docs/infra/packaging/PACKAGE.md#roboto)).
   Leave it out, and the `WithRoboto()` call, to use the system's font. The Android head has neither, as Roboto is Android's system
   font: with it, the APK is 1.3 MB larger. Add both there too for the same Roboto on a phone whose maker has replaced it.

   The starter's other packages, `Avalonia`, `Avalonia.Themes.Simple`, `Avalonia.Desktop` and `Avalonia.Android`, come from the
   repository's `Directory.Packages.props`: give them a version (12.1.4) or a props file of your own.
3. Update the `avares://Avonic.Starter/` paths in `App.axaml` and `Services/ThemeColors.cs` to your assembly's name, and `JsonStore.AppFolderName`, the folder the settings and tasks are saved in.
4. In the Android head, give it your own `ApplicationId` and `ApplicationTitle`, the activity's `Label`, `android:label` in
   `Properties/AndroidManifest.xml`, and the style's name in `Resources/values/styles.xml` and `Resources/values-v35/styles.xml`
   (and in the activity's `Theme`).
5. Replace the tasks with what your app does: a model, a view model, and a page in `Views/`.

## Tests

For tests of your own app, [Testing your app](../../docs/testing-your-app.md) has a project to copy. The starter's own are the repository's:
`tests/Avonic.Components.Tests/Starter/` checks the colours against Ionic's palettes, the theme service (and that a switch changes the resources once), saving and reading back,
when the tasks are saved (once after typing, not once a key; at once when asked; never two saves at once), the task list's filter, search, delete and Undo, the list with 500 tasks (which rows are made, and that they still work once scrolled to), the pages edge to edge between a phone's bars, and the pages as a user meets them: a task pushed and edited, a tap on its
checkbox, the fab's form, a delete's alert and toast, a swatch and the theme's segment.
