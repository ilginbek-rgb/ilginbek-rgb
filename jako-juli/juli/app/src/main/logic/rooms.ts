/**
 * Rooms from the display list. Pure (no Electron import) so it can be unit tested.
 *
 * One room per display. The room frame is the display's WORK AREA in DIP (taskbar excluded),
 * which is also exactly the bounds of that display's overlay window. Electron reports work
 * areas in DIP already, so mixed scale factors need no conversion here; negative origins
 * (a monitor left of or above the primary) only affect the window bounds, never the room frame.
 */
import type { RoomSpec } from '../../core/types';

export interface Rect {
  x: number;
  y: number;
  width: number;
  height: number;
}

/** The parts of Electron's `Display` this module needs. */
export interface DisplayLike {
  id: number | string;
  workArea: Rect;
  scaleFactor?: number;
}

export interface RoomLayout {
  room: RoomSpec;
  /** Overlay window bounds in screen DIP (integers). */
  bounds: Rect;
  scaleFactor: number;
}

/** Work areas smaller than this (DIP) are ignored as bogus. */
export const MIN_WORK_AREA_DIP = 200;

function finiteRect(r: Rect | undefined): r is Rect {
  return !!r && [r.x, r.y, r.width, r.height].every((v) => typeof v === 'number' && Number.isFinite(v));
}

/**
 * Builds rooms and overlay bounds. Invalid, tiny or duplicate displays are dropped. Exactly one
 * room is primary: the display with `primaryId`, else the first valid one. The result is sorted
 * with the primary first and the rest by key, so equal display sets give equal room lists.
 */
export function buildRoomLayouts(displays: readonly DisplayLike[], primaryId: number | string | null): RoomLayout[] {
  const out: RoomLayout[] = [];
  const seen = new Set<string>();
  for (const d of displays) {
    if (!d || !finiteRect(d.workArea)) continue;
    const key = String(d.id);
    if (key.length === 0 || seen.has(key)) continue;
    const x = Math.round(d.workArea.x);
    const y = Math.round(d.workArea.y);
    const width = Math.round(d.workArea.width);
    const height = Math.round(d.workArea.height);
    if (width < MIN_WORK_AREA_DIP || height < MIN_WORK_AREA_DIP) continue;
    seen.add(key);
    const sf = typeof d.scaleFactor === 'number' && Number.isFinite(d.scaleFactor) && d.scaleFactor > 0 ? d.scaleFactor : 1;
    out.push({ room: { key, widthDip: width, heightDip: height, primary: false }, bounds: { x, y, width, height }, scaleFactor: sf });
  }
  if (out.length === 0) return out;
  const wanted = primaryId === null ? -1 : out.findIndex((l) => l.room.key === String(primaryId));
  const pi = wanted >= 0 ? wanted : 0;
  out.forEach((l, i) => (l.room.primary = i === pi));
  return out.sort((a, b) => (a.room.primary !== b.room.primary ? (a.room.primary ? -1 : 1) : a.room.key < b.room.key ? -1 : a.room.key > b.room.key ? 1 : 0));
}

/**
 * Id of the display that becomes the home ("primary") room: the one the user chose when it is
 * connected, else the system's primary display.
 */
export function homeDisplayId(displays: readonly DisplayLike[], systemPrimaryId: number | string, wanted: string | null): number | string {
  if (wanted !== null && displays.some((d) => d && String(d.id) === wanted)) return wanted;
  return systemPrimaryId;
}

/**
 * Setting to store for a start-up request (`PAPAGAN_HOME_DISPLAY`): "primary", "secondary" (the
 * first display that is not the system primary) or a display id. undefined = nothing connected
 * matches, keep the stored setting.
 */
export function homeDisplayFromRequest(request: string, displays: readonly DisplayLike[], systemPrimaryId: number | string): string | null | undefined {
  const req = request.trim();
  if (req === 'primary') return null;
  if (req === 'secondary') {
    const other = displays.find((d) => d && String(d.id) !== String(systemPrimaryId));
    return other ? String(other.id) : undefined;
  }
  return req.length > 0 && displays.some((d) => d && String(d.id) === req) ? req : undefined;
}

/** Key of the room after `currentKey` in key order (wraps around); null when there is no other room. */
export function nextRoomKey(layouts: readonly RoomLayout[], currentKey: string): string | null {
  const keys = layouts.map((l) => l.room.key).sort();
  if (keys.length < 2) return null;
  const i = keys.indexOf(currentKey);
  return keys[(i + 1) % keys.length] ?? null;
}

export function roomsOf(layouts: readonly RoomLayout[]): RoomSpec[] {
  return layouts.map((l) => ({ ...l.room }));
}

/** Fallback when the display list is empty or unusable: one 1280x720 primary room. */
export function fallbackLayout(): RoomLayout {
  return { room: { key: 'fallback', widthDip: 1280, heightDip: 720, primary: true }, bounds: { x: 0, y: 0, width: 1280, height: 720 }, scaleFactor: 1 };
}

/** true when two layout lists would need different overlay windows. */
export function layoutsDiffer(a: readonly RoomLayout[], b: readonly RoomLayout[]): boolean {
  if (a.length !== b.length) return true;
  return a.some((l, i) => {
    const m = b[i];
    return (
      !m ||
      m.room.key !== l.room.key ||
      m.room.primary !== l.room.primary ||
      m.scaleFactor !== l.scaleFactor ||
      m.bounds.x !== l.bounds.x ||
      m.bounds.y !== l.bounds.y ||
      m.bounds.width !== l.bounds.width ||
      m.bounds.height !== l.bounds.height
    );
  });
}

/** Rooms that get an overlay window in this version: only the primary. */
export function overlayLayouts(layouts: readonly RoomLayout[]): RoomLayout[] {
  return layouts.filter((l) => l.room.primary);
}
