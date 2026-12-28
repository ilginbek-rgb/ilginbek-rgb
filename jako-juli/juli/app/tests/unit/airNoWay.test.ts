/**
 * The world does not let go of a body in the air: whatever the brain is doing, or stops doing, a bird
 * in the air that is on no way comes down until its feet are on something (22 Dec 2026, §206).
 *
 * Found by the flight session: a bird held by a contact in the air (one wing over its water bowl) had
 * its idling ended by its own brain; the next behaviour, sleep, dropped the way it was coming down on,
 * and nothing brought it down any more: 20 s later it still hung there.
 *
 * Nothing here checks what the bird chooses. Every behaviour the bird has is started once in the air.
 */
import { describe, expect, it } from 'vitest';
import { DEFS } from '../../src/core/behaviour/arbiter';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { Travel } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];

interface Inner {
  world: World;
  brain: {
    bio: { cloaca: { r: number; wFaecal: number } };
    startBehaviour(id: string, flag: number): void;
    reset(events: unknown[]): void;
    tryDefecate(): void;
    st: { travel: Travel | null; cur: { id: string; phase: string }; micro: { id: string }[]; stats: { voids: number } };
  };
}

describe('a bird in the air that is on no way', () => {
  const ids = Object.keys(DEFS);

  it.each(ids)('%s started in the air: it comes down onto something within the time of a fall, never a jump', (id) => {
    const sim = Simulation.createNew({ seed: 2, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: 205 });
    sim.advanceSim(2);
    const { world, brain } = sim as unknown as Inner;
    const bird = world.state.bird;
    brain.reset([]);
    // In the air over the open floor, nothing near it.
    bird.mode = 'flying';
    bird.surfaceId = null;
    bird.x = 500;
    bird.y = 500;
    brain.st.travel = null;
    expect(world.bodyBlocked(bird.x, bird.y, 'flying')).toBe(false);
    brain.startBehaviour(id, 0);
    const fallS = ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 1;
    const most = P('move.flightMps') * world.dipPerM * 0.05 * (1 + 1e-9);
    let hung = 0;
    let t = 0;
    while (t < fallS && bird.surfaceId === null) {
      const x0 = bird.x;
      const y0 = bird.y;
      sim.advanceSim(0.05);
      t += 0.05;
      // Its place is its middle in the air and its feet once it stands: the step it lands in is no jump either
      // (before, the next decision of a bird hanging in the air put it back on its own perch at once).
      const d = Math.hypot(bird.x - x0, bird.y - (bird.surfaceId === null ? 0 : world.centreHeight) - y0);
      expect(d).toBeLessThanOrEqual(most);
      if (bird.surfaceId === null) {
        hung = d === 0 ? hung + 0.05 : 0;
        expect(hung).toBeLessThan(0.5);
      }
    }
    expect(bird.surfaceId).not.toBeNull();
    expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
  });

  it('the ground goes from under it in the middle of a dropping: it falls at once, and the dropping comes all the same', () => {
    const sim = Simulation.createNew({ seed: 2, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: 205 });
    sim.advanceSim(2);
    const { world, brain } = sim as unknown as Inner;
    const bird = world.state.bird;
    brain.reset([]);
    // Enough in it for a dropping, and the reflex begun: it crouches, its tail goes up.
    brain.bio.cloaca.r += 0.3;
    brain.bio.cloaca.wFaecal += 1;
    brain.tryDefecate();
    expect(brain.st.micro[0]!.id).toBe('defecate');
    const voids = brain.st.stats.voids;
    sim.advanceSim(0.1);
    // Nothing under its feet any more.
    bird.mode = 'flying';
    bird.surfaceId = null;
    bird.x = 500;
    bird.y = 500;
    brain.st.travel = null;
    const y0 = bird.y;
    sim.advanceSim(0.3);
    expect(bird.y - y0).toBeGreaterThan(0.5 * 0.3 * P('flight.sinkMps') * world.dipPerM);
    expect(brain.st.stats.voids).toBe(voids);
    sim.advanceSim(20);
    expect(bird.surfaceId).not.toBeNull();
    expect(brain.st.stats.voids).toBeGreaterThan(voids);
  });
});
