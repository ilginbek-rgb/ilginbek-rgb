/**
 * Stretching and yawning (src/core/neuro/stretch.ts). Bands: docs/TEST-SONUCLARI.md §258, written
 * before the code; how often a living bird does it is measured there, not here. The measured values
 * are printed at the end.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { StretchCircuit } from '../../src/core/neuro/stretch';
import type { Stretch, StretchState } from '../../src/core/neuro/stretch';
import { microPose } from '../../src/core/behaviour/micro';
import { neutralPose } from '../../src/core/world/pose';
import { allParams } from '../../src/core/params';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED (stretch)\n${measured.join('\n')}`));

const SEEDS = Array.from({ length: 30 }, (_, i) => 1101 + i);
const STEP = 500;
const MIN = 60_000;
const still = { wings: false, jaw: false, wake: 1 };

/** Lives `ms` from `t`, asked every half second; every movement is carried through. What it did, and when. */
function live(c: StretchCircuit, t: number, ms: number, arousal = 0, busy = false, use = still): { t: number; move: Stretch }[] {
  const out: { t: number; move: Stretch }[] = [];
  for (const end = t + ms; t < end; ) {
    t += STEP;
    c.live(t, use);
    for (const move of c.ask(t, arousal, false, busy)) {
      c.done(move);
      out.push({ t, move });
    }
  }
  return out;
}

/** A bird that sat still for `min` minutes without being asked (asleep). */
function sat(seed: number, min: number): StretchCircuit {
  const c = new StretchCircuit(seed, null);
  c.live(0, still);
  c.live(min * MIN, still);
  return c;
}

