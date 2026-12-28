/** Locks, activity level and ethogram label of each kind of travel leg and flight phase. */
import { currentLeg } from '../world/travel';
import type { Travel } from '../world/types';
import type { PhaseMeta } from './types';
import { FEET, LABEL, RES, meta } from './types';

const STEP = RES.LOCO | FEET;
const CLIMB = STEP | RES.BEAK | RES.HEAD | RES.POSTURE | RES.TAIL;
const HOP = STEP | RES.WINGS | RES.POSTURE;
const FLY = STEP | RES.WINGS | RES.TAIL | RES.POSTURE | RES.HEAD;

const WALK_META = meta(STEP, 'locomotion', LABEL.walk, true, true);
const SIDESTEP_META = meta(STEP, 'locomotion', LABEL.sidestep, true, true);
const CLIMB_META = meta(CLIMB, 'locomotion', LABEL.climb, true, true);
const HOP_META = meta(HOP, 'locomotion', LABEL.hop, false, false);
/** Turning round where it stands at the end of a way: the feet step round (world/bodyYaw.ts). */
const TURN_META = meta(STEP, 'locomotion', LABEL.sidestep, true, true);
const FLY_META: Record<Travel['phase'], PhaseMeta> = {
  move: meta(FLY, 'flight', LABEL.fly, false, false),
  preflight: meta(FLY, 'locomotion', LABEL.preflight, true, false),
  takeoff: meta(FLY, 'flight', LABEL.takeoff, false, false),
  cruise: meta(FLY, 'flight', LABEL.fly, false, false),
  flare: meta(FLY, 'flight', LABEL.flare, false, false),
  touchdown: meta(FLY, 'locomotion', LABEL.touchdown, false, false),
  runout: meta(FLY, 'locomotion', LABEL.touchdown, false, false),
  turn: TURN_META,
};

export function travelMeta(tr: Travel): PhaseMeta {
  if (tr.phase === 'turn') return TURN_META;
  switch (currentLeg(tr).kind) {
    case 'walk':
      return WALK_META;
    case 'sidestep':
      return SIDESTEP_META;
    case 'climb':
      return CLIMB_META;
    case 'hop':
      return HOP_META;
    default:
      return FLY_META[tr.phase];
  }
}
