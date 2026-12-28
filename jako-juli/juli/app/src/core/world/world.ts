/**
 * World: rooms, generated surfaces and props, cup contents, droppings, hygiene and the bird's
 * place. The persistent part is `WorldState` (plain JSON); the geometry is derived and rebuilt
 * whenever rooms, layout or the bird's size change.
 */
import type { VoidResult } from '../bio/engine';
import { P } from '../params';
import { ventFrom } from '../body/vent';
import type { BirdMode, Dropping, Egg, FoodPortion, Outside, OutsideBody, OutsideBowl, OutsidePerch, Prop, RoomSpec, Surface } from '../types';
import type { Box, FlightWay, Reach } from './body';
import { boxesOverlap, flightX, flightY, hipOut, reaches, spanOf } from './body';
import { bodyTurnRad } from './bodyTurn';
import { advanceYaw, headingGoal, settleYaw } from './bodyYaw';
import { cupHollowRoom, cupInnerHalf, cupSurfaceDepth, foodHeapAt, foodHeapHeight, cupSteel } from './cup';
import { hopAt, hopMotion, legsCan } from './hop';
import type { HopMotion } from './hop';
import type { Geometry, SpotName } from './layout';
import { buildGeometry, defaultLayout, primaryRoom, sanitizeRooms, uAtX } from './layout';
import { neutralPose } from './pose';
import type { BirdPlace, LayoutFractions, Target, WorldState } from './types';
import { PROP, SURFACE } from './types';

const VENT_BACK = P('world.ventBackLen');
const GRAVITY = P('world.gravityMps2');
const FALL_DT_S = P('world.dropFallStepS');
const HYGIENE_FULL_G = P('world.hygieneFullG');
const LIQUID_HALF_LIFE_MS = P('world.droppingLiquidHalfLifeMin') * 60_000;
const FAECES_DRY_HALF_LIFE_MS = P('world.droppingFaecesDryHalfLifeH') * 3_600_000;
const FAECES_SOLIDS_FRAC = 1 - P('cloaca.faecalWaterFrac');
const MAX_DROPPINGS = P('world.maxDroppings');
const EGG_SAFE_DROP = P('repro.eggSafeDropLen');
const SOFT_SHELL = P('repro.softShellFrac');
const START_FOOD_G = P('world.startFoodG');
const START_WATER_ML = P('world.startWaterMl');
const BODY_LENGTH_M = P('world.bodyLengthM');
const FOOD_CAPACITY = P('world.foodCapacityG');
const WATER_CAPACITY = P('world.waterCapacityMl');
const BEAK_DIP = P('world.beakDipLen');
/** How far the tip of a bird turned to a bowl goes off the plane of the perch for each DIP it goes ahead (the body's turn at a bowl, world/bodyTurn). */
const BOWL_ASIDE = Math.tan(bodyTurnRad('perched', true));
const BEAK_DOWN_AHEAD = P('world.beakDownAheadLen');
const BEAK_REACH_MAX = P('world.beakReachMaxLen');
const BEAK_REACH_DOWN = P('world.beakReachDownLen');
const HEAD_AHEAD = P('world.headAheadLen');
const HEAD_UP = P('world.headUpLen');
const SIDE_REACH = P('world.beakSideReachLen');
const SIDE_UP_MIN = P('world.beakSideUpMinLen');
const SIDE_UP_MAX = P('world.beakSideUpMaxLen');
const FEATHER_COAT = P('world.featherCoatLen');
const CENTRE_HEIGHT = P('world.centreHeightLen');
const FEET_HALF = P('world.feetHalfLen');
const OUTSIDE_PERCH_MIN = P('world.outsidePerchMinLen');
const OUTSIDE_MAX = P('world.outsideMax');
const FREE_STEPS = P('world.freeSpotSteps');
const PATH_SAMPLES = P('world.pathSamples');
const CLEAR = P('world.clearLen');
const RISE_MAX = P('flight.riseMaxLen');
const MAX_SLOPE = Math.tan((P('world.flightMaxSlopeDeg') * Math.PI) / 180);
const ROD_PIECE = P('world.rodPieceLen');
/** Room kept between two solids when a way is planned, DIP (rounding must not close a planned way). */
const SWEEP_GAP = 0.5;
/** Ids of surfaces another program draws start with this. */
export const OUTSIDE_PREFIX = 'out:';
/**
 * Stands in a list of surfaces a body is on (`On`) for "inside the nest hollow, on none of them":
 * a body hopping between the floor of the hollow and a branch in it is in the air inside it.
 */
/** Moments of a hop at which its way is looked at (numerical). */
const HOP_SAMPLES = 96;
export const IN_HOLLOW = '\u0000in-hollow';

const fin = (...v: unknown[]): boolean => v.every((n) => typeof n === 'number' && Number.isFinite(n));
const idOf = (v: unknown): string | null => (typeof v === 'string' && v.length > 0 && v.length <= 64 ? v : null);

const EPS = 1e-9;

/**
 * A bowl as the bird's body and eyes meet it, whoever's it is: the middle of its mouth (`x`,
 * `rimY`), half the mouth's width, how far it reaches down from the rim, the top of what is in
 * it (null: nothing), and how much (g, mL) can leave it through the beak. Room DIP.
 */
export interface Bowl {
  id: string;
  kind: 'food' | 'water';
  x: number;
  rimY: number;
  half: number;
  depth: number;
  contentY: number | null;
  /** How high the food stands in the middle over its bed (0: water, or a bowl whose heap is not known). */
  heap: number;
  amount: number;
}

/** What left a bowl another program draws, through the beak, since it was last asked (`drainTook`). */
export interface Took {
  bowl: string;
  kind: 'food' | 'water';
  amount: number;
}

/** Something solid in the room: another bird's body, or a thing (a branch, a bowl, the toy). */
interface Solid extends Box {
  bird: boolean;
  /** The surface this is the body of: a bird standing on that surface is not in its way. */
  surfaceId?: string;
  /**
   * Where it is in depth: in the room (the plane the birds move in), inside the nest hollow
   * (behind its front wall), or either (another bird of which it is not known which: it is solid
   * wherever the body is).
   */
  depth: 'room' | 'hollow' | 'either';
  /** A bowl: only its steel is solid, the hollow inside it is not (§170). */
  cup?: true;
  /** What a dropping that comes onto it lies on: the rim of the bird's own bowl, the toy, a thing told from outside. */
  name?: string;
  /**
   * The mouth of a neighbour's bowl that this body is the box of (same id): for the beak only its
   * steel is solid, as of the bird's own bowls (§172, 18 Dec 2026: the box's inside, food and all,
   * was solid, and the chain never got to the food in it).
   */
  mouth?: { x: number; y: number; width: number; height: number };
}

/** What two solids are in one another by rounding alone, DIP. Numerical (sayısal): they touch. (23 Dec 2026: a body under wood, 6e-14 DIP in it, was pushed out by that and hung there for as long as the wood lay still.) */
const TOUCH_DIP = 1e-6;

/** Spacing of the points along the top of wood and of a bowl's rim tried for a touch of the beak, DIP (§170). Numerical (sayısal). */
const TOUCH_STEP_DIP = 3;

/** Surfaces a standing or hopping body is on (their own wood is not in its way). */
type On = string | null | readonly (string | null)[];

/** A body for `World.deeper`: its feet point (standing) or its middle (in the air), how it holds itself, the surface under its feet. */
export interface BodyAt {
  x: number;
  y: number;
  mode: BirdMode;
  on: On;
}

/** What leaves the vent: from where (room DIP), how fast (m/s, y down), and where the bird is as it does. */
export interface Leaving {
  x: number;
  y: number;
  vx: number;
  vy: number;
  on: string | null;
  mode: BirdMode;
}

/** The hip pushed out of a bowl lies this far beside the steel, DIP. Numerical (sayısal): touching is not in it. */
const HIP_TOUCH_DIP = 1e-3;
/** Halvings that find how far a turn gets before the hip meets the steel. Numerical (sayısal). */
const HIP_ROUNDS = 20;

const NO_EXIT = { depth: 0, dx: 0, dy: 0 };

/** How far a body has to go to the left, right, up or down to be out of a solid. */
interface Exits {
  left: number;
  right: number;
  up: number;
  down: number;
}

/** Out of two at once: for each way, the farther. */
function joinExits(a: Exits | null, b: Exits | null): Exits | null {
  if (a === null) return b;
  if (b === null) return a;
  return { left: Math.max(a.left, b.left), right: Math.max(a.right, b.right), up: Math.max(a.up, b.up), down: Math.max(a.down, b.down) };
}

/** The shortest of the ways out; 0 when not in it. */
function exitDepth(e: Exits | null): number {
  return e === null ? 0 : Math.min(e.left, e.right, e.up, e.down);
}

function isOn(on: On, surfaceId: string | undefined): boolean {
  if (surfaceId === undefined || on === null) return false;
  return typeof on === 'string' ? on === surfaceId : on.includes(surfaceId);
}

/** True when a solid at this depth is in the way of a body inside the hollow (`hollow`) or in the room. */
function meets(solid: Solid, hollow: boolean): boolean {
  return solid.depth === 'either' || (solid.depth === 'hollow') === hollow;
}

/** True when the segment a-b and the segment c-d cross (touching at an end does not count). */
function segmentsCross(ax: number, ay: number, bx: number, by: number, cx: number, cy: number, dx: number, dy: number): boolean {
  const side = (px: number, py: number, qx: number, qy: number, rx: number, ry: number): number => (qx - px) * (ry - py) - (qy - py) * (rx - px);
  const d1 = side(cx, cy, dx, dy, ax, ay);
  const d2 = side(cx, cy, dx, dy, bx, by);
  const d3 = side(ax, ay, bx, by, cx, cy);
  const d4 = side(ax, ay, bx, by, dx, dy);
  return d1 * d2 < 0 && d3 * d4 < 0;
}

/** True when the segment from (ax, ay) to (bx, by) passes through the inside of a box (Liang-Barsky). */
function segmentHitsBox(ax: number, ay: number, bx: number, by: number, b: Box): boolean {
  const dx = bx - ax;
  const dy = by - ay;
  let t0 = 0;
  let t1 = 1;
  const edges: Array<[number, number]> = [
    [-dx, ax - b.x],
    [dx, b.x + b.width - ax],
    [-dy, ay - b.y],
    [dy, b.y + b.height - ay],
  ];
  for (const [p, q] of edges) {
    if (Math.abs(p) < EPS) {
      if (q <= 0) return false;
      continue;
    }
    const t = q / p;
    if (p < 0) {
      if (t > t1) return false;
      if (t > t0) t0 = t;
    } else {
      if (t < t0) return false;
      if (t < t1) t1 = t;
    }
  }
  return t1 - t0 > EPS;
}

export function createWorldState(rooms: readonly RoomSpec[], layout: LayoutFractions = defaultLayout()): WorldState {
  const clean = sanitizeRooms(rooms);
  if (clean.length === 0) throw new Error('world: at least one valid room is required');
  const room = primaryRoom(clean) as RoomSpec;
  return {
    clock: { remMs: 0, bioTicks: 0, slowTicks: 0 },
    rooms: clean,
    layout,
    foodCup: { food: [{ foodId: 'pellet', grams: START_FOOD_G }], debrisG: 0, contaminated: false },
    waterCup: { waterMl: START_WATER_ML, contaminated: false },
    droppings: [],
    nextDroppingId: 1,
    eggs: [],
    nextEggId: 1,
    bird: { room: room.key, x: 0, y: 0, facing: -1, mode: 'perched', surfaceId: SURFACE.perch, u: 0.5 },
    pose: neutralPose(),
    totals: { foodTakenG: 0, foodWasteG: 0, waterTakenMl: 0, rehomes: 0 },
  };
}

/**
 * Mass of a dropping on the surface at a given time, g: urates stay, the clear liquid soaks in /
 * evaporates (half-life `world.droppingLiquidHalfLifeMin`), the wet faeces dry toward their
 * solids (half-life `world.droppingFaecesDryHalfLifeH`).
 */
export function droppingMassAt(d: Dropping, simTimeMs: number): number {
  const ageMs = Math.max(0, simTimeMs - d.bornSimMs);
  const liquidLeft = Math.pow(0.5, ageMs / LIQUID_HALF_LIFE_MS);
  const faecalWaterLeft = Math.pow(0.5, ageMs / FAECES_DRY_HALF_LIFE_MS);
  const faeces = d.faecesG * (FAECES_SOLIDS_FRAC + (1 - FAECES_SOLIDS_FRAC) * faecalWaterLeft);
  return faeces + d.uratesG + d.liquidMl * liquidLeft;
}

/** How finely a way out is gone along (DIP): finer than anything solid in a room is thin. */
const PUSH_LOOK_DIP = 2;

export class World {
  readonly state: WorldState;
  geo: Geometry;
  /** Bird body length, DIP. */
  lengthDip: number;
  private hygieneCache = -1;
  private hygieneAtMs = 0;
  /** What stands around the bird that is not its own. Told from outside; only the places to stand are stored (`WorldState.places`). */
  outside: Outside = { bodies: [], perches: [], bowls: [] };
  /** The places are those of the save, and the bird has not been told yet what is there now. */
  private remembered = false;
  /** Places of the save that turned out to lie elsewhere (their surface ids); read once by `drainShifted`. */
  private shifted = new Set<string>();
  /** What left the bowls another program draws since `drainTook` was last called. Momentary. */
  private took: Took[] = [];
  /** Everything solid in the room: the branches, the bowls, the toy and the other bodies. Derived. */
  private solids: Solid[] = [];
  private reachFor: { len: number; lists: Reach[][] } | null = null;

