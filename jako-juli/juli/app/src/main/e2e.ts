/**
 * Self-driving end-to-end harness: with PAPAGAN_E2E=<scenario.json> the app runs the scenario
 * without human input and writes PAPAGAN_E2E_OUT/result.json (every step's outcome and numbers).
 */
import { app, BrowserWindow } from 'electron';
import type { NativeImage } from 'electron';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import type { SimEvent } from '../core/types';
import type { Shell } from './app';
import type { Scenario, Step } from './logic/e2eScenario';
import { evalAssert, parseScenario } from './logic/e2eScenario';
import { validateTab } from './logic/validate';
import { securityStats } from './security';

interface StepResult {
  i: number;
  step: Step;
  ok: boolean;
  ms: number;
  info?: unknown;
  error?: string;
}

const sleep = (ms: number): Promise<void> => new Promise((r) => setTimeout(r, ms));
/** Sim seconds simulated per chunk while waiting; the app keeps serving its windows in between. */
const WAIT_CHUNK_S = 15;

export class E2ERunner {
  private readonly results: StepResult[] = [];
  private readonly eventCounts: Record<string, number> = {};
  private readonly started = Date.now();

  constructor(
    private readonly shell: Shell,
    private readonly scenarioPath: string,
    private readonly outDir: string,
  ) {
    mkdirSync(outDir, { recursive: true });
    shell.host.observe((events) => {
      for (const e of events) this.eventCounts[e.type] = (this.eventCounts[e.type] ?? 0) + 1;
    });
  }

  /** Everything an assertion may look at. */
  probe(): Record<string, unknown> {
    const s = this.shell.host.snapshot();
    const st = this.shell.host.getState();
    const room = s.rooms.find((r) => r.key === s.bird.room);
    const food = s.props.find((p) => p.kind === 'foodCup');
    const water = s.props.find((p) => p.kind === 'waterCup');
    return {
      snapshot: s,
      bird: { ...s.bird, roomExists: room !== undefined, insideRoom: !!room && s.bird.x >= 0 && s.bird.x <= room.widthDip && s.bird.y >= 0 && s.bird.y <= room.heightDip },
      state: { name: st.identity.name, named: st.identity.named, seed: st.identity.seed, ageDays: s.signals.ageDays, simTimeMs: st.simTimeMs, speed: st.speed, paused: st.paused, ledger: st.bio.ledger, mass: s.signals.mass },
      cup: {
        foodG: (food?.food ?? []).reduce((a, p) => a + p.grams, 0),
        foodItems: food?.food ?? [],
        waterMl: water?.waterMl ?? null,
        waterContaminated: water?.contaminated === true,
      },
      droppings: s.droppings.length,
      firstRun: this.shell.startInfo.firstRun,
      load: this.shell.startInfo.load,
      offline: this.shell.host.offlineReport,
      noticesTr: this.shell.host.noticesTr,
      overlays: { stats: { ...this.shell.overlays.stats }, windows: this.shell.overlays.info() },
      panel: { open: this.shell.panel.window !== null, loaded: this.shell.panel.isLoaded() },
      tray: { available: this.shell.tray.available, labels: this.shell.tray.labels() },
      settings: this.shell.settings,
      security: { ...securityStats },
      saves: { ...this.shell.host.stats },
      events: { ...this.eventCounts },
      rendererLog: this.shell.rendererLog.slice(-20),
    };
  }

  async run(): Promise<void> {
    let scenario: Scenario;
    try {
      scenario = parseScenario(readFileSync(this.scenarioPath, 'utf8'));
    } catch (err) {
      this.finish('senaryo okunamadı', String(err));
      app.exit(2);
      return;
    }
    await sleep(1500); // let the windows load once
    for (const [i, step] of scenario.steps.entries()) {
      const t0 = Date.now();
      const r: StepResult = { i: i + 1, step, ok: false, ms: 0 };
      try {
        if ('quit' in step) {
          r.ok = true;
          r.ms = Date.now() - t0;
          this.results.push(r);
          this.finish(scenario.name);
          app.quit();
          return;
        }
        const out = await this.exec(step);
        r.ok = out.ok;
        r.info = out.info;
      } catch (err) {
        r.error = err instanceof Error ? `${err.message}` : String(err);
      }
      r.ms = Date.now() - t0;
      this.results.push(r);
      console.log(`[e2e] ${r.ok ? 'OK  ' : 'FAIL'} ${r.i} ${JSON.stringify(step).slice(0, 100)} ${r.ok ? '' : JSON.stringify(r.info ?? r.error).slice(0, 300)}`);
    }
    this.finish(scenario.name);
    app.quit();
  }

