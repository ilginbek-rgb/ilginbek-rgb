// Screenshots of the overlay dev page for visual review.
//
// Builds, serves dist/ on localhost, opens the overlay in Playwright Chromium (software WebGL)
// with the fixture bridge, and writes PNGs of every named still plus a frame sequence of one
// flight into .cache/shots/overlay/: once on a mid-grey page, once with a transparent
// background (omitBackground) so transparency can be checked.
//
// Usage: node scripts/shots-overlay.mjs [--no-build] [--only name1,name2]
import { spawnSync } from 'node:child_process';
import { createReadStream, existsSync, mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import http from 'node:http';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dist = path.join(root, 'dist');
const outDir = path.join(root, '.cache', 'shots', 'overlay');
const args = process.argv.slice(2);
const onlyArg = args.includes('--only') ? args[args.indexOf('--only') + 1] : null;
const only = onlyArg ? new Set(onlyArg.split(',')) : null;

const VIEW = { width: 1280, height: 720 };
const MIME = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.map': 'application/json' };

if (!args.includes('--no-build')) {
  const r = spawnSync(process.execPath, [path.join(root, 'scripts', 'build.mjs')], { stdio: 'inherit', cwd: root });
  if (r.status !== 0) process.exit(r.status ?? 1);
}

function serve() {
  const server = http.createServer((req, res) => {
    const url = new URL(req.url ?? '/', 'http://localhost');
    const file = path.normalize(path.join(dist, decodeURIComponent(url.pathname)));
    if (!file.startsWith(dist) || !existsSync(file) || !statSync(file).isFile()) {
      res.writeHead(404).end('not found');
      return;
    }
    res.writeHead(200, { 'content-type': MIME[path.extname(file)] ?? 'application/octet-stream', 'cache-control': 'no-store' });
    createReadStream(file).pipe(res);
  });
  return new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve(server)));
}

/** Decode a PNG in a blank page and report how much of it is fully transparent / opaque. */
async function alphaStats(page, pngBuffer) {
  return page.evaluate(async (b64) => {
    const img = new Image();
    img.src = `data:image/png;base64,${b64}`;
    await img.decode();
    const c = document.createElement('canvas');
    c.width = img.width;
    c.height = img.height;
    const g = c.getContext('2d');
    g.drawImage(img, 0, 0);
    const d = g.getImageData(0, 0, c.width, c.height).data;
    let clear = 0;
    let solid = 0;
    for (let i = 3; i < d.length; i += 4) {
      if (d[i] === 0) clear++;
      else if (d[i] === 255) solid++;
    }
    const n = d.length / 4;
    return { width: c.width, height: c.height, transparent: clear / n, opaque: solid / n, cornerAlpha: [d[3], d[(c.width - 1) * 4 + 3]] };
  }, pngBuffer.toString('base64'));
}

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

rmSync(outDir, { recursive: true, force: true });
mkdirSync(path.join(outDir, 'grey'), { recursive: true });
mkdirSync(path.join(outDir, 'transparent'), { recursive: true });
mkdirSync(path.join(outDir, 'flight'), { recursive: true });
mkdirSync(path.join(outDir, 'closeup'), { recursive: true });

