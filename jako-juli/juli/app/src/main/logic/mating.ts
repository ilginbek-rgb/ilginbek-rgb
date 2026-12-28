/**
 * The vent contact between this bird and the neighbouring bird, as the two programs agreed on
 * 11 Dec 2026 (Codex, Jako's program; see AGENTS.md §4):
 *
 * - Each program measures on its own, from its own body and the vent point in the other's file,
 *   whether the two vents are within VENT_CONTACT_PX of each other in three dimensions, and
 *   publishes the stretch of time it saw that (`ventContact`: the neighbour's session, its own
 *   clock at the first sample, the time stamp of the neighbour's last sample).
 * - A sample counts only while the neighbour's file is 0..SAMPLE_AGE_MAX_MS old and newer than
 *   the last one (a repeated file does not make the stretch longer); a stretch ends when two
 *   counted samples lie more than SAMPLE_GAP_MAX_MS apart, when the file is stale or when the
 *   neighbour's session changes.
 * - The contact is mutual when each program's stretch names the other's session and the two
 *   stretches overlap by a positive time.
 *
 * Mutual contact is a geometry only. This bird's body feels it through the skin of its vent (the
 * hypothalamus, hypo.ts: receptors that adapt, synapses that tire) for as long as it goes on; no
 * sperm passes by it alone: that needs the male's ejaculation and her open cloaca, which neither
 * program shows yet.
 */
import type { NeighbourBird, Vent, VentContact } from './habitat';

/** Largest distance of the two vents, physical px (agreed). */
export const VENT_CONTACT_PX = 2;
/** Oldest neighbour file a sample may be taken from, ms (agreed). */
export const SAMPLE_AGE_MAX_MS = 1200;
/** Longest time between two counted samples of one stretch, ms (agreed). */
export const SAMPLE_GAP_MAX_MS = 1500;
/** Angle by which Jako's program looks down on its scene (agreed, its EyePose). */
export const PEER_TILT_DEG = 21;
/** Share of this bird's depth that shows as height in its own projection (agreed). */
export const OWN_DEPTH_DROP = 0.3;

/** A vent in a frame both programs can compare: x right, `down` from the branch, depth. */
export interface CommonVent {
  x: number;
  down: number;
  depth: number;
}

/** This bird's vent in the common frame; `perchMidY` the middle of its branch, physical px. */
export function ownCommon(v: Vent, perchMidY: number): CommonVent {
  return { x: v.x, down: v.y - perchMidY - OWN_DEPTH_DROP * v.z, depth: v.z };
}

/** The neighbour's vent turned out of its program's tilted view into the common frame. */
export function peerCommon(v: Vent, perchMidY: number): CommonVent {
  const t = (PEER_TILT_DEG * Math.PI) / 180;
  const dy = v.y - perchMidY;
  return { x: v.x, down: Math.cos(t) * dy - Math.sin(t) * v.z, depth: Math.sin(t) * dy + Math.cos(t) * v.z };
}

export function ventDistance(a: CommonVent, b: CommonVent): number {
  return Math.hypot(a.x - b.x, a.down - b.down, a.depth - b.depth);
}

/**
 * Keeps this bird's own measured stretch of vent contact. Only a stretch still being measured is
 * published: when it ends (the vents apart, a stale or reversed clock, a gap on either side, another
 * session, flight) nothing is, so that an old contact is never read as one of now.
 */
export class VentContactTracker {
  private stretch: VentContact | null = null;
  private lastLocalMs = -Infinity;
  private lastPeerMs = -Infinity;

  /** The stretch being measured, when it has a positive length; otherwise null. */
  get current(): VentContact | null {
    return this.stretch && this.stretch.toUtcMs > this.stretch.fromUtcMs ? { ...this.stretch } : null;
  }

  /**
   * One look at the neighbour: `localMs` this program's clock, `own` this bird's vent (null in
   * flight), `perchMidY` the middle of this bird's branch (physical px).
   */
  sample(localMs: number, own: Vent | null, neighbour: NeighbourBird | null, perchMidY: number): void {
    const peer = neighbour?.vent;
    if (!neighbour || !peer || !own) return this.cut();
    if (this.stretch && this.stretch.peerSession !== neighbour.session) this.cut();
    const age = localMs - neighbour.utcMs;
    if (age < 0 || age > SAMPLE_AGE_MAX_MS) return this.cut();
    if (this.stretch) {
      // A clock that runs backwards on either side ends the stretch.
      if (localMs < this.lastLocalMs || neighbour.utcMs < this.lastPeerMs) return this.cut();
      // The same file again: neither a new sample nor a break.
      if (neighbour.utcMs === this.lastPeerMs) return;
      // Too long since the last counted sample, on either clock.
      if (localMs - this.lastLocalMs > SAMPLE_GAP_MAX_MS || neighbour.utcMs - this.lastPeerMs > SAMPLE_GAP_MAX_MS) this.cut();
    }
    if (ventDistance(ownCommon(own, perchMidY), peerCommon(peer, perchMidY)) > VENT_CONTACT_PX) return this.cut();
    if (!this.stretch) this.stretch = { peerSession: neighbour.session, fromUtcMs: localMs, toUtcMs: neighbour.utcMs };
    else this.stretch.toUtcMs = neighbour.utcMs;
    this.lastLocalMs = localMs;
    this.lastPeerMs = neighbour.utcMs;
  }

  /** Ends the stretch: nothing is published until a new one has a length. */
  private cut(): void {
    this.stretch = null;
    this.lastLocalMs = -Infinity;
    this.lastPeerMs = -Infinity;
  }
}

/**
 * How long the two programs' own stretches overlap (ms), when each names the other's session;
 * 0 when they do not.
 */
export function mutualOverlapMs(own: VentContact | null, ownSession: string, neighbour: NeighbourBird | null): number {
  const theirs = neighbour?.ventContact;
  if (!own || !theirs || !neighbour) return 0;
  if (own.peerSession !== neighbour.session || theirs.peerSession !== ownSession) return 0;
  return Math.max(0, Math.min(own.toUtcMs, theirs.toUtcMs) - Math.max(own.fromUtcMs, theirs.fromUtcMs));
}

/**
 * How much the mutual overlap of this bird's own stretch has grown since it was last asked
 * (seconds), or null when it has not: the time the vent's skin has been pressed since then.
 */
export class MutualContactMeter {
  private stretchFrom = Number.NaN;
  private toldMs = 0;

  grown(own: VentContact | null, ownSession: string, neighbour: NeighbourBird | null): number | null {
    if (!own) return null;
    if (own.fromUtcMs !== this.stretchFrom) {
      this.stretchFrom = own.fromUtcMs;
      this.toldMs = 0;
    }
    const overlap = mutualOverlapMs(own, ownSession, neighbour);
    if (overlap <= this.toldMs) return null;
    const grown = overlap - this.toldMs;
    this.toldMs = overlap;
    return grown / 1000;
  }
}
