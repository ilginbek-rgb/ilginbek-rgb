/**
 * The gaze map's postures on the drawn bird (src/core/neuro/gaze.ts, src/renderer/rig).
 *
 * NDIR>LOOK is wired for where the head of each posture faces: the forward axis of the head
 * (the head bone's x axis), turned to the floor-plan angle alpha' = bodyTurn + k * yawStep and
 * pitched by the row's pitch. This file checks that the drawn head faces there, for every
 * posture and both facings, and measures where the tip of the drawn beak points: a fixed 21°
 * below that axis at every posture, so on the screen the drawn beak points some 20-60° from the
 * direction the posture is wired for. That offset is a known approximation of the wiring,
 * documented in gaze.ts; it is pinned here, not hidden.
 *
 * The sign of the yaw: k = -1 looks ahead in profile; k = 3 looks behind the bird by way of the
 * viewer's side. Before 10 Dec 2026 the hand-written look at a pointer behind the bird turned the
 * head into the screen for a bird facing right (spec §3.1). The body turn the map is wired for is
 * the one the drawing uses for a perched bird: a single constant (core/world/bodyTurn.ts).
 *
 * Since round 2 (A11) the motor side executes a look with the body turn of the bird's own mode
 * (gazeHead): on the ground, where the drawing turns the body less, the head is turned further so
 * that it still faces where the map is wired for. Pinned below for perched and ground, and for a
 * continuous target between the grid points (the population readout).
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Quaternion, Uint16BufferAttribute, Vector3 } from 'three';
import { afterAll, describe, expect, it } from 'vitest';
import { GAZE_POSTURES, gazeHead, gazePosture } from '../../src/core/neuro/gaze';
import { P } from '../../src/core/params';
import type { BirdKinematics, BirdMode, PoseChannels, Snapshot } from '../../src/core/types';
import { CLIMBING_BODY_TURN_RAD, FLYING_BODY_TURN_RAD, GROUND_BODY_TURN_RAD, PERCHED_BODY_TURN_RAD } from '../../src/core/world/bodyTurn';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { headingTarget } from '../../src/renderer/rig/pose';
import { DIM } from '../../src/renderer/rig/skeleton';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };
const L = 205;
const DEG = 180 / Math.PI;
/** How far the drawn beak tip lies below the head's forward axis, rad (from the head frame of the drawing). */
const BEAK_BELOW = Math.atan2(-DIM.beakTip.y, DIM.beakTip.x);
/** Largest error accepted between where the drawn head faces and where the posture is wired for, rad (0.57°). */
const TOL = 0.01;

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  const material = new MeshStandardMaterial();
  const feathers = new MeshStandardMaterial();
  return { geometry, material, feathers, dispose: () => undefined } as SkinSource;
}

function kin(p: Partial<PoseChannels>, facing: 1 | -1, mode: BirdMode): BirdKinematics {
  const pose: PoseChannels = {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...p,
  };
  return { room: 'a', x: 600, y: 400, facing, mode, surfaceId: mode === 'perched' ? 'perch' : 'ground', lengthDip: L, pose };
}

/** The bird as the desktop draws it (with the model's skin), settled in one pose. */
function posed(p: Partial<PoseChannels>, facing: 1 | -1, mode: BirdMode = 'perched'): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  rig.attachSkin(emptySkin());
  rig.setPerchRadius(9);
  rig.update(kin(p, facing, mode), APPEARANCE, 0);
  rig.object3d.updateWorldMatrix(true, true);
  return rig;
}

/**
 * Where the drawn head faces (its forward axis) and where the drawn beak tip points, as unit
 * vectors in world coordinates (x to the right of the screen, y up, z toward the viewer).
 */
function head(rig: PlaceholderBirdRig): { axis: Vector3; tip: Vector3 } {
  const bone = rig.bone('head');
  if (!bone) throw new Error('missing bone head');
  const axis = new Vector3(1, 0, 0).applyQuaternion(bone.getWorldQuaternion(new Quaternion())).normalize();
  const tip = DIM.beakTip.clone().applyMatrix4(bone.matrixWorld).sub(new Vector3().applyMatrix4(bone.matrixWorld)).normalize();
  return { axis, tip };
}

/** Floor-plan angle in the bird's own frame (x mirrored for a bird facing left): 0 ahead in profile, pi/2 at the viewer. */
const plan = (d: Vector3, facing: 1 | -1): number => Math.atan2(d.z, facing * d.x);
const up = (d: Vector3): number => Math.asin(d.y);
const wrap = (a: number): number => Math.atan2(Math.sin(a), Math.cos(a));

