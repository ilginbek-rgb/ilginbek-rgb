import { describe, expect, it } from 'vitest';
import { Vector3 } from 'three';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig } from '../../src/renderer/rig';
import { DIM } from '../../src/renderer/rig/skeleton';

/**
 * The turn on the spot, filmed at 60 frames a second and measured against films of real grey
 * parrots (docs/TEST-SONUCLARI.md, section 26): a real bird takes about a second to come round on
 * a branch (a quarter turn 0.4-1.1 s) and about three quarters of a second on the floor, its feet
 * step round (one set down every 0.35-0.45 s), and its head is round before its body.
 */
const L = 140;
const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };

function pose(): PoseChannels {
  return {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
  };
}

function kin(mode: 'perched' | 'ground', facing: -1 | 1): BirdKinematics {
  return { room: 'a', x: 600, y: 400, facing, mode, surfaceId: mode === 'perched' ? 'perch' : 'ground', lengthDip: L, pose: pose() };
}

function at(rig: PlaceholderBirdRig, bone: string, local = new Vector3()): Vector3 {
  const b = rig.bone(bone);
  if (!b) throw new Error(`missing bone ${bone}`);
  return local.clone().applyMatrix4(b.matrixWorld);
}

/** Heading of a direction on the floor plan, rad: 0 = to the right of the screen, pi/2 = at the viewer. */
function heading(from: Vector3, to: Vector3): number {
  return Math.atan2(to.z - from.z, to.x - from.x);
}

interface Frame {
  t: number;
  body: number;
  head: number;
  footL: number;
  footR: number;
}

import { advanceYaw, chooseTurn, headingGoal, settleYaw } from '../../src/core/world/bodyYaw';

/**
 * E5 of §126 (18 Dec 2026, copy mot2): the core turns the body (bodyYaw.ts) and the drawing shows
 * that turn; filmed at 60 frames a second, how long the drawn body and head take to come round,
 * and how far ahead of the body the head is (V25: the head leads by about 0.2 s).
 */
function film2(mode: 'perched' | 'ground', radiusLen: number, seconds: number): Frame[] {
  const rig = createPlaceholderRig();
  rig.setPerchRadius(9);
  const b: any = { room: 'a', x: 600, y: 400, facing: 1, mode, surfaceId: 'p', u: 0 };
  settleYaw(b, 1);
  const k = (): BirdKinematics => ({ ...kin(mode, b.facing), heading: b.heading, headingV: b.headingV, headingTo: headingGoal(mode, b.turnTo ?? b.facing, false) });
  rig.update(k(), APPEARANCE, 0);
  for (let i = 0; i < 30; i++) rig.update(k(), APPEARANCE, 1 / 60);
  chooseTurn(b, -1);
  const frames: Frame[] = [];
  for (let i = 0; i <= Math.round(seconds * 60); i++) {
    if (i > 0) {
      advanceYaw(b, radiusLen, 1 / 60);
      rig.update(k(), APPEARANCE, 1 / 60);
    }
    rig.object3d.updateWorldMatrix(true, true);
    frames.push({ t: i / 60, body: heading(at(rig, 'pelvis'), at(rig, 'neck1')), head: heading(at(rig, 'head'), at(rig, 'head', DIM.beakTip.clone())), footL: 0, footR: 0 });
  }
  return frames;
}

function timeAt(frames: Frame[], key: 'body' | 'head', share: number): number {
  const a = (frames[0] as Frame)[key];
  const b = (frames.at(-1) as Frame)[key];
  for (const f of frames) if ((f[key] - a) / (b - a) >= share) return f.t;
  return Number.NaN;
}

describe('E5: the drawn body and head follow the core turn', () => {
  it('measures', () => {
    const rows: string[] = [];
    for (const [what, mode, r] of [['thin perch', 'perched', 0.039], ['perch 0.045', 'perched', 0.045], ['thick branch', 'perched', 0.1], ['ground', 'ground', 0]] as const) {
      const f = film2(mode, r, 3);
      const turned = (((f.at(-1) as Frame).body - (f[0] as Frame).body) * 180) / Math.PI;
      const b90 = timeAt(f, 'body', 0.9);
      const h90 = timeAt(f, 'head', 0.9);
      const lead = [0.25, 0.5, 0.75].map((s) => timeAt(f, 'body', s) - timeAt(f, 'head', s));
      rows.push(`${what}: body turned ${Math.abs(turned).toFixed(0)} deg, 90% at ${b90.toFixed(2)} s (${((b90 / Math.abs(turned)) * 90 / 0.9).toFixed(2)} s per 90 deg); head 90% at ${h90.toFixed(2)} s; head ahead by ${lead.map((x) => x.toFixed(2)).join(' / ')} s at 25/50/75%`);
    }
    console.log(`MEASURED\n${rows.join('\n')}`);
    expect(rows.length).toBe(4);
  });
});
