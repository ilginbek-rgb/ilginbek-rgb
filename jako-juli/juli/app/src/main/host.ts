/**
 * The simulation host of the main process: owns the Simulation and the SaveStore, runs the
 * monotonic host loop, applies the offline policy, decides when to save and fans snapshots and
 * events out to a sink. No Electron import: the Electron shell (app.ts) drives `tick()` from a
 * timer and supplies the sink, and integration tests drive it directly.
 */
import { randomInt } from 'node:crypto';
import type { Command, CommandResult, OfflineReport, RoomSpec, SimEvent, SimState, Snapshot } from '../core/types';
import type { WorldState } from '../core/world/types';
import { OUTSIDE_PREFIX } from '../core/world/world';
import { Simulation } from '../core/sim/simulation';
import { foveaAim } from '../core/neuro/retina';
import type { GazeTrace } from './logic/gazeTrace';
import type { BackupInfo } from '../shared/ipc';
import { AutosaveThrottle, AUTOSAVE_DEFAULTS } from './logic/autosave';
import { CameraSteadiness } from './logic/cameraSteadiness';
import { RatePeaks } from './logic/ratePeaks';
import type { AutosaveOptions } from './logic/autosave';
import { closedTimeMs, MIN_OFFLINE_MS, planDelta, snapshotIntervalMs } from './logic/hostClock';
import { isImportantCommand } from './logic/validate';
import { SaveStore, SaveStoreError } from './persist/store';
import type { LoadResult } from './persist/store';

export interface HostSink {
  snapshot(s: Snapshot): void;
  events(e: SimEvent[]): void;
}

export interface SimHostOptions {
  storeDir: string;
  /** Real wall clock, epoch ms. */
  nowWall(): number;
  /** Monotonic clock, ms (process.hrtime in the shell). */
  nowMono(): number;
  tzOffsetMin(): number;
  sink: HostSink;
  log(msg: string): void;
  /** Fixed seed for a new bird (tests, E2E); otherwise crypto.randomInt. */
  seed?: number;
  autosave?: AutosaveOptions;
  /** Closed gaps at least this long get a 'pre-offline' backup first (default 10 min). */
  gapBackupMs?: number;
  /** The gaze trace (main/logic/gazeTrace.ts): absent, none. It is given only what the shell has anyway. */
  gazeTrace?: GazeTrace;
}

export interface StartInfo {
  firstRun: boolean;
  load: Pick<LoadResult, 'source' | 'problemsTr' | 'recoveredFrom' | 'savedAtRealMs'>;
  offline: OfflineReport | null;
}

/** What the periodic brain line of the log is made of, each value as it is written. */
export interface BrainLogFields {
  livedMin: number | string;
  /** The loudest band since the last line ('-34.6 dBFS'), or 'nothing arrived'. */
  peak: string;
  arousal: number | string;
  nerveHz: number | string;
  fieldLHz: number | string;
  memoryHz: number | string;
  orderHz: number | string;
  /** The last look of the gaze circuit in its short form (`lookCode`). */
  look: string;
  /** What the bird is doing (its Turkish label). */
  doing: string;
}

/**
 * The periodic brain line of the log, without the stamp and the '[papagan] ' the log file adds.
 * app.ts writes one every 20 s while the bird hears; shellLogFile.test.ts holds its longest form
 * to the size that lets the two log files keep four days of it.
 */
export function brainLogLine(f: BrainLogFields): string {
  return `brain: heard ${f.livedMin} min, loudest band since last line ${f.peak}, arousal ${f.arousal}, nerve ${f.nerveHz} Hz, field L ${f.fieldLHz} Hz, memory ${f.memoryHz} Hz, order ${f.orderHz} Hz, look ${f.look}, doing: ${f.doing}`;
}

/**
 * A look of the gaze circuit in the log's short form: 'g' and the posture group that won the race
 * (row * 7 + k + 3: row 0 down, 1 level, 2 up; k = -3..3, > 0 turned towards the viewer;
 * neuro/gaze.ts), then the side of the screen the head turned to (R, L), as the direction read
 * from the map round the winner gives it; '-' for no look yet. The direction itself, which lies
 * within half a step of the winner's grid point, is in the panel's row gaze.last.
 */
export function lookCode(posture: number, side: number): string {
  if (!Number.isInteger(posture) || posture < 0) return '-';
  return `g${posture}${side > 0 ? 'R' : side < 0 ? 'L' : ''}`;
}

