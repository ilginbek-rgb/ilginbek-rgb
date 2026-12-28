/**
 * Overlay windows: transparent, frameless, always-on-top, non-focusable and ALWAYS click-through:
 * the bird lives on top of the desktop but never takes a click away from the user's own work.
 * Mouse moves are still forwarded, so the bird can watch the pointer.
 * Kept in a manager keyed by room (display id) so more rooms can get windows later; this version
 * ships one, on the primary display's work area.
 */
import { BrowserWindow } from 'electron';
import type { NativeImage } from 'electron';
import type { RoomLayout } from './logic/rooms';
import { layoutsDiffer, overlayLayouts } from './logic/rooms';
import { shouldClaimTop, TopWatch } from './logic/onTop';
import { APP_ORIGIN, securePrefs } from './security';

/** Interactive mode ends after this long without a heartbeat from the renderer. */
export const INTERACTIVE_FAILSAFE_MS = 1500;
/** An overlay that has not acknowledged a snapshot for this long while visible is recreated. */
export const WATCHDOG_MS = 5000;
/** Watchdog recreations in a row without a single ack before the manager gives up on a room. */
export const MAX_SILENT_RECREATIONS = 3;
/** Always-on-top level of the overlays: above the taskbar's, so it does not depend on the taskbar being on top. */
const ON_TOP_LEVEL = 'pop-up-menu';

/** Shown in the panel when the bird cannot be drawn (no WebGL, or a renderer that never answers). */
export const OVERLAY_FAILED_TR =
  'Kuş masaüstünde çizilemiyor: bu bilgisayarda 3B grafik (WebGL) başlatılamadı ya da kuş penceresi yanıt vermedi. ' +
  'Simülasyon sürüyor ve kaydediliyor; bakım paneli normal çalışır. Ekran kartı sürücüsünü güncellemek ya da uygulamayı ' +
  'uzak masaüstü / sanal makine dışında çalıştırmak sorunu çözebilir. Ekran düzeni değişince yeniden denenir.';

export interface OverlayEvents {
  /** An overlay room gave up (start failure reported, or silent after the last allowed retry). */
  onFailure(reasonTr: string): void;
  /** Windows logoff / shutdown reached one of the overlay windows (win32 'session-end'). */
  onSessionEnd(): void;
}

interface Overlay {
  win: BrowserWindow;
  layout: RoomLayout;
  loaded: boolean;
  interactive: boolean;
  failSafe: NodeJS.Timeout | null;
  ackedTick: number;
  sentTick: number;
  /** Monotonic ms since a sent snapshot is waiting for an ack; null when up to date. */
  pendingSinceMs: number | null;
  /** Gave up: the window stays hidden (it still receives session-end) and is not recreated. */
  failed: boolean;
}

export interface OverlayStats {
  created: number;
  recreatedByWatchdog: number;
  recreatedByDisplay: number;
  recreatedByCrash: number;
  failSafeReleases: number;
  interactiveOn: number;
  /** Rooms given up on (start failure or too many silent recreations). */
  failed: number;
  /** Times a window that was not always on top was brought up again (`keepOnTop`). */
  topClaims: number;
}

export class OverlayManager {
  private readonly byRoom = new Map<string, Overlay>();
  private layouts: RoomLayout[] = [];
  private closing = false;
  /** Watchdog recreations in a row without an ack, per room. */
  private readonly silent = new Map<string, number>();
  /** Why the manager gave up, per room (cleared when the displays change). */
  readonly failures = new Map<string, string>();
  private readonly topWatch = new TopWatch();
  readonly stats: OverlayStats = { created: 0, recreatedByWatchdog: 0, recreatedByDisplay: 0, recreatedByCrash: 0, failSafeReleases: 0, interactiveOn: 0, failed: 0, topClaims: 0 };

