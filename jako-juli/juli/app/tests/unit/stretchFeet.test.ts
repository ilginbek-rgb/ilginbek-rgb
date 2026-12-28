/**
 * A bird stretches a wing and the leg under it while its other foot may be drawn up (neuro/stretch.ts
 * and neuro/feet.ts, joined 23 Dec 2026): the other foot is put down first, and the leg leaves the
 * perch only as far as that foot has the weight. Before, a living bird stood on nothing for about a
 * second, 2 times in 6 hours (seeds 131 and 132, docs/TEST-SONUCLARI.md §274).
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];

describe('a stretching bird and its feet', () => {
  it('never has both feet off the perch', () => {
    let stretches = 0;
    let oneUp = 0;
    let worst = 0;
    for (const seed of [131]) {
      const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
      sim.advanceSim(31 * 3600, { coarse: true });
      let was = 0;
      // Six hours, and on (to twelve at most) until there are enough stretches to judge by: this bird made 10 in six
      // hours on 24 Dec 2026, over 18 others as many as before (13.6 a bird against 13.4, §307).
      for (let i = 0; i < 6 * 3600 * 20 || (i < 12 * 3600 * 20 && (stretches <= 10 || was !== 0)); i++) {
        sim.advanceSim(0.05);
        const p = sim.snapshot().bird.pose;
        const side = Math.abs(p.legBack) > 0.05 ? Math.sign(p.legBack) : 0;
        if (side !== 0) {
          const other = (side < 0 ? p.footR : p.footL).lift;
          worst = Math.max(worst, Math.min(Math.abs(p.legBack), other));
          if (was === 0) {
            stretches++;
            if (other > 0.02) oneUp++;
          }
        }
        was = side;
      }
    }
    console.log(`stretches of a wing and its leg: ${stretches}, begun with the other foot still on its way down: ${oneUp}; both feet off the perch by at most ${worst.toFixed(3)}`);
    expect(stretches).toBeGreaterThan(10);
    // Less than the height at which a foot begins to bear weight (`feet.bearAt`).
    expect(worst).toBeLessThan(0.15);
  }, 300_000);
});
