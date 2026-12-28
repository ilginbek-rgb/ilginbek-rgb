/**
 * The behaviours the bird has (its motor programs) and the rate of its spontaneous calls.
 * Which behaviour runs is decided by the decision circuit of the neural brain
 * (src/core/neuro/decide.ts), not here.
 */
import { P } from '../params';
import { explore, sleep, startle } from './active';
import { drink, eat } from './feeding';
import { perchIdle, preen, rest } from './quiet';
import type { BehaviourDef, BehaviourId, Ctx } from './types';

export const DEFS: Record<BehaviourId, BehaviourDef> = {
  perchIdle,
  eat,
  drink,
  rest,
  sleep,
  preen,
  explore,
  startle,
};

