/**
 * Simulation: ties the life engine, the behaviour system and the world together behind
 * `ISimulation`. One sim clock (`simTimeMs`), fixed sub-stepping:
 *   motion / behaviour tick 50 ms, bio tick 1 s, slow tick 60 s;
 *   coarse mode (advanceSim coarse, speeds >= 30): behaviour step up to 2 s on a fixed grid,
 *   bio step 60 s.
 * The step sequence depends only on the tick counter, so `advanceSim(a); advanceSim(b)` equals
 * `advanceSim(a + b)`: fine mode carries the remainder below one 50 ms tick, coarse mode carries
 * everything past the last 2 s grid line to the next call.
 */
import { headingGoal } from '../world/bodyYaw';
import type { HostEnv, ISimulation, NewSimOptions } from '../api';
import { createBehaviourState } from '../behaviour/state';
import { Brain } from '../behaviour/brain';
import type { BehaviourState, BehaviourStats } from '../behaviour/types';
import { computeSignals, createBioState, isActivityLevel, modelScale, setActivity, stepBio, stepBioSlow } from '../bio/engine';
import type { BioEnv } from '../bio/engine';
import { MS_PER_DAY, ageDaysAt, darknessAt, hourOfDay } from '../bio/util';
import { irisToneAt, rollIntakeHistory } from '../bio/slow';
import { createMemoryState, isMemoryState, recordCare } from '../memory/memory';
import type { MemoryState } from '../memory/memory';
import { P } from '../params';
import { canonicalJson } from '../persist/canonicalJson';
import { NeuralBrain, POPULATIONS, POPULATION_TR } from '../neuro/circuit';
import { CHANNELS, CHANNEL_TR, DecisionCircuit, SENSE_TR } from '../neuro/decide';
import { GazeCircuit, gazeLabelTr } from '../neuro/gaze';
import { VoiceCircuit } from '../neuro/voice';
import { HypoCircuit } from '../neuro/hypo';
import { FeetCircuit } from '../neuro/feet';
import { MorselCircuit } from '../neuro/morsel';
import { StretchCircuit } from '../neuro/stretch';
import { RouseCircuit } from '../neuro/rouse';
import { FreezeCircuit } from '../neuro/freeze';
import { GaitCircuit } from '../neuro/gait';
import { SpotCircuit } from '../neuro/spot';
import { PLUMAGE_PARTS } from '../bio/plumage';
import { MotorCircuit } from '../neuro/motor';
import type { HypoInput } from '../neuro/hypo';

import { e2Rise, maturity } from '../bio/repro';
import { eggsUnder, stepEggs } from '../bio/egg';
import { companyOf } from '../world/sight';
import { PlaceCircuit } from '../neuro/place';
import { fieldLabelTr } from '../world/sight';
import { BANDS, FRAMES_MAX, bandEdgeHz, validSound } from '../neuro/cochlea';
import { EYE_COLS, EYE_ROWS, SIGHT_FRAMES_MAX, validSight } from '../neuro/retina';

/** Centre frequency of every band of the ear (geometric middle of its edges), for the panel. */
const BAND_HZ: number[] = Array.from({ length: BANDS }, (_v, b) => Math.sqrt(bandEdgeHz(b) * bandEdgeHz(b + 1)));
import { Rng, deriveSeed } from '../rng';
import type { ActivityLevel, Command, CommandResult, OfflineReport, Perception, RoomSpec, SimEvent, SimState, Snapshot } from '../types';
import { buildVitals } from '../vitals';
import { addFood, cleanAll, cleanDropping, emptyFoodCup, refillWater } from '../world/containers';
import { sanitizeRooms } from '../world/layout';
import { travelTarget } from '../world/travel';
import type { WorldState } from '../world/types';
import { followFeet } from '../world/footing';
import { World, createWorldState } from '../world/world';
import { runOffline } from './offline';

const TICK_MS = P('sim.motionTickMs');
const BIO_TICKS = Math.round((P('sim.bioTickS') * 1000) / TICK_MS);
const SLOW_TICKS = Math.round((P('sim.slowTickS') * 1000) / TICK_MS);
const COARSE_TICKS = Math.round((P('sim.coarseStepS') * 1000) / TICK_MS);
const COARSE_BIO_TICKS = Math.round((P('sim.coarseBioS') * 1000) / TICK_MS);
const COARSE_SPEED = P('sim.coarseSpeedMin');
const ARB_S = P('arb.intervalS');
const OUTSIDE_GLIDE_S = P('world.outsideGlideS');
const MAX_ADVANCE_REAL_MS = P('sim.maxAdvanceRealMs');
const ENTRAIN_PER_MS = P('sim.entrainHPerDay') / 24;
const NAME_MAX = P('sim.nameMaxLen');
const START_AGE_DAYS = P('dev.startAgeDays');
const LENGTH_DEFAULT = P('world.defaultLengthDip');
const LENGTH_MIN = P('world.minLengthDip');
const LENGTH_MAX = P('world.maxLengthDip');
const LIGHTS_ON = P('sleep.defaultLightsOnH');
const LIGHTS_OFF = P('sleep.defaultLightsOffH');
const NIGHT_MIN_H = P('lights.minNightH');
const NIGHT_MAX_H = P('lights.maxNightH');

/** Speeds the UI may select through `setSpeed`. */
export const UI_SPEEDS: readonly number[] = [1, 2, 5, 10, 30, 60];
const ACTIVITY_LEVELS: readonly ActivityLevel[] = ['sleep', 'restQuiet', 'maintenance', 'locomotion', 'flight'];
const OK: CommandResult = { ok: true };
const EPS = 1e-9;
/** Float residue of the sub-tick remainder below this is dropped, ms. */
const REM_SNAP_MS = 1e-6;

