/**
 * Sleep schedule of a free-running bird (default lights 07:00-20:00, 11 h of darkness).
 * Bands from the brief: onset within ~45 min after lights-off, wake within ~45 min of lights-on,
 * 10-12.5 h of sleep per day, at most ~1 h of daytime napping on a normal day.
 */
import { beforeAll, describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import type { DayRecord } from '../helpers/scriptedBird';
import { PELLET_PLAN, ScriptedBird } from '../helpers/scriptedBird';

const LIGHTS_ON = P('sleep.defaultLightsOnH');
const LIGHTS_OFF = P('sleep.defaultLightsOffH');
const WINDOW_H = 0.75;

describe('sleep schedule, 7-day free run', () => {
  let bird: ScriptedBird;
  let days: DayRecord[];

  beforeAll(() => {
    bird = new ScriptedBird({ seed: 21, dtS: 5, idealMass: 460, plan: PELLET_PLAN });
    bird.runDays(7);
    days = bird.days;
    console.log(
      days
        .map(
          (d) =>
            `gün ${d.day}: uyku ${d.sleepH.toFixed(2)} sa, gündüz şekerlemesi ${d.napH.toFixed(2)} sa, ` +
            `yatış ${d.sleepOnsetHour?.toFixed(2) ?? '-'}, kalkış ${d.wakeHour?.toFixed(2) ?? '-'}`,
        )
        .join('\n'),
    );
  });

  it('defaults to lights 07:00-20:00', () => {
    expect(LIGHTS_ON).toBe(7);
    expect(LIGHTS_OFF).toBe(20);
    expect(bird.options.lightsOnHour).toBe(7);
    expect(bird.options.lightsOffHour).toBe(20);
  });

  it('falls asleep within 45 min after lights-off, every day', () => {
    for (const d of days) {
      expect(d.sleepOnsetHour, `day ${d.day}`).not.toBeNull();
      const onset = d.sleepOnsetHour ?? 0;
      expect(onset, `day ${d.day}`).toBeGreaterThanOrEqual(LIGHTS_OFF);
      expect(onset, `day ${d.day}`).toBeLessThanOrEqual(LIGHTS_OFF + WINDOW_H);
    }
  });

  it('wakes within 45 min of lights-on, every day', () => {
    for (const d of days) {
      expect(d.wakeHour, `day ${d.day}`).not.toBeNull();
      expect(Math.abs((d.wakeHour ?? 0) - LIGHTS_ON), `day ${d.day}`).toBeLessThanOrEqual(WINDOW_H);
    }
  });

  it('sleeps 10-12.5 h per day with at most 1 h of daytime napping', () => {
    for (const d of days.slice(1)) {
      expect(d.sleepH, `day ${d.day}`).toBeGreaterThanOrEqual(10);
      expect(d.sleepH, `day ${d.day}`).toBeLessThanOrEqual(12.5);
      expect(d.napH, `day ${d.day}`).toBeLessThanOrEqual(1);
    }
  });

  it('sleep pressure cycles without drifting', () => {
    expect(bird.bio.sleepPressure).toBeGreaterThan(0.1);
    expect(bird.bio.sleepPressure).toBeLessThan(0.95);
    expect(bird.bio.healthParts.sleep).toBe(1);
    expect(bird.bio.sleepSecToday / 3600).toBeGreaterThan(9);
    expect(bird.bio.sleepSecToday / 3600).toBeLessThan(13);
  });

  it('follows a changed light schedule (lights 08:00-19:00)', () => {
    const late = new ScriptedBird({
      seed: 21,
      dtS: 10,
      idealMass: 460,
      plan: PELLET_PLAN,
      options: { lightsOnHour: 8, lightsOffHour: 19 },
    });
    late.runDays(4);
    for (const d of late.days.slice(1)) {
      expect(d.sleepOnsetHour ?? 0, `day ${d.day}`).toBeGreaterThanOrEqual(19);
      expect(d.sleepOnsetHour ?? 0, `day ${d.day}`).toBeLessThanOrEqual(19.75);
      expect(Math.abs((d.wakeHour ?? 0) - 8), `day ${d.day}`).toBeLessThanOrEqual(0.75);
      expect(d.sleepH, `day ${d.day}`).toBeGreaterThanOrEqual(10);
      expect(d.sleepH, `day ${d.day}`).toBeLessThanOrEqual(14);
    }
  });

  it('a sleep-deprived bird sleeps longer the next morning (pressure is homeostatic)', () => {
    const tired = new ScriptedBird({ seed: 21, dtS: 10, idealMass: 460, plan: PELLET_PLAN });
    tired.runDays(2);
    tired.bio.sleepPressure = 0.97;
    tired.runDays(1);
    const rested = days[2];
    const after = tired.days[2];
    expect(rested && after).toBeTruthy();
    if (!rested || !after) return;
    expect(after.sleepH).toBeGreaterThan(rested.sleepH + 0.25);
  });
});
