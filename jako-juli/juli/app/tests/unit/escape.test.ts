/**
 * Where a startled bird flees to: the place circuit's race with its danger and alarm cells awake
 * (src/core/neuro/place.ts, escape), and the optics that tell the danger cells in which
 * direction from the eye the tectum last saw something change (src/core/world/sight.ts).
 *
 * First of all: the cells added for escapes leave the bird's ordinary choices and arrivals as
 * they were, to the last bit. That is proved against a record taken before they were added
 * (tests/fixtures/placeGolden.json, written by harness/placeGolden.ts). On 11 December 2026 the
 * results of that same walk were re-recorded once the sight cells adapt to the room to stand they
 * see (place.novelty.*, tests/unit/placeNovelty.test.ts); with place.novelty.gain 0 the walk still
 * matched the 10 December record bit for bit (docs/TEST-SONUCLARI.md section 56). On 22 December 2026
 * they were re-recorded once more, the walk unchanged, when the nets' membrane noise came to be
 * drawn by the ziggurat (Rng.gaussFill): another sequence of the same distribution (section 193).
 * On 23 December 2026 once more, the walk unchanged, when the place cells of the field the bird is in came to
 * fire while it is there (place.w.here.go): an arrival teaches a little more, and from there the choices part.
 * With place.w.here.go 0 the walk still matched the 22 December record bit for bit (section 280).
 *
 * The escape races run in a synthetic room: room to stand in every field of the low level and in
 * the floor fields of columns 0-4 and 8-11, the bird in the low field of column 6, its eye where
 * a perched bird's eye is. The same room is used by the measurement harnesses
 * (harness/escapeRoom.ts, escapeRace.ts, escapeFatigue.ts, escapeOptions.ts). Then the real
 * default room, with the trace a pointer passing over the head leaves at the moment it sends the
 * bird off, as measured by harness/escapeTrace.ts. The measured values are printed at the end of
 * the run.
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals, PlaceState, PlaceTraits } from '../../src/core/neuro/place';
import { NEAR_DIRS, nearEye, nearSlice, nearView } from '../../src/core/neuro/near';
import { P } from '../../src/core/params';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { Simulation } from '../../src/core/sim/simulation';
import { PLACE_COLUMNS, fieldDirections, fieldThreat, lookAround, threatLevels } from '../../src/core/world/sight';
import type { Sight } from '../../src/core/world/sight';
import { SURFACE } from '../../src/core/world/types';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

interface GoldenStep {
  t: number;
  s: number;
  forget: boolean;
  arrive: { at: 'goal' | 'here'; need: number; company: number; dtMs: number } | null;
}

interface Golden {
  traits: PlaceTraits;
  signals: PlaceSignals[];
  steps: GoldenStep[];
  seeds: Array<{ seed: number; results: unknown[]; state: PlaceState }>;
}

const GOLDEN = JSON.parse(readFileSync(join(__dirname, '..', 'fixtures', 'placeGolden.json'), 'utf8')) as Golden;

/** The walk exactly as harness/placeGolden.ts recorded it. */
function replay(c: PlaceCircuit, signals: PlaceSignals[], steps: GoldenStep[]): unknown[] {
  const out: unknown[] = [];
  for (const step of steps) {
    const sig = signals[step.s] as PlaceSignals;
    const chose = c.choose(sig, step.t);
    const counts = c.spikeCounts();
    if (step.forget) c.forget();
    let reward: number | null = null;
    if (step.arrive && (step.arrive.at === 'here' || chose >= 0)) {
      const here = step.arrive.at === 'goal' ? chose : sig.here;
      reward = c.arrive({ ...sig, here }, step.arrive.need, step.arrive.company, step.t + step.arrive.dtMs);
    }
    const r = c.readout();
    out.push({
      chose,
      counts,
      goal: c.goal,
      reward,
      leader: r.leader,
      firing: r.firing,
      birdSeen: r.birdSeen,
      gainSee: r.gainSee,
      gainBird: r.gainBird,
      lastReward: r.lastReward,
      outcomes: r.outcomes,
      episodes: r.episodes,
    });
  }
  return out;
}

