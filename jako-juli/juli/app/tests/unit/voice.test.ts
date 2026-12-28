/**
 * Vocal learning (src/core/neuro/voice.ts): a memory of heard sounds forms while the bird hears
 * others, not itself; the own call is reinforced by how well the memory answers it, and the voice
 * moves toward what was heard.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { BANDS } from '../../src/core/neuro/cochlea';
import { VoiceCircuit, bandCentreHz } from '../../src/core/neuro/voice';
import type { VoiceCall } from '../../src/core/neuro/voice';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { P } from '../../src/core/params';

const quiet = (): number[] => Array.from({ length: BANDS }, () => -90);
const tone = (b: number, db: number): number[] => quiet().map((q, i) => (i === b ? db : q));
const memory = (v: VoiceCircuit, b: number): number => {
  const w = v.net.weights('AU>TM');
  const nT = v.net.range('TM').n;
  const au = v.net.range('AU').n / BANDS;
  let sum = 0;
  for (let s = 0; s < w.length; s++) if (Math.floor(Math.floor(s / nT) / au) === b) sum += w[s] as number;
  return sum;
};
/** Share of a call's energy within `lo`..`hi` Hz. */
const near = (c: VoiceCall, lo: number, hi: number): number => c.hz.reduce((s, h, i) => (h > lo && h < hi ? s + (c.amp[i] as number) : s), 0);
const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

describe('vocal learning: the voice comes to sound like what is heard', () => {
  it('a heard tone strengthens the memory synapses of its band; the own voice and silence leave them as they were', () => {
    const v = new VoiceCircuit(7, null);
    const t0 = memory(v, 17);
    const o0 = memory(v, 5);
    v.hear(quiet(), 60, false, 1);
    expect(memory(v, 17)).toBeCloseTo(t0, 9);
    for (let k = 0; k < 20; k++) v.hear(tone(17, -30), 0.5, true, 1);
    expect(memory(v, 17)).toBeCloseTo(t0, 9);
    for (let k = 0; k < 20; k++) v.hear(tone(17, -30), 0.5, false, 1);
    const t1 = memory(v, 17);
    measured.push(`memory synapses of the heard band ${t0.toFixed(2)} -> ${t1.toFixed(2)}; of a band not heard ${o0.toFixed(2)} -> ${memory(v, 5).toFixed(2)}`);
    expect(t1).toBeGreaterThan(t0 * 1.2);
    expect(memory(v, 5)).toBeCloseTo(o0, 6);
  });

  it('after hearing a tone, a call near it raises the memory more than a broad call of the same energy', () => {
    const v = new VoiceCircuit(51, null);
    for (let k = 0; k < 200; k++) {
      v.hear(tone(17, -30), 0.5, false, 1);
      v.hear(quiet(), 5, false, 1);
    }
    const tm = v.net.popSlot('TM');
    const answer = (bands: number[]): number => {
      const spec = quiet().map((q, i) => (bands.includes(i) ? -24 + 10 * Math.log10(1 / bands.length) : q));
      const c0 = v.net.count[tm] as number;
      v.hear(spec, 0.3, true, 1);
      const c = (v.net.count[tm] as number) - c0;
      v.hear(quiet(), 2, true, 1);
      return c;
    };
    const atTone = answer([16, 17, 18]);
    const broad = answer(Array.from({ length: BANDS }, (_, i) => i));
    const elsewhere = answer([4, 5, 6]);
    measured.push(`memory answer to an own call: near the heard tone ${atTone}, all bands ${broad}, far from it ${elsewhere}`);
    expect(atTone).toBeGreaterThan(broad);
    expect(atTone).toBeGreaterThan(elsewhere * 2);
  });

  it('the voice moves toward a heard tone, toward another tone if another is heard, and not without one', () => {
    const run = (tutor: number | null): { first: number[]; last: number[] } => {
      const v = new VoiceCircuit(51, null);
      const calls: VoiceCall[] = [];
      // A week of hearing it first (the young bird listens before it sings), then calls.
      for (let k = 0; k < 200 && tutor !== null; k++) {
        v.hear(tone(tutor, -30), 0.5, false, 1);
        v.hear(quiet(), 5, false, 1);
      }
      for (let k = 0; k < 400; k++) {
        if (tutor !== null) v.hear(tone(tutor, -30), 0.5, false, 1);
        v.hear(quiet(), 5, false, 1);
        calls.push(v.call());
        v.hear(quiet(), 20, false, 1);
      }
      const share = (cs: VoiceCall[], b: number): number => cs.reduce((s, c) => s + near(c, bandCentreHz(b) / 1.25, bandCentreHz(b) * 1.25), 0) / cs.length;
      return { first: [share(calls.slice(0, 50), 17), share(calls.slice(0, 50), 13)], last: [share(calls.slice(-50), 17), share(calls.slice(-50), 13)] };
    };
    const high = run(17);
    const low = run(13);
    const none = run(null);
    measured.push(
      `share of the call near ${bandCentreHz(17).toFixed(0)} Hz / near ${bandCentreHz(13).toFixed(0)} Hz, first 50 calls -> last 50 of 400: ` +
        `heard ${bandCentreHz(17).toFixed(0)} Hz ${high.first.map((x) => x.toFixed(2)).join('/')} -> ${high.last.map((x) => x.toFixed(2)).join('/')}; ` +
        `heard ${bandCentreHz(13).toFixed(0)} Hz ${low.first.map((x) => x.toFixed(2)).join('/')} -> ${low.last.map((x) => x.toFixed(2)).join('/')}; ` +
        `heard nothing ${none.first.map((x) => x.toFixed(2)).join('/')} -> ${none.last.map((x) => x.toFixed(2)).join('/')}`,
    );
    expect(high.last[0]).toBeGreaterThan((high.first[0] as number) * 1.8);
    expect(low.last[1]).toBeGreaterThan((low.first[1] as number) * 1.8);
    expect(high.last[0]).toBeGreaterThan(none.last[0] as number);
    expect(low.last[1]).toBeGreaterThan(none.last[1] as number);
    expect(Math.abs((none.last[0] as number) - (none.first[0] as number))).toBeLessThan(0.15);
  });

  it('what the voice circuit learned is saved; the restored circuit goes on exactly as the original', () => {
    const a = new VoiceCircuit(3, null);
    for (let k = 0; k < 30; k++) {
      a.hear(tone(14, -32), 0.5, false, 1);
      a.call();
    }
    // Momentary activity is not saved (as in the rest of the brain): compare after a quiet hour.
    a.hear(quiet(), 3600, false, 1);
    const b = new VoiceCircuit(3, JSON.parse(JSON.stringify(a.exportState())));
    for (let k = 0; k < 10; k++) {
      a.hear(tone(14, -32), 0.5, false, 1);
      b.hear(tone(14, -32), 0.5, false, 1);
      expect(canonicalJson(b.call())).toBe(canonicalJson(a.call()));
    }
    const wa = a.exportState().weights;
    const wb = b.exportState().weights;
    for (const key of Object.keys(wa)) (wa[key] as number[]).forEach((x, i) => expect((wb[key] as number[])[i]).toBeCloseTo(x, 12));
    // A broken save gives the circuit its seed wires.
    expect(canonicalJson(new VoiceCircuit(3, { junk: 1 } as never).exportState())).toBe(canonicalJson(new VoiceCircuit(3, null).exportState()));
  });
});

