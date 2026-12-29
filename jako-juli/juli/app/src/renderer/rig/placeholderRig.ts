/**
 * The bird's rig: a skeleton posed from the channels the core sends, with critically damped
 * smoothing, breathing and a slight tail lag as the only additions. Built from code it is the
 * stand-in bird ("GEÇİCİ MODEL"); once a model skin is attached (`attachSkin`) the same bones
 * carry the model instead, and only the legs, the open wings and the eyes stay code-built.
 */
import { Box3, Color, Group, Matrix4, Mesh, Quaternion, RepeatWrapping, Skeleton as BoneSet, SkinnedMesh, Vector3 } from 'three';
import type { Bone, BufferGeometry, MeshStandardMaterial, Object3D, Texture } from 'three';
import { P } from '../../core/params';
import type { BirdKinematics, BirdMode, FootPose, Snapshot, WingBeat } from '../../core/types';
import { hopNow } from '../../core/world/hop';
import { irisColour, tailTipColour } from './materials';
import { dressWing, FEATHER_SLAT } from './featherWing';
import type { WingDress } from './featherWing';
import { MODEL, MORPH_FLIGHT, MORPH_FLUFF, SKIN_BONES } from './modelSkin';
import { Preen } from './preen';
import type { NeckRest } from './preenNeck';
import {
  beakDownAt,
  CENTRE_OVER_FEET,
  beakTipAt,
  eyeTipLine,
  neckFold,
  REACH_BEAK_LINE,
  REACH_BEND_SPREAD,
  REACH_STRETCH_MAX,
  reachBeakBounds,
  solveBeakDown,
  bodyAngleFromPitch,
  clamp,
  createPoseSmoother,
  footStep,
  headingTarget,
  lerp,
  mapPose,
  openShare,
  phaseDelta,
  REACH_LEAN,
  rearedTurn,
  REST_BODY_ANGLE,
  smoothPose,
  smoothstep,
  solveBeak,
  springStep,
  tailPitchFor,
  toeCurl,
  twoBoneAngle,
} from './pose';
import type { BeakChain, BeakDown, BeakDownPoints, JointAngles, Spring, WingAngles } from './pose';
import { buildSkeleton, DIM } from './skeleton';
import { D_LEAN, applyReach, solveShape } from '../../core/body/reachPose';
import type { LegBones, Skeleton, ToeBones, WingBones } from './skeleton';
import type { BirdRig, HitCircle, PartBox, RestBox } from './types';

const UP = new Vector3(0, 1, 0);
const DOWN = new Vector3(0, -1, 0);
const X = new Vector3(1, 0, 0);
const Z = new Vector3(0, 0, 1);
const HIP_MID = new Vector3(DIM.hip.x, DIM.hip.y, 0);
const THIGH_REST = new Vector3(0.74, -0.64, 0.2).normalize();
/** Lateral distance of each foot from the contact point (bird units). */
const FOOT_SPACING = 0.058;
/**
 * How far towards the viewer the bird is moved while flying, DIP. None: the bird flies in the
 * plane it stands in, so one wing beats in front of a branch or a bowl and the other behind
 * it, as the depth of the scene has it. (It used to be drawn 120 DIP nearer, in front of
 * everything; that hid where it flew through its furniture and drew both wings over things it
 * was passing above. The world now keeps the flight clear of what is solid.)
 */
const AIR_DEPTH_DIP = 0;
/** How quickly the body pitch and the neck curl of a reach follow the shape the chain is solved to (rad/s). */
const REACH_SHAPE_OMEGA = 24;
/**
 * How quickly the body, the neck, the head and the tail go back to the bird's own pose when a reach is let go (rad/s).
 * Half the pace of following: at 24 a neck curled 1.9-2.4 rad under a thing touched from below came back
 * 0.26-0.31 rad a frame for four frames (motion film of 17 Dec 2026, seeds 51 and 2024, motor session);
 * at 12 it is about 0.18. Chosen by eye on the film, no source.
 */
const REACH_RELEASE_OMEGA = REACH_SHAPE_OMEGA / 2;
/** The curl of a neck reaching to the side is shared equally by its three joints. */
const SIDE_SPREAD: readonly [number, number, number] = [1 / 3, 1 / 3, 1 / 3];
/** Share of the body turned to the side (|cos| of its turn) from which a reach begins to be drawn, and from which in full. */
const BOWL_TURN_FROM = 0.2;
const BOWL_TURN_FULL = 0.95;
/** Steps in which the reach solution is followed out from the free pose (see `reachBeak`). */
const REACH_STEPS = 8;
const REACH_STANCE_OMEGA = 9;
/** Pose channels the chain from the feet to the beak is mapped from (core/body/pose mapPose). */
const REACH_CHANNELS = ['bodyPitch', 'crouch', 'lean', 'headPitch', 'headTuck'] as const;
/** How quickly the body settles onto a new anchor after a mode change (rad/s). */
const ANCHOR_EASE_OMEGA = 14;
/** How fast what a hop left of its open legs dies away into the posture after it, rad/s (as the crouch follows, `body.omega.crouch`). */
const LEGS_SETTLE_OMEGA = P('body.omega.crouch');
/** How fast a foot raised in a turn on the spot is put down as a hop begins, rad/s: down before the crouch is over (`hop.crouchS`). */
const FEET_STILL_OMEGA = 6 / P('hop.crouchS');
/** Turning this fast on the ground, rad/s, the bird steps round with full steps. */
const TURN_STEP_RATE = 3;
/**
 * Stepping cycles a second while turning on the spot. On a perch a real grey sets a foot down
 * every 0.35-0.45 s while it comes round (films, docs/TEST-SONUCLARI.md section 26).
 */
const TURN_CADENCE_HZ: Record<BirdMode, number> = { perched: 1.3, ground: 2.2, climbing: 2.2, flying: 0 };
/**
 * How fast the body comes round to a new heading: a critically damped spring, rad/s (it has
 * settled after about 4.7 / omega seconds). Films of real greys: half a turn on a branch takes
 * about a second (a quarter turn 0.4-1.1 s), on the floor 0.75-1.5 s, at 80-240 degrees a
 * second; never the third of a second this bird took.
 */
const TURN_OMEGA: Record<BirdMode, number> = { perched: 4.5, ground: 4.2, climbing: 6, flying: 9 };
/** A body that turns to reach into a cup comes round at this rate (the beak has a place to be at). */
const REACH_TURN_OMEGA = 9;
/**
 * The head goes ahead of a turn: by as much as the body still has to come round, at most this
 * far, rad (films: 45-60 degrees, the body follows), and this fast (rad/s; a turn of the head
 * takes 0.1-0.3 s). More than this bows the head down over the breast (seen in the preview).
 */
const HEAD_LEAD_MAX = 1.0;
const HEAD_LEAD_OMEGA = 16;
/** Which way the neck turns for a heading that grows (set by the test that measures the beak's heading). */
const HEAD_LEAD_SIGN = -1;
/** How near its shortest and its longest a leg begins to give, bird units. */
const LEG_SOFT = 0.02;

/**
 * `d` kept within lo..hi with no kink at either end: within `m` of an end it closes on it as a
 * square, so that the angle of a two-bone chain (which goes as the root of what is left) runs
 * evenly.
 */
export function softRange(d: number, lo: number, hi: number, m: number): number {
  const up = (x: number): number => (x <= 0 ? 0 : x >= 2 * m ? x - m : (x * x) / (4 * m));
  return hi - up(hi - (lo + up(d - lo + m)) + m);
}

/** Where the foot of a stretched leg is, seen from its hip along the body: straight back beside the tail (down and back in the room, for a bird that sits upright), bird units. */
const LEG_BACK = new Vector3(-0.24, -0.02, 0.05);
/** Share of the way the thigh swings from its rest direction towards the foot. */
const THIGH_FOLLOW = 0.3;
/** In a hop the thigh opens too as the leg pushes the body off: the share at full reach, and the distances from hip to foot between which it grows, bird units. */
const HOP_THIGH_FOLLOW = 0.7;
const HOP_THIGH_FROM = 0.05;
const HOP_THIGH_TO = 0.3;
/** Height of the body centre over the feet of a standing bird, bird units (the core's own figure). */
const STAND_CENTRE = P('world.centreHeightLen');
/** How fast the length of the steps follows the bird's speed, rad/s. */
const STRIDE_OMEGA = 14;
/** How fast the beat of the wings sets in and dies away, rad/s (settled in about 0.15 s). */
const BEAT_SHARE_OMEGA = 28;
/** The beat runs on at its own rate while it dies away, rad/s. */
const BEAT_RATE = 2 * Math.PI * P('flight.wingbeatHz');
/** The core's stroke is followed while it runs on by a step like this between two drawn frames, rad. */
const BEAT_STEP_MIN = 1e-4;
const BEAT_STEP_MAX = Math.PI;
/** The code-built eye is drawn at this share of its size so that it fits the model's eye. */
const SKIN_EYE_SCALE = (MODEL.eyeRadius * MODEL.scale) / 0.019;
/**
 * Wings are part of the model's body while folded. As the wing opens (the `wingSpread` channel)
 * the feathered wing grows out of the shoulder over this range, and the folded wing is drawn
 * into the body over the range below.
 */
const SKIN_WING_GROWS: [number, number] = [0.18, 0.45];
const SKIN_BODY_SLEEKS: [number, number] = [0.2, 0.7];
/** Size of the open wing under the model, as a multiple of the stand-in's wing (tip about 0.85 body lengths out). */
const SKIN_WING_SIZE = 1.3;
/** The model's tail is drawn for a steep perching body; on the ground it is carried this much higher, rad. */
const SKIN_GROUND_TAIL_LIFT = 0.5;
/** Width of the model's tail at full fan, as a multiple of its closed width. */
const SKIN_TAIL_FAN = 1.7;
/**
 * The model's closed tail is 0.14 units to each side, 0.84 from its root (measured on the mesh, 23 Dec 2026):
 * opened on one side only it turns by the angle its half grows, so the other edge stays in place.
 * Per rad of the stand-in's turn (0.5 at full fan).
 */
const SKIN_TAIL_SIDE = Math.atan((0.14 * (SKIN_TAIL_FAN - 1)) / 0.84) / 0.5;
/**
 * A tail that comes against a solid thing (the rim of a bowl, the toy) rests on it: it is
 * pushed up, at most this far, rad (up to about level with the back), in steps of this size.
 */
