/**
 * Shared contracts between the simulation core, the Electron main process and the renderers.
 *
 * Rules that every module must respect:
 *  - The simulation core (src/core) is pure TypeScript: no Electron, no DOM, no Node APIs,
 *    no Date.now(), no Math.random(). Time and randomness are injected.
 *  - Everything in `SimState` is plain JSON (numbers, strings, booleans, arrays, objects).
 *  - Units: mass g, energy kJ, water mL, time s (sim seconds) unless a field name says otherwise
 *    (`...Ms`, `...Days`, `...Dip`).
 *  - Screen geometry is expressed in DIP (device independent pixels) in a room-local frame:
 *    origin top-left of the display work area, x to the right, y DOWN.
 */
import type { SoundFrame } from './neuro/cochlea';
import type { SightFrame } from './neuro/retina';

/* ------------------------------------------------------------------ */
/* Parameters                                                          */
/* ------------------------------------------------------------------ */

/** K = sourced, K-zayif = weak / secondary source, V = simulation assumption. */
export type ParamStatus = 'K' | 'K-zayif' | 'V';

export interface ParamDef {
  key: string;
  value: number;
  unit: string;
  /** Turkish, one sentence: what the number means. */
  meaning: string;
  status: ParamStatus;
  /** Citation or "simülasyon varsayımı". Never empty. */
  source: string;
}

/* ------------------------------------------------------------------ */
/* Food                                                                */
/* ------------------------------------------------------------------ */

export type FoodCategory =
  | 'pellet'
  | 'seed'
  | 'nut'
  | 'vegetable'
  | 'fruit'
  | 'legume'
  | 'treat'
  | 'toxic';

export interface FoodItem {
  id: string;
  nameTr: string;
  category: FoodCategory;
  /** g per 100 g as fed. water+protein+fat+nfe+fibre+ash must sum to 100 (±0.5). */
  water: number;
  protein: number;
  fat: number;
  nfe: number;
  fibre: number;
  ash: number;
  /** Fraction of each macronutrient that leaves the gut by absorption (rest becomes faecal residue). */
  digestP: number;
  digestF: number;
  digestC: number;
  digestAsh: number;
  /** Mean mass of one bite, g. */
  biteG: number;
  /** Mean handling time for one bite (manipulate, dehusk, swallow), s. */
  handlingS: number;
  /** Fraction of the taken mass dropped as husk/crumb (leaves the cup, never ingested). */
  wasteFrac: number;
  /** true when the bird holds the item in a foot while eating. */
  needsFoot: boolean;
  /** Sensory features 0..1 driving innate taste preference (NOT nutritional suitability). */
  sensory: { fat: number; sugar: number; crunch: number; colour: number };
  /** RGB 0..255 tint the item gives to the faecal part of droppings. */
  faecesTint: [number, number, number];
  /** Recommended maximum share of daily as-fed intake (0..1) for the suitability score. */
  maxShare: number;
  /** false for toxic items: listed with a reason, can never be put in the cup. */
  offerable: boolean;
  toxicReasonTr?: string;
  status: ParamStatus;
  source: string;
}

/* ------------------------------------------------------------------ */
/* Biology state                                                       */
/* ------------------------------------------------------------------ */

/**
 * Contents of one gut compartment.
 * Energy `e` is metabolisable energy computed once at ingestion with the ME formula
 * (18*protein + 39*fat + 17*NFE kJ per 100 g as fed). It travels with the digestible fraction
 * and is credited when that fraction is absorbed. Digestibility decides only how much dry mass
 * becomes faecal residue; it is never applied to energy a second time.
 */
export interface GutContent {
  /** Free water, mL. */
  w: number;
  /** Digestible (absorbable) dry matter, g. */
  d: number;
  /** Indigestible residue dry matter, g. */
  r: number;
  /** Metabolisable energy still carried by `d`, kJ. */
  e: number;
  /** Absorbable protein carried by `d`, g (for nitrogen accounting). */
  p: number;
  /** Absorbable minerals carried by `d`, g (excreted later as urine solutes). */
  m: number;
  /** Absorbable calcium, g: a part of `m` (added 11 Dec 2026; 0 in older saves). */
  ca: number;
  /** Mass-weighted tint of the residue (RGB 0..255). */
  tint: [number, number, number];
}

/** Single cloacal compartment. No separate urine store (birds have no bladder). */
export interface CloacaContent {
  /** Faecal residue dry mass, g. */
  r: number;
  /** Water bound to faeces, mL. */
  wFaecal: number;
  /** Urates (white part), g. */
  urates: number;
  /** Liquid urine incl. dissolved solutes, mL. */
  urine: number;
  /** Dissolved non-urate solutes, g (minerals, non-urate nitrogen). */
  solutes: number;
  tint: [number, number, number];
}

