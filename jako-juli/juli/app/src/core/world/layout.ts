/**
 * Layout: turns the room list, the stored layout fractions and the bird's body length into
 * surfaces, props and named spots. Pure; called at creation, restore, setRooms and setBirdSize.
 * Everything is placed in the primary room. The room is furnished with a single perch low over
 * the bottom edge; the play stand with its pole, tray and wall perches still exists as a set but
 * is not placed.
 */
import { P } from '../params';
import type { Prop, RoomSpec, Surface, SurfaceKind } from '../types';
import type { LayoutFractions, Target } from './types';
import { PROP, SURFACE } from './types';

const MIN_ROOM = P('world.minRoomDip');
const FIT_W = P('world.fitWidthLen');
const FIT_H = P('world.fitHeightLen');
const GROUND_INSET = P('world.groundInsetDip');
const PERCH_HEIGHT = P('world.perchHeightLen');
const PERCH_MIN_HEIGHT = P('world.perchMinHeightLen');
const PERCH_HALF = P('world.perchHalfLen');
const PERCH_RADIUS = P('world.perchRadiusLen');
const POLE_RADIUS = P('world.poleRadiusLen');
const POLE_TOP_GAP = P('world.poleTopGapLen');
const TRAY_DROP = P('world.trayDropLen');
const TRAY_HALF = P('world.trayHalfLen');
const CUP_OFFSET = P('world.cupOffsetLen');
const CUP_RIM_HALF = P('world.cupRimHalfLen');
const CUP_RIM_RISE = P('world.cupRimRiseLen');
const CUP_HEIGHT = P('world.cupHeightLen');
const FOOD_CAPACITY = P('world.foodCapacityG');
const WATER_CAPACITY = P('world.waterCapacityMl');
const EAT_SPOT = P('world.eatSpotLen');
const HOME_SPOT = P('world.homeSpotLen');
const TOY_SPOT = P('world.toySpotLen');
const TOY_HEIGHT = P('world.toyHeightLen');
const TOY_WIDTH = P('world.toyWidthLen');
const TRAY_THICK = P('world.trayThickLen');
const TRAY_BASE_DROP = P('world.trayBaseDropLen');
const WALL_HALF = P('world.wallPerchHalfLen');
const WALL_RADIUS = P('world.wallPerchRadiusLen');
const WALL_TOP_MARGIN = P('world.wallTopMarginLen');

export type SpotName = 'home' | 'eat' | 'drink' | 'toy';

export interface Geometry {
  room: RoomSpec;
  /** Furniture scale in DIP per body length (the bird length, reduced when the room is small). */
  scale: number;
  surfaces: Surface[];
  byId: Record<string, Surface>;
  /** Props without the live cup contents. */
  props: Prop[];
  spots: Record<SpotName, Target>;
  standX: number;
}

/** One perch by itself just above the bottom edge of the room, a little right of the middle. */
export function defaultLayout(): LayoutFractions {
  return { furniture: 'perch', standU: P('world.perchU'), standV: P('world.perchV'), wallPerches: [] };
}

/** The play stand at the lower right with two perches on the wall. */
export function standLayout(): LayoutFractions {
  return {
    furniture: 'stand',
    standU: P('world.standU'),
    standV: 0,
    wallPerches: [
      { id: SURFACE.wallLeft, u: P('world.wallLeftU'), v: P('world.wallLeftV') },
      { id: SURFACE.wallTop, u: P('world.wallTopU'), v: P('world.wallTopV') },
    ],
  };
}

function clamp(x: number, lo: number, hi: number): number {
  return hi < lo ? (lo + hi) / 2 : x < lo ? lo : x > hi ? hi : x;
}

/** Cleans a room list from the host: finite sizes of at least the minimum, unique keys, one primary. */
export function sanitizeRooms(rooms: readonly RoomSpec[]): RoomSpec[] {
  const out: RoomSpec[] = [];
  const seen = new Set<string>();
  for (const r of rooms) {
    if (!r || typeof r.key !== 'string' || r.key.length === 0 || seen.has(r.key)) continue;
    if (!Number.isFinite(r.widthDip) || !Number.isFinite(r.heightDip)) continue;
    seen.add(r.key);
    out.push({
      key: r.key,
      widthDip: Math.max(MIN_ROOM, r.widthDip),
      heightDip: Math.max(MIN_ROOM, r.heightDip),
      primary: r.primary === true,
    });
  }
  const primaryIndex = Math.max(0, out.findIndex((r) => r.primary));
  out.forEach((r, i) => {
    r.primary = i === primaryIndex;
  });
  return out;
}

export function primaryRoom(rooms: readonly RoomSpec[]): RoomSpec | undefined {
  return rooms.find((r) => r.primary) ?? rooms[0];
}

function surface(
  id: string,
  room: string,
  kind: SurfaceKind,
  x0: number,
  y0: number,
  x1: number,
  y1: number,
  radiusDip: number,
  flags: { perchable?: boolean; climbable?: boolean; roost?: boolean } = {},
): Surface {
  return {
    id,
    room,
    kind,
    x0,
    y0,
    x1,
    y1,
    radiusDip,
    perchable: flags.perchable ?? false,
    climbable: flags.climbable ?? false,
    roost: flags.roost ?? false,
  };
}

/** Fraction along a horizontal surface for a room x (clamped). */
export function uAtX(s: Surface, x: number): number {
  const span = s.x1 - s.x0;
  if (Math.abs(span) < 1e-9) return 0;
  const u = (x - s.x0) / span;
  return u < 0 ? 0 : u > 1 ? 1 : u;
}

