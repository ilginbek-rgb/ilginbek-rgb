import { describe, expect, it } from 'vitest';
import type { PoseChannels } from '../../src/core/types';
import {
  bodyAngleFromPitch,
  createPoseSmoother,
  footStep,
  headingTarget,
  HIP_HEIGHT_CROUCH,
  HIP_HEIGHT_TALL,
  mapPose,
  phaseDelta,
  rearedTurn,
  REST_BODY_ANGLE,
  smoothPose,
  solveToeWrap,
  springStep,
  toeCurl,
  twoBoneAngle,
} from '../../src/renderer/rig/pose';

function pose(patch: Partial<PoseChannels> = {}): PoseChannels {
  return {
    bodyPitch: 0,
    crouch: 0,
    fluff: 0,
    lean: 0,
    headYaw: 0,
    headPitch: 0,
    headRoll: 0,
    headTuck: 0,
    headReach: 0,
    beakOpen: 0,
    eyeClosed: 0,
    wingSpread: 0,
    wingSide: 0,
    wingFlap: 0,
    tailFan: 0,
    tailLift: 0,
    legsForward: 0,
    legBack: 0,
    stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...patch,
  };
}

describe('critically damped spring', () => {
  it('approaches the target monotonically without overshoot', () => {
    const s = { x: 0, v: 0 };
    let last = 0;
    for (let i = 0; i < 200; i++) {
      springStep(s, 1, 18, 1 / 60);
      expect(s.x).toBeGreaterThanOrEqual(last - 1e-12);
      expect(s.x).toBeLessThanOrEqual(1 + 1e-9);
      last = s.x;
    }
    expect(s.x).toBeCloseTo(1, 6);
    expect(Math.abs(s.v)).toBeLessThan(1e-4);
  });

  it('is stable for any step size and gives the same result in one or many steps', () => {
    const a = { x: 0, v: 0 };
    springStep(a, 1, 20, 100);
    expect(a.x).toBeCloseTo(1, 9);
    const one = { x: 0.2, v: 1.5 };
    const many = { x: 0.2, v: 1.5 };
    springStep(one, 1, 12, 0.3);
    for (let i = 0; i < 30; i++) springStep(many, 1, 12, 0.01);
    expect(many.x).toBeCloseTo(one.x, 9);
    expect(many.v).toBeCloseTo(one.v, 9);
  });

  it('does nothing for a zero or negative step', () => {
    const s = { x: 0.3, v: 2 };
    springStep(s, 1, 10, 0);
    springStep(s, 1, 10, -1);
    expect(s).toEqual({ x: 0.3, v: 2 });
  });
});

describe('smoothPose', () => {
  it('snaps on the first call and then follows without jumping', () => {
    const sm = createPoseSmoother();
    const first = smoothPose(sm, pose({ crouch: 0.5, footL: { grip: 0.2, lift: 0.4, reach: 0 } }), 0.05);
    expect(first.crouch).toBe(0.5);
    expect(first.footL).toEqual({ grip: 0.2, lift: 0.4, reach: 0 });
    const next = smoothPose(sm, pose({ crouch: 1 }), 1 / 60);
    expect(next.crouch).toBeGreaterThan(0.5);
    expect(next.crouch).toBeLessThan(0.6);
    let p = next;
    for (let i = 0; i < 120; i++) p = smoothPose(sm, pose({ crouch: 1 }), 1 / 60);
    expect(p.crouch).toBeCloseTo(1, 4);
  });

  it('passes the cyclic step phase through and keeps a 6 Hz wingbeat alive', () => {
    const sm = createPoseSmoother();
    smoothPose(sm, pose(), 0);
    expect(smoothPose(sm, pose({ stepPhase: 0.97 }), 1 / 60).stepPhase).toBe(0.97);
    let min = 1;
    let max = -1;
    for (let i = 0; i < 240; i++) {
      const t = i / 60;
      const p = smoothPose(sm, pose({ wingFlap: Math.sin(t * Math.PI * 2 * 6) }), 1 / 60);
      if (i > 60) {
        min = Math.min(min, p.wingFlap);
        max = Math.max(max, p.wingFlap);
      }
    }
    expect(max).toBeGreaterThan(0.75);
    expect(min).toBeLessThan(-0.75);
  });

  it('does not modify the target it is given', () => {
    const target = pose({ lean: 0.4 });
    const copy = JSON.parse(JSON.stringify(target));
    const sm = createPoseSmoother();
    smoothPose(sm, target, 0.02);
    smoothPose(sm, target, 0.02);
    expect(target).toEqual(copy);
  });
});

