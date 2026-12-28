/**
 * Save envelope: `{ app, schemaVersion, savedAtRealMs, checksum, state }`.
 * The checksum is SHA-256 over the canonical JSON of `state`, so key order and whitespace in
 * the file do not matter, but any change of a value does.
 *
 * From schema 12 the file holds the neural brain's weights as base64 doubles (`weights64.ts`):
 * the checksum is over the state as the file holds it, an envelope in memory holds the weights
 * as arrays, and `serializeEnvelope` writes them as text again.
 */
import type { SaveEnvelope, SimState } from '../types';
import { SCHEMA_VERSION } from '../types';
import { canonicalJson } from './canonicalJson';
import { type PersistFailCode, PersistFormatError } from './errors';
import { APP_ID, migrate, newerSchemaMessageTr, stateChecksum } from './migrate';
import { sha256Hex } from './sha256';
import { validateSimState } from './validate';
import { packState, unpackState } from './weights64';

export type ParseResult =
  | {
      ok: true;
      envelope: SaveEnvelope;
      /** Set when the file was written with an older schema and migrated in memory. */
      migratedFrom?: number;
    }
  | {
      ok: false;
      reasonTr: string;
      /** Machine-readable reason; `newer` files must be left untouched by the caller. */
      code: PersistFailCode;
    };

/** At most this many validation problems are listed in a reason text. */
const MAX_LISTED_PROBLEMS = 3;

/** Wraps a state for writing. Throws if the state is not plain, finite JSON. */
export function makeEnvelope(state: SimState, savedAtRealMs: number): SaveEnvelope {
  if (!Number.isFinite(savedAtRealMs)) throw new Error('makeEnvelope: savedAtRealMs must be finite');
  const canonical = canonicalJson(packState(state));
  return {
    app: APP_ID,
    schemaVersion: SCHEMA_VERSION,
    savedAtRealMs,
    checksum: sha256Hex(canonical),
    state: unpackState(JSON.parse(canonical)) as SimState,
  };
}

/** Compact, deterministic file text of an envelope. */
export function serializeEnvelope(env: SaveEnvelope): string {
  return canonicalJson({ ...env, state: packState(env.state) });
}

function fail(code: PersistFailCode, reasonTr: string): ParseResult {
  return { ok: false, code, reasonTr };
}

/**
 * Parses and verifies a save file: JSON syntax, app id, schema version (newer is refused),
 * checksum, migration to the current schema, and structural validation of the state.
 */
export function parseEnvelope(text: string): ParseResult {
  if (text.trim() === '') return fail('empty', 'Kayıt dosyası boş.');
  let raw: unknown;
  try {
    raw = JSON.parse(text);
  } catch {
    return fail('json', 'Kayıt dosyası geçerli JSON değil (yazma yarıda kalmış ya da dosya bozulmuş).');
  }
  if (typeof raw !== 'object' || raw === null || Array.isArray(raw) || (raw as { app?: unknown }).app !== APP_ID) {
    return fail('app', 'Bu dosya bir Papağan kayıt dosyası değil.');
  }
  const rec = raw as Record<string, unknown>;
  const version = rec.schemaVersion;
  if (typeof version !== 'number' || !Number.isInteger(version) || version < 0) {
    return fail('schema', 'Kayıt dosyasının şema sürümü okunamadı.');
  }
  if (version > SCHEMA_VERSION) return fail('newer', newerSchemaMessageTr(version));
  if (typeof rec.savedAtRealMs !== 'number' || !Number.isFinite(rec.savedAtRealMs)) {
    return fail('invalid', 'Kayıt zamanı ("savedAtRealMs") eksik ya da geçersiz.');
  }
  if (typeof rec.checksum !== 'string' || !/^[0-9a-f]{64}$/.test(rec.checksum)) {
    return fail('checksum', 'Kayıt dosyasında geçerli bir sağlama toplamı yok.');
  }
  let actual: string;
  try {
    actual = stateChecksum(rec.state);
  } catch {
    return fail('invalid', 'Kayıttaki durum sonlu olmayan sayılar ya da JSON dışı değerler içeriyor.');
  }
  if (actual !== rec.checksum) {
    return fail('checksum', 'Sağlama toplamı tutmuyor: dosyanın içeriği sonradan değişmiş ya da bozulmuş.');
  }

  // From schema 12 the neural brain's weights are base64 in the file: back to numbers first.
  let inMemory: Record<string, unknown>;
  try {
    inMemory = { ...rec, state: unpackState(rec.state) };
  } catch {
    return fail('invalid', 'Kayıttaki sinir ağırlıkları okunamadı (bozuk metin ya da sonlu olmayan sayı).');
  }
  let envelope: SaveEnvelope;
  try {
    envelope = migrate(inMemory);
  } catch (err) {
    if (err instanceof PersistFormatError) return fail(err.code, err.reasonTr);
    return fail('invalid', 'Kayıt yeni şemaya dönüştürülürken hata oluştu.');
  }
  const problems = validateSimState(envelope.state);
  if (problems.length > 0) {
    const listed = problems.slice(0, MAX_LISTED_PROBLEMS).join(' ');
    const more = problems.length > MAX_LISTED_PROBLEMS ? ` (+${problems.length - MAX_LISTED_PROBLEMS} sorun daha)` : '';
    return fail('invalid', `Kayıttaki durum eksik ya da tutarsız: ${listed}${more}`);
  }
  return version < SCHEMA_VERSION ? { ok: true, envelope, migratedFrom: version } : { ok: true, envelope };
}
