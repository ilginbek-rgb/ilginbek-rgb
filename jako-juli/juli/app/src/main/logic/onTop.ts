/**
 * The overlays' place among the windows: above the desktop and the user's windows, but below
 * what covers the whole screen while nobody is at it (a screen saver, the lock screen).
 *
 * Windows keeps the always-on-top windows in the order in which they were last brought up. A
 * screen saver's window comes up after the overlay, so it covers the bird as long as the overlay
 * is not brought up again. The overlay therefore keeps its always-on-top mark but is never
 * raised on a timer: it is brought up only when it has not got the mark (it was taken from it,
 * or the window was made without it), and then only while somebody is at the screen. (Until
 * 2026-12-10 it was raised every three seconds; the bird was then drawn on top of a running
 * screen saver while everything it lives among, drawn by another program, stayed hidden below
 * it, and was seen keeping clear of things that were not there.)
 *
 * Somebody at the screen: the system reports its own screen saver and the lock screen, but not
 * a program that covers the screen on its own, and a single input does not end every screen
 * saver (both seen on 2026-12-10: twice in six minutes an input came and the saver stayed). So
 * one input is not taken for a person; several in a short while are (`Presence`).
 */

/** How often the overlays' always-on-top mark is looked at. */
export const TOP_CHECK_MS = 500;

/**
 * Two inputs count as two when they are at least this far apart. The system reports the time
 * since the last input in whole seconds, so one input can look up to a second newer or older.
 */
export const INPUT_APART_MS = 1500;
/** Somebody is at the screen when this many inputs were seen ... */
export const PRESENT_INPUTS = 3;
/** ... within this long. */
export const PRESENT_WINDOW_MS = 20_000;

/**
 * Tells from the system's idle report whether somebody is at the screen: a few inputs in a
 * short while (about three seconds of moving the mouse or typing are enough), and no screen
 * saver or lock screen that the system reports.
 */
export class Presence {
  /** When the last few inputs happened (monotonic ms, as far as the report tells), oldest first. */
  private inputs: number[] = [];

  /**
   * `nowMs`: a monotonic clock. `idleState`: the system's word ('locked' while its own screen
   * saver runs or the session is locked). `idleS`: seconds since the last keyboard or mouse
   * input. Returns why nobody counts as being at the screen now, or null when somebody is.
   * An idle time that cannot be read says nothing: then only 'locked' counts.
   */
  look(nowMs: number, idleState: string, idleS: number): string | null {
    const readable = Number.isFinite(idleS) && idleS >= 0;
    if (readable) {
      const at = nowMs - idleS * 1000;
      const last = this.inputs[this.inputs.length - 1];
      if (last === undefined || at - last >= INPUT_APART_MS) {
        this.inputs.push(at);
        if (this.inputs.length > PRESENT_INPUTS) this.inputs.shift();
      }
    }
    if (idleState === 'locked') return 'screen saver or lock screen';
    if (!readable) return null;
    const seen = this.inputs.filter((at) => nowMs - at <= PRESENT_WINDOW_MS).length;
    if (seen >= PRESENT_INPUTS) return null;
    return `${seen} of ${PRESENT_INPUTS} inputs in the last ${PRESENT_WINDOW_MS / 1000} s`;
  }
}

/**
 * True when an overlay window should be brought up above the other windows now: it has lost
 * (or was made without) its always-on-top mark, and somebody is at the screen. A window that
 * still has the mark is left where it is: bringing it up again would put it over a screen saver.
 */
export function shouldClaimTop(hasMark: boolean, away: boolean): boolean {
  return !hasMark && !away;
}

/** Says when the overlays' always-on-top mark is due to be looked at again (every `TOP_CHECK_MS`). */
export class TopWatch {
  private lookedAtMs: number | null = null;

  /** `nowMs`: a monotonic clock. True on the first call and then once per `TOP_CHECK_MS`. */
  due(nowMs: number): boolean {
    if (this.lookedAtMs !== null && nowMs - this.lookedAtMs < TOP_CHECK_MS) return false;
    this.lookedAtMs = nowMs;
    return true;
  }
}
