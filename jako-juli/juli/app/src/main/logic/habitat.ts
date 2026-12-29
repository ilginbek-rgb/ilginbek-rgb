/**
 * The shared habitat: what this bird shows of itself to the neighbouring bird's program, and
 * what it reads of that bird. Both sides exchange only what could be seen from outside (where
 * the body is, how it is held, where the branch is); nothing of the inner state. The files are
 * local; no network. Pure: the shell supplies the clock, the display mapping and the file I/O.
 *
 * All positions in the files are physical pixels of the Windows virtual desktop (origin at the
 * primary display's top left, y downwards), as agreed with the Jako project.
 */
import { P } from '../../core/params';
import type { Snapshot } from '../../core/types';
import { bodyBox } from '../../core/world/body';
import type { Box } from '../../core/world/body';
import type { HollowPart, OutsideBowl } from '../../core/types';
import { SURFACE } from '../../core/world/types';
import { BODY_PART_NAMES } from '../../shared/ipc';
import type { BodyPartName, BodyReport } from '../../shared/ipc';
import type { RoomLayout } from './rooms';
import { appliedOf, tookOf } from './took';
import type { TookApplied, TookEntry } from './took';

export const HABITAT_VERSION = 1;
/** How often this bird's file is written, in real time. The reader drops anything older than three seconds. */
export const HABITAT_PUBLISH_MS = 500;
/** How often the neighbour's files are read, in real time. */
export const HABITAT_READ_MS = 250;
/** A file older than this (or dated in the future) says nothing about now. */
export const HABITAT_STALE_MS = 3000;
/** Larger files are not read at all. */
export const HABITAT_MAX_BYTES = 16384;
const COORD_MAX = 131072;
const SIZE_MAX = 8192;

export interface Point {
  x: number;
  y: number;
}
export interface Segment {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
}
/** Maps a point between screen DIP and physical pixels (the display it lies on decides the scale). */
export type PointMap = (p: Point) => Point;

export interface PresenceMeta {
  id: string;
  session: string;
  utcMs: number;
  sex: 'Female' | 'Male';
  /** This bird's own last measured vent contact with a neighbour (mating.ts), if any. */
  ventContact?: VentContact | null;
  /** This bird's books of the bowls (took.ts): what it took from others' bowls, what it took off its own. */
  books?: { took: TookEntry[]; tookApplied: TookApplied[] } | null;
  /** How deep the inside of the shared nest hollow lies (`depthPx` of its file), when it is known. */
  nestDepthPx?: number;
  /** What was under the bird in the surfaces last written to papagan.p3d (`drawnMesh`); null when it is not known or there is no file. */
  drawnMesh?: Presence['drawnMesh'] | null;
}

/** A vent point: physical px, x right, y down; z the drawn depth (its program's own projection). */
export interface Vent {
  x: number;
  y: number;
  z: number;
}

/**
 * One stretch of time in which a bird's own program measured its vent within the contact distance
 * of a neighbour's (agreed with Codex, 11 Dec 2026): `peerSession` the neighbour's session,
 * `fromUtcMs` this bird's own clock at the first sample, `toUtcMs` the time stamp of the
 * neighbour's last sample in it. Only what this program measured itself; a geometry, not an
 * intention and not a transfer of anything.
 */
export interface VentContact {
  peerSession: string;
  fromUtcMs: number;
  toUtcMs: number;
}

