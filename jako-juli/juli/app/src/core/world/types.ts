/** Persistent state of the world (JSON) and the travel / flight records shared with behaviours. */
import type { BirdMode, Dropping, Egg, FoodPortion, OutsidePerch, PoseChannels, RoomSpec } from '../types';

/** Stable ids of the generated surfaces and props (the renderer and tests refer to them). */
export const SURFACE = {
  ground: 'ground',
  perch: 'stand-perch',
  pole: 'stand-pole',
  tray: 'stand-tray',
  rimFood: 'rim-food',
  rimWater: 'rim-water',
  wallLeft: 'wall-perch-left',
  wallTop: 'wall-perch-top',
} as const;

export const PROP = {
  stand: 'stand',
  tray: 'tray',
  foodCup: 'food-cup',
  waterCup: 'water-cup',
  toy: 'toy',
} as const;

/** Layout stored as fractions of the room so it survives resolution changes. */
export interface LayoutFractions {
  /**
   * What the room is furnished with. 'perch': one perch by itself, the cups at its ends
   * and a toy under it. 'stand': the play stand (perch on a pole over a tray, standing on the
   * ground), which is not placed at present.
   */
  furniture: 'perch' | 'stand';
  /** Middle of the perch (axis of the stand), fraction of room width. */
  standU: number;
  /** Top of the single perch, fraction of room height from the top. Not used by the stand. */
  standV: number;
  /** Other perches in the room (none at present). */
  wallPerches: Array<{ id: string; u: number; v: number }>;
}

export interface BirdPlace {
  room: string;
  /** Feet contact point (body centre while flying), room DIP. */
  x: number;
  y: number;
  /** The way the body's front points along the screen; follows from `heading` (world/bodyYaw.ts). */
  facing: 1 | -1;
  mode: BirdMode;
  surfaceId: string | null;
  /** Fraction along the held surface (0 = first endpoint). Meaningful while `surfaceId` is set. */
  u: number;
  /** The body's turn in the floor plan, rad (0: right in profile, pi: left, pi/2: the viewer). Since schema 17. */
  heading?: number;
  /** How fast the body is turning, rad/s. */
  headingV?: number;
  /** The way the bird has chosen to face; the body comes round to it in its own time. */
  turnTo?: 1 | -1;
  /** It stands turned to the bowl it eats or drinks from (the end of a way to a bowl). */
  toBowl?: boolean;
  /**
   * How far the body is from where it stands over its feet, DIP, and how fast it goes, m/s (room axes, y down):
   * present while what it stands on has moved and the body is still coming after it (world/footing.ts; schema 27).
   */
  lag?: { x: number; y: number; vx: number; vy: number };
  /** The step of the feet that is turning the body now: time into it and its length, s; the angle it turns, rad. */
  turnStep?: { t: number; dur: number; angle: number } | null;
  /** The posture of a reach of the beak, while there is anything of one in the body (core/body/reachPose; §170). */
  reachPose?: { k: number; kV: number; y: number; d: number[]; dV: number[]; to?: number[] };
  /** The pose channels a reach is put on, as the body carries them (core/body/reachPose CARRY_CHANNELS; values and speeds per second). */
  reachCarry?: { x: number[]; v: number[] };
}

export interface WorldTotals {
  /** Mass removed from the food cup by the bird since creation, g. */
  foodTakenG: number;
  /** Part of the taken mass that fell as husk / crumbs / dropped items, g. */
  foodWasteG: number;
  /** Water removed from the water cup by the bird, mL. */
  waterTakenMl: number;
  rehomes: number;
}

/** Scheduler accumulators (sim ticks since the last bio / slow step, sub-tick remainder). */
export interface WorldClock {
  /** Requested sim time not yet turned into a motion tick, ms. */
  remMs: number;
  bioTicks: number;
  slowTicks: number;
}

export interface WorldState {
  clock: WorldClock;
  rooms: RoomSpec[];
  layout: LayoutFractions;
  foodCup: { food: FoodPortion[]; debrisG: number; contaminated: boolean };
  waterCup: { waterMl: number; contaminated: boolean };
  droppings: Dropping[];
  nextDroppingId: number;
  /** Eggs the bird has laid (schema 10). */
  eggs: Egg[];
  nextEggId: number;
  bird: BirdPlace;
  pose: PoseChannels;
  totals: WorldTotals;
  /**
   * Where the places to stand that another program draws were when the bird was last told of them
   * (schema 26; absent: there were none, or the save is older). A bird opened again stands on them until
   * it is told what is there now (`World.setOutside`).
   */
  places?: OutsidePerch[];
}

