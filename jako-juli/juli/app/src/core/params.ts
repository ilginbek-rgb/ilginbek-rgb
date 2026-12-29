/**
 * Parameter registry: every numeric constant of the biology / behaviour model is declared here
 * (or in a `paramDefs` module registered here) with unit, Turkish meaning, honesty tag and source.
 *
 *   K        sourced and not downgraded by the brief
 *   K-zayif  weak / secondary source (search summaries, husbandry guides, unverified recall)
 *   V        simulation assumption ("simülasyon varsayımı")
 *
 * Values are read once at module load by the modules that use them; the registry is static at
 * runtime. Other modules add their own definitions with `registerParams` (duplicate keys throw).
 */
import type { ParamDef } from './types';
import { BIO_PARAMS_A } from './bio/paramDefsA';
import { BIO_PARAMS_B } from './bio/paramDefsB';
import { BEHAVIOUR_PARAMS } from './behaviour/paramDefs';
import { WORLD_PARAMS } from './world/paramDefs';
import { DECISION_PARAMS } from './neuro/decideParams';
import { PLACE_PARAMS } from './neuro/placeParams';
import { GAZE_PARAMS } from './neuro/gazeParams';
import { VOICE_PARAMS } from './neuro/voiceParams';
import { NEURO_PARAMS } from './neuro/paramDefs';
import { REPRO_PARAMS } from './bio/reproParams';
import { HYPO_PARAMS } from './neuro/hypoParams';
import { FEET_PARAMS } from './neuro/feetParams';
import { MORSEL_PARAMS } from './neuro/morselParams';
import { MOTOR_PARAMS } from './neuro/motorParams';
import { STRETCH_PARAMS } from './neuro/stretchParams';
import { ROUSE_PARAMS } from './neuro/rouseParams';
import { FREEZE_PARAMS } from './neuro/freezeParams';
import { GAIT_PARAMS } from './neuro/gaitParams';
import { SPOT_PARAMS } from './neuro/spotParams';
import { BODY_PARAMS } from './body/bodyParams';

const REGISTRY = new Map<string, ParamDef>();

const STATUSES = new Set(['K', 'K-zayif', 'V']);

/** Adds definitions to the registry. Throws on a duplicate key or an incomplete definition. */
export function registerParams(defs: readonly ParamDef[]): void {
  for (const def of defs) {
    if (REGISTRY.has(def.key)) throw new Error(`params: duplicate key "${def.key}"`);
    if (!Number.isFinite(def.value)) throw new Error(`params: non-finite value for "${def.key}"`);
    if (!def.unit || !def.meaning || !def.source || !STATUSES.has(def.status)) {
      throw new Error(`params: incomplete definition for "${def.key}"`);
    }
    REGISTRY.set(def.key, { ...def });
  }
}

/** Value of a registered parameter. Throws on an unknown key. */
export function P(key: string): number {
  const def = REGISTRY.get(key);
  if (!def) throw new Error(`params: unknown key "${key}"`);
  return def.value;
}

/** Copy of every registered definition, in registration order. */
export function allParams(): ParamDef[] {
  return Array.from(REGISTRY.values(), (d) => ({ ...d }));
}

registerParams(BIO_PARAMS_A);
registerParams(BIO_PARAMS_B);
registerParams(WORLD_PARAMS);
registerParams(BEHAVIOUR_PARAMS);
registerParams(NEURO_PARAMS);
registerParams(DECISION_PARAMS);
registerParams(PLACE_PARAMS);
registerParams(GAZE_PARAMS);
registerParams(VOICE_PARAMS);
registerParams(REPRO_PARAMS);
registerParams(HYPO_PARAMS);
registerParams(MORSEL_PARAMS);
registerParams(FEET_PARAMS);
registerParams(MOTOR_PARAMS);
registerParams(BODY_PARAMS);
registerParams(STRETCH_PARAMS);
registerParams(ROUSE_PARAMS);
registerParams(FREEZE_PARAMS);
registerParams(GAIT_PARAMS);
registerParams(SPOT_PARAMS);