const TAIL_REST_MAX = 1.1;
const TAIL_REST_STEP = 0.025;
/** Half the thickness of the closed tail, bird units: its underside must be clear of the thing. */
const TAIL_REST_HALF_THICK = 0.025;
/** Shares of the tail's length, from its root, that are tested against things (the root is in the body). */
const TAIL_REST_SAMPLES = [0.3, 0.45, 0.6, 0.75, 0.9, 1];
/** When the thing is gone the tail sinks back this fast (rad/s); pushed, it gives way at once. */
const TAIL_REST_OMEGA = 7;
/** The bare part of the leg is drawn this much thicker under the model than under the stand-in. */
const SKIN_LEG_GIRTH = 1.3;
/** Tone of the legs once they carry the picture of their skin (it is dark already). */
const SKIN_LEG_TONE = 0xc9c7c8;
/** Depth of a breath as a share of full fluffing. */
const SKIN_BREATH = 0.07;
/**
 * Head tucked away for sleep, under the model: its neck is short and its head large, so the head
 * does not swing down the back like the stand-in's. It turns back over the shoulder about the
 * upright neck instead (a twist along each neck bone, the rest in the head joint, rad at full
 * tuck) and dips the beak towards the back feathers.
 */
const SKIN_TUCK_TWIST: [number, number, number] = [0.5, 0.6, 0.6];
const SKIN_TUCK_HEAD_TURN = 0.75;
/** Share of a tilt of the head (about the line it looks along) that neck1..3 take; the head takes the rest. */
const NECK_ROLL_SHARE: [number, number, number] = [0, 0.15, 0.25];
/** Turn of the head in a reach (`headReach`), rad, up to which the neck still twists, and from which it only bends round the shoulder. */
const GAZE_TURN_MAX = 0.9;
const REACH_TURN_FROM = 2.3;
const SKIN_TUCK_HEAD_DIP = 0.4;
/** Colour of the closed eyelid under the model: the bare skin around its eye. */
const SKIN_LID_COLOUR = 0x9d9c9a;

/** A model prepared for the rig's skeleton (see modelSkin.ts). */
export interface SkinSource {
  geometry: BufferGeometry;
  material: MeshStandardMaterial;
  /** Material of the open wing's feathers (see featherWing.ts). */
  feathers: MeshStandardMaterial;
  /** A small repeating picture of the scaly skin of the legs and toes. */
  legSkin?: Texture;
  dispose(): void;
}

/** The pose the model was made in: sitting upright on a perch, head level, wings folded. */
const REFERENCE_KIN: BirdKinematics = {
  room: '',
  x: 0,
  y: 0,
  facing: 1,
  mode: 'perched',
  surfaceId: 'perch',
  lengthDip: 1,
  pose: {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
  },
};
const REFERENCE_APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 1, moulting: false, plumageCare: 1, scale: 1 };

const STRIDE: Record<BirdMode, number> = { perched: 0.07, ground: 0.15, climbing: 0.09, flying: 0 };
const STEP_LIFT: Record<BirdMode, number> = { perched: 0.022, ground: 0.04, climbing: 0.022, flying: 0 };

// Scratch objects: `update` runs every frame and must not allocate.
const v1 = new Vector3();
const PART_BOX = new Box3();
/** Vertices of the model read at most for the parts' rectangles (the rest are skipped evenly). */
const PART_VERTICES = 12000;
/** The part each skin bone (SKIN_BONES order) belongs to. */
const PART_OF_SKIN_BONE: ReadonlyArray<PartBox['part']> = SKIN_BONES.map((b) =>
  b === 'pelvis' ? 'body' : b.startsWith('neck') ? 'neck' : b === 'tailBase' ? 'tail' : 'head',
);
const v2 = new Vector3();
const v3 = new Vector3();
const v4 = new Vector3();
const q1 = new Quaternion();
const q2 = new Quaternion();
const qNeckParent = new Quaternion();
const qNeckLocal = new Quaternion();
const vNeckFacing = new Vector3();
const m1 = new Matrix4();
const kRest = new Vector3();
const kFootAir = new Vector3();
const kFootUnder = new Vector3();
const kFootSurf = new Vector3();
const kFootQ = new Quaternion();
const kLegA: [Quaternion, Quaternion, Quaternion] = [new Quaternion(), new Quaternion(), new Quaternion()];
const kSide = new Vector3();
const kHinge = new Vector3();
const fX = new Vector3();
const fY = new Vector3();
const fZ = new Vector3();
const fM = new Matrix4();

/**
 * Orientation of a bone that lies along `dir` (a bone's length is its own -y) and bends about
 * `hinge` (its own z, as near to it as `dir` allows).
 */
function frameAlong(out: Quaternion, dir: Vector3, hinge: Vector3): Quaternion {
  const y = fY.copy(dir).negate();
  const z = fZ.copy(hinge).addScaledVector(y, -hinge.dot(y));
  if (z.lengthSq() < 1e-8) return out.setFromUnitVectors(DOWN, dir);
  z.normalize();
  return out.setFromRotationMatrix(fM.makeBasis(fX.crossVectors(y, z), y, z));
}

const kKnee = new Vector3();
const kBend = new Vector3();
const kAnkle = new Vector3();
const kEnd = new Vector3();
const qThigh = new Quaternion();
const qShank = new Quaternion();
const qTarsus = new Quaternion();

class PlaceholderRig implements BirdRig {
  readonly object3d = new Group();
  private skin: SkinSource | null = null;
  private skinMesh: SkinnedMesh | null = null;
  /** The beak in the bird's own plumage (needs the model: the code-built stand-in has no feathers to go into). */
  private preen: Preen | null = null;
  private partOfVertex: Uint8Array | null = null;
  /** How near to and far from the viewer the drawn body reached at the last partBoxes. */
  private drawnDepth: { near: number; far: number } | null = null;
  /** Where on the skin the vent lies (see ventPoint), found once in the model's resting shape. */
  private ventVertex: { count: number; at: { a: number; b: number; f: number } | null } | null = null;
  private readonly skinTint = new Color(1, 1, 1);
  private wingMounts: Array<{ node: Object3D; mirror: 1 | -1; side: 'L' | 'R' }> = [];
  private wingDress: { L: WingDress; R: WingDress } | null = null;
  private readonly groundTail: Spring = { x: 0, v: 0 };
  /** How far the tail is pushed up by a thing it rests on, rad (`restTail`). */
  private readonly tailRest: Spring = { x: 0, v: 0 };
  /**
   * The tip of the tail in the frame of the tail's root bone. The stand-in's feathers run back
   * along the bone; the model's tail tip is taken from the model when it is attached.
   */
  private readonly tailTipLocal = new Vector3(-(DIM.tailLen + 0.035), 0, 0);
  /** How far the feathers that show hang below the tail's root bone, rad: none in the stand-in, the model's when it is attached. */
  private tailHang = 0;
  private readonly tailM = new Matrix4();
  private readonly tailP = new Vector3();
  /** Signed head tuck under the model: + over the left shoulder, - over the right. */
  private skinTuck = 0;

  private readonly sk: Skeleton = buildSkeleton();
  private readonly smoother = createPoseSmoother();
  /**
   * How much higher the hips are held than the posture has them, bird units: in a hop the legs open by the
   * hop's own motion (core/world/hop.ts), past standing as the feet leave and as they touch. After it what is
   * left of the difference to the posture (which follows behind) dies away.
   */
  private readonly legsOpen: Spring = { x: 0, v: 0 };
  /** Where the feet are in a hop from under the body, bird units; none otherwise. */
  private readonly hopFoot = { x: 0, y: 0 };
  /**
   * Where the feet stand beside the body and where their toes point, taken as they were put down: the body may
   * come round while it hops, but a foot that stands stays where it is (`still`: it steps no more in turning). `w` = share of that stance against the
   * one the body has now; it goes over into that in the air, and after the hop.
   */
  private readonly stance = { L: new Vector3(), R: new Vector3(), aheadL: 0, aheadR: 0, w: { x: 0, v: 0 } as Spring, still: { x: 0, v: 0 } as Spring, down: false, take: false };
  private readonly heading: Spring = { x: 0, v: 0 };
  private readonly grounded: Spring = { x: 1, v: 0 };
  private readonly stepAmp: Spring = { x: 0, v: 0 };
  private readonly bodyLag: Spring = { x: 0, v: 0 };
  private readonly turned: Spring = { x: 0, v: 0 };
  /** The core's values of the reach channels last frame (their speed carries over to the smoother). */
  private reachRaw: Partial<Record<(typeof REACH_CHANNELS)[number], number>> = {};
  /** The shape of a reach solved here for a snapshot that has none of the core's (an older core), last frame. */
  private ownShape: number[] | null = null;
  private readonly headLead: Spring = { x: 0, v: 0 };
  private chain: BeakChain | null = null;
  /** The chain with the neck drawn out (`neckStretch`), rebuilt from `chain` each frame. */
  private readonly drawn: { neck: [[number, number], [number, number], [number, number]]; head: [number, number] } = {
    neck: [[0, 0], [0, 0], [0, 0]],
    head: [0, 0],
  };
  private readonly tipNow: [number, number] = [0, 0];
  private primed = false;
  private alpha = 0;
  private perchRadiusDip = 0;
  private time = 0;
  private lastX = 0;
  private lastY = 0;
  private lastMode: BirdMode = 'perched';
  private lastRoom = '';
  private shownCentreX = 0;
  private shownCentreY = 0;
  /** The last beat of the wings the core gave, run on after it ends; how much of the wing's movement it still is. */
  private beatHeld: WingBeat | null = null;
  /** The phase of the stroke the core gave last; null while it gives none. */
  private beatSeen: number | null = null;
  private readonly beatShare: Spring = { x: 0, v: 0 };
  /**
   * The stepping cycle as the legs go through it. It follows the core's phase while that runs
   * forward; when the core's phase falls back to its start (the walk is over), the foot in the
   * air finishes its step instead of travelling its way backwards.
   */
  /** Where the toes pointed on the surface last stood on (kept through a take-off). */
  private readonly footAhead = new Vector3(0, 0, 1);
  private gait = 0;
  private lastPhase = 0;
  private gaitRate = 0;
  /** How far a foot travels in one step, bird units, signed along the screen's x and up the pole. */
  private readonly strideX: Spring = { x: 0, v: 0 };
  private readonly strideY: Spring = { x: 0, v: 0 };
  private readonly easeX: Spring = { x: 0, v: 0 };
  private readonly easeY: Spring = { x: 0, v: 0 };
  private tuckSide: 1 | -1 = -1;
  private scaleDip = 140;
  private readonly wingSpread = { L: 0, R: 0 };
  private readonly surfaceNormal = new Vector3(0, 1, 0);
  private readonly footRel = { L: new Vector3(), R: new Vector3() };
  private readonly pelvisQ = new Quaternion();
  private readonly pelvisP = new Vector3();
  private readonly headingVec = new Vector3(1, 0, 0);
  private readonly beakTip = new Vector3();

