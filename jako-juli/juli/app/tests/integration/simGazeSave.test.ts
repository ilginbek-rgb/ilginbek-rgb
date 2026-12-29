/**
 * The gaze circuit in the save file (schema 7): a living bird's schema-6 save comes back with
 * everything it had and the gaze circuit its seed wires; a bird saved right after a pointer pass
 * goes on as the bird that was never saved does, with the pass still in its gaze; the same for a
 * pass 2 body lengths away, which only the far trace (the change of light) keeps, also with the
 * ear and the camera open, as the living bird has them (fix round 2: the retina of the
 * surroundings of a loaded brain starts from the view the gaze circuit kept). The neural
 * brain's momentary readouts (firing rates) are not saved (the significance level is, since schema 29): the snapshot test names
 * them and asks that they come back once the brain has listened again (spec amendment A13).
 *
 * tests/fixtures/schema6Save.json is a real schema-6 save, written in memory by the code of the
 * main tree before the gaze circuit existed (its `about` field says how it was made).
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { BANDS } from '../../src/core/neuro/cochlea';
import { GazeCircuit, gazePosture } from '../../src/core/neuro/gaze';
import { FeetCircuit } from '../../src/core/neuro/feet';
import { MorselCircuit } from '../../src/core/neuro/morsel';
import { StretchCircuit } from '../../src/core/neuro/stretch';
import { RouseCircuit } from '../../src/core/neuro/rouse';
import { MotorCircuit } from '../../src/core/neuro/motor';
import { NEAR_DIRS, nearEye } from '../../src/core/neuro/near';
import { EYE_COLS, EYE_ROWS } from '../../src/core/neuro/retina';
import { P } from '../../src/core/params';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { Simulation } from '../../src/core/sim/simulation';
import { createReproState } from '../../src/core/bio/repro';
import { headingGoal } from '../../src/core/world/bodyYaw';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { RoomSpec, SimEvent, SimState, Snapshot } from '../../src/core/types';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

type Json = Record<string, any>;
const clone = <T>(x: T): T => JSON.parse(JSON.stringify(x)) as T;

/** Removes what schema 10 added (the reproductive body, gut calcium, egg and skeleton entries, eggs, the hypothalamus). */
function dropSchema10(c: Json): void {
  delete c.behaviour.hypo;
  delete c.bio.repro;
  for (const g of ['crop', 'gastric', 'intestine']) delete c.bio[g].ca;
  for (const k of ['eggDryOutG', 'eggWaterOutMl', 'eggEnergyOutKJ', 'skeletonCaDrawnG', 'skeletonCaRestoredG']) delete c.bio.ledger[k];
  delete c.bio.healthParts.reproduction;
  delete c.world.eggs;
  delete c.world.nextEggId;
}

