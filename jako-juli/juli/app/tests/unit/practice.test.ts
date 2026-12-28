/**
 * The practice generator of the neural brain (neuro/circuit.ts, PG; 12 December 2026).
 *
 * Built like the head-shake generator (tests/unit/headShake.test.ts): a small group of cells with a
 * steady drive below their threshold, current noise, connections among themselves and an adaptation
 * current. What the memory of heard sounds newly took in (neuro/voice.ts, `practiceDrive`) adds to
 * their drive; the attention transmitter (something alive in sight) takes from it. When the group
 * fires together the bird whistles, and the vocal learning circuit shapes the whistle. The book: Alex
 * practised new words, mostly when alone (Pepperberg 1999, ch. 12). This replaces the multipliers on
 * the drawn rate of whistles of 11 December (docs/TEST-SONUCLARI.md §53, §58).
 */
import { afterAll, describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';

const quiet = new Array<number>(24).fill(-90);
const measured: string[] = [];
afterAll(() => {
  for (const m of measured) console.log(m);
});

/**
 * Whistles of the practice generator in `halfSeconds` steps of 0.5 s of silence. Every minute of brain
 * time it lets the test worker answer its runner (the brain is stepped exactly as without the pause;
 * a loop of minutes without one makes vitest report "Timeout calling onTaskUpdate").
 */
async function whistles(brain: NeuralBrain, halfSeconds: number, practiceUrge: number, company: number): Promise<number> {
  let n = 0;
  for (let s = 0; s < halfSeconds; s++) {
    if (brain.listen(quiet, 0.5, { stress: 0.1, socialNeed: 0.3, asleep: false, vocalising: false, practiceUrge, company }).practice) n++;
    if (s % 120 === 119) await new Promise<void>((resolve) => setImmediate(resolve));
  }
  return n;
}

describe('the practice generator', () => {
  it('silent with nothing new learned; with something new it whistles alone, and hardly at all while someone is in sight', async () => {
    const rows: string[] = [];
    let alone = 0;
    let seen = 0;
    for (const seed of [3, 4]) {
      const none = await whistles(new NeuralBrain(seed, null), 3600, 0, 0);
      const a = await whistles(new NeuralBrain(seed, null), 3600, 0.58, 0);
      const s = await whistles(new NeuralBrain(seed, null), 3600, 0.58, 1);
      rows.push(`seed ${seed}: nothing new ${none}, something new alone ${a}, with someone in sight ${s}`);
      expect(none).toBe(0);
      alone += a;
      seen += s;
    }
    measured.push(`practice generator, 30 min of silence: ${rows.join('; ')}`);
    // Few in half an hour (after each whistle the cells rest about a minute), and they differ much from bird to bird.
    expect(alone).toBeGreaterThanOrEqual(3);
    expect(seen).toBeLessThanOrEqual(alone * 0.2);
    // Six brains, each 30 min of brain time stepped every millisecond (10.8 million steps in all). Alone on
    // the machine (16 Dec 2026, 93 % CPU taken by other work) 277 s; under a full parallel run it went past
    // 400 s. 900 s leaves about three times the measured time.
  }, 900_000);

  it('a restored brain goes on where its practice cells were; a brain saved before they existed starts them rested', async () => {
    const a = new NeuralBrain(4, null);
    await whistles(a, 600, 0.58, 0);
    const saved = a.exportState();
    expect(saved?.pg?.cells.length).toBe(6);
    expect(new NeuralBrain(4, saved).exportState()?.pg).toEqual(saved?.pg);
    const old = { ...(saved as NonNullable<typeof saved>) };
    delete old.pg;
    const rested = new NeuralBrain(4, old).exportState()?.pg;
    expect(rested?.burst).toBe(0);
    expect(rested?.cells[1]?.every((x) => x === 0)).toBe(true);
  });
});
