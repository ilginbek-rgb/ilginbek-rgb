/**
 * Public surface of the bird rig. A future GLB adapter exports another factory returning the
 * same `BirdRig`; the overlay only ever talks to that interface.
 */
export type { BirdRig, HitCircle } from './types';
export { createPlaceholderRig } from './placeholderRig';
export type { PlaceholderBirdRig, SkinSource } from './placeholderRig';
export { approxBirdCircles, STAND_CENTRE_HEIGHT } from './proxies';
