/**
 * Scripted bird: a minimal deterministic stand-in for the behaviour system, so the life engine
 * can be tested alone. It decides eat / drink / sleep / void from the engine's signals using the
 * SAME registry keys the behaviour system will use, eats from a virtual cup with per-bite
 * handling time, follows a simple hourly activity budget and records per-day totals.
 *
 * It contains no physiology: everything it changes in BioState goes through the engine API.
 */
import {
  bmrKJPerDay,
  computeSignals,
  createBioState,
  drinkWater,
  ingestBite,
  setActivity,
  stepBio,
  stepBioSlow,
  voidCloaca,
} from '../../src/core/bio/engine';
import { wakeThreshold } from '../../src/core/bio/sleep';
import { getFood } from '../../src/core/food';
import { P } from '../../src/core/params';
import { Rng, deriveSeed } from '../../src/core/rng';
import type { ActivityLevel, BioSignals, BioState, FoodItem, FoodPortion, SimState } from '../../src/core/types';

type SimOptions = SimState['options'];

const MS_PER_DAY = 86_400_000;
const MS_PER_HOUR = 3_600_000;
const S_PER_HOUR = 3600;
const EPS = 1e-9;

/** A fixed sim epoch (local midnight at tz 0); the helper never reads a real clock. */
const EPOCH_MS = 20_000 * MS_PER_DAY;

/** Hourly activity budget of an awake bird that is not eating or drinking, seconds per hour. */
const BUDGET_S: ReadonlyArray<readonly [ActivityLevel, number]> = [
  ['flight', 30],
  ['locomotion', 390],
  ['maintenance', 1530],
  ['restQuiet', 1650],
];

export const PELLET_PLAN: DailyPlan = { food: [{ foodId: 'pellet', grams: 60 }], waterMl: 150, refillHour: 6.5 };

/** Reference mixed diet: generous pellets plus fixed vegetables, fruit and a little walnut. */
export const MIXED_PLAN: DailyPlan = {
  food: [
    { foodId: 'pellet', grams: 34 },
    { foodId: 'carrot', grams: 6 },
    { foodId: 'broccoli', grams: 6 },
    { foodId: 'apple', grams: 4 },
    { foodId: 'walnut', grams: 1.5 },
  ],
  waterMl: 150,
  refillHour: 6.5,
};

export interface DailyPlan {
  /** Cup contents after each daily refill (the cup is emptied first). */
  food: FoodPortion[];
  waterMl: number;
  /** Local hour of the daily refill. */
  refillHour: number;
}

/** A meal eaten regardless of hunger and satiety (hand-fed ration, test device). */
export interface TimedMeal {
  hour: number;
  foodId: string;
  grams: number;
}

export interface TimedDrink {
  hour: number;
  ml: number;
}

export interface ScriptedBirdOptions {
  seed?: number;
  /** Bio step, s (1..60). */
  dtS?: number;
  /** Slow-step interval, s. */
  slowStepS?: number;
  idealMass?: number;
  options?: Partial<SimOptions>;
  /** Daily cup refill; null leaves the cup empty. */
  plan?: DailyPlan | null;
  /** Meals eaten at fixed hours every day, ignoring hunger and satiety. */
  timedMeals?: TimedMeal[];
  /** Water drunk at fixed hours every day, ignoring thirst. */
  timedDrinks?: TimedDrink[];
  /** false: never eats or drinks from the cup by itself (only timed meals / drinks). */
  selfFeeding?: boolean;
  /** Clock-driven sleep instead of the propensity thresholds. */
  fixedSleep?: { fromHour: number; toHour: number };
  /** Constant awake activity instead of the hourly budget. */
  activity?: ActivityLevel;
  hygiene?: number;
}

export interface DroppingRecord {
  simTimeMs: number;
  hour: number;
  day: number;
  asleep: boolean;
  firstAfterWake: boolean;
  faecesG: number;
  uratesG: number;
  liquidMl: number;
  totalG: number;
  tint: [number, number, number];
}

