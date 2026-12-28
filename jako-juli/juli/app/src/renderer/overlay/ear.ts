/**
 * The bird's ear. The microphone signal is split into frequency bands, like a cochlea does, and
 * only the level of each band is handed on (a `hear` command, a few times a second). Nothing is
 * recorded, stored or played back: the samples live in one reused buffer that is overwritten
 * about twenty-five times a second, and band levels cannot be turned back into speech.
 *
 * `bandLevels` and `EarMeter` are pure (testable); `Ear` owns the microphone.
 */
import { AUDIBLE_DB, BANDS, FRAMES_MAX, bandEdgeHz } from '../../core/neuro/cochlea';
import type { SoundFrame } from '../../core/neuro/cochlea';
import type { Command } from '../../core/types';

type HearCommand = Extract<Command, { type: 'hear' }>;

/** Samples per analysed block (about 43 ms at 48 kHz). */
export const BLOCK = 2048;
const SILENCE_DB = -120;

const HANN = new Float64Array(BLOCK);
const COS = new Float64Array(BLOCK / 2);
const SIN = new Float64Array(BLOCK / 2);
const REVERSED = new Uint16Array(BLOCK);
let hannPower = 0;
{
  const bits = Math.log2(BLOCK);
  for (let i = 0; i < BLOCK; i++) {
    HANN[i] = 0.5 - 0.5 * Math.cos((2 * Math.PI * i) / BLOCK);
    hannPower += (HANN[i] as number) * (HANN[i] as number);
    let r = 0;
    for (let b = 0; b < bits; b++) r |= ((i >> b) & 1) << (bits - 1 - b);
    REVERSED[i] = r;
  }
  for (let i = 0; i < BLOCK / 2; i++) {
    COS[i] = Math.cos((2 * Math.PI * i) / BLOCK);
    SIN[i] = Math.sin((2 * Math.PI * i) / BLOCK);
  }
}
const RE = new Float64Array(BLOCK);
const IM = new Float64Array(BLOCK);

/** In-place radix-2 FFT of RE/IM (already in bit-reversed order). */
function fft(): void {
  for (let size = 2; size <= BLOCK; size *= 2) {
    const half = size / 2;
    const stride = BLOCK / size;
    for (let start = 0; start < BLOCK; start += size) {
      for (let k = 0; k < half; k++) {
        const c = COS[k * stride] as number;
        const s = SIN[k * stride] as number;
        const i = start + k;
        const j = i + half;
        const tr = (RE[j] as number) * c + (IM[j] as number) * s;
        const ti = (IM[j] as number) * c - (RE[j] as number) * s;
        RE[j] = (RE[i] as number) - tr;
        IM[j] = (IM[i] as number) - ti;
        RE[i] = (RE[i] as number) + tr;
        IM[i] = (IM[i] as number) + ti;
      }
    }
  }
}

/**
 * Level of each frequency band in dBFS for one block of samples (the last `BLOCK` of `x`). The
 * band powers of a steady sound add up to its mean square, so a full-scale sine reads -3 dB in
 * its band. Rounded to 0.1 dB.
 */
export function bandLevels(x: Float32Array, sampleRate: number): number[] {
  const from = Math.max(0, x.length - BLOCK);
  const n = x.length - from;
  let mean = 0;
  for (let i = from; i < x.length; i++) mean += x[i] as number;
  mean = n > 0 ? mean / n : 0;
  for (let i = 0; i < BLOCK; i++) {
    const r = REVERSED[i] as number;
    RE[r] = i < n ? ((x[from + i] as number) - mean) * (HANN[i] as number) : 0;
    IM[r] = 0;
  }
  fft();
  const power = new Float64Array(BANDS);
  const binHz = sampleRate / BLOCK;
  const scale = 2 / (BLOCK * hannPower);
  const top = bandEdgeHz(BANDS);
  let b = 0;
  for (let k = 1; k < BLOCK / 2; k++) {
    const lo = (k - 0.5) * binHz;
    const hi = (k + 0.5) * binHz;
    if (lo >= top) break;
    const p = ((RE[k] as number) * (RE[k] as number) + (IM[k] as number) * (IM[k] as number)) * scale;
    while (b < BANDS - 1 && bandEdgeHz(b + 1) <= lo) b += 1;
    // A bin can straddle several narrow bands: each gets the share it covers.
    for (let q = b; q < BANDS; q++) {
      const overlap = Math.min(hi, bandEdgeHz(q + 1)) - Math.max(lo, bandEdgeHz(q));
      if (overlap <= 0) {
        if (bandEdgeHz(q) >= hi) break;
        continue;
      }
      power[q] = (power[q] as number) + (p * overlap) / binHz;
    }
  }
  const out: number[] = [];
  for (let q = 0; q < BANDS; q++) {
    const v = power[q] as number;
    out.push(v > 1e-12 ? Math.round(100 * Math.log10(v)) / 10 : SILENCE_DB);
  }
  return out;
}

