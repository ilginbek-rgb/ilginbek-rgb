/**
 * What the bird stands on moves under it (23 December 2026). The feet hold the wood and go with it; the body comes
 * after them at the brake's rate; wood that goes farther than the legs reach is gone from under the feet, and the
 * bird comes down as when a branch goes. Bands, written before the code:
 *  a. the body never changes its velocity by more than 10.08 m/s² (50 ms steps): the branch 15/30/60 DIP elsewhere at
 *     one look, or dragged at 300/900/2000 DIP/s, up, down and aside;
 *  b. it never gets deeper into anything solid;
 *  c. a foot that holds is drawn within 1 DIP of the wood, and no leg is drawn longer than the skeleton's;
 *  d. (measured apart, over three seeds) with nothing moving nothing changes;
 *  e. nobody is carried anywhere at once, and a bird that lost its footing stands again within 10 minutes.
 */
import { Bone, BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Uint16BufferAttribute, Vector3 } from 'three';
import { describe, expect, it } from 'vitest';
import type { Brain } from '../../src/core/behaviour/brain';
import { P } from '../../src/core/params';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';
import { beginTravel } from '../../src/core/world/travel';
import type { BodyAt, World } from '../../src/core/world/world';
import type { Leg, Travel } from '../../src/core/world/types';
import { Playback } from '../../src/renderer/overlay/interp';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { SkinSource } from '../../src/renderer/rig';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const BRANCH = { id: 'branch', x0: 1195, y0: 754, x1: 1783, y1: 759 };
const ON = 'out:branch';
const H = 0.05;
const MOST = 10.08;
type Inner = { world: World; brain: Pick<Brain, 'reset'> & { st: { travel: Travel | null }; applyMeta(): void } };
const inner = (sim: Simulation): Inner => sim as unknown as Inner;
const tell = (sim: Simulation, dx: number, dy: number): void => {
  sim.command({ type: 'outside', room: 'main', bodies: [], perches: [{ ...BRANCH, x0: BRANCH.x0 + dx, x1: BRANCH.x1 + dx, y0: BRANCH.y0 + dy, y1: BRANCH.y1 + dy }], bowls: [] });
};
/** A copy of the morning, so that every case starts from the same bird: one that stands on both feet. */
const morning = (() => {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  sim.advanceSim(8.5 * 3600, { coarse: true });
  // 24 Dec 2026 (§304): this morning's bird had its right foot drawn up, and a leg is not stretched back before the
  // other foot has the wood. It stood so for seven minutes; the cases begin once it has put the foot down.
  const feet = inner(sim).world.state.pose;
  for (let i = 0; i < 7200 && (feet.footL.lift > 0.05 || feet.footR.lift > 0.05 || inner(sim).brain.st.travel); i++) sim.advanceSim(0.25);
  return JSON.stringify(sim.getState());
})();
function bird(on = ON, u = 0.4): Simulation {
  const sim = Simulation.restore(JSON.parse(morning), { rooms: ROOMS.map((r) => ({ ...r })), tzOffsetMin: 0 });
  sim.setStrict(true);
  tell(sim, 0, 0);
  const { world, brain } = inner(sim);
  world.placeBird(on, u, 1);
  brain.reset([]);
  brain.applyMeta();
  const onBoth = (): boolean => world.state.pose.footL.lift < 0.05 && world.state.pose.footR.lift < 0.05;
  for (let i = 0; i < 2400 && (i < 20 || sim.snapshot().bird.surfaceId !== on || brain.st.travel || !onBoth()); i++) sim.advanceSim(0.25);
  expect(sim.snapshot().bird.surfaceId).toBe(on);
  expect(onBoth()).toBe(true);
  return sim;
}
/** The way it is on now, from where it stands. */
function send(sim: Simulation, leg: Leg): Travel {
  const { world, brain } = inner(sim);
  const tr = beginTravel(world, [leg], 0, { rng: new Rng(3), onLeg: () => undefined, onLanded: () => undefined });
  if (!tr) throw new Error('no way');
  brain.st.travel = tr;
  brain.applyMeta();
  return tr;
}
/** The body's middle. */
function middle(sim: Simulation): { x: number; y: number } {
  const b = sim.snapshot().bird;
  return { x: b.x + (b.lag?.x ?? 0), y: b.y + (b.lag?.y ?? 0) - (b.mode === 'flying' ? 0 : inner(sim).world.centreHeight) };
}
function bodyAt(sim: Simulation): BodyAt {
  const b = inner(sim).world.state.bird;
  return { x: b.x + (b.lag?.x ?? 0), y: b.y + (b.lag?.y ?? 0), mode: b.mode, on: b.surfaceId };
}
interface Seen { accel: number; at: string; deeper: number; airS: number; off: number; loose: boolean }
/** `n` steps, before each of which `tellAt` may say something. */
function watch(sim: Simulation, n: number, tellAt: (i: number) => void, count: (i: number) => boolean = () => true): Seen {
  const w = inner(sim).world;
  let p = middle(sim);
  let v = { x: 0, y: 0 };
  let air = 0;
  const out: Seen = { accel: 0, at: '', deeper: 0, airS: 0, off: 0, loose: false };
  const rehomes = sim.getStats().rehomes;
  for (let i = 0; i < n; i++) {
    tellAt(i);
    const from = bodyAt(sim);
    // Told, the body is where it was.
    const told = middle(sim);
    out.off = Math.max(out.off, Math.hypot(told.x - p.x, told.y - p.y));
    if (w.state.bird.surfaceId === null) out.loose = true;
    sim.advanceSim(H);
    const to = bodyAt(sim);
    if (from.mode === to.mode && from.on === to.on && w.deeper(from, to)) out.deeper += 1;
    const q = middle(sim);
    const u = { x: (q.x - p.x) / w.dipPerM / H, y: (q.y - p.y) / w.dipPerM / H };
    const a = Math.hypot(u.x - v.x, u.y - v.y) / H;
    if (count(i) && a > out.accel) {
      out.accel = a;
      out.at = `${i} ${w.state.bird.surfaceId ?? 'air'}`;
    }
    p = q;
    v = u;
    air = w.state.bird.surfaceId === null ? air + H : 0;
    out.airS = Math.max(out.airS, air);
  }
  expect(sim.getStats().rehomes).toBe(rehomes);
  return out;
}