/**
 * A place field in the log's short form: 'f' and the field (level * 12 + column: level 0 on the
 * floor, 1 low and 2 high above it; columns from the left; world/sight.ts fieldAt); '-' for none.
 */
export function escapeCode(field: number): string {
  return Number.isInteger(field) && field >= 0 ? `f${field}` : '-';
}

export class SimHost {
  private sim!: Simulation;
  private store: SaveStore;
  private throttle: AutosaveThrottle;
  private lastMono = 0;
  private lastSnapshotMono = -Infinity;
  private stopped = true;
  private shut = false;
  private observers = new Set<(e: SimEvent[]) => void>();
  private rooms: RoomSpec[] = [];
  noticesTr: string[] = [];
  offlineReport: OfflineReport | null = null;
  /** The shell said the bird lives in real time (command `live`): a bird that replaces it (backup, new bird) does too. */
  private live = false;
  /** How many times a bird was opened from a file in this run: whoever tells it of its surroundings tells it again then. */
  openings = 0;
  /** It was opened on a place another program draws, and has not been told yet whether that is there. */
  private untold = false;
  readonly stats = { saves: 0, saveFailures: 0, gaps: 0, lastSaveReason: '' };

  constructor(private readonly o: SimHostOptions) {
    this.store = new SaveStore(o.storeDir, { nowMs: o.nowWall });
    this.throttle = new AutosaveThrottle(o.nowMono(), o.autosave ?? AUTOSAVE_DEFAULTS);
  }

  /* ------------------------------ start-up ------------------------------ */

  start(rooms: RoomSpec[]): StartInfo {
    this.rooms = rooms;
    const load = this.store.load();
    this.noticesTr = load.source === 'main' && load.problemsTr.length === 0 ? [] : [...load.problemsTr];
    const named = load.recoveredFrom !== undefined && load.problemsTr.some((t) => t.includes(load.recoveredFrom as string));
    if ((load.source === 'prev' || load.source === 'backup') && !named) {
      this.noticesTr.unshift(`Kayıt dosyası bozuk ya da okunamadı; durum ${load.recoveredFrom ?? 'yedekten'} dosyasından geri getirildi.`);
    }
    let firstRun = false;
    if (load.state) {
      try {
        this.sim = Simulation.restore(load.state, this.env());
        this.opened(load.state);
      } catch (err) {
        this.o.log(`restore failed: ${String(err)}`);
        this.noticesTr.push('Kayıt yüklenemedi; yeni bir papağan oluşturuldu. Eski dosyalar yedeklerde duruyor.');
        this.sim = this.createNew();
        firstRun = true;
      }
    } else {
      this.sim = this.createNew();
      firstRun = true;
    }
    if (this.store.blockedReasonTr) this.noticesTr.push('Bu oturumdaki değişiklikler kaydedilmeyecek.');
    const st = this.sim.getState();
    const elapsed = firstRun ? 0 : closedTimeMs(this.o.nowWall(), load.savedAtRealMs);
    if (!firstRun && !st.paused && elapsed >= MIN_OFFLINE_MS) this.applyClosedTime(elapsed, true);
    this.lastMono = this.o.nowMono();
    this.stopped = false;
    this.save(firstRun ? 'first-run' : 'start', true);
    this.pushSnapshot(true);
    return {
      firstRun,
      load: { source: load.source, problemsTr: load.problemsTr, recoveredFrom: load.recoveredFrom, savedAtRealMs: load.savedAtRealMs },
      offline: this.offlineReport,
    };
  }

  /** A bird was opened from `saved`: the log says so when the place under its feet was not found (§269). */
  private opened(saved: SimState): void {
    this.openings++;
    const was = (saved.world as WorldState).bird.surfaceId;
    const now = this.sim.snapshot().bird.surfaceId;
    this.untold = now !== null && now.startsWith(OUTSIDE_PREFIX);
    if (was !== now) this.o.log(`opening: the place under the bird, ${was ?? 'air'}, was not found in this save's room; it is on ${now ?? 'air'}`);
  }

  private env(): { rooms: RoomSpec[]; tzOffsetMin: number } {
    return { rooms: this.rooms, tzOffsetMin: this.o.tzOffsetMin() };
  }

  private createNew(): Simulation {
    const seed = this.o.seed ?? randomInt(1, 2 ** 31 - 1);
    return Simulation.createNew({ ...this.env(), seed, nowRealMs: this.o.nowWall() });
  }

