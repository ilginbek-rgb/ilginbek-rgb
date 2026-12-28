/**
 * What opens the recognition memory's learning (slice 5a, 16 December 2026): a shape moving in the
 * fovea, nothing else. Bands written before the code (docs/GORME-DILIM5-TASARIM.md, section 4):
 *  5  a person moving outside the fovea teaches nothing, and the room is no more familiar after;
 *  6  the eye jumping over an empty room (the bird's own gaze) is no news: nothing is learned;
 *  8  the one who comes with a voice: a bird that saw A while a voice talked and B in silence
 *     comes to have its social drive raised by A, by B at most half as much, by the empty room not
 *     at all. Whether it calls is the call generator's own doing.
 * Reported without a band: how the shape cells fire while a person sits nearly still (do the
 * places tire?), and what a person seen while food came does to the arousal contacts.
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain, POPULATIONS, type NeuroState } from '../../src/core/neuro/circuit';
import { PEOPLE, room, withPerson, type Scene } from '../helpers/faces';
import { answer, atDesk, AWAKE, deskPose, mean, QUIET, show, showLong, VOICE } from '../helpers/foveaView';

const SEEDS = [7, 11, 23];
const f3 = (x: number): string => x.toFixed(3);
const f4 = (x: number): string => x.toFixed(4);
const LONELY = { ...AWAKE, stress: 0.05, socialNeed: 0.6 };
const LOOKING = { ...AWAKE, stress: 0.05, socialNeed: 0.4 };
const has = (k: string): boolean => (POPULATIONS as readonly string[]).includes(k);

describe('what opens the recognition memory`s learning', () => {
  for (const seed of SEEDS) {
    it(`seed ${seed}: a person outside the fovea and the eye's own jumps teach nothing; the one who came with a voice raises the social drive`, async () => {
      // 5. Three minutes each, the fovea on the right half of the picture: the person inside it, or on the left, outside.
      const inside = new NeuralBrain(seed, null);
      await showLong(inside, atDesk(PEOPLE.a, room, 0.75, 0.04), 1800, 0, { fx: () => 0.5 });
      const outside = new NeuralBrain(seed, null);
      await showLong(outside, atDesk(PEOPLE.a, room, 0.2, 0.04), 1800, 0, { fx: () => 0.5 });
      const chIn = inside.perception().recognitionChange as number;
      const chOut = outside.perception().recognitionChange as number;
      const emptyAfter = answer(outside, seed, room(), room(), 10_000).familiar;

      // 6. Three minutes of the empty room, the eye jumping every 3 s between five places, as a bird looks about.
      const SPOTS = [0, 0.375, 0.125, 0.5, 0.25];
      const jumper = new NeuralBrain(seed, null);
      const jumps = await showLong(jumper, () => room(), 1800, 20_000, { fx: (i) => SPOTS[Math.floor(i / 30) % SPOTS.length] as number });
      const chJump = jumper.perception().recognitionChange as number;
      const gateJump = mean(jumps.change);

      // 8. A at the desk for two minutes while a voice talks now and then (1 s of every 5 s while A sits), then B for two minutes in silence; a fairly lonely bird.
      const born = new NeuralBrain(seed, null);
      show(born, () => room(), 50, 30_000, { body: LONELY });
      const naiveState = born.exportState() as NeuroState;
      const talker = new NeuralBrain(seed, naiveState);
      await showLong(talker, atDesk(PEOPLE.a), 1200, 31_000, { body: LONELY, sound: (i) => (i % 500 < 400 && i % 50 < 10 ? VOICE : QUIET) });
      await showLong(talker, atDesk(PEOPLE.b), 1200, 33_000, { body: LONELY });
      const trainedState = talker.exportState() as NeuroState;
      // A copy looks at the room for 1 s, then at the scene for 3 s, in silence.
      const look = (state: NeuroState, scene: (i: number) => Scene): { soc: number; dm: number } => {
        const b = new NeuralBrain(seed, state);
        show(b, () => room(), 10, 40_000, { body: LOOKING });
        const r = show(b, scene, 30, 40_010, { body: LOOKING });
        return { soc: r.spikes.SOC as number, dm: r.spikes.DM as number };
      };
      const sitA = (i: number): Scene => withPerson(PEOPLE.a, deskPose(i), room());
      const sitB = (i: number): Scene => withPerson(PEOPLE.b, deskPose(i), room());
      const seen = { naive: look(naiveState, sitA), trained: look(trainedState, sitA) };
      const other = { naive: look(naiveState, sitB), trained: look(trainedState, sitB) };
      const empty = { naive: look(naiveState, () => room()), trained: look(trainedState, () => room()) };
      const riseA = seen.trained.soc - seen.naive.soc;
      const riseB = other.trained.soc - other.naive.soc;
      const grown = talker.perception().recognitionContacts;

      // Reported, no band: a person sitting nearly still for 40 s; the shape cells' firing in the first 5 s and in 35-40 s.
      let sitting = 'no shape cells';
      if (has('FE')) {
        const sitter = new NeuralBrain(seed, null);
        const still = (i: number): Scene => withPerson(PEOPLE.a, { ...deskPose(i), cx: 0.5 + 0.01 * Math.sin(i / 23), yaw: 0.05 * Math.sin(i / 17), scale: 1, roll: 0, light: 1 }, room());
        show(sitter, () => room(), 10, 50_000);
        const early = show(sitter, still, 50, 50_010);
        show(sitter, still, 300, 50_060);
        const late = show(sitter, still, 50, 50_360);
        const n = 384;
        sitting = `FE ${((early.spikes.FE as number) / n / 5).toFixed(2)} Hz in 0-5 s, ${((late.spikes.FE as number) / n / 5).toFixed(2)} Hz in 35-40 s`;
      }
      // Reported, no band: C seen for two minutes while food comes now and then (dopamine every 10 s while C sits), against A without food.
      const fed = new NeuralBrain(seed, null);
      await showLong(fed, atDesk(PEOPLE.c), 1200, 60_000, { reward: (i) => (i % 500 < 400 && i % 100 === 50 ? 0.5 : 0) });
      const unfed = new NeuralBrain(seed, null);
      await showLong(unfed, atDesk(PEOPLE.a), 1200, 60_000);
      const arousalFed = fed.perception().recognitionContacts?.arousal ?? 0;
      const arousalUnfed = unfed.perception().recognitionContacts?.arousal ?? 0;

      console.log(
        `MEASURED seed ${seed}: 5 change inside ${f4(chIn)} outside ${f4(chOut)} (ratio ${f3(chOut / Math.max(1e-12, chIn))}), empty room after ${f3(emptyAfter)}; ` +
          `6 change ${f4(chJump)}, transmitter mean ${f4(gateJump)}; ` +
          `8 SOC A ${seen.naive.soc}->${seen.trained.soc} (+${riseA}), B ${other.naive.soc}->${other.trained.soc} (+${riseB}), empty ${empty.naive.soc}->${empty.trained.soc}, DM A ${seen.trained.dm} B ${other.trained.dm}, contacts social ${f4(grown?.social ?? 0)} arousal ${f4(grown?.arousal ?? 0)}; ` +
          `sitting: ${sitting}; arousal contacts C with food ${f4(arousalFed)}, A without ${f4(arousalUnfed)}`,
      );

      // 5. Outside the fovea: less than a tenth of what the same person teaches inside it; the room as at birth.
      expect(chIn).toBeGreaterThan(0);
      expect(chOut).toBeLessThan(0.1 * chIn);
      expect(Math.abs(emptyAfter - 1)).toBeLessThanOrEqual(0.02);
      // 6. The eye's own jumps over a still room: no learning, the gate hardly opens.
      expect(chJump).toBeLessThanOrEqual(0.005);
      expect(gateJump).toBeLessThanOrEqual(0.05);
      // 8. The one who came with a voice: A raises the social drive, B at most half as much, the empty room within 1 % of the bird that saw nobody.
      expect(riseA).toBeGreaterThan(0);
      expect(riseB).toBeLessThanOrEqual(0.5 * riseA);
      expect(Math.abs(empty.trained.soc - empty.naive.soc)).toBeLessThanOrEqual(0.01 * empty.naive.soc);
    }, 1_800_000);
  }
});
