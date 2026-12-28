/**
 * Structural validation of a loaded `SimState`: required fields present with the right JSON type,
 * every number finite (JSON text such as `1e999` parses to Infinity), and body masses in a
 * physically possible range. Returns Turkish problem lines; an empty list means valid.
 * The opaque module sub-states (`behaviour`, `world`, `memory`) are only checked for presence
 * and finiteness; their owners validate their own shape.
 */

const GUT_KEYS = ['w', 'd', 'r', 'e', 'p', 'm', 'ca'] as const;
const CLOACA_KEYS = ['r', 'wFaecal', 'urates', 'urine', 'solutes'] as const;
const BIO_NUMBERS = [
  'hatchSimMs', 'lean', 'fat', 'reserve', 'water', 'nPool', 'mineralPool', 'idealMass', 'sleepPressure',
  'fatigue', 'flightStore', 'health', 'stress', 'curiosity', 'socialNeed', 'trustSlow', 'trustSession', 'irisTone',
  'sleepSecToday', 'voidJitter', 'lastVoidSimMs',
] as const;
const HEALTH_PARTS = ['nutrition', 'hydration', 'hygiene', 'sleep', 'stress', 'dietQuality', 'reproduction'] as const;
const LEDGER_KEYS = [
  'foodInG', 'drinkInMl', 'foodWaterInMl', 'metabolicWaterMl', 'evapOutMl', 'voidedWaterMl', 'faecalDryOutG',
  'uratesOutG', 'solutesOutG', 'absorbedDryG', 'energyAbsorbedKJ', 'energySpentKJ', 'conversionHeatKJ',
  'respiratoryMassOutG', 'droppings', 'eggDryOutG', 'eggWaterOutMl', 'eggEnergyOutKJ', 'skeletonCaDrawnG',
  'skeletonCaRestoredG',
] as const;
const REPRO_NUMBERS = [
  'pubertyDays', 't3', 'gnrh', 'vip', 'pom', 'lh', 'fsh', 'prl', 'e2', 'p4', 'smallFollicles', 'selectDrive', 'surgeH',
  'caBufferG', 'medullaryCaG', 'sperm', 'eggsLaid', 'broodContact',
] as const;
const OVIDUCT_STAGES = ['infundibulum', 'magnum', 'isthmus', 'shell', 'ready'];
const ACTIVITIES = ['sleep', 'restQuiet', 'maintenance', 'locomotion', 'flight'];
/** Small negative values from floating-point round-off are tolerated in non-negative pools. */
const NEG_TOL = -1e-6;
/** Upper bound for any single body mass pool, g (an adult grey weighs 340-650 g). */
const MAX_BODY_POOL_G = 5000;

type Obj = Record<string, unknown>;

function isObj(v: unknown): v is Obj {
  return typeof v === 'object' && v !== null && !Array.isArray(v);
}

class Checker {
  readonly problems: string[] = [];

  obj(parent: Obj, key: string, path: string): Obj | null {
    const v = parent[key];
    if (!isObj(v)) {
      this.problems.push(`"${path}" alanı eksik ya da nesne değil.`);
      return null;
    }
    return v;
  }

  num(parent: Obj, key: string, path: string, min = -Infinity, max = Infinity): void {
    const v = parent[key];
    if (typeof v !== 'number' || !Number.isFinite(v)) {
      this.problems.push(`"${path}" alanı eksik ya da sonlu bir sayı değil.`);
    } else if (v < min || v > max) {
      this.problems.push(`"${path}" değeri (${v}) olası aralığın dışında.`);
    }
  }

  bool(parent: Obj, key: string, path: string): void {
    if (typeof parent[key] !== 'boolean') this.problems.push(`"${path}" alanı eksik ya da doğru/yanlış değeri değil.`);
  }

  str(parent: Obj, key: string, path: string): void {
    if (typeof parent[key] !== 'string') this.problems.push(`"${path}" alanı eksik ya da metin değil.`);
  }

