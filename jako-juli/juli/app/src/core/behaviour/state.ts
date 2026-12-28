/** Creation of the behaviour sub-state: the individual's traits and empty runtime fields. */
import { P } from '../params';
import type { Rng } from '../rng';
import { idleMicro } from './micro';
import type { BehaviourState, Current, Traits } from './types';

const TRAIT_SD = P('trait.sd');
const TRAIT_GAIN = P('trait.weightGain');
const TASTE_FAT = P('taste.fatW');
const TASTE_SUGAR = P('taste.sugarW');
const TASTE_CRUNCH = P('taste.crunchW');
const TASTE_COLOUR = P('taste.colourW');
const TASTE_SPREAD = P('taste.individualSpread');

/** Trait value 0..1 around 0.5 (clamped normal; stands in for the Beta draw of the design). */
function trait01(rng: Rng): number {
  return Math.min(0.95, Math.max(0.05, rng.normal(0.5, TRAIT_SD)));
}

/** Weight around 1 that a trait gives to utilities and rates: 1 + gain * (trait - 0.5). */
function weight(rng: Rng): number {
  return 1 + TRAIT_GAIN * (trait01(rng) - 0.5);
}

export function drawTraits(rng: Rng): Traits {
  const taste = (base: number) => base * rng.uniform(1 - TASTE_SPREAD, 1 + TASTE_SPREAD);
  return {
    boldness: weight(rng),
    exploration: weight(rng),
    activity: weight(rng),
    vocality: weight(rng),
    foodMotivation: weight(rng),
    impulsivity: trait01(rng),
    footedness: rng.next() < 0.5 ? 1 : -1,
    taste: { fat: taste(TASTE_FAT), sugar: taste(TASTE_SUGAR), crunch: taste(TASTE_CRUNCH), colour: taste(TASTE_COLOUR) },
  };
}

export function freshCurrent(id: Current['id'], flag: number): Current {
  return { id, phase: '', t: 0, dur: 0, dwellS: 0, plan: 0, n: 0, a: 0, b: 0, c: 0, flag, foodId: '', site: '' };
}

export function createBehaviourState(rng: Rng, room: string, simTimeMs: number): BehaviourState {
  return {
    cur: freshCurrent('perchIdle', 0),
    travel: null,
    paused: false,
    mainHeld: 0,
    micro: [idleMicro(), idleMicro()],
    arbT: 0,
    traces: {},
    traits: drawTraits(rng),
    foodRecheckMs: 0,
    waterRecheckMs: 0,
    voidWanted: false,
    heldFoodId: '',
    heldG: 0,
    lastBiteMs: simTimeMs - 86_400_000,
    lastMealEndMs: simTimeMs - 86_400_000,
    pointer: { room, x: 0, y: 0, speedDipS: 0, simMs: simTimeMs - 86_400_000 },
    senses: { camera: false, microphone: false },
    neuro: null,
    decision: null,
    place: null,
    gaze: null,
    voice: null,
    hypo: null,
    motor: null,
    morsel: null,
    stretch: null,
    rouse: null,
    feet: null,
    arousal: 0,
    heardAtMs: 0,
    livedAtMs: 0,
    nearThings: null,
    alertSide: 1,
    selfVoiceUntilMs: 0,
    tally: [0, 0, 0, 0, 0],
    flightWork: 0,
    stats: {
      labelS: {},
      meals: 0,
      bites: 0,
      sips: 0,
      voids: 0,
      vocals: 0,
      startles: 0,
      flights: 0,
      legs: {},
      lockViolations: 0,
    },
  };
}