/** What this bird's file holds. The neighbour needs version, id, session, utcMs, body and perch. */
export interface Presence {
  version: 1;
  id: string;
  session: string;
  species: 'Psittacus erithacus';
  sex: 'Female' | 'Male';
  utcMs: number;
  body: Box;
  /** How the body is held, as seen from outside. Not a decision or an intention. */
  pose: string;
  scaleFactor: number;
  /** Top of the branch at its two ends. */
  perch: Segment;
  /** The cups on the branch: middle of the rim, half its width, how far it reaches down from the rim, and what is in them. */
  bowls: Array<{ kind: 'food' | 'water'; x: number; y: number; radius: number; depth: number; amount: number; unit: 'g' | 'mL' }>;
  /**
   * The parts of the body as drawn now, each an upright rectangle: body, head (with the beak),
   * neck, tail, each leg with its foot and, while they are open, each wing. Taken from the drawn
   * model as the skeleton poses it (the outline of its vertices). Unlike `body` they leave out the
   * room to turn round and the empty corners. Absent when the drawing has not said where they
   * are for a while.
   */
  bodyParts?: Array<{ part: BodyPartName; x: number; y: number; width: number; height: number }>;
  /**
   * True while the bird is inside the shared nest hollow (on its floor, or holding on to the inner
   * face of its front wall): its body is then behind the front wall, not in the room. Absent when
   * it is not. Where it is, not what it wants there.
   */
  inNest?: true;
  /**
   * What the bird stands on inside the hollow: the middle height of it, and how deep it lies behind the plane of the
   * room (the hollow's own `depthPx`, negative away from the viewer). Only while it is in there and the hollow's file
   * says how deep: then heights are measured from here and not from `perch` (28 Dec 2026). It is what the bird stands on
   * in the drawing that `vent`, `bodyParts` and `bodyDepth` come from, so just after it goes in or out it can differ from
   * `inNest`, which is now.
   */
  support?: { y: number; depthPx: number };
  /**
   * The same for the surfaces in papagan.p3d, which are drawn at another time: `utcMs` is the time stamp in that file's
   * header (with the session it names the one file this is about), `support` what the bird stands on in it, null when that
   * lies in the plane of the room. Absent, or another `utcMs` than the file at hand: not known (28 Dec 2026).
   */
  drawnMesh?: { utcMs: number; support: { y: number; depthPx: number } | null };
  /**
   * How near to the viewer and how far from it the drawn body reaches (physical px on the axis of the hollow's
   * `depthPx`, larger is nearer), at the time of this file. The legs and open wings by the boxes round them, so it
   * may say a little too much; the skin is read at every few points (to well under a DIP). Absent while the drawing or the depth of the hollow is not known.
   */
  bodyDepth?: { nearPx: number; farPx: number };
  /** Where the vent (cloaca) is: the point of the drawn skin where body and tail meet on the belly side, z as drawn (without `support.depthPx`). Absent while the drawing has not said. */
  vent?: Vent;
  /** The last vent contact this bird's program measured itself (see VentContact). */
  ventContact?: VentContact;
  /**
   * The eggs this bird has laid, as they lie: an upright rectangle round each (physical px; an egg
   * lies on its side). What anyone could see of them, not whether they are fertile. Absent when
   * there are none (schema of 11 Dec 2026).
   */
  eggs?: Box[];
  /**
   * What this bird took out of the bowls of others that their owners have not yet taken off
   * (took.ts, proposed 16 Dec 2026). Absent when nothing waits.
   */
  took?: TookEntry[];
  /** Up to which seq this bird has taken off its own bowls what each other bird took (took.ts). Always there: it says this bird takes account. */
  tookApplied?: TookApplied[];
}

/**
 * How long a report of where the parts of the drawn bird are stays usable (ms). The overlay
 * reports every 250 ms while snapshots come; an older report would put the parts where the bird was.
 */
export const BODY_PARTS_FRESH_MS = 1500;

/**
 * How far a neighbour's bowl reaches down from its rim when its file does not say (`depth`),
 * as a share of the rim's half width. It is the proportion of this bird's own bowls, which
 * are drawn after the same steel bowl; it is an assumption about the neighbour's, not a
 * measurement.
 */
export const NEIGHBOUR_BOWL_DEPTH = 0.8;
/** Bowls taken from a neighbour's file at most. */
const NEIGHBOUR_BOWLS_MAX = 4;

function outwardBox(a: Point, b: Point): Box {
  const x = Math.floor(Math.min(a.x, b.x));
  const y = Math.floor(Math.min(a.y, b.y));
  return { x, y, width: Math.ceil(Math.max(a.x, b.x)) - x, height: Math.ceil(Math.max(a.y, b.y)) - y };
}

/**
 * The vent as the drawing reports it (the point of the posed skin, BodyReport.vent), in physical
 * px; z scaled as the screen is. Null when the window that draws the bird's room has not reported it.
 */
export function drawnVent(drawn: BodyReport | null, room: string, at: (x: number, y: number) => Point, scaleFactor: number): Vent | null {
  if (!drawn || drawn.room !== room || !drawn.vent) return null;
  const p = at(drawn.vent.x, drawn.vent.y);
  return { x: p.x, y: p.y, z: drawn.vent.z * scaleFactor };
}

type Surface = Snapshot['surfaces'][number];
const inHollow = (f: Surface | undefined): f is Surface => f?.hollow === 'floor' || f?.hollow === 'wall' || f?.hollow === 'bough';

/** The place inside the shared nest hollow this bird is on now, or null when it is not in there. */
function placeInHollow(s: Snapshot): Surface | null {
  if (s.bird.mode === 'flying') return null;
  const on = s.surfaces.find((f) => f.id === s.bird.surfaceId);
  return inHollow(on) ? on : null;
}

/**
 * What the bird stands on inside the hollow in a drawing of it (`place`: the surface the drawing says, null for none; when
 * it does not say, the one the core has now): its middle height and depth, physical px. Null: it is not in the hollow
 * there, but in the plane of the room. Undefined: not known (that surface is gone, or the hollow's depth is not known).
 */
export function supportIn(s: Snapshot, layouts: readonly RoomLayout[], toPhysical: PointMap, place: string | null | undefined, nestDepthPx?: number): { y: number; depthPx: number } | null | undefined {
  const layout = layouts.find((l) => l.room.key === s.bird.room);
  if (!layout) return undefined;
  if (place === null) return null;
  const on = place === undefined ? placeInHollow(s) : s.surfaces.find((f) => f.id === place);
  if (place !== undefined && !on) return undefined;
  if (!on || !inHollow(on)) return null;
  if (nestDepthPx === undefined) return undefined;
  const y = (px: number, py: number): number => toPhysical({ x: layout.bounds.x + px, y: layout.bounds.y + py }).y;
  return { y: (y(on.x0, on.y0) + y(on.x1, on.y1)) / 2, depthPx: nestDepthPx };
}

