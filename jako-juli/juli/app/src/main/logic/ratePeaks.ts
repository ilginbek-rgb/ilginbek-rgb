/**
 * The highest firing rate of a few regions of the brain since the last log line. For the log only:
 * the line is written every 25 s and gives the rates of the last half second, so that an answer to
 * something that moved in between did not show in it (29 Dec 2026: 34 lines with a change of 5 % of
 * the view and more, none with a firing retina, and no way to tell whether it had fired).
 */
export class RatePeaks {
  private readonly top = new Map<string, number>();

  /** `regions`: the key of each region and the word for it in the line. */
  constructor(private readonly regions: ReadonlyArray<readonly [string, string]>) {}

  /** Reads the rates now; to be called at every picture. */
  add(rate: (key: string) => number): void {
    for (const [key] of this.regions) {
      const r = rate(key);
      if (Number.isFinite(r) && r > (this.top.get(key) ?? 0)) this.top.set(key, r);
    }
  }

  /** The part of the line; what was read before is forgotten. */
  line(): string {
    const parts = this.regions.map(([key, word]) => `${word} ${(this.top.get(key) ?? 0).toFixed(1)} Hz`);
    this.top.clear();
    return `highest since last line: ${parts.join(', ')}`;
  }
}
