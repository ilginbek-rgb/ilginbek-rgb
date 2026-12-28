/**
 * Pure timing rules of the main-process host loop.
 */

/** Interval of the host loop timer, ms. */
export const HOST_TICK_MS = 50;
/** A real delta up to this is simulated as is (the core caps one call at 5 s anyway). */
export const MAX_STEP_MS = 5_000;
/** A real delta above this (blocked event loop, suspended machine) is closed time: offline policy. */
export const GAP_MS = 15_000;

export type DeltaPlan = { kind: 'step'; ms: number } | { kind: 'gap'; ms: number } | { kind: 'none' };

/**
 * Turns a monotonic real-time delta into a plan. Negative or non-finite deltas do nothing,
 * deltas up to MAX_STEP_MS are stepped, deltas between MAX_STEP_MS and GAP_MS are clamped to
 * MAX_STEP_MS (the rest is dropped rather than producing a giant step), longer ones go through
 * the offline policy.
 */
export function planDelta(deltaMs: number): DeltaPlan {
  if (!Number.isFinite(deltaMs) || deltaMs <= 0) return { kind: 'none' };
  if (deltaMs > GAP_MS) return { kind: 'gap', ms: deltaMs };
  return { kind: 'step', ms: Math.min(deltaMs, MAX_STEP_MS) };
}

/** Snapshot push interval: 20 Hz normally, 5 Hz while the bird sleeps, 2 Hz while paused. */
export function snapshotIntervalMs(paused: boolean, asleep: boolean): number {
  if (paused) return 500;
  if (asleep) return 200;
  return 50;
}

/** Closed time to apply at start-up from the save's wall-clock stamp; negative counts as 0. */
export function closedTimeMs(nowRealMs: number, savedAtRealMs: number | undefined): number {
  if (savedAtRealMs === undefined || !Number.isFinite(savedAtRealMs) || !Number.isFinite(nowRealMs)) return 0;
  return Math.max(0, nowRealMs - savedAtRealMs);
}

/** Below this the closed time is not worth an offline step (and no report is produced). */
export const MIN_OFFLINE_MS = 1_000;
