/**
 * Pure 2D layout shared by drawing and hit testing, in room DIP (y down). No three.js, no DOM.
 */
import type { Dropping, Prop, Snapshot } from '../../core/types';

export interface Rect {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
}

export type DroppingDetail = 'high' | 'low' | 'hidden';

/** Bounding box of a prop: its anchor is the centre of the bottom edge. */
export function propRect(p: Prop): Rect {
  return { x0: p.x - p.widthDip / 2, y0: p.y - p.heightDip, x1: p.x + p.widthDip / 2, y1: p.y };
}

export function inRect(r: Rect, x: number, y: number, pad = 0): boolean {
  return x >= r.x0 - pad && x <= r.x1 + pad && y >= r.y0 - pad && y <= r.y1 + pad;
}

/** Droppings lie on a surface seen slightly from above: ellipses flattened by this factor. */
export const DROPPING_SQUASH = 0.42;
/** Smallest liquid ring that is still easy to see and to click, DIP. */
const MIN_RING_DIP = 11;
/** Marks are drawn larger than life so the three parts stay legible at desktop size. */
const DROPPING_MAGNIFY = 2.2;

export interface DroppingShape {
  /** Centre of the mark in room DIP. */
  cx: number;
  cy: number;
  /** Horizontal radius of the clear liquid ring. */
  ringR: number;
  /** Horizontal radius of the white urate cap. */
  uratesR: number;
  /** Length and thickness of the dark faecal part. */
  faecesLen: number;
  faecesThick: number;
}

/**
 * On-screen size of a dropping from its real components: real size (1 mm = lengthDip/330 DIP for
 * a 33 cm bird) times DROPPING_MAGNIFY, with a floor so a mark never becomes unclickable.
 */
export function droppingShape(d: Dropping, birdLengthDip: number): DroppingShape {
  const dipPerMm = (birdLengthDip / 330) * DROPPING_MAGNIFY;
  const ringR = Math.max(MIN_RING_DIP, (5 + 9 * Math.sqrt(Math.max(0, d.liquidMl))) * dipPerMm);
  const uratesR = Math.max(3.5, (3 + 9 * Math.sqrt(Math.max(0, d.uratesG))) * dipPerMm);
  const faecesLen = Math.max(5.5, (5 + 8 * Math.sqrt(Math.max(0, d.faecesG))) * dipPerMm);
  return {
    cx: d.x,
    cy: d.y - ringR * DROPPING_SQUASH,
    ringR,
    uratesR: Math.min(uratesR, ringR * 0.8),
    faecesLen: Math.min(faecesLen, ringR * 1.5),
    faecesThick: Math.min(faecesLen, ringR * 1.5) * 0.42,
  };
}

/** Area that reacts to the pointer; a little larger than the visible mark. */
export function droppingHit(d: Dropping, birdLengthDip: number, x: number, y: number): boolean {
  const s = droppingShape(d, birdLengthDip);
  const rx = s.ringR + 3;
  const ry = Math.max(6, s.ringR * DROPPING_SQUASH + 3);
  const dx = (x - s.cx) / rx;
  const dy = (y - s.cy) / ry;
  return dx * dx + dy * dy <= 1;
}

export function foodFill(p: Prop): number {
  const cap = p.foodCapacityG ?? 0;
  if (!(cap > 0) || !p.food) return 0;
  const g = p.food.reduce((a, f) => a + Math.max(0, f.grams), 0);
  return Math.min(1, g / cap);
}

export function waterFill(p: Prop): number {
  const cap = p.waterCapacityMl ?? 0;
  if (!(cap > 0)) return 0;
  return Math.min(1, Math.max(0, (p.waterMl ?? 0) / cap));
}

/**
 * Where the "GEÇİCİ MODEL" tag and the sense indicators go: beside the foot of the stand in this
 * room, or the lower right corner when the room has no stand.
 */
export function standAnchor(s: Snapshot, roomKey: string, roomW: number, roomH: number): { x: number; y: number } {
  const stand = s.props.find((p) => p.kind === 'stand' && p.room === roomKey);
  if (stand) return { x: stand.x, y: stand.y };
  return { x: roomW - 90, y: roomH - 6 };
}

/**
 * Where the badge (the tag and the sense indicators) is drawn, as the point at the middle of its
 * lower edge: beside the foot of the stand; in a room whose perch hangs by itself, right under
 * the left half of that perch; else in the lower right corner.
 */
export function badgeAnchor(s: Snapshot, roomKey: string, roomW: number, roomH: number): { x: number; y: number } {
  if (!s.props.some((p) => p.kind === 'stand' && p.room === roomKey)) {
    const perch = s.surfaces.find((f) => f.room === roomKey && f.kind === 'perch' && f.roost);
    if (perch) return { x: perch.x0 + 0.27 * (perch.x1 - perch.x0), y: perch.y0 + 2 * perch.radiusDip + 30 };
  }
  const at = standAnchor(s, roomKey, roomW, roomH);
  return { x: at.x + 62, y: at.y - 14 };
}
