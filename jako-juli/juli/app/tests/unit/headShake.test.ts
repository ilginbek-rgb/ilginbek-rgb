/**
 * The head-shake generator of the neural brain (neuro/circuit.ts, HS; 11 December 2026).
 *
 * A small group of cells with a steady drive, current noise, connections among themselves and an
 * adaptation current: now and then the noise carries one over its threshold, it recruits the rest,
 * the group fires together (a shake) and then tires. The significance transmitter a startle raises
 * adds to their drive while it lasts. While the senses live the bird's head shakes come from here,
 * not from a draw (behaviour/brain.ts); they may pause a main phase that can yield the head, as the
 * defecation reflex does.
 *
 * The book behind it: two pet birds shook their heads and plucked feathers in distress when an object
 * was first hidden from them (Pepperberg 1999, ch. 10). Whether the whole bird does that is measured,
 * not asserted: in the whole bird a startled Juli keeps still for the next twenty seconds (see
 * docs/TEST-SONUCLARI.md).
 */
import { afterAll, describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { SimState } from '../../src/core/types';

const BANDS = 24;
const quiet = new Array<number>(BANDS).fill(-90);
const knock = new Array<number>(BANDS).fill(-12);
const body = { stress: 0.1, socialNeed: 0.3, asleep: false, vocalising: false };
const measured: string[] = [];
afterAll(() => {
  for (const m of measured) console.log(m);
});

/** Times (s) at which the generator fired as a group in `halfSeconds` steps of 0.5 s; a knock every `knockEvery` steps (0: none). */
function shakes(brain: NeuralBrain, halfSeconds: number, knockEvery: number): number[] {
  const at: number[] = [];
  for (let s = 0; s < halfSeconds; s++) if (brain.listen(knockEvery > 0 && s % knockEvery === 0 ? knock : quiet, 0.5, body).shake) at.push(s * 0.5);
  return at;
}

describe('the head-shake generator', () => {
  it('in silence it fires now and then by itself, and tires after each shake', () => {
    const rows: string[] = [];
    for (const seed of [3, 4]) {
      const at = shakes(new NeuralBrain(seed, null), 2400, 0);
      const gaps = at.slice(1).map((t, i) => t - (at[i] as number));
      rows.push(`seed ${seed}: ${at.length} in 20 min, shortest gap ${gaps.length > 0 ? Math.min(...gaps).toFixed(1) : '-'} s`);
      expect(at.length).toBeGreaterThan(0);
      if (gaps.length > 0) expect(Math.min(...gaps)).toBeGreaterThan(2);
    }
    measured.push(`head-shake generator in silence: ${rows.join('; ')}`);
  }, 400_000);

  it('the significance transmitter left by startles makes it fire more often', () => {
    const rows: string[] = [];
    for (const seed of [3, 4]) {
      const still = shakes(new NeuralBrain(seed, null), 2400, 0).length;
      const knocked = shakes(new NeuralBrain(seed, null), 2400, 20).length;
      rows.push(`seed ${seed}: silence ${still}, a knock every 10 s ${knocked}`);
      expect(knocked).toBeGreaterThan(still * 1.5);
    }
    measured.push(`head-shake generator, 20 min: ${rows.join('; ')}`);
  }, 400_000);

  it('a restored brain goes on where its generator was; a brain saved before it existed starts it rested', () => {
    const a = new NeuralBrain(3, null);
    shakes(a, 600, 0);
    const saved = a.exportState();
    expect(saved?.hs?.cells.length).toBe(6);
    const b = new NeuralBrain(3, saved);
    expect(b.exportState()?.hs).toEqual(saved?.hs);
    const old = { ...(saved as NonNullable<typeof saved>) };
    delete old.hs;
    const c = new NeuralBrain(3, old);
    const rested = c.exportState()?.hs;
    expect(rested?.burst).toBe(0);
    expect(rested?.cells[1]?.every((x) => x === 0)).toBe(true);
    expect(c.exportState()?.livedS).toBe(saved?.livedS);
  });

  it('saves of schema 10 (no generator state) open and live on', () => {
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(11);
    const step = MIGRATIONS.find((m) => m.from === 10);
    expect(step).toBeDefined();
    const before = { behaviour: { neuro: { livedS: 1, rng: [1], weights: {} } }, x: 1 };
    // Nothing of the neural brain changes shape; the time the brain last lived through the view is added as never.
    expect(step?.up(before)).toEqual({ ...before, behaviour: { ...before.behaviour, livedAtMs: 0 } });
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'x' });
    sim.command({ type: 'setSenses', microphone: true, camera: false });
    for (let s = 0; s < 20; s++) {
      sim.command({ type: 'hear', frames: [{ dtS: 0.5, bands: quiet }] });
      sim.advanceSim(0.5);
    }
    const v11 = sim.getState() as unknown as { behaviour: { neuro: Record<string, unknown> | null } };
    expect(v11.behaviour.neuro?.hs).toBeDefined();
    const v10 = JSON.parse(JSON.stringify(v11)) as typeof v11;
    delete v10.behaviour.neuro?.hs;
    const env = JSON.parse(serializeEnvelope(makeEnvelope(v10 as unknown as SimState, CLI_EPOCH_MS))) as { schemaVersion: number };
    env.schemaVersion = 10;
    const parsed = parseEnvelope(JSON.stringify(env));
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.migratedFrom).toBe(10);
    const back = Simulation.restore(parsed.envelope.state, { rooms: CLI_ROOMS, tzOffsetMin: 0 });
    back.command({ type: 'setSenses', microphone: true, camera: false });
    for (let s = 0; s < 20; s++) {
      back.command({ type: 'hear', frames: [{ dtS: 0.5, bands: quiet }] });
      back.advanceSim(0.5);
    }
    expect((back.getState() as unknown as { behaviour: { neuro: { hs?: unknown } } }).behaviour.neuro.hs).toBeDefined();
  }, 400_000);

  it('in the whole bird with the ear open, the head shakes in silence come from the generator', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'x' });
    sim.advanceSim(9 * 3600, { coarse: true });
    sim.command({ type: 'setSenses', microphone: true, camera: false });
    const bs = (sim as unknown as { bstate: { micro: { id: string }[] } }).bstate;
    let n = 0;
    let prev = '';
    for (let s = 0; s < 1200; s++) {
      sim.command({ type: 'hear', frames: [{ dtS: 0.5, bands: quiet }] });
      sim.advanceSim(0.5);
      const id = bs.micro[0]?.id ?? '';
      if (id === 'headShake' && prev !== 'headShake') n++;
      prev = id;
    }
    measured.push(`whole bird, seed 51, 10 min of silence with the ear open: ${n} head shakes`);
    expect(n).toBeGreaterThan(1);
  }, 400_000);
});