describe('schema 27', () => {
  it('is the step from 26 to 27 and adds nothing', () => {
    const step = MIGRATIONS[26]!;
    expect(step.from).toBe(26);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(27);
    const old = { world: { bird: { surfaceId: 'stand-perch' } } };
    expect(step.up(old)).toEqual(old);
  });

  it('a bird saved while its body comes after its feet goes on as the one that was not', () => {
    const never = bird();
    tell(never, 20, 0);
    never.advanceSim(H);
    expect(never.snapshot().bird.lag).toBeDefined();
    const file = parseEnvelope(serializeEnvelope(makeEnvelope(never.getState(), EPOCH + 1)));
    if (!file.ok) throw new Error(file.reasonTr);
    const again = Simulation.restore(file.envelope.state, { rooms: ROOMS.map((r) => ({ ...r })), tzOffsetMin: 0 });
    tell(again, 20, 0);
    tell(never, 20, 0);
    for (let i = 0; i < 20; i++) {
      never.advanceSim(H);
      again.advanceSim(H);
      expect(again.snapshot().bird).toEqual(never.snapshot().bird);
    }
    expect(never.snapshot().bird.lag).toBeUndefined();
  });
});

describe('the branch it stands on is elsewhere at one look', () => {
  // Up 30 and 60 the wood is above the hips, down 30 and 60 and aside 60 below or beside the reach of the legs.
  for (const [dx, dy, holds] of [[0, -15, true], [0, 15, true], [15, 0, true], [-15, 0, true], [30, 0, true], [-30, 0, true], [0, -30, false], [0, -60, false], [0, 30, false], [0, 60, false], [60, 0, false], [-60, 0, false]] as const) {
    it(`by ${dx}, ${dy}: the feet ${holds ? 'hold and the body comes after them' : 'lose it and it comes down'}`, () => {
      const sim = bird();
      const s = watch(sim, 60, (i) => {
        if (i === 0) tell(sim, dx, dy);
      });
      console.log(`${dx},${dy}: ${s.accel.toFixed(2)} m/s² (${s.at}), in the air ${s.airS.toFixed(2)} s`);
      expect(s.off).toBeLessThan(1e-6);
      expect(s.loose).toBe(!holds);
      expect(s.accel).toBeLessThanOrEqual(MOST);
      expect(s.deeper).toBe(0);
      expect(s.airS).toBeLessThan(600);
      if (!holds) return;
      const b = sim.snapshot().bird;
      expect(b.lag).toBeUndefined();
    });
  }

  it('there and back again at the next look, the body turns round no harder', () => {
    for (const [dx, dy] of [[0, 15], [0, -15], [35, 0]] as const) {
      const sim = bird();
      for (const every of [1, 2, 5]) {
        const s = watch(sim, 40, (i) => {
          if (i % every === 0) tell(sim, i % (2 * every) === 0 ? dx : 0, i % (2 * every) === 0 ? dy : 0);
        });
        expect(s.off).toBeLessThan(1e-6);
        expect(s.accel).toBeLessThanOrEqual(MOST);
      }
    }
  });
});

