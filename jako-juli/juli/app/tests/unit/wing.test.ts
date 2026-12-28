/**
 * The open wing: the beat runs on between the steps of the simulation, the hand follows the arm,
 * both wings do the same, and the wing of the model is built of layered, arched feathers.
 */
import { BackSide, BufferGeometry, Float32BufferAttribute, FrontSide, Matrix4, Mesh, MeshStandardMaterial, Uint16BufferAttribute, Vector3 } from 'three';
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { BirdKinematics, PoseChannels, Snapshot, WingBeat } from '../../src/core/types';
import { interpolateBird } from '../../src/renderer/overlay/interp';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { FeatherSheet, WING_PRIMARIES, WING_SECONDARIES, WING_TERTIALS } from '../../src/renderer/rig/featherWing';
import { mapPose } from '../../src/renderer/rig/pose';
import { DIM } from '../../src/renderer/rig/skeleton';

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 1, moulting: false, plumageCare: 1, scale: 1 };
const L = 205;

function pose(patch: Partial<PoseChannels> = {}): PoseChannels {
  return {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...patch,
  };
}

function flying(beat?: WingBeat, flap = 0): BirdKinematics {
  return { room: 'a', x: 500, y: 300, facing: 1, mode: 'flying', surfaceId: null, lengthDip: L, pose: pose({ bodyPitch: -0.6, wingSpread: 1, wingFlap: flap }), ...(beat ? { beat } : {}) };
}

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  const material = new MeshStandardMaterial();
  const feathers = new MeshStandardMaterial();
  return { geometry, material, feathers, dispose: () => [geometry, material, feathers].forEach((x) => x.dispose()) };
}

/** A point of a wing bone in the frame of the body (body lengths; x forward, y up, z to the bird's right). */
function inBody(rig: PlaceholderBirdRig, bone: string, local = new Vector3()): Vector3 {
  rig.object3d.updateWorldMatrix(true, true);
  const pelvis = rig.bone('pelvis');
  const b = rig.bone(bone);
  if (!pelvis || !b) throw new Error(`no ${bone}`);
  return local.clone().applyMatrix4(b.matrixWorld).applyMatrix4(pelvis.matrixWorld.clone().invert());
}

describe('the beat of the wings, from the core', () => {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  sim.advanceSim(9 * 3600, { coarse: true });

  it('runs on through a flight, one step of the simulation at a time, and is absent on the perch', () => {
    const perTick = 2 * Math.PI * P('flight.wingbeatHz') * (P('sim.motionTickMs') / 1000);
    let last: { tick: number; phase: number } | null = null;
    let steps = 0;
    let beatsNotFlying = 0;
    let flyingTicks = 0;
    for (let i = 0; i < 4 * 3600 * 20 && steps < 40; i++) {
      sim.advanceSim(P('sim.motionTickMs') / 1000);
      const s = sim.snapshot();
      if (s.bird.mode === 'flying') flyingTicks++;
      const beat = s.bird.beat;
      if (!beat) {
        last = null;
        continue;
      }
      if (s.bird.mode !== 'flying') beatsNotFlying++;
      expect(Math.abs(beat.amp)).toBeLessThanOrEqual(1);
      if (last && s.tick === last.tick + 1) {
        expect(beat.phase - last.phase).toBeCloseTo(perTick, 6);
        steps++;
      }
      last = { tick: s.tick, phase: beat.phase };
    }
    expect(flyingTicks).toBeGreaterThan(0);
    expect(steps).toBeGreaterThanOrEqual(10);
    expect(beatsNotFlying).toBe(0);
    // A beat has only three or four steps of the simulation: that is why the drawing needs the phase.
    expect((2 * Math.PI) / perTick).toBeLessThan(4);
  });
});

describe('the beat between two snapshots', () => {
  it('goes through every phase in between, and comes from behind when the older snapshot had none', () => {
    const a = flying({ phase: 10, amp: 1, bias: 0 });
    const b = flying({ phase: 11.8, amp: 0.6, bias: -0.1 });
    const mid = interpolateBird(a, b, 0.5).beat;
    expect(mid?.phase).toBeCloseTo(10.9, 9);
    expect(mid?.amp).toBeCloseTo(0.8, 9);
    expect(mid?.bias).toBeCloseTo(-0.05, 9);
    const fresh = interpolateBird(flying(), b, 0.25).beat;
    expect(fresh?.phase).toBeLessThan(11.8);
    expect(fresh?.phase).toBeGreaterThan(11.8 - 2);
    expect(interpolateBird(a, flying(), 0.5).beat).toBeUndefined();
  });
});

