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

// As NuGet writes it in a file name: three parts at least (0.1 is 0.1.0), no leading zeros.
const prefixParts = propsValue('Directory.Build.props', 'VersionPrefix').split('.').map(Number);
const prefix = [...prefixParts, 0, 0].slice(0, Math.max(3, prefixParts.length)).join('.');
const finalSuffix = suffix ?? propsValue('Directory.Build.props', 'VersionSuffix');
const version = finalSuffix === '' ? prefix : `${prefix}-${finalSuffix}`;

// The packages name the commit (the nuspec's repository element) and Source Link sends a debugger to it on GitHub, so what's
// packed has to be that commit, as it is there: no changes in the working tree, and the commit pushed. A nuget.org version
// can't be replaced, so a mismatch would stay.
function git(gitArgs, { allowFailure = false } = {}) {
    const result = spawnSync('git', gitArgs, { cwd: repo, encoding: 'utf8' });
    if (result.error || (result.status !== 0 && !allowFailure)) {
        console.error(`git ${gitArgs.join(' ')} failed: ${result.error?.message ?? result.stderr.trim()}\n` +
            'pack.js needs git and a clone of the repository, as the packages name its commit.');
        process.exit(1);
    }
    return result;
}
// Untracked files too: a new .cs or .axaml under src/ is compiled in, whether git knows it or not.
const dirty = git(['status', '--porcelain']).stdout.trim();
if (dirty && !flag('--allow-dirty')) {
    console.error(`The working tree has changes, so the packages wouldn't match the commit they name:\n${dirty}\n` +
        'Commit them, or --allow-dirty for packages that will not be pushed.');
    process.exit(1);
}
// Asked of GitHub, not of the local remote-tracking refs, which can still hold a branch deleted or force-pushed there.
const head = git(['rev-parse', 'HEAD']).stdout.trim();
const remote = git(['ls-remote', '--heads', 'origin'], { allowFailure: true });
if (remote.status !== 0) {
    console.warn('Warning: couldn\'t ask origin whether HEAD is pushed. Check it is before pushing these packages.');
} else {
    const tips = remote.stdout.split('\n').map(line => line.split('\t')[0]).filter(Boolean);
    const pushed = tips.some(tip => tip === head ||
        git(['merge-base', '--is-ancestor', head, tip], { allowFailure: true }).status === 0);
    if (!pushed)
        console.warn('Warning: HEAD isn\'t on any branch on origin. Push it before pushing these packages, or their source links won\'t resolve.');
}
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

// What each package must hold besides its assembly: the XML doc file, for an app's IntelliSense, the licences of what it
// carries from Ionic Framework and ionicons, which their MIT licences ask to go with it, and the icon, which its nuspec names.
const required = {
    'Avonic.Components': ['lib/net8.0/Avonic.Components.xml', 'licenses/ionic-framework/LICENSE', 'licenses/ionicons/LICENSE', 'avonic.png'],
    'Avonic.Themes': ['lib/net8.0/Avonic.Themes.xml', 'licenses/ionic-framework/LICENSE', 'avonic.png'],
    'Avonic': ['avonic.png'],
};
let short = false;
for (const [id, entries] of Object.entries(required)) {
    const file = path.join(out, `${id}.${version}.nupkg`);
    const names = zipEntries(file);
    for (const entry of entries.filter(e => !names.includes(e))) {
        console.error(`${id}.${version}.nupkg has no ${entry}.`);
        short = true;
    }
    if (!zipText(file, `${id}.nuspec`).includes('<icon>avonic.png</icon>')) {
        console.error(`${id}.${version}.nupkg's nuspec doesn't name avonic.png as its icon.`);
        short = true;
    }
}
if (short) process.exit(1);
console.log('Each package holds its XML docs, its licences and its icon.');

// The names in a zip's central directory: its end record is in the last 64 KiB, and each entry's header is 46 bytes and its
// name, extra field and comment.
function zipEntries(file) {
    return zipDirectory(file).map(e => e.name);
}

// One entry's text, read through its local header: stored as is, or deflated.
function zipText(file, name) {
    const entry = zipDirectory(file).find(e => e.name === name);
    if (!entry) return '';
    const data = fs.readFileSync(file);
    const at = entry.local;
    const start = at + 30 + data.readUInt16LE(at + 26) + data.readUInt16LE(at + 28);
    const raw = data.subarray(start, start + entry.size);
    return (entry.method === 8 ? require('zlib').inflateRawSync(raw) : raw).toString('utf8');
}

function zipDirectory(file) {
    const data = fs.readFileSync(file);
    let end = data.length - 22;
    while (end >= Math.max(0, data.length - 65557) && data.readUInt32LE(end) !== 0x06054b50) end--;
    if (end < 0 || data.readUInt32LE(end) !== 0x06054b50) throw new Error(`${file} isn't a zip.`);
    const count = data.readUInt16LE(end + 10);
    const names = [];
    for (let i = 0, at = data.readUInt32LE(end + 16); i < count; i++) {
        const nameLength = data.readUInt16LE(at + 28), extraLength = data.readUInt16LE(at + 30), commentLength = data.readUInt16LE(at + 32);
        names.push({
            name: data.toString('utf8', at + 46, at + 46 + nameLength),
            method: data.readUInt16LE(at + 10),
            size: data.readUInt32LE(at + 20),
            local: data.readUInt32LE(at + 42),
        });
        at += 46 + nameLength + extraLength + commentLength;
    }
    return names;
}

if (flag('--no-smoke')) process.exit(0);

// The smoke app, outside the repository, so that none of its Directory.Build.props, Directory.Packages.props or project
// references reach it: only the packages, from the folder above and nuget.org, through a package cache of its own, so that a
// package of the same version from an earlier run isn't used instead. global.json comes along, for the same SDK.
// An earlier run that was killed before it could delete its folder (about 1.5 GB) is deleted now, if it's over a day old, so
// that a run going on beside this one keeps its own.
for (const name of fs.readdirSync(os.tmpdir()).filter(n => n.startsWith('avonic-smoke-'))) {
    const old = path.join(os.tmpdir(), name);
    try { if (Date.now() - fs.statSync(old).mtimeMs > 24 * 3600 * 1000) fs.rmSync(old, { recursive: true, force: true }); } catch { }
}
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
// A Ctrl-C or a CI cancel signals the whole process group: dotnet stops, and with these handlers node outlives it to delete
// the folder below. (A handler runs only after this synchronous script, so spawnSync's own signal is what's read.)
process.on('SIGINT', () => { });
process.on('SIGTERM', () => { });
const smoke = spawnSync('dotnet', smokeArgs, { cwd: app, env, stdio: 'inherit' });
if (flag('--keep')) console.log(`Kept ${temp}`);
else fs.rmSync(temp, { recursive: true, force: true });
if (smoke.signal) { console.error(`Interrupted (${smoke.signal}); the smoke folder is deleted.`); process.exit(130); }
if (smoke.error) throw smoke.error;
if (smoke.status !== 0) {
    console.error(`The smoke run failed (exit ${smoke.status}): don't push these packages.`);
    process.exit(smoke.status ?? 1);
}
