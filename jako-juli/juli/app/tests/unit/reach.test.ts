/**
 * The beak goes where the food and the water are: the core gives the point in the bowl
 * (`bird.reach`), the rig brings the tip of the beak to it, and the head enters the bowl from
 * above instead of passing through its wall.
 */
import * as fs from 'node:fs';
import * as path from 'node:path';
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Uint16BufferAttribute, Vector3 } from 'three';
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { BeakReach, BirdKinematics, PoseChannels, Prop, Snapshot } from '../../src/core/types';
import { cupInnerHalf, cupSurfaceDepth, foodHeapAt, foodHeapHeight } from '../../src/core/world/cup';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { beakTipAt, REACH_HEAD_PITCH, solveBeak } from '../../src/renderer/rig/pose';
import type { BeakChain, BeakStance } from '../../src/renderer/rig/pose';
import { DIM } from '../../src/renderer/rig/skeleton';
import { readGlb } from '../../src/renderer/rig/glb';
import { MODEL, SKIN_BONES, buildSkinGeometry, readBakedBody } from '../../src/renderer/rig/modelSkin';

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const EPOCH = Date.UTC(2026, 11, 1);
const L = 205;
const STEP = 1 / 60;

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: L });
  // The record starts at midnight, with the bird asleep: on to nine in the morning.
  sim.advanceSim(9 * 3600, { coarse: true });
  return sim;
}

/** Where in a bowl the beak comes down (§123): beakDownAheadLen ahead of the feet, kept inside what is in the bowl (`depth` of its bed under the rim; food: from the reach point itself). */
function downIn(s: Snapshot, bowl: Prop, depth?: number): number {
  const rimY = bowl.y - bowl.heightDip;
  const bed = depth ?? Math.max(0, (s.bird.reach as BeakReach).y - rimY);
  // The bed of food lies under the dome; its depth under the rim is that of the level surface.
  const inner = cupInnerHalf(bowl.widthDip / 2, bowl.heightDip, depth ?? bedDepth(bowl, bed));
  const down = s.bird.x + s.bird.facing * P('world.beakDownAheadLen') * L;
  return Math.min(bowl.x + inner, Math.max(bowl.x - inner, down));
}

/** Depth of the level bed of food under the rim, from the fill of the food bowl. */
function bedDepth(bowl: Prop, fallback: number): number {
  const grams = (bowl.food ?? []).reduce((a, f) => a + f.grams, 0);
  if (!(grams > 0)) return fallback;
  return cupSurfaceDepth(bowl.heightDip, Math.min(1, grams / P('world.foodCapacityG')));
}

/**
 * Half the thickness of the tip of the beak, DIP, measured on the model (bind pose): the part of
 * the beak that goes under the water (beakDipLen from the tip, along the line from the eye to the
 * tip), its extent across that line in the side view, halved. The tip is the point of the head
 * farthest from the eye, below and ahead of it. 18 Dec 2026: 2.95 DIP.
 */
function beakTipHalfThickness(): number {
  const root = path.resolve('assets', 'models');
  const glb = readGlb(new Uint8Array(fs.readFileSync(path.join(root, 'african-grey.glb'))));
  const baked = readBakedBody(new Uint8Array(fs.readFileSync(path.join(root, 'african-grey-baked.bin'))));
  const { geometry } = buildSkinGeometry(glb, baked);
  const pos = geometry.getAttribute('position');
  const idx = geometry.getAttribute('skinIndex');
  const wt = geometry.getAttribute('skinWeight');
  const head = SKIN_BONES.indexOf('head');
  const dip = MODEL.scale * L;
  const [ex, ey] = MODEL.eye;
  const pts: Array<[number, number]> = [];
  for (let i = 0; i < pos.count; i++) {
    let w = 0;
    for (let k = 0; k < 4; k++) if (idx.getComponent(i, k) === head) w += wt.getComponent(i, k);
    if (w > 0.99) pts.push([pos.getX(i), pos.getY(i)]);
  }
  let tip: [number, number] = [ex, ey];
  for (const p of pts) if (p[0] > ex && p[1] < ey && Math.hypot(p[0] - ex, p[1] - ey) > Math.hypot(tip[0] - ex, tip[1] - ey)) tip = p;
  const len = Math.hypot(tip[0] - ex, tip[1] - ey);
  const ux = (tip[0] - ex) / len;
  const uy = (tip[1] - ey) / len;
  const across = pts
    .filter((p) => {
      const back = ((tip[0] - p[0]) * ux + (tip[1] - p[1]) * uy) * dip;
      return back >= -0.01 && back <= P('world.beakDipLen') * L;
    })
    .map((p) => (-p[0] * uy + p[1] * ux) * dip);
  return (Math.max(...across) - Math.min(...across)) / 2;
}