describe('the branch is dragged', () => {
  for (const speed of [60, 100, 300, 900, 2000]) {
    for (const [ux, uy, name] of [[0, -1, 'up'], [0, 1, 'down'], [1, 0, 'to the right'], [-1, 0, 'to the left']] as const) {
      it(`${speed} DIP/s ${name}`, () => {
        const sim = bird();
        const far = uy < 0 ? 600 : uy > 0 ? 260 : ux > 0 ? 130 : 1100;
        const s = watch(sim, 400, (i) => {
          const way = Math.min(far, speed * H * i);
          if (i % 5 === 0) tell(sim, ux * way, uy * way);
        });
        console.log(`${speed} ${name}: ${s.accel.toFixed(2)} m/s² (${s.at}), in the air ${s.airS.toFixed(2)} s${s.loose ? ', lost its footing' : ''}`);
        expect(s.off).toBeLessThan(1e-6);
        expect(s.accel).toBeLessThanOrEqual(MOST);
        expect(s.deeper).toBe(0);
        expect(s.airS).toBeLessThan(600);
      });
    }
  }
});

describe('on its way as the wood moves', () => {
  it('it walks on along it, as fast, to the same place on it', () => {
    const sim = bird(ON, 0.3);
    const { world, brain } = inner(sim);
    const tr = send(sim, { kind: 'sidestep', sb: ON, ub: 0.6 });
    const s = watch(sim, 400, (i) => {
      if (i === 20 && tr === brain.st.travel) tell(sim, 12, 10);
    }, () => brain.st.travel === tr);
    expect(s.accel).toBeLessThanOrEqual(MOST);
    expect(s.off).toBeLessThan(1e-6);
    const b = world.state.bird;
    const at = world.point(ON, b.u);
    expect(Math.hypot(b.x - at.x, b.y - at.y)).toBeLessThan(1e-6);
  });

  it('crouched for its take-off it flies from where the wood is, once', () => {
    for (const when of [2, 6, 7, 8, 9]) {
      const sim = bird(ON, 0.3);
      const { world } = inner(sim);
      const flights = sim.getStats().flights;
      const tr = send(sim, { kind: 'fly', sb: 'stand-perch', ub: 0.5 });
      const s = watch(sim, 120, (i) => {
        if (i === when && tr.phase === 'preflight') tell(sim, 10, 12);
      });
      console.log(`crouched, told at ${when}: ${s.accel.toFixed(2)} m/s² (${s.at})`);
      expect(s.off).toBeLessThan(1e-6);
      expect(s.accel).toBeLessThanOrEqual(MOST);
      expect(sim.getStats().flights - flights).toBeLessThanOrEqual(1);
      expect(world.state.bird.surfaceId).not.toBeNull();
    }
  });

  it('dragged slowly, it still gets off', () => {
    const sim = bird(ON, 0.3);
    const tr = send(sim, { kind: 'fly', sb: 'stand-perch', ub: 0.5 });
    let left = -1;
    watch(sim, 60, (i) => {
      if (left < 0 && tr.phase !== 'preflight') left = i;
      if (i % 5 === 0) tell(sim, 0, -0.25 * 40 * (i / 5));
    });
    expect(left).toBeGreaterThan(0);
  });

  it('flying to a branch that is elsewhere when it comes down, the body is not put there', () => {
    for (const [dx, dy] of [[20, 0], [0, 15], [0, -10], [0, -40], [0, 60], [100, 0]] as const) {
      const sim = bird();
      // Set down on the ground, clear of everything, and sent off at once.
      inner(sim).world.placeBird('ground', 0.3, 1);
      inner(sim).brain.reset([]);
      const tr = send(sim, { kind: 'fly', sb: ON, ub: 0.3 });
      let told = 0;
      const s = watch(sim, 200, () => {
        if (tr !== inner(sim).brain.st.travel || tr.phase !== 'flare' || tr.t + H < tr.dur) return;
        tell(sim, dx, dy);
        told += 1;
      });
      expect(told).toBeGreaterThan(0);
      console.log(`landing, ${dx},${dy}: ${s.accel.toFixed(2)} m/s² (${s.at}), stands on ${sim.snapshot().bird.surfaceId}`);
      expect(s.accel).toBeLessThanOrEqual(MOST);
      expect(s.deeper).toBe(0);
    }
  });
});

