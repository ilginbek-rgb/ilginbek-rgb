/**
 * Behaviour system pieces: parameter keys, ethogram labels, traits, commitment
 * (no thrashing), night sleep, startle by the pointer and vocal events.
 */
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { DEFS } from '../../src/core/behaviour/arbiter';
import { BEHAVIOUR_PARAMS } from '../../src/core/behaviour/paramDefs';
import { drawTraits } from '../../src/core/behaviour/state';
import { BEHAVIOUR_IDS, LABEL } from '../../src/core/behaviour/types';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { nearEye } from '../../src/core/neuro/near';
import { P, allParams } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimEvent, VocalKind } from '../../src/core/types';
import { WORLD_PARAMS } from '../../src/core/world/paramDefs';

const ROOT = join(__dirname, '..', '..');
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const EPOCH = Date.UTC(2026, 11, 1);

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  return sim;
}

/**
 * The pointer passes the bird's eye as the overlay sends it (a first sample without speed, then
 * one every 150 ms): `d` body lengths above the eye, at `v` DIP/s, from 3 body lengths on one
 * side to 3 on the other; then 3 s more. `room` may be another room than the bird's.
 */
function pointerPass(sim: Simulation, room: string, d: number, v: number): { events: SimEvent[]; sawStartle: boolean } {
  const bird = sim.snapshot().bird;
  const L = bird.lengthDip;
  const eye = nearEye(bird, L);
  const y = eye.y - d * L;
  const x0 = eye.x - 3 * L;
  const durS = (6 * L) / v;
  const events: SimEvent[] = [];
  let sawStartle = false;
  const look = (evs: SimEvent[]): void => {
    events.push(...evs);
    if (sim.snapshot().behaviour.id === 'startle') sawStartle = true;
  };
  sim.command({ type: 'pointer', room, x: x0 + 2, y, speedDipS: 0 });
  for (let t = 0.15; t < durS + 0.15; t += 0.15) {
    look(sim.advanceSim(0.15));
    sim.command({ type: 'pointer', room, x: x0 + v * Math.min(t, durS), y, speedDipS: v });
  }
  for (let i = 0; i < 30; i++) look(sim.advanceSim(0.1));
  return { events, sawStartle };
}

function sourceFiles(dir: string): string[] {
  const out: string[] = [];
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) out.push(...sourceFiles(path));
    else if (name.endsWith('.ts')) out.push(path);
  }
  return out;
}

describe('parameters of the behaviour, world and sim modules', () => {
  const files = [
    ...sourceFiles(join(ROOT, 'src/core/behaviour')),
    ...sourceFiles(join(ROOT, 'src/core/world')),
    ...sourceFiles(join(ROOT, 'src/core/sim')),
    ...sourceFiles(join(ROOT, 'src/core/memory')),
    join(ROOT, 'src/core/vitals.ts'),
  ];

  it('every P(key) used in these modules is registered', () => {
    const known = new Set(allParams().map((p) => p.key));
    const missing: string[] = [];
    let uses = 0;
    for (const file of files) {
      const text = readFileSync(file, 'utf8');
      for (const match of text.matchAll(/\bP\('([^']+)'\)/g)) {
        uses += 1;
        if (!known.has(match[1] as string)) missing.push(`${file}: ${match[1]}`);
      }
    }
    expect(uses).toBeGreaterThan(150);
    expect(missing).toEqual([]);
  });

  it('every parameter registered by these modules is used somewhere in the core', () => {
    const text = sourceFiles(join(ROOT, 'src/core'))
      .filter((f) => !f.endsWith('paramDefs.ts'))
      .map((f) => readFileSync(f, 'utf8'))
      .join('\n');
    const unused = [...BEHAVIOUR_PARAMS, ...WORLD_PARAMS].map((p) => p.key).filter((key) => !text.includes(`'${key}'`));
    expect(unused).toEqual([]);
  });

  it('assumed values are marked as simulation assumptions and explained in Turkish', () => {
    for (const p of [...BEHAVIOUR_PARAMS, ...WORLD_PARAMS]) {
      expect(Number.isFinite(p.value), p.key).toBe(true);
      expect(p.meaning.length, p.key).toBeGreaterThan(10);
      expect(p.meaning.endsWith('.'), p.key).toBe(true);
      if (p.status === 'V') expect(p.source, p.key).toBe('simülasyon varsayımı');
    }
  });
});