  constructor(state: WorldState, lengthDip: number) {
    this.state = state;
    this.lengthDip = lengthDip;
    this.geo = buildGeometry(state.rooms, state.layout, lengthDip);
    this.rebuildSolids();
    if (Array.isArray(state.places)) {
      this.setOutside([], state.places);
      this.remembered = true;
    }
  }

  /* ------------------------------ geometry ------------------------------ */

  get dipPerM(): number {
    return this.lengthDip / BODY_LENGTH_M;
  }

  /** Body centre above the feet contact point, DIP. */
  get centreHeight(): number {
    return CENTRE_HEIGHT * this.lengthDip;
  }

  /**
   * How far the feet of a standing bird reach to either side of its foot point, DIP: the two feet apart
   * and their toes (`world.feetHalfLen`, the feet's rectangle in body.ts). What it stands on is found
   * under that span, not under one point (§199).
   */
  get feetHalf(): number {
    return FEET_HALF * this.lengthDip;
  }

  surface(id: string | null): Surface | undefined {
    return id === null ? undefined : this.geo.byId[id];
  }

  spot(name: SpotName): Target {
    return this.geo.spots[name];
  }

  /** Room coordinates of the point at fraction `u` of a surface (the roost when the id is unknown). */
  point(surfaceId: string, u: number): { x: number; y: number } {
    const s = this.geo.byId[surfaceId] ?? (this.geo.byId[SURFACE.perch] as Surface);
    return { x: s.x0 + (s.x1 - s.x0) * u, y: s.y0 + (s.y1 - s.y0) * u };
  }

  uAt(surfaceId: string, x: number): number {
    const s = this.geo.byId[surfaceId];
    return s ? uAtX(s, x) : 0;
  }

  /** Fraction along a surface for a room point (uses y on the vertical pole, x elsewhere). */
  uAtPoint(surfaceId: string, x: number, y: number): number {
    const s = this.geo.byId[surfaceId];
    if (!s) return 0;
    if (s.kind !== 'pole') return uAtX(s, x);
    const span = s.y1 - s.y0;
    if (Math.abs(span) < EPS) return 0;
    const u = (y - s.y0) / span;
    return u < 0 ? 0 : u > 1 ? 1 : u;
  }

  modeOn(surfaceId: string): BirdMode {
    const kind = this.geo.byId[surfaceId]?.kind;
    return kind === 'ground' ? 'ground' : kind === 'pole' ? 'climbing' : 'perched';
  }

  /** Puts the bird on a surface point at once (creation, rehome, relayout). */
  placeBird(surfaceId: string, u: number, facing?: 1 | -1): void {
    const bird = this.state.bird;
    const id = this.geo.byId[surfaceId] ? surfaceId : SURFACE.perch;
    const p = this.point(id, u);
    bird.room = this.geo.room.key;
    bird.surfaceId = id;
    bird.u = u;
    bird.x = p.x;
    bird.y = p.y;
    bird.mode = this.modeOn(id);
    // Put there, the bird stands at rest the way it is put (or the way it faced).
    if (facing) settleYaw(bird, facing);
    else if (bird.heading === undefined) settleYaw(bird, bird.facing);
  }

  /** Cross-section radius of a surface in body lengths (0: flat, or no such surface). */
  radiusLenOf(surfaceId: string | null): number {
    const f = surfaceId === null ? undefined : this.geo.byId[surfaceId];
    return f ? f.radiusDip / this.lengthDip : 0;
  }

  /** The way the body of a bird is turned (world/bodyYaw.ts). */
  private headingOf(b: BirdPlace): number {
    return b.heading ?? headingGoal(b.mode, b.facing, b.toBowl ?? false);
  }

  /** How far the feet at `at` have to go along x for the hip to be out of the bowls (`hipOut`); 0: it is in none. Not of the bowl it stands on the rim of. */
  private hipOutOfBowls(at: { x: number; y: number; on: string }, heading: number): number {
    let most = 0;
    const hollow = this.inHollow(at.on, 'perched');
    for (const solid of this.solids) {
      const b = solid.cup ? solid : solid.mouth;
      if (!b || solid.name === at.on || !meets(solid, hollow)) continue;
      const out = hipOut(at.x, at.y, heading, this.lengthDip, b.x + b.width / 2, b.width / 2, b.y, b.y + b.height);
      if (Math.abs(out) > Math.abs(most)) most = out;
    }
    return most;
  }

  /** On its feet: a step along what the bird stands on would take its hip into a bowl, or farther into one (§278). */
  hipMeets(from: BodyAt, to: BodyAt): boolean {
    if (from.mode !== 'perched' || to.mode !== 'perched' || typeof from.on !== 'string' || from.on !== to.on || !this.geo.byId[from.on]) return false;
    const turned = this.headingOf(this.state.bird);
    const then = Math.abs(this.hipOutOfBowls({ x: to.x, y: to.y, on: from.on }, turned));
    return then > 0 && then > Math.abs(this.hipOutOfBowls({ x: from.x, y: from.y, on: from.on }, turned)) + EPS;
  }

  /**
   * Where a bird that comes to stand at `u` of a surface, turned to `heading`, comes to: that very place, or
   * the point nearest it along the surface where its hip meets the bowl that would be in it there (§278).
   * Where the surface leaves no such point, that very place.
   */
  hipStop(surfaceId: string, u: number, heading: number): number {
    const s = this.geo.byId[surfaceId];
    if (!s || s.kind === 'pole') return u;
    let to = u;
    // On a sloping branch the height changes with the place: a few rounds find the point.
    for (let i = 0; i < 4; i++) {
      const p = this.point(surfaceId, to);
      const out = this.hipOutOfBowls({ x: p.x, y: p.y, on: surfaceId }, heading);
      if (out === 0) return to;
      const x = p.x + out + Math.sign(out) * HIP_TOUCH_DIP;
      if (x < Math.min(s.x0, s.x1) || x > Math.max(s.x0, s.x1)) return u;
      to = uAtX(s, x);
    }
    return u;
  }

  /**
   * The body's own movements that run on by themselves for `h` seconds: its turn (world/bodyYaw.ts). The
   * hip sweeps round behind the feet, and a bowl is solid for it (§278): where it meets the steel, the
   * steel pushes the body along what it stands on. A bird turns by stepping round, so its feet are put
   * down under the body where that has come to, `most` DIP in this time at the farthest; the turn gets on no
   * farther than the hip has room then. `most` 0: the feet hold fast. Gives how far the feet were moved, and
   * whether the steel (with no room to be pushed to) kept the body from turning on.
   */
  advanceBody(h: number, most = 0): { moved: number; stopped: boolean } {
    const bird = this.state.bird;
    const was = this.headingOf(bird);
    advanceYaw(bird, this.radiusLenOf(bird.surfaceId), h);
    const done = { moved: 0, stopped: false };
    const id = bird.surfaceId;
    if (id === null || bird.mode !== 'perched') return done;
    const at = (): number => this.hipOutOfBowls({ x: bird.x, y: bird.y, on: id }, this.headingOf(bird));
    const out = at();
    if (out === 0) return done;
    const s = this.geo.byId[id];
    if (s && s.kind !== 'pole' && most > 0) {
      const u = uAtX(s, bird.x + Math.sign(out) * Math.min(most, Math.abs(out) + HIP_TOUCH_DIP));
      const p = this.point(id, u);
      const from = { x: bird.x, y: bird.y, mode: bird.mode, on: id };
      if (!this.deeper(from, { x: p.x, y: p.y, mode: bird.mode, on: id })) {
        done.moved = p.x - bird.x;
        this.feetShift(p);
        bird.x = p.x;
        bird.y = p.y;
        bird.u = u;
      }
    }
    // No deeper than it would be there turned as it was: the turn is held at the steel.
    const kept = Math.abs(this.hipOutOfBowls({ x: bird.x, y: bird.y, on: id }, was));
    const turned = this.headingOf(bird);
    if (turned !== was && Math.abs(at()) > kept) {
      let lo = 0;
      let hi = 1;
      for (let i = 0; i < HIP_ROUNDS; i++) {
        const k = (lo + hi) / 2;
        if (Math.abs(this.hipOutOfBowls({ x: bird.x, y: bird.y, on: id }, was + (turned - was) * k)) > kept) hi = k;
        else lo = k;
      }
      bird.heading = was + (turned - was) * lo;
      bird.headingV = h > 0 ? (bird.heading - was) / h : 0;
      bird.facing = bird.heading < Math.PI / 2 ? 1 : -1;
      done.stopped = done.moved === 0;
    }
    return done;
  }

  /** The feet are pushed to `p` by the world: a body that is still coming after them (world/footing.ts) is not carried along. */
  feetShift(p: { x: number; y: number }): void {
    const b = this.state.bird;
    if (b.lag) b.lag = { ...b.lag, x: b.lag.x + b.x - p.x, y: b.lag.y + b.y - p.y };
  }

  placeBirdHome(): void {
    const home = this.freeTarget(this.spot('home')) ?? this.spot('home');
    delete this.state.bird.lag;
    this.placeBird(home.surfaceId, home.u, -1);
  }

  /* ------------------------------ what is around ------------------------------ */

  /**
   * Takes in what is around the bird now. Bodies and branches that are not whole numbers, lie
   * outside the room or are too short to stand on are left out. Returns true when the places
   * to stand have changed.
   */
  setOutside(bodies: readonly OutsideBody[], perches: readonly OutsidePerch[], bowls: readonly OutsideBowl[] = []): boolean {
    const room = this.geo.room;
    const outB: OutsideBody[] = [];
    for (const b of Array.isArray(bodies) ? bodies : []) {
      const id = idOf(b?.id);
      if (id === null || !fin(b.x, b.y, b.width, b.height) || !(b.width > 0) || !(b.height > 0)) continue;
      if (b.x > room.widthDip || b.y > room.heightDip || b.x + b.width < 0 || b.y + b.height < 0) continue;
      if (outB.length >= OUTSIDE_MAX) continue;
      const kept: OutsideBody = { id, x: b.x, y: b.y, width: b.width, height: b.height };
      if (b.thing === true) kept.thing = true;
      else if (b.part === true) kept.part = true;
      else if (b.solid === false) kept.solid = false;
      if (b.hollow === true) kept.hollow = true;
      outB.push(kept);
    }
    const outP: OutsidePerch[] = [];
    const minLen = OUTSIDE_PERCH_MIN * this.lengthDip;
    for (const p of Array.isArray(perches) ? perches : []) {
      const id = idOf(p?.id);
      if (id === null || !fin(p.x0, p.y0, p.x1, p.y1) || outP.some((q) => q.id === id)) continue;
      const part = p.hollow === 'entrance' || p.hollow === 'floor' || p.hollow === 'wall' || p.hollow === 'bough' ? p.hollow : undefined;
      // The inner face of the front wall is climbed from the rim down: given top first, upright.
      const upright = part === 'wall';
      const flip = upright ? p.y1 < p.y0 : p.x1 < p.x0;
      const x0 = flip ? p.x1 : p.x0;
      const y0 = flip ? p.y1 : p.y0;
      const x1 = flip ? p.x0 : p.x1;
      const y1 = flip ? p.y0 : p.y1;
      // The wall may be as short as the step from a sill down onto the bedding.
      if ((upright ? !(y1 - y0 > 0) : x1 - x0 < minLen) || Math.min(x0, x1) < 0 || Math.max(x0, x1) > room.widthDip || Math.min(y0, y1) < 0 || Math.max(y0, y1) > room.heightDip) continue;
      if (outP.length < OUTSIDE_MAX) outP.push(part ? { id, x0, y0, x1, y1, hollow: part } : { id, x0, y0, x1, y1 });
    }
    // The inside of a hollow is a place only with the way into it: the rim, the wall and the floor
    // together (one of each; a branch in it at most one), or none of the inside.
    const count = (part: string): number => outP.filter((p) => p.hollow === part).length;
    if (count('entrance') !== 1 || count('wall') !== 1 || count('floor') !== 1 || count('bough') > 1) {
      for (let i = outP.length - 1; i >= 0; i--) {
        const part = outP[i]?.hollow;
        if (part === 'wall' || part === 'floor' || part === 'bough') outP.splice(i, 1);
      }
    }
    const key = (list: readonly OutsidePerch[]): string => list.map((p) => `${p.id}:${p.x0}:${p.y0}:${p.x1}:${p.y1}:${p.hollow ?? ''}`).join('|');
    const changed = key(outP) !== key(this.outside.perches);
    const outW: OutsideBowl[] = [];
    for (const w of Array.isArray(bowls) ? bowls : []) {
      const id = idOf(w?.id);
      if (id === null || (w.kind !== 'food' && w.kind !== 'water') || !fin(w.x, w.rimY, w.half, w.depth) || !(w.half > 0) || !(w.depth > 0)) continue;
      if (w.x < 0 || w.x > room.widthDip || w.rimY < 0 || w.rimY > room.heightDip || outW.some((q) => q.id === id) || outW.length >= OUTSIDE_MAX) continue;
      const contentY = fin(w.contentY) ? Math.min(w.rimY + w.depth, w.contentY as number) : null;
      const kept: OutsideBowl = { id, kind: w.kind, x: w.x, rimY: w.rimY, half: w.half, depth: w.depth, contentY, available: fin(w.available) && w.available > 0 ? w.available : 0 };
      const foodId = idOf(w.foodId);
      if (w.kind === 'food' && foodId !== null) kept.foodId = foodId;
      outW.push(kept);
    }
    if (this.remembered) {
      this.remembered = false;
      const now = new Map(outP.map((p) => [p.id, key([p])]));
      for (const p of this.outside.perches) if (now.has(p.id) && now.get(p.id) !== key([p])) this.shifted.add(OUTSIDE_PREFIX + p.id);
    }
    this.outside = { bodies: outB, perches: outP, bowls: outW };
    if (outP.length > 0) this.state.places = outP;
    else delete this.state.places;
    this.glide = null;
    if (changed) this.mergeOutside();
    this.rebuildSolids();
    this.dropFromOutside();
    return changed;
  }

