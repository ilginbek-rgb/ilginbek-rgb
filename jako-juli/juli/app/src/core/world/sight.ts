/**
 * What the bird's eyes deliver to its brain about the room: where there is room to stand,
 * where another bird is, and where it is itself. This is optics, not a choice: nothing here
 * says where the bird goes or what it does about the other bird.
 *
 * The room is seen in place fields: a row of columns across the room on each of three
 * heights (the floor, low branches, high branches). Each field has its own cells in the place
 * circuit (neuro/place.ts).
 *
 * In the moment of a startle the danger cells of each field also get what the tectum last saw
 * change in the direction in which that field lies from the eye (`fieldThreat`). That too is
 * optics: which way a field lies, and how much change was seen that way. And in that moment the
 * eye also tells how much of each field's room to stand lies open to the bird: to how many of
 * the places seen there a flight from where it is can get past everything solid in between
 * (`fieldReach`, `openSpots`). Optics again: which ways are open, not which one to take.
 *
 * Food and water are seen in the bowls (`bowlsSeen`): the surface of what is in a bowl, seen
 * from the eye over the bowl's rim, past everything solid in between and not in the blind
 * stretch behind the head. Every bowl is seen the same way, whoever's it is. Which fields that
 * food lies within reach of the beak from (`bowlFields`) is body geometry. What the bird does
 * about the food it sees is its brain's.
 */
import { NEAR_DIRS } from '../neuro/near';
import { P } from '../params';
import { cupSurfaceDepth } from './cup';
import { SURFACE } from './types';
import type { Bowl, World } from './world';

export const PLACE_LEVELS = ['ground', 'low', 'high'] as const;
export const PLACE_LEVEL_TR = ['zemin', 'alçak dal', 'yüksek dal'] as const;
export const PLACE_COLUMNS = P('place.columns');
export const PLACE_FIELDS = PLACE_COLUMNS * PLACE_LEVELS.length;

const GROUND_LEN = P('place.groundLen');
const LOW_LEN = P('place.lowLen');
const SAMPLE_LEN = P('place.sampleLen');
const FULL_LEN = P('place.fullLen');
const NEAR_LEN = P('place.companyNearLen');
const FAR_LEN = P('place.companyFarLen');
const GROUND_MARGIN = P('explore.groundMarginFrac');
const THREAT_FULL = P('escape.threatFull');
const THREAT_KAPPA = P('escape.threatKappa');
const SLICE = (2 * Math.PI) / NEAR_DIRS;
const BOWL_SAMPLES = P('place.bowlSamples');
const FOOD_FULL_RAD = (P('place.foodFullDeg') * Math.PI) / 180;
const REAR_BLIND_HALF = (P('place.rearBlindDeg') * Math.PI) / 360;
const BEAK_REACH_LEN = P('world.beakReachMaxLen');
const BEAK_DOWN_LEN = P('world.beakReachDownLen');
const HEAD_UP_LEN = P('world.headUpLen');

/** A bowl and how much of what is in it the eyes see now, 0..1 (0: nothing of it). */
export interface BowlSeen {
  bowl: Bowl;
  seen: number;
  /** The bowl itself is in sight (its rim: an end or the middle), whatever is or is not in it. */
  rim: boolean;
  /**
   * Of an empty bowl, how much of its bottom the eyes see over the rim (the same measure as
   * `seen`; 0 when it is not empty or the bottom is out of sight). An empty bowl looked into
   * shows its bare bottom; one seen only from below or from the side shows nothing of what is
   * in it (22 Dec 2026, §22.23). Optics.
   */
  bottom?: number;
}

export interface Spot {
  surfaceId: string;
  u: number;
}

export interface Sight {
  /** Per place field: how much room to stand is seen there, 0..1. */
  stand: number[];
  /** Per place field: 1 where another bird is seen. */
  bird: number[];
  /**
   * Per place field: 1 where a thing another program draws is seen (16 Dec 2026): a bowl of the
   * other bird. Whose it is, or whether it is new, the eye does not tell. Absent: none seen.
   */
  things?: number[];
  /** The field the bird itself is in (-1: in the air). */
  here: number;
  /** Per place field: the places seen there where a body can stand. */
  spots: Spot[][];
}

