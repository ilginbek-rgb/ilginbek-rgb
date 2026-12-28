/**
 * A bird that is saved on a place another program draws (the neighbour's branch, the nest's twig) and
 * opened again (23 December 2026, §269). The save now holds where those places were: until the shell has
 * looked for the first time the bird stands where it stood, with what it was doing and all its cells as
 * they were. The first look then says what is there: the same branch, and it goes on; a branch elsewhere
 * or none, and there is nothing under its feet: it comes down from where it is. It is never put anywhere.
 * Before, the bird was put on its own perch and its brain began anew.
 */
import { describe, expect, it } from 'vitest';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { OutsideBody, OutsidePerch, SimState } from '../../src/core/types';
import { beginTravel, planFlight } from '../../src/core/world/travel';
import type { WorldState } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const NEIGHBOUR: OutsideBody = { id: 'neighbour', x: 1680, y: 730, width: 150, height: 230 };
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const ON = 'out:branch';
/** The bird's own limit in flight (K1), m/s². */
const LIMIT = 10.08;
const H = 0.05;

type Inner = { world: World; brain: { reset(e: unknown[]): void; applyMeta(): void; st: { travel: unknown }; hooks: never } };
const inner = (sim: Simulation): Inner => sim as unknown as Inner;
const tell = (sim: Simulation, perches: OutsidePerch[], bodies: OutsideBody[] = [NEIGHBOUR]): void => {
  expect(sim.command({ type: 'outside', room: 'main', bodies: bodies.map((b) => ({ ...b })), perches: perches.map((p) => ({ ...p })), bowls: [] }).ok).toBe(true);
};
const moved = (dx: number, dy: number): OutsidePerch => ({ ...BRANCH, x0: BRANCH.x0 + dx, x1: BRANCH.x1 + dx, y0: BRANCH.y0 + dy, y1: BRANCH.y1 + dy });

function open(state: SimState): Simulation {
  const parsed = parseEnvelope(serializeEnvelope(makeEnvelope(state, EPOCH + 1)));
  if (!parsed.ok) throw new Error(parsed.reasonTr);
  return Simulation.restore(parsed.envelope.state, { rooms: ROOMS.map((r) => ({ ...r })), tzOffsetMin: 0 });
}

/** A bird that has stood on the neighbour's branch for a while and is doing something there. */
function onTheBranch(seed = 51, u = 0.25): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  sim.advanceSim(8.5 * 3600, { coarse: true });
  tell(sim, [BRANCH]);
  const { world, brain } = inner(sim);
  world.placeBird(ON, u, 1);
  brain.reset([]);
  brain.applyMeta();
  for (let i = 0; i < 200 && (i < 40 || sim.snapshot().bird.surfaceId !== ON || inner(sim).brain.st.travel); i++) sim.advanceSim(0.25);
  expect(sim.snapshot().bird.surfaceId).toBe(ON);
  return sim;
}

interface Seen { accel: number; step: number; at: string; landed: string | null; afterS: number }
/** Lives on in single 50 ms steps until it stands again; the body's middle, its largest change of velocity and its largest step. */
function watch(sim: Simulation, from: { x: number; y: number }, v0 = { x: 0, y: 0 }): Seen {
  const w = inner(sim).world;
  const middle = (): { x: number; y: number } => {
    const b = sim.snapshot().bird;
    return { x: b.x, y: b.surfaceId === null ? b.y : b.y - w.centreHeight };
  };
  let p = from;
  let v = v0;
  const seen: Seen = { accel: 0, step: 0, at: '', landed: null, afterS: 0 };
  for (let i = 0; i < 400; i++) {
    sim.advanceSim(H);
    const q = middle();
    const u = { x: (q.x - p.x) / w.dipPerM / H, y: (q.y - p.y) / w.dipPerM / H };
    const a = Math.hypot(u.x - v.x, u.y - v.y) / H;
    if (a > seen.accel) {
      seen.accel = a;
      seen.at = `${((i + 1) * H).toFixed(2)} s ${sim.snapshot().bird.surfaceId ?? 'air'}`;
    }
    seen.step = Math.max(seen.step, Math.hypot(q.x - p.x, q.y - p.y));
    p = q;
    v = u;
    const b = sim.snapshot().bird;
    if (b.surfaceId !== null) {
      seen.landed = b.surfaceId;
      seen.afterS = (i + 1) * H;
      break;
    }
  }
  return seen;
}
const middleOf = (sim: Simulation): { x: number; y: number } => {
  const b = sim.snapshot().bird;
  return { x: b.x, y: b.surfaceId === null ? b.y : b.y - inner(sim).world.centreHeight };
};