  constructor() {
    this.object3d.name = 'placeholderBird';
    this.object3d.add(this.sk.root);
  }

  /** true while the bird is the code-built stand-in. */
  get placeholder(): boolean {
    return this.skin === null;
  }

  setPerchRadius(dip: number): void {
    this.perchRadiusDip = Number.isFinite(dip) && dip > 0 ? dip : 0;
  }

  /** How far the tail is pushed up by what it rests on now, rad (see `restTail`). */
  get tailRestLift(): number {
    return this.tailRest.x;
  }

  restTail(things: readonly RestBox[], dtS: number): void {
    const tb = this.sk.tailBase;
    const parent = tb.parent;
    const standing = this.lastMode === 'perched' || this.lastMode === 'ground';
    const posed = tb.rotation.z;
    let need = 0;
    if (parent && standing && things.length > 0) {
      parent.updateWorldMatrix(true, false);
      const thick = TAIL_REST_HALF_THICK * this.scaleDip;
      const m = this.tailM;
      const p = this.tailP;
      const inside = (): boolean => {
        for (const k of TAIL_REST_SAMPLES) {
          p.copy(this.tailTipLocal).multiplyScalar(k).applyMatrix4(m);
          const x = p.x;
          const y = -p.y;
          for (const b of things) {
            if (x > b.x - thick && x < b.x + b.width + thick && y > b.y - thick && y < b.y + b.height + thick) return true;
          }
        }
        return false;
      };
      need = TAIL_REST_MAX;
      for (let lift = 0; lift <= TAIL_REST_MAX + 1e-9; lift += TAIL_REST_STEP) {
        tb.rotation.z = posed - lift;
        tb.updateMatrix();
        m.multiplyMatrices(parent.matrixWorld, tb.matrix);
        if (!inside()) {
          need = lift;
          break;
        }
      }
    }
    if (need >= this.tailRest.x || dtS <= 0) {
      this.tailRest.x = need;
      this.tailRest.v = 0;
    } else {
      springStep(this.tailRest, need, TAIL_REST_OMEGA, dtS);
    }
    tb.rotation.z = posed - this.tailRest.x;
    tb.updateMatrix();
  }

  /**
   * Put a model on the skeleton. The model was made in one pose (perched, head level); a second
   * rig is put into that pose to learn where its bones are, the joints the model bends at are
   * moved to where the model has them, and the model is bound there. From then on the model
   * follows the bones like the code-built parts did.
   */
  attachSkin(skin: SkinSource): void {
    if (this.skin) return;
    const ref = new PlaceholderRig();
    ref.update(REFERENCE_KIN, REFERENCE_APPEARANCE, 0);
    const root = ref.object3d;
    root.updateWorldMatrix(true, true);

    // Model axes (x forward, y up, z right; model units) -> the reference rig's root frame.
    const fwd = new Vector3(1, 0, 0).transformDirection(ref.sk.pelvis.matrixWorld);
    fwd.y = 0;
    fwd.normalize();
    const right = new Vector3(-fwd.z, 0, fwd.x);
    const k = MODEL.scale;
    const toRoot = new Matrix4().makeBasis(fwd.clone().multiplyScalar(k), new Vector3(0, k, 0), right.multiplyScalar(k));
    toRoot.setPosition(new Vector3(-MODEL.anchor[0], -MODEL.anchor[1], 0).applyMatrix4(toRoot));

    const moved: Array<[Object3D, Object3D]> = [];
    const move = (name: string, x: number, y: number, z = 0): void => {
      const node = name.startsWith('wing') ? ref.wingMount(name.endsWith('R') ? 'R' : 'L') : ref.sk.bones.get(name);
      const mine = name.startsWith('wing') ? this.wingMount(name.endsWith('R') ? 'R' : 'L') : this.sk.bones.get(name);
      if (!node || !node.parent || !mine) return;
      root.updateWorldMatrix(true, true);
      node.position.copy(node.parent.worldToLocal(new Vector3(x, y, z).applyMatrix4(toRoot)));
      moved.push([node, mine]);
    };
    const [nx, ny] = MODEL.neckBase;
    const [hx, hy] = MODEL.skullBase;
    (['neck1', 'neck2', 'neck3', 'head'] as const).forEach((name, i) => move(name, nx + ((hx - nx) * i) / 3, ny + ((hy - ny) * i) / 3));
    move('lowerBeak', MODEL.jaw[0], MODEL.jaw[1]);
    move('tailBase', MODEL.tailRoot[0], MODEL.tailRoot[1]);
    move('wingMountR', MODEL.shoulder[0], MODEL.shoulder[1], MODEL.shoulder[2]);
    move('wingMountL', MODEL.shoulder[0], MODEL.shoulder[1], -MODEL.shoulder[2]);
    // The code-built eye (iris, pupil, lid) sits in the model's eye, a little proud of the head.
    const eyeDepth = (0.07 + 0.55 * 0.019) * SKIN_EYE_SCALE / k;
    for (const side of ['R', 'L'] as const) {
      const sign = side === 'R' ? 1 : -1;
      move(`eye${side}`, MODEL.eye[0], MODEL.eye[1], sign * (MODEL.eye[2] - eyeDepth));
      for (const rig of [ref, this]) rig.sk.bones.get(`eye${side}`)?.scale.set(SKIN_EYE_SCALE, SKIN_EYE_SCALE, sign * SKIN_EYE_SCALE);
    }
    for (const [from, to] of moved) to.position.copy(from.position);
    this.chain = null;

    root.updateWorldMatrix(true, true);
    // The model's tail tip, in the frame of the tail's root bone (it is bound there as it is now).
    this.tailTipLocal.copy(ref.sk.tailBase.worldToLocal(new Vector3(MODEL.tailTip[0], MODEL.tailTip[1], 0).applyMatrix4(toRoot)));
    const mid = ref.sk.tailBase.worldToLocal(new Vector3(MODEL.tailMid[0], MODEL.tailMid[1], 0).applyMatrix4(toRoot));
    this.tailHang = Math.atan2(mid.y - this.tailTipLocal.y, mid.x - this.tailTipLocal.x);
    const bones: Bone[] = [];
    const inverses: Matrix4[] = [];
    for (const name of SKIN_BONES) {
      bones.push(this.sk.bones.get(name) as Bone);
      inverses.push((ref.sk.bones.get(name) as Bone).matrixWorld.clone().invert());
    }
    const refParent = ref.sk.neck[0].parent as Object3D;
    const myParent = this.sk.neck[0].parent as Object3D;
    const refNeck = [...ref.sk.neck, ref.sk.head];
    if (skin.geometry.getAttribute('normal') && skin.geometry.getAttribute('uv') && skin.geometry.getIndex()) {
      this.preen = new Preen({
        geometry: skin.geometry,
        material: skin.material,
        toParent: refParent.matrixWorld.clone().invert().multiply(toRoot),
        toHead: ref.sk.head.matrixWorld.clone().invert().multiply(toRoot),
        parent: myParent,
        neck: this.sk.neck,
        head: this.sk.head,
        rest: { at: refNeck.map((b) => b.position.clone()) as unknown as NeckRest['at'], turn: refNeck.map((b) => b.quaternion.clone()) as unknown as NeckRest['turn'] },
      });
    }
    ref.dispose();

    const mesh = new SkinnedMesh(skin.geometry, skin.material);
    mesh.name = 'birdSkin';
    mesh.frustumCulled = false;
    this.object3d.add(mesh);
    mesh.bind(new BoneSet(bones, inverses), toRoot);
    this.skin = skin;
    this.skinMesh = mesh;
    this.skinTint.copy(skin.material.color);

    // The model replaces the code-built body. Legs and eyes stay; the wing bones get feathers
    // that show once the wing opens (folded, the wing is part of the model's body).
    const m = this.sk.materials;
    const kept = new Set<unknown>([m.leg, m.claw, m.iris, m.pupil, m.lid]);
    this.sk.root.traverse((o) => {
      if (!(o instanceof Mesh)) return;
      if (!kept.has(o.material)) o.visible = false;
      else if (o.material === m.leg && (o.parent?.name.startsWith('shank') || o.parent?.name.startsWith('tarsus'))) {
        o.scale.set(SKIN_LEG_GIRTH, 1, SKIN_LEG_GIRTH);
      }
    });
    m.lid.color.setHex(SKIN_LID_COLOUR);
    if (skin.legSkin) {
      // The scales run in rings around the leg: the small picture repeats around and along it.
      skin.legSkin.wrapS = RepeatWrapping;
      skin.legSkin.wrapT = RepeatWrapping;
      skin.legSkin.repeat.set(2, 2);
      skin.legSkin.needsUpdate = true;
      m.leg.map = skin.legSkin;
      m.leg.color.setHex(SKIN_LEG_TONE);
      m.leg.needsUpdate = true;
    }
    this.wingDress = { L: dressWing(this.sk.wings.L, skin.feathers), R: dressWing(this.sk.wings.R, skin.feathers) };
    this.wingMounts = [
      { node: this.wingMount('L'), mirror: -1, side: 'L' },
      { node: this.wingMount('R'), mirror: 1, side: 'R' },
    ];
    this.sizeWings();
  }

  /** The feathered wings grow out of the shoulders as they open (the model's body is bulkier than the stand-in's, and so is its wing). */
  private sizeWings(): void {
    for (const w of this.wingMounts) {
      const k = SKIN_WING_SIZE * smoothstep(SKIN_WING_GROWS[0], SKIN_WING_GROWS[1], this.wingSpread[w.side]);
      w.node.visible = k > 0.01;
      const shown = Math.max(k, 0.01);
      w.node.scale.set(shown, shown, w.mirror * shown);
    }
  }

  private wingMount(side: 'L' | 'R'): Object3D {
    return this.sk.wings[side].shoulder.parent as Object3D;
  }