describe('toe wrap', () => {
  /** Joint positions of a toe that starts on top of a circle of radius R centred at (0, -R). */
  function toeJoints(l1: number, l2: number, c1: number, c2: number): Array<[number, number]> {
    const j1: [number, number] = [l1 * Math.cos(-c1), l1 * Math.sin(-c1)];
    const a2 = -(c1 + c2);
    return [j1, [j1[0] + l2 * Math.cos(a2), j1[1] + l2 * Math.sin(a2)]];
  }

  it('keeps every joint exactly on the perch circle', () => {
    for (const R of [0.05, 0.077, 0.12, 0.3]) {
      const [c1, c2] = solveToeWrap(0.058, 0.05, R);
      for (const [x, y] of toeJoints(0.058, 0.05, c1, c2)) {
        expect(Math.hypot(x, y + R)).toBeCloseTo(R, 9);
      }
    }
  });

  it('wraps tighter around a thinner perch and stays finite for a twig', () => {
    const thin = solveToeWrap(0.058, 0.05, 0.05);
    const thick = solveToeWrap(0.058, 0.05, 0.15);
    expect(thin[0]).toBeGreaterThan(thick[0]);
    expect(thin[1]).toBeGreaterThan(thick[1]);
    const twig = solveToeWrap(0.058, 0.05, 0.01);
    expect(twig.every(Number.isFinite)).toBe(true);
    expect(twig[0]).toBeCloseTo(Math.PI / 2, 9);
  });

  it('closes monotonically with grip and reaches the exact wrap at grip 1', () => {
    const R = 0.077;
    let last = -Infinity;
    for (let g = 0; g <= 1.0001; g += 0.1) {
      const c = toeCurl(g, 0.058, 0.05, R, 1);
      expect(c[0] + c[1]).toBeGreaterThan(last);
      last = c[0] + c[1];
    }
    const full = toeCurl(1, 0.058, 0.05, R, 1);
    const exact = solveToeWrap(0.058, 0.05, R);
    expect(full[0]).toBeCloseTo(exact[0], 12);
    expect(full[1]).toBeCloseTo(exact[1], 12);
  });

  it('lies flat on flat ground and makes a fist in the air', () => {
    const flat = toeCurl(1, 0.058, 0.05, 0, 1);
    expect(flat[0]).toBeLessThan(0.1);
    const fist = toeCurl(1, 0.058, 0.05, 0, 0);
    expect(fist[0]).toBeGreaterThan(0.9);
    const openInAir = toeCurl(0, 0.058, 0.05, 0, 0);
    expect(openInAir[0]).toBeLessThan(0);
  });
});

describe('two-bone IK', () => {
  it('satisfies the law of cosines', () => {
    const { angle, reach } = twoBoneAngle(0.125, 0.075, 0.16);
    expect(reach).toBe(0.16);
    const end = Math.sqrt(0.125 ** 2 + 0.16 ** 2 - 2 * 0.125 * 0.16 * Math.cos(angle));
    expect(end).toBeCloseTo(0.075, 9);
  });

  it('clamps targets that are too far or too near', () => {
    expect(twoBoneAngle(0.125, 0.075, 1).reach).toBeLessThan(0.2);
    expect(twoBoneAngle(0.125, 0.075, 1).angle).toBeLessThan(0.05);
    expect(twoBoneAngle(0.125, 0.075, 0).reach).toBeGreaterThan(0.05 - 1e-9);
    expect(Number.isFinite(twoBoneAngle(0.125, 0.075, 0).angle)).toBe(true);
  });
});

