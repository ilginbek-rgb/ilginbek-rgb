/**
 * The coarse eye's cells (RG, TE, MD) are stepped sparsely (`PopSpec.sparse`, 23 December 2026): a cell at rest is
 * passed over, and one that cannot fire before something reaches it has its steps put off. It is only a way to
 * compute the same numbers: here the bird is lived beside one whose cells are all stepped every millisecond.
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { PEOPLE, room } from '../helpers/faces';
import { AWAKE, atDesk, show, VOICE, QUIET } from '../helpers/foveaView';

interface Net {
  pops: Array<{ key: string; sparse: boolean; traced: boolean; start: number; n: number }>;
  v: Float64Array;
  gE: Float64Array;
  gI: Float64Array;
  gS: Float64Array;
  adapt: Float64Array;
  cellCount: Int32Array;
  settleAll(): void;
}
const netOf = (b: NeuralBrain): Net => (b as unknown as { net: Net }).net;
/** The same brain with every cell stepped every millisecond and every trace kept. */
function stepped(b: NeuralBrain): NeuralBrain {
  for (const p of netOf(b).pops) {
    p.sparse = false;
    p.traced = true;
  }
  return b;
}
function sameCells(a: NeuralBrain, b: NeuralBrain): void {
  const na = netOf(a);
  const nb = netOf(b);
  na.settleAll();
  for (const k of ['v', 'gE', 'gI', 'gS', 'adapt', 'cellCount'] as const) expect(Array.from(na[k])).toEqual(Array.from(nb[k]));
}

/** Someone moving a little at the desk, then the empty room, then the person again; the eye drifts, jumps and looks past the picture. */
const someone = atDesk(PEOPLE.a);
const scene = (i: number) => (i < 50 || i >= 100 ? someone(i) : room());
const aim = (i: number): readonly [number, number] => (i < 40 ? [0.3 * Math.sin(i / 5), 0.1] : i < 80 ? [0, 0] : [-1.7 + 0.85 * Math.min(4, i - 80), 0]);
/** Someone speaks for a while. */
const sound = (i: number): readonly number[] => (i >= 20 && i < 45 ? VOICE : QUIET);

describe('the sparse steps of the coarse eye', () => {
  it('are used for its retina, its tectum and its motion cells, and for no other cells', () => {
    const on = netOf(new NeuralBrain(3, null)).pops.filter((p) => p.sparse).map((p) => p.key);
    expect(on.sort()).toEqual(['MD', 'RG', 'TE']);
  });

  it('give the same bird as stepping every cell, spike for spike and state for state', () => {
    for (const seed of [11, 7]) {
      const a = new NeuralBrain(seed, null);
      const b = stepped(new NeuralBrain(seed, null));
      const ra = show(a, scene, 130, 0, { aim, sound, body: AWAKE });
      const rb = show(b, scene, 130, 0, { aim, sound, body: AWAKE });
      // The eye does see: a blind one would make the comparison empty.
      for (const k of ['RG', 'TE', 'MD'] as const) expect(ra.spikes[k], k).toBeGreaterThan(20);
      expect(ra.out).toEqual(rb.out);
      expect(ra.spikes).toEqual(rb.spikes);
      sameCells(a, b);
    }
  }, 120_000);

  it('are in the save as if they had been taken, and the bird read back from it lives on the same', () => {
    const a = new NeuralBrain(11, null);
    const b = stepped(new NeuralBrain(11, null));
    show(a, scene, 60, 0, { aim, body: AWAKE });
    show(b, scene, 60, 0, { aim, body: AWAKE });
    // 60 pictures in, the person has just gone: many cells of the eye are fading, their steps put off.
    const sa = canonicalJson(a.exportState());
    expect(sa).toEqual(canonicalJson(b.exportState()));
    const c = new NeuralBrain(11, JSON.parse(sa));
    const d = stepped(new NeuralBrain(11, JSON.parse(sa)));
    const rc = show(c, scene, 60, 60, { aim, body: AWAKE });
    const rd = show(d, scene, 60, 60, { aim, body: AWAKE });
    expect(rc.spikes).toEqual(rd.spikes);
    sameCells(c, d);
  }, 120_000);
});