describe('place circuit: ordinary choices and arrivals are as they were (golden fixture)', () => {
  it('120 choices and arrivals of three individuals give the recorded results, spike counts and state, to the last bit', () => {
    expect(GOLDEN.seeds.map((s) => s.seed)).toEqual([1, 2, 3]);
    expect(GOLDEN.steps).toHaveLength(120);
    let compared = 0;
    let differs = 0;
    for (const recorded of GOLDEN.seeds) {
      // The novelty-of-thing and amygdala-like cells (YNS, AMG; 16 Dec 2026) came after the
      // recording. The walk shows another bird where none was seen before (fields 8, 14 and 33):
      // a brain that sees it for the first time is wary there, and chooses otherwise
      // (tests/unit/novelThing.test.ts). A brain that has long known every field as it will see
      // it walks the recorded walk to the last bit.
      const known = new PlaceCircuit(recorded.seed, GOLDEN.traits, null).exportState();
      known.known = new Array<number>(FIELDS).fill(1);
      const c = new PlaceCircuit(recorded.seed, GOLDEN.traits, known);
      const results = replay(c, GOLDEN.signals, GOLDEN.steps);
      const firstSight = replay(new PlaceCircuit(recorded.seed, GOLDEN.traits, null), GOLDEN.signals, GOLDEN.steps);
      if (canonicalJson(firstSight) !== canonicalJson(recorded.results)) differs++;
      expect(results).toHaveLength(recorded.results.length);
      for (let i = 0; i < results.length; i++) {
        expect(results[i], `seed ${recorded.seed} step ${i + 1}`).toEqual(recorded.results[i]);
        compared++;
      }
      // The saved state: equal, apart from the escape counters of a brain that never fled.
      const state = c.exportState() as PlaceState & { last: Record<string, unknown> };
      const { escapes, escape, ...last } = state.last;
      // What it knows and how its AMG cells fired: nothing new in the walk, the cells silent.
      expect(state.amg).toEqual(new Array<number>(FIELDS).fill(0));
      delete state.known;
      delete state.amg;
      // Schema 25 (23 Dec 2026): the room its sight cells have got used to is saved too; the recording is from before it.
      expect(state.familiar).toHaveLength(FIELDS);
      delete state.familiar;
      // Schema 15 (17 Dec 2026): without looks between choices the novelty cells last took in what was seen at the last episode.
      expect(state.seenMs).toBe(state.lastMs);
      delete state.seenMs;
      // Kept for a fast part of what it got used to, turned off before it went in (17 Dec 2026): always null.
      expect(state.fast).toBeNull();
      expect(state.fastMs).toBeNull();
      delete state.fast;
      delete state.fastMs;
      expect(escapes).toBe(0);
      expect(escape).toBe(-1);
      // The food cells came after the recording: their learned memory (HUN>GO, THI>GO and the
      // silent contacts that grow into them) is saved too. A walk with no food in it leaves that
      // memory exactly as the seed wired it; all else is as recorded.
      // So is the memory of where a bowl was (22 Dec 2026, §22.23: YER>SUB, YER>YEB): no bowl in the walk, as wired.
      const MEMORY = ['HUN>GO', 'THI>GO', 'HUN>GO+', 'THI>GO+', 'YER>SUB', 'YER>YEB'];
      const wired = new PlaceCircuit(recorded.seed, GOLDEN.traits, null).exportState().weights;
      const weights = { ...state.weights };
      for (const key of MEMORY) {
        expect(weights[key], `seed ${recorded.seed} ${key}`).toEqual(wired[key]);
        delete weights[key];
      }
      expect(canonicalJson({ ...state, weights, last })).toBe(canonicalJson(recorded.state));
    }
    expect(compared).toBe(360);
    // Measured 16 Dec 2026: seed 1 chooses otherwise from step 13, where the other bird is first seen in fields 14 and 33.
    expect(differs).toBeGreaterThan(0);
  });
});

// --- The synthetic room ------------------------------------------------------------------------

const COLS = PLACE_COLUMNS;
const L = 205;
const HERE = COLS + 6;
const TRAITS: PlaceTraits = { boldness: 1, impulsivity: 0.5 };
const SEEDS = [1, 2, 3];
const CALLS = 300;
const STARTLE_GAP_MS = 10_000;

/** Where the feet are in field `f`: the column's centre in a 1920 DIP wide room; the floor at y 1000, low branches 0.5 L and high ones 1.6 L above it. */
function point(f: number): { x: number; y: number } {
  const level = Math.floor(f / COLS);
  return { x: (((f % COLS) + 0.5) * 1920) / COLS, y: 1000 - (level === 0 ? 0 : level === 1 ? 0.5 : 1.6) * L };
}

/** The eye of the bird perched in its field, facing right. */
const EYE = nearEye({ ...point(HERE), facing: 1, mode: 'perched' }, L);

const ROOM: PlaceSignals = (() => {
  const stand = new Array<number>(FIELDS).fill(0);
  for (let c = 0; c < COLS; c++) {
    stand[COLS + c] = 1;
    if (c <= 4 || c >= 8) stand[c] = 1;
  }
  return { stand, bird: new Array<number>(FIELDS).fill(0), here: HERE };
})();

/** Which way each field lies from the eye (the near view's angle convention). */
function dirs(): number[] {
  return Array.from({ length: FIELDS }, (_, f) => {
    const a = Math.atan2(point(f).y - EYE.y, point(f).x - EYE.x);
    return a < 0 ? a + 2 * Math.PI : a;
  });
}

/** A full trace (escape.threatFull) in the slices that point from the eye at the fields of columns 0-3. */
function leftTrace(): number[] {
  const near = new Array<number>(NEAR_DIRS).fill(0);
  for (let f = 0; f < FIELDS; f++) {
    if (f % COLS > 3) continue;
    near[nearSlice(point(f).x - EYE.x, point(f).y - EYE.y)] = P('escape.threatFull');
  }
  return near;
}

/** One individual startled `CALLS` times, `STARTLE_GAP_MS` apart, at full alarm: the fields it fled to (-1: none). */
function startles(seed: number, threat: ArrayLike<number> | null, calls = CALLS): number[] {
  const c = new PlaceCircuit(seed, TRAITS, null);
  const out: number[] = [];
  for (let i = 1; i <= calls; i++) out.push(c.escape(ROOM, threat, 1, i * STARTLE_GAP_MS));
  return out;
}