  update(given: BirdKinematics, appearance: Snapshot['appearance'], dtS: number): void {
    // The body is drawn where it is; its feet are where the wood is they hold (`openLegs`).
    const kin = given.lag ? { ...given, x: given.x + given.lag.x, y: given.y + given.lag.y } : given;
    const dt = clamp(Number.isFinite(dtS) ? dtS : 0, 0, 1);
    const first = !this.primed;
    this.primed = true;
    this.time += dt;
    const S = Math.max(1, kin.lengthDip * appearance.scale);
    this.scaleDip = S;
    this.object3d.scale.setScalar(S);

    const pose = smoothPose(this.smoother, kin.pose, dt);
    // The channels the chain of a reach is solved on are drawn as the core carries them while there
    // is anything of a reach in the body (§170: the drawing smooths nothing of the reach; its evenness
    // is the core's, core/body/reachPose CARRY_CHANNELS). The smoother is carried along with them, so
    // that it goes on from there afterwards. A snapshot without them (an older core) is drawn smoothed.
    // The core carries them at all times (kin.carry, §195): drawn so always, nothing switches from
    // the drawing's own smoothing to the core's when a reach begins.
    const own = kin.carry?.x ?? (kin.reachPose ? kin.reachPose.own : undefined);
    if (own) {
      for (let i = 0; i < REACH_CHANNELS.length; i++) {
        const k = REACH_CHANNELS[i] as (typeof REACH_CHANNELS)[number];
        const sp = this.smoother.scalars[k];
        const raw = own[i] as number;
        const was = this.reachRaw[k];
        const speed = kin.carry?.v[i];
        if (speed !== undefined) sp.v = speed;
        else if (dt > 0 && was !== undefined) sp.v = (raw - was) / dt;
        sp.x = raw;
        this.reachRaw[k] = raw;
        pose[k] = raw;
      }
    } else this.reachRaw = {};
    for (const side of ['L', 'R'] as const) this.wingSpread[side] = pose.wingSpread * openShare(pose.wingSide, side);

    const reaching = kin.reach !== undefined && kin.mode === 'perched';
    // The core turns the body (core/world/bodyYaw.ts): the drawing shows its turn as it is, and
    // turns by itself only for a bird without one (an old snapshot, a test).
    const headingGoal = kin.headingTo ?? headingTarget(kin.mode, kin.facing, reaching);
    const groundedGoal = kin.mode === 'flying' ? 0 : 1;
    if (first) {
      this.gait = pose.stepPhase;
      this.heading.x = kin.heading ?? headingGoal;
      this.heading.v = 0;
      this.grounded.x = groundedGoal;
      this.turned.x = reaching ? 1 : 0;
    } else {
      springStep(this.turned, reaching ? 1 : 0, REACH_STANCE_OMEGA, dt);
      const reachTurn = reaching || this.turned.x > 0.05;
      if (kin.heading !== undefined) {
        this.heading.v = dt > 0 ? (kin.heading - this.heading.x) / dt : 0;
        this.heading.x = kin.heading;
      } else springStep(this.heading, headingGoal, reachTurn ? REACH_TURN_OMEGA : TURN_OMEGA[kin.mode], dt);
      // The head is round before the body: it looks where it turns to.
      const ahead = reachTurn ? 0 : clamp(headingGoal - this.heading.x, -HEAD_LEAD_MAX, HEAD_LEAD_MAX);
      springStep(this.headLead, ahead, HEAD_LEAD_OMEGA, dt);
      springStep(this.grounded, groundedGoal, 26, dt);
      if (dt > 0 && kin.mode === this.lastMode) {
        // The legs keep their own count of the stepping cycle, at the pace the core's count
        // runs at. The core starts its count afresh with every stretch of a walk and drops it
        // when the walk is over: followed to the letter, the legs skipped half a step in three
        // frames, or travelled a step backwards.
        const paced = phaseDelta(this.lastPhase, pose.stepPhase) / dt;
        const walking = paced > 0.2 && paced < 4;
        // Turning round, on the ground or on a perch, the feet are lifted in turn, as a bird steps
        // round. (Carried round where they stood they slid like the feet of a figure on a turntable.)
        const stepsRound = (kin.mode === 'ground' || kin.mode === 'perched') && !reaching && this.turned.x < 0.05;
        const turning = stepsRound ? clamp(Math.abs(this.heading.v) / TURN_STEP_RATE, 0, 1) : 0;
        const pace = walking ? paced : turning > 0.15 ? TURN_CADENCE_HZ[kin.mode] : 0;
        const rate = walking ? paced : 0;
        if (this.stepAmp.x < 0.05) {
          // Standing: nothing shows of the cycle, so the core's count is taken as it is.
          this.gait = pose.stepPhase;
        } else if (pace > 0) {
          this.gait = (this.gait + pace * dt) % 1;
        } else {
          // No pace to keep: the foot in the air comes down, and there the cycle rests.
          const down = Math.ceil(this.gait * 2 - 1e-6) / 2;
          this.gait = Math.min(down, this.gait + Math.max(this.gaitRate, 1.5) * dt);
          if (this.gait >= 1) this.gait -= 1;
        }
        if (walking) this.gaitRate = pace;
        springStep(this.stepAmp, Math.max(clamp(rate / 0.5, 0, 1), turning), 12, dt);
        // A foot on the ground stays where it stands: in the half cycle it carries the body, the
        // body passes over it by exactly the way the body travels in that time.
        const max = 1.6 * STRIDE[kin.mode];
        const half = rate > 0.2 ? 1 / (2 * rate * S) : 0;
        springStep(this.strideX, clamp(((kin.x - this.lastX) / dt) * half, -max, max), STRIDE_OMEGA, dt);
        springStep(this.strideY, clamp(((this.lastY - kin.y) / dt) * half, -max, max), STRIDE_OMEGA, dt);
      } else if (dt > 0) {
        this.gait = pose.stepPhase;
        springStep(this.strideX, 0, STRIDE_OMEGA, dt);
        springStep(this.strideY, 0, STRIDE_OMEGA, dt);
      }
    }
    const modeChanged = !first && (kin.mode !== this.lastMode || kin.room !== this.lastRoom);
    this.lastX = kin.x;
    this.lastY = kin.y;
    this.lastPhase = pose.stepPhase;
    this.lastMode = kin.mode;
    this.lastRoom = kin.room;

    const base = this.heading.x;
    const turn = rearedTurn(1 - this.grounded.x, bodyAngleFromPitch(pose.bodyPitch));
    const alpha = base + (Math.cos(base) >= 0 ? turn : -turn);
    this.alpha = alpha;
    this.headingVec.set(Math.cos(alpha), 0, Math.sin(alpha));
    // The head tucks over the shoulder that faces the viewer, decided before the tuck starts.
    if (pose.headTuck < 0.05) this.tuckSide = Math.cos(alpha) >= 0 ? -1 : 1;

    // Under the model the tuck is solved here (see SKIN_TUCK_TWIST), not in the shared pose map.
    this.skinTuck = this.skin ? this.tuckSide * clamp(pose.headTuck, 0, 1) : 0;
    // The beat of the wings does not start or stop within one frame: it sets in, and when the
    // core stops giving it, it runs on while it dies away into the plain movement of the wing.
    // In the air the wings never stand still: where the core's stroke stops (a flight held up
    // behind something) or starts anew (a new flight out of the air) the stroke runs on at its
    // own rate from where the wing is.
    if (kin.beat) {
      const step = this.beatSeen === null ? Number.NaN : kin.beat.phase - this.beatSeen;
      const run = step > BEAT_STEP_MIN && step < BEAT_STEP_MAX ? step : BEAT_RATE * dt;
      this.beatHeld = { amp: kin.beat.amp, bias: kin.beat.bias, phase: this.beatHeld && !first ? this.beatHeld.phase + run : kin.beat.phase };
      this.beatSeen = kin.beat.phase;
    } else {
      if (this.beatHeld) this.beatHeld.phase += BEAT_RATE * dt;
      this.beatSeen = null;
    }
    if (first) this.beatShare.x = kin.beat ? 1 : 0;
    else springStep(this.beatShare, kin.beat ? 1 : 0, BEAT_SHARE_OMEGA, dt);
    if (!kin.beat && this.beatShare.x < 0.002) this.beatHeld = null;
    const beat = this.beatHeld ?? undefined;
    const j = mapPose(this.skin ? { ...pose, headTuck: 0 } : pose, kin.mode, this.tuckSide, beat, clamp(this.beatShare.x, 0, 1));
    // The head's lead in a turn goes over the neck and the head as every turn of the head does.
    const lead = HEAD_LEAD_SIGN * this.headLead.x;
    j.neckYaw[1] += 0.2 * lead;
    j.neckYaw[2] += 0.3 * lead;
    j.headYaw += 0.5 * lead;
    this.openLegs(kin, j, S, dt);
    this.reachBeak(kin, j, pose.tailLift, S);
    this.placeNeckJoints(j.neckStretch);
    this.placeBody(kin.mode, kin.facing, j, this.gait, first, dt);
    this.poseUpperBody(j, pose.fluff);
    this.preen?.update(kin.mode === 'perched' || kin.mode === 'ground' ? kin.preen : undefined, clamp(pose.fluff, 0, 1), dt);
    this.poseWing(this.sk.wings.L, j.wing.L, this.wingDress?.L);
    this.poseWing(this.sk.wings.R, j.wing.R, this.wingDress?.R);
    this.sizeWings();
    const onGround = kin.mode === 'ground' ? 1 : 0;
    if (first) this.groundTail.x = onGround;
    else springStep(this.groundTail, onGround, 8, dt);
    this.poseTail(j, first, dt);
    const influences = this.skinMesh?.morphTargetInfluences;
    if (influences) {
      // Folded wings are part of the model's body; they are drawn in as the feathered wings open.
      for (const side of ['L', 'R'] as const) influences[MORPH_FLIGHT[side]] = smoothstep(SKIN_BODY_SLEEKS[0], SKIN_BODY_SLEEKS[1], this.wingSpread[side]);
      const breath = Math.sin(this.time * Math.PI * 2 * 0.55);
      influences[MORPH_FLUFF] = clamp(pose.fluff, 0, 1) + SKIN_BREATH * (0.5 + 0.5 * breath) * (1 + clamp(pose.fluff, 0, 1));
    }

    const beakTip = pose.footL.reach > 0.01 || pose.footR.reach > 0.01 ? this.beakTipInRoot(this.beakTip) : null;
    this.poseLeg('L', kin.mode, pose.footL, this.gait, pose.legsForward, beakTip, -pose.legBack);
    this.poseLeg('R', kin.mode, pose.footR, this.gait, pose.legsForward, beakTip, pose.legBack);
    this.applyAppearance(appearance);
    this.placeRoot(kin, S, modeChanged, dt);
  }

