/**
 * The gait circuit (neuro/gait.ts, 24 Dec 2026): whether the bird goes on foot, by a hop or on the
 * wing is what its cells fire, not a draw of the route planner. What the body offers is tested in
 * world.test.ts.
 */
import { describe, expect, it } from 'vitest';
import { GAITS, GaitCircuit } from '../../src/core/neuro/gait';
import type { Gait, GaitInput } from '../../src/core/neuro/gait';
import { GAIT_PARAMS } from '../../src/core/neuro/gaitParams';
import { allParams } from '../../src/core/params';
import { Rng } from '../../src/core/rng';

const ALL = { step: true, hop: true, wing: true };
const NO_HOP = { step: true, hop: false, wing: true };
const NO_STEP = { step: false, hop: true, wing: true };

/** How often each way comes out of `n` races, as shares; `none`: the bird did not set out. */
function shares(circuit: GaitCircuit, rng: Rng, input: GaitInput, n = 300): Record<Gait | 'none', number> {
  const out = { step: 0, hop: 0, wing: 0, none: 0 };
  for (let i = 0; i < n; i++) out[circuit.choose(input, rng) ?? 'none'] += 1 / n;
  return out;
}

const at = (can: GaitInput['can'], afootLen: number, command = 0.4, arousal = 0): GaitInput => ({ can, afootLen, command, arousal });