  /**
   * The places the save held that lie elsewhere now that the bird has been told: nobody saw them move, so
   * they carried nothing with them. Given once.
   */
  drainShifted(): ReadonlySet<string> {
    const was = this.shifted;
    if (was.size > 0) this.shifted = new Set();
    return was;
  }

  /** True when the surface passes through the point its feet are at (then `u` is where on it). */
  underFeet(surfaceId: string, x: number, y: number): { u: number } | null {
    if (!this.geo.byId[surfaceId]) return null;
    const u = this.uAtPoint(surfaceId, x, y);
    const p = this.point(surfaceId, u);
    return Math.abs(p.x - x) < 1e-6 && Math.abs(p.y - y) < 1e-6 ? { u } : null;
  }

  /** Bodies around the bird on their way from where they were last seen to where they were seen now. */
  private glide: { from: OutsideBody[]; to: OutsideBody[]; t: number; overS: number } | null = null;

  /**
   * Takes in what is around the bird now, as `setOutside`, but a body that was there before comes to its
   * new place over `overS` seconds: it is seen only now and then (`HABITAT_READ_MS`), and between two
   * looks it moved, it did not jump. (Until 23 Dec 2026 it stood at its new place at once, up to some
   * tens of DIP on: a bird in flight beside it lost all its speed in one step.) Branches and bowls, and
   * a body not seen before, are there at once.
   */
  moveOutside(bodies: readonly OutsideBody[], perches: readonly OutsidePerch[], bowls: readonly OutsideBowl[], overS: number): boolean {
    const was = new Map(this.outside.bodies.map((b) => [b.id, b]));
    const changed = this.setOutside(bodies, perches, bowls);
    const to = this.outside.bodies;
    const from = to.map((b) => was.get(b.id) ?? b);
    const moved = to.some((b, i) => {
      const a = from[i] as OutsideBody;
      return a.x !== b.x || a.y !== b.y || a.width !== b.width || a.height !== b.height;
    });
    if (!moved || !(overS > 0)) return changed;
    this.glide = { from, to, t: 0, overS };
    this.advanceOutside(0);
    return changed;
  }

  /** The bodies around the bird go on for `h` seconds to where they were seen, and stand there. */
  advanceOutside(h: number): void {
    const g = this.glide;
    if (g === null) return;
    const there = g.t >= g.overS - 1e-9;
    g.t += h;
    // Not seen again for as long as it took to come here: it stands.
    if (g.t >= 2 * g.overS - 1e-9) this.glide = null;
    if (there) return;
    this.outside.bodies = this.gliding(g, Math.min(g.t, g.overS));
    this.rebuildSolids();
  }

  /** Where the bodies of a glide are `t` seconds after it began; past its end they go on as they went. */
  private gliding(g: { from: OutsideBody[]; to: OutsideBody[]; overS: number }, t: number): OutsideBody[] {
    const k = Math.abs(t - g.overS) < 1e-9 ? 1 : t / g.overS;
    const at = (a: number, b: number, u: number): number => (u === 1 ? b : a + (b - a) * u);
    const size = Math.min(1, k);
    return g.to.map((b, i) => {
      const a = g.from[i] as OutsideBody;
      return { ...b, x: at(a.x, b.x, k), y: at(a.y, b.y, k), width: at(a.width, b.width, size), height: at(a.height, b.height, size) };
    });
  }

  /** What `ask` finds with the bodies around the bird where they will be `s` seconds from now, going on as they go. */
  whenIn<T>(s: number, ask: () => T): T {
    const g = this.glide;
    if (g === null || !(s > 0)) return ask();
    const now = this.outside.bodies;
    const solids = this.solids;
    const laid = this.solidsLaid;
    this.outside.bodies = this.gliding(g, Math.min(g.t, g.overS) + s);
    this.rebuildSolids();
    try {
      return ask();
    } finally {
      this.outside.bodies = now;
      this.solids = solids;
      this.solidsLaid = laid;
    }
  }

  /** The branches another program draws become places to stand beside the bird's own. */
  private mergeOutside(): void {
    const geo = this.geo;
    geo.surfaces = geo.surfaces.filter((f) => !f.outside);
    for (const id of Object.keys(geo.byId)) if (geo.byId[id]?.outside) delete geo.byId[id];
    const own = geo.byId[SURFACE.perch];
    for (const p of this.outside.perches) {
      // The floor of the hollow is walked on, the inner face of its front wall climbed; the rim of
      // its hole is held like a branch (its wood is taken to be as thick as the bird's own branch).
      const kind = p.hollow === 'floor' ? 'ground' : p.hollow === 'wall' ? 'pole' : 'perch';
      const f: Surface = {
        id: OUTSIDE_PREFIX + p.id,
        room: geo.room.key,
        kind,
        x0: p.x0,
        y0: p.y0,
        x1: p.x1,
        y1: p.y1,
        radiusDip: kind === 'perch' && own ? own.radiusDip : 0,
        perchable: kind === 'perch',
        climbable: kind === 'pole',
        roost: false,
        outside: true,
      };
      if (p.hollow) f.hollow = p.hollow;
      geo.surfaces.push(f);
      geo.byId[f.id] = f;
    }
  }

  /**
   * The solid things of the room, from its furniture and from what is around: every branch
   * (a sloping one in pieces, each reaching up to the lower of its two ends, so a body on the
   * branch is never inside the wood under it), the two bowls, the toy, and the bodies told
   * from outside.
   */
  /** Counts the times what is solid was laid out anew (a beak's reach found before holds only for the same). */
  solidsLaid = 0;

  private rebuildSolids(): void {
    this.solidsLaid += 1;
    const out: Solid[] = [];
    const piece = Math.max(1, ROD_PIECE * this.lengthDip);
    for (const f of this.geo.surfaces) {
      // The rim of the nest's hole is the edge of its front wall, behind the plane the birds move
      // in (like the wall), not wood standing in that plane: a body in front of it is not in it.
      // A branch across the cavity is wood inside the hollow.
      if (f.kind !== 'perch' || f.hollow === 'entrance') continue;
      const depth = f.hollow === 'bough' ? 'hollow' : 'room';
      const n = Math.abs(f.y1 - f.y0) < EPS ? 1 : Math.max(1, Math.ceil(Math.abs(f.x1 - f.x0) / piece));
      for (let i = 0; i < n; i++) {
        const xa = f.x0 + ((f.x1 - f.x0) * i) / n;
        const xb = f.x0 + ((f.x1 - f.x0) * (i + 1)) / n;
        const ya = f.y0 + ((f.y1 - f.y0) * i) / n;
        const yb = f.y0 + ((f.y1 - f.y0) * (i + 1)) / n;
        out.push({ x: Math.min(xa, xb), y: Math.max(ya, yb), width: Math.abs(xb - xa), height: 2 * f.radiusDip, bird: false, surfaceId: f.id, depth });
      }
    }
    for (const p of this.geo.props) {
      if (p.kind !== 'foodCup' && p.kind !== 'waterCup' && p.kind !== 'toy') continue;
      if (!(p.widthDip > 0) || !(p.heightDip > 0)) continue;
      out.push({ x: p.x - p.widthDip / 2, y: p.y - p.heightDip, width: p.widthDip, height: p.heightDip, bird: false, depth: 'room', ...(p.kind === 'toy' ? { name: p.id } : { cup: true as const, name: p.kind === 'foodCup' ? SURFACE.rimFood : SURFACE.rimWater }) });
    }
    for (const b of this.outside.bodies) {
      // The whole outline of a bird whose parts are given apart is seen, not solid: its parts are.
      if (b.solid === false) continue;
      const bird = b.thing !== true;
      // A wall of the hollow, or a bird said to be in it, is behind the front wall; a thing not
      // said to be is in the room; a bird not said to be in it may be either (it is solid both ways).
      const bowl = bird ? undefined : (this.outside.bowls ?? []).find((w) => w.id === b.id);
      out.push({ x: b.x, y: b.y, width: b.width, height: b.height, bird, ...(bird ? {} : { name: OUTSIDE_PREFIX + b.id }), depth: b.hollow === true ? 'hollow' : bird ? 'either' : 'room', ...(bowl ? { mouth: { x: bowl.x - bowl.half, y: bowl.rimY, width: 2 * bowl.half, height: bowl.depth } } : {}) });
    }
    // The side walls of the room. A body keeps as clear of a wall as of another bird: it needs
    // the room to turn round and to spread its wings (hence `bird`).
    const room = this.geo.room;
    const far = 8 * room.heightDip;
    out.push({ x: -room.widthDip, y: -far, width: room.widthDip, height: 2 * far, bird: true, depth: 'room' });
    out.push({ x: room.widthDip, y: -far, width: room.widthDip, height: 2 * far, bird: true, depth: 'room' });
    this.solids = out;
  }

  /**
   * True when a body on `on` is inside the nest hollow: standing on its floor or holding on to
   * the inner face of its front wall. A body in the air is in the room (there is no room to fly
   * inside a hollow), and so is one on the rim of the hole.
   */
  inHollow(on: On, mode: BirdMode): boolean {
    if (mode === 'flying' || on === null) return false;
    const ids = typeof on === 'string' ? [on] : on;
    return ids.some((id) => {
      if (id === IN_HOLLOW) return true;
      const part = id === null ? undefined : this.geo.byId[id]?.hollow;
      return part === 'floor' || part === 'wall' || part === 'bough';
    });
  }

  /** True when the surface lies inside the nest hollow (its floor, the inner face of its front wall, a branch across it). */
  hollowSurface(surfaceId: string | null): boolean {
    return this.inHollow(surfaceId, 'perched');
  }

  /** The rectangles of this bird's body against another bird or against a thing, standing or flying. */
  private reach(flying: boolean, bird: boolean): Reach[] {
    if (this.reachFor === null || this.reachFor.len !== this.lengthDip) {
      const len = this.lengthDip;
      this.reachFor = { len, lists: [reaches(false, false, len), reaches(false, true, len), reaches(true, false, len), reaches(true, true, len)] };
    }
    return this.reachFor.lists[(flying ? 2 : 0) + (bird ? 1 : 0)] as Reach[];
  }

  /**
   * True when a body at this place (feet point, or the body's middle while flying) would be
   * inside something solid. `on`: the surface it stands on there, whose own wood is under its
   * feet and not in its way. `thingsOnly`: only wood and bowls count, not other birds' bodies
   * and not the walls.
   */
  bodyBlocked(x: number, y: number, mode: BirdMode, on: On = null, thingsOnly = false, facing: 1 | -1 = this.state.bird.facing): boolean {
    const flying = mode === 'flying';
    const hollow = this.inHollow(on, mode);
    for (const solid of this.solids) {
      if (thingsOnly && solid.bird) continue;
      if (!meets(solid, hollow)) continue;
      if (!flying && isOn(on, solid.surfaceId)) continue;
      for (const r of this.reach(flying, solid.bird)) {
        const s = spanOf(r, facing);
        if (boxesOverlap({ x: x - s.left, y: y - r.lift - r.up, width: s.left + s.right, height: r.up + r.down }, solid)) return true;
      }
    }
    return false;
  }

  /**
   * The first surface a body coming straight down at `x` sets its feet on while its feet go
   * from `from` down to `to` (room DIP; down is larger): the top of a branch, a perch, a rim,
   * the tray or the ground under it. Null: none in that stretch. The pole is not stood on from
   * above, and what lies inside the nest hollow is behind its front wall. The feet are not a point:
   * a surface is under them where it lies under any of their span (`feetHalf`), and the place on it
   * is the one nearest `x` (§199: until 22 Dec 2026 only the point under the middle was looked at,
   * and a bird coming down with its middle 1 DIP past the end of its bowl's rim, the rim under its
   * feet, was held there in the air for 3.5 s: escapeFlight, seed 51).
   */
  supportUnder(x: number, from: number, to: number, half: number = this.feetHalf): { surfaceId: string; u: number; y: number } | null {
    let best: { surfaceId: string; u: number; y: number } | null = null;
    for (const s of this.geo.surfaces) {
      if (s.kind === 'pole' || (s.hollow !== undefined && s.hollow !== 'entrance')) continue;
      if (x + half < Math.min(s.x0, s.x1) || x - half > Math.max(s.x0, s.x1)) continue;
      const u = uAtX(s, x);
      const y = s.y0 + (s.y1 - s.y0) * u;
      if (y < from - EPS || y > to + EPS) continue;
      if (best === null || y < best.y) best = { surfaceId: s.id, u, y };
    }
    return best;
  }

