/**
 * The place circuit of the neural brain: what the eyes deliver of the room, which place field
 * wins the race, what the sight of another bird does (and does not do) at hatching, what the
 * synapses learn from arriving near company, and the bird that lives by it.
 *
 * The bands in these tests were set after measuring; the measured values are printed at the end
 * of the run and recorded in docs/TEST-SONUCLARI.md.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals, PlaceTraits } from '../../src/core/neuro/place';
import { PLACE_PARAMS } from '../../src/core/neuro/placeParams';
import { P } from '../../src/core/params';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { stateChecksum } from '../../src/core/persist/migrate';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { OutsideBody, OutsidePerch } from '../../src/core/types';
import { PLACE_COLUMNS, PLACE_FIELDS, companyOf, fieldAt, lookAround } from '../../src/core/world/sight';
import type { Sight } from '../../src/core/world/sight';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const NEIGHBOUR: OutsideBody = { id: 'neighbour', x: 1335, y: 796, width: 204, height: 236 };
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const TWIG: OutsidePerch = { id: 'nest-twig', x0: 60, y0: 953, x1: 103, y1: 954 };
const TRAITS: PlaceTraits = { boldness: 1, impulsivity: 0.5 };
const BRAINS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
const TWENTY_MIN_MS = 20 * 60_000;

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return sim;
}

function newWorld(neighbour: boolean): World {
  const world = new World(structuredClone(newSim().getState().world) as WorldState, LEN);
  if (neighbour) world.setOutside([NEIGHBOUR], [BRANCH, TWIG]);
  return world;
}

const level = (field: number): number => Math.floor(field / PLACE_COLUMNS);
const column = (field: number): number => field % PLACE_COLUMNS;

interface Tally {
  n: number;
  none: number;
  fields: Record<number, number>;
}

/** Asks every brain at `moments` moments twenty minutes apart, the bird sitting where `signals.here` says in between. */
function ask(signals: PlaceSignals, traits = TRAITS, moments = 40, brains = BRAINS): Tally {
  const out: Tally = { n: 0, none: 0, fields: {} };
  for (const seed of brains) {
    const c = new PlaceCircuit(seed, traits, null);
    for (let i = 1; i <= moments; i++) {
      const f = c.choose(signals, i * TWENTY_MIN_MS);
      out.n++;
      if (f < 0) out.none++;
      else out.fields[f] = (out.fields[f] ?? 0) + 1;
    }
  }
  return out;
}

const share = (t: Tally, pick: (field: number) => boolean): number =>
  Object.entries(t.fields)
    .filter(([f]) => pick(Number(f)))
    .reduce((a, [, n]) => a + n, 0) / t.n;

describe('place circuit: anatomy', () => {
  it('has one group of seeing cells and one of go cells per place field, bird-seeing cells per column, inhibitory and reward cells, for the moment of a startle where-am-I cells per column, danger cells per field and alarm cells, and hunger and thirst cells with food- and water-seen cells per field, and novelty-of-thing and amygdala-like cells per field (16 Dec 2026)', () => {
    const c = new PlaceCircuit(1, TRAITS, null);
    const r = c.readout();
    const n = P('place.fieldCells');
    expect(FIELDS).toBe(PLACE_FIELDS);
    // SEE, GO and THR per field; BRD and HERE per column; GI; CMP and ALM; DA; HUN and THI; YEM and SU per field; YNS and AMG per field.
    // Where a bowl was (22 Dec 2026, §22.23): YER, SUB, YEB, SUA and YEA per field, on top of the 1692 cells of 16 Dec 2026.
    // Where the bird is (23 Dec 2026, §241): BUR per field, the sixth such group; they tell the
    // decision circuit how the place it stands in answers (tests/integration/saveMidTravel.test.ts).
    expect(r.cells).toBe(3 * n * FIELDS + 2 * n * PLACE_COLUMNS + P('place.inhCells') + 2 * n + P('place.daCells') + 2 * n + 2 * n * FIELDS + 2 * n * FIELDS + 5 * n * FIELDS + n * FIELDS);
    expect(r.cells).toBe(1692 + 6 * n * FIELDS);
    expect(r.synapses).toBeGreaterThan(3000);
    expect(r.gainSee).toBe(1);
    expect(r.gainBird).toBe(1);
    expect(r.leader).toBe(-1);
    const other = new PlaceCircuit(2, TRAITS, null);
    // One seed is one individual brain: the wiring differs.
    expect(canonicalJson(other.exportState().weights)).not.toBe(canonicalJson(c.exportState().weights));
    measured.push(`place circuit: ${r.cells} cells; synapses seed 1: ${r.synapses}, seed 2: ${other.readout().synapses}; saved state ${JSON.stringify(c.exportState()).length} characters`);
  });

  it('every parameter of the circuit is a marked assumption with a Turkish explanation', () => {
    expect(PLACE_PARAMS.length).toBeGreaterThan(30);
    for (const p of PLACE_PARAMS) {
      expect(p.status, p.key).toBe('V');
      expect(p.meaning.length, p.key).toBeGreaterThan(15);
    }
  });
});