const series = new Map<string, number[][]>();
function seriesOf(key: 'none' | 'left'): number[][] {
  let s = series.get(key);
  if (!s) {
    const threat = key === 'left' ? threatLevels(dirs(), leftTrace()) : null;
    s = SEEDS.map((seed) => startles(seed, threat));
    series.set(key, s);
  }
  return s;
}

interface Tally {
  all: number;
  decided: number;
  left: number;
  inSurround: number;
  distinct: number[];
  byColumn: number[];
}

function tally(runs: number[][]): Tally {
  const t: Tally = { all: 0, decided: 0, left: 0, inSurround: 0, distinct: [], byColumn: new Array<number>(COLS).fill(0) };
  for (const goals of runs) {
    const seen = new Set<number>();
    for (const f of goals) {
      t.all++;
      if (f < 0) continue;
      t.decided++;
      seen.add(f);
      t.byColumn[f % COLS] = (t.byColumn[f % COLS] as number) + 1;
      if (f % COLS <= 3) t.left++;
      if (Math.abs((f % COLS) - (HERE % COLS)) <= P('escape.surroundCols')) t.inSurround++;
    }
    t.distinct.push(seen.size);
  }
  return t;
}

const pct = (a: number, b: number): string => `${((100 * a) / Math.max(1, b)).toFixed(1)}%`;

// --- The real default room ---------------------------------------------------------------------

interface RealRoom {
  world: World;
  sight: Sight;
  eye: { x: number; y: number };
}

/** The default room of a new bird (seed 51): the bird where it starts, or put on `surfaceId` at `u`. */
function perched(surfaceId?: string, u = 0.5): RealRoom {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: L });
  const world = new World(structuredClone(sim.getState().world) as WorldState, L);
  if (surfaceId !== undefined) world.placeBird(surfaceId, u);
  return { world, sight: lookAround(world), eye: nearEye(world.state.bird, L) };
}

/**
 * What the tectum of the near view had left per slice (the trace of spec §3.2, decayed spikes of
 * its cells) at the moment a pointer passing over the head from the left sent the bird off, as
 * harness/escapeTrace.ts measured it on 10 Dec 2026: the default room, the bird on its perch at
 * 0.5, the pointer 0.15 L above the eye at 900 DIP/s; the mean of the 17 flights in 30 trials
 * (seeds 3000-3029; the passes from the right mirrored), whose strongest slice held 11.2 every
 * time. Only the upper half (slices 12-23) saw it; the lower half held nothing.
 */
const PASS_FROM_LEFT = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3.8, 11.2, 7.6, 3.9, 3.9, 3.9, 3.9, 5.7, 5.5, 3.4, 0.4, 0];

/** The same seen from the other side: slice s mirrored left to right is slice 11 - s. */
function mirrored(near: readonly number[]): number[] {
  return near.map((_, s) => near[(((11 - s) % NEAR_DIRS) + NEAR_DIRS) % NEAR_DIRS] as number);
}

/** The alarm of those startles (the impulses printed were 0.43-0.53) and how many fresh circuits race. */
const REAL_ALARM = 0.5;
const REAL_RACES = 40;

/** Fresh circuits (seeds 1..REAL_RACES) startled once in the real room with the trace `near` (null: none): the fields they fled to (-1: none). */
function realGoals(room: RealRoom, near: readonly number[] | null): number[] {
  const { world, sight, eye } = room;
  const signals: PlaceSignals = { stand: sight.stand.slice(), bird: sight.bird.slice(), here: sight.here };
  const threat = near ? fieldThreat(world, sight, eye, near) : null;
  const out: number[] = [];
  for (let seed = 1; seed <= REAL_RACES; seed++) out.push(new PlaceCircuit(seed, TRAITS, null).escape(signals, threat, REAL_ALARM, STARTLE_GAP_MS));
  return out;
}

interface RealTally {
  all: number;
  decided: number;
  /** Goals in a field that lies on the side of the eye the pointer came from. */
  toward: number;
}

/** How many of `goals` were decided, and how many of those lie on the side of the eye a pointer came from (`from` +1: the left). */
function realTally(room: RealRoom, goals: number[], from: 1 | -1, into: RealTally = { all: 0, decided: 0, toward: 0 }): RealTally {
  const { world, sight, eye } = room;
  for (const f of goals) {
    into.all++;
    if (f < 0) continue;
    into.decided++;
    const spots = sight.spots[f] ?? [];
    const x = spots.reduce((a, s) => a + world.point(s.surfaceId, s.u).x, 0) / spots.length;
    if ((x - eye.x) * from < 0) into.toward++;
  }
  return into;
}

let realRoom: RealRoom | null = null;
/** The bird on its perch at 0.5, as in the measurement of PASS_FROM_LEFT. */
function onPerch(): RealRoom {
  realRoom ??= perched(SURFACE.perch, 0.5);
  return realRoom;
}

describe('escape: a startled bird leaves where it is', () => {
  it('300 startles 10 s apart: a clear winner with room to stand nearly always, never its own column or the next, at least 4 places per individual, one individual always the same way', () => {
    const runs = seriesOf('none');
    for (const goals of runs) for (const f of goals) if (f >= 0) expect(ROOM.stand[f], `field ${f}`).toBeGreaterThan(0);
    const t = tally(runs);
    measured.push(
      `escape, no threat, seeds ${SEEDS.join('/')}: decided ${t.decided}/${t.all} (${pct(t.decided, t.all)}; per seed ${runs.map((g) => g.filter((f) => f >= 0).length).join('/')}), ` +
        `in the surround ${t.inSurround}, distinct goals ${t.distinct.join('/')}, goals by column 0-11 ${t.byColumn.join(' ')}`,
    );
    expect(t.inSurround).toBe(0);
    for (const n of t.distinct) expect(n).toBeGreaterThanOrEqual(4);
    expect(startles(SEEDS[0] as number, null)).toEqual(runs[0]);
    expect(t.decided / t.all, `decided ${t.decided}/${t.all}`).toBeGreaterThanOrEqual(0.97);
  });
});

