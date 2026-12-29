/**
 * Versioned save migrations. Each step is a pure function that turns the `state` of schema n
 * into the `state` of schema n+1; `migrate` chains them up to `SCHEMA_VERSION` and recomputes
 * the checksum. Files from a NEWER schema are refused (the caller must leave them untouched).
 *
 * v1 is the first shipped schema. The v0 -> v1 step migrates a synthetic pre-release layout
 * (described below); it exists so the chain mechanism is exercised by tests from day one.
 * `migrate` does not verify the incoming checksum and does not validate the result: use
 * `parseEnvelope`, which does both.
 */
import type { SaveEnvelope, SimState } from '../types';
import { SCHEMA_VERSION } from '../types';
import { createReproState } from '../bio/repro';
import { LF_COLOUR_FIRST, NeuralBrain } from '../neuro/circuit';
import { headingGoal } from '../world/bodyYaw';
import { P } from '../params';
import { defaultLayout } from '../world/layout';
import { canonicalJson } from './canonicalJson';
import { PersistFormatError } from './errors';
import { sha256Hex } from './sha256';
import { decodeDoubles, encodeDoubles, packState } from './weights64';

export const APP_ID = 'papagan';

export interface Migration {
  from: number;
  /** Short English description of the change (for developers). */
  note: string;
  up: (state: Record<string, unknown>) => Record<string, unknown>;
}

/**
 * Synthetic v0 layout: RNG streams were stored as `rngStreams`, `identity.species` was absent
 * and `options` had no `tzOffsetMin` / `circadianOffsetMs`.
 */
function v0ToV1(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if ('rngStreams' in out && !('rng' in out)) {
    out.rng = out.rngStreams;
  }
  delete out.rngStreams;
  const identity = isRecord(out.identity) ? { ...out.identity } : {};
  if (identity.species === undefined) identity.species = 'Psittacus erithacus';
  out.identity = identity;
  const options = isRecord(out.options) ? { ...out.options } : {};
  if (options.tzOffsetMin === undefined) options.tzOffsetMin = 0;
  if (options.circadianOffsetMs === undefined) options.circadianOffsetMs = 0;
  out.options = options;
  return out;
}

/**
 * v2: the bird has a neural brain. A bird saved before that starts with the brain its seed
 * wires, with nothing learned yet.
 */
function v1ToV2(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.neuro === undefined) b.neuro = null;
    if (typeof b.arousal !== 'number') b.arousal = 0;
    if (typeof b.heardAtMs !== 'number') b.heardAtMs = 0;
    if (b.alertSide !== -1) b.alertSide = 1;
    if (typeof b.selfVoiceUntilMs !== 'number') b.selfVoiceUntilMs = 0;
    out.behaviour = b;
  }
  return out;
}

/**
 * v3: what to do is decided by a circuit of the neural brain. A bird saved before that starts
 * with the circuit its seed and traits wire, with nothing learned yet.
 *
 * The room is also furnished anew: one hanging perch instead of the play stand and the wall
 * perches. The layout is replaced here; the bird and its droppings are put where the new
 * furniture is when the state is restored (`Simulation.restore`).
 */
function v2ToV3(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.decision === undefined) b.decision = null;
    out.behaviour = b;
  }
  if (isRecord(out.world)) out.world = { ...out.world, layout: defaultLayout() };
  return out;
}

/**
 * v4: the bird has a sex on record; a bird saved before that is a female. The perch also moved
 * from the top of the room to just above its bottom edge: the layout is replaced as in v3.
 */
function v3ToV4(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  const identity = isRecord(out.identity) ? { ...out.identity } : {};
  if (identity.sex !== 'female' && identity.sex !== 'male') identity.sex = 'female';
  out.identity = identity;
  if (isRecord(out.world)) out.world = { ...out.world, layout: defaultLayout() };
  return out;
}

