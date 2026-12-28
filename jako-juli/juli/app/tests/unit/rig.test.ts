import { P } from '../../src/core/params';
import { Color, Mesh, Vector3 } from 'three';
import type { Object3D } from 'three';
import { describe, expect, it } from 'vitest';
import { neutralPose } from '../../src/core/world/pose';
import { microPose } from '../../src/core/behaviour/micro';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { BirdRig, PlaceholderBirdRig } from '../../src/renderer/rig';
import { irisColour, tailTipColour } from '../../src/renderer/rig/materials';
import { approxBirdCircles, STAND_CENTRE_HEIGHT } from '../../src/renderer/rig/proxies';
import { DIM } from '../../src/renderer/rig/skeleton';
import { MOCK_FLIGHT_SPAN, MOCK_LOOP_S, MOCK_STILL_TIMES, MOCK_STILLS, mockTimeline } from '../fixtures/mockSnapshots';

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };
const L = 140;
const PERCH_R = 9;

function pose(patch: Partial<PoseChannels> = {}): PoseChannels {
  return {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...patch,
  };
}

function kin(patch: Partial<BirdKinematics> = {}, p: Partial<PoseChannels> = {}): BirdKinematics {
  return { room: 'a', x: 600, y: 400, facing: 1, mode: 'perched', surfaceId: 'perch', lengthDip: L, pose: pose(p), ...patch };
}

/** A rig posed once: the first update snaps, so this is the settled pose for `k`. */
function posed(k: BirdKinematics, radius = PERCH_R, appearance = APPEARANCE): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  rig.setPerchRadius(radius);
  rig.update(k, appearance, 0);
  rig.object3d.updateWorldMatrix(true, true);
  return rig;
}

function world(rig: PlaceholderBirdRig, bone: string, local = new Vector3()): Vector3 {
  const b = rig.bone(bone);
  if (!b) throw new Error(`missing bone ${bone}`);
  return local.clone().applyMatrix4(b.matrixWorld);
}

function allFinite(root: Object3D): boolean {
  let ok = true;
  root.updateWorldMatrix(true, true);
  root.traverse((o) => {
    for (const v of o.matrixWorld.elements) if (!Number.isFinite(v)) ok = false;
  });
  return ok;
}

describe('placeholder rig: structure', () => {
  const rig = createPlaceholderRig();

  it('is marked as a placeholder and implements the BirdRig seam', () => {
    const asRig: BirdRig = rig;
    expect(asRig.placeholder).toBe(true);
    expect(typeof asRig.update).toBe('function');
    expect(typeof asRig.hitProxies).toBe('function');
    expect(typeof asRig.dispose).toBe('function');
    expect(typeof asRig.setPerchRadius).toBe('function');
  });

  it('has the full bone hierarchy', () => {
    const names = ['root', 'pelvis', 'spine', 'neck1', 'neck2', 'neck3', 'head', 'upperBeak', 'lowerBeak', 'eyeL', 'eyeR', 'lidL', 'lidR', 'tailBase'];
    for (const side of ['L', 'R']) {
      names.push(`shoulder${side}`, `elbow${side}`, `wrist${side}`, `thigh${side}`, `shank${side}`, `tarsus${side}`, `foot${side}`);
      for (const digit of [1, 2, 3, 4]) names.push(`toe${side}${digit}a`, `toe${side}${digit}b`);
      for (let i = 0; i < 7; i++) names.push(`primary${side}${i}`);
      for (let i = 0; i < 6; i++) names.push(`secondary${side}${i}`);
    }
    for (let i = 0; i < 7; i++) names.push(`tailFeather${i}`);
    for (const n of names) expect(rig.bone(n), n).toBeDefined();
  });

  it('chains the bones the way a skeleton does', () => {
    const chain = (leaf: string): string[] => {
      const out: string[] = [];
      let o: Object3D | null = rig.bone(leaf) ?? null;
      while (o) {
        if ((o as { isBone?: boolean }).isBone) out.push(o.name);
        o = o.parent;
      }
      return out;
    };
    expect(chain('toeL3b')).toEqual(['toeL3b', 'toeL3a', 'footL', 'tarsusL', 'shankL', 'thighL', 'pelvis', 'root']);
    expect(chain('lidR')).toEqual(['lidR', 'eyeR', 'head', 'neck3', 'neck2', 'neck1', 'spine', 'pelvis', 'root']);
    expect(chain('primaryR6')).toEqual(['primaryR6', 'wristR', 'elbowR', 'shoulderR', 'spine', 'pelvis', 'root']);
    expect(chain('tailFeather3')).toEqual(['tailFeather3', 'tailBase', 'pelvis', 'root']);
  });

  it('is zygodactyl: two toes forward and two back on each foot', () => {
    for (const side of ['L', 'R']) {
      const r = posed(kin({ mode: 'ground', surfaceId: 'ground' }), 0);
      const foot = world(r, `foot${side}`);
      const forward = [2, 3].map((d) => world(r, `toe${side}${d}b`).x - foot.x);
      const back = [1, 4].map((d) => world(r, `toe${side}${d}b`).x - foot.x);
      // On the ground the bird is near profile facing +x: front toes ahead, back toes behind.
      expect(Math.min(...forward)).toBeGreaterThan(2);
      expect(Math.max(...back)).toBeLessThan(-2);
    }
  });
});

