/**
 * The generators of the bird's own whistles and chatter (neuro/circuit.ts, VW and VC; 12 December
 * 2026), built like the head-shake generator (tests/unit/headShake.test.ts), and their waking cells (VA,
 * 16 December). Light drives the waking cells; in the dark they and the generators stay silent
 * (Pepperberg 1999, ch. 12: Alex made no sound alone in the dark). Each sound tires the generator cells
 * for half a minute or so; the waking cells tire over hours of light, so they drive the most sound in
 * the first hour of light. While the senses live, these replace the drawn rate of
 * spontaneous sounds (behaviour/arbiter.ts, `vocalRatePerS`). While the brain is not stepped (ear and
 * camera closed), the light still reaches the waking cells: they go on adapting by it (`wakeThrough`),
 * so a brain that wakes in the middle of a lit day does not whistle as at dawn.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';

const quiet = new Array<number>(24).fill(-90);
const measured: string[] = [];
afterAll(() => {
  for (const m of measured) console.log(m);
});

/**
 * Whistles and chatter in `halfSeconds` steps of 0.5 s of silence at light level `light`. Every minute of
 * brain time it lets the test worker answer its runner (the brain is stepped exactly as without the pause).
 */
async function sounds(brain: NeuralBrain, halfSeconds: number, light: number): Promise<{ whistle: number; chatter: number }> {
  let whistle = 0;
  let chatter = 0;
  for (let s = 0; s < halfSeconds; s++) {
    const out = brain.listen(quiet, 0.5, { stress: 0.1, socialNeed: 0.3, asleep: false, vocalising: false, light });
    if (out.whistle) whistle++;
    if (out.chatter) chatter++;
    if (s % 120 === 119) await new Promise<void>((resolve) => setImmediate(resolve));
  }
  return { whistle, chatter };
}

describe('the whistle and chatter generators', () => {
  it('silent in the dark; in the light, rested cells whistle and chatter now and then', async () => {
    const rows: string[] = [];
    let lit = 0;
    for (const seed of [3, 4]) {
      const dark = await sounds(new NeuralBrain(seed, null), 3600, 0);
      const light = await sounds(new NeuralBrain(seed, null), 3600, 1);
      rows.push(`seed ${seed}: dark ${dark.whistle} whistles ${dark.chatter} chatter, light ${light.whistle} whistles ${light.chatter} chatter`);
      expect(dark.whistle + dark.chatter).toBe(0);
      lit += light.whistle + light.chatter;
    }
    measured.push(`whistle and chatter generators, 30 min of silence: ${rows.join('; ')}`);
    expect(lit).toBeGreaterThan(2);
  }, 400_000);

  it('a restored brain goes on where these cells were; one saved before they existed starts them rested', async () => {
    const a = new NeuralBrain(4, null);
    await sounds(a, 600, 1);
    const saved = a.exportState();
    expect(saved?.vw?.cells.length).toBe(6);
    const b = new NeuralBrain(4, saved).exportState();
    expect(b?.vw).toEqual(saved?.vw);
    expect(b?.vc).toEqual(saved?.vc);
    expect(b?.va).toEqual(saved?.va);
    const old = { ...(saved as NonNullable<typeof saved>) };
    delete old.vw;
    delete old.vc;
    delete old.va;
    const rested = new NeuralBrain(4, old).exportState();
    expect(rested?.vw?.cells[1]?.every((x) => x === 0)).toBe(true);
    expect(rested?.vc?.burst).toBe(0);
    expect(rested?.va?.cells[1]?.every((x) => x === 0)).toBe(true);
  });
  it('hours that were not stepped: the waking cells adapt by the light as the same cells stepped one by one would, and recover in the dark', async () => {
    const brain = new NeuralBrain(7, null);
    const bias = (brain as unknown as { vaBias: number[] }).vaBias;
    brain.wakeThrough(3 * 3600, () => 1);
    const lived = brain.net.exportCells('VA')[1] as number[];
    // The same cell equation, stepped every millisecond with its own noise, for three hours of light.
    const leak = 1 / P('nx.cellTauMs');
    const refSteps = Math.round(P('nx.refMs'));
    const noise = P('vp.wake.noise');
    const inc = P('vp.wake.adaptInc');
    const decay = Math.exp(-1 / P('vp.wake.adaptTauMs'));
    const rng = new Rng(99);
    const rows: string[] = [];
    for (const i of [0, 1]) {
      let v = 0;
      let a = 0;
      let ref = 0;
      for (let t = 0; t < 3 * 3600000; t++) {
        if (ref > 0) ref -= 1;
        else {
          const next = v + (P('vp.wake.light') + (bias[i] as number) - a + noise * rng.normal(0, 1) - v) * leak;
          if (next >= 1) {
            v = 0;
            ref = refSteps;
            a += inc;
          } else v = next;
        }
        a *= decay;
      }
      rows.push(`cell ${i}: stepped ${a.toFixed(4)}, lived through ${(lived[i] as number).toFixed(4)}`);
      expect(a).toBeGreaterThan(0.05);
      expect(Math.abs((lived[i] as number) - a)).toBeLessThan(0.05 * a);
    }
    measured.push(`waking cells' adaptation after 3 h of light: ${rows.join('; ')}`);
    // Ten hours of night: the adaptation has worn off.
    brain.wakeThrough(10 * 3600, () => 0);
    for (const a of brain.net.exportCells('VA')[1] as number[]) expect(a).toBeLessThan(0.001);
    // Resting the whole brain through lit hours carries the waking cells the same way.
    const r1 = new NeuralBrain(7, null);
    const r2 = new NeuralBrain(7, null);
    await sounds(r1, 4, 1);
    await sounds(r2, 4, 1);
    r1.rest(5 * 3600, () => 1);
    r2.wakeThrough(5 * 3600, () => 1);
    expect(r1.net.exportCells('VA')[1]).toEqual(r2.net.exportCells('VA')[1]);
  }, 120_000);

  it('a brain woken in the middle of a lit day does not whistle and chatter as at dawn', async () => {
    const rows: string[] = [];
    let dawn = 0;
    let day = 0;
    for (const seed of [3, 4, 5, 6]) {
      const fresh = await sounds(new NeuralBrain(seed, null), 240, 1);
      const woken = new NeuralBrain(seed, null);
      woken.wakeThrough(4 * 3600, () => 1);
      const later = await sounds(woken, 240, 1);
      rows.push(`seed ${seed}: first light ${fresh.whistle + fresh.chatter}, after 4 h of light ${later.whistle + later.chatter}`);
      dawn += fresh.whistle + fresh.chatter;
      day += later.whistle + later.chatter;
    }
    measured.push(`whistles+chatter in the first 2 min awake: ${rows.join('; ')}`);
    expect(dawn).toBeGreaterThan(0);
    expect(day).toBeLessThan(dawn);
  }, 400_000);
});
