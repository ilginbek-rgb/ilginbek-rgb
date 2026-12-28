/**
 * The overlays' place among the windows: always on top, but never brought up on a timer, so
 * that a screen saver that comes later covers the bird as it covers everything else. A window
 * that has lost its always-on-top mark (or was made without it) is brought up only while
 * somebody is at the screen, and one input alone is not somebody.
 *
 * The manager itself needs Electron and is not run here. `Desk` below is this file's own model
 * of how Windows orders windows (not measured here, only seen on the real screen on
 * 2026-12-10: the bird, brought up every three seconds, lay on top of a running screen saver,
 * while a program that never brings its window up again lay below it). `turn` is the few
 * lines of `OverlayManager.keepOnTop`, written out again with the model in place of the window.
 */
import { describe, expect, it } from 'vitest';
import { INPUT_APART_MS, Presence, PRESENT_INPUTS, PRESENT_WINDOW_MS, shouldClaimTop, TOP_CHECK_MS, TopWatch } from '../../src/main/logic/onTop';

/** The host loop's real period on Windows (a 50 ms timer fires about every 62.3 ms). */
const TURN_MS = 62.3;

/**
 * Windows from the front to the back. Those with the always-on-top mark are in front of all
 * the others; among themselves they lie in the order in which they were last brought up.
 */
class Desk {
  private order: { name: string; top: boolean }[] = [];

  /** A new window: in front of the others of its kind. */
  open(name: string, top: boolean): void {
    this.close(name);
    const w = { name, top };
    if (top) this.order.unshift(w);
    else this.order.splice(this.firstOrdinary(), 0, w);
  }

  close(name: string): void {
    this.order = this.order.filter((w) => w.name !== name);
  }

  /** What bringing an overlay up does: it gets the mark and comes in front of everything. */
  bringUp(name: string): void {
    this.open(name, true);
  }

  /** Something takes the mark away: the window falls behind every marked one. */
  unmark(name: string): void {
    this.open(name, false);
  }

  isOpen(name: string): boolean {
    return this.order.some((w) => w.name === name);
  }

  hasMark(name: string): boolean {
    return this.order.find((w) => w.name === name)?.top ?? false;
  }

  inFrontOf(a: string, b: string): boolean {
    const ia = this.order.findIndex((w) => w.name === a);
    const ib = this.order.findIndex((w) => w.name === b);
    return ia >= 0 && ib >= 0 && ia < ib;
  }

  private firstOrdinary(): number {
    const i = this.order.findIndex((w) => !w.top);
    return i < 0 ? this.order.length : i;
  }
}

interface Shell {
  desk: Desk;
  watch: TopWatch;
  presence: Presence;
  /** When the last keyboard or mouse input happened (ms on the loop's clock). */
  inputAtMs: number;
  /** The system's own word: 'active', 'idle' or 'locked'. */
  idleState: string;
  /** Times the bird's window was brought up. */
  claims: number[];
}

function shell(lastInputMs = 0): Shell {
  return { desk: new Desk(), watch: new TopWatch(), presence: new Presence(), inputAtMs: lastInputMs, idleState: 'active', claims: [] };
}

/** Seconds since the last input as the system reports them: whole seconds. */
const idleS = (s: Shell, nowMs: number): number => Math.floor((nowMs - s.inputAtMs) / 1000);

/** What `OverlayManager.create` does: the mark only when somebody is at the screen. */
function make(s: Shell, nowMs: number): void {
  s.desk.open('bird', s.presence.look(nowMs, s.idleState, idleS(s, nowMs)) === null);
}

/** One turn of the host loop: `OverlayManager.keepOnTop` for one window called 'bird'. */
function turn(s: Shell, nowMs: number): void {
  if (!s.watch.due(nowMs)) return;
  const away = s.presence.look(nowMs, s.idleState, idleS(s, nowMs)) !== null;
  if (!s.desk.isOpen('bird') || !shouldClaimTop(s.desk.hasMark('bird'), away)) return;
  s.desk.bringUp('bird');
  s.claims.push(nowMs);
}

