/**
 * The decision circuit of the neural brain: which action channel wins for which state of the
 * body, what the reward cells do, what the synapses learn, and the bird that lives by it.
 *
 * The bands in these tests were set after measuring; the measured values are printed at the end
 * of the run and recorded in docs/TEST-SONUCLARI.md.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { wakeThreshold } from '../../src/core/bio/sleep';
import { CHANNELS, DecisionCircuit } from '../../src/core/neuro/decide';
import type { Channel, DecisionTraits, DriveSignals, Taste } from '../../src/core/neuro/decide';
import { DECISION_PARAMS } from '../../src/core/neuro/decideParams';
import { BEHAVIOUR_PARAMS } from '../../src/core/behaviour/paramDefs';
import { P } from '../../src/core/params';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS, runOwnerDays } from '../../scripts/sim-cli';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const TRAITS: DecisionTraits = { foodMotivation: 1, exploration: 1, boldness: 1, impulsivity: 0.5 };
/** A content bird in daylight: nothing presses. */
const CALM: DriveSignals = {
  hunger: 0.1,
  satiety: 0.2,
  thirst: 0.1,
  sleepPropensity: 0.3,
  darkness: 0,
  fatigue: 0.03,
  lethargy: 0,
  curiosity: 0.05,
  stress: 0.1,
  plumageNeed: 0.15,
  foodMissing: 0,
  waterMissing: 0,
  arousal: 0,
};
const BRAINS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
const TEN_MIN_MS = 600_000;

interface Tally {
  /** Share of the moments in which each channel fired most / won clearly; `none`: nobody did. */
  lead: Record<string, number>;
  clear: Record<string, number>;
}

/**
 * Asks every brain at `moments` moments ten minutes apart (so that one moment says nothing about
 * the next) and tallies the answers. Between the moments nothing runs, so no channel tires.
 */
function ask(s: Partial<DriveSignals>, running: Channel | null, sustain: boolean, traits = TRAITS, moments = 40): Tally {
  const lead: Record<string, number> = {};
  const clear: Record<string, number> = {};
  const n = BRAINS.length * moments;
  for (const seed of BRAINS) {
    const c = new DecisionCircuit(seed, traits, null);
    for (let i = 0; i < moments; i++) {
      c.decide({ ...CALM, ...s }, null, false, i * TEN_MIN_MS - 1);
      const won = c.decide({ ...CALM, ...s }, running, sustain, i * TEN_MIN_MS);
      const l = c.leader ?? 'none';
      lead[l] = (lead[l] ?? 0) + 1 / n;
      clear[won ?? 'none'] = (clear[won ?? 'none'] ?? 0) + 1 / n;
    }
  }
  return { lead, clear };
}
/**
 * What the motor programs ask after every swallow, after every sip and every minute of sleep
 * (Brain.holds): the share of the moments in which the action in progress is over, because its
 * own channel has fallen silent or another channel clearly beats it. The action has gone on for
 * `ranS` seconds, so its channel is as tired as it would be in the bird. `sense`: mean firing of
 * every group of sense cells at those moments.
 */
function over(s: Partial<DriveSignals>, running: Channel, taste: Taste | null, ranS: number, moments = 25): { over: number; sense: Record<string, number> } {
  const sense: Record<string, number> = {};
  const state = { ...CALM, ...s };
  const n = BRAINS.length * moments;
  let ended = 0;
  for (const seed of BRAINS) {
    const c = new DecisionCircuit(seed, TRAITS, null);
    for (let i = 0; i < moments; i++) {
      const t = (i + 1) * (ranS * 1000 + TEN_MIN_MS);
      c.decide(state, null, false, t - ranS * 1000 - 1);
      c.decide(state, running, true, t - 1, taste);
      const won = c.decide(state, running, true, t, taste);
      if ((won !== null && won !== running) || !c.active(running)) ended += 1;
      for (const x of c.readout().senses) sense[x.key] = (sense[x.key] ?? 0) + x.firing / n;
    }
  }
  return { over: ended / n, sense };
}
const share = (r: Record<string, number>, ...keys: string[]): number => keys.reduce((a, k) => a + (r[k] ?? 0), 0);
const pct = (r: Record<string, number>): string =>
  Object.entries(r)
    .sort((a, b) => b[1] - a[1])
    .map(([k, x]) => `${k} ${Math.round(100 * x)}%`)
    .join(', ');

describe('decision circuit: the anatomy', () => {
  it('has one group of cells per body signal, one per action channel, inhibitory cells and reward cells', () => {
    const c = new DecisionCircuit(1, TRAITS, null);
    const r = c.readout();
    // 17 groups of sense cells the circuit began with, three that end what the bird is doing:
    // crop stretch cells (FUL), wake cells (WAK) and quench cells (QUE), and one that fires
    // while another bird is in sight (BRD; see tests/unit/place.test.ts).
    // Since 11 Dec 2026 also the surprise cells (PE), as many as the reward cells.
    // Since 16 Dec 2026 two that fire while food (YEMG) or water (SUG) is seen (tests/unit/foreignBowl.test.ts).
    // Since the evening of 16 Dec 2026 two groups of need cells (ARC, SFO) that set the gain of YEMG and SUG.
    // Since the night of 16 Dec 2026 one group of wariness cells (YNK; tests/unit/novelThing.test.ts).
    // Since 23 Dec 2026 one group that fires with the cells of the place the bird is in (YER; the
    // last of the senses, see tests/unit/place.test.ts).
    expect(r.cells).toBe((17 + 3 + 1 + 2 + 2 + 1 + 1) * P('dec.senseCells') + CHANNELS.length * P('dec.channelCells') + P('dec.inhCells') + 2 * P('dec.daCells'));
    expect(r.senses.map((s) => s.key).slice(-7)).toEqual(['FUL', 'WAK', 'QUE', 'BRD', 'YEMG', 'SUG', 'YER']);
    expect(r.synapses).toBeGreaterThan(1000);
    expect(r.channels).toHaveLength(CHANNELS.length);
    expect(r.gain).toBe(1);
    const other = new DecisionCircuit(2, TRAITS, null);
    // One seed is one individual brain: the wiring differs.
    expect(canonicalJson(other.exportState().weights)).not.toBe(canonicalJson(c.exportState().weights));
    measured.push(`decision circuit: ${r.cells} cells; synapses seed 1: ${r.synapses}, seed 2: ${other.readout().synapses}`);
  });

  it('every parameter of the circuit is a marked assumption with a Turkish explanation', () => {
    expect(DECISION_PARAMS.length).toBeGreaterThan(50);
    for (const p of DECISION_PARAMS) {
      expect(p.status, p.key).toBe('V');
      expect(p.meaning.length, p.key).toBeGreaterThan(15);
    }
  });
});