/**
 * v5: where to go is decided by the place circuit of the neural brain. A bird saved before that
 * starts with the circuit its seed and traits wire, with nothing learned yet. The traces of
 * recently visited sites that the old hand-written draw used are dropped.
 */
function v4ToV5(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.place === undefined) b.place = null;
    if (isRecord(b.traces)) b.traces = Object.fromEntries(Object.entries(b.traces).filter(([k]) => !k.startsWith('site:')));
    out.behaviour = b;
  }
  return out;
}

/**
 * v5 -> v6: the neural brain can see (retina, tectum, visual association area, gaze cells; see
 * neuro/circuit.ts). Nothing in the state changes shape. What a brain saved before had learned
 * is kept as it is: the synapses of hearing are the ones it was wired with (the cells of seeing
 * are added after them), and the new learning synapses (`VE>LC`) are not in such a save, so the
 * brain starts them at the weights it is wired with (see `Net.importWeights`).
 */
function v5ToV6(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v7: where the head looks is decided by the gaze circuit of the neural brain (neuro/gaze.ts),
 * which keeps its slow state and the traces of what the eyes have just seen in
 * `behaviour.gaze`. A bird saved before that starts with the circuit its seed wires and nothing
 * seen yet (null here; the Simulation builds it). It loses nothing learned: nothing in that
 * circuit learns. A save that already holds a gaze state (written by a build that had the circuit
 * before the schema said so) keeps it; the circuit itself refuses a state of the wrong shape.
 *
 * The escape race of the place circuit needs nothing new: where a startled bird flees to is the
 * saved `place.goal`, and the counts `place.last.escapes` / `place.last.escape` that older saves
 * lack read as 0 and -1 (neuro/place.ts).
 */
function v6ToV7(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.gaze === undefined) b.gaze = null;
    out.behaviour = b;
  }
  return out;
}

/**
 * v7 -> v8: the learning synapses of the neural brain consolidate and have silent contacts
 * (neuro/net.ts). Its saved weights may gain `<key>+` (the silent contacts) and `<key>@c` (the
 * values the weights now drift back to); nothing changes shape. A brain saved before has
 * neither: its silent contacts start silent and its consolidated values start at the wired
 * weights, so what it had learned fades as before until it consolidates.
 */
function v7ToV8(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v8 -> v9: the bird learns how its whistle sounds (neuro/voice.ts): a memory of heard sounds
 * and a voice shaped by how well its own calls match that memory. Saved in `behaviour.voice`.
 * A bird saved before starts with the circuit its seed wires: an empty memory and the innate
 * whistle. A save that already holds a voice state is kept.
 */
function v8ToV9(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.voice === undefined) b.voice = null;
    out.behaviour = b;
  }
  return out;
}

/**
 * v10: the female reproductive body. A bird saved before gets a resting reproductive tract
 * (no follicles in yolk, nothing in the oviduct, calcium buffer half full, no medullary bone),
 * the age of puberty its own seed draws, no calcium yet in the gut, zero egg and skeleton entries
 * in the ledger, a neutral reproductive health part, no eggs in the world and an unwired
 * hypothalamus (`behaviour.hypo`, null until the circuit wires itself from the seed).
 */