describe('placeholder rig: feet on the perch', () => {
  const k = kin();
  const rig = posed(k);
  const axisY = -(k.y + PERCH_R);
  const toeR = DIM.toeRadius * L;
  const distToAxis = (p: Vector3): number => Math.hypot(p.y - axisY, p.z);

  it('puts both feet on top of the perch, one each side of the anchor', () => {
    for (const side of ['L', 'R']) {
      const f = world(rig, `foot${side}`);
      expect(f.y).toBeCloseTo(-k.y + toeR, 1);
      expect(Math.abs(f.z)).toBeLessThan(0.5);
      expect(Math.abs(f.x - k.x)).toBeGreaterThan(4);
      expect(Math.abs(f.x - k.x)).toBeLessThan(14);
    }
    expect(Math.sign(world(rig, 'footL').x - k.x)).toBe(-Math.sign(world(rig, 'footR').x - k.x));
  });

  it('wraps every toe around the perch: never inside it, never floating off it', () => {
    for (const side of ['L', 'R']) {
      for (const digit of [1, 2, 3, 4]) {
        const len = digit === 2 || digit === 3 ? DIM.toeFront : DIM.toeBack;
        const scale = digit === 2 ? 0.9 : digit === 1 ? 0.85 : 1;
        const mid = world(rig, `toe${side}${digit}b`);
        const tip = world(rig, `toe${side}${digit}b`, new Vector3(len[1] * scale, 0, 0));
        for (const p of [mid, tip]) {
          const d = distToAxis(p);
          // The toe's centre line sits one toe radius off the wood; splay costs a few percent.
          expect(d).toBeGreaterThan(PERCH_R + toeR * 0.9);
          expect(d).toBeLessThan(PERCH_R + toeR * 1.6);
        }
        // Wrapped means the tip is clearly below the top of the perch.
        expect(tip.y).toBeLessThan(-k.y - 2);
      }
    }
  });

  it('puts the front toes on the viewer side and the back toes behind the perch', () => {
    expect(world(rig, 'toeR3b').z).toBeGreaterThan(3);
    expect(world(rig, 'toeR2b').z).toBeGreaterThan(3);
    expect(world(rig, 'toeR1b').z).toBeLessThan(-3);
    expect(world(rig, 'toeR4b').z).toBeLessThan(-3);
  });

  it('opens the toes when the grip is released', () => {
    const open = posed(kin({}, { footL: { grip: 0, lift: 0, reach: 0 }, footR: { grip: 0, lift: 0, reach: 0 } }));
    const tipY = (r: PlaceholderBirdRig): number => world(r, 'toeR3b', new Vector3(DIM.toeFront[1], 0, 0)).y;
    expect(tipY(open)).toBeGreaterThan(tipY(rig) + 5);
  });

  it('lays the toes flat on a flat surface instead of wrapping', () => {
    const flat = posed(kin({ mode: 'ground', surfaceId: 'ground' }), 0);
    for (const digit of [1, 2, 3, 4]) {
      const tip = world(flat, `toeR${digit}b`, new Vector3(DIM.toeBack[1] * 0.85, 0, 0));
      expect(tip.y).toBeGreaterThan(-k.y - 1);
      expect(tip.y).toBeLessThan(-k.y + 2 * toeR + 1.5);
    }
  });

  it('keeps the body above the perch and the head on top', () => {
    const centre = world(rig, 'pelvis', DIM.centre.clone());
    expect((centre.y + k.y) / L).toBeCloseTo(STAND_CENTRE_HEIGHT, 1);
    expect(world(rig, 'head').y).toBeGreaterThan(centre.y + 0.2 * L);
  });
});