  constructor(
    private readonly preload: string,
    private readonly nowMs: () => number,
    private readonly log: (msg: string) => void,
    private readonly events: OverlayEvents = { onFailure: () => undefined, onSessionEnd: () => undefined },
    /** Why nobody counts as being at the screen now, or null (`Presence.look`). `nowMs`: this manager's clock. */
    private readonly away: (nowMs: number) => string | null = () => null,
  ) {}

  /** Brings the windows in line with the layouts; windows whose bounds changed are recreated. */
  sync(layouts: RoomLayout[]): void {
    const wanted = overlayLayouts(layouts);
    const changed = layoutsDiffer(overlayLayouts(this.layouts), wanted);
    this.layouts = layouts;
    for (const [key, o] of this.byRoom) {
      if (!wanted.some((l) => l.room.key === key)) this.destroy(key, o);
    }
    for (const l of wanted) {
      const o = this.byRoom.get(l.room.key);
      if (!o) this.create(l);
      else if (changed && layoutsDiffer([o.layout], [l])) {
        // Never setBounds a transparent window across DPI changes: destroy and recreate.
        this.destroy(l.room.key, o);
        this.create(l);
        this.stats.recreatedByDisplay++;
      }
    }
  }

  /** Display change: release interactivity everywhere and recreate every window (failed ones get a new try). */
  recreateAll(layouts: RoomLayout[]): void {
    this.releaseAll();
    this.failures.clear();
    this.silent.clear();
    for (const [key, o] of this.byRoom) this.destroy(key, o);
    this.layouts = [];
    this.sync(layouts);
    this.stats.recreatedByDisplay += this.byRoom.size;
  }

  private create(layout: RoomLayout): void {
    const { x, y, width, height } = layout.bounds;
    const away = this.away(this.nowMs());
    const win = new BrowserWindow({
      x,
      y,
      width,
      height,
      show: false,
      transparent: true,
      backgroundColor: '#00000000',
      frame: false,
      focusable: false,
      skipTaskbar: true,
      hasShadow: false,
      thickFrame: false,
      resizable: false,
      movable: false,
      minimizable: false,
      maximizable: false,
      fullscreenable: false,
      // Made while nobody is at the screen it starts without the mark: a new always-on-top
      // window comes up above everything, a screen saver included (`keepOnTop`).
      alwaysOnTop: away === null,
      title: 'Papağan',
      webPreferences: { ...securePrefs(this.preload), backgroundThrottling: false },
    });
    if (away === null) win.setAlwaysOnTop(true, ON_TOP_LEVEL);
    else this.log(`overlay for room ${layout.room.key} made below the always-on-top windows: nobody at the screen (${away})`);
    win.setIgnoreMouseEvents(true, { forward: true });
    win.setMenu(null);
    const o: Overlay = { win, layout, loaded: false, interactive: false, failSafe: null, ackedTick: -1, sentTick: -1, pendingSinceMs: null, failed: false };
    this.byRoom.set(layout.room.key, o);
    this.stats.created++;
    const key = layout.room.key;
    win.once('ready-to-show', () => {
      if (!win.isDestroyed()) win.showInactive();
    });
    win.webContents.on('did-finish-load', () => {
      o.loaded = true;
      o.pendingSinceMs = null;
    });
    win.on('blur', () => this.setInteractive(win.webContents.id, false));
    // Windows only: logoff / shutdown. 'before-quit' and powerMonitor 'shutdown' do not fire then.
    win.on('session-end', () => this.events.onSessionEnd());
    // What the page says about its ear and its eye (which camera, why one could not be opened)
    // goes to the log; nothing else the page prints does.
    win.webContents.on('console-message', (e: unknown, ...rest: unknown[]) => {
      const text = typeof (e as { message?: unknown }).message === 'string' ? (e as { message: string }).message : typeof rest[1] === 'string' ? rest[1] : '';
      const m = /^\[overlay\] ((?:eye|ear): .{0,300})/.exec(text);
      if (m) this.log(m[1] as string);
    });
    win.webContents.on('render-process-gone', (_e, details) => {
      if (this.closing || this.byRoom.get(key) !== o || o.failed) return;
      this.log(`overlay renderer gone (${details.reason}); recreating`);
      this.stats.recreatedByCrash++;
      this.destroy(key, o);
      this.create(layout);
    });
    win.on('closed', () => {
      if (this.byRoom.get(key) === o) this.byRoom.delete(key);
    });
    void win.loadURL(`${APP_ORIGIN}/overlay/index.html`).catch((err: unknown) => this.log(`overlay load failed: ${String(err)}`));
  }