export type ActivityLevel = 'sleep' | 'restQuiet' | 'maintenance' | 'locomotion' | 'flight';

export type LifeStage = 'juvenile' | 'subadult' | 'adult' | 'senior';

export interface FeatherTract {
  /** Fraction of feathers of this tract already replaced by adult generation, 0..1. */
  adultFrac: number;
  /** Fraction currently missing or growing, 0..1. */
  growingFrac: number;
}

export interface PlumageState {
  /** Tail (rectrices): juvenile tail has dark tips, adult is clean red. */
  tail: FeatherTract;
  wings: FeatherTract;
  contour: FeatherTract;
  /** Feather upkeep from preening, 0..1. */
  care: number;
  /** true while a moult wave is active. */
  moulting: boolean;
  /** How far the feathers of each of eight parts are pushed out of place, 0..1 (bio/plumage.ts; schema 28). */
  dishevel: number[];
  /** How far the tail feathers are pushed out of place, 0..1 (schema 28). */
  tailDishevel: number;
}

/** Cumulative ledgers since hatch of this save. All monotonically non-decreasing. */
export interface Ledger {
  foodInG: number;
  drinkInMl: number;
  foodWaterInMl: number;
  metabolicWaterMl: number;
  evapOutMl: number;
  voidedWaterMl: number;
  faecalDryOutG: number;
  uratesOutG: number;
  solutesOutG: number;
  absorbedDryG: number;
  energyAbsorbedKJ: number;
  energySpentKJ: number;
  /** Heat lost in fat synthesis etc., kJ. */
  conversionHeatKJ: number;
  /** Closure term: mass leaving as respiratory gases (CO2 - O2), g. Computed, not measured. */
  respiratoryMassOutG: number;
  droppings: number;
  /** Laid eggs: their dry matter (yolk and albumen solids, shell), g; their water, mL; their energy, kJ (schema 10). */
  eggDryOutG: number;
  eggWaterOutMl: number;
  eggEnergyOutKJ: number;
  /**
   * Calcium the structural skeleton gave up to the blood beyond medullary bone, g (schema 10).
   * The model counts all lean dry matter as protein, so in the energy closure this mass carries
   * the protein energy it was booked with (mePerGProtein x g).
   */
  skeletonCaDrawnG: number;
  /** Calcium given back to the structural skeleton from a later surplus, g (schema 10; same energy note). */
  skeletonCaRestoredG: number;
}

export interface BioState {
  /** Sim time of hatch, ms epoch. Age = (simTimeMs - hatchSimMs). */
  hatchSimMs: number;
  /** Lean structural wet mass at reference hydration, g. */
  lean: number;
  /** Stored lipid, g. */
  fat: number;
  /** Short-term energy reserve (glycogen + circulating substrates), kJ. */
  reserve: number;
  /** Body water outside the gut, mL. */
  water: number;
  /** Catabolised protein awaiting excretion, g protein-equivalent. */
  nPool: number;
  /** Absorbed minerals awaiting renal excretion, g. */
  mineralPool: number;
  crop: GutContent;
  gastric: GutContent;
  intestine: GutContent;
  cloaca: CloacaContent;
  /** Individual ideal structural mass (lean + adipose) at adulthood, g. */
  idealMass: number;
  /** Homeostatic sleep pressure 0..1. */
  sleepPressure: number;
  /** Short-term muscular fatigue 0..1. */
  fatigue: number;
  /** The breast muscle's anaerobic store 0..1 (full = 1): it pays the wings beyond full-speed power (§146). */
  flightStore: number;
  activity: ActivityLevel;
  asleep: boolean;
  /** Overall health index 0..1 and its sub-indices (1 = good). */
  health: number;
  healthParts: {
    nutrition: number;
    hydration: number;
    hygiene: number;
    sleep: number;
    stress: number;
    dietQuality: number;
    /** Reproductive disorder: low blood calcium, an egg that does not come out (schema 10). */
    reproduction: number;
  };
  /** Fast affect drives 0..1. */
  stress: number;
  curiosity: number;
  socialNeed: number;
  /** Bond: slow trust accumulates over days, session trust within one sitting. */
  trustSlow: number;
  trustSession: number;
  plumage: PlumageState;
  /** 0 = dark grey (fledgling), 1 = pale yellow (adult). */
  irisTone: number;
  /** Rolling 7 sim-day intake by food category, g as fed. Index 0 = today. */
  intakeHistory: Array<Record<string, number>>;
  /** Seconds of sleep in the rolling sim-day window (for the sleep health term). */
  sleepSecToday: number;
  /** Random multiplier of the defecation threshold, redrawn after every dropping. */
  voidJitter: number;
  /** Sim time of the last dropping, ms. */
  lastVoidSimMs: number;
  ledger: Ledger;
  /** The female reproductive body (schema 10). */
  repro: ReproState;
}

