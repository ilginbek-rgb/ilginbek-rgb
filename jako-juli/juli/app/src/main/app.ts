/**
 * The Electron shell: windows, tray, displays, power events and lifecycle around the SimHost.
 */
import { app, nativeImage, powerMonitor, screen, session } from 'electron';
import type { NativeImage } from 'electron';
import { randomUUID } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, unlinkSync } from 'node:fs';
import path from 'node:path';
import type { Snapshot, SimEvent } from '../core/types';
import { IPC } from '../shared/ipc';
import type { BodyReport, UiSettings } from '../shared/ipc';
import { encodeP3D, P3D_MAX_BYTES, P3D_STALE_MS, parseP3D, SCENE_FRESH_MS, SCENE_WRITE_MS } from './logic/sceneFile';
import type { SceneReport, SceneSeen } from './logic/sceneFile';
import { contentTop, meshToRoom, ownMesh, seenBody, silhouette, viewFrom } from './logic/neighbourView';
import { TookBooks } from './logic/took';
import type { NeighbourView, RoomMesh } from './logic/neighbourView';
import { HabitatFiles } from './habitat';
import { SimHost } from './host';
import type { StartInfo } from './host';
import { Beat, BODY_PARTS_FRESH_MS, buildOutside, buildPresence, HABITAT_PUBLISH_MS, HABITAT_READ_MS, HABITAT_STALE_MS, noAnswer, ownVentAt, parseNeighbour, parseNest, stillSeen, supportIn } from './logic/habitat';
import { MutualContactMeter, VentContactTracker } from './logic/mating';
import type { NeighbourBird, NestInfo, OutsideCommand, Presence as HabitatFile } from './logic/habitat';
import { parrotIconPng } from './logic/icon';
import { HOST_TICK_MS } from './logic/hostClock';
import { Presence } from './logic/onTop';
import { LogFile } from './logfile';
import { GazeTrace } from './logic/gazeTrace';
import type { DisplayLike, RoomLayout } from './logic/rooms';
import { buildRoomLayouts, fallbackLayout, homeDisplayFromRequest, homeDisplayId, layoutsDiffer, nextRoomKey, roomsOf } from './logic/rooms';
import { chooseSettings, defaultSettings, serializeSettings } from './logic/settings';
import type { AppSettings } from './logic/settings';
import type { PanelTab } from './logic/validate';
import { registerIpc } from './ipc';
import { OverlayManager } from './overlays';
import { PanelWindow } from './panel';
import { atomicWriteFileSync } from './persist/atomicWrite';
import { hardenSession, installAppProtocol } from './security';
import { AppTray } from './tray';

export interface ShellConfig {
  dataDir: string;
  /** The dist/ directory (contains main/, preload/, renderer/). */
  distDir: string;
  e2e: boolean;
  exportPath: string | null;
  seed: number | undefined;
  /** Start-up request for the home display: "primary", "secondary" or a display id; null = keep the setting. */
  homeDisplay: string | null;
  /** Start-up request for the ear; null = leave the setting as it is. */
  microphone: boolean | null;
  /** Start-up request for the eye; null = leave the setting as it is. */
  camera: boolean | null;
  /** Start-up request for which camera is the eye (part of its name; '' = no choice); null = leave the setting as it is. */
  cameraName: string | null;
  /** Start-up request for the bird's drawn length in DIP; null = leave it as it is. */
  birdSize: number | null;
}

/** Panel snapshots are throttled to this interval (the panel redraws at most 4 times a second). */
const PANEL_SNAPSHOT_MS = 250;
/** Display events are debounced: Windows sends several per change. */
const DISPLAY_DEBOUNCE_MS = 400;

const monoMs = (): number => Number(process.hrtime.bigint() / 1_000_000n);

/** Whether somebody is at the screen, from the system's idle report (`keepOnTop` asks twice a second). */
const presence = new Presence();
/** Why nobody counts as being at the screen now, or null. When the system cannot be asked: null. */
const userAway = (nowMs: number): string | null => {
  try {
    // The threshold only separates 'active' from 'idle'; what is used here is 'locked'.
    return presence.look(nowMs, powerMonitor.getSystemIdleState(60), powerMonitor.getSystemIdleTime());
  } catch {
    return null;
  }
};

/** While the bird hears, a line about its brain goes to the log this often. */
const BRAIN_LOG_MS = 20_000;
/** How often the log gives the reproductive body (its hormones change over hours). */
const REPRO_LOG_MS = 10 * 60_000;