function v9ToV10(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  const seed = isRecord(out.identity) && typeof out.identity.seed === 'number' ? out.identity.seed : 0;
  if (isRecord(out.bio)) {
    const bio: Record<string, unknown> = { ...out.bio };
    if (!isRecord(bio.repro)) bio.repro = createReproState(seed);
    for (const g of ['crop', 'gastric', 'intestine']) {
      if (isRecord(bio[g])) {
        const gut: Record<string, unknown> = { ...bio[g] };
        if (typeof gut.ca !== 'number') gut.ca = 0;
        bio[g] = gut;
      }
    }
    if (isRecord(bio.ledger)) {
      const ledger: Record<string, unknown> = { ...bio.ledger };
      for (const k of ['eggDryOutG', 'eggWaterOutMl', 'eggEnergyOutKJ', 'skeletonCaDrawnG', 'skeletonCaRestoredG']) {
        if (typeof ledger[k] !== 'number') ledger[k] = 0;
      }
      bio.ledger = ledger;
    }
    if (isRecord(bio.healthParts)) {
      const hp: Record<string, unknown> = { ...bio.healthParts };
      if (typeof hp.reproduction !== 'number') hp.reproduction = 1;
      bio.healthParts = hp;
    }
    out.bio = bio;
  }
  if (isRecord(out.world)) {
    const w: Record<string, unknown> = { ...out.world };
    if (!Array.isArray(w.eggs)) w.eggs = [];
    if (typeof w.nextEggId !== 'number') w.nextEggId = 1;
    out.world = w;
  }
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.hypo === undefined) b.hypo = null;
    out.behaviour = b;
  }
  return out;
}

/** Migration table, ordered by `from`. Entry i migrates schema i to i+1. */
export const MIGRATIONS: readonly Migration[] = [
  { from: 0, note: 'rngStreams -> rng; add identity.species, options.tzOffsetMin, options.circadianOffsetMs', up: v0ToV1 },
  { from: 1, note: 'add behaviour.neuro (what the neural brain has learned) and its links to the body', up: v1ToV2 },
  { from: 2, note: 'add behaviour.decision (the decision circuit: learned weights and slow state); furnish the room with the single perch', up: v2ToV3 },
  { from: 3, note: 'add identity.sex (female for a bird saved before); move the single perch to the bottom edge', up: v3ToV4 },
  { from: 4, note: 'add behaviour.place (the place circuit: where to go); drop the site traces of the old draw', up: v4ToV5 },
  { from: 5, note: 'the neural brain can see: its saved weights may gain VE>LC; nothing changes shape', up: v5ToV6 },
  { from: 6, note: 'add behaviour.gaze (the gaze circuit: slow state and the traces of what the eyes saw); a present one is kept', up: v6ToV7 },
  { from: 7, note: 'the learning synapses consolidate and have silent contacts: saved weights may gain <key>+ and <key>@c; nothing changes shape', up: v7ToV8 },
  { from: 8, note: 'add behaviour.voice (the vocal learning circuit: memory of heard sounds, learned whistle); a present one is kept', up: v8ToV9 },
  { from: 9, note: 'add bio.repro (the female reproductive body), gut calcium, egg and skeleton ledger entries, health part reproduction, world.eggs, behaviour.hypo', up: v9ToV10 },
  { from: 10, note: 'the neural brain gains generators that fire by themselves: behaviour.neuro may gain hs, pg, vw, vc (their cells); add behaviour.livedAtMs', up: v10ToV11 },
  { from: 11, note: 'the file holds behaviour.neuro.weights as base64 doubles (weights64.ts); the state in memory does not change', up: v11ToV12 },
  { from: 12, note: 'what is new is seen: behaviour gains nearThings (null: nothing seen yet), behaviour.place gains known and amg (null: the first look takes what it sees as known, nothing feared)', up: v12ToV13 },
  { from: 13, note: 'the large-field cells the fovea\'s light cells fed now take the figure\'s colour: their LF>RM synapses (and LF>RM@c) go back to the wired weights; every other weight is kept', up: v13ToV14 },
  { from: 14, note: 'what is seen of things reaches the novelty cells between two choices too: behaviour.place gains seenMs (null: when the last episode was), fast (null: rested; the fast part of the novelty synapses\' tiredness) and fastMs (null: seenMs)', up: v14ToV15 },
  { from: 15, note: 'the breast muscle gains an anaerobic store that pays the wings beyond full-speed power (bio.flightStore, full = 1) and the flight seconds are weighed by that power (behaviour.flightWork, 0)', up: v15ToV16 },
  { from: 16, note: 'the body turns in its own time: world.bird gains heading (the turn of the body; from facing, at rest), headingV (0), turnTo (facing), toBowl (false), turnStep (null)', up: v16ToV17 },
  { from: 17, note: 'add behaviour.morsel (the circuit that chooses the morsel, neuro/morsel.ts): null until it wires itself from the seed', up: v17ToV18 },
  { from: 18, note: 'add behaviour.stretch (the circuit that sets off stretches and yawns, neuro/stretch.ts): null until it wires itself from the seed', up: v18ToV19 },
  { from: 19, note: 'behaviour.place gains here (null: silent): how strongly the place cells of the field the bird is in answered in its last episode that was not a race', up: v19ToV20 },
  { from: 20, note: 'add behaviour.feet (the circuit of the standing feet, neuro/feet.ts: null until it wires itself) and behaviour.gaze.holding (no look held)', up: v20ToV21 },
  { from: 21, note: 'a flight has a velocity: a travel may gain v0Mps, wx, wy (a flight begun in the air) and svx, svy (sinking); absent, they read as before (from rest; straight down at the sinking speed), and riseY (the straight rise a flight sets off with; absent, it sets off along its way), so nothing is added', up: v21ToV22 },
  { from: 22, note: "a bird no longer waits before take-off to let a dropping go: a travel saved in the phase 'prevoid' goes on with 'preflight' from its start", up: v22ToV23 },
  { from: 23, note: 'a dropping falls: one in the air carries its velocity (world.droppings[].fall); one saved before lies where it lies, so nothing is added', up: v23ToV24 },
  { from: 24, note: 'three slow traces are saved: behaviour.motor.residue (what is left on the beak), behaviour.place.familiar (what the sight cells have got used to), behaviour.voice.trail (the slow copy of the memory of sounds); absent, each starts as it did at every load before, so nothing is added', up: v24ToV25 },
  { from: 25, note: 'world.places holds where the places to stand another program draws were; absent, a bird saved on one of them is put on its own perch as at every load before, so nothing is added', up: v25ToV26 },
  { from: 26, note: 'world.bird.lag: how far the body is from where it stands over its feet while it comes after wood that moved; absent, it is over them, so nothing is added', up: v26ToV27 },
  { from: 27, note: 'a rouse and a tail wag are set off by cells that feel how far the feathers are out of place: bio.plumage may gain dishevel (eight parts) and tailDishevel, behaviour may gain rouse (the circuit, neuro/rouse.ts); absent, every feather is in its place and the circuit wires itself from the seed, so nothing is added.', up: v27ToV28 },
  { from: 28, note: 'the fear and the arousal left in the neural brain outlast a save (behaviour.neuro.levels); absent, none is left, so nothing is added', up: (s) => s },
];

