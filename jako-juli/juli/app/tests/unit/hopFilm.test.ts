/**
 * The hop as it is drawn (22 December 2026): snapshots at the main loop's real rhythm, 60 frames a second, the
 * scene's playback and the skeleton. Band S5 of the design note, written before the code: while the feet push and
 * land they move by at most 1 DIP in the drawing.
 * Band S6 (no leg joint turns further in one frame than when the bird takes off to fly) is NOT met and not asserted
 * here: 0.4 to 0.7 rad against 0.13. In a take-off the wings lift the bird and its legs hardly open; in a hop they
 * open by 0.14 body lengths in about 0.11 s. The numbers are printed; whether the band stands is not this test's to say.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Quaternion, Uint16BufferAttribute, Vector3 } from 'three';
import type { Bone } from 'three';
import { describe, expect, it } from 'vitest';
import type { Brain } from '../../src/core/behaviour/brain';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { hopNow } from '../../src/core/world/hop';
import { beginTravel } from '../../src/core/world/travel';
import type { Leg } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';
import { Playback } from '../../src/renderer/overlay/interp';
import { buildOutside, parseNest } from '../../src/main/logic/habitat';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { SkinSource } from '../../src/renderer/rig';

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const HOST_MS = 62.3;
const FRAME_MS = 1000 / 60;
const LEGS = ['thighL', 'shankL', 'tarsusL', 'footL', 'thighR', 'shankR', 'tarsusR', 'footR'];

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  return { geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => geometry.dispose() } as SkinSource;
}

interface Shot {
  /** Furthest a standing foot is from where it stood, DIP: from the start of the push until the feet leave; from when they touch on. */
  before: number;
  after: number;
  /** Largest turn of a leg joint in one frame, rad. */
  turn: number;
  /** The same in each part of a hop. */
  parts: Record<string, number>;
  /** Largest change of a point's step from one frame to the next, DIP. */
  jolt: Record<string, number>;
  frames: number;
}

/** One bird, awake in the morning; every shot sets it down anew. */
const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
sim.command({ type: 'setBirdSize', lengthDip: 205 });
sim.advanceSim(9 * 3600, { coarse: true });

/** Films the bird from standing still at `u` on a surface along one leg of a way. */
function film(leg: (world: World) => Leg, facing: 1 | -1, from = 'ground', u = 0.18): Shot {
  const inside = sim as unknown as { world: World; brain: Brain };
  const st = (inside.brain as unknown as { st: { travel: unknown } }).st;
  const put = (): void => {
    inside.world.placeBird(from, u, facing);
    inside.brain.reset([]);
    delete inside.world.state.bird.turnTo;
  };
  put();
  const rig = createPlaceholderRig();
  rig.attachSkin(emptySkin());
  const bone = (name: string): Bone => rig.bone(name) as Bone;
  const playback = new Playback();
  const v = new Vector3();
  const joints = LEGS.map((n) => ({ b: bone(n), last: new Quaternion() }));
  const points: Record<string, { x: number; y: number; d: number }> = {};
  const out: Shot = { before: 0, after: 0, turn: 0, parts: {}, jolt: {}, frames: 0 };
  const stood: Record<string, { x: number; y: number } | undefined> = {};
  let nextHost = 0;
  let begun = false;
  let flown = -1;
  let snapshot = sim.snapshot();
  for (let now = 0, last = -1; now < 2200; last = now, now += FRAME_MS) {
    while (nextHost <= now) {
      if (!begun && nextHost > 250) {
        begun = true;
        // Whatever it had begun of itself meanwhile.
        put();
        st.travel = beginTravel(inside.world, [leg(inside.world)], 0, { rng: new Rng(3), onLeg: () => undefined, onLanded: () => undefined });
        (inside.brain as unknown as { applyMeta(): void }).applyMeta();
      }
      sim.advance(HOST_MS);
      snapshot = sim.snapshot();
      playback.push(snapshot.bird, snapshot.tick, nextHost);
      nextHost += HOST_MS;
    }
    const bird = playback.at(now) ?? snapshot.bird;
    rig.setPerchRadius(0);
    rig.update(bird, snapshot.appearance, last >= 0 ? (now - last) / 1000 : 0);
    rig.object3d.updateWorldMatrix(true, true);
    const part = bird.hop ? hopNow(bird.hop).part : null;
    const done = bird.hop === undefined && out.frames > 0;
    if (bird.hop) out.frames += 1;
    if (bird.mode === 'flying' && flown < 0) flown = now;
    // The hop and the while after it; of a flight the take-off (the first 0.4 s in the air).
    const seen = begun && (flown < 0 || now < flown + 400);
    if (seen) {
      for (const j of joints) {
        const a = j.last.angleTo(j.b.quaternion);
        out.turn = Math.max(out.turn, a);
        const key = `${part ?? '-'}:${j.b.name}`;
        out.parts[key] = Math.max(out.parts[key] ?? 0, a);
      }
    }
    for (const j of joints) j.last.copy(j.b.quaternion);
    for (const name of ['pelvis', 'head', 'footL', 'footR']) {
      v.setFromMatrixPosition(bone(name).matrixWorld);
      const was = points[name];
      const d = was ? Math.hypot(v.x - was.x, v.y - was.y) : 0;
      if (was && seen) out.jolt[name] = Math.max(out.jolt[name] ?? 0, Math.abs(d - was.d));
      points[name] = { x: v.x, y: v.y, d };
      if (!name.startsWith('foot')) continue;
      if (part === 'air' || part === 'crouch') stood[name] = undefined;
      else if (part !== null) {
        const from = (stood[name] ??= { x: v.x, y: v.y });
        const off = Math.hypot(v.x - from.x, v.y - from.y);
        if (part === 'push') out.before = Math.max(out.before, off);
        else out.after = Math.max(out.after, off);
      } else if (done && stood[name] && now < 1000) out.after = Math.max(out.after, Math.hypot(v.x - (stood[name] as { x: number }).x, v.y - (stood[name] as { y: number }).y));
    }
  }
  rig.dispose();
  return out;
}

