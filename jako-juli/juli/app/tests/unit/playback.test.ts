/**
 * The scene's playback: the bird is drawn on its own time, not on the clock of the snapshots'
 * arrivals (the main loop sends one every 62 ms that holds one tick of 50 ms or two; drawn
 * from arrival to arrival, the bird's speed pulsed by a factor of two, four times a second).
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { BirdKinematics } from '../../src/core/types';
import { carried, interpolateBird, Playback, PLAY_DELAY_MS } from '../../src/renderer/overlay/interp';
import { softRange } from '../../src/renderer/rig/placeholderRig';

const TICK_MS = P('sim.motionTickMs');
const HOST_MS = 62.3;
const FRAME_MS = 1000 / 60;

const TEMPLATE: BirdKinematics = Simulation.createNew({
  seed: 1,
  nowRealMs: Date.UTC(2026, 11, 1),
  rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }],
  tzOffsetMin: 0,
  name: 'Deneme',
}).snapshot().bird;

const birdAt = (x: number): BirdKinematics => ({ ...TEMPLATE, mode: 'flying', surfaceId: null, x, y: 400 });

/** Snapshots as the main loop sends them: every 62.3 ms, each holding the whole ticks that fit. */
function arrivals(untilMs: number, xAtTick: (tick: number) => number): { atMs: number; tick: number; bird: BirdKinematics }[] {
  const out: { atMs: number; tick: number; bird: BirdKinematics }[] = [];
  let owed = 0;
  let tick = 0;
  for (let at = 0; at <= untilMs; at += HOST_MS) {
    owed += HOST_MS;
    const whole = Math.floor(owed / TICK_MS);
    owed -= whole * TICK_MS;
    tick += whole;
    out.push({ atMs: at, tick, bird: birdAt(xAtTick(tick)) });
  }
  return out;
}

/** The x drawn in every frame from `fromMs` on, by `draw`. */
function frames(sent: ReturnType<typeof arrivals>, fromMs: number, untilMs: number, draw: (nowMs: number, playback: Playback, i: number) => number): number[] {
  const playback = new Playback();
  const xs: number[] = [];
  let i = 0;
  for (let now = 0; now <= untilMs; now += FRAME_MS) {
    while (i < sent.length && (sent[i] as (typeof sent)[number]).atMs <= now) {
      const s = sent[i] as (typeof sent)[number];
      playback.push(s.bird, s.tick, s.atMs);
      i += 1;
    }
    if (now >= fromMs) xs.push(draw(now, playback, i));
  }
  return xs;
}

const steps = (xs: number[]): number[] => xs.slice(1).map((x, k) => x - (xs[k] as number));

describe('playback on the bird\'s own time', () => {
  it('draws a steady flight at a steady speed, though a snapshot holds one tick or two', () => {
    const sent = arrivals(6000, (tick) => 100 + 20 * tick);
    // The stream is what the test says it is: both kinds of snapshot occur.
    const held = new Set(sent.slice(1).map((s, k) => s.tick - (sent[k] as (typeof sent)[number]).tick));
    expect([...held].sort()).toEqual([1, 2]);

    const d = steps(frames(sent, 2000, 6000, (now, playback) => (playback.at(now) as BirdKinematics).x));
    expect(Math.min(...d)).toBeGreaterThan(0);
    expect(Math.max(...d) / Math.min(...d)).toBeLessThan(1.1);
    // 20 DIP a tick of 50 ms is 400 DIP/s: 6.67 DIP a frame.
    const mean = d.reduce((a, b) => a + b, 0) / d.length;
    expect(mean).toBeGreaterThan(6.5);
    expect(mean).toBeLessThan(6.8);

    // From arrival to arrival, as the scene drew before: the speed doubles with every two-tick snapshot.
    const old = steps(
      frames(sent, 2000, 6000, (now, _playback, i) => {
        const b = sent[i - 1] as (typeof sent)[number];
        const a = sent[i - 2] as (typeof sent)[number];
        return interpolateBird(a.bird, b.bird, Math.min(1, (now - b.atMs) / HOST_MS)).x;
      }),
    ).filter((x) => x > 0.5);
    expect(Math.max(...old) / Math.min(...old)).toBeGreaterThan(1.8);
  });

  it('shows the bird a fixed moment behind its own time', () => {
    const sent = arrivals(6000, (tick) => 100 + 20 * tick);
    const playback = new Playback();
    for (const s of sent) playback.push(s.bird, s.tick, s.atMs);
    const last = sent[sent.length - 1] as (typeof sent)[number];
    const shown = (playback.at(last.atMs) as BirdKinematics).x;
    // Behind the newest snapshot by the delay, give or take the arrival's own lateness (under a tick).
    const behindMs = ((last.bird.x - shown) / 20) * TICK_MS;
    expect(behindMs).toBeGreaterThan(PLAY_DELAY_MS - TICK_MS);
    expect(behindMs).toBeLessThan(PLAY_DELAY_MS + TICK_MS);
  });

  it('brings a stopping bird to its place and not past it', () => {
    const stopTick = 60;
    const sent = arrivals(6000, (tick) => 100 + 20 * Math.min(tick, stopTick));
    const xs = frames(sent, 1000, 6000, (now, playback) => (playback.at(now) as BirdKinematics).x);
    const end = 100 + 20 * stopTick;
    expect(Math.max(...xs)).toBeLessThanOrEqual(end + 1e-9);
    expect(Math.min(...steps(xs))).toBeGreaterThanOrEqual(-1e-9);
    expect(xs[xs.length - 1]).toBeCloseTo(end, 6);
  });

  it('does not slide the bird across a cut in its time', () => {
    const playback = new Playback();
    for (let k = 0; k < 10; k++) playback.push(birdAt(100 + 20 * k), k, k * TICK_MS);
    // Its time jumps by a minute (the app slept, or a save was loaded): the bird is where it is now.
    playback.push(birdAt(1500), 1200, 10 * TICK_MS);
    expect((playback.at(10 * TICK_MS + 1) as BirdKinematics).x).toBe(1500);
    playback.reset();
    expect(playback.at(0)).toBeNull();
  });
});

