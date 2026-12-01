#!/usr/bin/env node
// Packs Avonic, Avonic.Components and Avonic.Themes into artifacts/packages, then installs them into a fresh app outside the
// repository and runs it (tools/packaging/smoke), so that what goes to nuget.org is what was checked.
// See docs/infra/packaging/README.md.
//
//   node tools/packaging/pack.js                     pack the version Directory.Build.props sets, then the smoke run
//   node tools/packaging/pack.js --suffix alpha.2    another prerelease suffix
//   node tools/packaging/pack.js --stable            no suffix: a stable version
//   node tools/packaging/pack.js --no-smoke          pack only
//   node tools/packaging/pack.js --keep              keep the smoke run's temporary folder, and say where it is
//   node tools/packaging/pack.js --allow-dirty       pack a working tree with changes (never for a push: see below)
//
// The smoke run's package cache is about 1.5 GB in os.tmpdir(); TMPDIR moves it.

'use strict';

const { spawnSync } = require('node:child_process');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');

const repo = path.resolve(__dirname, '..', '..');
const out = path.join(repo, 'artifacts', 'packages');
const ids = ['Avonic', 'Avonic.Components', 'Avonic.Themes'];

const args = process.argv.slice(2);
const flag = name => args.includes(name);
const suffixAt = args.indexOf('--suffix');
let suffix;
if (suffixAt >= 0) {
    suffix = args[suffixAt + 1];
    if (!suffix || suffix.startsWith('--')) {
        console.error('--suffix needs a value, such as alpha.2; --stable packs a version with none.');
        process.exit(2);
    }
}
if (flag('--stable')) {
    if (suffix !== undefined) { console.error('--suffix and --stable together: which one?'); process.exit(2); }
    suffix = '';
}

function run(command, commandArgs, options = {}) {
    console.log(`> ${command} ${commandArgs.join(' ')}`);
    const result = spawnSync(command, commandArgs, { stdio: 'inherit', ...options });
    if (result.error) throw result.error;
    if (result.status !== 0) {
        console.error(`${command} exited with ${result.status}`);
        process.exit(result.status ?? 1);
    }
}

function propsValue(file, name) {
    const match = fs.readFileSync(path.join(repo, file), 'utf8').match(new RegExp(`<${name}>([^<]*)</${name}>`));
    if (!match) throw new Error(`${name} isn't in ${file}`);
    return match[1].trim();
}

const prefix = propsValue('Directory.Build.props', 'VersionPrefix');
const finalSuffix = suffix ?? propsValue('Directory.Build.props', 'VersionSuffix');
const version = finalSuffix === '' ? prefix : `${prefix}-${finalSuffix}`;

// The packages name the commit (the nuspec's repository element) and Source Link sends a debugger to it on GitHub, so what's
// packed has to be that commit, as it is there: no changes in the working tree, and the commit pushed. A nuget.org version
// can't be replaced, so a mismatch would stay.
const git = gitArgs => spawnSync('git', gitArgs, { cwd: repo, encoding: 'utf8' });
const dirty = git(['status', '--porcelain', '--untracked-files=no']).stdout.trim();
if (dirty && !flag('--allow-dirty')) {
    console.error(`The working tree has changes, so the packages wouldn't match the commit they name:\n${dirty}\n` +
        'Commit them, or --allow-dirty for packages that will not be pushed.');
    process.exit(1);
}
if (!git(['branch', '--remotes', '--contains', 'HEAD']).stdout.trim())
    console.warn('Warning: HEAD isn\'t on any remote branch yet. Push it before pushing these packages, or their source links won\'t resolve.');
const avalonia = propsValue('Directory.Packages.props', 'AvaloniaVersion');

// A clean folder, so that nothing from an earlier version can be pushed by mistake.
fs.rmSync(out, { recursive: true, force: true });
fs.mkdirSync(out, { recursive: true });

// Each library on its own, so that the tests and the sample, which the solution would build too, aren't.
for (const id of ids) {
    // ContinuousIntegrationBuild: deterministic, with the paths in the symbols relative to the repository, here as on CI.
    const packArgs = ['pack', path.join(repo, 'src', id, `${id}.csproj`), '--configuration', 'Release', '--output', out,
        '-p:ContinuousIntegrationBuild=true'];
    if (suffix !== undefined) packArgs.push(`-p:VersionSuffix=${suffix}`);
    run('dotnet', packArgs, { cwd: repo });
}

const expected = ids.flatMap(id => [`${id}.${version}.nupkg`, `${id}.${version}.snupkg`]);
const found = fs.readdirSync(out).sort();
const missing = expected.filter(f => !found.includes(f));
const extra = found.filter(f => !expected.includes(f));
if (missing.length || extra.length) {
    console.error(`Expected ${expected.join(', ')}.\nMissing: ${missing.join(', ') || 'none'}. Unexpected: ${extra.join(', ') || 'none'}.`);
    process.exit(1);
}
console.log(`\nPacked ${version}:\n${found.map(f => `  ${path.join(out, f)}`).join('\n')}`);

if (flag('--no-smoke')) process.exit(0);

// The smoke app, outside the repository, so that none of its Directory.Build.props, Directory.Packages.props or project
// references reach it: only the packages, from the folder above and nuget.org, through a package cache of its own, so that a
// package of the same version from an earlier run isn't used instead. global.json comes along, for the same SDK.
const temp = fs.mkdtempSync(path.join(os.tmpdir(), 'avonic-smoke-'));
const app = path.join(temp, 'app');
fs.cpSync(path.join(__dirname, 'smoke'), app, {
    recursive: true,
    filter: source => !/[\\/](bin|obj)$/.test(source),
});
fs.copyFileSync(path.join(repo, 'global.json'), path.join(app, 'global.json'));
const xml = text => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
fs.writeFileSync(path.join(app, 'nuget.config'), `<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="${xml(out)}" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local">
      <package pattern="Avonic" />
      <package pattern="Avonic.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
`);

const env = { ...process.env, NUGET_PACKAGES: path.join(temp, 'packages') };
const smokeArgs = ['run', '--project', app, '--configuration', 'Release',
    `-p:AvonicVersion=${version}`, `-p:AvaloniaVersion=${avalonia}`];
console.log(`> dotnet ${smokeArgs.join(' ')}`);
const smoke = spawnSync('dotnet', smokeArgs, { cwd: app, env, stdio: 'inherit' });
if (flag('--keep')) console.log(`Kept ${temp}`);
else fs.rmSync(temp, { recursive: true, force: true });
if (smoke.error) throw smoke.error;
if (smoke.status !== 0) {
    console.error(`The smoke run failed (exit ${smoke.status}): don't push these packages.`);
    process.exit(smoke.status ?? 1);
}
