/**
 * A startled bird among solid things, and a bird whose flight is held up in the air.
 *
 * Filmed on the real desktop on 10 December 2026: the bird took off from its perch, stopped
 * above its food cup and hung there for 1.05 s without a wing moving, then flew back. The
 * escape flight of a startled bird was flown without asking whether its way was clear; the
 * step that would have put its body into the cup was not taken, and nothing else happened
 * until the wait for a closed way was over.
 *
 * Nothing here checks what the bird chooses (whether it flees, and where to): only that the
 * room is solid for that flight too, and that a body held up in the air keeps beating.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { BirdKinematics, OutsideBody, OutsidePerch, PoseChannels, Snapshot } from '../../src/core/types';
import { neutralPose } from '../../src/core/world/pose';
import { advanceTravel, beginTravel, legRemaining, planFlight, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import { travelPose, wingBeat } from '../../src/core/world/travelPose';
import type { Travel, WorldState } from '../../src/core/world/types';
import { OUTSIDE_PREFIX, World } from '../../src/core/world/world';
import { createPlaceholderRig } from '../../src/renderer/rig';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
/** What stood beside the bird on the real desktop on 10 December 2026 (physical pixels, scale 1). */
const BODIES: OutsideBody[] = [
  { id: 'neighbour', x: 1526, y: 833, width: 134, height: 158 },
  { id: 'bowl-0', x: 1335, y: 962, width: 61, height: 32, thing: true },
  { id: 'bowl-1', x: 1777, y: 962, width: 61, height: 32, thing: true },
];
const PERCHES: OutsidePerch[] = [
  { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 },
  { id: 'nest-twig', x0: 87, y0: 953, x1: 130, y1: 953 },
];
const BRANCH_ID = `${OUTSIDE_PREFIX}branch`;
const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };

const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

interface Inner {
  world: World;
  brain: { reset(events: unknown[]): void; startleNow(impulse: number, flee: boolean): void };
}

describe('the escape flight of a startled bird', () => {
  it('is never flown into something solid: no flight stands still in the air, from any place on the perch', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    sim.advanceSim(9 * 3600, { coarse: true });
    sim.command({ type: 'outside', room: 'main', bodies: BODIES, perches: PERCHES });
    const inner = sim as unknown as Inner;
    const world = inner.world;
    const travelNow = (): Travel | null => (sim.getState().behaviour as { travel: Travel | null }).travel;
    let startled = 0;
    let flown = 0;
    let stayed = 0;
    let held = 0;
    let inside = 0;
    let longestAirS = 0;
    for (let round = 0; round < 12; round++) {
      for (let i = 0; i <= 20; i++) {
        const u = i / 20;
        const at = world.point('stand-perch', u);
        if (world.bodyBlocked(at.x, at.y, 'perched', 'stand-perch')) continue;
        inner.brain.reset([]);
        world.placeBird('stand-perch', u);
        inner.brain.startleNow(1, true);
        startled += 1;
        let flew = false;
        let airS = 0;
        let heldHere = false;
        for (let step = 0; step < 240; step++) {
          sim.advanceSim(0.05);
          const bird = world.state.bird;
          const tr = travelNow();
          if (bird.mode === 'flying') {
            flew = true;
            airS += 0.05;
            if (world.bodyBlocked(bird.x, bird.y, 'flying')) inside += 1;
          }
          if (tr && (tr.heldS ?? 0) > 0 && bird.mode === 'flying') heldHere = true;
          if (flew && bird.mode !== 'flying' && tr === null) break;
        }
        if (flew) flown += 1;
        else stayed += 1;
        if (heldHere) held += 1;
        longestAirS = Math.max(longestAirS, airS);
      }
    }
    console.log(`startled on the perch ${startled} times: flew ${flown}, stayed ${stayed}; flights that stood still in the air ${held}; steps inside something solid ${inside}; longest flight ${longestAirS.toFixed(2)} s`);
    expect(startled).toBeGreaterThan(200);
    // It still flies when it is startled: the way is found, not refused.
    expect(flown).toBeGreaterThan(0.9 * startled);
    expect(held).toBe(0);
    expect(inside).toBe(0);
    expect(longestAirS).toBeLessThan(4);
  }, 120_000);
});

/** Eight birds (§199, 22 Dec 2026: one bird, seed 51, hid a bird held 3.5 s in the air beside its bowl's rim; a change in the bird's life before the flights moved the count of tries under the bound, so the bound on how many is on the mean of eight). */
const CLOSED_SEEDS = (process.env.SEEDS ?? '51,1,2,3,4,5,6,7').split(',').map(Number);
const closedRuns: { seed: number; tried: number; turned: number }[] = [];