function cup(s: Snapshot, kind: 'foodCup' | 'waterCup'): Prop {
  const p = s.props.find((q) => q.kind === kind);
  if (!p) throw new Error(`no ${kind}`);
  return p;
}

/** Fine steps until the bird does what the label says, at most `maxS` seconds. */
function seek(sim: Simulation, label: string, maxS: number): boolean {
  for (let t = 0; t < maxS; t += 1) {
    if (sim.snapshot().behaviour.labelTr === label && sim.snapshot().bird.reach) return true;
    sim.advanceSim(1, { coarse: true });
  }
  return false;
}

/**
 * On to the beginning of a meal: a meal the bird is in the middle of ends first, and the next one is
 * met as it begins. `seek` looks once a second and only while a reach is on; it can come in while the
 * bird chews, and one pellet can take longer than the half minute looked at below (seed 51 since
 * 22 Dec 2026: the next reach came after 34.4 s; §223).
 */
function mealStart(sim: Simulation, maxS: number): boolean {
  const eats = (): boolean => sim.snapshot().behaviour.labelTr === 'yem işleme';
  let t = 0;
  for (; t < maxS && eats(); t += 0.25) sim.advanceSim(0.25);
  for (; t < maxS && !eats(); t += 0.25) sim.advanceSim(0.25);
  return eats();
}

describe('what is in a bowl, as geometry', () => {
  it('the surface rises with the fill and stays inside the bowl', () => {
    const h = 24.6;
    let last = Infinity;
    for (let f = 0; f <= 1.0001; f += 0.1) {
      const d = cupSurfaceDepth(h, f);
      expect(d).toBeLessThan(last);
      expect(d).toBeGreaterThan(0);
      expect(d).toBeLessThan(h);
      last = d;
    }
    expect(cupSurfaceDepth(h, -1)).toBe(cupSurfaceDepth(h, 0));
    expect(cupSurfaceDepth(h, 7)).toBe(cupSurfaceDepth(h, 1));
  });

  it('the heap of food grows with the fill and is a small part of the bowl', () => {
    const h = 24.6;
    expect(foodHeapHeight(h, 1)).toBeGreaterThan(foodHeapHeight(h, 0.2));
    expect(foodHeapHeight(h, 1)).toBeLessThan(h * 0.3);
    expect(foodHeapHeight(h, 0)).toBeGreaterThan(0);
  });
});