describe('escape: not towards what startled it', () => {
  it('a full trace toward the fields of columns 0-3: their share of the goals is at most a quarter of what it is without, and the race still decides', () => {
    const near = leftTrace();
    measured.push(`escape trace from the eye (${EYE.x.toFixed(0)}, ${EYE.y.toFixed(0)}) toward columns 0-3 lies in slices ${near.map((x, k) => (x > 0 ? k : -1)).filter((k) => k >= 0).join(',')}`);
    const without = tally(seriesOf('none'));
    const withTrace = tally(seriesOf('left'));
    const shareWithout = without.left / without.decided;
    const shareWith = withTrace.left / Math.max(1, withTrace.decided);
    measured.push(
      `escape with the trace: decided ${withTrace.decided}/${withTrace.all} (${pct(withTrace.decided, withTrace.all)}), columns 0-3 ${pct(withTrace.left, withTrace.decided)} of the goals ` +
        `(without ${pct(without.left, without.decided)}), in the surround ${withTrace.inSurround}, goals by column 0-11 ${withTrace.byColumn.join(' ')}`,
    );
    expect(shareWith).toBeLessThanOrEqual(0.25 * shareWithout);
    expect(withTrace.decided / withTrace.all, `decided ${withTrace.decided}/${withTrace.all}`).toBeGreaterThanOrEqual(0.9);
  });
});

// The bands of the two tests below are those of the synthetic room's test above (spec: the share
// toward the danger at most a quarter of the share without it, at least 90% decided).
// harness/escapeReal.ts runs the same two cases with other parameters: with escape.threatFull 20
// and escape.threatAt 0.2 the trace straight above the head let 16 of 40 races decide.
describe('escape in the real default room: a pointer passing over the head', () => {
  it('with the trace a pass leaves when it sends the bird off, the fields on the side it came from get at most a quarter of their share without it, and the race still decides', () => {
    const room = onPerch();
    const without = realGoals(room, null);
    const fromLeft = realGoals(room, PASS_FROM_LEFT);
    const fromRight = realGoals(room, mirrored(PASS_FROM_LEFT));
    const withTrace = realTally(room, fromRight, -1, realTally(room, fromLeft, 1));
    const base = realTally(room, without, -1, realTally(room, without, 1));
    const shareWith = withTrace.toward / Math.max(1, withTrace.decided);
    const shareWithout = base.toward / Math.max(1, base.decided);
    measured.push(
      `real room, bird on its perch at 0.5, eye (${room.eye.x.toFixed(0)}, ${room.eye.y.toFixed(0)}), field ${room.sight.here}, alarm ${REAL_ALARM}, ${REAL_RACES} fresh circuits per side: ` +
        `with the measured pass decided ${withTrace.decided}/${withTrace.all} (${pct(withTrace.decided, withTrace.all)}), toward the side it came from ${pct(withTrace.toward, withTrace.decided)} of the goals; ` +
        `without decided ${base.decided}/${base.all} (${pct(base.decided, base.all)}), toward ${pct(base.toward, base.decided)}`,
    );
    expect(shareWithout).toBeGreaterThan(0);
    expect(shareWith).toBeLessThanOrEqual(0.25 * shareWithout);
    expect(withTrace.decided / withTrace.all, `decided ${withTrace.decided}/${withTrace.all}`).toBeGreaterThanOrEqual(0.9);
  });

  it('a trace far past full straight above the head (slices 17 and 18) does not keep the bird from leaving', () => {
    const room = onPerch();
    const near = new Array<number>(NEAR_DIRS).fill(0);
    near[17] = 1000;
    near[18] = 1000;
    const level = fieldThreat(room.world, room.sight, room.eye, near);
    let held = 0;
    let most = 0;
    for (let f = 0; f < FIELDS; f++) {
      if (!((room.sight.stand[f] ?? 0) > 0)) continue;
      most = Math.max(most, level[f] as number);
      if ((level[f] as number) > P('escape.threatAt')) held++;
    }
    const withTrace = realTally(room, realGoals(room, near), 1);
    const base = realTally(room, realGoals(room, null), 1);
    measured.push(
      `real room, trace far past full in slices 17 and 18: fields with room to stand above escape.threatAt ${held} (largest level ${most.toFixed(3)}); ` +
        `decided ${withTrace.decided}/${withTrace.all} (${pct(withTrace.decided, withTrace.all)}), without ${base.decided}/${base.all} (${pct(base.decided, base.all)})`,
    );
    expect(withTrace.decided / withTrace.all, `decided ${withTrace.decided}/${withTrace.all}`).toBeGreaterThanOrEqual(0.9);
  });
});

