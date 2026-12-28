/**
 * Deterministic generator of valid Snapshots for the overlay dev harness, screenshots and
 * renderer tests. It is NOT a simulation: positions and poses are hand-authored keyframes that
 * exercise every pose channel the renderer has to draw.
 */
import type {
  BehaviourInfo,
  BirdKinematics,
  BirdMode,
  Dropping,
  PoseChannels,
  Prop,
  RoomSpec,
  Snapshot,
  Surface,
} from '../../src/core/types';

export const MOCK_ROOM: RoomSpec = { key: 'mock', widthDip: 1280, heightDip: 720, primary: true };
export const MOCK_BIRD_LENGTH = 140;
/** Length of one loop of `mockTimeline`, seconds. */
export const MOCK_LOOP_S = 66;

const W = MOCK_ROOM.widthDip;
const H = MOCK_ROOM.heightDip;
const GROUND_Y = H - 4;
const STAND_X = 947;
const PERCH_Y = 400;
const TRAY_Y = 566;
/** Cups hang just beyond the two ends of the main perch. */
const CUP_OFFSET = 222;
/** Body centre above the feet in the standing pose (renderer convention, see rig/proxies.ts). */
const CENTRE_H = 0.24 * MOCK_BIRD_LENGTH;

function surface(id: string, kind: Surface['kind'], x0: number, y0: number, x1: number, y1: number, radiusDip: number, extra: Partial<Surface> = {}): Surface {
  return { id, room: MOCK_ROOM.key, kind, x0, y0, x1, y1, radiusDip, perchable: kind !== 'pole', climbable: kind === 'pole', roost: false, ...extra };
}

export const MOCK_SURFACES: Surface[] = [
  surface('ground', 'ground', 0, GROUND_Y, W, GROUND_Y, 0),
  surface('stand-perch', 'perch', STAND_X - 190, PERCH_Y, STAND_X + 190, PERCH_Y, 9, { roost: true }),
  surface('stand-pole', 'pole', STAND_X, PERCH_Y + 18, STAND_X, GROUND_Y, 7),
  surface('stand-tray', 'tray', STAND_X - 215, TRAY_Y, STAND_X + 215, TRAY_Y, 0),
  surface('rim-food', 'rim', STAND_X - CUP_OFFSET - 28, PERCH_Y - 6, STAND_X - CUP_OFFSET + 28, PERCH_Y - 6, 0),
  surface('rim-water', 'rim', STAND_X + CUP_OFFSET - 28, PERCH_Y - 6, STAND_X + CUP_OFFSET + 28, PERCH_Y - 6, 0),
  surface('wall-perch-left', 'perch', 110, 372, 330, 372, 8),
  surface('wall-perch-top', 'perch', 500, 170, 720, 170, 8),
];

export function mockProps(foodFrac = 0.5, waterFrac = 0.45, contaminated = false): Prop[] {
  const room = MOCK_ROOM.key;
  const cap = 60;
  const g = cap * foodFrac;
  return [
    { id: 'stand', kind: 'stand', room, x: STAND_X, y: GROUND_Y, widthDip: 430, heightDip: GROUND_Y - PERCH_Y + 12 },
    { id: 'tray', kind: 'tray', room, x: STAND_X, y: TRAY_Y + 8, widthDip: 430, heightDip: 20 },
    {
      id: 'food-cup',
      kind: 'foodCup',
      room,
      x: STAND_X - CUP_OFFSET,
      y: PERCH_Y + 34,
      widthDip: 56,
      heightDip: 40,
      food: g > 0 ? [
        { foodId: 'pellet', grams: g * 0.6 },
        { foodId: 'sunflower', grams: g * 0.15 },
        { foodId: 'carrot', grams: g * 0.25 },
      ] : [],
      foodCapacityG: cap,
      debrisG: 1.2,
    },
    {
      id: 'water-cup',
      kind: 'waterCup',
      room,
      x: STAND_X + CUP_OFFSET,
      y: PERCH_Y + 34,
      widthDip: 56,
      heightDip: 40,
      waterMl: 250 * waterFrac,
      waterCapacityMl: 250,
      contaminated,
    },
    { id: 'toy', kind: 'toy', room, x: STAND_X + 112, y: PERCH_Y + 18 + 84, widthDip: 28, heightDip: 84, toyType: 'boncuk' },
  ];
}