describe('the core says where the beak goes', () => {
  it('eating: the point is the top of the food in the bowl where the beak comes down, and the beak gets there', () => {
    const sim = newSim();
    sim.command({ type: 'emptyFoodCup' });
    sim.command({ type: 'addFood', foodId: 'pellet', grams: 30 });
    expect(mealStart(sim, 12 * 3600)).toBe(true);
    const seen: BeakReach[] = [];
    let leanMax = 0;
    for (let i = 0; i < 60 * 30; i++) {
      sim.advanceSim(STEP);
      const s = sim.snapshot();
      if (s.behaviour.labelTr !== 'yem işleme' || !s.bird.reach) continue;
      seen.push(s.bird.reach);
      leanMax = Math.max(leanMax, s.bird.pose.lean);
      const food = cup(s, 'foodCup');
      const rimY = food.y - food.heightDip;
      // Inside the bowl, as near as it goes to beakDownAheadLen ahead of the feet (18 Dec 2026, §123).
      expect(s.bird.reach.x).toBeCloseTo(downIn(s, food), 6);
      // Under the rim, above the bottom.
      expect(s.bird.reach.y).toBeGreaterThan(rimY);
      expect(s.bird.reach.y).toBeLessThan(food.y);
      expect(s.bird.reach.k).toBeGreaterThanOrEqual(0);
      expect(s.bird.reach.k).toBeLessThanOrEqual(1);
      // The bird stands at the bowl, turned to it.
      expect((food.x - s.bird.x) * s.bird.facing).toBeGreaterThan(0);
      expect(Math.abs(food.x - s.bird.x)).toBeLessThan(P('world.beakReachMaxLen') * L);
    }
    expect(seen.length).toBeGreaterThan(100);
    expect(Math.max(...seen.map((r) => r.k))).toBeGreaterThan(0.99);
    expect(Math.min(...seen.map((r) => r.k))).toBe(0);
    // With a point to go to, the pose does not lean by itself (that put the head through the bowl).
    expect(leanMax).toBe(0);
  });

  it('drinking: the point is just under the surface of the water in the water bowl, where the beak comes down', () => {
    const sim = newSim();
    expect(seek(sim, 'su içme', 12 * 3600)).toBe(true);
    let n = 0;
    for (let i = 0; i < 60 * 12; i++) {
      sim.advanceSim(STEP);
      const s = sim.snapshot();
      if (s.behaviour.labelTr !== 'su içme' || !s.bird.reach) continue;
      n++;
      const water = cup(s, 'waterCup');
      const rimY = water.y - water.heightDip;
      const fill = (water.waterMl ?? 0) / (water.waterCapacityMl ?? 1);
      const surface = rimY + cupSurfaceDepth(water.heightDip, fill);
      // By the width where the water is taken, a little under its surface (§170; it matters only when the wall is in the way).
      expect(s.bird.reach.x).toBeCloseTo(downIn(s, water, surface - rimY + P('world.beakDipLen') * L), 6);
      expect(s.bird.reach.y - surface).toBeCloseTo(P('world.beakDipLen') * L, 6);
      expect(s.bird.reach.y).toBeLessThan(water.y);
    }
    expect(n).toBeGreaterThan(30);
  });

  it('no point is given to a bird that is not standing at the bowl', () => {
    const sim = newSim();
    let withReach = 0;
    let wrong = 0;
    for (let i = 0; i < 6 * 3600; i++) {
      sim.advanceSim(1, { coarse: true });
      const s = sim.snapshot();
      if (!s.bird.reach) continue;
      withReach++;
      // Since 11 Dec 2026 the beak touch of a curious bird (explore) is aimed too, at what is
      // really in front of it: standing, and within the reach of its beak.
      if (s.behaviour.id === 'explore') {
        const ahead = (s.bird.reach.x - s.bird.x) * s.bird.facing;
        if ((s.bird.mode !== 'perched' && s.bird.mode !== 'ground') || ahead <= 0 || ahead > P('world.beakReachMaxLen') * L + 1e-6) wrong++;
      } else if (s.bird.mode !== 'perched' || (s.behaviour.id !== 'eat' && s.behaviour.id !== 'drink')) wrong++;
    }
    expect(withReach).toBeGreaterThan(0);
    expect(wrong).toBe(0);
  });

  it('the same seed gives the same points', () => {
    const run = (): string => {
      const sim = newSim(7);
      const out: string[] = [];
      for (let i = 0; i < 3 * 3600; i++) {
        sim.advanceSim(1, { coarse: true });
        const r = sim.snapshot().bird.reach;
        if (r) out.push(`${i}:${r.x.toFixed(3)}:${r.y.toFixed(3)}:${r.k.toFixed(4)}`);
      }
      return out.join('|');
    };
    const a = run();
    expect(a.length).toBeGreaterThan(0);
    expect(run()).toBe(a);
  });
});

