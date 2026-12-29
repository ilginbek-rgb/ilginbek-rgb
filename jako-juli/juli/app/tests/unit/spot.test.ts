/**
 * The landing circuit (neuro/spot.ts, 24 Dec 2026): which of the places to stand seen in the field
 * the place circuit chose the feet take is what its cells fire, not a dice of the brain; and what
 * the eye gives it of each place (world/spotSight.ts).
 */
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { SpotCircuit } from '../../src/core/neuro/spot';
import type { SpotSense } from '../../src/core/neuro/spot';
import { SPOT_PARAMS } from '../../src/core/neuro/spotParams';
import { P, allParams } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { flightFrom, lookAround, reachSpots } from '../../src/core/world/sight';
import type { Spot } from '../../src/core/world/sight';
import { sampleGap, spotSenses } from '../../src/core/world/spotSight';
import type { World } from '../../src/core/world/world';

const place = (room = 1, near = 0.4, open = 1): SpotSense => ({ room, near, open });
const same = (n: number, room = 1, near = 0.4, open = 1): SpotSense[] => Array.from({ length: n }, () => place(room, near, open));

/** How often each place is taken in `n` races, as shares; `none`: no place came out in front. */
function shares(circuit: SpotCircuit, rng: Rng, places: readonly SpotSense[], n = 400): { won: number[]; none: number } {
  const won = new Array<number>(places.length).fill(0);
  let none = 0;
  for (let i = 0; i < n; i++) {
    const w = circuit.choose(places, rng);
    if (w < 0) none += 1 / n;
    else won[w] = (won[w] as number) + 1 / n;
  }
  return { won, none };
}