/** A point on a surface, optionally with the facing to adopt on arrival. */
export interface Target {
  surfaceId: string;
  u: number;
  facing?: 1 | -1;
  /** Only this very place will do (the spot from which the cup is in reach), not one beside it. */
  exact?: boolean;
}

export type LegKind = 'sidestep' | 'walk' | 'hop' | 'climb' | 'fly';

export type LegPhase = 'move' | 'preflight' | 'takeoff' | 'cruise' | 'flare' | 'touchdown' | 'runout' | 'turn';

/** One leg of a route: how to move and where it ends. It starts wherever the bird is. */
export interface Leg {
  kind: LegKind;
  /** Destination surface and fraction along it. */
  sb: string;
  ub: number;
}

/** A route in progress. The fields after `endFacing` describe the leg being executed. */
export interface Travel {
  legs: Leg[];
  index: number;
  /** Facing to adopt on arrival, 0 = keep. */
  endFacing: -1 | 0 | 1;
  /** The way ends at a bowl to eat or drink from: the body turns to the bowl (absent = false). */
  toBowl?: boolean;
  phase: LegPhase;
  /** Elapsed time and duration of the current leg phase, s. */
  t: number;
  dur: number;
  /** Leg endpoints, room DIP (body centre for a flight, feet otherwise). */
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  /** Flight only: cruise duration (s), arc height (DIP), time since take-off (s). */
  cruiseS: number;
  arcDip: number;
  airS: number;
  /** Flight only: the landing wrap is done and the feet hold the surface. */
  landed: boolean;
  /** Seconds the leg has stood still because something solid is in the way (absent = 0). */
  heldS?: number;
  /** Flight only: the share of its full speed the bird flies at while it brakes before something solid (absent = 1). */
  pace?: number;
  /** Flight only: durations (s) of its take-off and flare phases, from the speed of the body (`flightMotion`; absent in flights begun by an older version: `flight.takeoffS`, `flight.flareS`). */
  takeoffS?: number;
  flareS?: number;
  /** Flight only: begun in the air (turned back from a blocked way), not from a perch: no leg push. */
  fromAir?: boolean;
  /** Flight only: the place it flies to is gone; it brakes to rest on its way and turns from there. */
  stopping?: boolean;
  /** Flight only: seconds of this flight spent braking or held up, i.e. not spent on the way (absent = 0). */
  lagS?: number;
  /** Flight only: it has lost its speed and comes straight down where it is onto what is under it (18 Dec 2026). */
  sinking?: boolean;
  /** Flight only: the surface its feet came down on while it sank. */
  sunk?: { surfaceId: string; u: number };
  /** Flight over something solid: fractions of the way at which the climb ends and the descent begins (absent = plain bow). */
  levelFrom?: number;
  levelTo?: number;
  /** Height of that level stretch in the room, DIP (absent in a flight begun by an older version: the bow lies over the straight line). */
  levelY?: number;
  /** Flight that sets off straight up (§18b): the height in the room to which it rises before it takes its way, DIP (absent = it sets off along its way). */
  riseY?: number;
  /** Flight begun in the air only (§198): the speed along its way it sets off with, m/s (absent = 0, from rest). */
  v0Mps?: number;
  /** Flight begun in the air only (§198): the part of the body's velocity its way did not take (to the side or back), m/s, room axes; it dies away at the brake's rate. Absent = none. */
  wx?: number;
  wy?: number;
  /** Sinking only (§198): the body's velocity, m/s, room axes (y down); it comes to the sinking speed, and to rest on what is under it, at the brake's rate. Absent = straight down at the sinking speed. */
  svx?: number;
  svy?: number;
  /** Sinking: the world is pushing it, or has just pushed it, up out of wood that lies still (schema 26; absent: not). */
  outOf?: boolean;
  /** Transient (never in a save): the velocity of the body, m/s, when this travel was begun in the air from another (`beginTravel`); taken by its first flight leg and deleted. */
  uIn?: { x: number; y: number };
}