  private finish(name: string, error?: string): void {
    const ok = !error && this.results.every((r) => r.ok);
    const summary = { scenario: name, ok, error, steps: this.results.length, failed: this.results.filter((r) => !r.ok).map((r) => r.i), wallMs: Date.now() - this.started, final: this.safeProbeSummary() };
    writeFileSync(path.join(this.outDir, 'result.json'), JSON.stringify({ ...summary, results: this.results }, null, 2));
  }

  private safeProbeSummary(): unknown {
    try {
      const p = this.probe();
      delete p.snapshot;
      return p;
    } catch (err) {
      return String(err);
    }
  }

  private async exec(step: Step): Promise<{ ok: boolean; info?: unknown }> {
    const host = this.shell.host;
    if ('command' in step) {
      const r = host.command(step.command);
      return { ok: r.ok === (step.expectOk !== false), info: r };
    }
    if ('setSpeed' in step) {
      const r = host.command({ type: 'setSpeed', speed: step.setSpeed });
      return { ok: r.ok, info: r };
    }
    if ('waitEvent' in step) return this.waitFor(step.timeoutSimS, step.count ?? 1, (e) => e.type === step.waitEvent);
    if ('waitBehaviour' in step) {
      if (host.snapshot().behaviour.id === step.waitBehaviour) return { ok: true, info: { simS: 0, already: true } };
      return this.waitFor(step.timeoutSimS, 1, (e) => e.type === 'behaviour' && e.id === step.waitBehaviour, () => host.snapshot().behaviour.id === step.waitBehaviour);
    }
    if ('advanceSimS' in step) {
      let left = step.advanceSimS;
      while (left > 0) {
        const chunk = Math.min(left, step.coarse ? 600 : 60);
        host.advanceSim(chunk, step.coarse === true);
        left -= chunk;
        await sleep(0);
      }
      return { ok: true, info: { simTimeMs: host.getState().simTimeMs } };
    }
    if ('waitMs' in step) {
      await sleep(step.waitMs);
      return { ok: true };
    }
    if ('openPanel' in step) {
      this.shell.openPanel(validateTab(step.openPanel));
      const loaded = await this.until(() => this.shell.panel.isLoaded(), 15_000);
      await sleep(1200);
      return { ok: loaded };
    }
    if ('screenshot' in step) return this.screenshot(step.screenshot);
    if ('assert' in step) {
      const r = evalAssert(this.probe(), step.assert);
      return { ok: r.ok, info: { actual: r.actual } };
    }
    if ('probe' in step) {
      const p = this.probe();
      delete p.snapshot;
      return { ok: true, info: { label: step.probe, probe: p } };
    }
    if ('setDisplays' in step) {
      const before = this.shell.overlays.stats.created;
      this.shell.applyDisplays(step.setDisplays, step.primaryId);
      const loaded = await this.until(() => this.shell.overlays.info().every((w) => w.loaded) && this.shell.overlays.stats.created > before, 15_000);
      await sleep(1500);
      return { ok: loaded, info: { overlays: this.shell.overlays.info(), rooms: this.shell.host.snapshot().rooms } };
    }
    if ('securityProbe' in step) return this.securityProbe();
    if ('save' in step) {
      const ok = host.save('e2e', true);
      return { ok, info: { ledger: host.getState().bio.ledger } };
    }
    return { ok: false, info: 'unhandled step' };
  }

