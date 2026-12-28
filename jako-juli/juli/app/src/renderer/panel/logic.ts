/**
 * Pure panel logic: routing, validation and derived views of snapshot / static data.
 * No DOM access, so everything here is unit tested.
 */
import { formatFixed, formatValue, formatWholeHour } from './format';
import type { FoodCategory, FoodItem, ParamDef, ParamStatus, Prop, Snapshot, VitalRow } from '../../core/types';

/* ------------------------------------------------------------------ */
/* Tabs                                                                */
/* ------------------------------------------------------------------ */

export const TABS = [
  { id: 'bakim', title: 'Bakım' },
  { id: 'izle', title: 'İzle' },
  { id: 'durum', title: 'Durum' },
  { id: 'besinler', title: 'Besinler' },
  { id: 'kayit', title: 'Kayıt' },
  { id: 'hakkinda', title: 'Hakkında' },
] as const;

export type TabId = (typeof TABS)[number]['id'];

const TAB_IDS = new Set<string>(TABS.map((t) => t.id));

/** Tab named by a location hash ("#durum", "durum"); unknown or empty -> null. */
export function tabFromHash(hash: string): TabId | null {
  const id = hash.replace(/^#/, '').trim().toLowerCase();
  return TAB_IDS.has(id) ? (id as TabId) : null;
}

/* ------------------------------------------------------------------ */
/* Naming                                                              */
/* ------------------------------------------------------------------ */

export const NAME_MAX = 24;

export type Validation = { ok: true; value: string } | { ok: false; messageTr: string };

/** 1..24 characters after trimming (counted as user-visible characters, not UTF-16 units). */
export function validateName(raw: string): Validation {
  const value = raw.trim().replace(/\s+/g, ' ');
  const len = Array.from(value).length;
  if (len === 0) return { ok: false, messageTr: 'Lütfen bir isim yaz.' };
  if (len > NAME_MAX) return { ok: false, messageTr: `İsim en fazla ${NAME_MAX} karakter olabilir (şu an ${len}).` };
  return { ok: true, value };
}

/* ------------------------------------------------------------------ */
/* Containers                                                          */
/* ------------------------------------------------------------------ */

/** The home stand lives in the primary room; fall back to the first cup found. */
export function findProp(s: Snapshot, kind: Prop['kind']): Prop | undefined {
  const primary = s.rooms.find((r) => r.primary)?.key;
  return s.props.find((p) => p.kind === kind && p.room === primary) ?? s.props.find((p) => p.kind === kind);
}

export interface CupLine {
  foodId: string;
  nameTr: string;
  grams: number;
}

export interface CupSummary {
  lines: CupLine[];
  totalG: number;
  capacityG: number;
  /** Grams that still fit. */
  freeG: number;
}

/** Contents of the food cup merged by food id, largest first. */
export function cupSummary(cup: Prop | undefined, foods: readonly FoodItem[]): CupSummary {
  const byId = new Map<string, number>();
  for (const p of cup?.food ?? []) {
    if (p.grams > 0) byId.set(p.foodId, (byId.get(p.foodId) ?? 0) + p.grams);
  }
  const names = new Map(foods.map((f) => [f.id, f.nameTr]));
  const lines = Array.from(byId, ([foodId, grams]) => ({ foodId, grams, nameTr: names.get(foodId) ?? foodId }));
  lines.sort((a, b) => b.grams - a.grams || a.foodId.localeCompare(b.foodId));
  const totalG = lines.reduce((a, l) => a + l.grams, 0);
  const capacityG = cup?.foodCapacityG ?? 0;
  return { lines, totalG, capacityG, freeG: Math.max(0, capacityG - totalG) };
}

/** Preset amounts offered for a food, grams. Small for energy-dense or treat items. */
export function gramPresets(food: FoodItem | undefined): number[] {
  if (!food) return [5, 10, 20];
  switch (food.category) {
    case 'pellet':
      return [10, 20, 30];
    case 'seed':
    case 'nut':
    case 'treat':
      return [1, 2, 5];
    default:
      return [5, 10, 15];
  }
}

/** Client-side check before sending addFood; the core still has the final word. */
export function validateGrams(raw: string, freeG: number): { ok: true; grams: number } | { ok: false; messageTr: string } {
  const grams = Number(raw.replace(',', '.'));
  if (!Number.isFinite(grams) || grams <= 0) return { ok: false, messageTr: 'Miktar sıfırdan büyük bir sayı olmalı.' };
  if (grams > freeG + 1e-9) {
    return { ok: false, messageTr: `Kapta yalnızca ${formatFixed(Math.floor(freeG * 10) / 10, 1)} g yer var.` };
  }
  return { ok: true, grams };
}

/** Offerable foods grouped by category in a stable order, for the add-food picker. */
export function offerableByCategory(foods: readonly FoodItem[]): Array<{ category: FoodCategory; labelTr: string; items: FoodItem[] }> {
  const out: Array<{ category: FoodCategory; labelTr: string; items: FoodItem[] }> = [];
  for (const cat of CATEGORY_ORDER) {
    const items = foods.filter((f) => f.offerable && f.category === cat);
    if (items.length > 0) out.push({ category: cat, labelTr: categoryLabel(cat), items });
  }
  return out;
}

/* ------------------------------------------------------------------ */
/* Foods table                                                         */
/* ------------------------------------------------------------------ */

const CATEGORY_ORDER: FoodCategory[] = ['pellet', 'seed', 'nut', 'legume', 'vegetable', 'fruit', 'treat', 'toxic'];

const CATEGORY_LABELS: Record<FoodCategory, string> = {
  pellet: 'Pelet',
  seed: 'Tohum',
  nut: 'Kuruyemiş',
  vegetable: 'Sebze',
  fruit: 'Meyve',
  legume: 'Baklagil',
  treat: 'Ödül',
  toxic: 'Zehirli',
};

export function categoryLabel(c: FoodCategory): string {
  return CATEGORY_LABELS[c] ?? c;
}

/** Registry keys of the ME factors (kJ per g protein / fat / NFE). */
export const ME_PARAM_KEYS = ['energy.mePerGProteinKJ', 'energy.mePerGFatKJ', 'energy.mePerGNfeKJ'] as const;

/**
 * Metabolisable energy, kJ per g as fed, with the factors taken from the parameter registry the
 * shell sent. Null when a factor is missing (the panel then shows "—" instead of guessing).
 */
export function foodEnergyKJPerG(f: FoodItem, params: readonly ParamDef[]): number | null {
  const v = ME_PARAM_KEYS.map((k) => params.find((p) => p.key === k)?.value);
  const [p, fat, c] = v;
  if (p === undefined || fat === undefined || c === undefined) return null;
  return (p * f.protein + fat * f.fat + c * f.nfe) / 100;
}

/** Short hint from the recommended maximum share of daily as-fed intake (fits a narrow table cell). */
export function suitabilityHint(maxShare: number): string {
  if (maxShare <= 0) return 'Verilmez';
  const pct = Math.round(maxShare * 100);
  if (maxShare >= 0.999) return 'Temel besin';
  if (maxShare >= 0.3) return `Düzenli · en çok %${pct}`;
  if (maxShare >= 0.1) return `Ölçülü · en çok %${pct}`;
  return `Ara sıra · en çok %${pct}`;
}

/** Long form of the hint for tooltips. */
export function suitabilityTitle(maxShare: number): string {
  if (maxShare <= 0) return 'Hiç verilmez.';
  if (maxShare >= 0.999) return 'Günlük beslenmenin tamamını oluşturabilir.';
  return `Günlük yenen miktarın en çok %${Math.round(maxShare * 100)}'i kadar olması önerilir.`;
}

export function sortFoods(foods: readonly FoodItem[]): FoodItem[] {
  return foods.slice().sort((a, b) => CATEGORY_ORDER.indexOf(a.category) - CATEGORY_ORDER.indexOf(b.category) || a.nameTr.localeCompare(b.nameTr, 'tr'));
}

/* ------------------------------------------------------------------ */
/* Vitals                                                              */
/* ------------------------------------------------------------------ */

export const VITAL_GROUPS: Array<{ id: VitalRow['group']; titleTr: string }> = [
  { id: 'kimlik', titleTr: 'Kimlik' },
  { id: 'beden', titleTr: 'Beden' },
  { id: 'sindirim', titleTr: 'Sindirim' },
  { id: 'ihtiyac', titleTr: 'İhtiyaçlar' },
  { id: 'durum', titleTr: 'Genel durum' },
  { id: 'beyin', titleTr: 'Beyin (sinir ağı)' },
  { id: 'ureme', titleTr: 'Üreme (yalnız izleme)' },
  { id: 'bag', titleTr: 'Bağ' },
  { id: 'defter', titleTr: 'Birikimli defter (yumurtadan çıkıştan beri)' },
];

/** Vitals in contract group order; unknown groups go last under "Diğer". Row order inside a group is kept. */
export function groupVitals(rows: readonly VitalRow[]): Array<{ id: string; titleTr: string; rows: VitalRow[] }> {
  const known = new Set<string>(VITAL_GROUPS.map((g) => g.id));
  const out = VITAL_GROUPS.map((g) => ({ id: g.id as string, titleTr: g.titleTr, rows: rows.filter((r) => r.group === g.id) }));
  const other = rows.filter((r) => !known.has(r.group));
  if (other.length > 0) out.push({ id: 'diger', titleTr: 'Diğer', rows: other });
  return out.filter((g) => g.rows.length > 0);
}

/** Changes when rows are added, removed or reordered (then the table is rebuilt, otherwise only values change). */
export function vitalsLayoutKey(rows: readonly VitalRow[]): string {
  return rows.map((r) => `${r.group}/${r.key}`).join('|');
}

/* ------------------------------------------------------------------ */
/* Parameters                                                          */
/* ------------------------------------------------------------------ */

export type StatusFilter = 'all' | ParamStatus;

/** Case-insensitive (Turkish) search over key, meaning, unit and source. */
export function filterParams(params: readonly ParamDef[], query: string, status: StatusFilter): ParamDef[] {
  const q = query.trim().toLocaleLowerCase('tr');
  return params.filter((p) => {
    if (status !== 'all' && p.status !== status) return false;
    if (!q) return true;
    return [p.key, p.meaning, p.unit, p.source].some((s) => s.toLocaleLowerCase('tr').includes(q));
  });
}

export function countByStatus(params: readonly ParamDef[]): Record<ParamStatus, number> {
  const out: Record<ParamStatus, number> = { K: 0, 'K-zayif': 0, V: 0 };
  for (const p of params) out[p.status]++;
  return out;
}

/* ------------------------------------------------------------------ */
/* Options that the snapshot does not carry                            */
/* ------------------------------------------------------------------ */

/**
 * The Snapshot contract has no field for the offline policy or the lights schedule. If the core
 * publishes them as vitals rows with these keys the panel shows the current value; otherwise it
 * falls back to the last value set from this panel (local storage) and then to the defaults.
 */
export const OPTION_VITAL_KEYS = { offlinePolicy: 'options.offlinePolicy', lightsOn: 'options.lightsOnHour', lightsOff: 'options.lightsOffHour' } as const;

export const DEFAULT_LIGHTS = { onHour: 7, offHour: 20 };

export type OfflinePolicy = 'maintenance' | 'nearReal';

export function vitalValue(s: Snapshot | null, key: string): number | string | undefined {
  return s?.vitals.find((r) => r.key === key)?.value;
}

export function readPolicy(v: unknown): OfflinePolicy | null {
  return v === 'maintenance' || v === 'nearReal' ? v : null;
}

export function readHour(v: unknown): number | null {
  const n = typeof v === 'string' ? Number(v) : v;
  return typeof n === 'number' && Number.isInteger(n) && n >= 0 && n <= 23 ? n : null;
}

export function validateLights(onHour: number, offHour: number): Validation {
  if (readHour(onHour) === null || readHour(offHour) === null) return { ok: false, messageTr: 'Saatler 0 ile 23 arasında olmalı.' };
  if (onHour === offHour) return { ok: false, messageTr: 'Açılış ve kapanış saati aynı olamaz.' };
  return { ok: true, value: `${onHour}-${offHour}` };
}

/** Allowed speeds in the UI (the core accepts these through setSpeed). */
export const SPEEDS = [1, 2, 5, 10, 30, 60] as const;

/** Bird body length range, DIP (brief: 80–260). */
export const BIRD_SIZE = { min: 80, max: 260, step: 5, default: 140 } as const;

export function hygieneLabel(h: number): string {
  if (h >= 0.9) return 'Temiz';
  if (h >= 0.7) return 'Biraz kirli';
  if (h >= 0.4) return 'Kirli';
  return 'Çok kirli';
}

const POLICY_LABELS: Record<OfflinePolicy, string> = { maintenance: 'Bakım modu', nearReal: 'Gerçeğe yakın' };

export function policyLabel(p: OfflinePolicy): string {
  return POLICY_LABELS[p];
}

/** Display text of a vitals value; option rows the core may publish get readable Turkish values. */
export function formatVitalValue(row: VitalRow): string {
  if (row.key === OPTION_VITAL_KEYS.offlinePolicy) {
    const p = readPolicy(row.value);
    if (p) return policyLabel(p);
  }
  if (row.key === OPTION_VITAL_KEYS.lightsOn || row.key === OPTION_VITAL_KEYS.lightsOff) {
    const h = readHour(row.value);
    if (h !== null) return formatWholeHour(h);
  }
  return formatValue(row.value);
}

/** Units that are already expressed by the formatted value are not repeated. */
export function vitalUnit(row: VitalRow): string {
  if (row.key === OPTION_VITAL_KEYS.lightsOn || row.key === OPTION_VITAL_KEYS.lightsOff) return '';
  return row.unit;
}
