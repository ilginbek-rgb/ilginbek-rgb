/**
 * Illness and exhaustion as seen in behaviour. A low health indicator (any cause: dehydration,
 * dirty habitat, chronic stress, poor condition) or a body living on its last lean tissue makes
 * the bird lethargic: it rests fluffed and crouched for long bouts, explores and flies little and
 * preens less. Feeding, drinking and sleep are left to their own drives. Low ionised calcium
 * (a laying hen whose shell gland outran her diet) weakens the muscles directly and acts the same.
 */
import { hypometabolism } from '../bio/metabolism';
import { hypocalcaemia } from '../bio/repro';
import { sickness } from '../bio/sleep';
import type { Ctx } from './types';

/** 0 (well) .. 1 (health at its protective floor, lean at its floor or severe low calcium). */
export function lethargy(c: Ctx): number {
  const ill = sickness(c.bio.health);
  const exhausted = 1 - hypometabolism(c.bio, c.sig.ageDays);
  return Math.max(ill, exhausted, hypocalcaemia(c.bio.repro));
}