/** Cumulative counters for tools and tests (not part of the renderer contract). */
export interface SimStats extends BehaviourStats {
  foodTakenG: number;
  foodWasteG: number;
  waterTakenMl: number;
  /** Food currently held in the beak or foot (taken from the cup, not yet swallowed), g. */
  heldG: number;
  rehomes: number;
}

function refuse(messageTr: string): CommandResult {
  return { ok: false, messageTr };
}

function clone<T>(value: T): T {
  return JSON.parse(JSON.stringify(value)) as T;
}

export class Simulation implements ISimulation {
  private readonly s: SimState;
  private readonly bstate: BehaviourState;
  private readonly memory: MemoryState;
  private readonly world: World;
  private readonly brain: Brain;
  /**
   * The bird lives in real time, in front of someone (command `live`, sent by the shell once the
   * closed time is caught up). Not saved: a loaded bird is not live until the shell says so again.
   */
  private live = false;
  /** When what is around the bird was last told (`outside`), sim ms. Not saved, as what is around it is not. */
  private outsideAtMs: number | null = null;
  private readonly rngBio: Rng;
  private readonly rngBehaviour: Rng;
  private readonly rngWorld: Rng;
  /** The bird's brain of neurons and synapses; wired from the bird's seed. */
  private readonly neuro: NeuralBrain;
  /** The part of it that selects what to do; wired from the seed and the bird's traits. */
  private readonly decision: DecisionCircuit;
  private readonly place: PlaceCircuit;
  /** The part of it that selects where the head looks; wired from the seed. */
  private readonly gaze: GazeCircuit;
  /** The part of it that learns how the voice sounds; wired from the seed. */
  private readonly voice: VoiceCircuit;
  /** The hypothalamus of reproduction; wired from the seed. */
  private readonly hypo: HypoCircuit;
  /** The motor circuit that carries out an action; wired from the seed. */
  private readonly motor: MotorCircuit;
  /** Which food it takes from a bowl, learned by tasting. */
  private readonly morsel: MorselCircuit;
  /** When it stretches and yawns. */
  private readonly stretch: StretchCircuit;
  /** When it rouses and wags its tail. */
  private readonly rouse: RouseCircuit;
  private readonly feet: FeetCircuit;
  /** Events produced by commands, delivered with the next advance. */
  private pending: SimEvent[] = [];
  /** Its surroundings were told while it was paused: its brain is told when it goes on. */
  private toldPaused = false;

  private constructor(state: SimState) {
    this.s = state;
    this.bstate = state.behaviour as BehaviourState;
    // A state built before the bird had a neural brain (tests, hand-made states) starts with a fresh one.
    const b = this.bstate;
    if (b.neuro === undefined) b.neuro = null;
    if (b.decision === undefined) b.decision = null;
    if (b.place === undefined) b.place = null;
    if (b.gaze === undefined) b.gaze = null;
    if (b.voice === undefined) b.voice = null;
    if (b.hypo === undefined) b.hypo = null;
    if (b.motor === undefined) b.motor = null;
    if (b.morsel === undefined) b.morsel = null;
    if (b.stretch === undefined) b.stretch = null;
    if (b.rouse === undefined) b.rouse = null;
    // A bird saved before schema 28 has every feather in its place.
    const pl = state.bio.plumage as Partial<typeof state.bio.plumage>;
    if (!Array.isArray(pl.dishevel) || pl.dishevel.length !== PLUMAGE_PARTS) pl.dishevel = new Array<number>(PLUMAGE_PARTS).fill(0);
    if (typeof pl.tailDishevel !== 'number') pl.tailDishevel = 0;
    if (b.feet === undefined) b.feet = null;
    // Momentary activity is not kept: a brain that is loaded starts quiet.
    b.arousal = 0;
    if (typeof b.heardAtMs !== 'number') b.heardAtMs = 0;
    if (typeof b.livedAtMs !== 'number' || !Number.isFinite(b.livedAtMs)) b.livedAtMs = 0;
    if (b.alertSide !== -1) b.alertSide = 1;
    if (typeof b.selfVoiceUntilMs !== 'number') b.selfVoiceUntilMs = 0;
    this.neuro = new NeuralBrain(state.identity.seed, b.neuro);
    this.decision = new DecisionCircuit(state.identity.seed, b.traits, b.decision);
    this.place = new PlaceCircuit(state.identity.seed, b.traits, b.place);
    this.gaze = new GazeCircuit(state.identity.seed, b.gaze);
    this.voice = new VoiceCircuit(state.identity.seed, b.voice);
    this.hypo = new HypoCircuit(state.identity.seed, b.hypo);
    this.motor = new MotorCircuit(state.identity.seed, b.motor);
    this.morsel = new MorselCircuit(state.identity.seed, b.traits, b.morsel);
    this.stretch = new StretchCircuit(state.identity.seed, b.stretch);
    this.rouse = new RouseCircuit(state.identity.seed, b.rouse);
    this.feet = new FeetCircuit(state.identity.seed, b.feet);
    this.memory = state.memory as MemoryState;
    this.rngBio = new Rng(state.rng.bio as number[]);
    this.rngBehaviour = new Rng(state.rng.behaviour as number[]);
    this.rngWorld = new Rng(state.rng.world as number[]);
    this.world = new World(state.world as WorldState, state.options.birdLengthDip);
    this.brain = new Brain(
      {
        bio: state.bio,
        world: this.world,
        st: this.bstate,
        options: state.options,
        rng: this.rngBehaviour,
        rngBio: this.rngBio,
        neuro: this.neuro,
        decision: this.decision,
        place: this.place,
        gaze: this.gaze,
        voice: this.voice,
        motor: this.motor,
        morsel: this.morsel,
        stretch: this.stretch,
        rouse: this.rouse,
        freeze: new FreezeCircuit(state.identity.seed),
        feet: this.feet,
        // Wired from the seed; nothing of it is kept in a save (neuro/gait.ts).
        gait: new GaitCircuit(state.identity.seed),
        // As the gait circuit: wired from the seed, nothing of it in a save (neuro/spot.ts).
        spot: new SpotCircuit(state.identity.seed),
      },
      state.simTimeMs,
    );
  }

