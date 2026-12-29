/**
 * Validation of everything that arrives from a renderer over IPC. Pure (no Electron import).
 * A renderer is treated as untrusted: unknown command types, wrong field types and extra fields
 * are rejected or stripped before anything reaches the simulation core.
 */
import { FRAMES_MAX, validSound } from '../../core/neuro/cochlea';
import { SIGHT_FRAMES_MAX, validSight } from '../../core/neuro/retina';
import type { Command } from '../../core/types';
import { BODY_PART_NAMES, BODY_REPORT_MAX, CAMERA_NAME_MAX } from '../../shared/ipc';
import type { BodyPartBox, BodyPartName, BodyReport, DroppingDetailSetting, UiSettings } from '../../shared/ipc';
import { isSafeBackupName } from '../persist/names';

export type Checked<T> = { ok: true; value: T } | { ok: false; messageTr: string };

const BAD = (messageTr: string): { ok: false; messageTr: string } => ({ ok: false, messageTr });
const MAX_TEXT = 200;
const MAX_ID = 64;

function isObj(v: unknown): v is Record<string, unknown> {
  return typeof v === 'object' && v !== null && !Array.isArray(v);
}
function num(v: unknown): v is number {
  return typeof v === 'number' && Number.isFinite(v);
}
function text(v: unknown, max: number): v is string {
  return typeof v === 'string' && v.length <= max;
}

/** Checks a value against the `Command` union and returns a fresh object with only known fields. */
export function validateCommand(raw: unknown): Checked<Command> {
  if (!isObj(raw) || typeof raw.type !== 'string') return BAD('Geçersiz komut.');
  const c = raw;
  const wrong = BAD('Komutun alanları geçersiz.');
  switch (c.type) {
    case 'setName':
      return text(c.name, MAX_TEXT) ? { ok: true, value: { type: 'setName', name: c.name } } : wrong;
    case 'addFood':
      return text(c.foodId, MAX_ID) && num(c.grams) ? { ok: true, value: { type: 'addFood', foodId: c.foodId, grams: c.grams } } : wrong;
    case 'emptyFoodCup':
    case 'cleanAll':
      return { ok: true, value: { type: c.type } };
    case 'refillWater':
      if (c.ml === undefined) return { ok: true, value: { type: 'refillWater' } };
      return num(c.ml) ? { ok: true, value: { type: 'refillWater', ml: c.ml } } : wrong;
    case 'cleanDropping':
      return Number.isSafeInteger(c.id) ? { ok: true, value: { type: 'cleanDropping', id: c.id as number } } : wrong;
    case 'setSpeed':
      return num(c.speed) ? { ok: true, value: { type: 'setSpeed', speed: c.speed } } : wrong;
    case 'setPaused':
      return typeof c.paused === 'boolean' ? { ok: true, value: { type: 'setPaused', paused: c.paused } } : wrong;
    case 'pointer':
      return text(c.room, MAX_ID) && num(c.x) && num(c.y) && num(c.speedDipS)
        ? { ok: true, value: { type: 'pointer', room: c.room, x: c.x, y: c.y, speedDipS: c.speedDipS } }
        : wrong;
    case 'setSenses': {
      if ((c.camera !== undefined && typeof c.camera !== 'boolean') || (c.microphone !== undefined && typeof c.microphone !== 'boolean')) return wrong;
      const value: Command = { type: 'setSenses' };
      if (typeof c.camera === 'boolean') value.camera = c.camera;
      if (typeof c.microphone === 'boolean') value.microphone = c.microphone;
      return { ok: true, value };
    }
    case 'hear': {
      // Only the two known fields of each frame are passed on.
      if (!Array.isArray(c.frames) || c.frames.length === 0 || c.frames.length > FRAMES_MAX || !c.frames.every(validSound)) return wrong;
      return { ok: true, value: { type: 'hear', frames: c.frames.map((f) => ({ dtS: f.dtS, bands: f.bands.slice() })) } };
    }
    case 'see': {
      // Only the known fields of each frame are passed on.
      if (!Array.isArray(c.frames) || c.frames.length === 0 || c.frames.length > SIGHT_FRAMES_MAX || !c.frames.every(validSight)) return wrong;
      return {
        ok: true,
        value: {
          type: 'see',
          frames: c.frames.map((f) => ({ dtS: f.dtS, cells: f.cells.slice(), ...(f.fovea ? { fovea: f.fovea.slice() } : {}), ...(f.colour ? { colour: f.colour.slice() } : {}), ...(f.centre ? { centre: f.centre.slice() } : {}), ...(f.aim ? { aim: f.aim.slice() } : {}) })),
        },
      };
    }
    case 'setBirdSize':
      return num(c.lengthDip) ? { ok: true, value: { type: 'setBirdSize', lengthDip: c.lengthDip } } : wrong;
    case 'setOfflinePolicy':
      return c.policy === 'maintenance' || c.policy === 'nearReal' ? { ok: true, value: { type: 'setOfflinePolicy', policy: c.policy } } : wrong;
    case 'setLights':
      return num(c.onHour) && num(c.offHour) ? { ok: true, value: { type: 'setLights', onHour: c.onHour, offHour: c.offHour } } : wrong;
    default:
      return BAD('Bilinmeyen komut.');
  }
}