describe('escape optics: which fields a change seen round the eye reaches', () => {
  it('a change seen above-left reaches the fields lying left below the eye, hardly those lying right below it', () => {
    const near = new Array<number>(NEAR_DIRS).fill(0);
    near[nearSlice(-1, -1.2)] = P('escape.threatFull');
    const level = threatLevels(dirs(), near);
    const below = (f: number): boolean => point(f).y > EYE.y;
    const leftBelow = [...Array(FIELDS).keys()].filter((f) => below(f) && point(f).x < EYE.x - L);
    const rightBelow = [...Array(FIELDS).keys()].filter((f) => below(f) && point(f).x > EYE.x + L);
    expect(leftBelow.length).toBeGreaterThan(4);
    expect(rightBelow.length).toBeGreaterThan(4);
    const leftMin = Math.min(...leftBelow.map((f) => level[f] as number));
    const rightMax = Math.max(...rightBelow.map((f) => level[f] as number));
    measured.push(`optics: a full trace above-left (slice ${nearSlice(-1, -1.2)}) gives the left-below fields ${leftMin.toFixed(2)} or more, the right-below ones ${rightMax.toFixed(2)} at most`);
    expect(leftMin).toBeGreaterThan(rightMax);
    // Only the left-below fields get enough to drive their danger cells.
    expect(leftMin).toBeGreaterThan(P('escape.threatAt'));
    expect(rightMax).toBeLessThan(P('escape.threatAt'));
  });

  it('in the real room each field with room to stand gets the direction of its spots, in the slice nearSlice names; fields without get none', () => {
    const { world, sight, eye } = perched();
    const d = fieldDirections(world, sight, eye);
    const near = leftTrace();
    const threat = fieldThreat(world, sight, eye, near);
    let withSpots = 0;
    const sides = { left: 0, right: 0 };
    for (let f = 0; f < FIELDS; f++) {
      const spots = sight.spots[f] ?? [];
      if (spots.length === 0) {
        expect(Number.isNaN(d[f]), `field ${f}`).toBe(true);
        expect(threat[f]).toBe(0);
        continue;
      }
      withSpots++;
      const mx = spots.reduce((a, s) => a + world.point(s.surfaceId, s.u).x, 0) / spots.length;
      const my = spots.reduce((a, s) => a + world.point(s.surfaceId, s.u).y, 0) / spots.length;
      const slice = Math.floor((d[f] as number) / ((2 * Math.PI) / NEAR_DIRS));
      expect(slice, `field ${f}`).toBe(nearSlice(mx - eye.x, my - eye.y));
      // Screen y grows downwards: what lies below the eye is in the slices 0-11 (right of the
      // eye 0-5, left of it 6-11), what lies above in 12-23 (left 12-17, right 18-23).
      const left = mx < eye.x;
      const [lo, hi] = my > eye.y ? (left ? [6, 11] : [0, 5]) : left ? [12, 17] : [18, 23];
      if (left) sides.left++;
      else sides.right++;
      expect(slice, `field ${f} at (${mx.toFixed(0)}, ${my.toFixed(0)}), eye (${eye.x.toFixed(0)}, ${eye.y.toFixed(0)})`).toBeGreaterThanOrEqual(lo as number);
      expect(slice, `field ${f} at (${mx.toFixed(0)}, ${my.toFixed(0)}), eye (${eye.x.toFixed(0)}, ${eye.y.toFixed(0)})`).toBeLessThanOrEqual(hi as number);
    }
    expect(withSpots).toBeGreaterThan(4);
    expect(sides.left).toBeGreaterThan(1);
    expect(sides.right).toBeGreaterThan(1);
    expect(Array.from(threat)).toEqual(Array.from(threatLevels(d, near)));
  });

  it('a faint change in every direction (below escape.threatAt) holds no field back: the races go exactly as with none', () => {
    const faint = threatLevels(dirs(), new Array<number>(NEAR_DIRS).fill(0.15 * P('escape.threatFull')));
    expect(Math.max(...faint)).toBeLessThan(P('escape.threatAt'));
    for (const seed of [1, 2]) {
      const a = new PlaceCircuit(seed, TRAITS, null);
      const b = new PlaceCircuit(seed, TRAITS, null);
      for (let i = 1; i <= 60; i++) {
        expect(b.escape(ROOM, faint, 1, i * STARTLE_GAP_MS)).toBe(a.escape(ROOM, null, 1, i * STARTLE_GAP_MS));
        expect(b.spikeCounts()).toEqual(a.spikeCounts());
      }
      expect(canonicalJson(b.exportState())).toBe(canonicalJson(a.exportState()));
    }
    // A change above that level does reach the race.
    const plain = threatLevels(dirs(), new Array<number>(NEAR_DIRS).fill(0.5 * P('escape.threatFull')));
    expect(startles(1, plain, 60)).not.toEqual(startles(1, null, 60));
  });
});

describe('nearSlice: the slices of the near view', () => {
  it('lays the slices out as nearView does: 0 just below the screen x axis, straight up between 17 and 18, none without a direction', () => {
    expect(nearSlice(1, 0.01)).toBe(0);
    expect(nearSlice(1, -0.01)).toBe(NEAR_DIRS - 1);
    expect(nearSlice(0.01, -1)).toBe(18);
    expect(nearSlice(-0.01, -1)).toBe(17);
    expect(nearSlice(-1, 0.01)).toBe(11);
    expect(nearSlice(-1, -0.01)).toBe(12);
    expect(nearSlice(0, 0)).toBe(-1);
    expect(nearSlice(Number.NaN, 1)).toBe(-1);
    // A small thing seen in a direction darkens most the slice nearSlice names.
    for (let a = 0.05; a < 2 * Math.PI; a += 0.137) {
      const dx = 300 * Math.cos(a);
      const dy = 300 * Math.sin(a);
      const view = nearView(dx, dy, 1);
      expect(nearSlice(dx, dy), `angle ${a.toFixed(3)}`).toBe(view.indexOf(Math.min(...view)));
    }
  });
});