  static createNew(opts: NewSimOptions): Simulation {
    if (!Number.isFinite(opts.seed) || !Number.isFinite(opts.nowRealMs)) throw new Error('Simulation: seed and nowRealMs must be finite');
    const now = opts.nowRealMs;
    const rngBio = new Rng(deriveSeed(opts.seed, 'bio'));
    const rngBehaviour = new Rng(deriveSeed(opts.seed, 'behaviour'));
    const rngWorld = new Rng(deriveSeed(opts.seed, 'world'));
    const world = createWorldState(opts.rooms);
    const bio = createBioState({ hatchSimMs: now - START_AGE_DAYS * MS_PER_DAY, rng: rngBio, nowSimMs: now, seed: opts.seed });
    const name = (opts.name ?? '').trim().slice(0, NAME_MAX);
    const state: SimState = {
      identity: { name, named: name.length > 0, seed: opts.seed, createdRealMs: now, species: 'Psittacus erithacus', sex: opts.sex ?? 'female' },
      simTimeMs: now,
      speed: 1,
      paused: false,
      tick: 0,
      bio,
      behaviour: createBehaviourState(rngBehaviour, world.bird.room, now),
      world,
      memory: createMemoryState(),
      rng: { bio: rngBio.getState(), behaviour: rngBehaviour.getState(), world: rngWorld.getState() },
      options: {
        offlinePolicy: 'maintenance',
        birdLengthDip: LENGTH_DEFAULT,
        lightsOnHour: LIGHTS_ON,
        lightsOffHour: LIGHTS_OFF,
        tzOffsetMin: Number.isFinite(opts.tzOffsetMin) ? opts.tzOffsetMin : 0,
        circadianOffsetMs: 0,
      },
    };
    const sim = new Simulation(state);
    sim.world.placeBirdHome();
    sim.brain.begin(sim.pending);
    sim.pending = [];
    return sim;
  }

  /** Continues a saved state on the given host. The state is copied; the argument is not touched. */
  static restore(state: SimState, env: HostEnv): Simulation {
    const copy = clone(state);
    const world = copy.world as WorldState | null;
    const behaviour = copy.behaviour as BehaviourState | null;
    if (!world || !Array.isArray(world.rooms) || !world.bird || !world.clock) throw new Error('Simulation.restore: world state is missing or malformed');
    if (!behaviour || !behaviour.cur || !Array.isArray(behaviour.micro)) throw new Error('Simulation.restore: behaviour state is missing or malformed');
    if (!copy.rng || !copy.rng.bio || !copy.rng.behaviour || !copy.rng.world) throw new Error('Simulation.restore: rng state is missing');
    if (!isMemoryState(copy.memory)) copy.memory = createMemoryState();
    if (!isActivityLevel(copy.bio.activity)) setActivity(copy.bio, 'restQuiet', copy.bio.asleep);
    if (sanitizeRooms(world.rooms).length === 0) world.rooms = sanitizeRooms(env.rooms);
    const sim = new Simulation(copy);
    if (Number.isFinite(env.tzOffsetMin)) copy.options.tzOffsetMin = env.tzOffsetMin;
    sim.pending.push(...sim.setRooms(env.rooms));
    sim.settle(sim.pending);
    return sim;
  }

  /* ------------------------------ stepping ------------------------------ */

  advance(realDtMs: number, wallNowMs?: number): SimEvent[] {
    const out = this.takePending();
    const s = this.s;
    if (s.paused || !(realDtMs > 0)) return out;
    const simMs = Math.min(realDtMs, MAX_ADVANCE_REAL_MS) * s.speed;
    if (s.speed === 1 && wallNowMs !== undefined && Number.isFinite(wallNowMs)) this.entrain(simMs, wallNowMs);
    this.run(simMs, s.speed >= COARSE_SPEED, out);
    return out;
  }

  advanceSim(simSeconds: number, opts?: { coarse?: boolean }): SimEvent[] {
    const out = this.takePending();
    if (!(simSeconds > 0)) return out;
    this.run(simSeconds * 1000, opts?.coarse === true, out);
    return out;
  }

  private takePending(): SimEvent[] {
    const out = this.pending;
    this.pending = [];
    return out;
  }

  private run(simMs: number, coarse: boolean, out: SimEvent[]): void {
    const clock = this.world.state.clock;
    clock.remMs += simMs;
    let ticks = Math.floor(clock.remMs / TICK_MS + EPS);
    if (coarse) {
      // Only whole coarse grid steps: the part past the last grid line is carried to the next
      // call, so how a span is split into calls does not change the step sequence.
      const end = Math.floor((this.s.tick + ticks) / COARSE_TICKS) * COARSE_TICKS;
      ticks = Math.max(0, end - this.s.tick);
    }
    clock.remMs -= ticks * TICK_MS;
    if (clock.remMs < REM_SNAP_MS) clock.remMs = 0;
    while (ticks > 0) {
      const k = coarse ? Math.min(ticks, COARSE_TICKS - (this.s.tick % COARSE_TICKS)) : 1;
      this.step(k, coarse, out);
      ticks -= k;
    }
  }