describe('the stroke of a wing', () => {
  it('without a beat the wing is one plane, as it was', () => {
    for (const flap of [-1, -0.3, 0, 0.6, 1]) {
      const w = mapPose(pose({ wingSpread: 1, wingFlap: flap }), 'flying', 1).wing.L;
      expect([w.foreLift, w.handLift, w.foreTwist, w.handTwist, w.featherTwist, w.featherFlex]).toEqual([0, 0, 0, 0, 0, 0]);
    }
  });

  it('with a beat the arm follows the same stroke the channel gives at that phase', () => {
    for (const phase of [0, 0.7, 1.6, 2.9, 4.1, 5.5]) {
      const plain = mapPose(pose({ wingSpread: 1, wingFlap: Math.sin(phase) }), 'flying', 1).wing.L;
      const beaten = mapPose(pose({ wingSpread: 1, wingFlap: 0 }), 'flying', 1, { phase, amp: 1, bias: 0 }).wing.L;
      expect(beaten.roll).toBeCloseTo(plain.roll, 9);
    }
  });

  it('the hand is behind the arm: bent up on the way down, bent down and turned open on the way up', () => {
    const down = mapPose(pose({ wingSpread: 1 }), 'flying', 1, { phase: Math.PI, amp: 1, bias: 0 }).wing.L;
    const up = mapPose(pose({ wingSpread: 1 }), 'flying', 1, { phase: 0, amp: 1, bias: 0 }).wing.L;
    expect(down.handLift).toBeGreaterThan(0.2);
    expect(down.foreLift).toBeGreaterThan(0.1);
    expect(up.handLift).toBeLessThan(-0.1);
    expect(up.handTwist).toBeGreaterThan(0.2);
    expect(down.handTwist).toBeLessThan(0);
    expect(up.featherTwist).toBeGreaterThan(0.3);
    expect(down.featherTwist).toBeCloseTo(0, 9);
    expect(down.featherFlex).toBeGreaterThan(0.15);
    // The wing folds a little on the way up.
    expect(up.forearm).toBeGreaterThan(down.forearm);
  });

  it('changes smoothly through a whole beat (no jump from one drawn frame to the next)', () => {
    let last = mapPose(pose({ wingSpread: 1 }), 'flying', 1, { phase: 0, amp: 1, bias: 0 }).wing.L;
    let worst = 0;
    const frame = (2 * Math.PI * P('flight.wingbeatHz')) / 60;
    for (let phase = frame; phase < 4 * Math.PI; phase += frame) {
      const w = mapPose(pose({ wingSpread: 1 }), 'flying', 1, { phase, amp: 1, bias: 0 }).wing.L;
      for (const key of ['roll', 'forearm', 'hand', 'foreLift', 'handLift', 'foreTwist', 'handTwist', 'featherTwist', 'featherFlex'] as const) {
        worst = Math.max(worst, Math.abs(w[key] - last[key]));
      }
      last = w;
    }
    // The fastest joint (the roll of the whole wing) turns about 0.6 rad in a sixtieth of a second at six beats a second.
    expect(worst).toBeLessThan(0.75);
  });

  it('both wings do the same, mirrored, at every phase', () => {
    const rig = createPlaceholderRig();
    rig.attachSkin(emptySkin());
    for (let phase = 0; phase < 2 * Math.PI; phase += 0.4) {
      rig.update(flying({ phase, amp: 1, bias: 0 }), APPEARANCE, 0);
      for (const [bone, local] of [['elbow', new Vector3()], ['wrist', new Vector3()], ['wrist', new Vector3(0, 0, DIM.hand)]] as const) {
        const r = inBody(rig, `${bone}R`, local);
        const l = inBody(rig, `${bone}L`, local);
        expect(l.x).toBeCloseTo(r.x, 6);
        expect(l.y).toBeCloseTo(r.y, 6);
        expect(l.z).toBeCloseTo(-r.z, 6);
      }
    }
    rig.dispose();
  });

  it('in the middle of the downstroke the tip of the hand is above the line of the arm', () => {
    const rig = createPlaceholderRig();
    rig.attachSkin(emptySkin());
    rig.update(flying({ phase: Math.PI, amp: 1, bias: 0 }), APPEARANCE, 0);
    const shoulder = inBody(rig, 'shoulderR');
    const wrist = inBody(rig, 'wristR');
    const tip = inBody(rig, 'wristR', new Vector3(0, 0, DIM.hand));
    const slopeArm = (wrist.y - shoulder.y) / Math.hypot(wrist.x - shoulder.x, wrist.z - shoulder.z);
    const slopeHand = (tip.y - wrist.y) / Math.hypot(tip.x - wrist.x, tip.z - wrist.z);
    expect(slopeHand).toBeGreaterThan(slopeArm + 0.15);
    rig.dispose();
  });
});

