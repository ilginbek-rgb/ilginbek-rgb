/** Why a save file could not be used. `newer` files must never be modified or quarantined. */
export type PersistFailCode = 'empty' | 'json' | 'app' | 'schema' | 'newer' | 'checksum' | 'invalid';

/** Raised by `migrate` (and used internally by `parseEnvelope`); carries a Turkish reason for the UI. */
export class PersistFormatError extends Error {
  readonly code: PersistFailCode;
  readonly reasonTr: string;

  constructor(code: PersistFailCode, reasonTr: string) {
    super(reasonTr);
    this.name = 'PersistFormatError';
    this.code = code;
    this.reasonTr = reasonTr;
  }
}