export class Shell {
  host!: SimHost;
  overlays!: OverlayManager;
  panel!: PanelWindow;
  tray!: AppTray;
  startInfo!: StartInfo;
  settings: AppSettings;
  layouts: RoomLayout[] = [];
  icon!: NativeImage;
  readonly rendererLog: unknown[] = [];
  private loop: NodeJS.Timeout | null = null;
  private lastPanelMono = -Infinity;
  private displayTimer: NodeJS.Timeout | null = null;
  private suspendedAtWall: number | null = null;
  private quitting = false;
  /** The files through which this bird and the neighbouring bird's program see each other. */
  private habitat: HabitatFiles | null = null;
  private readonly habitatSession = randomUUID().replace(/-/g, '');
  private habitatId = '';
  private habitatSex: 'Female' | 'Male' = 'Female';
  private lastSnapshot: Snapshot | null = null;
  private lastOutside = '';
  /** The opening (host.openings) the bird was last told its surroundings of, and when the first look after it was. */
  private toldOpening = -1;
  private firstLookMs: number | null = null;
  private lastPlaces = '';
  private lastNeighbour: NeighbourBird | null = null;
  /** The books of the bowls with the neighbour (took.ts): kept in a file of their own, which outlives the presence file. */
  private readonly books = new TookBooks();
  private booksFile = '';
  private booksSaved = '';
  private lastNest: NestInfo | null = null;
  /** The last report of where the parts of the drawn bird are, and when it came (monotonic ms). */
  private lastBody: { report: BodyReport; atMono: number } | null = null;
  private lastScene: { report: SceneReport; atMono: number } | null = null;
  private sceneRefused = false;
  private lastSceneWriteMono = -Infinity;
  /** The neighbour's drawn surfaces as last read (jako.p3d), and whether the log last said seen or gone. */
  private neighbourScene: SceneSeen | null = null;
  /** This bird's own measurement of vent contact with the neighbour, and the mutual stretches already told to its body. */
  private readonly ventTracker = new VentContactTracker();
  private readonly ventMutual = new MutualContactMeter();
  private ventLogged: number | null = null;
  private neighbourSceneState = '';
  /** The neighbour's surfaces in the room (DIP), its body's outline, and what the eye last saw of it. */
  private roomMesh: { utcMs: number; room: string; mesh: RoomMesh; shape: Array<{ x: number; y: number; width: number; height: number }>; viewKey: string; seen: { x: number; y: number; width: number; height: number; pixels: number } | null; looked: boolean } | null = null;
  private lastViewSentMono = -Infinity;
  private lastViewMono = -Infinity;
  private viewShown = false;

  /** The log lines, also on disk in the data folder (not in an E2E run): the app may have no console. */
  private readonly logFile: LogFile | null;

  constructor(readonly cfg: ShellConfig) {
    this.logFile = cfg.e2e ? null : new LogFile(path.join(cfg.dataDir, 'log'));
    const read = chooseSettings(this.readText(this.settingsPath), this.readText(this.settingsCopyPath));
    this.settings = read.settings;
    this.log(`settings from ${read.from}${read.lost ? ' (settings.json is missing or cannot be read)' : ''}: microphone ${this.settings.ui.microphone ? 'on' : 'off'}, camera ${this.settings.ui.camera ? 'on' : 'off'}`);
    // Both files again, so that one lost file does not wait for the next change of a setting.
    if (read.lost || (read.from === 'file' && !existsSync(this.settingsCopyPath))) this.saveSettings();
  }

  log(msg: string): void {
    const line = `[papagan] ${msg}`;
    console.log(line);
    this.logFile?.write(line);
  }

  private get settingsPath(): string {
    return path.join(this.cfg.dataDir, 'settings.json');
  }

  /** The same settings once more, read only when settings.json is missing or cannot be read. */
  private get settingsCopyPath(): string {
    return path.join(this.cfg.dataDir, 'settings.copy.json');
  }

  private readText(file: string): string | null {
    try {
      return existsSync(file) ? readFileSync(file, 'utf8') : null;
    } catch {
      return null;
    }
  }

  private saveSettings(): void {
    const text = serializeSettings(this.settings);
    // The copy first: whichever of the two is left after a crash, the copy is never the older one.
    for (const file of [this.settingsCopyPath, this.settingsPath]) {
      try {
        atomicWriteFileSync(file, text);
      } catch (err) {
        this.log(`${path.basename(file)} not saved: ${String(err)}`);
      }
    }
  }

  /* ------------------------------ start ------------------------------ */