/* -------------- what is learned: only what is heard with something alive in sight -------------- */

import { NeuralBrain } from '../../src/core/neuro/circuit';
import { EYE_COLS, EYE_ROWS } from '../../src/core/neuro/retina';
import { aliveInSight } from '../../src/core/neuro/voice';

describe('the memory of heard sounds learns only with something alive in sight (Pepperberg 1999, ch. 14)', () => {
  const total = (v: VoiceCircuit): number => Array.from(v.net.weights('AU>TM')).reduce((s, x) => s + x, 0);
  /** A steady broadband hum, like a fan: the lower 60 % of the bands at -42 dBFS, the rest at -60. */
  const hum = (): number[] => quiet().map((_, i) => (i < BANDS * 0.6 ? -42 : -60));

  it('a tone heard with nothing alive in view leaves the memory as it was; seen, it grows', () => {
    const empty = new VoiceCircuit(7, null);
    const seen = new VoiceCircuit(7, null);
    const e0 = memory(empty, 17);
    for (let k = 0; k < 20; k++) {
      empty.hear(tone(17, -30), 0.5, false, 0);
      seen.hear(tone(17, -30), 0.5, false, 1);
    }
    measured.push(`tone heard 10 s, memory of its band: nothing alive in sight ${e0.toFixed(2)} -> ${memory(empty, 17).toFixed(2)}; someone in sight -> ${memory(seen, 17).toFixed(2)}`);
    expect(memory(empty, 17)).toBeCloseTo(e0, 9);
    expect(memory(seen, 17)).toBeGreaterThan(e0 * 1.2);
  });

  it('the transmitter outlasts the sight by seconds, then dies away', () => {
    const grow = (lagS: number): number => {
      const v = new VoiceCircuit(7, null);
      v.hear(quiet(), 0.5, false, 1);
      v.hear(quiet(), lagS, false, 0);
      const m0 = memory(v, 17);
      for (let k = 0; k < 4; k++) v.hear(tone(17, -30), 0.5, false, 0);
      return memory(v, 17) - m0;
    };
    const at0 = grow(0.5);
    const at10 = grow(10);
    const at60 = grow(60);
    measured.push(`growth of the band's memory in 2 s of tone after the last sight: 0.5 s later ${at0.toFixed(3)}, 10 s later ${at10.toFixed(3)}, 60 s later ${at60.toFixed(4)}`);
    expect(at0).toBeGreaterThan(0);
    expect(at10).toBeGreaterThan(at0 * 0.2);
    expect(at10).toBeLessThan(at0 * 0.6);
    expect(at60).toBeLessThan(at0 * 0.01);
  });

  it('30 minutes of a fan-like hum in an empty room teach nothing; with someone moving in view they do', () => {
    const run = (alive: number): number => {
      const v = new VoiceCircuit(11, null);
      const m0 = total(v);
      for (let s = 0; s < 30 * 120; s++) v.hear(hum(), 0.5, false, alive);
      return (total(v) - m0) / m0;
    };
    const empty = run(0);
    const seen = run(1);
    measured.push(`30 min of a steady hum, growth of all memory synapses: empty room ${(empty * 100).toFixed(2)} %, someone in sight ${(seen * 100).toFixed(2)} %`);
    expect(Math.abs(empty)).toBeLessThan(1e-9);
    expect(seen).toBeGreaterThan(0.01);
  });

  it('what is alive in sight: the camera tectum is silent for a still room and fires for a moving figure; another bird counts on its own', () => {
    const body = { stress: 0.1, socialNeed: 0.3, asleep: false, vocalising: false };
    const view = (t: number, moving: boolean): number[] => {
      const c: number[] = [];
      for (let r = 0; r < EYE_ROWS; r++)
        for (let x = 0; x < EYE_COLS; x++) {
          const px = moving ? 6 + 3 * Math.sin(t * 0.8) : 6;
          const figure = Math.abs(x - px) < 1.5 && r >= 2;
          c.push(figure ? 0.15 : 0.5 + 0.1 * Math.sin(x * 1.3 + r));
        }
      return c;
    };
    const watch = (moving: boolean): number[] => {
      const nb = new NeuralBrain(3, null);
      const alive: number[] = [];
      for (let s = 0; s < 60; s++) {
        for (let f = 0; f < 5; f++) nb.see(view(s * 0.5 + f * 0.1, moving), 0.1);
        nb.listen(quiet(), 0.5, body);
        if (s >= 10) alive.push(aliveInSight(nb.regionRate('TE'), 0));
      }
      return alive;
    };
    const still = watch(false);
    const moving = watch(true);
    const mean = (a: number[]): number => a.reduce((s, x) => s + x, 0) / a.length;
    measured.push(`alive in sight (0..1), mean over 25 s: still room ${mean(still).toFixed(3)}, a figure moving in front ${mean(moving).toFixed(3)}`);
    expect(Math.max(...still)).toBe(0);
    expect(mean(moving)).toBeGreaterThan(0.5);
    expect(aliveInSight(0, 0.4)).toBeCloseTo(0.4, 12);
    expect(aliveInSight(Number.NaN, Number.NaN)).toBe(0);
  });
});

