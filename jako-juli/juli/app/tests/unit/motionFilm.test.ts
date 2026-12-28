/**
 * The bird filmed frame by frame the way the desktop draws it: snapshots arriving at the main
 * loop's real rhythm (asked for 50 ms, 62.3 ms on the bird's machine, so that a snapshot holds
 * one tick or two), frames at 60 a second, the scene's playback and the skeleton's own
 * smoothing. Measured is what a viewer sees as a jerk: how much the step of a drawn point
 * changes from one frame to the next, and how far a joint turns in one frame.
 *
 * The bands are regression guards set on 10 Dec 2026 from four birds (seeds 51, 7, 123, 2024,
 * two hours each): measured then / before the work, in the comments beside them.
 *
 * Which stretch is filmed (17 Dec 2026; what is measured and the bands did not change, only what
 * the film covers): until then the stretch was chosen from a coarse run of the bird's first 20
 * hours, a run that is not the one filmed. The filmed run steps finely, and the two part ways: a
 * stretch with 8 flights in the coarse run had 2 in the filmed one (seed 7), and whether the film
 * held flights at all was luck (seed 2024 in the unchanged code: 147 flying frames). Now the
 * coarse run only orders the stretches (most flights first, the earliest of equals); a stretch is
 * filmed and taken only if the filmed run itself has flights and a walk in it (the content the
 * test asks for), else the next one is filmed, up to `TRIES` of them.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Quaternion, Uint16BufferAttribute, Vector3 } from 'three';
import type { Bone } from 'three';
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import { Playback } from '../../src/renderer/overlay/interp';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { SkinSource } from '../../src/renderer/rig';
import { DIM } from '../../src/renderer/rig/skeleton';

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const EPOCH = Date.UTC(2026, 11, 1);
const HOST_MS = 62.3;
const FRAME_MS = 1000 / 60;

const GROUPS: Record<string, string[]> = {
  body: ['pelvis', 'spine'],
  neck: ['neck1', 'neck2', 'neck3', 'head'],
  legs: ['thighL', 'shankL', 'tarsusL', 'footL', 'thighR', 'shankR', 'tarsusR', 'footR'],
  wings: ['shoulderL', 'elbowL', 'wristL', 'shoulderR', 'elbowR', 'wristR'],
  tail: ['tailBase'],
};
const POINTS = ['pelvis', 'head', 'beak', 'footL', 'footR'] as const;

/** The skeleton asks for a skin before it poses the model's own joints; one triangle will do. */
function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  const material = new MeshStandardMaterial();
  const feathers = new MeshStandardMaterial();
  return {
    geometry,
    material,
    feathers,
    dispose: () => {
      geometry.dispose();
      material.dispose();
      feathers.dispose();
    },
  } as SkinSource;
}

interface Film {
  /** Largest change of a point's step from one frame to the next, DIP. */
  jolt: Record<(typeof POINTS)[number], number>;
  /** Largest turn of a joint in one frame, rad, per group of joints. */
  turn: Record<string, number>;
  /** Of two neighbouring frame steps of the flying bird, the larger over the smaller: its 90th percentile. */
  flightSpeedRatioP90: number;
  flightFrames: number;
  groundFrames: number;
}

const SLOT_S = 360;
const born = (seed: number): Simulation => {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  return sim;
};

/** Stretches filmed at most before the test gives up on finding one with flights and a walk in it. */
const TRIES = 8;

/**
 * The stretches the film may start at, by a fixed rule and not picked by hand (16 Dec 2026, test
 * setup; 17 Dec 2026, ordered instead of one): of the first 20 hours of life, lived in coarse steps
 * of 6 minutes, the stretches of `minutes` ordered by their flights in that run, most first and the
 * earliest of equals. Each is how many 6-minute steps lie before it.
 */
function stretches(seed: number, minutes: number): number[] {
  const sim = born(seed);
  const flights: number[] = [];
  for (let k = 0; k < (20 * 3600) / SLOT_S; k++) {
    const before = sim.getStats().flights;
    sim.advanceSim(SLOT_S, { coarse: true });
    flights.push(sim.getStats().flights - before);
  }
  const span = Math.round((minutes * 60) / SLOT_S);
  const order: { k: number; n: number }[] = [];
  for (let k = 0; k + span <= flights.length; k++) {
    let n = 0;
    for (let j = k; j < k + span; j++) n += flights[j] as number;
    order.push({ k, n });
  }
  order.sort((a, b) => b.n - a.n || a.k - b.k);
  return order.map((o) => o.k);
}

/** The film of the first stretch (in the order above) whose filmed run has flights and a walk in it. */
function filmed(seed: number, minutes: number): Film {
  let f: Film | null = null;
  for (const start of stretches(seed, minutes).slice(0, TRIES)) {
    f = film(seed, minutes, start);
    if (f.flightFrames > 150 && f.groundFrames > 300) break;
  }
  return f as Film;
}

