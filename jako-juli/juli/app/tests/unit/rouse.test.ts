/**
 * Rousing and tail wagging (src/core/neuro/rouse.ts, src/core/bio/plumage.ts). Bands: the notes of the
 * slice (silkinme-kuyruk-tasarim.md §5), written before the code; how often a living bird does it is
 * measured there, not here. The measured values are printed at the end.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { RouseCircuit } from '../../src/core/neuro/rouse';
import type { Shake } from '../../src/core/neuro/rouse';
import { COMFORT } from '../../src/core/behaviour/micro';
import { allParams } from '../../src/core/params';
import { bodyDishevel, flapParts, partIndex, preenPart, rouseParts, stretchParts, tuckParts, wagTail } from '../../src/core/bio/plumage';
import { Simulation } from '../../src/core/sim/simulation';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import type { PlumageState } from '../../src/core/types';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED (rouse)\n${measured.join('\n')}`));

const SEEDS = Array.from({ length: 20 }, (_, i) => 1201 + i);

/** Asks `n` times, ten seconds apart, with the feathers held as given. How often each movement won. */
function race(seed: number, body: number, tail: number, n = 100, arousal = 0, busy = false): Record<Shake, number> {
  const c = new RouseCircuit(seed, null);
  const won: Record<Shake, number> = { rouse: 0, wag: 0 };
  for (let i = 0; i < n; i++) {
    const s = c.ask(i * 10_000, body, tail, arousal, busy);
    if (s) won[s] += 1;
  }
  return won;
}

const fresh = (): PlumageState => ({
  tail: { adultFrac: 1, growingFrac: 0 },
  wings: { adultFrac: 1, growingFrac: 0 },
  contour: { adultFrac: 1, growingFrac: 0 },
  care: 1,
  moulting: false,
  dishevel: new Array<number>(8).fill(0),
  tailDishevel: 0,
});

describe('the rouse and the tail wag are set off by cells that feel the feathers', () => {
  it('the lots are gone: no comfort movement but the head shake is drawn at a rate, and a preening bout has no rouse of its own', () => {
    for (const id of ['rouse', 'tailWag']) expect(COMFORT.find((d) => d.id === id)?.perMin, id).toBe(0);
    const keys = new Set(allParams().map((d) => d.key));
    for (const gone of ['micro.rousePerMin', 'micro.tailWagPerMin', 'preen.rouseS']) expect(keys.has(gone), gone).toBe(false);
  });

  it('feathers in place: neither moves; a tail out of place is wagged, a body out of place is shaken out', () => {
    let still = 0;
    let wags = 0;
    let rouses = 0;
    for (const seed of SEEDS) {
      const none = race(seed, 0, 0);
      still += none.rouse + none.wag;
      wags += race(seed, 0, 0.3).wag;
      rouses += race(seed, 0.4, 0).rouse;
    }
    const n = SEEDS.length * 100;
    measured.push(`share of races won: feathers in place ${(still / n).toFixed(3)}, tail 0.3 out of place (wag) ${(wags / n).toFixed(3)}, body 0.4 (rouse) ${(rouses / n).toFixed(3)}`);
    expect(still).toBe(0);
    expect(wags / n).toBeGreaterThan(0.5);
    expect(rouses / n).toBeGreaterThan(0.5);
  });

  it('an aroused bird and one busy with its food or on its way hold both back, however ruffled', () => {
    let moved = 0;
    for (const seed of SEEDS) {
      const a = race(seed, 1, 1, 50, 1, false);
      const b = race(seed, 1, 1, 50, 0, true);
      moved += a.rouse + a.wag + b.rouse + b.wag;
    }
    expect(moved).toBe(0);
  });

  it('illness has no way into the cells: they hear only the feathers (and the pool that holds the two back)', () => {
    const c = new RouseCircuit(1, null);
    const pops = new Set((c.net as unknown as { projs: { pre: { key: string } | string }[] }).projs.map((p) => (typeof p.pre === 'string' ? p.pre : p.pre.key)));
    for (const k of pops) expect(['SB', 'ST', 'GR', 'GW', 'GI'], String(k)).toContain(k);
    // The question it is asked carries no health: body, tail, arousal, busy.
    expect(RouseCircuit.prototype.ask.length).toBe(5);
  });

  it('a saved circuit goes on as the one it was saved from', () => {
    const a = new RouseCircuit(7, null);
    for (let i = 0; i < 30; i++) a.ask(i * 10_000, 0.2, 0.2, 0, false);
    const b = new RouseCircuit(7, JSON.parse(JSON.stringify(a.exportState())));
    const out: string[] = [];
    for (let i = 30; i < 130; i++) out.push(`${a.ask(i * 10_000, 0.25, 0.15, 0, false)}|${b.ask(i * 10_000, 0.25, 0.15, 0, false)}`);
    for (const x of out) expect(x.split('|')[0]).toBe(x.split('|')[1]);
  });
});