  private destroy(key: string, o: Overlay): void {
    if (o.failSafe) clearTimeout(o.failSafe);
    o.failSafe = null;
    this.byRoom.delete(key);
    if (!o.win.isDestroyed()) o.win.destroy();
  }

  private find(webContentsId: number): Overlay | undefined {
    for (const o of this.byRoom.values()) if (!o.win.isDestroyed() && o.win.webContents.id === webContentsId) return o;
    return undefined;
  }

  isOverlay(webContentsId: number): boolean {
    return this.find(webContentsId) !== undefined;
  }

  roomKeyOf(webContentsId: number): string | null {
    return this.find(webContentsId)?.layout.room.key ?? null;
  }

  /**
   * Renderer request (or heartbeat). `false` and the fail-safe restore click-through.
   * Taking the mouse is refused unless `allowInteractive` is set (it never is in the app: the
   * user asked that nothing on the overlay intercepts clicks).
   */
  allowInteractive = false;

  setInteractive(webContentsId: number, on: boolean): void {
    const o = this.find(webContentsId);
    if (!o || o.win.isDestroyed()) return;
    if (on && !this.allowInteractive) return;
    if (o.failSafe) clearTimeout(o.failSafe);
    o.failSafe = null;
    if (on) {
      if (!o.interactive) {
        o.win.setIgnoreMouseEvents(false);
        this.stats.interactiveOn++;
      }
      o.interactive = true;
      o.failSafe = setTimeout(() => {
        o.failSafe = null;
        this.stats.failSafeReleases++;
        this.setInteractive(webContentsId, false);
      }, INTERACTIVE_FAILSAFE_MS);
    } else if (o.interactive) {
      o.interactive = false;
      o.win.setIgnoreMouseEvents(true, { forward: true });
    }
  }

  releaseAll(): void {
    for (const o of this.byRoom.values()) if (!o.win.isDestroyed()) this.setInteractive(o.win.webContents.id, false);
  }

  ack(webContentsId: number, tick: number): void {
    const o = this.find(webContentsId);
    if (!o) return;
    this.silent.delete(o.layout.room.key);
    if (tick > o.ackedTick) o.ackedTick = tick;
    // Any progress proves the renderer is alive.
    o.pendingSinceMs = o.ackedTick >= o.sentTick ? null : this.nowMs();
  }

  send(channel: string, payload: unknown, tick?: number): void {
    for (const o of this.byRoom.values()) {
      if (o.win.isDestroyed() || !o.loaded || o.failed) continue;
      o.win.webContents.send(channel, payload);
      if (tick !== undefined && tick > o.sentTick) {
        o.sentTick = tick;
        if (o.pendingSinceMs === null && tick > o.ackedTick) o.pendingSinceMs = this.nowMs();
      }
    }
  }