  /** Closed time (app off, machine suspended, event loop blocked): backup, then the offline policy. */
  private applyClosedTime(ms: number, atStart: boolean): void {
    if (atStart || ms >= (this.o.gapBackupMs ?? 600_000)) {
      try {
        this.store.backupNow('pre-offline');
      } catch (err) {
        if (!(err instanceof SaveStoreError)) throw err;
        this.o.log(`pre-offline backup skipped: ${err.messageTr}`);
      }
    }
    this.offlineReport = this.sim.applyOffline(ms);
    this.stats.gaps++;
    this.dispatch([{ type: 'note', textTr: this.offlineReport.linesTr[0] ?? 'Kapalı kalınan süre uygulandı.' }]);
  }

  /* ------------------------------ host loop ------------------------------ */

  /** One host-loop iteration; call every ~50 ms. */
  tick(): void {
    if (this.stopped) return;
    const now = this.o.nowMono();
    const plan = planDelta(now - this.lastMono);
    this.lastMono = now;
    if (plan.kind === 'step') this.dispatch(this.sim.advance(plan.ms, this.o.nowWall()));
    else if (plan.kind === 'gap') {
      if (this.sim.getState().paused) this.o.log(`gap of ${Math.round(plan.ms)} ms while paused: nothing to apply`);
      else this.applyClosedTime(plan.ms, false);
    }
    this.pushSnapshot(false);
    const reason = this.throttle.due(now);
    if (reason) this.save(reason, false);
  }

  /** Stops stepping (machine going to sleep). */
  suspend(): void {
    this.requestSave('suspend');
    this.stopped = true;
  }

  /** Asks for a save; it is written now unless the last one was less than 5 s ago. */
  requestSave(reason: string): void {
    this.throttle.request(reason);
    const due = this.throttle.due(this.o.nowMono());
    if (due) this.save(due, false);
  }

  /** Machine woke up: the sleeping time is closed time. */
  resume(sleptWallMs: number): void {
    if (!this.stopped || this.shut) return;
    this.stopped = false;
    this.lastMono = this.o.nowMono();
    if (sleptWallMs >= MIN_OFFLINE_MS && !this.sim.getState().paused) this.applyClosedTime(sleptWallMs, false);
    this.pushSnapshot(true);
  }

  private pushSnapshot(force: boolean): void {
    const now = this.o.nowMono();
    const s = this.sim.snapshot();
    // The gaze trace reads three rates of this snapshot, made on every tick in any case.
    const trace = this.o.gazeTrace;
    if (trace?.active) {
      const v = (key: string): unknown => s.vitals.find((r) => r.key === key)?.value;
      trace.rates(now, v('brain.rate.LF'), v('brain.rate.RM'), v('brain.rate.FM'));
    }
    const interval = snapshotIntervalMs(s.paused, s.behaviour.id === 'sleep');
    if (!force && now - this.lastSnapshotMono < interval) return;
    this.lastSnapshotMono = now;
    // What reaches the senses, for the panel's "İzle" tab (a momentary reading, not saved).
    s.perception = this.sim.perception();
    this.o.sink.snapshot(s);
  }

  private dispatch(events: SimEvent[]): void {
    if (events.length === 0) return;
    this.o.sink.events(events);
    for (const cb of this.observers) cb(events);
  }

  /** E2E: see every event batch. Returns the unsubscribe function. */
  observe(cb: (e: SimEvent[]) => void): () => void {
    this.observers.add(cb);
    return () => this.observers.delete(cb);
  }

  /* ------------------------------ commands ------------------------------ */