  tint(parent: Obj, path: string): void {
    const t = parent.tint;
    if (!Array.isArray(t) || t.length !== 3 || t.some((x) => typeof x !== 'number')) {
      this.problems.push(`"${path}.tint" üç sayılık bir renk değil.`);
    }
  }

  /** Walks any JSON value and reports the first non-finite number found. */
  allFinite(v: unknown, path: string): void {
    if (typeof v === 'number') {
      if (!Number.isFinite(v)) this.problems.push(`"${path}" sonlu olmayan bir sayı içeriyor.`);
      return;
    }
    if (Array.isArray(v)) {
      v.forEach((x, i) => this.allFinite(x, `${path}[${i}]`));
      return;
    }
    if (isObj(v)) for (const k of Object.keys(v)) this.allFinite(v[k], `${path}.${k}`);
  }
}

export function validateSimState(state: unknown): string[] {
  const c = new Checker();
  if (!isObj(state)) return ['Kayıttaki durum ("state") bir nesne değil.'];

  const id = c.obj(state, 'identity', 'identity');
  if (id) {
    c.str(id, 'name', 'identity.name');
    c.bool(id, 'named', 'identity.named');
    c.num(id, 'seed', 'identity.seed');
    c.num(id, 'createdRealMs', 'identity.createdRealMs');
    if (id.species !== 'Psittacus erithacus') c.problems.push('"identity.species" beklenen tür değil.');
    if (id.sex !== 'female' && id.sex !== 'male') c.problems.push('"identity.sex" dişi ya da erkek olmalı.');
  }
  c.num(state, 'simTimeMs', 'simTimeMs');
  c.num(state, 'speed', 'speed', 0);
  c.bool(state, 'paused', 'paused');
  c.num(state, 'tick', 'tick', 0);
  for (const k of ['behaviour', 'world', 'memory']) {
    if (!(k in state)) c.problems.push(`"${k}" alanı eksik.`);
  }

  const rng = c.obj(state, 'rng', 'rng');
  if (rng) {
    for (const [k, v] of Object.entries(rng)) {
      if (!Array.isArray(v) || v.some((x) => typeof x !== 'number')) c.problems.push(`"rng.${k}" sayı dizisi değil.`);
    }
  }

  const opt = c.obj(state, 'options', 'options');
  if (opt) {
    if (opt.offlinePolicy !== 'maintenance' && opt.offlinePolicy !== 'nearReal') {
      c.problems.push('"options.offlinePolicy" geçersiz.');
    }
    c.num(opt, 'birdLengthDip', 'options.birdLengthDip', 0);
    c.num(opt, 'lightsOnHour', 'options.lightsOnHour', 0, 24);
    c.num(opt, 'lightsOffHour', 'options.lightsOffHour', 0, 24);
    c.num(opt, 'tzOffsetMin', 'options.tzOffsetMin', -24 * 60, 24 * 60);
    c.num(opt, 'circadianOffsetMs', 'options.circadianOffsetMs');
  }

  const bio = c.obj(state, 'bio', 'bio');
  if (bio) validateBio(c, bio);

  c.allFinite(state, 'state');
  return c.problems;
}