  private step(k: number, coarse: boolean, out: SimEvent[]): void {
    const s = this.s;
    const dtS = (k * TICK_MS) / 1000;
    const start = s.simTimeMs;
    this.brain.coarse = coarse;
    this.brain.liveShare = this.live ? 1 / s.speed : 0;
    this.world.advanceOutside(dtS);
    this.brain.update(dtS, start, coarse ? Math.max(ARB_S, dtS) : ARB_S, out);
    followFeet(this.world, dtS);
    // What left the bowls another program draws through the beak: that program is told (main).
    for (const t of this.world.drainTook()) out.push({ type: 'took', bowl: t.bowl, kind: t.kind, amount: t.amount });
    s.simTimeMs = start + k * TICK_MS;
    s.tick += k;
    this.brain.simTimeMs = s.simTimeMs;
    const clock = this.world.state.clock;
    clock.bioTicks += k;
    clock.slowTicks += k;
    if (clock.bioTicks >= (coarse ? COARSE_BIO_TICKS : BIO_TICKS)) this.bioStep();
    if (clock.slowTicks >= SLOW_TICKS) {
      const slowS = (clock.slowTicks * TICK_MS) / 1000;
      // What lies under the brood patch now: the touch the hypothalamus feels, the warmth the embryos get.
      const bird = this.world.state.bird;
      const under = eggsUnder(
        {
          room: bird.room,
          x: bird.x,
          surfaceId: bird.surfaceId,
          mode: bird.mode,
          settled: s.bio.asleep || s.bio.activity === 'restQuiet',
          lengthDip: this.world.lengthDip,
        },
        this.world.state.eggs,
      );
      s.bio.repro.broodContact = under.length > 0 ? 1 : 0;
      if (this.hypo.due(slowS)) this.hypoEpisode();
      const repro = stepBioSlow(s.bio, slowS, this.bioEnv());
      stepEggs(this.world.state.eggs, slowS, new Set(under.map((e) => e.id)), s.simTimeMs);
      if (repro.laid) {
        const egg = this.world.addEgg(repro.laid, s.simTimeMs);
        out.push({ type: 'egg', egg: clone(egg) });
      }
      clock.slowTicks = 0;
    }
    this.brain.writePose(dtS);
    // What has left the bird falls, whatever the bird does meanwhile.
    this.world.fallDroppings(dtS, s.simTimeMs);
    this.guard(out);
  }

  /**
   * One episode of the hypothalamus under what the body and the senses give it now; its firing is
   * written into the body, where the pituitary follows it (bio/repro.ts). A male bird's body has no
   * ovary: its hypothalamus is not run here.
   */
  /** When the hypothalamus last ran (sim ms; not saved: after a restart its skin has rested). */
  private hypoRanSimMs = -Infinity;

  private hypoEpisode(): void {
    if (this.s.identity.sex !== 'female') return;
    this.hypoWrite(this.hypo.episode(this.hypoInput()));
    this.hypoRanSimMs = this.s.simTimeMs;
  }

  /**
   * The vent's skin pressed for `seconds` by a contact that goes on: the hypothalamus runs while
   * it is felt, its skin's receptors and their synapses as they were left (recovered for the
   * time since it last ran).
   */
  private hypoFeel(seconds: number): void {
    const s = this.s;
    const since = Number.isFinite(this.hypoRanSimMs) ? s.simTimeMs - this.hypoRanSimMs : Infinity;
    this.hypoWrite(this.hypo.feel(this.hypoInput(), seconds * 1000, since));
    this.hypoRanSimMs = s.simTimeMs + seconds * 1000;
  }

  private hypoWrite(out: { gnrh: number; vip: number; pom: number }): void {
    const r = this.s.bio.repro;
    r.gnrh = out.gnrh;
    r.vip = out.vip;
    r.pom = out.pom;
  }

  private hypoInput(): HypoInput {
    const s = this.s;
    const r = s.bio.repro;
    const bird = this.world.state.bird;
    return {
      maturity: maturity(r, ageDaysAt(s.bio, s.simTimeMs)),
      t3: r.t3,
      e2: e2Rise(r),
      p4: r.p4,
      prl: r.prl,
      stress: s.bio.stress,
      dark: darknessAt(hourOfDay(s.simTimeMs, s.options), s.options),
      mateNear: this.world.outside.bodies.length > 0 ? companyOf(this.world).near : 0,
      cavity: this.world.inHollow(bird.surfaceId, bird.mode) ? 1 : 0,
      brood: r.broodContact,
    };
  }

  private bioEnv(): BioEnv {
    return { simTimeMs: this.s.simTimeMs, options: this.s.options, rng: this.rngBio, hygiene: this.world.hygiene(this.s.simTimeMs) };
  }