describe('what the eyes deliver', () => {
  it('room to stand is seen where a body fits: on the floor beside the furniture and on the branch, not under it', () => {
    const world = newWorld(false);
    const sight = lookAround(world);
    expect(sight.stand).toHaveLength(PLACE_FIELDS);
    const seen = sight.stand.map((x, f) => (x > 0 ? f : -1)).filter((f) => f >= 0);
    // Only the floor and the low branch; nothing high up in this room.
    expect(seen.every((f) => level(f) < 2)).toBe(true);
    expect(seen.some((f) => level(f) === 0)).toBe(true);
    expect(seen.some((f) => level(f) === 1)).toBe(true);
    // Every spot that is seen is a place where a body stands free, and it lies in its field.
    let spots = 0;
    for (let f = 0; f < PLACE_FIELDS; f++) {
      expect((sight.spots[f] as unknown[]).length > 0).toBe((sight.stand[f] as number) > 0);
      for (const s of sight.spots[f] ?? []) {
        const p = world.point(s.surfaceId, s.u);
        expect(world.bodyBlocked(p.x, p.y, s.surfaceId === 'ground' ? 'ground' : 'perched', s.surfaceId)).toBe(false);
        expect(fieldAt(world, p.x, p.y)).toBe(f);
        spots++;
      }
    }
    // The floor under the middle of the branch is no place.
    const perch = world.surface('stand-perch') as { x0: number; x1: number };
    const floor = world.surface('ground') as { y0: number };
    const under = fieldAt(world, (perch.x0 + perch.x1) / 2, floor.y0);
    expect(sight.stand[under]).toBe(0);
    // The bird sits on its branch, in a field of the low level; nobody else is seen.
    expect(level(sight.here)).toBe(1);
    expect(sight.bird.every((x) => x === 0)).toBe(true);
    expect(companyOf(world)).toEqual({ seen: 0, near: 0 });
    measured.push(`seen alone: room to stand in ${seen.length} of ${PLACE_FIELDS} fields (${seen.filter((f) => level(f) === 0).length} on the floor, ${seen.filter((f) => level(f) === 1).length} on the branch), ${spots} spots`);
  });

  it('with a neighbour: its branch and the nest twig are seen as places, the bird itself where it sits, and no place inside it', () => {
    const world = newWorld(true);
    const sight = lookAround(world);
    const col = Math.floor(((NEIGHBOUR.x + NEIGHBOUR.width / 2) / 1920) * PLACE_COLUMNS);
    expect(sight.bird.map((x, f) => (x > 0 ? column(f) : -1)).filter((c) => c >= 0)).toEqual([col]);
    const surfaces = new Set(sight.spots.flat().map((s) => s.surfaceId));
    expect([...surfaces].sort()).toEqual(['ground', 'out:branch', 'out:nest-twig', 'stand-perch']);
    for (const s of sight.spots.flat()) {
      const p = world.point(s.surfaceId, s.u);
      // A body standing there does not reach into the neighbour.
      expect(p.x + 0.45 * LEN <= NEIGHBOUR.x || p.x - 0.45 * LEN >= NEIGHBOUR.x + NEIGHBOUR.width).toBe(true);
      // Nor through a side wall of the room (the far end of the neighbour's branch is no place).
      expect(p.x - 0.45 * LEN).toBeGreaterThanOrEqual(0);
      expect(p.x + 0.45 * LEN).toBeLessThanOrEqual(1920);
    }
    const c = companyOf(world);
    expect(c.seen).toBe(1);
    expect(c.near).toBeGreaterThan(0.5);
    expect(c.near).toBeLessThan(1);
    // A thing (a bowl) is not a bird.
    world.setOutside([{ ...NEIGHBOUR, thing: true }], [BRANCH]);
    expect(lookAround(world).bird.every((x) => x === 0)).toBe(true);
    expect(companyOf(world).seen).toBe(0);
    measured.push(`seen with the neighbour: nearness from the home spot ${c.near.toFixed(2)}`);
  });
});

