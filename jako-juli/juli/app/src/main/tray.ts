/**
 * Tray icon and its Turkish menu. The microphone is the bird's ear and the camera its eye: each
 * entry says whether the bird may hear / see the room and whether it actually does.
 */
import { Menu, Tray } from 'electron';
import type { NativeImage } from 'electron';

export interface TrayHost {
  icon: NativeImage;
  isPaused(): boolean;
  isMuted(): boolean;
  openPanel(): void;
  setPaused(paused: boolean): void;
  setMuted(muted: boolean): void;
  /** The bird may hear (setting) / the microphone is really delivering sound. */
  micWanted(): boolean;
  micLive(): boolean;
  setMic(on: boolean): void;
  /** The bird may see (setting) / the camera is really delivering pictures. */
  cameraWanted(): boolean;
  cameraLive(): boolean;
  setCamera(on: boolean): void;
  /** true when more than one display is connected. */
  hasOtherDisplay(): boolean;
  moveToNextDisplay(): void;
  quit(): void;
  log(msg: string): void;
}

export class AppTray {
  private tray: Tray | null = null;

  constructor(private readonly host: TrayHost) {}

  /** Creates the tray; returns false (and the app goes on without it) when unavailable. */
  create(): boolean {
    try {
      this.tray = new Tray(this.host.icon);
      this.tray.setToolTip('Papağan');
      this.tray.on('click', () => this.host.openPanel());
      this.refresh();
      return true;
    } catch (err) {
      this.host.log(`tray unavailable: ${String(err)}`);
      this.tray = null;
      return false;
    }
  }

  get available(): boolean {
    return this.tray !== null;
  }

  /** Labels of the current menu (for the E2E report). */
  labels(): string[] {
    return this.template().map((i) => i.label ?? '-');
  }

  private template(): Electron.MenuItemConstructorOptions[] {
    const paused = this.host.isPaused();
    return [
      { label: 'Paneli aç', click: () => this.host.openPanel() },
      { label: paused ? 'Devam et' : 'Duraklat', click: () => this.host.setPaused(!paused) },
      { label: 'Sessiz', type: 'checkbox', checked: this.host.isMuted(), click: (item) => this.host.setMuted(item.checked) },
      { type: 'separator' },
      {
        label: this.host.cameraWanted() && !this.host.cameraLive() ? 'Kuş odayı görsün (kamera açılamadı)' : 'Kuş odayı görsün (kamera)',
        type: 'checkbox',
        checked: this.host.cameraWanted(),
        toolTip: 'Görüntü kaydedilmez; yalnızca kaba bir ızgaranın ışık düzeyleri ölçülür.',
        click: (item) => this.host.setCamera(item.checked),
      },
      {
        label: this.host.micWanted() && !this.host.micLive() ? 'Kuş odayı duysun (mikrofon açılamadı)' : 'Kuş odayı duysun (mikrofon)',
        type: 'checkbox',
        checked: this.host.micWanted(),
        toolTip: 'Ses kaydedilmez; yalnızca düzeyi ölçülür.',
        click: (item) => this.host.setMic(item.checked),
      },
      { type: 'separator' },
      ...(this.host.hasOtherDisplay() ? [{ label: 'Standı diğer ekrana taşı', click: () => this.host.moveToNextDisplay() }] : []),
      { type: 'separator' },
      { label: 'Çıkış', click: () => this.host.quit() },
    ];
  }

  refresh(): void {
    if (!this.tray) return;
    this.tray.setContextMenu(Menu.buildFromTemplate(this.template()));
  }

  destroy(): void {
    this.tray?.destroy();
    this.tray = null;
  }
}
