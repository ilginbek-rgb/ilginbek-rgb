/**
 * The learning engine can make new links and keep what it learned (11 Dec 2026, roadmap step 1,
 * first slice): silent contacts (weight 0) grow when their two cells are active together and the
 * third signal is high; consolidation moves the value a weight drifts back to, so a change that
 * is held long enough partly stays. Without these options the engine behaves as before.
 */
import { describe, expect, it } from 'vitest';
import { Net, type PlasticSpec, type PopSpec, type ProjSpec } from '../../src/core/neuro/net';
import { Rng } from '../../src/core/rng';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { SCHEMA_VERSION } from '../../src/core/types';

const DAY = 86_400_000;
const pop = (key: string): PopSpec => ({ key, n: 4, tauMs: 10, refMs: 2, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
const SPEC: PlasticSpec = { rate: 0.01, baseline: 0.1, maxGain: 2, eligTauMs: 500, driftTauMs: 5 * DAY };

/** A -> B with one wired synapse (cell 0 -> cell 0, weight 0.5). */
function net(plastic: PlasticSpec, silent?: ProjSpec['silent']): Net {
  const proj: ProjSpec = {
    key: 'A>B',
    pre: 'A',
    post: 'B',
    inhibitory: false,
    use: 0,
    recoverMs: 1,
    plastic,
    weight: (i, j) => (i === 0 && j === 0 ? 0.5 : 0),
    ...(silent ? { silent } : {}),
  };
  return new Net([pop('A'), pop('B')], [proj], new Rng(7), { excTauMs: 5, inhTauMs: 10, traceTauMs: 20, plasticEveryMs: 10 });
}

/** Cells `a` of A and `b` of B are driven to fire together for `ms`, with the third signal at `third`. */
function pair(n: Net, a: number, b: number, ms: number, third: number): void {
  const B = n.range('B').start;
  const noise = new Rng(1);
  n.ext.fill(0);
  n.ext[a] = 1.6;
  n.ext[B + b] = 1.6;
  for (let t = 0; t < ms; t++) n.step(noise, third);
  n.ext.fill(0);
}

/** Index of the synapse from cell `a` of A to cell `b` of B in a projection, or -1. */
function synapse(n: Net, key: string, a: number, b: number): number {
  const B = n.range('B').start;
  const targets = n.targets(key);
  // Synapses are stored by sender; every sender has at most 4 here, so search by count.
  let s = 0;
  for (let i = 0; i < 4; i++) {
    for (let j = 0; j < 4; j++) {
      if (s >= targets.length) return -1;
      if (targets[s] !== B + j) continue;
      if (i === a && j === b) return s;
      s++;
    }
  }
  return -1;
}

describe('silent contacts: new links can be learned', () => {
  it('a pair that was never wired has a silent contact that grows only when it matters', () => {
    const n = net(SPEC, { p: 1, cap: 0.5 });
    expect(n.has('A>B+')).toBe(true);
    // All 15 pairs that are not wired have a contact, each at weight 0.
    expect(n.synapses('A>B+')).toBe(15);
    expect(Array.from(n.weights('A>B+')).every((w) => w === 0)).toBe(true);
    const s = synapse(n, 'A>B+', 1, 2);
    expect(s).toBeGreaterThanOrEqual(0);
    // Together without anything that matters (third below baseline): nothing grows.
    pair(n, 1, 2, 2000, 0);
    expect(n.weights('A>B+')[s]).toBe(0);
    // Together while something matters: the contact grows, never past its cap.
    pair(n, 1, 2, 2000, 1);
    const grown = n.weights('A>B+')[s] as number;
    expect(grown).toBeGreaterThan(0.05);
    expect(grown).toBeLessThanOrEqual(0.5);
    // Contacts whose cells were not active together stay silent.
    const other = synapse(n, 'A>B+', 3, 3);
    expect(n.weights('A>B+')[other]).toBe(0);
  });

  it('without silent contacts a pair that was never wired cannot be linked (the old engine)', () => {
    const n = net(SPEC);
    expect(n.has('A>B+')).toBe(false);
    pair(n, 1, 2, 2000, 1);
    expect(n.synapses('A>B')).toBe(1);
  });

  it('the wired synapses are the same with or without silent contacts', () => {
    const a = net(SPEC);
    const b = net(SPEC, { p: 0.5, cap: 0.5 });
    expect(Array.from(b.weights('A>B'))).toEqual(Array.from(a.weights('A>B')));
    expect(Array.from(b.targets('A>B'))).toEqual(Array.from(a.targets('A>B')));
  });
});

describe('consolidation: what is held long enough is not forgotten', () => {
  function learnedThenWait(spec: PlasticSpec, holdDays: number, forgetDays: number): number {
    const n = net(spec, { p: 1, cap: 0.5 });
    const s = synapse(n, 'A>B+', 1, 2);
    pair(n, 1, 2, 4000, 1);
    // Keep it learned for a while (refreshed every day), then nothing for a long time.
    for (let d = 0; d < holdDays; d++) {
      n.relax(DAY);
      pair(n, 1, 2, 4000, 1);
    }
    n.relax(forgetDays * DAY);
    return n.weights('A>B+')[s] as number;
  }

  it('without consolidation a learned link fades back to nothing', () => {
    expect(learnedThenWait(SPEC, 20, 60)).toBeLessThan(0.001);
  });

  it('with consolidation a link held for weeks keeps much of its strength after two months', () => {
    const held = learnedThenWait({ ...SPEC, consolidateTauMs: 30 * DAY }, 20, 60);
    expect(held).toBeGreaterThan(0.1);
  });

  it('a one-off link (not held) still mostly fades with consolidation', () => {
    const once = learnedThenWait({ ...SPEC, consolidateTauMs: 30 * DAY }, 0, 60);
    const held = learnedThenWait({ ...SPEC, consolidateTauMs: 30 * DAY }, 20, 60);
    expect(once).toBeLessThan(held / 3);
  });

  it('the consolidated values are saved and loaded with the weights', () => {
    const spec = { ...SPEC, consolidateTauMs: 30 * DAY };
    const a = net(spec, { p: 1, cap: 0.5 });
    pair(a, 1, 2, 4000, 1);
    a.relax(10 * DAY);
    const saved = a.exportWeights();
    expect(Object.keys(saved).sort()).toEqual(['A>B', 'A>B+', 'A>B+@c', 'A>B@c']);
    const b = net(spec, { p: 1, cap: 0.5 });
    expect(b.importWeights(saved)).toBe(true);
    a.relax(40 * DAY);
    b.relax(40 * DAY);
    expect(Array.from(b.weights('A>B+'))).toEqual(Array.from(a.weights('A>B+')));
  });

  it('a save written before (no silent contacts, no consolidated values) still loads', () => {
    const before = net(SPEC);
    pair(before, 0, 0, 2000, 1);
    const old = before.exportWeights();
    expect(Object.keys(old)).toEqual(['A>B']);
    const now = net({ ...SPEC, consolidateTauMs: 30 * DAY }, { p: 1, cap: 0.5 });
    expect(now.importWeights(old)).toBe(true);
    expect(Array.from(now.weights('A>B'))).toEqual(Array.from(before.weights('A>B')));
    expect(Array.from(now.weights('A>B+')).every((w) => w === 0)).toBe(true);
  });
});

describe('save format v8', () => {
  it('v7 -> v8 changes nothing in the state', () => {
    // Since 11 Dec 2026 the schema is 9 (the vocal learning circuit, tests/unit/voice.test.ts); the v7 -> v8 step stays.
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(8);
    const step = MIGRATIONS.find((m) => m.from === 7);
    expect(step).toBeDefined();
    const state = { behaviour: { neuro: { weights: { 'NE>LC': [1, 2] } } }, x: 1 };
    expect(step?.up(state)).toEqual(state);
  });
});

/* --------------- a second transmitter: dopamine from the reward cells --------------- */

import { NeuralBrain } from '../../src/core/neuro/circuit';
import type { BodySignals } from '../../src/core/neuro/circuit';
import { BANDS } from '../../src/core/neuro/cochlea';

describe('dopamine: what comes just before a good outcome comes to matter', () => {
  const quiet = (): number[] => Array.from({ length: BANDS }, () => -90);
  /** A voice-like sound in the middle bands, as in neuro.test.ts. */
  const voice = (): number[] => quiet().map((q, b) => (b >= 8 && b <= 15 ? -30 : q));
  const body: BodySignals = { stress: 0.15, socialNeed: 0.3, asleep: false, vocalising: false };
  /** All the weights from the memory cells of hearing to the arousal cells, silent contacts included. */
  const strength = (br: NeuralBrain): number => {
    let sum = 0;
    for (const k of ['NE>LC', 'NE>LC+']) for (const w of br.net.weights(k)) sum += w;
    return sum;
  };

  // A new sound alone also strengthens its link at first (measured 11 Dec 2026: 7026 -> 7315 over
  // three birds; it is new, it startles, and the startle's significance teaches). What dopamine
  // adds is the difference: the same sound followed by food grows clearly more (-> 7990).
  it('a sound followed by food grows its link to arousal more than the same sound followed by nothing', () => {
    let paired = 0;
    let alone = 0;
    let start = 0;
    for (const seed of [11, 12, 13]) {
      const a = new NeuralBrain(seed, null);
      const b = new NeuralBrain(seed, null);
      a.listen(quiet(), 1, body);
      b.listen(quiet(), 1, body);
      start += strength(a);
      for (let i = 0; i < 12; i++) {
        a.listen(voice(), 0.3, body);
        a.listen(quiet(), 1, body);
        a.rest(60);
        b.listen(voice(), 0.3, body);
        // The food comes: the reward cells burst (their discharge twice the resting one).
        b.reward(2);
        b.listen(quiet(), 1, body);
        b.rest(60);
      }
      alone += strength(a);
      paired += strength(b);
    }
    console.log(`NE>LC(+) total weight, 3 birds: start ${start.toFixed(2)}, sound alone ${alone.toFixed(2)}, sound then food ${paired.toFixed(2)}`);
    expect(paired).toBeGreaterThan(start);
    expect(paired).toBeGreaterThan(alone * 1.05);
  });

  it('a pause of the reward cells (the expected did not come) weakens what came just before', () => {
    const a = new NeuralBrain(21, null);
    const b = new NeuralBrain(21, null);
    for (let i = 0; i < 12; i++) {
      a.listen(voice(), 0.3, body);
      a.listen(quiet(), 1, body);
      b.listen(voice(), 0.3, body);
      b.reward(-1);
      b.listen(quiet(), 1, body);
    }
    expect(strength(b)).toBeLessThan(strength(a));
  });
});

/* ------- the surprise cells learn what to expect (reward prediction error, 11 Dec 2026) ------- */

import { DecisionCircuit } from '../../src/core/neuro/decide';
import type { DecisionTraits, DriveSignals } from '../../src/core/neuro/decide';

describe('two signals: the worth of a bite, and how surprising it was', () => {
  const TRAITS: DecisionTraits = { foodMotivation: 1, exploration: 1, boldness: 1, impulsivity: 0.5 };
  const HUNGRY: DriveSignals = { hunger: 0.7, satiety: 0.1, thirst: 0.1, sleepPropensity: 0, darkness: 0, fatigue: 0, lethargy: 0, curiosity: 0.2, stress: 0.1, plumageNeed: 0.1, foodMissing: 0, waterMissing: 0, arousal: 0.1 };
  const mean = (a: number[]): number => a.reduce((x, y) => x + y, 0) / a.length;

  it('the surprise at a bite fades bite after bite while its worth stays; a sip, never expected, still surprises', () => {
    let first = 0;
    let late = 0;
    let worthFirst = 0;
    let worthLate = 0;
    let sipAfter = 0;
    let sipFresh = 0;
    for (const seed of [1, 2, 3, 4]) {
      const c = new DecisionCircuit(seed, TRAITS, null);
      const d = new DecisionCircuit(seed, TRAITS, null);
      let t = 0;
      const surprise: number[] = [];
      const worth: number[] = [];
      for (let i = 0; i < 60; i++) {
        worth.push(c.outcome('food', HUNGRY, 'eat', (t += 4000)));
        surprise.push(c.surprise);
      }
      first += mean(surprise.slice(0, 5)) / 4;
      late += mean(surprise.slice(-10)) / 4;
      worthFirst += mean(worth.slice(0, 5)) / 4;
      worthLate += mean(worth.slice(-10)) / 4;
      c.outcome('water', { ...HUNGRY, thirst: 0.7 }, 'drink', (t += 4000));
      sipAfter += c.surprise / 4;
      d.outcome('water', { ...HUNGRY, thirst: 0.7 }, 'drink', 4000);
      sipFresh += d.surprise / 4;
    }
    console.log(`4 birds, 60 bites: surprise first 5 ${first.toFixed(2)}, bites 51-60 ${late.toFixed(2)}; worth first 5 ${worthFirst.toFixed(2)}, bites 51-60 ${worthLate.toFixed(2)}; sip after the bites ${sipAfter.toFixed(2)}, a fresh bird's first sip ${sipFresh.toFixed(2)}`);
    expect(late).toBeLessThan(first / 2);
    expect(worthLate).toBeGreaterThan(worthFirst * 0.9);
    expect(sipAfter).toBeGreaterThan(late + 1);
  });

  it('a decision save from before the surprise cells existed loads, the expectation silent, everything else kept', () => {
    const c = new DecisionCircuit(5, TRAITS, null);
    for (let i = 0; i < 30; i++) c.outcome('food', HUNGRY, 'eat', i * 4000);
    const saved = JSON.parse(JSON.stringify(c.exportState())) as { weights: Record<string, number[]> };
    const learned = saved.weights['ACT>PE+'] as number[];
    expect(learned.some((w) => w > 0)).toBe(true);
    delete saved.weights['ACT>PE'];
    delete saved.weights['ACT>PE+'];
    const back = new DecisionCircuit(5, TRAITS, saved as never);
    const now = back.exportState().weights as Record<string, number[]>;
    expect((now['ACT>PE+'] as number[]).every((w) => w === 0)).toBe(true);
    expect(now['HUN>ACT']).toEqual(saved.weights['HUN>ACT']);
    const same = new DecisionCircuit(5, TRAITS, JSON.parse(JSON.stringify(c.exportState())) as never);
    expect(same.exportState().weights['ACT>PE+']).toEqual(learned);
  });
});