  /** The joints from the feet to the tip of the beak as this skeleton has them (the model moves some of them). */
  /**
   * The chain with the neck drawn out by `stretch` (share of its resting length): the joints
   * above the first one move out along the neck, as they do when the folded neck unfolds.
   */
  private stretchedChain(stretch: number): BeakChain {
    const c = this.beakChain();
    const k = 1 + Math.max(0, stretch);
    const d = this.drawn;
    d.neck[0][0] = c.neck[0][0];
    d.neck[0][1] = c.neck[0][1];
    for (let i = 1; i < 3; i++) {
      (d.neck[i] as [number, number])[0] = (c.neck[i] as readonly [number, number])[0] * k;
      (d.neck[i] as [number, number])[1] = (c.neck[i] as readonly [number, number])[1] * k;
    }
    d.head[0] = c.head[0] * k;
    d.head[1] = c.head[1] * k;
    return { ...c, neck: d.neck, head: d.head };
  }

  /** Draw the neck out on the bones themselves (the skin's neck stretches with them). */
  private placeNeckJoints(stretch: number): void {
    const c = this.stretchedChain(stretch);
    const sk = this.sk;
    for (let i = 1; i < 3; i++) (sk.neck[i] as Bone).position.set((c.neck[i] as readonly [number, number])[0], (c.neck[i] as readonly [number, number])[1], (sk.neck[i] as Bone).position.z);
    sk.head.position.set(c.head[0], c.head[1], sk.head.position.z);
  }

  private beakChain(): BeakChain {
    if (this.chain) return this.chain;
    const sk = this.sk;
    const at = (b: Object3D): [number, number] => [b.position.x, b.position.y];
    this.chain = {
      hipMid: [HIP_MID.x, HIP_MID.y],
      centre: [DIM.centre.x, DIM.centre.y],
      spine: at(sk.spine),
      neck: [at(sk.neck[0]), at(sk.neck[1]), at(sk.neck[2])],
      head: at(sk.head),
      tip: [DIM.beakTip.x, DIM.beakTip.y],
      eye: [DIM.eye.x, DIM.eye.y],
    };
    return this.chain;
  }

  /**
   * The posture of the beak's reach (`kin.reachPose`; core/body/reachPose, §170): the core's share
   * of the shape of the whole reach is put on the bird's own joints, as the core puts it on its own.
   * Nothing of it is solved again or smoothed here: the tip is where the core has it, and a reach
   * let go comes back as the core brings it back. Changes `j` in place.
   */
  private reachBeak(kin: BirdKinematics, j: JointAngles, tailLift: number, S: number): void {
    const rp = kin.reachPose ?? this.shapeOf(kin, j, S);
    if (!rp) return;
    applyReach(j, rp.k, rp.d);
    const bodyAngle = j.bodyAngle;
    // The tail (18 Dec 2026, videos of greys at a bowl: -24..0 deg against the horizon, never above
    // it): as the body tips forward over the feet the tail goes with it until it lies level, and it
    // stays level from there instead of rising over the back. A lifted tail is lifted as before.
    const w = clamp(rp.k * (rp.d[D_LEAN] ?? 0), 0, 1);
    const tailRest = tailPitchFor(REST_BODY_ANGLE, 0);
    const restSum = REST_BODY_ANGLE + tailRest;
    // Level are the feathers that show, not the bone they hang from (23 Dec 2026: the model's hang 24
    // deg below it, and lay 30..40 deg below the horizon at the bowl, bent off the back).
    const level = -this.tailHang;
    const held = clamp(bodyAngle + tailRest, Math.min(level, restSum), Math.max(level, restSum));
    const lift = tailPitchFor(REST_BODY_ANGLE, tailLift) - tailRest;
    j.tailPitch = lerp(tailPitchFor(bodyAngle, tailLift), held - bodyAngle + lift, w);
  }

  /**
   * A snapshot with a reach of the beak and none of the core's posture for it (a core from before
   * §170): the shape of the reach is solved here as the core solves it, on the joints as drawn, from
   * the shape of the frame before, and put on them at the reach's share.
   */
  private shapeOf(kin: BirdKinematics, j: JointAngles, S: number): { k: number; d: readonly number[] } | null {
    const r = kin.reach;
    if (!r || kin.mode !== 'perched') {
      this.ownShape = null;
      return null;
    }
    const own = { ...j, neckPitch: [j.neckPitch[0], j.neckPitch[1], j.neckPitch[2]] as JointAngles['neckPitch'] };
    const body = { x: kin.x, y: kin.y, facing: kin.facing, heading: this.heading.x, mode: kin.mode, scale: S };
    this.ownShape = solveShape(own, body, { x: r.x, y: r.y, side: r.from === 'side' }, this.ownShape, () => 0);
    return { k: clamp(r.k, 0, 1), d: this.ownShape };
  }

  /**
   * Root position from the core's anchor. The anchor means "feet" on a surface and "body
   * centre" in flight, so it jumps when the mode changes; the body is kept where it was drawn
   * and eased onto the new anchor instead of popping.
   */
  private placeRoot(kin: BirdKinematics, S: number, modeChanged: boolean, dt: number): void {
    const centre = v1.copy(DIM.centre).applyQuaternion(this.pelvisQ).add(this.pelvisP).multiplyScalar(S);
    const rawX = kin.x + centre.x;
    const rawY = -kin.y + centre.y;
    if (modeChanged) {
      const dx = this.shownCentreX - rawX;
      const dy = this.shownCentreY - rawY;
      // Anything larger than a body length is a relocation, not a take-off or a landing.
      const near = Math.hypot(dx, dy) < S;
      this.easeX.x = near ? dx : 0;
      this.easeY.x = near ? dy : 0;
      this.easeX.v = 0;
      this.easeY.v = 0;
    } else {
      springStep(this.easeX, 0, ANCHOR_EASE_OMEGA, dt);
      springStep(this.easeY, 0, ANCHOR_EASE_OMEGA, dt);
    }
    this.shownCentreX = rawX + this.easeX.x;
    this.shownCentreY = rawY + this.easeY.x;
    // In the air the bird is drawn in front of the furniture instead of cutting through it.
    this.object3d.position.set(kin.x + this.easeX.x, -kin.y + this.easeY.x, (1 - this.grounded.x) * AIR_DEPTH_DIP);
  }

  /** The legs in a hop: the hips and the feet are where its motion has them (core/world/hop.ts). */
  private openLegs(kin: BirdKinematics, j: JointAngles, S: number, dt: number): void {
    this.hopFoot.x = 0;
    this.hopFoot.y = 0;
    if (kin.hop && kin.mode !== 'flying') {
      const at = hopNow(kin.hop);
      const unit = kin.lengthDip / kin.hop.lengthM / S;
      this.legsOpen.x = (at.hipY - at.y) * unit - j.hipHeight;
      this.legsOpen.v = 0;
      this.hopFoot.x = Math.sign(kin.hop.x1 - kin.hop.x0) * (at.footX - at.x) * unit;
      this.hopFoot.y = (at.footY - at.y) * unit;
      springStep(this.stance.still, 1, FEET_STILL_OMEGA, dt);
      const down = at.part !== 'air';
      if (down && !this.stance.down) this.stance.take = true;
      if (!down) this.stance.w.x = 1 - at.air * at.air * (3 - 2 * at.air);
      this.stance.w.v = 0;
      this.stance.down = down;
    } else {
      springStep(this.legsOpen, 0, LEGS_SETTLE_OMEGA, dt);
      springStep(this.stance.w, 0, LEGS_SETTLE_OMEGA, dt);
      springStep(this.stance.still, 0, LEGS_SETTLE_OMEGA, dt);
      this.stance.down = false;
    }
    if (kin.lag && kin.mode !== 'flying') {
      this.hopFoot.x -= kin.lag.x / S;
      this.hopFoot.y += kin.lag.y / S;
    }
    j.hipHeight += this.legsOpen.x;
  }

  /** Pelvis orientation and position in the root frame (origin = the core's anchor point). */
  private placeBody(mode: BirdMode, facing: 1 | -1, j: JointAngles, stepPhase: number, first: boolean, dt: number): void {
    const alpha = this.alpha;
    const air = 1 - this.grounded.x;
    // Presentation only: in the air the back is tipped slightly towards the viewer.
    const bank = 0.35 * air * Math.cos(alpha);
    this.pelvisQ
      .setFromAxisAngle(UP, -alpha)
      .multiply(q1.setFromAxisAngle(Z, j.bodyAngle))
      .multiply(q2.setFromAxisAngle(X, bank));

    if (mode === 'flying') {
      // Anchor = body centre.
      this.pelvisP.copy(DIM.centre).applyQuaternion(this.pelvisQ).negate();
    } else {
      const hipMid = v1;
      if (mode === 'climbing') {
        // Clinging to the side of a vertical pole.
        this.surfaceNormal.set(-facing, 0, 0);
        hipMid.copy(this.surfaceNormal).multiplyScalar(j.hipHeight * 0.85).addScaledVector(UP, 0.03);
      } else {
        this.surfaceNormal.copy(UP);
        // Keep the body centre roughly above the feet.
        const centreAhead = v2.copy(DIM.centre).sub(HIP_MID).applyQuaternion(this.pelvisQ).dot(this.headingVec);
        const bob = this.stepAmp.x * 0.008 * Math.sin(stepPhase * Math.PI * 4);
        hipMid
          .copy(this.headingVec)
          .multiplyScalar(j.forwardShift - CENTRE_OVER_FEET * centreAhead)
          .addScaledVector(UP, j.hipHeight + DIM.toeRadius + bob);
      }
      this.pelvisP.copy(HIP_MID).applyQuaternion(this.pelvisQ).negate().add(hipMid);
    }
    this.sk.pelvis.position.copy(this.pelvisP);
    this.sk.pelvis.quaternion.copy(this.pelvisQ);

    if (first) this.bodyLag.x = j.bodyAngle;
    else springStep(this.bodyLag, j.bodyAngle, 7, dt);
  }

