// Electron end-to-end runs. On Linux they run under xvfb (a stand-in for Windows; see
// docs/TEST-SONUCLARI.md for what this does NOT prove). On win32 and darwin Electron is started
// directly on the real desktop, without xvfb-run and without --no-sandbox; that branch has NOT
// been run on Windows or macOS yet. Expects a fresh `npm run build`. Usage: node scripts/e2e.mjs
//
// run 1  fresh data dir: first run, naming, care, accelerated life, screenshots, save, quit
// run 2  same data dir: identity, age, ledger, cups, droppings persisted; offline report present
// run 3  state.json corrupted on disk: recovery from state.prev.json with a Turkish notice
// run 4  simulated display changes through the test-only hook: bird stays inside, overlay recreated
//
// Writes .cache/e2e/summary.json; exit code 1 when any step or check failed.
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { run1, run2, run3, run4 } from '../tests/e2e/scenarios.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const outRoot = path.join(root, '.cache', 'e2e');
const isLinux = process.platform === 'linux';
const electronBin = isLinux ? path.join(root, 'node_modules', 'electron', 'dist', 'electron') : otherPlatformElectronBin();
const RUN_TIMEOUT_MS = 240_000;

/**
 * win32 / darwin (UNTESTED on those systems): the electron package records the binary's path
 * relative to node_modules/electron/dist in path.txt (electron.exe on Windows,
 * Electron.app/Contents/MacOS/Electron on macOS). Read it directly instead of require('electron'),
 * which would try to download a missing binary.
 */
function otherPlatformElectronBin() {
  const pkgDir = path.join(root, 'node_modules', 'electron');
  let rel = process.platform === 'win32' ? 'electron.exe' : 'Electron.app/Contents/MacOS/Electron';
  try {
    const recorded = readFileSync(path.join(pkgDir, 'path.txt'), 'utf8').trim();
    if (recorded) rel = recorded;
  } catch {
    // No path.txt: the install did not finish; the existence check below reports it.
  }
  return path.join(pkgDir, 'dist', rel);
}

if (!existsSync(path.join(root, 'dist', 'main', 'main.cjs'))) {
  console.error('dist/main/main.cjs yok: önce `npm run build`.');
  process.exit(2);
}
if (!isLinux && !existsSync(electronBin)) {
  console.error(`Electron ikili dosyası yok (${electronBin}): \`npx install-electron\` çalıştırın ya da node_modules/electron klasörünü silip \`npm install\` yapın.`);
  process.exit(2);
}
rmSync(outRoot, { recursive: true, force: true });
mkdirSync(outRoot, { recursive: true });
const dataDir = mkdtempSync(path.join(os.tmpdir(), 'papagan-e2e-'));

function runApp(label, scenario) {
  const out = path.join(outRoot, label);
  mkdirSync(out, { recursive: true });
  const scenarioPath = path.join(out, 'scenario.json');
  writeFileSync(scenarioPath, JSON.stringify(scenario, null, 2));
  const env = { ...process.env, PAPAGAN_DATA_DIR: dataDir, PAPAGAN_E2E: scenarioPath, PAPAGAN_E2E_OUT: out, PAPAGAN_EXPORT_PATH: path.join(out, 'export.json'), PAPAGAN_SEED: '51' };
  delete env.NODE_OPTIONS;
  delete env.ELECTRON_RUN_AS_NODE;
  // Linux: virtual screen + software WebGL, exactly as before. Other platforms (UNTESTED there):
  // the real desktop and the real GPU, so the windows appear on screen while the run lasts.
  const cmd = isLinux ? 'xvfb-run' : electronBin;
  const args = isLinux ? ['-a', '-s', '-screen 0 1600x900x24', electronBin, '--no-sandbox', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', root] : [root];
  const t0 = Date.now();
  const r = spawnSync(cmd, args, { env, encoding: 'utf8', timeout: RUN_TIMEOUT_MS });
  const log = `${r.stdout ?? ''}${r.stderr ?? ''}`;
  writeFileSync(path.join(out, 'app.log'), log);
  const resultFile = path.join(out, 'result.json');
  const result = existsSync(resultFile) ? JSON.parse(readFileSync(resultFile, 'utf8')) : null;
  const failedSteps = result ? result.results.filter((s) => !s.ok).map((s) => ({ i: s.i, step: s.step, info: s.info ?? s.error })) : [];
  const ok = r.status === 0 && result !== null && result.ok === true;
  const shots = readdirSync(out).filter((f) => f.endsWith('.png'));
  console.log(`[e2e] ${label}: ${ok ? 'GEÇTİ' : 'KALDI'} (çıkış ${r.status ?? r.signal}, ${result ? result.steps : 0} adım, ${((Date.now() - t0) / 1000).toFixed(1)} s, ${shots.length} ekran görüntüsü)`);
  for (const f of failedSteps) console.log(`        adım ${f.i}: ${JSON.stringify(f.step).slice(0, 90)} -> ${JSON.stringify(f.info).slice(0, 240)}`);
  if (!result) console.log(log.split('\n').slice(-25).join('\n'));
  return { label, ok, exit: r.status, signal: r.signal, wallS: (Date.now() - t0) / 1000, result, failedSteps, shots };
}

const probeOf = (run, label) => run.result?.results.find((s) => s.step.probe === label)?.info?.probe ?? null;
const stepInfo = (run, key) => run.result?.results.find((s) => key in s.step)?.info ?? null;
const checks = [];
const check = (name, ok, detail) => {
  checks.push({ name, ok: !!ok, detail });
  console.log(`[e2e]   ${ok ? 'tamam' : 'HATA '} ${name}${detail === undefined ? '' : `: ${JSON.stringify(detail)}`}`);
};

const runs = [];
const r1 = runApp('run1', run1());
runs.push(r1);
const final1 = probeOf(r1, 'final');
check('run1 sonunda state.json ve state.prev.json var', existsSync(path.join(dataDir, 'save', 'state.json')) && existsSync(path.join(dataDir, 'save', 'state.prev.json')));

// The app stays closed for a while between run 1 and run 2: that is the closed time the offline
// policy must account for.
const CLOSED_MS = 5000;
Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, CLOSED_MS);
let final2 = null;
if (final1) {
  const r2 = runApp('run2', run2(final1));
  runs.push(r2);
  final2 = probeOf(r2, 'final');
  check('run2 kapalı kalınan süreyi gördü (>= 5 s)', (final2?.offline?.elapsedRealS ?? 0) >= CLOSED_MS / 1000, final2?.offline?.elapsedRealS);
} else check('run2 atlandı (run1 son değerleri yok)', false);

