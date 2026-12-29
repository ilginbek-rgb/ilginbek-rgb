/**
 * Travel: route planning between surfaces and the time-based execution of each leg
 * (sidestep, walk, hop, pole climb, flight with its phases). Everything is written against
 * elapsed time: `advanceTravel` moves the bird for `h` seconds inside the current leg phase and
 * `travelPhaseEnd` switches to the next phase or leg, so any step size gives the same path.
 *
 * Screen speeds are aesthetic; energy accounting uses time per activity level, not distance.
 */
import { chooseTurn, headingGoal, turnLeft } from './bodyYaw';
import { P } from '../params';
import { followS, shedLag, standOn } from './footing';
import type { Rng } from '../rng';
import type { Gait } from '../neuro/gait';
import type { HopView } from '../types';
import type { Leg, LegKind, Target, Travel } from './types';
import { SURFACE } from './types';
import type { FlightWay } from './body';
import { flightX, flightY, RISE_PART } from './body';
import { hopAt } from './hop';
import type { HopMotion } from './hop';
import { IN_HOLLOW } from './world';
import type { World } from './world';

const WALK_MPS = P('move.walkMps');
const SIDESTEP_MPS = P('move.sidestepMps');
const CLIMB_MPS = P('move.climbMps');
const FLIGHT_MPS = P('move.flightMps');
const ARRIVE_EPS = P('move.arriveEpsLen');
const TURN_LEN = P('move.turnLen');
const PREFLIGHT_MIN_S = P('flight.preflightMinS');
const PREFLIGHT_MAX_S = P('flight.preflightMaxS');
const TAKEOFF_S = P('flight.takeoffS');
const HOP_CROUCH_S = P('hop.crouchS');
const FLARE_S = P('flight.flareS');
const FEATHER_YIELD = P('world.featherYield');
const TOUCHDOWN_S = P('flight.touchdownS');
const WRAP_S = P('flight.wrapS');
const ARC_FRAC = P('flight.arcFrac');
const ARC_MIN_M = P('flight.arcMinM');
const ARC_MAX_M = P('flight.arcMaxM');
const PUSH_S = P('flight.legPushS');
const PUSH_MPS = P('flight.legPushMps');
const THRUST_MPS2 = P('flight.wingThrustMps2');
const FLARE_DECEL_MPS2 = P('flight.flareDecelMps2');
/** Points along the way of a flight from which its length is measured. */
const WAY_SAMPLES = 128;
const RUNOUT_LEN = P('flight.groundRunoutLen');
const RUNOUT_S = P('flight.runoutS');
const TOP_MARGIN = P('flight.topMarginLen');
const BRAKE_S = P('flight.brakeS');
const STRETCH_LOOKS = P('flight.stretchLooks');
/**
 * The largest acceleration the wings give the body, in any direction: the brake before something in the
 * way together with the flare (outside.test's step bound, §158). On a bent way the turn takes its share of
 * it (v²·κ), and the speed along the way only what is left (§198). The legs push off with up to their own.
 */
const WING_MAX_MPS2 = FLIGHT_MPS / BRAKE_S + FLARE_DECEL_MPS2;
/** The brake before something in the way (m/s²): the rate at which a part of the body's velocity its new way does not take dies away, and the rate at which a sinking body's velocity comes to the sinking one (§198). */
const BRAKE_MPS2 = FLIGHT_MPS / BRAKE_S;
/** What the flights of this process have met that the forces could not do (§198; a count for the measurements, not part of the state): a flight begun in the air too fast for its way even at the brake's rate, and those that needed more than the flare. */
export const flightCounts = { noStop: 0, short: 0 };
/** Points along the way of a flight at which its speed is worked out from its bends (§198): fine enough for the tightest bend a way has. */
const SPEED_SAMPLES = P('flight.speedSamples');
const RISE_MPS = P('flight.riseMps');
const FLIGHT_BRAKE_DT_S = P('flight.brakeSampleS');
/** A bird that has stopped before something flies on once this share of the braking time of its way is open again. */
const RESUME_LOOK = 0.12;
const HOVER_POWER = P('flight.hoverPowerRatio');
const ANAEROBIC_HOVER_S = P('flight.anaerobicHoverS');
const SINK_MPS = P('flight.sinkMps');
/** A rest of a flight phase shorter than this is flown in one step, braking or not, s. */
const PHASE_REST_S = 1e-3;
const POLE_SIDE = P('world.poleSideLen');
const BEAR_AT = P('feet.bearAt');

const EPS = 1e-9;
/** Shortest duration of a leg phase, s (keeps degenerate legs from looping in zero time). */
const MIN_PHASE_S = 0.05;

/** The breast muscle's anaerobic store, 0..1 (full = 1): what the wings pay beyond full-speed power. */
export interface FlightMuscle {
  flightStore: number;
}

/**
 * The body is held up by what it touches, not by its wings (§157 (i)): coming down, held where it is
 * (its way down closed), and inside nothing solid. Such a bird is not flying: its anaerobic store
 * fills (bio/sleep.ts); where it is, it is still in the air (mode `flying`).
 */
export function heldByContact(world: World, tr: Travel | null): boolean {
  if (tr === null || tr.sinking !== true || !((tr.heldS ?? 0) > 0)) return false;
  const bird = world.state.bird;
  return world.pushOf({ x: bird.x, y: bird.y, mode: 'flying', on: null }, bird.facing) === null;
}

/**
 * The place circuit's race on the way came out for a place (§158): the flight goes there from where
 * the body is in the air. It makes no target or direction of its own: `to` is a place in the race's
 * winning field (brain.ts onTheWay), flown to as any flight (`planFlight`; `startLeg` from the air).
 */
export function retarget(world: World, to: Target, hooks: TravelHooks, from: Travel | null = null): Travel | null {
  return beginTravel(world, planFlight(to), to.facing ?? 0, hooks, false, from);
}

/**
 * The power of the wings against what they use at full speed: 1 at full speed, `flight.hoverPowerRatio`
 * at rest in the air, between them with (1 - pace)^2 (the low-speed arm of the power curve). A travel
 * that is no flight, or a flight at full speed, is 1; so is a bird coming down: its store spent, the
 * wings give what they keep up and that does not carry the body (`startSinking`).
 */
export function flightPower(tr: Travel | null): number {
  if (tr === null || tr.sinking === true || currentLeg(tr).kind !== 'fly') return 1;
  const pace = tr.pace ?? 1;
  if (pace >= 1) return 1;
  const low = 1 - pace;
  return 1 + (HOVER_POWER - 1) * low * low;
}

export interface TravelHooks {
  rng: Rng;
  /** A leg of this kind starts now. */
  onLeg(kind: LegKind): void;
  onLanded(surfaceId: string): void;
}

/** The way of the flight in progress. */
function wayOf(tr: Travel): FlightWay {
  const rise = tr.riseY === undefined ? {} : { riseY: tr.riseY };
  if (tr.levelFrom === undefined || tr.levelTo === undefined) return { arc: tr.arcDip, ...rise };
  if (tr.levelY === undefined) return { arc: tr.arcDip, a: tr.levelFrom, b: tr.levelTo, ...rise };
  return { arc: tr.arcDip, a: tr.levelFrom, b: tr.levelTo, levelY: tr.levelY, ...rise };
}

function leg(kind: LegKind, sb: string, ub: number): Leg {
  return { kind, sb, ub };
}

/**
 * Which of the ways the body can go the bird takes: its brain's choice (neuro/gait.ts). `can` is the
 * body's part (a hop the legs can take, a way on foot that exists; the air is always there), `afootM`
 * how long the way on foot is, in metres (Infinity: none). null: it does not set out.
 */
export type GaitChooser = (can: Readonly<Record<Gait, boolean>>, afootM: number) => Gait | null;

/** Spot on the main perch right beside the pole, on the side of room x `towardX`. */
function poleSideU(world: World, towardX: number): number {
  const side = towardX < world.geo.standX ? -1 : 1;
  return world.uAt(SURFACE.perch, world.geo.standX + side * POLE_SIDE * world.geo.scale);
}

/**
 * Route from the bird's place to a target; null when the bird does not set out (its gait cells came
 * out for no way). Where the body can go more than one way, `gait` says which: along the ground on
 * foot, by a hop where the legs can do it, or by air; between the ground and the main perch by air,
 * by one hop where the legs can do it, or, where the perch stands on a pole, by the pole (walk,
 * climb, hop, sidestep). Until 24 Dec 2026 these were drawn with the seeded stream (route.climbProb,
 * route.descendClimbProb, route.groundFlyM, route.groundFlyProb, route.groundHopProb). Where the body
 * leaves one way only nothing is asked: along a branch it sidles, on the pole it climbs, everything
 * else is one flight.
 */
export function planRoute(world: World, to: Target, gait: GaitChooser): Leg[] | null {
  const bird = world.state.bird;
  const from = bird.surfaceId;
  const legs: Leg[] = [];
  const direct = leg('fly', to.surfaceId, to.u);
  if (from === null) return [direct];
  const hole = routeThroughHole(world, from, to, gait);
  if (hole !== undefined) return hole;
  const dest = world.point(to.surfaceId, to.u);
  const dist = Math.hypot(dest.x - bird.x, dest.y - bird.y);
  const eps = ARRIVE_EPS * world.lengthDip;

  if (from === to.surfaceId) {
    if (dist < eps) return legs;
    if (from === SURFACE.pole) return [leg('climb', from, to.u)];
    if (from !== SURFACE.ground) return [leg('sidestep', from, to.u)];
    const way = gait({ step: true, hop: world.legsReach(to), wing: true }, dist / world.dipPerM);
    if (way === null) return null;
    return [way === 'wing' ? direct : leg(way === 'hop' ? 'hop' : 'walk', from, to.u)];
  }

  const poleBaseU = world.uAt(SURFACE.ground, world.geo.standX);
  if (from === SURFACE.pole) {
    if (to.surfaceId === SURFACE.ground) {
      if (bird.u < 1 - EPS) legs.push(leg('climb', SURFACE.pole, 1));
      legs.push(leg('walk', SURFACE.ground, to.u));
      return legs;
    }
    if (bird.u > EPS) legs.push(leg('climb', SURFACE.pole, 0));
    legs.push(leg('hop', SURFACE.perch, poleSideU(world, dest.x)));
    legs.push(to.surfaceId === SURFACE.perch ? leg('sidestep', SURFACE.perch, to.u) : direct);
    return legs;
  }
  // Between the ground and the main perch: by the pole where there is one (the way on foot), by one
  // hop where the legs can take the gap (up with their push, down with their landing; hop.ts), by air.
  const poleSurface = world.surface(SURFACE.pole);
  const up = from === SURFACE.ground && to.surfaceId === SURFACE.perch;
  const down = from === SURFACE.perch && to.surfaceId === SURFACE.ground;
  const afoot = poleSurface !== undefined && (up || down);
  const hop = (from === SURFACE.perch || from === SURFACE.ground) && (to.surfaceId === SURFACE.perch || to.surfaceId === SURFACE.ground) && world.legsReach(to);
  if (!afoot && !hop) return [direct];
  // The way on foot: to the pole, along it, and on to the place.
  const afootDip = afoot && poleSurface ? Math.abs(bird.x - world.geo.standX) + Math.hypot(poleSurface.x1 - poleSurface.x0, poleSurface.y1 - poleSurface.y0) + Math.abs(dest.x - world.geo.standX) : Infinity;
  const way = gait({ step: afoot, hop, wing: true }, afootDip / world.dipPerM);
  if (way === null) return null;
  if (way === 'wing') return [direct];
  if (way === 'hop') return [leg('hop', to.surfaceId, to.u)];
  if (up) {
    if (Math.abs(bird.x - world.geo.standX) > eps) legs.push(leg('walk', SURFACE.ground, poleBaseU));
    legs.push(leg('climb', SURFACE.pole, 0));
    legs.push(leg('hop', SURFACE.perch, poleSideU(world, dest.x)));
    legs.push(leg('sidestep', SURFACE.perch, to.u));
    return legs;
  }
  legs.push(leg('sidestep', SURFACE.perch, poleSideU(world, bird.x)));
  legs.push(leg('hop', SURFACE.pole, 0));
  legs.push(leg('climb', SURFACE.pole, 1));
  legs.push(leg('walk', SURFACE.ground, to.u));
  return legs;
}