describe('schema 7: the gaze circuit in the save file', () => {
  const fixture = JSON.parse(readFileSync(join(__dirname, '..', 'fixtures', 'schema6Save.json'), 'utf8')) as {
    rooms: RoomSpec[];
    tzOffsetMin: number;
    envelope: { schemaVersion: number; state: Json };
  };
  const env = { rooms: fixture.rooms, tzOffsetMin: fixture.tzOffsetMin };

  it("schema 6 -> 7: a living bird's save from before the gaze circuit comes back with everything it had, and the gaze circuit its seed wires", () => {
    const v6 = fixture.envelope.state;
    expect(fixture.envelope.schemaVersion).toBe(6);
    expect('gaze' in v6.behaviour).toBe(false);
    const parsed = parseEnvelope(JSON.stringify(fixture.envelope));
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.migratedFrom).toBe(6);
    expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
    const migrated = parsed.envelope.state as unknown as Json;
    // The migration adds `behaviour.gaze: null` (the Simulation builds the circuit) and changes nothing else.
    expect(migrated.behaviour.gaze).toBeNull();
    const withoutGaze = clone(migrated);
    delete withoutGaze.behaviour.gaze;
    // The later v8 -> v9 step adds `behaviour.voice: null` the same way (tests/unit/voice.test.ts).
    expect(withoutGaze.behaviour.voice).toBeNull();
    delete withoutGaze.behaviour.voice;
    // The v9 -> v10 step adds the female reproductive body at rest (its seed's age of puberty), gut
    // calcium, egg and skeleton ledger entries, a neutral reproductive health part, no eggs in the
    // world and an unwired hypothalamus; nothing else.
    expect(withoutGaze.behaviour.hypo).toBeNull();
    delete withoutGaze.behaviour.hypo;
    expect(withoutGaze.bio.repro).toEqual(createReproState(v6.identity.seed as number));
    delete withoutGaze.bio.repro;
    for (const g of ['crop', 'gastric', 'intestine']) {
      expect(withoutGaze.bio[g].ca).toBe(0);
      delete withoutGaze.bio[g].ca;
    }
    for (const k of ['eggDryOutG', 'eggWaterOutMl', 'eggEnergyOutKJ', 'skeletonCaDrawnG', 'skeletonCaRestoredG']) {
      expect(withoutGaze.bio.ledger[k]).toBe(0);
      delete withoutGaze.bio.ledger[k];
    }
    expect(withoutGaze.bio.healthParts.reproduction).toBe(1);
    delete withoutGaze.bio.healthParts.reproduction;
    expect(withoutGaze.world.eggs).toEqual([]);
    expect(withoutGaze.world.nextEggId).toBe(1);
    delete withoutGaze.world.eggs;
    delete withoutGaze.world.nextEggId;
    // The v10 -> v11 step adds when the brain last lived through the view with the ear closed: never.
    expect(withoutGaze.behaviour.livedAtMs).toBe(0);
    delete withoutGaze.behaviour.livedAtMs;
    // The v13 -> v14 step (17 Dec 2026) puts back the recognition memory's synapses from the cells the
    // fovea's light cells fed: a schema-6 bird never had that memory, so nothing changes (below,
    // weights key by key; tests/unit/saveSchema14.test.ts).
    // The v12 -> v13 step adds how known what the place circuit sees is: not yet, the first look
    // takes what it sees as known (tests/unit/novelThing.test.ts).
    expect(withoutGaze.behaviour.place.known).toBeNull();
    delete withoutGaze.behaviour.place.known;
    expect(withoutGaze.behaviour.place.amg).toBeNull();
    delete withoutGaze.behaviour.place.amg;
    // The v14 -> v15 step (17 Dec 2026): when the novelty cells last took in what was seen; null reads as lastMs.
    expect(withoutGaze.behaviour.place.seenMs).toBeNull();
    delete withoutGaze.behaviour.place.seenMs;
    expect(withoutGaze.behaviour.place.fast).toBeNull();
    delete withoutGaze.behaviour.place.fast;
    expect(withoutGaze.behaviour.place.fastMs).toBeNull();
    delete withoutGaze.behaviour.place.fastMs;
    expect(withoutGaze.behaviour.nearThings).toBeNull();
    delete withoutGaze.behaviour.nearThings;
    // The v19 -> v20 step (23 Dec 2026): how strongly the cells of the field the bird is in answered
    // in its last episode that was not a race; a save from before them carries no reading (null).
    expect(withoutGaze.behaviour.place.here).toBeNull();
    delete withoutGaze.behaviour.place.here;
    // The v15 -> v16 step (18 Dec 2026): the breast muscle's store, full, and no weighed flight seconds yet
    // (tests/unit/saveSchema16.test.ts).
    expect(withoutGaze.bio.flightStore).toBe(1);
    delete withoutGaze.bio.flightStore;
    expect(withoutGaze.behaviour.flightWork).toBe(0);
    delete withoutGaze.behaviour.flightWork;
    // The v16 -> v17 step (18 Dec 2026) gives the body its own turn: the heading from where it faces,
    // at rest, turning nowhere else, not turned to a bowl, no step under way (tests/unit/saveSchema17.test.ts).
    const bird6 = v6.world.bird;
    expect(withoutGaze.world.bird.heading).toBe(headingGoal(bird6.mode, bird6.facing === 1 ? 1 : -1, false));
    delete withoutGaze.world.bird.heading;
    expect(withoutGaze.world.bird.headingV).toBe(0);
    delete withoutGaze.world.bird.headingV;
    expect(withoutGaze.world.bird.turnTo).toBe(bird6.facing);
    delete withoutGaze.world.bird.turnTo;
    expect(withoutGaze.world.bird.toBowl).toBe(false);
    delete withoutGaze.world.bird.toBowl;
    expect(withoutGaze.world.bird.turnStep).toBeNull();
    delete withoutGaze.world.bird.turnStep;
    // The v17 -> v18 step (23 Dec 2026): the circuit that chooses the morsel, not wired yet (tests/unit/saveSchema18.test.ts).
    expect(withoutGaze.behaviour.morsel).toBeNull();
    delete withoutGaze.behaviour.morsel;
    // The v18 -> v19 step (23 Dec 2026, §258): no circuit of stretching yet, and no limb stretched (tests/unit/saveSchema19.test.ts).
    expect(withoutGaze.behaviour.stretch).toBeNull();
    delete withoutGaze.behaviour.stretch;
    expect(withoutGaze.world.pose.wingSide).toBe(0);
    delete withoutGaze.world.pose.wingSide;
    expect(withoutGaze.world.pose.legBack).toBe(0);
    delete withoutGaze.world.pose.legBack;
    // The v20 -> v21 step (23 Dec 2026, §253): no circuit of the feet yet (tests/unit/saveSchema21.test.ts).
    expect(withoutGaze.behaviour.feet).toBeNull();
    delete withoutGaze.behaviour.feet;
    // This bird was saved with its head tilted, a phase that is gone: it is looking, nothing held but the head.
    const cur6 = v6.behaviour.cur;
    expect([cur6.id, cur6.phase, v6.behaviour.mainHeld]).toEqual(['perchIdle', 'tilt', 16]);
    expect(withoutGaze.behaviour.cur).toEqual({ ...cur6, phase: 'look', t: 0, dur: 1e9, c: 0 });
    expect(withoutGaze.behaviour.mainHeld).toBe(16);
    withoutGaze.behaviour.cur = clone(cur6);
    expect(canonicalJson(withoutGaze)).toBe(canonicalJson(v6));
    expect(canonicalJson(withoutGaze.behaviour.place)).toBe(canonicalJson(v6.behaviour.place));
    expect(canonicalJson(migrated.behaviour.neuro)).toBe(canonicalJson(v6.behaviour.neuro));

    const back = Simulation.restore(parsed.envelope.state, env);
    back.setStrict(true);
    const now = back.getState() as unknown as Json;
    // The gaze circuit its seed wires, nothing seen yet.
    expect(now.behaviour.gaze).toEqual(new GazeCircuit(v6.identity.seed as number, null).exportState());
    // The motor circuit (neuro/motor.ts) its seed wires, nothing learned yet: a schema-6 bird never had it.
    expect(now.behaviour.motor).toEqual(new MotorCircuit(v6.identity.seed as number, null).exportState());
    // The place circuit as it was saved; the escape counts a schema-6 bird never had read as none.
    expect(now.behaviour.place.last.escapes).toBe(0);
    expect(now.behaviour.place.last.escape).toBe(-1);
    const place = clone(now.behaviour.place);
    delete place.last.escapes;
    delete place.last.escape;
    // Nothing looked at yet since the restore: what is known is still unset, the AMG cells silent (16 Dec 2026).
    expect(place.known).toBeNull();
    delete place.known;
    expect(place.amg).toEqual(new Array(place.amg.length).fill(0));
    delete place.amg;
    // Read as the time of the last episode (schema 15, 17 Dec 2026).
    expect(place.seenMs).toBe(place.lastMs);
    delete place.seenMs;
    // Kept for a fast part of what it got used to, turned off before it went in (17 Dec 2026): always null.
    expect(place.fast).toBeNull();
    delete place.fast;
    // No episode lived through since the restore: the cells of the field the bird is in read silent
    // (schema 20, 23 Dec 2026), as in a brain that has lived none.
    expect(place.here).toBe(0);
    delete place.here;
    expect(place.fastMs).toBeNull();
    delete place.fastMs;
    // The room its sight cells have got used to (schema 25, 23 Dec 2026): nothing seen yet, the first look sets it.
    expect(place.familiar).toBeNull();
    delete place.familiar;
    // The place circuit's memory of where food and water were found (16 Dec 2026): a schema-6
    // bird never had it, and it comes back as the seed wires it: no wired synapses, and silent
    // contacts that are all still silent.
    for (const k of ['HUN>GO', 'THI>GO']) {
      expect(place.weights[k]).toEqual([]);
      expect((place.weights[`${k}+`] as number[]).length).toBeGreaterThan(0);
      expect((place.weights[`${k}+`] as number[]).every((w) => w === 0)).toBe(true);
      delete place.weights[k];
      delete place.weights[`${k}+`];
    }
    // Where a bowl was (22 Dec 2026): a schema-6 bird never had it, and its contacts come back as they are
    // wired: next to nothing, all alike (neuro/place.ts MEM_WIRED).
    for (const k of ['YER>SUB', 'YER>YEB']) {
      const w = place.weights[k] as number[];
      expect(w.length).toBeGreaterThan(0);
      expect(new Set(w).size).toBe(1);
      expect(w[0]).toBeGreaterThan(0);
      expect(Math.max(...w)).toBeLessThan(1e-6);
      delete place.weights[k];
    }
    expect(canonicalJson(place)).toBe(canonicalJson(v6.behaviour.place));
    // What the brain had learned comes back as it was saved. Since schema 8 it also saves its
    // silent contacts (`<key>+`, all still silent for a bird that never had them) and the values
    // its weights drift back to (`<key>@c`, the wired weights for such a bird).
    const neuro = clone(now.behaviour.neuro);
    const oldKeys = Object.keys(v6.behaviour.neuro.weights as Record<string, unknown>);
    // Since 11 Dec 2026 the shape memory of the finer eye: a bird that never had it gets it as
    // its seed wires it (weights equal to the values they drift back to, contacts silent).
    // Since 16 Dec 2026 the same for the recognition memory (`LF>RM`, `RM>RM`) and its contacts onto
    // arousal and the social drive (`RM>LC`, `RM>SOC`: no wired synapse, only silent contacts).
    for (const k of ['WS>VM', 'CO>VM', 'VM>LC', 'LF>RM', 'RM>RM', 'RM>LC', 'RM>SOC']) {
      expect(oldKeys.includes(k)).toBe(false);
      expect(neuro.weights[k]).toEqual(neuro.weights[`${k}@c`]);
      delete neuro.weights[k];
    }
    // Since 11 Dec 2026 the synapses that make the contact call learn whether a call is answered
    // (tests/unit/callReply.test.ts): a bird that never had them gets them as wired, all alike.
    expect(oldKeys.includes('SOC>DM')).toBe(false);
    expect((neuro.weights['SOC>DM'] as number[]).every((w) => w === P('soc.dm.w'))).toBe(true);
    delete neuro.weights['SOC>DM'];
    const added = Object.keys(neuro.weights as Record<string, unknown>).filter((k) => !oldKeys.includes(k));
    expect(added.every((k) => k.endsWith('+') || k.endsWith('@c'))).toBe(true);
    for (const k of added.filter((x) => x.endsWith('+'))) expect((neuro.weights[k] as number[]).every((w) => w === 0)).toBe(true);
    for (const k of added) delete neuro.weights[k];
    // Since 11 Dec 2026 the head-shake generator's cells are saved (schema 11): a bird that never
    // had it starts it rested.
    expect(v6.behaviour.neuro.hs).toBeUndefined();
    expect(neuro.hs.burst).toBe(0);
    expect((neuro.hs.cells[1] as number[]).every((x) => x === 0)).toBe(true);
    delete neuro.hs;
    // The practice generator's cells likewise (12 Dec 2026).
    expect(v6.behaviour.neuro.pg).toBeUndefined();
    expect(neuro.pg.burst).toBe(0);
    delete neuro.pg;
    // The whistle and chatter generators' cells likewise (12 Dec 2026).
    expect(v6.behaviour.neuro.vw).toBeUndefined();
    expect(neuro.vw.burst).toBe(0);
    delete neuro.vw;
    delete neuro.vc;
    // Their waking cells likewise (16 Dec 2026).
    expect(v6.behaviour.neuro.va).toBeUndefined();
    delete neuro.va;
    // The levels of the significance and the arousal transmitter likewise (24 Dec 2026, schema 29): none left.
    expect(v6.behaviour.neuro.levels).toBeUndefined();
    expect(neuro.levels).toEqual({ fear: 0, arousal: 0 });
    delete neuro.levels;
    expect(canonicalJson(neuro)).toBe(canonicalJson(v6.behaviour.neuro));
    // The decision circuit as it was saved. Since 11 Dec 2026 it also has the surprise cells'
    // learned expectation (`ACT>PE`, `ACT>PE+`): silent for a bird that never had it.
    const decision = clone(now.behaviour.decision);
    for (const k of ['ACT>PE', 'ACT>PE+']) {
      expect(k in v6.behaviour.decision.weights).toBe(false);
      expect((decision.weights[k] as number[]).every((w) => w === 0)).toBe(true);
      delete decision.weights[k];
    }
    // The senses of seen food and water (YEMG, SUG; 16 Dec 2026), the last two: a schema-6 bird
    // never had their synapses, which come back as its seed wires them (as in a bird of that seed
    // born now), and its last decision had none of their spikes, which come back silent.
    const born = Simulation.createNew({ seed: v6.identity.seed as number, nowRealMs: 0, rooms: fixture.rooms, tzOffsetMin: fixture.tzOffsetMin, name: '' }).getState() as unknown as Json;
    // The cells of the place the bird stands in (YER>ACT; 23 Dec 2026) came after them, and come
    // back the same way: wired from the seed, with no spikes of their own in the last decision.
    for (const k of ['YEMG>ACT', 'SUG>ACT', 'YER>ACT']) {
      expect(k in v6.behaviour.decision.weights).toBe(false);
      expect((decision.weights[k] as number[]).length).toBeGreaterThan(0);
      expect(decision.weights[k]).toEqual(born.behaviour.decision.weights[k]);
      delete decision.weights[k];
    }
    // The empty-bowl no-go synapses (NOF>ACT-, NOW>ACT-; 17 Dec 2026, TEST-SONUCLARI §81) always existed
    // but were fixed and so never saved; now they learn from expectation error and are saved. A schema-6
    // bird never learned them, so they come back exactly as its seed wires them.
    for (const k of ['NOF>ACT-', 'NOW>ACT-']) {
      expect(k in v6.behaviour.decision.weights).toBe(false);
      expect((decision.weights[k] as number[]).length).toBeGreaterThan(0);
      expect(decision.weights[k]).toEqual(born.behaviour.decision.weights[k]);
      delete decision.weights[k];
    }
    // The senses added after a schema-6 bird was saved, all at the end of the list, all silent in
    // it: food and water seen (YEMG, SUG; 16 Dec 2026) and the cells of the place it stands in
    // (YER; 23 Dec 2026, the last of the senses).
    expect(decision.last.senses.length).toBe(v6.behaviour.decision.last.senses.length + 3);
    expect(decision.last.senses.slice(-3)).toEqual([0, 0, 0]);
    decision.last.senses = decision.last.senses.slice(0, -3);
    expect(canonicalJson(decision)).toBe(canonicalJson(v6.behaviour.decision));
    // The body's own turn (schema 17) comes back as the migration gave it, field by field.
    for (const k of ['heading', 'headingV', 'turnTo', 'toBowl', 'turnStep']) {
      expect(k in v6.world.bird).toBe(false);
      expect(now.world.bird[k]).toEqual(migrated.world.bird[k]);
    }
    // The circuit that chooses the morsel (schema 18), as its seed wires it, nothing tasted yet.
    expect(now.behaviour.morsel).toEqual(new MorselCircuit(v6.identity.seed as number, v6.behaviour.traits, null).exportState());
    // The circuit that sets off stretches and yawns (schema 19), as its seed wires it, nothing felt yet.
    expect(now.behaviour.stretch).toEqual(new StretchCircuit(v6.identity.seed as number, null).exportState());
    // The circuit of the standing feet (schema 21), as its seed wires it, rested, both down.
    expect(now.behaviour.feet).toEqual(new FeetCircuit(v6.identity.seed as number, null).exportState());
    // The circuit that sets off rouses and tail wags (schema 28), as its seed wires it.
    expect(now.behaviour.rouse).toEqual(new RouseCircuit(v6.identity.seed as number, null).exportState());
    // Everything else as it was saved.
    const rest = (s: Json): string => {
      const c = clone(s);
      // Schema 17 adds the body's own turn (checked above, field by field).
      for (const k of ['heading', 'headingV', 'turnTo', 'toBowl', 'turnStep']) delete c.world.bird[k];
      delete c.behaviour.gaze;
      delete c.behaviour.place;
      delete c.behaviour.decision;
      // Checked above, key by key (schema 8 adds the silent contacts and consolidated values).
      delete c.behaviour.neuro;
      // Schema 9 adds the vocal learning circuit, which a schema-6 bird never had (tests/unit/voice.test.ts).
      delete c.behaviour.voice;
      // Schema 10 adds the reproductive body and the hypothalamus (checked at the migration above).
      dropSchema10(c);
      // The motor circuit is wired when the bird is built (checked above).
      delete c.behaviour.motor;
      // So is the circuit that chooses the morsel (checked above).
      delete c.behaviour.morsel;
      // And the circuit of the feet, and the phase of the idle bird (checked at the migration above).
      delete c.behaviour.feet;
      delete c.behaviour.cur;
      // And the one that sets off stretches and yawns.
      delete c.behaviour.stretch;
      // And the one that sets off rouses and tail wags.
      delete c.behaviour.rouse;
      // Schema 28 reads every feather in its place for an old bird.
      if (Array.isArray(c.bio.plumage.dishevel) && c.bio.plumage.dishevel.every((x: number) => x === 0)) delete c.bio.plumage.dishevel;
      if (c.bio.plumage.tailDishevel === 0) delete c.bio.plumage.tailDishevel;
      // Schema 11 saves when the brain last lived through the view with the ear closed: never, for an old bird.
      if (c.behaviour.livedAtMs === 0) delete c.behaviour.livedAtMs;
      // Schema 13 saves what the eye last saw round the head of what another program draws: nothing, for an old bird.
      if (c.behaviour.nearThings === null) delete c.behaviour.nearThings;
      // Schema 16 adds the breast muscle's store, full, and no weighed flight seconds yet, for an old bird.
      if (c.bio.flightStore === 1) delete c.bio.flightStore;
      if (c.behaviour.flightWork === 0) delete c.behaviour.flightWork;
      // Schema 19 adds the pose of a limb stretched on one side: none, for an old bird.
      if (c.world.pose.wingSide === 0) delete c.world.pose.wingSide;
      if (c.world.pose.legBack === 0) delete c.world.pose.legBack;
      return canonicalJson(c);
    };
    expect(rest(now)).toBe(rest(v6));

    const t0 = now.simTimeMs as number;
    back.advanceSim(2 * 3600, { coarse: true });
    const after = back.getState() as unknown as Json;
    expect(after.simTimeMs).toBeGreaterThan(t0);
    expect(back.getStats().lockViolations).toBe(0);
    measured.push(
      `schema 6 -> 7: save of ${(JSON.stringify(fixture.envelope).length / 1024).toFixed(1)} kB; lived on ${((after.simTimeMs - t0) / 3600_000).toFixed(3)} h: ${after.behaviour.gaze.last.looks} looks, place choices ${after.behaviour.place.last.episodes - after.behaviour.place.last.outcomes}, escapes ${after.behaviour.place.last.escapes}, lockViolations ${back.getStats().lockViolations}`,
    );
  });
});