// Corrupt the main file the way a crash or a disk error would.
const mainFile = path.join(dataDir, 'save', 'state.json');
writeFileSync(mainFile, '{"app":"papagan","schemaVersion":1,"state":{"bozuk');
const r3 = runApp('run3', run3(final1?.state.name ?? 'Zeytin'));
runs.push(r3);
const corrupt = readdirSync(path.join(dataDir, 'save')).filter((f) => f.includes('.corrupt-'));
check('bozuk dosya .corrupt-<zaman> olarak kenara alındı', corrupt.length >= 1, corrupt);
check('run3 sonrası state.json yeniden geçerli JSON', (() => { try { return JSON.parse(readFileSync(mainFile, 'utf8')).app === 'papagan'; } catch { return false; } })());

const r4 = runApp('run4', run4());
runs.push(r4);
rmSync(dataDir, { recursive: true, force: true });

const pick = (p) => (p ? { name: p.state.name, ageDays: p.state.ageDays, mass: p.state.mass, foodInG: p.state.ledger.foodInG, drinkInMl: p.state.ledger.drinkInMl, droppingsLedger: p.state.ledger.droppings, cupFoodG: p.cup.foodG, cupWaterMl: p.cup.waterMl, droppingsOnScreen: p.droppings, saves: p.saves, overlays: p.overlays.stats, events: p.events } : null);
const waits = (run) => (run.result?.results ?? []).filter((s) => 'waitEvent' in s.step || 'waitBehaviour' in s.step).map((s) => ({ wait: s.step.waitEvent ?? s.step.waitBehaviour, ok: s.ok, simS: s.info?.simS, first: s.info?.first ?? null }));
const shots = (run) => (run.result?.results ?? []).filter((s) => 'screenshot' in s.step).map((s) => ({ name: s.step.screenshot, ...s.info }));
const summary = {
  ok: runs.every((r) => r.ok) && checks.every((c) => c.ok),
  runs: runs.map((r) => ({ label: r.label, ok: r.ok, exit: r.exit, wallS: r.wallS, steps: r.result?.steps ?? 0, failedSteps: r.failedSteps })),
  checks,
  run1: { waits: waits(r1), final: pick(final1), screenshots: shots(r1), export: stepInfo(r1, 'save') ? 'ok' : null },
  run2: { final: pick(final2), offline: runs[1]?.result?.final?.offline ?? null },
  run3: { load: runs.find((r) => r.label === 'run3')?.result?.final?.load ?? null, noticesTr: runs.find((r) => r.label === 'run3')?.result?.final?.noticesTr ?? null },
  run4: { overlays: runs.find((r) => r.label === 'run4')?.result?.final?.overlays ?? null, bird: (() => { const b = probeOf(r4, 'final')?.bird; return b ? { room: b.room, x: b.x, y: b.y, mode: b.mode, insideRoom: b.insideRoom } : null; })() },
};
writeFileSync(path.join(outRoot, 'summary.json'), JSON.stringify(summary, null, 2));
console.log(`[e2e] ${summary.ok ? 'HEPSİ GEÇTİ' : 'BAŞARISIZ'}: ${runs.filter((r) => r.ok).length}/${runs.length} çalıştırma, ${checks.filter((c) => c.ok).length}/${checks.length} dosya kontrolü. Özet: ${path.relative(root, path.join(outRoot, 'summary.json'))}`);
process.exit(summary.ok ? 0 : 1);
