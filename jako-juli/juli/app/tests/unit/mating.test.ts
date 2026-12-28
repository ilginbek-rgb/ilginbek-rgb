/**
 * Vent contact between Juli and the neighbouring male, as the two programs agreed (mating.ts),
 * and what Juli's body makes of it: nothing yet (no skin receptors, no sperm by contact alone);
 * fertile eggs only with sperm stored.
 */
import * as fs from 'node:fs';
import * as path from 'node:path';
import { afterAll, describe, expect, it, vi } from 'vitest';
import { HypoCircuit } from '../../src/core/neuro/hypo';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import { receiveSperm } from '../../src/core/bio/repro';
import type { NeighbourBird, Vent } from '../../src/main/logic/habitat';
import { MutualContactMeter, PEER_TILT_DEG, SAMPLE_AGE_MAX_MS, SAMPLE_GAP_MAX_MS, VENT_CONTACT_PX, VentContactTracker, mutualOverlapMs, ownCommon, peerCommon } from '../../src/main/logic/mating';
import { FIXTURE_DIR, JULI_TEST_ID, JULI_TEST_SESSION, VENT_T0, jakoSampleAt, juliVentSamples } from '../helpers/ventSamples';
import { MIXED_PLAN, ScriptedBird } from '../helpers/scriptedBird';
import { parseNeighbour } from '../../src/main/logic/habitat';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const P_MID = 300;
const OWN: Vent = { x: 100, y: 320, z: 0 };
/** A neighbour whose vent, turned into the common frame, lies `off` px to the right of OWN. */
function peer(utcMs: number, off = 0, session = 'jako-s'): NeighbourBird {
  const t = (PEER_TILT_DEG * Math.PI) / 180;
  // down 20 and depth 0 in the common frame: dy cos - z sin = 20, dy sin + z cos = 0.
  const dy = 20 * Math.cos(t);
  const z = -20 * Math.sin(t);
  return { id: 'jako', session, utcMs, body: { x: 0, y: 0, width: 10, height: 10 }, perch: null, pose: null, bowls: [], sex: 'Male', vent: { x: OWN.x + off, y: P_MID + dy, z } };
}

