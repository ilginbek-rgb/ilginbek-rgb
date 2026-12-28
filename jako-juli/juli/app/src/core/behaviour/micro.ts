/**
 * Micro-behaviours: short actions that take only free resources. Slot 0 is the body slot
 * (defecation reflex and small comfort movements), slot 1 the voice slot.
 * The defecation reflex is the only one that cannot be cancelled once started. In the air it holds nothing: the
 * flight goes on as it would, and there is no crouch and no step in it (22 December 2026).
 */
import { P } from '../params';
import type { PoseChannels, VocalKind } from '../types';
import { bump } from '../world/pose';
import type { MicroState } from './types';
import { RES } from './types';

export const DEFECATE = 'defecate';
export const VOCAL = 'vocal';

export const DEFECATE_LOCKS = RES.LOCO | RES.POSTURE | RES.TAIL;
export const DEFECATE_S = P('void.reflexS');
export const DEFECATE_AT_S = P('void.reflexVoidAtS');

export interface ComfortDef {
  id: string;
  locks: number;
  durS: number;
  /** Mean occurrences per awake minute when the resources are free; 0: set off by cells (neuro/stretch.ts, neuro/rouse.ts). */
  perMin: number;
}

export const COMFORT: readonly ComfortDef[] = [
  { id: 'tailWag', locks: RES.TAIL, durS: P('micro.tailWagS'), perMin: 0 },
  { id: 'headShake', locks: RES.HEAD, durS: P('micro.headShakeS'), perMin: P('micro.headShakePerMin') },
  { id: 'wingStretch', locks: RES.WINGS | RES.TAIL | RES.POSTURE | RES.LOCO, durS: P('micro.wingStretchS'), perMin: 0 },
  { id: 'rouse', locks: RES.POSTURE | RES.WINGS | RES.TAIL, durS: P('micro.rouseS'), perMin: 0 },
  { id: 'yawn', locks: RES.BEAK, durS: P('micro.yawnS'), perMin: 0 },
];

interface VocalDef {
  durS: number;
  loudness: number;
  opensBeak: boolean;
}

export const VOCAL_DEFS: Record<VocalKind, VocalDef> = {
  contactCall: { durS: P('vocal.contactS'), loudness: P('vocal.contactLoud'), opensBeak: true },
  whistle: { durS: P('vocal.whistleS'), loudness: P('vocal.whistleLoud'), opensBeak: true },
  chatter: { durS: P('vocal.chatterS'), loudness: P('vocal.chatterLoud'), opensBeak: true },
  beakGrind: { durS: P('vocal.grindS'), loudness: P('vocal.grindLoud'), opensBeak: false },
  alarm: { durS: P('vocal.alarmS'), loudness: P('vocal.alarmLoud'), opensBeak: true },
  squawk: { durS: P('vocal.alarmS'), loudness: P('vocal.alarmLoud'), opensBeak: true },
};

export function idleMicro(): MicroState {
  return { id: '', t: 0, dur: 0, fireAt: -1, fired: false, held: 0, a: 0 };
}

/** Lock mask an active micro must hold (0 for an idle slot). */
export function microRequired(m: MicroState): number {
  if (m.id === '') return 0;
  if (m.id === DEFECATE) return m.held === 0 ? 0 : DEFECATE_LOCKS;
  if (m.id === VOCAL) return RES.VOICE;
  for (const def of COMFORT) if (def.id === m.id) return def.locks;
  return 0;
}

/** Writes the channels of the resources the micro holds over the pose targets. */
export function microPose(m: MicroState, p: PoseChannels): void {
  const k = bump(m.t, m.dur, m.dur * 0.3, m.dur * 0.3);
  switch (m.id) {
    case DEFECATE: {
      // Squat and tail lift up to the void, then a small step forward.
      const squat = bump(m.t, DEFECATE_AT_S + 0.2, DEFECATE_AT_S * 0.7, 0.2);
      p.crouch = 0.55 * squat;
      p.tailLift = 0.8 * squat;
      p.bodyPitch = -0.12 * squat;
      if (m.t > DEFECATE_AT_S + 0.2) p.stepPhase = Math.min(0.999, (m.t - DEFECATE_AT_S - 0.2) / Math.max(0.05, m.dur - DEFECATE_AT_S - 0.2));
      break;
    }
    case VOCAL:
      if ((m.held & RES.BEAK) !== 0) p.beakOpen = k * (0.3 + 0.2 * Math.sin(m.t * 26 + m.a));
      break;
    case 'tailWag':
      p.tailFan = 0.25 * k;
      p.tailLift = 0.12 * k * Math.sin(m.t * 30);
      break;
    case 'headShake':
      p.headRoll = 0.5 * k * Math.sin(m.t * 38);
      break;
    case 'wingStretch':
      p.tailFan = 0.5 * k;
      if (m.a === 0) {
        // Both wings, a little bent at the wrist, are lifted over the back.
        p.wingSpread = 0.8 * k;
        p.wingFlap = k;
        break;
      }
      // One wing and the leg on its side go down and back; the foot is set down again first.
      p.wingSpread = 0.9 * k;
      p.wingSide = Math.sign(m.a);
      p.legBack = Math.sign(m.a) * bump(m.t, 0.85 * m.dur, m.dur * 0.3, m.dur * 0.25);
      p.bodyPitch = -0.15 * k;
      break;
    case 'rouse':
      p.fluff = 0.9 * k;
      p.wingSpread = 0.12 * k;
      p.tailFan = 0.35 * k;
      p.bodyPitch = 0.06 * k * Math.sin(m.t * 40);
      break;
    case 'yawn':
      p.beakOpen = 0.9 * k;
      break;
    default:
      break;
  }
}