/**
 * v10 -> v11: the neural brain gains a head-shake generator (neuro/circuit.ts, HS) whose cells fire
 * by themselves; their momentary state is saved in `behaviour.neuro.hs`. A bird saved before has
 * none: its generator starts rested. Nothing learned is lost (the generator does not learn).
 */
function v10ToV11(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  // When the brain last lived through the view with the ear closed was not saved before: as never.
  if (isRecord(out.behaviour) && typeof out.behaviour.livedAtMs !== 'number') out.behaviour = { ...out.behaviour, livedAtMs: 0 };
  return out;
}

/**
 * v11 -> v12 (16 December 2026): the save file holds the neural brain's learned weights
 * (`behaviour.neuro.weights`) as base64 of their doubles, not as JSON numbers (`weights64.ts`;
 * about 45 % smaller, nothing rounded). `parseEnvelope` turns them back into arrays before the
 * migration steps run, so in memory a schema-11 state already is a schema-12 state.
 */
function v11ToV12(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v12 -> v13 (16 December 2026): the place circuit gains cells that answer what is new among the
 * things it sees (neuro/place.ts, YNS and AMG), and saves how known a thing seen in each field is
 * (`behaviour.place.known`) and how strongly each field's AMG group last fired
 * (`behaviour.place.amg`); the eye round the head saves what it last saw of the things another
 * program draws (`behaviour.nearThings`). A bird saved before has lived with what it sees: `null`
 * makes its first look take what it sees then as known and its AMG cells silent. Every learned
 * weight is kept as it is.
 */
function v12ToV13(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour)) {
    const b: Record<string, unknown> = { ...out.behaviour };
    if (b.nearThings === undefined) b.nearThings = null;
    if (isRecord(b.place)) {
      const p: Record<string, unknown> = { ...b.place };
      if (p.known === undefined) p.known = null;
      if (p.amg === undefined) p.amg = null;
      b.place = p;
    }
    out.behaviour = b;
  }
  return out;
}