const BASE_DROPPINGS: Dropping[] = [
  { id: 1, room: MOCK_ROOM.key, x: STAND_X - 60, y: TRAY_Y, surfaceId: 'stand-tray', bornSimMs: 0, faecesG: 1.1, uratesG: 0.12, liquidMl: 0.9, tint: [96, 110, 62] },
  { id: 2, room: MOCK_ROOM.key, x: STAND_X + 38, y: TRAY_Y, surfaceId: 'stand-tray', bornSimMs: 0, faecesG: 0.7, uratesG: 0.08, liquidMl: 0.5, tint: [120, 96, 60] },
  { id: 3, room: MOCK_ROOM.key, x: STAND_X + 120, y: TRAY_Y, surfaceId: 'stand-tray', bornSimMs: 0, faecesG: 2.1, uratesG: 0.22, liquidMl: 1.6, tint: [150, 92, 40] },
  { id: 4, room: MOCK_ROOM.key, x: 250, y: GROUND_Y, surfaceId: 'ground', bornSimMs: 0, faecesG: 0.9, uratesG: 0.1, liquidMl: 0.8, tint: [88, 104, 58] },
  { id: 5, room: MOCK_ROOM.key, x: 610, y: GROUND_Y, surfaceId: 'ground', bornSimMs: 0, faecesG: 0.5, uratesG: 0.06, liquidMl: 1.4, tint: [110, 100, 64] },
];

/* ------------------------------------------------------------------ */
/* Pose helpers                                                        */
/* ------------------------------------------------------------------ */

const NEUTRAL: PoseChannels = {
  bodyPitch: 0,
  crouch: 0,
  fluff: 0.08,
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
};

type PosePatch = Partial<Omit<PoseChannels, 'footL' | 'footR'>> & {
  footL?: Partial<PoseChannels['footL']>;
  footR?: Partial<PoseChannels['footR']>;
};

function pose(patch: PosePatch = {}): PoseChannels {
  return {
    ...NEUTRAL,
    ...patch,
    footL: { ...NEUTRAL.footL, ...patch.footL },
    footR: { ...NEUTRAL.footR, ...patch.footR },
  };
}

const clamp01 = (v: number): number => Math.min(1, Math.max(0, v));
const mix = (a: number, b: number, t: number): number => a + (b - a) * t;
const ease = (t: number): number => {
  const c = clamp01(t);
  return c * c * (3 - 2 * c);
};
const frac = (v: number): number => v - Math.floor(v);

/** Blink: closed for ~0.15 s every `period` seconds. */
function blink(t: number, period = 3.7): number {
  const p = frac(t / period) * period;
  return p < 0.15 ? Math.sin((p / 0.15) * Math.PI) : 0;
}

/** Saccadic gaze: the head holds a direction, then snaps to the next one. */
function gaze(t: number): { headYaw: number; headPitch: number; headRoll: number } {
  const table: Array<[number, number, number]> = [
    [0.1, 0, 0],
    [0.7, 0.05, 0],
    [0.7, 0.1, 0.35],
    [-0.5, -0.1, 0],
    [-0.2, 0.15, -0.3],
    [0.3, -0.25, 0],
  ];
  const k = table[Math.floor(t / 0.9) % table.length] as [number, number, number];
  return { headYaw: k[0], headPitch: k[1], headRoll: k[2] };
}

interface Frame {
  mode: BirdMode;
  x: number;
  y: number;
  facing: 1 | -1;
  surfaceId: string | null;
  pose: PoseChannels;
  behaviour: BehaviourInfo;
  heldFoodId?: string | null;
  asleep?: boolean;
}

const beh = (id: string, phase: string, labelTr: string, locks: BehaviourInfo['locks'] = []): BehaviourInfo => ({ id, phase, labelTr, locks });

/* ------------------------------------------------------------------ */
/* Flight                                                              */
/* ------------------------------------------------------------------ */

interface Flight {
  t0: number;
  from: { x: number; y: number; surfaceId: string; mode: BirdMode };
  to: { x: number; y: number; surfaceId: string; mode: BirdMode };
  cruiseS: number;
}