describe('placeholder rig: pose channels', () => {
  const rest = posed(kin());

  it('mirrors with the facing', () => {
    const left = posed(kin({ facing: -1 }));
    const tipR = world(rest, 'head', DIM.beakTip.clone());
    const tipL = world(left, 'head', DIM.beakTip.clone());
    expect(tipR.x - 600).toBeGreaterThan(10);
    expect(tipL.x - 600).toBeCloseTo(-(tipR.x - 600), 3);
    expect(tipL.y).toBeCloseTo(tipR.y, 3);
  });

  it('sleeping pose is clearly different: head tucked back, eyes shut, one foot up, fluffed', () => {
    const asleep = posed(kin({}, { headTuck: 1, eyeClosed: 1, fluff: 0.95, crouch: 0.4, footL: { grip: 1, lift: 1, reach: 0 } }));
    const beakAwake = world(rest, 'head', DIM.beakTip.clone());
    const beakAsleep = world(asleep, 'head', DIM.beakTip.clone());
    const neckAsleep = world(asleep, 'neck1');
    // Awake the beak points forward of the neck; asleep it lies behind it, over the back.
    expect(beakAwake.x).toBeGreaterThan(world(rest, 'neck1').x + 10);
    expect(beakAsleep.x).toBeLessThan(neckAsleep.x - 2);
    expect(beakAsleep.distanceTo(beakAwake)).toBeGreaterThan(0.2 * L);
    expect(asleep.bone('lidR')?.rotation.x).toBeCloseTo(-Math.PI, 6);
    expect(rest.bone('lidR')?.rotation.x).toBeCloseTo(0, 6);
    expect(world(asleep, 'footL').y).toBeGreaterThan(world(asleep, 'footR').y + 0.04 * L);
    const torso = (r: PlaceholderBirdRig): number => (r.bone('pelvis')?.children.find((c) => c instanceof Mesh) as Mesh).scale.y;
    expect(torso(asleep)).toBeGreaterThan(torso(rest) * 1.12);
  });

  it('spreads the wings and beats them above and below the body', () => {
    const span = (r: PlaceholderBirdRig): number => world(r, 'wristL').distanceTo(world(r, 'wristR'));
    const fly = (wingFlap: number): PlaceholderBirdRig => posed(kin({ mode: 'flying', surfaceId: null }, { bodyPitch: -0.6, wingSpread: 1, wingFlap }), 0);
    expect(span(rest)).toBeLessThan(0.32 * L);
    expect(span(fly(0))).toBeGreaterThan(0.6 * L);
    const up = fly(1);
    const down = fly(-1);
    const body = world(up, 'pelvis', DIM.centre.clone()).y;
    expect(Math.min(world(up, 'wristL').y, world(up, 'wristR').y)).toBeGreaterThan(body + 0.08 * L);
    expect(Math.max(world(down, 'wristL').y, world(down, 'wristR').y)).toBeLessThan(body);
    // Primaries reach well beyond the wrist when spread: a real wing, not a stub.
    const tip = world(fly(0), 'primaryR6', new Vector3(0, 0, 0.3));
    expect(tip.distanceTo(world(fly(0), 'shoulderR'))).toBeGreaterThan(0.55 * L);
  });

  it('stretches one wing and the leg on its side down and back; the other side stays as it was', () => {
    for (const side of [1, -1] as const) {
      const [own, other] = side === 1 ? ['R', 'L'] : ['L', 'R'];
      // The pose of the movement itself, in its middle.
      const at = neutralPose();
      microPose({ id: 'wingStretch', t: 2.5, dur: 5, fireAt: -1, fired: true, held: 0, a: side }, at);
      const s = posed(kin({}, at));
      // The same bird, leaning as far, with nothing stretched.
      const still = posed(kin({}, { ...at, wingSpread: 0, wingSide: 0, legBack: 0, tailFan: 0 }));
      expect(world(s, `wrist${other}`).distanceTo(world(still, `wrist${other}`))).toBeLessThan(1e-6);
      expect(world(s, `foot${other}`).distanceTo(world(still, `foot${other}`))).toBeLessThan(1e-6);
      const tip = world(s, `primary${own}6`, new Vector3(0, 0, 0.3));
      const shoulder = world(s, `shoulder${own}`);
      expect(tip.y).toBeLessThan(shoulder.y - 0.3 * L);
      // Back along the flank, more than out to the side (the bird faces right, its side is towards the viewer).
      expect(shoulder.x - tip.x).toBeGreaterThan(0.1 * L);
      expect(shoulder.x - tip.x + shoulder.y - tip.y).toBeGreaterThan(1.5 * Math.abs(tip.z - shoulder.z));
      expect(tip.distanceTo(shoulder)).toBeGreaterThan(1.2 * world(still, `primary${own}6`, new Vector3(0, 0, 0.3)).distanceTo(world(still, `shoulder${own}`)));
      // The bird faces right: back is to the left.
      const foot = world(s, `foot${own}`);
      expect(foot.x).toBeLessThan(world(still, `foot${own}`).x - 0.08 * L);
      expect(foot.y).toBeLessThan(world(s, `thigh${own}`).y);
    }
  });

  it('opens the tail on the side of the stretched wing; its other edge stays where it was', () => {
    const end = new Vector3(0, 0, 0.25);
    const still = posed(kin());
    for (const side of [1, -1] as const) {
      const s = posed(kin({}, { wingSpread: 0.75, wingSide: side, tailFan: 0.5 }));
      const [own, other] = side === 1 ? ['tailFeather6', 'tailFeather0'] : ['tailFeather0', 'tailFeather6'];
      const moved = (name: string): number => world(s, name, end).distanceTo(world(still, name, end));
      expect(moved(other)).toBeLessThan(0.01 * L);
      expect(moved(own)).toBeGreaterThan(0.08 * L);
    }
  });

  it('anchors the body centre on the kinematic point while flying', () => {
    const fly = posed(kin({ mode: 'flying', surfaceId: null, x: 300, y: 200 }, { bodyPitch: -0.6, wingSpread: 1 }), 0);
    const c = world(fly, 'pelvis', DIM.centre.clone());
    expect(c.x).toBeCloseTo(300, 6);
    expect(c.y).toBeCloseTo(-200, 6);
    // Level flight: head ahead of the tail at about the same height.
    const head = world(fly, 'head');
    const tail = world(fly, 'tailBase');
    expect(head.x - tail.x).toBeGreaterThan(0.3 * L);
    expect(Math.abs(head.y - tail.y)).toBeLessThan(0.14 * L);
  });

  it('rears up, fans the tail and throws the legs forward in the landing flare', () => {
    const cruise = posed(kin({ mode: 'flying', surfaceId: null }, { bodyPitch: -0.6, wingSpread: 1 }), 0);
    const flare = posed(kin({ mode: 'flying', surfaceId: null }, { bodyPitch: 0.9, wingSpread: 1, tailFan: 1, legsForward: 1, footL: { grip: 0, lift: 0, reach: 0 }, footR: { grip: 0, lift: 0, reach: 0 } }), 0);
    const rise = (r: PlaceholderBirdRig): number => world(r, 'head').y - world(r, 'tailBase').y;
    expect(rise(flare)).toBeGreaterThan(rise(cruise) + 0.3 * L);
    const fan = (r: PlaceholderBirdRig): number => world(r, 'tailFeather0', new Vector3(0, 0, 0.25)).distanceTo(world(r, 'tailFeather6', new Vector3(0, 0, 0.25)));
    expect(fan(flare)).toBeGreaterThan(fan(cruise) * 3);
    // The feet are held out to where the bird will stand: the core ends a flight with the body
    // centre at standing height over the place, so that is straight under the centre. (Until
    // 10 Dec 2026 this asked for feet 0.1 L ahead of the centre; feet thrown ahead met the
    // perch a fifth of a body length off and were pulled back after the landing.)
    const under = (r: PlaceholderBirdRig): Vector3 =>
      world(r, 'footL').add(world(r, 'footR')).multiplyScalar(0.5).sub(world(r, 'pelvis', DIM.centre.clone()));
    const out = under(flare);
    expect(Math.abs(out.x)).toBeLessThan(0.02 * L);
    expect(Math.abs(out.z)).toBeLessThan(0.02 * L);
    expect(-out.y).toBeGreaterThan((P('world.centreHeightLen') - DIM.toeRadius - 0.015) * L);
    expect(-out.y).toBeLessThan((P('world.centreHeightLen') - DIM.toeRadius + 0.015) * L);
    // In cruise they are carried drawn up, well above that.
    expect(-under(cruise).y).toBeLessThan(-out.y - 0.05 * L);
  });

  it('opens the beak, lifts the tail, leans and crouches as told', () => {
    // Gape: distance from the tip of the lower mandible to the palate (base of the upper beak).
    const gape = (r: PlaceholderBirdRig): number => world(r, 'lowerBeak', new Vector3(0.052, 0.004, 0)).distanceTo(world(r, 'upperBeak', new Vector3(0.03, -0.01, 0)));
    expect(gape(posed(kin({}, { beakOpen: 1 })))).toBeGreaterThan(gape(rest) + 0.02 * L);
    expect(gape(posed(kin({}, { beakOpen: 0.5 })))).toBeGreaterThan(gape(rest) + 0.008 * L);
    const tailTip = (r: PlaceholderBirdRig): number => world(r, 'tailFeather3', new Vector3(0, 0, 0.27)).y;
    expect(tailTip(posed(kin({}, { tailLift: 1 })))).toBeGreaterThan(tailTip(rest) + 0.15 * L);
    const lean = posed(kin({}, { lean: 1, headPitch: -0.5 }));
    expect(world(lean, 'head', DIM.beakTip.clone()).y).toBeLessThan(world(rest, 'head', DIM.beakTip.clone()).y - 0.25 * L);
    expect(world(lean, 'head', DIM.beakTip.clone()).x).toBeGreaterThan(world(rest, 'head', DIM.beakTip.clone()).x + 0.05 * L);
    // Leaning into a cup must not pull the feet off the perch.
    expect(world(lean, 'footR').y).toBeCloseTo(world(rest, 'footR').y, 1);
    expect(world(posed(kin({}, { crouch: 1 })), 'pelvis').y).toBeLessThan(world(rest, 'pelvis').y - 0.03 * L);
  });

  it('turns and tilts the head', () => {
    const beak = (r: PlaceholderBirdRig): Vector3 => world(r, 'head', DIM.beakTip.clone()).sub(world(r, 'head'));
    const turned = beak(posed(kin({}, { headYaw: 1.2 })));
    expect(turned.distanceTo(beak(rest))).toBeGreaterThan(0.06 * L);
    expect(beak(posed(kin({}, { headPitch: 0.6 }))).y).toBeGreaterThan(beak(rest).y + 0.05 * L);
    const eyeDrop = (r: PlaceholderBirdRig): number => world(r, 'eyeR', new Vector3(0, 0, 0.07)).y - world(r, 'eyeL', new Vector3(0, 0, 0.07)).y;
    expect(Math.abs(eyeDrop(posed(kin({}, { headRoll: 0.5 }))) - eyeDrop(rest))).toBeGreaterThan(0.03 * L);
  });

  it('lifts a foot towards the beak when it reaches', () => {
    const reach = posed(kin({}, { footR: { grip: 0.6, lift: 0.5, reach: 1 } }));
    const beakTip = world(reach, 'head', DIM.beakTip.clone());
    expect(world(reach, 'footR').distanceTo(beakTip)).toBeLessThan(world(rest, 'footR').distanceTo(world(rest, 'head', DIM.beakTip.clone())) * 0.6);
    expect(world(reach, 'footL').y).toBeCloseTo(world(rest, 'footL').y, 1);
  });

  it('clings to a vertical pole when climbing', () => {
    const climb = posed(kin({ mode: 'climbing', surfaceId: 'pole', x: 500, y: 300 }), 7);
    for (const side of ['L', 'R']) {
      const f = world(climb, `foot${side}`);
      // Feet on the near side of the pole (the bird faces it), one above the other.
      expect(f.x).toBeCloseTo(500 - DIM.toeRadius * L, 1);
    }
    expect(Math.abs(world(climb, 'footL').y - world(climb, 'footR').y)).toBeGreaterThan(0.06 * L);
    expect(world(climb, 'pelvis', DIM.centre.clone()).x).toBeLessThan(500 - 0.05 * L);
  });

  it('scales with lengthDip and appearance.scale', () => {
    const big = posed(kin({ lengthDip: 260 }), PERCH_R, { ...APPEARANCE, scale: 0.99 });
    expect(big.object3d.scale.x).toBeCloseTo(260 * 0.99, 9);
    const h = (r: PlaceholderBirdRig): number => world(r, 'head').y - world(r, 'footR').y;
    expect(h(big) / h(rest)).toBeGreaterThan(1.6);
  });
});

