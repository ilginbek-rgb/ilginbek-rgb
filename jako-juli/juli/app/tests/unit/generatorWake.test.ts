/**
 * The generators of the bird's own acts live through the gaps in which the brain is not stepped
 * (16 December 2026). What drives them (the social need, the significance left) does not come from
 * the senses, so it does not stop while the ear and camera are closed. Before, every wake found the
 * call and head-shake generators rested, and the bird called within seconds of nearly every wake
 * (seed 2: 35 of 40 wakes, against 13 % of the 4 s windows of a bird kept awake). See
 * docs/TEST-SONUCLARI.md §72.
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';

const body = { stress: 0.1, socialNeed: 0.68, asleep: false, vocalising: false, light: 1, practiceUrge: 0.58, company: 0 };
const quiet = new Array<number>(24).fill(-90);
const yieldNow = (): Promise<void> => new Promise<void>((resolve) => setImmediate(resolve));

/** Share of 4 s windows with a call or head shake: right after each of `wakes` rests of 30 s, and in a bird kept awake. */
async function rates(seed: number, wakes: number, awakeWindows: number): Promise<{ woken: number; awake: number }> {
  const br = new NeuralBrain(seed, null);
  for (let i = 0; i < 300; i++) br.listen(quiet, 0.2, body);
  let woken = 0;
  for (let n = 0; n < wakes; n++) {
    br.rest(30, () => 1, body);
    let acted = false;
    for (let i = 0; i < 40; i++) {
      const o = br.listen(quiet, 0.1, body);
      if (o.call || o.shake) acted = true;
    }
    if (acted) woken += 1;
    await yieldNow();
  }
  let awake = 0;
  for (let w = 0; w < awakeWindows; w++) {
    let acted = false;
    for (let i = 0; i < 40; i++) {
      const o = br.listen(quiet, 0.1, body);
      if (o.call || o.shake) acted = true;
    }
    if (acted) awake += 1;
    if (w % 10 === 9) await yieldNow();
  }
  return { woken: woken / wakes, awake: awake / awakeWindows };
}

describe('the generators of its own acts after a gap', () => {
  it('a bird woken after 30 s of closed senses calls and shakes about as often as one kept awake, not on nearly every wake', async () => {
    const seeds = [2, 51, 3];
    const got = [];
    for (const s of seeds) got.push(await rates(s, 30, 120));
    const woken = got.reduce((a, r) => a + r.woken, 0) / seeds.length;
    const awake = got.reduce((a, r) => a + r.awake, 0) / seeds.length;
    console.log(`calls or shakes in the first 4 s after a wake / in a 4 s window awake: ${got.map((r, i) => `seed ${seeds[i]} ${(r.woken * 100).toFixed(0)} % / ${(r.awake * 100).toFixed(0)} %`).join('; ')}; mean ${(woken * 100).toFixed(0)} % / ${(awake * 100).toFixed(0)} %`);
    expect(woken).toBeLessThan(2 * awake + 0.1);
  }, 600_000);
});
