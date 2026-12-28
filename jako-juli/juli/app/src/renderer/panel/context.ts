/** Shared types for the panel views. */
import type { Command, CommandResult, Snapshot } from '../../core/types';
import type { PapaganBridge, StaticInfo } from '../../shared/ipc';
import type { TabId } from './logic';

export interface PanelContext {
  readonly bridge: PapaganBridge;
  readonly info: StaticInfo;
  /** true when running against the in-memory development bridge. */
  readonly mock: boolean;
  latest(): Snapshot | null;
  send(cmd: Command): Promise<CommandResult>;
}

export interface TabView {
  readonly id: TabId;
  readonly el: HTMLElement;
  /** Called with the newest snapshot while the tab is visible (throttled). */
  update(s: Snapshot): void;
  /** Called each time the tab becomes visible. */
  activated?(): void;
}

/** Last options set from this panel, used when the snapshot does not carry them. */
export const STORAGE_OFFLINE_POLICY = 'papagan.panel.offlinePolicy';
export const STORAGE_LIGHTS = 'papagan.panel.lights';

export function readStorage(key: string): string | null {
  try {
    return window.localStorage.getItem(key);
  } catch {
    return null;
  }
}

export function writeStorage(key: string, value: string): void {
  try {
    window.localStorage.setItem(key, value);
  } catch {
    // Storage unavailable: the setting simply is not remembered.
  }
}
