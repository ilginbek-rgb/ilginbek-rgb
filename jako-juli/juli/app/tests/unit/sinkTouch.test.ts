import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { Brain } from '../../src/core/behaviour/brain';
import type { OutsidePerch } from '../../src/core/types';
import type { Travel } from '../../src/core/world/types';
import { beginSinking } from '../../src/core/world/travel';
import type { World } from '../../src/core/world/world';

/*
 * A bird on its way down (world/travel.ts `sink`) that nothing holds up comes down. Until 23 Dec 2026 it hung in the
 * air under wood it was in by rounding alone (6e-14 DIP), for as long as the wood lay still: pushed out by that much
 * it stayed where it was, and that counted as moving.
 */
interface Scene {
  sim: Simulation;
  w: World;
  brain: { hooks: Parameters<typeof beginSinking>[1]; st: { travel: Travel | null }; applyMeta(): void; reset: Brain['reset'] };
}
function scene(): Scene {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  sim.advanceSim(9 * 3600, { coarse: true });
  const { world, brain } = sim as unknown as { world: World; brain: Scene['brain'] };
  return { sim, w: world, brain };
}
const tell = (s: Scene, perch: OutsidePerch): void => {
  s.sim.command({ type: 'outside', room: 'main', bodies: [], perches: [perch], bowls: [] });
};
const lift = (s: Scene, x: number, y: number): void => {
  s.brain.reset([]);
  const bird = s.w.state.bird;
  bird.surfaceId = null;
  bird.mode = 'flying';
  bird.x = x;
  bird.y = y;
};
const sinkFrom = (s: Scene): void => {
  s.brain.st.travel = beginSinking(s.w, s.brain.hooks, null);
  s.brain.applyMeta();
};

describe('a bird on its way down', () => {
  it('is not held up by wood it is in by rounding alone', () => {
    const s = scene();
    const hung: number[] = [];
    for (let i = 0; i < 24; i++) {
      const dy = -490.2825902656756 + i * 0.37;
      const perch: OutsidePerch = { id: 'branch', x0: 395, y0: 954 + dy, x1: 983, y1: 959 + dy };
      tell(s, perch);
      lift(s, 935.6058717313084 - (i % 7) * 9.3, 1030 + dy);
      const bird = s.w.state.bird;
      for (let k = 0; k < 6; k++) {
        const down = s.w.pushWays({ x: bird.x, y: bird.y, mode: 'flying', on: null }, bird.facing)?.find((q) => q.dy > 0);
        bird.y += down ? down.depth : -3;
        if (down) break;
      }
      sinkFrom(s);
      let t = 0;
      for (; bird.mode === 'flying' && t < 15; t += 0.25) {
        tell(s, perch);
        s.sim.advanceSim(0.25);
      }
      if (t >= 15) hung.push(i);
    }
    expect(hung).toEqual([]);
  });
});
