import { existsSync, mkdtempSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import type { SimEvent, Snapshot } from '../../src/core/types';
import type { World } from '../../src/core/world/world';
import { SimHost } from '../../src/main/host';
import { AutosaveThrottle } from '../../src/main/logic/autosave';
import { closedTimeMs, GAP_MS, MAX_STEP_MS, planDelta, snapshotIntervalMs } from '../../src/main/logic/hostClock';

const ROOMS = [{ key: '1', widthDip: 1600, heightDip: 900, primary: true }];
const EPOCH = Date.UTC(2026, 11, 9, 9, 0, 0);
const dirs: string[] = [];

afterEach(() => {
  for (const d of dirs.splice(0)) rmSync(d, { recursive: true, force: true });
});

function makeHost(dir?: string) {
  const storeDir = dir ?? mkdtempSync(path.join(os.tmpdir(), 'papagan-shell-'));
  if (!dir) dirs.push(storeDir);
  const clock = { wall: EPOCH, mono: 1_000 };
  const snaps: Snapshot[] = [];
  const events: SimEvent[] = [];
  const host = new SimHost({
    storeDir,
    nowWall: () => clock.wall,
    nowMono: () => clock.mono,
    tzOffsetMin: () => 180,
    seed: 51,
    log: () => undefined,
    sink: { snapshot: (s) => snaps.push(s), events: (e) => events.push(...e) },
  });
  /** Advances both clocks and runs host ticks of `stepMs`. */
  const run = (ms: number, stepMs = 50): void => {
    for (let t = 0; t < ms; t += stepMs) {
      clock.mono += stepMs;
      clock.wall += stepMs;
      host.tick();
    }
  };
  return { host, clock, snaps, events, run, storeDir };
}

describe('shell: timing helpers', () => {
  it('plans steps, clamps mid-size deltas and turns long gaps into closed time', () => {
    expect(planDelta(-5)).toEqual({ kind: 'none' });
    expect(planDelta(Number.NaN)).toEqual({ kind: 'none' });
    expect(planDelta(50)).toEqual({ kind: 'step', ms: 50 });
    expect(planDelta(MAX_STEP_MS + 3000)).toEqual({ kind: 'step', ms: MAX_STEP_MS });
    expect(planDelta(GAP_MS + 1)).toEqual({ kind: 'gap', ms: GAP_MS + 1 });
    expect(snapshotIntervalMs(false, false)).toBe(50);
    expect(snapshotIntervalMs(false, true)).toBe(200);
    expect(snapshotIntervalMs(true, false)).toBe(500);
    expect(closedTimeMs(10_000, 4_000)).toBe(6_000);
    expect(closedTimeMs(4_000, 10_000)).toBe(0);
    expect(closedTimeMs(4_000, undefined)).toBe(0);
  });

  it('autosave: periodic every 60 s, requests wait for the 5 s gap', () => {
    const t = new AutosaveThrottle(0);
    expect(t.due(59_999)).toBeNull();
    expect(t.due(60_000)).toBe('periodic');
    t.markSaved(60_000);
    t.request('setName');
    expect(t.due(62_000)).toBeNull();
    expect(t.due(65_000)).toBe('setName');
    t.markSaved(65_000);
    expect(t.due(66_000)).toBeNull();
    expect(t.pendingReason).toBeNull();
  });
});

describe('shell: SimHost', () => {
  it('opened on the neighbour\'s branch: the log has one line when the branch is not there any more, none when it is', () => {
    const dir = mkdtempSync(path.join(os.tmpdir(), 'papagan-shell-'));
    dirs.push(dir);
    const branch = { id: 'branch', x0: 900, y0: 800, x1: 1500, y1: 800 };
    const clock = { wall: EPOCH, mono: 1_000 };
    const lines: string[] = [];
    const open = (): SimHost => {
      const host = new SimHost({ storeDir: dir, nowWall: () => clock.wall, nowMono: () => clock.mono, tzOffsetMin: () => 180, seed: 51, log: (m) => lines.push(m), sink: { snapshot: () => undefined, events: () => undefined } });
      host.start(ROOMS);
      return host;
    };
    const first = open();
    first.command({ type: 'outside', room: '1', bodies: [], perches: [branch] });
    const { world, brain } = (first as unknown as { sim: { world: World; brain: { reset(e: unknown[]): void } } }).sim;
    world.placeBird('out:branch', 0.5);
    brain.reset([]);
    first.shutdown('test');
    const said = (): string[] => lines.filter((m) => m.startsWith('opening:'));
    const same = open();
    expect(same.openings).toBe(1);
    expect(same.snapshot().bird.surfaceId).toBe('out:branch');
    same.command({ type: 'outside', room: '1', bodies: [], perches: [branch] });
    expect(same.snapshot().bird.surfaceId).toBe('out:branch');
    expect(said()).toEqual([]);
    same.shutdown('test');
    const gone = open();
    gone.command({ type: 'outside', room: '1', bodies: [], perches: [] });
    expect(gone.snapshot().bird.surfaceId).toBeNull();
    expect(said()).toHaveLength(1);
    expect(said()[0]).toContain('out:branch');
    gone.command({ type: 'outside', room: '1', bodies: [], perches: [branch] });
    expect(said()).toHaveLength(1);
    
    gone.shutdown('test');
  });

  it('first run creates an unnamed bird and writes state.json at once', () => {
    const { host, storeDir } = makeHost();
    const info = host.start(ROOMS);
    expect(info.firstRun).toBe(true);
    expect(info.load.source).toBe('none');
    expect(host.snapshot().named).toBe(false);
    expect(existsSync(path.join(storeDir, 'state.json'))).toBe(true);
    expect(host.stats.saves).toBe(1);
  });

  it('never saves twice within 5 s; important commands are saved once the gap allows', () => {
    const { host, run } = makeHost();
    host.start(ROOMS);
    run(1000);
    expect(host.command({ type: 'setName', name: 'Zeytin' }).ok).toBe(true);
    expect(host.stats.saves).toBe(1); // 1 s after the start save: deferred
    run(4100);
    expect(host.stats.saves).toBe(2);
    expect(host.stats.lastSaveReason).toBe('setName');
    host.command({ type: 'refillWater' });
    host.command({ type: 'cleanAll' });
    run(3000);
    expect(host.stats.saves).toBe(2);
    run(2100);
    expect(host.stats.saves).toBe(3);
    run(59_000);
    expect(host.stats.saves).toBe(3);
    run(1100);
    expect(host.stats.saves).toBe(4);
    expect(host.stats.lastSaveReason).toBe('periodic');
  });

  it('pushes snapshots at 20 Hz while awake and 2 Hz while paused', () => {
    const { host, run, snaps } = makeHost();
    host.start(ROOMS);
    snaps.length = 0;
    run(1000);
    expect(snaps.length).toBeGreaterThanOrEqual(19);
    expect(snaps.length).toBeLessThanOrEqual(21);
    host.command({ type: 'setPaused', paused: true });
    snaps.length = 0;
    run(2000);
    expect(snaps.length).toBeGreaterThanOrEqual(4);
    expect(snaps.length).toBeLessThanOrEqual(5);
    const t0 = host.snapshot().simTimeMs;
    run(1000);
    expect(host.snapshot().simTimeMs).toBe(t0);
  });

  it('a long gap in the loop goes through the offline policy with a backup first', () => {
    const { host, clock, storeDir } = makeHost();
    host.start(ROOMS);
    const t0 = host.snapshot().simTimeMs;
    const gap = 30 * 60_000;
    clock.mono += gap;
    clock.wall += gap;
    host.tick();
    expect(host.offlineReport?.policy).toBe('maintenance');
    expect(host.offlineReport?.elapsedRealS).toBeCloseTo(gap / 1000, 3);
    expect(host.snapshot().simTimeMs - t0).toBeCloseTo(gap, -1);
    expect(readdirSync(path.join(storeDir, 'backups')).some((f) => f.endsWith('-pre-offline.json'))).toBe(true);
  });

  it('suspend stops stepping; resume applies the slept wall time as closed time', () => {
    const { host, clock, run } = makeHost();
    host.start(ROOMS);
    run(6000);
    host.suspend();
    const t0 = host.snapshot().simTimeMs;
    clock.mono += 1000;
    host.tick();
    expect(host.snapshot().simTimeMs).toBe(t0);
    host.resume(2 * 3_600_000);
    expect(host.snapshot().simTimeMs - t0).toBeCloseTo(2 * 3_600_000, -1);
    expect(host.offlineReport?.linesTr.join(' ')).toMatch(/SİMÜLE EDİLMEDİ/);
  });

  it('restart: same bird, age continues, closed time reported; paused saves get no offline step', () => {
    const a = makeHost();
    a.host.start(ROOMS);
    a.host.command({ type: 'setName', name: 'Zeytin' });
    a.run(10_000);
    const before = a.host.getState();
    a.host.shutdown('quit');

    const b = makeHost(a.storeDir);
    b.clock.wall = a.clock.wall + 3 * 3_600_000;
    const info = b.host.start(ROOMS);
    expect(info.firstRun).toBe(false);
    expect(info.load.source).toBe('main');
    const after = b.host.getState();
    expect(after.identity).toEqual(before.identity);
    expect(after.bio.ledger.foodInG).toBeGreaterThanOrEqual(before.bio.ledger.foodInG);
    expect(after.simTimeMs - before.simTimeMs).toBeCloseTo(3 * 3_600_000, -1);
    expect(info.offline?.elapsedRealS).toBeCloseTo(3 * 3600, 0);

    b.host.command({ type: 'setPaused', paused: true });
    b.host.shutdown('quit');
    const c = makeHost(a.storeDir);
    c.clock.wall = b.clock.wall + 5 * 3_600_000;
    const infoC = c.host.start(ROOMS);
    expect(infoC.offline).toBeNull();
    expect(c.host.getState().simTimeMs).toBe(b.host.getState().simTimeMs);
  });

  it('corrupt state.json: recovered from state.prev.json with Turkish notices', () => {
    const a = makeHost();
    a.host.start(ROOMS);
    a.host.command({ type: 'setName', name: 'Zeytin' });
    a.run(6000); // second save rotates the first into state.prev.json
    a.host.shutdown('quit');
    writeFileSync(path.join(a.storeDir, 'state.json'), '{"bozuk');
    const b = makeHost(a.storeDir);
    const info = b.host.start(ROOMS);
    expect(info.load.source).toBe('prev');
    expect(b.host.getState().identity.name).toBe('Zeytin');
    expect(b.host.noticesTr.length).toBeGreaterThan(0);
    expect(b.host.noticesTr.join(' ')).toMatch(/[çğıöşü]/);
  });

  it('deleteAll starts a new unnamed bird; restoreBackup refuses bad names', () => {
    const { host } = makeHost();
    host.start(ROOMS);
    host.command({ type: 'setName', name: 'Zeytin' });
    expect(host.restoreBackup('../state.json').ok).toBe(false);
    const r = host.deleteAll();
    expect(r.ok).toBe(true);
    expect(host.snapshot().named).toBe(false);
    expect(host.offlineReport).toBeNull();
  });

  it('room changes keep the bird inside a room', () => {
    const { host } = makeHost();
    host.start(ROOMS);
    const ev = host.setRooms([{ key: '2', widthDip: 900, heightDip: 600, primary: true }]);
    const s = host.snapshot();
    expect(s.bird.room).toBe('2');
    expect(s.bird.x).toBeGreaterThanOrEqual(0);
    expect(s.bird.x).toBeLessThanOrEqual(900);
    expect(s.bird.y).toBeLessThanOrEqual(600);
    expect(ev.some((e) => e.type === 'rehomed')).toBe(true);
  });
});