  private poseUpperBody(j: JointAngles, fluff: number): void {
    const sk = this.sk;
    const tuck = this.skinTuck;
    if (this.skin) {
      // A neck that stands upright turns the head by twisting, not by bending: each joint's
      // share of the turn is a rotation about the vertical through that joint, whatever way the
      // joint itself points (its own dorsal axis points backwards in an upright neck, and a turn
      // about that would lay the head on its side). A tilt of the head is shared with the upper
      // neck in the same way, about the line the head looks along.
      //
      // That holds for looking about, however far. To reach its own back or wing (a turn of far
      // more than a right angle, `headReach` 1) the neck bends round the shoulder instead, about
      // the joints' own axes: a twist that far strains the skin of the nape (seen in close-ups:
      // cracks between the feathers). For a reach the hand-over is spread over the whole range
      // `GAZE_TURN_MAX` to `REACH_TURN_FROM`, so that no joint turns much faster than the head.
      // Until 10 Dec 2026 the hand-over went by the size of the turn alone, and a look over the
      // shoulder (1.8 rad, at the pointer behind the bird) was bent like a reach: the head lay
      // 20° on its side and the beak dipped 22° towards the breast.
      const asked = Math.abs(j.neckYaw[0] + j.neckYaw[1] + j.neckYaw[2] + j.headYaw);
      const twist = 1 - j.headReach * smoothstep(GAZE_TURN_MAX, REACH_TURN_FROM, asked);
      const W = qNeckParent.identity();
      for (let n = (sk.neck[0] as Bone).parent; n && n !== this.object3d; n = n.parent) W.premultiply(n.quaternion);
      const facing = vNeckFacing.copy(this.headingVec);
      let rollLeft = j.headRoll;
      for (let i = 0; i < 3; i++) {
        const bone = sk.neck[i] as Bone;
        bone.rotation.set((SKIN_TUCK_TWIST[i] as number) * tuck, (1 - twist) * (j.neckYaw[i] as number), j.neckPitch[i] as number, 'ZYX');
        const turn = twist * (j.neckYaw[i] as number);
        const roll = twist * (NECK_ROLL_SHARE[i] as number) * j.headRoll;
        rollLeft -= roll;
        facing.applyAxisAngle(UP, turn);
        const T = q1.setFromAxisAngle(facing, roll).multiply(q2.setFromAxisAngle(UP, turn));
        // In the parent's own frame: W^-1 * T * W, then the joint's own pitch (and tuck twist).
        const local = qNeckLocal.copy(W).invert().multiply(T).multiply(W).multiply(bone.quaternion);
        bone.quaternion.copy(local);
        W.multiply(local);
      }
      // The head's own share of a look is a turn about the vertical through it as well, outside
      // its nod: inside the nod it laid the head on its side (a nod of 0.4 rad with a look of
      // 1.2 rad dropped one eye 9° below the other, 0.7 with 1.2 by 18°, with no tilt asked).
      // The nod is then about the turned head's own side-to-side axis and the tilt about the line
      // it looks along. The share that bends round the shoulder for a reach stays inside the nod.
      sk.head.rotation.set(rollLeft, (1 - twist) * j.headYaw + SKIN_TUCK_HEAD_TURN * tuck, j.headPitch, 'ZYX');
      const T = q1.setFromAxisAngle(UP, twist * j.headYaw);
      sk.head.quaternion.premultiply(qNeckLocal.copy(W).invert().multiply(T).multiply(W));
    } else {
      for (let i = 0; i < 3; i++) {
        (sk.neck[i] as Bone).rotation.set((SKIN_TUCK_TWIST[i] as number) * tuck, j.neckYaw[i] as number, j.neckPitch[i] as number, 'ZYX');
      }
      sk.head.rotation.set(j.headRoll, j.headYaw + SKIN_TUCK_HEAD_TURN * tuck, j.headPitch, 'ZYX');
    }
    // The dip comes last, about the turned head's own side-to-side axis.
    if (tuck !== 0) sk.head.quaternion.multiply(q1.setFromAxisAngle(Z, -SKIN_TUCK_HEAD_DIP * Math.abs(tuck)));
    sk.upperBeak.rotation.z = j.upperBeak;
    sk.lowerBeak.rotation.z = j.lowerBeak;
    for (const lid of sk.lids) lid.rotation.x = -Math.PI * j.lid;

    // Contour feathers: girth grows with fluff, length much less.
    const extra = j.contourScale - 1;
    for (const part of sk.contour) {
      const k = extra * part.gain;
      part.node.scale.set(part.base.x * (1 + 0.4 * k), part.base.y * (1 + k), part.base.z * (1 + k));
    }
    // Breathing: slow and deeper when fluffed up at rest.
    const breath = 1 + (0.008 + 0.006 * clamp(fluff, 0, 1)) * Math.sin(this.time * Math.PI * 2 * 0.55);
    sk.breathing.node.scale.multiplyScalar(breath);
  }

  private poseWing(wing: WingBones, w: WingAngles, dress?: WingDress): void {
    wing.shoulder.rotation.set(w.roll, w.humerus, 0, 'XYZ');
    // Each joint: turned about its own length first, then swept in the wing's plane, then bent
    // out of it (up is a turn against the chord axis).
    wing.elbow.rotation.set(-w.foreLift, w.forearm, w.foreTwist, 'XYZ');
    wing.wrist.rotation.set(-w.handLift, w.hand, w.handTwist, 'XYZ');
    const ns = wing.secondaries.length;
    for (let i = 0; i < ns; i++) {
      (wing.secondaries[i] as Bone).rotation.y = lerp(w.secondaryInner, w.secondaryOuter, i / (ns - 1));
    }
    const np = wing.primaries.length;
    for (let i = 0; i < np; i++) {
      (wing.primaries[i] as Bone).rotation.y = lerp(w.primaryInner, w.primaryOuter, (i / (np - 1)) ** 1.3);
    }
    if (!dress) return;
    // The feathers of the model's wing: fanned like the stand-in's, each turned about its shaft
    // (its outer edge over the next feather; further on the upstroke, when the hand opens like a
    // blind) and its tip lifted by the air it pushes.
    dress.primaries.forEach((quill, i) => {
      const t = i / (dress.primaries.length - 1);
      quill.rotation.set(-w.featherFlex * (0.3 + 0.7 * t), lerp(w.primaryInner, w.primaryOuter, t ** 1.3), FEATHER_SLAT + w.featherTwist * t, 'YXZ');
    });
    dress.secondaries.forEach((quill, i) => {
      const t = i / (dress.secondaries.length - 1);
      quill.rotation.set(-w.featherFlex * 0.25, lerp(w.secondaryInner, w.secondaryOuter, t), FEATHER_SLAT, 'YXZ');
    });
    for (const quill of dress.tertials) quill.rotation.set(0, w.secondaryInner + w.forearm, FEATHER_SLAT, 'YXZ');
    // The shoulder feathers follow the wing halfway, so that they bridge it to the back in every stroke.
    dress.scapular.rotation.x = 0.5 * w.roll;
  }

  private poseTail(j: JointAngles, first: boolean, dt: number): void {
    // Secondary motion: the tail trails the body when it pitches quickly.
    const lag = first || dt <= 0 ? 0 : clamp((this.bodyLag.x - j.bodyAngle) * 0.35, -0.25, 0.25);
    this.sk.tailBase.rotation.z = j.tailPitch + lag - (this.skin ? SKIN_GROUND_TAIL_LIFT * this.groundTail.x : 0);
    if (this.skin) {
      this.sk.tailBase.scale.z = lerp(1, SKIN_TAIL_FAN, clamp((j.tailSpread - 0.07) / 0.5, 0, 1));
      // In the plane of the tail: first the turn to the side, then the pitch.
      this.sk.tailBase.rotation.order = 'ZYX';
      this.sk.tailBase.rotation.y = j.tailSide * SKIN_TAIL_SIDE;
    }
    const n = this.sk.tailFeathers.length;
    const mid = (n - 1) / 2;
    for (let i = 0; i < n; i++) {
      (this.sk.tailFeathers[i] as Bone).rotation.y = -Math.PI / 2 + ((i - mid) / mid) * j.tailSpread + j.tailSide;
    }
  }

  private beakTipInRoot(out: Vector3): Vector3 {
    this.object3d.updateWorldMatrix(true, true);
    out.copy(DIM.beakTip).applyMatrix4(this.sk.head.matrixWorld);
    return this.sk.root.worldToLocal(out);
  }