describe('decision circuit: which channel wins', () => {
  it('with nothing pressing a free bird watches, preens or rests, and never eats, drinks, sleeps or explores', () => {
    const t = ask({}, null, false);
    measured.push(`free, nothing pressing (plumage need 0.15): ${pct(t.lead)}`);
    expect(share(t.lead, 'eat', 'drink', 'sleep', 'explore')).toBe(0);
    expect(share(t.lead, 'perchIdle')).toBeGreaterThan(0.15);
    // With the plumage a little more ruffled, as it is through most of a bird's day, all three take turns.
    const usual = ask({ plumageNeed: 0.22 }, null, false);
    measured.push(`free, nothing pressing (plumage need 0.22): ${pct(usual.lead)}`);
    expect(share(usual.lead, 'eat', 'drink', 'sleep', 'explore')).toBe(0);
    for (const k of ['perchIdle', 'preen', 'rest']) expect(share(usual.lead, k), k).toBeGreaterThan(0.02);
  });

  it('an action in progress holds its channel: small differences do not make the bird switch', () => {
    for (const running of ['perchIdle', 'preen', 'rest'] as const) {
      const t = ask({}, running, true);
      const switched = 1 - share(t.clear, running, 'none');
      expect(switched, running).toBeLessThan(0.1);
      measured.push(`${running} in progress, nothing pressing: switched in ${(100 * switched).toFixed(1)}% of the moments`);
    }
  });

  it('hunger sends it to eat; a full crop or a cup it found empty holds it back', () => {
    const below = ask({ hunger: P('eat.startHunger') - 0.02 }, 'perchIdle', true);
    const hungry = ask({ hunger: 0.6, satiety: 0.1 }, 'perchIdle', true);
    const full = ask({ hunger: 0.6, satiety: 0.7 }, 'perchIdle', true);
    const empty = ask({ hunger: 0.6, satiety: 0.1, foodMissing: 1 }, 'perchIdle', true);
    expect(share(below.lead, 'eat')).toBe(0);
    expect(share(hungry.clear, 'eat')).toBeGreaterThan(0.97);
    expect(share(full.lead, 'eat')).toBe(0);
    expect(share(empty.lead, 'eat')).toBe(0);
    const curve = [0.2, 0.25, 0.3, 0.35, 0.4].map((h) => `${h}: ${Math.round(100 * share(ask({ hunger: h }, 'perchIdle', true).clear, 'eat'))}%`);
    measured.push(`leaves watching to eat, by hunger (satiety 0.2): ${curve.join(', ')}`);
  });

  it('thirst sends it to drink; between a hungry and a thirsty need one of the two wins', () => {
    expect(share(ask({ thirst: P('drink.startThirst') - 0.02 }, 'preen', true).lead, 'drink')).toBe(0);
    expect(share(ask({ thirst: 0.5 }, 'preen', true).clear, 'drink')).toBeGreaterThan(0.97);
    expect(share(ask({ thirst: 0.5, waterMissing: 1 }, 'preen', true).lead, 'drink')).toBe(0);
    const both = ask({ hunger: 0.7, thirst: 0.6 }, 'perchIdle', true);
    expect(share(both.lead, 'eat', 'drink')).toBeGreaterThan(0.99);
    measured.push(`hungry 0.7 and thirsty 0.6: ${pct(both.lead)}`);
  });

  it('sleep pressure past the onset level wins over everything; below it the bird never goes to sleep', () => {
    const onset = P('sleep.onsetPropensity');
    const day = ask({ sleepPropensity: onset - 0.02, darkness: 0.3 }, 'rest', true);
    const night = ask({ sleepPropensity: onset + 0.15, darkness: 1, hunger: 0.6, thirst: 0.9 }, null, false);
    expect(share(day.lead, 'sleep')).toBe(0);
    expect(share(night.clear, 'sleep')).toBeGreaterThan(0.99);
    const curve = [0, 0.02, 0.04, 0.06].map((d) => `+${d}: ${Math.round(100 * share(ask({ sleepPropensity: onset + d, darkness: 0.5 }, 'rest', true).clear, 'sleep'))}%`);
    measured.push(`leaves resting to sleep, by sleep propensity above onset: ${curve.join(', ')}`);
  });

  it('curiosity sends it exploring in the light, not in the dark, not when tired out, less when stressed', () => {
    const dull = ask({ curiosity: 0.1 }, null, false);
    const keen = ask({ curiosity: 0.45 }, null, false);
    const dark = ask({ curiosity: 0.45, darkness: 0.6 }, null, false);
    const spent = ask({ curiosity: 0.45, fatigue: P('fatigue.restThreshold') }, null, false);
    const tense = ask({ curiosity: 0.45, stress: 0.8 }, null, false);
    expect(share(dull.lead, 'explore')).toBe(0);
    expect(share(keen.lead, 'explore')).toBeGreaterThan(0.5);
    expect(share(dark.lead, 'explore')).toBe(0);
    expect(share(spent.lead, 'explore')).toBe(0);
    expect(share(tense.lead, 'explore')).toBeLessThan(0.5 * share(keen.lead, 'explore'));
    measured.push(`explores when free, curiosity 0.45: ${Math.round(100 * share(keen.lead, 'explore'))}% (stressed ${Math.round(100 * share(tense.lead, 'explore'))}%, dark 0%, tired out 0%)`);
  });

  it('a bird that is unwell rests instead of preening or exploring; darkness and aching muscles also make it rest', () => {
    const well = ask({ curiosity: 0.3 }, null, false);
    const ill = ask({ curiosity: 0.3, lethargy: 0.8 }, null, false);
    expect(share(ill.lead, 'rest')).toBeGreaterThan(0.97);
    expect(share(ill.lead, 'preen', 'explore')).toBe(0);
    expect(share(well.lead, 'rest')).toBeLessThan(0.4);
    expect(share(ask({ darkness: 1 }, null, false).lead, 'rest')).toBeGreaterThan(0.9);
    expect(share(ask({ fatigue: 0.85 }, null, false).lead, 'rest')).toBeGreaterThan(0.9);
    measured.push(`rests when free: well ${Math.round(100 * share(well.lead, 'rest'))}%, lethargy 0.8 ${Math.round(100 * share(ill.lead, 'rest'))}%`);
  });

  it('ruffled plumage makes it preen more, a full crop too; arousal makes it watch', () => {
    const neat = share(ask({ plumageNeed: 0.1 }, null, false).lead, 'preen');
    const ruffled = share(ask({ plumageNeed: 0.5 }, null, false).lead, 'preen');
    const fed = share(ask({ plumageNeed: 0.1, satiety: 0.9 }, null, false).lead, 'preen');
    const calm = share(ask({ plumageNeed: 0.5 }, null, false).lead, 'perchIdle');
    const alert = share(ask({ plumageNeed: 0.5, arousal: 0.6 }, null, false).lead, 'perchIdle');
    expect(ruffled).toBeGreaterThan(neat + 0.2);
    expect(fed).toBeGreaterThan(neat);
    expect(alert).toBeGreaterThan(calm + 0.2);
    measured.push(`preens when free: plumage need 0.1 ${Math.round(100 * neat)}%, 0.5 ${Math.round(100 * ruffled)}%, 0.1 after a meal ${Math.round(100 * fed)}%; watches (plumage need 0.5): calm ${Math.round(100 * calm)}%, aroused ${Math.round(100 * alert)}%`);
  });

  it('individuals differ by their wiring: a keen explorer explores more, a glutton leaves for food earlier', () => {
    const timid = share(ask({ curiosity: 0.35 }, null, false, { ...TRAITS, exploration: 0.7, boldness: 0.7 }).lead, 'explore');
    const bold = share(ask({ curiosity: 0.35 }, null, false, { ...TRAITS, exploration: 1.3, boldness: 1.3 }).lead, 'explore');
    const picky = share(ask({ hunger: 0.27 }, 'perchIdle', true, { ...TRAITS, foodMotivation: 0.7 }).clear, 'eat');
    const glutton = share(ask({ hunger: 0.27 }, 'perchIdle', true, { ...TRAITS, foodMotivation: 1.3 }).clear, 'eat');
    expect(bold).toBeGreaterThan(timid + 0.2);
    expect(glutton).toBeGreaterThan(picky + 0.2);
    measured.push(`traits: explores at curiosity 0.35 timid ${Math.round(100 * timid)}%, bold ${Math.round(100 * bold)}%; leaves to eat at hunger 0.27 picky ${Math.round(100 * picky)}%, glutton ${Math.round(100 * glutton)}%`);
  });

  it('a channel whose action has gone on for long is less likely to win again than a rested one', () => {
    let rested = 0;
    let tired = 0;
    for (const seed of BRAINS) {
      const a = new DecisionCircuit(seed, TRAITS, null);
      const b = new DecisionCircuit(seed, TRAITS, null);
      for (let i = 0; i < 20; i++) {
        // Brain b has been preening for the last forty minutes each time it is asked; brain a has not.
        const t0 = i * 7_200_000;
        a.decide(CALM, null, false, t0);
        b.decide(CALM, null, false, t0);
        b.decide(CALM, 'preen', true, t0 + 6000);
        a.decide(CALM, null, false, t0 + 2_400_000);
        b.decide(CALM, 'preen', false, t0 + 2_400_000);
        if (a.leader === 'preen') rested += 1;
        if (b.leader === 'preen') tired += 1;
      }
    }
    expect(tired).toBeLessThan(0.6 * rested);
    measured.push(`chooses to preen again: rested ${rested}/240, after 40 min of preening ${tired}/240`);
  });
});