export interface DayRecord {
  day: number;
  energyAbsorbedKJ: number;
  energySpentKJ: number;
  conversionHeatKJ: number;
  bmrKJ: number;
  foodG: number;
  foodByIdG: Record<string, number>;
  drinkMl: number;
  foodWaterMl: number;
  metabolicWaterMl: number;
  evapMl: number;
  voidedWaterMl: number;
  faecalDryG: number;
  uratesG: number;
  solutesG: number;
  droppings: number;
  droppingLiquidMl: number;
  droppingTotalG: number;
  /** Median mass of droppings voided awake, excluding the first after waking, g. */
  daytimeMedianG: number;
  firstMorningG: number | null;
  sleepH: number;
  /** Sleep while the lights are fully on, h. */
  napH: number;
  /** Local hour of the evening sleep onset / morning wake, null if none that day. */
  sleepOnsetHour: number | null;
  wakeHour: number | null;
  meals: number;
  feedingMin: number;
  drinkBouts: number;
  activityH: Record<ActivityLevel, number>;
  /** Cloaca contents at the end of the day (not yet voided): residue g, urates g, water mL. */
  cloacaEndResidueG: number;
  cloacaEndUratesG: number;
  cloacaEndWaterMl: number;
  massEndG: number;
  fatEndG: number;
  leanEndG: number;
  reserveEndKJ: number;
  healthEnd: number;
  bcsEnd: number;
}

interface EatAction {
  kind: 'eat';
  forced: boolean;
  phase: 'handle' | 'pause';
  remainS: number;
  portion: FoodPortion;
  food: FoodItem;
}

interface DrinkAction {
  kind: 'drink';
  forcedMl: number;
  remainS: number;
}

export interface StepInfo {
  bites: number;
  sips: number;
  voided: boolean;
  sleepChanged: boolean;
}

function defaultOptions(): SimOptions {
  return {
    offlinePolicy: 'maintenance',
    birdLengthDip: 140,
    lightsOnHour: P('sleep.defaultLightsOnH'),
    lightsOffHour: P('sleep.defaultLightsOffH'),
    tzOffsetMin: 0,
    circadianOffsetMs: 0,
  };
}

function emptyActivityHours(): Record<ActivityLevel, number> {
  return { sleep: 0, restQuiet: 0, maintenance: 0, locomotion: 0, flight: 0 };
}

function median(values: number[]): number {
  if (values.length === 0) return 0;
  const sorted = [...values].sort((a, b) => a - b);
  const mid = sorted.length >> 1;
  return sorted.length % 2 === 1 ? (sorted[mid] as number) : ((sorted[mid - 1] as number) + (sorted[mid] as number)) / 2;
}

export class ScriptedBird {
  readonly bio: BioState;
  readonly options: SimOptions;
  readonly dtS: number;
  simTimeMs: number;
  plan: DailyPlan | null;
  timedMeals: TimedMeal[];
  timedDrinks: TimedDrink[];
  selfFeeding: boolean;
  hygiene: number;
  /** The virtual cup. Refilling touches nothing else. */
  readonly cup: { food: FoodPortion[]; waterMl: number; debrisG: number } = { food: [], waterMl: 0, debrisG: 0 };
  readonly days: DayRecord[] = [];
  readonly droppings: DroppingRecord[] = [];

  private readonly rngBio: Rng;
  private readonly rngDriver: Rng;
  private readonly slowStepS: number;
  private readonly fixedSleep: ScriptedBirdOptions['fixedSleep'];
  private readonly fixedActivity: ActivityLevel | undefined;
  private readonly startMs: number;
  private slowAccS = 0;
  private action: EatAction | DrinkAction | null = null;
  private readonly forcedFood: FoodPortion[] = [];
  private forcedDrinkMl = 0;
  private wokeWithoutVoid = false;
  private day: DayRecord;
  private dayStartLedger: BioState['ledger'];
  private dayAwakeDroppings: number[] = [];

  constructor(o: ScriptedBirdOptions = {}) {
    const seed = o.seed ?? 1;
    this.dtS = o.dtS ?? 1;
    this.slowStepS = o.slowStepS ?? 60;
    this.options = { ...defaultOptions(), ...o.options };
    this.rngBio = new Rng(deriveSeed(seed, 'bio'));
    this.rngDriver = new Rng(deriveSeed(seed, 'scripted-bird'));
    this.startMs = EPOCH_MS;
    this.simTimeMs = this.startMs;
    this.bio = createBioState({
      hatchSimMs: this.startMs - P('dev.startAgeDays') * MS_PER_DAY,
      rng: this.rngBio,
      idealMass: o.idealMass,
      nowSimMs: this.startMs,
    });
    this.plan = o.plan === undefined ? PELLET_PLAN : o.plan;
    this.timedMeals = o.timedMeals ?? [];
    this.timedDrinks = o.timedDrinks ?? [];
    this.selfFeeding = o.selfFeeding ?? true;
    this.fixedSleep = o.fixedSleep;
    this.fixedActivity = o.activity;
    this.hygiene = o.hygiene ?? 1;
    this.refill();
    this.day = this.newDay(1);
    this.dayStartLedger = { ...this.bio.ledger };
  }