const clamp01 = (x: number): number => (x < 0 ? 0 : x > 1 ? 1 : x);
const EPS_SIGHT = 1e-9;

/** The place field of a feet point. */
export function fieldAt(world: World, x: number, feetY: number): number {
  const room = world.geo.room;
  const floor = world.surface(SURFACE.ground)?.y0 ?? room.heightDip;
  const col = Math.min(PLACE_COLUMNS - 1, Math.max(0, Math.floor((x / room.widthDip) * PLACE_COLUMNS)));
  const up = (floor - feetY) / world.lengthDip;
  const level = up < GROUND_LEN ? 0 : up < LOW_LEN ? 1 : 2;
  return level * PLACE_COLUMNS + col;
}

/** Where a field lies, for the panel: its height and the stretch of the room it covers. */
export function fieldLabelTr(world: World, field: number): string {
  if (field < 0 || field >= PLACE_FIELDS) return '';
  const level = Math.floor(field / PLACE_COLUMNS);
  const col = field % PLACE_COLUMNS;
  const w = world.geo.room.widthDip / PLACE_COLUMNS;
  return `${PLACE_LEVEL_TR[level] ?? ''}, x ${Math.round(col * w)}-${Math.round((col + 1) * w)}`;
}

/** What is seen of the room from where the bird is. */
export function lookAround(world: World): Sight {
  const stand: number[] = new Array<number>(PLACE_FIELDS).fill(0);
  const bird: number[] = new Array<number>(PLACE_FIELDS).fill(0);
  const things: number[] = new Array<number>(PLACE_FIELDS).fill(0);
  const spots: Spot[][] = Array.from({ length: PLACE_FIELDS }, () => []);
  const len = world.lengthDip;
  const step = SAMPLE_LEN * len;
  const me = world.state.bird;
  // The front wall of the nest hollow is between the room and its inside: the inside is seen
  // through the hole, from its rim or from within; from within, of the room only the rim of the
  // hole is seen (the light of the room comes in through it, not the room).
  const inside = world.inHollow(me.surfaceId, me.mode);
  const atHole = world.surface(me.surfaceId)?.hollow === 'entrance';
  for (const f of world.geo.surfaces) {
    if (f.kind !== 'ground' && f.kind !== 'perch') continue;
    const within = world.hollowSurface(f.id);
    if (within ? !inside && !atHole : inside && f.hollow !== 'entrance') continue;
    // A branch is looked at along its whole length, whoever drew it; the floor up to a margin
    // from the walls. Whether a body fits at a point is physics (below; the side walls of the
    // room are solid too).
    const u0 = f.kind === 'ground' ? GROUND_MARGIN : 0;
    const u1 = f.kind === 'ground' ? 1 - GROUND_MARGIN : 1;
    const along = Math.hypot(f.x1 - f.x0, f.y1 - f.y0) * (u1 - u0);
    const n = Math.max(1, Math.round(along / step));
    const mode = f.kind === 'ground' ? 'ground' : 'perched';
    for (let k = 0; k < n; k++) {
      const u = u0 + ((k + 0.5) / n) * (u1 - u0);
      const p = world.point(f.id, u);
      if (!world.standFree(p.x, p.y, mode, f.id)) continue;
      const field = fieldAt(world, p.x, p.y);
      stand[field] = (stand[field] as number) + along / n / (FULL_LEN * len);
      (spots[field] as Spot[]).push({ surfaceId: f.id, u });
    }
  }
  for (let i = 0; i < PLACE_FIELDS; i++) stand[i] = clamp01(stand[i] as number);
  bodiesSeen(world, bird, things);
  return { stand, bird, things, here: me.surfaceId === null ? -1 : fieldAt(world, me.x, me.y), spots };
}