describe('the path between two snapshots', () => {
  it('starts and ends on the snapshots and is straight at a steady speed', () => {
    expect(carried(0, 10, 20, 1, 0)).toBe(10);
    expect(carried(0, 10, 20, 1, 1)).toBeCloseTo(20, 12);
    for (const u of [0.1, 0.25, 0.5, 0.9]) expect(carried(0, 10, 20, 1, u)).toBeCloseTo(10 + 10 * u, 12);
  });

  it('leaves a snapshot with the speed the body arrived with', () => {
    // Arrived fast (10 a piece), this piece is slow (2): the first hundredth still goes at about 10.
    const fast = (carried(0, 10, 12, 1, 0.01) - 10) / 0.01;
    expect(fast).toBeGreaterThan(5);
    // Arrived slowly (1), this piece is fast (10): it starts slowly.
    const slow = (carried(9, 10, 20, 1, 0.01) - 10) / 0.01;
    expect(slow).toBeLessThan(2);
  });

  it('never leaves the stretch between the two snapshots', () => {
    const cases: [number, number, number, number][] = [
      [0, 100, 100, 1], // stopped
      [0, 100, 101, 1], // nearly stopped, arrived fast
      [0, 100, 90, 1], // turned back
      [100, 100, 150, 0], // started from rest
      [0, 100, 110, 2], // a two-tick piece after a one-tick piece
      [200, 100, 99, 0.5],
    ];
    for (const [before, a, b, k] of cases) {
      let last = a;
      for (let u = 0; u <= 1.0001; u += 0.01) {
        const x = carried(before, a, b, k, Math.min(1, u));
        expect(x).toBeGreaterThanOrEqual(Math.min(a, b) - 1e-9);
        expect(x).toBeLessThanOrEqual(Math.max(a, b) + 1e-9);
        // And never backwards on the way.
        expect((x - last) * Math.sign(b - a || 1)).toBeGreaterThanOrEqual(-1e-9);
        last = x;
      }
    }
  });
});

describe('the leg near full fold and full stretch', () => {
  const LO = 0.05;
  const HI = 0.194;
  const M = 0.02;

  it('is left alone between the ends and kept within them', () => {
    for (const d of [0.08, 0.1, 0.15, 0.17]) expect(softRange(d, LO, HI, M)).toBeCloseTo(d, 12);
    for (const d of [-1, 0, 0.02, 0.05, 0.3, 5]) {
      expect(softRange(d, LO, HI, M)).toBeGreaterThanOrEqual(LO - 1e-12);
      expect(softRange(d, LO, HI, M)).toBeLessThanOrEqual(HI + 1e-12);
    }
  });

  it('closes on either end with no kink: the angle of the leg, the root of what is left, runs evenly', () => {
    let last = softRange(0, LO, HI, M);
    let lastSlope = 0;
    let worstKink = 0;
    const h = 0.0005;
    for (let d = h; d <= 0.26; d += h) {
      const e = softRange(d, LO, HI, M);
      const slope = (e - last) / h;
      expect(slope).toBeGreaterThanOrEqual(-1e-9);
      worstKink = Math.max(worstKink, Math.abs(slope - lastSlope));
      last = e;
      lastSlope = slope;
    }
    // A hard clamp has a kink of 1 at each end; here the slope changes by h / (2 m) a step.
    expect(worstKink).toBeLessThan(0.03);
    // Root of the distance left to the fold, per unit of length: bounded (a hard clamp: without bound).
    const angle = (d: number): number => Math.sqrt(Math.max(0, softRange(d, LO, HI, M) - LO));
    let steepest = 0;
    for (let d = 0; d <= 0.1; d += h) steepest = Math.max(steepest, (angle(d + h) - angle(d)) / h);
    expect(steepest).toBeLessThan(1 / (2 * Math.sqrt(M)) + 0.5);
  });
});
