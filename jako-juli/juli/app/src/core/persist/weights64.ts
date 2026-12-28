/**
 * How the neural brain's learned synapse weights (`behaviour.neuro.weights`) stand in the save
 * file from schema 12 (16 December 2026): each projection's weights as the little-endian IEEE 754
 * doubles of its values, in base64 (RFC 4648, with padding). Nothing is rounded: a weight read
 * back is the very double that was written, so a bird that was saved and loaded goes on exactly
 * as one that was not. Measured on Juli's own save of 16 December: 85 517 weights, 19.5 characters
 * each as JSON numbers (1.67 MB), 10.7 as base64 (0.91 MB).
 *
 * In memory the weights stay arrays of numbers. Only the file holds the text: `packState` on
 * writing, `unpackState` on reading. Both leave every other part of the state as it is and
 * change nothing they are given.
 */

const ALPHABET = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';
const PAD = 61; // '='
const CODES = Uint8Array.from(ALPHABET, (c) => c.charCodeAt(0));
const VALUES = (() => {
  const t = new Int16Array(128).fill(-1);
  for (let i = 0; i < 64; i++) t[ALPHABET.charCodeAt(i)] = i;
  return t;
})();
/** Characters handed to `String.fromCharCode` at once (well below any engine's argument limit). */
const CHUNK = 0x8000;

function toBase64(bytes: Uint8Array): string {
  const out = new Uint8Array(Math.ceil(bytes.length / 3) * 4);
  let o = 0;
  let i = 0;
  for (; i + 2 < bytes.length; i += 3) {
    const n = ((bytes[i] as number) << 16) | ((bytes[i + 1] as number) << 8) | (bytes[i + 2] as number);
    out[o++] = CODES[n >> 18] as number;
    out[o++] = CODES[(n >> 12) & 63] as number;
    out[o++] = CODES[(n >> 6) & 63] as number;
    out[o++] = CODES[n & 63] as number;
  }
  const rest = bytes.length - i;
  if (rest > 0) {
    const n = ((bytes[i] as number) << 16) | (rest === 2 ? (bytes[i + 1] as number) << 8 : 0);
    out[o++] = CODES[n >> 18] as number;
    out[o++] = CODES[(n >> 12) & 63] as number;
    out[o++] = rest === 2 ? (CODES[(n >> 6) & 63] as number) : PAD;
    out[o++] = PAD;
  }
  let text = '';
  for (let c = 0; c < out.length; c += CHUNK) text += String.fromCharCode(...out.subarray(c, c + CHUNK));
  return text;
}

function fromBase64(text: string): Uint8Array {
  if (text.length % 4 !== 0) throw new Error('weights64: base64 length is not a multiple of 4');
  const pad = text.endsWith('==') ? 2 : text.endsWith('=') ? 1 : 0;
  const bytes = new Uint8Array((text.length / 4) * 3 - pad);
  let b = 0;
  for (let i = 0; i < text.length; i += 4) {
    let n = 0;
    for (let k = 0; k < 4; k++) {
      const c = text.charCodeAt(i + k);
      const last = i + 4 === text.length;
      if (c === PAD && last && k >= 4 - pad) {
        n <<= 6;
        continue;
      }
      const v = c < 128 ? (VALUES[c] as number) : -1;
      if (v < 0) throw new Error(`weights64: character ${i + k} is not base64`);
      n = (n << 6) | v;
    }
    if (b < bytes.length) bytes[b++] = (n >> 16) & 255;
    if (b < bytes.length) bytes[b++] = (n >> 8) & 255;
    if (b < bytes.length) bytes[b++] = n & 255;
  }
  return bytes;
}

/** The doubles as base64 text. Throws for a value that is not a finite number (JSON could not hold it either). */
export function encodeDoubles(values: readonly unknown[]): string {
  const bytes = new Uint8Array(values.length * 8);
  const view = new DataView(bytes.buffer);
  for (let i = 0; i < values.length; i++) {
    const v = values[i];
    if (typeof v !== 'number' || !Number.isFinite(v)) throw new Error(`weights64: value ${i} is not a finite number`);
    view.setFloat64(i * 8, v, true);
  }
  return toBase64(bytes);
}

/** The doubles back from base64 text. Throws for text that is not base64 of whole doubles, or holds a value that is not finite. */
export function decodeDoubles(text: string): number[] {
  const bytes = fromBase64(text);
  if (bytes.length % 8 !== 0) throw new Error('weights64: not a whole number of doubles');
  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
  const out = new Array<number>(bytes.length / 8);
  for (let i = 0; i < out.length; i++) {
    const v = view.getFloat64(i * 8, true);
    if (!Number.isFinite(v)) throw new Error(`weights64: value ${i} is not finite`);
    out[i] = v;
  }
  return out;
}

function isRecord(v: unknown): v is Record<string, unknown> {
  return typeof v === 'object' && v !== null && !Array.isArray(v);
}

function mapWeights<T>(state: T, each: (v: unknown) => unknown): T {
  if (!isRecord(state) || !isRecord(state.behaviour)) return state;
  const neuro = state.behaviour.neuro;
  if (!isRecord(neuro) || !isRecord(neuro.weights)) return state;
  const weights: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(neuro.weights)) weights[key] = each(value);
  return { ...state, behaviour: { ...state.behaviour, neuro: { ...neuro, weights } } } as T;
}

/** The state as the file holds it: the neural brain's weight arrays as base64 text. */
export function packState<T>(state: T): T {
  return mapWeights(state, (v) => (Array.isArray(v) ? encodeDoubles(v) : v));
}

/** The state as memory holds it: the neural brain's base64 weights back to arrays. Throws for broken text. */
export function unpackState<T>(state: T): T {
  return mapWeights(state, (v) => (typeof v === 'string' ? decodeDoubles(v) : v));
}
