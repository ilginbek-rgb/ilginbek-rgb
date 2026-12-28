/**
 * File names owned by the save store. Every file the store creates matches one of these
 * patterns, and `deleteAll` / pruning touch nothing else.
 */
export const MAIN_FILE = 'state.json';
export const PREV_FILE = 'state.prev.json';
export const BACKUP_DIR = 'backups';

const TS = '(\\d{8}T\\d{9}Z)';
/** `state-20261209T101530123Z[-label].json` */
export const BACKUP_RE = new RegExp(`^state-${TS}(?:-([a-z][a-z0-9-]{0,31}))?\\.json$`);
/** `<any of our files>.corrupt-<ts>` */
export const CORRUPT_RE = new RegExp(`^(state\\.json|state\\.prev\\.json|state-[0-9TZa-z-]+\\.json)\\.corrupt-${TS}$`);
/** Leftover temp files of interrupted atomic writes. */
export const TMP_RE = /^(state\.json|state\.prev\.json|state-[0-9TZa-z-]+\.json)\.tmp-\d+-\d+$/;
export const LABEL_RE = /^[a-z][a-z0-9-]{0,31}$/;

/** `20261209T101530123Z` for a UTC epoch ms. */
export function formatTs(ms: number): string {
  const iso = new Date(ms).toISOString();
  return iso.replace(/[-:.]/g, '');
}

export function parseTs(ts: string): number {
  const m = /^(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})(\d{3})Z$/.exec(ts);
  if (!m) return Number.NaN;
  const n = m.slice(1).map(Number) as [number, number, number, number, number, number, number];
  return Date.UTC(n[0], n[1] - 1, n[2], n[3], n[4], n[5], n[6]);
}

export function backupName(ms: number, label?: string): string {
  return `state-${formatTs(ms)}${label ? `-${label}` : ''}.json`;
}

/** UTC calendar day key of an epoch ms, e.g. `2026-12-09`. */
export function dayKey(ms: number): string {
  return new Date(ms).toISOString().slice(0, 10);
}

/** Accepts only a bare backup file name created by the store (no directories, no traversal). */
export function isSafeBackupName(file: unknown): file is string {
  return typeof file === 'string' && file.length <= 80 && BACKUP_RE.test(file);
}