  /* ------------------------------ public API ------------------------------ */

  /** Empties the cup and fills it from the plan (or the given portions). Changes only the cup. */
  refill(plan: DailyPlan | null = this.plan): void {
    this.cup.food = plan ? plan.food.map((p) => ({ ...p })) : [];
    this.cup.waterMl = plan ? plan.waterMl : 0;
    this.cup.debrisG = 0;
  }

  /** Queues a meal that is eaten at once (with handling time), ignoring hunger and satiety. */
  giveMeal(foodId: string, grams: number): void {
    if (!getFood(foodId)) throw new Error(`unknown food ${foodId}`);
    this.forcedFood.push({ foodId, grams });
  }

  signals(): BioSignals {
    return computeSignals(this.bio, this.simTimeMs, this.options);
  }

  hour(): number {
    return (((this.localMs(this.simTimeMs) % MS_PER_DAY) + MS_PER_DAY) % MS_PER_DAY) / MS_PER_HOUR;
  }

  cupFoodG(): number {
    return this.cup.food.reduce((sum, p) => sum + p.grams, 0);
  }

  run(simSeconds: number): void {
    const steps = Math.round(simSeconds / this.dtS);
    for (let i = 0; i < steps; i++) this.step();
  }

  runDays(days: number): void {
    this.run(days * 86_400);
  }

  /** Advances one bio step. */
  step(): StepInfo {
    const info: StepInfo = { bites: 0, sips: 0, voided: false, sleepChanged: false };
    const dt = this.dtS;
    const t0 = this.simTimeMs;
    const t1 = t0 + dt * 1000;
    this.fireSchedule(t0, t1);

    let sig = computeSignals(this.bio, t0, this.options);
    if (this.updateSleep(sig)) {
      info.sleepChanged = true;
      sig = computeSignals(this.bio, t0, this.options);
    }
    if (sig.voidUrge >= 1) info.voided = this.void(t0);
    if (!this.bio.asleep) this.act(dt, sig, t0, info);
    else this.action = null;

    const busy = this.action !== null;
    setActivity(this.bio, busy ? 'maintenance' : this.budgetActivity(t0), this.bio.asleep);
    const env = { simTimeMs: t1, options: this.options, rng: this.rngBio, hygiene: this.hygiene };
    stepBio(this.bio, dt, env);
    this.slowAccS += dt;
    if (this.slowAccS >= this.slowStepS) {
      stepBioSlow(this.bio, this.slowAccS, env);
      this.slowAccS = 0;
    }

    this.account(dt, sig);
    this.simTimeMs = t1;
    if (this.dayIndex(t1) !== this.dayIndex(t0)) this.closeDay();
    return info;
  }

  /* ------------------------------ scheduling ------------------------------ */

  private localMs(simTimeMs: number): number {
    return simTimeMs + this.options.circadianOffsetMs + this.options.tzOffsetMin * 60_000;
  }

  private dayIndex(simTimeMs: number): number {
    return Math.floor(this.localMs(simTimeMs) / MS_PER_DAY);
  }

  /** true when the local clock passes `hour` during [t0, t1). */
  private crosses(hour: number, t0: number, t1: number): boolean {
    const l0 = this.localMs(t0);
    const at = Math.floor(l0 / MS_PER_DAY) * MS_PER_DAY + hour * MS_PER_HOUR;
    return at >= l0 && at < this.localMs(t1);
  }

  private fireSchedule(t0: number, t1: number): void {
    if (this.plan && this.crosses(this.plan.refillHour, t0, t1)) this.refill();
    for (const meal of this.timedMeals) {
      if (this.crosses(meal.hour, t0, t1)) this.giveMeal(meal.foodId, meal.grams);
    }
    for (const drink of this.timedDrinks) {
      if (this.crosses(drink.hour, t0, t1)) this.forcedDrinkMl += drink.ml;
    }
  }

  /* ------------------------------ decisions ------------------------------ */

