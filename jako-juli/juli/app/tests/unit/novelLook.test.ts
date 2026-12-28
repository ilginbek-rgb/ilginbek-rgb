/**
 * "At first sight", turned off before it went in (17 December 2026). The slice let the place
 * circuit's novelty cells (YNS, AMG) take in what was seen at every look between two choices, gave
 * their input synapse a fast part of tiredness, and let the AMG cells reach the significance cells.
 * Two of its bands broke (B3, B5; docs/TEST-SONUCLARI.md §89), and it was turned off: the looks are
 * gone, the fast part is gone, `sal.amg.w` is 0. What stays is the schema-15 save (`seenMs`, and
 * `fast`, `fastMs` always null). These tests hold that what stays changes nothing a bird does.
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import type { BodySignals } from '../../src/core/neuro/circuit';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals, PlaceState, PlaceTraits } from '../../src/core/neuro/place';
import { migrate } from '../../src/core/persist/migrate';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { BANDS } from '../../src/core/neuro/cochlea';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';

const TRAITS: PlaceTraits = { boldness: 1, impulsivity: 0.5 };
const A = 2;
const B = 9;
const stand = (): number[] => Array.from({ length: FIELDS }, (_, f) => (f === A || f === B ? 1 : 0));
const things = (thingAt: number | null): number[] => Array.from({ length: FIELDS }, (_, f) => (f === thingAt ? 1 : 0));
const signals = (thingAt: number | null): PlaceSignals => ({ stand: stand(), bird: new Array<number>(FIELDS).fill(0), things: things(thingAt), here: 5 });
const json = (x: unknown): string => canonicalJson(x);

describe('schema 15 with the slice turned off', () => {
  it('v14 -> v15 adds three null fields; the restored bird goes on exactly as the unsaved one', () => {
    const c = new PlaceCircuit(5, TRAITS, null);
    c.choose(signals(null), 0);
    c.choose(signals(A), 60_000);
    const now = c.exportState();
    expect(now.fast).toBeNull();
    expect(now.fastMs).toBeNull();
    expect(now.seenMs).toBe(now.lastMs);
    const { seenMs: _seenMs, fast: _fast, fastMs: _fastMs, ...v14 } = now;
    const out = migrate({ app: 'papagan', schemaVersion: 14, savedAtRealMs: 1, checksum: 'x', state: { behaviour: { place: v14 } } });
    const migrated = (out.state as unknown as { behaviour: { place: PlaceState } }).behaviour.place;
    expect(migrated.seenMs).toBeNull();
    expect(migrated.fast).toBeNull();
    expect(migrated.fastMs).toBeNull();
    const { seenMs: _m, fast: _f, fastMs: _fm, ...rest } = migrated;
    expect(json(rest)).toBe(json(v14));
    const back = new PlaceCircuit(5, TRAITS, migrated);
    expect(json(back.exportState())).toBe(json(now));
    for (const [k, thingAt] of [[1, A], [2, B], [3, null], [4, A]] as const) {
      expect(back.choose(signals(thingAt), 60_000 + k * 30_000)).toBe(c.choose(signals(thingAt), 60_000 + k * 30_000));
    }
    expect(json(back.exportState())).toBe(json(c.exportState()));
    const none = migrate({ app: 'papagan', schemaVersion: 14, savedAtRealMs: 1, checksum: 'x', state: { behaviour: { place: null } } });
    expect((none.state as unknown as { behaviour: { place: unknown } }).behaviour.place).toBeNull();
  });

  it('a save with something in the two unread fields gives the same bird as one with null', () => {
    const c = new PlaceCircuit(8, TRAITS, null);
    c.choose(signals(A), 0);
    const saved = c.exportState();
    const filled = new PlaceCircuit(8, TRAITS, { ...saved, fast: new Array<number>(FIELDS).fill(0.7), fastMs: 5 });
    const plain = new PlaceCircuit(8, TRAITS, saved);
    expect(json(filled.exportState())).toBe(json(plain.exportState()));
    expect(filled.choose(signals(A), 30_000)).toBe(plain.choose(signals(A), 30_000));
    expect(json(filled.exportState())).toBe(json(plain.exportState()));
  });
});

describe('what is new does not reach the significance cells', () => {
  const SILENT = new Array<number>(BANDS).fill(-200);
  const body = (novelty?: number): BodySignals => ({ stress: 0, socialNeed: 0.3, asleep: false, vocalising: false, light: 1, ...(novelty === undefined ? {} : { novelty }) });

  it('sal.amg.w is 0: the AMG cells round the bird firing fully leave the neural brain exactly as none', () => {
    expect(P('sal.amg.w')).toBe(0);
    const live = (novelty?: number): NeuralBrain => {
      const nb = new NeuralBrain(4, null);
      for (let k = 0; k < 20; k++) nb.listen(SILENT, 0.05, body(novelty));
      return nb;
    };
    const none = live();
    expect(none.fearLevel).toBe(0);
    for (const n of [0, 0.5, 1]) expect(json(live(n).exportState())).toBe(json(none.exportState()));
  });
});

describe('no look between two choices', () => {
  it('a bowl that appears reaches the novelty cells only at the next choice: the place state changes only when a choice is made', () => {
    const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
    const BRANCH = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
    const BOWL = { id: 'bowl-0', kind: 'food', x: 1260, rimY: 973, half: 30.5, depth: 21, contentY: 980, available: 30, foodId: 'pellet' };
    const BODY = { id: BOWL.id, x: BOWL.x - BOWL.half, y: BOWL.rimY - 11, width: 2 * BOWL.half, height: BOWL.depth + 11, thing: true };
    const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: 205 });
    sim.command({ type: 'outside', room: 'main', bodies: [], perches: [BRANCH], bowls: [] } as never);
    for (let t = 0; t < 2 * 3600; t += 60) sim.advanceSim(60);
    sim.command({ type: 'outside', room: 'main', bodies: [BODY], perches: [BRANCH], bowls: [BOWL] } as never);
    const place = (): PlaceState => (sim.getState() as unknown as { behaviour: { place: PlaceState } }).behaviour.place;
    let prev = place();
    let choices = 0;
    for (let k = 0; k < 6 * 3600; k++) {
      sim.advanceSim(1);
      const now = place();
      if (now.lastMs === prev.lastMs) {
        expect(json(now.known)).toBe(json(prev.known));
        expect(json(now.amg)).toBe(json(prev.amg));
        expect(now.seenMs).toBe(prev.seenMs);
      } else choices++;
      expect(now.fast).toBeNull();
      expect(now.fastMs).toBeNull();
      prev = now;
    }
    // The window held choices, so the check above saw both cases.
    expect(choices).toBeGreaterThan(0);
  });
});