/** A follicle in rapid yolk deposition (the follicular hierarchy). */
export interface Follicle {
  /** Yolk deposited, g wet. */
  yolkG: number;
  /** Days its yolk has hardly grown (towards atresia). */
  stallDays: number;
  /** Being resorbed (atresia): its yolk goes back into the body. */
  atretic: boolean;
}

export type OviductStage = 'infundibulum' | 'magnum' | 'isthmus' | 'shell' | 'ready';

/** The egg on its way down the oviduct. */
export interface OviductEgg {
  stage: OviductStage;
  /** Hours spent in the current stage. */
  hours: number;
  /** Yolk, g wet. */
  yolkG: number;
  /** Albumen laid round it, g wet. */
  albumenG: number;
  /** Calcium laid down in the shell, g. */
  shellCaG: number;
  /** Met stored sperm in the infundibulum. Known to the simulation only: a bird cannot know it. */
  fertile: boolean;
  /** Progress of the contractions that push the finished egg out, 0..1. */
  layProgress: number;
  /** Hours the finished egg has stayed in. */
  heldH: number;
}

/**
 * The female reproductive body. Hormones are relative levels 0..1, except oestradiol (pg/ml,
 * on the starling's scale of Williams et al. 2004) and the calcium pools (g).
 */
export interface ReproState {
  /** Individual age at which the axis is half way mature, days (drawn once from the seed). */
  pubertyDays: number;
  /** Long-day state of the hypothalamus (deep-brain photoreceptors, TSH, DIO2, T3), 0..1. */
  t3: number;
  /** Firing of the hypothalamic cells in their last episode, 0..1 (written by the circuit). */
  gnrh: number;
  vip: number;
  pom: number;
  lh: number;
  fsh: number;
  prl: number;
  /** Plasma oestradiol, pg/ml. */
  e2: number;
  p4: number;
  /** Small yellow follicles recruited by FSH (a pool, not individuals). */
  smallFollicles: number;
  /** Progress towards the selection of the next follicle, 0..1. */
  selectDrive: number;
  follicles: Follicle[];
  /** Hours since the LH surge for the mature follicle began; -1 = none. */
  surgeH: number;
  oviduct: OviductEgg | null;
  /** Exchangeable calcium (blood and bone surface), g; its fill sets the ionised calcium. */
  caBufferG: number;
  /** Calcium stored in medullary bone, g. */
  medullaryCaG: number;
  /** Fill of the sperm storage tubules, 0..1. */
  sperm: number;
  /** Eggs laid in this life. */
  eggsLaid: number;
  /** Share of the last slow step the brood patch lay on eggs, 0..1 (written by behaviour). */
  broodContact: number;
}

/** Signals derived from BioState every tick. Never integrated on their own. */
export interface BioSignals {
  ageDays: number;
  stage: LifeStage;
  /** Total body mass readout, g. */
  mass: number;
  /** Keel / body condition score 1..5 (3 ideal). */
  bcs: number;
  hunger: number;
  thirst: number;
  satiety: number;
  /** Cloaca fill relative to the current threshold; >= 1 requests defecation. */
  voidUrge: number;
  /** Sleep propensity (pressure + darkness - circadian alerting), roughly 0..1.3. */
  sleepPropensity: number;
  /** 0 day .. 1 night, with dusk/dawn ramps. */
  darkness: number;
  /** Local hour of sim day, 0..24. */
  hourOfDay: number;
}

/* ------------------------------------------------------------------ */
/* World                                                               */
/* ------------------------------------------------------------------ */

export interface RoomSpec {
  /** Stable key, e.g. the Electron display id as string. */
  key: string;
  widthDip: number;
  heightDip: number;
  primary: boolean;
}

export type SurfaceKind = 'ground' | 'perch' | 'pole' | 'rim' | 'tray';

/** A place the bird can stand on / hold on to. Horizontal segment unless kind is 'pole'. */
export interface Surface {
  id: string;
  room: string;
  kind: SurfaceKind;
  /** Segment endpoints, room DIP. For horizontal surfaces y0 == y1 (top of the surface). */
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  /** Cross-section radius in DIP (0 for flat ground/tray). Used for toe wrap. */
  radiusDip: number;
  perchable: boolean;
  climbable: boolean;
  /** Preferred roost for sleeping. */
  roost: boolean;
  /** Drawn by another program (the neighbouring bird's branch, the nest's twig): not drawn here. */
  outside?: boolean;
  /**
   * Part of the nest hollow (see `OutsidePerch.hollow`): 'entrance' is the lower rim of its
   * hole, in the room; 'floor', 'wall' (the inner face of the front wall, climbed between the
   * rim and the floor) and 'bough' (a branch across the cavity) lie inside it, behind the front wall.
   */
  hollow?: HollowPart;
}