  private updateSleep(sig: BioSignals): boolean {
    const bio = this.bio;
    let asleep = bio.asleep;
    if (this.fixedSleep) {
      const { fromHour, toHour } = this.fixedSleep;
      const h = sig.hourOfDay;
      asleep = fromHour <= toHour ? h >= fromHour && h < toHour : h >= fromHour || h < toHour;
    } else if (!asleep && sig.sleepPropensity > P('sleep.onsetPropensity')) {
      asleep = true;
    } else if (asleep && sig.sleepPropensity < wakeThreshold(sig.darkness)) {
      asleep = false;
    }
    if (asleep === bio.asleep) return false;
    setActivity(bio, 'restQuiet', asleep);
    const hour = sig.hourOfDay;
    if (asleep) {
      this.action = null;
      if (hour >= 12 && this.day.sleepOnsetHour === null) this.day.sleepOnsetHour = hour;
    } else {
      this.wokeWithoutVoid = true;
      if (hour < 12) this.day.wakeHour = hour;
    }
    return true;
  }

  private void(t0: number): boolean {
    const asleep = this.bio.asleep;
    const result = voidCloaca(this.bio, t0, this.rngBio);
    if (!result) return false;
    const totalG = result.faecesG + result.uratesG + result.liquidMl;
    const firstAfterWake = !asleep && this.wokeWithoutVoid;
    if (!asleep) this.wokeWithoutVoid = false;
    this.droppings.push({
      simTimeMs: t0,
      hour: this.hour(),
      day: this.day.day,
      asleep,
      firstAfterWake,
      faecesG: result.faecesG,
      uratesG: result.uratesG,
      liquidMl: result.liquidMl,
      totalG,
      tint: result.tint,
    });
    this.day.droppings += 1;
    this.day.droppingLiquidMl += result.liquidMl;
    this.day.droppingTotalG += totalG;
    if (firstAfterWake && this.day.firstMorningG === null) this.day.firstMorningG = totalG;
    else if (!asleep) this.dayAwakeDroppings.push(totalG);
    return true;
  }

  private budgetActivity(t0: number): ActivityLevel {
    if (this.fixedActivity) return this.fixedActivity;
    let s = (((this.localMs(t0) / 1000) % S_PER_HOUR) + S_PER_HOUR) % S_PER_HOUR;
    for (const [level, seconds] of BUDGET_S) {
      if (s < seconds) return level;
      s -= seconds;
    }
    return 'restQuiet';
  }

  /** Spends `dt` seconds on the current action, starting new ones from the signals. */
  private act(dt: number, sig0: BioSignals, t0: number, info: StepInfo): void {
    let left = dt;
    let sig = sig0;
    while (left > EPS) {
      if (!this.action && !this.startAction(sig)) break;
      const action = this.action;
      if (!action) break;
      left = action.kind === 'eat' ? this.eatFor(action, left, info) : this.drinkFor(action, left, info);
      sig = computeSignals(this.bio, t0, this.options);
    }
  }

  private startAction(sig: BioSignals): boolean {
    const forced = this.forcedFood[0];
    if (forced) return this.startMeal(forced, true);
    if (this.forcedDrinkMl > EPS) return this.startDrink(this.forcedDrinkMl);
    if (!this.selfFeeding) return false;
    if (sig.thirst > P('drink.startThirst') && this.cup.waterMl > EPS) return this.startDrink(0);
    if (sig.hunger > P('eat.startHunger') && sig.satiety < P('eat.resumeSatiety')) {
      const portion = this.pickPortion();
      if (portion) return this.startMeal(portion, false);
    }
    return false;
  }

  /** Picks a cup item with probability proportional to its remaining mass. */
  private pickPortion(): FoodPortion | null {
    const available = this.cup.food.filter((p) => p.grams > EPS);
    const total = available.reduce((sum, p) => sum + p.grams, 0);
    if (total <= EPS) return null;
    let x = this.rngDriver.next() * total;
    for (const portion of available) {
      x -= portion.grams;
      if (x <= 0) return portion;
    }
    return available[available.length - 1] ?? null;
  }

  private startMeal(portion: FoodPortion, forced: boolean): boolean {
    const food = getFood(portion.foodId);
    if (!food) throw new Error(`unknown food ${portion.foodId}`);
    this.action = { kind: 'eat', forced, phase: 'handle', remainS: food.handlingS, portion, food };
    this.day.meals += 1;
    return true;
  }

  private startDrink(forcedMl: number): boolean {
    this.action = { kind: 'drink', forcedMl, remainS: P('drink.sipPeriodS') };
    this.day.drinkBouts += 1;
    return true;
  }