  start(): void {
    installAppProtocol(path.join(this.cfg.distDir, 'renderer'));
    hardenSession(
      () => this.micAllowed(),
      () => this.cameraAllowed(),
    );
    this.icon = nativeImage.createFromBuffer(parrotIconPng(32));
    if (this.cfg.homeDisplay !== null) {
      const wanted = homeDisplayFromRequest(this.cfg.homeDisplay, screen.getAllDisplays(), screen.getPrimaryDisplay().id);
      if (wanted !== undefined && wanted !== this.settings.homeDisplay) {
        this.settings.homeDisplay = wanted;
        this.saveSettings();
      }
    }
    if (this.cfg.microphone !== null && this.cfg.microphone !== this.settings.ui.microphone) {
      this.settings.ui = { ...this.settings.ui, microphone: this.cfg.microphone };
      this.saveSettings();
    }
    if (this.cfg.camera !== null && this.cfg.camera !== this.settings.ui.camera) {
      this.settings.ui = { ...this.settings.ui, camera: this.cfg.camera };
      this.saveSettings();
    }
    if (this.cfg.cameraName !== null && this.cfg.cameraName !== this.settings.ui.cameraName) {
      this.settings.ui = { ...this.settings.ui, cameraName: this.cfg.cameraName };
      this.saveSettings();
    }
    this.layouts = this.currentLayouts();
    this.overlays = new OverlayManager(path.join(this.cfg.distDir, 'preload', 'overlay.cjs'), monoMs, (m) => this.log(m), {
      onFailure: (reasonTr) => this.showNotice(reasonTr),
      onSessionEnd: () => this.sessionEnd(),
    }, userAway);
    this.panel = new PanelWindow({
      preload: path.join(this.cfg.distDir, 'preload', 'panel.cjs'),
      icon: this.icon,
      size: () => this.settings.panel,
      rememberSize: (size) => {
        this.settings.panel = size;
        this.saveSettings();
      },
      log: (m) => this.log(m),
      onSessionEnd: () => this.sessionEnd(),
    });
    const gazeFile = new LogFile(path.join(this.cfg.dataDir, 'log'), undefined, 512 * 1024, 'bakis-izi');
    this.host = new SimHost({
      storeDir: path.join(this.cfg.dataDir, 'save'),
      nowWall: () => Date.now(),
      nowMono: monoMs,
      tzOffsetMin: () => -new Date().getTimezoneOffset(),
      seed: this.cfg.seed,
      log: (m) => this.log(m),
      sink: { snapshot: (s) => this.pushSnapshot(s), events: (e) => this.pushEvents(e) },
      // The gaze trace (vision note §18.26): numbers only, its own file beside the log, two of 512 KB at most.
      ...(this.cfg.e2e ? {} : { gazeTrace: new GazeTrace((line) => gazeFile.write(line)) }),
    });
    this.startInfo = this.host.start(roomsOf(this.layouts));
    // No window has opened the microphone yet, whatever the save says.
    this.host.command({ type: 'setSenses', camera: false, microphone: false });
    // The closed time has been caught up (host.start): from now on the bird lives in front of someone.
    this.host.command({ type: 'live', on: true });
    if (this.cfg.birdSize !== null) {
      // The same command as the panel's size field; the simulation refuses a length it cannot show.
      const done = this.host.command({ type: 'setBirdSize', lengthDip: this.cfg.birdSize });
      this.log(`bird size request ${this.cfg.birdSize} DIP: ${done.ok ? 'applied' : `refused (${done.messageTr ?? "no reason given"})`}`);
    }
    registerIpc(this);
    this.log(`started: ${this.startInfo.firstRun ? 'new bird' : `loaded from ${this.startInfo.load.source}`}; data ${this.cfg.dataDir}`);
    this.overlays.sync(this.layouts);

    this.tray = new AppTray({
      icon: this.icon.resize({ width: 16, height: 16 }),
      isPaused: () => this.host.isPaused(),
      isMuted: () => this.settings.ui.muted,
      openPanel: () => this.openPanel(null),
      setPaused: (paused) => {
        this.host.command({ type: 'setPaused', paused });
        this.tray.refresh();
      },
      setMuted: (muted) => this.setUiSettings({ muted }),
      micWanted: () => this.micAllowed(),
      micLive: () => this.host.micLive(),
      setMic: (on) => this.setUiSettings({ microphone: on }),
      cameraWanted: () => this.cameraAllowed(),
      cameraLive: () => this.host.cameraLive(),
      setCamera: (on) => this.setUiSettings({ camera: on }),
      hasOtherDisplay: () => this.layouts.length > 1,
      moveToNextDisplay: () => this.moveToNextDisplay(),
      quit: () => app.quit(),
      log: (m) => this.log(m),
    });
    this.tray.create();

    // The panel opens by itself only when there is something to tell (e.g. a recovered save).
    if (this.host.noticesTr.length > 0) this.openPanel(null);
    if (!this.cfg.e2e) {
      const who = this.host.getState().identity;
      this.habitatId = `papagan-${who.seed}`;
      this.habitatSex = who.sex === 'male' ? 'Male' : 'Female';
      const local = process.env.LOCALAPPDATA;
      this.habitat = new HabitatFiles(this.cfg.dataDir, this.habitatSession, local ? path.join(local, 'Tunek', 'Habitat', 'v1') : null, (m) => this.log(m));
      this.booksFile = path.join(this.cfg.dataDir, 'habitat', 'books.json');
      try {
        const saved = JSON.parse(this.readText(this.booksFile) ?? 'null') as { took?: unknown; tookApplied?: unknown } | null;
        if (saved) this.books.restore(saved.took, saved.tookApplied);
      } catch {
        this.log('habitat: the books of the bowls could not be read; they start empty');
      }
      this.booksSaved = JSON.stringify(this.books.fields());
    }
    let sinceBrainLogMs = 0;
    let sinceReproLogMs = REPRO_LOG_MS;
    // Real time, not turns of this loop: its timer fires later than its nominal interval.
    const showBeat = new Beat(HABITAT_PUBLISH_MS);
    const lookBeat = new Beat(HABITAT_READ_MS);
    const sceneBeat = new Beat(SCENE_WRITE_MS);
    this.loop = setInterval(() => {
      this.host.tick();
      this.overlays.watchdog();
      this.overlays.keepOnTop();
      const now = monoMs();
      // A write the neighbour's reader got in the way of is tried again on the next turn.
      if (showBeat.due(now) && !this.showInHabitat()) showBeat.again();
      if (lookBeat.due(now)) this.lookAround();
      if (sceneBeat.due(now)) this.readNeighbourScene();
      sinceReproLogMs += HOST_TICK_MS;
      if (sinceReproLogMs >= REPRO_LOG_MS) {
        sinceReproLogMs = 0;
        const repro = this.host.reproLine();
        if (repro) this.log(repro);
      }
      // While the bird hears, the log says now and then what its brain is doing.
      sinceBrainLogMs += HOST_TICK_MS;
      if (sinceBrainLogMs < BRAIN_LOG_MS) return;
      sinceBrainLogMs = 0;
      const line = this.host.brainLine();
      if (line) this.log(line);
      const eye = this.host.eyeLine();
      if (eye) this.log(eye);
      const near = this.host.nearLine();
      if (near) this.log(near);
    }, HOST_TICK_MS);

    const onDisplays = (): void => {
      this.overlays.releaseAll();
      if (this.displayTimer) clearTimeout(this.displayTimer);
      this.displayTimer = setTimeout(() => {
        this.displayTimer = null;
        this.applyLayouts(this.currentLayouts());
      }, DISPLAY_DEBOUNCE_MS);
    };
    screen.on('display-added', onDisplays);
    screen.on('display-removed', onDisplays);
    screen.on('display-metrics-changed', onDisplays);

    powerMonitor.on('suspend', () => {
      this.suspendedAtWall = Date.now();
      this.host.suspend();
    });
    powerMonitor.on('resume', () => {
      const slept = this.suspendedAtWall === null ? 0 : Math.max(0, Date.now() - this.suspendedAtWall);
      this.suspendedAtWall = null;
      this.host.resume(slept);
    });
    powerMonitor.on('lock-screen', () => this.host.requestSave('lock-screen'));
    powerMonitor.on('shutdown', () => this.host.shutdown('shutdown'));
    app.on('before-quit', () => this.stop());
  }