describe('gaze postures look where they are meant to on the drawn bird', () => {
  it('the yaw sign (head yaw only, pitch 0): ahead in profile for k = -1, behind by way of the viewer for k = 3, facing either way; one body turn for both', () => {
    const figures: string[] = [];
    for (const facing of [1, -1] as const) {
      for (const k of [-1, 3]) {
        // The posture's yaw as the motor side executes it: -facing * k * gaze.yawStep.
        const g = 1 * 7 + (k + 3);
        const yaw = gazePosture(g, facing).headYaw;
        expect(yaw).toBeCloseTo(-facing * k * 0.6, 12);
        const rig = posed({ headYaw: yaw }, facing);
        const d = head(rig).tip;
        rig.dispose();
        if (k === -1) {
          expect(Math.sign(d.x), `facing ${facing}, k ${k}`).toBe(facing);
          expect(Math.abs(d.x), `facing ${facing}, k ${k}`).toBeGreaterThanOrEqual(0.9);
        } else {
          expect(Math.sign(d.x), `facing ${facing}, k ${k}`).toBe(-facing);
          expect(Math.abs(d.x), `facing ${facing}, k ${k}`).toBeGreaterThanOrEqual(0.5);
          // By way of the viewer's side: the beak points out of the screen, not into it.
          expect(d.z, `facing ${facing}, k ${k}`).toBeGreaterThan(0);
        }
        figures.push(`facing ${facing} k ${k}: beak tip (${d.x.toFixed(3)}, ${d.y.toFixed(3)}, ${d.z.toFixed(3)})`);
      }
    }
    // The map is wired for the body turn the drawing uses.
    expect(P('gaze.bodyTurnRad')).toBe(headingTarget('perched', 1));
    expect(P('gaze.bodyTurnRad')).toBe(PERCHED_BODY_TURN_RAD);
    expect(headingTarget('perched', -1)).toBe(Math.PI - PERCHED_BODY_TURN_RAD);
    measured.push(`gaze postures on the drawn bird (head yaw only, pitch 0): ${figures.join('; ')}`);
  });

  it('every posture, perched, facing either way: the head faces where the posture is wired for; the beak tip lies a fixed 21° below', () => {
    let worstPlan = 0;
    let worstUp = 0;
    let fewest = Infinity;
    let most = 0;
    for (const facing of [1, -1] as const) {
      for (let g = 0; g < GAZE_POSTURES; g++) {
        const p = gazePosture(g, facing);
        const rig = posed({ headYaw: p.headYaw, headPitch: p.headPitch }, facing);
        const { axis, tip } = head(rig);
        rig.dispose();
        const at = `facing ${facing}, k ${p.k}, row ${p.row}`;
        // The head's forward axis: what NDIR>LOOK is wired for.
        expect(Math.abs(wrap(plan(axis, facing) - p.alpha)), at).toBeLessThanOrEqual(TOL);
        expect(Math.abs(up(axis) - p.headPitch), at).toBeLessThanOrEqual(TOL);
        worstPlan = Math.max(worstPlan, Math.abs(wrap(plan(axis, facing) - p.alpha)));
        worstUp = Math.max(worstUp, Math.abs(up(axis) - p.headPitch));
        // The drawn beak tip: the same floor-plan angle, BEAK_BELOW lower.
        expect(Math.abs(wrap(plan(tip, facing) - p.alpha)), at).toBeLessThanOrEqual(TOL);
        expect(Math.abs(up(tip) - (p.headPitch - BEAK_BELOW)), at).toBeLessThanOrEqual(TOL);
        // On the screen (y down, bird's own frame): the wired direction against the drawn tip.
        const wired = Math.atan2(-Math.sin(p.headPitch), Math.cos(p.alpha) * Math.cos(p.headPitch));
        const drawn = Math.atan2(-tip.y, facing * tip.x);
        const off = Math.abs(wrap(drawn - wired));
        fewest = Math.min(fewest, off);
        most = Math.max(most, off);
      }
    }
    measured.push(
      `every posture, perched, both facings: head axis vs wiring worst ${(worstPlan * DEG).toFixed(2)}° on the floor plan, ${(worstUp * DEG).toFixed(2)}° in pitch; ` +
        `drawn beak tip ${(BEAK_BELOW * DEG).toFixed(2)}° below the axis at every posture, on the screen ${(fewest * DEG).toFixed(1)}..${(most * DEG).toFixed(1)}° from the wired direction`,
    );
  });

  it('executed in the bird\'s mode (gazeHead): perched and on the ground the head faces where the posture is wired for; one body turn per mode for drawing and motor', () => {
    // Round 2 (A11): the motor side turns the head by the body turn of the bird's mode.
    expect(P('gaze.bodyTurn.ground')).toBe(headingTarget('ground', 1));
    expect(P('gaze.bodyTurn.ground')).toBe(GROUND_BODY_TURN_RAD);
    expect(P('gaze.bodyTurn.flying')).toBe(headingTarget('flying', 1));
    expect(P('gaze.bodyTurn.flying')).toBe(FLYING_BODY_TURN_RAD);
    expect(P('gaze.bodyTurn.climbing')).toBe(headingTarget('climbing', 1));
    expect(P('gaze.bodyTurn.climbing')).toBe(CLIMBING_BODY_TURN_RAD);
    expect(headingTarget('ground', -1)).toBe(Math.PI - GROUND_BODY_TURN_RAD);
    const figures: string[] = [];
    for (const mode of ['perched', 'ground'] as const) {
      let worstPlan = 0;
      let worstUp = 0;
      let mostYaw = 0;
      for (const facing of [1, -1] as const) {
        for (let g = 0; g < GAZE_POSTURES; g++) {
          const p = gazePosture(g, facing);
          const h = gazeHead(p.alpha, p.headPitch, facing, mode);
          if (mode === 'perched') {
            expect(h.headYaw, `perched, facing ${facing}, g ${g}`).toBeCloseTo(p.headYaw, 12);
            expect(h.headPitch, `perched, facing ${facing}, g ${g}`).toBe(p.headPitch);
          }
          const rig = posed(h, facing, mode);
          const { axis } = head(rig);
          rig.dispose();
          const at = `${mode}, facing ${facing}, k ${p.k}, row ${p.row}`;
          expect(Math.abs(wrap(plan(axis, facing) - p.alpha)), at).toBeLessThanOrEqual(TOL);
          expect(Math.abs(up(axis) - p.headPitch), at).toBeLessThanOrEqual(TOL);
          worstPlan = Math.max(worstPlan, Math.abs(wrap(plan(axis, facing) - p.alpha)));
          worstUp = Math.max(worstUp, Math.abs(up(axis) - p.headPitch));
          mostYaw = Math.max(mostYaw, Math.abs(h.headYaw));
        }
      }
      figures.push(`${mode}: drawn head axis vs wiring worst ${(worstPlan * DEG).toFixed(2)}° on the floor plan, ${(worstUp * DEG).toFixed(2)}° in pitch; largest head yaw ${mostYaw.toFixed(3)} rad`);
    }
    measured.push(`every posture executed in the bird's mode, both facings: ${figures.join('; ')}`);
  });

  it('a target between the grid points (the population readout): the drawn head faces it, perched and on the ground', () => {
    const yawStep = P('gaze.yawStep');
    const pitchStep = P('gaze.pitchStep');
    let worst = 0;
    let n = 0;
    for (const mode of ['perched', 'ground'] as const) {
      for (const facing of [1, -1] as const) {
        for (let g = 0; g < GAZE_POSTURES; g += 4) {
          const p = gazePosture(g, facing);
          for (const [dk, dr] of [[0.49, 0], [-0.49, 0], [0, 0.49], [0, -0.49], [0.3, -0.2]] as const) {
            // The readout weighs only columns and rows the map has: at its edge the target lies inward.
            if ((p.k === P('gaze.yawSteps') && dk > 0) || (p.k === -P('gaze.yawSteps') && dk < 0)) continue;
            if ((p.row === P('gaze.pitchRows') - 1 && dr > 0) || (p.row === 0 && dr < 0)) continue;
            const alpha = p.alpha + dk * yawStep;
            const pitch = p.headPitch + dr * pitchStep;
            const h = gazeHead(alpha, pitch, facing, mode);
            const rig = posed(h, facing, mode);
            const { axis } = head(rig);
            rig.dispose();
            const at = `${mode}, facing ${facing}, g ${g}, offset ${dk}/${dr}`;
            expect(Math.abs(wrap(plan(axis, facing) - alpha)), at).toBeLessThanOrEqual(TOL);
            expect(Math.abs(up(axis) - pitch), at).toBeLessThanOrEqual(TOL);
            worst = Math.max(worst, Math.abs(wrap(plan(axis, facing) - alpha)), Math.abs(up(axis) - pitch));
            n += 1;
          }
        }
      }
    }
    expect(n).toBeGreaterThan(50);
    measured.push(`targets between the grid points (${n}, perched and ground): drawn head axis vs target worst ${(worst * DEG).toFixed(2)}°`);
  });
});
