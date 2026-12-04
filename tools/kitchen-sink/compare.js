#!/usr/bin/env node
// The kitchen sink (#293), Ionic beside Avonic, section by section: renders each section's Ionic markup in sections/ in headless
// Chromium as tools/ionic-ref/render.js does (md, the 390-wide phone at 2x, Roboto, settle.js), in light, dark and right to left;
// takes Avonic's capture of the same section (KitchenSinkCaptureTests, with AVONIC_KITCHEN_SINK_DIR); and puts each pair side by
// side, with an index page of every pair. A section with openers (data-opens) also gets a pair for each, opened: the page at the
// phone's size, the opener clicked, as <section>-<opens>-<variant>. See README.md.
//
//   node tools/kitchen-sink/compare.js                      every section, every variant
//   node tools/kitchen-sink/compare.js --section text       one section (the file name in sections/, without .html)
//   node tools/kitchen-sink/compare.js --variants light,rtl
//   node tools/kitchen-sink/compare.js --no-avonic          Ionic's frames only, and pairs from Avonic frames already there
//
// Writes artifacts/kitchen-sink/ (git-ignored): ionic/, avonic/, side/ and index.html. Needs `npm install` and the .NET SDK.

'use strict';

const path = require('path');
const fs = require('fs');
const http = require('http');
const { spawnSync } = require('child_process');
const { chromium } = require('playwright-core');
const roboto = require('../fonts/roboto/roboto');
const settle = require('../ionic-ref/settle');
const phone = require('../ionic-ref/phone');

const ROOT = path.resolve(__dirname, '..', '..');
const SECTIONS = path.join(__dirname, 'sections');
const OUT = path.join(ROOT, 'artifacts', 'kitchen-sink');
const VARIANTS = ['light', 'dark', 'rtl'];

const args = process.argv.slice(2);
const opt = name => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : undefined; };
const only = opt('--section');
const variants = (opt('--variants') ?? VARIANTS.join(',')).split(',');
for (const v of variants) if (!VARIANTS.includes(v)) { console.error(`--variants takes ${VARIANTS.join(', ')}; not ${v}`); process.exit(2); }

const sections = fs.readdirSync(SECTIONS).filter(f => f.endsWith('.html')).map(f => f.slice(0, -5))
    .filter(s => !only || s === only).sort();
if (!sections.length) { console.error(only ? `No sections/${only}.html.` : 'No sections.'); process.exit(2); }

// Avonic's side first: the capture test writes <section>-<variant>.png for every section, each in an AvonicContent.
const avonicDir = path.join(OUT, 'avonic');
if (!args.includes('--no-avonic')) {
    fs.rmSync(avonicDir, { recursive: true, force: true });
    console.log('> dotnet test (KitchenSinkCaptureTests)');
    const test = spawnSync('dotnet', ['test', path.join(ROOT, 'tests', 'Avonic.Components.Tests'), '--filter',
        'FullyQualifiedName~KitchenSinkCaptureTests', '-v', 'q'],
        { cwd: ROOT, stdio: 'inherit', env: { ...process.env, AVONIC_KITCHEN_SINK_DIR: avonicDir } });
    if (test.status !== 0) { console.error('The capture tests failed.'); process.exit(test.status ?? 1); }
}

const MIME = { '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css', '.html': 'text/html',
    '.json': 'application/json', '.svg': 'image/svg+xml', '.png': 'image/png', ...roboto.MIME };

// As render.js's page, with Ionic's dark palette for dark (dark.always.css, as an app would link it) and dir="rtl" on the
// document for right to left. The section goes straight in ion-content, with no padding, as Avonic's capture has it, in a
// flow-root, so that the last child's margin stays inside the height measured, as a StackPanel keeps it.
const html = (content, variant) => `<!doctype html>
<html mode="md"${variant === 'rtl' ? ' dir="rtl"' : ''}><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<link rel="stylesheet" href="/node_modules/@ionic/core/css/ionic.bundle.css">
${variant === 'dark' ? '<link rel="stylesheet" href="/node_modules/@ionic/core/css/palettes/dark.always.css">' : ''}
${roboto.LINK}
<script>window.Ionic = { config: { mode: 'md' } };</script>
<script type="module" src="/node_modules/@ionic/core/dist/ionic/ionic.esm.js"></script>
<style>html,body{margin:0;height:100%;background:var(--ion-background-color,#fff)}</style>
</head><body><ion-app><ion-content><div id="stage" style="display:flow-root">${content}</div></ion-content></ion-app></body></html>`;

let served = '';
const server = http.createServer((req, res) => {
    const url = decodeURIComponent(req.url.split('?')[0]);
    if (url === '/') { res.writeHead(200, { 'content-type': 'text/html' }); return res.end(served); }
    const file = path.join(ROOT, url);
    if (!file.startsWith(ROOT) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); return res.end(); }
    res.writeHead(200, { 'content-type': MIME[path.extname(file)] ?? 'application/octet-stream' });
    fs.createReadStream(file).pipe(res);
});