describe('the landing circuit', () => {
  it('the brain draws no dice for the place any more, and every constant of the cells is an assumption', () => {
    const brain = readFileSync('src/core/behaviour/brain.ts', 'utf8');
    expect(brain.includes('rng.int(spots.length)')).toBe(false);
    expect(brain.includes('rng.int(from.length)')).toBe(false);
    expect(brain.match(/this\.spotOf\(/g)?.length).toBe(4);
    const keys = new Set(allParams().map((d) => d.key));
    expect(SPOT_PARAMS.length).toBeGreaterThan(15);
    for (const p of SPOT_PARAMS) {
      expect(keys.has(p.key), p.key).toBe(true);
      expect(p.status, p.key).toBe('V');
    }
  });

  it('a place seen alone is taken, whatever the eye gives of it; of two that give nothing one comes out', () => {
    const circuit = new SpotCircuit(51);
    const rng = new Rng(1);
    expect(circuit.choose([], rng)).toBe(-1);
    for (const p of [place(), place(0, 0, 0), place(0.3, 0.05, 0)]) expect(circuit.choose([p], rng)).toBe(0);
    // The command alone takes the cells to the bound: places that excite no sense cell race all the same.
    const bare = shares(circuit, rng, same(2, 0, 0, 0));
    expect(bare.none).toBeLessThanOrEqual(0.02);
    expect(Math.min(...bare.won)).toBeGreaterThan(0.3);
    const dull = shares(circuit, rng, same(12, 0.3, 0.1, 0));
    expect(dull.none).toBeLessThanOrEqual(0.02);
  });

  it('places that look alike are all taken, none always, and a place nearly always comes out', () => {
    const circuit = new SpotCircuit(51);
    const rng = new Rng(2);
    for (const n of [2, 5, 12, 32]) {
      const s = shares(circuit, rng, same(n), 600);
      expect(s.none, `${n} places`).toBeLessThanOrEqual(0.02);
      expect(Math.max(...s.won), `${n} places`).toBeLessThan(n === 2 ? 0.62 : 2.5 / n);
      expect(Math.min(...s.won), `${n} places`).toBeGreaterThan(n === 32 ? 0 : 0.35 / n);
    }
  });

  it('what the eye gives changes how often a place is taken, and none of it settles the race', () => {
    const circuit = new SpotCircuit(51);
    const rng = new Rng(3);
    // More free room round it.
    const room = shares(circuit, rng, [place(1), place(0.5)]);
    expect(room.won[0]).toBeGreaterThan(0.65);
    expect(room.won[1]).toBeGreaterThan(0.03);
    // Nearer.
    const near = shares(circuit, rng, [place(1, 0.6), place(1, 0.3)]);
    expect(near.won[0]).toBeGreaterThan(0.6);
    expect(near.won[1]).toBeGreaterThan(0.03);
    // The way to it seen open.
    const open = shares(circuit, rng, [place(1, 0.4, 1), place(1, 0.4, 0)]);
    expect(open.won[0]).toBeGreaterThan(0.85);
    // Far away the places of a field look alike: none stands out.
    const nearOf = (d: number): number => 1 / (1 + d / P('spot.nearLen'));
    const far = shares(circuit, rng, Array.from({ length: 12 }, (_v, k) => place(1, nearOf(6 + 0.1 * k))), 600);
    expect(Math.max(...far.won)).toBeLessThan(0.2);
    const close = shares(circuit, rng, Array.from({ length: 12 }, (_v, k) => place(1, nearOf(0.3 + 0.1 * k))), 600);
    expect(close.won[0]).toBeGreaterThan(close.won[11] as number);
    expect(close.won[11]).toBeGreaterThan(0);
  });

  it('on a branch the places at its ends are taken too, less often than the middle', () => {
    const circuit = new SpotCircuit(51);
    const rng = new Rng(4);
    const s = shares(circuit, rng, [0.55, 0.85, 1, 0.85, 0.55].map((r) => place(r)), 800);
    expect(s.won[2]).toBeGreaterThan(s.won[1] as number);
    expect(s.won[1]).toBeGreaterThan(s.won[0] as number);
    expect(s.won[0]).toBeGreaterThan(0.01);
    expect(s.won[4]).toBeGreaterThan(0.01);
    expect(s.won[2]).toBeLessThan(0.6);
  });

  it('more places than slots: thinned out evenly, the whole stretch still in the race', () => {
    const circuit = new SpotCircuit(51);
    const rng = new Rng(5);
    const slots = P('spot.slots');
    const n = 2 * slots - 4;
    const taken = new Set<number>();
    let none = 0;
    for (let i = 0; i < 400; i++) {
      const w = circuit.choose(same(n), rng);
      if (w < 0) none += 1;
      else taken.add(w);
      expect(circuit.readout().slots).toBe(slots);
    }
    expect(none).toBeLessThanOrEqual(8);
    expect(Math.min(...taken)).toBeLessThan(n / 6);
    expect(Math.max(...taken)).toBeGreaterThan((5 * n) / 6);
    for (const w of taken) expect(circuit.readout().carried.includes(w) || w < n).toBe(true);
  });

  it('nothing carries over between two races, no slot and no individual is wired ahead of another', () => {
    const places = [place(0.6, 0.5), place(1, 0.3), place(0.9, 0.45, 0), place(1, 0.4)];
    for (const stream of [5, 6, 7, 8, 9, 10]) {
      const fresh = new SpotCircuit(51);
      const a = fresh.choose(places, new Rng(stream));
      const used = new SpotCircuit(51);
      const other = new Rng(99);
      for (let i = 0; i < 5; i++) used.choose(same(20, 0.2 + 0.1 * i), other);
      expect(used.choose(places, new Rng(stream)), `stream ${stream}`).toBe(a);
      expect(used.readout()).toEqual(fresh.readout());
      // Another individual: the same cells, the same answer to the same stream.
      expect(new SpotCircuit(7).choose(places, new Rng(stream)), `stream ${stream}`).toBe(a);
    }
    // The same places in another order: the place taken goes with the place, not with the slot.
    const circuit = new SpotCircuit(51);
    const rng = new Rng(11);
    const fwd = shares(circuit, rng, [place(1, 0.6), place(1, 0.3), place(1, 0.3)], 600);
    const rev = shares(circuit, rng, [place(1, 0.3), place(1, 0.3), place(1, 0.6)], 600);
    expect(Math.abs((fwd.won[0] as number) - (rev.won[2] as number))).toBeLessThan(0.1);
  });
});

describe('what the eye gives the landing circuit of a place', () => {
  const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
  const room = (): { sim: Simulation; world: World } => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    return { sim, world: (sim as unknown as { world: World }).world };
  };
  const on = (world: World, surfaceId: string): Spot[] => lookAround(world).spots.flat().filter((s) => s.surfaceId === surfaceId).sort((a, b) => a.u - b.u);

  it('the places looked at lie as far apart as the eye samples them', () => {
    const { world } = room();
    for (const id of ['ground', 'stand-perch']) {
      const seen = on(world, id);
      expect(seen.length, id).toBeGreaterThan(4);
      let least = Infinity;
      for (let i = 1; i < seen.length; i++) {
        const a = world.point(id, (seen[i - 1] as Spot).u);
        const b = world.point(id, (seen[i] as Spot).u);
        least = Math.min(least, Math.hypot(b.x - a.x, b.y - a.y));
      }
      expect(sampleGap(world, id), id).toBeCloseTo(least, 6);
    }
    expect(sampleGap(world, 'no such surface')).toBe(0);
  });

  it('free room: full in the middle of a free stretch, about half at the end of the branch, less beside a body', () => {
    const { sim, world } = room();
    const perch = on(world, 'stand-perch');
    const r = spotSenses(world, lookAround(world), perch).map((s) => s.room);
    const mid = Math.floor(r.length / 2);
    expect(r[mid]).toBeGreaterThan(0.97);
    expect(r[0]).toBeLessThan(0.75);
    expect(r[0]).toBeGreaterThan(0.4);
    expect(r[r.length - 1]).toBeLessThan(0.75);
    for (let i = 1; i <= mid && i < 5; i++) expect(r[i], `place ${i}`).toBeGreaterThan(r[i - 1] as number);
    for (const v of r) expect(v).toBeLessThanOrEqual(1);
    // A body on the floor: the places it covers are not seen free, and the free ones beside it have less room.
    const ground = on(world, 'ground');
    const at = ground[Math.floor(ground.length / 3)] as Spot;
    const p = world.point('ground', at.u);
    const before = spotSenses(world, lookAround(world), ground);
    expect(before[Math.floor(ground.length / 3)]?.room).toBeGreaterThan(0.97);
    sim.command({ type: 'outside', room: 'main', bodies: [{ id: 'box', x: p.x - 40, y: p.y - 120, width: 80, height: 120 }], perches: [] });
    const after = on(world, 'ground');
    expect(after.length).toBeLessThan(ground.length);
    const beside = after.filter((s) => Math.abs(world.point('ground', s.u).x - p.x) < 40 + 1.2 * world.lengthDip);
    expect(beside.length).toBeGreaterThan(0);
    const least = Math.min(...spotSenses(world, lookAround(world), beside).map((s) => s.room));
    expect(least).toBeLessThan(0.8);
    expect(least).toBeGreaterThan(0.3);
  });

  it('nearness falls with the distance from the body, and the way is open where the room says a flight or a walk gets there', () => {
    const { world } = room();
    const sight = lookAround(world);
    const ground = on(world, 'ground');
    const from = flightFrom(world);
    const senses = spotSenses(world, sight, ground);
    const len = world.lengthDip;
    ground.forEach((s, i) => {
      const p = world.point('ground', s.u);
      const far = Math.hypot(p.x - from.x, p.y - from.y) / len;
      expect(senses[i]?.near).toBeCloseTo(1 / (1 + far / P('spot.nearLen')), 9);
    });
    const open = new Set(reachSpots(world, ground).map((s) => s.u));
    ground.forEach((s, i) => expect(senses[i]?.open, `u ${s.u}`).toBe(open.has(s.u) ? 1 : 0));
    // The caller has asked the room already: taken as given.
    for (const s of spotSenses(world, sight, ground, true)) expect(s.open).toBe(1);
    for (const s of spotSenses(world, sight, ground, false)) expect(s.open).toBe(0);
    // Seen from no place at all: nothing looks near, no way is open.
    for (const s of spotSenses(world, sight, ground, null, { x: Number.NaN, y: 0 })) {
      expect(s.near).toBe(0);
      expect(s.open).toBe(0);
    }
  });
});
