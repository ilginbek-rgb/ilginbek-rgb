// Screenshots and a UI smoke test of the care / status panel with the in-memory mock bridge.
//
// Builds, serves dist/ on localhost, opens the panel in Playwright Chromium and writes PNGs of the
// naming step and of every tab (light at 420 / 640 / 900 px, dark at 640 px) to
// .cache/shots/panel/. Along the way it drives add-food, refill, clean, speed, pause, naming and the
// confirmation dialogs through the UI and asserts that the mock state changed. Exit code 1 on a
// failed assertion or a console error.
//
// Usage: node scripts/shots-panel.mjs [--no-build]
import { spawnSync } from 'node:child_process';
import { createReadStream, existsSync, mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import http from 'node:http';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dist = path.join(root, 'dist');
const outDir = path.join(root, '.cache', 'shots', 'panel');
const args = process.argv.slice(2);
const MIME = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.map': 'application/json' };
const TABS = ['bakim', 'durum', 'besinler', 'kayit', 'hakkinda'];
const WIDTHS = [420, 640, 900];

if (!args.includes('--no-build')) {
  const r = spawnSync(process.execPath, [path.join(root, 'scripts', 'build.mjs')], { stdio: 'inherit', cwd: root });
  if (r.status !== 0) process.exit(r.status ?? 1);
}
if (!existsSync(path.join(dist, 'renderer', 'panel', 'main.js'))) {
  console.error('[shots-panel] dist/renderer/panel/main.js yok; önce derleyin.');
  process.exit(1);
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

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

rmSync(outDir, { recursive: true, force: true });
mkdirSync(outDir, { recursive: true });

const server = await serve();
const base = `http://127.0.0.1:${server.address().port}/renderer/panel/index.html`;
const browser = await chromium.launch();
const report = { shots: [], checks: [], consoleErrors: [], overflow: [] };
let failed = false;

function check(name, ok, detail = '') {
  report.checks.push({ name, ok, detail });
  console.log(`${ok ? 'OK  ' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
  if (!ok) failed = true;
}

async function newPage(width, colorScheme = 'light', height = 900) {
  const context = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: 1, colorScheme, locale: 'tr-TR', timezoneId: 'Europe/Istanbul' });
  const page = await context.newPage();
  page.on('console', (m) => {
    if (m.type() === 'error' || m.type() === 'warning') report.consoleErrors.push(`[${width} ${colorScheme}] ${m.type()}: ${m.text()}`);
  });
  page.on('pageerror', (e) => report.consoleErrors.push(`[${width} ${colorScheme}] pageerror: ${e.message}`));
  return page;
}

const mockState = (page) => page.evaluate(() => JSON.parse(JSON.stringify(window.__papaganPanelMock.state)));
const settle = (page) => page.waitForTimeout(350);

async function shot(page, name, fullPage = true) {
  const file = path.join(outDir, `${name}.png`);
  await page.screenshot({ path: file, fullPage });
  report.shots.push(`${name}.png`);
}

async function noHorizontalOverflow(page, label) {
  const o = await page.evaluate(() => ({ sw: document.documentElement.scrollWidth, cw: document.documentElement.clientWidth }));
  if (o.sw > o.cw + 1) report.overflow.push(`${label}: scrollWidth ${o.sw} > ${o.cw}`);
}

/* ---- 1. no naming step: an unnamed bird shows the tabs at once ---- */
{
  const page = await newPage(640);
  await page.goto(`${base}?mock=manual&named=0`);
  await page.getByRole('tablist').waitFor();
  check('unnamed: tabs visible', await page.getByRole('tablist').isVisible());
  check('unnamed: header shows the species word', (await page.locator('.app-title').textContent()) === 'Papağan');
  await shot(page, 'unnamed-640');
  await page.context().close();
}

/* ---- 2. care actions through the UI ---- */
{
  const page = await newPage(640);
  await page.goto(`${base}?mock=manual#bakim`);
  await page.getByRole('tab', { name: 'Bakım' }).waitFor();
  const before = await mockState(page);
  const total = (s) => s.food.reduce((a, f) => a + f.grams, 0);

  await page.getByLabel('Besin', { exact: true }).selectOption('apple');
  await page.getByLabel('Miktar (g)', { exact: true }).fill('');
  await page.getByRole('button', { name: '10 g' }).click();
  await page.getByRole('button', { name: 'Kaba ekle' }).click();
  await settle(page);
  let st = await mockState(page);
  const apple = st.food.find((f) => f.foodId === 'apple');
  check('add-food: 10 g apple in the cup', apple?.grams === 10 && Math.abs(total(st) - total(before) - 10) < 1e-9, `total ${total(before)} -> ${total(st)}`);
  const listText = await page.locator('.cup-list').textContent();
  check('add-food: cup list shows Elma', listText.includes('Elma'), listText);

  await page.getByLabel('Miktar (g)', { exact: true }).fill('100');
  await page.getByRole('button', { name: 'Kaba ekle' }).click();
  const capErr = await page.locator('.status-line[data-kind="error"]').first().textContent();
  check('add-food: over capacity refused in the UI', capErr.startsWith('Kapta yalnızca'), capErr);
  check('add-food: refused amount not sent', total(await mockState(page)) === total(st));

  await page.getByRole('button', { name: 'Suyu tazele' }).click();
  await settle(page);
  st = await mockState(page);
  check('refill: water cup full', st.waterMl === 250, `${before.waterMl} -> ${st.waterMl}`);

  check('clean: droppings present before', before.droppings.length > 0, String(before.droppings.length));
  await page.getByRole('button', { name: 'Hepsini temizle' }).click();
  await settle(page);
  st = await mockState(page);
  check('clean: all droppings removed', st.droppings.length === 0);
  check('clean: button disabled when nothing to clean', await page.getByRole('button', { name: 'Hepsini temizle' }).isDisabled());

  await page.getByLabel('Ekrandaki boyu (gagadan kuyruğa)', { exact: true }).fill('180');
  await page.getByLabel('Ekrandaki boyu (gagadan kuyruğa)', { exact: true }).dispatchEvent('change');
  await settle(page);
  check('size: setBirdSize applied', (await mockState(page)).birdLengthDip === 180);

  check('no bring-home button (removed 11 Dec 2026)', (await page.getByRole('button', { name: 'Papağanı yuvasına getir' }).count()) === 0);
  await shot(page, 'bakim-after-actions-640');

  // Empty cup goes through a confirmation dialog.
  await page.getByRole('button', { name: 'Kabı boşalt' }).click();
  await page.getByRole('dialog').waitFor();
  await shot(page, 'bakim-empty-dialog-640', false);
  await page.getByRole('button', { name: 'Boşalt', exact: true }).click();
  await settle(page);
  check('empty cup: emptied after confirm', (await mockState(page)).food.length === 0);

  /* status tab: speed, pause, live values */
  await page.getByRole('tab', { name: 'Durum' }).click();
  await page.getByLabel('×10', { exact: true }).check();
  await settle(page);
  check('speed: x10 applied', (await mockState(page)).speed === 10);
  await page.getByRole('button', { name: 'Duraklat' }).click();
  await settle(page);
  check('pause: paused', (await mockState(page)).paused === true);
  check('pause: button shows Devam et', await page.getByRole('button', { name: 'Devam et' }).isVisible());
  await page.getByRole('button', { name: 'Devam et' }).click();
  await settle(page);
  const rowBox = async () => page.locator('.vitals-group tr').nth(3).boundingBox();
  const massCell = page.locator('.vitals-group td.v').nth(2);
  const m0 = await massCell.textContent();
  const b0 = await rowBox();
  for (let i = 0; i < 40; i++) await page.evaluate(() => window.__papaganPanelMock.step());
  await settle(page);
  const m1 = await massCell.textContent();
  const b1 = await rowBox();
  check('vitals: values update live', m0 !== m1, `${m0} -> ${m1}`);
  check('vitals: rows do not move on update', b0 && b1 && b0.y === b1.y && b0.height === b1.height);

  /* keyboard: arrow keys move between tabs */
  await page.getByRole('tab', { name: 'Durum' }).focus();
  await page.keyboard.press('ArrowRight');
  check('keyboard: ArrowRight selects Besinler', (await page.getByRole('tab', { name: 'Besinler' }).getAttribute('aria-selected')) === 'true');
  check('routing: hash follows the tab', (await page.evaluate(() => location.hash)) === '#besinler');
  await page.evaluate(() => (location.hash = '#hakkinda'));
  await settle(page);
  check('routing: hashchange selects Hakkında', (await page.getByRole('tab', { name: 'Hakkında' }).getAttribute('aria-selected')) === 'true');

  /* about: parameter search */
  await page.getByLabel('Ara', { exact: true }).fill('uyku');
  await settle(page);
  const counted = await page.locator('.param-count').textContent();
  check('params: search filters rows', /^\d+ \/ \d+ parametre/.test(counted) && !counted.startsWith('0 '), counted);
  await page.getByLabel('Durum etiketi', { exact: true }).selectOption('K-zayif');
  await shot(page, 'hakkinda-search-640');
  await page.getByLabel('Ara', { exact: true }).fill('');
  await page.getByLabel('Durum etiketi', { exact: true }).selectOption('all');

  /* save tab: restore dialog, policy, lights, double confirmation for delete */
  await page.getByRole('tab', { name: 'Kayıt' }).click();
  await page.getByRole('button', { name: /yedeğini geri yükle/ }).first().waitFor();
  await page.getByRole('button', { name: /yedeğini geri yükle/ }).first().click();
  await page.getByRole('dialog').waitFor();
  await shot(page, 'kayit-restore-dialog-640', false);
  await page.getByRole('dialog').getByRole('button', { name: 'Geri yükle' }).click();
  await settle(page);
  check('restore: restoreBackup called after confirm', (await mockState(page)).restored.length === 1);

  await page.getByLabel('Gerçeğe yakın', { exact: true }).check();
  await settle(page);
  check('offline policy: nearReal applied', (await mockState(page)).offlinePolicy === 'nearReal');
  await page.getByLabel('Işıklar açılır', { exact: true }).selectOption('8');
  await page.getByLabel('Işıklar kapanır', { exact: true }).selectOption('21');
  await page.getByRole('button', { name: 'Uygula' }).click();
  await settle(page);
  const lights = await mockState(page);
  check('lights: setLights applied', lights.lightsOnHour === 8 && lights.lightsOffHour === 21);

  await page.getByRole('button', { name: 'Kaydı dışa aktar' }).click();
  await settle(page);
  check('export: exportSave called', (await mockState(page)).exports === 1);

  await page.getByRole('button', { name: 'Bütün verileri sil' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Devam et' }).click();
  await page.getByRole('dialog').getByText('Son onay').waitFor();
  const finalBtn = page.getByRole('dialog').getByRole('button', { name: 'Kalıcı olarak sil' });
  check('delete: second confirm disabled until SİL typed', await finalBtn.isDisabled());
  await page.getByRole('dialog').getByRole('textbox').fill('sil');
  await shot(page, 'kayit-delete-dialog-640', false);
  check('delete: enabled after typing', await finalBtn.isEnabled());
  await page.getByRole('dialog').getByRole('button', { name: 'Vazgeç' }).click();
  await settle(page);
  check('delete: cancelled, nothing deleted', (await mockState(page)).deleted === false);
  await page.context().close();
}

/* ---- 3. every tab at every width (light) and in dark mode ---- */
for (const [width, scheme] of [...WIDTHS.map((w) => [w, 'light']), [640, 'dark']]) {
  const page = await newPage(width, scheme);
  await page.goto(`${base}?mock=manual#bakim`);
  await page.getByRole('tab', { name: 'Bakım' }).waitFor();
  for (const tab of TABS) {
    await page.evaluate((t) => (location.hash = `#${t}`), tab);
    await settle(page);
    await noHorizontalOverflow(page, `${tab}-${width}-${scheme}`);
    await shot(page, `${tab}-${width}${scheme === 'dark' ? '-dark' : ''}`);
  }
  await page.context().close();
}

check('no console errors or warnings', report.consoleErrors.length === 0, report.consoleErrors.join(' | '));
check('no horizontal page overflow', report.overflow.length === 0, report.overflow.join(' | '));
writeFileSync(path.join(outDir, 'report.json'), JSON.stringify(report, null, 2));
await browser.close();
server.close();
console.log(`[shots-panel] ${report.shots.length} PNG -> ${path.relative(root, outDir)}; ${report.checks.filter((c) => !c.ok).length} başarısız kontrol`);
process.exit(failed ? 1 : 0);
