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

function film(mode: 'perched' | 'ground', seconds: number): Frame[] {
  const rig = createPlaceholderRig();
  rig.setPerchRadius(9);
  rig.update(kin(mode, 1), APPEARANCE, 0);
  for (let i = 0; i < 30; i++) rig.update(kin(mode, 1), APPEARANCE, 1 / 60);
  const frames: Frame[] = [];
  for (let i = 0; i <= Math.round(seconds * 60); i++) {
    if (i > 0) rig.update(kin(mode, -1), APPEARANCE, 1 / 60);
    rig.object3d.updateWorldMatrix(true, true);
    frames.push({
      t: i / 60,
      body: heading(at(rig, 'pelvis'), at(rig, 'neck1')),
      head: heading(at(rig, 'head'), at(rig, 'head', DIM.beakTip.clone())),
      footL: at(rig, 'footL').y,
      footR: at(rig, 'footR').y,
    });
  }
  return frames;
}

/** First time the angle has covered this share of its way from the first frame to the last. */
function timeAt(frames: Frame[], key: 'body' | 'head', share: number): number {
  const a = (frames[0] as Frame)[key];
  const b = (frames.at(-1) as Frame)[key];
  for (const f of frames) if ((f[key] - a) / (b - a) >= share) return f.t;
  return Number.NaN;
}

/** How often a foot leaves its place by more than `min` and comes back. */
function lifts(frames: Frame[], key: 'footL' | 'footR', min: number): number {
  const rest = (frames[0] as Frame)[key];
  let n = 0;
  let up = false;
  for (const f of frames) {
    const now = Math.abs(f[key] - rest) > min;
    if (now && !up) n += 1;
    up = now;
  }
  return n;
}

const deg = (rad: number): string => ((rad * 180) / Math.PI).toFixed(0);

describe('the turn on the spot, frame by frame', () => {
  for (const [mode, half, done, fastest] of [
    ['perched', [0.25, 0.6], [0.7, 1.4], 240],
    ['ground', [0.25, 0.6], [0.7, 1.5], 240],
  ] as const) {
    it(`${mode}: comes round at the pace of a real bird, the head first, the feet stepping`, () => {
      const frames = film(mode, 2.5);
      const first = frames[0] as Frame;
      const last = frames.at(-1) as Frame;
      const way = Math.abs(last.body - first.body);
      const tHalf = timeAt(frames, 'body', 0.5);
      const tDone = timeAt(frames, 'body', 0.95);
      const headHalf = timeAt(frames, 'head', 0.5);
      // The moment the head has turned 45 degrees, and how far the body is round by then.
      const quarter = Math.PI / 4;
      const led = frames.find((f) => Math.abs(f.head - first.head) >= quarter) as Frame;
      const bodyThen = Math.abs(led.body - first.body);
      let peak = 0;
      let jump = 0;
      for (let i = 1; i < frames.length; i++) {
        const step = Math.abs((frames[i] as Frame).body - (frames[i - 1] as Frame).body);
        peak = Math.max(peak, step * 60);
        jump = Math.max(jump, step);
      }
      const liftL = lifts(frames, 'footL', 0.01 * L);
      const liftR = lifts(frames, 'footR', 0.01 * L);
      console.log(
        `${mode}: the body turns ${deg(way)} degrees on the screen's floor plan; half way after ${tHalf.toFixed(2)} s, 95 % after ${tDone.toFixed(2)} s; fastest ${deg(peak)} degrees/s, largest step between two frames ${deg(jump)} degrees; the head has turned 45 degrees after ${led.t.toFixed(2)} s, when the body has turned ${deg(bodyThen)}; the head is half way ${(tHalf - headHalf).toFixed(2)} s before the body; feet lifted: left ${liftL} times, right ${liftR} times`,
      );
      expect(way).toBeGreaterThan(1.2);
      expect(tHalf).toBeGreaterThan(half[0]);
      expect(tHalf).toBeLessThan(half[1]);
      expect(tDone).toBeGreaterThan(done[0]);
      expect(tDone).toBeLessThan(done[1]);
      // Real greys: 80-240 degrees a second.
      expect((peak * 180) / Math.PI).toBeLessThan(fastest);
      // The head is round first (films: it turns 45-60 degrees, the body follows): a quick turn of
      // the head of 0.1-0.3 s. (The beak's heading on the floor plan shows less of the lead than
      // the neck turns by, because the neck stands at a slant.)
      expect(led.t).toBeGreaterThan(0.08);
      expect(led.t).toBeLessThan(0.3);
      expect(bodyThen).toBeLessThan(quarter);
      expect(tHalf - headHalf).toBeGreaterThan(0.05);
      // Through the first half of the turn the head is never behind the body.
      for (const f of frames) {
        if (f.t > tHalf) break;
        expect(Math.abs(f.head - first.head)).toBeGreaterThanOrEqual(Math.abs(f.body - first.body) - 1e-9);
      }
      // The feet step round: each is lifted at least once, and they end where a foot stands.
      expect(liftL).toBeGreaterThanOrEqual(1);
      expect(liftR).toBeGreaterThanOrEqual(1);
      expect(Math.abs(last.footL - first.footL)).toBeLessThan(0.01 * L);
      expect(Math.abs(last.footR - first.footR)).toBeLessThan(0.01 * L);
    });
  }
});