/* ------------------------------ saved right after a pointer pass ------------------------------ */

const ROOMS: RoomSpec[] = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const ENV = { rooms: ROOMS, tzOffsetMin: 0 };
const L = 205;
/** The overlay sends the pointer at most this often (src/renderer/overlay/interaction.ts). */
const SAMPLE_S = 0.15;
const SLICE = (2 * Math.PI) / NEAR_DIRS;

/**
 * The bird of the pointer pass and the side the pass comes from. The pass comes from in front of
 * the bird whichever way it faces (the screen mirrored for a bird facing right). The scene needs a
 * bird that saw the pass and is still where it saw it. Met by the pass, a bird either freezes on
 * its perch or turns away to fly off, and the turn alone moves its eye further than
 * `gaze.eyeMovedLen`, so the gaze circuit drops what it saw. Which a bird does is its own brain's
 * choice, and which seed's bird does which changes with every change to how the birds live the 9 h
 * before. On 16 Dec 2026 two such changes each turned the scene's one bird from freezing to fleeing:
 * the foreign-bowl session's feeding and deciding (seed 1), then the motor circuit's beak wiping
 * (seed 13). Of seeds 1 to 30, 11 birds stay both before and after the beak wiping, but not the
 * same 11. So the bird is chosen by what it does, not by its seed: the first of seeds 1 to
 * `PASS_SEEDS` that, at the cut, is still on its perch, facing the way it faced when the pass
 * began, its eye no further than `gaze.eyeMovedLen` from where it was. If none is, the test fails,
 * and that is news about the birds, not about the save. The bounds and the expectations are the
 * scene's as before. docs/TEST-SONUCLARI.md §71, §73.
 */
