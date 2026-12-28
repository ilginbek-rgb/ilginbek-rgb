/**
 * Sleep timing at the extremes of the allowed light schedules (8 h and 14 h nights): the bird
 * falls asleep within ~45 min after lights-off and wakes within ~45 min of lights-on, with the
 * real behaviour system (coarse steps, 4 days, first day dropped).
 */
import { describe, expect, it } from 'vitest';
import { LABEL } from '../../src/core/behaviour/types';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

function hourGap(a: number, b: number): number {
  const d = Math.abs(a - b) % 24;
  return Math.min(d, 24 - d);
}

function onsetsAndWakes(on: number, off: number): { onsets: number[]; wakes: number[] } {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  expect(sim.command({ type: 'setLights', onHour: on, offHour: off }).ok).toBe(true);
  const onsets: number[] = [];
  const wakes: number[] = [];
  let prev = false;
  for (let t = 0; t < 4 * 86_400; t += 60) {
    if (t % 86_400 === 0) {
      sim.command({ type: 'addFood', foodId: 'pellet', grams: 30 });
      sim.command({ type: 'refillWater' });
      sim.command({ type: 'cleanAll' });
    }
    sim.advanceSim(60, { coarse: true });
    const s = sim.snapshot();
    const asleep = s.behaviour.labelTr === LABEL.sleep;
    if (t >= 86_400) {
      if (asleep && !prev) onsets.push(s.signals.hourOfDay);
      if (!asleep && prev) wakes.push(s.signals.hourOfDay);
    }
    prev = asleep;
  }
  return { onsets, wakes };
}

describe.each([
  [6, 22, '8 h night'],
  [9, 19, '14 h night'],
])('lights %i-%i (%s)', (on, off) => {
  const { onsets, wakes } = onsetsAndWakes(on, off);

  it('sleeps once per night, onset within 45 min after lights-off, wake within 45 min of lights-on', () => {
    console.log(`ışık ${on}-${off}: uykuya dalma ${onsets.map((h) => h.toFixed(2)).join(' ')} | uyanma ${wakes.map((h) => h.toFixed(2)).join(' ')}`);
    expect(onsets.length).toBeGreaterThanOrEqual(2);
    expect(wakes.length).toBeGreaterThanOrEqual(2);
    for (const h of onsets) {
      const after = (((h - off) % 24) + 24) % 24;
      expect(after, `onset ${h.toFixed(2)}`).toBeLessThanOrEqual(0.75);
    }
    for (const h of wakes) expect(hourGap(h, on), `wake ${h.toFixed(2)}`).toBeLessThanOrEqual(0.75);
  });
});
