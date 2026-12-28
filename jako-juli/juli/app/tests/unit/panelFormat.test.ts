import { describe, expect, it } from 'vitest';
import {
  ageParts,
  autoDigits,
  formatAge,
  formatBytes,
  formatDateTime,
  formatDuration,
  formatFixed,
  formatHour,
  formatPercent,
  formatPlain,
  formatSpeed,
  formatValue,
  formatWholeHour,
  stageLabel,
  statusLabel,
} from '../../src/renderer/panel/format';

describe('panel number formatting (tr-TR)', () => {
  it('uses Turkish separators and never shows -0', () => {
    expect(formatFixed(1234.5, 1)).toBe('1.234,5');
    expect(formatFixed(-0.0001, 2)).toBe('0,00');
    expect(formatFixed(Number.NaN, 1)).toBe('—');
  });
  it('picks stable decimals by magnitude', () => {
    expect(autoDigits(452.3)).toBe(0);
    expect(autoDigits(28.4)).toBe(1);
    expect(autoDigits(3.1)).toBe(2);
    expect(autoDigits(0.42)).toBe(3);
    expect(formatValue(0.42)).toBe('0,420');
    expect(formatValue(17)).toBe('17');
    expect(formatValue('bakım davranışı')).toBe('bakım davranışı');
  });
  it('formats percent with the sign in front', () => {
    expect(formatPercent(0.631)).toBe('%63');
  });
  it('formats parameter values without trailing zeros', () => {
    expect(formatPlain(0.55)).toBe('0,55');
    expect(formatPlain(30)).toBe('30');
    expect(formatPlain(39.3)).toBe('39,3');
    expect(formatPlain(86400)).toBe('86.400');
  });
  it('formats bytes, speed and durations', () => {
    expect(formatBytes(512)).toBe('512 B');
    expect(formatBytes(48213)).toBe('47,1 KB');
    expect(formatBytes(3 * 1024 * 1024)).toBe('3,0 MB');
    expect(formatSpeed(60)).toBe('×60');
    expect(formatDuration(9.5 * 3600)).toBe('9 sa 30 dk');
    expect(formatDuration(3 * 86400 + 4 * 3600)).toBe('3 gün 4 sa');
    expect(formatDuration(40)).toBe('40 sn');
    expect(formatDuration(-1)).toBe('—');
  });
});

describe('panel time formatting', () => {
  it('splits age into months and days with 12 months = 365 days', () => {
    expect(ageParts(365)).toEqual({ months: 12, days: 0 });
    expect(formatAge(365)).toBe('12 ay 0 gün');
    expect(formatAge(365 + 40)).toBe('13 ay 9 gün');
    expect(formatAge(0)).toBe('0 ay 0 gün');
  });
  it('formats hours of day', () => {
    expect(formatHour(9)).toBe('09:00');
    expect(formatHour(13.5)).toBe('13:30');
    expect(formatHour(23.99)).toBe('23:59');
    expect(formatHour(24)).toBe('00:00');
    expect(formatHour(-1)).toBe('23:00');
    expect(formatWholeHour(7)).toBe('07:00');
  });
  it('formats epoch ms in the given zone', () => {
    const ms = Date.UTC(2026, 11, 9, 9, 0, 5);
    expect(formatDateTime(ms, true, 'UTC')).toBe('9 Ara 2026 09:00:05');
    expect(formatDateTime(ms, false, 'Europe/Istanbul')).toBe('9 Ara 2026 12:00');
  });
});

describe('panel labels', () => {
  it('translates stages and status tags', () => {
    expect(stageLabel('juvenile')).toBe('Genç (ilk tüyler)');
    expect(stageLabel('adult')).toBe('Ergin');
    expect(statusLabel('K-zayif')).toBe('K-zayıf');
    expect(statusLabel('V')).toBe('V');
  });
});
