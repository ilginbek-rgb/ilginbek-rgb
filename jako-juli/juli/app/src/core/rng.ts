/**
 * Seeded pseudo-random generator (sfc32). The whole state is four unsigned 32-bit integers, so
 * it serialises to plain JSON and a restored generator continues the same sequence.
 */

const STATE_LEN = 4;
const WARMUP_ROUNDS = 12;
const TWO_POW_32 = 4294967296;

/** One splitmix32 step: returns the next state and an output word. */
function splitmix32(state: number): [number, number] {
  const next = (state + 0x9e3779b9) >>> 0;
  let z = next;
  z = Math.imul(z ^ (z >>> 16), 0x85ebca6b) >>> 0;
  z = Math.imul(z ^ (z >>> 13), 0xc2b2ae35) >>> 0;
  return [next, (z ^ (z >>> 16)) >>> 0];
}

/**
 * Tables of the ziggurat for the standard normal density (Marsaglia & Tsang 2000, J Stat Softw 5(8); layer choice and
 * value from separate bits, Doornik 2005): `ZIG_N` layers of equal area `ZIG_V`, the base layer ending at `ZIG_R`.
 */
const ZIG_N = 128;
const ZIG_R = 3.442619855899;
const ZIG_V = 9.91256303526217e-3;
const TWO_POW_24 = 16777216;
const ZIG_X = new Float64Array(ZIG_N + 1);
const ZIG_RATIO = new Float64Array(ZIG_N);
{
  let f = Math.exp(-0.5 * ZIG_R * ZIG_R);
  ZIG_X[0] = ZIG_V / f;
  ZIG_X[1] = ZIG_R;
  for (let i = 2; i < ZIG_N; i++) {
    const x = Math.sqrt(-2 * Math.log(ZIG_V / (ZIG_X[i - 1] as number) + f));
    ZIG_X[i] = x;
    f = Math.exp(-0.5 * x * x);
  }
  for (let i = 0; i < ZIG_N; i++) ZIG_RATIO[i] = (ZIG_X[i + 1] as number) / (ZIG_X[i] as number);
}

export class Rng {
  private a: number;
  private b: number;
  private c: number;
  private d: number;

  /** A number seeds a fresh stream; a four-element array restores a saved state. */
  constructor(seedOrState: number | number[]) {
    if (Array.isArray(seedOrState)) {
      if (seedOrState.length !== STATE_LEN || seedOrState.some((v) => !Number.isFinite(v))) {
        throw new Error('Rng: state must be four finite numbers');
      }
      const [a, b, c, d] = seedOrState as [number, number, number, number];
      this.a = a >>> 0;
      this.b = b >>> 0;
      this.c = c >>> 0;
      this.d = d >>> 0;
      return;
    }
    if (!Number.isFinite(seedOrState)) throw new Error('Rng: seed must be a finite number');
    let s = Math.floor(seedOrState) >>> 0;
    let out: number;
    [s, out] = splitmix32(s);
    this.a = out;
    [s, out] = splitmix32(s);
    this.b = out;
    [s, out] = splitmix32(s);
    this.c = out;
    this.d = 1;
    for (let i = 0; i < WARMUP_ROUNDS; i++) this.nextU32();
  }

  private nextU32(): number {
    const t = (((this.a + this.b) >>> 0) + this.d) >>> 0;
    this.d = (this.d + 1) >>> 0;
    this.a = (this.b ^ (this.b >>> 9)) >>> 0;
    this.b = (this.c + (this.c << 3)) >>> 0;
    this.c = ((this.c << 21) | (this.c >>> 11)) >>> 0;
    this.c = (this.c + t) >>> 0;
    return t;
  }

  /** Uniform in [0, 1). */
  next(): number {
    return this.nextU32() / TWO_POW_32;
  }

  /** Uniform in [a, b). */
  uniform(a: number, b: number): number {
    return a + (b - a) * this.next();
  }

  /** Normal deviate (Box-Muller; always consumes exactly two uniforms, no cached spare). */
  normal(mean: number, sd: number): number {
    // The two uniforms drawn as next() draws them, with the state held in locals (the same numbers, fewer writes).
    let a = this.a;
    let b = this.b;
    let c = this.c;
    let d = this.d;
    let t = (((a + b) >>> 0) + d) >>> 0;
    d = (d + 1) >>> 0;
    a = (b ^ (b >>> 9)) >>> 0;
    b = (c + (c << 3)) >>> 0;
    c = ((c << 21) | (c >>> 11)) >>> 0;
    c = (c + t) >>> 0;
    const u1 = 1 - t / TWO_POW_32;
    t = (((a + b) >>> 0) + d) >>> 0;
    d = (d + 1) >>> 0;
    a = (b ^ (b >>> 9)) >>> 0;
    b = (c + (c << 3)) >>> 0;
    c = ((c << 21) | (c >>> 11)) >>> 0;
    c = (c + t) >>> 0;
    const u2 = t / TWO_POW_32;
    this.a = a;
    this.b = b;
    this.c = c;
    this.d = d;
    return mean + sd * Math.sqrt(-2 * Math.log(u1)) * Math.cos(2 * Math.PI * u2);
  }