/**
 * The parts of a nest hollow a body can be on. The hollow is a cavity behind the plane the birds
 * move in (its front wall hangs just behind that plane, its hole opens into it): a body gets into
 * it only through the hole, by the rim, and inside it only the cavity's walls and what else is
 * inside are around it.
 */
export type HollowPart = 'entrance' | 'floor' | 'wall' | 'bough';

/** An upright rectangle in room DIP. */
export interface OutsideBody {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
  /** A thing (a bowl), not a bird: nothing is kept free around it for turning or for wings. */
  thing?: boolean;
  /**
   * One part of another bird's body (its head, a wing...), as that bird's program publishes it:
   * solid, but not a bird of its own to see; the bird is seen by its whole outline.
   */
  part?: boolean;
  /**
   * false: the whole outline of another bird whose parts are given apart (`part`). It is what is
   * seen of that bird, but only its parts are solid: the empty corners of the outline are not.
   */
  solid?: boolean;
  /**
   * Inside the nest hollow: a wall of its cavity, or a bird that is in it. Solid only for a body
   * that is inside the hollow too; a body in the room passes in front of it.
   */
  hollow?: boolean;
}

/**
 * The top of a branch another program draws, at its two ends, room DIP. With `hollow` a part of
 * the nest hollow: 'entrance' the rim of its hole (stood on like a branch), 'floor' the floor of
 * the cavity (walked on), 'wall' the inner face of the front wall from the rim (x0, y0) straight
 * down to the floor (x1, y1) (climbed), 'bough' a branch across the cavity (held, hopped onto from
 * the floor).
 */
export interface OutsidePerch {
  id: string;
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  hollow?: HollowPart;
}

/**
 * What stands around the bird that is not its own: the bodies of other birds (solid) and the
 * places to stand that another program draws. Told afresh on every look; of it only the places to stand are
 * stored (`WorldState.places`), for a bird that is saved on one of them.
 */
export interface Outside {
  bodies: OutsideBody[];
  perches: OutsidePerch[];
  /** Bowls another program draws (absent: none). Their bodies are among `bodies` as things. */
  bowls?: OutsideBowl[];
}

/**
 * A bowl another program draws, room DIP: the middle of its mouth (`x`, `rimY`), half the
 * width of the mouth, how far it reaches down from the rim. `contentY`: the top of what is
 * drawn in it (food or water), as its surfaces show it; null when nothing is drawn in it.
 * `available`: how much of what is in it (g, mL) can leave it through this bird's beak: what
 * its owner says is in it, less what this bird took that the owner has not yet taken off; 0
 * while the owner does not take account of what others take (then nothing comes out of it).
 * `foodId`: what the food in it is (food bowls).
 */
export interface OutsideBowl {
  id: string;
  kind: 'food' | 'water';
  x: number;
  rimY: number;
  half: number;
  depth: number;
  contentY: number | null;
  available: number;
  foodId?: string;
}

export type PropKind = 'stand' | 'perch' | 'foodCup' | 'waterCup' | 'tray' | 'toy';

export interface FoodPortion {
  foodId: string;
  grams: number;
}

export interface Prop {
  id: string;
  kind: PropKind;
  room: string;
  /** Anchor in room DIP (centre-bottom of the prop). */
  x: number;
  y: number;
  widthDip: number;
  heightDip: number;
  /** foodCup only. */
  food?: FoodPortion[];
  foodCapacityG?: number;
  /** Husks/crumbs lying in or around the cup, g (cosmetic, cleaned with the cup). */
  debrisG?: number;
  /** waterCup only. */
  waterMl?: number;
  waterCapacityMl?: number;
  /** A dropping fell into this cup. */
  contaminated?: boolean;
  /** toy only. */
  toyType?: string;
}

/** An egg the bird has laid, lying in the world. */
export interface Egg {
  id: number;
  room: string;
  x: number;
  y: number;
  surfaceId: string;
  laidSimMs: number;
  massG: number;
  /** Met sperm. Known to the simulation only: no bird can see it. */
  fertile: boolean;
  /** Share of a full shell's calcium the shell gland laid down, 0..1 (thin or soft below the full shell). */
  shellFrac: number;
  /** Days of warmed development (embryo age). */
  embryoDays: number;
  /** Hours since it was last warmed. */
  coldH: number;
  /** The embryo has died (or there never was one). */
  dead: boolean;
  /** The shell cracked (a fall, or too thin to hold): nothing can develop in it. */
  broken: boolean;
}