/**
 * v13 -> v14 (17 December 2026): the large-field cells of the recognition memory from
 * `LF_COLOUR_FIRST` on take the colour of the figure in the fovea (neuro/circuit.ts, `figureColour`),
 * no longer the fovea's light cells. What a saved brain learned through them is about the old input;
 * read through the new one it made every face look familiar (Juli, 17 December: x1.11-1.21 for three
 * people she never saw). A brain whose connections were moved does not read its memories with another
 * input: those synapses (`LF>RM` from those cells, and their consolidated values `LF>RM@c`) go back to
 * the weights a newly wired brain of the bird's seed has. Every other weight is kept bit for bit, the
 * recognition memory's synapses from the centre's complex cells and the fovea's edge cells included:
 * their cells and what the large-field cells take of them are the same; they are now passed only where
 * something moves. A save without them (written before the recognition memory) or one that does not fit
 * this wiring (the brain refuses it whole) is left as it is.
 */
function v13ToV14(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  const b = out.behaviour;
  const neuro = isRecord(b) ? b.neuro : null;
  const weights = isRecord(neuro) ? neuro.weights : null;
  const seed = isRecord(out.identity) ? out.identity.seed : undefined;
  if (!isRecord(b) || !isRecord(neuro) || !isRecord(weights) || weights['LF>RM'] === undefined || typeof seed !== 'number') return out;
  const { senders, w0 } = NeuralBrain.wired(seed, 'LF>RM');
  // The arrays are numbers in memory; base64 when `migrate` is given a file as it was read.
  const put = (saved: unknown): unknown => {
    const packed = typeof saved === 'string';
    let a: unknown[] | null = null;
    try {
      a = packed ? decodeDoubles(saved) : Array.isArray(saved) ? saved.slice() : null;
    } catch {
      return saved; // broken text: parseEnvelope refuses it on its own
    }
    if (a === null || a.length !== w0.length) return saved;
    for (let k = 0; k < a.length; k++) if ((senders[k] as number) >= LF_COLOUR_FIRST) a[k] = w0[k] as number;
    return packed ? encodeDoubles(a) : a;
  };
  const w: Record<string, unknown> = { ...weights, 'LF>RM': put(weights['LF>RM']) };
  if (weights['LF>RM@c'] !== undefined) w['LF>RM@c'] = put(weights['LF>RM@c']);
  out.behaviour = { ...b, neuro: { ...neuro, weights: w } };
  return out;
}

/**
 * v14 -> v15 (17 December 2026): three fields of the place circuit (neuro/place.ts) are added as null:
 * `behaviour.place.seenMs` (when its novelty cells last took in what was seen; null reads as `lastMs`),
 * and `fast`, `fastMs` (kept for a fast part of their tiredness). The slice they came with, looks
 * between two choices and short-term habituation, was turned off before it went in (TEST-SONUCLARI
 * §89): `seenMs` is written and not read, `fast` and `fastMs` are always null. Nothing a bird has
 * learned or got used to changes.
 */