  /**
   * True when a step of the body, from how it is to how it would be, would take it further inside
   * some solid than it is: a step from one place to another, or from one body to another (from
   * the standing body to the body in the air, wings spread, as it lifts off). How far a body is
   * inside a solid is how much of its rectangles lies in it (their area). Solids are solid each
   * on its own: a body may not come into one it is not in, nor go deeper into one it is in (it
   * was put there, or the other came onto it); it may stay as deep or come out. The wood under its
   * feet where it is, or where it steps, is not in its way (it walks along it, or lifts off it).
   * Out of everything, this is `bodyBlocked` of the body it would be. (18 Dec 2026: before, a
   * body inside any one solid was let through all of them, and wings could open inside another
   * bird.)
   */
  deeper(from: BodyAt, to: BodyAt, facing: 1 | -1 = this.state.bird.facing, outByAir = false, pushed = false): boolean {
    if (this.hipMeets(from, to)) return true;
    // The pieces of one branch (one surface) are one solid: how deep the body is in it is the
    // shortest way out of all the pieces it is in at once.
    const into = new Map<Solid | string, { to: Exits | null; from: Exits | null }>();
    for (const solid of this.solids) {
      if (from.mode !== 'flying' && isOn(from.on, solid.surfaceId)) continue;
      if (to.mode !== 'flying' && isOn(to.on, solid.surfaceId)) continue;
      const t = this.exitsOf(solid, to, facing);
      const f = this.exitsOf(solid, from, facing);
      if (t === null && f === null) continue;
      const key = solid.surfaceId ?? solid;
      const g = into.get(key) ?? { to: null, from: null };
      g.to = joinExits(g.to, t);
      g.from = joinExits(g.from, f);
      into.set(key, g);
    }
    for (const g of into.values()) {
      const deep = exitDepth(g.to);
      if (!(deep > TOUCH_DIP)) continue;
      const was = exitDepth(g.from);
      // `outByAir` (lift-off): a body that stands inside a solid already gets out of it by air;
      // its wings are in it anyway (as `wingsClear` has it).
      if (outByAir && was > 0) continue;
      // `pushed`: the world pushes the body out of what it is in; it may only not come into another.
      if (pushed && was > 0) continue;
      if (was === 0 || deep > was * (1 + 1e-9)) return true;
    }
    return false;
  }

  /**
   * How deep a body is inside one solid: the shortest way out of it, along x or y, that takes all
   * its rectangles that are in it out at once (DIP), and that way as a unit step (dx, dy). Depth 0
   * when none is in it. `side`: only to the left or the right. (18 Dec 2026: before, the area of
   * the overlap; a body could not leave a solid by a way that, for a while, covered more of it.)
   */
  exitOf(solid: Solid, b: BodyAt, facing: 1 | -1, side = false): { depth: number; dx: number; dy: number } {
    const e = this.exitsOf(solid, b, facing);
    if (e === null) return NO_EXIT;
    let best = { depth: e.left, dx: -1, dy: 0 };
    if (e.right < best.depth) best = { depth: e.right, dx: 1, dy: 0 };
    if (!side && e.up < best.depth) best = { depth: e.up, dx: 0, dy: -1 };
    if (!side && e.down < best.depth) best = { depth: e.down, dx: 0, dy: 1 };
    return best;
  }

  /** How far a body has to go to the left, right, up or down to be out of one solid; null when it is not in it. */
  private exitsOf(solid: Solid, b: BodyAt, facing: 1 | -1): { left: number; right: number; up: number; down: number } | null {
    if (!meets(solid, this.inHollow(b.on, b.mode))) return null;
    let left = 0;
    let right = 0;
    let up = 0;
    let down = 0;
    let any = false;
    for (const r of this.reach(b.mode === 'flying', solid.bird)) {
      // The same rectangle, to the last bit, as `bodyBlocked` meets the solid with.
      const s = spanOf(r, facing);
      const bx = b.x - s.left;
      const by = b.y - r.lift - r.up;
      const bw = s.left + s.right;
      const bh = r.up + r.down;
      const ox = Math.min(bx + bw, solid.x + solid.width) - Math.max(bx, solid.x);
      const oy = Math.min(by + bh, solid.y + solid.height) - Math.max(by, solid.y);
      if (!(ox > 0 && oy > 0)) continue;
      any = true;
      left = Math.max(left, bx + bw - solid.x);
      right = Math.max(right, solid.x + solid.width - bx);
      up = Math.max(up, by + bh - solid.y);
      down = Math.max(down, solid.y + solid.height - by);
    }
    return any ? { left, right, up, down } : null;
  }

  /** The box around all the pieces of the wood of one surface (one of them is `piece`). */
  private branchBox(id: string, piece: Solid): Solid {
    let x0 = Infinity;
    let y0 = Infinity;
    let x1 = -Infinity;
    let y1 = -Infinity;
    for (const s of this.solids) {
      if (s.surfaceId !== id) continue;
      x0 = Math.min(x0, s.x);
      y0 = Math.min(y0, s.y);
      x1 = Math.max(x1, s.x + s.width);
      y1 = Math.max(y1, s.y + s.height);
    }
    return { ...piece, x: x0, y: y0, width: x1 - x0, height: y1 - y0 };
  }

  /**
   * The shortest way out of every solid a body is in at once: for each of left, right, up and down,
   * how far it has to go that way to be in nothing at all (out of what it is in, and out of what it
   * would come into on the way out); the least of those first (`side`: left or right only). A way
   * that leaves the room is none. Null when it is in none. The wood under the feet of a body that
   * stands is not one. `birdsOnly`: only other birds' bodies and the walls. `along`: the body that
   * goes the way, when it is not `b` (a body that cannot come down: `b` is it one step lower, and
   * what it would come into on the way is measured where it is).
   */
  pushWays(b: BodyAt, facing: 1 | -1 = this.state.bird.facing, side = false, birdsOnly = false, along: BodyAt = b): { depth: number; dx: number; dy: number }[] | null {
    if (!this.inAny(b, birdsOnly, facing)) return null;
    const first = this.exitsAll(b, birdsOnly);
    if (first === null) return null;
    const room = this.geo.room;
    const start = new Set<Solid | string>();
    this.exitsAll(along, birdsOnly, start);
    const lim = room.widthDip + room.heightDip;
    const far = (dx: number, dy: number, key: 'left' | 'right' | 'up' | 'down'): number => {
      const need = first[key];
      const at = (d: number): BodyAt => ({ ...along, x: along.x + dx * d, y: along.y + dy * d });
      for (let d = 0; d < lim; d += PUSH_LOOK_DIP) {
        const next = d + PUSH_LOOK_DIP;
        const met = new Set<Solid | string>();
        const e = this.exitsAll(at(next), birdsOnly, met);
        for (const k of met) if (!start.has(k)) return Number.POSITIVE_INFINITY;
        if (e === null && next >= need) {
          // Out of everything somewhere after d: exactly where, from d.
          const was = this.exitsAll(at(d), birdsOnly);
          return Math.max(need, Math.min(next, was === null ? d : d + was[key]));
        }
      }
      return Number.POSITIVE_INFINITY;
    };
    const ways = [
      { depth: far(-1, 0, 'left'), dx: -1, dy: 0 },
      { depth: far(1, 0, 'right'), dx: 1, dy: 0 },
    ];
    if (!side) ways.push({ depth: far(0, -1, 'up'), dx: 0, dy: -1 }, { depth: far(0, 1, 'down'), dx: 0, dy: 1 });
    // Down is no way out where the feet meet the top of a surface on the way.
    const feet = b.mode === 'flying' ? b.y + this.centreHeight : b.y;
    const open = ways.filter((w) => Number.isFinite(w.depth) && (w.dy <= 0 || this.supportUnder(b.x, feet - 1e-6, feet + w.depth) === null));
    open.sort((p, q) => p.depth - q.depth);
    return open.length > 0 ? open : null;
  }

  /** For each of left, right, up and down, the farthest any solid the body is in needs it to go that way; null when it is in none. */
  private exitsAll(b: BodyAt, birdsOnly: boolean, met?: Set<Solid | string>): { left: number; right: number; up: number; down: number } | null {
    let left = 0;
    let right = 0;
    let up = 0;
    let down = 0;
    let any = false;
    const branches = new Map<string, Solid>();
    for (const solid of this.solids) {
      if (birdsOnly && !solid.bird) continue;
      if (b.mode !== 'flying' && isOn(b.on, solid.surfaceId)) continue;
      // Either way round: which way it faces does not turn the push.
      let e = joinExits(this.exitsOf(solid, b, 1), this.exitsOf(solid, b, -1));
      if (e === null) continue;
      const id = solid.surfaceId;
      if (id !== undefined) {
        // A branch in pieces: out of the whole branch, once.
        if (branches.has(id)) continue;
        const whole = this.branchBox(id, solid);
        branches.set(id, whole);
        e = joinExits(this.exitsOf(whole, b, 1), this.exitsOf(whole, b, -1)) ?? e;
      }
      met?.add(id ?? solid);
      any = true;
      left = Math.max(left, e.left);
      right = Math.max(right, e.right);
      up = Math.max(up, e.up);
      down = Math.max(down, e.down);
    }
    return any ? { left, right, up, down } : null;
  }

  /**
   * The shortest way out of everything the body is in, along x or y, whatever lies on that way: the
   * minimum translation (§199). Null when it is in nothing. `pushWays` gives the ways that are open.
   */
  shortestOut(b: BodyAt): { depth: number; dx: number; dy: number } | null {
    const e = this.exitsAll(b, false);
    if (e === null) return null;
    let best = { depth: e.left, dx: -1, dy: 0 };
    if (e.right < best.depth) best = { depth: e.right, dx: 1, dy: 0 };
    if (e.up < best.depth) best = { depth: e.up, dx: 0, dy: -1 };
    if (e.down < best.depth) best = { depth: e.down, dx: 0, dy: 1 };
    return best;
  }

  /** The shortest way out (`pushWays`); null when the body is in nothing. */
  pushOf(b: BodyAt, facing: 1 | -1 = this.state.bird.facing, side = false, birdsOnly = false): { depth: number; dx: number; dy: number } | null {
    if (!this.inAny(b, birdsOnly, facing)) return null;
    return this.pushWays(b, facing, side, birdsOnly)?.[0] ?? { depth: 0, dx: 0, dy: 0 };
  }

  /** True when the body, as it faces, is in some solid (the wood under the feet of a body that stands is not one). */
  private inAny(b: BodyAt, birdsOnly: boolean, facing: 1 | -1): boolean {
    for (const solid of this.solids) {
      if (birdsOnly && !solid.bird) continue;
      if (b.mode !== 'flying' && isOn(b.on, solid.surfaceId)) continue;
      if (exitDepth(this.exitsOf(solid, b, facing)) > TOUCH_DIP) return true;
    }
    return false;
  }

  /**
   * True when a bird standing here has room to spread its wings and lift off: its body in the
   * air, at the height it is the moment it leaves, is clear of other birds' bodies and of the
   * walls. Wood and bowls do not count (it rises off its own branch).
   */
  wingsClear(x: number, feetY: number): boolean {
    const y = feetY - this.centreHeight;
    for (const solid of this.solids) {
      // It rises into the room: what is inside the hollow is behind it.
      if (!solid.bird || !meets(solid, false)) continue;
      for (const r of this.reach(true, true)) {
        if (!boxesOverlap({ x: x - r.half, y: y - r.lift - r.up, width: 2 * r.half, height: r.up + r.down }, solid)) continue;
        // A body that is inside that other body already (put there, or the other came onto it)
        // gets out by air; its wings are in it anyway.
        let inside = false;
        for (const s of this.reach(false, true)) {
          const span = spanOf(s, this.state.bird.facing);
          if (boxesOverlap({ x: x - span.left, y: feetY - s.up, width: span.left + span.right, height: s.up + s.down }, solid)) inside = true;
        }
        if (!inside) return false;
      }
    }
    return true;
  }

  /**
   * True when a body can stand at this place whichever way it comes to face there (its tail
   * then lies on one side or the other): a place to go to. Where it stands now, and each step
   * it walks, counts only the way it faces (`bodyBlocked`), so walking up to another bird it
   * comes breast to breast with it.
   */
  standFree(x: number, y: number, mode: BirdMode, on: On = null): boolean {
    return !this.bodyBlocked(x, y, mode, on, false, 1) && !this.bodyBlocked(x, y, mode, on, false, -1);
  }

  /**
   * True when the bird can turn round where it stands to face `facing`: its tail sweeps through
   * the room on the other side, and that room has to be free of other bodies.
   */
  canTurn(facing: 1 | -1): boolean {
    const b = this.state.bird;
    if (b.mode === 'flying' || facing === (b.turnTo ?? b.facing)) return true;
    return !this.bodyBlocked(b.x, b.y, b.mode, b.surfaceId, false, facing) || this.bodyBlocked(b.x, b.y, b.mode, b.surfaceId, false, b.facing);
  }

  /** The branches whose wood a body at this place is inside (not the one it stands on). */
  woodAt(x: number, y: number, mode: BirdMode, on: On = null): string[] {
    const flying = mode === 'flying';
    const hollow = this.inHollow(on, mode);
    const out: string[] = [];
    for (const solid of this.solids) {
      if (solid.bird || solid.surfaceId === undefined || out.includes(solid.surfaceId) || (!flying && isOn(on, solid.surfaceId))) continue;
      if (!meets(solid, hollow)) continue;
      for (const r of this.reach(flying, false)) {
        if (!boxesOverlap({ x: x - r.half, y: y - r.lift - r.up, width: 2 * r.half, height: r.up + r.down }, solid)) continue;
        out.push(solid.surfaceId);
        break;
      }
    }
    return out;
  }