/**
 * Turns the loop for `forMs` from `fromMs` on and returns the end time. `input`: 'moving' (an
 * input on every turn), 'working' (one every three seconds), 'none'. `each` is called on every turn.
 */
function run(s: Shell, fromMs: number, forMs: number, input: 'moving' | 'working' | 'none', each: (nowMs: number) => void = () => undefined): number {
  let t = fromMs;
  let nextInputMs = fromMs;
  for (; t < fromMs + forMs; t += TURN_MS) {
    if (input === 'moving') s.inputAtMs = t;
    else if (input === 'working' && t >= nextInputMs) {
      s.inputAtMs = t;
      nextInputMs += 3000;
    }
    turn(s, t);
    each(t);
  }
  return t;
}

/** A single input at `nowMs`, as a screenshot tool or a remote session can make one. */
function oneInput(s: Shell, nowMs: number): void {
  s.inputAtMs = nowMs;
}

describe('shell: the overlay is always on top, and a screen saver still covers it', () => {
  it('made while somebody works and left alone: has the mark and is never brought up again', () => {
    const s = shell();
    s.desk.open('editor', false);
    let t = run(s, 0, 30_000, 'working');
    make(s, t);
    expect(s.desk.hasMark('bird')).toBe(true);
    t = run(s, t, 600_000, 'working');
    expect(s.claims).toHaveLength(0);
    expect(s.desk.inFrontOf('bird', 'editor')).toBe(true);
  });

  it('a screen saver comes up after it: the bird stays below it for as long as it runs', () => {
    const s = shell();
    s.desk.open('editor', false);
    s.desk.open('bird', true);
    let t = run(s, 0, 20_000, 'working');
    // A minute without input, then the screen saver's window, always on top like the bird's.
    t = run(s, t, 60_000, 'none');
    s.desk.open('saver', true);
    let above = 0;
    t = run(s, t, 600_000, 'none', () => (above += s.desk.inFrontOf('bird', 'saver') ? 1 : 0));
    expect(above).toBe(0);
    expect(s.claims).toHaveLength(0);
    // Still in front of the user's own windows, so it is there again when the saver goes.
    s.desk.close('saver');
    expect(s.desk.hasMark('bird')).toBe(true);
    expect(s.desk.inFrontOf('bird', 'editor')).toBe(true);
  });

  it('input that does not end the screen saver, even half a minute of it: the bird that has the mark stays below', () => {
    const s = shell();
    s.desk.open('bird', true);
    let t = run(s, 0, 90_000, 'none');
    s.desk.open('saver', true);
    let above = 0;
    const count = (): void => void (above += s.desk.inFrontOf('bird', 'saver') ? 1 : 0);
    t = run(s, t, 120_000, 'none', count);
    t = run(s, t, 30_000, 'moving', count);
    t = run(s, t, 120_000, 'none', count);
    expect(above).toBe(0);
    expect(s.claims).toHaveLength(0);
  });

  it('the system reports the screen saver itself (or the lock screen): nothing is brought up, input or not', () => {
    const s = shell();
    s.desk.open('saver', true);
    s.idleState = 'locked';
    make(s, 0);
    expect(s.desk.hasMark('bird')).toBe(false);
    const t = run(s, 0, 60_000, 'moving');
    run(s, t, 300_000, 'none');
    expect(s.claims).toHaveLength(0);
    expect(s.desk.inFrontOf('saver', 'bird')).toBe(true);
  });

  it('the mark is taken away while somebody works: brought up again once, within half a second and a turn', () => {
    const s = shell();
    s.desk.open('editor', false);
    s.desk.open('bird', true);
    let t = run(s, 0, 30_000, 'working');
    s.desk.unmark('bird');
    s.desk.open('editor', false);
    expect(s.desk.inFrontOf('editor', 'bird')).toBe(true);
    const lostAt = t;
    t = run(s, t, 60_000, 'working');
    expect(s.claims).toHaveLength(1);
    expect(s.claims[0]! - lostAt).toBeGreaterThanOrEqual(0);
    expect(s.claims[0]! - lostAt).toBeLessThan(TOP_CHECK_MS + TURN_MS);
    expect(s.desk.inFrontOf('bird', 'editor')).toBe(true);
  });

  it('made under a screen saver (2026-12-10, 07:23): no mark, below it; single inputs minutes apart do not bring it up', () => {
    // Nobody for 93 s when the window is made, as the log said that morning.
    const s = shell(-93_000);
    s.desk.open('saver', true);
    make(s, 0);
    expect(s.desk.hasMark('bird')).toBe(false);
    let above = 0;
    const count = (): void => void (above += s.desk.inFrontOf('bird', 'saver') ? 1 : 0);
    let t = run(s, 0, 200_000, 'none', count);
    // An input comes and the saver stays (that morning: about 07:26:50), and another later.
    oneInput(s, t);
    t = run(s, t, 60_000, 'none', count);
    oneInput(s, t);
    t = run(s, t, 300_000, 'none', count);
    expect(above).toBe(0);
    expect(s.claims).toHaveLength(0);
  });

  it('two inputs close together are still not somebody; three seconds of moving the mouse are', () => {
    const s = shell(-400_000);
    make(s, 0);
    let t = run(s, 0, 60_000, 'none');
    oneInput(s, t);
    t = run(s, t, 4000, 'none');
    oneInput(s, t);
    t = run(s, t, 30_000, 'none');
    expect(s.claims).toHaveLength(0);
    const backAt = t;
    run(s, t, 10_000, 'moving');
    expect(s.claims).toHaveLength(1);
    // The third input counted is the second one that comes `INPUT_APART_MS` after the one before.
    expect(s.claims[0]! - backAt).toBeGreaterThanOrEqual((PRESENT_INPUTS - 1) * INPUT_APART_MS);
    expect(s.claims[0]! - backAt).toBeLessThan((PRESENT_INPUTS - 1) * (INPUT_APART_MS + TOP_CHECK_MS + TURN_MS) + TOP_CHECK_MS + TURN_MS);
    expect(s.desk.hasMark('bird')).toBe(true);
  });

  it('the mark is taken away while nobody is there: not brought up under the screen saver, only when somebody is back', () => {
    const s = shell();
    s.desk.open('bird', true);
    let t = run(s, 0, 60_000, 'none');
    s.desk.open('saver', true);
    s.desk.unmark('bird');
    t = run(s, t, 600_000, 'none');
    expect(s.claims).toHaveLength(0);
    expect(s.desk.inFrontOf('saver', 'bird')).toBe(true);
    // The first input ends this saver; the user goes on working.
    s.desk.close('saver');
    const backAt = t;
    run(s, t, 20_000, 'working');
    expect(s.claims).toHaveLength(1);
    // Inputs at 0, 3 and 6 s after coming back.
    expect(s.claims[0]! - backAt).toBeGreaterThanOrEqual(6000);
    expect(s.claims[0]! - backAt).toBeLessThan(6000 + 1000 + TOP_CHECK_MS + TURN_MS);
    expect(s.desk.hasMark('bird')).toBe(true);
  });

  it('at the start nothing was seen yet: made without the mark, brought up once the user moves the mouse', () => {
    // The click that started the program, two seconds ago, is one input.
    const s = shell(-2000);
    s.desk.open('editor', false);
    make(s, 0);
    expect(s.desk.hasMark('bird')).toBe(false);
    run(s, 0, 10_000, 'moving');
    expect(s.claims).toHaveLength(1);
    expect(s.claims[0]!).toBeLessThan(2 * (INPUT_APART_MS + TOP_CHECK_MS + TURN_MS));
    expect(s.desk.inFrontOf('bird', 'editor')).toBe(true);
  });

  it('the mark is looked at about twice a second, whatever the loop rate', () => {
    const watch = new TopWatch();
    expect(watch.due(1000)).toBe(true);
    expect(watch.due(1000 + TURN_MS)).toBe(false);
    let looked = 0;
    for (let t = 2000; t < 62_000; t += TURN_MS) looked += watch.due(t) ? 1 : 0;
    // 60 s / 0.5 s = 120; each look waits for the first turn at or after its time.
    expect(looked).toBeGreaterThanOrEqual(105);
    expect(looked).toBeLessThanOrEqual(120);
  });

  it('brought up only without the mark and with somebody at the screen', () => {
    expect(shouldClaimTop(true, false)).toBe(false);
    expect(shouldClaimTop(true, true)).toBe(false);
    expect(shouldClaimTop(false, true)).toBe(false);
    expect(shouldClaimTop(false, false)).toBe(true);
  });
});