/** Per place field: 1 where another bird (`bird`) or a thing another program draws (`things`) stands, as `lookAround` sees them; written into the arrays given (all 0 to start with). */
function bodiesSeen(world: World, bird: number[], things: number[]): void {
  for (const b of world.outside.bodies) {
    // A part of a bird is not a bird of its own: the bird is seen by its whole outline. The wood
    // of the nest hollow is behind the plane the birds move in, not a thing in the room.
    if (b.part === true) continue;
    if (b.thing !== true) bird[fieldAt(world, b.x + b.width / 2, b.y + b.height)] = 1;
    else if (b.hollow !== true) things[fieldAt(world, b.x + b.width / 2, b.y + b.height)] = 1;
  }
}

/**
 * Which way each place field lies from the eye at `eye` (room DIP): the direction of the mean
 * of the spots seen in it, as an angle in the near view's convention (neuro/near.ts: 0 along
 * the screen's +x axis, going round with the angle of (dx, dy), screen y pointing down), in
 * [0, 2π). NaN for a field in which no room to stand is seen.
 */
export function fieldDirections(world: World, sight: Sight, eye: { x: number; y: number }): Float64Array {
  const out = new Float64Array(PLACE_FIELDS).fill(Number.NaN);
  for (let f = 0; f < PLACE_FIELDS; f++) {
    const spots = sight.spots[f] ?? [];
    if (spots.length === 0) continue;
    let x = 0;
    let y = 0;
    for (const s of spots) {
      const p = world.point(s.surfaceId, s.u);
      x += p.x;
      y += p.y;
    }
    const dx = x / spots.length - eye.x;
    const dy = y / spots.length - eye.y;
    if (!Number.isFinite(dx) || !Number.isFinite(dy) || (dx === 0 && dy === 0)) continue;
    let angle = Math.atan2(dy, dx);
    if (angle < 0) angle += 2 * Math.PI;
    out[f] = angle;
  }
  return out;
}

/**
 * The danger each place field is seen in, 0..1 per field: what the tectum's trace of change
 * round the eye (`near`: the decayed spikes per slice of the near view, slice k centred
 * (k + 0.5) slices from the screen's +x axis) says about the direction `dirs[f]` in which the
 * field lies. A slice's trace counts as full at `full` spikes. Each field's danger cells have a
 * broad receptive field: a slice reaches them weighed by ((1 + cos of the angle between its
 * direction and the field's) / 2) to the power `kappa`, and the field takes the strongest of
 * the slices. A field with no direction (nothing to stand on seen there) gets 0. A danger seen
 * one way reaches only the fields that lie that way.
 */
export function threatLevels(dirs: ArrayLike<number>, near: ArrayLike<number>, kappa = THREAT_KAPPA, full = THREAT_FULL): Float64Array {
  const out = new Float64Array(dirs.length);
  for (let f = 0; f < dirs.length; f++) {
    const dir = dirs[f] as number;
    if (!Number.isFinite(dir)) continue;
    let level = 0;
    for (let k = 0; k < NEAR_DIRS; k++) {
      const trace = near[k] ?? 0;
      const seen = Number.isFinite(trace) && full > 0 ? clamp01(trace / full) : 0;
      const tune = Math.pow((1 + Math.cos(dir - (k + 0.5) * SLICE)) / 2, kappa);
      level = Math.max(level, seen * tune);
    }
    out[f] = level;
  }
  return out;
}

/** The danger each place field is seen in from the eye at `eye`: `threatLevels` of the fields' directions. */
export function fieldThreat(world: World, sight: Sight, eye: { x: number; y: number }, near: ArrayLike<number>): Float64Array {
  return threatLevels(fieldDirections(world, sight, eye), near);
}

/**
 * Where a flight from where the bird is now starts (room DIP): the middle of its body, which is
 * the centre height above its feet while it stands and where it is while it is in the air. It is
 * the point the behaviour's flights are asked of the room from (behaviour/brain.ts goTo: its
 * wayClear and wayAround), so a way seen open from here is a way the escape flight can take.
 */
export function flightFrom(world: World): { x: number; y: number } {
  const bird = world.state.bird;
  return { x: bird.x, y: bird.surfaceId === null ? bird.y : bird.y - world.centreHeight };
}

