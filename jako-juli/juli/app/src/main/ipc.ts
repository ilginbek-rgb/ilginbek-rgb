/**
 * IPC handlers of the main process. Every message is checked for its sender (one of our windows,
 * loaded from app://papagan/) and its arguments before it reaches the core.
 */
import { app, dialog, ipcMain } from 'electron';
import type { IpcMainEvent, IpcMainInvokeEvent } from 'electron';
import path from 'node:path';
import { FOODS } from '../core/food';
import { allParams } from '../core/params';
import type { Command, CommandResult } from '../core/types';
import { IPC } from '../shared/ipc';
import type { StaticInfo } from '../shared/ipc';
import type { Shell } from './app';
import { validSceneReport } from './logic/sceneFile';
import { validateBackupFile, validateBodyReport, validateCommand, validateSettingsPatch, validateTab, validateTick } from './logic/validate';
import { fromAppPage } from './security';

type Role = 'overlay' | 'panel';

/** Commands an overlay may send (clicks on cups and droppings, pointer attention). */
const OVERLAY_COMMANDS: ReadonlySet<Command['type']> = new Set(['cleanDropping', 'refillWater', 'pointer', 'hear', 'see', 'setSenses']);

const REFUSED: CommandResult = { ok: false, messageTr: 'Bu pencereden bu işlem yapılamaz.' };

export function registerIpc(shell: Shell): void {
  const roleOf = (e: IpcMainEvent | IpcMainInvokeEvent): Role | null => {
    if (!fromAppPage(e.senderFrame?.url)) return null;
    const id = e.sender.id;
    if (shell.overlays.isOverlay(id)) return 'overlay';
    if (shell.panel.webContentsId === id) return 'panel';
    return null;
  };
  const panelOnly = <T>(e: IpcMainInvokeEvent, fail: T, run: () => T | Promise<T>): T | Promise<T> => (roleOf(e) === 'panel' ? run() : fail);

  ipcMain.handle(IPC.command, (e, raw: unknown): CommandResult => {
    const role = roleOf(e);
    if (!role) return REFUSED;
    const c = validateCommand(raw);
    if (!c.ok) return { ok: false, messageTr: c.messageTr };
    if (role === 'overlay' && !OVERLAY_COMMANDS.has(c.value.type)) return REFUSED;
    // Only the page that owns the microphone and the camera speaks for the ear and the eye, and
    // only while hearing and seeing are allowed.
    if (c.value.type === 'hear' || c.value.type === 'see' || c.value.type === 'setSenses') {
      if (role !== 'overlay') return REFUSED;
      if (!shell.micAllowed() && (c.value.type === 'hear' || (c.value.type === 'setSenses' && c.value.microphone === true))) return REFUSED;
      if (!shell.cameraAllowed() && (c.value.type === 'see' || (c.value.type === 'setSenses' && c.value.camera === true))) return REFUSED;
      const r = shell.host.command(c.value);
      if (c.value.type === 'setSenses') shell.sensesChanged();
      return r;
    }
    return shell.host.command(c.value);
  });

  ipcMain.handle(IPC.getStatic, (e): StaticInfo | null => {
    const role = roleOf(e);
    if (!role) return null;
    const info: StaticInfo = {
      version: app.getVersion(),
      foods: FOODS.map((f) => ({ ...f, sensory: { ...f.sensory }, faecesTint: [...f.faecesTint] as [number, number, number] })),
      params: allParams(),
      placeholderModel: true,
      e2e: shell.cfg.e2e,
      role,
    };
    if (role === 'overlay') {
      const key = shell.overlays.roomKeyOf(e.sender.id);
      if (key !== null) info.roomKey = key;
    } else {
      info.noticesTr = [...shell.host.noticesTr];
    }
    return info;
  });

  ipcMain.handle(IPC.exportSave, (e) =>
    panelOnly(e, { ok: false, messageTr: REFUSED.messageTr }, async () => {
      if (shell.cfg.exportPath) return shell.host.exportTo(shell.cfg.exportPath);
      const day = new Date().toISOString().slice(0, 10);
      const parent = shell.panel.window;
      const opts = {
        title: 'Kaydı dışa aktar',
        defaultPath: path.join(app.getPath('documents'), `papagan-kayit-${day}.json`),
        filters: [{ name: 'JSON', extensions: ['json'] }],
      };
      const r = parent ? await dialog.showSaveDialog(parent, opts) : await dialog.showSaveDialog(opts);
      if (r.canceled || !r.filePath) return { ok: false, messageTr: 'Dışa aktarma iptal edildi.' };
      return shell.host.exportTo(r.filePath);
    }),
  );

  ipcMain.handle(IPC.deleteAllData, (e) => panelOnly(e, { ok: false, messageTr: REFUSED.messageTr }, () => shell.deleteAllData()));
  ipcMain.handle(IPC.getOfflineReport, (e) => panelOnly(e, null, () => shell.host.offlineReport));
  ipcMain.handle(IPC.listBackups, (e) => panelOnly(e, [], () => shell.host.listBackups()));
  ipcMain.handle(IPC.restoreBackup, (e, raw: unknown) =>
    panelOnly(e, { ok: false, messageTr: REFUSED.messageTr }, () => {
      const f = validateBackupFile(raw);
      return f.ok ? shell.host.restoreBackup(f.value) : { ok: false, messageTr: f.messageTr };
    }),
  );
  ipcMain.handle(IPC.setSettings, (e, raw: unknown) => {
    if (!roleOf(e)) return null;
    const p = validateSettingsPatch(raw);
    return p.ok ? shell.setUiSettings(p.value) : shell.setUiSettings({});
  });

  ipcMain.on(IPC.setInteractive, (e, on: unknown) => {
    if (roleOf(e) === 'overlay' && typeof on === 'boolean') shell.overlays.setInteractive(e.sender.id, on);
  });
  ipcMain.on(IPC.overlayAck, (e, tick: unknown) => {
    const t = validateTick(tick);
    if (t !== null && roleOf(e) === 'overlay') shell.overlays.ack(e.sender.id, t);
  });
  ipcMain.on(IPC.overlayBody, (e, raw: unknown) => {
    if (roleOf(e) !== 'overlay') return;
    const r = validateBodyReport(raw);
    if (r) shell.bodySeen(r);
  });
  ipcMain.on(IPC.overlayScene, (e, raw: unknown) => {
    if (roleOf(e) !== 'overlay') return;
    shell.sceneSeen(validSceneReport(raw));
  });
  ipcMain.on(IPC.overlayFailed, (e, reason: unknown) => {
    if (roleOf(e) === 'overlay') shell.overlays.markFailed(e.sender.id, typeof reason === 'string' ? reason.slice(0, 300) : 'bilinmeyen hata');
  });
  ipcMain.on(IPC.openPanel, (e, tab: unknown) => {
    if (roleOf(e)) shell.openPanel(validateTab(tab));
  });
  ipcMain.on(IPC.e2eReport, (e, data: unknown) => {
    if (shell.cfg.e2e && roleOf(e)) {
      if (shell.rendererLog.length < 200) shell.rendererLog.push(JSON.parse(JSON.stringify(data ?? null)) as unknown);
    }
  });
}