const PASS_SEEDS = 30;
/** Where a pass in front of `bird` starts, 3 L ahead of its eye, and the way it goes (x per DIP travelled). */
function passFrom(bird: Snapshot['bird']): { x0: number; dir: 1 | -1 } {
  const eye = nearEye(bird, bird.lengthDip);
  const dir = bird.facing === 1 ? -1 : 1;
  return { x0: eye.x - dir * 3 * bird.lengthDip, dir };
}

/**
 * The pointer pass: a bird of seed `seed` after 9 h by itself; the pointer passes 0.15 L above its
 * eye at 900 DIP/s, from 3 L in front of it to 3 L behind it, as the overlay sends it; 0.3 s later,
 * while what the eye saw of it is still in the gaze circuit, the cut. `did`: what the bird did, as
 * the scene asks (null: it stayed, see `PASS_SEEDS`), else how it left.
 */
function passScene(seed: number): { sim: Simulation; did: string | null } {
  const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), ...ENV, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: L });
  sim.advanceSim(9 * 3600, { coarse: true });
  const bird = sim.snapshot().bird;
  const eye = nearEye(bird, bird.lengthDip);
  const y = eye.y - 0.15 * bird.lengthDip;
  const { x0, dir } = passFrom(bird);
  const v = 900;
  const durS = (6 * bird.lengthDip) / v;
  sim.command({ type: 'pointer', room: bird.room, x: x0 + dir * 2, y, speedDipS: 0 });
  for (let t = SAMPLE_S; t < durS + SAMPLE_S; t += SAMPLE_S) {
    sim.advanceSim(SAMPLE_S);
    expect(sim.command({ type: 'pointer', room: bird.room, x: x0 + dir * v * Math.min(t, durS), y, speedDipS: v }).ok).toBe(true);
  }
  sim.advanceSim(0.3);
  const now = sim.snapshot().bird;
  const there = nearEye(now, now.lengthDip);
  const moved = now.room === bird.room ? Math.hypot(there.x - eye.x, there.y - eye.y) : Number.POSITIVE_INFINITY;
  const stayed = now.mode === 'perched' && now.facing === bird.facing && moved <= P('gaze.eyeMovedLen') * bird.lengthDip;
  return { sim, did: stayed ? null : `${now.mode}${now.facing === bird.facing ? '' : ', turned'}, eye ${(moved / bird.lengthDip).toFixed(2)} L away` };
}
/** The scene's bird: its seed and what the birds passed over before it did (once, shared by the tests below). */
let chosen: { seed: number; passedOver: string[] } | null = null;
/** The scene to the cut, with its bird chosen as `PASS_SEEDS` says (the same bird every time it is asked for). */
function toTheCut(): Simulation {
  if (chosen) return passScene(chosen.seed).sim;
  const passedOver: string[] = [];
  for (let seed = 1; seed <= PASS_SEEDS; seed++) {
    const { sim, did } = passScene(seed);
    if (did === null) {
      chosen = { seed, passedOver };
      return sim;
    }
    passedOver.push(`seed ${seed}: ${did}`);
  }
  throw new Error(`no bird of seeds 1 to ${PASS_SEEDS} stayed on its perch through the pointer pass: ${passedOver.join('; ')}`);
}

