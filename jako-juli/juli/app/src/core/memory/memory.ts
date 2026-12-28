/**
 * Minimal persistent memory of v1: a bounded log of care events (refills, cleaning) and
 * counters. Later phases (routine expectancy, bonding) build on it. Plain JSON.
 */

export type CareKind = 'food' | 'water' | 'emptyCup' | 'clean' | 'cleanAll';

export interface CareRecord {
  kind: CareKind;
  simMs: number;
  /** Food id for 'food', otherwise ''. */
  detail: string;
  amount: number;
}

export interface MemoryState {
  version: 1;
  care: CareRecord[];
  careCounts: Record<string, number>;
}

/** Storage bound of the care log (oldest entries are dropped first). */
const MAX_CARE_RECORDS = 200;

export function createMemoryState(): MemoryState {
  return { version: 1, care: [], careCounts: {} };
}

export function recordCare(mem: MemoryState, kind: CareKind, simMs: number, detail = '', amount = 0): void {
  mem.care.push({ kind, simMs, detail, amount });
  if (mem.care.length > MAX_CARE_RECORDS) mem.care.splice(0, mem.care.length - MAX_CARE_RECORDS);
  mem.careCounts[kind] = (mem.careCounts[kind] ?? 0) + 1;
}

/** true when `value` has the shape of a memory state (used when restoring a save). */
export function isMemoryState(value: unknown): value is MemoryState {
  const m = value as MemoryState | null;
  return !!m && typeof m === 'object' && Array.isArray(m.care) && typeof m.careCounts === 'object' && m.careCounts !== null;
}
