#!/usr/bin/env node
// One measurement session on a phone for #350, #351 and #346 (experiment branch perf/pixel-2026-12): every case, before and
// after, from one APK, the sample's Android head built with -p:AvonicPerf=true, which chooses each case by intent extras, so
// nothing is reinstalled between them (samples/Avonic.Sample/Diagnostics/Pixel/).
//
//   node tools/perf/pixel-session.mjs --serial <ip:port> [--adb <path>] [--apk <path>] [--only <case,...>] [--out <dir>]
//                                     [--device <name>] [--no-install] [--dry-run]
//
// --serial defaults to ANDROID_SERIAL, --adb to ADB or "adb" on the PATH, --apk to the Release build's signed APK, --out to
// docs/infra/performance/page-costs/, --device to the phone's model in lower case without spaces ("pixel8").
// --only takes case names or their prefixes: pages (pages-off, pages-on), lookup, alloc, img. --dry-run prints every adb command
// and runs none. It installs only after saying what and waiting for Enter; it never uninstalls, and prints the command that does.
//
// For each case: logcat cleared, the screen woken, the app started afresh (am start -S) with its extras, and its lines read from
// `adb logcat -v raw -s DOTNET` until "AVONIC-PERF done". At each "meminfo-mark <label>" line the app waits 4 s while this runs
// `dumpsys meminfo`. It stops the session at a "warning: the app wasn't in front" line (a run on the little cores), and records a
// case whose process died (an out-of-memory kill, say) and goes on. A case that goes quiet for 3 minutes, or runs past its limit,
// is tried once more (the first attempt kept as .attempt1.txt): on the emulator a start now and then drew no frame and stalled. The screen's timeout is set to 30 minutes for the session
// and put back at the end, after a failure or Ctrl+C too.
//
// Writes, per case, the lines as logged (without the prefix, as page-costs/ keeps them) to <date>-<device>-<case>-<commit>.txt,
// img's meminfo dumps to <date>-<device>-<case>-<commit>.meminfo.txt, and a Markdown summary of the session, a table per case,
// to <date>-<device>-session-<commit>.md.
import { spawn, execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import readline from 'node:readline';
import { fileURLToPath } from 'node:url';

const PKG = 'io.github.wdcossey.avonic.sample';
const ACTIVITY = `${PKG}/${PKG}.MainActivity`;
const SESSION_TIMEOUT_MS = 1_800_000;
// No line from the app for this long is a stall: the longest quiet stretch of a good run is the img case's loads, at most 2 min.
const STALL_MS = 180_000;
const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');

// The cases in order, each with its extras and a time limit. Pages first, while the phone is coolest.
const CASES = [
  { name: 'pages-off', extras: { AVONIC_PERF_CASE: 'pages' }, limitMin: 25 },
  { name: 'pages-on', extras: { AVONIC_PERF_CASE: 'pages', AVONIC_FLATTEN: '1' }, limitMin: 25 },
  { name: 'lookup-off', extras: { AVONIC_PERF_CASE: 'lookup' }, limitMin: 6 },
  { name: 'lookup-on', extras: { AVONIC_PERF_CASE: 'lookup', AVONIC_FLATTEN: '1' }, limitMin: 6 },
  { name: 'alloc', extras: { AVONIC_PERF_CASE: 'alloc' }, limitMin: 10 },
  { name: 'img-off', extras: { AVONIC_PERF_CASE: 'img' }, limitMin: 10 },
  { name: 'img-on', extras: { AVONIC_PERF_CASE: 'img', AVONIC_IMG_DECODE_TO_SIZE: '1' }, limitMin: 10 },
];

// ── Arguments ───────────────────────────────────────────────────────────────────────────────────────────────────────────────
function parseArgs(argv) {
  const opts = {
    adb: process.env.ADB || 'adb',
    serial: process.env.ANDROID_SERIAL || '',
    apk: path.join(repo, 'samples/Avonic.Sample.Android/bin/Release/net10.0-android', `${PKG}-Signed.apk`),
    out: path.join(repo, 'docs/infra/performance/page-costs'),
    only: null,
    device: null,
    install: true,
    dryRun: false,
    extra: {},
  };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    const value = () => {
      if (i + 1 >= argv.length) throw new Error(`${a} needs a value`);
      return argv[++i];
    };
    switch (a) {
      case '--adb': opts.adb = value(); break;
      case '--serial': opts.serial = value(); break;
      case '--apk': opts.apk = path.resolve(value()); break;
      case '--out': opts.out = path.resolve(value()); break;
      case '--only': opts.only = value().split(',').map((s) => s.trim()).filter(Boolean); break;
      case '--device': opts.device = value(); break;
      // An extra for every case, KEY=VALUE: AVONIC_IMG_COUNT=8 on a device with little memory.
      case '--extra': { const [k, ...v] = value().split('='); opts.extra[k] = v.join('='); break; }
      case '--no-install': opts.install = false; break;
      case '--dry-run': opts.dryRun = true; break;
      case '-h': case '--help':
        console.log(fs.readFileSync(fileURLToPath(import.meta.url), 'utf8').split('\nimport ')[0].replace(/^#!.*\n/, '').replace(/^\/\/ ?/gm, ''));
        process.exit(0);
        break;
      default: throw new Error(`unknown argument ${a} (--help)`);
    }
  }
  return opts;
}

const opts = parseArgs(process.argv.slice(2));
const cases = opts.only
  ? CASES.filter((c) => opts.only.some((o) => c.name === o || c.name.startsWith(`${o}-`) || (o === c.name.split('-')[0])))
  : CASES;
if (cases.length === 0) {
  console.error(`no case matches ${opts.only.join(', ')}: ${CASES.map((c) => c.name).join(', ')}`);
  process.exit(2);
}
if (!opts.serial && !opts.dryRun) {
  console.error('no device: pass --serial <ip:port>, or set ANDROID_SERIAL');
  process.exit(2);
}
const serial = opts.serial || '<serial>';

// ── adb ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const quote = (s) => (/^[\w@%+=:,./-]+$/.test(s) ? s : `'${s.replace(/'/g, `'\\''`)}'`);
const show = (args) => `${quote(opts.adb)} ${['-s', serial, ...args].map(quote).join(' ')}`;

function adb(args, { quiet = false, allowFail = false } = {}) {
  if (opts.dryRun) {
    console.log(`  $ ${show(args)}`);
    return '';
  }
  try {
    return execFileSync(opts.adb, ['-s', serial, ...args], { encoding: 'utf8', stdio: ['ignore', 'pipe', quiet ? 'ignore' : 'pipe'], maxBuffer: 64 << 20 });
  } catch (e) {
    if (allowFail) return null;
    throw new Error(`${show(args)} failed: ${(e.stderr || e.message || '').toString().trim()}`);
  }
}

function startArgs(c) {
  const extras = { ...c.extras, ...opts.extra };
  return ['shell', 'am', 'start', '-S', '-W', '-n', ACTIVITY, ...Object.entries(extras).flatMap(([k, v]) => ['-e', k, v])];
}

async function waitForDevice(ms) {
  const until = Date.now() + ms;
  while (Date.now() < until) {
    const state = (adb(['get-state'], { quiet: true, allowFail: true }) || '').trim();
    const booted = state === 'device' && (adb(['shell', 'getprop', 'sys.boot_completed'], { quiet: true, allowFail: true }) || '').trim() === '1';
    if (booted) return true;
    await new Promise((resolve) => setTimeout(resolve, 5000));
  }
  return false;
}

const isRunning = () => (adb(['shell', 'pidof', PKG], { quiet: true, allowFail: true }) || '').trim() !== '';

// ── The screen's timeout ────────────────────────────────────────────────────────────────────────────────────────────────────
let savedTimeout = null;
let restored = false;
function restoreTimeout() {
  if (restored || savedTimeout === null) return;
  restored = true;
  if (opts.dryRun) {
    adb(['shell', 'settings', 'put', 'system', 'screen_off_timeout', savedTimeout]);
    return;
  }
  try {
    adb(['shell', 'settings', 'put', 'system', 'screen_off_timeout', savedTimeout]);
    console.log(`screen_off_timeout put back to ${savedTimeout}`);
  } catch (e) {
    console.error(`could not put screen_off_timeout back to ${savedTimeout}: ${e.message}\n  do it by hand: ${show(['shell', 'settings', 'put', 'system', 'screen_off_timeout', savedTimeout])}`);
  }
}

let currentLogcat = null;
function cleanUp() {
  if (currentLogcat) currentLogcat.kill();
  currentLogcat = null;
  restoreTimeout();
}
process.on('SIGINT', () => {
  console.log('\nstopped (Ctrl+C)');
  cleanUp();
  if (!opts.dryRun) adb(['shell', 'am', 'force-stop', PKG], { allowFail: true });
  printUninstall();
  process.exit(130);
});
process.on('exit', cleanUp);

function printUninstall() {
  console.log(`\nThe sample stays installed. To remove it (and the pictures it made in its cache folder):\n  ${show(['uninstall', PKG])}`);
}

// ── One case ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
class StoppedError extends Error {}

function meminfoSummary(text) {
  const pick = (re) => { const m = re.exec(text); return m ? +m[1] : null; };
  const app = text.includes('App Summary') ? text.slice(text.indexOf('App Summary')) : '';
  const fromApp = (name) => { const m = new RegExp(`^\\s*${name}:\\s+(\\d+)`, 'm').exec(app); return m ? +m[1] : null; };
  const nativeRow = /^\s+Native Heap\s+([\d\s]+)$/m.exec(text);
  const nums = nativeRow ? nativeRow[1].trim().split(/\s+/).map(Number) : [];
  return {
    javaHeap: fromApp('Java Heap'),
    nativeHeap: fromApp('Native Heap'),
    graphics: fromApp('Graphics'),
    privateOther: fromApp('Private Other'),
    totalPss: pick(/TOTAL PSS:\s+(\d+)/),
    totalRss: pick(/TOTAL RSS:\s+(\d+)/),
    nativeHeapAlloc: nums.length >= 3 ? nums[nums.length - 2] : null,
    glMtrack: pick(/^\s+GL mtrack\s+(\d+)/m),
    eglMtrack: pick(/^\s+EGL mtrack\s+(\d+)/m),
  };
}

async function runCase(c) {
  const limitMs = c.limitMin * 60_000;
  console.log(`\n== ${c.name}: ${Object.entries({ ...c.extras, ...opts.extra }).map(([k, v]) => `${k}=${v}`).join(' ')} (at most ${c.limitMin} min)`);
  adb(['logcat', '-c']);
  adb(['shell', 'input', 'keyevent', 'KEYCODE_WAKEUP']);
  if (opts.dryRun) {
    console.log(`  $ ${show(['logcat', '-v', 'raw', '-s', 'DOTNET'])}    # until "AVONIC-PERF done"`);
    adb(startArgs(c));
    console.log(`  $ ${show(['shell', 'dumpsys', 'meminfo', PKG])}    # at each "meminfo-mark" line`);
    console.log(`  $ ${show(['shell', 'pidof', PKG])}    # every 5 s, to see the process die`);
    return { name: c.name, lines: [], meminfo: [], outcome: 'dry run' };
  }

  const lines = [];
  const meminfo = [];
  const started = Date.now();
  const logcat = spawn(opts.adb, ['-s', serial, 'logcat', '-v', 'raw', '-s', 'DOTNET'], { stdio: ['ignore', 'pipe', 'inherit'] });
  currentLogcat = logcat;
  const rl = readline.createInterface({ input: logcat.stdout });
  let queue = Promise.resolve();

  const outcome = await new Promise((resolve, reject) => {
    let finished = false;
    let gone = 0;
    let lastLine = Date.now();
    const finish = (value, error) => {
      if (finished) return;
      finished = true;
      clearInterval(watch);
      clearTimeout(limit);
      queue.then(() => (error ? reject(error) : resolve(value)));
    };
    rl.on('line', (raw) => {
      const text = raw.replace(/\r$/, '');
      if (!text.startsWith('AVONIC-PERF ')) return;
      const body = text.slice('AVONIC-PERF '.length);
      lastLine = Date.now();
      lines.push(body);
      console.log(`  ${body}`);
      if (body.startsWith('meminfo-mark ')) {
        const label = body.slice('meminfo-mark '.length);
        queue = queue.then(() => {
          const dump = adb(['shell', 'dumpsys', 'meminfo', PKG], { allowFail: true }) || '';
          const summary = meminfoSummary(dump);
          meminfo.push({ label, dump, summary });
          const s = summary;
          console.log(`  meminfo ${label}: native heap ${s.nativeHeap} KB, graphics ${s.graphics} KB, total pss ${s.totalPss} KB`);
        });
      }
      if (body.includes("warning: the app wasn't in front")) {
        finish(null, new StoppedError(`${c.name}: the app wasn't in front, so this run measured a throttled phone. Unlock it, keep the screen on, and run again with --only ${c.name} (and the cases after it).`));
      } else if (body === 'done') {
        finish('done');
      }
    });
    // logcat ends when the device goes away: wireless debugging dropped, the phone rebooted.
    logcat.on('exit', () => finish('disconnected'));
    const watch = setInterval(() => {
      if (Date.now() - started < 8000) return;
      if (finished) return;
      gone = isRunning() ? 0 : gone + 1;
      if (gone >= 2) finish('died');
      else if (Date.now() - lastLine > STALL_MS) finish('stalled');
    }, 5000);
    const limit = setTimeout(() => finish('timed out'), limitMs);
    adb(startArgs(c));
  }).finally(() => {
    rl.close();
    logcat.kill();
    currentLogcat = null;
  });

  let died = '';
  if (outcome === 'disconnected') {
    lines.push(`${c.name}: session: the device went away after ${Math.round((Date.now() - started) / 1000)} s`);
    return { name: c.name, lines, meminfo, outcome, died, seconds: Math.round((Date.now() - started) / 1000) };
  }
  if (outcome !== 'done') {
    // Why it ended: the low-memory killer, a crash, or a hang. The last of every buffer, kept in the raw file.
    died = adb(['logcat', '-d', '-b', 'main,system,crash,events', '-t', '400'], { allowFail: true }) || '';
    const reason = died.split('\n').filter((l) => /lowmemorykiller|lmkd|am_kill|am_proc_died|FATAL|Fatal signal|OutOfMemory|avonic/i.test(l)).slice(-15);
    console.log(`  ${c.name}: ${outcome}. ${reason.length ? 'From the log:\n    ' + reason.join('\n    ') : 'Nothing in the log says why.'}`);
    const state = [
      ...(adb(['shell', 'dumpsys', 'window'], { allowFail: true }) || '').split('\n').filter((l) => /mCurrentFocus=/.test(l)),
      ...(adb(['shell', 'dumpsys', 'power'], { allowFail: true }) || '').split('\n').filter((l) => /mWakefulness=/.test(l)),
    ].map((l) => l.trim()).join(', ');
    console.log(`  the phone: ${state || 'unknown'}`);
    lines.push(`${c.name}: session: ${outcome} after ${Math.round((Date.now() - started) / 1000)} s, ${state || 'the phone state unknown'}`);
  }
  adb(['shell', 'am', 'force-stop', PKG], { allowFail: true });
  return { name: c.name, lines, meminfo, outcome, died, seconds: Math.round((Date.now() - started) / 1000) };
}

// ── Tables ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const table = (head, rows) => [`| ${head.join(' | ')} |`, `|${head.map((_, i) => (i === 0 ? '---' : '---:')).join('|')}|`, ...rows.map((r) => `| ${r.join(' | ')} |`)].join('\n');
const field = (text, re) => { const m = re.exec(text); return m ? m[1] : ''; };

function lookupTable(off, on) {
  const parse = (r) => new Map((r?.lines ?? []).filter((l) => l.startsWith('lookup: ')).map((l) => {
    const body = l.slice('lookup: '.length);
    return [body.slice(0, body.search(/, (found|missed)|, best/)), { best: field(body, /best ([\d.]+ (?:us|ms))/), median: field(body, /median ([\d.]+ (?:us|ms))/) }];
  }));
  const a = parse(off);
  const b = parse(on);
  const keys = [...new Set([...a.keys(), ...b.keys()])];
  const ratio = (x, y) => (parseFloat(x) > 0 && parseFloat(y) > 0 ? (parseFloat(y) / parseFloat(x)).toFixed(2) : '');
  return table(['Lookup (best of rounds)', 'Merged', 'Flattened', 'Flattened / merged'],
    keys.map((k) => [k, a.get(k)?.best ?? '', b.get(k)?.best ?? '', ratio(a.get(k)?.best, b.get(k)?.best)]));
}

function allocTable(r) {
  const rows = (r?.lines ?? []).filter((l) => l.startsWith('alloc: ') && !l.includes('warning:')).map((l) => {
    const body = l.slice('alloc: '.length);
    const colon = body.indexOf(': ');
    const probe = colon > 0 ? body.slice(0, colon) : body;
    const rest = colon > 0 ? body.slice(colon + 2) : '';
    return [
      probe,
      field(rest, /^([\d.]+ ms)/) || field(rest, /the sets ([\d.]+ ms)/),
      field(rest, /ui thread ([\d.]+ MB)/),
      field(rest, /ui thread ([\d.]+ KB\/s)/) || field(rest, /\(([\d.]+ KB) a change\)/) || field(rest, /([\d.]+ KB) a move/),
      field(rest, /total ([\d.]+ MB)/),
      field(rest, /gc (\d+\/\d+\/\d+)/),
      field(rest, /(?:native heap|private) ([+-][\d.]+ MB)/),
      field(rest, /frames (\d+)/),
      field(rest, /(\d+) over 16\.7 ms/),
      field(rest, /(\d+) over 33 ms/),
      field(rest, /(failed: .*)$/) || field(rest, /(swiping \w+, opened \w+)/),
    ];
  });
  return table(['Probe', 'Time', 'UI thread', 'Rate', 'All threads', 'GC 0/1/2', 'Native', 'Frames', '> 16.7 ms', '> 33 ms', 'Note'], rows);
}

function imgTable(off, on) {
  const phases = (r) => {
    const map = new Map();
    for (const l of r?.lines ?? []) {
      const m = /^img: (round \d+, (?:before|loaded|left)): managed ([\d.]+ MB), gc heap ([\d.]+ MB|n\/a), committed (?:[\d.]+ MB|n\/a), (?:native heap|private) ([\d.]+ MB)/.exec(l);
      if (m) map.set(m[1], { managed: m[2], heap: m[3], native: m[4] });
    }
    for (const mi of r?.meminfo ?? []) {
      const key = mi.label.replace(/^img: /, '');
      map.set(key, { ...(map.get(key) ?? {}), ...mi.summary });
    }
    return map;
  };
  const a = phases(off);
  const b = phases(on);
  const kb = (v) => (v == null ? '' : `${(v / 1024).toFixed(1)} MB`);
  const keys = [...new Set([...a.keys(), ...b.keys()])];
  const rows = [];
  for (const k of keys) {
    for (const [name, p] of [['full size', a.get(k)], ['decode to size', b.get(k)]]) {
      if (!p) continue;
      rows.push([`${k}, ${name}`, p.managed ?? '', p.native ?? '', kb(p.nativeHeap), kb(p.graphics), kb(p.totalPss)]);
    }
  }
  const loads = [off, on].filter(Boolean).flatMap((r) => r.lines.filter((l) => /^img: round \d+, (every picture|NOT ALL)/.test(l)).map((l) => `- ${r.name}: ${l.slice(5)}`));
  const outcomes = [off, on].filter((r) => r && r.outcome !== 'done').map((r) => `- **${r.name}: ${r.outcome}**`);
  return `${table(['Moment', 'Managed (after a collection)', 'Native heap (app)', 'meminfo Native Heap', 'meminfo Graphics', 'meminfo TOTAL PSS'], rows)}\n\n${[...loads, ...outcomes].join('\n')}`;
}

function warnings(results) {
  return results.flatMap((r) => r.lines.filter((l) => l.includes('warning:') || l.includes('failed:') || l.startsWith('note: ') || l.includes('session:')).map((l) => `- ${r.name}: ${l}`));
}

// ── The session ─────────────────────────────────────────────────────────────────────────────────────────────────────────────
async function main() {
  const commit = (() => { try { return execFileSync('git', ['-C', repo, 'rev-parse', '--short', 'HEAD'], { encoding: 'utf8' }).trim(); } catch { return 'unknown'; } })();
  const now = new Date();
  const date = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;

  if (opts.dryRun) console.log('Dry run: the commands the session would run, in order. Nothing runs.\n');
  const model = opts.dryRun ? 'Pixel 8' : adb(['shell', 'getprop', 'ro.product.model']).trim();
  const release = opts.dryRun ? '?' : adb(['shell', 'getprop', 'ro.build.version.release']).trim();
  const device = opts.device || model.toLowerCase().replace(/[^a-z0-9]+/g, '');
  const prefix = (name) => path.join(opts.out, `${date}-${device}-${name}-${commit}`);
  console.log(`device ${serial}: ${model}, Android ${release}; commit ${commit}; writing to ${opts.out}`);

  if (opts.install) {
    if (!fs.existsSync(opts.apk) && !opts.dryRun) throw new Error(`no APK at ${opts.apk}: build it (docs/infra/performance/README.md, "Page costs on a device")`);
    const size = fs.existsSync(opts.apk) ? `${(fs.statSync(opts.apk).size / 1048576).toFixed(1)} MiB` : 'not built yet';
    console.log(`\nAbout to install ${opts.apk} (${size}) on ${model} (${serial}):\n  package ${PKG}, the Avonic sample, -p:AvonicPerf=true build.\n  ${show(['install', '-r', opts.apk])}`);
    if (!opts.dryRun) {
      process.stdout.write('Press Enter to install, or Ctrl+C to stop. ');
      await new Promise((resolve) => { const rl = readline.createInterface({ input: process.stdin }); rl.once('line', () => { rl.close(); resolve(); }); });
    }
    adb(['install', '-r', opts.apk]);
  }

  const previous = (adb(['shell', 'settings', 'get', 'system', 'screen_off_timeout']) || '<noted>').trim();
  savedTimeout = /^\d+$/.test(previous) || opts.dryRun ? previous : null;
  console.log(`screen_off_timeout is ${previous}: ${SESSION_TIMEOUT_MS} for the session, put back after`);
  adb(['shell', 'settings', 'put', 'system', 'screen_off_timeout', String(SESSION_TIMEOUT_MS)]);

  const results = [];
  let stopped = null;
  try {
    for (const c of cases) {
      let r = await runCase(c);
      if (r.outcome === 'disconnected') {
        console.log(`  ${c.name}: the device went away. Waiting up to 2 minutes for it (reconnect it: ${quote(opts.adb)} connect ${serial})`);
        if (!(await waitForDevice(120_000))) {
          results.push(r);
          throw new StoppedError(`${c.name}: the device went away and didn't come back. Reconnect it and run again with --no-install --only ${c.name} (and the cases after it).`);
        }
        fs.mkdirSync(opts.out, { recursive: true });
        fs.writeFileSync(`${prefix(c.name)}.attempt1.txt`, r.lines.join('\n') + '\n');
        console.log(`  ${c.name}: it's back, so once more`);
        restored = false;
        adb(['shell', 'settings', 'put', 'system', 'screen_off_timeout', String(SESSION_TIMEOUT_MS)], { allowFail: true });
        r = await runCase(c);
      }
      if (!opts.dryRun && (r.outcome === 'stalled' || r.outcome === 'timed out')) {
        // Once more: on the emulator a start now and then never drew a frame, or went quiet. A second stall is kept as it is.
        fs.mkdirSync(opts.out, { recursive: true });
        fs.writeFileSync(`${prefix(c.name)}.attempt1.txt`, r.lines.join('\n') + '\n' + (r.died || ''));
        console.log(`  ${c.name}: ${r.outcome}, so once more (the first attempt -> ${prefix(c.name)}.attempt1.txt)`);
        r = await runCase(c);
      }
      results.push(r);
      if (opts.dryRun) continue;
      fs.mkdirSync(opts.out, { recursive: true });
      fs.writeFileSync(`${prefix(c.name)}.txt`, r.lines.join('\n') + '\n');
      if (r.meminfo.length) fs.writeFileSync(`${prefix(c.name)}.meminfo.txt`, r.meminfo.map((m) => `== ${m.label}\n${m.dump}`).join('\n'));
      if (r.died) fs.writeFileSync(`${prefix(c.name)}.died.txt`, r.died);
      console.log(`  ${c.name}: ${r.outcome} in ${r.seconds} s, ${r.lines.length} lines -> ${prefix(c.name)}.txt`);
    }
  } catch (e) {
    if (!(e instanceof StoppedError)) throw e;
    stopped = e.message;
    console.error(`\nSTOPPED: ${stopped}`);
  } finally {
    restoreTimeout();
  }

  if (!opts.dryRun) {
    const by = (name) => results.find((r) => r.name === name);
    const parts = [`# ${model} session ${date}, commit ${commit}`, '', `Android ${release}, serial ${serial}, the -p:AvonicPerf=true Release APK. Cases: ${results.map((r) => `${r.name} (${r.outcome}, ${r.seconds} s)`).join(', ')}.`];
    if (stopped) parts.push('', `**Stopped: ${stopped}**`);
    if (by('pages-off') || by('pages-on')) {
      parts.push('', '## #350: page costs, merged (before) and flattened (after)', '');
      const off = `${prefix('pages-off')}.txt`;
      const on = `${prefix('pages-on')}.txt`;
      const args = [path.join(repo, 'tools/page-costs/table.js'), ...[off, on].filter((f) => fs.existsSync(f))];
      try { parts.push(execFileSync(process.execPath, args, { encoding: 'utf8' })); } catch (e) { parts.push(`table.js failed: ${e.message}`); }
    }
    if (by('lookup-off') || by('lookup-on')) parts.push('', '## #350: lookups in the app', '', lookupTable(by('lookup-off'), by('lookup-on')), '', ...['lookup-off', 'lookup-on'].flatMap((n) => (by(n)?.lines ?? []).filter((l) => l.startsWith('flatten:') || l.includes('plain elements')).map((l) => `- ${n}: ${l}`)));
    if (by('alloc')) parts.push('', '## #351: allocations on main', '', allocTable(by('alloc')));
    if (by('img-off') || by('img-on')) parts.push('', '## #346: 20 avatars and 20 thumbnails of 4000 x 3000 JPEGs', '', imgTable(by('img-off'), by('img-on')));
    const w = warnings(results);
    if (w.length) parts.push('', '## Warnings, failures and notes', '', ...w);
    fs.writeFileSync(`${prefix('session')}.md`, parts.join('\n') + '\n');
    console.log(`\nsummary -> ${prefix('session')}.md`);
    adb(['shell', 'am', 'force-stop', PKG], { allowFail: true });
  }
  printUninstall();
  if (stopped) process.exitCode = 1;
}

main().catch((e) => {
  console.error(`\nfailed: ${e.message}`);
  cleanUp();
  printUninstall();
  process.exitCode = 1;
});