describe('decision circuit: ending what it does', () => {
  const pc = (x: number): string => `${Math.round(100 * x)}%`;

  it('a meal goes on while the bird tastes food and ends when the crop stretch cells silence the eating channel; a hungrier bird fills its crop further', () => {
    const MEAL_S = 240;
    const full = P('eat.stopSatiety') + 0.02;
    const eating = (satiety: number, hunger: number, taste: Taste | null = 'food'): { over: number; sense: Record<string, number> } => over({ satiety, hunger }, 'eat', taste, MEAL_S);
    for (const hunger of [0.1, 0.3, 0.6]) {
      expect(eating(0.7, hunger).over, `satiety 0.7, hunger ${hunger}`).toBeLessThan(0.02);
      expect(eating(full, hunger).over, `crop full, hunger ${hunger}`).toBeGreaterThan(0.95);
    }
    // In between, the hungrier bird eats on where the sated one stops.
    expect(eating(0.92, 0.1).over).toBeGreaterThan(eating(0.92, 0.6).over + 0.5);
    // The stretch cells are silent through most of the meal and fire fully at the end of it.
    expect(eating(0.85, 0.3).sense.FUL).toBe(0);
    expect(eating(full, 0.3).sense.FUL).toBeGreaterThan(0.9);
    // It is the taste of the last bite that carries the meal on: without it the same bird stops.
    expect(eating(0.7, 0.3, null).over).toBeGreaterThan(0.9);
    for (const hunger of [0.1, 0.3, 0.6]) {
      measured.push(`meal over after a swallow, hunger ${hunger}, by satiety: ${[0.7, 0.88, 0.9, 0.92, 0.94, 0.96].map((x) => `${x}: ${pc(eating(x, hunger).over)}`).join(', ')}`);
    }
    measured.push(`meal over without the taste of the last bite (satiety 0.7, hunger 0.3): ${pc(eating(0.7, 0.3, null).over)}; stretch cells at satiety 0.85 / 0.9 / ${full}: ${[0.85, 0.9, full].map((x) => (eating(x, 0.3).sense.FUL ?? 0).toFixed(2)).join(' / ')}`);
  });

  it('drinking goes on after the thirst cells have fallen silent and ends when the quench cells silence the drinking channel', () => {
    const drinking = (thirst: number, hunger = 0.1): { over: number; sense: Record<string, number> } => over({ thirst, hunger }, 'drink', 'water', 30);
    for (const thirst of [0.25, 0.15, 0.06]) {
      const r = drinking(thirst);
      expect(r.over, `thirst ${thirst}`).toBeLessThan(0.02);
      expect(r.sense.THI, `thirst ${thirst}`).toBe(0);
      expect(r.sense.QUE, `thirst ${thirst}`).toBe(0);
    }
    const quenched = drinking(P('drink.stopThirst'));
    expect(quenched.over).toBeGreaterThan(0.95);
    expect(quenched.sense.QUE).toBeGreaterThan(0.8);
    // The same thirst that keeps a drinking bird at the cup does not send a bird to it.
    expect(share(ask({ thirst: 0.2 }, 'perchIdle', true).lead, 'drink')).toBe(0);
    measured.push(
      `drinking over after a sip, by thirst: ${[0.25, 0.15, 0.06, 0.04, 0.03, 0.02, 0.01].map((x) => `${x}: ${pc(drinking(x).over)}`).join(', ')}; ` +
        `quench cells at thirst 0.04 / 0.03 / 0.02: ${[0.04, 0.03, 0.02].map((x) => (drinking(x).sense.QUE ?? 0).toFixed(2)).join(' / ')}; ` +
        `a hungry bird (hunger 0.6) leaves the water at thirst 0.35 / 0.25 / 0.15: ${[0.35, 0.25, 0.15].map((x) => pc(drinking(x, 0.6).over)).join(' / ')}`,
    );
  });

  it('a sleeping bird wakes in the light once it has slept enough, earlier when it is hungry, and not in the dark even when it is ill', () => {
    const NIGHT_S = 9 * 3600;
    const asleep = (s: Partial<DriveSignals>): { over: number; sense: Record<string, number> } => over(s, 'sleep', null, NIGHT_S, 15);
    const light = wakeThreshold(0);
    // In the dark nothing ends the night: not hunger, not thirst, not an ill bird's urge to rest.
    for (const sleepPropensity of [0.9, 0.6, 0.4]) {
      expect(asleep({ sleepPropensity, darkness: 1, hunger: 0.9, thirst: 1 }).over, `dark, propensity ${sleepPropensity}`).toBe(0);
      expect(asleep({ sleepPropensity, darkness: 1, hunger: 1, thirst: 1, satiety: 0, lethargy: 1 }).over, `dark and ill, propensity ${sleepPropensity}`).toBe(0);
    }
    // In the light the wake cells end it once the sleep pressure is spent.
    const slept = asleep({ sleepPropensity: light - 0.1, darkness: 0 });
    const sleepy = asleep({ sleepPropensity: light + 0.1, darkness: 0 });
    expect(slept.over).toBeGreaterThan(0.95);
    expect(slept.sense.WAK).toBeGreaterThan(0.3);
    expect(sleepy.over).toBeLessThan(0.02);
    expect(sleepy.sense.WAK).toBe(0);
    // Hunger wakes the bird earlier in the light, but not while it is still very sleepy.
    expect(asleep({ sleepPropensity: light + 0.1, darkness: 0, hunger: 0.6 }).over).toBeGreaterThan(0.95);
    expect(asleep({ sleepPropensity: P('sleep.onsetPropensity') + 0.05, darkness: 0, hunger: 0.6 }).over).toBeLessThan(0.02);
    const row = (darkness: number, hunger: number): string => [0.7, 0.55, 0.45, 0.4, 0.35, 0.25].map((x) => `${x}: ${pc(asleep({ sleepPropensity: x, darkness, hunger }).over)}`).join(', ');
    measured.push(`night over (asleep 9 h), by sleep propensity, light: ${row(0, 0.1)}\n  the same, hungry (0.6): ${row(0, 0.6)}\n  dawn (darkness 0.3): ${row(0.3, 0.1)}\n  dawn, hungry: ${row(0.3, 0.6)}\n  dark: ${row(1, 0.6)}`);
    measured.push(`night over in the dark with a lasting noise (arousal 0.8), propensity 0.6: ${pc(asleep({ sleepPropensity: 0.6, darkness: 1, arousal: 0.8 }).over)}`);
  });
});