  /**
   * Fills `out[0..n)` with standard normal deviates by the ziggurat: one 32-bit word nearly always (7 bits the layer,
   * 1 the sign, 24 the value), more in the ~1 % that falls outside a layer's rectangle. For the membrane noise of the
   * nets, drawn for every cell every millisecond; the generator's state is held in locals.
   */
  gaussFill(out: Float64Array, n: number): void {
    let a = this.a;
    let b = this.b;
    let c = this.c;
    let d = this.d;
    for (let k = 0; k < n; k++) {
      const t = (a + b + d) | 0;
      d = (d + 1) | 0;
      a = b ^ (b >>> 9);
      b = (c + (c << 3)) | 0;
      c = (((c << 21) | (c >>> 11)) + t) | 0;
      const i = t & 127;
      const u = (t >>> 8) / TWO_POW_24;
      const x = u * (ZIG_X[i] as number);
      if (u < (ZIG_RATIO[i] as number)) {
        out[k] = (t & 128) !== 0 ? -x : x;
        continue;
      }
      this.a = a >>> 0;
      this.b = b >>> 0;
      this.c = c >>> 0;
      this.d = d >>> 0;
      out[k] = this.gaussRest(i, x, (t & 128) !== 0);
      a = this.a | 0;
      b = this.b | 0;
      c = this.c | 0;
      d = this.d | 0;
    }
    this.a = a >>> 0;
    this.b = b >>> 0;
    this.c = c >>> 0;
    this.d = d >>> 0;
  }

  /** The ~1 % outside the rectangle of layer `i`: the wedge, the tail, or another draw. */
  private gaussRest(i: number, x: number, negative: boolean): number {
    if (this.underCurve(i, x)) return negative ? -x : x;
    if (i === 0) return this.gaussTail(negative);
    const w = this.nextU32();
    const j = w & 127;
    const u = (w >>> 8) / TWO_POW_24;
    const y = u * (ZIG_X[j] as number);
    const neg = (w & 128) !== 0;
    if (u < (ZIG_RATIO[j] as number)) return neg ? -y : y;
    return this.gaussRest(j, y, neg);
  }

  /** Whether `x`, in the wedge of layer `i`, lies under the density. The base layer has no wedge. */
  private underCurve(i: number, x: number): boolean {
    if (i === 0) return false;
    const hi = ZIG_X[i] as number;
    const lo = ZIG_X[i + 1] as number;
    const f0 = Math.exp(-0.5 * (hi * hi - x * x));
    const f1 = Math.exp(-0.5 * (lo * lo - x * x));
    return f1 + this.next() * (f0 - f1) < 1;
  }

  /** The tail beyond the base layer (Marsaglia 1964). */
  private gaussTail(negative: boolean): number {
    let x: number;
    let y: number;
    do {
      x = Math.log(1 - this.next()) / ZIG_R;
      y = Math.log(1 - this.next());
    } while (-2 * y < x * x);
    return negative ? x - ZIG_R : ZIG_R - x;
  }

  /** Integer in [0, n). */
  int(n: number): number {
    if (!(n >= 1)) throw new Error('Rng.int: n must be >= 1');
    return Math.floor(this.next() * Math.floor(n));
  }

  pick<T>(arr: readonly T[]): T {
    if (arr.length === 0) throw new Error('Rng.pick: empty array');
    return arr[this.int(arr.length)] as T;
  }

  /** JSON-safe state; `new Rng(state)` continues the sequence. */
  getState(): number[] {
    return [this.a, this.b, this.c, this.d];
  }
}

/** Derives an independent 32-bit seed for a named sub-stream (FNV-1a over the label, mixed with the seed). */
export function deriveSeed(seed: number, label: string): number {
  let h = (0x811c9dc5 ^ (Math.floor(seed) >>> 0)) >>> 0;
  for (let i = 0; i < label.length; i++) {
    h ^= label.charCodeAt(i);
    h = Math.imul(h, 0x01000193) >>> 0;
  }
  const [, out] = splitmix32(h);
  return out;
}