  command(cmd: Command): CommandResult {
    if (cmd.type === 'live') this.live = cmd.on === true;
    if (cmd.type === 'hear') {
      for (const f of cmd.frames) for (const b of f.bands) if (b > this.earPeakDb) this.earPeakDb = b;
    }
    if (cmd.type === 'pointer') this.pointerSamples += 1;
    const shares: Array<number | null> = [];
    if (cmd.type === 'see') {
      // For the log only: how many frames came, and how much of the view changed from one to the next.
      for (const f of cmd.frames) {
        this.eyeFrames += 1;
        const last = this.eyeLast;
        let share: number | null = null;
        if (last && last.length === f.cells.length) {
          let changed = 0;
          for (let i = 0; i < f.cells.length; i++) if (Math.abs((f.cells[i] as number) - (last[i] as number)) > 0.06) changed += 1;
          share = changed / f.cells.length;
          this.eyeChange = Math.max(this.eyeChange, share);
        }
        shares.push(share);
        this.eyeLast = f.cells;
        this.camera.add(f.cells, f.colour, f);
      }
      this.eyePeaks.add((key) => this.sim.regionRate(key));
    }
    const under = this.untold ? this.sim.snapshot().bird.surfaceId : null;
    const r = this.sim.command(cmd);
    // The first it is told of its surroundings since it was opened (a paused bird when it goes on).
    if (this.untold && (cmd.type === 'outside' || cmd.type === 'setPaused') && !this.sim.getState().paused) {
      this.untold = false;
      const now = this.sim.snapshot().bird.surfaceId;
      if (under !== null && under.startsWith(OUTSIDE_PREFIX) && now !== under) this.o.log(`opening: the place under the bird, ${under}, is not there any more; it comes down from where it is`);
    }
    // The gaze trace: only frames the brain was given.
    if (cmd.type === 'see' && r.ok && this.o.gazeTrace) {
      const now = this.o.nowMono();
      cmd.frames.forEach((f, k) => this.o.gazeTrace?.frame(now, f.dtS, f.aim, shares[k] ?? null));
    }
    if (r.ok && isImportantCommand(cmd)) this.requestSave(cmd.type);
    // What the bird hears and sees arrives several times a second and shows only through what it does next.
    if (cmd.type !== 'hear' && cmd.type !== 'see' && cmd.type !== 'outside') this.pushSnapshot(true);
    return r;
  }

  /** true while a window is feeding the bird's ear. */
  /** Loudest band level the ear has delivered since the last log line, dBFS. */
  private earPeakDb = Number.NEGATIVE_INFINITY;

  /**
   * One line on what the neural brain is doing, for the log; null while the bird is deaf. Before
   * what the bird is doing it gives the last look of the gaze circuit in its short form
   * (`lookCode`; the panel's row gaze.last says it in words). The field the last escape race
   * chose is in the near line, where the startles are.
   */
  brainLine(): string | null {
    const snap = this.sim.snapshot();
    if (!snap.senses.microphone) return null;
    const v = (key: string): number | string => snap.vitals.find((r) => r.key === key)?.value ?? '?';
    const peak = Number.isFinite(this.earPeakDb) ? `${this.earPeakDb} dBFS` : 'nothing arrived';
    this.earPeakDb = Number.NEGATIVE_INFINITY;
    const ix = this.sim.lastLookAndEscape();
    return brainLogLine({
      livedMin: v('brain.lived'),
      peak,
      arousal: v('brain.arousal'),
      nerveHz: v('brain.rate.AN'),
      fieldLHz: v('brain.rate.L'),
      memoryHz: v('brain.rate.NE'),
      orderHz: v('brain.rate.SQ'),
      look: lookCode(ix.posture, ix.side),
      doing: snap.behaviour.labelTr,
    });
  }

  micLive(): boolean {
    return this.sim.snapshot().senses.microphone;
  }

  /** Pointer samples since the last log line, and the startle count at that line. */
  private pointerSamples = 0;
  private startlesLogged = -1;

  /**
   * One line on the pointer and the startle reflex, for the log; null when the pointer did not
   * move and the bird did not startle since the last line. Numbers only: which sense a startle
   * came from is not told apart here. It ends with the place field the last escape race chose,
   * in its short form (`escapeCode`; the panel's row place.escape says it in words).
   */
  /** The reproductive body and its hypothalamus, read from the panel rows (null for a male bird). */
  reproLine(): string | null {
    const rows = this.sim.snapshot().vitals;
    const v = (key: string): number | string => rows.find((r) => r.key === key)?.value ?? '?';
    if (!rows.some((r) => r.key === 'repro.gnrh')) return null;
    return (
      `repro: maturity ${v('repro.maturity')} (puberty ${v('repro.pubertyYears')} y), longDay ${v('repro.t3')}, ` +
      `GnRH ${v('repro.gnrh')} VIP ${v('repro.vip')} POM ${v('repro.pom')}, LH ${v('repro.lh')} FSH ${v('repro.fsh')} PRL ${v('repro.prl')}, ` +
      `E2 ${v('repro.e2')} pg/mL P4 ${v('repro.p4')}, small follicles ${v('repro.small')}, yolk [${v('repro.follicles')}], oviduct ${v('repro.oviduct')}, ` +
      `iCa ${v('repro.caIon')} mmol/L, medullary ${v('repro.medullary')} g, sperm ${v('repro.sperm')}, eggs laid ${v('repro.eggsLaid')}, brood ${v('repro.brood')}`
    );
  }