  /**
   * The overlay asks for the level above the taskbar (`ON_TOP_LEVEL`). At the default level
   * Electron puts the window right behind the taskbar, and the taskbar is not on top while any
   * full-screen always-on-top window exists (a screen saver, a video, another program's
   * screen-wide layer): the bird then ends up behind every ordinary window for as long as that
   * lasts. (Seen on 2026-12-09, twice: under a screen saver, and for hours under a screen-wide
   * layer of another program, with the bird hidden behind the window in front.) The overlay
   * covers the work area only, so being above the taskbar's level does not cover the taskbar.
   *
   * The windows keep their always-on-top mark, and are not brought up again as long as they
   * have it: Windows shows the always-on-top windows in the order in which they were last
   * brought up, so a screen saver that comes later covers the bird, as it covers everything
   * else. (Until 2026-12-10 the level was claimed again every three seconds. That put the bird
   * on top of a running screen saver, while the other bird and its things, drawn by another
   * program, stayed hidden below it.) A window that has lost the mark, or was made without it,
   * is brought up when somebody is at the screen (`shouldClaimTop`, `Presence`).
   */
  keepOnTop(): void {
    const now = this.nowMs();
    if (!this.topWatch.due(now)) return;
    // Asked at every look, also when no window needs it: it has to see the inputs as they come.
    const away = this.away(now) !== null;
    for (const [key, o] of this.byRoom) {
      if (o.failed || o.win.isDestroyed() || !o.win.isVisible()) continue;
      if (!shouldClaimTop(o.win.isAlwaysOnTop(), away)) continue;
      o.win.setAlwaysOnTop(true, ON_TOP_LEVEL);
      this.stats.topClaims++;
      this.log(`overlay for room ${key} was not always on top: brought up above the other windows`);
    }
  }

  /**
   * Recreates overlays that stopped acknowledging snapshots while visible; after
   * MAX_SILENT_RECREATIONS in a row without a single ack the room is given up.
   */
  watchdog(): void {
    const now = this.nowMs();
    for (const [key, o] of [...this.byRoom]) {
      if (o.failed || o.win.isDestroyed() || !o.loaded || !o.win.isVisible()) continue;
      if (o.pendingSinceMs !== null && now - o.pendingSinceMs > WATCHDOG_MS) {
        const tries = this.silent.get(key) ?? 0;
        if (tries >= MAX_SILENT_RECREATIONS) {
          this.giveUp(o, `${tries} yeniden açmadan sonra da yanıt yok`);
          continue;
        }
        this.log(`overlay ${key} silent for ${Math.round(now - o.pendingSinceMs)} ms; recreating (${tries + 1}/${MAX_SILENT_RECREATIONS})`);
        this.silent.set(key, tries + 1);
        this.stats.recreatedByWatchdog++;
        this.destroy(key, o);
        this.create(o.layout);
      }
    }
  }

  /** The overlay renderer reported that it cannot draw at all (e.g. no WebGL context). */
  markFailed(webContentsId: number, reason: string): void {
    const o = this.find(webContentsId);
    if (o && !o.failed) this.giveUp(o, reason);
  }

  /** Stops drawing in a room: the window is hidden and kept, and the user is told once. */
  private giveUp(o: Overlay, reason: string): void {
    const key = o.layout.room.key;
    o.failed = true;
    o.pendingSinceMs = null;
    this.setInteractive(o.win.webContents.id, false);
    if (!o.win.isDestroyed()) o.win.hide();
    this.failures.set(key, reason);
    this.stats.failed++;
    this.log(`overlay ${key} given up: ${reason}`);
    this.events.onFailure(OVERLAY_FAILED_TR);
  }

  async capture(): Promise<NativeImage | null> {
    const o = this.byRoom.values().next().value;
    if (!o || o.win.isDestroyed()) return null;
    return o.win.webContents.capturePage();
  }

  info(): Array<{ room: string; bounds: RoomLayout['bounds']; loaded: boolean; visible: boolean; interactive: boolean; ackedTick: number; failed: boolean }> {
    return [...this.byRoom.values()].map((o) => ({
      failed: o.failed,
      room: o.layout.room.key,
      bounds: { ...o.layout.bounds },
      loaded: o.loaded,
      visible: !o.win.isDestroyed() && o.win.isVisible(),
      interactive: o.interactive,
      ackedTick: o.ackedTick,
    }));
  }

  destroyAll(): void {
    this.closing = true;
    for (const [key, o] of [...this.byRoom]) this.destroy(key, o);
  }
}
