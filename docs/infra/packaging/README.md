# Packaging

Status: packed and checked by `tools/packaging/pack.cs`; nothing is on nuget.org yet. The first push, 0.0.1-alpha, is by hand.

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

The icon is an A, its right leg's foot a dot, on a rounded purple tile. The human designed it (2026-12-04), and chose the letter at 1.5 times its drawn size, about half the tile's height, for 32 and 16 px. Its source is [`assets/icon/avonic.svg`](../../../assets/icon/avonic.svg). The PNG is that SVG drawn at 512 by 512 by
headless Chromium, transparent outside the tile: larger than nuget.org's suggested 128, which a high-density screen shows blurred,
and which nuget.org and Visual Studio scale down. Draw it again from the SVG if the SVG changes.

The two libraries' XML doc files give an app IntelliSense: Ionic's own docs on Ionic's members, and a comment on every other
public member, as a missing one fails the build. [`tools/xmldocs`](../../../tools/xmldocs/README.md) fills them.

`pack.cs` fails unless each library's package holds its XML doc file and its licences, and each of the three holds `avonic.png` and
names it as its icon.

## Versions

`VersionPrefix` and `VersionSuffix` in `Directory.Build.props`. The plan (the human's, 2026-12-01):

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
`origin`, asked of GitHub. It empties `artifacts/packages/` (ignored by git), packs the three projects in Release into it, and fails unless it finds exactly the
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

Only the owner pushes, with their own key; CI doesn't, for now (a release workflow is later: see below).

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

## The `Avonic` prefix

The first push of an ID makes its pusher the owner, so 0.0.1-alpha claims `Avonic`, `Avonic.Components` and `Avonic.Themes`
(all three free on 2026-12-01, and no package matched "Avonic"). The prefix, `Avonic.*` for any later package, is reserved
by asking nuget.org ([ID prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation)): a mail
to account@nuget.org with the owner's display name on nuget.org and the prefix. They judge whether it clearly identifies the
owner and isn't a common word; packages already under it aren't required, but they're evidence.

The human chose a **public** reservation (2026-12-01): the packages get the reserved-prefix mark, and anyone can still publish
under `Avonic.*`, such as a theme of their own. The page doesn't say whether a private reservation can be made public later.

## Not yet

- **Roboto as a package**: the theme asks for `Roboto, Helvetica Neue, sans-serif` and the packages don't ship it, as Ionic
  doesn't. The human decided (2026-12-01) to document it for now and ship it later: the package readme shows an app how to embed
  it, as the sample does (`Avonic.Sample.Roboto`). A headless variant of that snippet (`UseSkia` and `UseHeadless` for `UsePlatformDetect`) was checked in a throwaway app on Linux with no Roboto
  installed: the theme's family and the default family resolved to the embedded files at 400, 500 and 700. An optional
  font package, such as `Avonic.Fonts.Roboto` with a `WithRoboto()` extension, comes later.
- **A release workflow** that pushes from a tag, after the first versions by hand. The repository's CI rules
  ([`ci.yml`](../../../.github/workflows/ci.yml): `contents: read`, `actions/*` only) shape it: an API key in a protected
  environment, or nuget.org's trusted publishing, which needs `NuGet/login`, an action outside `actions/*`.
