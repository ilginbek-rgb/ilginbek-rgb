/**
 * Scenario format of the self-driving end-to-end harness (env PAPAGAN_E2E=<scenario.json>).
 * Pure parsing and assertion helpers; the Electron side lives in src/main/e2e.ts.
 */
import type { Command } from '../../core/types';
import type { DisplayLike } from './rooms';
import { validateCommand } from './validate';

export type AssertOp = '==' | '!=' | '>' | '>=' | '<' | '<=' | 'exists' | 'nonEmpty' | 'turkish' | 'includes';

export interface AssertSpec {
  path: string;
  op: AssertOp;
  value?: unknown;
}

export type Step =
  | { command: Command; expectOk?: boolean }
  | { setSpeed: number }
  | { waitEvent: string; timeoutSimS: number; count?: number }
  | { waitBehaviour: string; timeoutSimS: number }
  | { advanceSimS: number; coarse?: boolean }
  | { waitMs: number }
  | { openPanel: string }
  | { screenshot: string }
  | { assert: AssertSpec }
  | { probe: string }
  | { setDisplays: DisplayLike[]; primaryId: number | string }
  | { securityProbe: true }
  | { save: true }
  | { quit: true };

export interface Scenario {
  name: string;
  steps: Step[];
}

const OPS: readonly AssertOp[] = ['==', '!=', '>', '>=', '<', '<=', 'exists', 'nonEmpty', 'turkish', 'includes'];
/** One wait can never simulate more than this (keeps a broken scenario from running forever). */
export const MAX_WAIT_SIM_S = 3 * 86_400;

function isObj(v: unknown): v is Record<string, unknown> {
  return typeof v === 'object' && v !== null && !Array.isArray(v);
}
const pos = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v) && v > 0;

function parseStep(raw: unknown, i: number): Step {
  const where = `adım ${i + 1}`;
  if (!isObj(raw)) throw new Error(`${where}: nesne değil`);
  if ('command' in raw) {
    const c = validateCommand(raw.command);
    if (!c.ok) throw new Error(`${where}: ${c.messageTr}`);
    return { command: c.value, expectOk: raw.expectOk !== false };
  }
  if ('setSpeed' in raw && pos(raw.setSpeed)) return { setSpeed: raw.setSpeed };
  if ('waitEvent' in raw && typeof raw.waitEvent === 'string' && pos(raw.timeoutSimS) && raw.timeoutSimS <= MAX_WAIT_SIM_S) {
    const count = pos(raw.count) ? Math.floor(raw.count) : 1;
    return { waitEvent: raw.waitEvent, timeoutSimS: raw.timeoutSimS, count };
  }
  if ('waitBehaviour' in raw && typeof raw.waitBehaviour === 'string' && pos(raw.timeoutSimS) && raw.timeoutSimS <= MAX_WAIT_SIM_S) {
    return { waitBehaviour: raw.waitBehaviour, timeoutSimS: raw.timeoutSimS };
  }
  if ('advanceSimS' in raw && pos(raw.advanceSimS) && raw.advanceSimS <= MAX_WAIT_SIM_S) return { advanceSimS: raw.advanceSimS, coarse: raw.coarse === true };
  if ('waitMs' in raw && pos(raw.waitMs) && raw.waitMs <= 120_000) return { waitMs: raw.waitMs };
  if ('openPanel' in raw && typeof raw.openPanel === 'string') return { openPanel: raw.openPanel };
  if ('screenshot' in raw && typeof raw.screenshot === 'string' && /^[a-z0-9-]{1,40}$/.test(raw.screenshot)) return { screenshot: raw.screenshot };
  if ('probe' in raw && typeof raw.probe === 'string') return { probe: raw.probe };
  if ('assert' in raw && isObj(raw.assert)) {
    const a = raw.assert;
    if (typeof a.path !== 'string' || !OPS.includes(a.op as AssertOp)) throw new Error(`${where}: geçersiz assert`);
    return { assert: { path: a.path, op: a.op as AssertOp, value: a.value } };
  }
  if ('setDisplays' in raw && Array.isArray(raw.setDisplays) && (typeof raw.primaryId === 'number' || typeof raw.primaryId === 'string')) {
    return { setDisplays: raw.setDisplays as DisplayLike[], primaryId: raw.primaryId };
  }
  if ('securityProbe' in raw && raw.securityProbe === true) return { securityProbe: true };
  if ('save' in raw && raw.save === true) return { save: true };
  if ('quit' in raw && raw.quit === true) return { quit: true };
  throw new Error(`${where}: tanınmayan adım ${JSON.stringify(raw).slice(0, 80)}`);
}

export function parseScenario(text: string): Scenario {
  const raw: unknown = JSON.parse(text);
  if (!isObj(raw) || !Array.isArray(raw.steps)) throw new Error('senaryo: steps dizisi yok');
  return { name: typeof raw.name === 'string' ? raw.name : 'adsız', steps: raw.steps.map(parseStep) };
}

/** Dotted path lookup with numeric array indexes, e.g. `snapshot.props.2.waterMl`. */
export function getPath(obj: unknown, path: string): unknown {
  let cur: unknown = obj;
  for (const part of path.split('.')) {
    if (cur === null || cur === undefined) return undefined;
    if (Array.isArray(cur)) cur = /^\d+$/.test(part) ? cur[Number(part)] : part === 'length' ? cur.length : undefined;
    else if (typeof cur === 'object') cur = (cur as Record<string, unknown>)[part];
    else return undefined;
  }
  return cur;
}

const TURKISH = /[çğıİöşüÇĞÖŞÜ]/;

export function evalAssert(probe: unknown, a: AssertSpec): { ok: boolean; actual: unknown } {
  const actual = getPath(probe, a.path);
  const v = a.value;
  const n = (x: unknown): number => (typeof x === 'number' ? x : Number.NaN);
  let ok: boolean;
  switch (a.op) {
    case '==':
      ok = JSON.stringify(actual) === JSON.stringify(v);
      break;
    case '!=':
      ok = JSON.stringify(actual) !== JSON.stringify(v);
      break;
    case '>':
      ok = n(actual) > n(v);
      break;
    case '>=':
      ok = n(actual) >= n(v);
      break;
    case '<':
      ok = n(actual) < n(v);
      break;
    case '<=':
      ok = n(actual) <= n(v);
      break;
    case 'exists':
      ok = actual !== undefined && actual !== null;
      break;
    case 'nonEmpty':
      ok = (typeof actual === 'string' || Array.isArray(actual)) && actual.length > 0;
      break;
    case 'turkish': {
      const texts = Array.isArray(actual) ? actual : [actual];
      ok = texts.some((t) => typeof t === 'string' && TURKISH.test(t));
      break;
    }
    case 'includes':
      ok = Array.isArray(actual) ? actual.some((x) => JSON.stringify(x) === JSON.stringify(v)) : typeof actual === 'string' && typeof v === 'string' && actual.includes(v);
      break;
  }
  return { ok, actual };
}