  /**
   * The wanted place when a body fits there. Otherwise, unless only that very place will do,
   * the nearest place on the same surface where one fits. Null: there is no room.
   */
  freeTarget(t: Target): Target | null {
    if (!this.geo.byId[t.surfaceId]) return t;
    const mode = this.modeOn(t.surfaceId);
    const fits = (u: number): boolean => {
      const p = this.point(t.surfaceId, u);
      return this.standFree(p.x, p.y, mode, t.surfaceId);
    };
    if (fits(t.u)) return t;
    if (t.exact) return null;
    for (let i = 1; i <= FREE_STEPS; i++) {
      for (const d of [-i, i]) {
        const u = t.u + d / FREE_STEPS;
        if (u >= 0 && u <= 1 && fits(u)) return { ...t, u };
      }
    }
    return null;
  }

  /**
   * True when a body moving from x0 to x1 at the height `yAt` (fraction of the way -> height
   * of the moving point) never comes to lie inside something solid. Passing above is tested
   * exactly: between the `joints` the height is either convex along the way (a bow) or goes
   * one way only (a climb, level flight, a descent), so over the stretch where the two are
   * side by side the body is lowest at the ends of that stretch or at a joint. A solid the
   * body is inside at the start does not count: it may move out of it.
   */
  private sweepClear(x0: number, x1: number, yAt: (s: number) => number, joints: readonly number[], flying: boolean, on: On): boolean {
    const dx = x1 - x0;
    const y0 = yAt(0);
    const hollow = !flying && this.inHollow(on, 'perched');
    for (const solid of this.solids) {
      if (!flying && isOn(on, solid.surfaceId)) continue;
      if (!meets(solid, hollow)) continue;
      for (const r of this.reach(flying, solid.bird)) {
        const span = spanOf(r, this.state.bird.facing);
        const left = solid.x - span.right;
        const right = solid.x + solid.width + span.left;
        const top = solid.y - r.down + r.lift;
        const bottom = solid.y + solid.height + r.up + r.lift;
        if (x0 > left && x0 < right && y0 > top && y0 < bottom) continue;
        // A body that starts nearer to it than the room a way otherwise keeps (it was stopped
        // right at it) cannot be asked for that room: it only must not go into it.
        const near = x0 > left && x0 < right && y0 > top - SWEEP_GAP && y0 < bottom + 2 * SWEEP_GAP;
        const gap = near ? 0 : SWEEP_GAP;
        let sa = 0;
        let sb = 1;
        if (Math.abs(dx) < EPS) {
          if (x0 <= left || x0 >= right) continue;
        } else {
          const p = (left - x0) / dx;
          const q = (right - x0) / dx;
          sa = Math.max(0, Math.min(p, q));
          sb = Math.min(1, Math.max(p, q));
          if (sa >= sb) continue;
        }
        let lowest = Math.max(yAt(sa), yAt(sb));
        for (const joint of joints) if (joint > sa && joint < sb) lowest = Math.max(lowest, yAt(joint));
        if (lowest <= top - gap) continue;
        // Passing below (it is above the way): looked at point by point.
        let highest = Math.min(yAt(sa), yAt(sb));
        for (let i = 1; i < PATH_SAMPLES; i++) highest = Math.min(highest, yAt(sa + ((sb - sa) * i) / PATH_SAMPLES));
        if (highest >= bottom + 2 * gap) continue;
        return false;
      }
    }
    return true;
  }

  /** True when a flight between the two body-centre points along `way` passes nothing solid. */
  pathClear(x0: number, y0: number, x1: number, y1: number, way: FlightWay): boolean {
    if (way.riseY !== undefined) {
      const { riseY, ...rest } = way;
      return this.riseClear(x0, y0, riseY) && this.pathClear(x0, riseY, x1, y1, rest);
    }
    const joints = way.a !== undefined && way.b !== undefined ? [way.a, way.b] : [];
    return this.sweepClear(x0, x1, (s) => flightY(y0, y1, s, way), joints, true, null);
  }

  /**
   * True when a body can go between the two feet points without meeting anything solid: along
   * the straight line on the surface `on`.
   */
  walkClear(x0: number, y0: number, x1: number, y1: number, on: On): boolean {
    return this.sweepClear(x0, x1, (s) => y0 + (y1 - y0) * s, [], false, on);
  }

  /** The hop between the two feet points, from the surface `fromId` onto `toId` (hop.ts). */
  hopOf(x0: number, y0: number, x1: number, y1: number, fromId: string | null, toId: string): HopMotion {
    const m = this.dipPerM;
    const flat = (id: string | null): boolean => id !== null && this.modeOn(id) === 'ground';
    return hopMotion(Math.abs(x1 - x0) / m, (y0 - y1) / m, this.lengthDip / m, flat(fromId), flat(toId));
  }

  /** Whether the bird's legs can hop from where it stands to the place: the push off and the landing (hop.ts). */
  legsReach(to: Target): boolean {
    const bird = this.state.bird;
    const p = this.point(to.surfaceId, to.u);
    return legsCan(this.hopOf(bird.x, bird.y, p.x, p.y, bird.surfaceId, to.surfaceId));
  }

  /**
   * True when a hop between the two feet points meets nothing solid: the body goes the way hop.ts gives,
   * and has to clear the wood it leaves and come down onto the wood it lands on from above. A hop through
   * the hole of the nest hollow (one end inside it, the other in the room) is inside the hollow for the half
   * of the way nearer its inside end and in the room for the other half.
   */
  hopClear(x0: number, y0: number, x1: number, y1: number, fromId: string | null, toId: string): boolean {
    // It comes down where its hip is clear of a bowl beside the place, and passes none with it (§278).
    const heading = headingGoal('perched', Math.abs(x1 - x0) < EPS ? (this.state.bird.turnTo ?? this.state.bird.facing) : x1 > x0 ? 1 : -1, false);
    const end = this.point(toId, this.hipStop(toId, this.uAtPoint(toId, x1, y1), heading));
    x1 = end.x;
    y1 = end.y;
    const motion = this.hopOf(x0, y0, x1, y1, fromId, toId);
    const m = this.dipPerM;
    const first = Math.abs(this.hipOutOfBowls({ x: x0, y: y0, on: fromId ?? '' }, heading));
    for (let i = 0; i <= HOP_SAMPLES; i++) {
      const at = hopAt(motion, (motion.totalS * i) / HOP_SAMPLES);
      const on = (2 * i < HOP_SAMPLES ? fromId : toId) ?? '';
      if (Math.abs(this.hipOutOfBowls({ x: x0 + Math.sign(x1 - x0) * at.x * m, y: y0 - at.y * m, on }, heading)) > first + EPS) return false;
    }
    // The body's heights along the way, against the share of the way it has gone (a hop straight up or
    // down has no way along: there against the share of its time).
    const shares: number[] = [];
    const heights: number[] = [];
    const upright = Math.abs(x1 - x0) < EPS;
    for (let i = 0; i <= HOP_SAMPLES; i++) {
      const at = hopAt(motion, (motion.totalS * i) / HOP_SAMPLES);
      const share = upright ? i / HOP_SAMPLES : at.x / motion.along;
      const y = y0 - at.y * m;
      const n = shares.length;
      // Where it does not get on (the crouch, the standing up) the lowest height counts.
      if (n > 0 && share - (shares[n - 1] as number) < EPS) heights[n - 1] = Math.max(heights[n - 1] as number, y);
      else {
        shares.push(share);
        heights.push(y);
      }
    }
    const last = shares.length - 1;
    const yAt = (s: number): number => {
      if (s <= (shares[0] as number)) return heights[0] as number;
      if (s >= (shares[last] as number)) return heights[last] as number;
      let lo = 0;
      let hi = last;
      while (hi - lo > 1) {
        const mid = (lo + hi) >> 1;
        if ((shares[mid] as number) <= s) lo = mid;
        else hi = mid;
      }
      const a = shares[lo] as number;
      const b = shares[hi] as number;
      return (heights[lo] as number) + ((heights[hi] as number) - (heights[lo] as number)) * ((s - a) / (b - a));
    };
    const fromIn = this.hollowSurface(fromId);
    const toIn = this.hollowSurface(toId);
    if (fromIn === toIn) return this.sweepClear(x0, x1, yAt, shares, false, fromIn ? IN_HOLLOW : null);
    const xm = (x0 + x1) / 2;
    const near = shares.filter((s) => s < 0.5).map((s) => 2 * s);
    const far = shares.filter((s) => s > 0.5).map((s) => 2 * s - 1);
    return this.sweepClear(x0, xm, (s) => yAt(s / 2), near, false, fromIn ? IN_HOLLOW : null) && this.sweepClear(xm, x1, (s) => yAt(0.5 + s / 2), far, false, toIn ? IN_HOLLOW : null);
  }

  /** True when a flight from the body-centre point to the target can get past what is in between. */
  flightClear(x0: number, y0: number, to: Target): boolean {
    // Inside the hollow there is no room to fly, and the way into it is through the hole on foot:
    // the front wall is between the room and everything inside.
    const bird = this.state.bird;
    if (this.inHollow(bird.surfaceId, bird.mode) || this.hollowSurface(to.surfaceId)) return false;
    // Breast to breast with another bird there is no room to open the wings and lift off.
    if (!this.wingsClear(x0, y0 + this.centreHeight)) return false;
    const d = this.point(to.surfaceId, to.u);
    const y1 = d.y - this.centreHeight;
    return this.clearFlight(x0, y0, d.x, y1, 0, Math.min(y0, y1)) !== null;
  }

  /**
   * How a flight between the two points gets past what is solid: with the plain bow of height
   * `wanted` when that is clear, else straight when that is; otherwise it climbs, flies level
   * over everything that is in the way of the straight line and comes down behind it. The
   * level stretch keeps a little room above the highest of those things when the room allows
   * it; a climb or a descent steeper than a bird flies is no way. Never higher than `highest`
   * above the upper end. Where all of these are closed and something stands so close beside the body
   * that the steepest climb does not get it over (`riseHeights`), a bird in the air first goes straight up,
   * past the lowest of their tops from which such a way opens (§18b, 22 Dec 2026: a bird that had come down
   * beside the edge of a bowl, its belly 0.3 DIP from it and lower than its rim, had no way at all and hung
   * there for good). One that stands has its feet to go aside on. Null when there is no such way.
   */
  clearFlight(x0: number, y0: number, x1: number, y1: number, wanted: number, highest: number): FlightWay | null {
    const way = this.wayFrom(x0, y0, x1, y1, wanted, highest);
    if (way !== null || Math.abs(x1 - x0) < EPS || this.state.bird.surfaceId !== null) return way;
    const ceiling = Math.min(y0, y1) - highest;
    for (const riseY of this.riseHeights(x0, y0, Math.sign(x1 - x0))) {
      if (riseY < ceiling || !this.riseClear(x0, y0, riseY)) return null;
      const rest = this.wayFrom(x0, riseY, x1, y1, wanted, Math.min(riseY, y1) - ceiling);
      if (rest !== null) return { ...rest, riseY };
    }
    return null;
  }

  /** True when the body in the air can go straight up from `y0` to `y1` at `x` and meets nothing solid. */
  private riseClear(x: number, y0: number, y1: number): boolean {
    return this.sweepClear(x, x, (s) => y0 + (y1 - y0) * s, [], true, null);
  }

  /**
   * The heights, the least rise first, at which a body in the air at (x, y) clears the top of something
   * solid beside it on the side `dir` that is too close for the steepest climb a bird flies
   * (`world.flightMaxSlopeDeg`) to get over; none higher than `flight.riseMaxLen` above it.
   */
  private riseHeights(x: number, y: number, dir: number): number[] {
    const most = y - RISE_MAX * this.lengthDip;
    const out = new Set<number>();
    for (const solid of this.solids) {
      if (!meets(solid, false)) continue;
      for (const r of this.reach(true, solid.bird)) {
        const gap = dir < 0 ? x - r.half - (solid.x + solid.width) : solid.x - (x + r.half);
        const over = solid.y - r.down - SWEEP_GAP;
        if (gap < 0 || over >= y || over < most || y >= solid.y + solid.height + r.up) continue;
        if (gap * MAX_SLOPE < y - over) out.add(over);
      }
    }
    return [...out].sort((p, q) => q - p);
  }