/**
 * The way into and out of the nest hollow, or about inside it; null when neither end is inside
 * it. There is no flying inside a hollow and no way through its front wall: a bird gets in by the
 * rim of the hole, and from there up onto a branch across the cavity (a hop) or down the inner
 * face of the front wall to the floor (a climb); out the same way back onto the rim, and from
 * there on as from any branch. Inside it walks on the floor, climbs the wall, and hops between the
 * floor and the branch. The pieces meet where they touch (the wall's top is on the rim, its foot
 * on the floor), so each move onto the next one is a step, not a jump. Empty (it stays) when the
 * hollow is not all there. undefined when neither end is inside it; null when the way to the rim is
 * one the bird does not set out on (`planRoute`).
 */
function routeThroughHole(world: World, from: string, to: Target, gait: GaitChooser): Leg[] | null | undefined {
  const fromIn = world.hollowSurface(from);
  const toIn = world.hollowSurface(to.surfaceId);
  if (!fromIn && !toIn) return undefined;
  const surfaces = world.geo.surfaces;
  const rim = surfaces.find((s) => s.hollow === 'entrance');
  const wall = surfaces.find((s) => s.hollow === 'wall');
  const floor = surfaces.find((s) => s.hollow === 'floor');
  const bough = surfaces.find((s) => s.hollow === 'bough');
  if (!rim || !wall || !floor) return [];
  const rimU = world.uAt(rim.id, wall.x0);
  const footU = world.uAt(floor.id, wall.x1);
  const bird = world.state.bird;
  const onBough = bough !== undefined && to.surfaceId === bough.id;
  const dest = world.point(to.surfaceId, to.u);
  // The end inside, from the floor: along it; up the wall from its foot; onto the branch from right under the place.
  const fromFloor = (): Leg[] => {
    if (to.surfaceId === floor.id) return [leg('walk', floor.id, to.u)];
    if (to.surfaceId === wall.id) return [leg('walk', floor.id, footU), leg('climb', wall.id, to.u)];
    return [leg('walk', floor.id, world.uAt(floor.id, dest.x)), leg('hop', to.surfaceId, to.u)];
  };
  if (fromIn) {
    if (from === to.surfaceId) return [leg(to.surfaceId === wall.id ? 'climb' : to.surfaceId === floor.id ? 'walk' : 'sidestep', from, to.u)];
    if (bough && from === bough.id) {
      // Off the branch: down onto the floor right under it, or out onto the rim in front of it.
      if (toIn) return [leg('hop', floor.id, world.uAt(floor.id, bird.x)), ...fromFloor()];
      const out = leg('hop', rim.id, world.uAt(rim.id, bird.x));
      return [out, to.surfaceId === rim.id ? leg('sidestep', rim.id, to.u) : leg('fly', to.surfaceId, to.u)];
    }
    const legs: Leg[] = [];
    if (from === wall.id) {
      if (toIn) return [leg('climb', wall.id, 1), ...fromFloor()];
    } else if (toIn) {
      return fromFloor();
    } else {
      legs.push(leg('walk', floor.id, footU));
    }
    // Out: up the wall, onto the rim, and on from there.
    legs.push(leg('climb', wall.id, 0), leg('sidestep', rim.id, rimU));
    legs.push(to.surfaceId === rim.id ? leg('sidestep', rim.id, to.u) : leg('fly', to.surfaceId, to.u));
    return legs;
  }
  // From the room: onto the rim (as onto any branch), then in: up onto the branch from the rim in
  // front of the place, or down the wall.
  const at = onBough ? world.uAt(rim.id, dest.x) : rimU;
  const legs = from === rim.id ? [leg('sidestep', rim.id, at)] : planRoute(world, { surfaceId: rim.id, u: at }, gait);
  if (legs === null) return null;
  if (onBough) return [...legs, leg('hop', to.surfaceId, to.u)];
  if (to.surfaceId === wall.id) return [...legs, leg('climb', wall.id, to.u)];
  return [...legs, leg('climb', wall.id, 1), ...fromFloor()];
}

/** A single flight to the target, whatever the surfaces (escape). */
export function planFlight(to: Target): Leg[] {
  return [leg('fly', to.surfaceId, to.u)];
}

/**
 * Turns the bird the way it goes, when it can: its tail sweeps round through the room behind
 * it, and where another body stands there it does not turn (yet). It goes on as it faces,
 * sidling, and turns as soon as the room is free (`advanceTravel`).
 */
function face(world: World, dx: number): void {
  if (Math.abs(dx) <= EPS) return;
  const to = dx > 0 ? 1 : -1;
  if (world.canTurn(to)) chooseTurn(world.state.bird, to);
}

/** The way the bird wants to face on the current leg (0: it keeps the way it faces). */
function legFacing(world: World, tr: Travel): -1 | 0 | 1 {
  const cur = currentLeg(tr);
  if (cur.kind === 'climb') return 0;
  const dx = tr.x1 - tr.x0;
  if (Math.abs(dx) <= EPS) return 0;
  if (cur.kind === 'sidestep' && Math.hypot(dx, tr.y1 - tr.y0) <= TURN_LEN * world.lengthDip) return 0;
  return dx > 0 ? 1 : -1;
}

/**
 * A hop from where the bird stands. The legs push the body the way it faces, so the body comes round to the side
 * the hop goes to first (22 December 2026: it hopped to the right while it still looked left): the turn is the
 * body's own, as long as it takes, and the push begins when it is round (`turnLeft`). Straight up or down there is
 * nothing to turn to.
 */
function beginHop(world: World, tr: Travel): void {
  const bird = world.state.bird;
  tr.t = 0;
  tr.x0 = bird.x;
  tr.y0 = bird.y;
  const dx = tr.x1 - tr.x0;
  face(world, dx);
  const left = Math.abs(dx) > EPS ? turnLeft(bird, world.radiusLenOf(bird.surfaceId)) : 0;
  if (left > 0 || cannotFace(world, tr)) {
    tr.phase = 'turn';
    tr.dur = Math.max(MIN_PHASE_S, left);
    return;
  }
  tr.phase = 'move';
  if (tr.heldS !== undefined) tr.heldS = 0;
  tr.dur = hopMotionOf(world, tr).totalS;
}

/** The turn a hop waits for; the turn at the end of a way has nowhere left to go. */
const turnsToHop = (tr: Travel): boolean => tr.phase === 'turn' && currentLeg(tr).kind === 'hop' && (tr.x0 !== tr.x1 || tr.y0 !== tr.y1);

/** The bird has no room here to turn to the side its way goes to. */
function cannotFace(world: World, tr: Travel): boolean {
  const want = legFacing(world, tr);
  const bird = world.state.bird;
  return want !== 0 && want !== (bird.turnTo ?? bird.facing);
}

/**
 * The way the body is turned as the bird comes to stand at the end of a leg: the way it goes, where it turns
 * to it; otherwise as it faces. On the wing it is turned a little less from profile than on a perch.
 */
function headingThere(world: World, kind: LegKind, dx: number): number {
  const bird = world.state.bird;
  const turns = kind === 'sidestep' ? Math.abs(dx) > TURN_LEN * world.lengthDip : Math.abs(dx) > EPS;
  const to = turns ? (dx > 0 ? 1 : -1) : (bird.turnTo ?? bird.facing);
  return headingGoal(kind === 'fly' ? 'flying' : 'perched', to, false);
}

/** The leg on foot ends where the bird stands. */
function endHere(world: World, tr: Travel): void {
  const bird = world.state.bird;
  tr.legs = tr.legs.map((l, i) => (i === tr.index ? { ...l, ub: bird.u } : l));
  tr.x1 = bird.x;
  tr.y1 = bird.y;
  tr.t = tr.dur;
  if (tr.heldS !== undefined) tr.heldS = 0;
}

/**
 * The world has pushed the feet of a bird on its way along what it stands on (`World.advanceBody`, §278): the
 * leg goes on from where they are, as fast as it went.
 */
export function shoved(world: World, tr: Travel): void {
  const bird = world.state.bird;
  const kind = currentLeg(tr).kind;
  if (tr.phase === 'move' && (kind === 'sidestep' || kind === 'walk')) {
    // Pushed back against its way, or past its end: the steel is where it was going.
    if ((tr.x1 - bird.x) * (tr.x1 - tr.x0) <= 0 || (bird.x - tr.x0) * (tr.x1 - tr.x0) < 0) return endHere(world, tr);
    const speed = Math.hypot(tr.x1 - tr.x0, tr.y1 - tr.y0) / tr.dur;
    if (speed > 0) tr.dur = Math.max(MIN_PHASE_S, Math.hypot(tr.x1 - bird.x, tr.y1 - bird.y) / speed);
    tr.t = 0;
  } else if (tr.phase !== 'turn') return;
  if (tr.phase === 'turn' && !turnsToHop(tr)) {
    tr.x1 = bird.x;
    tr.y1 = bird.y;
  }
  tr.x0 = bird.x;
  tr.y0 = bird.y;
}

/**
 * What the bird stands on lies elsewhere now: its feet go with it (world/footing.ts), and the way it is on from
 * there goes on, to the same place. False: the legs do not reach where the wood went.
 */
export function carryFeet(world: World, tr: Travel | null, hooks: TravelHooks): boolean {
  const bird = world.state.bird;
  const id = bird.surfaceId;
  if (id === null || bird.mode === 'flying') return true;
  const cur = tr ? currentLeg(tr) : null;
  // In a hop that has begun to push, the feet are leaving.
  if (tr && cur?.kind === 'hop' && tr.phase === 'move' && tr.t >= HOP_CROUCH_S) return true;
  const p = world.point(id, bird.u);
  if (Math.hypot(p.x - bird.x, p.y - bird.y) < 1e-6) return true;
  if (!standOn(world, id, bird.u)) return false;
  if (!tr || !cur) return true;
  const end = world.point(cur.sb, cur.ub);
  if (tr.phase === 'turn' || cur.kind === 'hop') {
    const to = turnsToHop(tr) || tr.phase === 'move' ? end : bird;
    tr.x0 = bird.x;
    tr.y0 = bird.y;
    tr.x1 = to.x;
    tr.y1 = to.y;
  } else if (cur.kind === 'fly') {
    // Crouched for the take-off: its way is laid from where it is now (one flight still, not two), and the legs
    // push when the body is over the feet again.
    if (tr.phase === 'preflight') {
      const { t, dur } = tr;
      startLeg(world, tr, { ...hooks, onLeg: () => undefined });
      tr.dur = dur;
      tr.t = Math.min(t, Math.max(0, dur - followS(world)));
    }
  } else {
    const speed = Math.hypot(tr.x1 - tr.x0, tr.y1 - tr.y0) / tr.dur;
    tr.x0 = bird.x;
    tr.y0 = bird.y;
    tr.x1 = end.x;
    tr.y1 = end.y;
    if (speed > 0) tr.dur = Math.max(MIN_PHASE_S, Math.hypot(end.x - bird.x, end.y - bird.y) / speed);
    tr.t = 0;
  }
  return true;
}

/** The place it was to stand on has gone from under its feet as they came down, farther than the legs reach: it comes down from where it is. */
function missed(world: World, tr: Travel, hooks: TravelHooks): false {
  const bird = world.state.bird;
  shedLag(bird);
  if (bird.mode !== 'flying') {
    bird.mode = 'flying';
    bird.surfaceId = null;
    bird.y -= world.centreHeight;
  }
  const down = beginSinking(world, hooks);
  for (const k of Object.keys(tr) as (keyof Travel)[]) delete tr[k];
  Object.assign(tr, down);
  return false;
}

/** How far the world may push the feet of a turning bird in `h` seconds, DIP: from rest, and to rest again, at the brake's rate. A bird crouched for its take-off holds fast. */
export function shoveRoom(world: World, tr: Travel | null, h: number): number {
  if (tr && currentLeg(tr).kind === 'fly' && tr.phase === 'preflight') return 0;
  return BRAKE_MPS2 * h * h * world.dipPerM;
}