describe('channel mapping', () => {
  it('hits the three anchors of the bodyPitch contract', () => {
    expect(bodyAngleFromPitch(0)).toBe(REST_BODY_ANGLE);
    // "Level flight is about -0.6, landing flare about +0.9."
    expect(Math.abs(bodyAngleFromPitch(-0.6))).toBeLessThan(0.1);
    expect(bodyAngleFromPitch(0.9)).toBeGreaterThan(1.35);
    expect(bodyAngleFromPitch(0.9)).toBeLessThan(Math.PI / 2 + 0.05);
    expect(bodyAngleFromPitch(-0.3)).toBeGreaterThan(bodyAngleFromPitch(-0.6));
  });

  it('keeps the head level over an upright, a level and a reared body', () => {
    for (const bodyPitch of [-0.6, -0.3, 0, 0.4, 0.9]) {
      const j = mapPose(pose({ bodyPitch, headPitch: 0.2 }), 'flying', -1);
      const headWorld = j.bodyAngle + j.neckPitch[0] + j.neckPitch[1] + j.neckPitch[2] + j.headPitch;
      expect(headWorld).toBeCloseTo(0.2, 9);
    }
  });

  // Until 11 Dec 2026 this asked for the body below level and the head 0.6 rad down with it: the
  // pose that folded the head under the breast (film of Juli drinking on the neighbour's branch).
  // The user approved changing it: the body comes down to about level, the neck unfolds and the
  // head looks down in front of the breast.
  it('leans down to about level, draws the neck out and points the head down when leaning without a point', () => {
    const rest = mapPose(pose(), 'perched', -1);
    const j = mapPose(pose({ lean: 1, headPitch: -0.5 }), 'perched', -1);
    const headWorld = j.bodyAngle + j.neckPitch[0] + j.neckPitch[1] + j.neckPitch[2] + j.headPitch;
    // Body: well down from upright, but not tipped below level.
    expect(j.bodyAngle).toBeLessThan(rest.bodyAngle - 0.5);
    expect(j.bodyAngle).toBeGreaterThan(-0.05);
    // Head: below the horizon, beak down.
    expect(headWorld).toBeLessThan(-0.3);
    // Neck: drawn out of the shoulders; at rest it is not.
    expect(j.neckStretch).toBeGreaterThan(0.2);
    expect(rest.neckStretch).toBe(0);
    expect(j.forwardShift).toBeGreaterThan(0);
  });

  it('maps every scalar channel onto a joint in the right direction', () => {
    const rest = mapPose(pose(), 'perched', -1);
    expect(mapPose(pose({ crouch: 1 }), 'perched', -1).hipHeight).toBeCloseTo(HIP_HEIGHT_CROUCH, 9);
    expect(rest.hipHeight).toBeCloseTo(HIP_HEIGHT_TALL, 9);
    expect(mapPose(pose({ fluff: 1 }), 'perched', -1).contourScale).toBeGreaterThan(rest.contourScale + 0.1);
    expect(rest.contourScale).toBe(1);
    const open = mapPose(pose({ beakOpen: 1 }), 'perched', -1);
    expect(open.lowerBeak).toBeLessThan(-0.3);
    expect(open.upperBeak).toBeGreaterThan(0);
    expect(mapPose(pose({ eyeClosed: 1 }), 'perched', -1).lid).toBe(1);
    expect(mapPose(pose({ headYaw: 0.8 }), 'perched', -1).headYaw + mapPose(pose({ headYaw: 0.8 }), 'perched', -1).neckYaw.reduce((a, b) => a + b, 0)).toBeCloseTo(0.8, 9);
    expect(mapPose(pose({ headRoll: 0.3 }), 'perched', -1).headRoll).toBe(0.3);
    expect(mapPose(pose({ tailLift: 1 }), 'perched', -1).tailPitch).toBeLessThan(rest.tailPitch - 0.8);
    expect(mapPose(pose({ tailFan: 1 }), 'perched', -1).tailSpread).toBeGreaterThan(rest.tailSpread + 0.4);
    // Opened with both wings or none it stays in the middle; with one wing it opens on that side.
    expect(mapPose(pose({ tailFan: 1 }), 'perched', -1).tailSide).toBe(0);
    expect(mapPose(pose({ tailFan: 1, wingSide: 1 }), 'perched', -1).tailSide).toBeGreaterThan(0.4);
    expect(mapPose(pose({ tailFan: 1, wingSide: -1 }), 'perched', -1).tailSide).toBeLessThan(-0.4);
  });

  it('unfolds the wing with spread and moves it with the stroke', () => {
    const folded = mapPose(pose(), 'perched', -1).wing.L;
    const spread = mapPose(pose({ wingSpread: 1 }), 'flying', -1).wing.L;
    expect(folded.roll).toBeGreaterThan(1.2);
    expect(spread.roll).toBeCloseTo(0, 9);
    expect(Math.abs(folded.forearm)).toBeGreaterThan(Math.abs(spread.forearm) + 1.5);
    const up = mapPose(pose({ wingSpread: 1, wingFlap: 1 }), 'flying', -1).wing.L;
    const down = mapPose(pose({ wingSpread: 1, wingFlap: -1 }), 'flying', -1).wing.L;
    expect(up.roll).toBeLessThan(-0.8);
    expect(down.roll).toBeGreaterThan(0.5);
    // A folded wing does not flap.
    expect(mapPose(pose({ wingFlap: 1 }), 'perched', -1).wing.L.roll).toBe(folded.roll);
  });

  it('turns the tucked head to the chosen side', () => {
    const right = mapPose(pose({ headTuck: 1 }), 'perched', -1);
    const left = mapPose(pose({ headTuck: 1 }), 'perched', 1);
    const sum = (j: typeof right): number => j.headYaw + j.neckYaw[0] + j.neckYaw[1] + j.neckYaw[2];
    expect(sum(right)).toBeLessThan(-2.3);
    expect(sum(left)).toBeCloseTo(-sum(right), 9);
  });

  it('stays finite for out-of-range input', () => {
    const wild = pose({ bodyPitch: 5, crouch: 3, fluff: -2, lean: 4, headYaw: 9, headPitch: -9, headTuck: 2, beakOpen: 7, eyeClosed: -1, wingSpread: 3, wingFlap: -8, tailFan: 5, tailLift: -5 });
    const j = mapPose(wild, 'climbing', 1);
    const flat = [j.bodyAngle, j.hipHeight, j.forwardShift, j.contourScale, ...j.neckPitch, j.headPitch, ...j.neckYaw, j.headYaw, j.headRoll, j.upperBeak, j.lowerBeak, j.lid, ...Object.values(j.wing.L), ...Object.values(j.wing.R), j.tailPitch, j.tailSpread, j.tailSide];
    expect(flat.every(Number.isFinite)).toBe(true);
    expect(j.lid).toBe(0);
    expect(j.contourScale).toBe(1);
  });

  it('mirrors the heading for the two facings and turns a reared bird to the viewer', () => {
    for (const mode of ['perched', 'ground', 'climbing', 'flying'] as const) {
      expect(headingTarget(mode, 1) + headingTarget(mode, -1)).toBeCloseTo(Math.PI, 9);
      expect(headingTarget(mode, 1)).toBeLessThan(Math.PI / 2);
    }
    expect(rearedTurn(1, bodyAngleFromPitch(-0.6))).toBe(0);
    expect(rearedTurn(1, bodyAngleFromPitch(0.9))).toBeGreaterThan(0.4);
    expect(rearedTurn(0, 1.5)).toBe(0);
    // Between air and surface the turn goes with how far the bird is in the air: no jump at the landing.
    expect(rearedTurn(0.5, bodyAngleFromPitch(0.9))).toBeCloseTo(rearedTurn(1, bodyAngleFromPitch(0.9)) / 2, 6);
  });
});