  private poseLeg(
    side: 'L' | 'R',
    mode: BirdMode,
    foot: FootPose,
    stepPhase: number,
    legsForward: number,
    beakTip: Vector3 | null,
    legBack: number,
  ): void {
    const leg = this.sk.legs[side];
    const s = side === 'R' ? 1 : -1;
    const Qp = this.pelvisQ;
    const wG = this.grounded.x;
    const N = this.surfaceNormal;
    const hip = v1.set(DIM.hip.x, DIM.hip.y, s * DIM.hip.z).applyQuaternion(Qp).add(this.pelvisP);

    // Target on the surface (root frame) and the frame of the foot when it rests there.
    const surf = v2;
    const F = v3;
    const step = footStep(stepPhase, side);
    const amp = this.stepAmp.x;
    let stepLift = 0;
    if (mode === 'flying') {
      surf.copy(this.footRel[side]).add(this.pelvisP);
      F.copy(this.footAhead);
    } else {
      const right = v4.copy(Z).applyQuaternion(Qp);
      stepLift = step.lift * amp * (1 - clamp(this.stance.still.x, 0, 1));
      if (mode === 'ground') {
        right.y = 0;
        right.normalize();
        surf.copy(right).multiplyScalar(s * FOOT_SPACING * 0.85);
        surf.x += step.along * this.strideX.x;
        F.copy(this.headingVec);
      } else if (mode === 'climbing') {
        surf.set(0, s * 0.045 + step.along * this.strideY.x, 0);
        F.copy(Z);
      } else {
        // Across a perch: one foot each side of the anchor, toes towards the viewer.
        // Turned to a bowl the body faces along the perch: the feet keep apart along it, one ahead of the other.
        const across = clamp(right.x * 2.5, -1, 1);
        const apart = Math.abs(across) >= this.turned.x ? across : across < 0 ? -this.turned.x : this.turned.x;
        surf.set(apart * s * FOOT_SPACING + step.along * this.strideX.x, 0, 0);
        F.copy(Z);
      }
      if (mode !== 'climbing') this.holdStance(side, surf, F);
      surf.addScaledVector(N, DIM.toeRadius + stepLift * STEP_LIFT[mode]);
      surf.x += this.hopFoot.x;
      surf.y += this.hopFoot.y;
      this.footRel[side].copy(surf).sub(this.pelvisP);
      this.footAhead.copy(F);
    }

    // Foot frame on the surface: x = toes forward, y = surface normal.
    const surfQ = q1.setFromRotationMatrix(m1.makeBasis(F, N, v4.crossVectors(F, N)));
    // Foot carried in the air: tucked back, or thrown forward for landing.
    const lf = clamp(legsForward, 0, 1);
    const airQ = q2.setFromAxisAngle(Z, lerp(-1.25, -0.6, lf)).premultiply(Qp);
    const inAir = kFootAir.set(lerp(-0.04, 0.035, lf), lerp(-0.09, -0.2, lf), 0).applyQuaternion(Qp).add(hip);
    const onSurf = kFootSurf.copy(surf);

    // A lifted foot is drawn up against the belly; a reaching foot goes to the beak. Only a
    // standing bird lifts a foot: in the air the core calls both feet lifted for the whole
    // flight (there the legs-forward channel says how the legs are carried, or the feet would
    // stay at the belly until after the landing), and what is left of that just after a landing
    // is not a foot being lifted.
    const lift = clamp(foot.lift, 0, 1) * smoothstep(0.9, 1, wG);
    const reach = clamp(foot.reach, 0, 1);
    if (lift > 0) onSurf.lerp(v2.set(0.03, -0.085, 0).applyQuaternion(Qp).add(hip), lift);
    // Stretched, it goes down and back beside the open wing, nearly straight.
    const back = clamp(legBack, 0, 1) * smoothstep(0.9, 1, wG);
    if (back > 0) onSurf.lerp(v2.set(LEG_BACK.x, LEG_BACK.y, s * LEG_BACK.z).applyQuaternion(Qp).add(hip), back);
    if (reach > 0 && beakTip) {
      const toBeak = v2.copy(beakTip).addScaledVector(UP, -0.03);
      inAir.lerp(toBeak, reach);
      onSurf.lerp(toBeak, reach);
    }
    const held = 1 - smoothstep(0.15, 0.8, Math.max(lift, reach, back));
    const contact = wG * (1 - smoothstep(0.05, 0.4, Math.max(lift, reach, back, stepLift * 0.6)));

    // The leg goes from one posture to another joint by joint, as a leg folds and unfolds.
    // (Moving the foot on a straight line between two places takes it past the hip and the
    // knee, and there the joints whip round in a frame.)
    const footQ = kFootQ.copy(airQ);
    if (wG < 0.999) {
      // Carried in the air.
      this.solveLeg(leg, s, hip, inAir, airQ);
      // Coming in to land the feet are held out to where the bird will stand. The core ends
      // every flight with the body centre at standing height over the place, so that is
      // straight under the centre: the feet meet the surface as the body arrives, instead of
      // being put down after it.
      const out = smoothstep(0.05, 0.75, lf);
      if (out > 0) {
        this.keepLeg(leg);
        const side = v4.copy(Z).applyQuaternion(Qp);
        side.y = 0;
        if (side.lengthSq() < 1e-6) side.copy(Z);
        side.normalize();
        const under = kFootUnder
          .copy(DIM.centre)
          .applyQuaternion(Qp)
          .add(this.pelvisP)
          .addScaledVector(side, s * FOOT_SPACING * 0.85)
          .addScaledVector(UP, DIM.toeRadius - STAND_CENTRE);
        this.solveLeg(leg, s, hip, under, airQ);
        this.blendLeg(leg, out);
      }
    }
    if (wG > 0.001) {
      // On the surface.
      footQ.slerp(airQ.slerp(surfQ, held), wG);
      if (wG < 0.999) this.keepLeg(leg);
      this.solveLeg(leg, s, hip, onSurf, footQ);
      if (wG < 0.999) this.blendLeg(leg, wG);
    }
    // The foot turns in the room, from how it is carried to how it stands: its joint is what is
    // left over once the three bones above it are placed. (Blending the joint itself took the
    // short way round between two nearly opposite angles, and that way changed sides.)
    leg.foot.quaternion
      .copy(Qp)
      .multiply(leg.thigh.quaternion)
      .multiply(leg.shank.quaternion)
      .multiply(leg.tarsus.quaternion)
      .invert()
      .multiply(footQ);
    this.curlToes(leg, mode, foot.grip, contact);
  }

  /** Thigh follows the body, shank + tarsus are solved as a two-bone chain to the target. */
  /** Remembers the leg's three joints as they are posed now (see blendLeg). */
  private keepLeg(leg: LegBones): void {
    kLegA[0].copy(leg.thigh.quaternion);
    kLegA[1].copy(leg.shank.quaternion);
    kLegA[2].copy(leg.tarsus.quaternion);
  }

  /** Poses the leg's three joints the share `w` of the way from the remembered posture to the present one. */
  private blendLeg(leg: LegBones, w: number): void {
    leg.thigh.quaternion.copy(kLegA[0].slerp(leg.thigh.quaternion, w));
    leg.shank.quaternion.copy(kLegA[1].slerp(leg.shank.quaternion, w));
    leg.tarsus.quaternion.copy(kLegA[2].slerp(leg.tarsus.quaternion, w));
  }

  /** In a hop the feet that stand stay where they were put down (`stance`); `surf`, `F`: the place and the toes' direction of the body as it is now. */
  private holdStance(side: 'L' | 'R', surf: Vector3, F: Vector3): void {
    const st = this.stance;
    const ahead = side === 'L' ? 'aheadL' : 'aheadR';
    const w = clamp(st.w.x, 0, 1);
    if (w > 0) {
      surf.lerp(st[side], w);
      const now = Math.atan2(F.z, F.x);
      const at = now + (st[ahead] - now) * w;
      F.set(Math.cos(at), 0, Math.sin(at));
    }
    if (!st.take) return;
    st[side].copy(surf);
    st[ahead] = Math.atan2(F.z, F.x);
    if (side === 'R') {
      st.take = false;
      st.w.x = 1;
    }
  }

  private solveLeg(leg: LegBones, s: number, hip: Vector3, target: Vector3, footQ: Quaternion): void {
    const Qp = this.pelvisQ;
    const reachMax = DIM.shank + DIM.tarsus - 0.004;
    const toTarget = v2.copy(target).sub(hip).normalize();
    // The thigh keeps near the body and swings towards the foot only as far as the leg needs to
    // reach it. How far is found, not stepped: a target at the edge of the leg's reach used to
    // take the knee to another place from one frame to the next.
    const rest = kRest.set(THIGH_REST.x, THIGH_REST.y, s * THIGH_REST.z).applyQuaternion(Qp);
    const thighDir = v3;
    const knee = kKnee;
    const kneeAt = (t: number): number => {
      thighDir.copy(rest).lerp(toTarget, t).normalize();
      knee.copy(hip).addScaledVector(thighDir, DIM.thigh);
      return knee.distanceTo(target);
    };
    const follow = lerp(THIGH_FOLLOW, HOP_THIGH_FOLLOW, clamp(this.stance.still.x, 0, 1) * smoothstep(HOP_THIGH_FROM, HOP_THIGH_TO, hip.distanceTo(target)));
    if (kneeAt(follow) > reachMax && kneeAt(1) < reachMax) {
      let lo = follow;
      let hi = 1;
      for (let i = 0; i < 14; i++) {
        const mid = (lo + hi) / 2;
        if (kneeAt(mid) > reachMax) lo = mid;
        else hi = mid;
      }
      kneeAt(hi);
    }
    const kneeToTarget = v2.copy(target).sub(knee);
    const dist = kneeToTarget.length();
    kneeToTarget.multiplyScalar(1 / Math.max(dist, 1e-6));
    // Fully folded and fully stretched, the angle of a two-bone leg changes without bound for
    // a hair's change in length: the last of the way to either end is taken softly.
    const { angle, reach } = twoBoneAngle(DIM.shank, DIM.tarsus, softRange(dist, Math.abs(DIM.shank - DIM.tarsus) + 0.002, reachMax, LEG_SOFT));
    // The ankle ("backward knee") is a hinge about the body's side-to-side axis and bends one
    // way only: towards the tail in a standing bird, up against the belly in a tucked leg. (As
    // "towards the tail" alone, the bend changed sides whenever the shin came to lie along the
    // body, which a folded leg does.)
    const bend = kBend.crossVectors(kneeToTarget, kSide.set(0, 0, 1).applyQuaternion(Qp));
    if (bend.lengthSq() < 1e-6) bend.copy(this.headingVec).negate();
    bend.normalize();
    const ankle = kAnkle
      .copy(knee)
      .addScaledVector(kneeToTarget, DIM.shank * Math.cos(angle))
      .addScaledVector(bend, DIM.shank * Math.sin(angle));
    const end = kEnd.copy(knee).addScaledVector(kneeToTarget, reach);

    // Each bone lies along its direction and keeps its hinge: the thigh the body's side axis,
    // the two bones below it the axis the leg folds about. (The shortest turn from "straight
    // down" has no answer for a bone that points up, as the shin and the foot of a tucked leg
    // do: there the bones spun about their own length from one frame to the next.)
    frameAlong(qThigh, thighDir, kSide);
    const hinge = kHinge.crossVectors(bend, kneeToTarget);
    frameAlong(qShank, v2.copy(ankle).sub(knee).normalize(), hinge);
    frameAlong(qTarsus, v2.copy(end).sub(ankle).normalize(), hinge);
    leg.thigh.quaternion.copy(Qp).invert().multiply(qThigh);
    leg.shank.quaternion.copy(qThigh).invert().multiply(qShank);
    leg.tarsus.quaternion.copy(qShank).invert().multiply(qTarsus);
    leg.foot.quaternion.copy(qTarsus).invert().multiply(footQ);
  }

  private curlToes(leg: LegBones, mode: BirdMode, grip: number, contact: number): void {
    // Flat surfaces (ground, tray, cup rim) have radius 0: the toes lie flat instead of wrapping.
    const radius = mode === 'ground' ? 0 : this.perchRadiusDip / this.scaleDip;
    const wrap = radius > 0 ? radius + DIM.toeRadius : 0;
    const curl = (toe: ToeBones): void => {
      // A splayed toe crosses the cylinder at an angle, where it curves less tightly.
      const across = wrap > 0 ? wrap / Math.cos(toe.splay) ** 2 : 0;
      const [c1, c2] = toeCurl(grip, toe.lengths[0], toe.lengths[1], across, contact);
      toe.base.rotation.set(0, toe.splay, -c1, 'YZX');
      toe.mid.rotation.z = -c2;
    };
    leg.front.forEach(curl);
    leg.back.forEach(curl);
  }