function startLeg(world: World, tr: Travel, hooks: TravelHooks): void {
  let cur = tr.legs[tr.index] as Leg;
  const bird = world.state.bird;
  const L = world.lengthDip;
  const dpm = world.dipPerM;
  if (cur.kind !== 'fly' && cur.kind !== 'hop' && bird.surfaceId !== cur.sb) {
    // Coincident transfer between the pole base and the ground (or back): same point, new surface.
    world.placeBird(cur.sb, world.uAtPoint(cur.sb, bird.x, bird.y));
  }
  // Its hip may meet a bowl before its feet are where it goes: the way ends there (§278).
  const goes = world.point(cur.sb, cur.ub).x - bird.x;
  const stop = world.hipStop(cur.sb, cur.ub, headingThere(world, cur.kind, goes));
  let turnFirst = false;
  if (stop !== cur.ub) {
    // Turned the way the bird means to face there at the end, its hip is clear of the bowl: it turns, and
    // takes the last steps so (a flight comes down as near as the hip lets it, and those steps follow).
    const faces = tr.index === tr.legs.length - 1 && tr.endFacing !== 0 && world.hipStop(cur.sb, cur.ub, headingGoal('perched', tr.endFacing, false)) === cur.ub;
    if (faces && cur.kind === 'sidestep' && world.canTurn(tr.endFacing as 1 | -1)) turnFirst = true;
    else {
      const rest: Leg[] = faces && (cur.kind === 'fly' || cur.kind === 'hop') && world.modeOn(cur.sb) === 'perched' ? [leg('sidestep', cur.sb, cur.ub)] : [];
      cur = { ...cur, ub: stop };
      tr.legs = [...tr.legs.map((l, i) => (i === tr.index ? cur : l)), ...rest];
    }
  }
  const dest = world.point(cur.sb, cur.ub);
  const dx = dest.x - bird.x;
  const dist = Math.hypot(dx, dest.y - bird.y);
  tr.t = 0;
  tr.airS = 0;
  tr.landed = false;
  tr.cruiseS = 0;
  tr.arcDip = 0;
  tr.x0 = bird.x;
  tr.y0 = bird.y;
  tr.x1 = dest.x;
  tr.y1 = dest.y;
  tr.phase = 'move';
  switch (cur.kind) {
    case 'walk':
      tr.dur = dist / (WALK_MPS * dpm);
      face(world, dx);
      break;
    case 'sidestep':
      tr.dur = dist / (SIDESTEP_MPS * dpm);
      if (turnFirst) chooseTurn(bird, tr.endFacing as 1 | -1);
      else if (dist > TURN_LEN * L) face(world, dx);
      break;
    case 'climb':
      tr.dur = dist / (CLIMB_MPS * dpm);
      break;
  }
  // A step onto a surface that touches the one it stands on (the rim of the nest's hole above the
  // wall inside it) has no length: it still takes a moment, never no time at all.
  if (cur.kind === 'walk' || cur.kind === 'sidestep' || cur.kind === 'climb') tr.dur = Math.max(tr.dur, PHASE_REST_S);
  switch (cur.kind) {
    case 'hop':
      beginHop(world, tr);
      break;
    case 'fly': {
      const ch = world.centreHeight;
      // A bird already in the air (turned back from a blocked way) starts from where its body is.
      const airborne = bird.surfaceId === null;
      if (!airborne) tr.y0 -= ch;
      tr.y1 -= ch;
      const plan = (): void => {
        const d = Math.hypot(tr.x1 - tr.x0, tr.y1 - tr.y0);
        const arc = Math.min(ARC_MAX_M * dpm, Math.max(ARC_MIN_M * dpm, ARC_FRAC * d));
        const highest = Math.min(tr.y0, tr.y1) - TOP_MARGIN * L;
        tr.arcDip = Math.max(0, Math.min(arc, highest));
        // What is solid is flown over, not through: a branch, a bowl, another bird.
        delete tr.levelFrom;
        delete tr.levelTo;
        delete tr.levelY;
        delete tr.riseY;
        const over = world.clearFlight(tr.x0, tr.y0, tr.x1, tr.y1, tr.arcDip, Math.max(tr.arcDip, highest));
        if (over !== null) {
          tr.arcDip = over.arc;
          if (over.riseY !== undefined) tr.riseY = over.riseY;
          if (over.a !== undefined && over.b !== undefined && over.levelY !== undefined) {
            tr.levelFrom = over.a;
            tr.levelTo = over.b;
            tr.levelY = over.levelY;
          }
        }
      };
      delete tr.v0Mps;
      delete tr.wx;
      delete tr.wy;
      plan();
      // Set off in the air from the velocity it has (§17g 2a, 2c): its part along the way's start is the
      // speed it sets off with; the rest dies away at the brake's rate, and the way is laid from where that
      // rest carries the body to, so that it comes to the place the race chose.
      const u = airborne ? tr.uIn : undefined;
      if (u) {
        const px = tr.x0;
        const py = tr.y0;
        let ox = 0;
        let oy = 0;
        // The last rounds keep the shape of the way and only lay it from where it comes out: a way whose
        // shape changes with every shift of its start would never settle, and what is left would be lost.
        for (let it = 0; it < 12; it++) {
          const e = 1 / SPEED_SAMPLES;
          const tx = flightX(tr.x0, tr.x1, e, wayOf(tr)) - tr.x0;
          const ty = flightY(tr.y0, tr.y1, e, wayOf(tr)) - tr.y0;
          const tn = Math.hypot(tx, ty) || 1;
          let v0 = Math.max(0, (u.x * tx + u.y * ty) / tn);
          let wx = 0;
          let wy = 0;
          const share = (): void => {
            wx = u.x - (v0 * tx) / tn;
            wy = u.y - (v0 * ty) / tn;
            if (v0 > 0) tr.v0Mps = v0;
            else delete tr.v0Mps;
            if (Math.hypot(wx, wy) > 1e-9) {
              tr.wx = wx;
              tr.wy = wy;
            } else {
              delete tr.wx;
              delete tr.wy;
            }
          };
          share();
          // A way that bends at its very start is not flown onto faster than its bend can be taken: what is
          // over that is not lost at once (23 Dec 2026: up to 1.3 m/s in one step) but is of the part the
          // way does not take, and dies away with it.
          const noStop = flightCounts.noStop;
          for (let k = 0; k < 8; k++) {
            const start = wayTable(tr, dpm).bent?.v[0];
            if (start === undefined || start >= v0 - 1e-9) break;
            v0 = start;
            share();
            flightCounts.noStop = noStop;
          }
          const w = Math.hypot(wx, wy);
          const nx = w > 0 ? ((wx * w) / (2 * BRAKE_MPS2)) * dpm : 0;
          const ny = w > 0 ? ((wy * w) / (2 * BRAKE_MPS2)) * dpm : 0;
          if (Math.hypot(nx - ox, ny - oy) < 0.01) break;
          ox = nx;
          oy = ny;
          tr.x0 = px + ox;
          tr.y0 = py + oy;
          if (it < 6) plan();
        }
      }
      // How long the flight takes comes from the body's speed along its way (`flightMotion`): the
      // take-off phase lasts as long as the legs and the first beats of the wings take, the flare
      // as long as braking takes, the cruise the time between.
      if (airborne) tr.fromAir = true;
      else delete tr.fromAir;
      const motion = flightMotion(tr, dpm);
      const takeoff = Math.min(TAKEOFF_S, motion.brakeAtS);
      tr.cruiseS = Math.max(0, motion.brakeAtS - takeoff);
      tr.flareS = motion.totalS - motion.brakeAtS;
      tr.takeoffS = takeoff;
      face(world, dx);
      if (airborne) {
        tr.phase = 'takeoff';
        tr.dur = tr.takeoffS;
      } else {
        tr.phase = 'preflight';
        tr.dur = hooks.rng.uniform(PREFLIGHT_MIN_S, PREFLIGHT_MAX_S);
      }
      break;
    }
  }
  tr.dur = Math.max(MIN_PHASE_S, tr.dur);
  hooks.onLeg(cur.kind);
}

/** Starts a route; null when there is nothing to do (already there). */
export function beginTravel(world: World, legs: Leg[], endFacing: -1 | 0 | 1, hooks: TravelHooks, toBowl = false, from: Travel | null = null): Travel | null {
  const bird = world.state.bird;
  // The body's velocity on the travel this one takes over from (§198): a flight begun in the air sets off with it.
  const uIn = bird.surfaceId === null ? flightVelocity(world, from) : null;
  // A new way leaves the bowl it stood turned to.
  if (bird.toBowl) chooseTurn(bird, bird.turnTo ?? bird.facing, false);
  if (legs.length === 0) {
    if (endFacing === 0 || !world.canTurn(endFacing) || bird.surfaceId === null) return null;
    // Already there: the way is only the turn, and it takes the time the body takes.
    chooseTurn(bird, endFacing, toBowl);
    const left = turnLeft(bird, world.radiusLenOf(bird.surfaceId));
    if (left <= 0) return null;
    const tr: Travel = { legs: [leg('sidestep', bird.surfaceId, bird.u)], index: 0, endFacing, phase: 'turn', t: 0, dur: Math.max(MIN_PHASE_S, left), x0: bird.x, y0: bird.y, x1: bird.x, y1: bird.y, cruiseS: 0, arcDip: 0, airS: 0, landed: false };
    return tr;
  }
  const tr: Travel = {
    legs,
    index: 0,
    endFacing,
    ...(toBowl ? { toBowl: true } : {}),
    phase: 'move',
    t: 0,
    dur: 0,
    x0: 0,
    y0: 0,
    x1: 0,
    y1: 0,
    cruiseS: 0,
    arcDip: 0,
    airS: 0,
    landed: false,
  };
  if (uIn && Math.hypot(uIn.x, uIn.y) > 0) tr.uIn = uIn;
  startLeg(world, tr, hooks);
  delete tr.uIn;
  return tr;
}

export function currentLeg(tr: Travel): Leg {
  return tr.legs[tr.index] as Leg;
}

/** Seconds until the next boundary of the leg in progress (phase end or the landing wrap). */
export function legRemaining(tr: Travel): number {
  if (tr.phase === 'touchdown' && !tr.landed) return WRAP_S - tr.t;
  return tr.dur - tr.t;
}

/** ln(cosh(x)) without overflow. */
function lnCosh(x: number): number {
  const a = Math.abs(x);
  return a + Math.log1p(Math.exp(-2 * a)) - Math.LN2;
}

/**
 * The speed of the body along the way of a flight, from the forces on it (a 450 g bird; the
 * values are the registry's `flight.*`):
 * - the legs push off the perch for `flight.legPushS` at an even acceleration, up to
 *   `flight.legPushMps`;
 * - from there the wings drive it: their thrust, against a drag that grows with the square of
 *   the speed, gives `flight.wingThrustMps2` at rest and nothing at cruising speed
 *   (`move.flightMps`), so the speed comes up to the cruise and stays there;
 * - in the flare the wings, the spread tail and the body held upright brake it at an even
 *   `flight.flareDecelMps2`, so that it comes to rest on the place; braking starts where the
 *   rest of the way is the stretch it needs to stop in.
 * The speed never changes at once and its change has a bound: the time it takes the body is
 * the time of the flight, not a duration set for it. Before 16 Dec 2026 the share of the way
 * flown, not the way itself, ran at an even pace: where the way climbed steeply the body went
 * from rest to 23 DIP in the first 50 ms and slowed down again in the next, and it reached the
 * place at a quarter of its cruising speed and stopped dead there (motion film, seed 51).
 * A bird that sets off hanging in the air (it turned back from a blocked way) has nothing under
 * its feet to push off from: the wings alone bring it up from rest, or on from the speed it has
 * (§198, `flightVelocity`).
 * On a bent way (one that climbs over something solid and levels off) the bend pulls the body across
 * its way by v²·κ, and the speed along it is what the wings leave for that (`bentSpeed`, §198): before
 * 22 Dec 2026 the speed was this plain profile on every way, and where the climb levelled off the
 * velocity turned by 17 to 25 m/s² over 50 ms (seed 51, notes §17n).
 */