function validateBio(c: Checker, bio: Obj): void {
  for (const k of BIO_NUMBERS) c.num(bio, k, `bio.${k}`);
  c.num(bio, 'lean', 'bio.lean', Number.MIN_VALUE, MAX_BODY_POOL_G);
  c.num(bio, 'fat', 'bio.fat', NEG_TOL, MAX_BODY_POOL_G);
  c.num(bio, 'water', 'bio.water', NEG_TOL, MAX_BODY_POOL_G);
  c.bool(bio, 'asleep', 'bio.asleep');
  if (typeof bio.activity !== 'string' || !ACTIVITIES.includes(bio.activity)) {
    c.problems.push('"bio.activity" geçersiz.');
  }
  for (const g of ['crop', 'gastric', 'intestine']) {
    const gut = c.obj(bio, g, `bio.${g}`);
    if (!gut) continue;
    for (const k of GUT_KEYS) c.num(gut, k, `bio.${g}.${k}`, NEG_TOL, MAX_BODY_POOL_G * 20);
    c.tint(gut, `bio.${g}`);
  }
  const cl = c.obj(bio, 'cloaca', 'bio.cloaca');
  if (cl) {
    for (const k of CLOACA_KEYS) c.num(cl, k, `bio.cloaca.${k}`, NEG_TOL, MAX_BODY_POOL_G);
    c.tint(cl, 'bio.cloaca');
  }
  const hp = c.obj(bio, 'healthParts', 'bio.healthParts');
  if (hp) for (const k of HEALTH_PARTS) c.num(hp, k, `bio.healthParts.${k}`);
  const led = c.obj(bio, 'ledger', 'bio.ledger');
  if (led) for (const k of LEDGER_KEYS) c.num(led, k, `bio.ledger.${k}`);
  const pl = c.obj(bio, 'plumage', 'bio.plumage');
  if (pl) {
    for (const t of ['tail', 'wings', 'contour']) {
      const tract = c.obj(pl, t, `bio.plumage.${t}`);
      if (tract) {
        c.num(tract, 'adultFrac', `bio.plumage.${t}.adultFrac`);
        c.num(tract, 'growingFrac', `bio.plumage.${t}.growingFrac`);
      }
    }
    c.num(pl, 'care', 'bio.plumage.care');
    c.bool(pl, 'moulting', 'bio.plumage.moulting');
    // Absent in a bird saved before schema 28: every feather in its place.
    const mis = pl.dishevel;
    const share = (x: unknown): boolean => typeof x === 'number' && Number.isFinite(x) && x >= 0 && x <= 1;
    if (mis !== undefined && !(Array.isArray(mis) && mis.length === 8 && mis.every(share))) {
      c.problems.push('"bio.plumage.dishevel" 0..1 arasında sekiz sayıdan oluşan bir dizi değil.');
    }
    if (pl.tailDishevel !== undefined) c.num(pl, 'tailDishevel', 'bio.plumage.tailDishevel', 0, 1);
  }
  const rp = c.obj(bio, 'repro', 'bio.repro');
  if (rp) {
    for (const k of REPRO_NUMBERS) c.num(rp, k, `bio.repro.${k}`);
    for (const k of ['caBufferG', 'medullaryCaG']) c.num(rp, k, `bio.repro.${k}`, NEG_TOL, MAX_BODY_POOL_G);
    const fol = rp.follicles;
    if (!Array.isArray(fol) || fol.some((f) => !isObj(f) || typeof f.yolkG !== 'number' || typeof f.stallDays !== 'number' || typeof f.atretic !== 'boolean')) {
      c.problems.push('"bio.repro.follicles" foliküllerden oluşan bir dizi değil.');
    }
    const ov = rp.oviduct;
    if (ov !== null) {
      if (!isObj(ov) || typeof ov.stage !== 'string' || !OVIDUCT_STAGES.includes(ov.stage)) {
        c.problems.push('"bio.repro.oviduct" boş ya da geçerli bir yumurta değil.');
      } else {
        for (const k of ['hours', 'yolkG', 'albumenG', 'shellCaG', 'layProgress', 'heldH']) c.num(ov, k, `bio.repro.oviduct.${k}`);
        c.bool(ov, 'fertile', 'bio.repro.oviduct.fertile');
      }
    }
  }
  const hist = bio.intakeHistory;
  if (!Array.isArray(hist) || hist.some((d) => !isObj(d) || Object.values(d).some((x) => typeof x !== 'number'))) {
    c.problems.push('"bio.intakeHistory" günlük sayı tablolarından oluşan bir dizi değil.');
  }
}