  /**
   * Fast physiology for the time since the last bio step, split by the activity level the
   * behaviours actually spent it in (so a 3 s flight inside a 60 s step is charged as flight).
   */
  private bioStep(): void {
    const bio = this.s.bio;
    const tally = this.bstate.tally;
    const env = this.bioEnv();
    const activity = bio.activity;
    const asleep = bio.asleep;
    for (let i = 0; i < ACTIVITY_LEVELS.length; i++) {
      const seconds = tally[i] as number;
      if (seconds <= 0) continue;
      const level = ACTIVITY_LEVELS[i] as ActivityLevel;
      setActivity(bio, level, level === 'sleep');
      // Flight: its seconds weighed by the power of the wings (1 at full speed, exactly so when all were).
      stepBio(bio, seconds, env, level === 'flight' ? this.bstate.flightWork / seconds : 1);
      tally[i] = 0;
    }
    this.bstate.flightWork = 0;
    setActivity(bio, activity, asleep);
    this.world.state.clock.bioTicks = 0;
    this.brain.onBioStep();
  }

  /** Moves the circadian offset toward the wall clock by at most 1.5 h per sim day (x1 only). */
  private entrain(simMs: number, wallNowMs: number): void {
    const options = this.s.options;
    let err = (wallNowMs - this.s.simTimeMs - options.circadianOffsetMs) % MS_PER_DAY;
    if (err > MS_PER_DAY / 2) err -= MS_PER_DAY;
    else if (err <= -MS_PER_DAY / 2) err += MS_PER_DAY;
    const maxStep = ENTRAIN_PER_MS * simMs;
    options.circadianOffsetMs += Math.max(-maxStep, Math.min(maxStep, err));
  }

  /* ------------------------------ guard ------------------------------ */

  /** Invariant: the bird anchor is inside an existing room; otherwise it is re-homed. */
  private guard(out: SimEvent[]): void {
    const bird = this.world.state.bird;
    const room = this.world.geo.room;
    const inside =
      bird.room === room.key &&
      Number.isFinite(bird.x) &&
      Number.isFinite(bird.y) &&
      bird.x >= 0 &&
      bird.x <= room.widthDip &&
      bird.y >= 0 &&
      bird.y <= room.heightDip;
    if (!inside) this.rehome('Kuş oda sınırlarının dışında kaldı; tüneğine geri taşındı.', out);
  }

  private rehome(reason: string, out: SimEvent[]): void {
    this.world.placeBirdHome();
    this.brain.reset(out);
    this.world.state.totals.rehomes += 1;
    out.push({ type: 'rehomed', reason });
  }

  /** After the geometry changed: the bird keeps its surface; a route in progress is abandoned. */
  private reseat(out: SimEvent[]): void {
    const bird = this.world.state.bird;
    const travel = this.bstate.travel;
    // The room itself is another one: the bird is put into it, over its feet.
    delete bird.lag;
    if (travel !== null || bird.surfaceId === null) {
      const target = travel ? travelTarget(travel) : null;
      const surfaceId = bird.surfaceId ?? target?.surfaceId ?? '';
      const u = bird.surfaceId !== null ? bird.u : (target?.u ?? 0.5);
      if (this.world.surface(surfaceId)) this.world.placeBird(surfaceId, u);
      else this.world.placeBirdHome();
      this.brain.reset(out);
    } else if (this.world.surface(bird.surfaceId)) {
      this.world.placeBird(bird.surfaceId, bird.u);
    } else {
      this.world.placeBirdHome();
      this.brain.reset(out);
    }
    this.guard(out);
  }

  /**
   * After a restore: what the save says must agree with the furniture there is. A save written
   * with other furniture (an older layout) leaves the bird and its droppings where nothing is
   * any more: the droppings fall to the ground and the bird is put on its perch.
   */
  private settle(out: SimEvent[]): void {
    const world = this.world;
    world.settleDroppings();
    const bird = world.state.bird;
    const travel = this.bstate.travel;
    let placed: boolean;
    if (travel !== null) {
      placed = travel.legs.every((l) => world.surface(l.sb) !== undefined) && (bird.surfaceId === null || world.surface(bird.surfaceId) !== undefined);
    } else if (bird.surfaceId === null || !world.surface(bird.surfaceId)) {
      placed = false;
    } else {
      const at = world.point(bird.surfaceId, bird.u);
      placed = Math.abs(at.x - bird.x) < 1e-6 && Math.abs(at.y - bird.y) < 1e-6;
    }
    if (placed) return;
    this.rehome('Kuşun eşyaları değişti; kuş tüneğine kondu.', out);
    this.brain.writePose(0);
  }

  setRooms(rooms: RoomSpec[]): SimEvent[] {
    const out: SimEvent[] = [];
    const clean = sanitizeRooms(Array.isArray(rooms) ? rooms : []);
    if (clean.length === 0) {
      out.push({ type: 'note', textTr: 'Geçerli bir ekran bilgisi gelmedi; önceki düzen korundu.' });
      return out;
    }
    // By content, not by the order the keys were written in: a save file has them sorted, and a bird
    // loaded in the middle of a flight or a hop keeps its way when its room is the same.
    if (canonicalJson(clean) === canonicalJson(this.world.state.rooms)) return out;
    const oldKey = this.world.geo.room.key;
    this.world.relayout(clean, this.s.options.birdLengthDip);
    if (this.world.geo.room.key !== oldKey) {
      this.rehome('Kuşun bulunduğu ekran kaldırıldı ya da birincil ekran değişti; kuş tüneğine taşındı.', out);
    } else {
      this.reseat(out);
    }
    this.brain.writePose(0);
    return out;
  }

  /* ------------------------------ commands ------------------------------ */