describe('placeholder rig: appearance', () => {
  it('iris goes from light grey over straw to pale yellow', () => {
    const grey = irisColour(0.33);
    const straw = irisColour(0.66);
    const yellow = irisColour(1);
    expect(Math.abs(grey.r - grey.b)).toBeLessThan(0.05);
    expect(straw.r - straw.b).toBeGreaterThan(0.2);
    expect(yellow.r - yellow.b).toBeGreaterThan(0.25);
    expect(yellow.g).toBeGreaterThan(straw.g);
    expect(irisColour(0).r).toBeLessThan(grey.r);
    expect(irisColour(5).equals(yellow)).toBe(true);
  });

  it('juvenile dark tail tips fade into the adult red', () => {
    const juvenile = tailTipColour(0);
    const adult = tailTipColour(1);
    const half = tailTipColour(0.5);
    expect(juvenile.r).toBeLessThan(0.1);
    expect(adult.r).toBeGreaterThan(0.5);
    expect(adult.r).toBeGreaterThan(adult.g * 3);
    expect(half.r).toBeGreaterThan(juvenile.r);
    expect(half.r).toBeLessThan(adult.r);
  });

  it('applies iris tone and tail maturity to the materials it draws with', () => {
    const colours = (appearance: Snapshot['appearance']): Color[] => {
      const rig = posed(kin(), PERCH_R, appearance);
      const found = new Map<string, Color>();
      rig.object3d.traverse((o) => {
        if (o instanceof Mesh && o.parent && 'color' in o.material) found.set(o.parent.name + ':' + found.size, (o.material as { color: Color }).color.clone());
      });
      return [...found.values()];
    };
    const young = colours({ ...APPEARANCE, irisTone: 0.33, tailAdultFrac: 0 });
    const old = colours({ ...APPEARANCE, irisTone: 1, tailAdultFrac: 1 });
    const has = (list: Color[], c: Color): boolean => list.some((k) => Math.abs(k.r - c.r) + Math.abs(k.g - c.g) + Math.abs(k.b - c.b) < 1e-6);
    expect(has(young, irisColour(0.33))).toBe(true);
    expect(has(old, irisColour(1))).toBe(true);
    expect(has(young, tailTipColour(0))).toBe(true);
    expect(has(old, tailTipColour(0))).toBe(false);
  });
});