const CROUCH_S = 0.7;
const TAKEOFF_S = 0.3;
const FLARE_S = 0.45;
const TOUCH_S = 0.5;

function flightDuration(f: Flight): number {
  return CROUCH_S + TAKEOFF_S + f.cruiseS + FLARE_S + TOUCH_S;
}

/** Phases: pre-flight crouch, take-off, cruise on an arc, approach flare, touchdown. */
function flightFrame(f: Flight, t: number): Frame {
  const u = t - f.t0;
  const facing: 1 | -1 = f.to.x >= f.from.x ? 1 : -1;
  const airS = TAKEOFF_S + f.cruiseS + FLARE_S;
  const flying = beh('fly', 'cruise', 'uçuş', ['LOCO', 'WINGS', 'TAIL', 'POSTURE', 'FOOT_L', 'FOOT_R']);
  if (u < CROUCH_S) {
    const k = ease(u / CROUCH_S);
    return {
      mode: f.from.mode,
      x: f.from.x,
      y: f.from.y,
      facing,
      surfaceId: f.from.surfaceId,
      pose: pose({ crouch: 0.85 * k, bodyPitch: -0.3 * k, wingSpread: 0.12 * k, headPitch: 0.1, tailFan: 0.2 * k, fluff: 0 }),
      behaviour: { ...flying, phase: 'preflight', labelTr: 'kalkışa hazırlık' },
    };
  }
  if (u < CROUCH_S + airS) {
    const a = u - CROUCH_S;
    const s = ease(a / airS);
    const dist = Math.hypot(f.to.x - f.from.x, f.to.y - f.from.y);
    const arc = Math.min(120, Math.max(24, 0.14 * dist));
    const x = mix(f.from.x, f.to.x, s);
    const y = mix(f.from.y - CENTRE_H, f.to.y - CENTRE_H, s) - arc * 4 * s * (1 - s);
    const flap = Math.sin(a * Math.PI * 2 * 6.2 + 1.2);
    let p: PoseChannels;
    let phase = 'cruise';
    let labelTr = 'uçuş';
    if (a < TAKEOFF_S) {
      const k = a / TAKEOFF_S;
      phase = 'takeoff';
      labelTr = 'kalkış';
      p = pose({ bodyPitch: mix(0.25, -0.2, k), wingSpread: mix(0.6, 1, k), wingFlap: flap, tailFan: 0.6, legsForward: 0.2, fluff: 0, footL: { grip: 0.3 }, footR: { grip: 0.3 } });
    } else if (a < TAKEOFF_S + f.cruiseS) {
      p = pose({ bodyPitch: -0.6, wingSpread: 1, wingFlap: flap, tailFan: 0.15, fluff: 0, footL: { grip: 1 }, footR: { grip: 1 } });
    } else {
      const k = (a - TAKEOFF_S - f.cruiseS) / FLARE_S;
      phase = 'flare';
      labelTr = 'iniş yaklaşması';
      p = pose({ bodyPitch: mix(-0.2, 0.9, ease(k * 1.6)), wingSpread: 1, wingFlap: flap * 0.6 - 0.1, tailFan: 1, tailLift: -0.2, legsForward: ease(k * 1.5), fluff: 0, footL: { grip: 0 }, footR: { grip: 0 } });
    }
    return { mode: 'flying', x, y, facing, surfaceId: null, pose: p, behaviour: { ...flying, phase, labelTr } };
  }
  const k = clamp01((u - CROUCH_S - airS) / TOUCH_S);
  // Touchdown: toes close, the body rocks forward and settles while the wings fold.
  const rock = Math.exp(-5 * k) * Math.sin(k * Math.PI * 3);
  return {
    mode: f.to.mode,
    x: f.to.x,
    y: f.to.y,
    facing,
    surfaceId: f.to.surfaceId,
    pose: pose({ crouch: 0.55 * (1 - ease(k)) + 0.1 * rock, bodyPitch: 0.35 * (1 - ease(k)) - 0.2 * rock, wingSpread: 0.8 * (1 - ease(k * 1.4)), wingFlap: 0.3 * (1 - k), tailFan: 0.7 * (1 - k), fluff: 0, footL: { grip: ease(k * 3) }, footR: { grip: ease(k * 3) } }),
    behaviour: { ...flying, phase: 'touchdown', labelTr: 'konma' },
  };
}