/**
 * The places of `spots` to which the way lies open from `from` (a body-centre point, room DIP,
 * by default where the bird is now): a flight from there can get past everything solid in
 * between, the room's own test for every flight (world.flightClear). Seen from a point that is
 * not a place (not finite) no way is open. Optics: which ways are open, not which one to take.
 */
export function openSpots(world: World, spots: readonly Spot[], from: { x: number; y: number } = flightFrom(world)): Spot[] {
  if (!Number.isFinite(from.x) || !Number.isFinite(from.y)) return [];
  return spots.filter((s) => world.flightClear(from.x, from.y, { surfaceId: s.surfaceId, u: s.u }));
}

/**
 * True when the bird stands on the surface of `spot` and walks there along it: from its feet that way,
 * up to the first body (world.walkClear, the room's own test for a walk on one surface). Not on a
 * pole, not from the air, not onto another surface; no search for a way (§190, 22 Dec 2026).
 */
export function walkOpen(world: World, spot: Spot): boolean {
  const bird = world.state.bird;
  if (bird.mode === 'flying' || bird.surfaceId === null || spot.surfaceId !== bird.surfaceId) return false;
  if (!Number.isFinite(bird.x) || !Number.isFinite(bird.y)) return false;
  const s = world.surface(bird.surfaceId);
  if (!s || s.kind === 'pole') return false;
  const d = world.point(spot.surfaceId, spot.u);
  return world.walkClear(bird.x, bird.y, d.x, d.y, bird.surfaceId);
}

/**
 * The places of `spots` the bird can go to from where it is now: by air (`openSpots`) or on foot
 * along the surface it stands on (`walkOpen`). Optics, as `openSpots`: which ways are open, not
 * which one to take (§190). Seen from a point that is not a place (not finite) no way is open.
 */
export function reachSpots(world: World, spots: readonly Spot[], from: { x: number; y: number } = flightFrom(world)): Spot[] {
  if (!Number.isFinite(from.x) || !Number.isFinite(from.y)) return [];
  return spots.filter((s) => world.flightClear(from.x, from.y, { surfaceId: s.surfaceId, u: s.u }) || walkOpen(world, s));
}

/**
 * How much of the room to stand seen in each place field lies open to the bird, 0..1 per field:
 * the share of the field's places to stand (`sight.spots`) to which the way lies open from `from`
 * (by default from where the bird is now). `foot`: by air or on foot along the surface it stands
 * on (`reachSpots`, §190: before, by air only, and a bird breast to breast with another one, its
 * wings not free, saw no field open at all, notes §17k); else by air only (`openSpots`, the
 * escape race: a flight). A field in which nothing to stand on is seen gets 0.
 */
export function fieldReach(world: World, sight: Sight, from: { x: number; y: number } = flightFrom(world), foot = true): Float64Array {
  const out = new Float64Array(PLACE_FIELDS);
  for (let f = 0; f < PLACE_FIELDS; f++) {
    const spots = sight.spots[f] ?? [];
    if (spots.length === 0) continue;
    out[f] = (foot ? reachSpots(world, spots, from) : openSpots(world, spots, from)).length / spots.length;
  }
  return out;
}

/**
 * The other bird as far as its nearness goes: `seen` 1 when one is in the room, `near` how close
 * the nearest one is (1 within a few body lengths, 0 far away).
 */
export function companyOf(world: World): { seen: number; near: number } {
  const me = world.state.bird;
  const len = world.lengthDip;
  const feetY = me.surfaceId === null ? me.y + world.centreHeight : me.y;
  let seen = 0;
  let near = 0;
  for (const b of world.outside.bodies) {
    // A part of a bird is not a bird of its own: the bird is seen by its whole outline.
    if (b.thing === true || b.part === true) continue;
    seen = 1;
    const d = Math.hypot(b.x + b.width / 2 - me.x, b.y + b.height - feetY);
    near = Math.max(near, clamp01((FAR_LEN * len - d) / ((FAR_LEN - NEAR_LEN) * len)));
  }
  return { seen, near };
}

