/**
 * Procedural natural calls for SimEvent 'vocal': oscillators, noise and filters only, no audio
 * files. The event's seed makes every call slightly different but reproducible.
 * `planVocal` is pure (testable); `VocalPlayer` schedules the plan on a lazily created
 * AudioContext.
 */
import type { SimEvent, VocalKind } from '../../core/types';

type VocalEvent = Extract<SimEvent, { type: 'vocal' }>;

export interface VoiceNote {
  /** Start relative to the beginning of the call, s. */
  at: number;
  durS: number;
  /** 'tone' = oscillator, 'noise' = band-passed noise burst. */
  source: 'tone' | 'noise';
  wave: OscillatorType;
  /** Frequency glide of the tone, or centre of the noise band, Hz. */
  f0: number;
  f1: number;
  /** Peak gain 0..1 before the master gain. */
  gain: number;
  /** Vibrato depth (fraction of frequency) and rate. */
  vibrato: number;
  vibratoHz: number;
  /** Rough amplitude modulation rate (0 = none): makes squawks and alarms harsh. */
  roughHz: number;
  /** Band-pass Q for noise. */
  q: number;
}

function mulberry32(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const note = (n: Partial<VoiceNote> & Pick<VoiceNote, 'at' | 'durS' | 'f0' | 'f1' | 'gain'>): VoiceNote => ({
  source: 'tone',
  wave: 'sine',
  vibrato: 0,
  vibratoHz: 0,
  roughHz: 0,
  q: 1,
  ...n,
});

/**
 * Notes of a call whose sound the bird's vocal learning circuit shaped (SimEvent 'vocal' with
 * `voice`): one steady tone per band that sounds, its gain the band's share of the call's energy,
 * with a light vibrato. Pure. Returns null if `voice` is not a usable shape (then the call is
 * played as its kind).
 */
export function planShaped(voice: unknown, durationS: number, seed: number, loudness: number): VoiceNote[] | null {
  if (typeof voice !== 'object' || voice === null) return null;
  const { hz, amp } = voice as { hz?: unknown; amp?: unknown };
  if (!Array.isArray(hz) || !Array.isArray(amp) || hz.length === 0 || hz.length !== amp.length || hz.length > 64) return null;
  if (!hz.every((f) => typeof f === 'number' && Number.isFinite(f) && f >= 50 && f <= 12000)) return null;
  if (!amp.every((a) => typeof a === 'number' && Number.isFinite(a) && a >= 0 && a <= 1)) return null;
  const rnd = mulberry32(seed);
  const dur = Math.min(6, Math.max(0.08, durationS));
  const level = Math.min(1, Math.max(0, loudness));
  const vibratoHz = 5 + rnd() * 2;
  const out: VoiceNote[] = [];
  (hz as number[]).forEach((f, i) => {
    const a = amp[i] as number;
    if (a < 0.03) return;
    out.push(note({ at: 0, durS: dur, f0: f, f1: f * (1 + (rnd() * 2 - 1) * 0.01), gain: 0.6 * level * a, vibrato: 0.01, vibratoHz }));
  });
  return out.length > 0 ? out : null;
}

/** Notes of one call. Pure: same arguments, same plan. */
export function planVocal(kind: VocalKind, durationS: number, seed: number, loudness: number): VoiceNote[] {
  const rnd = mulberry32(seed);
  const dur = Math.min(6, Math.max(0.08, durationS));
  const level = Math.min(1, Math.max(0, loudness));
  const vary = (centre: number, spread: number): number => centre * (1 + (rnd() * 2 - 1) * spread);
  const out: VoiceNote[] = [];
  switch (kind) {
    case 'contactCall': {
      // Two or three short rising whistled notes.
      const n = 2 + Math.floor(rnd() * 2);
      const each = dur / n;
      for (let i = 0; i < n; i++) {
        const f = vary(1900 + i * 250, 0.08);
        out.push(note({ at: i * each, durS: each * 0.78, f0: f, f1: f * vary(1.35, 0.06), gain: 0.5 * level }));
        out.push(note({ at: i * each, durS: each * 0.78, f0: f * 2, f1: f * 2.7, gain: 0.12 * level }));
      }
      break;
    }
    case 'whistle': {
      // A clear glide with light vibrato, sometimes with a second step.
      const f = vary(1500, 0.2);
      const up = rnd() < 0.6;
      const first = rnd() < 0.5 ? dur : dur * 0.55;
      out.push(note({ at: 0, durS: first, f0: f, f1: f * (up ? 1.5 : 0.7), gain: 0.55 * level, vibrato: 0.012, vibratoHz: vary(6, 0.2) }));
      if (first < dur) out.push(note({ at: first, durS: dur - first, f0: f * (up ? 1.5 : 0.7), f1: f * vary(1.1, 0.1), gain: 0.5 * level, vibrato: 0.012, vibratoHz: 6 }));
      break;
    }
    case 'squawk': {
      const f = vary(950, 0.15);
      out.push(note({ at: 0, durS: dur, wave: 'sawtooth', f0: f * 1.2, f1: f * 0.85, gain: 0.4 * level, roughHz: vary(75, 0.2) }));
      out.push(note({ at: 0, durS: dur, source: 'noise', f0: 2600, f1: 2000, gain: 0.3 * level, q: 1.2, roughHz: vary(75, 0.2) }));
      break;
    }
    case 'chatter': {
      // Quiet run of short chirps and clicks.
      let at = 0;
      while (at < dur) {
        const d = 0.04 + rnd() * 0.09;
        const f = vary(1400, 0.45);
        if (rnd() < 0.3) out.push(note({ at, durS: d * 0.6, source: 'noise', f0: f * 2, f1: f * 2, gain: 0.14 * level, q: 4 }));
        else out.push(note({ at, durS: d, f0: f, f1: f * vary(1.05, 0.25), gain: 0.22 * level, wave: rnd() < 0.5 ? 'sine' : 'triangle' }));
        at += d + 0.03 + rnd() * 0.12;
      }
      break;
    }
    case 'beakGrind': {
      // Soft rasping bursts, the sound of a drowsy, content parrot.
      const rate = vary(9, 0.2);
      const n = Math.max(1, Math.floor(dur * rate));
      for (let i = 0; i < n; i++) {
        out.push(note({ at: i / rate, durS: 0.55 / rate, source: 'noise', f0: vary(3200, 0.2), f1: vary(2800, 0.2), gain: 0.07 * level, q: 2.5 }));
      }
      break;
    }
    case 'alarm': {
      // Loud repeated screeches.
      const each = 0.26;
      const n = Math.max(1, Math.round(dur / each));
      for (let i = 0; i < n; i++) {
        const f = vary(1500, 0.08);
        out.push(note({ at: i * each, durS: each * 0.72, wave: 'sawtooth', f0: f * 1.25, f1: f, gain: 0.55 * level, roughHz: vary(110, 0.15) }));
        out.push(note({ at: i * each, durS: each * 0.72, source: 'noise', f0: 3400, f1: 3000, gain: 0.35 * level, q: 1.5, roughHz: 110 }));
      }
      break;
    }
  }
  return out;
}

export class VocalPlayer {
  private ctx: AudioContext | null = null;
  private master: GainNode | null = null;
  private noise: AudioBuffer | null = null;
  private muted = false;

  get isMuted(): boolean {
    return this.muted;
  }

  /** Master mute. While muted nothing is scheduled at all. */
  setMuted(muted: boolean): void {
    this.muted = muted;
    if (this.master && this.ctx) this.master.gain.setTargetAtTime(muted ? 0 : 0.5, this.ctx.currentTime, 0.02);
  }

  /** Play the call described by a 'vocal' event. Does nothing when muted or audio is blocked. */
  play(e: VocalEvent): void {
    if (this.muted) return;
    const ctx = this.ensureContext();
    if (!ctx || !this.master) return;
    if (ctx.state === 'suspended') void ctx.resume().catch(() => undefined);
    const t0 = ctx.currentTime + 0.03;
    const plan = planShaped(e.voice, e.durationS, e.seed, e.loudness) ?? planVocal(e.kind, e.durationS, e.seed, e.loudness);
    for (const n of plan) this.schedule(ctx, this.master, n, t0);
  }

  private ensureContext(): AudioContext | null {
    if (this.ctx) return this.ctx;
    if (typeof AudioContext === 'undefined') return null;
    try {
      this.ctx = new AudioContext();
    } catch {
      return null;
    }
    this.master = this.ctx.createGain();
    this.master.gain.value = 0.5;
    this.master.connect(this.ctx.destination);
    // One second of white noise from a fixed seed, shared by every noisy note.
    const buf = this.ctx.createBuffer(1, this.ctx.sampleRate, this.ctx.sampleRate);
    const data = buf.getChannelData(0);
    const rnd = mulberry32(0x9e3779b9);
    for (let i = 0; i < data.length; i++) data[i] = rnd() * 2 - 1;
    this.noise = buf;
    return this.ctx;
  }

  private schedule(ctx: AudioContext, out: AudioNode, n: VoiceNote, t0: number): void {
    const start = t0 + n.at;
    const end = start + n.durS;
    const env = ctx.createGain();
    const attack = Math.min(0.012, n.durS * 0.3);
    env.gain.setValueAtTime(0, start);
    env.gain.linearRampToValueAtTime(n.gain, start + attack);
    env.gain.setValueAtTime(n.gain, Math.max(start + attack, end - Math.min(0.03, n.durS * 0.4)));
    env.gain.linearRampToValueAtTime(0, end);
    env.connect(out);

    let source: AudioScheduledSourceNode;
    if (n.source === 'noise' && this.noise) {
      const src = ctx.createBufferSource();
      src.buffer = this.noise;
      src.loop = true;
      const band = ctx.createBiquadFilter();
      band.type = 'bandpass';
      band.Q.value = n.q;
      band.frequency.setValueAtTime(n.f0, start);
      band.frequency.linearRampToValueAtTime(n.f1, end);
      src.connect(band).connect(env);
      source = src;
    } else {
      const osc = ctx.createOscillator();
      osc.type = n.wave;
      osc.frequency.setValueAtTime(n.f0, start);
      osc.frequency.exponentialRampToValueAtTime(Math.max(20, n.f1), end);
      if (n.vibrato > 0) {
        const lfo = ctx.createOscillator();
        const depth = ctx.createGain();
        lfo.frequency.value = n.vibratoHz;
        depth.gain.value = n.f0 * n.vibrato;
        lfo.connect(depth).connect(osc.frequency);
        lfo.start(start);
        lfo.stop(end);
      }
      osc.connect(env);
      source = osc;
    }
    if (n.roughHz > 0) {
      // Amplitude modulation around the envelope gives the harsh, broken quality of a squawk.
      const am = ctx.createOscillator();
      const amDepth = ctx.createGain();
      am.type = 'square';
      am.frequency.value = n.roughHz;
      amDepth.gain.value = n.gain * 0.45;
      am.connect(amDepth).connect(env.gain);
      am.start(start);
      am.stop(end);
    }
    source.start(start);
    source.stop(end + 0.02);
    source.onended = () => env.disconnect();
  }

  dispose(): void {
    if (this.ctx) void this.ctx.close().catch(() => undefined);
    this.ctx = null;
    this.master = null;
    this.noise = null;
  }
}