/* ------------------------------------------------------------------ */
/* Timeline                                                            */
/* ------------------------------------------------------------------ */

const HOME_X = STAND_X + 58;
const EAT_X = STAND_X - 166;
const DRINK_X = STAND_X + 166;

const FLIGHT_TO_GROUND: Flight = {
  t0: 29,
  from: { x: HOME_X, y: PERCH_Y, surfaceId: 'stand-perch', mode: 'perched' },
  to: { x: 430, y: GROUND_Y, surfaceId: 'ground', mode: 'ground' },
  cruiseS: 1.1,
};
const WALK_END_X = 230;
const FLIGHT_TO_WALL: Flight = {
  t0: 38.5,
  from: { x: WALK_END_X, y: GROUND_Y, surfaceId: 'ground', mode: 'ground' },
  to: { x: 610, y: 170, surfaceId: 'wall-perch-top', mode: 'perched' },
  cruiseS: 0.9,
};
const FLIGHT_HOME: Flight = {
  t0: 45,
  from: { x: 610, y: 170, surfaceId: 'wall-perch-top', mode: 'perched' },
  to: { x: HOME_X, y: PERCH_Y, surfaceId: 'stand-perch', mode: 'perched' },
  cruiseS: 0.9,
};
/** Sim time at which the timeline's own dropping lands in the tray. */
const DEFECATE_T = 28;

function sidestep(t: number, t0: number, t1: number, x0: number, x1: number): Frame {
  const k = clamp01((t - t0) / (t1 - t0));
  return {
    mode: 'perched',
    x: mix(x0, x1, k),
    y: PERCH_Y,
    facing: x1 >= x0 ? 1 : -1,
    surfaceId: 'stand-perch',
    pose: pose({ stepPhase: frac((t - t0) * 1.6), headPitch: -0.15, eyeClosed: blink(t) }),
    behaviour: beh('sidestep', 'move', 'tünekte yan adım', ['LOCO', 'FOOT_L', 'FOOT_R']),
  };
}