  /**
   * Windows logoff / shutdown: Electron emits neither 'before-quit' nor powerMonitor 'shutdown'
   * then, only BrowserWindow 'session-end'. The save is synchronous, so it completes inside the
   * event handler; the full stop follows.
   */
  private sessionEnd(): void {
    this.log('session-end: final save');
    this.stop('session-end');
    app.quit();
  }

  /** Synchronous and idempotent: final save, timers off, windows closed. */
  stop(reason = 'quit'): void {
    if (this.quitting) return;
    this.quitting = true;
    this.habitat?.withdraw();
    if (this.loop) clearInterval(this.loop);
    if (this.displayTimer) clearTimeout(this.displayTimer);
    this.host.shutdown(reason);
    this.overlays.destroyAll();
    this.panel.destroy();
    this.tray.destroy();
  }

  /* ------------------------------ displays ------------------------------ */

  private currentLayouts(): RoomLayout[] {
    const displays: DisplayLike[] = screen.getAllDisplays().map((d) => ({ id: d.id, workArea: d.workArea, scaleFactor: d.scaleFactor }));
    const built = buildRoomLayouts(displays, homeDisplayId(displays, screen.getPrimaryDisplay().id, this.settings.homeDisplay));
    return built.length > 0 ? built : [fallbackLayout()];
  }

  /** Display change (real, or fed by the E2E harness): rooms to the core, overlays recreated. */
  applyLayouts(layouts: RoomLayout[]): void {
    const next = layouts.length > 0 ? layouts : [fallbackLayout()];
    this.overlays.releaseAll();
    const differ = layoutsDiffer(this.layouts, next);
    this.layouts = next;
    this.host.setRooms(roomsOf(next));
    if (differ) this.overlays.recreateAll(next);
    this.tray?.refresh();
  }

  /** Moves the stand, and the bird with it, to the next display; the choice is remembered. */
  moveToNextDisplay(): void {
    const home = this.layouts.find((l) => l.room.primary);
    const next = home ? nextRoomKey(this.layouts, home.room.key) : null;
    if (next === null) return;
    this.settings.homeDisplay = next;
    this.saveSettings();
    this.applyLayouts(this.currentLayouts());
    this.tray.refresh();
  }

  applyDisplays(displays: DisplayLike[], primaryId: number | string): void {
    this.applyLayouts(buildRoomLayouts(displays, primaryId));
  }

  /* ------------------------------ fan-out ------------------------------ */

  /** An overlay has said where the parts of the bird it draws are (already validated). */
  bodySeen(report: BodyReport): void {
    this.lastBody = { report, atMono: performance.now() };
  }

  /** An overlay has sent the surfaces it draws (null: the report was out of shape). */
  sceneSeen(report: SceneReport | null): void {
    if (!report) {
      if (!this.sceneRefused) this.log('habitat: a report of the drawn surfaces was out of shape and is not shown');
      this.sceneRefused = true;
      return;
    }
    this.lastScene = { report, atMono: performance.now() };
  }

  private drawnMesh: HabitatFile['drawnMesh'] | null = null;