/** What can be seen of a laid egg. */
export type EggView = Pick<Egg, 'id' | 'room' | 'x' | 'y' | 'surfaceId' | 'shellFrac' | 'broken'>;

export interface Dropping {
  id: number;
  room: string;
  x: number;
  y: number;
  surfaceId: string;
  bornSimMs: number;
  /** Wet faecal part (residue + bound water), g. */
  faecesG: number;
  /** White urate part, g. */
  uratesG: number;
  /** Clear liquid part, mL. */
  liquidMl: number;
  tint: [number, number, number];
  /**
   * In the air: it left the vent and has met nothing yet (`surfaceId` is '' meanwhile). Its velocity, m/s (room
   * axes, y down); `past`: the wood it fell behind (the bird stood on it, its tail over the back); `inside`: it
   * falls inside the nest hollow. Absent: it lies. Since schema 24.
   */
  fall?: { vx: number; vy: number; past?: string; inside?: true };
}

/* ------------------------------------------------------------------ */
/* Bird kinematics and pose                                            */
/* ------------------------------------------------------------------ */

export type BirdMode = 'perched' | 'ground' | 'climbing' | 'flying';

export interface FootPose {
  /** 0 open .. 1 fully wrapped around the surface. */
  grip: number;
  /** 0 on the surface .. 1 lifted clear. */
  lift: number;
  /** 0 under the body .. 1 raised to the beak (holding food, scratching). */
  reach: number;
}

/**
 * Normalised animation channels produced by the core at the motion tick.
 * The renderer maps them onto whatever skeleton it has (placeholder rig or a purchased GLB)
 * and only adds smoothing and secondary motion. It must never invent behaviour.
 * Angles are radians relative to the relaxed perched pose.
 */
export interface PoseChannels {
  /** + = nose up. Level flight is about -0.6, landing flare about +0.9. */
  bodyPitch: number;
  /** 0 standing tall .. 1 deep crouch. */
  crouch: number;
  /** 0 sleek .. 1 fully fluffed. */
  fluff: number;
  /** 0 upright .. 1 leaning far forward and down (reaching into a cup). */
  lean: number;
  headYaw: number;
  headPitch: number;
  headRoll: number;
  /** 0 normal .. 1 head turned back and tucked into the scapulars (sleep). */
  headTuck: number;
  /**
   * 0 a look .. 1 the head brought round to the bird's own body (preening): how far a turn of the
   * head is a reach rather than a look. A look turns the head about the vertical and keeps it
   * level however far it goes; only a reach bends the neck round the shoulder.
   */
  headReach: number;
  beakOpen: number;
  eyeClosed: number;
  /** 0 folded .. 1 fully extended. */
  wingSpread: number;
  /** Which wing opens: 0 both, -1 only the left, +1 only the right. */
  wingSide: number;
  /** Stroke position -1 (bottom of downstroke) .. 1 (top of upstroke). */
  wingFlap: number;
  tailFan: number;
  tailLift: number;
  /** 0 legs under the body .. 1 legs thrown forward for landing. */
  legsForward: number;
  /** A leg stretched down and back beside its wing: 0 none .. -1 the left, +1 the right. */
  legBack: number;
  /** 0..1 phase of the stepping cycle (walk, sidestep, climb). */
  stepPhase: number;
  footL: FootPose;
  footR: FootPose;
}

/** Body resources a behaviour phase can lock. */
export type BodyResource =
  | 'LOCO'
  | 'FOOT_L'
  | 'FOOT_R'
  | 'BEAK'
  | 'HEAD'
  | 'WINGS'
  | 'VOICE'
  | 'TAIL'
  | 'POSTURE';

/**
 * Where the bird's beak is going, while it is busy at something it reaches into (a bowl).
 * The body's drawing brings the tip of the beak to this point; the core never draws.
 */
export interface BeakReach {
  /** The point in the room (DIP) the tip of the beak is brought to. */
  x: number;
  y: number;
  /** How far along the way the beak is: 0 turned to the thing, head still up .. 1 the tip is there. */
  k: number;
  /** How fast `k` changes, per second: the motor's own speed (absent: not known), so that the drawing can follow the body between two steps. */
  v?: number;
  /**
   * How the head comes to it: from above, beak pointing down (into a bowl, onto wood; the
   * default), or from the side, the head held as the pose holds it (another bird's head or body).
   */
  from?: 'above' | 'side';
}

/**
 * The beat of the wings while the bird flies: where in the stroke the wing is, as something
 * that runs on between two steps of the simulation (the `wingFlap` channel is the same stroke,
 * read off once a step; a wing drawn from that alone has three positions to a beat).
 */
export interface WingBeat {
  /** Phase of the stroke, rad, running on through a flight; the stroke is bias + amp * sin(phase). */
  phase: number;
  amp: number;
  bias: number;
}

