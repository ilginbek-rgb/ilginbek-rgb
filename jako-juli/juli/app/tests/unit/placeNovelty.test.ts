import { describe, expect, it } from 'vitest';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import { P } from '../../src/core/params';

/**
 * New room to stand draws the bird (Pepperberg 1999, ch. 5: novelty raised Alex's interest
 * more than his fear; familiar things repeated grew boring). The sight cells of each field adapt
 * slowly to the room to stand seen in it; what is above that drives them harder for a day or so.
 */
const COLS = P('place.columns');
const base = new Array<number>(FIELDS).fill(0);
for (let c = 0; c < COLS; c++) base[c] = 0.6;
base[COLS + 1] = 0.5;
base[2 * COLS + COLS - 2] = 0.5;
/** A high place that appears (a branch put up, a nest hung). */
const NEW = 2 * COLS + 2;
const withNew = base.slice();
withNew[NEW] = 0.4;
const STEP = 20 * 60_000;
const none = new Array<number>(FIELDS).fill(0);

/** Lives `k` choices twenty minutes apart from `t`, arriving where it goes; returns the time and how often it chose NEW. */
function live(c: PlaceCircuit, stand: number[], t: number, k: number): { t: number; picks: number } {
  let here = 0;
  let picks = 0;
  for (let i = 0; i < k; i++) {
    t += STEP;
    const f = c.choose({ stand, bird: none, here }, t);
    if (f >= 0) {
      here = f;
      c.arrive({ stand, bird: none, here }, 0.3, 0, t + 5000);
    }
    if (f === NEW) picks++;
  }
  return { t, picks };
}

describe('a newly appeared place draws the bird for a day or two', () => {
  it('a branch that appears is chosen about twice as often in its first 12 hours as the same branch that was always there; three days on the difference has mostly gone', () => {
    const run = (appears: boolean): { first: number; later: number } => {
      let first = 0;
      let later = 0;
      for (let seed = 1; seed <= 12; seed++) {
        const c = new PlaceCircuit(seed, { boldness: 1, impulsivity: 0.5 }, null);
        let r = live(c, appears ? base : withNew, 0, 72 * 3);
        r = live(c, withNew, r.t, 36);
        first += r.picks;
        r = live(c, withNew, r.t, 72 * 3);
        later += live(c, withNew, r.t, 36).picks;
      }
      return { first, later };
    };
    const fresh = run(true);
    const old = run(false);
    console.log(`MEASURED choices of a high place in 12 h (12 brains x 36 choices): appeared just now ${fresh.first}, always there ${old.first}; three days later ${fresh.later} and ${old.later}`);
    expect(fresh.first).toBeGreaterThan(old.first * 1.6);
    expect(Math.abs(fresh.later - old.later)).toBeLessThan(Math.abs(fresh.first - old.first) * 0.4);
  }, 400_000);
});