describe('ethogram', () => {
  it('labels are neutral Turkish descriptions of what is visible, one per kind of movement', () => {
    const labels = Object.values(LABEL);
    expect(new Set(labels).size).toBe(labels.length);
    for (const label of labels) {
      expect(label).toBe(label.toLowerCase());
      // No mind-reading words in the ethogram.
      expect(label).not.toMatch(/mutlu|üzgün|kızgın|sev|kork|sıkıl|özle/);
    }
    for (const needed of ['yürüme', 'tırmanma', 'uçuş', 'yem işleme', 'su içme', 'tüy bakımı', 'uyku', 'dışkılama', 'yem arama']) {
      expect(labels).toContain(needed);
    }
  });

  it('the catalogue covers the required behaviours', () => {
    expect([...BEHAVIOUR_IDS].sort()).toEqual(['drink', 'eat', 'explore', 'perchIdle', 'preen', 'rest', 'sleep', 'startle']);
    for (const id of BEHAVIOUR_IDS) expect(DEFS[id].minDwellS).toBeGreaterThanOrEqual(0);
    const labels = new Set(Object.values(LABEL) as string[]);
    for (const id of BEHAVIOUR_IDS) for (const phase of Object.values(DEFS[id].phases)) expect(labels.has(phase.label)).toBe(true);
  });
});

describe('individual traits and food choice', () => {
  it('traits are drawn from the seed and stay in sane ranges', () => {
    const a = drawTraits(new Rng(11));
    const b = drawTraits(new Rng(11));
    const c = drawTraits(new Rng(12));
    expect(a).toEqual(b);
    expect(a).not.toEqual(c);
    for (let seed = 1; seed <= 200; seed++) {
      const t = drawTraits(new Rng(seed));
      for (const w of [t.boldness, t.exploration, t.activity, t.vocality, t.foodMotivation]) {
        expect(w).toBeGreaterThan(0.5);
        expect(w).toBeLessThan(1.5);
      }
      expect(t.impulsivity).toBeGreaterThanOrEqual(0);
      expect(t.impulsivity).toBeLessThanOrEqual(1);
      expect(Math.abs(t.footedness)).toBe(1);
      for (const w of Object.values(t.taste)) expect(w).toBeGreaterThan(0);
    }
  });
});

