/**
 * What is new (16 December 2026): the eye sees the other bird and its bowls next to the bird
 * (near.ts), and the place circuit's novelty-of-thing cells (YNS) and amygdala-like cells (AMG)
 * hold back a field where something new is seen (place.ts); the decision circuit's wariness cells
 * (YNK) hold back eating and drinking while they fire (decide.ts). Sources and the criterion, which
 * gives a direction and no number: docs/BIYOLOJIK-KAYNAKLAR.md §15.
 */
import { describe, expect, it } from 'vitest';
import { nearBoxView, nearEmpty, NEAR_DIRS } from '../../src/core/neuro/near';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals, PlaceTraits } from '../../src/core/neuro/place';
import { CHANNELS, DecisionCircuit } from '../../src/core/neuro/decide';
import type { DriveSignals } from '../../src/core/neuro/decide';
import { migrate } from '../../src/core/persist/migrate';
import { SCHEMA_VERSION } from '../../src/core/types';

const TRAITS: PlaceTraits = { boldness: 1, impulsivity: 0.5 };
const H = 3_600_000;
/** Two places to stand alike, on the floor at the left and at the right; the bird is on neither. */
const A = 2;
const B = 9;
const stand = (): number[] => Array.from({ length: FIELDS }, (_, f) => (f === A || f === B ? 1 : 0));
const signals = (thingAt: number | null): PlaceSignals => ({
  stand: stand(),
  bird: new Array<number>(FIELDS).fill(0),
  things: Array.from({ length: FIELDS }, (_, f) => (f === thingAt ? 1 : 0)),
  here: 5,
});

describe('the eye sees things next to the bird', () => {
  it('a box takes up more of the view the nearer it is, all of it round an eye inside it', () => {
    const dark = (v: number[]): number => v.filter((x) => x < 1).length;
    const far = nearBoxView({ x: 400, y: -100, width: 150, height: 230 }, 0.6);
    const near = nearBoxView({ x: 40, y: -100, width: 150, height: 230 }, 0.6);
    expect(dark(near)).toBeGreaterThan(dark(far));
    expect(Math.min(...near)).toBeCloseTo(0.4, 6);
    expect(nearBoxView({ x: -10, y: -10, width: 20, height: 20 }, 0.6).every((x) => Math.abs(x - 0.4) < 1e-9)).toBe(true);
    expect(nearBoxView({ x: 40, y: 0, width: 0, height: 10 }, 0.6)).toEqual(nearEmpty());
    expect(near.length).toBe(NEAR_DIRS);
  });
});

describe('what is new holds back the place it is in', () => {
  it('a thing first seen in a field fires that field’s AMG cells; one there from the first look does not', () => {
    const fresh = new PlaceCircuit(51, TRAITS, null);
    fresh.choose(signals(null), 0);
    fresh.choose(signals(A), 60_000);
    expect(fresh.wary(A)).toBeGreaterThan(0.5);
    expect(fresh.wary(B)).toBe(0);
    const known = new PlaceCircuit(51, TRAITS, null);
    known.choose(signals(A), 0);
    known.choose(signals(A), 60_000);
    expect(known.wary(A)).toBe(0);
  });

  it('the bird goes less to the field where something new has appeared', () => {
    // Over the first hour after it appeared, a look every ten minutes, in 40 brains.
    const tally = (thing: number | null): { a: number; b: number } => {
      const n = { a: 0, b: 0 };
      for (let seed = 1; seed <= 40; seed++) {
        const c = new PlaceCircuit(seed, TRAITS, null);
        c.choose(signals(null), 0);
        for (let k = 1; k <= 6; k++) {
          const f = c.choose(signals(thing), k * 600_000);
          if (f === A) n.a++;
          if (f === B) n.b++;
        }
      }
      return n;
    };
    const withNew = tally(A);
    const without = tally(null);
    console.log(`MEASURED choices of the field with the new thing / the field without: ${withNew.a} / ${withNew.b}; with nothing new: ${without.a} / ${without.b}`);
    expect(withNew.a / Math.max(1, withNew.a + withNew.b)).toBeLessThan(without.a / Math.max(1, without.a + without.b));
  });

  it('gets used to a thing seen there for days, and finds it new again after weeks without it', () => {
    const c = new PlaceCircuit(7, TRAITS, null);
    c.choose(signals(null), 0);
    const day: number[] = [];
    let t = 60_000;
    c.choose(signals(A), t);
    day.push(c.wary(A));
    for (let d = 1; d <= 4; d++) {
      // A look every ten minutes with the thing in sight.
      for (let k = 0; k < 144; k++) c.choose(signals(A), (t += 600_000));
      day.push(c.wary(A));
    }
    console.log(`MEASURED AMG firing at the new thing: first look ${day[0]?.toFixed(3)}, after days 1-4 ${day.slice(1).map((x) => x.toFixed(3)).join(' ')}`);
    expect(day[0]).toBeGreaterThan(0.5);
    for (let d = 1; d < day.length; d++) expect(day[d]).toBeLessThanOrEqual(day[d - 1] as number);
    expect(day[day.length - 1]).toBeLessThan(0.1);
    // Four weeks with nothing there: the synapse has recovered.
    for (let k = 0; k < 28; k++) c.choose(signals(null), (t += 24 * H));
    c.choose(signals(A), (t += 60_000));
    console.log(`MEASURED AMG firing when the thing is back after four weeks: ${c.wary(A).toFixed(3)}`);
    expect(c.wary(A)).toBeGreaterThan(0.3);
  });

  it('what has been got used to is saved, and so is how strongly the amygdala-like cells fired last', () => {
    const c = new PlaceCircuit(7, TRAITS, null);
    c.choose(signals(null), 0);
    for (let k = 1; k <= 300; k++) c.choose(signals(A), k * 600_000);
    const saved = JSON.parse(JSON.stringify(c.exportState()));
    const back = new PlaceCircuit(7, TRAITS, saved);
    back.choose(signals(A), 301 * 600_000);
    expect(saved.known[A]).toBeGreaterThan(0.8);
    expect(back.wary(A)).toBe(0);
    // Right after a new thing was seen: the restored circuit reads the same wariness until its next episode.
    const d = new PlaceCircuit(7, TRAITS, null);
    d.choose(signals(null), 0);
    d.choose(signals(A), 60_000);
    expect(d.wary(A)).toBeGreaterThan(0);
    const again = new PlaceCircuit(7, TRAITS, JSON.parse(JSON.stringify(d.exportState())));
    expect(again.wary(A)).toBe(d.wary(A));
    expect(again.waryNear(A)).toBe(d.waryNear(A));
  });
});

