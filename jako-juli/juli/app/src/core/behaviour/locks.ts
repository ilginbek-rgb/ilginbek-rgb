/**
 * Body-resource locks. Masks are acquired all-or-nothing by the Brain; this module names the
 * resources and checks the invariant every tick:
 *   1. no resource is held twice (main behaviour, body micro, voice micro are pairwise disjoint);
 *   2. no phase runs without its locks (a paused main phase holds nothing and needs nothing);
 *   3. an idle micro slot holds nothing, an active one holds what its action needs.
 */
import type { BodyResource } from '../types';
import type { BehaviourState } from './types';
import { RES, RESOURCE_ORDER } from './types';

export function maskNames(mask: number): BodyResource[] {
  return RESOURCE_ORDER.filter((r) => (mask & RES[r]) !== 0);
}

/**
 * Returns a description of the first violation, or null when the invariant holds.
 * `mainRequired` is the lock mask of the phase in progress, `microRequired` those of the two
 * micro slots (0 for an idle slot).
 */
export function checkLocks(
  st: BehaviourState,
  mainRequired: number,
  microRequired: readonly [number, number],
): string | null {
  const a = st.mainHeld;
  const b = st.micro[0].held;
  const v = st.micro[1].held;
  const twice = (a & b) | (a & v) | (b & v);
  if (twice !== 0) return `resource held twice: ${maskNames(twice).join(',')}`;
  if (st.paused) {
    if (a !== 0) return `paused phase still holds ${maskNames(a).join(',')}`;
  } else if ((mainRequired & ~a) !== 0) {
    return `phase ${st.cur.id}/${st.cur.phase} runs without ${maskNames(mainRequired & ~a).join(',')}`;
  } else if ((a & ~mainRequired) !== 0) {
    return `phase ${st.cur.id}/${st.cur.phase} holds unneeded ${maskNames(a & ~mainRequired).join(',')}`;
  }
  for (let i = 0; i < 2; i++) {
    const slot = st.micro[i as 0 | 1];
    const need = microRequired[i as 0 | 1];
    if (slot.id === '') {
      if (slot.held !== 0) return `idle micro slot ${i} holds ${maskNames(slot.held).join(',')}`;
    } else if ((need & ~slot.held) !== 0) {
      return `micro ${slot.id} runs without ${maskNames(need & ~slot.held).join(',')}`;
    }
  }
  return null;
}
