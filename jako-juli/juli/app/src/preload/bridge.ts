/**
 * Builds the `window.papagan` bridge for a renderer role. Runs in the sandboxed preload, so it may
 * only use `contextBridge` and `ipcRenderer`. Every call goes through a fixed IPC channel from
 * src/shared/ipc.ts; the main process validates arguments and the sender.
 */
import { contextBridge, ipcRenderer } from 'electron';
import type { IpcRendererEvent } from 'electron';
import type { Command, CommandResult, OfflineReport, SimEvent, Snapshot } from '../core/types';
import { IPC } from '../shared/ipc';
import type { BackupInfo, NeighbourViewShown, PapaganBridge, StaticInfo, UiSettings } from '../shared/ipc';

function subscribe<T>(channel: string, cb: (value: T) => void): () => void {
  const listener = (_e: IpcRendererEvent, value: T): void => cb(value);
  ipcRenderer.on(channel, listener);
  return () => {
    ipcRenderer.removeListener(channel, listener);
  };
}

export function exposeBridge(role: 'overlay' | 'panel'): void {
  const bridge: PapaganBridge = {
    onSnapshot: (cb) => subscribe<Snapshot>(IPC.snapshot, cb),
    onEvents: (cb) => subscribe<SimEvent[]>(IPC.events, cb),
    onNeighbourView: (cb) => subscribe<NeighbourViewShown | null>(IPC.neighbourView, cb),
    command: (cmd: Command) => ipcRenderer.invoke(IPC.command, cmd) as Promise<CommandResult>,
    getStatic: () => ipcRenderer.invoke(IPC.getStatic) as Promise<StaticInfo>,
    setInteractive: (on: boolean) => {
      if (role === 'overlay') ipcRenderer.send(IPC.setInteractive, on === true);
    },
    ack: (tick: number) => {
      if (role === 'overlay') ipcRenderer.send(IPC.overlayAck, tick);
    },
    reportFailure: (reason: string) => {
      if (role === 'overlay') ipcRenderer.send(IPC.overlayFailed, String(reason).slice(0, 300));
    },
    reportBody: (report) => {
      if (role === 'overlay') ipcRenderer.send(IPC.overlayBody, report);
    },
    reportScene: (report) => {
      if (role === 'overlay') ipcRenderer.send(IPC.overlayScene, report);
    },
    openPanel: (tab?: string) => ipcRenderer.send(IPC.openPanel, typeof tab === 'string' ? tab : null),
    exportSave: () => ipcRenderer.invoke(IPC.exportSave) as Promise<{ ok: boolean; path?: string; messageTr?: string }>,
    deleteAllData: () => ipcRenderer.invoke(IPC.deleteAllData) as Promise<{ ok: boolean; messageTr?: string }>,
    getOfflineReport: () => ipcRenderer.invoke(IPC.getOfflineReport) as Promise<OfflineReport | null>,
    listBackups: () => ipcRenderer.invoke(IPC.listBackups) as Promise<BackupInfo[]>,
    restoreBackup: (file: string) => ipcRenderer.invoke(IPC.restoreBackup, file) as Promise<{ ok: boolean; messageTr?: string }>,
    onSettings: (cb) => {
      const off = subscribe<UiSettings>(IPC.settings, cb);
      // The current value arrives right after subscribing.
      void (ipcRenderer.invoke(IPC.setSettings, {}) as Promise<UiSettings>).then(cb);
      return off;
    },
    setSettings: (patch) => ipcRenderer.invoke(IPC.setSettings, patch) as Promise<UiSettings>,
    e2eReport: (data: unknown) => ipcRenderer.send(IPC.e2eReport, data),
  };
  contextBridge.exposeInMainWorld('papagan', bridge);
}
