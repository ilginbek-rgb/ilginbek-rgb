import { createHash } from 'node:crypto';
import { mkdtempSync, rmSync } from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { CENTRE_CELLS, COLOUR_CELLS, EYE_CELLS, EYE_COLS, FOVEA_CELLS } from '../../src/core/neuro/retina';
import type { Command } from '../../src/core/types';
import { SimHost } from '../../src/main/host';
import { GAZE_TRACE_DEFAULTS, GazeTrace } from '../../src/main/logic/gazeTrace';

// The gaze trace (vision note §18.26, item 2) changes nothing in the bird: with it and without it,
// the same frames give the same save and the same brain, bit for bit, every membrane and synapse.

const ROOMS = [{ key: '1', widthDip: 1600, heightDip: 900, primary: true }];
const EPOCH = Date.UTC(2026, 11, 9, 9, 0, 0);
const dirs: string[] = [];
afterEach(() => {
  for (const d of dirs.splice(0)) rmSync(d, { recursive: true, force: true });
});

/** A frame k of a made-up view: a bright square drifting across a dim room, the fovea's aim wandering. */
function frame(k: number) {
  const bx = (k * 0.37) % EYE_COLS;
  const cells = Array.from({ length: EYE_CELLS }, (_, i) => (Math.abs((i % EYE_COLS) - bx) < 1.5 ? 0.8 : 0.3 + 0.05 * Math.sin(i + k / 7)));
  const fovea = Array.from({ length: FOVEA_CELLS }, (_, i) => 0.4 + 0.3 * Math.sin(i / 5 + k / 3));
  const colour = Array.from({ length: COLOUR_CELLS * 3 }, (_, i) => 0.3 + 0.2 * Math.sin(i / 4 + k / 5));
  const centre = Array.from({ length: CENTRE_CELLS }, (_, i) => 0.4 + 0.3 * Math.sin(i / 6 + k / 4));
  return { dtS: 0.1, cells, fovea, colour, centre, aim: [0.3 * Math.sin(k / 40), 0.1 * Math.sin(k / 23)] };
}

/** Lives `seconds` with a frame every 100 ms and a host tick every 50 ms; `extra` sends one more frame at k = 100. */
function live(seconds: number, trace: GazeTrace | undefined, extra = false) {
  const storeDir = mkdtempSync(path.join(os.tmpdir(), 'papagan-gaze-'));
  dirs.push(storeDir);
  const clock = { wall: EPOCH, mono: 1_000 };
  const host = new SimHost({
    storeDir,
    nowWall: () => clock.wall,
    nowMono: () => clock.mono,
    tzOffsetMin: () => 60,
    seed: 51,
    log: () => undefined,
    sink: { snapshot: () => undefined, events: () => undefined },
    ...(trace ? { gazeTrace: trace } : {}),
  });
  host.start(ROOMS);
  expect(host.command({ type: 'setSenses', camera: true, microphone: false }).ok).toBe(true);
  for (let k = 0; k < seconds * 10; k++) {
    const see: Command = { type: 'see', frames: [frame(k)] };
    expect(host.command(see).ok).toBe(true);
    if (extra && k === 100) host.command({ type: 'see', frames: [frame(k + 1)] });
    for (let t = 0; t < 2; t++) {
      clock.mono += 50;
      clock.wall += 50;
      host.tick();
    }
  }
  return host;
}

/** A hash of the save and of every typed array in the brain's net (membranes, conductances, traces, every projection's synapses). */
function fingerprint(host: SimHost): { save: string; net: string; arrays: number } {
  const save = createHash('sha256').update(JSON.stringify(host.getState())).digest('hex');
  const net = (host as unknown as { sim: { neuro: { net: object } } }).sim.neuro.net;
  const h = createHash('sha256');
  let arrays = 0;
  const seen = new Set<object>();
  const walk = (o: unknown, name: string, depth: number): void => {
    if (o === null || typeof o !== 'object' || seen.has(o) || depth > 4) return;
    seen.add(o);
    if (ArrayBuffer.isView(o)) {
      h.update(name);
      h.update(new Uint8Array(o.buffer, o.byteOffset, o.byteLength));
      arrays += 1;
      return;
    }
    for (const [k, v] of Object.entries(o)) walk(v, `${name}.${k}`, depth + 1);
  };
  walk(net, 'net', 0);
  return { save, net: h.digest('hex'), arrays };
}

describe('gaze trace', () => {
  it('changes nothing in the bird: the same save and the same net, bit for bit, with and without it', () => {
    const lines: string[] = [];
    const short = { ...GAZE_TRACE_DEFAULTS, everyMs: 20_000, burstMs: 5_000 };
    const withTrace = fingerprint(live(60, new GazeTrace((l) => lines.push(l), short)));
    const without = fingerprint(live(60, undefined));
    expect(withTrace.arrays).toBeGreaterThan(50);
    expect(withTrace.save).toBe(without.save);
    expect(withTrace.net).toBe(without.net);
    // It did trace: three bursts of about 50 frames and 10 rate readings each.
    expect(lines.length).toBe(3);
    for (const l of lines) {
      const frames = Number(/, (\d+) frames/.exec(l)?.[1]);
      expect(frames).toBeGreaterThanOrEqual(49);
      expect(frames).toBeLessThanOrEqual(51);
      const lf = (/large field Hz ([^;]*)/.exec(l)?.[1] ?? '').split(',');
      expect(lf.length).toBeGreaterThanOrEqual(10);
      // Numbers only.
      expect(/^[a-z %().,;:'0-9?-]*$/i.test(l)).toBe(true);
    }
    // The comparison can see a difference: one frame more and the net is not the same.
    const other = fingerprint(live(60, undefined, true));
    expect(other.net).not.toBe(without.net);
  }, 240_000);

  it('a 60 s burst of 10 frames a second, every 30 min, stays under 1 MB a day; past the day budget a burst waits', () => {
    const lines: string[] = [];
    const t = new GazeTrace((l) => lines.push(l));
    const ms = 24 * 3_600_000;
    for (let now = 0; now < ms; now += 100) {
      t.frame(now, 0.1, [-0.87, 0.53], 0.123);
      if (now % 500 === 0) t.rates(now, 12.3, 3.4, 45.6);
    }
    expect(lines.length).toBe(48);
    const bytes = lines.reduce((s, l) => s + l.length + 21, 0);
    expect(bytes).toBeLessThan(1_000_000);
    const small: string[] = [];
    const u = new GazeTrace((l) => small.push(l), { ...GAZE_TRACE_DEFAULTS, dayBytes: 15_000 });
    for (let now = 0; now < 3 * GAZE_TRACE_DEFAULTS.everyMs; now += 100) u.frame(now, 0.1, [0, 0], null);
    expect(small.length).toBe(1);
    for (let now = GAZE_TRACE_DEFAULTS.dayMs; now < GAZE_TRACE_DEFAULTS.dayMs + 70_000; now += 100) u.frame(now, 0.1, [0, 0], null);
    expect(small.length).toBe(2);
    expect(small[1]).toContain('2 bursts before it not written');
  });
});