describe('stretching and yawning', () => {
  it('no rate of either is written anywhere', () => {
    const keys = allParams().map((p) => p.key);
    for (const gone of ['micro.wingStretchPerMin', 'micro.yawnPerMin', 'sleepb.stretchS']) expect(keys).not.toContain(gone);
  });

  it('muscles stiffen while they are not used and loosen within seconds of use', () => {
    const c = sat(1, 60);
    expect(c.stiffness(0)).toBeCloseTo(1 - Math.exp(-1), 6);
    c.live(60 * MIN + 10_000, { wings: true, jaw: false, wake: 1 });
    expect(c.stiffness(0)).toBeLessThan(0.05);
    expect(c.stiffness(1)).toBeLessThan(0.05);
    expect(c.stiffness(2)).toBeGreaterThan(0.6);
  });

  it('a bird that sat still for two hours stretches within ten minutes; one that has just flown does not', () => {
    let stiff = 0;
    let loose = 0;
    for (const seed of SEEDS) {
      if (live(sat(seed, 120), 120 * MIN, 10 * MIN).some((e) => e.move !== 'yawn')) stiff++;
      const c = sat(seed, 120);
      c.live(120 * MIN + 30_000, { wings: true, jaw: false, wake: 1 });
      if (live(c, 120 * MIN + 30_000, 10 * MIN).some((e) => e.move !== 'yawn')) loose++;
    }
    measured.push(`stretched within 10 min: after 2 h still ${stiff}/30, after a flight ${loose}/30`);
    expect(stiff).toBeGreaterThanOrEqual(28);
    expect(loose).toBeLessThanOrEqual(3);
  });

  it('G5: what is still stiff follows; the side just stretched does not come again within a minute', () => {
    let first = 0;
    let followed = 0;
    let again = 0;
    for (const seed of SEEDS) {
      const s = live(sat(seed, 120), 120 * MIN, 12 * MIN).filter((e) => e.move !== 'yawn');
      if (s.length === 0) continue;
      first++;
      const [a, b] = s;
      if (a && b && b.t - a.t <= MIN) {
        followed++;
        if (a.move === b.move && a.move !== 'both') again++;
      }
    }
    measured.push(`G5 a second stretch within a minute: ${followed}/${first}, the same side again ${again}`);
    expect(followed).toBeGreaterThanOrEqual(0.3 * first);
    expect(again).toBeLessThanOrEqual(0.2 * followed);
  });

  it('G8: a bird that wakes yawns, but not over and over', () => {
    let yawned = 0;
    let longest = 0;
    for (const seed of SEEDS) {
      const c = new StretchCircuit(seed, null);
      c.live(0, { ...still, wake: 0 });
      c.live(600 * MIN, { ...still, wake: 0 });
      const y = live(c, 600 * MIN, 30 * MIN).filter((e) => e.move === 'yawn');
      if (y.some((e) => e.t <= 610 * MIN)) yawned++;
      let run = y.length > 0 ? 1 : 0;
      longest = Math.max(longest, run);
      for (let i = 1; i < y.length; i++) {
        run = (y[i] as { t: number }).t - (y[i - 1] as { t: number }).t <= 45_000 ? run + 1 : 1;
        longest = Math.max(longest, run);
      }
    }
    measured.push(`G8 yawned within 10 min of waking: ${yawned}/30, the longest train ${longest}`);
    expect(yawned).toBeGreaterThanOrEqual(28);
    expect(longest).toBeLessThanOrEqual(5);
  });

  it('G6, G7: a startled bird and a feeding one neither stretch nor yawn, however stiff', () => {
    let n = 0;
    for (const seed of SEEDS) n += live(sat(seed, 600), 600 * MIN, 30_000, 0.5).length + live(sat(seed, 600), 600 * MIN, 5 * MIN, 0, true).length;
    measured.push(`G6/G7 movements of 30 startled and 30 feeding birds: ${n}`);
    expect(n).toBe(0);
  });

  it('the body does what the cells said: one side with its leg, or both wings lifted; the foot is down before the wing is folded', () => {
    const at = (a: number, t: number) => {
      const p = neutralPose();
      microPose({ id: 'wingStretch', t, dur: 5, fireAt: -1, fired: true, held: 0, a }, p);
      return p;
    };
    for (const a of [-1, 1]) {
      expect(at(a, 2.5)).toMatchObject({ wingSide: a, legBack: a });
      expect(at(a, 2.5).wingSpread).toBeGreaterThan(0.7);
      expect(at(a, 2.5).wingFlap).toBe(0);
      expect(Math.abs(at(a, 4.3).legBack)).toBeLessThan(0.02);
      expect(at(a, 4.3).wingSpread).toBeGreaterThan(0.2);
    }
    expect(at(0, 2.5)).toMatchObject({ wingSide: 0, legBack: 0 });
    expect(at(0, 2.5).wingFlap).toBeGreaterThan(0.9);
  });

  it('a saved circuit goes on as the one that was not saved; a damaged save never gives a broken one', () => {
    const a = sat(7, 90);
    live(a, 90 * MIN, 7 * MIN);
    const saved = a.exportState();
    const b = new StretchCircuit(7, JSON.parse(JSON.stringify(saved)) as StretchState);
    expect(b.exportState()).toEqual(saved);
    expect(live(b, 97 * MIN, 60 * MIN)).toEqual(live(a, 97 * MIN, 60 * MIN));
    expect(b.exportState()).toEqual(a.exportState());

    // Closed in the middle of a yawn: it ends before the cells feel anything again.
    const p = sat(9, 90);
    const q = new StretchCircuit(9, p.exportState());
    for (const c of [p, q]) c.done('yawn');
    expect(q.exportState()).toEqual(p.exportState());

    const fresh = new StretchCircuit(7, null).exportState();
    for (const bad of [{ stiff: [0.5, 2, 0] }, { stiff: [0.5, 0.5] }, { stiff: null }, { rng: null }]) {
      expect(new StretchCircuit(7, { ...saved, ...bad } as unknown as StretchState).exportState()).toEqual(fresh);
    }
    const mended = new StretchCircuit(7, { ...saved, wake: 7, now: 2, warm: -1, noise: [1, null, 0, 0], lastMs: 'x', askedMs: null } as unknown as StretchState).exportState();
    expect(mended).toEqual({ ...saved, wake: null, now: 0, warm: 0, noise: [0, 0, 0, 0], lastMs: null, askedMs: null });
  });
});