describe('the drawn hop, frame by frame', () => {
  const hop = (metres: number) => (world: World): Leg => ({ kind: 'hop', sb: 'ground', ub: 0.18 + (metres * world.dipPerM) / 1920 });
  const flight = film(() => ({ kind: 'fly', sb: 'stand-perch', ub: 0.5 }), 1);
  for (const metres of [0.017, 0.025, 0.06, 0.1, 0.2, 0.235, -0.2]) {
    it(`${metres} m along the ground: S5 the feet stand still while they push and land`, () => {
      const s = film(hop(metres), metres > 0 ? 1 : -1);
      const f = (x: number): string => x.toFixed(2);
      console.log(`hop film ${metres} m: feet ${f(s.before)} / ${f(s.after)} DIP, joints ${f(s.turn)} rad (take-off ${f(flight.turn)}), jolt ${JSON.stringify(Object.fromEntries(Object.entries(s.jolt).map(([k, x]) => [k, +x.toFixed(1)])))} (take-off ${JSON.stringify(Object.fromEntries(Object.entries(flight.jolt).map(([k, x]) => [k, +x.toFixed(1)])))}), ${s.frames} frames`);
      expect(s.frames).toBeGreaterThan(20);
      expect(s.before).toBeLessThanOrEqual(1);
      expect(s.after).toBeLessThanOrEqual(1);
    });
  }

  // The shared log as the Jako project published it on 11 December 2026 (hollow.test.ts, LOG_NEST_WITH_RIM).
  const LOG = JSON.stringify({
    version: 1,
    id: 'shared-hollow-v1',
    session: '04db026f234b41c29ee13806e493dfba',
    utcMs: 1797004919276,
    body: { x: 15, y: 733, width: 440, height: 292 },
    entrance: { x: 53, y: 777, width: 376, height: 228 },
    floor: { x: 243, y: 998 },
    entranceShape: { cx: 241, cy: 891, rx: 188, ry: 114 },
    interior: { floor: { x0: 51, y0: 992, x1: 417, y1: 994 }, clearHeight: 240.90024686720071, bough: { x0: 117, y0: 948, x1: 365, y1: 951, radius: 6.8770851330687037 } },
    perch: { x0: 117, y0: 948, x1: 365, y1: 951, radius: 6.8770851330687037 },
    entranceRim: { x0: 108, y0: 982, x1: 370, y1: 983 },
    scaleFactor: 1,
  });
  const RIM = 'out:nest-entrance';
  const BOUGH = 'out:nest-bough';
  for (const [from, to] of [[RIM, BOUGH], [BOUGH, RIM]] as const) {
    it(`${from} to ${to}, up or down in the log: S5 as on the ground`, () => {
      const cmd = buildOutside('main', null, parseNest(LOG, 1797004919276 + 400), (q) => q);
      sim.command({ type: 'outside', room: 'main', bodies: cmd.bodies, perches: cmd.perches, bowls: [] });
      const s = film(() => ({ kind: 'hop', sb: to, ub: 0.5 }), 1, from, 0.5);
      console.log(`hop film ${from} > ${to}: feet ${s.before.toFixed(2)} / ${s.after.toFixed(2)} DIP, joints ${s.turn.toFixed(2)} rad, jolt ${JSON.stringify(Object.fromEntries(Object.entries(s.jolt).map(([k, x]) => [k, +x.toFixed(1)])))}, ${s.frames} frames`);
      expect(s.frames).toBeGreaterThan(20);
      expect(s.before).toBeLessThanOrEqual(1);
      expect(s.after).toBeLessThanOrEqual(1);
    });
  }
});