  private eatFor(action: EatAction, left: number, info: StepInfo): number {
    const use = Math.min(left, action.remainS);
    action.remainS -= use;
    this.day.feedingMin += use / 60;
    if (action.remainS > EPS) return left - use;

    if (action.phase === 'pause') {
      const next = action.forced ? this.forcedFood[0] : this.pickPortion();
      if (!next) {
        this.action = null;
        return left - use;
      }
      const food = getFood(next.foodId);
      if (!food) throw new Error(`unknown food ${next.foodId}`);
      action.portion = next;
      action.food = food;
      action.phase = 'handle';
      action.remainS = food.handlingS;
      return left - use;
    }

    // Handling finished: the bite is swallowed, husk / crumbs fall as debris.
    const { portion, food } = action;
    const taken = Math.min(food.biteG, portion.grams);
    const waste = taken * food.wasteFrac;
    portion.grams -= taken;
    this.cup.debrisG += waste;
    ingestBite(this.bio, food, taken - waste);
    this.day.foodByIdG[food.id] = (this.day.foodByIdG[food.id] ?? 0) + taken - waste;
    info.bites += 1;

    let more: boolean;
    if (action.forced) {
      if (portion.grams <= EPS) this.forcedFood.shift();
      more = this.forcedFood.length > 0;
    } else {
      const satiety = computeSignals(this.bio, this.simTimeMs, this.options).satiety;
      more = satiety < P('eat.stopSatiety') && this.cupFoodG() > EPS;
    }
    if (more) {
      action.phase = 'pause';
      action.remainS = P('eat.interBitePauseS');
    } else {
      this.action = null;
    }
    return left - use;
  }

  private drinkFor(action: DrinkAction, left: number, info: StepInfo): number {
    const use = Math.min(left, action.remainS);
    action.remainS -= use;
    if (action.remainS > EPS) return left - use;

    const forced = action.forcedMl > EPS;
    const want = forced ? Math.min(P('drink.sipMl'), this.forcedDrinkMl) : P('drink.sipMl');
    const sip = Math.min(want, this.cup.waterMl);
    this.cup.waterMl -= sip;
    drinkWater(this.bio, sip);
    info.sips += 1;

    let more: boolean;
    if (forced) {
      this.forcedDrinkMl -= sip;
      more = this.forcedDrinkMl > EPS && this.cup.waterMl > EPS;
      if (!more) this.forcedDrinkMl = 0;
    } else {
      const thirst = computeSignals(this.bio, this.simTimeMs, this.options).thirst;
      more = thirst > P('drink.stopThirst') && this.cup.waterMl > EPS;
    }
    if (more) action.remainS = P('drink.sipPeriodS');
    else this.action = null;
    return left - use;
  }

  /* ------------------------------ accounting ------------------------------ */

  private newDay(day: number): DayRecord {
    return {
      day,
      energyAbsorbedKJ: 0,
      energySpentKJ: 0,
      conversionHeatKJ: 0,
      bmrKJ: 0,
      foodG: 0,
      foodByIdG: {},
      drinkMl: 0,
      foodWaterMl: 0,
      metabolicWaterMl: 0,
      evapMl: 0,
      voidedWaterMl: 0,
      faecalDryG: 0,
      uratesG: 0,
      solutesG: 0,
      droppings: 0,
      droppingLiquidMl: 0,
      droppingTotalG: 0,
      daytimeMedianG: 0,
      firstMorningG: null,
      sleepH: 0,
      napH: 0,
      sleepOnsetHour: null,
      wakeHour: null,
      meals: 0,
      feedingMin: 0,
      drinkBouts: 0,
      activityH: emptyActivityHours(),
      cloacaEndResidueG: 0,
      cloacaEndUratesG: 0,
      cloacaEndWaterMl: 0,
      massEndG: 0,
      fatEndG: 0,
      leanEndG: 0,
      reserveEndKJ: 0,
      healthEnd: 0,
      bcsEnd: 0,
    };
  }

  private account(dt: number, sigStart: BioSignals): void {
    const hours = dt / S_PER_HOUR;
    this.day.activityH[this.bio.activity] += hours;
    this.day.bmrKJ += (bmrKJPerDay(this.bio) * dt) / 86_400;
    if (this.bio.asleep) {
      this.day.sleepH += hours;
      if (sigStart.darkness === 0) this.day.napH += hours;
    }
  }