/** The gaze circuit inside a bird (a reading; the tests only ask it what it would do). */
const gazeOf = (sim: Simulation): GazeCircuit => (sim as unknown as { gaze: GazeCircuit }).gaze;
/** Where the near trace is now, per direction of the near view (screen axes); a reading. */
function nearNow(sim: Simulation): Float64Array {
  const snap = sim.snapshot();
  const eye = nearEye(snap.bird, snap.bird.lengthDip);
  return gazeOf(sim).nearNow({ room: snap.bird.room, x: eye.x, y: eye.y }, snap.simTimeMs, snap.bird.lengthDip);
}
/**
 * One look asked for now, as the start of a phase asks for it (Brain.gazeAt): the posture group
 * that won (-1: none), whether the near cells took part, and the way the bird faces. It changes the
 * bird (the head turns, the circuit's noise moves on): only ever on a copy that goes no further.
 */
function lookNow(sim: Simulation): { g: number; near: boolean; facing: 1 | -1 } {
  const gz = gazeOf(sim);
  const before = gz.readout().looks;
  (sim as unknown as { brain: { gazeAt(): void } }).brain.gazeAt();
  const r = gz.readout();
  return { g: r.looks > before ? r.last : -1, near: gz.inputsAwake().near, facing: sim.snapshot().bird.facing };
}
/** Screen angle (y down, 0 at +x) of the head's forward axis in posture g (as gaze.ts wires the near view to the postures). */
function screenAngle(g: number, facing: 1 | -1): number {
  const p = gazePosture(g, facing);
  const a = Math.atan2(-Math.sin(p.headPitch), facing * Math.cos(p.alpha) * Math.cos(p.headPitch));
  return a < 0 ? a + 2 * Math.PI : a;
}
const degreesBetween = (a: number, b: number): number => {
  const d = Math.abs(a - b) % (2 * Math.PI);
  return ((d > Math.PI ? 2 * Math.PI - d : d) * 180) / Math.PI;
};
/** The vitals rows (by key) and the other parts of two snapshots that differ. */
function snapshotDiff(a: Snapshot, b: Snapshot): string[] {
  const out: string[] = [];
  const keys = [...new Set([...a.vitals.map((v) => v.key), ...b.vitals.map((v) => v.key)])];
  for (const key of keys) {
    const va = a.vitals.find((v) => v.key === key);
    const vb = b.vitals.find((v) => v.key === key);
    if (JSON.stringify(va) !== JSON.stringify(vb)) out.push(`${key}: ${JSON.stringify(va?.value)} -> ${JSON.stringify(vb?.value)}`);
  }
  if (JSON.stringify(a.vitals.map((v) => v.key)) !== JSON.stringify(b.vitals.map((v) => v.key))) out.push('the order of the vitals rows');
  const restA = { ...a, vitals: [] };
  const restB = { ...b, vitals: [] };
  if (canonicalJson(restA) !== canonicalJson(restB)) {
    for (const k of Object.keys(restA) as (keyof Snapshot)[]) if (canonicalJson(restA[k] ?? null) !== canonicalJson(restB[k] ?? null)) out.push(`snapshot.${k}`);
  }
  return out;
}

interface Pass {
  saved: SimState;
  /** At the cut: the near trace of the uninterrupted and of the restored bird. */
  nearOriginal: number[];
  nearRestored: number[];
  /** After 120 s of fine steps on both. */
  original: { state: SimState; snapshot: Snapshot; events: SimEvent[]; stats: ReturnType<Simulation['getStats']> };
  restored: { state: SimState; snapshot: Snapshot; events: SimEvent[]; stats: ReturnType<Simulation['getStats']> };
  /** The two birds themselves after those 120 s (only the snapshot test lives on with them). */
  sims: { original: Simulation; restored: Simulation };
}
let pass: Pass | null = null;
/** The uninterrupted bird and the one restored at the cut, both lived on for 120 s of fine steps (once, shared by the tests below). */
function livedOn(): Pass {
  if (pass) return pass;
  const original = toTheCut();
  const saved = clone(original.getState());
  const restored = Simulation.restore(clone(saved), ENV);
  restored.setStrict(true);
  const nearOriginal = Array.from(nearNow(original));
  const nearRestored = Array.from(nearNow(restored));
  const live = (sim: Simulation): Pass['original'] => {
    const events: SimEvent[] = [];
    for (let i = 0; i < 2400; i++) events.push(...sim.advanceSim(0.05));
    return { state: sim.getState(), snapshot: sim.snapshot(), events, stats: sim.getStats() };
  };
  pass = { saved, nearOriginal, nearRestored, original: live(original), restored: live(restored), sims: { original, restored } };
  return pass;
}