describe('arbitration in a running bird', () => {
  it('does not thrash: behaviours last, and a behaviour start is announced once', () => {
    const sim = newSim();
    sim.advanceSim(8 * 3600, { coarse: true });
    const starts: Array<{ id: string; t: number }> = [];
    for (let t = 0; t < 4 * 3600; t += 1) {
      for (const e of sim.advanceSim(1)) if (e.type === 'behaviour') starts.push({ id: e.id, t });
    }
    expect(starts.length).toBeGreaterThan(20);
    expect(starts.length).toBeLessThan(4 * 3600 / 10);
    const dwell = starts.slice(1).map((s, i) => s.t - (starts[i]?.t ?? 0)).sort((a, b) => a - b);
    const median = dwell[Math.floor(dwell.length / 2)] ?? 0;
    expect(median).toBeGreaterThan(15);
    const kinds = new Set(starts.map((s) => s.id));
    for (const id of ['eat', 'preen', 'explore', 'perchIdle']) expect(kinds.has(id), id).toBe(true);
    for (const s of starts) expect(BEHAVIOUR_IDS).toContain(s.id);
  });

  it('a hungry bird with food goes to the cup; eating is not broken off between bites', () => {
    const sim = newSim();
    sim.advanceSim(7 * 3600, { coarse: true });
    let meal: SimEvent[] = [];
    let longestRun = 0;
    let run = 0;
    for (let t = 0; t < 3 * 3600; t += 1) {
      const events = sim.advanceSim(1);
      meal = meal.concat(events.filter((e) => e.type === 'bite'));
      const id = sim.snapshot().behaviour.id;
      run = id === 'eat' ? run + 1 : 0;
      longestRun = Math.max(longestRun, run);
    }
    expect(meal.length).toBeGreaterThan(10);
    // A meal is one bout of several minutes, not a string of two-second visits.
    expect(longestRun).toBeGreaterThan(120);
  });

  it('sleeps through the night with closed eyes and tucked head, and wakes after lights-on', () => {
    const sim = newSim();
    sim.advanceSim(26 * 3600, { coarse: true });
    sim.advanceSim(30);
    const night = sim.snapshot();
    expect(night.signals.hourOfDay).toBeCloseTo(2, 1);
    expect(night.behaviour.id).toBe('sleep');
    expect(night.behaviour.labelTr).toBe('uyku');
    expect(night.bird.pose.eyeClosed).toBeGreaterThan(0.95);
    expect(night.bird.pose.headTuck).toBeGreaterThan(0.5);
    expect(night.bird.surfaceId).toBe('stand-perch');
    expect(sim.getState().bio.asleep).toBe(true);
    const vocalsAsleep = sim.advanceSim(3600, { coarse: true }).filter((e) => e.type === 'vocal');
    expect(vocalsAsleep).toHaveLength(0);
    sim.advanceSim(6 * 3600, { coarse: true });
    const morning = sim.snapshot();
    expect(morning.signals.hourOfDay).toBeCloseTo(9, 1);
    expect(sim.getState().bio.asleep).toBe(false);
    expect(morning.bird.pose.eyeClosed).toBeLessThan(1);
  });

  it('the pointer is a thing the bird sees: a fast pass right over its head startles it; one far off or in another room does not', () => {
    // What the bird does about the pointer comes from its startle cells (tests/unit/near.test.ts);
    // here only that the bird lives what they do: the alarm, the stress, and calming down again.
    const sim = newSim();
    sim.advanceSim(10 * 3600, { coarse: true });
    // Wait until the bird stands still on a surface.
    for (let i = 0; i < 2000 && sim.snapshot().bird.mode === 'flying'; i++) sim.advanceSim(0.5);
    const startles0 = sim.getStats().startles;
    pointerPass(sim, 'main', 2, 3000);
    pointerPass(sim, 'other', 0.1, 3000);
    expect(sim.getStats().startles).toBe(startles0);
    expect(sim.snapshot().behaviour.id).not.toBe('startle');
    const stress0 = sim.getState().bio.stress;
    const close = pointerPass(sim, 'main', 0.1, 900);
    expect(sim.getStats().startles).toBeGreaterThan(startles0);
    expect(close.sawStartle).toBe(true);
    expect(sim.getState().bio.stress).toBeGreaterThan(stress0);
    expect(close.events.some((e) => e.type === 'vocal' && e.kind === 'alarm')).toBe(true);
    // The bird calms down and returns to its own business by itself.
    sim.advanceSim(120);
    expect(sim.snapshot().behaviour.id).not.toBe('startle');
    expect(sim.command({ type: 'pointer', room: 'main', x: Number.NaN, y: 0, speedDipS: 0 }).ok).toBe(false);
  });

  it('vocal events carry a kind, a duration, a loudness and an integer seed', () => {
    const sim = newSim();
    sim.advanceSim(7 * 3600, { coarse: true });
    const kinds: VocalKind[] = ['contactCall', 'whistle', 'squawk', 'chatter', 'beakGrind', 'alarm'];
    // The bird's own sounds come from its brain, which is lived through only while it lives in front
    // of someone (command `live`, 16 Dec 2026): an hour of that after lights-on, then the rest of the
    // day and the evening caught up without anyone there.
    sim.command({ type: 'live', on: true });
    const events = sim.advanceSim(3600);
    sim.command({ type: 'live', on: false });
    events.push(...sim.advanceSim(14 * 3600, { coarse: true }));
    const vocals = events.filter((e) => e.type === 'vocal');
    expect(vocals.length).toBeGreaterThan(10);
    for (const e of vocals) {
      if (e.type !== 'vocal') continue;
      expect(kinds).toContain(e.kind);
      expect(e.durationS).toBeGreaterThan(0);
      expect(e.loudness).toBeGreaterThan(0);
      expect(e.loudness).toBeLessThanOrEqual(1);
      expect(Number.isInteger(e.seed)).toBe(true);
    }
    // Settling for the night is announced by beak grinding.
    expect(vocals.some((e) => e.type === 'vocal' && e.kind === 'beakGrind')).toBe(true);
  });

  it('senses are off unless the shell switches them on, and percept state is part of the save', () => {
    const sim = newSim();
    expect(sim.snapshot().senses).toEqual({ camera: false, microphone: false });
    sim.command({ type: 'setSenses', microphone: true });
    expect(sim.snapshot().senses).toEqual({ camera: false, microphone: true });
    expect((sim.getState().behaviour as BehaviourState).senses.microphone).toBe(true);
  });
});