export interface FlightMotion {
  /** Length of the way, m. */
  lengthM: number;
  /** The flight sets off in the air: no push of the legs. */
  fromAir: boolean;
  /** Seconds after take-off at which braking starts. */
  brakeAtS: number;
  /** Speed when braking starts, m/s. */
  brakeSpeedMps: number;
  /** Seconds from take-off to rest on the place. */
  totalS: number;
}

const PUSH_ACC = PUSH_MPS / PUSH_S;
const PHI = Math.atanh(Math.min(PUSH_MPS / FLIGHT_MPS, 0.999));
const THRUST_K = THRUST_MPS2 / FLIGHT_MPS;

/**
 * Speed (m/s) and way covered (m) `a` s after take-off while the body is not braking; `fromAir`
 * when it sets off hanging in the air, with the wings alone.
 */
export function flightRun(a: number, fromAir = false): { v: number; m: number } {
  if (a <= 0) return { v: 0, m: 0 };
  if (fromAir) {
    const x = THRUST_K * a;
    return { v: FLIGHT_MPS * Math.tanh(x), m: (FLIGHT_MPS / THRUST_K) * lnCosh(x) };
  }
  if (a <= PUSH_S) return { v: PUSH_ACC * a, m: (PUSH_ACC * a * a) / 2 };
  const x = THRUST_K * (a - PUSH_S) + PHI;
  return { v: FLIGHT_MPS * Math.tanh(x), m: (PUSH_ACC * PUSH_S * PUSH_S) / 2 + (FLIGHT_MPS / THRUST_K) * (lnCosh(x) - lnCosh(PHI)) };
}

/** How the body moves along a way of `lengthM` metres (see `FlightMotion`). */
export function flightMotionFor(lengthM: number, fromAir = false): FlightMotion {
  const need = (a: number): number => {
    const r = flightRun(a, fromAir);
    return r.m + (r.v * r.v) / (2 * FLARE_DECEL_MPS2) - lengthM;
  };
  let hi = 0.25;
  while (need(hi) < 0 && hi < 1e4) hi *= 2;
  let lo = 0;
  for (let i = 0; i < 60; i++) {
    const mid = (lo + hi) / 2;
    if (need(mid) < 0) lo = mid;
    else hi = mid;
  }
  const brakeAtS = lengthM > 0 ? (lo + hi) / 2 : 0;
  const v = flightRun(brakeAtS, fromAir).v;
  return { lengthM, fromAir, brakeAtS, brakeSpeedMps: v, totalS: brakeAtS + v / FLARE_DECEL_MPS2 };
}

/** Way covered (m) `a` s after take-off. */
export function flightCovered(motion: FlightMotion, a: number): number {
  if (a <= motion.brakeAtS) return Math.min(motion.lengthM, flightRun(a, motion.fromAir).m);
  const b = Math.min(a, motion.totalS) - motion.brakeAtS;
  return Math.min(motion.lengthM, flightRun(motion.brakeAtS, motion.fromAir).m + motion.brakeSpeedMps * b - (FLARE_DECEL_MPS2 * b * b) / 2);
}

interface WayTable {
  key: string;
  /** Length of the way from its start to sample i, DIP. */
  run: Float64Array;
  motion: FlightMotion;
  /** Where the way's bends bound the speed (§198): time (s), way covered (m) and speed (m/s) at each of `SPEED_SAMPLES` + 1 points, even in the way's parameter. Absent: no bend bounds it, and the speed is `motion`'s. */
  bent?: { t: Float64Array; m: Float64Array; v: Float64Array };
}

/**
 * The speed along a way whose bends bound it (§198). A body on a bend of curvature κ at speed v is
 * pulled across the way by v²·κ; with what speeds it up or slows it down along the way, the two
 * together are at most the wings' largest (`WING_MAX_MPS2`; the legs' push where it is larger). So:
 * from the start forward, the speed grows as the forces allow (the push, then the wings' thrust against
 * the drag, as in `flightRun`) but only by what the bend leaves; from the end back, it is no more than the
 * flare (`flight.flareDecelMps2`) brings to rest at the place, nor more than a bend can be taken at while
 * braking so. Null when nothing bounds the speed: then it is the plain profile (`flightMotionFor`).
 * `rise`: up to this point the way is a straight rise (§18b), flown at `flight.riseMps` at most; there it
 * turns a corner, which no speed can be taken round: the body comes to rest on top of the rise and sets
 * off along the rest of its way.
 */
function bentSpeed(xs: Float64Array, ys: Float64Array, dpm: number, fromAir: boolean, v0 = 0, coastM = 0, rise = 0): { t: Float64Array; m: Float64Array; v: Float64Array } | null {
  const n = xs.length - 1;
  if (n < 2) return null;
  const dl = new Float64Array(n);
  for (let i = 0; i < n; i++) dl[i] = Math.hypot((xs[i + 1] as number) - (xs[i] as number), (ys[i + 1] as number) - (ys[i] as number)) / dpm;
  // Curvature (1/m) at each point from it and its neighbours: twice the triangle's area over the product of its sides.
  const k = new Float64Array(n + 1);
  for (let i = 1; i < n; i++) {
    const ax = (xs[i] as number) - (xs[i - 1] as number), ay = (ys[i] as number) - (ys[i - 1] as number);
    const bx = (xs[i + 1] as number) - (xs[i] as number), by = (ys[i + 1] as number) - (ys[i] as number);
    const c = Math.hypot((xs[i + 1] as number) - (xs[i - 1] as number), (ys[i + 1] as number) - (ys[i - 1] as number));
    const den = Math.hypot(ax, ay) * Math.hypot(bx, by) * c;
    k[i] = den > 0 ? (2 * Math.abs(ax * by - ay * bx)) / den * dpm : 0;
  }
  k[0] = k[1] as number;
  k[n] = k[n - 1] as number;
  // While the part of the velocity the way does not take is braked away, that much less is left of the
  // wings for a bend.
  const coasting = new Uint8Array(n + 1);
  for (let i = 0, run = 0; i <= n && run < coastM; i++) {
    coasting[i] = 1;
    run += i < n ? (dl[i] as number) : 0;
  }
  // From the end back: the speed from which braking at `decel` comes to rest at the place, and at which
  // a bend can be taken while braking so (v²·κ and the braking together within the wings' largest).
  const backFrom = (decel: number): { back: Float64Array; turn: number } => {
    const turn = Math.sqrt(WING_MAX_MPS2 * WING_MAX_MPS2 - decel * decel);
    const back = new Float64Array(n + 1);
    back[n] = 0;
    for (let i = n - 1; i >= 0; i--) {
      const across = coasting[i] === 1 ? Math.min(turn, WING_MAX_MPS2 - BRAKE_MPS2) : turn;
      const bend = (k[i] as number) > 0 ? Math.sqrt(across / (k[i] as number)) : Number.POSITIVE_INFINITY;
      const cap = rise === 0 || i > rise ? bend : i === rise ? 0 : Math.min(bend, Math.max(RISE_MPS, v0));
      back[i] = Math.min(cap, Math.sqrt((back[i + 1] as number) ** 2 + 2 * decel * (dl[i] as number)));
    }
    return { back, turn };
  };
  let { back, turn } = backFrom(FLARE_DECEL_MPS2);
  // A body that comes onto this way faster than the flare can stop it in brakes harder, at most as before
  // something in the way (§17g 2b); faster still, it cannot (counted: `flightCounts.noStop`), and sets off
  // at the most it can stop from.
  let start = v0;
  if (start > (back[0] as number) + 1e-9) {
    flightCounts.short += 1;
    ({ back, turn } = backFrom(BRAKE_MPS2));
    if (start > (back[0] as number) + 1e-9) {
      flightCounts.noStop += 1;
      start = back[0] as number;
    }
  }
  // Forward, as the forces allow; bound means a bend took part of them, or a bend's speed held it back.
  // While the part of the velocity the way does not take dies away (`coastM`, the way flown meanwhile), the
  // wings drive the body no faster along it: that part takes the brake's rate (`sideS`).
  const v = new Float64Array(n + 1);
  let bound = start > 0 || rise > 0;
  v[0] = start;
  let gone = 0;
  for (let i = 0; i < n; i++) {
    const vi = v[i] as number;
    const push = !fromAir && v0 === 0 && vi < PUSH_MPS;
    const coast = gone < coastM;
    gone += dl[i] as number;
    const free = coast ? 0 : push ? PUSH_ACC : THRUST_MPS2 * Math.max(0, 1 - (vi * vi) / (FLIGHT_MPS * FLIGHT_MPS));
    const most = push ? Math.max(WING_MAX_MPS2, PUSH_ACC) : WING_MAX_MPS2;
    const across = vi * vi * (k[i] as number);
    const along = Math.min(free, Math.sqrt(Math.max(0, most * most - across * across)));
    if (along < free - 1e-12) bound = true;
    const up = Math.sqrt(vi * vi + 2 * along * (dl[i] as number));
    const cap = (k[i + 1] as number) > 0 ? Math.sqrt(turn / (k[i + 1] as number)) : Number.POSITIVE_INFINITY;
    if (cap < up && (back[i + 1] as number) >= cap - 1e-12) bound = true;
    v[i + 1] = Math.min(up, back[i + 1] as number);
  }
  if (!bound) return null;
  const t = new Float64Array(n + 1);
  const m = new Float64Array(n + 1);
  for (let i = 0; i < n; i++) {
    const sum = (v[i] as number) + (v[i + 1] as number);
    t[i + 1] = (t[i] as number) + (sum > 0 ? (2 * (dl[i] as number)) / sum : 0);
    m[i + 1] = (m[i] as number) + (dl[i] as number);
  }
  return { t, m, v };
}

/**
 * Seconds the part of the velocity a flight begun in the air does not take along its way takes to die away
 * at the brake's rate (§198). Until then the wings drive the body no faster along its way, so that the two
 * together are within what the wings give whatever way the body turns (a body turning back brakes first).
 */
function sideS(tr: Travel): number {
  return Math.hypot(tr.wx ?? 0, tr.wy ?? 0) / BRAKE_MPS2;
}

/** A flight begun in the air at rest along its new way stays at rest along it while its side part dies away: that time, s. */
function restLagS(tr: Travel): number {
  return (tr.v0Mps ?? 0) > 0 ? 0 : sideS(tr);
}

/**
 * The motion of a way whose bends bound its speed (`bentSpeed`): braking starts where the speed falls for
 * the last time, to rest at the place. A bend close before the place holds the body nearly still there, and
 * it gains a little speed again for the rest of the way: the fall before that bend is the landing's braking
 * too when it lasts into the last `flight.flareS` before the place (§18a: a landing beside a bowl had its
 * whole braking in the cruise and a flare of 0.1 s, and the drawn body had not reared up when the feet touched).
 */
function bentMotion(b: { t: Float64Array; m: Float64Array; v: Float64Array }, fromAir: boolean, rise = 0): FlightMotion {
  const n = b.v.length - 1;
  let i = n;
  const from = (b.t[n] as number) - FLARE_S;
  for (;;) {
    while (i > 0 && (b.v[i - 1] as number) >= (b.v[i] as number)) i--;
    // The speed grew up to here: back to where it began to grow, the end of the fall before.
    let low = i;
    while (low > 0 && (b.v[low - 1] as number) < (b.v[low] as number)) low--;
    // (The rest on top of a rise is no landing.)
    if (low <= rise || (b.t[low] as number) <= from) break;
    i = low;
  }
  return { lengthM: b.m[n] as number, fromAir, brakeAtS: b.t[i] as number, brakeSpeedMps: b.v[i] as number, totalS: b.t[n] as number };
}
const wayTables = new WeakMap<Travel, WayTable>();