describe('a flight into a way that is closed', () => {
  it.each(CLOSED_SEEDS)('seed %i never leaves the bird in the air: stopped right at a bowl or a branch, it finds the way to a place it can stand on', (seed) => {
    // Such a flight was flown before the escape asked the room for its way (the bird filmed on
    // 10 December hung above its food cup for good: stopped right at the cup, no way the room
    // counted as clear led away from it), and it is flown whenever a way closes while flying.
    // The other bird, its bowls and its branch are there from the start of the day, as they were on
    // the real desktop: the bird knows them by morning. This measures the flight into a closed way,
    // not the wariness of new things (tests/unit/novelThing.test.ts). On the scene where they
    // appeared all at once at nine, the wary bird sometimes flew on to the far nest twig instead
    // of home: 5.10 s in the air (docs/TEST-SONUCLARI.md section 75).
    const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    sim.command({ type: 'outside', room: 'main', bodies: BODIES, perches: PERCHES });
    sim.advanceSim(9 * 3600, { coarse: true });
    const inner = sim as unknown as Inner & { brain: { st: { travel: Travel | null; cur: { phase: string } } } };
    const world = inner.world;
    const st = inner.brain.st;
    const margin = P('explore.groundMarginFrac');
    const flying = (): boolean => (world.state.bird.mode as string) === 'flying';
    let tried = 0;
    let held = 0;
    let turned = 0;
    let stuck = 0;
    let longestAirS = 0;
    let longestHeldS = 0;
    const ends: Record<string, number> = {};
    for (let i = 0; i <= 10; i++) {
      for (let j = 0; j <= 30; j++) {
        const u = i / 10;
        const at = world.point('stand-perch', u);
        if (world.bodyBlocked(at.x, at.y, 'perched', 'stand-perch')) continue;
        inner.brain.reset([]);
        world.placeBird('stand-perch', u);
        // Each try is a rested bird, as its place and its brain are set anew: its breast muscle's
        // anaerobic store is full (§146; hundreds of braked flights in a row would spend it, and a bird
        // with none left cannot hold itself up in the air at all: it comes down at once).
        (sim as unknown as { s: { bio: { flightStore: number } } }).s.bio.flightStore = 1;
        inner.brain.startleNow(1, true);
        for (let k = 0; k < 40 && st.cur.phase !== 'go'; k++) sim.advanceSim(0.05);
        if (st.cur.phase !== 'go' || flying()) continue;
        // The flight as it used to be flown: straight to the place, whatever is in between.
        st.travel = beginTravel(world, planFlight({ surfaceId: 'ground', u: margin + ((1 - 2 * margin) * j) / 30 }), 0, hooks());
        tried += 1;
        let airS = 0;
        let heldS = 0;
        let newWay = false;
        for (let k = 0; k < 600; k++) {
          const before = st.travel;
          const wasFlying = flying();
          sim.advanceSim(0.05);
          if (wasFlying && flying() && st.travel !== null && st.travel !== before && st.travel.sinking !== true) newWay = true;
          if (flying()) airS += 0.05;
          if (flying() && st.travel && (st.travel.heldS ?? 0) > 0) heldS += 0.05;
          if (!flying() && airS > 0 && st.travel === null) break;
        }
        if (heldS > 0) held += 1;
        if (heldS > 0 || newWay) turned += 1;
        longestHeldS = Math.max(longestHeldS, heldS);
        if (flying()) stuck += 1;
        else {
          longestAirS = Math.max(longestAirS, airS);
          const on = world.state.bird.surfaceId ?? '?';
          ends[on] = (ends[on] ?? 0) + 1;
        }
      }
    }
    closedRuns.push({ seed, tried, turned });
    console.log(`seed ${seed}: flights straight into what is solid ${tried}: stopped in the air ${held}, stopped or set off anew in the air ${turned}, still in the air after 30 s ${stuck} (before: 67 of 279); longest time in the air ${longestAirS.toFixed(2)} s, longest time stopped ${longestHeldS.toFixed(2)} s; ended on ${JSON.stringify(ends)}`);
    // The test is about flights into a closed way: most of these are. §160 (18 Dec 2026): since §158 the
    // place circuit races again while the bird brakes, and the flight goes on to the race's winner, so
    // most such flights are no longer stopped (2 of 232) but set off anew in the air; both count, the
    // bound is the same (before: `held` alone > 100).
    expect(stuck).toBe(0);
    // Stopped once for the time a bird waits at a closed way, then home or down: a few seconds in all.
    // The bound in numbers as it was with world.blockedWaitS (1 s, removed §158): 1.2 s.
    expect(longestHeldS).toBeLessThan(1 + 0.2);
    expect(longestAirS).toBeLessThan(5);
  }, 120_000);

  it('over the eight birds, more than 200 such flights a bird, more than 100 of them stopped or set off anew', () => {
    expect(closedRuns.length).toBe(CLOSED_SEEDS.length);
    const mean = (k: 'tried' | 'turned'): number => closedRuns.reduce((a, r) => a + r[k], 0) / closedRuns.length;
    console.log(`eight birds: tries a bird ${mean('tried').toFixed(1)}, stopped or set off anew ${mean('turned').toFixed(1)}; ${JSON.stringify(closedRuns)}`);
    expect(mean('tried')).toBeGreaterThan(200);
    expect(mean('turned')).toBeGreaterThan(100);
  });
});