  /** `clearFlight` without a rise: the plain bow, the straight way, or a climb, a level stretch and a descent. */
  private wayFrom(x0: number, y0: number, x1: number, y1: number, wanted: number, highest: number): FlightWay | null {
    if (this.pathClear(x0, y0, x1, y1, { arc: wanted })) return { arc: wanted };
    if (wanted > 0 && this.pathClear(x0, y0, x1, y1, { arc: 0 })) return { arc: 0 };
    const dx = x1 - x0;
    const run = Math.abs(dx);
    if (run < EPS) return null;
    const line = (s: number): number => y0 + (y1 - y0) * s;
    let first = 1;
    let last = 0;
    let need = Math.min(y0, y1);
    for (const solid of this.solids) {
      if (!meets(solid, false)) continue;
      for (const r of this.reach(true, solid.bird)) {
        const left = solid.x - r.half;
        const right = solid.x + solid.width + r.half;
        const top = solid.y - r.down;
        const bottom = solid.y + solid.height + r.up;
        if (x0 > left && x0 < right && y0 > top && y0 < bottom) continue;
        const p = (left - x0) / dx;
        const q = (right - x0) / dx;
        const sa = Math.max(0, Math.min(p, q));
        const sb = Math.min(1, Math.max(p, q));
        if (sa >= sb) continue;
        // The straight line passes above it or below it: it is not in the way.
        if (Math.max(line(sa), line(sb)) <= top - SWEEP_GAP) continue;
        if (Math.min(line(sa), line(sb)) >= bottom + 2 * SWEEP_GAP) continue;
        first = Math.min(first, sa);
        last = Math.max(last, sb);
        need = Math.min(need, top - SWEEP_GAP);
      }
    }
    if (last <= first) return null;
    const ceiling = Math.min(y0, y1) - highest;
    for (const share of [1, 0.5, 0]) {
      const levelY = need - share * CLEAR * this.lengthDip;
      if (levelY < ceiling) continue;
      // The climb cannot be over sooner, nor the descent begin later, than the steepest way a bird flies.
      const aMin = (y0 - levelY) / (MAX_SLOPE * run);
      const bMax = 1 - (y1 - levelY) / (MAX_SLOPE * run);
      if (aMin > bMax) continue;
      const a = Math.min(bMax, Math.max(aMin, first));
      const b = Math.max(a, Math.min(bMax, last));
      const way: FlightWay = { arc: 0, a, b, levelY };
      if (this.pathClear(x0, y0, x1, y1, way)) return way;
    }
    return null;
  }

  /** Length of a flight path along `way`, DIP. */
  pathLength(x0: number, y0: number, x1: number, y1: number, way: FlightWay): number {
    let len = 0;
    let px = x0;
    let py = y0;
    for (let i = 1; i <= PATH_SAMPLES; i++) {
      const s = i / PATH_SAMPLES;
      const x = flightX(x0, x1, s, way);
      const y = flightY(y0, y1, s, way);
      len += Math.hypot(x - px, y - py);
      px = x;
      py = y;
    }
    return len;
  }

  /**
   * Rebuilds surfaces and props for new rooms and / or a new bird size. Droppings keep their
   * fraction along their surface; the caller re-seats the bird.
   */
  relayout(rooms: readonly RoomSpec[] | null, lengthDip: number): void {
    const old = this.geo;
    if (rooms) this.state.rooms = sanitizeRooms(rooms);
    this.lengthDip = lengthDip;
    this.geo = buildGeometry(this.state.rooms, this.state.layout, lengthDip);
    this.mergeOutside();
    this.rebuildSolids();
    for (const d of this.state.droppings) {
      const before = old.byId[d.surfaceId];
      if (d.fall || !before) {
        // In the air, or on a thing that is no surface: it goes on falling, or begins to, from where it is.
        d.room = this.geo.room.key;
        d.x = Math.min(this.geo.room.widthDip, Math.max(0, d.x));
        d.y = Math.min((this.geo.byId[SURFACE.ground] as Surface).y0, Math.max(0, d.y));
        d.surfaceId = '';
        d.fall ??= { vx: 0, vy: 0 };
        continue;
      }
      const after = this.geo.byId[d.surfaceId] ?? (this.geo.byId[SURFACE.ground] as Surface);
      const u = uAtX(before, d.x);
      d.room = this.geo.room.key;
      d.surfaceId = after.id;
      d.x = after.x0 + (after.x1 - after.x0) * u;
      d.y = after.y0;
    }
  }

  /**
   * After a restore: a dropping whose surface is no longer there, or no longer where the
   * dropping lies (furniture of an older layout), falls to the ground below it. Returns how
   * many moved.
   */
  settleDroppings(): number {
    const ground = this.geo.byId[SURFACE.ground] as Surface;
    let moved = 0;
    for (const d of this.state.droppings) {
      if ((d.fall && d.room === this.geo.room.key) || this.lies(d)) continue;
      delete d.fall;
      d.room = this.geo.room.key;
      d.surfaceId = ground.id;
      d.x = Math.min(ground.x1, Math.max(ground.x0, Number.isFinite(d.x) ? d.x : (ground.x0 + ground.x1) / 2));
      d.y = ground.y0;
      moved += 1;
    }
    if (moved > 0) this.invalidateHygiene();
    return moved;
  }

  /* ------------------------------ containers ------------------------------ */

  /** How full a bowl is: 0 empty .. 1 full. */
  cupFill(kind: 'food' | 'water'): number {
    const part = kind === 'food' ? this.foodTotalG() / FOOD_CAPACITY : this.state.waterCup.waterMl / WATER_CAPACITY;
    return !(part > 0) ? 0 : part > 1 ? 1 : part;
  }

  /**
   * Every bowl in the bird's room, whoever's it is: the bird's own two (their props) and the
   * bowls another program draws. Nothing here tells one from the other but where the food
   * and water in it are kept (`takeFood`, `takeWater`).
   */
  bowls(): Bowl[] {
    const out: Bowl[] = [];
    const room = this.geo.room.key;
    for (const p of this.geo.props) {
      if ((p.kind !== 'foodCup' && p.kind !== 'waterCup') || p.room !== room || !(p.heightDip > 0)) continue;
      const kind = p.kind === 'foodCup' ? 'food' : 'water';
      const rimY = p.y - p.heightDip;
      const fill = this.cupFill(kind);
      const level = cupSurfaceDepth(p.heightDip, fill);
      const contentY = fill > 0 ? rimY + level - (kind === 'food' ? foodHeapHeight(p.heightDip, fill) : 0) : null;
      const heap = fill > 0 && kind === 'food' ? foodHeapHeight(p.heightDip, fill) : 0;
      out.push({ id: p.id, kind, x: p.x, rimY, half: p.widthDip / 2, depth: p.heightDip, contentY, heap, amount: kind === 'food' ? this.foodTotalG() : this.state.waterCup.waterMl });
    }
    for (const w of this.outside.bowls ?? []) {
      out.push({ id: OUTSIDE_PREFIX + w.id, kind: w.kind, x: w.x, rimY: w.rimY, half: w.half, depth: w.depth, contentY: w.contentY, heap: 0, amount: w.available });
    }
    return out;
  }

  /**
   * The bowl of this kind that lies under the bird's beak where it stands: the bird holds on to
   * a branch (any, whoever drew it) and the middle of the bowl's mouth is ahead of it, within
   * the beak's reach. The nearest, if there are more. Null when there is none.
   */
  beakBowl(kind: 'food' | 'water'): Bowl | null {
    const bird = this.state.bird;
    if (bird.mode !== 'perched' || this.geo.byId[bird.surfaceId ?? '']?.kind !== 'perch') return null;
    let best: Bowl | null = null;
    let bestAhead = Infinity;
    for (const w of this.bowls()) {
      if (w.kind !== kind) continue;
      const ahead = this.beakAhead(bird.x, bird.y, bird.facing, w);
      if (ahead === null || ahead >= bestAhead) continue;
      best = w;
      bestAhead = ahead;
    }
    return best;
  }

  /**
   * How far ahead of feet standing at (x, y) and facing `facing` the middle of a bowl's mouth
   * lies, when the beak can get into it from there (ahead, within the reach of the beak, its
   * mouth no higher than the head and no further down than the neck stretches); else null. Body
   * geometry, the same for every bowl.
   */
  beakAhead(x: number, y: number, facing: 1 | -1, w: Bowl): number | null {
    const len = this.lengthDip;
    const ahead = (w.x - x) * facing;
    if (!(ahead > 0) || ahead > BEAK_REACH_MAX * len) return null;
    if (w.rimY < y - HEAD_UP * len || w.rimY > y + BEAK_REACH_DOWN * len) return null;
    // Wood in the way (16 Dec 2026): a bowl that hangs under a branch, its mouth below the top of
    // the wood, is not reached by a head above that branch; the neck would go through the wood.
    const hx = x + facing * HEAD_AHEAD * len;
    const hy = y - HEAD_UP * len;
    for (const f of this.geo.surfaces) {
      if ((f.kind !== 'perch' && f.kind !== 'pole') || (f.hollow !== undefined && f.hollow !== 'entrance')) continue;
      if (segmentsCross(hx, hy, w.x, w.rimY, f.x0, f.y0, f.x1, f.y1)) return null;
    }
    // Where the beak would take from, from these feet, is where the chain of the body gets to
    // (§172: a place the tip does not get to is no place at the bowl; the feet choose where it does).
    const take = this.takeAt(w, x, facing);
    if (!take || (this.reachFrom && !this.reachFrom({ x, y, facing }, take))) return null;
    return ahead;
  }

  /** Where the eyes are: the head of a standing bird (or of one in the air, from its centre). Room DIP. */
  eye(): { x: number; y: number } {
    const b = this.state.bird;
    const len = this.lengthDip;
    const feetY = b.surfaceId === null ? b.y + this.centreHeight : b.y;
    return { x: b.x + b.facing * HEAD_AHEAD * len, y: feetY - HEAD_UP * len };
  }

  /**
   * True when something solid stands on the straight line from (ax, ay) to (bx, by): a bowl, the
   * toy, another bird, the wood of the nest. What contains the point (`inside`, e.g. the bowl that
   * is looked into) does not count, nor do the side walls of the room, nor what is on the other
   * side of the nest's front wall. Nor do branches: a branch is a thin rod, and what hangs under it
   * hangs beside it in depth (this world is flat, the bowls are not inside the wood); two eyes on
   * the sides of the head see past it. Optics.
   */
  sightBlocked(ax: number, ay: number, bx: number, by: number, inside: { x: number; y: number } | null = null): boolean {
    const room = this.geo.room;
    const me = this.state.bird;
    const hollow = this.inHollow(me.surfaceId, me.mode);
    for (const s of this.solids) {
      if (s.width >= room.widthDip || s.surfaceId !== undefined || !meets(s, hollow)) continue;
      if (inside && inside.x >= s.x && inside.x <= s.x + s.width && inside.y >= s.y && inside.y <= s.y + s.height) continue;
      if (segmentHitsBox(ax, ay, bx, by, s)) return true;
    }
    return false;
  }

  /**
   * The point in the room the tip of the beak goes to at the bowl under the beak (`beakBowl`),
   * or null when the bird does not stand where it can reach one. `take`: the top of what is in the
   * bowl (the bottom when it is empty; just under the surface of water) where the beak of the
   * bird comes down, `world.beakDownAheadLen` ahead of its feet, or the point of it nearest that
   * (18 Dec 2026: the food and the water are in the bowl, all across it; before, the beak was
   * sent to the middle of the bowl, nearer the feet than a neck that does not fold back onto the
   * breast reaches). Null too when no point of what is in the bowl lies in the way the body is turned.
   * `look`: the middle of the bowl's mouth, for a bird that only looks in.
   */
  beakPoint(kind: 'food' | 'water', what: 'take' | 'look'): { x: number; y: number } | null {
    const w = this.beakBowl(kind);
    if (!w) return null;
    if (what === 'look') return { x: w.x, y: w.rimY };
    const bird = this.state.bird;
    return this.takeAt(w, bird.x, bird.facing);
  }

  /**
   * The take point of `beakPoint` in bowl `w` for feet standing at `footX`, facing `facing`; null when there
   * is none. The bowl is round and the body does not stand quite in the plane of the perch (24 Dec 2026, §304):
   * a tip `d` ahead of the feet is `BOWL_ASIDE * d` beside the middle of the bowl. Kept inside by its place
   * along the perch alone, a tip sent to the near or the far side of the bowl went through the wall there.
   */
  private takeAt(w: Bowl, footX: number, facing: 1 | -1): { x: number; y: number } | null {
    const kind = w.kind;
    // The bed (or the surface) is level; the food stands on it as a dome, highest in the middle.
    const bed = w.contentY === null ? w.rimY + cupSurfaceDepth(w.depth, 0) : w.contentY + w.heap;
    // The water is taken a little under its surface, where the wall has come further in (§170: the
    // point was put by the width at the surface, and lay up to 0.3 DIP inside the steel).
    const takeY = kind === 'water' && w.contentY !== null ? w.contentY + BEAK_DIP * this.lengthDip : bed;
    const inner = cupInnerHalf(w.half, w.depth, takeY - w.rimY);
    const down = footX + facing * BEAK_DOWN_AHEAD * this.lengthDip;
    // Where the way the tip can lie on (straight ahead of the feet) is inside the bowl's round at that depth.
    const t2 = BOWL_ASIDE * BOWL_ASIDE;
    const back = footX - w.x;
    const in2 = (1 + t2) * inner * inner - t2 * back * back;
    if (!(in2 >= 0)) return null;
    const mid = w.x + (t2 * back) / (1 + t2);
    const span = Math.sqrt(in2) / (1 + t2);
    const x = Math.min(mid + span, Math.max(mid - span, down));
    if (w.contentY === null) return { x, y: bed };
    if (kind === 'water') return { x, y: w.contentY + BEAK_DIP * this.lengthDip };
    return { x, y: bed - foodHeapAt(w.heap, inner > 0 ? Math.hypot(x - w.x, BOWL_ASIDE * (x - footX)) / inner : 0) };
  }

  /** What food lies in a bowl, by item (fresh objects). Empty for a bowl that is not there. */
  bowlFood(id: string): FoodPortion[] {
    if (id === PROP.foodCup) return this.state.foodCup.food.map((f) => ({ ...f }));
    const w = this.outsideBowl(id);
    return w && w.kind === 'food' && w.available > EPS ? [{ foodId: w.foodId ?? 'pellet', grams: w.available }] : [];
  }