const server = await serve();
const port = server.address().port;
const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const report = { stills: {}, flightFrames: 0, consoleErrors: [], transparency: {} };
let failed = false;
try {
  const ctx = await browser.newContext({ viewport: VIEW, deviceScaleFactor: 1 });
  const tools = await ctx.newPage();
  const open = async (grey) => {
    const page = await ctx.newPage();
    page.on('console', (m) => { if (m.type() === 'error') report.consoleErrors.push(m.text()); });
    page.on('pageerror', (e) => report.consoleErrors.push(String(e)));
    await page.goto(`http://127.0.0.1:${port}/renderer/overlay/index.html?mock=manual${grey ? '&bg=grey' : ''}`);
    await page.waitForFunction(() => !!window.__papaganDev, null, { timeout: 20000 });
    return page;
  };
  const grey = await open(true);
  const clear = await open(false);

  const stills = (await grey.evaluate(() => window.__papaganDev.stills)).filter((n) => !only || only.has(n));
  for (const name of stills) {
    for (const [kind, page] of [['grey', grey], ['transparent', clear]]) {
      const ok = await page.evaluate((n) => window.__papaganDev.showStill(n), name);
      if (!ok) throw new Error(`unknown still ${name}`);
      const png = await page.screenshot({ omitBackground: kind === 'transparent' });
      writeFileSync(path.join(outDir, kind, `${name}.png`), png);
      if (kind === 'transparent') report.transparency[name] = await alphaStats(tools, png);
      if (kind === 'grey') {
        // Close-up around the bird at 3x for judging the model itself.
        const box = await page.evaluate(() => {
          const c = window.__papaganDev.birdCircles();
          if (c.length === 0) return null;
          const x0 = Math.min(...c.map((k) => k.x - k.r));
          const x1 = Math.max(...c.map((k) => k.x + k.r));
          const y0 = Math.min(...c.map((k) => k.y - k.r));
          const y1 = Math.max(...c.map((k) => k.y + k.r));
          return { cx: (x0 + x1) / 2, cy: (y0 + y1) / 2 };
        });
        report.stills[name] = box;
      }
    }
  }

  // Close-ups: same stills rendered at deviceScaleFactor 3 and cropped around the bird.
  const zoomCtx = await browser.newContext({ viewport: VIEW, deviceScaleFactor: 3 });
  const zoom = await zoomCtx.newPage();
  await zoom.goto(`http://127.0.0.1:${port}/renderer/overlay/index.html?mock=manual&bg=grey`);
  await zoom.waitForFunction(() => !!window.__papaganDev, null, { timeout: 20000 });
  for (const name of stills) {
    await zoom.evaluate((n) => window.__papaganDev.showStill(n), name);
    const box = report.stills[name];
    if (!box) continue;
    const w = 300;
    const h = 260;
    const x = Math.min(VIEW.width - w, Math.max(0, box.cx - w / 2));
    const y = Math.min(VIEW.height - h, Math.max(0, box.cy - h / 2));
    await zoom.screenshot({ path: path.join(outDir, 'closeup', `${name}.png`), clip: { x, y, width: w, height: h } });
  }
  await zoomCtx.close();

  if (!only) {
    // One complete flight (crouch, take-off, cruise, flare, touchdown) at 30 frames per second.
    const [t0, t1] = await grey.evaluate(() => window.__papaganDev.flightSpan);
    let i = 0;
    for (let t = t0; t <= t1 + 1e-6; t += 1 / 30) {
      await grey.evaluate((time) => window.__papaganDev.showTime(time), t);
      await grey.screenshot({ path: path.join(outDir, 'flight', `flight-${String(i).padStart(3, '0')}.png`) });
      i++;
    }
    report.flightFrames = i;
  }
} catch (err) {
  failed = true;
  console.error(err);
} finally {
  await browser.close();
  server.close();
}

writeFileSync(path.join(outDir, 'report.json'), JSON.stringify(report, null, 2));
const t = Object.values(report.transparency);
const minClear = t.length ? Math.min(...t.map((s) => s.transparent)) : 0;
const badCorners = t.filter((s) => s.cornerAlpha.some((a) => a !== 0)).length;
console.log(`[shots] ${Object.keys(report.stills).length} kare, ${report.flightFrames} uçuş karesi -> ${path.relative(root, outDir)}`);
console.log(`[shots] saydam piksel oranı en az ${(minClear * 100).toFixed(1)} %, saydam olmayan köşe: ${badCorners}`);
if (report.consoleErrors.length) console.log(`[shots] konsol hataları:\n  ${report.consoleErrors.join('\n  ')}`);
if (failed || report.consoleErrors.length || badCorners > 0 || (t.length > 0 && minClear < 0.5)) process.exit(1);