/**
 * This bird's vent as drawn, the middle height of what it stands on and how deep that lies, physical px
 * (for measuring vent contact), or null when its room has no display, it has no branch or the drawing
 * has not said where the vent is. On its branch and in flight: the branch, depth 0. Drawn inside the hollow:
 * the place it is on there, `nestDepthPx` deep; null when that is not known (nothing can be measured then).
 */
export function ownVentAt(s: Snapshot, layouts: readonly RoomLayout[], toPhysical: PointMap, drawn: BodyReport | null, nestDepthPx?: number): { vent: Vent; anchorY: number; depthPx: number } | null {
  const layout = layouts.find((l) => l.room.key === s.bird.room);
  if (!layout) return null;
  const perch = s.surfaces.find((f) => f.id === SURFACE.perch && f.room === s.bird.room) ?? s.surfaces.find((f) => f.kind === 'perch' && f.room === s.bird.room);
  if (!perch) return null;
  const at = (x: number, y: number): Point => toPhysical({ x: layout.bounds.x + x, y: layout.bounds.y + y });
  const vent = drawnVent(drawn, s.bird.room, at, layout.scaleFactor);
  if (!vent) return null;
  const support = supportIn(s, layouts, toPhysical, drawn?.place, nestDepthPx);
  if (support === undefined) return null;
  return { vent, anchorY: support?.y ?? (at(perch.x0, perch.y0).y + at(perch.x1, perch.y1).y) / 2, depthPx: support?.depthPx ?? 0 };
}

/** How the bird is held, in the words the neighbour's file uses where they fit. */
export function poseLabel(s: Snapshot): string {
  const b = s.bird;
  if (b.mode === 'flying') return 'airborne';
  if (b.mode === 'climbing') return 'climbing';
  if (b.pose.headTuck > 0.5) return 'head-turned-back';
  if (b.pose.lean > 0.4) return 'head-down';
  if (b.pose.wingSpread > 0.4) return 'wings-spread';
  return b.mode === 'ground' ? 'on-ground' : 'perched';
}

/**
 * This bird as others can see it, or null when there is nothing to show (its room has no
 * display, or its branch is missing).
 */
export function buildPresence(s: Snapshot, layouts: readonly RoomLayout[], toPhysical: PointMap, meta: PresenceMeta, drawn: BodyReport | null = null): Presence | null {
  const layout = layouts.find((l) => l.room.key === s.bird.room);
  if (!layout) return null;
  const perch = s.surfaces.find((f) => f.id === SURFACE.perch && f.room === s.bird.room) ?? s.surfaces.find((f) => f.kind === 'perch' && f.room === s.bird.room);
  if (!perch) return null;
  const at = (x: number, y: number): Point => toPhysical({ x: layout.bounds.x + x, y: layout.bounds.y + y });
  // The outer box holds the room the bird needs to turn round: its tail may lie on either side
  // (no facing given, the box is the same both ways).
  const box = bodyBox({ x: s.bird.x + (s.bird.lag?.x ?? 0), y: s.bird.y + (s.bird.lag?.y ?? 0), mode: s.bird.mode, lengthDip: s.bird.lengthDip }, s.appearance.scale);
  const p0 = at(perch.x0, perch.y0);
  const p1 = at(perch.x1, perch.y1);
  const bowls: Presence['bowls'] = [];
  for (const p of s.props) {
    if (p.room !== s.bird.room || (p.kind !== 'foodCup' && p.kind !== 'waterCup')) continue;
    const mid = at(p.x, p.y - p.heightDip);
    const edge = at(p.x + p.widthDip / 2, p.y - p.heightDip);
    const foot = at(p.x, p.y);
    const food = p.kind === 'foodCup';
    const amount = food ? (p.food ?? []).reduce((a, f) => a + f.grams, 0) : (p.waterMl ?? 0);
    bowls.push({ kind: food ? 'food' : 'water', x: Math.round(mid.x), y: Math.round(mid.y), radius: Math.round(Math.abs(edge.x - mid.x)), depth: Math.round(Math.abs(foot.y - mid.y)), amount: Math.round(amount * 10) / 10, unit: food ? 'g' : 'mL' });
  }
  const out: Presence = {
    version: HABITAT_VERSION,
    id: meta.id,
    session: meta.session,
    species: 'Psittacus erithacus',
    sex: meta.sex,
    utcMs: Math.round(meta.utcMs),
    body: outwardBox(at(box.x, box.y), at(box.x + box.width, box.y + box.height)),
    pose: poseLabel(s),
    scaleFactor: layout.scaleFactor,
    perch: { x0: p0.x, y0: p0.y, x1: p1.x, y1: p1.y },
    bowls,
  };
  // An egg is not part of the bird: its size does not follow the model's growth scale.
  const vent = drawnVent(drawn, s.bird.room, at, layout.scaleFactor);
  if (vent) out.vent = vent;
  if (meta.ventContact) out.ventContact = { ...meta.ventContact };
  if (meta.books) {
    if (meta.books.took.length > 0) out.took = meta.books.took.map((e) => ({ ...e }));
    out.tookApplied = meta.books.tookApplied.map((a) => ({ ...a }));
  }
  const eggLen = P('repro.eggLengthOfBird') * s.bird.lengthDip;
  const eggH = eggLen * P('repro.eggWidthOfLength');
  const eggs = (s.eggs ?? []).filter((e) => e.room === s.bird.room).map((e) => outwardBox(at(e.x - eggLen / 2, e.y - eggH), at(e.x + eggLen / 2, e.y)));
  if (eggs.length > 0) out.eggs = eggs;
  if (placeInHollow(s)) out.inNest = true;
  const support = supportIn(s, layouts, toPhysical, drawn && drawn.room === s.bird.room ? drawn.place : undefined, meta.nestDepthPx);
  if (support) out.support = support;
  if (meta.drawnMesh) out.drawnMesh = { ...meta.drawnMesh };
  // The parts only from the window that draws the bird's room.
  if (drawn && drawn.room === s.bird.room && drawn.parts.length > 0) {
    out.bodyParts = drawn.parts.map((c) => ({ part: c.part, ...outwardBox(at(c.x, c.y), at(c.x + c.width, c.y + c.height)) }));
    const deep = support?.depthPx ?? 0;
    if (drawn.depth && support !== undefined) out.bodyDepth = { nearPx: deep + drawn.depth.near * layout.scaleFactor, farPx: deep + drawn.depth.far * layout.scaleFactor };
  }
  return out;
}