export function buildGeometry(rooms: readonly RoomSpec[], layout: LayoutFractions, lengthDip: number): Geometry {
  const room = primaryRoom(rooms);
  if (!room) throw new Error('layout: no room');
  const W = room.widthDip;
  const H = room.heightDip;
  const S = Math.min(lengthDip, W / FIT_W, H / FIT_H);
  const key = room.key;

  const groundY = H - GROUND_INSET;
  const reach = (CUP_OFFSET + CUP_RIM_HALF) * S;
  const standX = clamp(layout.standU * W, reach, W - reach);
  const stand = layout.furniture === 'stand';
  // The stand rises from the ground. The single perch has its own height: low enough under the
  // top edge for the bird to stand on it, and above the ground by at least the room its cups and
  // the bird's tail need.
  const perchY = stand ? groundY - PERCH_HEIGHT * S : clamp(layout.standV * H, WALL_TOP_MARGIN * S, groundY - PERCH_MIN_HEIGHT * S);
  const perchHalf = PERCH_HALF * S;
  const poleTopY = perchY + POLE_TOP_GAP * S;
  const trayY = perchY + TRAY_DROP * S;
  const rimY = perchY - CUP_RIM_RISE * S;
  const cupDx = CUP_OFFSET * S;
  const rimHalf = CUP_RIM_HALF * S;

  const surfaces: Surface[] = [
    surface(SURFACE.ground, key, 'ground', 0, groundY, W, groundY, 0, { perchable: true }),
    surface(SURFACE.perch, key, 'perch', standX - perchHalf, perchY, standX + perchHalf, perchY, PERCH_RADIUS * S, {
      perchable: true,
      roost: true,
    }),
    surface(SURFACE.rimFood, key, 'rim', standX - cupDx - rimHalf, rimY, standX - cupDx + rimHalf, rimY, 0),
    surface(SURFACE.rimWater, key, 'rim', standX + cupDx - rimHalf, rimY, standX + cupDx + rimHalf, rimY, 0),
  ];
  if (stand) {
    surfaces.push(
      surface(SURFACE.pole, key, 'pole', standX, poleTopY, standX, groundY, POLE_RADIUS * S, { climbable: true }),
      surface(SURFACE.tray, key, 'tray', standX - TRAY_HALF * S, trayY, standX + TRAY_HALF * S, trayY, 0),
    );
  }
  const wallHalf = WALL_HALF * S;
  for (const wp of layout.wallPerches) {
    const cx = clamp(wp.u * W, wallHalf, W - wallHalf);
    const cy = clamp(wp.v * H, WALL_TOP_MARGIN * S, perchY);
    surfaces.push(
      surface(wp.id, key, 'perch', cx - wallHalf, cy, cx + wallHalf, cy, WALL_RADIUS * S, { perchable: true }),
    );
  }
  const byId: Record<string, Surface> = {};
  for (const s of surfaces) {
    // A stand pushed against a wall must not leave the room by a rounding error.
    s.x0 = clamp(s.x0, 0, W);
    s.x1 = clamp(s.x1, 0, W);
    byId[s.id] = s;
  }

  const cupH = CUP_HEIGHT * S;
  const cupY = rimY + cupH;
  // The toy hangs under the perch: over a low perch it is as short as the room under it allows.
  const toyH = Math.max(0, Math.min(TOY_HEIGHT * S, groundY - poleTopY - PERCH_RADIUS * S));
  const props: Prop[] = [
    { id: PROP.foodCup, kind: 'foodCup', room: key, x: standX - cupDx, y: cupY, widthDip: 2 * rimHalf, heightDip: cupH, foodCapacityG: FOOD_CAPACITY },
    { id: PROP.waterCup, kind: 'waterCup', room: key, x: standX + cupDx, y: cupY, widthDip: 2 * rimHalf, heightDip: cupH, waterCapacityMl: WATER_CAPACITY },
    { id: PROP.toy, kind: 'toy', room: key, x: standX + TOY_SPOT * S, y: poleTopY + toyH, widthDip: TOY_WIDTH * S, heightDip: toyH, toyType: 'boncuk' },
  ];
  if (stand) {
    props.unshift(
      { id: PROP.stand, kind: 'stand', room: key, x: standX, y: groundY, widthDip: 2 * reach, heightDip: groundY - perchY + PERCH_RADIUS * S },
      { id: PROP.tray, kind: 'tray', room: key, x: standX, y: trayY + TRAY_BASE_DROP * S, widthDip: 2 * TRAY_HALF * S, heightDip: TRAY_THICK * S },
    );
  }

  const perch = byId[SURFACE.perch] as Surface;
  const spots: Record<SpotName, Target> = {
    home: { surfaceId: SURFACE.perch, u: uAtX(perch, standX + HOME_SPOT * S) },
    eat: { surfaceId: SURFACE.perch, u: uAtX(perch, standX - EAT_SPOT * S), facing: -1, exact: true },
    drink: { surfaceId: SURFACE.perch, u: uAtX(perch, standX + EAT_SPOT * S), facing: 1, exact: true },
    toy: { surfaceId: SURFACE.perch, u: uAtX(perch, standX + TOY_SPOT * S), facing: 1, exact: true },
  };
  return { room, scale: S, surfaces, byId, props, spots, standX };
}