function frameAt(tRaw: number): Frame {
  const t = ((tRaw % MOCK_LOOP_S) + MOCK_LOOP_S) % MOCK_LOOP_S;
  const onPerch = { mode: 'perched' as BirdMode, y: PERCH_Y, surfaceId: 'stand-perch' };
  if (t < 4) {
    return { ...onPerch, x: HOME_X, facing: 1, pose: pose({ ...gaze(t), eyeClosed: blink(t) }), behaviour: beh('idle', 'look', 'etrafı izleme', ['HEAD']) };
  }
  if (t < 8) return sidestep(t, 4, 8, HOME_X, EAT_X);
  if (t < 13) {
    // One bite: reach into the cup, come up, work the item with the beak.
    const u = frac((t - 8) / 2.5);
    const down = u < 0.45 ? ease(u / 0.15) * (1 - ease((u - 0.33) / 0.12)) : 0;
    const chew = u >= 0.45 ? 0.5 + 0.5 * Math.sin((u - 0.45) * 60) : 0;
    return {
      ...onPerch,
      x: EAT_X,
      facing: -1,
      pose: pose({ lean: 0.9 * down, headPitch: -0.55 * down, beakOpen: Math.max(0.6 * down, 0.35 * chew), crouch: 0.2 * down, tailLift: 0.15 * down }),
      behaviour: beh('eat', down > 0.3 ? 'take' : 'process', 'yem işleme', ['BEAK', 'HEAD', 'POSTURE']),
      heldFoodId: u >= 0.45 ? 'pellet' : null,
    };
  }
  if (t < 17) return sidestep(t, 13, 17, EAT_X, DRINK_X);
  if (t < 21) {
    // Dip the beak, then raise the head to let the water run down.
    const u = frac((t - 17) / 2);
    const dip = u < 0.5 ? ease(u / 0.15) * (1 - ease((u - 0.4) / 0.1)) : 0;
    const raise = u >= 0.5 ? Math.sin(((u - 0.5) / 0.5) * Math.PI) : 0;
    return {
      ...onPerch,
      x: DRINK_X,
      facing: 1,
      pose: pose({ lean: 0.85 * dip, headPitch: -0.5 * dip + 0.45 * raise, beakOpen: 0.25 * dip + 0.1 * raise, crouch: 0.2 * dip }),
      behaviour: beh('drink', dip > 0.3 ? 'dip' : 'swallow', 'su içme', ['BEAK', 'HEAD', 'POSTURE']),
    };
  }
  if (t < 23) return sidestep(t, 21, 23, DRINK_X, HOME_X);
  if (t < 27) {
    const k = ease((t - 23) / 0.6) * (1 - ease((t - 26.4) / 0.6));
    const nibble = 0.5 + 0.5 * Math.sin(t * 22);
    return {
      ...onPerch,
      x: HOME_X,
      facing: -1,
      pose: pose({ headYaw: -2.1 * k, headPitch: -0.5 * k, headRoll: 0.3 * k, fluff: 0.45 * k, wingSpread: 0.14 * k, beakOpen: 0.3 * nibble * k, eyeClosed: 0.3 * k }),
      behaviour: beh('preen', 'wing', 'tüy bakımı', ['BEAK', 'HEAD', 'WINGS']),
    };
  }
  if (t < 29) {
    const k = ease((t - 27) / 0.5) * (1 - ease((t - 28.4) / 0.5));
    return {
      ...onPerch,
      x: HOME_X,
      facing: -1,
      pose: pose({ crouch: 0.35 * k, tailLift: 0.85 * k, bodyPitch: -0.2 * k, fluff: 0.25 * k, tailFan: 0.3 * k }),
      behaviour: beh('defecate', 'void', 'dışkılama', ['TAIL', 'POSTURE']),
    };
  }
  if (t < FLIGHT_TO_GROUND.t0 + flightDuration(FLIGHT_TO_GROUND)) return flightFrame(FLIGHT_TO_GROUND, t);
  if (t < 37.5) {
    const t0 = FLIGHT_TO_GROUND.t0 + flightDuration(FLIGHT_TO_GROUND);
    const k = clamp01((t - t0) / (37.5 - t0));
    return {
      mode: 'ground',
      x: mix(FLIGHT_TO_GROUND.to.x, WALK_END_X, k),
      y: GROUND_Y,
      facing: -1,
      surfaceId: 'ground',
      pose: pose({ stepPhase: frac((t - t0) * 1.5), bodyPitch: -0.25, headPitch: -0.05, footL: { grip: 0.2 }, footR: { grip: 0.2 }, eyeClosed: blink(t) }),
      behaviour: beh('walk', 'move', 'yürüme', ['LOCO', 'FOOT_L', 'FOOT_R']),
    };
  }
  if (t < 38.5) {
    return { mode: 'ground', x: WALK_END_X, y: GROUND_Y, facing: 1, surfaceId: 'ground', pose: pose({ ...gaze(t), bodyPitch: -0.1, footL: { grip: 0.2 }, footR: { grip: 0.2 } }), behaviour: beh('idle', 'look', 'etrafı izleme', ['HEAD']) };
  }
  if (t < FLIGHT_TO_WALL.t0 + flightDuration(FLIGHT_TO_WALL)) return flightFrame(FLIGHT_TO_WALL, t);
  if (t < 45) {
    const call = t > 42.5 && t < 43.6 ? 0.5 + 0.3 * Math.sin(t * 40) : 0;
    return { mode: 'perched', x: 610, y: 170, facing: 1, surfaceId: 'wall-perch-top', pose: pose({ ...gaze(t + 2), beakOpen: call, eyeClosed: blink(t) }), behaviour: beh(call > 0 ? 'vocalise' : 'idle', 'call', call > 0 ? 'ıslık' : 'etrafı izleme', call > 0 ? ['VOICE', 'BEAK'] : ['HEAD']) };
  }
  const homeLand = FLIGHT_HOME.t0 + flightDuration(FLIGHT_HOME);
  if (t < homeLand) return flightFrame(FLIGHT_HOME, t);
  if (t < 52) {
    // Settling down for the night: fluffing up, eyelids getting heavy.
    const k = ease((t - homeLand) / (52 - homeLand));
    return { ...onPerch, x: HOME_X, facing: 1, pose: pose({ fluff: 0.1 + 0.5 * k, eyeClosed: Math.max(0.5 * k, blink(t, 1.9)), crouch: 0.2 * k, headPitch: -0.1 * k }), behaviour: beh('rest', 'settle', 'dinlenme', ['POSTURE']) };
  }
  // Asleep: head turned back into the scapulars, one foot drawn up, fluffed, eyes closed.
  const k = ease((t - 52) / 2.5) * (1 - ease((t - (MOCK_LOOP_S - 1.5)) / 1.5));
  return {
    ...onPerch,
    x: HOME_X,
    facing: 1,
    pose: pose({ fluff: mix(0.6, 0.95, k), eyeClosed: mix(0.5, 1, k), crouch: mix(0.2, 0.4, k), headTuck: k, bodyPitch: -0.12 * k, footL: { lift: k, grip: 1 } }),
    behaviour: beh('sleep', 'roost', 'uyku', ['POSTURE', 'HEAD', 'FOOT_L']),
    asleep: true,
  };
}