describe('escape: what is kept', () => {
  it('a save from before the danger cells reads as a bird that never fled; the escape counters, the goal and the weights come through a save', () => {
    const c = new PlaceCircuit(1, TRAITS, null);
    c.choose(ROOM, STARTLE_GAP_MS);
    const state = c.exportState() as PlaceState & { last: Record<string, unknown> };
    const { escapes, escape, ...last } = state.last;
    expect(escapes).toBe(0);
    expect(escape).toBe(-1);
    const old = JSON.parse(JSON.stringify({ ...state, last })) as PlaceState;
    const restored = new PlaceCircuit(1, TRAITS, old);
    expect(restored.readout().escapes).toBe(0);
    expect(restored.readout().escape).toBe(-1);
    // Restored, not started afresh: it goes on exactly as the original.
    expect(restored.choose(ROOM, 2 * STARTLE_GAP_MS)).toBe(c.choose(ROOM, 2 * STARTLE_GAP_MS));
    expect(restored.spikeCounts()).toEqual(c.spikeCounts());

    const e = new PlaceCircuit(2, TRAITS, null);
    const weights = canonicalJson(e.exportState().weights);
    let fled = -1;
    let i = 0;
    while (fled < 0 && i < 20) fled = e.escape(ROOM, null, 1, ++i * STARTLE_GAP_MS);
    expect(fled).toBeGreaterThanOrEqual(0);
    // An escape teaches the circuit nothing.
    expect(canonicalJson(e.exportState().weights)).toBe(weights);
    const r = e.readout();
    expect(r.escape).toBe(fled);
    expect(r.escapes).toBe(1);
    expect(r.episodes).toBe(i);
    expect(e.goal).toBe(fled);
    const back = new PlaceCircuit(2, TRAITS, JSON.parse(JSON.stringify(e.exportState())) as PlaceState);
    expect(back.readout().escape).toBe(fled);
    expect(back.readout().escapes).toBe(1);
    expect(back.goal).toBe(fled);
    expect(back.escape(ROOM, null, 1, (i + 1) * STARTLE_GAP_MS)).toBe(e.escape(ROOM, null, 1, (i + 1) * STARTLE_GAP_MS));
  });
});

describe('escape: only the room to stand that lies open drives the race (spec amendment A10)', () => {
  /** An open-way share per field (world/sight.ts fieldReach gives it in the bird). */
  const share = (fn: (f: number) => number): number[] => Array.from({ length: FIELDS }, (_, f) => fn(f));

  it('with every way open the race is the race without the share, to the last bit', () => {
    const ones = share(() => 1);
    const trace = threatLevels(dirs(), leftTrace());
    for (const seed of [1, 2]) {
      for (const threat of [null, trace]) {
        const a = new PlaceCircuit(seed, TRAITS, null);
        const b = new PlaceCircuit(seed, TRAITS, null);
        for (let i = 1; i <= 60; i++) {
          expect(b.escape(ROOM, threat, 1, i * STARTLE_GAP_MS, ones)).toBe(a.escape(ROOM, threat, 1, i * STARTLE_GAP_MS));
          expect(b.spikeCounts()).toEqual(a.spikeCounts());
        }
        expect(canonicalJson(b.exportState())).toBe(canonicalJson(a.exportState()));
      }
    }
  });

  it('a field whose ways are all closed never wins and the race still decides; a share that is not a number is a closed way; a field half open wins far less often', () => {
    const run = (open: number[]): number[][] =>
      SEEDS.map((seed) => {
        const c = new PlaceCircuit(seed, TRAITS, null);
        return Array.from({ length: CALLS }, (_, i) => c.escape(ROOM, null, 1, (i + 1) * STARTLE_GAP_MS, open));
      });
    // Columns 8-11 (floor and low branches there) lie behind something no flight gets past.
    const closed = run(share((f) => (f % COLS >= 8 ? 0 : 1)));
    const t = tally(closed);
    const right = closed.flat().filter((f) => f >= 0 && f % COLS >= 8).length;
    // The fields of columns 0-3 half open.
    const half = tally(run(share((f) => (f % COLS <= 3 ? 0.5 : 1))));
    const all = tally(seriesOf('none'));
    measured.push(
      `escape with the fields of columns 8-11 closed: decided ${t.decided}/${t.all} (${pct(t.decided, t.all)}), goals in columns 8-11 ${right}, in the surround ${t.inSurround}, goals by column 0-11 ${t.byColumn.join(' ')}; ` +
        `columns 0-3 half open: decided ${half.decided}/${half.all}, columns 0-3 ${pct(half.left, half.decided)} of the goals (every way open ${pct(all.left, all.decided)})`,
    );
    expect(right).toBe(0);
    expect(t.inSurround).toBe(0);
    expect(t.decided / t.all, `decided ${t.decided}/${t.all}`).toBeGreaterThanOrEqual(0.97);
    expect(run(share((f) => (f % COLS >= 8 ? Number.NaN : 1)))).toEqual(closed);
    expect(half.left / half.decided).toBeLessThanOrEqual(0.5 * (all.left / all.decided));
    expect(half.decided / half.all, `decided ${half.decided}/${half.all}`).toBeGreaterThanOrEqual(0.97);
  });
});