describe('place circuit: which place wins', () => {
  const alone = lookAround(newWorld(false));
  const beside = lookAround(newWorld(true));

  it('it only ever heads where the eyes see room to stand; now and then nowhere', () => {
    for (const [name, sight] of [['alone', alone], ['beside the neighbour', beside]] as Array<[string, Sight]>) {
      const t = ask(sight);
      for (const f of Object.keys(t.fields)) expect(sight.stand[Number(f)], `${name} field ${f}`).toBeGreaterThan(0);
      expect(t.none / t.n).toBeLessThan(0.15);
      expect(Object.keys(t.fields).length).toBeGreaterThanOrEqual(6);
      const ground = share(t, (f) => level(f) === 0);
      const here = share(t, (f) => f === sight.here);
      // Branches draw it more than the floor does; the place it has been sitting at hardly ever.
      expect(ground).toBeLessThan(0.45);
      expect(here).toBeLessThan(0.05);
      measured.push(`${name}, ${t.n} choices of ${BRAINS.length} brains: nowhere ${(100 * t.none) / t.n}%, floor ${(100 * ground).toFixed(1)}%, the field it sits in ${(100 * here).toFixed(1)}%, fields chosen ${Object.keys(t.fields).length}`);
    }
    // Alone it does go down to the floor.
    expect(share(ask(alone), (f) => level(f) === 0)).toBeGreaterThan(0.1);
  });

  it('with nothing to stand on in sight it goes nowhere', () => {
    const blind: PlaceSignals = { stand: new Array<number>(FIELDS).fill(0), bird: new Array<number>(FIELDS).fill(0), here: -1 };
    expect(ask(blind, TRAITS, 20).none).toBe(BRAINS.length * 20);
  });

  it('a place it has just been to draws it less than one it has not been to for long', () => {
    const target = beside.stand.findIndex((x, f) => x > 0 && level(f) === 1 && f !== beside.here);
    let soon = 0;
    let later = 0;
    let n = 0;
    for (const seed of BRAINS) {
      for (let k = 0; k < 20; k++) {
        const c = new PlaceCircuit(seed * 100 + k, TRAITS, null);
        // The bird has been sitting in `target`; it is asked a minute later, and again after four hours at home.
        c.choose({ ...beside, here: target }, 0);
        c.choose({ ...beside, here: target }, 3 * 3600_000);
        if (c.choose({ ...beside, here: beside.here }, 3 * 3600_000 + 60_000) === target) soon++;
        if (c.choose({ ...beside, here: beside.here }, 7 * 3600_000) === target) later++;
        n++;
      }
    }
    expect(soon).toBeLessThan(0.5 * later);
    expect(later / n).toBeGreaterThan(0.05);
    measured.push(`field ${target} chosen a minute after leaving it: ${soon}/${n}; four hours later: ${later}/${n}`);
  });

  it('individuals differ by their wiring: a bold bird goes down to the floor more than a timid one', () => {
    const bold = share(ask(alone, { boldness: 1.3, impulsivity: 0.5 }), (f) => level(f) === 0);
    const timid = share(ask(alone, { boldness: 0.7, impulsivity: 0.5 }), (f) => level(f) === 0);
    expect(bold).toBeGreaterThan(timid + 0.1);
    measured.push(`floor share: bold ${(100 * bold).toFixed(1)}%, timid ${(100 * timid).toFixed(1)}%`);
  });

  it('at hatching the sight of another bird neither draws it there nor keeps it away', () => {
    // The same room, the same places; only what the bird-seeing cells get differs.
    const unseen: PlaceSignals = { ...beside, bird: new Array<number>(FIELDS).fill(0) };
    const col = beside.bird.findIndex((x) => x > 0) % PLACE_COLUMNS;
    const nearBird = (f: number): boolean => Math.abs(column(f) - col) <= 2;
    const seen = ask(beside, TRAITS, 60);
    const blind = ask(unseen, TRAITS, 60);
    const a = share(seen, nearBird);
    const b = share(blind, nearBird);
    expect(Math.abs(a - b)).toBeLessThan(0.06);
    // The cells do see it.
    const c = new PlaceCircuit(3, TRAITS, null);
    c.choose(beside, 0);
    expect(column(c.readout().birdSeen)).toBe(col);
    c.choose(unseen, 60_000);
    expect(c.readout().birdSeen).toBe(-1);
    measured.push(`share of choices within two columns of the other bird: seen ${(100 * a).toFixed(1)}%, not seen ${(100 * b).toFixed(1)}%`);
  });
});