/**
 * The neural brain's momentary readouts (NeuralBrain.readout: the
 * firing rates of the last half second; the significance level is saved since 24 Dec 2026, schema 29). They are worked out while the brain lives through sound
 * or a view and are not part of the save (the same in the main tree): a restored bird shows 0 for
 * them until its brain has lived again (spec amendment A13). The rate of the contact call's cells
 * (DM) is one of them, as every region's rate is (sim/simulation.ts: one row per population, the
 * same readout); it was not named while the scene's bird was the one of seed 1 before the
 * foreign-bowl and motor changes, whose DM was silent at that moment (16 Dec 2026: 0.1-2.4 Hz in
 * the birds of seeds 3, 7, 13 then).
 */
const MOMENTARY = ['brain.rate.ST', 'brain.rate.SAL', 'brain.rate.SOC', 'brain.rate.DM', 'brain.rate.CD', 'brain.rate.RN', 'brain.rate.TN', 'brain.rate.HS', 'brain.rate.VW', 'brain.rate.VC', 'brain.rate.VA'];
/**
 * Momentary readouts of cells that fire only now and then (they are often 0): the generators of
 * head shakes, whistles and chatter, and the contact call's cells (DM: 0 at 0.3 s after the pass
 * in 43 of 48 passes, 8 each in 6 birds that stay, 16 Dec 2026; docs/TEST-SONUCLARI.md §73).
 */
const RARE = new Set(['brain.rate.HS', 'brain.rate.DM', 'brain.rate.VW', 'brain.rate.VC']);
/** Momentary readouts of the startle: live once something startled the bird. */
const STARTLE = new Set(['brain.rate.ST', 'brain.rate.SAL']);
const rowValue = (s: Snapshot, key: string): unknown => s.vitals.find((v) => v.key === key)?.value;

/**
 * The ear opened, then the pass of `toTheCut` again, with quiet sound handed over for the time
 * of every pointer sample, as the ear would; 0.3 s later (as at the cut) the snapshot.
 */
function passWithTheEarOpen(sim: Simulation): Snapshot {
  const hearQuiet = (dtS: number): void => {
    expect(sim.command({ type: 'hear', frames: [{ dtS, bands: new Array<number>(BANDS).fill(-90) }] }).ok).toBe(true);
  };
  expect(sim.command({ type: 'setSenses', microphone: true }).ok).toBe(true);
  const bird = sim.snapshot().bird;
  const eye = nearEye(bird, bird.lengthDip);
  const y = eye.y - 0.15 * bird.lengthDip;
  const { x0, dir } = passFrom(bird);
  const v = 900;
  const durS = (6 * bird.lengthDip) / v;
  hearQuiet(SAMPLE_S);
  expect(sim.command({ type: 'pointer', room: bird.room, x: x0 + dir * 2, y, speedDipS: 0 }).ok).toBe(true);
  sim.advanceSim(SAMPLE_S);
  for (let t = SAMPLE_S; t < durS + SAMPLE_S; t += SAMPLE_S) {
    expect(sim.command({ type: 'pointer', room: bird.room, x: x0 + dir * v * Math.min(t, durS), y, speedDipS: v }).ok).toBe(true);
    hearQuiet(SAMPLE_S);
    sim.advanceSim(SAMPLE_S);
  }
  for (let i = 0; i < 2; i++) {
    hearQuiet(SAMPLE_S);
    sim.advanceSim(SAMPLE_S);
  }
  return sim.snapshot();
}

