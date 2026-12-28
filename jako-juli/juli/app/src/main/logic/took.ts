/**
 * What leaves a bowl another program draws, and what another bird takes out of this bird's
 * bowls: the books two programs keep so that nothing comes out of nothing (proposed to Codex in
 * AGENTS.md §4, 16 Dec 2026).
 *
 * The amount in a bowl lives in the program that draws it (its owner). A bird that takes from it
 * writes in its own file what it took, one entry per taking: `took: [{owner, bowl, kind, amount,
 * seq}]` (`owner` the owner's id, `bowl` the index of the bowl in the owner's `bowls`, `amount` g
 * or mL, `seq` counting up from 1 for this taker). The owner takes each entry off its bowl once,
 * in the order of `seq`, and says in its own file up to which `seq` it has done so:
 * `tookApplied: [{from, seq}]` (`from` the taker's id). In the same writing of its file it shows
 * the bowl's new amount. The taker drops what the owner has taken off.
 *
 * Until the owner's file carries `tookApplied` (even empty) the owner does not take account of
 * what others take: then nothing can leave its bowls (`available` 0). While entries wait, what can
 * leave a bowl is what its owner shows less what waits for it.
 *
 * Every entry stays in the taker's file until the owner has taken it off: a taker that is closed
 * and opened again reads its entries back from the file it last wrote (`restore`).
 *
 * Pure: no files, no clocks. The app reads and writes the files.
 */

export interface TookEntry {
  owner: string;
  bowl: number;
  kind: 'food' | 'water';
  amount: number;
  seq: number;
}

export interface TookApplied {
  from: string;
  seq: number;
}

/**
 * Entries that may wait: while this many wait, nothing more can leave the bowls of others (the
 * owner is not keeping up). An entry is never merged into another nor dropped before the owner
 * has taken it off: an owner that has taken an entry off must never meet it again under another seq.
 */
export const TOOK_MAX = 64;
const ID_MAX = 64;

const isId = (v: unknown): v is string => typeof v === 'string' && v.length > 0 && v.length <= ID_MAX;
const isSeq = (v: unknown): v is number => typeof v === 'number' && Number.isInteger(v) && v > 0 && v < Number.MAX_SAFE_INTEGER;
const isAmount = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v) && v > 0 && v <= 1000;
const fields = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v);

/** The entries of a `took` list that are well formed; others are left out. */
export function tookOf(v: unknown): TookEntry[] {
  const out: TookEntry[] = [];
  if (!Array.isArray(v)) return out;
  for (const e of v as unknown[]) {
    if (!fields(e) || !isId(e.owner) || !Number.isInteger(e.bowl) || (e.bowl as number) < 0 || (e.kind !== 'food' && e.kind !== 'water') || !isAmount(e.amount) || !isSeq(e.seq)) continue;
    out.push({ owner: e.owner, bowl: e.bowl as number, kind: e.kind, amount: e.amount, seq: e.seq });
    if (out.length >= 4 * TOOK_MAX) break;
  }
  return out;
}

/** A `tookApplied` list: the well formed entries, or undefined when the field is not there (not an array). */
export function appliedOf(v: unknown): TookApplied[] | undefined {
  if (!Array.isArray(v)) return undefined;
  const out: TookApplied[] = [];
  for (const e of v as unknown[]) {
    if (fields(e) && isId(e.from) && isSeq(e.seq)) out.push({ from: e.from, seq: e.seq });
    if (out.length >= TOOK_MAX) break;
  }
  return out;
}

export class TookBooks {
  /** What this bird took from bowls of others that their owners have not yet taken off. */
  private pending: TookEntry[] = [];
  private nextSeq = 1;
  /** Per taker: the last `seq` of its entries this bird has taken off its own bowls. */
  private readonly applied = new Map<string, number>();

  /** Reads back what this bird's last own file said (its `took` and `tookApplied`), once at start. */
  restore(ownTook: unknown, ownApplied: unknown): void {
    this.pending = tookOf(ownTook);
    for (const e of this.pending) this.nextSeq = Math.max(this.nextSeq, e.seq + 1);
    for (const a of appliedOf(ownApplied) ?? []) this.applied.set(a.from, Math.max(this.applied.get(a.from) ?? 0, a.seq));
  }

  /** The seq the next entry gets (shown to tests and logs). */
  get seq(): number {
    return this.nextSeq;
  }

  /** This bird took `amount` out of bowl `bowl` of `owner`. */
  record(owner: string, bowl: number, kind: 'food' | 'water', amount: number): void {
    if (!isId(owner) || !Number.isInteger(bowl) || bowl < 0 || !(amount > 0) || !Number.isFinite(amount)) return;
    // What has left the bowl is written down, however many entries wait.
    this.pending.push({ owner, bowl, kind, amount, seq: this.nextSeq++ });
  }

  /**
   * What the owner's file says it has taken off (`tookApplied`): this bird's entries up to that
   * seq are dropped. `myId`: this bird's id.
   */
  acknowledge(owner: string, applied: readonly TookApplied[] | undefined, myId: string): void {
    const mine = applied?.find((a) => a.from === myId);
    if (!mine) return;
    this.pending = this.pending.filter((e) => e.owner !== owner || e.seq > mine.seq);
  }

  /** What waits to be taken off one bowl of an owner. */
  waiting(owner: string, bowl: number): number {
    let sum = 0;
    for (const e of this.pending) if (e.owner === owner && e.bowl === bowl) sum += e.amount;
    return sum;
  }

  /**
   * How much can leave an owner's bowl through this bird's beak now: what its file shows, less
   * what waits for it; 0 while the owner does not take account (`accounts` false) or shows no amount.
   */
  available(owner: string, bowl: number, shown: number | null, accounts: boolean): number {
    if (!accounts || shown === null || !(shown > 0) || this.pending.length >= TOOK_MAX) return 0;
    return Math.max(0, shown - this.waiting(owner, bowl));
  }

  /**
   * The entries of another bird (`from`) that take from this bird's bowls (`owner` this bird's
   * id) and have not been taken off yet, in the order of seq; they count as taken off from now.
   */
  incoming(from: string, took: readonly TookEntry[], myId: string): TookEntry[] {
    if (!isId(from)) return [];
    const done = this.applied.get(from) ?? 0;
    const fresh = took.filter((e) => e.owner === myId && e.seq > done).sort((a, b) => a.seq - b.seq);
    if (fresh.length > 0) this.applied.set(from, (fresh[fresh.length - 1] as TookEntry).seq);
    return fresh;
  }

  /** The two fields this bird's file carries: what it took and waits, and what it has taken off its bowls. */
  fields(): { took: TookEntry[]; tookApplied: TookApplied[] } {
    return { took: this.pending.map((e) => ({ ...e })), tookApplied: [...this.applied].map(([from, seq]) => ({ from, seq })) };
  }
}