/**
 * How much of what is in each bowl of the room the eyes see now. The surface of the food or the
 * water is looked at along its width from the eye: a point of it is seen when the line to it
 * passes over the rim of the bowl (not through its wall), past everything solid on the way
 * (world.sightBlocked), and does not lie in the blind stretch behind the head. What is seen is
 * the angle the seen part takes up in the eye (food heaped over the rim is seen from the side
 * too), as a share of `place.foodFullDeg`. An empty bowl shows nothing. Optics; the same for
 * every bowl.
 */
/** Where the eyes are now, and the blind stretch behind the head (a point there is not seen). Optics. */
function viewNow(world: World): { eye: { x: number; y: number }; blind: (px: number, py: number) => boolean } {
  const eye = world.eye();
  const facing = world.state.bird.facing;
  // The blind stretch lies behind the head, which turns on the neck (the drawn head's yaw: 0 along
  // the body, toward the viewer or away from it as it turns): a bird with its head turned sees what
  // lies behind its body. Behind the head is the way opposite to where the bill points, in 3D
  // (x along the room, z toward the viewer); the bowls lie in the plane z = 0.
  const yaw = world.state.pose.headYaw;
  // Straight behind the head is (-facing cos yaw, 0, -sin yaw); a point in the plane z = 0 has no z.
  const backX = -facing * Math.cos(yaw);
  const cosBlind = Math.cos(REAR_BLIND_HALF);
  const blind = (px: number, py: number): boolean => {
    const dx = px - eye.x;
    const dy = py - eye.y;
    const d = Math.hypot(dx, dy);
    if (!(d > 0)) return false;
    // The angle between the way to the point and straight behind the head is under the half-width.
    return (dx * backX) / d > cosBlind;
  };
  return { eye, blind };
}

export function bowlsSeen(world: World): BowlSeen[] {
  const { eye, blind } = viewNow(world);
  const out: BowlSeen[] = [];
  for (const w of world.bowls()) {
    const inside = { x: w.x, y: w.rimY + w.depth / 2 };
    const rim = [w.x - w.half, w.x, w.x + w.half].some((px) => !blind(px, w.rimY) && !world.sightBlocked(eye.x, eye.y, px, w.rimY, inside));
    const step = (2 * w.half) / BOWL_SAMPLES;
    // How much of a level surface across the mouth at height `cy` is seen over the rim.
    const surface = (cy: number): number => {
      let seenAngle = 0;
      for (let k = 0; k < BOWL_SAMPLES; k++) {
        const px = w.x - w.half + (k + 0.5) * step;
        const dx = px - eye.x;
        const dy = cy - eye.y;
        const d = Math.hypot(dx, dy);
        if (!(dy > 0) || !(d > 0)) continue;
        if (cy > w.rimY) {
          const wall = eye.x < w.x - w.half ? w.x - w.half : eye.x > w.x + w.half ? w.x + w.half : null;
          if (wall !== null && Math.abs(px - eye.x) > EPS_SIGHT) {
            const t = (wall - eye.x) / dx;
            if (eye.y + t * dy > w.rimY) continue;
          }
        }
        if (blind(px, cy) || world.sightBlocked(eye.x, eye.y, px, cy, inside)) continue;
        seenAngle += (step * Math.abs(dy)) / (d * d);
      }
      return seenAngle;
    };
    if (w.contentY === null) {
      out.push({ bowl: w, seen: 0, rim, bottom: clamp01(surface(w.rimY + cupSurfaceDepth(w.depth, 0)) / FOOD_FULL_RAD) });
      continue;
    }
    const cy = w.contentY;
    let angle = 0;
    for (let k = 0; k < BOWL_SAMPLES; k++) {
      const px = w.x - w.half + (k + 0.5) * step;
      const dx = px - eye.x;
      const dy = cy - eye.y;
      const d = Math.hypot(dx, dy);
      // A surface is seen from above it only.
      if (!(dy > 0) || !(d > 0)) continue;
      // Over the near rim: the line crosses the wall's upright above the rim (or the eye is over the mouth).
      if (cy > w.rimY) {
        const wall = eye.x < w.x - w.half ? w.x - w.half : eye.x > w.x + w.half ? w.x + w.half : null;
        if (wall !== null && Math.abs(px - eye.x) > EPS_SIGHT) {
          const t = (wall - eye.x) / dx;
          if (eye.y + t * dy > w.rimY) continue;
        }
      }
      if (blind(px, cy) || world.sightBlocked(eye.x, eye.y, px, cy, inside)) continue;
      angle += (step * Math.abs(dy)) / (d * d);
    }
    // What is heaped up over the rim is seen from the side as well.
    if (cy < w.rimY) {
      const dx = w.x - eye.x;
      const my = (cy + w.rimY) / 2;
      const d = Math.hypot(dx, my - eye.y);
      if (d > 0 && !blind(w.x, my) && !world.sightBlocked(eye.x, eye.y, w.x, my, inside)) angle += ((w.rimY - cy) * Math.abs(dx)) / (d * d);
    }
    out.push({ bowl: w, seen: clamp01(angle / FOOD_FULL_RAD), rim });
  }
  return out;
}