describe('the common frame and the stretch of contact (agreed with Codex)', () => {
  it('turns both vents into one frame: hers as it is, his out of his 21 degree view', () => {
    const a = ownCommon(OWN, P_MID);
    const b = peerCommon(peer(0).vent as Vent, P_MID);
    expect(a.down).toBeCloseTo(20, 9);
    expect(b.down).toBeCloseTo(20, 9);
    expect(b.depth).toBeCloseTo(0, 9);
    expect(ownCommon({ x: 0, y: P_MID, z: 10 }, P_MID).down).toBeCloseTo(-3, 9);
  });

  it('counts samples within 2 px, from her first sample to his last; a repeated file does not lengthen it', () => {
    const tr = new VentContactTracker();
    tr.sample(1000, OWN, peer(1000), P_MID);
    expect(tr.current).toBeNull(); // no length yet
    tr.sample(1250, OWN, peer(1000), P_MID); // the same file again
    tr.sample(1500, OWN, peer(1500, VENT_CONTACT_PX * 0.9), P_MID);
    tr.sample(1750, OWN, peer(1500), P_MID);
    expect(tr.current).toEqual({ peerSession: 'jako-s', fromUtcMs: 1000, toUtcMs: 1500 });
    tr.sample(2000, OWN, peer(2000), P_MID);
    expect(tr.current?.toUtcMs).toBe(2000);
  });

  it('ends the stretch, and publishes none, past 2 px, with a stale or reversed clock, after a gap on either side, with another session and in flight', () => {
    const contact = () => {
      const tr = new VentContactTracker();
      tr.sample(1000, OWN, peer(1000), P_MID);
      tr.sample(1500, OWN, peer(1500), P_MID);
      expect(tr.current).not.toBeNull();
      return tr;
    };
    const far = contact();
    far.sample(2000, OWN, peer(2000, 2.5), P_MID);
    expect(far.current).toBeNull();
    // The old stretch is not published again when the vents meet once more: a new one begins.
    far.sample(2500, OWN, peer(2500), P_MID);
    expect(far.current).toBeNull();
    far.sample(3000, OWN, peer(3000), P_MID);
    expect(far.current).toEqual({ peerSession: 'jako-s', fromUtcMs: 2500, toUtcMs: 3000 });
    const stale = contact();
    stale.sample(1500 + SAMPLE_AGE_MAX_MS + 1, OWN, peer(1500 + 0.5), P_MID);
    expect(stale.current).toBeNull();
    const reversedPeer = contact();
    reversedPeer.sample(2000, OWN, peer(1400), P_MID);
    expect(reversedPeer.current).toBeNull();
    const reversedOwn = contact();
    reversedOwn.sample(1400, OWN, peer(1400 - 1), P_MID);
    expect(reversedOwn.current).toBeNull();
    const ownGap = contact();
    ownGap.sample(1500 + SAMPLE_GAP_MAX_MS + 1, OWN, peer(1500 + SAMPLE_GAP_MAX_MS + 1), P_MID);
    expect(ownGap.current).toBeNull();
    // His clock jumps while hers does not (his file was not written for a while).
    const peerGap = contact();
    peerGap.sample(2000, OWN, { ...peer(2000), utcMs: 1500 + SAMPLE_GAP_MAX_MS + 1 - 0 }, P_MID);
    expect(peerGap.current).toBeNull();
    const other = contact();
    other.sample(2000, OWN, peer(1900, 0, 'another'), P_MID);
    expect(other.current).toBeNull();
    other.sample(2500, OWN, peer(2400, 0, 'another'), P_MID);
    expect(other.current).toEqual({ peerSession: 'another', fromUtcMs: 2000, toUtcMs: 2400 });
    const flying = contact();
    flying.sample(2000, null, peer(2000), P_MID);
    expect(flying.current).toBeNull();
    const gone = contact();
    gone.sample(2000, OWN, null, P_MID);
    expect(gone.current).toBeNull();
  });

  it('is mutual only when each names the other and the stretches overlap; what is told is how much it grew', () => {
    const mine = { peerSession: 'jako-s', fromUtcMs: 1000, toUtcMs: 4000 };
    const his = (from: number, to: number, names = JULI_TEST_SESSION): NeighbourBird => ({ ...peer(to), ventContact: { peerSession: names, fromUtcMs: from, toUtcMs: to } });
    expect(mutualOverlapMs(mine, JULI_TEST_SESSION, his(2000, 5000))).toBe(2000);
    expect(mutualOverlapMs(mine, JULI_TEST_SESSION, his(2000, 5000, 'someone-else'))).toBe(0);
    expect(mutualOverlapMs(mine, JULI_TEST_SESSION, his(4000, 5000))).toBe(0);
    expect(mutualOverlapMs({ ...mine, peerSession: 'x' }, JULI_TEST_SESSION, his(2000, 5000))).toBe(0);
    const m = new MutualContactMeter();
    expect(m.grown(mine, JULI_TEST_SESSION, his(3500, 5000))).toBe(0.5);
    expect(m.grown(mine, JULI_TEST_SESSION, his(2000, 5000))).toBe(1.5);
    expect(m.grown(mine, JULI_TEST_SESSION, his(2000, 5000))).toBeNull();
    // A new stretch of hers starts the count again.
    expect(m.grown({ ...mine, fromUtcMs: 4500, toUtcMs: 4800 }, JULI_TEST_SESSION, his(4500, 5000))).toBeCloseTo(0.3, 9);
  });
});