  private applyAppearance(a: Snapshot['appearance']): void {
    const m = this.sk.materials;
    irisColour(a.irisTone, m.iris.color);
    tailTipColour(a.tailAdultFrac, m.tailTip.color);
    // Neglected plumage looks a little duller; well-kept plumage is the clean grey.
    const care = lerp(0.84, 1, clamp(a.plumageCare, 0, 1));
    m.body.color.setScalar(care);
    m.covert.color.setScalar(care);
    if (this.skin) this.skin.material.color.copy(this.skinTint).multiplyScalar(care);
  }

  hitProxies(): HitCircle[] {
    const sk = this.sk;
    const S = this.scaleDip;
    this.object3d.updateWorldMatrix(true, true);
    const out: HitCircle[] = [];
    const add = (bone: Bone, local: Vector3, r: number, part: NonNullable<HitCircle['part']>): void => {
      const p = v1.copy(local).applyMatrix4(bone.matrixWorld);
      out.push({ x: p.x, y: -p.y, r: r * S, part });
    };
    add(sk.pelvis, DIM.centre, 0.19, 'body');
    add(sk.head, v2.set(0.05, 0, 0), 0.12, 'head');
    add(sk.neck[0], v2.set(0, 0, 0), 0.11, 'neck');
    add(sk.tailBase, v2.set(-0.16, 0, 0), 0.1, 'tail');
    add(sk.legs.L.foot, v2.set(0, 0, 0), 0.06, 'foot');
    add(sk.legs.R.foot, v2.set(0, 0, 0), 0.06, 'foot');
    for (const side of ['L', 'R'] as const) {
      if (this.wingSpread[side] <= 0.25) continue;
      add(sk.wings[side].elbow, v2.set(-0.06, 0, 0.05), 0.15, 'wing');
      add(sk.wings[side].wrist, v2.set(-0.08, 0, 0.12), 0.17, 'wing');
    }
    return out;
  }

  /**
   * Each part as drawn now, as the screen rectangle of its visible surface (room DIP). The model's
   * skin is read vertex by vertex as the skeleton bends it, each vertex counted to the part of the
   * bone that carries most of it (body, neck, head with the beak, tail); legs, feet and the open
   * wings' feathers are the rig's own meshes and are taken by their bounds. Without the model (the
   * code-built stand-in) the hit circles are used.
   */
  partBoxes(): PartBox[] {
    const mesh = this.skinMesh;
    this.drawnDepth = null;
    if (!mesh || !this.object3d.visible) {
      return this.hitProxies().map((c) => ({ part: c.part ?? 'body', x: c.x - c.r, y: c.y - c.r, width: 2 * c.r, height: 2 * c.r }));
    }
    // updateMatrixWorld (not updateWorldMatrix): the skinned mesh keeps the inverse of its own
    // world matrix for skinning only there; a stale one puts every vertex far off.
    this.object3d.updateWorldMatrix(true, false);
    this.object3d.updateMatrixWorld(true);
    const parts = this.vertexParts(mesh);
    const boxes = new Map<string, Box3>();
    const depth = { near: -Infinity, far: Infinity };
    const grow = (key: string, x: number, y: number, z: number): void => {
      depth.near = Math.max(depth.near, z);
      depth.far = Math.min(depth.far, z);
      let b = boxes.get(key);
      if (!b) boxes.set(key, (b = new Box3()));
      b.expandByPoint(v2.set(x, y, 0));
    };
    const n = parts.length;
    // A dense mesh: every few vertices give the outline to well under a DIP.
    const stride = Math.max(1, Math.floor(n / PART_VERTICES));
    for (let i = 0; i < n; i += stride) {
      const part = PART_OF_SKIN_BONE[parts[i] as number] ?? 'body';
      mesh.getVertexPosition(i, v1).applyMatrix4(mesh.matrixWorld);
      grow(part, v1.x, -v1.y, v1.z);
    }
    const meshesOf = (root: Object3D, key: string): void => {
      root.traverseVisible((o) => {
        if (!(o instanceof Mesh) || o === mesh) return;
        const g = o.geometry as BufferGeometry;
        if (!g.boundingBox) g.computeBoundingBox();
        if (!g.boundingBox) return;
        const b = PART_BOX.copy(g.boundingBox).applyMatrix4(o.matrixWorld);
        if (b.isEmpty()) return;
        grow(key, b.min.x, -b.min.y, b.min.z);
        grow(key, b.max.x, -b.max.y, b.max.z);
      });
    };
    meshesOf(this.sk.legs.L.thigh, 'foot:L');
    meshesOf(this.sk.legs.R.thigh, 'foot:R');
    for (const side of ['L', 'R'] as const) {
      const mount = this.wingMount(side);
      if (mount.visible) meshesOf(mount, `wing:${side}`);
    }
    const out: PartBox[] = [];
    for (const [key, b] of boxes) {
      if (b.isEmpty()) continue;
      out.push({ part: key.split(':')[0] as PartBox['part'], x: b.min.x, y: b.min.y, width: b.max.x - b.min.x, height: b.max.y - b.min.y });
    }
    if (depth.near >= depth.far) this.drawnDepth = depth;
    return out;
  }

  /** The nearest and farthest drawn point from the viewer, as of the last partBoxes (room DIP, larger is nearer); null without the model. */
  bodyDepth(): { near: number; far: number } | null {
    return this.drawnDepth;
  }

  /**
   * The vent (cloaca) as drawn now: room DIP, y down, z the depth of the drawn point. It lies on
   * the belly's midline where the skin passes from the body to the tail (the grey belly feathers
   * meet the red undertail coverts): along the belly line, the lowest midline vertex of each slice
   * from front to back (`repro.ventMidlineHalf`, `repro.ventSliceLen`), the point between two
   * of them where the tail's share of the skin passes one half. Read as the skeleton bends the
   * skin, so a lifted tail or a bent body moves it. Null without the model.
   */
  ventPoint(): { x: number; y: number; z: number } | null {
    const mesh = this.skinMesh;
    if (!mesh || !this.object3d.visible) return null;
    const at = this.ventAt(mesh);
    if (!at) return null;
    this.object3d.updateWorldMatrix(true, false);
    this.object3d.updateMatrixWorld(true);
    mesh.getVertexPosition(at.a, v1).applyMatrix4(mesh.matrixWorld);
    mesh.getVertexPosition(at.b, v2).applyMatrix4(mesh.matrixWorld);
    v1.lerp(v2, at.f);
    return { x: v1.x, y: -v1.y, z: v1.z };
  }

  /** The two belly-line vertices the vent lies between, and how far along (found once). */
  private ventAt(mesh: SkinnedMesh): { a: number; b: number; f: number } | null {
    const position = mesh.geometry.getAttribute('position');
    if (this.ventVertex && this.ventVertex.count === position.count) return this.ventVertex.at;
    const index = mesh.geometry.getAttribute('skinIndex');
    const weight = mesh.geometry.getAttribute('skinWeight');
    const tail = SKIN_BONES.indexOf('tailBase');
    const half = P('repro.ventMidlineHalf');
    const slice = P('repro.ventSliceLen');
    const lowest = new Map<number, number>();
    for (let i = 0; i < position.count; i++) {
      if (Math.abs(position.getZ(i)) > half) continue;
      const key = Math.round(position.getX(i) / slice);
      const c = lowest.get(key);
      if (c === undefined || position.getY(i) < position.getY(c)) lowest.set(key, i);
    }
    const share = (i: number): number => {
      let t = 0;
      for (let k = 0; k < 4; k++) if (index.getComponent(i, k) === tail) t += weight.getComponent(i, k);
      return t;
    };
    // From the front backwards: the first step where the tail's share passes one half.
    const line = [...lowest.entries()].sort((p, q) => q[0] - p[0]).map(([, i]) => i);
    let at: { a: number; b: number; f: number } | null = null;
    for (let k = 1; k < line.length && !at; k++) {
      const a = line[k - 1] as number;
      const b = line[k] as number;
      const sa = share(a);
      const sb = share(b);
      if (sa < 0.5 && sb >= 0.5) at = { a, b, f: (0.5 - sa) / (sb - sa) };
    }
    this.ventVertex = { count: position.count, at };
    return at;
  }

  /** The skin bone that carries most of each vertex of the model (read once). */
  private vertexParts(mesh: SkinnedMesh): Uint8Array {
    const count = mesh.geometry.getAttribute('position').count;
    if (this.partOfVertex && this.partOfVertex.length === count) return this.partOfVertex;
    const index = mesh.geometry.getAttribute('skinIndex');
    const weight = mesh.geometry.getAttribute('skinWeight');
    const out = new Uint8Array(count);
    for (let i = 0; i < out.length; i++) {
      let best = 0;
      let bestW = -1;
      for (let k = 0; k < 4; k++) {
        const w = weight.getComponent(i, k);
        if (w > bestW) {
          bestW = w;
          best = index.getComponent(i, k);
        }
      }
      out[i] = best;
    }
    this.partOfVertex = out;
    return out;
  }

  /** Named bone lookup; the same names are expected from a future GLB bone map. */
  bone(name: string): Bone | undefined {
    return this.sk.bones.get(name);
  }

  dispose(): void {
    this.object3d.removeFromParent();
    this.preen?.dispose();
    this.skinMesh?.skeleton.dispose();
    this.skin?.dispose();
    if (this.wingDress) {
      for (const g of [...this.wingDress.L.geometries, ...this.wingDress.R.geometries]) g.dispose();
      for (const m of [...this.wingDress.L.materials, ...this.wingDress.R.materials]) m.dispose();
    }
    this.sk.dispose();
  }
}

export type PlaceholderBirdRig = BirdRig & {
  setPerchRadius(dip: number): void;
  bone(name: string): Bone | undefined;
  attachSkin(skin: SkinSource): void;
  restTail(things: readonly RestBox[], dtS: number): void;
  partBoxes(): PartBox[];
  bodyDepth(): { near: number; far: number } | null;
  ventPoint(): { x: number; y: number; z: number } | null;
  readonly tailRestLift: number;
};

export function createPlaceholderRig(): PlaceholderBirdRig {
  return new PlaceholderRig();
}