describe('a bird saved right after a pointer pass', () => {
  it('restore right after a pointer pass continues identically: state, events and stats', () => {
    const p = livedOn();
    // The cut is while the trace is above the level at which the near cells fire.
    const strongest = Math.max(...p.nearOriginal);
    expect(strongest / P('gaze.near.full')).toBeGreaterThan(P('gaze.senseAt'));
    expect(p.nearRestored).toEqual(p.nearOriginal);
    expect(p.restored.events).toEqual(p.original.events);
    expect(p.restored.state).toEqual(p.original.state);
    expect(p.restored.stats).toEqual(p.original.stats);
    measured.push(
      `pointer pass: the bird of seed ${chosen?.seed} (passed over: ${chosen && chosen.passedOver.length > 0 ? chosen.passedOver.join('; ') : 'none'}), cut 0.3 s after: near trace ${strongest.toFixed(2)} (the near cells fire above ${(P('gaze.senseAt') * P('gaze.near.full')).toFixed(2)}); 120 s on: ${p.original.events.length} events, startles ${p.original.stats.startles}; state, events, stats equal: ${canonicalJson(p.restored.state) === canonicalJson(p.original.state)}, ${JSON.stringify(p.restored.events) === JSON.stringify(p.original.events)}, ${JSON.stringify(p.restored.stats) === JSON.stringify(p.original.stats)}`,
    );
  });

  it('restore right after a pointer pass: the snapshot is identical but for the 11 momentary firing rates of the neural brain, which are not saved and are live again once it has listened (after that the two birds are not asserted equal)', () => {
    const p = livedOn();
    const differs = snapshotDiff(p.original.snapshot, p.restored.snapshot);
    measured.push(`pointer pass, 120 s after the cut: snapshot rows that differ (uninterrupted -> restored): ${differs.length === 0 ? 'none' : differs.join('; ')}`);
    // Exactly the momentary readouts differ; every other row, and the rest of the snapshot, is identical.
    // (A readout that is 0 at that moment in the uninterrupted bird as well does not differ: the
    // generators of head shakes, whistles and chatter fire only now and then.)
    const keys = differs.map((d) => d.slice(0, d.indexOf(':')));
    // The fear left in the brain is saved (24 Dec 2026, schema 29): that row is the same in both birds.
    expect(rowValue(p.restored.snapshot, 'brain.significance')).toBe(rowValue(p.original.snapshot, 'brain.significance'));
    for (const k of keys) expect(MOMENTARY).toContain(k);
    for (const key of MOMENTARY) expect(rowValue(p.restored.snapshot, key)).toBe(0);
    // The ear opened after the restore and the brain living through a pass again: they are live.
    // (The startles counted before this pass: the bird of the scene may have startled at the first
    // pass, before the cut, and the stats count every startle since it hatched.)
    const startledBefore = p.sims.restored.getStats().startles;
    const restored = passWithTheEarOpen(p.sims.restored);
    const original = passWithTheEarOpen(p.sims.original);
    const live = MOMENTARY.map((key) => `${key.replace('brain.', '')} ${JSON.stringify(rowValue(restored, key))}`);
    const after = snapshotDiff(original, restored);
    measured.push(
      `the ear opened and the pass again: the restored bird's momentary rows ${live.join(', ')}; startles uninterrupted ${p.sims.original.getStats().startles}, restored ${p.sims.restored.getStats().startles} (before this pass ${startledBefore}); rows that then differ (uninterrupted -> restored, not asserted): ${after.length === 0 ? 'none' : after.join('; ')}`,
    );
    // The generators of head shakes, whistles and chatter, and the contact call's cells, fire only
    // now and then: over half a second they are often silent, so only that their row is live is asserted.
    for (const key of MOMENTARY) {
      expect(typeof rowValue(restored, key)).toBe('number');
      // The startle readouts are live only if this pass startled the bird: one that is whistling or
      // chattering just then (its own-voice cells, CD, firing) does not startle.
      if (!RARE.has(key) && (!STARTLE.has(key) || p.sims.restored.getStats().startles > startledBefore)) expect(rowValue(restored, key)).not.toBe(0);
    }
  });

  it('the restored bird still looks toward the pass: a look asked for at the cut turns where the uninterrupted bird turns, and without the trace it would not', () => {
    const p = livedOn();
    // The uninterrupted bird, lived again from the start: same seed, same commands, the same bird.
    const uninterrupted = toTheCut();
    expect(uninterrupted.getState()).toEqual(p.saved);
    const restored = Simulation.restore(clone(p.saved), ENV);
    // The same save with what the eye saw of the pass taken out.
    const blindState = clone(p.saved) as unknown as Json;
    blindState.behaviour.gaze.trace.near = new Array<number>(NEAR_DIRS).fill(0);
    // Round 2 (A12): what the eye saw of the pass is also in the far trace (the change of light).
    blindState.behaviour.gaze.trace.far = new Array<number>(NEAR_DIRS).fill(0);
    const blind = Simulation.restore(blindState as unknown as SimState, ENV);

    // One look is one race of the posture cells: about one in thirty has no winner, and the save
    // without the trace may fall on the same posture by chance (docs/TEST-SONUCLARI.md §182, §193).
    // So `LOOKS` looks are asked for in a row: the restored bird's are the uninterrupted one's, look by
    // look; the bands on where it looks are asked of the median look.
    const LOOKS = 21;
    const row = (sim: Simulation): ReturnType<typeof lookNow>[] => Array.from({ length: LOOKS }, () => lookNow(sim));
    const us = row(uninterrupted);
    const rs = row(restored);
    const bs = row(blind);
    const u = us[0] as ReturnType<typeof lookNow>;
    const r = rs[0] as ReturnType<typeof lookNow>;
    const b = bs[0] as ReturnType<typeof lookNow>;
    const trace = p.nearOriginal;
    const peak = trace.indexOf(Math.max(...trace));
    const peakAngle = (peak + 0.5) * SLICE;
    const off = r.g >= 0 ? degreesBetween(screenAngle(r.g, r.facing), peakAngle) : Number.NaN;
    const offBlind = b.g >= 0 ? degreesBetween(screenAngle(b.g, b.facing), peakAngle) : Number.NaN;
    /** How far the median look is from where the trace is strongest; a look without a winner counts as the farthest. */
    const medianOff = (looks: ReturnType<typeof lookNow>[]): number => looks.map((l) => (l.g >= 0 ? degreesBetween(screenAngle(l.g, l.facing), peakAngle) : 180)).sort((x, y) => x - y)[(LOOKS - 1) / 2] as number;
    const same = bs.filter((l, i) => l.g === (rs[i] as ReturnType<typeof lookNow>).g).length;
    measured.push(`${LOOKS} looks in a row at the cut: median ${medianOff(rs).toFixed(0)}° from where the trace is strongest (${rs.filter((l) => l.g < 0).length} without a winner); without the trace ${medianOff(bs).toFixed(0)}°, the same posture in ${same}`);
    measured.push(
      `look asked for at the cut: uninterrupted posture ${u.g} (near cells ${u.near}), restored ${r.g} (near cells ${r.near}), ${off.toFixed(0)}° from where the trace is strongest (slice ${peak}); the save without the trace: posture ${b.g} (near cells ${b.near}), ${offBlind.toFixed(0)}° from it`,
    );
    expect(rs).toEqual(us);
    expect(rs.every((l) => l.near)).toBe(true);
    expect(medianOff(rs)).toBeLessThan(45);
    expect(bs.some((l) => l.near)).toBe(false);
    expect(same).toBeLessThan(LOOKS / 2);
  });
});

/* --------------------- saved right after a pass 2 body lengths away (A12) --------------------- */

/**
 * The same bird; the pointer passes straight down 2 L in front of its eye at 900 DIP/s, from 2 L
 * above to 2 L below, as the overlay sends it, and stays there; 0.3 s later the cut. At 2 L the
 * retina's near cells (RN) and the tectum (TN) do not fire: only the far trace keeps the pass.
 */
function toTheFarCut(): Simulation {
  const sim = Simulation.createNew({ seed: 1, nowRealMs: Date.UTC(2026, 11, 1), ...ENV, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: L });
  sim.advanceSim(9 * 3600, { coarse: true });
  const bird = sim.snapshot().bird;
  const eye = nearEye(bird, bird.lengthDip);
  const x = eye.x + bird.facing * 2 * bird.lengthDip;
  const y0 = eye.y - 2 * bird.lengthDip;
  const v = 900;
  const durS = (4 * bird.lengthDip) / v;
  sim.command({ type: 'pointer', room: bird.room, x, y: y0, speedDipS: 0 });
  for (let t = SAMPLE_S; t < durS + SAMPLE_S; t += SAMPLE_S) {
    sim.advanceSim(SAMPLE_S);
    expect(sim.command({ type: 'pointer', room: bird.room, x, y: y0 + v * Math.min(t, durS), speedDipS: v }).ok).toBe(true);
  }
  sim.advanceSim(0.3);
  return sim;
}
/** Where the far trace is now, per direction of the near view (screen axes); a reading. */
function farNow(sim: Simulation): Float64Array {
  const snap = sim.snapshot();
  const eye = nearEye(snap.bird, snap.bird.lengthDip);
  return gazeOf(sim).farNow({ room: snap.bird.room, x: eye.x, y: eye.y }, snap.simTimeMs, snap.bird.lengthDip);
}