  command(cmd: Command): CommandResult {
    const s = this.s;
    const now = s.simTimeMs;
    switch (cmd.type) {
      case 'setName': {
        const name = typeof cmd.name === 'string' ? cmd.name.trim() : '';
        if (name.length === 0) return refuse('Ad boş olamaz.');
        if (name.length > NAME_MAX) return refuse(`Ad en fazla ${NAME_MAX} karakter olabilir.`);
        s.identity.name = name;
        s.identity.named = true;
        return OK;
      }
      case 'addFood': {
        const result = addFood(this.world, cmd.foodId, cmd.grams);
        if (result.ok) {
          recordCare(this.memory, 'food', now, cmd.foodId, cmd.grams);
          // The bird sees the cup being filled: it stops treating it as empty.
          this.bstate.foodRecheckMs = 0;
        }
        return result;
      }
      case 'emptyFoodCup':
        recordCare(this.memory, 'emptyCup', now);
        return emptyFoodCup(this.world);
      case 'refillWater': {
        const result = refillWater(this.world, cmd.ml);
        if (result.ok) {
          recordCare(this.memory, 'water', now, '', this.world.state.waterCup.waterMl);
          this.bstate.waterRecheckMs = 0;
        }
        return result;
      }
      case 'cleanDropping': {
        const result = cleanDropping(this.world, cmd.id);
        if (result.ok) recordCare(this.memory, 'clean', now);
        return result;
      }
      case 'cleanAll':
        recordCare(this.memory, 'cleanAll', now);
        return cleanAll(this.world);
      case 'setSpeed':
        if (!UI_SPEEDS.includes(cmd.speed)) return refuse('Bu hız seçilemez. Geçerli hızlar: 1, 2, 5, 10, 30, 60.');
        s.speed = cmd.speed;
        return OK;
      case 'setPaused': {
        const was = s.paused;
        s.paused = cmd.paused === true;
        // What it was told of its surroundings while it was paused reaches it now.
        if (was && !s.paused && this.toldPaused) {
          this.toldPaused = false;
          this.brain.onOutside(this.pending);
        }
        return OK;
      }
      case 'pointer':
        if (!Number.isFinite(cmd.x) || !Number.isFinite(cmd.y) || !Number.isFinite(cmd.speedDipS)) return refuse('İmleç konumu geçersiz.');
        if (!s.paused) this.brain.onPointer(cmd.room, cmd.x, cmd.y, Math.max(0, cmd.speedDipS), this.pending);
        return OK;
      case 'hear': {
        if (!this.bstate.senses.microphone) return refuse('Mikrofon kapalı; kuş şu an duymuyor.');
        if (!Array.isArray(cmd.frames) || cmd.frames.length === 0 || cmd.frames.length > FRAMES_MAX || !cmd.frames.every(validSound)) return refuse('Ses ölçümü geçersiz.');
        if (!s.paused) this.brain.onHear(cmd.frames, this.pending);
        return OK;
      }
      case 'see': {
        if (!this.bstate.senses.camera) return refuse('Kamera kapalı; kuş şu an görmüyor.');
        if (!Array.isArray(cmd.frames) || cmd.frames.length === 0 || cmd.frames.length > SIGHT_FRAMES_MAX || !cmd.frames.every(validSight)) return refuse('Görüntü ölçümü geçersiz.');
        if (!s.paused) this.brain.onSee(cmd.frames, this.pending);
        return OK;
      }
      case 'outside': {
        // Things in another room are out of the bird's world. A paused bird is told later.
        const here = cmd.room === this.world.geo.room.key;
        // A body that was there before moved here since the last look, at most as long as looks are apart.
        const sinceS = this.outsideAtMs === null ? 0 : (s.simTimeMs - this.outsideAtMs) / 1000;
        this.outsideAtMs = s.simTimeMs;
        this.world.moveOutside(here ? cmd.bodies : [], here ? cmd.perches : [], here && Array.isArray(cmd.bowls) ? cmd.bowls : [], Math.min(sinceS, OUTSIDE_GLIDE_S));
        if (!s.paused) this.brain.onOutside(this.pending);
        else this.toldPaused = true;
        return OK;
      }
      case 'takenByOther': {
        if ((cmd.kind !== 'food' && cmd.kind !== 'water') || !Number.isFinite(cmd.amount) || cmd.amount < 0 || cmd.amount > 1000) return refuse('Alınan miktar geçersiz.');
        this.world.takenByOther(cmd.kind, cmd.amount);
        return OK;
      }
      case 'ventContact': {
        if (!Number.isFinite(cmd.seconds) || cmd.seconds < 0 || cmd.seconds > 3600) return refuse('Temas süresi geçersiz.');
        if (s.identity.sex !== 'female') return OK;
        // Felt by the skin of the vent, as long as the contact went on (its receptors adapt, their
        // synapses tire). Nothing passes by contact alone: sperm needs the male's ejaculation and
        // her own cloaca open (AGENTS.md §4).
        if (cmd.seconds > 0) this.hypoFeel(Math.min(cmd.seconds, P('hypo.skin.feelMaxS')));
        return OK;
      }
      case 'live':
        if (typeof cmd.on !== 'boolean') return refuse('Canlılık bilgisi geçersiz.');
        this.live = cmd.on;
        return OK;
      case 'setSenses':
        if (typeof cmd.camera === 'boolean') this.bstate.senses.camera = cmd.camera;
        if (typeof cmd.microphone === 'boolean') this.bstate.senses.microphone = cmd.microphone;
        return OK;
      case 'setBirdSize': {
        if (!Number.isFinite(cmd.lengthDip)) return refuse('Kuş boyu bir sayı olmalı.');
        if (cmd.lengthDip < LENGTH_MIN || cmd.lengthDip > LENGTH_MAX) {
          return refuse(`Kuş boyu ${LENGTH_MIN}–${LENGTH_MAX} DIP arasında olmalı.`);
        }
        s.options.birdLengthDip = cmd.lengthDip;
        this.world.relayout(null, cmd.lengthDip);
        this.reseat(this.pending);
        this.brain.writePose(0);
        return OK;
      }
      case 'setOfflinePolicy':
        if (cmd.policy !== 'maintenance' && cmd.policy !== 'nearReal') return refuse('Bilinmeyen kapalı kalma kuralı.');
        s.options.offlinePolicy = cmd.policy;
        return OK;
      case 'setLights': {
        const { onHour, offHour } = cmd;
        const valid = (h: number) => Number.isFinite(h) && h >= 0 && h < 24;
        if (!valid(onHour) || !valid(offHour)) return refuse('Saatler 0 ile 24 arasında olmalı.');
        const night = (((onHour - offHour) % 24) + 24) % 24;
        if (night < NIGHT_MIN_H || night > NIGHT_MAX_H) {
          return refuse(`Karanlık süre ${NIGHT_MIN_H}–${NIGHT_MAX_H} saat arasında olmalı (şu an ${Math.round(night * 10) / 10} saat).`);
        }
        s.options.lightsOnHour = onHour;
        s.options.lightsOffHour = offHour;
        return OK;
      }
      default:
        return refuse('Bilinmeyen komut.');
    }
  }

