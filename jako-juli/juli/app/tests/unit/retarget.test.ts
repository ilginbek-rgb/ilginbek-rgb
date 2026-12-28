/**
 * §158 (18 Dec 2026): on a way the eyes see closed, the place circuit races again (brain.ts onTheWay)
 * and the flight may go to another place (travel.ts retarget). That function makes no target or
 * direction of its own: the place it flies to in the air is always one of the places to stand in the
 * field that won the race just run, and the circuit's goal is that field.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody, OutsidePerch } from '../../src/core/types';
import { lookAround } from '../../src/core/world/sight';
import type { Travel } from '../../src/core/world/types';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };

type Spot = { surfaceId: string; u: number };
interface Inner {
  world: { state: { bird: { x: number; y: number; mode: string; facing: 1 | -1 } } };
  brain: {
    st: { travel: Travel | null; cur: { id: string; phase: string } };
    place: { goal: number; reconsider: (...a: unknown[]) => number };
    startBehaviour(id: string, flag: number): void;
  };
}

function lastTarget(tr: Travel): Spot {
  const leg = tr.legs[tr.legs.length - 1] as { sb: string; ub: number };
  return { surfaceId: leg.sb, u: leg.ub };
}

describe('the place the bird turns to in the air is the place circuit’s choice', () => {
  it('every flight begun in the air on a way seen closed goes to a place in the field that won the race just run', () => {
    let retargets = 0;
    let races = 0;
    const bad: string[] = [];
    for (const seed of [51, 2, 3, 4, 5, 6]) {
      for (const ahead of [120, 160, 220]) {
        const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
        sim.command({ type: 'setBirdSize', lengthDip: LEN });
        sim.command({ type: 'outside', room: 'main', bodies: [], perches: [BRANCH] } as never);
        sim.advanceSim(9 * 3600, { coarse: true });
        const inner = sim as unknown as Inner & { world: Parameters<typeof lookAround>[0] };
        const st = inner.brain.st;
        const place = inner.brain.place;
        let last: { field: number; spots: Spot[] } | null = null;
        const race0 = place.reconsider.bind(place);
        place.reconsider = (...a: unknown[]) => {
          const f = race0(...a);
          races += 1;
          last = f >= 0 ? { field: f, spots: (lookAround(inner.world).spots[f] ?? []) as Spot[] } : null;
          return f;
        };
        let wall: OutsideBody | null = null;
        // Until it sets off on the wing (23 Dec 2026: from the place this scene finds it, it went on foot in
        // 15 of 18 runs, and with a hop's turn in all 18, and the test had no flight to look at).
        for (let k = 0; k < 400 && st.travel?.legs[0]?.kind !== 'fly'; k++) {
          inner.brain.startBehaviour('explore', 0);
          sim.advanceSim(0.05);
        }
        let prev: Travel | null = st.travel;
        for (let i = 0; i < 3000; i++) {
          last = null;
          sim.advanceSim(0.01);
          const tr = st.travel;
          const bird = inner.world.state.bird;
          if (wall === null && tr && tr.phase === 'cruise' && bird.mode === 'flying') {
            wall = { id: 'neighbour', x: bird.x + (bird.facing > 0 ? ahead : -ahead - 60), y: 0, width: 60, height: 1032 };
            sim.command({ type: 'outside', room: 'main', bodies: [wall], perches: [BRANCH] } as never);
          }
          if (tr && prev && tr !== prev && bird.mode === 'flying' && st.cur.id === 'explore') {
            retargets += 1;
            const won = last as { field: number; spots: Spot[] } | null;
            const to = lastTarget(tr);
            if (won === null) bad.push(`seed ${seed}: flight in the air with no race won in that step`);
            else {
              if (!won.spots.some((s) => s.surfaceId === to.surfaceId && Math.abs(s.u - to.u) < 1e-12)) bad.push(`seed ${seed}: ${JSON.stringify(to)} not in field ${won.field}`);
              if (place.goal !== won.field) bad.push(`seed ${seed}: goal ${place.goal}, winner ${won.field}`);
            }
          }
          prev = tr;
          if (wall && !tr && bird.mode !== 'flying') break;
        }
      }
    }
    console.log(`MEASURED races on a way seen closed ${races}, flights begun in the air from them ${retargets}`);
    expect(bad).toEqual([]);
    // The scene has to bring such flights about, or the test proves nothing.
    expect(retargets).toBeGreaterThan(3);
  }, 300_000);
});
