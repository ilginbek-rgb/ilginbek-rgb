/**
 * Two-process sleep model and short-term muscular fatigue.
 * Sleep pressure rises while awake and decays while asleep; the propensity adds darkness and
 * subtracts a circadian alerting term. The onset and wake levels are parameters
 * (`sleep.onsetPropensity`, `sleep.wakePropensity`): the levels at which the sleep cells and
 * the wake cells of the decision circuit start to fire.
 */
import { P } from '../params';
import type { BioState } from '../types';
import type { SimOptions } from './util';
import { clamp01, darknessAt, fracTau, midLightHour } from './util';

const S_PER_HOUR = 3600;
const S_PER_MIN = 60;
const HOURS_PER_DAY = 24;

const TAU_WAKE_S = P('sleep.tauWakeH') * S_PER_HOUR;
const TAU_SLEEP_S = P('sleep.tauSleepH') * S_PER_HOUR;
const DARKNESS_WEIGHT = P('sleep.darknessWeight');
const CIRCADIAN_WEIGHT = P('sleep.circadianWeight');
const CIRCADIAN_PEAK_OFFSET_H = P('sleep.circadianPeakOffsetH');
const SLEEP_WINDOW_S = P('health.sleepWindowH') * S_PER_HOUR;
const WAKE_PROPENSITY = P('sleep.wakePropensity');
const LIGHT_WAKE_BONUS = P('sleep.lightWakeBonus');
const FATIGUE_FLIGHT_PER_S = P('fatigue.flightPerMin') / S_PER_MIN;
const FATIGUE_LOCOMOTION_PER_S = P('fatigue.locomotionPerMin') / S_PER_MIN;
const FATIGUE_RECOVERY_TAU_S = P('fatigue.recoveryTauMin') * S_PER_MIN;
const HEALTH_FLOOR = P('health.floor');
const ILL_HEALTH_START = P('ill.healthStart');
const SICKNESS_GAIN = P('sleep.sicknessGain');
const STORE_REFILL_TAU_S = P('flight.anaerobicRefillMin') * S_PER_MIN;

/**
 * Illness, 0 (well) .. 1 (health at its protective floor): the sick part of lethargy, without
 * exhaustion or low calcium.
 */
export function sickness(health: number): number {
  return clamp01((ILL_HEALTH_START - health) / (ILL_HEALTH_START - HEALTH_FLOOR));
}

/**
 * Sleep pressure, rolling sleep total, fatigue and the breast muscle's anaerobic store for one step.
 * `flightPower`: the mean power of its flight seconds against full speed (1 for other activities).
 */
export function stepSleep(bio: BioState, dtS: number, flightPower = 1): void {
  if (bio.asleep) bio.sleepPressure -= bio.sleepPressure * fracTau(dtS, TAU_SLEEP_S);
  else {
    // A sick body builds sleep pressure faster while awake (in mammals the immune signals IL-1
    // and TNF act on the sleep homeostat); a well one at its own pace.
    const sick = sickness(bio.health);
    const tauWakeS = sick > 0 ? TAU_WAKE_S / (1 + SICKNESS_GAIN * sick) : TAU_WAKE_S;
    bio.sleepPressure += (1 - bio.sleepPressure) * fracTau(dtS, tauWakeS);
  }

  // Exponentially weighted sleep seconds per window (steady state = seconds slept per window).
  const slept = bio.asleep ? SLEEP_WINDOW_S : 0;
  bio.sleepSecToday += (slept - bio.sleepSecToday) * fracTau(dtS, SLEEP_WINDOW_S);

  if (bio.activity === 'flight') {
    bio.fatigue = clamp01(bio.fatigue + FATIGUE_FLIGHT_PER_S * flightPower * dtS);
  } else if (bio.activity === 'locomotion') {
    bio.fatigue = clamp01(bio.fatigue + FATIGUE_LOCOMOTION_PER_S * dtS);
  } else {
    bio.fatigue -= bio.fatigue * fracTau(dtS, FATIGUE_RECOVERY_TAU_S);
  }
  // Out of the air the anaerobic store fills again (in the air the flight pays from it, travel.ts).
  if (bio.activity !== 'flight') bio.flightStore += (1 - bio.flightStore) * fracTau(dtS, STORE_REFILL_TAU_S);
}

/** Circadian alerting term, -1..1, peaking shortly after the middle of the light period. */
function circadianAlerting(hour: number, options: SimOptions): number {
  const peak = midLightHour(options) + CIRCADIAN_PEAK_OFFSET_H;
  return Math.cos((2 * Math.PI * (hour - peak)) / HOURS_PER_DAY);
}

/** Sleep propensity: pressure + darkness - circadian alerting (roughly 0..1.3). */
export function sleepPropensityAt(bio: BioState, hour: number, options: SimOptions): number {
  return (
    bio.sleepPressure +
    DARKNESS_WEIGHT * darknessAt(hour, options) -
    CIRCADIAN_WEIGHT * circadianAlerting(hour, options)
  );
}

/**
 * Propensity below which the wake cells of the decision circuit start to fire. Light is the
 * main zeitgeber: in full light the level is raised, so after a short night the bird wakes soon
 * after lights-on instead of sleeping in on its remaining pressure.
 */
export function wakeThreshold(darkness: number): number {
  return WAKE_PROPENSITY + LIGHT_WAKE_BONUS * (1 - clamp01(darkness));
}
