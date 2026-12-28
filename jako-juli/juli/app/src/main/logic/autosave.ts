/**
 * When to write the save file. Pure: the caller passes the monotonic time in ms.
 *
 *  - periodic: every `periodMs` (60 s) of real time while running;
 *  - requested: after important events (naming, care, pause, suspend/lock) as soon as allowed;
 *  - never two automatic saves closer than `minGapMs` (5 s); a request inside the gap waits;
 *  - `forced` saves (quit, shutdown, explicit harness/user saves, before a restore/export) are
 *    always written, so nothing is lost at exit, and they restart the gap.
 */
export interface AutosaveOptions {
  periodMs: number;
  minGapMs: number;
}

export const AUTOSAVE_DEFAULTS: AutosaveOptions = { periodMs: 60_000, minGapMs: 5_000 };

export class AutosaveThrottle {
  private lastSaveMs: number;
  private requested: string | null = null;

  constructor(
    nowMs: number,
    private readonly opts: AutosaveOptions = AUTOSAVE_DEFAULTS,
  ) {
    this.lastSaveMs = nowMs;
  }

  /** Ask for a save soon; the reason is kept for logging. */
  request(reason: string): void {
    if (this.requested === null) this.requested = reason;
  }

  get pendingReason(): string | null {
    return this.requested;
  }

  /** Reason to save now, or null. Call regularly from the host loop. */
  due(nowMs: number): string | null {
    const since = nowMs - this.lastSaveMs;
    if (since < this.opts.minGapMs) return null;
    if (this.requested !== null) return this.requested;
    return since >= this.opts.periodMs ? 'periodic' : null;
  }

  markSaved(nowMs: number): void {
    this.lastSaveMs = nowMs;
    this.requested = null;
  }

  msSinceSave(nowMs: number): number {
    return nowMs - this.lastSaveMs;
  }
}
