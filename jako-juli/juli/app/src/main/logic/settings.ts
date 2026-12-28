/**
 * App-level settings file (`settings.json` in the data directory). Not part of the bird's
 * SimState: tray mute, dropping detail, the panel window size and the display the stand is on. Pure parse/merge helpers.
 */
import { CAMERA_NAME_MAX } from '../../shared/ipc';
import type { UiSettings } from '../../shared/ipc';

export interface AppSettings {
  ui: UiSettings;
  panel: { width: number; height: number };
  /**
   * Display (Electron display id as text) whose work area is the bird's home room.
   * null = the system's primary display. Ignored while that display is not connected.
   */
  homeDisplay: string | null;
}

export const PANEL_MIN = { width: 380, height: 420 };
export const PANEL_DEFAULT = { width: 640, height: 760 };
const PANEL_MAX = 4000;

export function defaultSettings(): AppSettings {
  return { ui: { muted: false, droppingDetail: 'high', microphone: false, camera: false, cameraName: '' }, panel: { ...PANEL_DEFAULT }, homeDisplay: null };
}

function clampSize(v: unknown, min: number, fallback: number): number {
  return typeof v === 'number' && Number.isFinite(v) ? Math.round(Math.min(PANEL_MAX, Math.max(min, v))) : fallback;
}

/** Parses the file text; anything missing or malformed falls back to the default. Never throws. */
export function parseSettings(text: string | null): AppSettings {
  const d = defaultSettings();
  if (text === null) return d;
  let raw: unknown;
  try {
    raw = JSON.parse(text);
  } catch {
    return d;
  }
  if (typeof raw !== 'object' || raw === null) return d;
  const r = raw as { ui?: Record<string, unknown>; panel?: Record<string, unknown>; homeDisplay?: unknown };
  const ui = r.ui ?? {};
  const panel = r.panel ?? {};
  return {
    ui: {
      muted: ui.muted === true,
      droppingDetail: ui.droppingDetail === 'low' || ui.droppingDetail === 'hidden' ? ui.droppingDetail : 'high',
      // Off unless the user switches it on: listening to the room is theirs to decide.
      microphone: ui.microphone === true,
      // The same for looking at the room.
      camera: ui.camera === true,
      cameraName: typeof ui.cameraName === 'string' && ui.cameraName.trim().length <= CAMERA_NAME_MAX ? ui.cameraName.trim() : '',
    },
    panel: {
      width: clampSize(panel.width, PANEL_MIN.width, d.panel.width),
      height: clampSize(panel.height, PANEL_MIN.height, d.panel.height),
    },
    homeDisplay: typeof r.homeDisplay === 'string' && r.homeDisplay.length > 0 && r.homeDisplay.length <= 40 ? r.homeDisplay : null,
  };
}

export function serializeSettings(s: AppSettings): string {
  return JSON.stringify(s, null, 2);
}