  /* ------------------------------ readout ------------------------------ */

  private brainReadout(): NonNullable<Parameters<typeof buildVitals>[2]['brain']> {
    const r = this.neuro.readout();
    const d = this.decision.readout();
    const pl = this.place.readout();
    const gz = this.gaze.readout();
    // A brain at rest fires nothing that was measured: its rates are those of the rest, not of the last time it lived.
    const resting = this.brain.neuralResting();
    return {
      earOpen: this.bstate.senses.microphone,
      eyeOpen: this.bstate.senses.camera,
      seeing: r.seeing,
      cells: r.cells,
      synapses: r.synapses,
      livedS: r.livedS,
      arousal: this.bstate.arousal,
      significance: r.significance,
      arousalGain: r.arousalGain,
      sightGain: r.sightGain,
      reflexGain: r.reflexGain,
      nearReflexGain: r.nearReflexGain,
      regions: POPULATIONS.map((k) => ({ key: k, labelTr: POPULATION_TR[k], rateHz: resting ? 0 : (r.rates[k] ?? 0) })),
      place: {
        cells: pl.cells,
        synapses: pl.synapses,
        leaderTr: fieldLabelTr(this.world, pl.leader),
        firing: pl.firing,
        birdSeenTr: fieldLabelTr(this.world, pl.birdSeen).replace(/^[^,]*, /, ''),
        gainSee: pl.gainSee,
        gainBird: pl.gainBird,
        lastReward: pl.lastReward,
        outcomes: pl.outcomes,
        choices: pl.episodes - pl.outcomes,
        escapeTr: fieldLabelTr(this.world, pl.escape),
        escapes: pl.escapes,
      },
      gaze: {
        cells: gz.cells,
        synapses: gz.synapses,
        lastTr: gazeLabelTr(gz.last, gz.side, gz.aim),
        looks: gz.looks,
      },
      decision: {
        cells: d.cells,
        synapses: d.synapses,
        leaderTr: d.leader ? CHANNEL_TR[d.leader] : '',
        channels: CHANNELS.map((k, i) => ({ key: k, labelTr: CHANNEL_TR[k], firing: d.channels[i] ?? 0, tired: d.tired[i] ?? 0 })),
        senses: d.senses.map((s) => ({ key: s.key, labelTr: SENSE_TR[s.key] ?? s.key, firing: s.firing })),
        gain: d.gain,
        gainEat: d.gainEat,
        gainDrink: d.gainDrink,
        lastReward: d.lastReward,
        outcomes: d.outcomes,
      },
    };
  }

  /**
   * The posture group of the last look of the gaze circuit and its screen side, and the place
   * field the last escape race chose, as indices (-1, side 0: none yet). A reading for the log's
   * short form; the panel's rows gaze.last and place.escape say the same in words.
   */
  lastLookAndEscape(): { posture: number; side: number; escapeField: number } {
    const gz = this.gaze.readout();
    return { posture: gz.last, side: gz.side, escapeField: this.place.readout().escape };
  }