  /**
   * Writes the drawn surfaces as the shared P3D1 file (sceneFile.ts) while the report is fresh
   * and the bird may see the room (the agreed rule: no camera, no file); takes it away otherwise.
   */
  private showSceneInHabitat(): void {
    if (!this.habitat) return;
    const fresh = this.lastScene && performance.now() - this.lastScene.atMono <= SCENE_FRESH_MS ? this.lastScene.report : null;
    const layout = fresh ? this.layouts.find((l) => l.room.key === fresh.room) : undefined;
    if (!fresh || !layout || !this.settings.ui.camera || !/^[0-9a-f]{32}$/i.test(this.habitatSession)) {
      this.habitat.publishFile('papagan.p3d', null);
      this.drawnMesh = null;
      this.lastSceneWriteMono = -Infinity;
      return;
    }
    // About 1 MB each time: written every SCENE_WRITE_MS, just often enough for the reader's 3 s.
    const nowMono = performance.now();
    if (nowMono - this.lastSceneWriteMono < SCENE_WRITE_MS) return;
    this.lastSceneWriteMono = nowMono;
    // Room DIP to physical pixels: the room lies on one display, so the mapping is linear.
    const toPhysical = (p: { x: number; y: number }): { x: number; y: number } => (process.platform === 'win32' ? screen.dipToScreenPoint(p) : p);
    const a = toPhysical({ x: layout.bounds.x, y: layout.bounds.y });
    const b = toPhysical({ x: layout.bounds.x + 100, y: layout.bounds.y + 100 });
    const sx = (b.x - a.x) / 100;
    const sy = (b.y - a.y) / 100;
    const utcMs = Date.now();
    // Not written this time (the neighbour may be reading it): the last file is still there, and so is what papagan.json says of it.
    if (!this.habitat.publishFile('papagan.p3d', encodeP3D(fresh, { ox: a.x, oy: a.y, sx, sy, sz: (sx + sy) / 2 }, utcMs, this.habitatSession))) return;
    // What the bird stands on in just these surfaces, for papagan.json (their time stamp names them).
    const s = this.lastSnapshot;
    const support = s && fresh.place !== undefined && s.bird.room === fresh.room ? supportIn(s, this.layouts, toPhysical, fresh.place, this.lastNest?.depthPx) : undefined;
    this.drawnMesh = support === undefined ? null : { utcMs, support };
  }

  /** Writes what can be seen of this bird from outside for the neighbouring bird's program. */
  private showInHabitat(): boolean {
    if (!this.habitat) return true;
    const s = this.lastSnapshot;
    // Physical pixels: Windows decides the scale by the display the point lies on.
    const toPhysical = (p: { x: number; y: number }): { x: number; y: number } => (process.platform === 'win32' ? screen.dipToScreenPoint(p) : p);
    // The parts are taken only while their report is fresh; an old one would put them where the bird was.
    const body = this.lastBody && performance.now() - this.lastBody.atMono <= BODY_PARTS_FRESH_MS ? this.lastBody.report : null;
    this.showSceneInHabitat();
    return this.habitat.publish(s ? buildPresence(s, this.layouts, toPhysical, { id: this.habitatId, session: this.habitatSession, utcMs: Date.now(), sex: this.habitatSex, ventContact: this.ventTracker.current, books: this.books.fields(), nestDepthPx: this.lastNest?.depthPx, drawnMesh: this.drawnMesh }, body) : null);
  }

  /**
   * Reads the neighbour's P3D1 file (its drawn surfaces as triangles; sceneFile.ts), checked
   * against the session of its presence file. Kept for the bird's world; the log says when it
   * comes and goes and what is in it. Not yet given to the bird's brain.
   */
  private readNeighbourScene(): void {
    if (!this.habitat) return;
    const n = this.lastNeighbour;
    const bytes = n ? this.habitat.readBytes('jako.p3d', P3D_MAX_BYTES) : null;
    const seen = n && bytes ? parseP3D(bytes, Date.now(), n.session) : null;
    // One failed read is not an absence: the last one holds until it is too old.
    if (seen) this.neighbourScene = seen;
    else if (this.neighbourScene && Date.now() - this.neighbourScene.utcMs > P3D_STALE_MS) this.neighbourScene = null;
    const now = this.neighbourScene;
    const line = now ? `habitat: neighbour's drawn surfaces read: ${now.vertices} vertices, ${now.triangles} triangles; ${now.groups.map((g) => `group ${g.group} ${g.vertices}/${g.triangles} x ${Math.round(g.x0)}-${Math.round(g.x1)} y ${Math.round(g.y0)}-${Math.round(g.y1)} z ${Math.round(g.z0)}-${Math.round(g.z1)}`).join(', ')}` : "habitat: neighbour's drawn surfaces not read (no fresh jako.p3d of its session)";
    const state = now ? 'seen' : 'gone';
    if (state !== this.neighbourSceneState) this.log(line);
    this.neighbourSceneState = state;
  }

