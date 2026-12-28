/**
 * The gaze trace (vision note §18.26, item 2): now and then a minute of where the fovea lay in the
 * picture, frame by frame, beside how much of the coarse view changed and how fast the large
 * field, the recognition memory and the fovea's motion cells fired. For measuring the eye's real
 * course, so a test can give a brain the same course; the bird reads none of it.
 *
 * Numbers only: the fovea's aim as the eye sent it with the frame (`SightFrame.aim`), the share of
 * the coarse view's squares that changed since the frame before, the frame's time step, and three
 * mean rates from the snapshot the shell makes on every tick anyway. Never a picture, and nothing a
 * picture could be made again from.
 *
 * Every `everyMs` (30 min) a burst of `burstMs` (60 s) begins with the first frame after the turn
 * of the period; when it ends it becomes one line. In any `dayMs` (24 h of the shell's clock) at
 * most `dayBytes` (1 MB) is written: a burst past that is dropped, and the next line says how many
 * were.
 */

export interface GazeTraceOptions {
  everyMs: number;
  burstMs: number;
  /** Rates are read at most this often in a burst (the snapshot's rates are means over 0.5 s). */
  rateEveryMs: number;
  /** Frames kept in one burst at most (the eye sends about 10 a second). */
  maxFrames: number;
  dayMs: number;
  dayBytes: number;
}

export const GAZE_TRACE_DEFAULTS: GazeTraceOptions = {
  everyMs: 30 * 60_000,
  burstMs: 60_000,
  rateEveryMs: 500,
  maxFrames: 1200,
  dayMs: 24 * 3_600_000,
  dayBytes: 1_000_000,
};

const num = (x: unknown, digits: number): string => (typeof x === 'number' && Number.isFinite(x) ? x.toFixed(digits) : '?');

export class GazeTrace {
  private period = Number.NaN;
  private from = -1;
  private dt: string[] = [];
  private ax: string[] = [];
  private ay: string[] = [];
  private changed: string[] = [];
  private lf: string[] = [];
  private rm: string[] = [];
  private fm: string[] = [];
  private rateAt = Number.NEGATIVE_INFINITY;
  private dayFrom = Number.NaN;
  private dayUsed = 0;
  private dropped = 0;

  constructor(
    private readonly write: (line: string) => void,
    private readonly o: GazeTraceOptions = GAZE_TRACE_DEFAULTS,
  ) {}

  /** true while a burst is being gathered. */
  get active(): boolean {
    return this.from >= 0;
  }

  /**
   * One frame the bird's brain was given: the shell's clock, the frame's time step, the fovea's aim
   * (absent from an eye that does not say), and the share of the coarse view that changed since the
   * frame before (null for the first).
   */
  frame(nowMs: number, dtS: number, aim: readonly number[] | undefined, changed: number | null): void {
    const period = Math.floor(nowMs / this.o.everyMs);
    if (period !== this.period && !this.active) {
      this.period = period;
      this.from = nowMs;
      this.rateAt = Number.NEGATIVE_INFINITY;
    }
    if (!this.active) return;
    if (this.dt.length < this.o.maxFrames) {
      this.dt.push(num(1000 * dtS, 0));
      this.ax.push(num(aim?.[0], 2));
      this.ay.push(num(aim?.[1], 2));
      this.changed.push(changed === null ? '?' : num(100 * changed, 0));
    }
    this.endIfDue(nowMs);
  }

  /** The mean rates (Hz) of the shell's own snapshot, read at most every `rateEveryMs` of a burst; also ends a burst whose time is up. */
  rates(nowMs: number, lfHz: unknown, rmHz: unknown, fmHz: unknown): void {
    if (!this.active) return;
    if (nowMs - this.rateAt >= this.o.rateEveryMs) {
      this.rateAt = nowMs;
      this.lf.push(num(lfHz, 1));
      this.rm.push(num(rmHz, 1));
      this.fm.push(num(fmHz, 1));
    }
    this.endIfDue(nowMs);
  }

  private endIfDue(nowMs: number): void {
    if (nowMs - this.from < this.o.burstMs) return;
    const line =
      `gaze trace: burst from shell second ${Math.round(this.from / 1000)}, ${Math.round((nowMs - this.from) / 1000)} s, ${this.dt.length} frames` +
      (this.dropped > 0 ? `, ${this.dropped} bursts before it not written (day's bytes used up)` : '') +
      `; frame ms ${this.dt.join(',')}; fovea x ${this.ax.join(',')}; fovea y ${this.ay.join(',')}; view changed % ${this.changed.join(',')}` +
      `; every ${this.o.rateEveryMs} ms: large field Hz ${this.lf.join(',')}; memory Hz ${this.rm.join(',')}; fovea motion Hz ${this.fm.join(',')}`;
    this.from = -1;
    this.dt = [];
    this.ax = [];
    this.ay = [];
    this.changed = [];
    this.lf = [];
    this.rm = [];
    this.fm = [];
    if (!(nowMs - this.dayFrom < this.o.dayMs)) {
      this.dayFrom = nowMs;
      this.dayUsed = 0;
    }
    // The log file adds a 20-character stamp and a line end.
    const bytes = line.length + 21;
    if (this.dayUsed + bytes > this.o.dayBytes) {
      this.dropped += 1;
      return;
    }
    this.dayUsed += bytes;
    this.dropped = 0;
    this.write(line);
  }
}