  snapshot(): Snapshot {
    const s = this.s;
    const bio = s.bio;
    const ws = this.world.state;
    const signals = computeSignals(bio, s.simTimeMs, s.options);
    const behaviour = this.brain.info();
    const reach = this.brain.reach();
    const preen = this.brain.preening();
    const beat = this.brain.beat();
    const hop = this.brain.hop();
    const hygiene = this.world.hygiene(s.simTimeMs);
    return {
      tick: s.tick,
      simTimeMs: s.simTimeMs,
      speed: s.speed,
      paused: s.paused,
      name: s.identity.name,
      named: s.identity.named,
      rooms: ws.rooms.map((r) => ({ ...r })),
      surfaces: this.world.geo.surfaces.map((f) => ({ ...f })),
      props: this.world.props(),
      droppings: ws.droppings.map((d) => ({ ...d, tint: [d.tint[0], d.tint[1], d.tint[2]], ...(d.fall ? { fall: { ...d.fall } } : {}) })),
      eggs: ws.eggs.map((e) => ({ id: e.id, room: e.room, x: e.x, y: e.y, surfaceId: e.surfaceId, shellFrac: e.shellFrac, broken: e.broken })),
      bird: {
        room: ws.bird.room,
        x: ws.bird.x,
        y: ws.bird.y,
        facing: ws.bird.facing,
        ...(ws.bird.heading !== undefined ? { heading: ws.bird.heading, headingV: ws.bird.headingV ?? 0, headingTo: headingGoal(ws.bird.mode, ws.bird.turnTo ?? ws.bird.facing, ws.bird.toBowl ?? false) } : {}),
        mode: ws.bird.mode,
        surfaceId: ws.bird.surfaceId,
        lengthDip: s.options.birdLengthDip,
        pose: { ...ws.pose, footL: { ...ws.pose.footL }, footR: { ...ws.pose.footR } },
        ...(reach ? { reach } : {}),
        ...(ws.bird.reachPose ? { reachPose: { k: ws.bird.reachPose.k, kV: ws.bird.reachPose.kV, d: ws.bird.reachPose.d.slice(), ...(ws.bird.reachCarry ? { own: ws.bird.reachCarry.x.slice() } : {}) } } : {}),
        ...(ws.bird.reachCarry ? { carry: { x: ws.bird.reachCarry.x.slice(), v: ws.bird.reachCarry.v.slice() } } : {}),
        ...(ws.bird.lag ? { lag: { x: ws.bird.lag.x, y: ws.bird.lag.y } } : {}),
        ...(preen ? { preen } : {}),
        ...(beat ? { beat } : {}),
        ...(hop ? { hop } : {}),
      },
      behaviour,
      heldFoodId: this.bstate.heldFoodId === '' ? null : this.bstate.heldFoodId,
      signals,
      appearance: {
        irisTone: bio.irisTone,
        tailAdultFrac: bio.plumage.tail.adultFrac,
        moulting: bio.plumage.moulting,
        plumageCare: bio.plumage.care,
        scale: modelScale(signals.ageDays),
      },
      hygiene,
      vitals: buildVitals(s, signals, {
        behaviourLabelTr: behaviour.labelTr,
        hygiene,
        foodG: this.world.foodTotalG(),
        waterMl: ws.waterCup.waterMl,
        droppings: ws.droppings.length,
        brain: this.brainReadout(),
      }),
      senses: { ...this.bstate.senses },
    };
  }

  /** Mean firing of the cells of region `key` over about the last half second, Hz (for the log). */
  regionRate(key: string): number {
    return this.neuro.regionRate(key);
  }

  /**
   * What reaches the senses this moment and how their first cells answer, for the panel to
   * watch. A momentary reading like the brain's firing rates: not saved, empty again after a
   * restore until the brain has lived through sound or a view. Not part of `snapshot()`, which
   * a restored bird reproduces; the shell adds it to what it sends the windows.
   */
  perception(): Perception {
    return { ...this.neuro.perception(), bandHz: BAND_HZ, eyeCols: EYE_COLS, eyeRows: EYE_ROWS };
  }

  getState(): SimState {
    const s = this.s;
    s.rng = { bio: this.rngBio.getState(), behaviour: this.rngBehaviour.getState(), world: this.rngWorld.getState() };
    this.bstate.neuro = this.neuro.exportState();
    this.bstate.decision = this.decision.exportState();
    this.bstate.place = this.place.exportState();
    this.bstate.gaze = this.gaze.exportState();
    this.bstate.voice = this.voice.exportState();
    this.bstate.hypo = this.hypo.exportState();
    this.bstate.motor = this.motor.exportState();
    this.bstate.morsel = this.morsel.exportState();
    this.bstate.stretch = this.stretch.exportState();
    this.bstate.rouse = this.rouse.exportState();
    this.bstate.feet = this.feet.exportState();
    return clone(s);
  }

  applyOffline(elapsedRealMs: number): OfflineReport {
    // Closed time is caught up with nobody in front of the bird: its brain is not lived through
    // meanwhile (it rests, and the generators of its own acts are brought up to date on waking).
    const live = this.live;
    this.live = false;
    try {
      return this.offline(elapsedRealMs);
    } finally {
      this.live = live;
    }
  }

  private offline(elapsedRealMs: number): OfflineReport {
    return runOffline(
      {
        state: this.s,
        world: this.world,
        advanceCoarse: (simSeconds) => {
          this.run(simSeconds * 1000, true, []);
        },
        jumpClock: (simMs) => {
          const from = this.s.simTimeMs;
          this.s.simTimeMs += simMs;
          this.brain.simTimeMs = this.s.simTimeMs;
          // Age-driven bookkeeping that does not simulate the closed time: the intake window
          // moves past the days crossed, and the iris shows the tone of the new age at once.
          rollIntakeHistory(this.s.bio, from, this.s.simTimeMs, this.s.options);
          this.s.bio.irisTone = Math.max(this.s.bio.irisTone, irisToneAt(ageDaysAt(this.s.bio, this.s.simTimeMs)));
        },
        command: (cmd) => this.command(cmd),
      },
      elapsedRealMs,
    );
  }

  /* ------------------------------ tools and tests ------------------------------ */

  /** true: a lock-invariant violation throws; false (default): it is only counted. */
  setStrict(on: boolean): void {
    this.brain.strict = on;
  }

  getStats(): SimStats {
    const totals = this.world.state.totals;
    return {
      ...clone(this.bstate.stats),
      foodTakenG: totals.foodTakenG,
      foodWasteG: totals.foodWasteG,
      waterTakenMl: totals.waterTakenMl,
      heldG: this.bstate.heldG,
      rehomes: totals.rehomes,
    };
  }
}