/* ------------------------------------------------------------------ */
/* Snapshot assembly                                                   */
/* ------------------------------------------------------------------ */

interface World {
  droppings: Dropping[];
  foodFrac: number;
  waterFrac: number;
  senses: { camera: boolean; microphone: boolean };
}

function toSnapshot(t: number, f: Frame, world: World): Snapshot {
  const bird: BirdKinematics = { room: MOCK_ROOM.key, x: f.x, y: f.y, facing: f.facing, mode: f.mode, surfaceId: f.surfaceId, lengthDip: MOCK_BIRD_LENGTH, pose: f.pose };
  const hour = (9 + t / 3600) % 24;
  return {
    tick: Math.round(t * 20),
    simTimeMs: 1_700_000_000_000 + Math.round(t * 1000),
    speed: 1,
    paused: false,
    name: 'Çakıl',
    named: true,
    rooms: [MOCK_ROOM],
    surfaces: MOCK_SURFACES,
    props: mockProps(world.foodFrac, world.waterFrac),
    droppings: world.droppings,
    bird,
    behaviour: f.behaviour,
    heldFoodId: f.heldFoodId ?? null,
    signals: { ageDays: 365, stage: 'juvenile', mass: 452, bcs: 3, hunger: 0.3, thirst: 0.25, satiety: 0.5, voidUrge: 0.4, sleepPropensity: f.asleep ? 1.1 : 0.2, darkness: f.asleep ? 1 : 0, hourOfDay: hour },
    appearance: { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 0.9, scale: 0.995 },
    hygiene: 1 - Math.min(1, world.droppings.reduce((a, d) => a + d.faecesG + d.uratesG + d.liquidMl, 0) / 30),
    vitals: [],
    senses: world.senses,
  };
}

function worldAt(tRaw: number): World {
  const t = ((tRaw % MOCK_LOOP_S) + MOCK_LOOP_S) % MOCK_LOOP_S;
  const droppings = BASE_DROPPINGS.slice();
  if (t >= DEFECATE_T) {
    droppings.push({ id: 6, room: MOCK_ROOM.key, x: HOME_X + 26, y: TRAY_Y, surfaceId: 'stand-tray', bornSimMs: 1_700_000_000_000 + DEFECATE_T * 1000, faecesG: 1.3, uratesG: 0.14, liquidMl: 1.0, tint: [104, 100, 58] });
  }
  // The cups go down a little while the bird eats and drinks; nothing refills by itself.
  const foodFrac = 0.5 - 0.04 * clamp01((t - 8) / 5);
  const waterFrac = 0.45 - 0.03 * clamp01((t - 17) / 4);
  return { droppings, foodFrac, waterFrac, senses: { camera: false, microphone: false } };
}

/** Snapshot of the looping demo timeline at `tSeconds` (any real number). */
export function mockTimeline(tSeconds: number): Snapshot {
  return toSnapshot(tSeconds, frameAt(tSeconds), worldAt(tSeconds));
}