/* ------------------------------ reading the neighbour ------------------------------ */

type Fields = Record<string, unknown>;

const isFields = (v: unknown): v is Fields => typeof v === 'object' && v !== null && !Array.isArray(v);
const num = (v: unknown, limit: number): number | null => (typeof v === 'number' && Number.isFinite(v) && Math.abs(v) <= limit ? v : null);
const text = (v: unknown): string | null => (typeof v === 'string' && v.trim().length > 0 && v.length <= 200 ? v : null);

function boxOf(v: unknown): Box | null {
  if (!isFields(v)) return null;
  const x = num(v.x, COORD_MAX);
  const y = num(v.y, COORD_MAX);
  const width = num(v.width, SIZE_MAX);
  const height = num(v.height, SIZE_MAX);
  if (x === null || y === null || width === null || height === null || !(width > 0) || !(height > 0)) return null;
  return { x, y, width, height };
}

function segmentOf(v: unknown): Segment | null {
  if (!isFields(v)) return null;
  const x0 = num(v.x0, COORD_MAX);
  const y0 = num(v.y0, COORD_MAX);
  const x1 = num(v.x1, COORD_MAX);
  const y1 = num(v.y1, COORD_MAX);
  if (x0 === null || y0 === null || x1 === null || y1 === null) return null;
  const length = Math.hypot(x1 - x0, y1 - y0);
  return length >= 4 && length <= SIZE_MAX ? { x0, y0, x1, y1 } : null;
}

/** The common head of every habitat file: right version, a name, a run, and a fresh time. */
function headOf(raw: string, nowMs: number): Fields | null {
  if (raw.length === 0 || raw.length > HABITAT_MAX_BYTES) return null;
  let v: unknown;
  try {
    v = JSON.parse(raw);
  } catch {
    return null;
  }
  if (!isFields(v) || v.version !== HABITAT_VERSION) return null;
  if (text(v.id) === null || text(v.session) === null) return null;
  const utcMs = typeof v.utcMs === 'number' && Number.isFinite(v.utcMs) ? v.utcMs : null;
  if (utcMs === null) return null;
  const age = nowMs - utcMs;
  return age >= 0 && age <= HABITAT_STALE_MS ? v : null;
}

/** Another bird as its program shows it. Physical pixels. */
export interface NeighbourBird {
  id: string;
  session: string;
  utcMs: number;
  body: Box;
  perch: Segment | null;
  pose: string | null;
  /**
   * Its bowls. `bounds` is the bowl's own outline where the file gives one (null: not said);
   * otherwise `x`, `y` are read as the middle of the rim, `radius` as half its width and
   * `depth` as how far it reaches down from there (null: not said).
   */
  bowls: Array<{ x: number; y: number; radius: number; depth: number | null; bounds: Box | null; kind: 'food' | 'water' | null; amount: number | null; food?: string }>;
  /** What it took out of others' bowls and waits to be taken off (`took`). */
  took?: TookEntry[];
  /** Up to which seq it has taken off its own bowls what others took (`tookApplied`); absent: it does not take account. */
  tookApplied?: TookApplied[];
  /**
   * The parts of its body as its program publishes them (`bodyParts`), each an upright rectangle:
   * then these are solid and `body` is only what is seen of it. Absent when the file gives none.
   */
  bodyParts?: Array<{ part: BodyPartName } & Box>;
  /** True when its file says it is inside the shared nest hollow (`inNest`); see `insideNest`. */
  inNest?: boolean;
  /** Its sex, as its file says it. */
  sex?: 'Female' | 'Male';
  /** Its vent point (`vent`), in its own program's projection (z its depth). */
  vent?: Vent;
  /** How deep what it stands on lies behind the plane of the room (`depthPx`, negative away from the viewer); its vent's z contains it. */
  depthPx?: number;
  /** The last vent contact its own program measured (`ventContact`). */
  ventContact?: VentContact;
}