describe("cross samples with Jako's program", () => {
  it("reads Jako's real drawer sample: his vent with three coordinates and his sex", () => {
    const j = jakoSampleAt(VENT_T0);
    expect(j.sex).toBe('Male');
    expect(j.vent).toEqual({ x: 261.72387922322423, y: 267.75810299590853, z: -7.7508170241346637 });
    expect(j.bodyParts?.length).toBe(10);
  });

  it('Juli\'s own publisher at t0, t0+500, t0+1000 (body aligned by hand onto his vent): the files in tests/fixtures/ureme are exactly its output', () => {
    const samples = juliVentSamples();
    expect(samples.map((s) => s.presence.utcMs)).toEqual([VENT_T0, VENT_T0 + 500, VENT_T0 + 1000]);
    for (const s of samples) {
      expect(s.distancePx).toBeLessThan(1e-9);
      expect(s.presence.vent?.z).toBe(0);
      expect(fs.readFileSync(path.join(FIXTURE_DIR, s.file), 'utf8')).toBe(JSON.stringify(s.presence) + '\n');
    }
    expect(samples[0]?.presence.ventContact).toBeUndefined();
    expect(samples[1]?.presence.ventContact).toEqual({ peerSession: '8cc94e74f2144bb3b0008c7917f07151', fromUtcMs: VENT_T0, toUtcMs: VENT_T0 + 500 });
    expect(samples[2]?.presence.ventContact).toEqual({ peerSession: '8cc94e74f2144bb3b0008c7917f07151', fromUtcMs: VENT_T0, toUtcMs: VENT_T0 + 1000 });
  });
});

describe("the cross test: Jako's real program answering Juli's samples (Codex, 11 Dec 2026)", () => {
  // Jako's drawer, reader and publisher read juli-vent-t{0,1,2}.json and wrote these (copied from
  // the exchange folder of Codex's temporary build). Both bodies were aligned by hand.
  const reply = (k: number, nowMs?: number) => {
    const raw = fs.readFileSync(path.join(FIXTURE_DIR, `jako-reply-t${k}.json`), 'utf8');
    const utcMs = (JSON.parse(raw) as { utcMs: number }).utcMs;
    return { raw, read: parseNeighbour(raw, nowMs ?? utcMs, JULI_TEST_ID) };
  };
  const juli = juliVentSamples();

  it('mutual overlap 0, 500 and 1000 ms at t0, t1, t2 as Juli reads it; her skin is told 0.5 s at t1 and 0.5 s more at t2', () => {
    const overlaps = [0, 1, 2].map((k) => mutualOverlapMs(juli[k]?.presence.ventContact ?? null, JULI_TEST_SESSION, reply(k).read));
    measured.push(`cross test, mutual overlap at t0/t1/t2 read by Juli: ${overlaps.join(' / ')} ms`);
    expect(overlaps).toEqual([0, 500, 1000]);
    const meter = new MutualContactMeter();
    const told = [0, 1, 2].map((k) => meter.grown(juli[k]?.presence.ventContact ?? null, JULI_TEST_SESSION, reply(k).read));
    expect(told).toEqual([null, 0.5, 0.5]);
  });

  it('negative controls: a stale reply, another session on either side, his contact naming someone else: no overlap', () => {
    const mine = juli[2]?.presence.ventContact ?? null;
    expect(reply(2, VENT_T0 + 1000 + 3001).read).toBeNull();
    const his = reply(2).read as NeighbourBird;
    expect(mutualOverlapMs(mine, JULI_TEST_SESSION, { ...his, session: 'another-session' })).toBe(0);
    expect(mutualOverlapMs(mine, 'another-juli-session', his)).toBe(0);
    expect(mutualOverlapMs(mine, JULI_TEST_SESSION, { ...his, ventContact: { ...(his.ventContact as NonNullable<NeighbourBird['ventContact']>), peerSession: 'someone-else' } })).toBe(0);
    // Juli's own tracker, fed his replies, then his session changes: nothing is published.
    const tr = new VentContactTracker();
    const own = juli[0]?.presence.vent as Vent;
    const mid = (juli[0]?.presence.perch.y0 ?? 0);
    for (const k of [0, 1, 2]) tr.sample(VENT_T0 + 500 * k, own, reply(k).read, mid);
    expect(tr.current).toEqual({ peerSession: '8cc94e74f2144bb3b0008c7917f07151', fromUtcMs: VENT_T0, toUtcMs: VENT_T0 + 1000 });
    tr.sample(VENT_T0 + 1500, own, { ...(reply(2).read as NeighbourBird), session: 'another-session', utcMs: VENT_T0 + 1500 }, mid);
    expect(tr.current).toBeNull();
  });
});