  /**
   * The beak takes a bite of item `foodId` out of a bowl: `grams` (no more than is there), of which
   * the share `crumbShare` crumbles off. `taken` left the food, `crumbs` of it fell (in the bird's
   * own bowl they lie there as debris, eaten by no one), `held` is in the beak. In another
   * program's bowl the crumbs fall back among its food and stay that bowl's: only what is held
   * leaves it.
   */
  takeFood(id: string, foodId: string, grams: number, crumbShare = 0): { taken: number; crumbs: number; held: number } {
    const none = { taken: 0, crumbs: 0, held: 0 };
    if (!(grams > 0)) return none;
    const share = crumbShare > 0 ? Math.min(1, crumbShare) : 0;
    if (id === PROP.foodCup) {
      const cup = this.state.foodCup;
      const portion = cup.food.find((p) => p.foodId === foodId);
      if (!portion) return none;
      const taken = Math.min(grams, portion.grams);
      const crumbs = taken * share;
      portion.grams -= taken;
      cup.debrisG += crumbs;
      this.pruneFood();
      return { taken, crumbs, held: taken - crumbs };
    }
    const w = this.outsideBowl(id);
    if (!w || w.kind !== 'food' || (w.foodId ?? 'pellet') !== foodId) return none;
    const held = this.takeOutside(w, OUTSIDE_PREFIX + w.id, grams * (1 - share));
    return { taken: held, crumbs: 0, held };
  }

  /** Water leaves a bowl through the beak (no more than is there). Returns what left it. */
  takeWater(id: string, ml: number): number {
    if (!(ml > 0)) return 0;
    if (id === PROP.waterCup) {
      const cup = this.state.waterCup;
      const taken = Math.min(ml, cup.waterMl);
      cup.waterMl -= taken;
      return taken;
    }
    const w = this.outsideBowl(id);
    if (!w || w.kind !== 'water') return 0;
    return this.takeOutside(w, OUTSIDE_PREFIX + w.id, ml);
  }

  /** A morsel that had left a bowl falls from the beak back where it came from (into the bowl, or under it). */
  dropBack(id: string, grams: number): void {
    // What falls into another program's bowl is drawn there by that program, not kept here.
    if (id === PROP.foodCup && grams > 0) this.state.foodCup.debrisG += grams;
  }

  /** What left the bowls another program draws through the beak since the last call; forgotten here. */
  drainTook(): Took[] {
    const out = this.took;
    this.took = [];
    return out;
  }

  /** Another bird took this much out of the bird's own bowl of this kind (its program says so). Returns what left it. */
  takenByOther(kind: 'food' | 'water', amount: number): number {
    if (!(amount > 0)) return 0;
    if (kind === 'water') {
      const taken = Math.min(amount, this.state.waterCup.waterMl);
      this.state.waterCup.waterMl -= taken;
      return taken;
    }
    let left = amount;
    for (const p of this.state.foodCup.food) {
      const t = Math.min(left, p.grams);
      p.grams -= t;
      left -= t;
      if (left <= EPS) break;
    }
    this.pruneFood();
    return amount - Math.max(0, left);
  }

  private outsideBowl(id: string): OutsideBowl | undefined {
    if (!id.startsWith(OUTSIDE_PREFIX)) return undefined;
    const bare = id.slice(OUTSIDE_PREFIX.length);
    return (this.outside.bowls ?? []).find((w) => w.id === bare);
  }

  private takeOutside(w: OutsideBowl, id: string, amount: number): number {
    const taken = Math.min(amount, w.available);
    if (!(taken > EPS)) return 0;
    w.available -= taken;
    const last = this.took[this.took.length - 1];
    if (last && last.bowl === id) last.amount += taken;
    else this.took.push({ bowl: id, kind: w.kind, amount: taken });
    return taken;
  }

  /**
   * How deep the point (x, y) lies inside something solid that the beak can meet, DIP (0: in
   * nothing). Wood, the toy and the steel of a bowl count; the hollow of a bowl, other birds and
   * the side walls of the room do not (§170, 18 Dec 2026: the reach of the beak is solved with it,
   * and the tip kept out of what it cannot go into). `z`: how far the point is beside the plane of the
   * perch (the bowls stand in it); a bowl is round, everything else is taken to go on in depth.
   */
  solidDepth(x: number, y: number, z = 0): number {
    return this.depthIn(this.beakSolids(), x, y, z);
  }

  /** How deep in something solid, as `solidDepth`, for points within `r` DIP of (cx, cy) only (a reach solved many times over). */
  solidDepthNear(cx: number, cy: number, r: number): (x: number, y: number, z?: number) => number {
    const near = this.beakSolids().filter((s) => s.x - r <= cx && cx <= s.x + s.width + r && s.y - r <= cy && cy <= s.y + s.height + r);
    return (x, y, z = 0) => this.depthIn(near, x, y, z);
  }

  /**
   * How far the point (x, y) is at least from anything solid that `solidDepthNear` with the same
   * (cx, cy, r) counts (DIP; 0 in it or at it, Infinity: nothing of it near): the reach's way in
   * steps along it by this room (§198, 22 Dec 2026). Out of a thing's box, the box is nearer than
   * the thing; in a bowl's hollow, as cupHollowRoom.
   */
  solidRoomNear(cx: number, cy: number, r: number): (x: number, y: number, z?: number) => number {
    const near = this.beakSolids().filter((s) => s.x - r <= cx && cx <= s.x + s.width + r && s.y - r <= cy && cy <= s.y + s.height + r);
    return (x, y, z = 0) => {
      let room = Infinity;
      for (const s of near) {
        const off = s.cup ? Math.hypot(x - (s.x + s.width / 2), z) : 0;
        const dx = s.cup ? Math.max(off - s.width / 2, 0) : Math.max(s.x - x, 0, x - (s.x + s.width));
        const dy = Math.max(s.y - y, 0, y - (s.y + s.height));
        if (dx > 0 || dy > 0) {
          // No nearer than the greater of the two: a thing that far off is not measured.
          if (dx >= room || dy >= room) continue;
          const d = Math.hypot(dx, dy);
          if (d < room) room = d;
          continue;
        }
        if (!s.cup) return 0;
        const d = cupHollowRoom(s.width / 2, s.height, y - s.y, off);
        if (!(d > 0)) return 0;
        if (d < room) room = d;
      }
      return room;
    };
  }

  private beakSolids(): Solid[] {
    const b = this.state.bird;
    const hollow = this.inHollow(b.surfaceId, b.mode);
    const room = this.geo.room;
    const out: Solid[] = [];
    for (const s of this.solids) {
      if (s.bird || !(s.width < room.widthDip) || !meets(s, hollow)) continue;
      out.push(s.mouth ? { ...s, ...s.mouth, cup: true } : s);
    }
    return out;
  }

  private depthIn(solids: readonly Solid[], x: number, y: number, z: number): number {
    let deepest = 0;
    for (const s of solids) {
      if (!(x > s.x && x < s.x + s.width && y > s.y && y < s.y + s.height)) continue;
      const off = s.cup ? Math.hypot(x - (s.x + s.width / 2), z) : 0;
      if (s.cup && !(off < s.width / 2)) continue;
      let d = s.cup ? Math.min(s.width / 2 - off, y - s.y, s.y + s.height - y) : Math.min(x - s.x, s.x + s.width - x, y - s.y, s.y + s.height - y);
      if (s.cup) {
        const below = y - s.y;
        const steel = cupSteel(s.width / 2, s.height, below);
        const floor = s.height - steel.wall;
        // In the hollow: in nothing. In the wall or the bottom: as deep as the nearest face of the steel.
        if (below < floor && off < steel.inner) continue;
        const inWall = off - steel.inner;
        const inBottom = below - floor;
        d = Math.min(d, Math.max(inWall > 0 ? inWall : 0, inBottom > 0 ? inBottom : 0) || Math.min(Math.abs(inWall), Math.abs(inBottom)));
      }
      if (d > deepest) deepest = d;
    }
    return deepest;
  }

  /**
   * Whether the tip of the beak can get to a point on wood or a bowl, as the body's chain is solved
   * for it (set by the behaviour system, core/body/reachPose; §170). Unset: every point in reach.
   */
  canReach: ((x: number, y: number, facing: 1 | -1) => boolean) | null = null;

  /**
   * Whether the tip of the beak gets to the point `to` from feet standing at `stand` (the body
   * at rest, turned to it): the chain of the body solved within the video bands (§172). Set by
   * the brain; null: not asked (body geometry alone).
   */
  reachFrom: ((stand: { x: number; y: number; facing: 1 | -1 }, to: { x: number; y: number }) => boolean) | null = null;

  /**
   * The nearest solid thing in front of the bird's head that its beak can get to from where it
   * stands: a branch, a bowl, the toy, or a part of another bird's body. The point is the place
   * on that thing nearest to the head; `bird` tells whether it is another bird. Null when the
   * bird is not standing, or nothing is within reach of the beak. `facing`: as it would stand turned that way.
   *
   * What the beak gets to is the chain's answer alone (24 Dec 2026, §307). Before, a point had also to lie within
   * the reach of a bowl's middle from the head AT REST: on its own perch that ended 0.43 of a body length ahead of
   * the feet, where the tip gets to the wood from 0.44 to 0.58; the wood it could touch was never asked about.
   */
  touchPoint(facing: 1 | -1 = this.state.bird.facing): { x: number; y: number; bird: boolean } | null {
    const b = this.state.bird;
    if (b.mode !== 'perched' && b.mode !== 'ground') return null;
    const len = this.lengthDip;
    const hx = b.x + facing * HEAD_AHEAD * len;
    const hy = b.y - HEAD_UP * len;
    const reachMax = BEAK_REACH_MAX * len;
    // As high and as low as a bowl's mouth is reached for, the chain is asked; further off, and with no chain to ask, the head's distance.
    const near = (y: number, d: number): boolean => d <= reachMax || (this.canReach !== null && y >= hy && y <= b.y + BEAK_REACH_DOWN * len);
    const room = this.geo.room;
    const hollow = this.inHollow(b.surfaceId, b.mode);
    // Nearest first; a point on wood or a bowl only if the beak can get to it (§170: the nearest
    // wood the beak reaches, not one it cannot, where its tip stayed in the air).
    const found: { x: number; y: number; bird: boolean; d: number }[] = [];
    for (const s of this.solids) {
      // The side walls of the room are no thing to touch; nor is what is on the other side of the front wall.
      if (s.width >= room.widthDip || !meets(s, hollow)) continue;
      const x = Math.min(s.x + s.width, Math.max(s.x, hx));
      let y = Math.min(s.y + s.height, Math.max(s.y, hy));
      const ahead = (x - b.x) * facing;
      if (ahead <= 0 || ahead > (s.bird ? SIDE_REACH * len : reachMax)) continue;
      if (s.bird) {
        // Another bird is reached from the side, and the neck gets only so high and so low that way.
        const lo = b.y - SIDE_UP_MAX * len;
        const hi = b.y - SIDE_UP_MIN * len;
        y = Math.min(hi, Math.max(lo, y));
        if (y < s.y || y > s.y + s.height) continue;
      }
      const d = Math.hypot(x - hx, y - hy);
      if (s.bird ? d <= reachMax : near(y, d)) found.push({ x, y, bird: s.bird, d });
      if (s.bird || !this.canReach) continue;
      // Along the top of the wood, and of a bowl's rim (not over its hollow), further points the
      // beak may get to where it does not get to the nearest one.
      const t = s.cup ? cupSteel(s.width / 2, s.height, 0).wall : s.width;
      for (const [x0, x1] of s.cup ? [[s.x, s.x + t], [s.x + s.width - t, s.x + s.width]] : [[s.x, s.x + s.width]]) {
        const n = Math.max(1, Math.ceil(((x1 as number) - (x0 as number)) / TOUCH_STEP_DIP));
        for (let i = 0; i <= n; i++) {
          const px = (x0 as number) + (((x1 as number) - (x0 as number)) * i) / n;
          const ah = (px - b.x) * facing;
          const pd = Math.hypot(px - hx, s.y - hy);
          if (ah <= 0 || ah > reachMax || !near(s.y, pd) || (px === x && s.y === y)) continue;
          found.push({ x: px, y: s.y, bird: false, d: pd });
        }
      }
    }
    // The floor before a bird that stands on it is a thing to feel too (24 Dec 2026, §308).
    const floor = b.mode === 'ground' && this.canReach !== null ? this.geo.byId[b.surfaceId ?? ''] : undefined;
    if (floor && floor.kind === 'ground') {
      const n = Math.floor(reachMax / TOUCH_STEP_DIP);
      for (let i = 1; i <= n; i++) {
        const px = b.x + facing * i * TOUCH_STEP_DIP;
        if (px < floor.x0 || px > floor.x1) break;
        found.push({ x: px, y: b.y, bird: false, d: Math.hypot(px - hx, b.y - hy) });
      }
    }
    found.sort((a, b) => a.d - b.d);
    for (const p of found) if (p.bird || !this.canReach || this.canReach(p.x, p.y, facing)) return { x: p.x, y: p.y, bird: p.bird };
    return null;
  }