/** The length table and the motion of the flight in progress (kept while the way is the same). */
function wayTable(tr: Travel, dpm: number): WayTable {
  const key = `${tr.x0},${tr.y0},${tr.x1},${tr.y1},${tr.arcDip},${tr.levelFrom},${tr.levelTo},${tr.levelY},${tr.riseY},${dpm},${tr.fromAir === true},${tr.v0Mps ?? 0},${tr.wx ?? 0},${tr.wy ?? 0}`;
  const old = wayTables.get(tr);
  if (old && old.key === key) return old;
  const way = wayOf(tr);
  const run = new Float64Array(WAY_SAMPLES + 1);
  let px = tr.x0;
  let py = flightY(tr.y0, tr.y1, 0, way);
  for (let i = 1; i <= WAY_SAMPLES; i++) {
    const s = i / WAY_SAMPLES;
    const x = flightX(tr.x0, tr.x1, s, way);
    const y = flightY(tr.y0, tr.y1, s, way);
    run[i] = (run[i - 1] as number) + Math.hypot(x - px, y - py);
    px = x;
    py = y;
  }
  // The speed along it, from its bends (§198), on a finer net of the same way.
  const xs = new Float64Array(SPEED_SAMPLES + 1);
  const ys = new Float64Array(SPEED_SAMPLES + 1);
  for (let i = 0; i <= SPEED_SAMPLES; i++) {
    const s = i / SPEED_SAMPLES;
    xs[i] = flightX(tr.x0, tr.x1, s, way);
    ys[i] = flightY(tr.y0, tr.y1, s, way);
  }
  const rise = way.riseY === undefined ? 0 : Math.round(RISE_PART * SPEED_SAMPLES);
  const bent = bentSpeed(xs, ys, dpm, tr.fromAir === true, tr.v0Mps ?? 0, (tr.v0Mps ?? 0) * sideS(tr), rise);
  const table: WayTable = bent
    ? { key, run, motion: bentMotion(bent, tr.fromAir === true, rise), bent }
    : { key, run, motion: flightMotionFor((run[WAY_SAMPLES] as number) / dpm, tr.fromAir === true) };
  wayTables.set(tr, table);
  return table;
}

function flightMotion(tr: Travel, dpm: number): FlightMotion {
  const m = wayTable(tr, dpm).motion;
  const lag = restLagS(tr);
  return lag > 0 ? { ...m, brakeAtS: m.brakeAtS + lag, totalS: m.totalS + lag } : m;
}

/** Share of the way (its parameter) at which the body is `a` seconds after take-off. */
function flightShare(tr: Travel, dpm: number, at: number): number {
  const table = wayTable(tr, dpm);
  const a = at - restLagS(tr);
  const bent = table.bent;
  if (bent) {
    // Time to the way's parameter on the net of `bentSpeed`: within each piece the speed changes evenly.
    const n = bent.t.length - 1;
    if (!(a > 0)) return 0;
    if (a >= (bent.t[n] as number)) return 1;
    let lo = 0;
    let hi = n;
    while (hi - lo > 1) {
      const mid = (lo + hi) >> 1;
      if ((bent.t[mid] as number) <= a) lo = mid;
      else hi = mid;
    }
    const dt = (bent.t[hi] as number) - (bent.t[lo] as number);
    const tau = a - (bent.t[lo] as number);
    const v0 = bent.v[lo] as number;
    const c = dt > 0 ? ((bent.v[hi] as number) - v0) / dt : 0;
    const dm = (bent.m[hi] as number) - (bent.m[lo] as number);
    const along = v0 * tau + (c * tau * tau) / 2;
    return (lo + (dm > 0 ? Math.min(1, along / dm) : 0)) / n;
  }
  const total = table.run[WAY_SAMPLES] as number;
  if (!(total > 0)) return a > 0 ? 1 : 0;
  const along = flightCovered(table.motion, a) * dpm;
  if (along >= total) return 1;
  if (along <= 0) return 0;
  let lo = 0;
  let hi = WAY_SAMPLES;
  while (hi - lo > 1) {
    const mid = (lo + hi) >> 1;
    if ((table.run[mid] as number) <= along) lo = mid;
    else hi = mid;
  }
  const r0 = table.run[lo] as number;
  const r1 = table.run[hi] as number;
  return (lo + (r1 > r0 ? (along - r0) / (r1 - r0) : 0)) / WAY_SAMPLES;
}

/** The motion of the hop in progress: it follows from its two ends alone (hop.ts). */
function hopMotionOf(world: World, tr: Travel): HopMotion {
  return world.hopOf(tr.x0, tr.y0, tr.x1, tr.y1, world.state.bird.surfaceId, currentLeg(tr).sb);
}

/** The hop in progress for the drawing: its two ends and the time (hop.ts gives the hips and the feet at any moment); null in no hop. */
export function hopView(world: World, tr: Travel | null): HopView | null {
  if (tr === null || tr.phase !== 'move' || tr.legs[tr.index]?.kind !== 'hop') return null;
  const m = hopMotionOf(world, tr);
  return { x0: tr.x0, y0: tr.y0, x1: tr.x1, y1: tr.y1, along: m.along, rise: m.rise, lengthM: world.lengthDip / world.dipPerM, ground0: world.state.bird.mode === 'ground', ground1: world.modeOn(currentLeg(tr).sb) === 'ground', t: Math.min(tr.t, m.totalS), dur: m.totalS };
}

/** The place of the bird `t` seconds into its hop. */
function hopPlace(world: World, tr: Travel, t: number): { x: number; y: number } {
  const at = hopAt(hopMotionOf(world, tr), t);
  return { x: tr.x0 + Math.sign(tr.x1 - tr.x0) * at.x * world.dipPerM, y: tr.y0 - at.y * world.dipPerM };
}

/**
 * Where the body would be after `h` more seconds of the leg, or null in a phase that does not
 * move it. Mirrors `advanceTravel`.
 */
function placeAfter(world: World, tr: Travel, h: number): { x: number; y: number } | null {
  const cur = currentLeg(tr);
  const k = Math.min(1, (tr.t + h) / tr.dur);
  if (cur.kind === 'fly') {
    if (tr.phase === 'takeoff' || tr.phase === 'cruise' || tr.phase === 'flare') {
      return flightPlace(world, tr, tr.airS + h);
    }
    return tr.phase === 'runout' ? { x: tr.x0 + (tr.x1 - tr.x0) * k, y: world.state.bird.y } : null;
  }
  if (cur.kind === 'hop') return hopPlace(world, tr, tr.t + h);
  return { x: tr.x0 + (tr.x1 - tr.x0) * k, y: tr.y0 + (tr.y1 - tr.y0) * k };
}

/**
 * Moves the bird for `h` seconds inside the current leg phase (never across its end). What is
 * solid stays solid: a step that would put the bird inside another bird's body or inside a
 * thing is not taken, and the leg stands still for that time (`heldS`). A bird that is inside
 * something already (it was put there, or the other body moved into it) may move out of it, not
 * further into it nor into anything else (`World.deeper`). Lifting off is such a step too, from
 * the standing body to the body in the air: a bird whose wings would open further inside
 * something than it stands does not lift off; it stays on its feet at the end of the last moment
 * before take-off for that time (`heldS`), as before a closed way.
 */
export function advanceTravel(world: World, tr: Travel, h: number, muscle: FlightMuscle): void {
  const bird = world.state.bird;
  const cur = currentLeg(tr);
  if (tr.phase === 'turn') {
    // The body comes round (World.advanceBody); the way waits for it. A hop it has no room to turn to is a closed way.
    if (turnsToHop(tr)) tr.heldS = cannotFace(world, tr) ? (tr.heldS ?? 0) + h : 0;
    tr.t += h;
    return;
  }
  // A turn it could not make where it stood is made as soon as there is room for the tail.
  // A hop lasts as long as its motion does (one saved by an older version held another time).
  if (cur.kind === 'hop') tr.dur = hopMotionOf(world, tr).totalS;
  const want = legFacing(world, tr);
  if (want !== 0 && want !== (bird.turnTo ?? bird.facing) && world.canTurn(want)) chooseTurn(bird, want);
  if (cur.kind === 'fly' && (tr.phase === 'takeoff' || tr.phase === 'cruise' || tr.phase === 'flare')) return advanceFlight(world, tr, h, muscle);
  if (cur.kind === 'fly' && tr.phase === 'preflight' && bird.mode !== 'flying' && tr.t + h >= tr.dur - EPS) {
    if (world.deeper({ x: bird.x, y: bird.y, mode: bird.mode, on: bird.surfaceId }, { x: tr.x0, y: tr.y0, mode: 'flying', on: null }, bird.facing, true)) {
      // It stays ready to rise: the last moment of the preparation goes on, and it tries again
      // then (before, the bit of the phase left was spent in ever smaller steps). That moment is
      // time held.
      const back = Math.max(0, tr.dur - MIN_PHASE_S);
      tr.heldS = (tr.heldS ?? 0) + h + Math.max(0, tr.t - back);
      tr.t = back;
      return;
    }
  }
  // Feathers are soft: walking up to another bird, its coat meets this one's before the bodies
  // do, and each step against it goes the less far the more the coats are pressed together.
  if (cur.kind !== 'hop' && cur.kind !== 'fly') {
    const press = world.featherPress(bird.x, bird.y, bird.mode, Math.sign(tr.x1 - tr.x0));
    if (press > 0) h *= 1 - press * (1 - FEATHER_YIELD);
    // A leg still stretched back is not under the bird: the first step waits until it is.
    h *= Math.max(0, 1 - Math.abs(world.state.pose.legBack) / BEAR_AT);
  }
  const next = placeAfter(world, tr, h);
  if (next) {
    // The wood of the surface it walks on is under its feet, not in its way; a hop has to clear it.
    // A hop inside the nest hollow is in the air inside it; one through its hole is inside for
    // the half of the way nearer its inside end (World.hopClear).
    let on: string | null = bird.surfaceId;
    if (cur.kind === 'hop') {
      const toIn = world.hollowSurface(cur.sb);
      const fromIn = world.hollowSurface(bird.surfaceId);
      const gone = Math.abs(tr.x1 - tr.x0) > EPS ? (next.x - tr.x0) / (tr.x1 - tr.x0) : (tr.t + h) / tr.dur;
      const inside = toIn === fromIn ? toIn : gone < 0.5 ? fromIn : toIn;
      on = inside ? IN_HOLLOW : null;
    }
    const from = { x: bird.x, y: bird.y, mode: bird.mode, on };
    const to = { x: next.x, y: next.y, mode: bird.mode, on };
    if (world.deeper(from, to)) {
      // Its hip is at a bowl, and it is not turning out of the way of it: a bowl stands still, the way on foot
      // ends there (§278).
      const still = !bird.turnStep && (bird.headingV ?? 0) === 0;
      if ((cur.kind === 'sidestep' || cur.kind === 'walk') && world.hipMeets(from, to)) {
        if (still || tr.dur - tr.t < MIN_PHASE_S) endHere(world, tr);
        return;
      }
      if (tr.phase !== 'runout') {
        tr.heldS = (tr.heldS ?? 0) + h;
        return;
      }
      // The few steps after a landing on the ground simply end where something stands.
      tr.x0 = bird.x;
      tr.x1 = bird.x;
    }
    tr.heldS = 0;
  }
  tr.t += h;
  const k = Math.min(1, tr.t / tr.dur);
  if (cur.kind === 'fly') {
    if (tr.phase === 'runout') {
      bird.x = tr.x0 + (tr.x1 - tr.x0) * k;
      bird.u = world.uAt(SURFACE.ground, bird.x);
    }
    return;
  }
  if (cur.kind === 'hop') {
    const at = hopPlace(world, tr, tr.t);
    bird.x = at.x;
    bird.y = at.y;
    return;
  }
  bird.x = tr.x0 + (tr.x1 - tr.x0) * k;
  bird.y = tr.y0 + (tr.y1 - tr.y0) * k;
  if (bird.surfaceId !== null) bird.u = world.uAtPoint(bird.surfaceId, bird.x, bird.y);
}