function v14ToV15(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour) && isRecord(out.behaviour.place)) {
    const p: Record<string, unknown> = { ...out.behaviour.place };
    if (p.seenMs === undefined) p.seenMs = null;
    if (p.fast === undefined) p.fast = null;
    if (p.fastMs === undefined) p.fastMs = null;
    out.behaviour = { ...out.behaviour, place: p };
  }
  return out;
}

/**
 * v15 -> v16 (18 December 2026, §146): flight below full speed costs more, and what the wings need
 * beyond full-speed power comes from an anaerobic store in the breast muscle (`bio.flightStore`,
 * 0..1); the flight seconds since the last bio step are weighed by that power (`behaviour.flightWork`).
 * A bird saved before has rested: its store is full (1), and its weighed flight seconds are none (0):
 * the flight seconds of its first bio step count at full speed, as they were spent before.
 */
function v15ToV16(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.bio) && out.bio.flightStore === undefined) out.bio = { ...out.bio, flightStore: 1 };
  if (isRecord(out.behaviour) && out.behaviour.flightWork === undefined) out.behaviour = { ...out.behaviour, flightWork: 0 };
  return out;
}

/**
 * v16 -> v17 (18 December 2026, §126; number set 22 Dec 2026, §198): the body's turn about the vertical has a time of its own
 * (world/bodyYaw.ts). A saved bird stands at rest, turned the way it faced: heading from facing in
 * the mode it is in, not turning, the way it faces chosen, not turned to a bowl. Nothing it has
 * learned changes.
 */
function v16ToV17(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  const world = out.world;
  const bird = isRecord(world) ? world.bird : null;
  if (!isRecord(world) || !isRecord(bird)) return out;
  const facing = bird.facing === 1 ? 1 : -1;
  const mode = bird.mode === 'flying' || bird.mode === 'ground' || bird.mode === 'climbing' ? bird.mode : 'perched';
  const b: Record<string, unknown> = { ...bird };
  if (typeof b.heading !== 'number') b.heading = headingGoal(mode, facing, false);
  if (typeof b.headingV !== 'number') b.headingV = 0;
  if (b.turnTo !== 1 && b.turnTo !== -1) b.turnTo = facing;
  if (typeof b.toBowl !== 'boolean') b.toBowl = false;
  if (b.turnStep === undefined) b.turnStep = null;
  out.world = { ...world, bird: b };
  return out;
}

/**
 * v17 -> v18 (23 December 2026, §249): the food is chosen by cells that learn from its taste
 * (`behaviour.morsel`, neuro/morsel.ts), not by a score and a lot. A bird saved before has no such
 * circuit: it wires itself from the seed, and the bird learns anew which food it likes. Nothing
 * else changes.
 */
function v17ToV18(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour) && out.behaviour.morsel === undefined) out.behaviour = { ...out.behaviour, morsel: null };
  return out;
}

/**
 * v20 -> v21 (23 December 2026): which foot carries a standing bird, and how long a look is held, is
 * decided by cells (`behaviour.feet`, neuro/feet.ts; `behaviour.gaze.holding`), not by lots. A bird
 * saved before stands on both feet, rested, and begins with a new look: the two phases the lots
 * chose between two looks (the head tilted, a foot lifted for a moment) are gone, and a bird saved in
 * one of them is looking. Nothing else changes.
 */
function v20ToV21(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (!isRecord(out.behaviour)) return out;
  const b: Record<string, unknown> = { ...out.behaviour };
  if (b.feet === undefined) b.feet = null;
  if (isRecord(b.gaze) && b.gaze.holding === undefined) b.gaze = { ...b.gaze, holding: -1 };
  if (isRecord(b.cur) && b.cur.id === 'perchIdle' && (b.cur.phase === 'look' || b.cur.phase === 'tilt' || b.cur.phase === 'shift')) {
    if (b.cur.phase === 'look') b.cur = { ...b.cur, c: 0 };
    else {
      b.cur = { ...b.cur, phase: 'look', t: 0, dur: 1e9, c: 0 };
      // A paused phase holds nothing; a look holds the head (RES.HEAD).
      if (b.paused !== true) b.mainHeld = 16;
    }
  }
  out.behaviour = b;
  return out;
}