/** Largest depth a file may give, physical px (Jako's program reads up to the same). */
const DEPTH_MAX = 4096;

/** Parts of a neighbour's body taken from its file at most. */
export const NEIGHBOUR_PARTS_MAX = 10;

/**
 * The parts of a neighbour's body from its file: entries with a known part name and a usable
 * rectangle; others are left out. Undefined when none is usable (then its `body` is solid), or
 * when it gives more than NEIGHBOUR_PARTS_MAX (a file that cannot be the parts of one bird).
 */
function partsOf(v: unknown): NeighbourBird['bodyParts'] {
  if (!Array.isArray(v) || v.length === 0 || v.length > NEIGHBOUR_PARTS_MAX) return undefined;
  const out: NonNullable<NeighbourBird['bodyParts']> = [];
  for (const p of v as unknown[]) {
    if (!isFields(p) || !(BODY_PART_NAMES as readonly unknown[]).includes(p.part)) continue;
    const box = boxOf(p);
    if (box) out.push({ part: p.part as BodyPartName, ...box });
  }
  return out.length > 0 ? out : undefined;
}

function bowlsOf(v: unknown): NeighbourBird['bowls'] {
  const out: NeighbourBird['bowls'] = [];
  if (!Array.isArray(v)) return out;
  for (const b of v as unknown[]) {
    if (!isFields(b) || out.length >= NEIGHBOUR_BOWLS_MAX) continue;
    const x = num(b.x, COORD_MAX);
    const y = num(b.y, COORD_MAX);
    const radius = num(b.radius, SIZE_MAX);
    if (x === null || y === null || radius === null || !(radius > 0)) continue;
    const depth = num(b.depth, SIZE_MAX);
    const kind = b.kind === 'food' || b.kind === 'water' ? b.kind : null;
    const amount = num(b.amount, 1000);
    const unitOk = kind === 'food' ? b.unit === 'g' : kind === 'water' ? b.unit === 'mL' : false;
    const bowl: NeighbourBird['bowls'][number] = { x, y, radius, depth: depth !== null && depth > 0 ? depth : null, bounds: boxOf(b.bounds), kind, amount: unitOk && amount !== null && amount >= 0 ? amount : null };
    if (typeof b.food === 'string' && /^[a-z][a-z0-9-]{0,31}$/.test(b.food)) bowl.food = b.food;
    out.push(bowl);
  }
  return out;
}

/**
 * Reads another bird's file. Null when it says nothing usable about now: unreadable, another
 * version, stale, dated in the future, a field missing or not a number, or this bird's own id.
 */
export function parseNeighbour(raw: string, nowMs: number, ownId: string): NeighbourBird | null {
  const v = headOf(raw, nowMs);
  if (!v || v.id === ownId) return null;
  const body = boxOf(v.body);
  if (!body) return null;
  const out: NeighbourBird = { id: v.id as string, session: v.session as string, utcMs: v.utcMs as number, body, perch: segmentOf(v.perch), pose: text(v.pose), bowls: bowlsOf(v.bowls) };
  const parts = partsOf(v.bodyParts);
  if (parts) out.bodyParts = parts;
  if (v.inNest === true) out.inNest = true;
  if (v.sex === 'Female' || v.sex === 'Male') out.sex = v.sex;
  const vent = ventFields(v.vent);
  if (vent) out.vent = vent;
  const depthPx = num(v.depthPx, DEPTH_MAX);
  if (depthPx !== null) out.depthPx = depthPx;
  const contact = contactFields(v.ventContact);
  if (contact) out.ventContact = contact;
  const took = tookOf(v.took);
  if (took.length > 0) out.took = took;
  const applied = appliedOf(v.tookApplied);
  if (applied) out.tookApplied = applied;
  return out;
}

/** A vent from a file: three finite coordinates, or nothing (missing, null or broken). */
function ventFields(v: unknown): Vent | null {
  if (!isFields(v)) return null;
  const x = num(v.x, COORD_MAX);
  const y = num(v.y, COORD_MAX);
  const z = num(v.z, COORD_MAX);
  return x === null || y === null || z === null ? null : { x, y, z };
}

/** A vent contact from a file: a session and a stretch of time that does not run backwards. */
function contactFields(v: unknown): VentContact | null {
  if (!isFields(v)) return null;
  const peerSession = text(v.peerSession);
  const fromUtcMs = num(v.fromUtcMs, Number.MAX_SAFE_INTEGER);
  const toUtcMs = num(v.toUtcMs, Number.MAX_SAFE_INTEGER);
  if (peerSession === null || fromUtcMs === null || toUtcMs === null || toUtcMs < fromUtcMs) return null;
  return { peerSession, fromUtcMs, toUtcMs };
}