/** Where the body is on the way of a flight, `a` seconds of flying after take-off. */
function flightPlace(world: World, tr: Travel, a: number): { x: number; y: number } {
  const s = flightShare(tr, world.dipPerM, a);
  const way = wayOf(tr);
  const p = { x: flightX(tr.x0, tr.x1, s, way), y: flightY(tr.y0, tr.y1, s, way) };
  // The part of the velocity the way did not take dies away at the brake's rate (§17g 2c): the body is
  // beside its way by what that part still carries it, and on it once the part is gone. The way was laid
  // from where the body comes to (`startLeg`), so at the start the body is where it was.
  const wx = tr.wx ?? 0;
  const wy = tr.wy ?? 0;
  const w = Math.hypot(wx, wy);
  if (w > 0) {
    const t = Math.min(Math.max(a, 0), w / BRAKE_MPS2);
    const k = ((w * t - (BRAKE_MPS2 * t * t) / 2 - (w * w) / (2 * BRAKE_MPS2)) * world.dipPerM) / w;
    p.x += wx * k;
    p.y += wy * k;
  }
  return p;
}

/**
 * The velocity of the body on its travel now, m/s, room axes (y down), §198: in a flight, the speed its
 * way and its braking give it there, with what is left of the part its way did not take; sinking, its own
 * (straight down at the sinking speed in a travel begun by an older version); held, and on foot, none.
 */
export function flightVelocity(world: World, tr: Travel | null): { x: number; y: number } {
  if (tr === null) return { x: 0, y: 0 };
  const cur = tr.legs[tr.index];
  if (!cur || cur.kind !== 'fly') return { x: 0, y: 0 };
  if (tr.sinking === true) return (tr.heldS ?? 0) > 0 ? { x: 0, y: 0 } : { x: tr.svx ?? 0, y: tr.svy ?? SINK_MPS };
  if (tr.phase !== 'takeoff' && tr.phase !== 'cruise' && tr.phase !== 'flare') return { x: 0, y: 0 };
  const pace = tr.pace ?? 1;
  if (!(pace > 0) || (tr.heldS ?? 0) > 0) return { x: 0, y: 0 };
  const d = 1e-5;
  const a0 = Math.max(0, tr.airS - d);
  const p0 = flightPlace(world, tr, a0);
  const p1 = flightPlace(world, tr, tr.airS + d);
  const k = pace / ((tr.airS + d - a0) * world.dipPerM);
  return { x: (p1.x - p0.x) * k, y: (p1.y - p0.y) * k };
}

/** The velocity its way gives the body now, m/s (room axes, y down): in the air, in a hop, walking, climbing. */
export function wayVelocity(world: World, tr: Travel | null): { x: number; y: number } {
  if (tr === null || tr.phase === 'turn' || (tr.heldS ?? 0) > 0) return { x: 0, y: 0 };
  // Something came onto the body and pushes it out (`sink`): it goes as fast as the world moves a body, not by itself.
  if (tr.sinking === true) {
    const bird = world.state.bird;
    const push = world.pushOf({ x: bird.x, y: bird.y, mode: 'flying', on: null }, bird.facing);
    if (push && push.depth > 0) return { x: push.dx * SINK_MPS, y: push.dy * SINK_MPS };
    // An edge is beside its legs, above its feet: they go up onto it (`sink`), as fast, unless it still rises faster by itself.
    const feet = bird.y + world.centreHeight;
    const under = (tr.svy ?? SINK_MPS) > -SINK_MPS ? world.supportUnder(bird.x, bird.y, feet) : null;
    if (under !== null && under.y < feet - 1e-6) return { x: 0, y: -SINK_MPS };
  }
  if (tr.legs[tr.index]?.kind === 'fly' && tr.phase !== 'runout') return flightVelocity(world, tr);
  const d = 1e-5;
  const back = Math.min(d, tr.t);
  const p0 = placeAfter(world, tr, -back);
  const p1 = placeAfter(world, tr, d);
  if (p0 === null || p1 === null) return { x: 0, y: 0 };
  const k = 1 / ((d + back) * world.dipPerM);
  return { x: (p1.x - p0.x) * k, y: (p1.y - p0.y) * k };
}

/**
 * How fast the body slows along its way now, m/s² (0 while it holds or gains speed), §206: the speed its way
 * gives it a little before and a little after this moment of the flight (a centred difference over
 * `FLIGHT_BRAKE_DT_S`), both read on the way itself: past its end there is no way, and the rest there is not a
 * speed the body slows to (until 24 Dec 2026 the last 0.015 s of a flare read as little as half its slowing, and the
 * drawn body dropped its nose just before the feet touched, §303). None
 * outside the flight's own phases, or when sinking; braking before something in the
 * way (`pace`) is apart (travelPose `braking`).
 */
export function flightBraking(world: World, tr: Travel): number {
  const cur = tr.legs[tr.index];
  if (!cur || cur.kind !== 'fly' || tr.sinking === true) return 0;
  if (tr.phase !== 'takeoff' && tr.phase !== 'cruise' && tr.phase !== 'flare') return 0;
  const dpm = world.dipPerM;
  const e = FLIGHT_BRAKE_DT_S / 4;
  const speed = (a: number): number => {
    const p0 = flightPlace(world, tr, Math.max(0, a - e));
    const p1 = flightPlace(world, tr, a + e);
    return Math.hypot(p1.x - p0.x, p1.y - p0.y) / (a + e - Math.max(0, a - e)) / dpm;
  };
  const d = FLIGHT_BRAKE_DT_S / 2;
  const end = flightMotion(tr, dpm).totalS;
  const now = Math.min(tr.airS, end);
  const from = Math.max(e, now - d);
  const to = Math.min(end - e, now + d);
  return to > from ? Math.max(0, (speed(from) - speed(to)) / (to - from)) : 0;
}

/** The velocity (m/s) the way gives a body flown at its own pace, `a` seconds along it. */
function wayMps(world: World, tr: Travel, a: number): { x: number; y: number } {
  const d = 1e-5;
  const a0 = Math.max(0, a - d);
  const a1 = Math.max(0, a) + d;
  const p0 = flightPlace(world, tr, a0);
  const p1 = flightPlace(world, tr, a1);
  const k = 1 / ((a1 - a0) * world.dipPerM);
  return { x: (p1.x - p0.x) * k, y: (p1.y - p0.y) * k };
}

/**
 * The pace after `h` seconds of braking before something in the way. The wings take the brake's rate
 * (`BRAKE_MPS2`) off the body's own speed, however fast or slow it goes; if it would still not come to rest
 * before what is there (it moves), they give all they have (`WING_MAX_MPS2`, whatever way the velocity changes).
 * Until 23 Dec 2026 only the way's time ran slower, by `h / BRAKE_S`: that is the brake's rate at cruising speed,
 * but a third of it at a third of the speed, and where the way itself gained speed (coming down to a place) the
 * body lost none at all (K1, seed 6: 0.52 m/s all through 0.1 s of braking, then nothing in one step at a neighbour
 * that had begun to walk). A way that slows down by itself (the flare) slows the body on top, as before.
 */
function brakedPace(world: World, tr: Travel, pace: number, h: number, shut: (stretch: number, restS: number) => boolean): number {
  const slowed = Math.max(0, pace - h / BRAKE_S);
  // Velocities are those in the middle of a step, of the one before and of this one: what the way itself takes
  // off the speed between the two (the flare) counts too. This step's depends on the pace: a few rounds settle it.
  const was = wayMps(world, tr, tr.airS - (h * pace) / 2);
  const flying = (tr.heldS ?? 0) > 0 ? 0 : pace;
  const u = { x: was.x * flying, y: was.y * flying };
  const speed = Math.hypot(u.x, u.y);
  const settle = (paceAt: (v: { x: number; y: number }) => number): number => {
    let p = slowed;
    for (let i = 0; i < 4; i++) p = Math.min(slowed, Math.max(0, paceAt(wayMps(world, tr, tr.airS + (h * p) / 2))));
    return p;
  };
  const p = settle((v) => (speed - BRAKE_MPS2 * h) / (Math.hypot(v.x, v.y) || Number.MIN_VALUE));
  if (!(p > 0) || !shut(h * p + restStretch(world, tr, p, h * p), Math.min(p * BRAKE_S, speed / BRAKE_MPS2))) return p;
  const most = WING_MAX_MPS2 * h;
  if (speed <= most) return 0;
  // The smallest pace at which the velocity changes by no more than that: |v·p - u| = most.
  const q = settle((v) => {
    const vv = v.x * v.x + v.y * v.y || Number.MIN_VALUE;
    const uv = u.x * v.x + u.y * v.y;
    return (uv - Math.sqrt(Math.max(0, uv * uv - vv * (speed * speed - most * most)))) / vv;
  });
  return Math.min(p, q);
}

/** Seconds of its way (at its own pace) a body needs to come to rest in, braking so from `pace`, `ahead` seconds along from where it is. */
function restStretch(world: World, tr: Travel, pace: number, ahead: number): number {
  const slowed = (pace * pace * BRAKE_S) / 2;
  if (!(slowed > 0)) return 0;
  const a = tr.airS + ahead;
  const way = wayMps(world, tr, a);
  const v = Math.hypot(way.x, way.y) * pace;
  let left = ((v * v) / (2 * BRAKE_MPS2)) * world.dipPerM;
  let p = flightPlace(world, tr, a);
  for (let i = 1; i <= STRETCH_LOOKS; i++) {
    const q = flightPlace(world, tr, a + (slowed * i) / STRETCH_LOOKS);
    const d = Math.hypot(q.x - p.x, q.y - p.y);
    if (d >= left) return (slowed * (i - 1 + (d > 0 ? left / d : 1))) / STRETCH_LOOKS;
    left -= d;
    p = q;
  }
  return slowed;
}

/**
 * `h` seconds of a flight in the air. A bird is not flown at full speed up to something solid
 * and stopped dead there: when the stretch it needs to come to rest in is no longer free, it
 * brakes (`pace`, its share of full speed, falls to nothing within the braking time) and hangs
 * in the air before the thing; when the way is open again it picks up speed in the same time.
 * Time spent braking or hanging is not time on the way (`lagS`): the flight's phases wait for
 * it, the wings do not. Should a body come into the very next step all the same, that step is
 * not taken. A bird that is inside something already may move out of it, not further into it
 * nor into anything else (`World.deeper`); out of everything, each test is whether the body
 * there is inside something.
 */
function advanceFlight(world: World, tr: Travel, h: number, muscle: FlightMuscle): void {
  if (tr.sinking === true) return sink(world, tr, h);
  const bird = world.state.bird;
  // Something came onto the body in the air: pushed off its way, it has lost its way and its speed.
  if (world.pushOf({ x: bird.x, y: bird.y, mode: 'flying', on: null }, bird.facing)) {
    startSinking(world, tr);
    return sink(world, tr, h);
  }
  const into = (p: { x: number; y: number }): boolean => world.deeper({ x: bird.x, y: bird.y, mode: bird.mode, on: null }, { x: p.x, y: p.y, mode: bird.mode, on: null });
  let pace = tr.pace ?? 1;
  // The stretch it comes to rest in from the speed it has; standing, a short stretch ahead.
  const look = Math.max(RESUME_LOOK * BRAKE_S, (pace * pace * BRAKE_S) / 2 + h * pace);
  // A bird whose place is gone brakes as before something solid: its speed does not vanish at once.
  // The whole stretch is looked at, not its end alone: on a bent way a corner lies between (23 Dec
  // 2026). What moves is looked for where it is and where it will be when the bird, braking, comes by.
  const shut = (stretch: number, restS: number): boolean => {
    for (let i = STRETCH_LOOKS; i >= 1; i--) {
      const f = i / STRETCH_LOOKS;
      const p = flightPlace(world, tr, tr.airS + stretch * f);
      if (into(p) || world.whenIn(restS * (1 - Math.sqrt(1 - f)), () => into(p))) return true;
    }
    return false;
  };
  const closed = tr.stopping === true || shut(look, pace * BRAKE_S);
  // A bird that brakes speeds up again only once the stretch it needs to stop in from full speed is
  // open: on the edge of the stretch it needs from the speed it has, it did not brake and speed up
  // in turn, coming to rest right on what was ahead and losing the last of its speed in one step.
  const regain = !closed && pace < 1 && shut(BRAKE_S / 2 + h, BRAKE_S);
  pace = closed ? brakedPace(world, tr, pace, h, shut) : regain ? pace : Math.min(1, pace + h / BRAKE_S);
  // The wings and the speed carry the body. Below full speed the wings need more than they can keep
  // up; the rest comes from the anaerobic store of the breast muscle, (1 - pace)^2 of it per second
  // at rest in the air over `flight.anaerobicHoverS`. Once it is spent the wings cannot carry the
  // body: it comes down where it is (§146; before, a set time without speed, `flight.lowHoldS`).
  if (pace < 1) {
    const low = 1 - pace;
    const need = (low * low * h) / ANAEROBIC_HOVER_S;
    if (muscle.flightStore >= need) muscle.flightStore -= need;
    else {
      muscle.flightStore = 0;
      tr.lagS = (tr.lagS ?? 0) + h;
      startSinking(world, tr);
      return;
    }
  }
  let step = h * pace;
  // What is left of a phase is not approached in ever smaller steps.
  if (step > 0 && tr.dur - tr.t - step < PHASE_REST_S) step = h;
  if (step > 0) {
    const next = flightPlace(world, tr, tr.airS + step);
    if (into(next)) {
      step = 0;
      pace = 0;
    }
  }
  tr.pace = pace;
  tr.heldS = step > 0 ? 0 : (tr.heldS ?? 0) + h;
  tr.lagS = (tr.lagS ?? 0) + (h - step);
  if (!(step > 0)) return;
  tr.t += step;
  tr.airS += step;
  const at = flightPlace(world, tr, tr.airS);
  bird.x = at.x;
  bird.y = at.y;
}