/**
 * v21 -> v22 (22 December 2026, §198): the body's velocity does not change at once when a flight turns in the
 * air or the bird begins to sink. A travel may hold the speed along its way a flight begun in the air set off
 * with (`v0Mps`), the part of the velocity its way did not take (`wx`, `wy`), and a sinking body's velocity
 * (`svx`, `svy`). Absent, each reads as the motion before: a flight begun in the air sets off from rest with
 * nothing to the side, and a sinking body comes straight down at the sinking speed. A bird saved in such a
 * flight goes on with it as it would have before, so the step adds nothing. The same schema holds the height
 * a flight first rises to straight up (`riseY`, §18b); absent, the flight sets off along its way.
 */
function v21ToV22(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v22 -> v23 (22 December 2026): the draw that made a bird let a dropping go before it took off is gone
 * (nothing measured supports it; the only camera study found, of a seabird, has them after take-off), and
 * with it the phase `prevoid` of a flight. A bird saved in that phase stands on its perch about to get
 * ready: it goes on with getting ready (`preflight`) from the start, for the middle of the time that takes
 * (the step draws nothing). A dropping already under way or asked for is the reflex's own and is kept.
 */
function v22ToV23(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  const b = out.behaviour;
  const tr = isRecord(b) ? b.travel : null;
  if (!isRecord(b) || !isRecord(tr) || tr.phase !== 'prevoid') return out;
  const dur = (P('flight.preflightMinS') + P('flight.preflightMaxS')) / 2;
  out.behaviour = { ...b, travel: { ...tr, phase: 'preflight', t: 0, dur } };
  return out;
}

/**
 * v23 -> v24 (22 December 2026): a dropping leaves the vent with the vent's own velocity and falls (`fall`); before,
 * it was put on the ground at once. Those of an older save lie already: absent `fall` means it lies.
 */
function v23ToV24(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v24 -> v25 (23 December 2026): what is left on the beak between two meals, the room the sight cells have got used
 * to and the slow copy of the memory of sounds are saved; before, a loaded bird began with a clean beak (unless it was
 * saved in the middle of a meal: `motor.live.body`), used to the first room it saw, and with nothing newly heard.
 * An older save does not know them: absent, they begin that way still.
 */
function v24ToV25(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v25 -> v26 (23 December 2026, §269): the save holds where the places to stand another program draws were
 * (`world.places`), so a bird saved on the neighbour's branch is opened on it. Before, that branch was not known at
 * the load and the bird was put on its own perch, its brain begun anew. An older save cannot say where the branch was:
 * absent, that is still what happens, once.
 */
function v25ToV26(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v26 -> v27 (23 December 2026): the body of a bird whose branch moved comes after its feet (`world.bird.lag`,
 * world/footing.ts). Before, it was put over them at once: in an older save it is there.
 */
function v26ToV27(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

/**
 * v27 -> v28 (23 December 2026): a rouse and a tail wag are no longer drawn by
 * lot. A bird saved before has every feather in its place (bio.plumage.dishevel, tailDishevel) and
 * its rouse circuit wires itself from the seed at the next load (behaviour.rouse); absent, each reads
 * so, and nothing is added.
 */
function v27ToV28(state: Record<string, unknown>): Record<string, unknown> {
  return { ...state };
}

export function newerSchemaMessageTr(fileVersion: number): string {
  return (
    `Bu kayıt daha yeni bir Papağan sürümüyle yazılmış (şema v${fileVersion}); ` +
    `bu sürüm yalnızca v${SCHEMA_VERSION} ve öncesini açabilir. Dosyaya dokunulmadı; lütfen uygulamayı güncelleyin.`
  );
}

/** Checksum of a state as stored in the envelope: SHA-256 hex of its canonical JSON. */
export function stateChecksum(state: unknown): string {
  return sha256Hex(canonicalJson(state));
}

/**
 * Brings a parsed save object to the current schema. Throws `PersistFormatError` with a Turkish
 * reason for a foreign file, an unknown or newer schema, or a gap in the migration table.
 */
export function migrate(raw: unknown): SaveEnvelope {
  if (!isRecord(raw) || raw.app !== APP_ID) {
    throw new PersistFormatError('app', 'Bu dosya bir Papağan kayıt dosyası değil.');
  }
  const version = raw.schemaVersion;
  if (typeof version !== 'number' || !Number.isInteger(version) || version < 0) {
    throw new PersistFormatError('schema', 'Kayıt dosyasının şema sürümü okunamadı.');
  }
  if (version > SCHEMA_VERSION) throw new PersistFormatError('newer', newerSchemaMessageTr(version));
  if (!isRecord(raw.state)) {
    throw new PersistFormatError('invalid', 'Kayıttaki durum ("state") bir nesne değil.');
  }
  let state: Record<string, unknown> = raw.state;
  for (let v = version; v < SCHEMA_VERSION; v++) {
    const step = MIGRATIONS.find((m) => m.from === v);
    if (!step) {
      throw new PersistFormatError('schema', `Şema v${v} için dönüştürme adımı yok; kayıt bu sürümde açılamıyor.`);
    }
    state = step.up(state);
  }
  const savedAtRealMs = typeof raw.savedAtRealMs === 'number' ? raw.savedAtRealMs : Number.NaN;
  return {
    app: APP_ID,
    schemaVersion: SCHEMA_VERSION,
    savedAtRealMs,
    // The checksum of the state as the file now holds it (since schema 12 the neural weights as base64).
    checksum: version === SCHEMA_VERSION && typeof raw.checksum === 'string' ? raw.checksum : stateChecksum(packState(state)),
    state: state as unknown as SimState,
  };
}

function isRecord(v: unknown): v is Record<string, unknown> {
  return typeof v === 'object' && v !== null && !Array.isArray(v);
}

/**
 * v18 -> v19 (23 December 2026): stretches and yawns are set off by cells that feel how stiff the
 * muscles have become (`behaviour.stretch`, neuro/stretch.ts), not by lots. A bird saved before
 * begins with loose muscles. Nothing else changes.
 */
function v18ToV19(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (!isRecord(out.behaviour)) return out;
  const b: Record<string, unknown> = { ...out.behaviour };
  if (b.stretch === undefined) b.stretch = null;
  // The body as it is held: no wing and no leg is stretched on one side.
  const pose = (state.world as { pose?: Record<string, unknown> } | undefined)?.pose;
  if (pose) {
    pose.wingSide ??= 0;
    pose.legBack ??= 0;
  }
  out.behaviour = b;
  return out;
}

/**
 * v19 -> v20 (23 December 2026): the place circuit keeps how strongly the cells of the field the
 * bird is in answered in its last episode that was not a race (`behaviour.place.here`). The
 * decision circuit's YER cells read it until the next such episode, so a bird loaded in the middle
 * of a way needs it; without it, a bird saved and loaded chose otherwise than one never saved
 * (TEST-SONUCLARI §257). A bird saved before has none: it reads as silent (null), as in a brain
 * that has lived no episode yet, until its next arrival. Nothing learned changes.
 */
function v19ToV20(state: Record<string, unknown>): Record<string, unknown> {
  const out: Record<string, unknown> = { ...state };
  if (isRecord(out.behaviour) && isRecord(out.behaviour.place)) {
    const p: Record<string, unknown> = { ...out.behaviour.place };
    if (p.here === undefined) p.here = null;
    out.behaviour = { ...out.behaviour, place: p };
  }
  return out;
}