/**
 * The inside of the hollow, as far as its file says it: the cavity (the room inside its walls,
 * in the plane of the screen; its bottom is the top of the floor), the floor a body stands on,
 * and the rim of the hole a body stands on going in and out. Physical pixels.
 */
export interface NestInside {
  cavity: Box;
  floor: Segment;
  rim: Segment;
  /** A branch across the cavity (`interior.bough`), null when there is none or it is not inside the cavity. */
  bough: Segment | null;
}

/** The shared nest hollow as its program shows it. Physical pixels. */
export interface NestInfo {
  id: string;
  session: string;
  utcMs: number;
  body: Box;
  entrance: Box;
  floor: Point;
  perch: Segment;
  /** Null when the file does not say enough of the inside (then the hollow is only seen from outside). */
  inside: NestInside | null;
  /** How deep its inside lies behind the plane of the room (`depthPx`, negative away from the viewer); absent when it does not say. */
  depthPx?: number;
}

/**
 * How much of the width of the hole its lower rim gives to stand on, when the file does not give
 * the rim (`entranceRim`): the middle of the lower edge of the hole's outline. An assumption about
 * a round hole cut in a wall as thick as a branch, not a measurement.
 */
export const NEST_RIM_SHARE = 0.6;

/**
 * The inside from the file. The cavity is `interior.box` where given; otherwise the room above the
 * floor segment `interior.floor`, `interior.clearHeight` high and as wide as the floor (the file
 * format of 10 December 2026). The rim is `entranceRim` where given, otherwise the middle of the
 * lower edge of `entrance`. Null when a part is missing or they do not fit together: the floor
 * not inside the cavity's width, the rim not above the floor or not over it.
 */
function insideOf(v: Fields, entrance: Box): NestInside | null {
  const interior = isFields(v.interior) ? v.interior : null;
  if (!interior) return null;
  const floor = segmentOf(interior.floor);
  if (!floor) return null;
  const lo = floor.x0 < floor.x1 ? { x0: floor.x0, y0: floor.y0, x1: floor.x1, y1: floor.y1 } : { x0: floor.x1, y0: floor.y1, x1: floor.x0, y1: floor.y0 };
  let cavity = boxOf(interior.box);
  if (!cavity) {
    const clear = num(interior.clearHeight, SIZE_MAX);
    if (clear === null || !(clear > 0)) return null;
    const top = Math.min(lo.y0, lo.y1) - clear;
    cavity = { x: lo.x0, y: top, width: lo.x1 - lo.x0, height: Math.max(lo.y0, lo.y1) - top };
  }
  let rim = segmentOf(v.entranceRim);
  if (!rim) {
    const y = entrance.y + entrance.height;
    const pad = (entrance.width * (1 - NEST_RIM_SHARE)) / 2;
    rim = { x0: entrance.x + pad, y0: y, x1: entrance.x + entrance.width - pad, y1: y };
  }
  const mid = (rim.x0 + rim.x1) / 2;
  const rimY = (rim.y0 + rim.y1) / 2;
  if (mid < lo.x0 || mid > lo.x1 || lo.x0 < cavity.x - 1 || lo.x1 > cavity.x + cavity.width + 1) return null;
  if (rimY >= floorYAt(lo, mid) || rimY <= cavity.y) return null;
  // A branch across the cavity: within its sides, above the floor, under its roof.
  let bough = segmentOf(interior.bough);
  if (bough) {
    const b = bough.x0 <= bough.x1 ? bough : { x0: bough.x1, y0: bough.y1, x1: bough.x0, y1: bough.y0 };
    const inCavity = b.x0 >= cavity.x && b.x1 <= cavity.x + cavity.width && Math.min(b.y0, b.y1) > cavity.y && Math.max(b.y0, b.y1) < floorYAt(lo, (b.x0 + b.x1) / 2);
    bough = inCavity ? b : null;
  }
  return { cavity, floor: lo, rim, bough };
}

/** Height of a segment given left to right at `x`. */
function floorYAt(s: Segment, x: number): number {
  const span = s.x1 - s.x0;
  return Math.abs(span) < 1e-9 ? s.y0 : s.y0 + ((s.y1 - s.y0) * (x - s.x0)) / span;
}

export function parseNest(raw: string, nowMs: number): NestInfo | null {
  const v = headOf(raw, nowMs);
  if (!v) return null;
  const body = boxOf(v.body);
  const entrance = boxOf(v.entrance);
  const perch = segmentOf(v.perch);
  const fx = isFields(v.floor) ? num(v.floor.x, COORD_MAX) : null;
  const fy = isFields(v.floor) ? num(v.floor.y, COORD_MAX) : null;
  if (!body || !entrance || !perch || fx === null || fy === null) return null;
  const depthPx = num(v.depthPx, DEPTH_MAX);
  return { id: v.id as string, session: v.session as string, utcMs: v.utcMs as number, body, entrance, floor: { x: fx, y: fy }, perch, inside: insideOf(v, entrance), ...(depthPx === null ? {} : { depthPx }) };
}