describe('a flight held up in the air', () => {
  interface Tick {
    x: number;
    pace: number;
    phase: number;
    blocked: boolean;
  }

  /** A flight along the branch; when it cruises, a wall of a body appears `aheadDip` before it. */
  function heldFlight(aheadDip = 400): { world: World; travel: Travel; ticks: Tick[]; wallX: number } {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    const world = new World(structuredClone(sim.getState().world) as WorldState, LEN);
    world.setOutside([], [PERCHES[0] as OutsidePerch]);
    const travel = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    const bird = world.state.bird;
    const ticks: Tick[] = [];
    let wallX = Number.NaN;
    const muscle = { flightStore: 1 };
    for (let i = 0; i < 4000 && (travel.heldS ?? 0) < 0.8 && travel.index < travel.legs.length; i++) {
      const h = Math.min(1 / 120, legRemaining(travel));
      if (h > 0) advanceTravel(world, travel, h, muscle);
      if (Number.isNaN(wallX) && travel.phase === 'cruise') {
        // A wall of a body from the top of the room to the bottom, a little ahead.
        wallX = bird.x + aheadDip;
        world.setOutside([{ id: 'neighbour', x: wallX, y: 0, width: 60, height: 1032 }], [PERCHES[0] as OutsidePerch]);
      }
      if (!Number.isNaN(wallX) && h > 1 / 121) {
        ticks.push({ x: bird.x, pace: travel.pace ?? 1, phase: wingBeat(travel)?.phase ?? Number.NaN, blocked: world.bodyBlocked(bird.x, bird.y, bird.mode, null) });
      }
      if (legRemaining(travel) <= 1e-9) travelPhaseEnd(world, travel, hooks());
    }
    return { world, travel, ticks, wallX };
  }

  function poseOf(travel: Travel): PoseChannels {
    const p = neutralPose();
    travelPose(travel, p, false);
    return p;
  }

  it('brakes before what has come into its way: the speed falls over the braking time, never in one step, and the wings beat on', () => {
    const { world, travel, ticks, wallX } = heldFlight();
    expect(world.state.bird.mode).toBe('flying');
    expect(travel.pace).toBe(0);
    // Speed in DIP a second from tick to tick (120 ticks a second).
    const speed = ticks.slice(1).map((t, i) => (t.x - (ticks[i] as Tick).x) * 120);
    const cruise = speed[0] as number;
    let hardest = 0;
    for (let i = 1; i < speed.length; i++) hardest = Math.max(hardest, (speed[i - 1] as number) - (speed[i] as number));
    const brakeTicks = ticks.filter((t) => t.pace > 0 && t.pace < 1).length;
    const stopX = (ticks.at(-1) as Tick).x;
    const reach = world.lengthDip;
    console.log(`a wall 400 DIP ahead of a cruising bird: cruise speed ${cruise.toFixed(0)} DIP/s, braked over ${(brakeTicks / 120).toFixed(3)} s, largest loss of speed in one tick ${hardest.toFixed(1)} DIP/s (${((100 * hardest) / cruise).toFixed(1)} % of the cruise speed; a dead stop is 100 %), came to rest ${(wallX - stopX).toFixed(1)} DIP before the wall's edge (bird length ${reach.toFixed(0)} DIP)`);
    expect(cruise).toBeGreaterThan(100);
    // Braking takes the braking time, give or take a tick.
    expect(brakeTicks / 120).toBeGreaterThan(P('flight.brakeS') * 0.8);
    expect(brakeTicks / 120).toBeLessThan(P('flight.brakeS') * 1.2);
    // No tick takes more than a small share of the speed (a dead stop takes all of it in one).
    expect(hardest).toBeLessThan(cruise * 0.08);
    // Solid stays solid, and it does not stop far short either.
    expect(ticks.some((t) => t.blocked)).toBe(false);
    expect(stopX).toBeLessThan(wallX);
    // The wings beat through all of it: the stroke runs on at its rate in every tick.
    const beat = (2 * Math.PI * P('flight.wingbeatHz')) / 120;
    for (let i = 1; i < ticks.length; i++) {
      expect((ticks[i] as Tick).phase - (ticks[i - 1] as Tick).phase).toBeCloseTo(beat, 6);
    }
  });

  it('a wall that appears right in front of it still stops it at once: nothing solid is entered', () => {
    // 150 DIP ahead of its middle is some 55 DIP ahead of its body: less than it needs to brake in.
    const { world, travel, ticks, wallX } = heldFlight(150);
    const moved = ticks.filter((t, i) => i > 0 && t.x !== (ticks[i - 1] as Tick).x).length;
    console.log(`a wall 150 DIP ahead: came to rest ${(wallX - (ticks.at(-1) as Tick).x).toFixed(1)} DIP before the wall's edge after ${(moved / 120).toFixed(3)} s, steps inside it ${ticks.filter((t) => t.blocked).length}`);
    expect(world.state.bird.mode).toBe('flying');
    expect(travel.heldS ?? 0).toBeGreaterThanOrEqual(0.8);
    expect(ticks.some((t) => t.blocked)).toBe(false);
  });

  it('takes the braking posture: body reared up, tail fanned, legs down, full strokes', () => {
    const { world, travel } = heldFlight();
    expect(world.state.bird.mode).toBe('flying');
    expect(travel.pace).toBe(0);
    const held = poseOf(travel);
    const flying = poseOf({ ...travel, pace: 1 });
    // Flying on it lies along its way; held up it stands in the air as it does before a landing.
    expect(flying.bodyPitch).toBeLessThan(0);
    // Reared up as before a landing: 70-80 degrees in films of real greys, not upright.
    expect(held.bodyPitch).toBeCloseTo(0.64, 6);
    expect(held.tailFan).toBeCloseTo(1, 6);
    expect(flying.tailFan).toBeLessThan(0.3);
    expect(held.legsForward).toBeGreaterThan(flying.legsForward + 0.3);
    expect(wingBeat(travel)).toMatchObject({ amp: 1, bias: 0 });
    // The posture goes with the speed it has lost, not in one step.
    const part = poseOf({ ...travel, pace: 0.5 });
    expect(part.bodyPitch).toBeGreaterThan(flying.bodyPitch + 0.3);
    expect(part.bodyPitch).toBeLessThan(held.bodyPitch - 0.3);
  });

  it('is drawn with beating wings: the stroke runs on while the stroke the core gives stands still', () => {
    const { world, travel } = heldFlight();
    const bird = world.state.bird;
    const beat = wingBeat(travel);
    expect(beat).not.toBeNull();
    const kin = (phase: number): BirdKinematics => ({ room: 'main', x: bird.x, y: bird.y, facing: 1, mode: 'flying', surfaceId: null, lengthDip: LEN, pose: poseOf(travel), beat: { amp: 1, bias: 0, phase } });
    const tipHeights = (phaseAt: (frame: number) => number): number[] => {
      const rig = createPlaceholderRig();
      const out: number[] = [];
      for (let f = 0; f < 60; f++) {
        rig.update(kin(phaseAt(f)), APPEARANCE, f === 0 ? 0 : 1 / 60);
        rig.object3d.updateWorldMatrix(true, true);
        const wrist = rig.bone('wristL');
        if (!wrist) throw new Error('missing bone wristL');
        out.push(wrist.matrixWorld.elements[13] as number);
      }
      return out.slice(20);
    };
    const swing = (ys: number[]): number => Math.max(...ys) - Math.min(...ys);
    const turns = (ys: number[]): number => {
      let n = 0;
      for (let i = 2; i < ys.length; i++) if (((ys[i] as number) - (ys[i - 1] as number)) * ((ys[i - 1] as number) - (ys[i - 2] as number)) < 0) n += 1;
      return n;
    };
    const rate = 2 * Math.PI * P('flight.wingbeatHz');
    const running = tipHeights((f) => (beat?.phase ?? 0) + (rate * f) / 60);
    const standing = tipHeights(() => beat?.phase ?? 0);
    console.log(`wrist height over 40 frames: stroke given running ${swing(running).toFixed(3)} (${turns(running)} turns), stroke given standing still ${swing(standing).toFixed(3)} (${turns(standing)} turns)`);
    // Before: a stroke that stood still gave a wing that stood still (swing 0).
    expect(swing(standing)).toBeGreaterThan(0.9 * swing(running));
    expect(turns(standing)).toBe(turns(running));
  });
});
