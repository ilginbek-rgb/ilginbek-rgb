/**
 * Seam between the overlay scene and whatever bird model is loaded.
 * The placeholder rig implements it today; a GLB adapter can implement the same interface later.
 *
 * World convention shared by every implementation:
 *   world x = room DIP x, world y = -(room DIP y), world z points at the viewer,
 *   1 world unit = 1 DIP. `update` positions and scales `object3d` from the kinematics itself.
 */
import type { Object3D } from 'three';
import type { BirdKinematics, Snapshot } from '../../core/types';
import type { SkinSource } from './placeholderRig';

/** Circle in room DIP (y down). `part`: which part of the body it covers. */
export interface HitCircle {
  x: number;
  y: number;
  r: number;
  part?: 'body' | 'head' | 'neck' | 'tail' | 'foot' | 'wing';
}

/** A part of the drawn bird and the upright rectangle it takes up on screen, room DIP (y down). */
export interface PartBox {
  part: NonNullable<HitCircle['part']>;
  x: number;
  y: number;
  width: number;
  height: number;
}

/** Rectangle in room DIP (y down): `y` is its top. */
export interface RestBox {
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface BirdRig {
  readonly object3d: Object3D;
  /** true for the code-built stand-in; the overlay then shows the "GEÇİCİ MODEL" tag. */
  readonly placeholder: boolean;
  /**
   * Draw the bird exactly as the core describes it. Only smoothing and small secondary motion
   * may be added here.
   */
  update(kin: BirdKinematics, appearance: Snapshot['appearance'], dtS: number): void;
  /** Circles in room DIP that cover the bird as currently posed. */
  hitProxies(): HitCircle[];
  /**
   * After `update`: each part of the bird as drawn now, the rectangle its visible surface takes up
   * on screen (from the vertices of the posed model, not estimated). Decides nothing.
   */
  partBoxes?(): PartBox[];
  /** The vent (cloaca) of the drawn skin, room DIP (y down, z depth); null without the model. */
  ventPoint?(): { x: number; y: number; z: number } | null;
  /** The nearest and farthest drawn point of the body from the viewer, as of the last partBoxes (room DIP, larger is nearer). */
  bodyDepth?(): { near: number; far: number } | null;
  /** Radius of the surface under the feet in DIP (0 = flat). Drives the toe wrap. */
  setPerchRadius?(dip: number): void;
  /**
   * After `update`: the solid things near a standing bird (rectangles in room DIP, y down). Its
   * tail is a body part too and cannot be inside them: where it would be, it rests against them
   * and is pushed up (as a tail hanging over the rim of a bowl). Decides nothing.
   */
  restTail?(things: readonly RestBox[], dtS: number): void;
  /** Put a prepared model on the skeleton (see modelSkin.ts); `placeholder` turns false. */
  attachSkin?(skin: SkinSource): void;
  dispose(): void;
}