  /**
   * How near the body at this place comes to another bird's body: 0 when its feathers touch
   * nothing, up to 1 when the coat is pressed through (the bodies' boxes meet). Things (wood,
   * bowls) and the walls are not feathered.
   */
  featherPress(x: number, y: number, mode: BirdMode, dir: number): number {
    const coat = FEATHER_COAT * this.lengthDip;
    if (!(coat > 0) || dir === 0) return 0;
    const flying = mode === 'flying';
    const room = this.geo.room;
    const hollow = this.inHollow(this.state.bird.surfaceId, mode);
    let press = 0;
    for (const solid of this.solids) {
      if (!solid.bird || solid.width >= room.widthDip || !meets(solid, hollow)) continue;
      for (const r of this.reach(flying, true)) {
        const span = spanOf(r, this.state.bird.facing);
        const box = { x: x - span.left, y: y - r.lift - r.up, width: span.left + span.right, height: r.up + r.down };
        // The nearer ahead the other body is, the more the coat is pressed: a quarter of the coat
        // away the feathers are pressed through.
        for (let i = 1; i <= 4; i++) {
          const ahead = (coat * i) / 4;
          if (!boxesOverlap({ ...box, x: box.x + dir * ahead }, solid)) continue;
          press = Math.max(press, (5 - i) / 4);
          break;
        }
      }
    }
    return press;
  }

  foodTotalG(): number {
    let sum = 0;
    for (const p of this.state.foodCup.food) sum += p.grams;
    return sum;
  }

  /** Drops cup portions that are used up. */
  pruneFood(): void {
    const cup = this.state.foodCup;
    if (cup.food.some((p) => p.grams <= EPS)) cup.food = cup.food.filter((p) => p.grams > EPS);
  }

  /** Props with the live cup contents (fresh objects). */
  props(): Prop[] {
    const { foodCup, waterCup } = this.state;
    return this.geo.props.map((p) => {
      if (p.id === PROP.foodCup) {
        return { ...p, food: foodCup.food.map((f) => ({ ...f })), debrisG: foodCup.debrisG, contaminated: foodCup.contaminated };
      }
      if (p.id === PROP.waterCup) return { ...p, waterMl: waterCup.waterMl, contaminated: waterCup.contaminated };
      return { ...p };
    });
  }

  /* ------------------------------ droppings ------------------------------ */

  /**
   * 1 - clamp(total dropping mass / 30 g, 0, 1), with each dropping's mass as it is NOW: the
   * clear liquid soaks in and evaporates within hours and the faeces dry toward their solids
   * (see `droppingMassAt`). The stored fields keep the amounts at voiding.
   */
  hygiene(simTimeMs: number): number {
    if (this.hygieneCache < 0 || this.hygieneAtMs !== simTimeMs) {
      let mass = 0;
      for (const d of this.state.droppings) mass += droppingMassAt(d, simTimeMs);
      this.hygieneCache = 1 - Math.min(1, Math.max(0, mass / HYGIENE_FULL_G));
      this.hygieneAtMs = simTimeMs;
    }
    return this.hygieneCache;
  }

  invalidateHygiene(): void {
    this.hygieneCache = -1;
  }

  /** The vent of the bird as it stands, at rest (a grown bird's size), room DIP. */
  ventAtRest(): Leaving {
    const b = this.state.bird;
    const v = ventFrom(this.state.pose, b.mode, b.facing, b.heading ?? headingGoal(b.mode, b.facing, b.toBowl ?? false));
    return { x: b.x + v.x * this.lengthDip, y: b.y - v.y * this.lengthDip, vx: 0, vy: 0, on: b.surfaceId, mode: b.mode };
  }

  /**
   * A dropping leaves the vent from where it is, as fast as the vent moves. From there it falls (`fall`)
   * until it comes onto something. A bird on a branch sits across it, its tail over the back: what it drops falls
   * behind that branch and what hangs from it, not onto them. Inside the hollow it falls to the floor, between its walls.
   */
  addDropping(result: VoidResult, simTimeMs: number, from: Leaving = this.ventAtRest()): Dropping {
    const room = this.geo.room;
    const inside = this.inHollow(from.on, from.mode);
    const under = this.surface(from.on);
    let y = Math.max(0, from.y);
    // Crouched low on a floor the vent does not go through it.
    if (under && (under.kind === 'ground' || under.kind === 'tray')) y = Math.min(y, under.y0);
    const dropping: Dropping = {
      id: this.state.nextDroppingId++,
      room: room.key,
      x: Math.min(room.widthDip, Math.max(0, from.x)),
      y: Math.min(y, (this.geo.byId[SURFACE.ground] as Surface).y0),
      surfaceId: '',
      bornSimMs: simTimeMs,
      faecesG: result.faecesG,
      uratesG: result.uratesG,
      liquidMl: result.liquidMl,
      tint: [result.tint[0], result.tint[1], result.tint[2]],
      fall: { vx: from.vx, vy: from.vy, ...(under?.kind === 'perch' ? { past: under.id } : {}), ...(inside ? { inside: true as const } : {}) },
    };
    this.state.droppings.push(dropping);
    this.boundDroppings();
    this.invalidateHygiene();
    return dropping;
  }

  /** `h` seconds of falling, up to `endMs`, for every dropping in the air: gravity alone, until it comes onto something. */
  fallDroppings(h: number, endMs: number): void {
    for (const d of this.state.droppings) if (d.fall) this.fallOne(d, Math.min(h, (endMs - d.bornSimMs) / 1000));
  }

  private fallOne(d: Dropping, h: number): void {
    const f = d.fall;
    if (!f || !(h > 0)) return;
    const dpm = this.dipPerM;
    const n = Math.ceil(h / FALL_DT_S - 1e-9);
    const dt = h / n;
    const floor = f.inside ? this.geo.surfaces.find((s) => s.hollow === 'floor') : undefined;
    const lo = floor ? Math.min(floor.x0, floor.x1) : 0;
    const hi = floor ? Math.max(floor.x0, floor.x1) : this.geo.room.widthDip;
    // It left the bird inside a bowl (the vent below the rim): it lies in it.
    const cup = this.solids.find((s) => s.cup && !f.inside && d.x > s.x && d.x < s.x + s.width && d.y >= s.y && d.y < s.y + s.height);
    if (cup?.name !== undefined) return this.layDropping(d, d.x, cup.y, cup.name);
    for (let i = 0; i < n; i++) {
      let nx = d.x + f.vx * dt * dpm;
      let ny = d.y + (f.vy * dt + (GRAVITY * dt * dt) / 2) * dpm;
      f.vy += GRAVITY * dt;
      if (nx < lo || nx > hi) {
        nx = Math.min(hi, Math.max(lo, nx));
        f.vx = 0;
      }
      const land = ny > d.y ? this.underFalling(d, nx, ny) : null;
      if (land !== null) return this.layDropping(d, nx, land.y, land.id);
      // What it meets from the side stops it that way (it is wet: nothing comes back), and it falls on along it.
      for (const s of this.solids) {
        if (!this.inTheWay(s, f)) continue;
        if (!(nx > s.x && nx < s.x + s.width && ny > s.y && ny < s.y + s.height)) continue;
        if (d.x > s.x && d.x < s.x + s.width) {
          if (d.y > s.y && d.y < s.y + s.height) continue;
          if (d.y <= s.y) return this.layDropping(d, nx, s.y, s.surfaceId ?? s.name ?? SURFACE.ground);
          ny = s.y + s.height;
          f.vy = 0;
        } else {
          nx = d.x <= s.x ? s.x : s.x + s.width;
          f.vx = 0;
        }
      }
      d.x = nx;
      d.y = ny;
    }
  }

  /** Whether a falling dropping meets this solid: things in its own depth; not a living body, nor what it fell behind. */
  private inTheWay(s: Solid, f: NonNullable<Dropping['fall']>): boolean {
    if (s.bird || s.depth !== (f.inside ? 'hollow' : 'room')) return false;
    if (f.past === undefined) return true;
    return s.surfaceId !== f.past && !(f.past === SURFACE.perch && s.name === PROP.toy);
  }

  /** The first surface a dropping comes onto on its way down to (nx, ny): the ground, the tray, a bowl's rim, a branch. */
  private underFalling(d: Dropping, nx: number, ny: number): { id: string; y: number } | null {
    const f = d.fall as NonNullable<Dropping['fall']>;
    let best: { id: string; y: number } | null = null;
    for (const s of this.geo.surfaces) {
      if (s.kind === 'pole' || s.id === f.past) continue;
      if (f.inside ? s.hollow !== 'floor' && s.hollow !== 'bough' : s.hollow !== undefined) continue;
      if (nx < Math.min(s.x0, s.x1) || nx > Math.max(s.x0, s.x1)) continue;
      const y = s.y0 + (s.y1 - s.y0) * uAtX(s, nx);
      if (y < d.y - EPS || y > ny) continue;
      if (best === null || y < best.y) best = { id: s.id, y };
    }
    return best;
  }

  /** A dropping comes to lie. A bowl of the bird's own that catches one is contaminated. */
  private layDropping(d: Dropping, x: number, y: number, surfaceId: string): void {
    d.x = x;
    d.y = y;
    d.surfaceId = surfaceId;
    delete d.fall;
    if (surfaceId === SURFACE.rimFood) this.state.foodCup.contaminated = true;
    if (surfaceId === SURFACE.rimWater) this.state.waterCup.contaminated = true;
    this.invalidateHygiene();
  }

  /** Whether a dropping still lies on what it lay on. */
  private lies(d: Dropping): boolean {
    const s = this.geo.byId[d.surfaceId];
    if (s) return d.room === s.room && d.x >= Math.min(s.x0, s.x1) - 1e-6 && d.x <= Math.max(s.x0, s.x1) + 1e-6 && Math.abs(d.y - (s.y0 + (s.y1 - s.y0) * uAtX(s, d.x))) < 1e-6;
    return d.room === this.geo.room.key && this.solids.some((b) => b.name === d.surfaceId && Math.abs(d.y - b.y) < 1e-6 && d.x >= b.x - 1e-6 && d.x <= b.x + b.width + 1e-6);
  }

  /** What lay on a branch or a bowl told from outside falls when that goes or moves away under it. */
  private dropFromOutside(): void {
    for (const d of this.state.droppings) {
      if (d.fall || !d.surfaceId.startsWith(OUTSIDE_PREFIX) || this.lies(d)) continue;
      d.surfaceId = '';
      d.fall = { vx: 0, vy: 0 };
    }
  }

  /**
   * An egg leaves the vent (behind and above the feet, as a dropping does, without scatter) and
   * comes to rest on the first tray, cup rim or ground below it: laid on a branch it falls. A fall
   * higher than a full shell bears, or any fall of a soft shell, cracks it.
   */
  addEgg(laid: { massG: number; fertile: boolean; shellFrac: number }, simTimeMs: number): Egg {
    const bird = this.state.bird;
    const L = this.lengthDip;
    const room = this.geo.room;
    const inside = this.inHollow(bird.surfaceId, bird.mode);
    const floor = inside ? this.geo.surfaces.find((s) => s.hollow === 'floor') : undefined;
    let ventX = Math.min(room.widthDip, Math.max(0, bird.x - bird.facing * VENT_BACK * L));
    if (floor) ventX = Math.min(floor.x1, Math.max(floor.x0, ventX));
    const feetY = bird.y;
    let landing = floor ?? (this.geo.byId[SURFACE.ground] as Surface);
    let bestY = Infinity;
    for (const s of this.geo.surfaces) {
      if (s.kind !== 'ground' && s.kind !== 'tray' && s.kind !== 'rim') continue;
      if ((s.hollow === 'floor') !== inside) continue;
      if (s.y0 < feetY - 1e-6 || ventX < s.x0 || ventX > s.x1) continue;
      if (s.y0 < bestY) {
        bestY = s.y0;
        landing = s;
      }
    }
    const fall = Math.max(0, landing.y0 - feetY) / L;
    const soft = laid.shellFrac < SOFT_SHELL;
    const broken = fall > EGG_SAFE_DROP || (soft && fall > 0.02);
    const egg: Egg = {
      id: this.state.nextEggId++,
      room: room.key,
      x: ventX,
      y: landing.y0,
      surfaceId: landing.id,
      laidSimMs: simTimeMs,
      massG: laid.massG,
      fertile: laid.fertile,
      shellFrac: laid.shellFrac,
      embryoDays: 0,
      coldH: 0,
      dead: !laid.fertile || broken,
      broken,
    };
    this.state.eggs.push(egg);
    return egg;
  }

  /** Keeps the list bounded: the oldest mark absorbs the second oldest (total mass unchanged). */
  private boundDroppings(): void {
    const list = this.state.droppings;
    while (list.length > MAX_DROPPINGS) {
      const oldest = list.shift() as Dropping;
      const next = list[0] as Dropping;
      next.faecesG += oldest.faecesG;
      next.uratesG += oldest.uratesG;
      next.liquidMl += oldest.liquidMl;
    }
  }

  removeDropping(id: number): boolean {
    const list = this.state.droppings;
    const i = list.findIndex((d) => d.id === id);
    if (i < 0) return false;
    list.splice(i, 1);
    this.invalidateHygiene();
    return true;
  }

  /** Removes the droppings lying on one surface (a cup being emptied or refilled). */
  removeDroppingsOn(surfaceId: string): void {
    const list = this.state.droppings;
    if (!list.some((d) => d.surfaceId === surfaceId)) return;
    this.state.droppings = list.filter((d) => d.surfaceId !== surfaceId);
    this.invalidateHygiene();
  }

  clearDroppings(): void {
    this.state.droppings = [];
    this.invalidateHygiene();
  }
}