/**
 * The bird has lost its speed in the air: from here it comes straight down onto what is under it
 * (`sink`). Where it was going no longer counts, nor which way it was to face there. The phase
 * lasts until the feet are down (`travelPhaseEnd` begins it again while something holds the body up).
 */
export function startSinking(world: World, tr: Travel): void {
  // Its velocity does not change at once (§198, 2d): from what it had it comes to the sinking one.
  const u = tr.sinking === true ? { x: tr.svx ?? 0, y: tr.svy ?? SINK_MPS } : flightVelocity(world, tr);
  tr.svx = u.x;
  tr.svy = u.y;
  tr.sinking = true;
  // Time held before (braking to rest in the air, on a way seen closed) is not time held coming down:
  // held coming down is a contact (heldByContact), and only what the body meets on its way down makes
  // one (§198, §199: a hover braked to rest was counted as a contact the moment the way down began).
  tr.heldS = 0;
  tr.pace = 0;
  tr.endFacing = 0;
  tr.t = 0;
  tr.dur = Math.max(MIN_PHASE_S, world.geo.room.heightDip / (SINK_MPS * world.dipPerM) + 1);
}

/**
 * A bird in the air with nothing under its feet and no way it is on (its branch went, or it was
 * in the middle of a hop to a place that went): it comes straight down where it is. Its body is
 * the flying body, its middle where it is. Its velocity goes on from what it had on the travel it was
 * on (`from`, §206: not from rest; none, a body at rest), and comes to the sinking one as in `sink`.
 */
export function beginSinking(world: World, hooks: TravelHooks, from: Travel | null = null): Travel {
  const bird = world.state.bird;
  const u = flightVelocity(world, from);
  // From its middle down, as `sink` looks: an edge beside its legs, above its feet, is under them too (§199).
  const below = world.supportUnder(bird.x, bird.y, Number.POSITIVE_INFINITY);
  const tr: Travel = {
    legs: [{ kind: 'fly', sb: below ? below.surfaceId : SURFACE.ground, ub: below ? below.u : world.uAt(SURFACE.ground, bird.x) }],
    index: 0,
    endFacing: 0,
    phase: 'cruise',
    t: 0,
    dur: 0,
    x0: bird.x,
    y0: bird.y,
    x1: bird.x,
    y1: bird.y,
    cruiseS: 0,
    arcDip: 0,
    airS: 0,
    landed: false,
    fromAir: true,
  };
  hooks.onLeg('fly');
  startSinking(world, tr);
  tr.svx = u.x;
  tr.svy = u.y;
  return tr;
}

/**
 * A step of the look for what the body itself comes onto straight below it, DIP. Numerical (sayısal): a body
 * that has come onto something solid stays in it for as far down as the body is tall, so a step shorter
 * than a body is tall passes nothing over; where it begins is then found between two steps.
 */
const CLEAR_LOOK_DIP = 8;
/** The body is on what it has come onto once it is this near it, DIP. Numerical (sayısal). */
const CONTACT_DIP = 1e-3;

/**
 * How far the body in the air can come straight down from where it is before it would be further inside
 * something solid than it is (`World.deeper`), DIP: the first thing the body itself comes onto, whatever its
 * feet are over. Infinity when there is none within `far`.
 */
function clearBelow(world: World, here: { x: number; y: number; mode: 'flying'; on: null }, far: number): number {
  const at = (d: number): { x: number; y: number; mode: 'flying'; on: null } => ({ x: here.x, y: here.y + d, mode: 'flying', on: null });
  let lo = 0;
  let hi = 0;
  let met = false;
  while (hi < far) {
    hi = Math.min(far, hi + CLEAR_LOOK_DIP);
    if (world.deeper(here, at(hi))) {
      met = true;
      break;
    }
    lo = hi;
  }
  if (!met) return Number.POSITIVE_INFINITY;
  for (let i = 0; i < 24 && hi - lo > CONTACT_DIP / 4; i++) {
    const mid = (lo + hi) / 2;
    if (world.deeper(here, at(mid))) hi = mid;
    else lo = mid;
  }
  return lo;
}

/**
 * `h` seconds of coming down, until its feet meet the top of what is under them. Its velocity does not
 * change at once (§198): from what it had when it began to sink it comes, at the brake's rate, to straight
 * down at `flight.sinkMps`, and to rest on the first thing under it: what is under its feet, or what the
 * body itself comes onto before that (a branch's end under a wing, the side of a cup; 24 Dec 2026). The
 * world pushes the body as it goes (§130): inside something solid (that came onto it) it is pushed the
 * shortest way out, at the sinking speed; grazing an edge on its way down, it is pushed past it the shortest
 * way, aside (§199), gathering that speed at the brake's rate from the velocity it has. Anything else it
 * touches on its way down holds it: a contact (§157 (b′)). A step that would take the body further into
 * anything solid is not made (`World.deeper`); held, it stays where it is for that time (`heldS`). What the
 * travel keeps as its velocity (`svx`, `svy`) is how the body went in the step.
 */
function sink(world: World, tr: Travel, h: number): void {
  const bird = world.state.bird;
  const ch = world.centreHeight;
  const v = SINK_MPS * world.dipPerM * h;
  tr.lagS = (tr.lagS ?? 0) + h;
  const here = { x: bird.x, y: bird.y, mode: 'flying' as const, on: null };
  if (world.pushOf(here, bird.facing)) {
    // Another bird's body comes on by itself: the push keeps ahead of it. Wood and bowls stand still, and
    // the body leaves them as it moves otherwise: its velocity does not come at once (§269).
    const still = world.pushOf(here, bird.facing, false, true) === null;
    if (!pushAlong(world, tr, world.pushWays(here, bird.facing) ?? [], v, still ? h : 0)) tr.heldS = (tr.heldS ?? 0) + h;
    return;
  }
  const feet = bird.y + ch;
  const dpm = world.dipPerM;
  // Its velocity comes, at the brake's rate, to straight down at the sinking speed, and no faster than the
  // flare brings it to rest on what is under its feet (§198; absent in a travel begun by an older version:
  // straight down at the sinking speed).
  let svx = tr.svx ?? 0;
  let svy = tr.svy ?? SINK_MPS;
  const below = world.supportUnder(bird.x, feet, Number.POSITIVE_INFINITY);
  const toFeet = below ? Math.max(0, below.y - feet) : Number.POSITIVE_INFINITY;
  // What the body itself comes onto straight below it before its feet come onto anything: looked for as far
  // as it needs to come to rest from the speed it may have after this step. It comes to rest on that by the
  // same rule; until 24 Dec 2026 it met it at the sinking speed and lost all its velocity in that step.
  const fast = Math.max(svy, Math.min(SINK_MPS, Math.max(0, svy) + BRAKE_MPS2 * h));
  const clear = clearBelow(world, here, Math.min(toFeet, ((fast * fast) / (2 * FLARE_DECEL_MPS2)) * dpm + v + CLEAR_LOOK_DIP));
  // Found, it lies before its feet's support: a body that has come onto something is in it from there on down.
  const bodyFirst = clear < toFeet;
  let wantX = 0;
  let wantY = below ? Math.min(SINK_MPS, Math.sqrt((2 * FLARE_DECEL_MPS2 * toFeet) / dpm)) : SINK_MPS;
  // On what it came onto: where the shortest way out of it, from one step of sinking lower (the minimum
  // translation, §199), is to the side, the world pushes the body out that way; the push gathers speed at the
  // brake's rate and no more than it can lose again within that way. What it still has aside once past the
  // edge goes at the brake's rate, as all its velocity does. Any other way out (up: it lies on top of
  // it) is a contact, and the world only holds it there; no other way is looked for (§157 (b′), §146: "no
  // search for a way"). Where it goes from a contact is the bird's choice (brain.ts onTheWay).
  let aside: { depth: number; dx: number } | null = null;
  if (bodyFirst) {
    wantY = Math.min(wantY, Math.sqrt((2 * FLARE_DECEL_MPS2 * clear) / dpm));
    if (clear <= CONTACT_DIP) {
      const out = world.shortestOut({ x: bird.x, y: bird.y + v, mode: 'flying', on: null });
      if (out !== null && out.dx !== 0 && out.depth > 0) {
        aside = { depth: out.depth, dx: out.dx };
        wantX = out.dx * Math.min(SINK_MPS, stopsIn(out.depth / dpm, h));
      }
    }
  }
  {
    let ex = wantX - svx;
    let ey = wantY - svy;
    const e = Math.hypot(ex, ey);
    const most = BRAKE_MPS2 * h;
    if (e > most) {
      ex *= most / e;
      ey *= most / e;
    }
    svx += ex;
    svy += ey;
  }
  // No step goes past what the body comes onto, nor farther aside than out of what it grazes.
  if (bodyFirst && svy * h * dpm > clear) svy = clear / (h * dpm);
  if (aside !== null && svx * aside.dx * h * dpm > aside.depth) svx = (aside.dx * aside.depth) / (h * dpm);
  const vx = svx * h * dpm;
  const vy = svy * h * dpm;
  // How far the body goes in this step, all told: as far as its velocity carries it, and never less than
  // the world moves a body (`flight.sinkMps`: a body at rest is still let down or slid). What the world
  // adds in the step (a slide over the end of a rim) comes out of this, so that coming down and moving aside
  // together are one step, not one of each (§202: before, the two added up to as much as 1.41 steps).
  const room = Math.max(Math.hypot(vx, vy), v);
  const nx = bird.x + vx;
  // The first surface under its feet: below them it comes down onto it; a little above them (it stopped in
  // front of a perch, or an edge is beside its legs) its feet go up onto it, at the sinking speed. Rising,
  // it meets none, but one that comes out of wood that lay across it (`outOf`): its feet stop on the top (§269).
  const through = vy < 0 && tr.outOf === true ? world.supportUnder(nx, feet + vy, feet - 1e-6) : null;
  if (vy >= 0) delete tr.outOf;
  const under = vy >= 0 ? world.supportUnder(nx, bird.y, feet + vy) : through;
  const rise = under !== null && under.y - ch < bird.y - v;
  const x = rise ? bird.x : nx;
  const y = rise ? bird.y - v : under ? under.y - ch : bird.y + vy;
  const down = { x, y, mode: 'flying' as const, on: null };
  if (!world.deeper(here, down)) {
    const used = Math.hypot(x - bird.x, y - bird.y);
    // On what it came onto with no way aside, and at rest: held there, a contact.
    tr.heldS = used > 0 || under ? 0 : (tr.heldS ?? 0) + h;
    bird.x = x;
    bird.y = y;
    tr.svx = rise || under ? 0 : svx;
    tr.svy = rise || under ? 0 : svy;
    if (under && !rise) touchDown(world, tr, under, h, Math.max(0, room - used));
    return;
  }
  // Something is beside it on the way: what it has aside would take it into it (what is straight below it
  // was looked at). The part of the step straight down is made alone, and what it had aside ends there.
  const straight = { x: bird.x, y: bird.y + vy, mode: 'flying' as const, on: null };
  if (vx !== 0 && vy > 0 && world.supportUnder(bird.x, bird.y, feet + vy) === null && !world.deeper(here, straight)) {
    tr.heldS = 0;
    bird.y = straight.y;
    tr.svx = 0;
    tr.svy = svy;
    return;
  }
  // No part of the step is open: a contact. It has stopped.
  tr.svx = 0;
  tr.svy = 0;
  tr.heldS = (tr.heldS ?? 0) + h;
}