/**
 * What is known of a neighbour's file now. One read can fail although its owner is alive (the
 * file is being replaced at that instant, or is not whole yet); what was read last stays true
 * until it is older than a sample may be.
 */
export function stillSeen<T extends { utcMs: number }>(read: T | null, last: T | null, nowMs: number): T | null {
  if (read) return read;
  if (!last) return null;
  const age = nowMs - last.utcMs;
  return age >= 0 && age <= HABITAT_STALE_MS ? last : null;
}

/**
 * True when a file says neither that its owner is there nor that it is not: it is there but cannot be read
 * now (`undefined`, see HabitatFiles.read), or it is not whole (being written). No file (null), or a whole
 * one that is old, is an answer.
 */
export function noAnswer(raw: string | null | undefined): boolean {
  if (raw === undefined) return true;
  if (raw === null) return false;
  try {
    JSON.parse(raw);
    return false;
  } catch {
    return true;
  }
}

/**
 * When something that is to happen every `periodMs` of real time is due. The turns of the host
 * loop are not counted, the clock is asked: the loop's timer does not fire at its nominal
 * interval (measured on Windows: a 50 ms timer fires every 62.3 ms, which made a "500 ms" file
 * a 623 ms one). The beat keeps its phase, so a late turn does not delay the ones after it;
 * after a stall longer than a period it starts again from now.
 */
export class Beat {
  private nextMs: number | null = null;
  private retry = false;

  constructor(private readonly periodMs: number) {}

  /** `nowMs`: a monotonic clock. The first call only starts the beat. */
  due(nowMs: number): boolean {
    if (this.nextMs === null) {
      this.nextMs = nowMs + this.periodMs;
      return false;
    }
    if (this.retry) {
      this.retry = false;
      return true;
    }
    if (nowMs < this.nextMs) return false;
    this.nextMs += this.periodMs;
    if (this.nextMs <= nowMs) this.nextMs = nowMs + this.periodMs;
    return true;
  }

  /** What was due has failed: it is due again on the next turn, without moving the beat. */
  again(): void {
    this.retry = true;
  }
}

/* ------------------------------ what the bird is told ------------------------------ */

export interface OutsideCommand {
  type: 'outside';
  room: string;
  bodies: Array<{ id: string; x: number; y: number; width: number; height: number; thing?: boolean; part?: boolean; solid?: boolean; hollow?: boolean }>;
  perches: Array<{ id: string; x0: number; y0: number; x1: number; y1: number; hollow?: HollowPart }>;
  bowls?: OutsideBowl[];
}

/**
 * What can be said of the neighbour's bowls besides their shape: per bowl (its index in the
 * neighbour's file), the top of what is drawn in it (room DIP y; null: nothing drawn, or the
 * drawn surfaces are not at hand) and how much can leave it through this bird's beak (took.ts).
 */
export interface BowlContents {
  contentY(i: number): number | null;
  available(i: number): number;
}

/**
 * True when a neighbour is inside the hollow: its file says so (`inNest`) and its trunk is there,
 * the middle of it between the hollow's walls, over its floor and under its roof. The word alone is
 * not enough (28 Dec 2026): both programs draw the same nest file but each says `inNest` of itself,
 * so where the body is remains the only thing the other can see for itself. In front of the hollow
 * (the twig, the hole) a body has the same place on the screen and is in the room: there the word decides.
 */
export function insideNest(neighbour: NeighbourBird, nest: NestInfo | null): boolean {
  if (neighbour.inNest !== true || !nest?.inside) return false;
  const { cavity } = nest.inside;
  const trunk = neighbour.bodyParts?.find((p) => p.part === 'body') ?? neighbour.body;
  const x = trunk.x + trunk.width / 2;
  const y = trunk.y + trunk.height / 2;
  return x > cavity.x && x < cavity.x + cavity.width && y > cavity.y && y < cavity.y + cavity.height;
}

/**
 * What is around the bird, in the DIP of its room: the neighbour's body and its bowls (solid),
 * its branch, the twig in front of the nest, and the nest hollow. `toRoom` maps a physical
 * desktop point into the room. The nest hangs just behind the plane the birds move in (the twig
 * in front of it lies inside its outline): its wood is not in the way of a body in the room. Its
 * hole opens into that plane; the rim of the hole is a place to stand, and from it the inner face
 * of the front wall leads down to the floor of the cavity. Inside, the cavity's walls (left,
 * right, the roof and the wood under the floor, as far out as the nest's outline) are solid; they
 * are given as `hollow` things, solid only for a body that is inside too. A neighbour that is
 * inside (`insideNest`) is solid only there.
 */