/** Panel tabs the shell may open. */
export const PANEL_TABS = ['bakim', 'izle', 'durum', 'besinler', 'kayit', 'hakkinda'] as const;
export type PanelTab = (typeof PANEL_TABS)[number];

export function validateTab(raw: unknown): PanelTab | null {
  return typeof raw === 'string' && (PANEL_TABS as readonly string[]).includes(raw) ? (raw as PanelTab) : null;
}

/** The panel tab a start-up argument `--panel=<tab>` names (a known tab only), else null. */
export function panelTabFromArgv(argv: readonly string[]): PanelTab | null {
  for (const a of argv) {
    if (typeof a === 'string' && a.startsWith('--panel=')) return validateTab(a.slice('--panel='.length));
  }
  return null;
}

export function validateBackupFile(raw: unknown): Checked<string> {
  return isSafeBackupName(raw) ? { ok: true, value: raw } : BAD('Geçersiz yedek dosyası adı.');
}

/**
 * What an overlay reports of the bird it draws (IPC.overlayBody), or null when it is not a
 * usable report: a room key, and at most BODY_REPORT_MAX rectangles of a named part with
 * finite coordinates and a positive size, all within a sane size.
 */
export function validateBodyReport(raw: unknown): BodyReport | null {
  if (typeof raw !== 'object' || raw === null) return null;
  const { room, parts, vent, depth, place } = raw as { room?: unknown; parts?: unknown; vent?: unknown; depth?: unknown; place?: unknown };
  if (typeof room !== 'string' || room.length === 0 || room.length > 200) return null;
  if (!Array.isArray(parts) || parts.length === 0 || parts.length > BODY_REPORT_MAX) return null;
  const out: BodyPartBox[] = [];
  const fine = (v: unknown, limit: number): v is number => typeof v === 'number' && Number.isFinite(v) && Math.abs(v) <= limit;
  for (const c of parts as unknown[]) {
    if (typeof c !== 'object' || c === null) return null;
    const { part, x, y, width, height } = c as { part?: unknown; x?: unknown; y?: unknown; width?: unknown; height?: unknown };
    if (!(BODY_PART_NAMES as readonly unknown[]).includes(part)) return null;
    if (!fine(x, 1e5) || !fine(y, 1e5) || !fine(width, 4000) || !fine(height, 4000) || !(width > 0) || !(height > 0)) return null;
    out.push({ part: part as BodyPartName, x, y, width, height });
  }
  const report: BodyReport = { room, parts: out };
  if (vent !== undefined) {
    if (typeof vent !== 'object' || vent === null) return null;
    const { x, y, z } = vent as { x?: unknown; y?: unknown; z?: unknown };
    if (!fine(x, 1e5) || !fine(y, 1e5) || !fine(z, 1e5)) return null;
    report.vent = { x, y, z };
  }
  if (depth !== undefined) {
    if (typeof depth !== 'object' || depth === null) return null;
    const { near, far } = depth as { near?: unknown; far?: unknown };
    if (!fine(near, 1e5) || !fine(far, 1e5) || far > near) return null;
    report.depth = { near, far };
  }
  if (place !== undefined) {
    if (place !== null && (typeof place !== 'string' || place.length === 0 || place.length > 200)) return null;
    report.place = place;
  }
  return report;
}

export function validateTick(raw: unknown): number | null {
  return Number.isSafeInteger(raw) && (raw as number) >= 0 ? (raw as number) : null;
}

function isDetail(v: unknown): v is DroppingDetailSetting {
  return v === 'high' || v === 'low' || v === 'hidden';
}

/** Accepts a partial settings object; unknown keys are dropped, wrong types rejected. */
export function validateSettingsPatch(raw: unknown): Checked<Partial<UiSettings>> {
  if (!isObj(raw)) return BAD('Geçersiz ayar.');
  const out: Partial<UiSettings> = {};
  if (raw.muted !== undefined) {
    if (typeof raw.muted !== 'boolean') return BAD('Geçersiz ayar.');
    out.muted = raw.muted;
  }
  if (raw.droppingDetail !== undefined) {
    if (!isDetail(raw.droppingDetail)) return BAD('Geçersiz ayar.');
    out.droppingDetail = raw.droppingDetail;
  }
  if (raw.microphone !== undefined) {
    if (typeof raw.microphone !== 'boolean') return BAD('Geçersiz ayar.');
    out.microphone = raw.microphone;
  }
  if (raw.camera !== undefined) {
    if (typeof raw.camera !== 'boolean') return BAD('Geçersiz ayar.');
    out.camera = raw.camera;
  }
  if (raw.cameraName !== undefined) {
    if (typeof raw.cameraName !== 'string' || raw.cameraName.trim().length > CAMERA_NAME_MAX) return BAD('Geçersiz ayar.');
    out.cameraName = raw.cameraName.trim();
  }
  return { ok: true, value: out };
}

/** Commands after which the state is worth saving soon (naming, care, options). */
export function isImportantCommand(cmd: Command): boolean {
  switch (cmd.type) {
    case 'setName':
    case 'addFood':
    case 'emptyFoodCup':
    case 'refillWater':
    case 'cleanDropping':
    case 'cleanAll':
    case 'setPaused':
    case 'setBirdSize':
    case 'setOfflinePolicy':
    case 'setLights':
      return true;
    default:
      return false;
  }
}
