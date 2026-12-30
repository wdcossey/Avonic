# Packaging

Status: packed and checked by `tools/packaging/pack.cs`. The first version, 0.0.1-alpha, was pushed by hand on 2026-12-05, which
claimed the IDs of the four libraries; it has net8.0 only, and the next adds net9.0 to net11.0. Every later version goes through the
[release workflow](#releasing). The fifth package, `Avonic.Templates`, isn't on nuget.org yet: its first version is
[pushed by hand](#the-first-push-of-avonictemplates).

Five packages, one version for all five, from `Directory.Build.props`:

| Package | Contents | Depends on |
|---|---|---|
| `Avonic` | No code: the one most apps want | `Avonic.Components`, `Avonic.Themes` |
| `Avonic.Components` | The controls, their XML docs, and ionicons' artwork (embedded, its MIT notice at `licenses/ionicons/LICENSE`) | `Avalonia` |
| `Avonic.Themes` | The md theme, its XML docs, its resource keys, the dark palette and `Css/Typography.axaml` | `Avonic.Components`, `Avalonia` |
| `Avonic.Fonts.Roboto` | Opt-in: Roboto at 400, 500 and 700 (embedded, its OFL at `licenses/roboto/OFL.txt`), `WithRoboto()` and its XML docs ([below](#roboto)) | `Avalonia` |
| `Avonic.Templates` | The `dotnet new` templates `avonic-app`, `avonic-blank` and `avonic-page`, generated from the starter as it's packed ([tools/templates](../../../tools/templates/README.md)). No assembly, no symbols | Nothing: the apps they make install the others, at the same version |

Each library targets `net8.0`, `net9.0`, `net10.0` and `net11.0`, a lib folder for each (`AvonicLibraryTargetFrameworks` in
`Directory.Build.props`), with a `.snupkg` of its symbols beside it. net8.0 and net9.0 are out of support, and offered for a limited
time (the maintainer's decision, 2026-12-05). Avalonia 12.1 ships net8.0 and net10.0, so an app on net9.0 gets Avalonia's net8.0
build, and one on net11.0 its net10.0 build. The libraries turn off the SDK's warning about a framework out of support
(`CheckEolTargetFramework`, in `Directory.Build.targets`), which would be an error, as warnings are. A lib folder each makes the
packages about four times the size of one. Source Link (in the .NET SDK) points the symbols at the commit on
GitHub, and a pack by `pack.cs` or a build on GitHub Actions is deterministic (`ContinuousIntegrationBuild`), its paths relative to
the repository. `Avonic.Components` and `Avonic.Themes` are `Apache-2.0 AND MIT`: both carry what Avonic ports from Ionic
Framework (its code's logic, its md values, and its docs as theirs, below), and Components ionicons' artwork too; Ionic's
notice ships in both at `licenses/ionic-framework/LICENSE`, ionicons' at `licenses/ionicons/LICENSE`. `Avonic.Fonts.Roboto` is `Apache-2.0 AND OFL-1.1`, its fonts' notice at `licenses/roboto/OFL.txt`. `Avonic` is `Apache-2.0`, and so is
`Avonic.Templates`, but [what its templates make](../../../tools/templates/README.md#the-licence-of-what-they-make) is its maker's own. Every
description says Avonic isn't affiliated with or endorsed by Ionic, Inc. Every package shows the same readme on
nuget.org: [`PACKAGE.md`](PACKAGE.md), which `Directory.Build.targets` packs as `README.md` into whatever is packable, and the
same icon, [`assets/icon/avonic.png`](../../../assets/icon/avonic.png) (512 by 512, `PackageIcon`), packed at the root. Only the
five projects under `src/` are packable: `Directory.Build.props` sets `IsPackable` false for the rest.

The icon is an A, its right leg's foot a dot, on a rounded purple tile. The maintainer designed it (2026-12-04), and chose the letter at 1.5 times its drawn size, about half the tile's height, for 32 and 16 px. Its source is [`assets/icon/avonic.svg`](../../../assets/icon/avonic.svg). The PNG is that SVG drawn at 512 by 512 by
headless Chromium, transparent outside the tile: larger than nuget.org's suggested 128, which a high-density screen shows blurred,
and which nuget.org and Visual Studio scale down. Draw it again from the SVG if the SVG changes.

The libraries' XML doc files give an app IntelliSense: Ionic's own docs on Ionic's members, and a comment on every other
public member, as a missing one fails the build. [`tools/xmldocs`](../../../tools/xmldocs/README.md) fills them.

`pack.cs` fails unless each library's package has exactly those four lib folders, its assembly and XML doc file in each (the
umbrella `Avonic`'s assembly is empty, with no docs) and its licences; `Avonic.Templates` holds every file generated for it and says it's a
`Template` package; and each of the five holds `avonic.png` and names it as its icon.

## Versions

`VersionPrefix` and `VersionSuffix` in `Directory.Build.props`. The plan (the maintainer's, 2026-12-01):

| Version | What it is |
|---|---|
| `0.0.1-alpha` (then `-alpha.2`, …) | The first packages: every in-scope component done, the API free to change |
| `0.1.0-beta` | The known bugs fixed and the API settled enough to keep |
| `1.0.0-rc` (or similar) | A release candidate |

A version on nuget.org can be unlisted but never replaced, so each push is a new version.

## Packing

```sh
dotnet run tools/packaging/pack.cs                       # 0.0.1-alpha, as the props say
dotnet run tools/packaging/pack.cs -- --suffix alpha.2   # another suffix, without editing the props
dotnet run tools/packaging/pack.cs -- --stable           # no suffix: 0.0.1
```

`pack.cs` is a C# file-based app, so it needs only the .NET SDK that the packing needs anyway (.NET 11, as `global.json` says), and
the .NET 8, 9 and 10 runtimes for the smoke run; on Linux and macOS
`./tools/packaging/pack.cs` runs it too. `--no-smoke` packs only, and `--keep` keeps the smoke run's folder.

It refuses a working tree with changes, untracked files included (a new file under `src/` would be compiled in), as the packages name the commit and Source Link sends a debugger to
it on GitHub (`--allow-dirty` packs anyway, for packages that won't be pushed), and warns when the commit isn't on a branch on
`origin`, asked of GitHub (`--release`, which the release workflow passes, makes that an error). It empties `artifacts/packages/` (ignored by git), generates the templates, packs the five projects in Release into it, and fails unless it
finds exactly the five `.nupkg` and four `.snupkg` of that version. Then the **smoke run**: it copies [`tools/packaging/smoke`](../../../tools/packaging/smoke)
to a temporary folder outside the repository, with `global.json` and a `nuget.config` that takes `Avonic*` only from
`artifacts/packages/` and the rest from nuget.org, and an empty package cache of its own, so neither the repository's props nor
a package of the same version from an earlier run can stand in. It runs the app once for each framework the packages target, each
run headed by its framework, passing it as `SmokeFramework`, so each lib folder is installed in an app of its framework. The app
sets up the theme and Roboto as `PACKAGE.md` says, its XAML through [the one address](#the-xaml-namespace), shows its page, in an `AvonicApp`, and an icon in a headless Skia
window, and checks:

- each library is its build for the app's framework, as NuGet would give an app the nearest older lib folder if its own were
  missing, and that still runs,
- the view's `AvonicApp` has started for its window, and gives its text the md theme's 16,
- the item's template is applied and it has a size (the theme loaded), and the toggle's is md's, with its `PART_Focus`, which
  Avonic.Components' functional template doesn't have (the theme's templates are in the package),
- `Avonic.Color.Primary` resolves (its keys are),
- the checked toggle draws in md's primary blue, which its grey unchecked track doesn't, and the `heart` icon draws something (the
  embedded, compressed ionicons are),
- `avares://Avonic.Themes/Tokens/Palettes/Dark.axaml` and `avares://Avonic.Themes/Css/Typography.axaml` load (what an app
  merges by URI is in the package).
- with `WithRoboto()`, the theme's `Avonic.FontFamily` resolves at 400, 500 and 700 to the files `Avonic.Fonts.Roboto` embeds,
  byte for byte, and the item's label is drawn with the regular one (the fonts are in the package, and the mapping works),
- the reflection an app's types go through ([`ReflectionChecks.cs`](../../../tools/packaging/smoke/ReflectionChecks.cs)): a nav's
  root and a pushed page given as a `Type`, a tab's component given as one, `compareWith` as a property name on a select and a
  radio group, and an alert button's handler returning `false` in a `Task<bool>`, `ValueTask<bool>`, `Task<object?>` and
  `ValueTask<object?>` (the alert stays open), and a dictionary in a `Task` and a `ValueTask` of its own type (spread into the
  dismiss's data); a view model's `DateTime`, `DateOnly` and `TimeOnly?` bound to a datetime in XAML, both ways (`DatesView.axaml`); and a
  select's options from a view model's list, through compiled bindings only (`SelectView.axaml`).

Then it publishes the same app **trimmed**, `TrimMode=full`, self-contained for the machine's runtime, on net10.0, and runs it
with the same checks: see [Trimming and AOT](#trimming-and-aot) below. The app's warnings are errors, so a trim warning from the
packages fails the publish too.

Last, the **templates' smoke run**, [`tools/templates/smoke.cs`](../../../tools/templates/README.md#the-smoke-run): an app from each
template, with each option, made, built against these packages and started.

The run restores Avalonia and Skia into its own cache, about 1.5 GB in the temporary folder, deleted after, on a Ctrl-C too; a
folder a killed run left is deleted by the next run once it's a day old. Where that folder is
a small RAM disk, point it at a disk: `TMPDIR=~/.cache/avonic-smoke dotnet run tools/packaging/pack.cs`.

Without `AvonicTheme` in the app and with an icon name that doesn't exist, six of the eight checks it had then failed (checked 2026-12-01);
without `AvonicTheme` alone, 18 fail, and without the `AvonicApp`, its two (checked 2026-12-23); without `WithRoboto()`, the four Roboto checks fail
(checked 2026-12-05). With `Avonic.Components`' `lib/net9.0` and its net9.0 dependency group taken out of the package, the run on
net9.0 gets the net8.0 build, and only the check of its framework fails (checked 2026-12-05). CI runs
`pack.cs` on every pull request and every push to `main`, so a package that loses one of them fails the build. A pull request packs its head commit, not GitHub's merge commit, so the packages kept as the
job's artifact name a commit Source Link can reach. The tests run on net10.0 only: the net8.0, net9.0 and net11.0 builds are started
by this smoke run and nothing else, a known gap.

## The XAML namespace

`xmlns:av="https://github.com/wdcossey/Avonic"` is Avonic's one address in XAML (#459), from the release after 0.0.1-alpha, so that an
app's XAML survives a type moving to another .NET namespace. Each library's `XmlnsDefinitions.cs` says what's under it: `Avonic.Components`,
its `Controls`, `Behaviors` and `Animation`, and `Avonic.Themes`. The `using:` forms work beside it, in one file too, and the libraries'
own XAML keeps them. The sample, the starter and its templates, the smoke app and the docs an app copies from use the address, always as `av`.

- **It can't change, nor lose a namespace,** without breaking every app that uses it. It's case-sensitive.
- **`Gestures`, `Overlays` and `Avonic.Fonts` aren't under it,** as XAML has no use for them. Adding one later breaks nothing.
- **No two types under it can share a name, across the packages, internal ones too.** The XAML compiler takes the first it finds, with no
  warning. Tried with small assemblies on Avalonia 12.1.4: the app got the other type; with the two in different assemblies and an
  `x:Name`, it crashed as it started (`Expected control 'T' to be …`); and where the first found was internal, it crashed with a
  `MethodAccessException`, or didn't build with an `x:Name`. `XamlAddressTests` fails on such a pair, and holds the rest of this list. So a second theme
  package can't have an `AvonicTheme` of its own under this address.

## Trimming and AOT

The four libraries set `IsTrimmable` and `IsAotCompatible` (in `Directory.Build.targets`, for the projects that pack, #349), so an
app's trimmer trims Avonic as it trims its own code, in its default mode too (`partial`, as an Android Release build has it), and
the trim and AOT analyzers run on Avonic's code in every build, where their warnings are errors. What they report is fixed or
annotated:

| Where | What | How |
|---|---|---|
| `AvonicTheme` | The `Styles/` files, loaded by URI (`StyleInclude` made in code, from `XamlManifest.Paths`), and the files an app merges itself (`Tokens/Palettes/Dark.axaml`, `Css/Typography.axaml`), which Avalonia loads through the `CompiledAvaloniaXaml.!XamlLoader` class its XAML compiler adds to the assembly, found by name | A `DynamicDependency` on the method that makes an include keeps that class's `TryLoad`, and so every file it builds. Without it a trimmed app didn't start: `No precompiled XAML found for avares://Avonic.Themes/Controls/AvonicAccordion.axaml` (`TrimMode=full`, main at 3fa14c5, measured 2026-12-07, when every file was loaded by URI; now only the `Styles/` files and the app's own are). `TrimmingTests` checks the class and method it names exist, for an Avalonia upgrade. Each project's dictionaries are one, merged at build and built by a class of its own, `DiscoveredResources` (#350, [auto-discovery](../auto-discovery/README.md)), with no reflection: `AvonicComponentsStyles` loads nothing by URI |
| `OverlayHandler.Run` | What a button's handler returned, awaited | `Task<bool>`, `ValueTask<bool>`, `Task<object?>` and `ValueTask<object?>` are matched as they are, and a plain `ValueTask` by the task it wraps; another `Task<T>` or `ValueTask<T>` is read by reflection, `Task<T>.Result` and `ValueTask<T>.AsTask`, which `DynamicDependency`s keep. Where reflection fails all the same (NativeAOT can lack a value type's instantiation), it's logged, once per type, and read as nothing |
| `ViewController` (`ion-nav`), `AvonicTab` | A page or component given as a `Type`, made with `Activator.CreateInstance` | Suppressed, with the reason: the `Type` comes through an `object` (Ionic's `NavComponent`), which can't carry an annotation, so the trimmer can't see the constructor is needed. **An app that trims fully** keeps it, `[DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor, typeof(MyPage))]`, or gives the nav a `Func<Control>` (`() => new MyPage()`) or a control |
| `CompareWithUtils` (`ion-select`, `ion-radio-group`) | `compareWith` as a property name, read from an app's value by reflection | Suppressed, with the reason: the value is an `object`. **An app that trims fully** keeps the property, `[DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(MyValue))]`, or compares with a function. A type with no such public property is logged, once per type and name, trimmed or not, with the name that differs only in case if there is one (Ionic's examples write `'id'`); an `IDictionary`, an `IDictionary<string, object?>` (an `ExpandoObject`) or an `IReadOnlyDictionary<string, object?>` is read by key |
| `PropertiesByName` (`componentProps`, `interfaceOptions`) | A string converted by the property type's `TypeConverter` | Suppressed: a converter the trimmer lost converts nothing, and the value is dropped and logged, as one the property can't take is. A CLR property found by name was already suppressed and documented (ion-nav's README) |

In the smoke run's trimmed app, a type the app gives Avonic and uses no other way loses what Avonic reads by reflection: without
the app's own `DynamicDependency`s, the nav and the tab built no page from a `Type`, and `Id` was gone, so every option matched
(measured 2026-12-07); `[DynamicallyAccessedMembers(PublicProperties)]` on the compared type itself didn't keep `Id`. So
`ReflectionChecks` keeps them as an app has to, and its checks show Avonic's side works trimmed. The packages' readme
(`PACKAGE.md`) says the same to an app.

What the issue feared of `OverlayHandler` didn't happen trimmed: main's reflection alone read a `Task<bool>`'s `false` and a
`Task<Dictionary<…>>`'s data in the trimmed app (`TrimMode=full`, measured 2026-12-07), as the framework keeps `Task<T>.Result`
and `ValueTask<T>.AsTask` for its own use; so do the `DynamicDependency`s, which make the suppressions' reason hold whatever the
framework does. The matched forms need no reflection at all, which is what NativeAOT can't always give.

The trimmed smoke app is about 28 MB self-contained on linux-x64, Avonic.Components 1.1 MB and Avonic.Themes 0.7 MB of it. On
main at 3fa14c5 the trimmer had cut Avonic.Themes to 16 KB, every file gone, which is why it didn't start. **NativeAOT** isn't published by the smoke run: it needs `clang`
and zlib's headers on the machine, which the machine it was written on (CT 109) doesn't have, so it's not been tried. The AOT
analyzer reports nothing; the reflection fallbacks above are the parts NativeAOT could still refuse at run time (a `Task<T>` of a
value type no code instantiates).

## Pushing, by hand

The first version of an ID only: 0.0.1-alpha, which claimed the four libraries', and [`Avonic.Templates`'](#the-first-push-of-avonictemplates).
Only the owner pushes, with their own key. How the four went:

1. On nuget.org, **API keys**: a key with *Push new packages and package versions*, the glob pattern `Avonic*`, and a short
   expiry.
2. `dotnet run tools/packaging/pack.cs`, and check it ends with `smoke: all checks passed`.
3. Push the four, dependencies first. Each `.snupkg` beside its `.nupkg` goes with it, to the symbol server:

   ```sh
   dotnet nuget push artifacts/packages/Avonic.Components.0.0.1-alpha.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
   dotnet nuget push artifacts/packages/Avonic.Themes.0.0.1-alpha.nupkg     --api-key <key> --source https://api.nuget.org/v3/index.json
   dotnet nuget push artifacts/packages/Avonic.Fonts.Roboto.0.0.1-alpha.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
   dotnet nuget push artifacts/packages/Avonic.0.0.1-alpha.nupkg            --api-key <key> --source https://api.nuget.org/v3/index.json
   ```

4. Tag the commit packed (`v0.0.1-alpha`), and add the version to the README's packages section.

nuget.org validates and indexes a push for some minutes before it can be installed.

### The first push of `Avonic.Templates`

It comes with the first release after 0.0.1-alpha, not before: its apps reference the four libraries at its own version, so those have to be on
nuget.org first, and it can't be 0.0.1-alpha, whose libraries were packed from another commit. The release workflow does the four, sees that nuget.org has no
`Avonic.Templates`, leaves it out with a warning, and finishes. Then the owner:

1. Runs a release as [below](#releasing), and approves it. Its summary ends with "Avonic.Templates `<version>` is still to push, by hand".
2. Downloads the run's `packages` artifact, from the run's page, and unzips it. Not a pack of their own: the artifact is what was checked, and it names
   the commit the release tagged.
3. On nuget.org, **API keys**: a key with *Push new packages and package versions*, the glob pattern `Avonic.Templates`, and a short expiry.
4. Pushes it, once `Avonic` of that version is listed (some minutes after the run):

   ```sh
   dotnet nuget push Avonic.Templates.<version>.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
   ```

5. When it's listed, tries it: `dotnet new install Avonic.Templates@<version>`, `dotnet new avonic-app -n Try`, `dotnet run --project Try/Try.Desktop`,
   and `dotnet new uninstall Avonic.Templates`.
6. Deletes the key, and corrects the sentences that say it isn't there yet: in the README (Getting started and the packages table), `PACKAGE.md`
   (the same two), the starter's README, and at the top of this page.

From the next release on, the workflow pushes it with the others, last. That needs the trusted publishing policy to cover it: nuget.org's
[policy scopes](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing#select-scopes) can hold a glob pattern, so check that it's `Avonic*` and
not a list of the four. The same scopes can now allow new packages too (read 2026-12-24; the docs didn't say so in December's first push), so a policy that
does could push a new ID with no hand push; the workflow doesn't rely on it.

To try packages before a push, add `artifacts/packages/` to an app as a feed. Every pack of the same commit has the same
version, and NuGet's global cache keeps the first copy it saw, so pack a suffix of its own (`--suffix alpha.local.3`) or clear
the cache (`dotnet nuget locals global-packages --clear`) to see a later one.

## Releasing

Every version after the first goes through [`release.yml`](../../../.github/workflows/release.yml), which the owner starts and
approves (the maintainer's choices, 2026-12-04):

1. On GitHub, **Actions → Release → Run workflow**, on `main`, choosing the channel:

   | Channel | Version |
   |---|---|
   | `alpha`, `beta`, `rc` | `VersionPrefix`, the channel and the workflow's run number: `0.0.1-alpha.7` |
   | `release` | `VersionPrefix` alone: `0.0.1` |

   The run number is GitHub's count of this workflow's runs, which never goes back while the file keeps its name (renamed,
   it starts again at 1, below versions already out), so, for one prefix, a later run is always a later version
   (NuGet compares `alpha.10` after `alpha.9`), and the numbers carry on across channels (`alpha.6`, then `beta.7`). Moving to
   0.1.0 is an edit of `VersionPrefix`, and `-alpha` to `-beta` is only the choice here: the props' `VersionSuffix` is what a pack
   by hand uses.
2. The **pack** job, read-only, first checks that [CI passed on the commit](#ci-has-to-have-passed-on-the-commit), and stops if it
   didn't. Then it runs `pack.cs` at that version: the checks and the smoke run, as on every pull request. It fails if the tag
   `v<version>` exists, or if the version isn't ahead of every version on nuget.org by SemVer's order (`0.0.1-alpha.9` < `0.0.1-beta.8` < `0.0.1` < `0.0.2-alpha.10`): raise `VersionPrefix` after a release, and don't go back a channel. nuget.org
   lists a push only once it has indexed it, some minutes on, so a version pushed just before passes here and fails at the push.
   It keeps the packages as the run's artifact.
3. The **publish** job waits on the `nuget` environment, which only the owner approves and which takes only `main`; the run's
   summary names the version, and says that CI passed on the commit, with a link to its run. Approved, it pushes the
   artifact's packages (not packed again), dependencies first, each `.snupkg` with its `.nupkg`, then `Avonic.Templates`, unless nuget.org has
   [no version of it yet](#the-first-push-of-avonictemplates), then tags the commit `v<version>`. nuget.org is the record of what's been pushed: a version it
   already serves is skipped if its contents are the package's (the signature nuget.org adds aside), and fails the job
   otherwise. So a run that stops part way is finished by **Re-run failed jobs**, which pushes the rest of the same packages
   (a package nuget.org took and hasn't listed yet, some minutes, refuses the push with a conflict: run it again later), and
   pushes the symbols of those already there again, in case they were what failed. **Re-run all jobs** packs again, so it
   finishes the run only if the packages come out the same, which the pack job checks before asking for approval; otherwise
   a new run is needed (for the `release` channel, after raising `VersionPrefix`). Only one run waits behind one waiting for
   approval; a third cancels it. Update the README's packages section if it names a version.

### CI has to have passed on the commit

`pack.cs` runs no tests, so the pack job releases only a commit of `main` on which CI's three jobs, `build-test`, `packages` and
`android`, succeeded (#382). It stops, before packing, at anything else: CI still going, failed or cancelled, no run, a job skipped or
missing, or no answer from GitHub. The error says which, links CI's run, and says what to do: wait for CI or re-run it there, then
**Re-run all jobs** on the release's run, which keeps its commit; or fix `main` and start a new release.

- **Which run counts:** the one the push to `main` started. A pull request's run doesn't, even when it's on the same commit: GitHub
  shows it on the branch's head, but its `build-test` and `android` built GitHub's merge of the branch into `main`.
- **A re-run counts by its newest attempt**, so a failure that passes when run again is a pass, and a pass that fails when run again
  isn't.
- **Every push to `main` has a result:** `ci.yml` gives each commit there a concurrency group of its own, so runs go side by side and
  none is cancelled by the next merge. A push of several commits runs CI on the last of them only.
- **The names are written in both files:** a CI job renamed in `ci.yml` has to be renamed in `release.yml`, which otherwise stops
  every release.

The job has `actions: read` for this, which reads workflow runs, beside `contents: read`.

### Secrets and setup

It holds no secret: nuget.org's [trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) gives the
approved job a key that lasts an hour, for GitHub's OIDC token. The swap is a `curl` in the job, as the docs show it, rather than
`NuGet/login`, as the repository's workflows use `actions/*` only. Only the publish job has `id-token: write`, for that token, and
`contents: write`, for the tag.

**Setting it up**, once, by the owner, after the first push by hand:

1. On GitHub, **Settings → Environments → New environment** `nuget`: **Required reviewers**, the owner; **Deployment branches
   and tags**, selected branches, `main`. Before the policy below: a run before the environment exists would make it with no
   protection, and only the missing policy would stop that run.
2. On nuget.org, **Trusted Publishing**: a policy for the owner's account, GitHub Actions, repository owner `wdcossey`, repository
   `Avonic`, workflow file `release.yml`, environment `nuget`. Its first use binds it to the repository's IDs.
3. `NUGET_USER` in `release.yml` is the nuget.org account the policy belongs to.

## The `Avonic` prefix

The first push of an ID makes its pusher the owner, so 0.0.1-alpha claims `Avonic`, `Avonic.Components`, `Avonic.Themes` and
`Avonic.Fonts.Roboto` (the first three free on 2026-12-01, and no package matched "Avonic"). The prefix, `Avonic.*` for any later package, is reserved
by asking nuget.org ([ID prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation)): a mail
to account@nuget.org with the owner's display name on nuget.org and the prefix. They judge whether it clearly identifies the
owner and isn't a common word; packages already under it aren't required, but they're evidence.

The maintainer chose a **public** reservation (2026-12-01): the packages get the reserved-prefix mark, and anyone can still publish
under `Avonic.*`, such as a theme of their own. The page doesn't say whether a private reservation can be made public later.

## Roboto

The theme asks for `Roboto, Helvetica Neue, sans-serif`, as Ionic's md mode does, and doesn't ship Roboto, as Ionic doesn't.
`Avonic.Fonts.Roboto` ships it, opt-in (the maintainer's decision, 2026-12-05): Roboto 3.015 from googlefonts/roboto-3-classic,
static and unhinted, at 400, 500 and 700, the weights md uses, embedded in the assembly. The files are the ones in
[`tools/fonts/roboto/`](../../../tools/fonts/roboto/README.md), linked, so that folder stays the one copy, which the Chromium tools
load too. Roboto is under the SIL Open Font License 1.1, packed at `licenses/roboto/OFL.txt`.

`Avonic.Fonts.Roboto.WithRoboto()`, an `AppBuilder` extension, registers the files as a font collection (`fonts:Avonic.Roboto`),
maps the family name `Roboto` to it, so the theme finds them unchanged, and makes it the default family, as Ionic sets its font on
`<html>`. In Avalonia 12.1 a mapping is applied before the system's fonts are asked, so these files win over an installed Roboto.
It replaces any `FontManagerOptions` the app set before. The sample, the starter's desktop head and the tests call it.

The umbrella package `Avonic` doesn't reference it: Android has Roboto as its system font, and the three files are about 1.2 MB.
The package references neither `Avonic.Components` nor `Avonic.Themes`: it's only the font.