/**
 * For each place field, how much food (`kind` 'food') or water is seen within reach of the beak
 * from the places to stand seen there (`sight.spots`): the most of any one bowl whose mouth the
 * beak gets into from one of those places, facing either way (world.beakAhead). 0..1 per field.
 * Body geometry and what the eyes see; not where to go.
 */
export function bowlFields(world: World, sight: Sight, seen: readonly BowlSeen[], kind: 'food' | 'water'): number[] {
  const out = new Array<number>(PLACE_FIELDS).fill(0);
  const bowls = seen.filter((b) => b.bowl.kind === kind && b.seen > 0);
  if (bowls.length === 0) return out;
  for (let f = 0; f < PLACE_FIELDS; f++) {
    for (const spot of sight.spots[f] ?? []) {
      if (world.surface(spot.surfaceId)?.kind !== 'perch') continue;
      const p = world.point(spot.surfaceId, spot.u);
      for (const b of bowls) {
        if (b.seen <= (out[f] as number)) continue;
        if (world.beakAhead(p.x, p.y, 1, b.bowl) !== null || world.beakAhead(p.x, p.y, -1, b.bowl) !== null) out[f] = b.seen;
      }
    }
  }
  return out;
}

/** The fractions of the beak's reach ahead of the feet, and the heights, at which `bowlsGone` looks for where a bowl would hang. */
const GONE_AHEAD = [1 / 3, 2 / 3, 1] as const;

/**
 * Per place field, of each kind: 1 where the eyes see that there is no bowl of that kind the beak
 * reaches from the field (22 Dec 2026, §22.23). That is: the field has places to stand on a branch;
 * every place round them where the mouth of a bowl the beak reaches from there would be (ahead of the
 * feet, either way, as far as the beak reaches, from the height of the head to as far down as the
 * beak goes: world.beakAhead) is in sight now, outside the blind stretch behind the head and with
 * nothing solid in the way; and no bowl of that kind that is in sight (its contents or its rim) is
 * reached from any of those places. 0 everywhere else: a place not seen tells nothing. What the
 * memory of a bowl's place (neuro/place.ts SUB, YEB) says is "from this field a bowl is reached";
 * this is the same thing seen to be untrue. Optics and body geometry.
 */