/* ------------------------------------------------------------------ */

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 1, moulting: false, plumageCare: 1, scale: 1 };

function pose(patch: Partial<PoseChannels> = {}): PoseChannels {
  return {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...patch,
  };
}

/** The bird of the desktop: 205 DIP long, on its perch at the place it eats from, the bowl to its left. */
const PERCH_Y = 942;
const BIRD_X = 848;
const BOWL = { x: BIRD_X - 0.37 * L, rimY: PERCH_Y - 0.043 * L, h: 0.12 * L, R: 0.15 * L };

function kin(reach: BeakReach | undefined, p: Partial<PoseChannels> = {}, facing: 1 | -1 = -1): BirdKinematics {
  return { room: 'a', x: BIRD_X, y: PERCH_Y, facing, mode: 'perched', surfaceId: 'perch', lengthDip: L, pose: pose(p), ...(reach ? { reach } : {}) };
}

function tip(rig: PlaceholderBirdRig): Vector3 {
  rig.object3d.updateWorldMatrix(true, true);
  const head = rig.bone('head');
  if (!head) throw new Error('no head');
  return DIM.beakTip.clone().applyMatrix4(head.matrixWorld);
}

function settle(rig: PlaceholderBirdRig, k: BirdKinematics, seconds = 2): void {
  for (let t = 0; t < seconds; t += STEP) rig.update(k, APPEARANCE, STEP);
}

/**
 * A skin with nothing to draw. Attaching it moves the joints of the neck and the head to where
 * the model of the living bird has them, and that is the bird whose beak has to reach its bowls
 * (the code-built stand-in has a shorter reach and never stands at them on the desktop).
 */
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
  };
}

function rigAtBowl(): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  rig.attachSkin(emptySkin());
  rig.setPerchRadius(0.045 * L);
  rig.update(kin(undefined), APPEARANCE, 0);
  return rig;
}