describe('decision circuit: how long a quiet action lasts', () => {
  const EVERY_S = P('dec.everyS');
  const at = (xs: number[], q: number): number => xs[Math.min(xs.length - 1, Math.floor(q * xs.length))] as number;
  const span = (xs: number[]): string => `median ${(at(xs, 0.5) / 60).toFixed(1)} min (a tenth under ${(at(xs, 0.1) / 60).toFixed(1)}, a tenth over ${(at(xs, 0.9) / 60).toFixed(1)})`;

  /**
   * What the programs of watching, preening and resting do from the start of the action
   * (Brain.holds at every question to the circuit): seconds until the channel lets go, silent or
   * clearly beaten by another. Four spells per brain, three hours apart, so that every channel is
   * rested again; a spell that still holds after `capS` is cut there.
   */
  function lasts(s: Partial<DriveSignals>, running: Channel, everyS = EVERY_S, capS = 7200): number[] {
    const state = { ...CALM, ...s };
    const out: number[] = [];
    for (const seed of BRAINS) {
      const c = new DecisionCircuit(seed, TRAITS, null);
      for (let i = 0; i < 4; i++) {
        const t0 = i * 10_800_000;
        c.decide(state, null, false, t0);
        let ranS = 0;
        for (;;) {
          ranS += everyS;
          const won = c.decide(state, running, true, t0 + ranS * 1000);
          if ((won !== null && won !== running) || !c.active(running) || ranS >= capS) break;
        }
        out.push(ranS);
      }
    }
    return out.sort((a, b) => a - b);
  }

  it('none of the quiet programs draws a length any more: the parameters that set one are gone', () => {
    const keys = new Set(BEHAVIOUR_PARAMS.map((d) => d.key));
    for (const gone of ['idle.minS', 'idle.maxS', 'rest.minS', 'rest.maxS', 'ill.restLengthGain', 'preen.minStrokes', 'preen.maxStrokes', 'explore.chainProb', 'idle.returnToPerchProb']) {
      expect(keys.has(gone), gone).toBe(false);
    }
    // What is left says how an action is done and how early it may be left, not how long it lasts.
    for (const kept of ['idle.minDwellS', 'rest.minDwellS', 'rest.stirS', 'preen.minDwellS', 'explore.minDwellS']) expect(keys.has(kept), kept).toBe(true);
  });

  it('with nothing pressing the channel of watching, preening or resting holds for minutes, then tires and lets go, each time after another while', () => {
    const watch = lasts({}, 'perchIdle');
    const preen = lasts({ plumageNeed: 0.22 }, 'preen');
    const rest = lasts({}, 'rest');
    for (const [name, xs] of [['watching', watch], ['preening', preen], ['resting', rest]] as const) {
      // Minutes, not the seconds of one look or one stroke, and not without end.
      expect(at(xs, 0.5), name).toBeGreaterThan(120);
      expect(at(xs, 0.9), name).toBeLessThan(3600);
      // Not one length: the longer spells are well over the shorter ones.
      expect(at(xs, 0.9), name).toBeGreaterThan(1.3 * at(xs, 0.1));
    }
    measured.push(`quiet action in progress, nothing pressing, asked every ${EVERY_S} s until its channel lets go (48 spells): watching ${span(watch)}; preening ${span(preen)}; resting ${span(rest)}`);
  });

  it('how often the circuit is asked moves these lengths only a little', () => {
    const med = (everyS: number): number => at(lasts({}, 'perchIdle', everyS), 0.5);
    const fast = med(2);
    const usual = med(EVERY_S);
    const slow = med(24);
    expect(fast).toBeGreaterThan(0.5 * usual);
    expect(slow).toBeLessThan(2 * usual);
    measured.push(`watching in progress, nothing pressing, median until the channel lets go: asked every 2 s ${(fast / 60).toFixed(1)} min, every ${EVERY_S} s ${(usual / 60).toFixed(1)} min, every 24 s ${(slow / 60).toFixed(1)} min`);
  });

  it('what the action is for keeps it going: ruffled plumage a longer preening, an unwell bird a rest that does not end by itself', () => {
    const groomed = lasts({ plumageNeed: 0.1 }, 'preen');
    const ruffled = lasts({ plumageNeed: 0.5 }, 'preen');
    expect(at(ruffled, 0.5)).toBeGreaterThan(1.5 * at(groomed, 0.5));
    const well = lasts({}, 'rest');
    const ill = lasts({ lethargy: 0.8 }, 'rest');
    // The cells that signal illness hold the rest channel up (no multiplier on a drawn length).
    expect(at(ill, 0.1)).toBeGreaterThan(4 * at(well, 0.5));
    measured.push(
      `preening until the channel lets go: plumage need 0.1 ${span(groomed)}; 0.5 ${span(ruffled)}\n` +
        `resting until the channel lets go: well ${span(well)}; lethargy 0.8 ${span(ill)} (cut at 120 min)`,
    );
  });

  it('exploring goes on to another place while the curiosity cells fire; once they are silent its channel lets go within a few questions', () => {
    // Each place uses up part of the curiosity (explore.curiosityUse); the program asks after the last look
    // of a place and, while it looks about, at every question to the circuit.
    const use = 1 - P('explore.curiosityUse');
    const levels = [0.45, 0.45 * use, 0.45 * use * use, 0];
    const early = levels.map((curiosity) => over({ curiosity }, 'explore', null, 30).over);
    const late = levels.map((curiosity) => over({ curiosity }, 'explore', null, 180).over);
    // Fresh curiosity and what one place leaves of it: the channel holds.
    expect(early[0] as number).toBeLessThan(0.1);
    expect(early[1] as number).toBeLessThan(0.2);
    // What two places leave no longer makes the curiosity cells fire: the channel has only its own
    // persistence left, and that gives way the longer the exploring has gone on.
    expect(early[2] as number).toBeGreaterThan(0.3);
    expect(late[2] as number).toBeGreaterThan(0.7);
    expect(Math.abs((early[2] as number) - (early[3] as number))).toBeLessThan(0.1);
    const row = (xs: number[]): string => levels.map((x, i) => `${x.toFixed(2)}: ${Math.round(100 * (xs[i] as number))}%`).join(', ');
    measured.push(`exploring over when asked, by curiosity left (fresh, after one place, after two, none), 30 s into it: ${row(early)}; 180 s into it: ${row(late)}`);
  });
});