describe('shell: when somebody counts as being at the screen', () => {
  /** Looks twice a second for `forMs` with an input every `everyMs`; returns the last answer. */
  function watchFor(p: Presence, fromMs: number, forMs: number, everyMs: number | null, state = 'active'): string | null {
    let answer: string | null = null;
    let inputAt = fromMs - 500_000;
    for (let t = fromMs; t < fromMs + forMs; t += 560.7) {
      if (everyMs !== null) inputAt = fromMs + Math.floor((t - fromMs) / everyMs) * everyMs;
      answer = p.look(t, state, Math.floor((t - inputAt) / 1000));
    }
    return answer;
  }

  it('typing or moving the mouse: somebody, from the third second on', () => {
    const p = new Presence();
    expect(watchFor(p, 0, 2500, 100)).not.toBeNull();
    expect(watchFor(p, 2500, 2500, 100)).toBeNull();
  });

  it('nobody for minutes: says how many inputs it saw', () => {
    const p = new Presence();
    expect(watchFor(p, 0, 120_000, null)).toBe(`0 of ${PRESENT_INPUTS} inputs in the last ${PRESENT_WINDOW_MS / 1000} s`);
  });

  it('one input counts once, however often it is looked at, although the system reports whole seconds', () => {
    const p = new Presence();
    watchFor(p, 0, 60_000, null);
    // One input at 60 s, then nothing: looked at 35 times in the next 20 s.
    let most = 0;
    for (let t = 60_000; t < 80_000; t += 560.7) {
      const answer = p.look(t, 'active', Math.floor((t - 60_000) / 1000));
      expect(answer).not.toBeNull();
      most = Math.max(most, Number(answer!.split(' ')[0]));
    }
    expect(most).toBe(1);
  });

  it('somebody who stops: still counted ten seconds later, no longer after twenty', () => {
    const p = new Presence();
    expect(watchFor(p, 0, 10_000, 100)).toBeNull();
    // The three inputs counted last lie within the five seconds before the last input.
    expect(watchFor(p, 10_000, 10_000, null)).toBeNull();
    expect(watchFor(p, 20_000, PRESENT_WINDOW_MS - 10_000, null)).toBe(`0 of ${PRESENT_INPUTS} inputs in the last ${PRESENT_WINDOW_MS / 1000} s`);
  });

  it('a screen saver the system reports, or the lock screen: nobody, even while input comes', () => {
    const p = new Presence();
    expect(watchFor(p, 0, 10_000, 100, 'locked')).toBe('screen saver or lock screen');
    // The inputs were seen all the same: unlocked, somebody is there at once.
    expect(p.look(10_100, 'active', 0)).toBeNull();
  });

  it('an idle time that cannot be read says nothing: only the lock counts then', () => {
    const p = new Presence();
    expect(p.look(0, 'active', Number.NaN)).toBeNull();
    expect(p.look(600, 'unknown', Number.POSITIVE_INFINITY)).toBeNull();
    expect(p.look(1200, 'active', -1)).toBeNull();
    expect(p.look(1800, 'locked', Number.NaN)).toBe('screen saver or lock screen');
  });

  it('needs more than one input, and the inputs have to be apart by more than the report is exact', () => {
    expect(PRESENT_INPUTS).toBeGreaterThanOrEqual(3);
    expect(INPUT_APART_MS).toBeGreaterThan(1000);
    expect(PRESENT_WINDOW_MS).toBeGreaterThan(PRESENT_INPUTS * INPUT_APART_MS);
  });
});