describe('the rig brings the tip of the beak to the point', () => {
  // The point the core gives (§123, 18 Dec 2026): the top of the food where the beak comes down,
  // beakDownAheadLen ahead of the feet, kept inside the bowl.
  const foodAt = (fill: number): { x: number; y: number } => {
    const depth = cupSurfaceDepth(BOWL.h, fill);
    const inner = cupInnerHalf(BOWL.R, BOWL.h, depth);
    const x = Math.min(BOWL.x + inner, Math.max(BOWL.x - inner, BIRD_X - P('world.beakDownAheadLen') * L));
    const heap = fill > 0 ? foodHeapHeight(BOWL.h, fill) : 0;
    return { x, y: BOWL.rimY + depth - foodHeapAt(heap, inner > 0 ? Math.abs(x - BOWL.x) / inner : 0) };
  };

  it('arrives within a pixel for every fill of the bowl, from either side', () => {
    for (const facing of [-1, 1] as const) {
      for (const fill of [0, 0.25, 0.5, 0.75, 1]) {
        const at = foodAt(fill);
        const x = facing === -1 ? at.x : 2 * BIRD_X - at.x;
        const rig = rigAtBowl();
        settle(rig, kin({ x, y: at.y, k: 1 }, {}, facing));
        const t = tip(rig);
        expect(Math.hypot(t.x - x, -t.y - at.y), `fill ${fill} facing ${facing}`).toBeLessThan(1);
        rig.dispose();
      }
    }
  });

  it('the head comes down from above: over the bowl, the beak pointing down into it', () => {
    const at = foodAt(0.5);
    const rig = rigAtBowl();
    settle(rig, kin({ x: at.x, y: at.y, k: 1 }));
    rig.object3d.updateWorldMatrix(true, true);
    const head = rig.bone('head');
    if (!head) throw new Error('no head');
    const skull = new Vector3().setFromMatrixPosition(head.matrixWorld);
    const t = tip(rig);
    // The joint of the skull is above the rim and inside the mouth of the bowl; the tip is below the rim.
    expect(-skull.y).toBeLessThan(BOWL.rimY - 0.05 * L);
    expect(Math.abs(skull.x - BOWL.x)).toBeLessThan(BOWL.R);
    expect(-t.y).toBeGreaterThan(BOWL.rimY);
    // The beak points more down than forward.
    const beak = t.clone().sub(skull);
    expect(-beak.y).toBeGreaterThan(Math.abs(beak.x));
    // Near profile: the tip lies in the bowl in depth as well.
    expect(Math.abs(t.z)).toBeLessThan(BOWL.R * 0.5);
    rig.dispose();
  });

  it('on the way down the tip never passes through the wall of the bowl', () => {
    const at = foodAt(0.5);
    const rig = rigAtBowl();
    settle(rig, kin({ x: at.x, y: at.y, k: 0 }));
    let worst = Infinity;
    let jump = 0;
    let last = tip(rig);
    const frames = 90;
    for (let pass = 0; pass < 2; pass++) {
      for (let i = 0; i <= frames; i++) {
        const k = pass === 0 ? i / frames : 1 - i / frames;
        rig.update(kin({ x: at.x, y: at.y, k }), APPEARANCE, STEP);
        const t = tip(rig);
        jump = Math.max(jump, t.distanceTo(last));
        last = t;
        // Below the rim the tip has to be inside the bowl, clear of its inner wall at that depth.
        if (-t.y > BOWL.rimY) worst = Math.min(worst, cupInnerHalf(BOWL.R, BOWL.h, -t.y - BOWL.rimY) - Math.abs(t.x - BOWL.x));
      }
    }
    // At least half the thickness of the beak's tip between the tip and the wall (changed on
    // 18 Dec 2026, §126, after the result: the test asked for half the mouth's radius from the
    // middle of the bowl, from when the core's point was the middle; since §123 the point lies
    // inside the bowl beakDownAheadLen ahead of the feet, and the band now says what it was for).
    expect(worst).toBeGreaterThan(beakTipHalfThickness());
    // No frame moves the beak by more than a few pixels.
    expect(jump).toBeLessThan(0.05 * L);
    rig.dispose();
  });

  it('in depth too the tip goes into the bowl: in its mouth, not in front of its front wall or behind its back wall', () => {
    for (const fill of [0.1, 0.5, 1]) {
      const at = foodAt(fill);
      const rig = rigAtBowl();
      settle(rig, kin({ x: at.x, y: at.y, k: 1 }));
      const t = tip(rig);
      // The bowl stands on the plane of the perch (z = 0); its mouth reaches R towards the viewer and away.
      // Measured 11 Dec 2026: 9.15 DIP towards the viewer (the body is turned 0.12 rad to the bowl), R = 30.75.
      expect(Math.abs(t.z)).toBeLessThan(0.5 * BOWL.R);
      rig.dispose();
    }
  });

  it('from the side the beak gets to another bird in front: its head, its shoulder', () => {
    // Facing left (-1): points in front, at the height of another bird's head and of its shoulder.
    // The band the core sends a side touch to (world.beakSideReachLen, world.beakSideUpMin/MaxLen).
    for (const [ahead, up] of [[0.35, 0.5], [0.4, 0.5], [0.2, 0.55], [0.4, 0.6], [0.25, 0.6]] as const) {
      const rig = rigAtBowl();
      const at = { x: BIRD_X - ahead * L, y: PERCH_Y - up * L };
      settle(rig, kin({ x: at.x, y: at.y, k: 1, from: 'side' }));
      const t = tip(rig);
      const miss = Math.hypot(t.x - at.x, -t.y - at.y);
      expect(miss).toBeLessThan(0.02 * L);
      rig.dispose();
    }
  });

  it('turned to the bowl but not reaching (k = 0) the head is up, well above the bowl', () => {
    const at = foodAt(0.5);
    const rig = rigAtBowl();
    settle(rig, kin({ x: at.x, y: at.y, k: 0 }));
    const t = tip(rig);
    expect(BOWL.rimY - -t.y).toBeGreaterThan(0.25 * L);
    rig.dispose();
  });

  it('as the reach grows the head moves on smoothly: no jump from one answer of the neck to another', () => {
    // The drinking film of 16 Dec 2026: the drawn head jumped 30-60 DIP between two frames while
    // the core's reach grew evenly. Points: the food, a little beyond the bowl, well out of reach.
    const points = [foodAt(0.5), { x: BOWL.x - 0.08 * L, y: PERCH_Y + 0.02 * L }, { x: BIRD_X - 0.8 * L, y: PERCH_Y + 0.1 * L }];
    for (const at of points) {
      for (const headPitch of [0, 0.4]) {
        const rig = rigAtBowl();
        const head = rig.bone('head');
        if (!head) throw new Error('no head');
        let last: Vector3 | null = null;
        let jump = 0;
        for (let k = 0; k <= 1.0001; k += 0.025) {
          settle(rig, kin({ x: at.x, y: at.y, k }, { headPitch }), 1);
          rig.object3d.updateWorldMatrix(true, true);
          const now = new Vector3().setFromMatrixPosition(head.matrixWorld);
          if (last) jump = Math.max(jump, now.distanceTo(last));
          last = now;
        }
        // A fortieth of the whole reach moves the head a few DIP at most.
        expect(jump, `point ${at.x.toFixed(0)},${at.y.toFixed(0)} headPitch ${headPitch}`).toBeLessThan(4);
        rig.dispose();
      }
    }
  });

  it('a point out of reach bends the body as far as it goes and nothing breaks', () => {
    const rig = rigAtBowl();
    settle(rig, kin({ x: BIRD_X - 3 * L, y: PERCH_Y + 2 * L, k: 1 }));
    rig.object3d.updateWorldMatrix(true, true);
    let finite = true;
    rig.object3d.traverse((o) => {
      for (const v of o.matrixWorld.elements) if (!Number.isFinite(v)) finite = false;
    });
    expect(finite).toBe(true);
    rig.dispose();
  });
});

