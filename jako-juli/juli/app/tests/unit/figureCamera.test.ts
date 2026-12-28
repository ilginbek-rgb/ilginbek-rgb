/**
 * The figure cells (slice 5a) and a real camera's unsteadiness (17 December 2026). Live, in a
 * still, lit room, Juli's colour change, side, inside and figure colour cells fired several
 * times as often as when a made-up person sits at the desk in the tests, and her recognition
 * memory learned the room within minutes (docs/CANLI-TANIMA-IZLEME.md). The tests' pictures had
 * no camera in them; here they go through one (tests/helpers/camera.ts: pixel noise, the
 * compression's blocks, the camera's exposure and white balance; three levels).
 *
 * Bands, set before the brain was changed (main session, 17 December):
 * 1. the empty room through the camera: the colour change (FX), side (FD), inside (FI) and
 *    figure colour (FK) cells fire at most 10% of what they fire while A sits at the desk
 *    (without the camera);
 * 2. A at the desk through the camera: each of them at least 80% of what it fires without;
 * 3. half an hour of the empty room through the camera, while something passes at the edge of
 *    the view every half minute (outside the fovea): the recognition memory's synapses move at
 *    most 1% (sum |w - w0| / sum w0).
 * Seed 7, the fovea in the middle of the picture.
 *
 * Band 3's second condition was changed after its result (TEST-SONUCLARI §116, from the decision
 * of §110). It used to require that the shape at the edge opened the learning gate (mean > 0.05),
 * as the gate then filled from the tectum, the change anywhere in the view. Since T3a the gate
 * fills only from the change in the fovea (FN), so the test now holds the new design's claim: the
 * shape at the edge and the camera's unsteadiness keep the gate shut (mean at most 0.05). The band
 * itself (at most 1%) is unchanged. Measured before the change: gate 0.003, moved 0.004%.
 */
import { beforeAll, describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { CAMERA_LEVELS, type CameraNoise } from '../helpers/camera';
import { PEOPLE, room, type Scene } from '../helpers/faces';
import { atDesk, inner, show, showLong } from '../helpers/foveaView';

const SEED = 7;
const FIG = ['FX', 'FD', 'FI', 'FK'] as const;
type Rates = Record<(typeof FIG)[number], number>;

/** Spikes per cell per second of the figure cells over `n` tenths of a second of `scene`, after a second of the room. */
function rates(scene: (i: number) => Scene, n: number, camera?: CameraNoise): Rates {
  const b = new NeuralBrain(SEED, null);
  const net = inner(b).net;
  const opt = camera ? { camera } : {};
  show(b, () => room(), 10, 0, opt);
  const r = show(b, scene, n, 500, opt);
  const out = {} as Rates;
  for (const k of FIG) out[k] = (r.spikes[k] as number) / net.range(k).n / (n / 10);
  return out;
}

/** Every 30 s, for 3 s, a dark shape crosses the left edge of the view (x 0.02 .. 0.23), outside the fovea (0.25 .. 0.75). */
export const passing = (i: number): Scene => {
  const base = room();
  const t = i % 300;
  if (t >= 30) return base;
  const x = 0.02 + 0.15 * (t / 30);
  return (px, py) => (px > x && px < x + 0.06 && py > 0.3 && py < 0.95 ? [0.15, 0.13, 0.12] : base(px, py));
};

const show2 = (r: Rates): string => FIG.map((k) => `${k} ${r[k].toFixed(2)}`).join(', ');

describe('the figure cells and a camera', () => {
  let desk: Rates;
  beforeAll(() => {
    desk = rates(atDesk(PEOPLE.a), 400);
    console.log(`A at the desk, no camera: ${show2(desk)} Hz`);
  }, 120_000);

  for (const level of ['bright', 'dim', 'poor'] as const) {
    it(`band 1, ${level} camera: the empty room makes the figure cells fire at most 10% of what A at the desk does`, () => {
      const still = rates(() => room(), 300, CAMERA_LEVELS[level]);
      console.log(`empty room, ${level} camera: ${show2(still)} Hz`);
      for (const k of FIG) expect(still[k], k).toBeLessThanOrEqual(0.1 * desk[k]);
    }, 120_000);

    it(`band 2, ${level} camera: A at the desk, every figure cell at least 80% of without the camera`, () => {
      const seen = rates(atDesk(PEOPLE.a), 400, CAMERA_LEVELS[level]);
      console.log(`A at the desk, ${level} camera: ${show2(seen)} Hz`);
      for (const k of FIG) expect(seen[k], k).toBeGreaterThanOrEqual(0.8 * desk[k]);
    }, 120_000);
  }

  it('band 3: half an hour of the empty room through the poor camera, something passing at the edge: the learning gate stays shut and the recognition synapses move at most 1%', async () => {
    const b = new NeuralBrain(SEED, null);
    const net = inner(b).net;
    const r = await showLong(b, passing, 18_000, 0, { camera: CAMERA_LEVELS.poor });
    const w = net.weights('LF>RM');
    const w0 = net.wiredWeights('LF>RM');
    let moved = 0;
    let wired = 0;
    for (let s = 0; s < w.length; s++) {
      moved += Math.abs((w[s] as number) - (w0[s] as number));
      wired += w0[s] as number;
    }
    const gate = r.change.reduce((s, x) => s + x, 0) / r.change.length;
    console.log(`half an hour, poor camera: recognition synapses moved ${((100 * moved) / wired).toFixed(3)}%, mean learning gate ${gate.toFixed(3)}, large field ${((r.spikes.LF as number) / net.range('LF').n / 1800).toFixed(2)} Hz`);
    // The shape at the edge and the camera do not open the gate, which fills from the fovea only
    // (T3a; changed after the result, TEST-SONUCLARI §116).
    expect(gate).toBeLessThanOrEqual(0.05);
    expect(moved / wired).toBeLessThanOrEqual(0.01);
  }, 1_800_000);
});