  private closeDay(): void {
    const l = this.bio.ledger;
    const s = this.dayStartLedger;
    const d = this.day;
    d.energyAbsorbedKJ = l.energyAbsorbedKJ - s.energyAbsorbedKJ;
    d.energySpentKJ = l.energySpentKJ - s.energySpentKJ;
    d.conversionHeatKJ = l.conversionHeatKJ - s.conversionHeatKJ;
    d.foodG = l.foodInG - s.foodInG;
    d.drinkMl = l.drinkInMl - s.drinkInMl;
    d.foodWaterMl = l.foodWaterInMl - s.foodWaterInMl;
    d.metabolicWaterMl = l.metabolicWaterMl - s.metabolicWaterMl;
    d.evapMl = l.evapOutMl - s.evapOutMl;
    d.voidedWaterMl = l.voidedWaterMl - s.voidedWaterMl;
    d.faecalDryG = l.faecalDryOutG - s.faecalDryOutG;
    d.uratesG = l.uratesOutG - s.uratesOutG;
    d.solutesG = l.solutesOutG - s.solutesOutG;
    d.daytimeMedianG = median(this.dayAwakeDroppings);
    const cloaca = this.bio.cloaca;
    d.cloacaEndResidueG = cloaca.r;
    d.cloacaEndUratesG = cloaca.urates;
    d.cloacaEndWaterMl = cloaca.wFaecal + cloaca.urine;
    const sig = this.signals();
    d.massEndG = sig.mass;
    d.bcsEnd = sig.bcs;
    d.fatEndG = this.bio.fat;
    d.leanEndG = this.bio.lean;
    d.reserveEndKJ = this.bio.reserve;
    d.healthEnd = this.bio.health;
    this.days.push(d);
    this.day = this.newDay(d.day + 1);
    this.dayStartLedger = { ...l };
    this.dayAwakeDroppings = [];
  }
}

/* -------------------------------- reporting -------------------------------- */

/** Mean of a numeric day field over 1-based days [from, to]. */
export function meanOfDays(days: DayRecord[], from: number, to: number, pick: (d: DayRecord) => number): number {
  const sel = days.filter((d) => d.day >= from && d.day <= to);
  if (sel.length === 0) throw new Error('meanOfDays: no days in range');
  return sel.reduce((sum, d) => sum + pick(d), 0) / sel.length;
}

function cell(value: number | null, digits: number, width: number): string {
  return (value === null ? '-' : value.toFixed(digits)).padStart(width);
}

/** Plain-text per-day budget table (units in the header) so the numbers are visible in test logs. */
export function formatBudgetTable(days: DayRecord[], title = 'Günlük bütçe'): string {
  const head =
    ' gün | Eemil  Eharc  ısı   DEE/BMR | yem g  içme  yemsu  metsu  buhar  dışkısu | kuruD  ürat  adet medyan sabah |' +
    ' uyku  şekerl. yatış  kalkış | öğün  yeme dk | kütle g   yağ g  rezerv  BCS  sağlık';
  const units =
    '     | kJ     kJ     kJ            |        mL    mL     mL     mL     mL      | g      g          g      g     |' +
    ' sa    sa      saat   saat   |               |';
  const rows = days.map((d) =>
    [
      cell(d.day, 0, 4),
      ' |',
      cell(d.energyAbsorbedKJ, 1, 6),
      cell(d.energySpentKJ, 1, 7),
      cell(d.conversionHeatKJ, 1, 6),
      cell(d.bmrKJ > 0 ? d.energySpentKJ / d.bmrKJ : null, 2, 8),
      '   |',
      cell(d.foodG, 1, 6),
      cell(d.drinkMl, 1, 6),
      cell(d.foodWaterMl, 1, 7),
      cell(d.metabolicWaterMl, 1, 7),
      cell(d.evapMl, 1, 7),
      cell(d.voidedWaterMl, 1, 8),
      ' |',
      cell(d.faecalDryG, 2, 6),
      cell(d.uratesG, 2, 6),
      cell(d.droppings, 0, 5),
      cell(d.daytimeMedianG, 2, 7),
      cell(d.firstMorningG, 2, 6),
      ' |',
      cell(d.sleepH, 2, 6),
      cell(d.napH, 2, 6),
      cell(d.sleepOnsetHour, 2, 8),
      cell(d.wakeHour, 2, 7),
      '  |',
      cell(d.meals, 0, 5),
      cell(d.feedingMin, 1, 8),
      '  |',
      cell(d.massEndG, 1, 8),
      cell(d.fatEndG, 2, 8),
      cell(d.reserveEndKJ, 1, 7),
      cell(d.bcsEnd, 2, 6),
      cell(d.healthEnd, 3, 7),
    ].join(''),
  );
  return [title, head, units, ...rows].join('\n');
}