/* -------- arousal lifts the learning of heard sounds, fear holds it back (Pepperberg 1999, ch. 2) -------- */

describe('arousal lifts what is learned from a heard sound; fear holds it back', () => {
  it('ten seconds of a tone with someone in sight: calm, aroused as by a new voice (0.51, measured), frightened as after a knock (0.91, measured)', () => {
    const grow = (arousal: number, fear: number): number => {
      const v = new VoiceCircuit(7, null);
      const m0 = memory(v, 17);
      for (let k = 0; k < 20; k++) v.hear(tone(17, -30), 0.5, false, 1, arousal, fear);
      return memory(v, 17) - m0;
    };
    const calm = grow(0, 0);
    const aroused = grow(0.51, 0);
    const afraid = grow(0.89, 0.91);
    measured.push(`growth of the band's memory in 10 s of tone seen: calm ${calm.toFixed(3)}, aroused ${aroused.toFixed(3)}, frightened ${afraid.toFixed(3)}`);
    expect(aroused).toBeGreaterThan(calm * 1.3);
    expect(afraid).toBeLessThan(calm * 0.3);
  });
});

/* ------------- the urge to practise: what was newly learned, dying away over a day ------------- */

describe('the urge to practise a newly learned sound (Pepperberg 1999, ch. 12)', () => {
  it('is nil for a settled memory, rises after a new tone heard with someone in sight, and fades over a day', () => {
    const v = new VoiceCircuit(7, null);
    const d0 = v.practiceDrive();
    for (let k = 0; k < 20; k++) v.hear(tone(17, -30), 0.5, false, 1);
    const d1 = v.practiceDrive();
    v.rest(6 * 3600);
    const d6 = v.practiceDrive();
    v.rest(66 * 3600);
    const d72 = v.practiceDrive();
    const unseen = new VoiceCircuit(7, null);
    for (let k = 0; k < 20; k++) unseen.hear(tone(17, -30), 0.5, false, 0);
    measured.push(`urge to practise (0..1): settled ${d0.toFixed(3)}; after 10 s of a new tone seen ${d1.toFixed(3)}; 6 h later ${d6.toFixed(3)}; 3 days later ${d72.toFixed(3)}; same tone with nothing alive in sight ${unseen.practiceDrive().toFixed(3)}`);
    expect(d0).toBe(0);
    expect(d1).toBeGreaterThan(0.3);
    expect(d6).toBeLessThan(d1 * 0.9);
    expect(d6).toBeGreaterThan(d1 * 0.6);
    expect(d72).toBeLessThan(d1 * 0.1);
    expect(unseen.practiceDrive()).toBe(0);
  });

  it('practice is mostly done alone: the attention transmitter that holds it back is full while someone is seen and gone a minute later', () => {
    const v = new VoiceCircuit(7, null);
    v.hear(quiet(), 0.5, false, 1);
    const seen = v.company;
    v.hear(quiet(), 5, false, 0);
    const after5 = v.company;
    v.rest(60);
    const after65 = v.company;
    measured.push(`attention transmitter: seen ${seen.toFixed(2)}, 5 s later ${after5.toFixed(2)}, a minute later ${after65.toFixed(4)}`);
    expect(seen).toBe(1);
    expect(after5).toBeGreaterThan(0.5);
    expect(after65).toBeLessThan(0.01);
  });
});