type Legs = 'one foot drawn up' | 'one leg stretched back';
const LEGS: readonly Legs[] = ['one foot drawn up', 'one leg stretched back'];
/** The left leg does not hold the wood: drawn up by the cells of the feet, or stretched back with its wing. The right one does. */
function offTheWood(sim: Simulation, legs: Legs): void {
  const brain = inner(sim).brain as unknown as Pick<Brain, 'feet'> & { startComfort(id: string, fromCells: boolean, side: number): void };
  const pose = (): { legBack: number; footL: { lift: number }; footR: { lift: number } } => inner(sim).world.state.pose;
  if (legs === 'one foot drawn up') {
    brain.feet.stand = () => false;
    brain.feet.lifted = () => [1, 0];
    sim.advanceSim(1);
    expect(pose().footL.lift).toBeGreaterThan(0.9);
  } else {
    brain.startComfort('wingStretch', true, -1);
    sim.advanceSim(1.9);
    expect(pose().legBack).toBeLessThan(-0.9);
  }
  expect(pose().footR.lift).toBeLessThan(0.05);
}

describe('on one leg as the wood moves', () => {
  for (const legs of LEGS) {
    for (const [dx, dy] of [[15, 0], [-30, 0], [0, 15], [0, -15], [60, 0], [0, 60], [0, -60]] as const) {
      it(`${legs}, by ${dx}, ${dy}: the body goes as on two`, () => {
        const both = bird();
        both.advanceSim(legs === 'one foot drawn up' ? 1 : 1.9);
        const one = bird();
        offTheWood(one, legs);
        const go = (sim: Simulation): Seen => watch(sim, 40, (i) => {
          if (i === 0) tell(sim, dx, dy);
        });
        const a = go(both);
        const s = go(one);
        expect(s.loose).toBe(a.loose);
        expect(s.off).toBeLessThan(1e-6);
        expect(s.accel).toBeLessThanOrEqual(MOST);
        expect(s.deeper).toBe(0);
        expect(one.snapshot().bird.lag).toBeUndefined();
        console.log(`${legs} ${dx},${dy}: ${s.accel.toFixed(2)} m/s² (on two ${a.accel.toFixed(2)}), ${s.loose ? 'lost its footing' : 'held'}`);
      });
    }
  }

  it('its leg still back as it sets off: it waits, goes with the wood, and gets where it was going', () => {
    for (const when of [0, 1, 3, 5, 12]) {
      for (const [dx, dy] of [[12, 10], [-12, -10]] as const) {
        const sim = bird(ON, 0.3);
        offTheWood(sim, 'one leg stretched back');
        const { world, brain } = inner(sim);
        const tr = send(sim, { kind: 'sidestep', sb: ON, ub: 0.45 });
        const u0 = world.state.bird.u;
        let early = 0;
        const s = watch(sim, 200, (i) => {
          if (i === when) tell(sim, dx, dy);
          if (Math.abs(world.state.pose.legBack) > P('feet.bearAt') && Math.abs(world.state.bird.u - u0) > 1e-9) early += 1;
        }, () => brain.st.travel === tr);
        expect(early).toBe(0);
        expect(s.off).toBeLessThan(1e-6);
        expect(s.accel).toBeLessThanOrEqual(MOST);
        expect(s.deeper).toBe(0);
        expect(brain.st.travel).not.toBe(tr);
      }
    }
  });
});

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  return { geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => geometry.dispose() } as SkinSource;
}

