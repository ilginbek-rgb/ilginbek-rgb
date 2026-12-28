// The head when drinking or eating starts again (24 Dec 2026; vision note §18.44a). A phase of the motor
// circuit that came in at the very end of a tick was drawn, for that tick, from the output the last action
// had left in the sleeping circuit (the head up 30° and down again within 130 ms, seed 11); the circuit then
// started its pitch at 0 whatever the head was doing. Now the head stays where it is until the circuit runs,
// and the circuit starts the pitch from there, through the neck's mass.
import { describe, expect, it } from 'vitest';
import { drink, eat } from '../../src/core/behaviour/feeding';
import { MotorCircuit } from '../../src/core/neuro/motor';
import type { MotorWorld } from '../../src/core/neuro/motor';
import { neutralPose } from '../../src/core/world/pose';

const AT_CUP: MotorWorld = { target: true, water: true };

/** A circuit that drank until its head was raised, then was stopped there (it sleeps with that output). */
function stoppedRaised(seed: number): MotorCircuit {
  const m = new MotorCircuit(seed, null);
  m.start();
  for (let t = 0; t < 20 && m.out().headPitch <= 0.3; ) {
    t += m.run(0.001, AT_CUP);
    m.takeSwallow();
  }
  m.stop();
  return m;
}

describe('the head when the motor circuit starts again', () => {
  it('a drinking or eating phase reads nothing from a circuit that is not running: the head and beak stay where they are', () => {
    const m = stoppedRaised(7);
    expect(m.isRunning()).toBe(false);
    expect(m.out().headPitch).toBeGreaterThan(0.3);
    const now = neutralPose();
    now.headPitch = 0.05;
    now.beakOpen = 0.1;
    now.headYaw = -0.2;
    for (const [def, phase] of [[drink, 'dip'], [drink, 'raise'], [eat, 'reach'], [eat, 'wipe']] as const) {
      const c = { st: { cur: { phase, t: 0, dur: 0, a: 0, b: 0, n: 0 } }, motor: m, world: { state: { pose: now } } } as unknown as Parameters<typeof drink.pose>[0];
      const p = neutralPose();
      def.pose(c, p);
      if (phase === 'wipe') expect(p.headYaw).toBe(-0.2);
      else expect(p.headPitch).toBe(0.05);
      expect(p.beakOpen).toBe(0.1);
    }
  });

  it('a circuit started with the head raised lowers it through the neck, no faster than in drinking', () => {
    // The fastest the pitch moves in a millisecond of uninterrupted drinking.
    const ref = new MotorCircuit(7, null);
    ref.start();
    let prev = ref.out().headPitch;
    let fastest = 0;
    for (let t = 0; t < 10; ) {
      t += ref.run(0.001, AT_CUP);
      ref.takeSwallow();
      const p = ref.out().headPitch;
      fastest = Math.max(fastest, Math.abs(p - prev));
      prev = p;
    }
    expect(fastest).toBeGreaterThan(0);
    for (const from of [0.6, -0.4]) {
      const m = new MotorCircuit(11, null);
      m.start();
      m.seedPitch(from);
      prev = m.out().headPitch;
      expect(prev).toBe(from);
      let biggest = 0;
      for (let t = 0; t < 2; ) {
        t += m.run(0.001, AT_CUP);
        m.takeSwallow();
        const p = m.out().headPitch;
        biggest = Math.max(biggest, Math.abs(p - prev));
        prev = p;
      }
      expect(biggest).toBeLessThanOrEqual(fastest);
    }
  });
});