describe('the feathers are pushed out of place by the body and put back by beak and shake', () => {
  it('flapping ruffles wings, flanks and tail; the tucked head the back; a stretch its wing', () => {
    const pl = fresh();
    flapParts(pl, 3);
    for (const i of [2, 3, 6, 7]) expect(pl.dishevel[i]).toBeGreaterThan(0.2);
    for (const i of [0, 1, 4, 5]) expect(pl.dishevel[i]).toBe(0);
    expect(pl.tailDishevel).toBeGreaterThan(0.2);
    const night = fresh();
    tuckParts(night, 36_000);
    expect(night.dishevel[4]).toBeGreaterThan(0.4);
    expect(night.dishevel[5]).toBeGreaterThan(0.4);
    expect(night.tailDishevel).toBe(0);
    const s = fresh();
    stretchParts(s, -1);
    expect(s.dishevel[2]).toBeGreaterThan(0);
    expect(s.dishevel[3]).toBe(0);
  });

  it('a beak stroke settles its own part, a tail wag the tail, a rouse everything', () => {
    const pl = fresh();
    flapParts(pl, 5);
    const wing = pl.dishevel[partIndex(1, 1)] as number;
    const flank = pl.dishevel[partIndex(3, 1)] as number;
    preenPart(pl, partIndex(1, 1), 2.5);
    expect(pl.dishevel[partIndex(1, 1)]).toBeLessThan(wing * 0.5);
    expect(pl.dishevel[partIndex(3, 1)]).toBe(flank);
    const tail = pl.tailDishevel;
    const body = bodyDishevel(pl);
    wagTail(pl, 0.8);
    expect(pl.tailDishevel).toBeLessThan(tail * 0.5);
    expect(bodyDishevel(pl)).toBe(body);
    rouseParts(pl, 1.2);
    expect(bodyDishevel(pl)).toBeLessThan(body * 0.5);
  });
});

describe('a living bird', () => {
  it('rouses and wags its tail while awake, never asleep, and its feathers stay in bounds', () => {
    const sim = Simulation.createNew({ seed: 61, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0, name: 'Deneme' });
    type Inner = { st: { micro: { id: string }[] }; bio: { asleep: boolean; plumage: PlumageState }; startComfort(id: string, fromCells?: boolean, side?: number): void };
    const brain = (sim as unknown as { brain: Inner }).brain;
    const start = brain.startComfort.bind(brain);
    const seen = { rouse: 0, tailWag: 0, asleep: 0 };
    brain.startComfort = (id: string, fromCells?: boolean, side?: number): void => {
      const before = brain.st.micro[0]?.id;
      start(id, fromCells, side);
      if (before !== '' || brain.st.micro[0]?.id !== id || (id !== 'rouse' && id !== 'tailWag')) return;
      seen[id] += 1;
      if (brain.bio.asleep) seen.asleep += 1;
    };
    let maxBody = 0;
    for (let s = 0; s < 86_400; s += 2) {
      if (s % 3600 === 0) {
        sim.command({ type: 'addFood', foodId: 'pellet', grams: 30 });
        sim.command({ type: 'refillWater' });
      }
      sim.advanceSim(2, { coarse: true });
      const pl = brain.bio.plumage;
      for (const d of [...pl.dishevel, pl.tailDishevel]) {
        expect(d).toBeGreaterThanOrEqual(0);
        expect(d).toBeLessThanOrEqual(1);
      }
      maxBody = Math.max(maxBody, bodyDishevel(pl));
    }
    measured.push(`seed 61, one day: rouses ${seen.rouse}, tail wags ${seen.tailWag}, asleep ${seen.asleep}, highest body dishevel ${maxBody.toFixed(3)}`);
    expect(seen.asleep).toBe(0);
    expect(seen.rouse).toBeGreaterThan(0);
    expect(seen.tailWag).toBeGreaterThan(0);
  }, 300_000);
});

describe('schema 28: the feathers out of place and the rouse circuit are saved', () => {
  it('the step from 27 adds nothing; a bird saved without them has every feather in place; one saved with them goes on as it was', () => {
    const step = MIGRATIONS[27] as (typeof MIGRATIONS)[number];
    expect(step.from).toBe(27);
    const old = { bio: { plumage: { care: 0.8 } }, behaviour: {} };
    expect(step.up(old)).toEqual(old);
    const sim = Simulation.createNew({ seed: 62, nowRealMs: Date.UTC(2026, 11, 1, 10), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0, name: 'Deneme' });
    sim.advanceSim(1800, { coarse: true });
    const s = sim.getState();
    s.bio.plumage.dishevel = [0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8];
    s.bio.plumage.tailDishevel = 0.45;
    const env = { rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0 };
    const back = Simulation.restore(JSON.parse(JSON.stringify(s)), env as never).getState();
    expect(back.bio.plumage.dishevel).toEqual(s.bio.plumage.dishevel);
    expect(back.bio.plumage.tailDishevel).toBe(0.45);
    expect((back.behaviour as unknown as { rouse: unknown }).rouse).toEqual((s.behaviour as unknown as { rouse: unknown }).rouse);
    const bare = JSON.parse(JSON.stringify(s));
    delete bare.bio.plumage.dishevel;
    delete bare.bio.plumage.tailDishevel;
    delete bare.behaviour.rouse;
    const fresh2 = Simulation.restore(bare, env as never).getState();
    expect(fresh2.bio.plumage.dishevel).toEqual(new Array(8).fill(0));
    expect(fresh2.bio.plumage.tailDishevel).toBe(0);
    expect((fresh2.behaviour as unknown as { rouse: unknown }).rouse).toEqual(new RouseCircuit(s.identity.seed, null).exportState());
  }, 120_000);
});