describe('place circuit: reward and learning', () => {
  const beside = lookAround(newWorld(true));
  // A place on the neighbour's branch.
  const goal = beside.stand.findIndex((x, f) => x > 0 && level(f) === 1 && column(f) > beside.bird.findIndex((b) => b > 0) % PLACE_COLUMNS);

  /**
   * Asks the circuit every twenty minutes, the bird at home in between, until it heads for
   * `goal`, and lets it arrive there. Returns the reward signal and the time of the arrival.
   */
  function visit(c: PlaceCircuit, from: number, need: number, company: number): { reward: number; t: number } {
    let t = from;
    for (let i = 0; i < 600; i++) {
      t += TWENTY_MIN_MS;
      if (c.choose(beside, t) === goal) return { reward: c.arrive({ ...beside, here: goal }, need, company, t + 5000), t: t + 5000 };
    }
    throw new Error('never chose the goal');
  }

  it('arriving near another bird makes the reward cells burst, more so the lonelier the bird; arriving alone does nothing', () => {
    const lonely: number[] = [];
    const content: number[] = [];
    const nobody: number[] = [];
    for (const seed of BRAINS) {
      lonely.push(visit(new PlaceCircuit(seed, TRAITS, null), 0, 0.9, 1).reward);
      content.push(visit(new PlaceCircuit(seed, TRAITS, null), 0, 0.05, 1).reward);
      nobody.push(visit(new PlaceCircuit(seed, TRAITS, null), 0, 0.9, 0).reward);
    }
    const mean = (xs: number[]): number => xs.reduce((a, b) => a + b, 0) / xs.length;
    for (const r of nobody) expect(Math.abs(r)).toBeLessThan(0.05);
    for (const r of content) expect(r).toBeGreaterThan(0.1);
    expect(mean(lonely)).toBeGreaterThan(2 * mean(content));
    // Arriving somewhere else than where it was heading is no arrival.
    const c = new PlaceCircuit(1, TRAITS, null);
    let at = 0;
    for (let i = 0; i < 600 && c.goal !== goal; i++) c.choose(beside, (at += TWENTY_MIN_MS));
    expect(c.goal).toBe(goal);
    expect(c.arrive({ ...beside, here: beside.here }, 0.9, 1, at + 5000)).toBe(0);
    expect(c.goal).toBe(-1);
    expect(c.readout().gainSee).toBe(1);
    measured.push(`reward on arrival near another bird: lonely ${mean(lonely).toFixed(2)}, content ${mean(content).toFixed(2)}, nobody there ${mean(nobody).toFixed(3)}`);
  });

  it('rewarded arrivals strengthen the synapses onto that place, within bounds; then the bird heads there more, and what it learned fades', () => {
    const before = ask(beside, TRAITS, 40, [1, 2, 3, 4]);
    let after = 0;
    let n = 0;
    const gains: string[] = [];
    for (const seed of [1, 2, 3, 4]) {
      const c = new PlaceCircuit(seed, TRAITS, null);
      let t = 0;
      for (let k = 0; k < 60; k++) t = visit(c, t, 0.8, 1).t;
      const r = c.readout();
      expect(r.gainSee).toBeGreaterThan(1);
      expect(r.gainBird).toBeGreaterThan(1);
      const state = c.exportState();
      const wired = new PlaceCircuit(seed, TRAITS, null).exportState();
      for (const [key, max, min] of [['SEE>GO', P('place.learnMaxGain'), P('place.learnMinGain')], ['BRD>GO', P('place.birdMaxGain'), P('place.birdMinGain')]] as Array<[string, number, number]>) {
        const w = state.weights[key] as number[];
        const w0 = wired.weights[key] as number[];
        for (let i = 0; i < w.length; i++) {
          expect(w[i] as number).toBeLessThanOrEqual((w0[i] as number) * max + 1e-12);
          expect(w[i] as number).toBeGreaterThanOrEqual((w0[i] as number) * min - 1e-12);
        }
      }
      gains.push(`${r.gainSee.toFixed(4)}/${r.gainBird.toFixed(3)}`);
      // Asked again, well rested, with the other bird in sight.
      const learned = new PlaceCircuit(seed, TRAITS, JSON.parse(JSON.stringify(state)));
      for (let i = 1; i <= 40; i++) {
        if (learned.choose(beside, t + 86_400_000 + i * TWENTY_MIN_MS) === goal) after++;
        n++;
      }
      // Four months without any arrival near company: back near the wiring.
      learned.choose(beside, t + 120 * 86_400_000);
      expect(Math.abs(learned.readout().gainSee - 1)).toBeLessThan(0.2 * Math.abs(r.gainSee - 1) + 1e-6);
    }
    const was = (before.fields[goal] ?? 0) / before.n;
    expect(after / n).toBeGreaterThan(was + 0.05);
    measured.push(`after 60 rewarded arrivals at field ${goal}: gains see/bird ${gains.join(' ')}; share of choices for it ${(100 * was).toFixed(1)}% -> ${((100 * after) / n).toFixed(1)}%`);
  });

  it('the same seed and the same history give the same choices; a saved circuit goes on exactly where it stopped', () => {
    const walk = (c: PlaceCircuit, from: number, n: number): string => {
      const out: number[] = [];
      for (let i = from; i < from + n; i++) {
        const f = c.choose(beside, i * TWENTY_MIN_MS);
        out.push(f);
        if (f >= 0 && i % 3 === 0) out.push(Math.round(1e6 * c.arrive({ ...beside, here: f }, 0.7, 0.8, i * TWENTY_MIN_MS + 5000)));
      }
      return out.join(',');
    };
    expect(walk(new PlaceCircuit(5, TRAITS, null), 0, 120)).toBe(walk(new PlaceCircuit(5, TRAITS, null), 0, 120));
    expect(walk(new PlaceCircuit(5, TRAITS, null), 0, 120)).not.toBe(walk(new PlaceCircuit(6, TRAITS, null), 0, 120));
    const whole = new PlaceCircuit(5, TRAITS, null);
    walk(whole, 0, 60);
    const second = walk(whole, 60, 60);
    const half = new PlaceCircuit(5, TRAITS, null);
    walk(half, 0, 60);
    const saved = JSON.parse(JSON.stringify(half.exportState()));
    const resumed = new PlaceCircuit(5, TRAITS, saved);
    expect(walk(resumed, 60, 60)).toBe(second);
    expect(canonicalJson(resumed.exportState())).toBe(canonicalJson(whole.exportState()));
    // Another individual's weights do not fit this wiring: the circuit starts as wired.
    expect(new PlaceCircuit(6, TRAITS, saved).readout().gainSee).toBe(1);
    expect(new PlaceCircuit(5, TRAITS, { ...saved, tired: [1, 2] }).readout().gainSee).toBe(1);
  });
});

