/**
 * Canonical JSON: object keys sorted by UTF-16 code unit order, no whitespace, numbers in the
 * shortest round-trip form of `JSON.stringify`. Two structurally equal plain-JSON values always
 * produce the same string, so the text can be hashed for the save checksum.
 *
 * Anything that is not plain JSON is rejected with an error instead of being silently changed
 * (NaN/Infinity, undefined inside arrays, functions, bigint, symbols, class instances).
 * `undefined` object properties are omitted, as `JSON.stringify` does.
 */
export function canonicalJson(value: unknown): string {
  return write(value, '$');
}

function write(v: unknown, at: string): string {
  if (v === null) return 'null';
  switch (typeof v) {
    case 'boolean':
      return v ? 'true' : 'false';
    case 'number':
      if (!Number.isFinite(v)) throw new Error(`canonicalJson: non-finite number at ${at}`);
      return JSON.stringify(v);
    case 'string':
      return JSON.stringify(v);
    case 'object':
      break;
    default:
      throw new Error(`canonicalJson: ${typeof v} is not JSON at ${at}`);
  }
  if (Array.isArray(v)) {
    const parts: string[] = [];
    for (let i = 0; i < v.length; i++) {
      const item: unknown = v[i];
      if (item === undefined) throw new Error(`canonicalJson: undefined array element at ${at}[${i}]`);
      parts.push(write(item, `${at}[${i}]`));
    }
    return `[${parts.join(',')}]`;
  }
  const proto: unknown = Object.getPrototypeOf(v);
  if (proto !== Object.prototype && proto !== null) {
    throw new Error(`canonicalJson: non-plain object at ${at}`);
  }
  const obj = v as Record<string, unknown>;
  const keys = Object.keys(obj).sort();
  const parts: string[] = [];
  for (const k of keys) {
    const item = obj[k];
    if (item === undefined) continue;
    parts.push(`${JSON.stringify(k)}:${write(item, `${at}.${k}`)}`);
  }
  return `{${parts.join(',')}}`;
}
