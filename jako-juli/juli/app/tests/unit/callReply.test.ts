import { describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';

/**
 * The contact call learns from what follows it (Pepperberg 1999, ch. 11: requests that met no
 * answer soon grew rarer; ch. 13: sounds that were answered quickly were made more often).
 * The synapses from the social drive cells to the call generator are gated by a transmitter of
 * the association areas, against the answer the bird expects (16 Dec 2026): a call followed within
 * seconds by more than was expected is made more readily; one that someone in sight leaves
 * unanswered, less readily. Alone nothing is expected, and silence after a call teaches nothing
 * (Colbert-White et al. 2011, J Comp Psychol 125:175: a grey alone went on calling for three hours;
 * one whose owner sat in the room and ignored her fell silent).
 */
const BANDS = 24;
const quiet = new Array<number>(BANDS).fill(-90);
const voice = (k: number): number[] => Array.from({ length: BANDS }, (_, i) => (i >= 6 && i <= 14 ? -35 - 4 * Math.abs(Math.sin(k + i)) : -90));
const total = (nb: NeuralBrain): number => Array.from(nb.net.weights('SOC>DM')).reduce((s, x) => s + x, 0);

/** Calls in each 10 minutes of 30, and the call synapses relative to their wiring at the end. */
function live(answered: boolean, company = 0.8): { calls: number[]; gain: number } {
  const nb = new NeuralBrain(3, null);
  const w0 = total(nb);
  const calls = [0, 0, 0];
  let since = 1e9;
  for (let s = 0; s < 2 * 60 * 30; s++) {
    const vocalising = since < 1;
    const reply = answered && since >= 1 && since < 3;
    const out = nb.listen(reply ? voice(s) : quiet, 0.5, { stress: 0.1, socialNeed: 0.7, asleep: false, vocalising, company });
    if (out.call) {
      calls[Math.floor(s / 1200)] = (calls[Math.floor(s / 1200)] as number) + 1;
      since = 0;
    } else since += 0.5;
  }
  return { calls, gain: total(nb) / w0 };
}

describe('the contact call learns from whether it is answered', () => {
  it('calls that someone in sight leaves unanswered grow rarer; calls answered by a voice within seconds grow more frequent', () => {
    const none = live(false);
    const reply = live(true);
    console.log(`MEASURED calls per 10 min over 30 min (seed 3, social need 0.7, someone in sight): unanswered ${none.calls.join(', ')} (synapses x${none.gain.toFixed(3)}); answered ${reply.calls.join(', ')} (x${reply.gain.toFixed(3)})`);
    expect(none.gain).toBeLessThan(0.97);
    expect(reply.gain).toBeGreaterThan(1.03);
    // Before the call synapses learned (fixed wiring, seed 3), 20 min of silence held 41 calls.
    const sum = (a: number[]): number => a.reduce((x, y) => x + y, 0);
    expect(sum(none.calls)).toBeLessThan(55);
    expect(sum(reply.calls)).toBeGreaterThan(sum(none.calls) * 1.8);
  }, 400_000);

  it('alone, unanswered calls teach nothing: the call synapses stay as they were and the bird goes on calling', () => {
    const alone = live(false, 0);
    console.log(`MEASURED calls per 10 min over 30 min (seed 3, social need 0.7, alone): ${alone.calls.join(', ')} (synapses x${alone.gain.toFixed(3)})`);
    expect(alone.gain).toBe(1);
    expect(alone.calls[2] as number).toBeGreaterThan(0);
    expect(alone.calls[2] as number).toBeGreaterThanOrEqual((alone.calls[0] as number) * 0.8);
  }, 400_000);
});
