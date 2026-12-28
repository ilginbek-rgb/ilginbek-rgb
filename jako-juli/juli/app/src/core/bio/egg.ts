/**
 * Laid eggs and the embryos in them (added 11 Dec 2026). Pure physics and development: what
 * warms an egg is a bird's brood patch lying on it, and nothing here decides that a bird sits.
 *
 *   contact    an egg is under the brood patch of a bird that is settled (resting or asleep) on
 *              the same surface with its belly over the egg
 *   embryo     a fertile egg develops only while warmed; an egg laid and not yet warmed keeps
 *              for days (development has not started), one whose embryo had started dies when it
 *              stays cold too long. The embryo hatches after the incubation time of the species
 */
import { P } from '../params';
import type { BirdMode, Egg } from '../types';

const S_PER_DAY = 86_400;
const S_PER_H = 3600;
const MS_PER_DAY = S_PER_DAY * 1000;
const INCUBATION_D = P('repro.incubationDays');
const COLD_LIMIT_H = P('repro.embryoColdLimitH');
const UNWARMED_D = P('repro.unincubatedViableDays');
const PATCH_LEN = P('repro.broodPatchLen');

/** Where the bird's body is, as far as lying on eggs goes. */
export interface BroodBody {
  room: string;
  x: number;
  surfaceId: string | null;
  mode: BirdMode;
  /** Settled: resting quietly or asleep (the body lowered onto the feet). */
  settled: boolean;
  lengthDip: number;
}

/** The eggs that lie under the brood patch of this body now. */
export function eggsUnder(body: BroodBody, eggs: readonly Egg[]): Egg[] {
  if (!body.settled || body.surfaceId === null || body.mode === 'flying') return [];
  const reach = PATCH_LEN * body.lengthDip;
  return eggs.filter((e) => !e.broken && e.room === body.room && e.surfaceId === body.surfaceId && Math.abs(e.x - body.x) <= reach);
}

/** Share of the eggs in reach of the brood patch that it covers, 0..1 (what the patch's touch cells feel). */
export function broodContact(body: BroodBody, eggs: readonly Egg[]): number {
  return eggsUnder(body, eggs).length > 0 ? 1 : 0;
}

/** Eggs whose embryo reached the end of incubation in this step. */
export function stepEggs(eggs: Egg[], dtS: number, warmed: ReadonlySet<number>, simTimeMs: number): Egg[] {
  const hatched: Egg[] = [];
  if (!(dtS > 0)) return hatched;
  for (const e of eggs) {
    if (e.dead) continue;
    if (warmed.has(e.id)) {
      e.embryoDays += dtS / S_PER_DAY;
      e.coldH = 0;
    } else {
      e.coldH += dtS / S_PER_H;
      if (e.embryoDays > 0 ? e.coldH > COLD_LIMIT_H : (simTimeMs - e.laidSimMs) / MS_PER_DAY > UNWARMED_D) e.dead = true;
    }
    if (!e.dead && e.embryoDays >= INCUBATION_D) hatched.push(e);
  }
  return hatched;
}
