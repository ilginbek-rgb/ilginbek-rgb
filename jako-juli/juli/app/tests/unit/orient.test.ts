/**
 * Which way a bird that stops to listen turns its head when nothing tells it the side.
 *
 * The sound comes from one microphone, which gives no direction, and without a camera the gaze
 * cells of the neural brain (GZL/GZR) have nothing to say either. The side is then where the
 * head's own cells turn it: one look of the gaze circuit (src/core/neuro/gaze.ts), whose
 * winning posture faces one side of the screen. Before 10 Dec 2026 a coin decided it
 * (`this.rng.next() < 0.5` in Brain.orient).
 *
 * The bird hears knocks as neuro.test.ts plays them (0.3 s of the knock, then 2.7 s of quiet),
 * through its own ear (the `hear` command), with the camera closed. Measured values are printed
 * at the end of the run (MEASURED).
 *
 * Protocol (spec amendment A13, 11 Dec 2026): a knock heard again and again soon stops making a
 * bird look up (the orient gate needs arousal that habituates), so knocking on for up to 600 s
 * per bird gave only 5 alert phases in all for 6 birds, whatever the side. Now the ear is closed
 * for 600 s of rest (the rest is what lets the knock arouse again), then it hears three knocks
 * 3 s apart; 8 such cycles per bird, 12 birds (the protocol of out/scratch/grey/orientSide.ts).
 * The band is unchanged. The rest is lived in fine steps: coarse steps there change what is
 * measured (merge stage, seeds 51-62: 62 alert phases with a coarse rest, 52 with a fine one;
 * seeds 63-74: 29 and 34; out/scratch/merge/out/orient_*.txt), and the fine rest costs ~25 s.
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { IDLE_ALERT } from '../../src/core/behaviour/quiet';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { BANDS } from '../../src/core/neuro/cochlea';
import { Simulation } from '../../src/core/sim/simulation';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const ROOT = join(__dirname, '..', '..');
const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const quiet = (): number[] => Array.from({ length: BANDS }, () => -90);
const sound = (from: number, to: number, db: number): number[] => quiet().map((q, b) => (b >= from && b <= to ? db : q));
/** The knock of neuro.test.ts. */
const KNOCK = sound(10, 15, -35);
/** The birds, the rest-and-knock cycles per bird, the rest with the ear closed (s), and the alert phases wanted in all (the band). */
const SEEDS = [51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62];
const CYCLES = 8;
const REST_S = 600;
const PHASES = 60;

/** The body of a method of the Brain (private or public), as written in brain.ts. */
function method(name: string): string {
  const src = readFileSync(join(ROOT, 'src/core/behaviour/brain.ts'), 'utf8');
  const found = new RegExp(`^  (?:private |protected |public )?${name}\\(`, 'm').exec(src);
  if (!found) throw new Error(`no method ${name} in brain.ts`);
  const end = src.indexOf('\n  }\n', found.index);
  return src.slice(found.index, end);
}

/** Hands the bird `dtS` seconds of sound and lets that time pass (as neuro.test.ts does). */
function hear(sim: Simulation, bands: number[], dtS: number): void {
  expect(sim.command({ type: 'hear', frames: [{ dtS, bands }] }).ok).toBe(true);
  sim.advanceSim(dtS);
}

describe('orient: without a camera side, the head`s own cells choose the side', () => {
  it('orient draws nothing from the behaviour stream: the side comes from a look of the gaze circuit', () => {
    const orient = method('orient');
    expect(orient).toContain('this.lookSide()');
    expect(orient).not.toMatch(/\bthis\.rng\b/);
    expect(method('lookSide')).not.toMatch(/\bthis\.rng\b/);
    // Where the head looks comes from the gaze circuit too, with no dice of the behaviour stream;
    // where a startled bird flees comes from the field the escape race chose (the spot inside it is
    // the one hand-written dice the spec keeps, as in choosePlace).
    const gazeAt = method('gazeAt');
    expect(gazeAt).toContain('this.gaze.choose(');
    expect(gazeAt).not.toMatch(/\bthis\.rng\b/);
    expect(method('escapeTarget')).toContain('this.place.goal');
  });

  it('a hearing bird without a camera looks up to either side of the screen, each in at least 15% of the times', () => {
    const t0 = performance.now();
    const sides: number[] = [];
    let ahead = 0;
    const perSeed: string[] = [];
    for (const seed of SEEDS) {
      const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
      sim.advanceSim(9 * 3600, { coarse: true });
      const st = (sim as unknown as { brain: { st: BehaviourState } }).brain.st;
      const world = (sim as unknown as { world: { state: { bird: { facing: 1 | -1 } } } }).world;
      const seen: string[] = [];
      for (let n = 0; n < CYCLES; n++) {
        // The ear closed for a while: the arousal the knock habituated recovers.
        expect(sim.command({ type: 'setSenses', microphone: false }).ok).toBe(true);
        sim.advanceSim(REST_S);
        expect(sim.command({ type: 'setSenses', microphone: true }).ok).toBe(true);
        expect(sim.snapshot().senses.camera).toBe(false);
        let last = st.cur;
        // Three knocks, 3 s apart.
        for (let k = 0; k < 30; k++) {
          hear(sim, k % 10 === 0 ? KNOCK : quiet(), 0.3);
          // An orienting response starts a new perchIdle with the alert flag.
          if (st.cur !== last && st.cur.id === 'perchIdle' && st.cur.flag === IDLE_ALERT) {
            sides.push(st.alertSide);
            if (st.alertSide === world.state.bird.facing) ahead += 1;
            seen.push(`${st.alertSide > 0 ? 'R' : 'L'}${world.state.bird.facing > 0 ? '>' : '<'}`);
          }
          last = st.cur;
        }
      }
      perSeed.push(`seed ${seed}: ${seen.length} ${seen.join(' ')}`);
    }
    const right = sides.filter((s) => s === 1).length;
    const left = sides.length - right;
    measured.push(
      `alert phases without a camera (${SEEDS.length} birds x ${CYCLES} cycles of ${REST_S} s rest + 3 knocks; side of the screen R/L, facing >/<): ${sides.length} in all, right ${right} (${((100 * right) / Math.max(1, sides.length)).toFixed(1)}%), left ${left}; side = the side the bird faces (far eye raised) ${ahead} (${((100 * ahead) / Math.max(1, sides.length)).toFixed(1)}%); ran ${((performance.now() - t0) / 1000).toFixed(1)} s; ${perSeed.join('; ')}`,
    );
    expect(sides.length).toBeGreaterThanOrEqual(PHASES);
    expect(right).toBeGreaterThanOrEqual(0.15 * sides.length);
    expect(left).toBeGreaterThanOrEqual(0.15 * sides.length);
  }, 300_000);
});