describe('as it is drawn', () => {
  const FRAME_MS = 1000 / 60;
  const HOST_MS = 62.3;
  const moves = [[0, -15], [0, 15], [0, 24], [15, 0], [30, 0], [-30, 0], [44, 0]] as const;
  for (const [dx, dy, legs] of [...moves.map(([x, y]) => [x, y, null] as const), ...LEGS.flatMap((l) => [[0, -15, l], [0, 15, l], [30, 0, l], [-30, 0, l]] as const)]) {
    it(`the branch by ${dx}, ${dy}${legs === null ? '' : `, ${legs}`}: a foot stays within 1 DIP of the wood`, () => {
      const sim = bird();
      if (legs !== null) offTheWood(sim, legs);
      const w = inner(sim).world;
      // It does nothing of itself meanwhile (a foot lifted to scratch is no foot that holds).
      const rig = createPlaceholderRig();
      rig.attachSkin(emptySkin());
      const play = new Playback();
      const at = new Vector3();
      const place = (name: string): { x: number; y: number } => {
        at.setFromMatrixPosition((rig.bone(name) as Bone).matrixWorld);
        return { x: at.x, y: -at.y };
      };
      const rest: Record<string, { x: number; y: number }> = {};
      let toldTick = Number.POSITIVE_INFINITY;
      let next = 0;
      let gap = 0;
      let long = 0;
      let jump = 0;
      let last: { x: number; y: number } | null = null;
      for (let now = 0; now < (legs === null ? 1400 : 900); now += FRAME_MS) {
        while (next <= now) {
          if (toldTick === Number.POSITIVE_INFINITY && next > (legs === null ? 600 : 250)) {
            tell(sim, dx, dy);
            toldTick = sim.snapshot().tick;
          }
          sim.advance(HOST_MS);
          const s = sim.snapshot();
          play.push(s.bird, s.tick, next);
          next += HOST_MS;
        }
        const s = sim.snapshot();
        const shown = play.at(now) ?? s.bird;
        rig.setPerchRadius(0);
        rig.update(legs !== null ? shown : { ...shown, pose: { ...shown.pose, footL: { grip: 1, lift: 0, reach: 0 }, footR: { grip: 1, lift: 0, reach: 0 } } }, s.appearance, FRAME_MS / 1000);
        rig.object3d.updateWorldMatrix(true, true);
        const t = play.timeAt(now);
        const hips = place('pelvis');
        if (last) jump = Math.max(jump, Math.hypot(hips.x - last.x, hips.y - last.y));
        last = hips;
        for (const side of ['L', 'R'] as const) {
          const foot = place(`foot${side}`);
          const hip = place(`thigh${side}`);
          long = Math.max(long, Math.hypot(foot.x - hip.x, foot.y - hip.y));
          if (t === null || t <= toldTick * H * 1000) {
            rest[side] = foot;
            continue;
          }
          // The first step after the look is the one in which the feet go over with the wood.
          if (t < (toldTick + 1) * H * 1000) continue;
          if (legs !== null && side === 'L') continue;
          const stood = rest[side] as { x: number; y: number };
          gap = Math.max(gap, Math.hypot(foot.x - stood.x - dx, foot.y - stood.y - dy));
        }
      }
      rig.dispose();
      console.log(`drawn ${dx},${dy}${legs === null ? '' : ` ${legs}`}: foot off the wood ${gap.toFixed(2)} DIP, leg ${(long / w.lengthDip).toFixed(3)} lengths, hips ${jump.toFixed(1)} DIP a frame`);
      expect(gap).toBeLessThanOrEqual(1);
      expect(long).toBeLessThanOrEqual(0.281 * w.lengthDip);
      expect(P('hop.legReachLen')).toBeLessThan(0.281);
    });
  }
});
