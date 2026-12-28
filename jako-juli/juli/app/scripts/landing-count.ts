/**
 * When the bird counts a landing, and that it counts each one once, however finely time is cut. Asked in the public
 * thread on 28 December 2026. Made-up branches and flights; no save, no neighbour's program.
 * A way that something solid closes is counted apart: the living bird's brain chooses again there, and there is no brain here.
 * Usage: node scripts/run-ts.mjs scripts/landing-count.ts
 */
import { Rng } from '../src/core/rng';
import { Simulation } from '../src/core/sim/simulation';
import { advanceTravel, beginTravel, legRemaining, planFlight, travelPhaseEnd } from '../src/core/world/travel';
import type { Travel, WorldState } from '../src/core/world/types';
import { OUTSIDE_PREFIX, World } from '../src/core/world/world';

const LEN = 205;
const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
sim.command({ type: 'setBirdSize', lengthDip: LEN });
const start = structuredClone(sim.getState().world) as WorldState;
const STEPS = [1 / 1000, 1 / 240, 1 / 60, 1 / 20, 1 / 4, 1];
const NAMES = ['1000', '240', '60', '20', '4', '1'];

interface Landing {
  n: number;
  at: number;
  where: string | null;
  gap: number;
}

function fly(h0: number, y: number, slope: number, u: number, goneAt: number | null): Landing {
  const world = new World(structuredClone(start), LEN);
  const id = `${OUTSIDE_PREFIX}branch`;
  world.setOutside([], [{ id: 'branch', x0: 1295, y0: y, x1: 1883, y1: y + slope }]);
  let t = 0;
  const out: Landing = { n: 0, at: NaN, where: null, gap: NaN };
  const hooks = {
    rng: new Rng(7),
    onLeg: () => undefined,
    onLanded: (surfaceId: string) => {
      out.n += 1;
      out.at = t;
      out.where = surfaceId;
      const b = world.state.bird;
      const s = world.point(surfaceId, b.u);
      out.gap = s ? Math.hypot(b.x - s.x, b.y - s.y) : NaN;
    },
  };
  let tr = beginTravel(world, planFlight({ surfaceId: id, u }), 0, hooks) as Travel | null;
  let gone = false;
  for (let i = 0; i < 400_000 && tr && t < 12; i++) {
    const h = Math.min(h0, legRemaining(tr));
    if (h > 0) advanceTravel(world, tr, h, { flightStore: 1 });
    t += h;
    if (goneAt !== null && !gone && tr.phase === 'touchdown' && !tr.landed && tr.t >= goneAt) {
      world.setOutside([], []);
      gone = true;
    }
    if (legRemaining(tr) <= 1e-9 && travelPhaseEnd(world, tr, hooks)) tr = null;
  }
  return out;
}

for (const [title, goneAt] of [['the branch stays', null], ['the branch goes 60 ms after the feet arrive, before the toes have closed', 0.06]] as const) {
  let flights = 0;
  let closed = 0;
  const twice = STEPS.map(() => 0);
  const never = STEPS.map(() => 0);
  const onGone = STEPS.map(() => 0);
  const spread = STEPS.map(() => 0);
  const gap = STEPS.map(() => 0);
  const places = new Map<string, number>();
  for (const y of [700, 780, 860, 954]) {
    for (const slope of [-40, 0, 40]) {
      for (const u of [0.1, 0.3, 0.45, 0.55, 0.7]) {
        const runs = STEPS.map((h) => fly(h, y, slope, u, goneAt));
        if (runs.every((r) => r.n === 0)) {
          closed += 1;
          continue;
        }
        flights += 1;
        runs.forEach((r, j) => {
          if (r.n > 1) twice[j]! += 1;
          if (goneAt !== null && r.where !== null && r.where.endsWith('branch')) onGone[j]! += 1;
          if (r.n === 0) {
            // Something solid beside its way down holds it: with no brain here, for good.
            never[j]! += 1;
            return;
          }
          if (runs[0]!.n > 0) spread[j] = Math.max(spread[j]!, Math.abs(r.at - runs[0]!.at));
          gap[j] = Math.max(gap[j]!, r.gap);
          places.set(String(r.where), (places.get(String(r.where)) ?? 0) + 1);
        });
      }
    }
  }
  console.log(`${title}: ${flights} flights (${closed} more had a closed way) at each of ${STEPS.length} step rates; landed on ${[...places].map(([k, v]) => `${k} ${v}`).join(', ')}`);
  STEPS.forEach((_, j) => console.log(`  ${NAMES[j]} steps a second: counted twice ${twice[j]}, counted on wood that was gone ${onGone[j]}, held in the air ${never[j]}; counted at most ${(1000 * spread[j]!).toFixed(1)} ms from the finest run; feet at most ${gap[j]!.toFixed(4)} DIP from the wood when counted`));
}