  /**
   * With the neighbour's drawn surfaces at hand (jako.p3d, fresh): its body is solid in its real
   * outline on the screen (neighbourView.ts `silhouette`) instead of its rectangles, and it is seen
   * only as far as the eye sees it: from this bird's head, all round, with the neighbour's own
   * branch and bowls and this bird's own ones hiding what is behind them (`viewFrom`). The whole
   * outline the bird's world is told of becomes the part of the body that is seen; none seen, no
   * bird is seen (company and the place fields follow from that in the bird's world).
   */
  private seeNeighbourSurfaces(cmd: OutsideCommand, s: Snapshot, toRoom: (p: { x: number; y: number }) => { x: number; y: number }): void {
    const scene = this.neighbourScene;
    if (!scene) {
      this.sendNeighbourView(null);
      return;
    }
    if (this.roomMesh?.utcMs !== scene.utcMs || this.roomMesh.room !== cmd.room) {
      let x0 = Infinity;
      let y0 = Infinity;
      let x1 = -Infinity;
      let y1 = -Infinity;
      for (const g of scene.groups) {
        x0 = Math.min(x0, g.x0);
        y0 = Math.min(y0, g.y0);
        x1 = Math.max(x1, g.x1);
        y1 = Math.max(y1, g.y1);
      }
      // Linear over the neighbour's stretch of the desktop (one display), from two of its corners.
      const a = toRoom({ x: x0, y: y0 });
      const b = toRoom({ x: x1 + 100, y: y1 + 100 });
      const sx = (b.x - a.x) / (x1 + 100 - x0);
      const sy = (b.y - a.y) / (y1 + 100 - y0);
      const mesh = meshToRoom(scene.mesh, { ox: a.x - sx * x0, oy: a.y - sy * y0, sx, sy, sz: (sx + sy) / 2 });
      const r1 = (v: number): number => Math.round(v);
      // What the eye last saw holds until it has looked at the new surfaces (at most half a second).
      const before = this.roomMesh?.room === cmd.room ? this.roomMesh : null;
      this.roomMesh = { utcMs: scene.utcMs, room: cmd.room, mesh, shape: silhouette(mesh, 1).map((q) => ({ x: r1(q.x), y: r1(q.y), width: r1(q.width), height: r1(q.height) })), viewKey: '', seen: before?.seen ?? null, looked: before?.looked ?? false };
    }
    const m = this.roomMesh;
    if (m.shape.length > 0) {
      cmd.bodies = cmd.bodies.filter((b) => !b.id.startsWith('neighbour-'));
      m.shape.forEach((q, i) => cmd.bodies.push({ id: `neighbour-shape-${i}`, ...q, part: true }));
    }
    // The eye: the middle of the head as the overlay drew it, or near the top of the body.
    const body = this.lastBody && performance.now() - this.lastBody.atMono <= BODY_PARTS_FRESH_MS && this.lastBody.report.room === cmd.room ? this.lastBody.report : null;
    const head = body?.parts.find((p) => p.part === 'head');
    if (!head || s.bird.room !== cmd.room) return;
    const eye = { x: head.x + head.width / 2, y: head.y + head.height / 2, z: 0 };
    const own = this.lastScene && performance.now() - this.lastScene.atMono <= SCENE_FRESH_MS && this.lastScene.report.room === cmd.room ? this.lastScene : null;
    const viewKey = `${Math.round(eye.x / 3)}:${Math.round(eye.y / 3)}:${own ? Math.round(own.atMono / 2000) : '-'}`;
    // A view costs about 20 ms of this process for 90 000 triangles: at most two a second.
    if (viewKey !== m.viewKey && performance.now() - this.lastViewMono >= 500) {
      this.lastViewMono = performance.now();
      const view = viewFrom(m.mesh, eye, own ? ownMesh(own.report) : null);
      const seen = seenBody(view);
      m.viewKey = viewKey;
      m.looked = true;
      m.seen = seen ? { x: Math.round(seen.x0), y: Math.round(seen.y0), width: Math.max(1, Math.round(seen.x1 - seen.x0)), height: Math.max(1, Math.round(seen.y1 - seen.y0)), pixels: seen.pixels } : null;
      this.sendNeighbourView(view);
    }
    const i = cmd.bodies.findIndex((b) => b.id === 'neighbour');
    // Before the eye has once looked, the outline the neighbour gives stands.
    if (i < 0 || !m.looked) return;
    if (m.seen) cmd.bodies[i] = { id: 'neighbour', x: m.seen.x, y: m.seen.y, width: m.seen.width, height: m.seen.height, solid: false };
    else cmd.bodies.splice(i, 1);
  }

  /** The view of the neighbour's surfaces to the panel (İzle), at most once a second. */
  private sendNeighbourView(view: NeighbourView | null): void {
    const now = performance.now();
    if (view && now - this.lastViewSentMono < 1000) return;
    if (!view && !this.viewShown) return;
    this.lastViewSentMono = now;
    this.viewShown = view !== null;
    this.panel.send(IPC.neighbourView, view ? { cols: view.cols, rows: view.rows, rgb: Array.from(view.rgb), group: Array.from(view.group), pixels: this.roomMesh?.seen?.pixels ?? 0 } : null);
  }

