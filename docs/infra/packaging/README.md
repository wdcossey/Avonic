# Packaging

Status: packed and checked by `tools/packaging/pack.cs`; nothing is on nuget.org yet. The first push, 0.0.1-alpha, is by hand;
every later one goes through the [release workflow](#releasing).

Three packages, one version for all three, from `Directory.Build.props`:

| Package | Contents | Depends on |
|---|---|---|
| `Avonic` | No code: the one most apps want | `Avonic.Components`, `Avonic.Themes` |
| `Avonic.Components` | The controls, their XML docs, and ionicons' artwork (embedded, its MIT notice at `licenses/ionicons/LICENSE`) | `Avalonia` |
| `Avonic.Themes` | The md theme, its XML docs, its resource keys, the dark palette and `Css/Typography.axaml` | `Avonic.Components`, `Avalonia` |

Each is `net8.0`, with a `.snupkg` of its symbols beside it. Source Link (in the .NET SDK) points the symbols at the commit on
GitHub, and a pack by `pack.cs` or a build on GitHub Actions is deterministic (`ContinuousIntegrationBuild`), its paths relative to
the repository. `Avonic.Components` and `Avonic.Themes` are `Apache-2.0 AND MIT`: both carry what Avonic ports from Ionic
Framework (its code's logic, its md values, and its docs as theirs, below), and Components ionicons' artwork too; Ionic's
notice ships in both at `licenses/ionic-framework/LICENSE`, ionicons' at `licenses/ionicons/LICENSE`. `Avonic` is `Apache-2.0`. Every
description says Avonic isn't affiliated with or endorsed by Ionic, Inc. Every package shows the same readme on
nuget.org: [`PACKAGE.md`](PACKAGE.md), which `Directory.Build.targets` packs as `README.md` into whatever is packable, and the
same icon, [`assets/icon/avonic.png`](../../../assets/icon/avonic.png) (512 by 512, `PackageIcon`), packed at the root. Only the
three projects under `src/` are packable: `Directory.Build.props` sets `IsPackable` false for the rest.

The icon is an A, its right leg's foot a dot, on a rounded purple tile. The maintainer designed it (2026-12-04), and chose the letter at 1.5 times its drawn size, about half the tile's height, for 32 and 16 px. Its source is [`assets/icon/avonic.svg`](../../../assets/icon/avonic.svg). The PNG is that SVG drawn at 512 by 512 by
headless Chromium, transparent outside the tile: larger than nuget.org's suggested 128, which a high-density screen shows blurred,
and which nuget.org and Visual Studio scale down. Draw it again from the SVG if the SVG changes.

The two libraries' XML doc files give an app IntelliSense: Ionic's own docs on Ionic's members, and a comment on every other
public member, as a missing one fails the build. [`tools/xmldocs`](../../../tools/xmldocs/README.md) fills them.

`pack.cs` fails unless each library's package holds its XML doc file and its licences, and each of the three holds `avonic.png` and
names it as its icon.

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

`pack.cs` is a C# file-based app, so it needs only the .NET 10 SDK that the packing needs anyway; on Linux and macOS
`./tools/packaging/pack.cs` runs it too. `--no-smoke` packs only, and `--keep` keeps the smoke run's folder.

It refuses a working tree with changes, untracked files included (a new file under `src/` would be compiled in), as the packages name the commit and Source Link sends a debugger to
it on GitHub (`--allow-dirty` packs anyway, for packages that won't be pushed), and warns when the commit isn't on a branch on
`origin`, asked of GitHub (`--release`, which the release workflow passes, makes that an error). It empties `artifacts/packages/` (ignored by git), packs the three projects in Release into it, and fails unless it finds exactly the
three `.nupkg` and three `.snupkg` of that version. Then the **smoke run**: it copies [`tools/packaging/smoke`](../../../tools/packaging/smoke)
to a temporary folder outside the repository, with `global.json` and a `nuget.config` that takes `Avonic*` only from
`artifacts/packages/` and the rest from nuget.org, and an empty package cache of its own, so neither the repository's props nor
a package of the same version from an earlier run can stand in. The app sets up the theme as `PACKAGE.md` says, shows its
example and an icon in a headless Skia window, and checks:

- the item's template is applied and it has a size (the theme loaded), and the toggle's is md's, with its `PART_Focus`, which
  Avonic.Components' functional template doesn't have (the theme's templates are in the package),
- `Avonic.Color.Primary` resolves (its keys are),
- the checked toggle draws in md's primary blue, which its grey unchecked track doesn't, and the `heart` icon draws something (the
  embedded, compressed ionicons are),
- `avares://Avonic.Themes/Tokens/Palettes/Dark.axaml` and `avares://Avonic.Themes/Css/Typography.axaml` load (what an app
  merges by URI is in the package).

The run restores Avalonia and Skia into its own cache, about 1.5 GB in the temporary folder, deleted after, on a Ctrl-C too; a
folder a killed run left is deleted by the next run once it's a day old. Where that folder is
a small RAM disk, point it at a disk: `TMPDIR=~/.cache/avonic-smoke dotnet run tools/packaging/pack.cs`.

Without `AvonicTheme` in the app and with an icon name that doesn't exist, six of the eight fail (checked 2026-12-01). CI runs
`pack.cs` on every pull request and every push to `main`, so a package that loses one of them fails the build. A pull request packs its head commit, not GitHub's merge commit, so the packages kept as the
job's artifact name a commit Source Link can reach.

## Pushing, by hand

The first version only, 0.0.1-alpha, which claims the three IDs: nuget.org's docs don't say whether trusted publishing (below)
can push the first version of an ID that doesn't exist yet. Only the owner pushes, with their own key.

1. On nuget.org, **API keys**: a key with *Push new packages and package versions*, the glob pattern `Avonic*`, and a short
   expiry.
2. `dotnet run tools/packaging/pack.cs`, and check it ends with `smoke: all checks passed`.
3. Push the three, dependencies first. Each `.snupkg` beside its `.nupkg` goes with it, to the symbol server:

   ```sh
   dotnet nuget push artifacts/packages/Avonic.Components.0.0.1-alpha.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
   dotnet nuget push artifacts/packages/Avonic.Themes.0.0.1-alpha.nupkg     --api-key <key> --source https://api.nuget.org/v3/index.json
   dotnet nuget push artifacts/packages/Avonic.0.0.1-alpha.nupkg            --api-key <key> --source https://api.nuget.org/v3/index.json
   ```

4. Tag the commit packed (`v0.0.1-alpha`), and add the version to the README's packages section.

nuget.org validates and indexes a push for some minutes before it can be installed.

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
2. The **pack** job, read-only, runs `pack.cs` at that version: the checks and the smoke run, as on every pull request. It fails if
   the tag `v<version>` exists, or if the version isn't ahead of every version on nuget.org by SemVer's order (`0.0.1-alpha.9` <
   `0.0.1-beta.8` < `0.0.1` < `0.0.2-alpha.10`): raise `VersionPrefix` after a release, and don't go back a channel. nuget.org
   lists a push only once it has indexed it, some minutes on, so a version pushed just before passes here and fails at the push.
   It keeps the packages as the run's artifact.
3. The **publish** job waits on the `nuget` environment, which only the owner approves and which takes only `main`; the run's
   summary names the version. Approved, it pushes the artifact's packages (not packed again), dependencies first, each
   `.snupkg` with its `.nupkg`, then tags the commit `v<version>`. nuget.org is the record of what's been pushed: a version it
   already serves is skipped if its contents are the package's (the signature nuget.org adds aside), and fails the job
   otherwise. So a run that stops part way is finished by **Re-run failed jobs**, which pushes the rest of the same packages
   (a package nuget.org took and hasn't listed yet, some minutes, refuses the push with a conflict: run it again later), and
   pushes the symbols of those already there again, in case they were what failed. **Re-run all jobs** packs again, so it
   finishes the run only if the packages come out the same, which the pack job checks before asking for approval; otherwise
   a new run is needed (for the `release` channel, after raising `VersionPrefix`). Only one run waits behind one waiting for
   approval; a third cancels it. Update the README's packages section if it names a version.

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

The first push of an ID makes its pusher the owner, so 0.0.1-alpha claims `Avonic`, `Avonic.Components` and `Avonic.Themes`
(all three free on 2026-12-01, and no package matched "Avonic"). The prefix, `Avonic.*` for any later package, is reserved
by asking nuget.org ([ID prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation)): a mail
to account@nuget.org with the owner's display name on nuget.org and the prefix. They judge whether it clearly identifies the
owner and isn't a common word; packages already under it aren't required, but they're evidence.

The maintainer chose a **public** reservation (2026-12-01): the packages get the reserved-prefix mark, and anyone can still publish
under `Avonic.*`, such as a theme of their own. The page doesn't say whether a private reservation can be made public later.

## Not yet

- **Roboto as a package**: the theme asks for `Roboto, Helvetica Neue, sans-serif` and the packages don't ship it, as Ionic
  doesn't. The maintainer decided (2026-12-01) to document it for now and ship it later: the package readme shows an app how to embed
  it, as the sample does (`Avonic.Sample.Roboto`). A headless variant of that snippet (`UseSkia` and `UseHeadless` for `UsePlatformDetect`) was checked in a throwaway app on Linux with no Roboto
  installed: the theme's family and the default family resolved to the embedded files at 400, 500 and 700. An optional
  font package, such as `Avonic.Fonts.Roboto` with a `WithRoboto()` extension, comes later.
