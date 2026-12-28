# The `dotnet new` templates

Status: done · [#287](https://github.com/wdcossey/Avonic/issues/287)

`Avonic.Templates` is the fifth package: `avonic-app` (the starter), `avonic-blank` (one page and the settings) and `avonic-page` (a page
and its view model, into an app). Nothing in it is a copy kept by hand: [`generate.cs`](generate.cs) writes it from
[`samples/Avonic.Starter`](../../samples/Avonic.Starter/README.md) when the packages are packed. The plan is in
[docs/infra/templates](../../docs/infra/templates/PLAN.md).

```sh
dotnet run tools/templates/generate.cs             # writes artifacts/templates, to look at what the package will hold
dotnet run tools/packaging/pack.cs                 # generates, packs the five packages, and runs both smoke runs
dotnet run tools/templates/smoke.cs                # the templates' smoke run alone, on the packages pack.cs left
dotnet run tools/templates/smoke.cs -- --android   # their Android heads, built (the android workload, $ANDROID_HOME)
```

To try the templates by hand, install the packed one into a hive of its own, not yours:
`dotnet new install artifacts/packages/Avonic.Templates.<version>.nupkg --debug:custom-hive <folder>`, then the same
`--debug:custom-hive` on each `dotnet new`. The app needs `artifacts/packages` as a feed.

## Using them

| Command | Options |
|---|---|
| `dotnet new avonic-app -n <name>` | `--android false`, `--roboto false`, `--app-id <id>`, `--no-restore` |
| `dotnet new avonic-blank -n <name>` | the same |
| `dotnet new avonic-page -n <name>` | none; run in the app's shared project, `<name>/<name>` |

- **`--android`** (true) adds the Android head. **`--roboto`** (true) gives the desktop head `Avonic.Fonts.Roboto` and `WithRoboto()`; the
  Android head never has them, as in the starter. **`--app-id`** is the Android `ApplicationId`, `com.example.<name>` if it's left out. It's
  used as it's given: .NET for Android replaces what an id can't have (`my-app.Foo` is built as `my_app.Foo`), and fails on a Java
  keyword.
- **The restore** after an app is made is of the desktop head and the shared project, not the Android head, which fails without the
  workload. `avonic-page` needs it: the engine reads a project's root namespace only once it's restored, and says so otherwise.
- **`avonic-page`** outside a project, in the app's top folder say, makes nothing, and says a project is needed. The view model
  derives from the app's `ObservableObject`, so in an app not made by these templates that class has to be there. `ProfilePage` is taken
  as `Profile`.

### The licence of what they make

An app or a page made from a template belongs to whoever made it, to license as they like, with no notice of Avonic's to keep (the
maintainer's decision, 2026-12-28). The made app's README says so. The `Avonic.Templates` package itself is Apache-2.0, as are the
starter and the rest of this repository, and the packages the app uses keep their own licences.

### Names

Whatever `-n` is given, the app builds. Each use of the name gets a form of it
([template.json](../../src/Avonic.Templates/common/.template.config/template.json), `forms`):

| Form | For | How | `my-app` | `3d Viewer` | `class` |
|---|---|---|---|---|---|
| Project | Projects, their folders, the assembly, `avares://`, the folder it saves in | Anything but letters, digits, `.`, `_` and `-` is `_` | `my-app` | `3d_Viewer` | `class` |
| Namespace | Code, `x:Class`, the Android style's name | The engine's safe namespace, and `_` before a C# keyword | `my_app` | `_3d_Viewer` | `_class` |
| Title | The window, the pages, Android's label | As given, without what XAML or C# would read (`"`, `&`, `<`, `{`) | `my-app` | `3d Viewer` | `class` |
| Android id | The default `ApplicationId` | Lower-case `a` to `z` and digits; `app` before a part that starts with a digit, is a Java keyword or is empty | `com.example.myapp` | `com.example.app3dviewer` | `com.example.appclass` |

Built and started by hand (2026-12-24), beside the smoke run's four: `class`, `Café Ünï`, `2048`, `a..b`, `My App`, `A&B "x"`, `new.App`, `App`,
`My.1App`, `日本`, `_x` and `trailing.`. A name that is a package the app installs, `Avonic` or `Avalonia`, fails the restore with NuGet's
`NU1108: Cycle detected`. A name that's also the name of a type the code uses can still fail in the compiler.

## How a template is made

[`src/Avonic.Templates`](../../src/Avonic.Templates) holds the package's project and what the starter doesn't have:

| Folder | What |
|---|---|
| `common/` | Both apps' `template.json`, solution and README (the app's owner's, not the starter's) |
| `blank/` | The blank app's `MainView` and `HomePage`, which replace the starter's |
| `page/` | `avonic-page`, whole |

The two app templates are the starter's three projects, whatever files they hold, with those files over them, after four steps:

1. **Conditions.** `//#if (x)` … `//#endif` in C# and `<!--#if (x) -->` … `<!--#endif -->` elsewhere, each on a line of its own, `!x` too. They're
   comments to a compiler, and the template engine's own syntax:

   | Condition | True in | Settled by |
   |---|---|---|
   | `app` | `avonic-app`: the tasks, which the blank app doesn't have | `generate.cs` |
   | `repo` | Neither: a comment about this repository | `generate.cs` |
   | `roboto`, `android` | As the options say | The engine, when an app is made |

2. **Edits.** `generate.cs`'s list `edits`: a text in a file, and what replaces it, for a sentence that's only true of a sample, and the
   back button the blank app's settings need. Each has to match exactly once.
3. **References.** A project of `src/` becomes its package, at the version being packed; a package with no version gets
   `Directory.Packages.props`'; and each project gets a `RootNamespace`.
4. **Names.** `Avonic.Starter`, `Avonic Starter` and the `ApplicationId` become placeholders by where they are, for the forms above.

Files only the tasks need are in its list `notInBlank`.

### When it stops

It never writes a template it isn't sure of. A change of the starter can stop it, in `pack.cs` and so in CI's `packages` job, with the
file, the line and what to do:

| It says | Because |
|---|---|
| an edit expects this text once, and it's there *n* times | The starter's text has changed: correct the edit, or drop it |
| the app would say `…`, which is the sample's or this repository's | A new mention of the starter or a folder here: reword it, or put it in `#if (repo)` |
| `avonic-blank`, which has no tasks, would say `…` | Put it in `#if (app)`, or its file in `notInBlank` |
| a condition is one of …, an `#endif` with no `#if`, this `#if` has no `#endif` | A marker mistyped |
| a file isn't there; a package has no version; a kind of file it doesn't know | The lists in `generate.cs`, or `Directory.Packages.props` |

What it can't see, a blank app that no longer compiles or a page whose binding lost its view model, the smoke run finds.

### Alternatives rejected

- **A second starter, for the blank app,** or the templates' content kept in the repository: two copies, which drift.
- **The starter as the template itself,** with `template.json` beside it: its `.csproj`s would need the packages' versions and the repository's
  project references at once, the blank app would carry the tasks' files in its package, and the sample would show every placeholder.
- **Lists of lines to cut, in the generator,** rather than conditions in the starter: the starter would have no comments of ours, but any edit near a
  cut would break it from another file, and whoever adds a setting for the tasks wouldn't see that it has to be marked.
- **Conditions of our own syntax:** the engine's are known to anyone who has written a template, and the same marker serves both steps.
- **`sourceName`,** the engine's own renaming: it replaces one text with one form of the name, and its forms of `Avonic.Starter` are all the same
  text, so a name with a hyphen gave a namespace with one.

## The smoke run

[`smoke.cs`](smoke.cs) installs the packed package into a hive in its own folder, never the user's, and makes, outside the repository, from
`artifacts/packages` and nuget.org:

| App | Name | Options | Page |
|---|---|---|---|
| `avonic-app` | `Smoke.Tabs` | defaults | `Profile` |
| `avonic-app` | `smoke-tabs` | `--android false --roboto false` | |
| `avonic-blank` | `3d Smoke` | `--app-id org.contoso.smoke3d` | `Profile` |
| `avonic-blank` | `smokeblank` | `--android false --roboto false` | |

It checks the projects made and the solution's list of them, the namespaces, the ids, the label and the Android style's name in each `values*/` folder, that Roboto and Android are where they should be and nowhere
else, that no placeholder, condition or mention of the starter is left, and that `avonic-page` outside a project makes nothing. It builds the
desktop heads with warnings as errors, and [`host/`](host/Program.cs) starts each through its own `BuildAvaloniaApp()`, headless, and goes through it: the
title, the home page, the tasks, the settings and About, dark, the folder it saves in, Roboto's files or none, the page added, and nothing
logged as a warning by Avalonia. `--frames <folder>` keeps the pictures.

With `--android` it makes the two templates with the head, one with a name no id can have and one with an id given, builds the heads, and looks for
the APK of that id. CI's `android` job runs it on the packages its `packages` job made. Those are of a pull request's head, so it runs
the head's `smoke.cs`, not the merge commit's. The apps aren't installed or started on Android.

`--android false` and `--roboto false`, together here, were made and built each alone by hand, for both apps (2026-12-24).

Every check above was seen to fail: 48 breakages, one at a time in a copy of the repository, each stopped by the check it's for: 19 stops of
`generate.cs`, 24 of the smoke run, 2 of its Android half, and 3 of `pack.cs` (a file not packed, not a `Template` package, a generator that stops).

Time added on CI (2026-12-24): 29 s to the `packages` job, of which 16 s is building the desktop heads and 6 s starting them; 157 s to the
`android` job, for its two APKs, and that job now waits for `packages`, about 3 minutes.

## Not covered

- The generated Android apps on a phone or an emulator. The starter's own head is the same code.
- Visual Studio's and Rider's "New project" windows: installed templates show there, but it hasn't been tried.
- The .NET SDK the templates need is 10 or later, for `net10.0` and the `.slnx` solution. The smoke run uses the one `global.json` names, 11; `avonic-blank` and
  `avonic-page` were made and built by hand with 10.0.404 (2026-12-24).