  /**
   * Reads what the neighbouring bird's program shows (its body, its branch, the nest) and tells
   * the bird's world where those are. Only what has changed is passed on.
   */
  private lookAround(): void {
    const s = this.lastSnapshot;
    if (!s) return;
    if (!this.habitat) {
      // Nobody else's files are read in this run: a bird opened on another's branch is told there is none.
      if (this.toldOpening !== this.host.openings) this.host.command({ type: 'outside', room: s.bird.room, bodies: [], perches: [], bowls: [] });
      this.toldOpening = this.host.openings;
      return;
    }
    const layout = this.layouts.find((l) => l.room.key === s.bird.room);
    if (!layout) return;
    const now = Date.now();
    const jakoFile = this.habitat.read('jako.json');
    const nestFile = this.habitat.read('nest.json');
    // A bird just opened stands where its save says until the first answer (§269): a file that cannot be
    // read now, or is not whole, is none, for as long as any sample may go without a new one.
    if (this.toldOpening !== this.host.openings) {
      this.firstLookMs ??= now;
      if ((noAnswer(jakoFile) || noAnswer(nestFile)) && now - this.firstLookMs <= HABITAT_STALE_MS) return;
      this.toldOpening = this.host.openings;
      this.firstLookMs = null;
      this.lastOutside = '';
    }
    // One failed read is not an absence: the last sample holds until it is too old.
    const neighbour = stillSeen(parseNeighbour(jakoFile ?? '', now, this.habitatId), this.lastNeighbour, now);
    const nest = stillSeen(parseNest(nestFile ?? '', now), this.lastNest, now);
    this.lastNeighbour = neighbour;
    this.lastNest = nest;
    this.measureVentContact(s, neighbour, now);
    const toRoom = (p: { x: number; y: number }): { x: number; y: number } => {
      const d = process.platform === 'win32' ? screen.screenToDipPoint(p) : p;
      return { x: d.x - layout.bounds.x, y: d.y - layout.bounds.y };
    };
    // The books of the bowls: what the neighbour has taken off its bowls of what this bird took,
    // and what it says it took out of this bird's bowls (each taking off this bird's bowls once).
    if (neighbour) {
      this.books.acknowledge(neighbour.id, neighbour.tookApplied, this.habitatId);
      for (const e of this.books.incoming(neighbour.id, neighbour.took ?? [], this.habitatId)) {
        this.host.command({ type: 'takenByOther', kind: e.kind, amount: e.amount });
        this.log(`habitat: the neighbour took ${e.amount.toFixed(2)} ${e.kind === 'food' ? 'g of food' : 'mL of water'} out of this bird's bowl (seq ${e.seq})`);
      }
      this.saveBooks();
    }
    const accounts = neighbour?.tookApplied !== undefined;
    const cmd = buildOutside(layout.room.key, neighbour, nest, toRoom, neighbour ? { contentY: () => null, available: (i) => this.books.available(neighbour.id, i, neighbour.bowls[i]?.amount ?? null, accounts) } : null);
    if (neighbour) this.seeNeighbourSurfaces(cmd, s, toRoom);
    // What is drawn in the neighbour's bowls, from its drawn surfaces (none at hand: nothing is seen in them).
    const mesh = this.roomMesh && this.roomMesh.room === cmd.room && this.neighbourScene ? this.roomMesh.mesh : null;
    for (const w of cmd.bowls ?? []) w.contentY = mesh ? contentTop(mesh, w.kind === 'food' ? 5 : 6, w) : null;
    const key = JSON.stringify(cmd);
    if (key === this.lastOutside) return;
    const seenNow = cmd.bodies.some((b) => b.id === 'neighbour');
    if (seenNow !== this.lastOutside.includes('"id":"neighbour"')) this.log(`habitat: neighbouring bird ${seenNow ? 'in sight' : 'out of sight'}`);
    if (cmd.perches.some((p) => p.id === 'nest-twig') !== this.lastOutside.includes('"nest-twig"')) this.log(`habitat: nest ${nest ? 'in sight' : 'out of sight'}`);
    this.lastOutside = key;
    this.host.command(cmd);
    // Which of those the bird's world took in as places to stand (inside its room, long enough).
    const places = this.host
      .snapshot()
      .surfaces.filter((f) => f.outside)
      .map((f) => `${f.id} x ${Math.round(f.x0)}-${Math.round(f.x1)} y ${Math.round(f.y0)}`)
      .join(', ');
    if (places !== this.lastPlaces) this.log(`habitat: places to stand that are not this bird's own: ${places || 'none'}`);
    this.lastPlaces = places;
  }

  /**
   * Measures this bird's vent against the neighbour's (mating.ts) and, when the two programs'
   * own measurements overlap, tells the core how long the vent's skin has been pressed since the
   * last look (it is felt there; nothing passes by that alone).
   */
  private measureVentContact(s: Snapshot, neighbour: ReturnType<typeof parseNeighbour>, now: number): void {
    const toPhysical = (p: { x: number; y: number }): { x: number; y: number } => (process.platform === 'win32' ? screen.dipToScreenPoint(p) : p);
    const body = this.lastBody && performance.now() - this.lastBody.atMono <= BODY_PARTS_FRESH_MS ? this.lastBody.report : null;
    const own = ownVentAt(s, this.layouts, toPhysical, body, this.lastNest?.depthPx);
    this.ventTracker.sample(now, own?.vent ?? null, neighbour, own?.anchorY ?? 0, own?.depthPx ?? 0);
    if (neighbour?.sex !== 'Male') return;
    const seconds = this.ventMutual.grown(this.ventTracker.current, this.habitatSession, neighbour);
    if (seconds === null) return;
    const stretch = this.ventTracker.current?.fromUtcMs ?? null;
    if (stretch !== this.ventLogged) this.log(`habitat: vent contact with the neighbour (session ${neighbour.session}) began, measured by both programs`);
    this.ventLogged = stretch;
    this.host.command({ type: 'ventContact', seconds });
  }

  private pushSnapshot(s: Snapshot): void {
    if (this.quitting) return;
    this.lastSnapshot = s;
    this.overlays.send(IPC.snapshot, s, s.tick);
    const now = monoMs();
    if (now - this.lastPanelMono >= PANEL_SNAPSHOT_MS) {
      this.lastPanelMono = now;
      this.panel.send(IPC.snapshot, s);
    }
    if (this.tray?.available && s.paused !== this.trayPaused) {
      this.trayPaused = s.paused;
      this.tray.refresh();
    }
  }
  private trayPaused = false;

