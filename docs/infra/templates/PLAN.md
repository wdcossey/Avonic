# Templates: plan

[#287](https://github.com/wdcossey/Avonic/issues/287). A fifth package, `Avonic.Templates`, so that an app starts with `dotnet new`
rather than with a copy of `samples/Avonic.Starter` and its README's "Making it your own". Written before the code; what was built,
and how to change it, is in [tools/templates](../../../tools/templates/README.md).

![Five screens: avonic-app's home and tasks, avonic-blank's home and dark settings, and a page made by avonic-page](frames/made-apps.png)

What the templates make, drawn headless by the smoke run (`--frames`).

## Decided already

On the issue, by the maintainer (2026-12-02):

- Two app templates, `avonic-app` (the starter) and `avonic-blank` (one page, `AvonicApp`, the theme service and the settings, no
  tasks), and an item template, `avonic-page`.
- Roboto by package, left out with `--roboto false`. Plain MVVM, no `--mvvm`.
- Generated from `samples/Avonic.Starter` when packing, by a C# file-based app, `tools/templates/generate.cs`.

## What each template gives

| Template | What it makes |
|---|---|
| `avonic-app -n <name>` | `<name>/`: the shared project, the desktop head, the Android head, a `.slnx` and a README for the app's owner. The starter's three tabs |
| `avonic-blank -n <name>` | The same projects with one page in an `AvonicNav`, whose toolbar opens the settings (theme, colour, animations, ripple, About) |
| `avonic-page -n <name>` | `Views/<name>Page.axaml(.cs)` and `ViewModels/<name>ViewModel.cs` in the project it's run in, in that project's root namespace, with the `x:DataType` |

| Option of the two apps | Default | What it does |
|---|---|---|
| `--android` | `true` | `false` leaves out the Android head, its line in the solution and its part of the README |
| `--roboto` | `true` | `false` leaves out `Avonic.Fonts.Roboto`, `WithRoboto()` and Roboto's credit in About |
| `--app-id` | `com.example.<name>` | The Android `ApplicationId` |
| `--no-restore` | `false` | Skips the restore after the app is made. Added while building: the engine gives `avonic-page` the namespace of a restored project only, so an app is restored when it's made |

The issue's `--sample-content` isn't there: an app with no sample content is `avonic-blank`.

## One source

The starter is the only copy of its code, and stays an ordinary sample that builds in the repository. `generate.cs` reads its three
projects and writes `artifacts/templates/`, which `src/Avonic.Templates` packs. It does four things to them:

1. **Conditions,** in the template engine's own comment syntax, which a compiler reads as comments: `//#if (app)` … `//#endif` in C#
   and `<!--#if (app) -->` … `<!--#endif -->` in XAML, XML and project files. `app` (what only `avonic-app` has) and `repo` (what
   only this repository has) are settled by the generator; `roboto` and `android` are left for the engine, which settles them when
   the app is made.
2. **Names,** by where they are: a namespace, an assembly in `avares://`, a string, a project, a title and an Android id need
   different forms of the name the user gave, so each gets a placeholder of its own.
3. **References:** a `ProjectReference` into `src/` becomes a `PackageReference` at the version packed, and a package with no version
   gets `Directory.Packages.props`'.
4. **Edits,** the few sentences that are only true of a sample ("Copy it, rename it…"): each names its file and text, and has to match
   exactly once.

What the blank app has instead of the starter's (`MainView`, `HomePage`) is hand-written in `src/Avonic.Templates/blank/`, as is the
page template and what a sample has no use for (the solution, the app's README).

**It fails rather than guess.** An edit that doesn't match once, an unknown or unclosed condition, a file on the list of what the blank
app leaves out that isn't there, a package with no version, and anything left that names the starter or this repository's folders
(or, in the blank app, the tasks) stops it, naming the file and line. So a change of the starter that a template can't follow fails the
`packages` job of the pull request that makes it.

## Names

`dotnet new -n` takes anything. The forms:

| Form | For | `my-app` | `3d Viewer` | `Acme.Tasks` | `class` |
|---|---|---|---|---|---|
| Project | Projects, folders, assemblies, `avares://`, the saved files' folder | `my-app` | `3d_Viewer` | `Acme.Tasks` | `class` |
| Namespace | Code, `x:Class`, the Android style | `my_app` | `_3d_Viewer` | `Acme.Tasks` | `_class` |
| Title | The window, the Android label, the pages | `my-app` | `3d Viewer` | `Acme.Tasks` | `class` |
| Android id | `ApplicationId` | `com.example.myapp` | `com.example.app3dviewer` | `com.example.acme.tasks` | `com.example.appclass` |

## Checks

`tools/templates/smoke.cs`, run by `pack.cs` after its own smoke run, so on every pull request and in a release: installs the packed
`Avonic.Templates` into a template hive of its own, outside the repository, and with a `nuget.config` that takes `Avonic*` from the packed folder:

1. Makes four apps: both templates, each with every option at its default and at its other value, with names that cover a dot, a
   hyphen, a space, a leading digit and a lower-case first letter; adds an `avonic-page` to one of each.
2. Reads what was made: the projects and the solution's list, the names, the ids, no placeholder left, no mention of the starter.
3. Builds the desktop heads, warnings as errors.
4. Starts each in a headless window through its own `Program.BuildAvaloniaApp()`: the title, the tabs or the page, the settings and
   About, dark, where it saves, Roboto's files or none, the added page, and no binding error logged.

With `--android` it builds the Android heads instead: CI's `android` job, with the packages the `packages` job made.

Each check is shown to fail by breaking what it's for, and the time added to CI is measured.

## Release

`release.yml` takes the fifth package with the other four, and pushes it last. The first version of an ID is pushed by the owner by hand, so
while nuget.org has no `Avonic.Templates` the publish job leaves it out, says so in the run's summary with the command to push it
from the run's artifact, and finishes. From the next release on it's pushed with the rest.

## Not in it

A side-menu template (decided), iOS and macOS heads (Avonic has none), the generated Android head on a phone or an emulator, and
Visual Studio's and Rider's "New project" windows, which show installed templates but weren't tried.