describe('placeholder rig: robustness', () => {
  it('stays finite over the whole fixture timeline and every still', () => {
    const rig = createPlaceholderRig();
    for (let t = 0; t < MOCK_LOOP_S; t += 0.05) {
      const s = mockTimeline(t);
      const surface = s.surfaces.find((f) => f.id === s.bird.surfaceId);
      rig.setPerchRadius(surface ? surface.radiusDip : 0);
      rig.update(s.bird, s.appearance, 0.05);
      if (Math.round(t * 20) % 10 === 0) expect(allFinite(rig.object3d), `t=${t}`).toBe(true);
    }
    for (const [name, s] of Object.entries(MOCK_STILLS)) {
      rig.update(s.bird, s.appearance, 0.05);
      expect(allFinite(rig.object3d), name).toBe(true);
    }
  });

  it('survives degenerate input', () => {
    const rig = createPlaceholderRig();
    rig.setPerchRadius(Number.NaN);
    rig.update(kin(), APPEARANCE, Number.NaN);
    rig.update(kin({ lengthDip: 0 }), { ...APPEARANCE, scale: 0 }, -1);
    rig.update(kin({}, { crouch: 9, lean: 9, bodyPitch: -9, wingSpread: 9, wingFlap: 9, legsForward: 9, footL: { grip: 9, lift: 9, reach: 9 } }), APPEARANCE, 10);
    expect(allFinite(rig.object3d)).toBe(true);
    expect(rig.hitProxies().every((c) => Number.isFinite(c.x) && Number.isFinite(c.y) && c.r > 0)).toBe(true);
  });

  it('keeps the body continuous when the anchor switches between feet and body centre', () => {
    const rig = createPlaceholderRig();
    const [t0, t1] = MOCK_FLIGHT_SPAN;
    let prev: Vector3 | null = null;
    let worst = 0;
    let modeChanges = 0;
    let lastMode = '';
    for (let t = t0 - 1; t < t1 + 0.5; t += 1 / 60) {
      const s = mockTimeline(t);
      rig.setPerchRadius(s.bird.mode === 'perched' ? PERCH_R : 0);
      rig.update(s.bird, s.appearance, 1 / 60);
      rig.object3d.updateWorldMatrix(true, true);
      const c = world(rig, 'pelvis', DIM.centre.clone());
      if (prev) worst = Math.max(worst, Math.hypot(c.x - prev.x, c.y - prev.y));
      if (lastMode && lastMode !== s.bird.mode) modeChanges++;
      lastMode = s.bird.mode;
      prev = c;
    }
    expect(modeChanges).toBe(2);
    // Cruise speed in the fixture is below 12 DIP per frame; a pop would be far larger.
    expect(worst).toBeLessThan(12);
  });

  it('settles onto the surface after landing', () => {
    const rig = createPlaceholderRig();
    const t = (MOCK_STILL_TIMES.touchdown as number) + 1.2;
    for (let u = t - 3; u <= t; u += 1 / 60) {
      const s = mockTimeline(u);
      rig.setPerchRadius(0);
      rig.update(s.bird, s.appearance, 1 / 60);
    }
    rig.object3d.updateWorldMatrix(true, true);
    const s = mockTimeline(t);
    expect(s.bird.mode).toBe('ground');
    const lowest = Math.min(world(rig, 'footL').y, world(rig, 'footR').y);
    expect(lowest).toBeCloseTo(-s.bird.y + DIM.toeRadius * s.bird.lengthDip * s.appearance.scale, 0);
  });
});

