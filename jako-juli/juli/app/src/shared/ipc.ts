/**
 * IPC contract between the Electron main process and the renderer windows.
 * Preload scripts expose `window.papagan: PapaganBridge` through contextBridge.
 */
import type {
  Command,
  CommandResult,
  FoodItem,
  OfflineReport,
  ParamDef,
  SimEvent,
  Snapshot,
} from '../core/types';

export const IPC = {
  /** main -> renderer */
  snapshot: 'sim:snapshot',
  events: 'sim:events',
  /** renderer -> main (invoke) */
  command: 'sim:command',
  getStatic: 'app:getStatic',
  exportSave: 'save:export',
  deleteAllData: 'save:deleteAll',
  getOfflineReport: 'save:offlineReport',
  listBackups: 'save:listBackups',
  restoreBackup: 'save:restoreBackup',
  /** renderer -> main (send) */
  setInteractive: 'overlay:setInteractive',
  overlayAck: 'overlay:ack',
  /** Overlay could not start (e.g. no WebGL); main stops recreating it and tells the user. */
  overlayFailed: 'overlay:failed',
  openPanel: 'app:openPanel',
  /** Where the parts of the drawn bird are now (rectangles of the posed model); see BodyReport. */
  overlayBody: 'overlay:body',
  /** The surfaces an overlay draws, as triangles (see main/logic/sceneFile.ts SceneReport). */
  overlayScene: 'overlay:scene',
  /** main -> panel: what the bird's eye sees of the neighbour's drawn surfaces (NeighbourViewShown; null: nothing). */
  neighbourView: 'habitat:neighbourView',
  e2eReport: 'e2e:report',
  /** main -> renderer: app-level display settings (tray "Sessiz", dropping detail). */
  settings: 'app:settings',
  /** renderer -> main (invoke): change app-level display settings. */
  setSettings: 'app:setSettings',
} as const;

export type DroppingDetailSetting = 'high' | 'low' | 'hidden';

/** The parts of the body named in what an overlay reports of the drawn bird. */
export const BODY_PART_NAMES = ['body', 'head', 'neck', 'tail', 'foot', 'wing'] as const;
export type BodyPartName = (typeof BODY_PART_NAMES)[number];

/** A part of the drawn bird: the upright rectangle (room DIP, y down, `y` its top) its visible surface takes up. */
export interface BodyPartBox {
  part: BodyPartName;
  x: number;
  y: number;
  width: number;
  height: number;
}

/** What an overlay reports of the bird it draws: its room and the rectangles of its parts. */
export interface BodyReport {
  room: string;
  parts: BodyPartBox[];
  /** The vent (cloaca) of the drawn skin (room DIP, y down; z the drawn depth). */
  vent?: { x: number; y: number; z: number };
  /** The nearest and the farthest drawn point of the body from the viewer (DIP, larger is nearer; 0 the plane of the room). */
  depth?: { near: number; far: number };
  /** The surface the bird stands on in this drawing (its id; null: on none, it flies). The core may be further on by the time this is read. */
  place?: string | null;
}

/** Most parts one report may hold. */
export const BODY_REPORT_MAX = 16;

/** App-level settings owned by the main process (not part of the bird's SimState). */
export interface UiSettings {
  muted: boolean;
  droppingDetail: DroppingDetailSetting;
  /** The bird may hear the room through the microphone (numbers only; nothing is recorded). */
  microphone: boolean;
  /** The bird may see the room through the camera (light levels of a coarse grid only; nothing is recorded). */
  camera: boolean;
  /**
   * Which camera is the bird's eye: part of the device's name as the system shows it (case does
   * not matter). With a name the eye uses that camera and no other, however the system orders
   * its cameras. '' = the system's own camera first, then any other that delivers pictures.
   */
  cameraName: string;
}

/** Longest camera name kept in the settings. */
export const CAMERA_NAME_MAX = 80;

export interface StaticInfo {
  version: string;
  foods: FoodItem[];
  params: ParamDef[];
  /** true when the 3D bird is the code-built placeholder, not a purchased model. */
  placeholderModel: boolean;
  e2e: boolean;
  /** Which window this is. */
  role: 'overlay' | 'panel';
  /** Room key shown by this overlay window (overlay role only). */
  roomKey?: string;
  /**
   * Turkish notices the shell wants the user to see (for example what was recovered when the
   * save file was damaged). Panel role only; empty when there is nothing to report.
   */
  noticesTr?: string[];
}

export interface BackupInfo {
  file: string;
  savedAtRealMs: number;
  sizeBytes: number;
}

/** What the bird's eye sees of the neighbour's surfaces, for the panel: per pixel sRGB and group (0 nothing, 1..6 the neighbour's, 9..14 its own). */
export interface NeighbourViewShown {
  cols: number;
  rows: number;
  rgb: number[];
  group: number[];
  /** Pixels in which the neighbour's body is seen. */
  pixels: number;
}

export interface PapaganBridge {
  onSnapshot(cb: (s: Snapshot) => void): () => void;
  /** Panel only: what the bird's eye sees of the neighbour's drawn surfaces (null when it has none). */
  onNeighbourView?(cb: (v: NeighbourViewShown | null) => void): () => void;
  onEvents(cb: (e: SimEvent[]) => void): () => void;
  command(cmd: Command): Promise<CommandResult>;
  getStatic(): Promise<StaticInfo>;
  /** Overlay only: true = this window should receive mouse clicks now. */
  setInteractive(on: boolean): void;
  /** Overlay only: confirms that a snapshot was rendered (watchdog). */
  ack(tick: number): void;
  /** Overlay only: the window cannot draw at all (start failure); `reason` is diagnostic text. */
  reportFailure?(reason: string): void;
  /** Overlay only: where the parts of the bird it draws are now (published for the neighbouring bird). */
  reportBody?(report: BodyReport): void;
  /** The surfaces the overlay draws, as triangles, for the shared P3D1 file. */
  reportScene?(report: { room: string; positions: Float32Array; colours: Uint8Array; indices: Uint32Array; place?: string | null }): void;
  openPanel(tab?: string): void;
  exportSave(): Promise<{ ok: boolean; path?: string; messageTr?: string }>;
  deleteAllData(): Promise<{ ok: boolean; messageTr?: string }>;
  getOfflineReport(): Promise<OfflineReport | null>;
  listBackups(): Promise<BackupInfo[]>;
  restoreBackup(file: string): Promise<{ ok: boolean; messageTr?: string }>;
  /** Current app settings arrive right after subscribing and on every change. */
  onSettings(cb: (s: UiSettings) => void): () => void;
  setSettings(patch: Partial<UiSettings>): Promise<UiSettings>;
  /** E2E harness only. */
  e2eReport(data: unknown): void;
}

declare global {
  interface Window {
    papagan: PapaganBridge;
  }
}