/**
 * The part of its own plumage the bird is busy with while it preens. The core says which part and
 * how long; bringing the beak into the feathers there is the drawing's business.
 */
export interface PreenContact {
  /** 0 breast, 1 wing, 2 back, 3 flank. */
  tract: number;
  /** 1 = the bird's left, -1 = its right. */
  side: 1 | -1;
  /** How far the head has turned to it: 0 not yet .. 1 there. */
  k: number;
  /** Seconds since this stroke of the beak began. */
  t: number;
  /** Strokes of this bout before this one. */
  n: number;
}

/**
 * A hop in progress: its two ends (feet, room DIP) and the time since it began. Where the hips and the
 * feet are at any moment of it follows from these alone (core/world/hop.ts `hopMotion`, `hopAt`), so the
 * drawing has them for every frame and not only once a step.
 */
export interface HopView {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  /** The same way in metres: along, and up (+). */
  along: number;
  rise: number;
  /** Length of the bird, m. */
  lengthM: number;
  /** It leaves the ground, lands on the ground (not a branch). */
  ground0: boolean;
  ground1: boolean;
  t: number;
  dur: number;
}

export interface BirdKinematics {
  room: string;
  /** Feet contact point (or body centre while flying), room DIP. */
  x: number;
  y: number;
  /** 1 = facing right, -1 = facing left. */
  facing: 1 | -1;
  /** The body's turn in the floor plan, rad (0: right in profile, pi: left, pi/2: the viewer; core/world/bodyYaw.ts). Absent: drawn from `facing`. */
  heading?: number;
  /** Where the body is turning to, rad (the same measure). */
  headingTo?: number;
  /** How fast the body turns, rad/s (the core's own speed, for drawing it between two steps). */
  headingV?: number;
  mode: BirdMode;
  /** Surface currently held / stood on, null while flying. */
  surfaceId: string | null;
  /** Body length in DIP (beak tip to tail tip); world scale = lengthDip / 0.33 m. */
  lengthDip: number;
  pose: PoseChannels;
  /** Present while the bird is busy at a bowl it stands at (see BeakReach). */
  reach?: BeakReach;
  /**
   * The posture of the reach (core/body/reachPose, §170): the share `k` of the shape `d` of the
   * whole reach is put on the bird's own joints; `kV` is how fast `k` changes, per second.
   * Present while anything of a reach is in the body, also after the behaviour let it go. `own`:
   * the pose channels it is put on as the body carries them (core/body/reachPose CARRY_CHANNELS).
   */
  reachPose?: { k: number; kV: number; d: number[]; own?: number[] };
  /**
   * The pose channels a reach is put on as the body carries them, at all times, and how fast each
   * moves, per second (core/body/reachPose CARRY_CHANNELS; §195, 22 Dec 2026). The drawing draws
   * these channels so always: with its own smoothing of them until a reach began and the core's
   * after, the drawn beak jumped 7 DIP in one frame where the two had come apart (motion film of
   * 22 Dec 2026, seed 2024, explore/touch).
   */
  carry?: { x: number[]; v: number[] };
  /** Present while the body is still coming after its feet, which went with the wood they hold: how far it is from where it stands over them, room DIP (world/footing.ts). */
  lag?: { x: number; y: number };
  /** Present while the bird preens (see PreenContact). */
  preen?: PreenContact;
  /** Present while the wings beat in flight. */
  beat?: WingBeat;
  /** Present while the bird hops: the drawing opens and bends the legs by it (core/world/hop.ts). */
  hop?: HopView;
}

/* ------------------------------------------------------------------ */
/* Snapshot (core -> renderers)                                        */
/* ------------------------------------------------------------------ */

export interface VitalRow {
  key: string;
  group: 'kimlik' | 'beden' | 'sindirim' | 'ihtiyac' | 'durum' | 'beyin' | 'ureme' | 'bag' | 'defter';
  labelTr: string;
  value: number | string;
  unit: string;
  /** One-line Turkish explanation shown as tooltip. */
  meaningTr: string;
}

export interface BehaviourInfo {
  id: string;
  phase: string;
  /** Neutral ethogram label in Turkish (yürüme, yem işleme, tüy bakımı ...). */
  labelTr: string;
  locks: BodyResource[];
}