/* ------------------------------ save format v9 ------------------------------ */

import { MIGRATIONS } from '../../src/core/persist/migrate';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { SimState } from '../../src/core/types';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

describe('save format v9: the vocal learning circuit in the save file', () => {
  it('v8 -> v9 adds behaviour.voice: null and keeps a present one', () => {
    // Schema 10 (11 Dec 2026, the reproductive body) came after; the v8 -> v9 step is unchanged.
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(9);
    const step = MIGRATIONS.find((m) => m.from === 8);
    expect(step).toBeDefined();
    const before = { behaviour: { gaze: null, neuro: { weights: { 'NE>LC': [1] } } }, x: 1 };
    expect(step?.up(before)).toEqual({ ...before, behaviour: { ...before.behaviour, voice: null } });
    const kept = { behaviour: { voice: { calls: 3 } } };
    expect(step?.up(kept)).toEqual(kept);
  });

  it('a bird saved at v8 loads with the voice its seed wires and lives on; its learned voice survives a save', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'x' });
    sim.advanceSim(600, { coarse: true });
    const v9 = sim.getState() as unknown as { behaviour: Record<string, unknown> };
    expect(v9.behaviour.voice).not.toBeNull();
    // The same state as a build before the voice would have written it.
    const v8 = JSON.parse(JSON.stringify(v9)) as { behaviour: Record<string, unknown> };
    delete v8.behaviour.voice;
    const env = JSON.parse(serializeEnvelope(makeEnvelope(v8 as unknown as SimState, CLI_EPOCH_MS))) as { schemaVersion: number };
    env.schemaVersion = 8;
    const parsed = parseEnvelope(JSON.stringify(env));
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.migratedFrom).toBe(8);
    const back = Simulation.restore(parsed.envelope.state, { rooms: CLI_ROOMS, tzOffsetMin: 0 });
    const fresh = new VoiceCircuit(51, null).exportState();
    expect(canonicalJson((back.getState() as unknown as { behaviour: { voice: unknown } }).behaviour.voice)).toBe(canonicalJson(fresh));
    back.advanceSim(600, { coarse: true });
    expect((back.getState() as unknown as { simTimeMs: number }).simTimeMs).toBeGreaterThan(0);
  });
});