  nearLine(): string | null {
    const startles = this.sim.getStats().startles;
    const since = this.startlesLogged < 0 ? 0 : startles - this.startlesLogged;
    this.startlesLogged = startles;
    const samples = this.pointerSamples;
    this.pointerSamples = 0;
    if (samples === 0 && since === 0) return null;
    const v = (key: string): number | string => this.sim.snapshot().vitals.find((r) => r.key === key)?.value ?? '?';
    return `near: ${samples} pointer samples since last line, startles since last line ${since} (any sense), startle synapses: pointer ${v('brain.nearReflexGain')}, sound ${v('brain.reflexGain')}, last escape ${escapeCode(this.sim.lastLookAndEscape().escapeField)}`;
  }

  /** true while a window is feeding the bird's eye. */
  cameraLive(): boolean {
    return this.sim.snapshot().senses.camera;
  }

  /** Frames the eye has delivered since the last log line, and the largest part of the view that changed in one of them. */
  private eyeFrames = 0;
  private eyeChange = 0;
  private eyeLast: number[] | null = null;
  /** How unsteady the camera's picture is from frame to frame (numbers for the eye line only). */
  private readonly camera = new CameraSteadiness();
  /** The highest rates of the cells that answer to a change of the picture (for the eye line only). */
  private readonly eyePeaks = new RatePeaks([['RG', 'retina'], ['TE', 'tectum'], ['VE', 'visual memory'], ['FG', 'fovea'], ['MD', 'motion']]);

  /** One line on what the bird's eye is doing, for the log; null while the camera is off. Numbers only. */
  eyeLine(): string | null {
    const snap = this.sim.snapshot();
    if (!snap.senses.camera) return null;
    const v = (key: string): number | string => snap.vitals.find((r) => r.key === key)?.value ?? '?';
    // The mean light of the last view (one number): tells a dark or covered camera from a room.
    let light = 0;
    if (this.eyeLast) for (const c of this.eyeLast) light += c / this.eyeLast.length;
    // The finer eye (fovea, colour, edges, motion, shape memory) as well: rates and how far the shape synapses have moved.
    const perceived = this.sim.perception();
    const shape = perceived.shapeChange;
    const fmt = (x: number | undefined, digits: number): string => (x !== undefined && Number.isFinite(x) ? x.toFixed(digits) : '?');
    const aim = foveaAim(snap.bird.pose.headYaw, snap.bird.pose.headPitch, snap.bird.facing, snap.bird.mode);
    const line =
      `eye: ${this.eyeFrames} frames since last line, mean light ${light.toFixed(2)}, largest change between two frames ${Math.round(100 * this.eyeChange)}% of the view, ${v('brain.eye')}, retina ${v('brain.rate.RG')} Hz, tectum ${v('brain.rate.TE')} Hz, visual memory ${v('brain.rate.VE')} Hz, learned gain ${v('brain.sightGain')}` +
      `; fine: fovea ${v('brain.rate.FG')} Hz, colour ${v('brain.rate.CO')} Hz, edges ${v('brain.rate.WS')} Hz, motion ${v('brain.rate.MD')} Hz, shape memory ${v('brain.rate.VM')} Hz, shape synapses moved ${Number.isFinite(shape) ? (100 * shape).toFixed(1) : '?'}%` +
      `; centre: retina ${v('brain.rate.FC')} Hz, edges ${v('brain.rate.WC')} Hz, complex ${v('brain.rate.CX')} Hz` +
      `; recognition: large field ${v('brain.rate.LF')} Hz, memory ${v('brain.rate.RM')} Hz, familiarity x${fmt(perceived.recognitionGain, 3)}, synapses moved ${fmt(100 * (perceived.recognitionChange ?? NaN), 1)}%, contacts grown: social drive ${fmt(100 * (perceived.recognitionContacts?.social ?? NaN), 2)}%, arousal ${fmt(100 * (perceived.recognitionContacts?.arousal ?? NaN), 2)}%` +
      // The figure in the fovea (slice 5a): where the fovea lies in the picture (-1..1 from the middle, x + right, y + up), its motion cells, their wide inhibition, the shape edge cells,
      // the colour squares' change cells, side cells, inside cells and figure colour cells, and the change transmitter.
      `; figure: fovea at ${fmt(aim.x, 2)} ${fmt(aim.y, 2)}, its squares the picture reaches ${perceived.foveaLight ? perceived.foveaLight.filter((x) => x >= 0).length : '?'}/${perceived.foveaCols}x${perceived.foveaRows}, motion ${v('brain.rate.FM')} Hz, wide inhibition ${v('brain.rate.FMI')} Hz, shape edges ${v('brain.rate.FE')} Hz, colour change ${v('brain.rate.FX')} Hz, sides ${v('brain.rate.FD')} Hz, inside ${v('brain.rate.FI')} Hz, figure colour ${v('brain.rate.FK')} Hz, change transmitter ${fmt(perceived.recognitionGate, 3)}`;
    const camera = this.camera.line();
    this.eyeFrames = 0;
    this.eyeChange = 0;
    const peaks = this.eyePeaks.line();
    return camera === null ? `${line}; ${peaks}` : `${line}; ${peaks}; ${camera}`;
  }

