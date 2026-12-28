/**
 * The beak touch of a curious bird goes to what is really in front of it, the other bird's body
 * included, and walking up to another bird its feathers meet first: the steps slow, there is no
 * hard stop at full speed.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

const L = 205;

function newSim(): Simulation {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'x' });
  sim.command({ type: 'setBirdSize', lengthDip: L });
  return sim;
}

/** The world of the simulation (white-box: the tests read the physics directly). */
function worldOf(sim: Simulation): any {
  return (sim as any).world;
}

describe('touching another bird', () => {
  it('the nearest thing in front of the head is the other bird when it stands there', () => {
    const sim = newSim();
    const w = worldOf(sim);
    const b = w.state.bird;
    // Without anyone near, the beak finds its own branch (or nothing).
    const alone = w.touchPoint();
    if (alone) expect(alone.bird).toBe(false);
    // Another bird's head within the reach of the beak from the side, at head height, in front.
    const near = (ahead: number): void => {
      const x0 = b.x + b.facing * ahead * L;
      w.setOutside([{ id: 'other:head', x: b.facing > 0 ? x0 : x0 - 0.2 * L, y: b.y - 0.7 * L, width: 0.2 * L, height: 0.25 * L, part: true }], []);
    };
    near(0.3);
    const at = w.touchPoint();
    expect(at).not.toBeNull();
    expect(at.bird).toBe(true);
    const ahead = (at.x - b.x) * b.facing;
    expect(ahead).toBeGreaterThan(0);
    expect(ahead).toBeLessThanOrEqual(P('world.beakSideReachLen') * L + 1e-6);
    const up = (b.y - at.y) / L;
    expect(up).toBeGreaterThanOrEqual(P('world.beakSideUpMinLen') - 1e-9);
    expect(up).toBeLessThanOrEqual(P('world.beakSideUpMaxLen') + 1e-9);
    // A head beyond what the neck can reach from the side is not a thing to touch.
    near(0.5);
    const far = w.touchPoint();
    if (far) expect(far.bird).toBe(false);
  });

  it('the feathers press more the nearer the other body is, and not at all far away', () => {
    const sim = newSim();
    const w = worldOf(sim);
    const b = w.state.bird;
    const edge = b.x + b.facing * P('world.bodyFrontLen') * L;
    const put = (gap: number): void =>
      w.setOutside([{ id: 'o', x: b.facing > 0 ? edge + gap : edge - gap - 0.3 * L, y: b.y - 0.6 * L, width: 0.3 * L, height: 0.6 * L }], []);
    const coat = P('world.featherCoatLen') * L;
    put(3 * coat);
    expect(w.featherPress(b.x, b.y, b.mode, b.facing)).toBe(0);
    put(0.9 * coat);
    const light = w.featherPress(b.x, b.y, b.mode, b.facing);
    put(0.1 * coat);
    const hard = w.featherPress(b.x, b.y, b.mode, b.facing);
    expect(light).toBeGreaterThan(0);
    expect(hard).toBeGreaterThan(light);
    // Walking away from it, nothing presses.
    expect(w.featherPress(b.x, b.y, b.mode, -b.facing)).toBe(0);
  });

  it('the body is breast and head in front and tail behind: face to face two birds come close enough for the beak', () => {
    const sim = newSim();
    const w = worldOf(sim);
    const b = w.state.bird;
    const f = b.facing;
    // Another bird facing this one, its head (as its program publishes it) 0.23 of a length
    // in front of its feet, the way the drawn bird holds it.
    const otherFeet = b.x + f * (P('world.bodyFrontLen') + 0.24) * L;
    const headNear = otherFeet - f * 0.23 * L;
    const head = { id: 'o:head', x: f > 0 ? headNear : headNear - 0.24 * L, y: b.y - 0.62 * L, width: 0.24 * L, height: 0.2 * L, part: true };
    const body = { id: 'o:body', x: otherFeet - 0.19 * L, y: b.y - 0.45 * L, width: 0.38 * L, height: 0.4 * L, part: true };
    w.setOutside([head, body], []);
    // It stands there with its breast to the other bird, not inside it...
    expect(w.bodyBlocked(b.x, b.y, b.mode, b.surfaceId)).toBe(false);
    // ...and its beak reaches the other bird's head from the side.
    const at = w.touchPoint();
    expect(at).not.toBeNull();
    expect(at.bird).toBe(true);
    // Turning round here would sweep its tail through the other bird: it does not turn.
    expect(w.canTurn(-f)).toBe(false);
    // With the other bird gone it turns.
    w.setOutside([], []);
    expect(w.canTurn(-f)).toBe(true);
  });

  it('another bird nearer than its tail is long: the bird does not turn round into it', () => {
    const sim = newSim();
    const w = worldOf(sim);
    const b = w.state.bird;
    const f = b.facing;
    // Another bird just in front of it, closer than the tail reaches behind.
    const near = b.x + f * (P('world.bodyFrontLen') + 0.02) * L;
    w.setOutside([{ id: 'o', x: f > 0 ? near : near - 0.3 * L, y: b.y - 0.6 * L, width: 0.3 * L, height: 0.6 * L }], []);
    expect(w.bodyBlocked(b.x, b.y, b.mode, b.surfaceId)).toBe(false);
    expect(w.canTurn(-f)).toBe(false);
  });
});