describe('decision circuit: reward and learning', () => {
  const HUNGRY: DriveSignals = { ...CALM, hunger: 0.7, satiety: 0.1 };

  it('a taste makes the reward cells burst, more so the greater the need; an empty cup makes them pause', () => {
    const c = new DecisionCircuit(1, TRAITS, null);
    const starving = c.outcome('food', { ...CALM, hunger: 0.9 }, 'eat', 0);
    const peckish = c.outcome('food', { ...CALM, hunger: 0.2 }, 'eat', 1000);
    const sip = c.outcome('water', { ...CALM, thirst: 0.6 }, 'drink', 2000);
    const nothing = c.outcome('noFood', HUNGRY, 'eat', 3000);
    expect(starving).toBeGreaterThan(peckish);
    expect(peckish).toBeGreaterThan(0);
    expect(sip).toBeGreaterThan(0);
    expect(nothing).toBeLessThan(-0.9);
    measured.push(`reward signal (relative to resting discharge): bite at hunger 0.9 ${starving.toFixed(2)}, at 0.2 ${peckish.toFixed(2)}, sip at thirst 0.6 ${sip.toFixed(2)}, empty cup ${nothing.toFixed(2)}`);
  });

  it('rewarded bites strengthen the synapses from hunger onto eating, empty cups weaken them, both within bounds', () => {
    const c = new DecisionCircuit(1, TRAITS, null);
    let t = 0;
    for (let i = 0; i < 40; i++) c.outcome('food', HUNGRY, 'eat', (t += 4000));
    const after40 = c.readout().gainEat;
    for (let i = 0; i < 2000; i++) c.outcome('food', HUNGRY, 'eat', (t += 4000));
    const top = c.readout().gainEat;
    // What was not active at the time has not changed: thirst was silent.
    expect(c.readout().gainDrink).toBeCloseTo(1, 6);
    for (let i = 0; i < 40; i++) c.outcome('noFood', HUNGRY, 'eat', (t += 4000));
    const after40Empty = c.readout().gainEat;
    for (let i = 0; i < 5000; i++) c.outcome('noFood', HUNGRY, 'eat', (t += 4000));
    const bottom = c.readout().gainEat;
    expect(after40).toBeGreaterThan(1.005);
    expect(top).toBeGreaterThan(after40);
    expect(top).toBeLessThanOrEqual(P('dec.learnMaxGain') + 1e-9);
    expect(after40Empty).toBeLessThan(top);
    expect(bottom).toBeGreaterThanOrEqual(P('dec.learnMinGain') - 1e-9);
    expect(bottom).toBeLessThan(1);
    measured.push(`hunger->eat synapses: after 40 bites x${after40.toFixed(4)}, after 2040 x${top.toFixed(4)}, then 40 empty cups x${after40Empty.toFixed(4)}, 5040 x${bottom.toFixed(4)}`);
  });

  it('what was learned fades back to the innate wiring when nothing renews it', () => {
    const c = new DecisionCircuit(1, TRAITS, null);
    let t = 0;
    for (let i = 0; i < 400; i++) c.outcome('food', HUNGRY, 'eat', (t += 4000));
    const learned = c.readout().gainEat;
    c.decide(CALM, null, false, t + P('dec.driftDays') * 86_400_000);
    const oneTau = c.readout().gainEat;
    c.decide(CALM, null, false, t + 10 * P('dec.driftDays') * 86_400_000);
    const late = c.readout().gainEat;
    expect((oneTau - 1) / (learned - 1)).toBeCloseTo(Math.exp(-1), 2);
    expect(late).toBeCloseTo(1, 3);
    measured.push(`learned x${learned.toFixed(4)}; ${P('dec.driftDays')} days later x${oneTau.toFixed(4)}; ${10 * P('dec.driftDays')} days later x${late.toFixed(4)}`);
  });

  it('a stronger synapse does change the choice: after many rewarded meals the bird leaves for food at a lower hunger', () => {
    let naive = 0;
    let fed = 0;
    for (const seed of BRAINS) {
      const a = new DecisionCircuit(seed, TRAITS, null);
      const b = new DecisionCircuit(seed, TRAITS, null);
      for (let i = 0; i < 3000; i++) b.outcome('food', HUNGRY, 'eat', i * 4000 - 20_000_000);
      for (let i = 0; i < 40; i++) {
        a.decide({ ...CALM, hunger: 0.27 }, null, false, i * TEN_MIN_MS - 1);
        b.decide({ ...CALM, hunger: 0.27 }, null, false, i * TEN_MIN_MS - 1);
        if (a.decide({ ...CALM, hunger: 0.27 }, 'perchIdle', true, i * TEN_MIN_MS) === 'eat') naive += 1;
        if (b.decide({ ...CALM, hunger: 0.27 }, 'perchIdle', true, i * TEN_MIN_MS) === 'eat') fed += 1;
      }
    }
    expect(fed).toBeGreaterThan(naive);
    measured.push(`leaves watching to eat at hunger 0.27: naive ${naive}/480, after 3000 rewarded bites ${fed}/480`);
  });
});

describe('decision circuit: determinism and save', () => {
  const walk = (c: DecisionCircuit, from: number, n: number): string => {
    const out: string[] = [];
    for (let i = from; i < from + n; i++) {
      const s: DriveSignals = { ...CALM, hunger: 0.15 + 0.1 * (i % 5), thirst: 0.1 + 0.07 * (i % 7), curiosity: 0.1 * (i % 4) };
      out.push(c.decide(s, i % 3 === 0 ? 'perchIdle' : null, i % 3 === 0, i * 6000) ?? '-', c.leader ?? '-');
      if (i % 11 === 0) c.outcome('food', s, 'eat', i * 6000 + 1);
    }
    return out.join(' ');
  };

  it('the same seed and the same history give the same choices; another seed gives another bird', () => {
    expect(walk(new DecisionCircuit(5, TRAITS, null), 0, 300)).toBe(walk(new DecisionCircuit(5, TRAITS, null), 0, 300));
    expect(walk(new DecisionCircuit(5, TRAITS, null), 0, 300)).not.toBe(walk(new DecisionCircuit(6, TRAITS, null), 0, 300));
  });

  it('a saved circuit goes on exactly where it stopped, and a save that does not fit is refused', () => {
    const whole = new DecisionCircuit(5, TRAITS, null);
    const first = walk(whole, 0, 150);
    const second = walk(whole, 150, 150);
    const half = new DecisionCircuit(5, TRAITS, null);
    expect(walk(half, 0, 150)).toBe(first);
    const saved = JSON.parse(JSON.stringify(half.exportState()));
    const resumed = new DecisionCircuit(5, TRAITS, saved);
    expect(walk(resumed, 150, 150)).toBe(second);
    expect(resumed.readout().gainEat).toBeCloseTo(whole.readout().gainEat, 12);
    // Another individual's weights do not fit this wiring: the circuit starts as wired.
    const stranger = new DecisionCircuit(6, TRAITS, saved);
    expect(stranger.readout().gain).toBe(1);
    measured.push(`saved decision state: ${JSON.stringify(saved).length} characters`);
  });

  /** The groups of cells and the learning projections the circuit had before the later cells were added. */
  const EARLIER_CELLS = ['HUN', 'SAT', 'THI', 'SLP', 'DRK', 'FAT', 'ILL', 'CUR', 'STR', 'PLU', 'NOF', 'NOW', 'ARO', 'TF', 'TW', 'OF', 'OW', 'ACT', 'GI', 'DA'];
  // ACT>PE (and its silent contacts ACT>PE+): the surprise cells' learned expectation, added 11 Dec 2026.
  // NOF>ACT- and NOW>ACT- were wired from the start but fixed; since 17 Dec 2026 they learn, so a save holds their weights too.
  // YER>ACT: the cells of the place the bird is in, added 23 Dec 2026, wired after every older synapse.
  const LATER_PROJECTIONS = ['FUL>ACT', 'WAK>ACT', 'QUE>ACT', 'BRD>ACT', 'YEMG>ACT', 'SUG>ACT', 'YER>ACT', 'ACT>PE', 'ACT>PE+', 'NOF>ACT-', 'NOW>ACT-'];
  /** The later cells a living bird already had when the cells that see another bird (BRD) were added. */
  const BEFORE_BRD = ['FUL', 'WAK', 'QUE'];
  const fingerprint = (xs: number[]): string => {
    let h = 0x811c9dc5;
    for (const x of xs) for (const ch of `${String(x)};`) h = Math.imul(h ^ ch.charCodeAt(0), 0x01000193) >>> 0;
    return h.toString(16).padStart(8, '0');
  };

  it('the later cells left every earlier cell and every earlier synapse of a brain as it was', () => {
    // Recorded when the crop stretch, wake and quench cells were added, from a circuit without
    // them: [learning synapses of the 13 earlier projections, thresholds of the 154 earlier cells].
    // A brain that is already living must keep these; a change here rewires every living bird.
    const RECORDED: Record<number, [string, string]> = {
      1: ['38f7bea3', 'd770ed33'],
      5: ['0609eb9c', '09814b2f'],
      51: ['96f1700b', '867a9aa4'],
    };
    for (const [seed, [synapses, thresholds]] of Object.entries(RECORDED)) {
      const c = new DecisionCircuit(Number(seed), TRAITS, null);
      const weights = c.exportState().weights;
      const earlier = Object.keys(weights).filter((k) => !LATER_PROJECTIONS.includes(k)).sort();
      expect(earlier).toHaveLength(13);
      expect(fingerprint(earlier.flatMap((k) => weights[k] as number[])), `synapses, seed ${seed}`).toBe(synapses);
      const net = (c as unknown as { net: { bias: Float64Array; range(key: string): { start: number; n: number } } }).net;
      const bias: number[] = [];
      for (const key of EARLIER_CELLS) {
        const r = net.range(key);
        for (let i = 0; i < r.n; i++) bias.push(net.bias[r.start + i] as number);
      }
      expect(bias).toHaveLength(154);
      expect(fingerprint(bias), `thresholds, seed ${seed}`).toBe(thresholds);
    }
    // The same for the cells that were added before the last ones: recorded with the BRD cells
    // taken out of the source, and the same with them in.
    const RECORDED_LATER: Record<number, [string, string]> = {
      5: ['e050bad4', '04a19566'],
      51: ['3213154a', '272f0270'],
    };
    for (const [seed, [synapses, thresholds]] of Object.entries(RECORDED_LATER)) {
      const c = new DecisionCircuit(Number(seed), TRAITS, null);
      const weights = c.exportState().weights;
      expect(fingerprint(BEFORE_BRD.flatMap((k) => weights[`${k}>ACT`] as number[])), `later synapses, seed ${seed}`).toBe(synapses);
      const net = (c as unknown as { net: { bias: Float64Array; range(key: string): { start: number; n: number } } }).net;
      const bias: number[] = [];
      for (const key of BEFORE_BRD) {
        const r = net.range(key);
        for (let i = 0; i < r.n; i++) bias.push(net.bias[r.start + i] as number);
      }
      expect(fingerprint(bias), `later thresholds, seed ${seed}`).toBe(thresholds);
    }
  });

  it('a save from before the later cells existed keeps what the bird learned; the new cells start as wired', () => {
    const lived = new DecisionCircuit(5, TRAITS, null);
    walk(lived, 0, 150);
    for (let i = 0; i < 400; i++) lived.outcome('food', { ...CALM, hunger: 0.7, satiety: 0.1 }, 'eat', 1_000_000 + i * 4000);
    const full = JSON.parse(JSON.stringify(lived.exportState())) as ReturnType<DecisionCircuit['exportState']>;
    const older = JSON.parse(JSON.stringify(full)) as typeof full;
    for (const key of LATER_PROJECTIONS) delete older.weights[key];
    older.last.senses = older.last.senses.slice(0, 17);
    const resumed = new DecisionCircuit(5, TRAITS, older);
    const got = resumed.exportState();
    const wired = new DecisionCircuit(5, TRAITS, null).exportState().weights;
    expect(lived.readout().gainEat).toBeGreaterThan(1.005);
    expect(resumed.readout().gainEat).toBe(lived.readout().gainEat);
    expect(Object.keys(got.weights).sort()).toEqual(Object.keys(full.weights).sort());
    for (const key of Object.keys(full.weights)) {
      expect(got.weights[key], key).toEqual(LATER_PROJECTIONS.includes(key) ? wired[key] : full.weights[key]);
    }
    expect(got.rng).toEqual(full.rng);
    expect(got.tired).toEqual(full.tired);
    expect(got.noise).toEqual(full.noise);
    measured.push(`older save (13 projections) loaded into the circuit with 16: hunger->eat x${resumed.readout().gainEat.toFixed(4)} kept`);
  });
});