  setRooms(rooms: RoomSpec[]): SimEvent[] {
    this.rooms = rooms;
    const events = this.sim.setRooms(rooms);
    this.dispatch(events);
    this.pushSnapshot(true);
    return events;
  }

  /** Exact sim seconds (E2E waits); events go through the normal dispatch. */
  advanceSim(simSeconds: number, coarse = false): SimEvent[] {
    const events = this.sim.advanceSim(simSeconds, { coarse });
    this.dispatch(events);
    this.pushSnapshot(true);
    return events;
  }

  snapshot(): Snapshot {
    return this.sim.snapshot();
  }

  getState(): SimState {
    return this.sim.getState();
  }

  isPaused(): boolean {
    return this.sim.getState().paused;
  }

  /* ------------------------------ persistence ------------------------------ */

  /** Writes the save. Automatic saves respect the 5 s gap; `forced` ones always write. */
  save(reason: string, forced: boolean): boolean {
    const now = this.o.nowMono();
    if (!forced && this.throttle.due(now) === null) return false;
    try {
      this.store.save(this.sim.getState());
      this.stats.saves++;
      this.stats.lastSaveReason = reason;
      this.throttle.markSaved(now);
      return true;
    } catch (err) {
      this.stats.saveFailures++;
      this.throttle.markSaved(now);
      this.o.log(`save failed (${reason}): ${err instanceof SaveStoreError ? err.messageTr : String(err)}`);
      return false;
    }
  }

  listBackups(): BackupInfo[] {
    return this.store.listBackups();
  }

  restoreBackup(file: string): { ok: boolean; messageTr?: string } {
    this.save('pre-restore', true);
    const r = this.store.restoreBackup(file);
    if (!r.state) return { ok: false, messageTr: r.problemsTr.join(' ') || 'Yedek geri yüklenemedi.' };
    try {
      this.sim = Simulation.restore(r.state, this.env());
      this.opened(r.state);
      if (this.live) this.sim.command({ type: 'live', on: true });
    } catch (err) {
      this.o.log(`restore of backup failed: ${String(err)}`);
      return { ok: false, messageTr: 'Yedek okunabildi ama simülasyon onu açamadı.' };
    }
    this.offlineReport = null;
    this.pushSnapshot(true);
    return { ok: true, messageTr: r.problemsTr.join(' ') };
  }

  exportTo(destPath: string): { ok: boolean; path?: string; messageTr?: string } {
    this.save('export', true);
    try {
      this.store.exportTo(destPath);
      return { ok: true, path: destPath };
    } catch (err) {
      return { ok: false, messageTr: err instanceof SaveStoreError ? err.messageTr : 'Dışa aktarma başarısız oldu.' };
    }
  }

  /** Deletes every save file and starts a new, unnamed bird. */
  deleteAll(): { ok: boolean; messageTr?: string } {
    try {
      this.store.deleteAll();
    } catch (err) {
      this.o.log(`deleteAll failed: ${String(err)}`);
      return { ok: false, messageTr: 'Kayıt dosyaları silinemedi.' };
    }
    this.store = new SaveStore(this.o.storeDir, { nowMs: this.o.nowWall });
    this.sim = this.createNew();
    if (this.live) this.sim.command({ type: 'live', on: true });
    this.offlineReport = null;
    this.noticesTr = [];
    this.save('new-bird', true);
    this.pushSnapshot(true);
    return { ok: true, messageTr: 'Tüm kayıtlar silindi; yeni bir papağan seni bekliyor.' };
  }

  /** Final synchronous save on quit/shutdown; the loop stops. */
  shutdown(reason: string): void {
    if (this.shut) return;
    this.shut = true;
    this.stopped = true;
    this.save(reason, true);
  }
}