/** The fastest a body may go, m/s, to come to rest at the brake's rate within `d` metres, in steps of `h` seconds. */
function stopsIn(d: number, h: number): number {
  const most = BRAKE_MPS2 * h;
  return most * (Math.sqrt(0.25 + (2 * d) / (most * h)) - 0.5);
}

/** The body in the air is pushed the first of `ways` that takes it into nothing it is not in, by up to `v`; its feet coming down onto a surface on the way stand on it. False: none is open.
 * With `h` (the step's length, s) the push gathers and loses speed at the brake's rate, from the velocity the body has. */
function pushAlong(world: World, tr: Travel, ways: { depth: number; dx: number; dy: number }[], v: number, h = 0): boolean {
  const bird = world.state.bird;
  const ch = world.centreHeight;
  for (const w of ways) {
    let d = Math.min(w.depth, v);
    if (h > 0) {
      // Going the other way as the wood comes onto it, it is first stopped: what is left of the step's change of speed takes it out.
      const has = (tr.svx ?? 0) * w.dx + (tr.svy ?? 0) * w.dy;
      if (has + BRAKE_MPS2 * h <= 0) {
        tr.svx = 0;
        tr.svy = 0;
        tr.heldS = 0;
        return true;
      }
      // Up out of wood it comes to rest with its feet on the top (`outOf`), farther than out of it by its legs.
      const wood = w.dy < 0 ? world.woodAt(bird.x, bird.y, 'flying') : [];
      const rest = Math.max(w.depth, ...wood.map((id) => bird.y + ch - world.point(id, world.uAt(id, bird.x)).y));
      const stops = stopsIn(rest / world.dipPerM, h);
      d = Math.min(rest, v, Math.min(has + BRAKE_MPS2 * h, Math.max(stops, has - BRAKE_MPS2 * h)) * h * world.dipPerM);
    }
    if (!(d > 0)) continue;
    const x = bird.x + w.dx * d;
    const y = bird.y + w.dy * d;
    if (world.deeper({ x: bird.x, y: bird.y, mode: 'flying', on: null }, { x, y, mode: 'flying', on: null }, bird.facing, false, true)) continue;
    // From the feet down: an edge above the feet (beside the legs) is not stood on in a push; the next
    // step of `sink` sees it from the middle and brings the feet up onto it at the sinking speed (§199).
    // Pushed up out of wood that stands still, its feet stop on the top of it as they come through it (what they
    // are on already is not that).
    const under = y > bird.y ? world.supportUnder(x, bird.y + ch, y + ch) : h > 0 && y < bird.y ? world.supportUnder(x, y + ch, bird.y + ch - 1e-6) : null;
    tr.heldS = 0;
    if (h > 0) {
      tr.svx = (x - bird.x) / h / world.dipPerM;
      tr.svy = ((under ? under.y - ch : y) - bird.y) / h / world.dipPerM;
      if (y < bird.y) tr.outOf = true;
    }
    bird.x = x;
    bird.y = under ? under.y - ch : y;
    if (under) touchDown(world, tr, under, v / (SINK_MPS * world.dipPerM), Math.max(0, v - d));
    return true;
  }
  return false;
}

/**
 * The feet are on the top of `under`: the bird stands there, unless its standing body would go further
 * into something solid than its body in the air is (another bird beside it, say). Then it is held where
 * it is, its feet on the top, for that time (`heldS`): a contact (§157 (b′)); the world does not push it
 * to the side. It stands once its standing body is free.
 */
function touchDown(world: World, tr: Travel, under: { surfaceId: string; u: number }, h: number, room: number): void {
  const bird = world.state.bird;
  const air = { x: bird.x, y: bird.y, mode: 'flying' as const, on: null };
  // It comes to stand where its hip is clear of a bowl beside the place (§278).
  const u = world.hipStop(under.surfaceId, under.u, headingGoal('perched', bird.turnTo ?? bird.facing, false));
  const p = world.point(under.surfaceId, u);
  // Its feet hold an edge that ends beside its middle (they span `World.feetHalf`, §199): a bird stands
  // at a place on its surface, so the body comes over the end of the edge, by what is left of this step
  // (`room`, DIP: the step is one, coming down and coming over together, §202), at the speed the world
  // moves a body (`flight.sinkMps`), not in one jump. Where it would come into something on the way, it
  // is held there: a contact.
  const off = p.x - bird.x;
  if (Math.abs(off) > room) {
    const over = { x: bird.x + Math.sign(off) * room, y: bird.y, mode: 'flying' as const, on: null };
    if (world.deeper(air, over)) {
      tr.heldS = (tr.heldS ?? 0) + h;
      return;
    }
    bird.x = over.x;
    return;
  }
  const stand = { x: p.x, y: p.y, mode: world.modeOn(under.surfaceId), on: under.surfaceId };
  if (!world.deeper(air, stand)) {
    tr.sunk = { surfaceId: under.surfaceId, u };
    tr.t = tr.dur;
    return;
  }
  // Its standing body would go further into something (another bird beside it): a contact. It is
  // held where it is, its feet on the top; no push to the side (§157 (b′)).
  tr.heldS = (tr.heldS ?? 0) + h;
}

/**
 * A bird that stands with another bird's body come onto it (or a wall) is pushed by the world along
 * what it stands on, the shortest open way out to the left or the right, at `flight.sinkMps`
 * (§130). Wood and bowls that come to lie where it stands are `giveWay`'s. Returns true when it moved.
 */
export function pushStanding(world: World, h: number): boolean {
  const bird = world.state.bird;
  const id = bird.surfaceId;
  if (bird.mode === 'flying' || id === null) return false;
  const s = world.surface(id);
  if (!s || s.kind === 'pole') return false;
  const here = { x: bird.x, y: bird.y, mode: bird.mode, on: id };
  const ways = world.pushWays(here, bird.facing, true, true);
  if (!ways) return false;
  for (const w of ways) {
    const x = bird.x + w.dx * Math.min(w.depth, SINK_MPS * world.dipPerM * h);
    if (x < Math.min(s.x0, s.x1) || x > Math.max(s.x0, s.x1)) continue;
    const u = world.uAt(id, x);
    const p = world.point(id, u);
    if (world.deeper(here, { x: p.x, y: p.y, mode: bird.mode, on: id }, bird.facing, false, true)) continue;
    world.feetShift(p);
    world.placeBird(id, u);
    return true;
  }
  return false;
}

function setPhase(tr: Travel, phase: Travel['phase'], dur: number): void {
  tr.phase = phase;
  tr.t = 0;
  tr.dur = Math.max(MIN_PHASE_S, dur);
}

function finishLeg(world: World, tr: Travel, hooks: TravelHooks): boolean {
  tr.index += 1;
  if (tr.index >= tr.legs.length) {
    const bird = world.state.bird;
    if (tr.endFacing !== 0 && world.canTurn(tr.endFacing)) chooseTurn(bird, tr.endFacing, tr.toBowl === true);
    // The way ends when the body has come round: the last part of the way is the turn.
    const left = bird.surfaceId === null ? 0 : turnLeft(bird, world.radiusLenOf(bird.surfaceId));
    if (left <= 0) return true;
    tr.index = tr.legs.length - 1;
    tr.phase = 'turn';
    tr.t = 0;
    tr.dur = Math.max(MIN_PHASE_S, left);
    tr.x0 = tr.x1 = bird.x;
    tr.y0 = tr.y1 = bird.y;
    return false;
  }
  startLeg(world, tr, hooks);
  return false;
}

/**
 * Called when `legRemaining` reaches zero: next flight phase, the landing wrap, or the next leg.
 * Returns true when the whole route is finished.
 */
export function travelPhaseEnd(world: World, tr: Travel, hooks: TravelHooks): boolean {
  // The body is round: the hop it turned for begins (or it has still some way to turn).
  if (turnsToHop(tr)) {
    beginHop(world, tr);
    return false;
  }
  // The turn at the end of the way is over: the way is done.
  if (tr.phase === 'turn') return true;
  if (tr.sinking === true) {
    // Still coming down (something solid holds the body up): the descent goes on.
    if (!tr.sunk) {
      tr.t = 0;
      return false;
    }
    world.placeBird(tr.sunk.surfaceId, tr.sunk.u);
    hooks.onLanded(tr.sunk.surfaceId);
    tr.index = tr.legs.length - 1;
    return finishLeg(world, tr, hooks);
  }
  const cur = currentLeg(tr);
  const bird = world.state.bird;
  if (cur.kind !== 'fly') {
    if (!standOn(world, cur.sb, cur.ub)) return missed(world, tr, hooks);
    return finishLeg(world, tr, hooks);
  }
  switch (tr.phase) {
    case 'preflight':
      setPhase(tr, 'takeoff', tr.takeoffS ?? TAKEOFF_S);
      bird.mode = 'flying';
      bird.surfaceId = null;
      bird.x = tr.x0;
      bird.y = tr.y0;
      return false;
    case 'takeoff':
      setPhase(tr, 'cruise', tr.cruiseS);
      return false;
    case 'cruise':
      setPhase(tr, 'flare', tr.flareS ?? FLARE_S);
      return false;
    case 'flare':
      setPhase(tr, 'touchdown', TOUCHDOWN_S);
      bird.x = tr.x1;
      bird.y = tr.y1;
      return false;
    case 'touchdown': {
      if (!tr.landed) {
        // Toes have closed on the surface: from here the anchor is the feet contact point.
        if (!standOn(world, cur.sb, cur.ub)) return missed(world, tr, hooks);
        tr.landed = true;
        hooks.onLanded(cur.sb);
        return false;
      }
      if (cur.sb !== SURFACE.ground) return finishLeg(world, tr, hooks);
      const ground = world.surface(SURFACE.ground);
      const reach = RUNOUT_LEN * world.lengthDip;
      const lo = ground ? ground.x0 : bird.x;
      const hi = ground ? ground.x1 : bird.x;
      tr.x0 = bird.x;
      tr.x1 = Math.min(hi, Math.max(lo, bird.x + bird.facing * reach));
      tr.y0 = bird.y;
      tr.y1 = bird.y;
      setPhase(tr, 'runout', RUNOUT_S);
      return false;
    }
    default:
      world.placeBird(SURFACE.ground, world.uAt(SURFACE.ground, tr.x1));
      return finishLeg(world, tr, hooks);
  }
}

/** true when the route can be abandoned right now with the bird staying where it stands. */
export function canStopTravel(tr: Travel): boolean {
  if (tr.phase === 'turn') return true;
  const kind = currentLeg(tr).kind;
  if (kind === 'walk' || kind === 'sidestep' || kind === 'climb') return true;
  return kind === 'fly' && tr.phase === 'preflight';
}

/** true while the bird is in the air or committed to the landing (the route cannot be changed). */
export function isAirborne(tr: Travel): boolean {
  if (tr.phase === 'turn') return false;
  const kind = currentLeg(tr).kind;
  if (kind === 'hop') return true;
  return kind === 'fly' && tr.phase !== 'preflight' && tr.phase !== 'runout' && !tr.landed;
}

/** Final target of a route. */
export function travelTarget(tr: Travel): Target {
  const last = tr.legs[tr.legs.length - 1] as Leg;
  return { surfaceId: last.sb, u: last.ub };
}
