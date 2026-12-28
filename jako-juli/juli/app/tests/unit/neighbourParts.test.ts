/**
 * A neighbour that publishes the parts of its body (`bodyParts`): its parts are solid, the empty
 * corners of its whole outline are not; what this bird sees of it (where it is, how near) is the
 * whole outline, exactly as when no parts are given.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody } from '../../src/core/types';
import { companyOf, lookAround } from '../../src/core/world/sight';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
/** The neighbour's outline as it sat on the real desktop on 9 December 2026. */
const OUTLINE: OutsideBody = { id: 'neighbour', x: 1335, y: 796, width: 204, height: 236 };
/** Its parts, laid out as a perched bird's: body, head, tail, two legs. */
const PARTS: OutsideBody[] = [
  { id: 'neighbour-body-0', x: 1400, y: 860, width: 100, height: 110, part: true },
  { id: 'neighbour-head-1', x: 1470, y: 810, width: 45, height: 55, part: true },
  { id: 'neighbour-tail-2', x: 1370, y: 950, width: 50, height: 60, part: true },
  { id: 'neighbour-foot-3', x: 1430, y: 930, width: 25, height: 30, part: true },
  { id: 'neighbour-foot-4', x: 1455, y: 930, width: 25, height: 30, part: true },
];
const SEEN: OutsideBody = { ...OUTLINE, solid: false };

function newWorld(): World {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return new World(structuredClone(sim.getState().world) as WorldState, LEN);
}

describe('a neighbour that gives the parts of its body', () => {
  it('keeps what each body is: a part, the seen outline, a thing; a thing stays a thing', () => {
    const world = newWorld();
    world.setOutside([SEEN, ...PARTS, { id: 'bowl-0', x: 1600, y: 960, width: 60, height: 25, thing: true, part: true }], []);
    const by = (id: string) => world.outside.bodies.find((b) => b.id === id);
    expect(by('neighbour')?.solid).toBe(false);
    expect(by('neighbour')?.part).toBeUndefined();
    expect(PARTS.every((p) => by(p.id)?.part === true)).toBe(true);
    expect(by('bowl-0')).toEqual({ id: 'bowl-0', x: 1600, y: 960, width: 60, height: 25, thing: true });
  });

  it('an empty corner of its outline is free; its parts are solid', () => {
    const whole = newWorld();
    whole.setOutside([OUTLINE], []);
    const parted = newWorld();
    parted.setOutside([SEEN, ...PARTS], []);
    // A bird in the air whose body reaches only into the outline's upper left corner.
    const corner = { x: OUTLINE.x - 0.45 * LEN + 15, y: OUTLINE.y - 0.35 * LEN + 15 };
    expect(whole.bodyBlocked(corner.x, corner.y, 'flying')).toBe(true);
    expect(parted.bodyBlocked(corner.x, corner.y, 'flying')).toBe(false);
    // One whose body reaches into the head.
    const head = PARTS[1] as OutsideBody;
    const atHead = { x: head.x + head.width + 0.45 * LEN - 10, y: head.y + 10 };
    expect(parted.bodyBlocked(atHead.x, atHead.y, 'flying')).toBe(true);
    // Right in the middle of the body.
    expect(parted.bodyBlocked(1450, 915, 'flying')).toBe(true);
  });

  it('what is seen of it does not change: the same place of a bird and the same company', () => {
    const whole = newWorld();
    whole.setOutside([OUTLINE], []);
    const parted = newWorld();
    parted.setOutside([SEEN, ...PARTS], []);
    expect(Array.from(lookAround(parted).bird)).toEqual(Array.from(lookAround(whole).bird));
    expect(companyOf(parted)).toEqual(companyOf(whole));
    expect(companyOf(parted).seen).toBe(1);
  });
});