describe('the bird that lives by the circuit', () => {
  it('lives five days by itself: eats, drinks, sleeps at night, preens, explores, keeps its weight; choices show in the panel', () => {
    const t0 = performance.now();
    const run = runOwnerDays({ seed: 51, days: 5, coarse: true, strict: true });
    const wallS = (performance.now() - t0) / 1000;
    const rows = run.rows.slice(1);
    const mean = (pick: (r: (typeof rows)[number]) => number): number => rows.reduce((a, r) => a + pick(r), 0) / rows.length;
    const h = (label: string): number => mean((r) => r.labelMin[label] ?? 0) / 60;
    expect(mean((r) => r.sleepH)).toBeGreaterThan(10);
    expect(mean((r) => r.sleepH)).toBeLessThan(12.5);
    expect(mean((r) => r.meals)).toBeGreaterThanOrEqual(6);
    expect(mean((r) => r.meals)).toBeLessThanOrEqual(14);
    expect(mean((r) => r.sips)).toBeGreaterThan(50);
    expect(h('tüy bakımı')).toBeGreaterThan(1.5);
    expect(h('tüy bakımı')).toBeLessThan(6.5);
    expect(h('çevreyi izleme')).toBeGreaterThan(1.5);
    expect(h('dinlenme')).toBeGreaterThan(1);
    expect(h('çevreyi inceleme')).toBeGreaterThan(0.25);
    expect(Math.abs((rows[rows.length - 1]?.mass ?? 0) - (rows[0]?.mass ?? 0))).toBeLessThan(8);
    expect(run.sim.getStats().lockViolations).toBe(0);

    const vitals = run.sim.snapshot().vitals;
    const row = (key: string): number | string | undefined => vitals.find((r) => r.key === key)?.value;
    expect(row('decision.cells')).toBe(new DecisionCircuit(51, TRAITS, null).readout().cells);
    for (const k of CHANNELS) expect(typeof row(`decision.channel.${k}`), k).toBe('number');
    expect(Number(row('decision.gainEat'))).toBeGreaterThan(1);
    expect(Number(row('decision.gainDrink'))).toBeGreaterThan(1);
    const state = run.sim.getState();
    const saved = (state.behaviour as { decision: unknown }).decision;
    expect(saved).not.toBeNull();
    measured.push(
      `bird, seed 51, days 2-5: sleep ${mean((r) => r.sleepH).toFixed(2)} h, meals ${mean((r) => r.meals).toFixed(1)}, bites ${mean((r) => r.bites).toFixed(0)}, sips ${mean((r) => r.sips).toFixed(0)}, ` +
        `flights ${mean((r) => r.flights).toFixed(0)}, watching ${h('çevreyi izleme').toFixed(2)} h, preening ${h('tüy bakımı').toFixed(2)} h, resting ${h('dinlenme').toFixed(2)} h, exploring ${h('çevreyi inceleme').toFixed(2)} h, ` +
        `mass ${(rows[rows.length - 1]?.mass ?? 0).toFixed(1)} g; hunger->eat x${Number(row('decision.gainEat')).toFixed(3)}, thirst->drink x${Number(row('decision.gainDrink')).toFixed(3)}; ` +
        `${(wallS / 5).toFixed(2)} s per coarse sim day; decision state in the save: ${canonicalJson(saved).length} characters`,
    );
  }, 120_000);

  // The fine days are lived in a test of their own since 24 Dec 2026 (§308): both in one took 211 s of the 240 there are on a busy machine.
  const day = (coarse: boolean): Record<string, number> => {
    const rows = runOwnerDays({ seed: 7, days: 3, coarse }).rows.slice(1);
    const mean = (pick: (r: (typeof rows)[number]) => number): number => rows.reduce((a, r) => a + pick(r), 0) / rows.length;
    return {
      sleep: mean((r) => r.sleepH),
      meals: mean((r) => r.meals),
      watch: mean((r) => r.labelMin['çevreyi izleme'] ?? 0) / 60,
      preen: mean((r) => r.labelMin['tüy bakımı'] ?? 0) / 60,
      rest: mean((r) => r.labelMin['dinlenme'] ?? 0) / 60,
    };
  };
  let fineDay: Record<string, number> | null = null;
  it('lives three days in fine steps (fine and coarse steps, 1 of 2)', () => {
    fineDay = day(false);
    expect(fineDay.sleep).toBeGreaterThan(0);
  }, 240_000);

  it('fine and coarse steps give the same kind of day', () => {
    // Run alone (`-t`), it lives the fine days itself.
    const fine = fineDay ?? day(false);
    const coarse = day(true);
    expect(Math.abs((fine.sleep as number) - (coarse.sleep as number))).toBeLessThan(0.25);
    expect(Math.abs((fine.meals as number) - (coarse.meals as number))).toBeLessThanOrEqual(2);
    for (const k of ['watch', 'preen', 'rest']) expect(Math.abs((fine[k] as number) - (coarse[k] as number)), k).toBeLessThan(1);
    const f = (d: Record<string, number>): string => Object.entries(d).map(([k, x]) => `${k} ${x.toFixed(2)}`).join(', ');
    measured.push(`seed 7, days 2-3, fine: ${f(fine)}\nseed 7, days 2-3, coarse: ${f(coarse)}`);
    // Time budget, not a band (16 Dec 2026): alone 105 s; fine eating runs the motor cells every
    // millisecond, the pause between morsels too since motor slice 2b.
  }, 240_000);

  it('a bird whose cup stays empty meets pauses of the reward cells: its hunger->eat synapses weaken, and recover with food', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
    const gain = (): number => Number(sim.snapshot().vitals.find((r) => r.key === 'decision.gainEat')?.value);
    sim.advanceSim(86_400, { coarse: true });
    const fed = gain();
    sim.command({ type: 'emptyFoodCup' });
    for (let d = 0; d < 3; d++) {
      sim.command({ type: 'refillWater' });
      sim.advanceSim(86_400, { coarse: true });
    }
    const starved = gain();
    for (let d = 0; d < 2; d++) {
      sim.command({ type: 'addFood', foodId: 'pellet', grams: 50 });
      sim.command({ type: 'refillWater' });
      sim.advanceSim(86_400, { coarse: true });
    }
    const again = gain();
    expect(starved).toBeLessThan(fed);
    expect(again).toBeGreaterThan(starved);
    measured.push(`hunger->eat synapses in the bird: after a fed day x${fed.toFixed(4)}, after 3 days of an empty cup x${starved.toFixed(4)}, after 2 fed days x${again.toFixed(4)}`);
  }, 120_000);

  it('ends its meals, its drinking and its nights by itself: meals differ in size, drinking stops when it is quenched, it wakes at dawn', () => {
    const meals: Array<{ bites: number; satiety: number; hunger: number }> = [];
    const bouts: Array<{ sips: number; from: number; to: number }> = [];
    const wakeH: number[] = [];
    let wakesInDark = 0;
    let cur = '';
    let bites = 0;
    let sips = 0;
    let asleep = false;
    let last = { hunger: 0, thirst: 0 };
    let before = last;
    runOwnerDays({
      seed: 51,
      days: 5,
      coarse: true,
      strict: true,
      onChunk: (sim, events) => {
        const snap = sim.snapshot();
        for (const e of events) {
          if (e.type === 'bite') bites += 1;
          else if (e.type === 'sip') sips += 1;
          else if (e.type === 'behaviour') {
            // A drink the bird goes on with after a step along the perch (the water fell out of reach of where it stood) is
            // one drink. Counted as two until 24 Dec 2026 (§308); what is asked of it below is the same.
            if (cur === 'drink' && e.id === 'drink') continue;
            // What the bird was doing is over: the signals now are those at its end.
            if (cur === 'eat' && bites > 0) meals.push({ bites, satiety: snap.signals.satiety, hunger: before.hunger });
            if (cur === 'drink' && sips > 0) bouts.push({ sips, from: before.thirst, to: snap.signals.thirst });
            bites = 0;
            sips = 0;
            cur = e.id;
            before = last;
          }
        }
        const now = snap.behaviour.labelTr === 'uyku';
        if (asleep && !now) {
          wakeH.push(snap.signals.hourOfDay);
          if (snap.signals.darkness > 0.9) wakesInDark += 1;
        }
        asleep = now;
        last = { hunger: snap.signals.hunger, thirst: snap.signals.thirst };
      },
    });
    const sorted = (xs: number[]): number[] => [...xs].sort((a, b) => a - b);
    const median = (xs: number[]): number => sorted(xs)[Math.floor(xs.length / 2)] as number;
    const mean = (xs: number[]): number => xs.reduce((a, x) => a + x, 0) / xs.length;

    // Meals: not all alike, each ended by the filling crop, which a bird that came hungry fills
    // further. (The number of bites does not show that: the hungry meals of the morning follow
    // one another while the crop is still half full, so they need fewer bites to fill it.)
    expect(meals.length).toBeGreaterThanOrEqual(30);
    const size = sorted(meals.map((m) => m.bites));
    expect((size[size.length - 1] as number) - (size[0] as number)).toBeGreaterThanOrEqual(6);
    expect(median(meals.map((m) => m.satiety))).toBeGreaterThan(0.86);
    expect(median(meals.map((m) => m.satiety))).toBeLessThan(0.97);
    const hungry = meals.filter((m) => m.hunger > 0.4);
    const peckish = meals.filter((m) => m.hunger < 0.3);
    expect(hungry.length).toBeGreaterThanOrEqual(8);
    expect(peckish.length).toBeGreaterThanOrEqual(20);
    expect(mean(hungry.map((m) => m.satiety))).toBeGreaterThan(mean(peckish.map((m) => m.satiety)) + 0.03);

    // Drinking: begins at about the level where the thirst cells start to fire, ends quenched.
    expect(bouts.length).toBeGreaterThanOrEqual(40);
    expect(median(bouts.map((b) => b.from))).toBeGreaterThan(0.28);
    expect(median(bouts.map((b) => b.from))).toBeLessThan(0.36);
    expect(median(bouts.map((b) => b.to))).toBeLessThan(0.08);
    // After a night without water the first bout of the day is by far the longest.
    expect(Math.max(...bouts.map((b) => b.sips))).toBeGreaterThan(2 * median(bouts.map((b) => b.sips)));

    // Nights: one waking a day, at dawn, never in the dark.
    expect(wakeH).toHaveLength(5);
    for (const h of wakeH) {
      expect(h).toBeGreaterThan(6.5);
      expect(h).toBeLessThan(7.2);
    }
    expect(wakesInDark).toBe(0);
    measured.push(
      `bird, seed 51, 5 days: ${meals.length} meals of ${size[0]}-${size[size.length - 1]} bites (median ${median(size)}), satiety at their end median ${median(meals.map((m) => m.satiety)).toFixed(2)}; ` +
        `came hungry (> 0.4): ${hungry.length} meals, mean ${mean(hungry.map((m) => m.bites)).toFixed(1)} bites to satiety ${mean(hungry.map((m) => m.satiety)).toFixed(2)}; ` +
        `came peckish (< 0.3): ${peckish.length} meals, mean ${mean(peckish.map((m) => m.bites)).toFixed(1)} bites to satiety ${mean(peckish.map((m) => m.satiety)).toFixed(2)}\n` +
        `  ${bouts.length} drinking bouts of ${Math.min(...bouts.map((b) => b.sips))}-${Math.max(...bouts.map((b) => b.sips))} sips (median ${median(bouts.map((b) => b.sips))}), thirst at their start median ${median(bouts.map((b) => b.from)).toFixed(2)}, at their end ${median(bouts.map((b) => b.to)).toFixed(2)}; ` +
        `woke at ${wakeH.map((h) => h.toFixed(2)).join(', ')} h`,
    );
  }, 120_000);

  it('a starving, exhausted bird still sleeps through the dark instead of leaving sleep to rest', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
    sim.advanceSim(86_400, { coarse: true });
    sim.command({ type: 'emptyFoodCup' });
    let wakesInDark = 0;
    let wakes = 0;
    const sleepH: number[] = [];
    for (let d = 0; d < 9; d++) {
      sim.command({ type: 'refillWater' });
      const asleep0 = sim.getStats().labelS['uyku'] ?? 0;
      for (let t = 0; t < 86_400; t += 60) {
        const before = sim.getState().bio.asleep;
        sim.advanceSim(60, { coarse: true });
        if (d < 7 || !before || sim.getState().bio.asleep) continue;
        wakes += 1;
        if (sim.snapshot().signals.darkness > 0.9) wakesInDark += 1;
      }
      sleepH.push(((sim.getStats().labelS['uyku'] ?? 0) - asleep0) / 3600);
    }
    // By now the bird is ill from hunger and rests fluffed all day (tests/integration/simIllness.test.ts).
    expect(sim.getState().bio.health).toBeLessThan(0.7);
    expect(wakes).toBe(2);
    expect(wakesInDark).toBe(0);
    for (const h of sleepH.slice(7)) expect(h).toBeGreaterThan(10);
    measured.push(`starving bird, days 8-9 of the fast: health ${sim.getState().bio.health.toFixed(2)}, sleep ${sleepH.slice(7).map((h) => h.toFixed(2)).join(' and ')} h, wakings in the dark ${wakesInDark}`);
    // Time budget, not a band (23 Dec 2026; 120 s before): a hungry bird looks for food for hours a day and asks
    // its place circuit at every look; 73 s before that change, 401 s after it, both with sixteen processes running.
  }, 900_000);

  it('watches, preens, rests and explores for as long as the circuit holds the channel: every spell ends on a question to it, resting with a stir, preening with its last stroke', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
    // The test listens at the two doors through which a program reaches the circuit; it changes nothing.
    type Inner = { st: { cur: { id: string; phase: string } }; holds(...a: unknown[]): boolean; finish(): void; gait: { choose(...a: unknown[]): unknown } };
    const brain = (sim as unknown as { brain: Inner }).brain;
    // A third door since the gait cells choose how the body goes (neuro/gait.ts, 24 Dec 2026): asked for a way,
    // they may come out for none, and the spell ends where the bird stands. That end too is a circuit's answer.
    const choose = brain.gait.choose.bind(brain.gait);
    const noWay: Record<string, number> = {};
    let ways = 0;
    brain.gait.choose = (...a: unknown[]): unknown => {
      const way = choose(...a);
      if (counting) {
        ways += 1;
        if (way === null) noWay[brain.st.cur.id] = (noWay[brain.st.cur.id] ?? 0) + 1;
      }
      return way;
    };
    const holds = brain.holds.bind(brain);
    const finish = brain.finish.bind(brain);
    const QUIET = ['perchIdle', 'preen', 'rest', 'explore'];
    const letGo: Record<string, number> = {};
    const finishedIn: Record<string, Record<string, number>> = {};
    let finishes = 0;
    let counting = false;
    brain.holds = (...a: unknown[]): boolean => {
      const id = brain.st.cur.id;
      const held = holds(...a);
      if (counting && !held) letGo[id] = (letGo[id] ?? 0) + 1;
      return held;
    };
    brain.finish = (): void => {
      const { id, phase } = brain.st.cur;
      if (counting) {
        const f = (finishedIn[id] ??= {});
        f[phase] = (f[phase] ?? 0) + 1;
        finishes += 1;
      }
      finish();
    };

    const runs: Record<string, number[]> = {};
    const onClock: Record<string, number> = {};
    let cur = '';
    let since = 0;
    sim.advanceSim(86_400, { coarse: true });
    for (let d = 0; d < 2; d++) {
      sim.command({ type: 'addFood', foodId: 'pellet', grams: 50 });
      sim.command({ type: 'refillWater' });
      counting = true;
      for (let t = 0; t < 86_400; t += 2) {
        const before = finishes;
        const events = sim.advanceSim(2, { coarse: true });
        for (const e of events) {
          if (e.type !== 'behaviour') continue;
          const now = d * 86_400 + t;
          if (cur !== '' && e.id !== cur) (runs[cur] ??= []).push(now - since);
          // Left without the program ending it: the circuit, asked on the clock, switched.
          if (cur !== '' && e.id !== cur && finishes === before) onClock[cur] = (onClock[cur] ?? 0) + 1;
          if (e.id !== cur) since = now;
          cur = e.id;
        }
      }
    }
    const sum = (r: Record<string, number> | undefined): number => Object.values(r ?? {}).reduce((a, x) => a + x, 0);
    const median = (xs: number[]): number => [...xs].sort((a, b) => a - b)[Math.floor(xs.length / 2)] as number;

    for (const id of QUIET) {
      expect((runs[id] ?? []).length, id).toBeGreaterThanOrEqual(20);
      // No spell ends unasked: the program ends it only after the circuit has let its channel go, or after the
      // gait cells came out for no way to go (seed 51, two days: 10 of the 64 ends of exploring).
      expect(Math.abs(sum(finishedIn[id]) - (letGo[id] ?? 0) - (noWay[id] ?? 0)), id).toBeLessThanOrEqual(1);
      expect(finishedIn[id]?.['balk'] ?? 0, id).toBeLessThanOrEqual((noWay[id] ?? 0) + 1);
    }
    // The bird comes out of a rest by stirring, and out of preening after its last stroke: a rouse is no
    // longer the end of every bout by rule; it comes when the feathers are out of place (neuro/rouse.ts, 23 Dec 2026).
    expect(Object.keys(finishedIn['rest'] ?? {}).every((phase) => phase === 'stir' || phase === 'sickStir')).toBe(true);
    expect(Object.keys(finishedIn['preen'] ?? {}).every((phase) => phase === 'select' || phase === 'stroke' || phase === 'strokeWing')).toBe(true);
    // The program asks before the clock does: the three sitting actions are never cut short from outside.
    for (const id of ['perchIdle', 'preen', 'rest']) expect(onClock[id] ?? 0, id).toBeLessThanOrEqual(2);
    // Spells of minutes (while the programs drew their lengths: watching 15-60 s at a time).
    expect(median(runs['perchIdle'] as number[])).toBeGreaterThan(180);
    expect(median(runs['preen'] as number[])).toBeGreaterThan(180);
    expect(median(runs['rest'] as number[])).toBeGreaterThan(120);
    for (const id of ['perchIdle', 'preen', 'rest']) expect(Math.max(...(runs[id] as number[])), id).toBeLessThan(3600);
    measured.push(
      `bird, seed 51, days 2-3, spells per day and their median: ${QUIET.map((id) => `${id} ${((runs[id] as number[]).length / 2).toFixed(1)} of ${(median(runs[id] as number[]) / 60).toFixed(1)} min (longest ${(Math.max(...(runs[id] as number[])) / 60).toFixed(1)})`).join(', ')}\n` +
        `  ended by the program after the circuit let go / by the circuit on the clock: ${QUIET.map((id) => `${id} ${sum(finishedIn[id])} / ${onClock[id] ?? 0}`).join(', ')}; phases they ended in: ${QUIET.map((id) => `${id} ${Object.keys(finishedIn[id] ?? {}).join('+')}`).join(', ')}`,
    );
  }, 120_000);
});