/* ------------------------------ in the bird ------------------------------ */

describe('escape in the room: by flight, away from the surroundings', () => {
  // The room filmed on the real desktop on 10 December 2026, as in escapeFlight.test.ts: Jako on
  // its branch to the right of the bird's perch, its two bowls, the nest twig far left.
  const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
  const BODIES = [
    { id: 'neighbour', x: 1526, y: 833, width: 134, height: 158 },
    { id: 'bowl-0', x: 1335, y: 962, width: 61, height: 32, thing: true },
    { id: 'bowl-1', x: 1777, y: 962, width: 61, height: 32, thing: true },
  ];
  const PERCHES = [
    { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 },
    { id: 'nest-twig', x0: 87, y0: 953, x1: 130, y1: 953 },
  ];
  interface Inner {
    world: World;
    brain: { reset(events: unknown[]): void; startleNow(impulse: number, flee: boolean): void; st: { travel: unknown } };
  }

  it('startled anywhere on its perch, the bird flies off to a place outside its own column and the next, not always to the same surface, through nothing solid', () => {
    let startled = 0;
    let flown = 0;
    let away = 0;
    let inside = 0;
    const surfaces: Record<string, number> = {};
    const perSeed: string[] = [];
    for (const seed of [51, 7]) {
      const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
      sim.command({ type: 'setBirdSize', lengthDip: 205 });
      sim.advanceSim(9 * 3600, { coarse: true });
      sim.command({ type: 'outside', room: 'main', bodies: BODIES, perches: PERCHES });
      const inner = sim as unknown as Inner;
      const world = inner.world;
      const column = (x: number): number => Math.min(PLACE_COLUMNS - 1, Math.max(0, Math.floor((x / world.geo.room.widthDip) * PLACE_COLUMNS)));
      let seedStartled = 0;
      let seedFlown = 0;
      const seedSurfaces = new Set<string>();
      for (let round = 0; round < 3; round++) {
        for (let i = 0; i <= 20; i++) {
          const u = i / 20;
          const at = world.point('stand-perch', u);
          if (world.bodyBlocked(at.x, at.y, 'perched', 'stand-perch')) continue;
          inner.brain.reset([]);
          world.placeBird('stand-perch', u);
          const from = column(world.state.bird.x);
          inner.brain.startleNow(1, true);
          startled += 1;
          seedStartled += 1;
          let flew = false;
          for (let step = 0; step < 240; step++) {
            sim.advanceSim(0.05);
            const bird = world.state.bird;
            if (bird.mode === 'flying') {
              flew = true;
              if (world.bodyBlocked(bird.x, bird.y, 'flying')) inside += 1;
            }
            if (flew && bird.mode !== 'flying' && inner.brain.st.travel === null) break;
          }
          if (!flew) continue;
          flown += 1;
          seedFlown += 1;
          const bird = world.state.bird;
          if (Math.abs(column(bird.x) - from) > 1) away += 1;
          const on = bird.surfaceId ?? 'in the air';
          surfaces[on] = (surfaces[on] ?? 0) + 1;
          seedSurfaces.add(on);
        }
      }
      perSeed.push(`seed ${seed}: flew ${seedFlown}/${seedStartled}, landed on ${seedSurfaces.size} surfaces`);
    }
    measured.push(`in the room filmed on 10 Dec: startled on the perch ${startled} times, flew ${flown} (${((100 * flown) / startled).toFixed(1)}%); landed outside the start column ±1 ${away}/${flown}; landings per surface ${JSON.stringify(surfaces)}; steps inside something solid ${inside}; ${perSeed.join('; ')}`);
    expect(flown).toBeGreaterThanOrEqual(0.9 * startled);
    expect(away).toBe(flown);
    expect(Object.keys(surfaces).length).toBeGreaterThanOrEqual(2);
    expect(inside).toBe(0);
  }, 120_000);

  it("startled on the neighbour's branch on either side of his body, the bird flies off outside its column and the next, or freezes where it stands; it never walks or sidesteps instead (spec amendment A10)", () => {
    const BRANCH = 'out:branch';
    /** The neighbour's body (BODIES[0]): the branch is tried left and right of it. */
    const JAKO = { x0: 1526, x1: 1660 };
    interface Leg {
      kind: string;
      sb: string;
      ub: number;
    }
    interface BranchInner {
      world: World;
      place: { goal: number };
      brain: Record<string, unknown> & {
        reset(events: unknown[]): void;
        startleNow(impulse: number, flee: boolean): void;
        st: { travel: { legs: Leg[] } | null; cur: { id: string } };
      };
    }
    const n = { startled: 0, undecided: 0, flown: 0, away: 0, straight: 0, froze: 0, walked: 0, walkedInStartColumn: 0, inside: 0 };
    const sides = { left: { startled: 0, flown: 0, froze: 0 }, right: { startled: 0, flown: 0, froze: 0 } };
    const surfaces: Record<string, number> = {};
    const tried: string[] = [];
    for (const seed of [51, 7, 1]) {
      const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
      sim.command({ type: 'setBirdSize', lengthDip: 205 });
      sim.advanceSim(9 * 3600, { coarse: true });
      sim.command({ type: 'outside', room: 'main', bodies: BODIES, perches: PERCHES });
      const inner = sim as unknown as BranchInner;
      const world = inner.world;
      const brain = inner.brain;
      const column = (x: number): number => Math.min(PLACE_COLUMNS - 1, Math.max(0, Math.floor((x / world.geo.room.widthDip) * PLACE_COLUMNS)));
      // The places on the branch where the body fits: some left of the neighbour's body, some right of it.
      const free: number[] = [];
      for (let i = 0; i <= 40; i++) {
        const at = world.point(BRANCH, i / 40);
        // A place a bird can be put whichever way it faces (11 Dec 2026: the body is breast in
        // front and tail behind; the bird is put there below facing as it happens to face).
        if (world.standFree(at.x, at.y, 'perched', BRANCH)) free.push(i / 40);
      }
      const left = free.filter((u) => world.point(BRANCH, u).x < JAKO.x0);
      const right = free.filter((u) => world.point(BRANCH, u).x > JAKO.x1);
      expect(left.length, `seed ${seed}: places left of the neighbour`).toBeGreaterThanOrEqual(2);
      expect(right.length, `seed ${seed}: places right of the neighbour`).toBeGreaterThanOrEqual(2);
      tried.push(`seed ${seed}: u ${free.join(', ')}`);
      // The spot the escape was sent to, read from the product's own escapeTarget.
      const own = (Object.getPrototypeOf(brain) as { escapeTarget(this: unknown): { surfaceId: string; u: number } | null }).escapeTarget;
      let target: { surfaceId: string; u: number } | null = null;
      brain.escapeTarget = () => (target = own.call(brain));
      for (let round = 0; round < 2; round++) {
        for (const u of free) {
          const side = world.point(BRANCH, u).x < JAKO.x0 ? sides.left : sides.right;
          brain.reset([]);
          world.placeBird(BRANCH, u);
          const start = { x: world.state.bird.x, u: world.state.bird.u, column: column(world.state.bird.x) };
          target = null;
          brain.startleNow(1, true);
          n.startled += 1;
          side.startled += 1;
          if (inner.place.goal < 0) n.undecided += 1;
          let flew = false;
          let firstLegs: Leg[] | null = null;
          let onFoot = false;
          // Where the bird was while the startle lasted (what it does after the startle is not the startle's).
          let held = { surfaceId: world.state.bird.surfaceId, x: start.x, u: start.u };
          for (let step = 0; step < 240; step++) {
            sim.advanceSim(0.05);
            const bird = world.state.bird;
            const tr = brain.st.travel;
            const startled = brain.st.cur.id === 'startle';
            if (tr && startled) {
              firstLegs ??= tr.legs.map((l) => ({ ...l }));
              if (tr.legs.some((l) => l.kind !== 'fly')) onFoot = true;
            }
            if (bird.mode === 'flying') {
              flew = true;
              if (world.bodyBlocked(bird.x, bird.y, 'flying')) n.inside += 1;
            }
            if (flew && bird.mode !== 'flying' && tr === null) break;
            if (!startled) break;
            held = { surfaceId: bird.surfaceId, x: bird.x, u: bird.u };
          }
          const bird = world.state.bird;
          if (onFoot) {
            n.walked += 1;
            if (column(held.x) === start.column) n.walkedInStartColumn += 1;
          }
          if (flew) {
            n.flown += 1;
            side.flown += 1;
            if (Math.abs(column(bird.x) - start.column) > 1) n.away += 1;
            const on = bird.surfaceId ?? 'in the air';
            surfaces[on] = (surfaces[on] ?? 0) + 1;
            // Flown straight to the place escapeTarget gave: no way round it re-targeted the escape.
            const t = target as { surfaceId: string; u: number } | null;
            const first = firstLegs?.[0];
            if (t && firstLegs?.length === 1 && first?.kind === 'fly' && first.sb === t.surfaceId && first.ub === t.u) n.straight += 1;
          } else if (!onFoot && held.surfaceId === BRANCH && held.x === start.x && held.u === start.u) {
            n.froze += 1;
            side.froze += 1;
          }
        }
      }
      delete brain.escapeTarget;
    }
    measured.push(
      `startled on the neighbour's branch (${tried.join('; ')}): ${n.startled} times, races with no winner ${n.undecided}; flew ${n.flown} (outside the start column ±1 ${n.away}, straight to the escape target ${n.straight}), froze in place ${n.froze}, ` +
        `walked or sidestepped ${n.walked} (ending in the start column ${n.walkedInStartColumn}); left of the neighbour ${JSON.stringify(sides.left)}, right of him ${JSON.stringify(sides.right)}; landings ${JSON.stringify(surfaces)}; steps inside something solid ${n.inside}`,
    );
    expect(n.walked).toBe(0);
    expect(n.away).toBe(n.flown);
    expect(n.away + n.froze).toBe(n.startled);
    expect(n.straight).toBe(n.flown);
    expect(n.inside).toBe(0);
    // The protocol measures flights too, not only freezes.
    expect(n.flown).toBeGreaterThan(0);
  }, 120_000);
});
