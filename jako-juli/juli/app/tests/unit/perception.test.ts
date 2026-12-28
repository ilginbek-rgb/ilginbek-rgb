/**
 * The panel's "İzle" tab shows what reaches the senses and how their first cells answer
 * (neuro/circuit.ts `perception`, Simulation.perception, added by the shell to Snapshot.perception). It must show the right band and the
 * right square, and reading it must change nothing in the bird.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import { BANDS } from '../../src/core/neuro/cochlea';
import { EYE_CELLS } from '../../src/core/neuro/retina';
import { panelTabFromArgv } from '../../src/main/logic/validate';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

function newSim(seed: number): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'x' });
  sim.advanceSim(10 * 3600, { coarse: true });
  sim.command({ type: 'setSenses', camera: true, microphone: true });
  return sim;
}

/** One 50 ms frame of sound (a tone in `band` when given) and of sight (square `sq` flickering when given). */
function feed(sim: Simulation, i: number, band: number | null, sq: number | null): void {
  const bands = Array.from({ length: BANDS }, (_v, b) => (b === band ? -20 : -110));
  sim.command({ type: 'hear', frames: [{ dtS: 0.05, bands }] });
  const cells = Array.from({ length: EYE_CELLS }, (_v, c) => (c === sq ? (i % 2 === 0 ? 0.9 : 0.15) : 0.5));
  sim.command({ type: 'see', frames: [{ dtS: 0.05, cells }] });
  sim.advanceSim(0.05);
}

const argmax = (a: readonly number[]): number => a.reduce((m, v, i) => (v > (a[m] as number) ? i : m), 0);

describe('what the senses get, as the panel shows it', () => {
  it('a tone in one band: that band is the loud one at the ear and the auditory nerve fires most there', () => {
    const sim = newSim(51);
    for (let i = 0; i < 20; i++) feed(sim, i, 9, null);
    const p = sim.perception();
    expect(p).toBeDefined();
    if (!p) return;
    expect(p.bandHz.length).toBe(BANDS);
    expect(p.bandsDb[9]).toBe(-20);
    expect(argmax(p.an)).toBe(9);
    expect(p.an[9]).toBeGreaterThan(0);
    // Field L is tonotopic too: its most active band lies at the tone or next to it.
    expect(Math.abs(argmax(p.l) - 9)).toBeLessThanOrEqual(1);
  });

  it('a flickering square: the light shows it, the retina fires most there, both ways, and the tectum near it', () => {
    const sim = newSim(51);
    const sq = 4 * 12 + 7;
    for (let i = 0; i < 20; i++) feed(sim, i, null, sq);
    const p = sim.perception();
    if (!p) throw new Error('no perception');
    expect(p.eyeCols * p.eyeRows).toBe(EYE_CELLS);
    expect(p.light?.[sq]).toBeCloseTo(0.15, 5);
    expect(argmax(p.brighter)).toBe(sq);
    expect(argmax(p.darker)).toBe(sq);
    expect(p.brighter[sq]).toBeGreaterThan(0);
    const t = argmax(p.tectum);
    expect(Math.abs((t % 12) - (sq % 12)) + Math.abs(Math.floor(t / 12) - Math.floor(sq / 12))).toBeLessThanOrEqual(1);
  });

  it('reading it changes nothing: a bird watched every step lives exactly as one never watched', () => {
    const watched = newSim(7);
    const alone = newSim(7);
    for (let i = 0; i < 60; i++) {
      feed(watched, i, i % 7, (i * 5) % EYE_CELLS);
      feed(alone, i, i % 7, (i * 5) % EYE_CELLS);
      watched.perception();
      watched.snapshot();
    }
    expect(JSON.stringify(watched.getState())).toBe(JSON.stringify(alone.getState()));
  });

  it('started again with --panel=izle the panel opens on that tab; unknown tabs open the panel as it was', () => {
    expect(panelTabFromArgv(['Papagan.exe', '--panel=izle'])).toBe('izle');
    expect(panelTabFromArgv(['Papagan.exe', '--panel=yok'])).toBeNull();
    expect(panelTabFromArgv(['Papagan.exe'])).toBeNull();
  });
});
