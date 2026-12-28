/**
 * The care / status panel: a normal framed window, created on demand, remembers its size.
 */
import { BrowserWindow } from 'electron';
import type { NativeImage } from 'electron';
import type { PanelTab } from './logic/validate';
import { PANEL_MIN } from './logic/settings';
import { APP_ORIGIN, securePrefs } from './security';

export interface PanelHost {
  preload: string;
  icon: NativeImage;
  size(): { width: number; height: number };
  rememberSize(size: { width: number; height: number }): void;
  log(msg: string): void;
  /** Windows logoff / shutdown (win32 'session-end'): the final save must happen now. */
  onSessionEnd(): void;
}

export class PanelWindow {
  private win: BrowserWindow | null = null;
  private loaded = false;

  constructor(private readonly host: PanelHost) {}

  get webContentsId(): number | null {
    return this.win && !this.win.isDestroyed() ? this.win.webContents.id : null;
  }

  get window(): BrowserWindow | null {
    return this.win && !this.win.isDestroyed() ? this.win : null;
  }

  isLoaded(): boolean {
    return this.window !== null && this.loaded;
  }

  open(tab: PanelTab | null): void {
    const existing = this.window;
    if (existing) {
      if (tab && this.loaded) void existing.webContents.executeJavaScript(`location.hash = ${JSON.stringify(`#${tab}`)}`).catch(() => undefined);
      if (existing.isMinimized()) existing.restore();
      existing.show();
      existing.focus();
      return;
    }
    const size = this.host.size();
    const win = new BrowserWindow({
      width: size.width,
      height: size.height,
      minWidth: PANEL_MIN.width,
      minHeight: PANEL_MIN.height,
      show: false,
      title: 'Papağan · Bakım ve durum',
      icon: this.host.icon,
      autoHideMenuBar: true,
      webPreferences: { ...securePrefs(this.host.preload), backgroundThrottling: true },
    });
    win.setMenu(null);
    this.win = win;
    this.loaded = false;
    win.once('ready-to-show', () => win.show());
    win.webContents.on('did-finish-load', () => (this.loaded = true));
    const remember = (): void => {
      if (win.isDestroyed() || win.isMaximized() || win.isMinimized()) return;
      const [width, height] = win.getSize();
      if (width !== undefined && height !== undefined) this.host.rememberSize({ width, height });
    };
    win.on('session-end', () => this.host.onSessionEnd());
    win.on('resized', remember);
    win.on('close', remember);
    win.on('closed', () => {
      if (this.win === win) {
        this.win = null;
        this.loaded = false;
      }
    });
    const hash = tab ? `#${tab}` : '';
    void win.loadURL(`${APP_ORIGIN}/panel/index.html${hash}`).catch((err: unknown) => this.host.log(`panel load failed: ${String(err)}`));
  }

  /** Reloads the page (e.g. after deleting all data). */
  reload(): void {
    const w = this.window;
    if (w) {
      this.loaded = false;
      w.webContents.reload();
    }
  }

  send(channel: string, payload: unknown): void {
    const w = this.window;
    if (w && this.loaded) w.webContents.send(channel, payload);
  }

  async capture(): Promise<NativeImage | null> {
    const w = this.window;
    return w ? w.webContents.capturePage() : null;
  }

  destroy(): void {
    const w = this.window;
    if (w) w.destroy();
    this.win = null;
  }
}