describe("what Juli's body makes of a mutual contact", () => {
  const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
  const make = (sex: 'female' | 'male') => Simulation.createNew({ seed: 21, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '', sex });
  const sperm = (sim: Simulation) => (sim.getState() as unknown as { bio: { repro: { sperm: number } } }).bio.repro.sperm;

  it('a contact is felt by the skin of her vent for as long as it lasts; no sperm passes by it; a male\'s body is not run', () => {
    const touched = make('female');
    const pressed: number[] = [];
    const spy = vi.spyOn(HypoCircuit.prototype, 'feel');
    spy.mockImplementation(function (this: HypoCircuit, _input, pressMs) {
      pressed.push(pressMs);
      return { gnrh: 0, vip: 0, pom: 0 };
    });
    expect(touched.command({ type: 'ventContact', seconds: 0.25 }).ok).toBe(true);
    expect(touched.command({ type: 'ventContact', seconds: 60 }).ok).toBe(true);
    const male = make('male');
    expect(male.command({ type: 'ventContact', seconds: 5 }).ok).toBe(true);
    spy.mockRestore();
    expect(pressed).toEqual([250, P('hypo.skin.feelMaxS') * 1000]);
    expect(sperm(touched)).toBe(0);
    expect(sperm(male)).toBe(0);
    expect(touched.command({ type: 'ventContact', seconds: Number.NaN }).ok).toBe(false);
  });

  it('her vent skin adapts: a pressed skin fires less and less, its relay less still (tired synapses); rest brings both back; the press raises POM', () => {
    const h = new HypoCircuit(5, null);
    const input = { maturity: 1, t3: 1, e2: 0.5, p4: 0, prl: 0, stress: 0.15, dark: 0, mateNear: 1, cavity: 0, brood: 0 };
    const calm = h.episode(input).pom;
    const slices: Array<{ receptors: number; relay: number; pom: number }> = [];
    for (let k = 0; k < 20; k++) {
      const out = h.feel(input, 250, k === 0 ? Infinity : 0);
      slices.push({ ...h.skinLevels(250), pom: out.pom });
    }
    const after = h.feel(input, 250, 20_000);
    const rested = { ...h.skinLevels(250), pom: after.pom };
    const first = slices[0] as (typeof slices)[number];
    const last = slices[19] as (typeof slices)[number];
    measured.push(`vent skin pressed 5 s in 0.25 s slices: receptors ${first.receptors.toFixed(2)} -> ${last.receptors.toFixed(2)}, relay ${first.relay.toFixed(2)} -> ${last.relay.toFixed(2)}, POM ${first.pom.toFixed(2)} -> ${last.pom.toFixed(2)} (untouched episode ${calm.toFixed(2)}); after 20 s rest: receptors ${rested.receptors.toFixed(2)}, relay ${rested.relay.toFixed(2)}, POM ${rested.pom.toFixed(2)}`);
    expect(first.receptors).toBeGreaterThan(0);
    expect(last.receptors).toBeLessThan(first.receptors);
    expect(last.relay / Math.max(1e-9, first.relay)).toBeLessThan(last.receptors / first.receptors);
    expect(first.pom).toBeGreaterThan(calm);
    expect(rested.receptors).toBeGreaterThan(last.receptors);
    expect(rested.relay).toBeGreaterThan(last.relay);
  });

  it('an egg is fertile only when sperm was stored before ovulation; without it she lays all the same', () => {
    const oviductFertile = (mated: boolean) => {
      const bird = new ScriptedBird({ seed: 3, dtS: 10, plan: MIXED_PLAN, options: { lightsOnHour: 6, lightsOffHour: 20 } });
      if (mated) for (let i = 0; i < 3; i++) receiveSperm(bird.bio);
      for (let min = 0; min < 30 * 1440; min++) {
        bird.bio.repro.gnrh = Math.min(1, 0.5 + bird.bio.repro.p4);
        bird.run(60);
        if (bird.bio.repro.oviduct) return bird.bio.repro.oviduct.fertile;
      }
      throw new Error('no ovulation in 30 days');
    };
    expect(oviductFertile(true)).toBe(true);
    expect(oviductFertile(false)).toBe(false);
  });
});