export function buildOutside(room: string, neighbour: NeighbourBird | null, nest: NestInfo | null, toRoom: PointMap, contents: BowlContents | null = null): OutsideCommand {
  const out: OutsideCommand = { type: 'outside', room, bodies: [], perches: [], bowls: [] };
  const seg = (id: string, s: Segment, hollow?: HollowPart): void => {
    const a = toRoom({ x: s.x0, y: s.y0 });
    const b = toRoom({ x: s.x1, y: s.y1 });
    out.perches.push(hollow ? { id, x0: a.x, y0: a.y, x1: b.x, y1: b.y, hollow } : { id, x0: a.x, y0: a.y, x1: b.x, y1: b.y });
  };
  const roomBox = (box: Box): { x: number; y: number; width: number; height: number } => {
    const a = toRoom({ x: box.x, y: box.y });
    const b = toRoom({ x: box.x + box.width, y: box.y + box.height });
    return { x: Math.min(a.x, b.x), y: Math.min(a.y, b.y), width: Math.abs(b.x - a.x), height: Math.abs(b.y - a.y) };
  };
  const inNest = neighbour !== null && insideNest(neighbour, nest);
  if (neighbour) {
    // With its parts given, the whole outline is what is seen of the neighbour and only the parts
    // are solid (the empty corners of the outline are not); without them the outline is both.
    const parts = neighbour.bodyParts ?? [];
    const where = inNest ? { hollow: true } : {};
    out.bodies.push(parts.length > 0 ? { id: 'neighbour', ...roomBox(neighbour.body), solid: false, ...where } : { id: 'neighbour', ...roomBox(neighbour.body), ...where });
    if (neighbour.perch) seg('branch', neighbour.perch);
    neighbour.bowls.forEach((bowl, i) => {
      // The outline the neighbour gives is taken as it is; without one it is built from the rim.
      const depth = bowl.depth ?? bowl.radius * NEIGHBOUR_BOWL_DEPTH;
      const c = toRoom(bowl.bounds ? { x: bowl.bounds.x, y: bowl.bounds.y } : { x: bowl.x - bowl.radius, y: bowl.y });
      const d = toRoom(bowl.bounds ? { x: bowl.bounds.x + bowl.bounds.width, y: bowl.bounds.y + bowl.bounds.height } : { x: bowl.x + bowl.radius, y: bowl.y + depth });
      out.bodies.push({ id: `bowl-${i}`, x: Math.min(c.x, d.x), y: Math.min(c.y, d.y), width: Math.abs(d.x - c.x), height: Math.abs(d.y - c.y), thing: true });
      // The bowl to see into and to take from: the middle of its rim, its half width, its depth.
      if (bowl.kind === null) return;
      const mid = toRoom({ x: bowl.x, y: bowl.y });
      const edge = toRoom({ x: bowl.x + bowl.radius, y: bowl.y });
      const foot = toRoom({ x: bowl.x, y: bowl.y + depth });
      const w: OutsideBowl = { id: `bowl-${i}`, kind: bowl.kind, x: mid.x, rimY: mid.y, half: Math.abs(edge.x - mid.x), depth: Math.abs(foot.y - mid.y), contentY: contents?.contentY(i) ?? null, available: contents?.available(i) ?? 0 };
      if (bowl.kind === 'food') w.foodId = bowl.food ?? 'pellet';
      out.bowls?.push(w);
    });
    parts.forEach((p, i) => out.bodies.push({ id: `neighbour-${p.part}-${i}`, ...roomBox(p), part: true, ...where }));
  }
  // The branch the file gives for readers of its first form (`perch`) is the twig in front of the
  // hollow; when it is the branch across the cavity it is that branch, inside.
  const bough = nest?.inside?.bough ?? null;
  const same = (a: Segment, b: Segment): boolean => Math.max(Math.abs(a.x0 - b.x0), Math.abs(a.y0 - b.y0), Math.abs(a.x1 - b.x1), Math.abs(a.y1 - b.y1)) <= 1;
  if (nest && !(bough && same(nest.perch, bough))) seg('nest-twig', nest.perch);
  if (nest?.inside) {
    const { cavity, floor, rim } = nest.inside;
    const mid = (rim.x0 + rim.x1) / 2;
    const rimY = (rim.y0 + rim.y1) / 2;
    seg('nest-entrance', rim, 'entrance');
    seg('nest-floor', floor, 'floor');
    // The wall is climbed straight down from the middle of the rim to the floor under it.
    seg('nest-wall', { x0: mid, y0: rimY, x1: mid, y1: floorYAt(floor, mid) }, 'wall');
    if (bough) seg('nest-bough', bough, 'bough');
    const b = nest.body;
    const left = Math.min(b.x, cavity.x - 1);
    const right = Math.max(b.x + b.width, cavity.x + cavity.width + 1);
    const top = Math.min(b.y, cavity.y - 1);
    const under = Math.max(floor.y0, floor.y1);
    const bottom = Math.max(b.y + b.height, cavity.y + cavity.height + 1, under + 1);
    const wood = (id: string, x0: number, y0: number, x1: number, y1: number): void => {
      out.bodies.push({ id, ...roomBox({ x: x0, y: y0, width: x1 - x0, height: y1 - y0 }), thing: true, hollow: true });
    };
    wood('nest-side-left', left, top, cavity.x, bottom);
    wood('nest-side-right', cavity.x + cavity.width, top, right, bottom);
    wood('nest-roof', cavity.x, top, cavity.x + cavity.width, cavity.y);
    wood('nest-bottom', cavity.x, under, cavity.x + cavity.width, bottom);
  }
  return out;
}
