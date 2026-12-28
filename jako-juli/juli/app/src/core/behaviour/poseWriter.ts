/**
 * Writes the pose channels of one motion tick: every body resource is driven by the action that
 * holds its lock (main behaviour phase, travel leg or micro action); what nobody holds returns to
 * the base pose of the current mode. The result is smoothed into the persistent pose.
 */
import { P } from '../params';
import type { PoseChannels } from '../types';
import { basePose, blinkAt, clampPose, copyPose, copyResource, neutralPose, smoothPose } from '../world/pose';
import { currentLeg } from '../world/travel';
import { travelPose } from '../world/travelPose';
import { SURFACE } from '../world/types';
import { DEFS } from './arbiter';
import { microPose } from './micro';
import type { Ctx } from './types';
import { RES, RESOURCE_ORDER } from './types';

const BEAR_AT = P('feet.bearAt');

function stance(c: Ctx, p: PoseChannels): void {
  const [left, right] = c.feet.lifted(c.simTimeMs);
  p.footL.lift = left;
  p.footR.lift = right;
  p.crouch += c.feet.sway(c.simTimeMs);
}

export class PoseWriter {
  private readonly target: PoseChannels = neutralPose();
  private readonly scratch: PoseChannels = neutralPose();

  write(c: Ctx, dtS: number): void {
    const st = c.st;
    const mode = c.world.state.bird.mode;
    const target = this.target;
    const scratch = this.scratch;
    basePose(target, mode);
    // How a bird that is not on its way stands: on both feet or with one drawn up (neuro/feet.ts).
    const stands = mode === 'perched' && !st.travel;
    if (stands) stance(c, target);
    if (!st.paused && st.mainHeld !== 0) {
      basePose(scratch, mode);
      if (stands) stance(c, scratch);
      const tr = st.travel;
      if (tr) travelPose(tr, scratch, currentLeg(tr).sb === SURFACE.ground, c.world);
      else DEFS[st.cur.id].pose(c, scratch);
      this.copyHeld(st.mainHeld, scratch);
    }
    for (const m of st.micro) {
      if (m.id === '') continue;
      copyPose(scratch, target);
      microPose(m, scratch);
      this.copyHeld(m.held, scratch);
    }
    if (target.legBack !== 0) {
      // A leg leaves the perch only as far as the other foot has the weight: a foot still on its way down holds it.
      const now = c.world.state.pose;
      target.legBack *= Math.max(0, 1 - Math.max(0, (target.legBack < 0 ? now.footR : now.footL).lift) / BEAR_AT);
    }
    if (!c.bio.asleep) {
      // Blink reflex: layered on top, needs no lock.
      const blink = blinkAt(c.simTimeMs / 1000);
      if (blink > target.eyeClosed) target.eyeClosed = blink;
    }
    const pose = c.world.state.pose;
    smoothPose(pose, target, dtS);
    clampPose(pose);
  }

  private copyHeld(mask: number, from: PoseChannels): void {
    for (const r of RESOURCE_ORDER) if ((mask & RES[r]) !== 0) copyResource(this.target, from, r);
  }
}