  /** Tries to leave the sandbox from the panel page and from a throwaway window; all must fail. */
  private async securityProbe(): Promise<{ ok: boolean; info: unknown }> {
    const panel = this.shell.panel.window;
    if (!panel) return { ok: false, info: 'panel kapalı' };
    const before = { ...securityStats };
    const js = (code: string): Promise<unknown> => panel.webContents.executeJavaScript(code, true) as Promise<unknown>;
    const fetchResult = await js(`fetch('https://example.com/').then(() => 'ulaştı', (e) => 'engellendi: ' + e.message)`);
    const media = await js(`navigator.mediaDevices.getUserMedia({ audio: true, video: true }).then(() => 'izin verildi', (e) => 'reddedildi: ' + e.name)`);
    const geo = await js(`new Promise((r) => navigator.geolocation.getCurrentPosition(() => r('izin verildi'), (e) => r('reddedildi: ' + e.code), { timeout: 3000 }))`);
    const opened = await js(`window.open('https://example.com/') === null ? 'engellendi' : 'açıldı'`);
    await js(`location.href = 'https://example.com/'; 'denendi'`);
    await sleep(500);
    const panelUrl = panel.webContents.getURL();
    const probe = new BrowserWindow({ show: false, webPreferences: { sandbox: true, contextIsolation: true } });
    let direct: string;
    try {
      await probe.loadURL('https://example.com/');
      direct = 'ulaştı';
    } catch (err) {
      direct = `engellendi: ${err instanceof Error ? err.message.slice(0, 80) : String(err)}`;
    } finally {
      probe.destroy();
    }
    const after = { ...securityStats };
    const info = { fetch: fetchResult, media, geolocation: geo, windowOpen: opened, panelUrlAfterNavigation: panelUrl, directLoad: direct, before, after };
    const ok =
      String(fetchResult).startsWith('engellendi') &&
      String(media).startsWith('reddedildi') &&
      String(geo).startsWith('reddedildi') &&
      opened === 'engellendi' &&
      panelUrl.startsWith('app://papagan/') &&
      direct.startsWith('engellendi') &&
      after.blockedRequests > before.blockedRequests;
    return { ok, info };
  }

  private async until(cond: () => boolean, timeoutMs: number): Promise<boolean> {
    const end = Date.now() + timeoutMs;
    while (Date.now() < end) {
      if (cond()) return true;
      await sleep(100);
    }
    return cond();
  }

  /** Simulates in chunks until `count` matching events were seen (or `state()` holds). */
  private async waitFor(timeoutSimS: number, count: number, match: (e: SimEvent) => boolean, state?: () => boolean): Promise<{ ok: boolean; info: unknown }> {
    const seen: SimEvent[] = [];
    const off = this.shell.host.observe((events) => {
      for (const e of events) if (match(e)) seen.push(e);
    });
    let simS = 0;
    try {
      while (simS < timeoutSimS && seen.length < count && !(state && state())) {
        const chunk = Math.min(WAIT_CHUNK_S, timeoutSimS - simS);
        this.shell.host.advanceSim(chunk, false);
        simS += chunk;
        await sleep(0);
      }
    } finally {
      off();
    }
    const ok = seen.length >= count || (state !== undefined && state());
    return { ok, info: { simS, seen: seen.length, first: seen[0] ?? null, behaviour: this.shell.host.snapshot().behaviour } };
  }

  private async screenshot(name: string): Promise<{ ok: boolean; info: unknown }> {
    await sleep(600);
    const info: Record<string, unknown> = {};
    const overlay = await this.shell.overlays.capture();
    if (overlay) info.overlay = this.writePng(overlay, `${name}-overlay.png`, true);
    const panel = this.shell.panel.window ? await this.shell.panel.capture() : null;
    if (panel) info.panel = this.writePng(panel, `${name}-panel.png`, false);
    const ov = info.overlay as { opaquePixels?: number } | undefined;
    return { ok: !!overlay && (ov?.opaquePixels ?? 0) > 0, info };
  }

  private writePng(img: NativeImage, file: string, alphaStats: boolean): Record<string, unknown> {
    const size = img.getSize();
    const full = path.join(this.outDir, file);
    writeFileSync(full, img.toPNG());
    const out: Record<string, unknown> = { file: full, width: size.width, height: size.height };
    if (alphaStats) {
      const bmp = img.toBitmap();
      let transparent = 0;
      let opaque = 0;
      for (let i = 3; i < bmp.length; i += 4) {
        const a = bmp[i] ?? 0;
        if (a === 0) transparent++;
        else if (a === 255) opaque++;
      }
      const n = bmp.length / 4;
      out.transparentFrac = n > 0 ? transparent / n : 0;
      out.opaquePixels = opaque;
    }
    return out;
  }
}