describe('a bird saved right after a pass 2 body lengths away', () => {
  it('restore right after a far pass continues identically: state, events, stats and the next look; without the far trace the near cells stay out', () => {
    const original = toTheFarCut();
    const saved = clone(original.getState());
    const restored = Simulation.restore(clone(saved), ENV);
    restored.setStrict(true);
    // The pass is in the far trace only.
    const far = Array.from(farNow(original));
    expect(Math.max(...far)).toBeGreaterThan(P('gaze.far.at'));
    expect(Math.max(...nearNow(original))).toBe(0);
    expect(Array.from(farNow(restored))).toEqual(far);
    expect((saved as unknown as Json).behaviour.gaze.trace.view).not.toBeNull();
    // A look asked for at the cut, on copies that go no further.
    const u = lookNow(toTheFarCut());
    const r = lookNow(Simulation.restore(clone(saved), ENV));
    const blindState = clone(saved) as unknown as Json;
    blindState.behaviour.gaze.trace.far = new Array<number>(NEAR_DIRS).fill(0);
    const b = lookNow(Simulation.restore(blindState as unknown as SimState, ENV));
    expect(r).toEqual(u);
    expect(r.near).toBe(true);
    expect(b.near).toBe(false);
    // 60 s of fine steps on both.
    const live = (sim: Simulation): { state: SimState; events: SimEvent[]; stats: ReturnType<Simulation['getStats']> } => {
      const events: SimEvent[] = [];
      for (let i = 0; i < 1200; i++) events.push(...sim.advanceSim(0.05));
      return { state: sim.getState(), events, stats: sim.getStats() };
    };
    const a = live(original);
    const c = live(restored);
    expect(c.events).toEqual(a.events);
    expect(c.state).toEqual(a.state);
    expect(c.stats).toEqual(a.stats);
    const peak = far.indexOf(Math.max(...far));
    measured.push(
      `far pass (2 L in front, 900 DIP/s), cut 0.3 s after: far trace ${Math.max(...far).toFixed(3)} in slice ${peak} (TN trace 0); look at the cut: uninterrupted ${u.g}, restored ${r.g} (near cells ${r.near}), without the far trace ${b.g} (near cells ${b.near}); 60 s on: ${a.events.length} events, state, events, stats equal`,
    );
  });
});

/* ------------- the same, with the ear and the camera open, as the living bird has them ------------- */

/**
 * The real desktop's layout as the host tells it (Jako's body, his branch and the nest's twig; as
 * harness/fleedir.ts ROOM=real), told again after every load as the host does. In this layout the
 * main tree's bird with the ear and the camera open continues identically after a cut once a far
 * pass is over (review round 2: 78/79 and 79/79 cuts). In the default room without them, a bird
 * of the main tree with open senses does not (6/79 cuts, neuro.rng: the eye's and the ear's
 * buffers are not saved, a known gap of the main tree too), so that room cannot test this.
 */
const BODIES = [{ id: 'neighbour', x: 1526, y: 833, width: 134, height: 158 }];
const PERCHES = [
  { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 },
  { id: 'nest-twig', x0: 87, y0: 953, x1: 130, y1: 953 },
];

describe('a bird saved right after a pass 2 body lengths away, with the ear and the camera open', () => {
  it('restore at any moment from 0.05 s to 2.5 s after a far pass continues identically: state, events and stats 5 s on', () => {
    const STEP = 0.05;
    const quiet = new Array<number>(BANDS).fill(-90);
    const view: number[] = [];
    for (let r = 0; r < EYE_ROWS; r++) for (let c = 0; c < EYE_COLS; c++) view.push(0.3 + 0.1 * Math.sin(c * 0.7));
    type Act = { t: 'step' } | { t: 'ptr'; x: number; y: number; v: number };
    /** One step as the host hands the senses over: quiet sound and a still view for the time of the step, then the step. */
    const run = (sim: Simulation, a: Act, events: SimEvent[]): void => {
      if (a.t === 'ptr') {
        expect(sim.command({ type: 'pointer', room: 'main', x: a.x, y: a.y, speedDipS: a.v }).ok).toBe(true);
        return;
      }
      sim.command({ type: 'hear', frames: [{ dtS: STEP, bands: quiet }] });
      sim.command({ type: 'see', frames: [{ dtS: STEP, cells: view }] });
      events.push(...sim.advanceSim(STEP));
    };
    const tell = (sim: Simulation): void => {
      expect(sim.command({ type: 'outside', room: 'main', bodies: BODIES, perches: PERCHES }).ok).toBe(true);
    };
    const base = Simulation.createNew({ seed: 1, nowRealMs: Date.UTC(2026, 11, 1), ...ENV, name: '' });
    base.setStrict(true);
    base.command({ type: 'setBirdSize', lengthDip: L });
    tell(base);
    base.advanceSim(9 * 3600, { coarse: true });
    expect(base.command({ type: 'setSenses', microphone: true, camera: true }).ok).toBe(true);
    for (let i = 0; i < 40; i++) run(base, { t: 'step' }, []);
    const baseState = JSON.stringify(base.getState());
    // The pass of toTheFarCut (2 L in front, straight down, 900 DIP/s, samples every 0.15 s), then still.
    const bird = base.snapshot().bird;
    const eye = nearEye(bird, bird.lengthDip);
    const x = eye.x + bird.facing * 2 * bird.lengthDip;
    const y0 = eye.y - 2 * bird.lengthDip;
    const v = 900;
    const durS = (4 * bird.lengthDip) / v;
    const acts: Act[] = [{ t: 'ptr', x, y: y0, v: 0 }];
    for (let t = SAMPLE_S; t < durS + SAMPLE_S; t += SAMPLE_S) acts.push({ t: 'step' }, { t: 'step' }, { t: 'step' }, { t: 'ptr', x, y: y0 + v * Math.min(t, durS), v });
    const passEnd = acts.length;
    const TAIL = Math.round(5 / STEP);
    const AFTER = [1, 2, 6, 12, 20, 30, 40, 50];
    for (let i = 0; i < (AFTER[AFTER.length - 1] as number) + TAIL; i++) acts.push({ t: 'step' });
    const fresh = (): Simulation => {
      const sim = Simulation.restore(JSON.parse(baseState) as SimState, ENV);
      sim.setStrict(true);
      tell(sim);
      return sim;
    };
    const rows: string[] = [];
    let same = 0;
    for (const k of AFTER) {
      const cut = passEnd + k;
      const original = fresh();
      for (let i = 0; i < cut; i++) run(original, acts[i] as Act, []);
      const far = Math.max(...farNow(original));
      // Right after the pass, the pass is in the far trace (else this would test nothing).
      if (k === AFTER[0]) expect(far).toBeGreaterThan(P('gaze.far.at'));
      const restored = Simulation.restore(JSON.parse(JSON.stringify(original.getState())) as SimState, ENV);
      restored.setStrict(true);
      tell(restored);
      const eo: SimEvent[] = [];
      const er: SimEvent[] = [];
      for (let i = cut; i < cut + TAIL; i++) {
        run(original, acts[i] as Act, eo);
        run(restored, acts[i] as Act, er);
      }
      const equal = canonicalJson(restored.getState()) === canonicalJson(original.getState()) && JSON.stringify(er) === JSON.stringify(eo) && JSON.stringify(restored.getStats()) === JSON.stringify(original.getStats());
      if (equal) same += 1;
      rows.push(`${(k * STEP).toFixed(2)} s: far ${far.toFixed(3)} ${equal ? 'equal' : 'DIFFERS'}`);
      expect(er).toEqual(eo);
      expect(restored.getState()).toEqual(original.getState());
      expect(restored.getStats()).toEqual(original.getStats());
    }
    measured.push(`far pass with the ear and the camera open, cut after the pass's end at ${rows.join('; ')}; ${same}/${AFTER.length} continue identically for 5 s`);
  });
});