describe('hit proxies', () => {
  it('cover the posed bird in room DIP', () => {
    const k = kin();
    const rig = posed(k);
    const circles = rig.hitProxies();
    expect(circles.length).toBeGreaterThanOrEqual(4);
    const inside = (p: Vector3): boolean => circles.some((c) => Math.hypot(p.x - c.x, -p.y - c.y) <= c.r);
    for (const bone of ['head', 'pelvis', 'spine', 'neck2', 'tailBase', 'footL', 'footR', 'elbowR']) expect(inside(world(rig, bone)), bone).toBe(true);
    expect(inside(world(rig, 'head', DIM.beakTip.clone()))).toBe(true);
    for (const c of circles) {
      // y is DIP (down): everything is above or just below the feet, near the anchor.
      expect(c.y).toBeLessThan(k.y + 0.2 * L);
      expect(Math.hypot(c.x - k.x, c.y - k.y)).toBeLessThan(0.75 * L);
    }
  });

  it('name the part each one covers: every bone lies in a circle of its own part (published for the neighbouring bird)', () => {
    const own = (circles: ReturnType<typeof posed>['hitProxies'] extends () => infer R ? R : never, part: string, p: Vector3): boolean =>
      circles.some((c) => c.part === part && Math.hypot(p.x - c.x, -p.y - c.y) <= c.r);
    const still = posed(kin());
    const c0 = still.hitProxies();
    expect(c0.every((c) => c.part !== undefined)).toBe(true);
    expect(own(c0, 'head', world(still, 'head'))).toBe(true);
    expect(own(c0, 'head', world(still, 'head', DIM.beakTip.clone()))).toBe(true);
    expect(own(c0, 'body', world(still, 'pelvis'))).toBe(true);
    expect(own(c0, 'neck', world(still, 'neck1'))).toBe(true);
    // The tail circle lies on the feathers behind the body (their root is inside the body's circle).
    expect(own(c0, 'tail', world(still, 'tailBase', new Vector3(-0.6 * DIM.tailLen, 0, 0)))).toBe(true);
    expect(own(c0, 'foot', world(still, 'footL'))).toBe(true);
    expect(own(c0, 'foot', world(still, 'footR'))).toBe(true);
    expect(c0.some((c) => c.part === 'wing')).toBe(false);
    const flying = posed(kin({ mode: 'flying', surfaceId: null }, { bodyPitch: -0.6, wingSpread: 1, wingFlap: 1 }), 0);
    const c1 = flying.hitProxies();
    expect(own(c1, 'wing', world(flying, 'wristL'))).toBe(true);
    expect(own(c1, 'wing', world(flying, 'wristR'))).toBe(true);
  });

  it('grow with the spread wings', () => {
    const k = kin({ mode: 'flying', surfaceId: null }, { bodyPitch: -0.6, wingSpread: 1, wingFlap: 1 });
    const rig = posed(k, 0);
    const circles = rig.hitProxies();
    const inside = (p: Vector3): boolean => circles.some((c) => Math.hypot(p.x - c.x, -p.y - c.y) <= c.r);
    expect(inside(world(rig, 'wristR'))).toBe(true);
    expect(inside(world(rig, 'wristL'))).toBe(true);
    expect(circles.length).toBeGreaterThan(posed(kin()).hitProxies().length);
  });

  it('the rig-free estimate overlaps the real proxies in every still', () => {
    const rig = createPlaceholderRig();
    for (const [name, s] of Object.entries(MOCK_STILLS)) {
      for (let i = 0; i < 90; i++) rig.update(s.bird, s.appearance, 1 / 30);
      const real = rig.hitProxies();
      const body = real[0];
      if (!body) throw new Error('no proxies');
      const approx = approxBirdCircles(s.bird, s.appearance.scale);
      expect(approx.some((c) => Math.hypot(c.x - body.x, c.y - body.y) <= c.r), name).toBe(true);
    }
  });
});

describe('dispose', () => {
  it('detaches the rig and releases its GPU resources', () => {
    const rig = createPlaceholderRig();
    const parent = new Mesh();
    parent.add(rig.object3d);
    let disposed = 0;
    rig.object3d.traverse((o) => {
      if (o instanceof Mesh) o.geometry.addEventListener('dispose', () => disposed++);
    });
    rig.dispose();
    expect(rig.object3d.parent).toBeNull();
    expect(disposed).toBeGreaterThan(50);
  });
});