export interface Snapshot {
  /** Monotonic counter, +1 per motion tick. */
  tick: number;
  simTimeMs: number;
  speed: number;
  paused: boolean;
  name: string;
  /** true only when a name is stored (older saves, tests). The bird is not named by typing; it learns what it is called. */
  named: boolean;
  rooms: RoomSpec[];
  surfaces: Surface[];
  props: Prop[];
  droppings: Dropping[];
  /** Laid eggs as they lie (what can be seen of them: no fertility, no embryo). Absent in older snapshots. */
  eggs?: EggView[];
  bird: BirdKinematics;
  behaviour: BehaviourInfo;
  /** Food item currently held in beak or foot, if any. */
  heldFoodId: string | null;
  signals: BioSignals;
  appearance: {
    irisTone: number;
    tailAdultFrac: number;
    moulting: boolean;
    plumageCare: number;
    /** Geometric scale of the model, 0.99..1 from 12 months on. */
    scale: number;
  };
  /** 0..1 cleanliness of the habitat. */
  hygiene: number;
  /** Full state readout for the panel, each with unit and meaning. */
  vitals: VitalRow[];
  /** Senses actually active right now. Core must ignore percepts of inactive senses. */
  senses: { camera: boolean; microphone: boolean };
  /**
   * What reaches the senses and how their first cells answer, for the panel to watch. Not set
   * by `Simulation.snapshot()`; the shell adds `Simulation.perception()` to what it sends.
   */
  perception?: Perception;
}

/**
 * What the senses hand over and how the first cells of each sense answer, a reading of the
 * neural brain (neuro/circuit.ts `perception`). Firing in Hz, averaged over about half a second.
 */
export interface Perception {
  /** Centre frequency of every band of the ear, Hz. */
  bandHz: number[];
  /** Level that reached the ear in each band, dB (-200: nothing). */
  bandsDb: number[];
  /** Auditory nerve and field L, per band. */
  an: number[];
  l: number[];
  /** Squares of the camera's view, row by row from the top left as the bird sees it. */
  eyeCols: number;
  eyeRows: number;
  /** Light of every square that reached the eye (0..1); null before any. */
  light: number[] | null;
  /** Retina cells that fire as a square gets brighter, darker; tectum per square. */
  brighter: number[];
  darker: number[];
  tectum: number[];
  /** The bird's own surroundings on the screen, per direction round the head (slice 0 to the right, turning downwards). */
  nearLight: number[];
  nearBrighter: number[];
  nearDarker: number[];
  nearTectum: number[];
  /** The fovea, the finer middle of the view: light per fine square (null before any), its retina's two kinds of cell. */
  foveaCols: number;
  foveaRows: number;
  foveaLight: number[] | null;
  foveaBrighter: number[];
  foveaDarker: number[];
  /** Colour squares over the fovea: linear red, green, blue (null before any); colour cells, four per square (redder, greener, bluer, yellower). */
  colourCols: number;
  colourRows: number;
  colourRgb: number[] | null;
  colourCells: number[];
  /** Edge cells: places over the fovea, eight per place (orientation k*45 degrees for k = 0..3, then the same with the other polarity). */
  edgeCols: number;
  edgeRows: number;
  edges: number[];
  /** Motion cells per square of the coarse view: right, left, down, up. */
  motion: number[];
  /** Shape memory cells. */
  memory: number[];
  /** How far the shape synapses have moved from their wiring (0: nothing learned; mean absolute change against the mean wired weight), and the mean weight of the shape memory's synapses onto the arousal nucleus against their wiring (< 1: familiar shapes stopped arousing). */
  shapeChange: number;
  shapeArousalGain: number;
  /**
   * The recognition memory (16 December 2026): how strongly what is seen now drives it through its
   * learned synapses against their wiring (1: as innate; above 1: seen often before, familiar), and
   * how far those synapses have moved from their wiring (as `shapeChange`). A reading only.
   */
  recognitionGain?: number;
  recognitionChange?: number;
  /**
   * How far the recognition memory's silent contacts onto the social drive and onto arousal have
   * grown (slice 4): their summed weight against all of them at their top, 0 (all silent, as at
   * birth) to 1. A reading only.
   */
  recognitionContacts?: { social: number; arousal: number };
  /**
   * The change transmitter (slice 5a): the recognition memory's learning gate, 0..1, raised by the
   * tectum's spikes when the coarse view changes and decaying in about a second. A reading only.
   */
  recognitionGate?: number;
}

/* ------------------------------------------------------------------ */
/* Events (core -> shell) and commands (shell -> core)                 */
/* ------------------------------------------------------------------ */

export type VocalKind = 'contactCall' | 'whistle' | 'squawk' | 'chatter' | 'beakGrind' | 'alarm';

export type SimEvent =
  | { type: 'dropping'; dropping: Dropping }
  | { type: 'egg'; egg: Egg }
  // `voice`: how the call sounds when the vocal learning circuit shaped it (neuro/voice.ts): the
  // frequency of every band that sounds and its share of the call's energy.
  | { type: 'vocal'; kind: VocalKind; durationS: number; seed: number; loudness: number; voice?: { hz: number[]; amp: number[] } }
  | { type: 'bite'; foodId: string; grams: number }
  | { type: 'sip'; ml: number }
  /** Food or water left a bowl another program draws, through this bird's beak (`bowl` its id). */
  | { type: 'took'; bowl: string; kind: 'food' | 'water'; amount: number }
  | { type: 'behaviour'; id: string; labelTr: string }
  | { type: 'landed'; surfaceId: string }
  | { type: 'rehomed'; reason: string }
  | { type: 'note'; textTr: string };