describe('the bird that goes where its place circuit sends it', () => {
  it('a schema 4 save (no place circuit, the site traces of the old draw) comes back with the circuit its seed wires; the rest of the brain is as it was', () => {
    const sim = newSim(51);
    sim.advanceSim(10 * 3600, { coarse: true });
    const state = JSON.parse(JSON.stringify(sim.getState())) as Record<string, any>;
    const decision = canonicalJson(state.behaviour.decision);
    const neuro = canonicalJson(state.behaviour.neuro);
    delete state.behaviour.place;
    state.behaviour.traces = { 'site:ground': 0.4, 'site:stand-perch': 0.2, other: 0.1 };
    const text = JSON.stringify({ app: 'papagan', schemaVersion: 4, savedAtRealMs: 42, checksum: stateChecksum(state), state });
    const parsed = parseEnvelope(text);
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.migratedFrom).toBe(4);
    expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
    const b = parsed.envelope.state.behaviour as Record<string, any>;
    expect(b.place).toBeNull();
    expect(b.traces).toEqual({ other: 0.1 });
    expect(canonicalJson(b.decision)).toBe(decision);
    expect(canonicalJson(b.neuro)).toBe(neuro);
    const back = Simulation.restore(parsed.envelope.state, { rooms: ROOMS, tzOffsetMin: 0 });
    back.setStrict(true);
    const wired = new PlaceCircuit(51, b.traits as PlaceTraits, null).exportState();
    expect(canonicalJson((back.getState().behaviour as Record<string, any>).place.weights)).toBe(canonicalJson(wired.weights));
    back.advanceSim(8 * 3600, { coarse: true });
    const rows = Object.fromEntries(back.snapshot().vitals.map((v) => [v.key, v]));
    expect(Number(rows['place.choices']?.value)).toBeGreaterThan(0);
    expect(back.getStats().lockViolations).toBe(0);
  }, 120_000);

  it('two days by itself: it goes exploring, to the floor and along its branch, and comes back to eat, drink and sleep', () => {
    const sim = newSim(51);
    const stood: Record<string, number> = {};
    const xs = new Set<number>();
    for (let i = 0; i < 2 * 86_400; i += 2) {
      sim.advanceSim(2, { coarse: true });
      const s = sim.snapshot();
      const on = s.bird.surfaceId ?? 'air';
      stood[on] = (stood[on] ?? 0) + 2;
      if (on === 'stand-perch') xs.add(Math.round(s.bird.x / 40));
    }
    const rows = Object.fromEntries(sim.snapshot().vitals.map((v) => [v.key, v]));
    expect(stood['ground'] ?? 0).toBeGreaterThan(300);
    expect(stood['stand-perch'] ?? 0).toBeGreaterThan(0.9 * 2 * 86_400);
    // More than the three spots the old draw knew on the branch (home, the two cups, the toy).
    expect(xs.size).toBeGreaterThan(4);
    expect(Number(rows['place.choices']?.value)).toBeGreaterThan(10);
    expect(rows['place.leader']).toBeDefined();
    expect(String(rows['place.birdSeen']?.value)).toContain('yok');
    const st = sim.getState();
    expect((st.behaviour as { place: { weights: Record<string, number[]> } | null }).place?.weights['SEE>GO']?.length).toBeGreaterThan(1000);
    measured.push(`two days alone: floor ${((stood['ground'] ?? 0) / 60).toFixed(0)} min, choices ${String(rows['place.choices']?.value)}, places stood at along the branch ${xs.size}`);
  }, 120_000);

  it('a day and a half beside a sitting neighbour: on its branch and on the nest twig at times; company eases the social need', () => {
    const run = (neighbour: boolean): { stood: Record<string, number>; need: number; rows: Record<string, { value: unknown }> } => {
      const sim = newSim(51);
      if (neighbour) sim.command({ type: 'outside', room: 'main', bodies: [NEIGHBOUR], perches: [BRANCH, TWIG] });
      const stood: Record<string, number> = {};
      for (let i = 0; i < 1.5 * 86_400; i += 2) {
        sim.advanceSim(2, { coarse: true });
        const on = sim.snapshot().bird.surfaceId ?? 'air';
        stood[on] = (stood[on] ?? 0) + 2;
      }
      return { stood, need: sim.getState().bio.socialNeed, rows: Object.fromEntries(sim.snapshot().vitals.map((v) => [v.key, v])) };
    };
    const beside = run(true);
    const alone = run(false);
    expect(beside.stood['out:branch'] ?? 0).toBeGreaterThan(0);
    expect(beside.stood['out:nest-twig'] ?? 0).toBeGreaterThan(0);
    expect(beside.stood['stand-perch'] ?? 0).toBeGreaterThan(0.5 * 1.5 * 86_400);
    expect(alone.need).toBeGreaterThan(0.9);
    expect(beside.need).toBeLessThan(0.5 * alone.need);
    expect(Number(beside.rows['place.outcomes']?.value)).toBeGreaterThan(3);
    measured.push(
      `a day and a half: beside the neighbour on its branch ${((beside.stood['out:branch'] ?? 0) / 60).toFixed(0)} min, on the nest twig ${((beside.stood['out:nest-twig'] ?? 0) / 60).toFixed(0)} min, ` +
        `floor ${((beside.stood['ground'] ?? 0) / 60).toFixed(0)} min; social need ${beside.need.toFixed(2)} (alone ${alone.need.toFixed(2)}); arrivals told to the reward cells ${String(beside.rows['place.outcomes']?.value)}, ` +
        `see gain ${String(beside.rows['place.gainSee']?.value)}, bird gain ${String(beside.rows['place.gainBird']?.value)}`,
    );
  }, 240_000);
});