describe('wariness holds back eating', () => {
  it('the eating channel fires less while the wariness cells fire', () => {
    const traits = { foodMotivation: 1, exploration: 0.5, boldness: 1, impulsivity: 0.5 };
    const drive = (wary: number): DriveSignals => ({
      hunger: 0.22, satiety: 0.2, thirst: 0.1, sleepPropensity: 0.1, darkness: 0, fatigue: 0, lethargy: 0, curiosity: 0.2,
      stress: 0.1, plumageNeed: 0.1, foodMissing: 0, waterMissing: 0, arousal: 0, foodSeen: 1, waterSeen: 0, wary,
    });
    const eat = CHANNELS.indexOf('eat');
    // At the hunger at which a bird that sees food starts to eat (dec.w.sight.eat): a very hungry
    // bird eats in spite of it (measured 16 Dec 2026: from hunger 0.3 on, 30 of 30 brains).
    let calm = 0;
    let wary = 0;
    for (let seed = 1; seed <= 30; seed++) {
      const a = new DecisionCircuit(seed, traits, null);
      if (a.decide(drive(0), null, false, 0) === 'eat') calm++;
      const b = new DecisionCircuit(seed, traits, null);
      if (b.decide(drive(1), null, false, 0) === 'eat') wary++;
      expect((b.channelFiring()[eat] ?? 0) <= (a.channelFiring()[eat] ?? 0)).toBe(true);
    }
    console.log(`MEASURED brains that eat at hunger 0.22 with food seen, of 30: calm ${calm}, wary ${wary}`);
    expect(wary).toBeLessThan(calm);
  });
});

describe('schema 13', () => {
  it('v12 -> v13 adds the place circuit’s known things and AMG firing and the things last seen round the head as null, and keeps every learned weight', () => {
    const place = { lastMs: 5, tired: [0.1], noise: [0.2], rng: [1, 2, 3, 4], weights: { 'SEE>GO': [0.25, 0.5], 'BRD>GO': [0.125] }, goal: -1, last: { leader: -1, clear: false, count: 0, reward: 0, outcomes: 3, episodes: 9, birdSeen: -1 } };
    const out = migrate({ app: 'papagan', schemaVersion: 12, savedAtRealMs: 1, checksum: 'x', state: { behaviour: { place } } });
    expect((out.state as unknown as { behaviour: { nearThings: unknown } }).behaviour.nearThings).toBeNull();
    // Schema 14 (17 Dec 2026) comes after it; its step touches only a learned recognition memory.
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(13);
    const migrated = (out.state as unknown as { behaviour: { place: Record<string, unknown> } }).behaviour.place;
    expect(migrated.known).toBeNull();
    expect(migrated.amg).toBeNull();
    // Schema 15 (17 Dec 2026): when the novelty cells last took in what was seen; null reads as lastMs.
    expect(migrated.seenMs).toBeNull();
    expect(migrated.fast).toBeNull();
    expect(migrated.fastMs).toBeNull();
    // Schema 20 (23 Dec 2026): how strongly the field the bird is in answered last; null reads as silent.
    expect(migrated.here).toBeNull();
    expect(migrated.weights).toEqual(place.weights);
    const { known: _known, amg: _amg, seenMs: _seenMs, fast: _fast, fastMs: _fastMs, here: _here, ...rest } = migrated;
    expect(rest).toEqual(place);
    // A state without a place circuit stays as it is.
    const none = migrate({ app: 'papagan', schemaVersion: 12, savedAtRealMs: 1, checksum: 'x', state: { behaviour: { place: null } } });
    expect((none.state as unknown as { behaviour: { place: unknown } }).behaviour.place).toBeNull();
  });
});