describe('the gait circuit', () => {
  it('the dice of the route planner are gone from the registry, and every constant of the cells is an assumption', () => {
    const keys = new Set(allParams().map((d) => d.key));
    for (const gone of ['route.climbProb', 'route.descendClimbProb', 'route.groundFlyM', 'route.groundFlyProb', 'route.groundHopProb']) expect(keys.has(gone), gone).toBe(false);
    expect(GAIT_PARAMS.length).toBeGreaterThan(20);
    for (const p of GAIT_PARAMS) {
      expect(keys.has(p.key), p.key).toBe(true);
      expect(p.status, p.key).toBe('V');
    }
  });

  it('a goal at the feet is walked to, whatever the command: its place code overlaps that of where the body is', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(1);
    for (const command of [0, 0.2, 0.4, 0.6, 1]) {
      for (const len of [0.03, 0.06, 0.1]) {
        const s = shares(circuit, rng, at(ALL, len, command));
        expect(s.step, `command ${command}, ${len} lengths`).toBeGreaterThan(command < 1 ? 0.9 : 0.8);
        expect(s.wing).toBe(0);
      }
    }
    // The goal's place cells stay silent there, and fire for a goal across the room.
    circuit.choose(at(ALL, 0.03), rng);
    expect(circuit.readout().place).toEqual([0, 0]);
    circuit.choose(at(NO_HOP, 12), rng);
    const far = circuit.readout().place;
    expect(far[0]).toBeGreaterThan(10);
    expect(far[1]).toBeGreaterThan(10);
  });

  it('the drive recruits the step cells first, then the hop cells, then the wing cells', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(2);
    // Within what the legs can take, the further the goal the more often it is hopped to.
    const near = shares(circuit, rng, at(ALL, 0.2));
    const mid = shares(circuit, rng, at(ALL, 0.45));
    const reach = shares(circuit, rng, at(ALL, 0.7));
    expect(near.hop).toBeLessThan(0.1);
    expect(mid.hop).toBeGreaterThan(near.hop);
    expect(reach.hop).toBeGreaterThan(0.25);
    expect(reach.hop).toBeGreaterThan(mid.hop - 0.08);
    for (const s of [near, mid, reach]) expect(s.wing).toBeLessThan(0.02);
    // Beyond it: a few steps away is walked, across the room flown, in between now this, now that.
    const steps = shares(circuit, rng, at(NO_HOP, 2));
    const room = shares(circuit, rng, at(NO_HOP, 8));
    const across = shares(circuit, rng, at(NO_HOP, 12));
    expect(steps.step).toBeGreaterThan(0.9);
    expect(room.wing).toBeGreaterThan(steps.wing + 0.2);
    expect(across.wing).toBeGreaterThan(room.wing + 0.2);
    expect(across.wing).toBeGreaterThan(0.9);
  });

  it('the same goal is not always gone to the same way', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(3);
    // At the end of what the legs take: walked and hopped, each a good share of the times.
    const reach = shares(circuit, rng, at(ALL, 0.7));
    expect(reach.step).toBeGreaterThan(0.15);
    expect(reach.hop).toBeGreaterThan(0.15);
    // Some way across the room: walked and flown.
    const room = shares(circuit, rng, at(NO_HOP, 8));
    expect(room.step).toBeGreaterThan(0.15);
    expect(room.wing).toBeGreaterThan(0.15);
  });

  it('an aroused bird hops what it would have walked and flies what it would have hopped', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(4);
    expect(shares(circuit, rng, at(ALL, 0.3, 0.4, 0)).hop).toBeLessThan(0.2);
    expect(shares(circuit, rng, at(ALL, 0.3, 0.4, 0.6)).hop).toBeGreaterThan(0.7);
    expect(shares(circuit, rng, at(NO_HOP, 3, 0.4, 0)).wing).toBeLessThan(0.2);
    expect(shares(circuit, rng, at(NO_HOP, 3, 0.4, 0.6)).wing).toBeGreaterThan(0.6);
    // No way on foot and a hop the legs can take: calm it mostly hops, aroused it flies.
    const calm = shares(circuit, rng, at(NO_STEP, Infinity, 0.2, 0));
    expect(calm.hop).toBeGreaterThan(calm.wing + 0.2);
    expect(shares(circuit, rng, at(NO_STEP, Infinity, 0.4, 0.6)).wing).toBeGreaterThan(0.8);
    // The more aroused, the less often on foot: no level at which it turns back (a little arousal
    // changes little).
    let before = 1;
    for (const arousal of [0, 0.1, 0.3, 0.6, 1]) {
      const step = shares(circuit, rng, at(ALL, 0.3, 0.4, arousal)).step;
      expect(step, `arousal ${arousal}`).toBeLessThan(before + 0.06);
      before = step;
    }
    expect(shares(circuit, rng, at(ALL, 0.3, 0.4, 0.1)).step).toBeGreaterThan(0.75);
    expect(before).toBeLessThan(0.05);
  });

  it('a stronger command of the decision circuit pushes the same way further up the order', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(5);
    const weak = shares(circuit, rng, at(ALL, 0.55, 0.1), 500);
    const strong = shares(circuit, rng, at(ALL, 0.55, 1), 500);
    expect(strong.hop).toBeGreaterThan(weak.hop);
  });

  it('a way the body cannot go is never taken, and where no way on foot leads a way still comes out', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(6);
    const draw = new Rng(7);
    for (let i = 0; i < 600; i++) {
      const can = { step: draw.next() < 0.6, hop: draw.next() < 0.6, wing: true };
      const afootLen = can.step ? draw.uniform(0, 14) : Infinity;
      const way = circuit.choose({ can, afootLen, command: draw.next(), arousal: draw.next() < 0.8 ? 0 : draw.next() }, rng);
      if (way !== null) expect(can[way], `${JSON.stringify(can)} -> ${way}`).toBe(true);
    }
    // No way on foot, no command to speak of, no arousal: it hops or flies all the same (where the
    // hop and the wing cells are driven alike they get there together more often: then it stays).
    for (const command of [0, 0.2, 1]) {
      const s = shares(circuit, rng, at(NO_STEP, Infinity, command));
      expect(s.step).toBe(0);
      expect(s.hop + s.wing, `command ${command}`).toBeGreaterThan(0.7);
    }
  });

  it('pools that get there at the same instant hold each other: now and then the bird does not set out, but seldom', () => {
    const circuit = new GaitCircuit(51);
    const rng = new Rng(8);
    let none = 0;
    let n = 0;
    for (const len of [0.05, 0.2, 0.45, 0.7]) for (const command of [0.2, 0.4, 0.6]) {
      none += shares(circuit, rng, at(ALL, len, command), 200).none * 200;
      n += 200;
    }
    for (const len of [1.5, 3, 6, 12]) for (const command of [0.2, 0.4, 0.6]) {
      none += shares(circuit, rng, at(NO_HOP, len, command), 200).none * 200;
      n += 200;
    }
    expect(none / n).toBeLessThan(0.05);
  });

  it('the same seed and the same stream give the same ways; nothing carries over between two races', () => {
    const inputs: GaitInput[] = [];
    const draw = new Rng(9);
    for (let i = 0; i < 120; i++) inputs.push(at(i % 3 === 0 ? NO_HOP : ALL, i % 3 === 0 ? draw.uniform(0.5, 12) : draw.uniform(0, 0.72), draw.next(), i % 10 === 0 ? 0.3 : 0));
    const run = (seed: number, stream: number, list: GaitInput[]): (Gait | null)[] => {
      const circuit = new GaitCircuit(seed);
      const rng = new Rng(stream);
      return list.map((x) => circuit.choose(x, rng));
    };
    const a = run(51, 11, inputs);
    expect(run(51, 11, inputs)).toEqual(a);
    expect(run(51, 12, inputs)).not.toEqual(a);
    for (const way of a) if (way !== null) expect(GAITS).toContain(way);
    // A race is the same whatever was raced before it (with the stream in the same state).
    const circuit = new GaitCircuit(51);
    const probe = at(ALL, 0.6, 0.5);
    const alone = circuit.choose(probe, new Rng(21));
    const fired = circuit.readout();
    for (const x of inputs.slice(0, 30)) circuit.choose(x, new Rng(5));
    expect(circuit.choose(probe, new Rng(21))).toBe(alone);
    expect(circuit.readout()).toEqual(fired);
  });
});
