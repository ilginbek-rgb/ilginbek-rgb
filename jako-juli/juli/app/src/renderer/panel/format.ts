/**
 * Pure formatting helpers for the panel (Turkish locale). No DOM access, so they are unit tested.
 */
import type { LifeStage, ParamStatus } from '../../core/types';

const LOCALE = 'tr-TR';
const numberFormats = new Map<number, Intl.NumberFormat>();

function nf(digits: number): Intl.NumberFormat {
  let f = numberFormats.get(digits);
  if (!f) {
    f = new Intl.NumberFormat(LOCALE, { minimumFractionDigits: digits, maximumFractionDigits: digits });
    numberFormats.set(digits, f);
  }
  return f;
}

/** Fixed number of decimals, Turkish separators ("1.234,5"). Non-finite values become "—". */
export function formatFixed(v: number, digits: number): string {
  if (!Number.isFinite(v)) return '—';
  const s = nf(digits).format(v);
  // Avoid "-0" / "-0,0" after rounding.
  return /^-0(,0+)?$/.test(s) ? s.slice(1) : s;
}

/** Number of decimals that keeps about three significant digits without jitter in small values. */
export function autoDigits(v: number): number {
  const a = Math.abs(v);
  if (!Number.isFinite(a) || a >= 100 || a === 0) return 0;
  if (a >= 10) return 1;
  if (a >= 1) return 2;
  return 3;
}

/** A snapshot value as shown in the vitals table; strings pass through unchanged. */
export function formatValue(v: number | string): string {
  if (typeof v === 'string') return v;
  if (Number.isInteger(v)) return formatFixed(v, 0);
  return formatFixed(v, autoDigits(v));
}

export function formatGrams(g: number): string {
  return `${formatFixed(g, g >= 100 ? 0 : 1)} g`;
}

export function formatMl(ml: number): string {
  return `${formatFixed(ml, ml >= 100 ? 0 : 1)} mL`;
}

/** 0..1 fraction as "%42". Turkish puts the percent sign in front. */
export function formatPercent(frac: number): string {
  if (!Number.isFinite(frac)) return '—';
  return `%${formatFixed(Math.round(frac * 100), 0)}`;
}

const DAYS_PER_YEAR = 365;

/** Whole months and remaining days of an age in days (12 months = 365 days, as the core starts the bird at 365 d). */
export function ageParts(ageDays: number): { months: number; days: number } {
  const d = Math.max(0, ageDays);
  const monthLen = DAYS_PER_YEAR / 12;
  const months = Math.floor(d / monthLen + 1e-9);
  const days = Math.max(0, Math.floor(d - months * monthLen + 1e-9));
  return { months, days };
}

export function formatAge(ageDays: number): string {
  const { months, days } = ageParts(ageDays);
  return `${months} ay ${days} gün`;
}

const STAGES: Record<LifeStage, string> = {
  juvenile: 'Genç (ilk tüyler)',
  subadult: 'Ergenliğe yakın',
  adult: 'Ergin',
  senior: 'Yaşlı',
};

export function stageLabel(stage: LifeStage): string {
  return STAGES[stage] ?? stage;
}

/** Hour of day 0..24 as "HH:MM". */
export function formatHour(hourOfDay: number): string {
  const h = ((hourOfDay % 24) + 24) % 24;
  let total = Math.floor(h * 60 + 1e-6);
  if (total >= 24 * 60) total = 0;
  const hh = Math.floor(total / 60);
  const mm = total % 60;
  return `${String(hh).padStart(2, '0')}:${String(mm).padStart(2, '0')}`;
}

/** Whole hour 0..23 as "07:00". */
export function formatWholeHour(h: number): string {
  return `${String(((Math.round(h) % 24) + 24) % 24).padStart(2, '0')}:00`;
}

/** Epoch ms in the computer's time zone, e.g. "9 Ara 2026 14:05:09". `timeZone` is for tests. */
export function formatDateTime(ms: number, withSeconds = true, timeZone?: string): string {
  if (!Number.isFinite(ms)) return '—';
  const opts: Intl.DateTimeFormatOptions = {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  };
  if (withSeconds) opts.second = '2-digit';
  if (timeZone) opts.timeZone = timeZone;
  return new Intl.DateTimeFormat(LOCALE, opts).format(ms);
}

export function formatBytes(bytes: number): string {
  if (!Number.isFinite(bytes) || bytes < 0) return '—';
  if (bytes < 1024) return `${formatFixed(bytes, 0)} B`;
  if (bytes < 1024 * 1024) return `${formatFixed(bytes / 1024, 1)} KB`;
  return `${formatFixed(bytes / (1024 * 1024), 1)} MB`;
}

/** Duration in seconds as Turkish words: "3 gün 4 sa", "2 sa 5 dk", "40 sn". */
export function formatDuration(seconds: number): string {
  if (!Number.isFinite(seconds) || seconds < 0) return '—';
  const s = Math.round(seconds);
  const d = Math.floor(s / 86400);
  const h = Math.floor((s % 86400) / 3600);
  const m = Math.floor((s % 3600) / 60);
  if (d > 0) return h > 0 ? `${d} gün ${h} sa` : `${d} gün`;
  if (h > 0) return m > 0 ? `${h} sa ${m} dk` : `${h} sa`;
  if (m > 0) return `${m} dk`;
  return `${s} sn`;
}

/** Turkish display text of a status tag (the contract spells K-zayif without the dotless ı). */
export function statusLabel(status: ParamStatus): string {
  return status === 'K-zayif' ? 'K-zayıf' : status;
}

export const STATUS_EXPLANATION: Record<ParamStatus, string> = {
  K: 'Kaynaklı: değer belirtilen kaynaktan alındı.',
  'K-zayif': 'Zayıf kaynaklı: ikincil kaynak, özet ya da doğrulanmamış değer.',
  V: 'Simülasyon varsayımı: ölçülmüş bir değer değil, modelin çalışması için seçildi.',
};

/** "x1", "x60" for the speed selector. */
export function formatSpeed(speed: number): string {
  return `×${formatFixed(speed, 0)}`;
}

/** Static numbers (parameter values): up to four significant digits, no trailing zeros. */
export function formatPlain(v: number): string {
  if (!Number.isFinite(v)) return '—';
  if (v !== 0 && Math.abs(v) < 0.001) return v.toExponential(2).replace('.', ',');
  return new Intl.NumberFormat(LOCALE, { maximumSignificantDigits: Math.abs(v) >= 1e4 ? 21 : 4 }).format(v);
}