describe('schema 26: a bird saved on a place that is not its own is opened where it was', () => {
  it('is the step from 25 to 26 and adds nothing', () => {
    const step = MIGRATIONS[25]!;
    expect(step.from).toBe(25);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(26);
    const old = { world: { bird: { surfaceId: 'stand-perch' } } };
    expect(step.up(old)).toEqual(old);
  });

  it('opened, it stands on the same place, does the same and is the same to the last cell; told the branch is there, it lives on as the bird that was never closed', () => {
    const never = onTheBranch();
    const before = never.snapshot();
    const again = open(never.getState());
    expect(again.getState()).toEqual(never.getState());
    expect(again.getStats().rehomes).toBe(0);
    expect(again.snapshot().bird).toEqual(before.bird);
    expect(again.snapshot().behaviour).toEqual(before.behaviour);
    for (const s of [never, again]) tell(s, [BRANCH]);
    for (let i = 0; i < 120 * 4; i++) expect(again.advanceSim(0.25)).toEqual(never.advanceSim(0.25));
    expect(again.getState()).toEqual(never.getState());
  }, 120_000);

  it('until the first look it stays on the branch it remembers', () => {
    const again = open(onTheBranch().getState());
    const at = again.snapshot().bird;
    again.advanceSim(H);
    const b = again.snapshot().bird;
    expect(b.surfaceId).toBe(ON);
    expect(Math.hypot(b.x - at.x, b.y - at.y)).toBeLessThan(10);
  }, 60_000);

  for (const [name, perches] of [
    ['gone', []],
    ['30 DIP lower', [moved(0, 30)]],
    ['30 DIP higher', [moved(0, -30)]],
    ['3 DIP higher', [moved(0, -3)]],
    ['15 DIP higher', [moved(0, -15)]],
    ['60 DIP higher', [moved(0, -60)]],
    ['100 DIP higher', [moved(0, -100)]],
    ['200 DIP to the right, away from under it', [moved(200, 0)]],
  ] as [string, OutsidePerch[]][]) {
    it(`the branch is ${name}: it is put nowhere, it comes down from where it is`, () => {
      const again = open(onTheBranch().getState());
      const from = middleOf(again);
      tell(again, perches);
      // Being told moves nothing: only what is under its feet is different.
      const told = middleOf(again);
      expect(Math.hypot(told.x - from.x, told.y - from.y)).toBeLessThan(1e-6);
      const s = watch(again, from);
      console.log(`MEASURED branch ${name}: largest ${s.accel.toFixed(2)} m/s² (${s.at}), largest step ${s.step.toFixed(1)} DIP, on ${s.landed} after ${s.afterS.toFixed(2)} s`);
      expect(s.landed).not.toBeNull();
      expect(s.accel).toBeLessThan(LIMIT);
      expect(again.getStats().rehomes).toBe(0);
    }, 60_000);
  }

  it('the branch lies along itself a little to the side, still under its feet: it stands where it stood', () => {
    const flat: OutsidePerch = { ...BRANCH, y1: BRANCH.y0 };
    const sim = onTheBranch();
    tell(sim, [flat]);
    const again = open(sim.getState());
    const at = again.snapshot().bird;
    tell(again, [{ ...flat, x0: flat.x0 + 20, x1: flat.x1 + 20 }]);
    const b = again.snapshot().bird;
    expect(b.surfaceId).toBe(ON);
    expect(Math.hypot(b.x - at.x, b.y - at.y)).toBeLessThan(1e-6);
    expect(inner(again).world.point(ON, inner(again).world.state.bird.u).x).toBeCloseTo(b.x, 6);
  }, 60_000);

  for (const [name, perches] of [['there', [BRANCH]], ['gone', []], ['40 DIP higher', [moved(0, -40)]], ['120 DIP to the right', [moved(120, 0)]]] as [string, OutsidePerch[]][]) {
    it(`saved on the wing to the branch, which is ${name} at the first look: no velocity vanishes and it is put nowhere`, () => {
      const sim = onTheBranch();
      const { world, brain } = inner(sim);
      world.placeBird('stand-perch', 0.5, 1);
      brain.reset([]);
      brain.st.travel = beginTravel(world, planFlight({ surfaceId: ON, u: 0.3 }), 0, brain.hooks);
      brain.applyMeta();
      const flight = (): { phase?: string; airS?: number } | null => brain.st.travel as { phase?: string; airS?: number } | null;
      for (let i = 0; i < 200 && !(flight()?.phase === 'cruise' && (flight()?.airS ?? 0) > 0.3); i++) sim.advanceSim(H);
      expect(sim.snapshot().bird.surfaceId).toBeNull();
      const a = middleOf(sim);
      sim.advanceSim(H);
      const b = middleOf(sim);
      const again = open(sim.getState());
      expect(again.getState()).toEqual(sim.getState());
      tell(again, perches);
      expect(middleOf(again)).toEqual(b);
      const v = { x: (b.x - a.x) / world.dipPerM / H, y: (b.y - a.y) / world.dipPerM / H };
      const s = watch(again, b, v);
      console.log(`MEASURED on the wing, branch ${name}: largest ${s.accel.toFixed(2)} m/s² (${s.at}), largest step ${s.step.toFixed(1)} DIP, on ${s.landed} after ${s.afterS.toFixed(2)} s`);
      expect(s.landed).not.toBeNull();
      expect(s.accel).toBeLessThan(LIMIT);
      expect(again.getStats().rehomes).toBe(0);
    }, 60_000);
  }

  it('told while it is paused that the branch is gone, it comes down when it goes on', () => {
    const again = open(onTheBranch().getState());
    again.command({ type: 'setPaused', paused: true });
    const from = middleOf(again);
    tell(again, [], []);
    expect(middleOf(again)).toEqual(from);
    again.command({ type: 'setPaused', paused: false });
    expect(again.snapshot().bird.surfaceId).toBeNull();
    const s = watch(again, from);
    expect(s.landed).not.toBeNull();
    expect(s.accel).toBeLessThan(LIMIT);
  }, 60_000);

  it('hours of closed time are lived from the branch: it is put nowhere', () => {
    const again = open(onTheBranch().getState());
    again.applyOffline(6 * 3600 * 1000);
    expect(again.getStats().rehomes).toBe(0);
    tell(again, [], []);
    for (let i = 0; i < 400; i++) again.advanceSim(H);
    expect(again.getStats().rehomes).toBe(0);
  }, 60_000);

  it('an older save does not know where the branch was: opened as before, on its own perch', () => {
    const state = structuredClone(onTheBranch().getState()) as SimState;
    delete (state.world as WorldState).places;
    const again = open(state);
    expect(again.snapshot().bird.surfaceId).toBe('stand-perch');
    expect(again.getStats().rehomes).toBe(1);
    again.advanceSim(10);
  }, 60_000);

  it('with nothing around it the save holds no such field', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    tell(sim, [], []);
    expect('places' in (sim.getState().world as WorldState)).toBe(false);
  });
});
