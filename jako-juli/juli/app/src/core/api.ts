/**
 * Public surface of the simulation core. The Electron main process (and tests, sim-cli)
 * talk to the core only through this interface. Implemented by `Simulation` in
 * src/core/sim/simulation.ts, which must export:
 *
 *   export class Simulation implements ISimulation {
 *     static createNew(opts: NewSimOptions): Simulation;
 *     static restore(state: SimState, env: HostEnv): Simulation;
 *   }
 */
import type {
  Command,
  CommandResult,
  OfflineReport,
  RoomSpec,
  Sex,
  SimEvent,
  SimState,
  Snapshot,
} from './types';

export interface HostEnv {
  rooms: RoomSpec[];
  /** Minutes east of UTC of the host's local time zone. */
  tzOffsetMin: number;
}

export interface NewSimOptions extends HostEnv {
  seed: number;
  /** Real wall-clock time at creation, ms epoch. Sim time starts here. */
  nowRealMs: number;
  name?: string;
  /** The bird's sex; a female when not given. */
  sex?: Sex;
}

export interface ISimulation {
  /**
   * Advance by `realDtMs` of real time: sim time moves by realDtMs * speed (0 when paused).
   * `wallNowMs` (real epoch ms) lets the circadian phase re-entrain to the wall clock at x1.
   * Internally sub-steps (motion tick 50 ms sim, bio tick 1..60 s sim).
   */
  advance(realDtMs: number, wallNowMs?: number): SimEvent[];
  /**
   * Advance by exact sim seconds, ignoring speed and pause (tests, sim-cli, offline catch-up).
   * `coarse: true` uses abstract kinematics and large bio steps.
   */
  advanceSim(simSeconds: number, opts?: { coarse?: boolean }): SimEvent[];
  command(cmd: Command): CommandResult;
  snapshot(): Snapshot;
  /** Deep, JSON-safe copy of the full persistent state. */
  getState(): SimState;
  /** Display layout changed. Keeps the bird inside an existing room; may emit 'rehomed'. */
  setRooms(rooms: RoomSpec[]): SimEvent[];
  /** Apply the configured offline policy for `elapsedRealMs` of closed time. */
  applyOffline(elapsedRealMs: number): OfflineReport;
}