/** Sound is reported this often while anything is audible, and this often while it is quiet. */
const REPORT_S = 0.16;
const QUIET_REPORT_S = 1;

/**
 * Collects analysed blocks into `hear` commands. While something is audible every block is
 * passed on as its own frame, so the brain keeps the timing of the sound; a quiet stretch is
 * passed on as a single frame.
 */
export class EarMeter {
  private quiet: SoundFrame | null = null;
  private loud: SoundFrame[] = [];
  private loudS = 0;

  /** Adds `dtS` seconds with the given band levels; returns a command when one is due. */
  add(bands: readonly number[], dtS: number): HearCommand | null {
    const audible = bands.some((v) => v >= AUDIBLE_DB);
    if (!audible && this.loud.length === 0) {
      if (this.quiet === null) {
        this.quiet = { dtS, bands: bands.slice() };
      } else {
        this.quiet.dtS += dtS;
        for (let b = 0; b < bands.length; b++) this.quiet.bands[b] = Math.max(this.quiet.bands[b] as number, bands[b] as number);
      }
      return this.quiet.dtS >= QUIET_REPORT_S ? this.flush() : null;
    }
    this.loud.push({ dtS, bands: bands.slice() });
    this.loudS += dtS;
    return this.loudS >= REPORT_S || this.loud.length >= FRAMES_MAX - 1 ? this.flush() : null;
  }

  private flush(): HearCommand {
    const frames = this.quiet === null ? this.loud : [this.quiet, ...this.loud];
    this.quiet = null;
    this.loud = [];
    this.loudS = 0;
    return { type: 'hear', frames };
  }
}

const POLL_MS = 40;
const POLL_MIN_S = 0.005;
const POLL_MAX_S = 0.25;

export interface EarHost {
  hear(cmd: HearCommand): void;
  /** The microphone started or stopped delivering sound. */
  live(on: boolean): void;
  log(msg: string): void;
}

export class Ear {
  private stream: MediaStream | null = null;
  private ctx: AudioContext | null = null;
  private timer: number | null = null;
  private wanted = false;

  constructor(private readonly host: EarHost) {}

  /** Opens or closes the ear. Opening can fail (no microphone, access denied): the bird then stays deaf. */
  async set(on: boolean): Promise<void> {
    if (on === this.wanted) return;
    this.wanted = on;
    if (!on) {
      this.close();
      return;
    }
    try {
      // No automatic gain: loudness has to mean the same thing from one minute to the next.
      const stream = await navigator.mediaDevices.getUserMedia({
        audio: { echoCancellation: true, noiseSuppression: false, autoGainControl: false },
        video: false,
      });
      if (!this.wanted) {
        for (const t of stream.getTracks()) t.stop();
        return;
      }
      const ctx = new AudioContext();
      const analyser = ctx.createAnalyser();
      analyser.fftSize = BLOCK;
      analyser.smoothingTimeConstant = 0;
      // Connected to the analyser only: the microphone is never played back.
      ctx.createMediaStreamSource(stream).connect(analyser);
      const buf = new Float32Array(BLOCK);
      const meter = new EarMeter();
      let last = performance.now();
      this.stream = stream;
      this.ctx = ctx;
      if (ctx.state === 'suspended') void ctx.resume().catch(() => undefined);
      this.timer = window.setInterval(() => {
        const now = performance.now();
        const dtS = Math.min(POLL_MAX_S, Math.max(POLL_MIN_S, (now - last) / 1000));
        last = now;
        analyser.getFloatTimeDomainData(buf);
        const cmd = meter.add(bandLevels(buf, ctx.sampleRate), dtS);
        if (cmd) this.host.hear(cmd);
      }, POLL_MS);
      for (const t of stream.getAudioTracks()) t.addEventListener('ended', () => this.lost('microphone track ended'));
      this.host.live(true);
    } catch (err) {
      this.wanted = false;
      this.host.log(`ear: microphone unavailable: ${err instanceof Error ? err.name : String(err)}`);
      this.host.live(false);
    }
  }

  private lost(reason: string): void {
    this.host.log(`ear: ${reason}`);
    this.wanted = false;
    this.close();
  }

  private close(): void {
    if (this.timer !== null) window.clearInterval(this.timer);
    this.timer = null;
    if (this.stream) for (const t of this.stream.getTracks()) t.stop();
    this.stream = null;
    void this.ctx?.close().catch(() => undefined);
    this.ctx = null;
    this.host.live(false);
  }
}