export type Command =
  | { type: 'setName'; name: string }
  | { type: 'addFood'; foodId: string; grams: number }
  | { type: 'emptyFoodCup' }
  | { type: 'refillWater'; ml?: number }
  | { type: 'cleanDropping'; id: number }
  | { type: 'cleanAll' }
  | { type: 'setSpeed'; speed: number }
  | { type: 'setPaused'; paused: boolean }
  /** Pointer position in room DIP with speed in DIP/s (attention, startle). */
  | { type: 'pointer'; room: string; x: number; y: number; speedDipS: number }
  | { type: 'setSenses'; camera?: boolean; microphone?: boolean }
  /**
   * The bird is living in real time, in front of someone (the shell sends it once the closed time
   * has been caught up). While it is on, the neural brain is never switched off: with the ear and
   * the camera closed it hears silence and sees darkness, and all its own sounds come from it.
   */
  | { type: 'live'; on: boolean }
  /**
   * A stretch of sound from the microphone as numbers only: mean and loudest level (dBFS),
   * periodicity 0..1 and brightness (Hz). The sound itself never leaves the page that heard it.
   */
  | { type: 'hear'; frames: SoundFrame[] }
  /**
   * What the camera shows, as the light level of a few coarse squares (see neuro/retina.ts).
   * The picture itself never leaves the page that owns the camera.
   */
  | { type: 'see'; frames: SightFrame[] }
  /** What is around the bird right now besides its own things (room DIP of `room`). */
  | { type: 'outside'; room: string; bodies: OutsideBody[]; perches: OutsidePerch[]; bowls?: OutsideBowl[] }
  /**
   * Another bird took this much (g, mL) out of one of this bird's bowls, as that bird's program
   * says (each taking told once). It leaves the bowl now.
   */
  | { type: 'takenByOther'; kind: 'food' | 'water'; amount: number }
  /**
   * The bird's vent and the neighbouring male's were in contact for `seconds`, as both programs
   * measured on their own (main/logic/mating.ts). The body has no sense for it yet.
   */
  | { type: 'ventContact'; seconds: number }
  | { type: 'setBirdSize'; lengthDip: number }
  | { type: 'setOfflinePolicy'; policy: 'maintenance' | 'nearReal' }
  | { type: 'setLights'; onHour: number; offHour: number };

export interface CommandResult {
  ok: boolean;
  /** Turkish message for the UI when the command was refused. */
  messageTr?: string;
}

/* ------------------------------------------------------------------ */
/* Persistence                                                         */
/* ------------------------------------------------------------------ */

export const SCHEMA_VERSION = 29;

export type Sex = 'female' | 'male';

export interface Identity {
  name: string;
  named: boolean;
  seed: number;
  createdRealMs: number;
  species: 'Psittacus erithacus';
  /** The bird's sex. Recorded only: no physiology or behaviour reads it yet. */
  sex: Sex;
}

/** Everything that must survive a restart. Plain JSON. */
export interface SimState {
  identity: Identity;
  simTimeMs: number;
  speed: number;
  paused: boolean;
  tick: number;
  bio: BioState;
  /** Opaque, JSON-serialisable sub-states owned by their modules. */
  behaviour: unknown;
  world: unknown;
  memory: unknown;
  rng: Record<string, number[]>;
  options: {
    offlinePolicy: 'maintenance' | 'nearReal';
    birdLengthDip: number;
    lightsOnHour: number;
    lightsOffHour: number;
    /** Local time zone offset of the host, minutes east of UTC (injected by the shell). */
    tzOffsetMin: number;
    /**
     * Offset between the bird's circadian day and sim time, ms. Non-zero after accelerated runs;
     * re-entrains toward the wall clock at a bounded rate while running at x1.
     */
    circadianOffsetMs: number;
  };
}

export interface SaveEnvelope {
  app: 'papagan';
  schemaVersion: number;
  savedAtRealMs: number;
  /** SHA-256 hex of the canonical JSON of `state`. */
  checksum: string;
  state: SimState;
}

export interface OfflineReport {
  policy: 'maintenance' | 'nearReal';
  elapsedRealS: number;
  /** Sim seconds actually advanced. */
  advancedSimS: number;
  /** Turkish lines describing what was SIMULATED while the app was closed. */
  linesTr: string[];
}
