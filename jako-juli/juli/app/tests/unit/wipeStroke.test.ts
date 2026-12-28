import { describe, expect, it } from 'vitest';
import { MotorCircuit } from '../../src/core/neuro/motor';

/**
 * The rubbing of the beak turns the head from one side to the other (24 Dec 2026).
 *
 * Before, the two half-centres of the wipe took turns every 26 to 95 ms (both active two thirds of the time): faster than
 * the neck could follow. The muscles pulled 26 to 37° each way, and the head turned 4 to 9° in a stroke (median of five
 * birds, motor alone; 5° in the living bird). The spindles of the rubbing muscles now hold the other side back until the
 * head has come round. The band (a stroke's median turn at least 10°, a wipe shorter than 10 s) was set by the main session
 * before the change; the stroke is read as in the measurement, turning points of the head with 2° of hysteresis.
 */
const world = { target: true, water: false, food: true, wood: true };

function strokes(yawDeg: number[], hyst: number): number[] {
  const out: number[] = [];
  let dir = 1;
  let ext = yawDeg[0] ?? 0;
  let last = ext;
  for (const v of yawDeg) {
    if (dir >= 0 && v > ext) ext = v;
    else if (dir <= 0 && v < ext) ext = v;
    if (dir >= 0 && v < ext - hyst) {
      out.push(Math.abs(ext - last));
      last = ext;
      dir = -1;
      ext = v;
    } else if (dir <= 0 && v > ext + hyst) {
      out.push(Math.abs(ext - last));
      last = ext;
      dir = 1;
      ext = v;
    }
  }
  // The first is the turn out from the middle, not a stroke from one side to the other.
  return out.slice(1);
}

function wipe(seed: number): { ms: number; yaw: number[] } {
  const m = new MotorCircuit(seed, null);
  m.start('eat');
  let n = 0;
  for (let t = 0; n < 6 && t < 600_000; t += 50) {
    m.run(0.05, world);
    m.phase();
    if (m.takeGrasp()) m.setMorsel(4);
    if (m.takeSwallow() > 0) n += 1;
  }
  m.command(false);
  const yaw: number[] = [];
  let ms = 0;
  let wiping = false;
  for (; ms < 20_000; ms++) {
    m.run(0.001, world);
    const p = m.phase();
    if (p === 'wipe') wiping = true;
    if (wiping) yaw.push((m.out().headYaw * 180) / Math.PI);
    if (p === 'pause') break;
  }
  return { ms, yaw };
}

describe('wiping the beak: the head goes from side to side', () => {
  it('each stroke turns the head at least 10° (median of five birds), and a wipe ends within 10 s', () => {
    const all: number[] = [];
    const lines: string[] = [];
    for (const seed of [1, 7, 42, 3, 11]) {
      const w = wipe(seed);
      const s = strokes(w.yaw, 2);
      all.push(...s);
      lines.push(`seed ${seed}: ${(w.ms / 1000).toFixed(2)} s, strokes ${s.map((x) => x.toFixed(0)).join(' ')}°`);
      expect(w.ms).toBeLessThan(10_000);
      expect(s.length).toBeGreaterThanOrEqual(2);
    }
    all.sort((a, b) => a - b);
    const med = all[Math.floor(all.length / 2)] as number;
    console.log(`${lines.join('; ')}; median ${med.toFixed(1)}°`);
    expect(med).toBeGreaterThanOrEqual(10);
  });
});