export function bowlsGone(world: World, sight: Sight, seen: readonly BowlSeen[]): { food: number[]; water: number[] } {
  const food = new Array<number>(PLACE_FIELDS).fill(0);
  const water = new Array<number>(PLACE_FIELDS).fill(0);
  const { eye, blind } = viewNow(world);
  const len = world.lengthDip;
  const reach = BEAK_REACH_LEN * len;
  const heights = [-HEAD_UP_LEN * len, ((BEAK_DOWN_LEN - HEAD_UP_LEN) / 2) * len, BEAK_DOWN_LEN * len];
  const inSight = seen.filter((b) => b.seen > 0 || b.rim);
  for (let f = 0; f < PLACE_FIELDS; f++) {
    const points = (sight.spots[f] ?? []).filter((spot) => world.surface(spot.surfaceId)?.kind === 'perch').map((spot) => world.point(spot.surfaceId, spot.u));
    if (points.length === 0) continue;
    const reached = (kind: 'food' | 'water'): boolean =>
      inSight.some((b) => b.bowl.kind === kind && points.some((p) => world.beakAhead(p.x, p.y, 1, b.bowl) !== null || world.beakAhead(p.x, p.y, -1, b.bowl) !== null));
    const reachedFood = reached('food');
    const reachedWater = reached('water');
    if (reachedFood && reachedWater) continue;
    let all = true;
    for (const p of points) {
      for (const facing of [1, -1] as const) {
        for (const a of GONE_AHEAD) {
          for (const dy of heights) {
            const px = p.x + facing * a * reach;
            const py = p.y + dy;
            if (blind(px, py) || world.sightBlocked(eye.x, eye.y, px, py)) {
              all = false;
              break;
            }
          }
          if (!all) break;
        }
        if (!all) break;
      }
      if (!all) break;
    }
    if (!all) continue;
    if (!reachedFood) food[f] = 1;
    if (!reachedWater) water[f] = 1;
  }
  return { food, water };
}

/**
 * Of the places to stand of `spots`, those from which the beak gets into a bowl of this kind
 * that is in sight (`seen`: something seen in it, or the bowl itself, empty or not); body
 * geometry. Where to go is the place circuit's choice; at a bowl seen there the feet go to it.
 *
 * Those from which it gets down to the bed of the bowl, when there are any (24 Dec 2026, §315): the
 * bird stands over the bowl. At the two ends of its reach the beak got to the food only as high as
 * it lay then, and after a few bites, the food a little lower, it got to nothing.
 */
export function spotsAtBowls(world: World, spots: readonly Spot[], seen: readonly BowlSeen[], kind: 'food' | 'water'): Spot[] {
  const bowls = seen.filter((b) => b.bowl.kind === kind && (b.seen > 0 || b.rim));
  const near: Spot[] = [];
  const over: Spot[] = [];
  for (const spot of spots) {
    if (world.surface(spot.surfaceId)?.kind !== 'perch') continue;
    const p = world.point(spot.surfaceId, spot.u);
    let gets = false;
    let down = false;
    for (const b of bowls) {
      for (const facing of [1, -1] as const) {
        if (world.beakAhead(p.x, p.y, facing, b.bowl) === null) continue;
        gets = true;
        // To the bed of the bowl too, not only to the top of what is in it now.
        if (world.beakAhead(p.x, p.y, facing, { ...b.bowl, contentY: null, heap: 0 }) !== null) down = true;
      }
    }
    if (gets) near.push(spot);
    if (down) over.push(spot);
  }
  return over.length > 0 ? over : near;
}

/**
 * Which way to face at `spot` so that the beak is over the bowl of this kind that is seen best
 * from here (the nearer one when two are seen alike); null when none is in reach. Body geometry:
 * a bird that comes to a bowl it has seen stands turned to it.
 */
export function facingToBowl(world: World, spot: Spot, seen: readonly BowlSeen[], kind: 'food' | 'water'): 1 | -1 | null {
  const p = world.point(spot.surfaceId, spot.u);
  let best: 1 | -1 | null = null;
  let bestSeen = 0;
  let bestAhead = Infinity;
  for (const b of seen) {
    if (b.bowl.kind !== kind || !(b.seen > 0 || b.rim)) continue;
    for (const facing of [1, -1] as const) {
      const ahead = world.beakAhead(p.x, p.y, facing, b.bowl);
      if (ahead === null) continue;
      if (b.seen > bestSeen || (b.seen === bestSeen && ahead < bestAhead)) {
        best = facing;
        bestSeen = b.seen;
        bestAhead = ahead;
      }
    }
  }
  return best;
}