(async () => {
    await new Promise(r => server.listen(0, '127.0.0.1', r));
    const base = `http://127.0.0.1:${server.address().port}`;
    const ionicDir = path.join(OUT, 'ionic'), sideDir = path.join(OUT, 'side');
    for (const d of [ionicDir, sideDir]) fs.mkdirSync(d, { recursive: true });

    const browser = await chromium.launch();
    const pairs = [];
    for (const section of sections) {
        const snippet = fs.readFileSync(path.join(SECTIONS, `${section}.html`), 'utf8');
        for (const variant of variants) {
            const ctx = await browser.newContext(phone.CONTEXT);
            const page = await ctx.newPage();
            const errors = [];
            page.on('pageerror', e => errors.push(String(e)));
            page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
            served = html(settle.defer(snippet), variant);
            await page.goto(base + '/');
            await roboto.loadRoboto(page);
            await settle.settle(page);
            // ion-content scrolls inside the viewport: make the viewport as tall as the section, then let it settle again.
            const height = await page.evaluate(() => Math.ceil(document.getElementById('stage').getBoundingClientRect().height));
            await page.setViewportSize({ width: phone.CONTEXT.viewport.width, height: Math.max(height, 48) });
            await settle.settle(page);
            const ionic = path.join(ionicDir, `${section}-${variant}.png`);
            await page.screenshot({ path: ionic });
            if (errors.length) console.warn(`${section} ${variant}: ${errors.join('; ')}`);
            await ctx.close();

            await pair(browser, `${section}-${variant}`, ionic, pairs);
        }

        // What each opener opens (data-opens, ks:Opens in the XAML): the page at the phone's size, the opener clicked, as the
        // capture test clicks it, and the frame once what opened has settled.
        for (const opens of openers(snippet)) {
            for (const variant of variants) {
                const ctx = await browser.newContext(phone.CONTEXT);
                const page = await ctx.newPage();
                const errors = [];
                page.on('pageerror', e => errors.push(String(e)));
                page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
                served = html(settle.defer(snippet), variant);
                await page.goto(base + '/');
                await roboto.loadRoboto(page);
                await settle.settle(page);
                await page.click(`[data-opens="${opens}"]`);
                // A second first, as Avonic's capture lets one go by: settle() can't see a timer, and a ripple waits on one to fade.
                await page.waitForTimeout(1000);
                await settle.settle(page);
                const name = `${section}-${opens}-${variant}`;
                const ionic = path.join(ionicDir, `${name}.png`);
                await page.screenshot({ path: ionic });
                if (errors.length) console.warn(`${name}: ${errors.join('; ')}`);
                await ctx.close();
                await pair(browser, name, ionic, pairs);
            }
        }
    }
    await browser.close();
    server.close();

    const index = path.join(OUT, 'index.html');
    fs.writeFileSync(index, `<!doctype html><meta charset="utf-8"><title>Kitchen sink: Ionic | Avonic</title>
<style>body{font-family:sans-serif;background:#888;margin:16px}h2{color:#fff}img{max-width:100%}</style>
${pairs.map(p => `<h2 id="${p.name}">${p.name}</h2><img src="side/${path.basename(p.side)}">`).join('\n')}`);
    console.log(`\n${pairs.length} pairs: ${path.relative(ROOT, index)}`);
})().catch(e => { console.error(e); server.close(); process.exit(1); });

/** The overlays a section's openers open, in order: each element's data-opens. */
function openers(snippet) {
    return [...snippet.matchAll(/data-opens="([^"]+)"/g)].map(m => m[1]);
}

/** Puts Ionic's frame beside Avonic's of the same name, if there is one, and adds the pair to the index. */
async function pair(browser, name, ionic, pairs) {
    const avonic = path.join(OUT, 'avonic', `${name}.png`);
    if (!fs.existsSync(avonic)) { console.warn(`No Avonic frame for ${name}: ${avonic}`); return; }
    const side = path.join(OUT, 'side', `${name}.png`);
    await sideBySide(browser, ionic, avonic, side);
    pairs.push({ name, side });
    console.log(`${name}: ${path.relative(ROOT, side)}`);
}

// Ionic on the left, Avonic on the right, each at its own size (both are 2x), headed with its name, on grey.
async function sideBySide(browser, left, right, out) {
    const image = (file, name) => `<figure style="margin:0"><figcaption style="font:600 24px sans-serif;color:#fff;padding:4px 0">${name}</figcaption>` +
        `<img src="data:image/png;base64,${fs.readFileSync(file).toString('base64')}"></figure>`;
    const page = await browser.newPage({ viewport: { width: 1600, height: 400 } });
    await page.setContent(`<body style="margin:0;padding:8px;background:#888;display:inline-flex;gap:16px;align-items:flex-start">` +
        `${image(left, 'Ionic')}${image(right, 'Avonic')}</body>`);
    await page.evaluate(() => Promise.all([...document.images].map(i => i.decode().catch(() => {}))));
    await page.screenshot({ path: out, fullPage: true });
    await page.close();
}