function climbingStill(): Snapshot {
  const s = mockTimeline(1);
  const y = (PERCH_Y + GROUND_Y) / 2 + 40;
  s.bird = { ...s.bird, x: STAND_X, y, facing: 1, mode: 'climbing', surfaceId: 'stand-pole', pose: pose({ stepPhase: 0.2, headPitch: 0.3, beakOpen: 0.2, tailFan: 0.2, fluff: 0 }) };
  s.behaviour = beh('climb', 'move', 'tırmanma', ['LOCO', 'FOOT_L', 'FOOT_R', 'BEAK']);
  return s;
}

function sensesStill(): Snapshot {
  const s = mockTimeline(1.2);
  s.senses = { camera: true, microphone: true };
  s.bird = { ...s.bird, facing: -1 };
  s.appearance = { ...s.appearance, irisTone: 1, tailAdultFrac: 1 };
  return s;
}

/**
 * Drinking where there is no bowl of its own under the beak (on the neighbour's branch, next to
 * its bowl): the core gives no point to reach, and the pose leans by itself (feeding.ts `unaimed`).
 * `k` 0..1 is how far into the dip.
 */
function unaimedDrinkStill(k: number, facing: 1 | -1 = 1): Snapshot {
  const s = mockTimeline(1.2);
  const { reach: _none, ...bird } = s.bird;
  s.bird = { ...bird, facing, pose: pose({ lean: 0.85 * k, headPitch: -0.5 * k, beakOpen: 0.25 * k, crouch: 0.2 * k }) };
  return s;
}

const flightT = (f: Flight, into: number): number => f.t0 + into;

/** Named stills covering every state the renderer must draw. */
export const MOCK_STILLS: Record<string, Snapshot> = {
  perchedIdle: mockTimeline(1.2),
  sidestep: mockTimeline(5.47),
  eating: mockTimeline(8.6),
  eatingChew: mockTimeline(9.9),
  drinking: mockTimeline(17.55),
  preening: mockTimeline(25),
  defecating: mockTimeline(28.05),
  preFlightCrouch: mockTimeline(flightT(FLIGHT_TO_GROUND, CROUCH_S - 0.02)),
  takeOff: mockTimeline(flightT(FLIGHT_TO_GROUND, CROUCH_S + 0.24)),
  cruiseUpstroke: mockTimeline(flightT(FLIGHT_TO_GROUND, CROUCH_S + TAKEOFF_S + 0.5)),
  cruiseDownstroke: mockTimeline(flightT(FLIGHT_TO_GROUND, CROUCH_S + TAKEOFF_S + 0.58)),
  landingFlare: mockTimeline(flightT(FLIGHT_TO_GROUND, CROUCH_S + TAKEOFF_S + FLIGHT_TO_GROUND.cruiseS + 0.3)),
  touchdown: mockTimeline(flightT(FLIGHT_TO_GROUND, CROUCH_S + TAKEOFF_S + FLIGHT_TO_GROUND.cruiseS + FLARE_S + 0.08)),
  walkGround: mockTimeline(34.2),
  wallPerchCall: mockTimeline(43),
  sleeping: mockTimeline(58),
  climbing: climbingStill(),
  adultWithSenses: sensesStill(),
  unaimedDrinkHalf: unaimedDrinkStill(0.5),
  unaimedDrink: unaimedDrinkStill(1),
  unaimedDrinkLeft: unaimedDrinkStill(1, -1),
};

/** Start and end (seconds on the timeline) of the first complete flight, for frame sequences. */
export const MOCK_FLIGHT_SPAN: [number, number] = [FLIGHT_TO_GROUND.t0, FLIGHT_TO_GROUND.t0 + flightDuration(FLIGHT_TO_GROUND)];

/** Seconds on the timeline of the stills that come straight from it (the rest are composed). */
export const MOCK_STILL_TIMES: Record<string, number> = Object.fromEntries(
  Object.entries(MOCK_STILLS)
    .filter(([name]) => name !== 'climbing' && name !== 'adultWithSenses' && !name.startsWith('unaimed'))
    .map(([name, s]) => [name, (s.simTimeMs - 1_700_000_000_000) / 1000]),
);
