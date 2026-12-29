/**
 * Does the same sound stay the same sound when it is louder? Asked in the public thread on
 * 29 December 2026: over the visitor's 216 made-up tones and their copies at four times the amplitude,
 * is the strongest band of the bird's ear the same at both levels when the quieter one is audible?
 * Looked at twice: in the band levels the ear hands over (renderer/overlay/ear.ts) and in what the
 * auditory nerve of a new brain fires (core/neuro/circuit.ts). Numbers in memory only; nothing is
 * played and no microphone is opened. Usage: node scripts/run-ts.mjs scripts/ear-level.ts
 */
import { AUDIBLE_DB, BANDS, bandEdgeHz } from '../src/core/neuro/cochlea';
import { NeuralBrain } from '../src/core/neuro/circuit';
import { BLOCK, bandLevels } from '../src/renderer/overlay/ear';

const RATE = 48_000;
const THIRD = (RATE * 80) / 1000;
/** The ear looks at its last block of samples this often (ear.ts, `POLL_MS`). */
const HOP = (RATE * 40) / 1000;
const BODY = { stress: 0.05, socialNeed: 0.2, asleep: false, vocalising: false, light: 1 };

/** The visitor's tone (jako/tests/CallFloorFixture.cs, `CallGainSweep`): 240 ms, one third of it 5 to 7 times weaker. */
function tone(hz: number, amplitude: number, ratio: number, first: boolean, gain: number): Float32Array {
  const n = 3 * THIRD;
  const lead = BLOCK;
  const x = new Float32Array(n + 2 * lead);
  for (let i = 0; i < n; i++) {
    const edge = Math.min(i, n - 1 - i);
    const taper = Math.min(1, edge / (0.002 * RATE));
    const a = (first ? i < THIRD : i >= 2 * THIRD) ? amplitude / ratio : amplitude;
    x[lead + i] = (gain * Math.round(a * taper * Math.sin((2 * Math.PI * hz * i) / RATE))) / 32768;
  }
  return x;
}

const frames = (x: Float32Array): number[][] => {
  const out: number[][] = [];
  for (let end = BLOCK; end <= x.length; end += HOP) out.push(bandLevels(x.subarray(end - BLOCK, end), RATE));
  return out;
};
const top = (v: readonly number[]): number => v.indexOf(Math.max(...v));

/** Firing of the auditory nerve per band over the whole sound, in a brain that has heard nothing before. */
function nerve(sound: readonly number[][]): number[] {
  const brain = new NeuralBrain(7, null);
  const sum = new Array<number>(BANDS).fill(0);
  for (const bands of sound) {
    brain.listen(bands, HOP / RATE, BODY);
    brain.perception().an.forEach((v, b) => (sum[b] = (sum[b] as number) + v));
  }
  return sum;
}

let tones = 0;
let moments = 0;
let same = 0;
let gainMin = Infinity;
let gainMax = -Infinity;
let nerveSame = 0;
let nerveNext = 0;
let bandsQuiet = 0;
let bandsLoud = 0;
const other: string[] = [];
for (let hz = 1000; hz <= 6500; hz += 500) {
  for (const amplitude of [600, 700, 800]) {
    for (const ratio of [5, 6, 7]) {
      for (const first of [false, true]) {
        const q = frames(tone(hz, amplitude, ratio, first, 1));
        const l = frames(tone(hz, amplitude, ratio, first, 4));
        tones++;
        q.forEach((bands, i) => {
          const loud = l[i] as number[];
          const b = top(bands);
          if ((bands[b] as number) < AUDIBLE_DB) return;
          moments++;
          if (top(loud) === b) same++;
          const up = (loud[b] as number) - (bands[b] as number);
          gainMin = Math.min(gainMin, up);
          gainMax = Math.max(gainMax, up);
        });
        const nq = nerve(q);
        const nl = nerve(l);
        bandsQuiet += nq.filter((v) => v > 0).length;
        bandsLoud += nl.filter((v) => v > 0).length;
        const d = Math.abs(top(nq) - top(nl));
        if (d === 0) nerveSame++;
        else {
          if (d === 1) nerveNext++;
          if (other.length < 6) other.push(`${hz} Hz: band ${top(nq)} (${Math.round(bandEdgeHz(top(nq)))} to ${Math.round(bandEdgeHz(top(nq) + 1))} Hz) -> band ${top(nl)}`);
        }
      }
    }
  }
}
console.log(`${tones} tones and their copies at four times the amplitude`);
console.log(`levels: ${moments} moments in which the quieter copy is audible (strongest band at ${AUDIBLE_DB} dBFS or more); strongest band the same in ${same}; the louder copy is ${gainMin.toFixed(1)} to ${gainMax.toFixed(1)} dB up in it`);
console.log(`auditory nerve, fired over the whole tone: strongest band the same in ${nerveSame} of ${tones}, the next band in ${nerveNext}`);
console.log(`bands that fire at all: ${(bandsQuiet / tones).toFixed(1)} for the quieter copy, ${(bandsLoud / tones).toFixed(1)} for the louder, of ${BANDS}`);
for (const s of other) console.log('  ' + s);