describe('step cycle', () => {
  it('swings one foot while the other is planted', () => {
    for (let p = 0; p < 1; p += 0.05) {
      const l = footStep(p, 'L');
      const r = footStep(p, 'R');
      expect(Math.min(l.lift, r.lift)).toBeLessThan(1e-9);
      expect(l.along).toBeCloseTo(-r.along, 9);
    }
    expect(footStep(0.25, 'L').lift).toBeCloseTo(1, 9);
    expect(footStep(0.75, 'R').lift).toBeCloseTo(1, 9);
  });

  it('is continuous across the wrap of the phase', () => {
    expect(footStep(0.9999, 'L').along).toBeCloseTo(footStep(0.0001, 'L').along, 2);
    expect(footStep(0.4999, 'L').along).toBeCloseTo(footStep(0.5001, 'L').along, 2);
    expect(footStep(-0.25, 'L').lift).toBeCloseTo(footStep(0.75, 'L').lift, 9);
  });

  it('measures phase differences the short way round', () => {
    expect(phaseDelta(0.95, 0.05)).toBeCloseTo(0.1, 9);
    expect(phaseDelta(0.05, 0.95)).toBeCloseTo(-0.1, 9);
    expect(phaseDelta(0.2, 0.5)).toBeCloseTo(0.3, 9);
  });
});
