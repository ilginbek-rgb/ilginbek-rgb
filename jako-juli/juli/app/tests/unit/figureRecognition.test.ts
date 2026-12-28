/**
 * Recognition of the one in view, not of the room (slice 5a, 16 December 2026). Measured before
 * it: the recognition memory learned the room with the person (after three minutes of A at the
 * desk the empty room read more familiar than A), and a face at the edge of the fovea read the
 * wrong way round (docs/GORME-DILIM5-TASARIM.md 1b). The bands below were written before the code
 * (the same document, section 4) and are not loosened.
 *
 * A bird lives three days, four minutes a day, with A at the desk in one room; once, on the third
 * day, it sees B for a minute; C never. Twenty hours pass between the days. Then, on fresh copies
 * (looking teaches nothing), it is shown unseen views of A, B and C in that room and in another
 * room, both rooms empty, and A, B and C at the edge of the fovea. The same for a bird of the same
 * seed that saw nobody. Nothing here names a person or a face; who is familiar is in the synapses.
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { PEOPLE, room, roomB, withPerson, type Person, type Scene } from '../helpers/faces';
import { answer, atDesk, breathe, mean, show, showLong, UNSEEN } from '../helpers/foveaView';

const SEEDS = [7, 11, 23];
const DAY = 100_000;
type Who = 'A' | 'B' | 'C';
const PEOPLE3: Record<Who, Person> = { A: PEOPLE.a, B: PEOPLE.b, C: PEOPLE.c };
const ROOMS: Record<'roomA' | 'roomB', () => Scene> = { roomA: room, roomB };
const f3 = (x: number): string => x.toFixed(3);

describe('recognition of the one in view, not of the room', () => {
  for (const seed of SEEDS) {
    it(`seed ${seed}: the one seen for days stays the familiar one, whatever room is behind; the room alone is no more familiar than before`, async () => {
      const t0 = Date.now();
      const naive = new NeuralBrain(seed, null);
      show(naive, () => room(), 10, 0);
      const trained = new NeuralBrain(seed, null);
      for (let d = 1; d <= 3; d++) {
        await showLong(trained, atDesk(PEOPLE.a), 2400, d * DAY);
        if (d === 3) await showLong(trained, atDesk(PEOPLE.b), 600, d * DAY + 2500);
        trained.rest(20 * 3600);
      }
      const trainS = (Date.now() - t0) / 1000;

      type Row = Record<Who, number[]> & { empty: number };
      const table: Record<'naive' | 'trained', Record<'roomA' | 'roomB', Row>> = { naive: {} as Record<'roomA' | 'roomB', Row>, trained: {} as Record<'roomA' | 'roomB', Row> };
      let from = 10 * DAY;
      for (const [name, brain] of [['naive', naive], ['trained', trained]] as const) {
        for (const [bg, mk] of Object.entries(ROOMS) as Array<['roomA' | 'roomB', () => Scene]>) {
          const row = {} as Row;
          for (const [who, p] of Object.entries(PEOPLE3) as Array<[Who, Person]>) row[who] = UNSEEN.map((pose) => answer(brain, seed, withPerson(p, pose, mk()), mk(), (from += 40)).familiar);
          row.empty = answer(brain, seed, mk(), mk(), (from += 40)).familiar;
          await breathe();
          table[name][bg] = row;
        }
      }
      // The same unseen views with the eye's sharp middle moved half a fovea to the right: the face at its left edge.
      const edge = {} as Record<Who, number[]>;
      for (const [who, p] of Object.entries(PEOPLE3) as Array<[Who, Person]>) edge[who] = UNSEEN.map((pose) => answer(trained, seed, withPerson(p, pose, room()), room(), (from += 40), 0.5).familiar);

      for (const name of ['naive', 'trained'] as const) {
        for (const bg of ['roomA', 'roomB'] as const) {
          const r = table[name][bg];
          console.log(`MEASURED seed ${seed} ${name} ${bg}: A ${r.A.map(f3).join('/')}, B ${r.B.map(f3).join('/')}, C ${r.C.map(f3).join('/')}, empty ${f3(r.empty)}`);
        }
      }
      console.log(`MEASURED seed ${seed} trained, face at the fovea's edge: A ${edge.A.map(f3).join('/')}, B ${edge.B.map(f3).join('/')}, C ${edge.C.map(f3).join('/')}; training ${trainS.toFixed(0)} s`);

      const T = table.trained;
      const means = (r: Record<Who, number[]>): Record<Who, number> => ({ A: mean(r.A), B: mean(r.B), C: mean(r.C) });
      const ma = means(T.roomA);
      const mb = means(T.roomB);
      const me = means(edge);
      const marginA = ma.A - Math.max(ma.B, ma.C);
      const marginB = mb.A - Math.max(mb.B, mb.C);
      const naiveMeans = Object.values(means(table.naive.roomA));
      console.log(
        `MEASURED seed ${seed} bands: 1 margin ${f3(marginA)} (least A view over the most familiar B/C view ${f3(Math.min(...T.roomA.A) - Math.max(...T.roomA.B, ...T.roomA.C))}); ` +
          `2 naive spread ${f3(Math.max(...naiveMeans) - Math.min(...naiveMeans))}; 3 margin in room B ${f3(marginB)}; ` +
          `4a empty rooms ${f3(T.roomA.empty)} / ${f3(T.roomB.empty)}; 4b A room A - room B ${f3(ma.A - mb.A)}; edge margin ${f3(me.A - Math.max(me.B, me.C))}`,
      );

      // 1. Familiar over new, the same room: on the mean by at least 0.03, and every view of A over every view of B and C.
      expect(marginA).toBeGreaterThanOrEqual(0.03);
      expect(Math.min(...T.roomA.A)).toBeGreaterThan(Math.max(...T.roomA.B, ...T.roomA.C));
      // 2. A bird that saw nobody prefers nobody.
      expect(Math.max(...naiveMeans) - Math.min(...naiveMeans)).toBeLessThanOrEqual(0.03);
      // 3. Another room behind: the difference stays, at least 0.03 and at least half of it in the room it was learned in.
      expect(marginB).toBeGreaterThanOrEqual(0.03);
      expect(marginB).toBeGreaterThanOrEqual(0.5 * marginA);
      // 4a. The room alone, either room, is as familiar as at birth.
      expect(Math.abs(T.roomA.empty - 1)).toBeLessThanOrEqual(0.02);
      expect(Math.abs(T.roomB.empty - 1)).toBeLessThanOrEqual(0.02);
      // 4b. A is as familiar in front of the other room as in front of the room A was seen in.
      expect(Math.abs(ma.A - mb.A)).toBeLessThanOrEqual(0.02);
      // 9. (main session, 16 December 2026) A face at the edge of the fovea: the one seen for days is still ahead.
      expect(me.A - Math.max(me.B, me.C)).toBeGreaterThan(0);
    }, 1_800_000);
  }
});