  /** Writes the books of the bowls when they have changed (they must outlive a restart: took.ts). */
  private saveBooks(): void {
    if (!this.booksFile) return;
    const now = JSON.stringify(this.books.fields());
    if (now === this.booksSaved) return;
    try {
      mkdirSync(path.dirname(this.booksFile), { recursive: true });
      atomicWriteFileSync(this.booksFile, now);
      this.booksSaved = now;
    } catch (err) {
      this.log(`habitat: could not write the books of the bowls (${err instanceof Error ? err.message : String(err)})`);
    }
  }

  private pushEvents(e: SimEvent[]): void {
    if (this.quitting) return;
    for (const ev of e) {
      if (ev.type === 'took') {
        // Out of a bowl the neighbour draws: `out:bowl-<its index in the neighbour's file>`.
        const i = /^out:bowl-(\d+)$/.exec(ev.bowl);
        const owner = this.lastNeighbour?.id;
        if (i && owner) this.books.record(owner, Number(i[1]), ev.kind, ev.amount);
        else this.log(`habitat: ${ev.amount.toFixed(2)} ${ev.kind} left a bowl that is not known any more (${ev.bowl}); not written down`);
        this.saveBooks();
      }
      if (ev.type === 'egg') this.log(`egg laid: #${ev.egg.id} ${ev.egg.massG.toFixed(1)} g, shell ${(ev.egg.shellFrac * 100).toFixed(0)} % of full, on ${ev.egg.surfaceId}${ev.egg.broken ? ', cracked' : ''}`);
    }
    this.overlays.send(IPC.events, e);
    this.panel.send(IPC.events, e);
  }

  openPanel(tab: PanelTab | null): void {
    this.panel.open(tab);
  }

  /** Adds a Turkish notice for the panel (once) and shows it: reloads an open panel, else opens it. */
  showNotice(textTr: string): void {
    if (this.quitting) return;
    if (!this.host.noticesTr.includes(textTr)) this.host.noticesTr.push(textTr);
    if (this.panel.isLoaded()) this.panel.reload();
    else this.openPanel(null);
  }

  /**
   * "Bütün verileri sil": the save files (new unnamed bird), settings.json (back to defaults) and
   * Chromium's own storage of this app (Local Storage, caches) are all removed.
   */
  async deleteAllData(): Promise<{ ok: boolean; messageTr?: string }> {
    const r = this.host.deleteAll();
    if (!r.ok) return r;
    const problems: string[] = [];
    this.settings = defaultSettings();
    for (const file of [this.settingsCopyPath, this.settingsPath]) {
      try {
        if (existsSync(file)) unlinkSync(file);
      } catch (err) {
        this.log(`${path.basename(file)} not deleted: ${String(err)}`);
        problems.push('ayar dosyası');
      }
    }
    try {
      await session.defaultSession.clearStorageData();
      await session.defaultSession.clearCache();
    } catch (err) {
      this.log(`browser storage not cleared: ${String(err)}`);
      problems.push('tarayıcı depolaması');
    }
    this.overlays.send(IPC.settings, this.uiOut());
    this.panel.send(IPC.settings, this.uiOut());
    this.tray.refresh();
    if (problems.length > 0) return { ok: true, messageTr: `Kayıtlar silindi, ancak şunlar silinemedi: ${problems.join(', ')}.` };
    return { ok: true, messageTr: 'Tüm kayıtlar, ayarlar ve uygulama önbelleği silindi; yeni bir papağan seni bekliyor.' };
  }

  /** The bird may hear: the setting is on and this is not the deterministic test harness. */
  micAllowed(): boolean {
    return this.settings.ui.microphone && !this.cfg.e2e;
  }

  /** The bird may see: the setting is on and this is not the deterministic test harness. */
  cameraAllowed(): boolean {
    return this.settings.ui.camera && !this.cfg.e2e;
  }

  /** Settings as the windows see them (the test harness never gets a microphone or a camera). */
  private uiOut(): UiSettings {
    return { ...this.settings.ui, microphone: this.micAllowed(), camera: this.cameraAllowed() };
  }

  private sensesLogged = { microphone: false, camera: false };

  /** The overlay reported that the microphone or the camera started or stopped. */
  sensesChanged(): void {
    this.tray?.refresh();
    const now = { microphone: this.host.micLive(), camera: this.host.cameraLive() };
    if (now.microphone !== this.sensesLogged.microphone) this.log(`microphone: ${now.microphone ? 'live' : 'off'}`);
    if (now.camera !== this.sensesLogged.camera) this.log(`camera: ${now.camera ? 'live' : 'off'}`);
    this.sensesLogged = now;
  }

  setUiSettings(patch: Partial<UiSettings>): UiSettings {
    const next = { ...this.settings.ui, ...patch };
    if (next.muted !== this.settings.ui.muted || next.droppingDetail !== this.settings.ui.droppingDetail || next.microphone !== this.settings.ui.microphone || next.camera !== this.settings.ui.camera || next.cameraName !== this.settings.ui.cameraName) {
      if (next.microphone !== this.settings.ui.microphone) this.log(`microphone switched ${next.microphone ? 'on' : 'off'} by the user`);
      if (next.camera !== this.settings.ui.camera) this.log(`camera switched ${next.camera ? 'on' : 'off'} by the user`);
      this.settings.ui = next;
      this.saveSettings();
      this.overlays.send(IPC.settings, this.uiOut());
      this.panel.send(IPC.settings, this.uiOut());
      this.tray.refresh();
    }
    return this.uiOut();
  }
}