function film(seed: number, minutes: number, start: number): Film {
  const sim = born(seed);
  for (let k = 0; k < start; k++) sim.advanceSim(SLOT_S, { coarse: true });
  console.log(`motion film starts ${((start * SLOT_S) / 3600).toFixed(1)} h after birth`);
  const rig = createPlaceholderRig();
  rig.attachSkin(emptySkin());
  const bone = (name: string): Bone => {
    const b = rig.bone(name);
    if (!b) throw new Error(`no bone ${name}`);
    return b as Bone;
  };
  const pointBones = { pelvis: bone('pelvis'), head: bone('head'), beak: bone('head'), footL: bone('footL'), footR: bone('footR') };
  const joints = Object.entries(GROUPS).map(([group, names]) => ({ group, parts: names.map((n) => ({ b: bone(n), last: new Quaternion(), has: false })) }));
  const playback = new Playback();
  const v = new Vector3();
  const last: Record<string, { x: number; y: number; d: number } | undefined> = {};
  const out: Film = { jolt: { pelvis: 0, head: 0, beak: 0, footL: 0, footR: 0 }, turn: {}, flightSpeedRatioP90: 0, flightFrames: 0, groundFrames: 0 };
  for (const g of Object.keys(GROUPS)) out.turn[g] = 0;
  const ratios: number[] = [];
  let flown = 0;
  let rootLast: { x: number; y: number; d: number } | null = null;
  let snapshot = sim.snapshot();
  let nextHost = 0;
  let lastFrame = -1;
  for (let now = 0; now < minutes * 60_000; now += FRAME_MS) {
    while (nextHost <= now) {
      sim.advance(HOST_MS);
      snapshot = sim.snapshot();
      playback.push(snapshot.bird, snapshot.tick, nextHost);
      nextHost += HOST_MS;
    }
    const dtS = lastFrame >= 0 ? (now - lastFrame) / 1000 : 0;
    lastFrame = now;
    const bird = playback.at(now) ?? snapshot.bird;
    const surface = bird.surfaceId ? snapshot.surfaces.find((f) => f.id === bird.surfaceId) : undefined;
    rig.setPerchRadius(surface ? surface.radiusDip : 0);
    rig.update(bird, snapshot.appearance, dtS);
    rig.object3d.updateWorldMatrix(true, true);
    if (bird.mode === 'flying') out.flightFrames += 1;
    if (bird.mode === 'ground') out.groundFrames += 1;
    for (const name of POINTS) {
      if (name === 'beak') v.copy(DIM.beakTip).applyMatrix4(pointBones.beak.matrixWorld);
      else v.setFromMatrixPosition(pointBones[name].matrixWorld);
      const was = last[name];
      const d = was ? Math.hypot(v.x - was.x, v.y - was.y) : -1;
      if (was && was.d >= 0) out.jolt[name] = Math.max(out.jolt[name], Math.abs(d - was.d));
      last[name] = { x: v.x, y: v.y, d };
    }
    for (const { group, parts } of joints) {
      for (const part of parts) {
        if (part.has) out.turn[group] = Math.max(out.turn[group] as number, part.last.angleTo(part.b.quaternion));
        part.last.copy(part.b.quaternion);
        part.has = true;
      }
    }
    // Evenness of the flying bird's speed, on the root (the core's own point).
    const root = rig.object3d.position;
    flown = bird.mode === 'flying' ? flown + 1 : 0;
    const d: number = rootLast ? Math.hypot(root.x - rootLast.x, root.y - rootLast.y) : -1;
    if (flown >= 3 && rootLast && rootLast.d >= 0 && Math.max(d, rootLast.d) > 1) ratios.push(Math.max(d, rootLast.d) / Math.max(0.05, Math.min(d, rootLast.d)));
    rootLast = { x: root.x, y: root.y, d };
  }
  rig.dispose();
  ratios.sort((a, b) => a - b);
  out.flightSpeedRatioP90 = ratios.length ? (ratios[Math.floor(0.9 * ratios.length)] as number) : 0;
  return out;
}

describe('the drawn bird, frame by frame', () => {
  it('moves without jerks through 36 minutes of perching, flying, landing and walking (seed 51)', () => {
    const f = filmed(51, 36);
    console.log(`motion film: ${JSON.stringify(f, (_k, x: unknown) => (typeof x === 'number' ? Math.round(x * 100) / 100 : x))}`);
    // The stretch has what is measured: flights and a walk on the ground.
    expect(f.flightFrames).toBeGreaterThan(150);
    expect(f.groundFrames).toBeGreaterThan(300);
    // Change of a point's step from one frame to the next, DIP (the bird is 205 long).
    expect(f.jolt.pelvis).toBeLessThan(12); // 9.3 over the four birds; 14.4 before
    expect(f.jolt.head).toBeLessThan(12); // 9.4; before, 179 frames over 8
    expect(f.jolt.beak).toBeLessThan(13); // 9.4; 26.6 before
    expect(f.jolt.footL).toBeLessThan(13); // 9.3; 25 before
    expect(f.jolt.footR).toBeLessThan(13);
    // Turn of a joint in one frame, rad.
    expect(f.turn.body).toBeLessThan(0.25); // 0.17; 0.74 before (every landing)
    expect(f.turn.neck).toBeLessThan(0.25); // 0.19; 0.23 before
    expect(f.turn.legs).toBeLessThan(0.7); // 0.49; 3.12 before (joints turning right round)
    expect(f.turn.wings).toBeLessThan(0.8); // 0.65; 0.94 before
    expect(f.turn.tail).toBeLessThan(0.15); // 0.08; 0.12 before
    // The speed of the flying bird: 1.31 over the four birds; 1.63 before (a pulse at 4 Hz).
    expect(f.flightSpeedRatioP90).toBeLessThan(1.45);
  }, 900_000);
});