describe('the reach arithmetic', () => {
  const chain: BeakChain = {
    hipMid: [DIM.hip.x, DIM.hip.y],
    centre: [DIM.centre.x, DIM.centre.y],
    spine: [DIM.spine.x, DIM.spine.y],
    neck: [
      [DIM.neck1.x, DIM.neck1.y],
      [DIM.neckLen, 0],
      [DIM.neckLen, 0],
    ],
    head: [DIM.neckLen, 0],
    tip: [DIM.beakTip.x, DIM.beakTip.y],
  };
  const stance: BeakStance = { forwardShift: 0, hipY: 0.153, neck: [0.2, 0.1, -0.05], head: REACH_HEAD_PITCH };

  it('finds the pitch of the body and the curl of the neck for points in front of and below the bird', () => {
    const out: [number, number] = [0, 0];
    // The code-built chain of this test reaches about 0.3 body lengths ahead of its feet.
    for (const ahead of [0.24, 0.27, 0.3]) {
      for (const up of [-0.02, 0.02, 0.08]) {
        const sol = solveBeak(chain, stance, ahead, up, 0.85);
        expect(sol.miss, `${ahead},${up}`).toBeLessThan(1e-4);
        beakTipAt(chain, stance, sol.bodyAngle, sol.curl, out);
        expect(out[0]).toBeCloseTo(ahead, 4);
        expect(out[1]).toBeCloseTo(up, 4);
      }
    }
  });

  it('reports how far it stays from a point it cannot reach', () => {
    const sol = solveBeak(chain, stance, 2, -1, 0.85);
    expect(sol.miss).toBeGreaterThan(1);
    expect(Number.isFinite(sol.bodyAngle)).toBe(true);
    expect(Number.isFinite(sol.curl)).toBe(true);
  });
});