describe('the feathers of the open wing', () => {
  it('a wing has its flight feathers, each a mesh for the upper side and one for the underside', () => {
    const rig = createPlaceholderRig();
    rig.attachSkin(emptySkin());
    rig.update(flying({ phase: 1, amp: 1, bias: 0 }), APPEARANCE, 0);
    for (const side of ['L', 'R']) {
      const count = (bone: string): { upper: number; under: number; groups: number } => {
        const b = rig.bone(`${bone}${side}`);
        if (!b) throw new Error(`no ${bone}`);
        let upper = 0;
        let under = 0;
        let groups = 0;
        for (const child of b.children) {
          if (child.type !== 'Group') continue;
          groups++;
          for (const m of child.children) {
            if (!(m instanceof Mesh)) continue;
            const mat = m.material as MeshStandardMaterial;
            expect(mat.vertexColors).toBe(true);
            if (mat.side === FrontSide) upper++;
            if (mat.side === BackSide) under++;
          }
        }
        return { upper, under, groups };
      };
      expect(count('wrist')).toEqual({ upper: WING_PRIMARIES, under: WING_PRIMARIES, groups: WING_PRIMARIES });
      expect(count('elbow')).toEqual({ upper: WING_SECONDARIES, under: WING_SECONDARIES, groups: WING_SECONDARIES });
      expect(count('shoulder')).toEqual({ upper: WING_TERTIALS, under: WING_TERTIALS, groups: WING_TERTIALS });
    }
    rig.dispose();
  });

  it('a feather is arched, droops to its tip, is darker under its neighbour, and has no broken numbers', () => {
    const sheet = new FeatherSheet();
    sheet.vane({ length: 0.3, lead: 0.02, trail: 0.05, column: 0, arch: 0.2, droop: 0.08, rootShade: 0.25, edgeShade: 0.4, tipShade: 0.2 }, new Matrix4());
    const g = sheet.build();
    const p = g.getAttribute('position');
    const c = g.getAttribute('color');
    const uv = g.getAttribute('uv');
    expect(p.count).toBe(11 * 5);
    for (let i = 0; i < p.count; i++) {
      for (const v of [p.getX(i), p.getY(i), p.getZ(i), c.getX(i), uv.getX(i), uv.getY(i)]) expect(Number.isFinite(v)).toBe(true);
      expect(uv.getX(i)).toBeGreaterThanOrEqual(0);
      expect(uv.getX(i)).toBeLessThanOrEqual(0.25);
    }
    // Row 5 (the middle of the feather): the shaft is higher than both edges; the outer vane is narrower.
    const at = (row: number, col: number): number => row * 5 + col;
    expect(p.getY(at(5, 2))).toBeGreaterThan(p.getY(at(5, 0)));
    expect(p.getY(at(5, 2))).toBeGreaterThan(p.getY(at(5, 4)));
    expect(Math.abs(p.getX(at(5, 4)))).toBeLessThan(Math.abs(p.getX(at(5, 0))));
    // The tip hangs below the quill.
    expect(p.getY(at(10, 2))).toBeLessThan(p.getY(at(0, 2)));
    // The inner edge (covered by the next feather) is darker than the outer one; near the quill it is darker than further out.
    expect(c.getX(at(5, 0))).toBeLessThan(c.getX(at(5, 4)));
    expect(c.getX(at(1, 3))).toBeLessThan(c.getX(at(5, 3)));
    // The upper side is the front of every triangle.
    g.computeBoundingBox();
    const n = g.getAttribute('normal');
    let up = 0;
    for (let i = 0; i < n.count; i++) if (n.getY(i) > 0) up++;
    expect(up).toBe(n.count);
    g.dispose();
  });
});
