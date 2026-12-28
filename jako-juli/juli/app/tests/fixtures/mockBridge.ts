/**
 * Deterministic in-memory stand-in for `window.papagan` used by the panel dev harness, the panel
 * screenshots and unit tests. It is NOT a simulation: the bird and its motion come from the
 * hand-authored fixture timeline, the vitals are fixed illustrative numbers, and commands change
 * only this mock's own containers/options so the panel UI can be exercised.
 *
 * Determinism: no wall clock and no randomness. Sim time advances only through `step()` (called by
 * the optional 2 Hz timer in auto mode, or by the test/harness directly).
 */
import type { Command, CommandResult, Dropping, OfflineReport, Perception, Prop, SimEvent, Snapshot, VitalRow } from '../../src/core/types';
import { FOODS } from '../../src/core/food';
import { allParams } from '../../src/core/params';
import type { BackupInfo, PapaganBridge, StaticInfo, UiSettings } from '../../src/shared/ipc';
import { mockTimeline } from './mockSnapshots';

/** Real ms of one mock step. */
export const MOCK_STEP_MS = 500;
/** Fixed start of the mock sim clock: 2026-12-09 09:00 UTC. */
export const MOCK_START_MS = Date.UTC(2026, 11, 9, 9, 0, 0);

export interface MockPanelState {
  name: string;
  named: boolean;
  /** Sim seconds since MOCK_START_MS. */
  simS: number;
  speed: number;
  paused: boolean;
  food: Array<{ foodId: string; grams: number }>;
  waterMl: number;
  contaminated: boolean;
  droppings: Dropping[];
  birdLengthDip: number;
  offlinePolicy: 'maintenance' | 'nearReal';
  lightsOnHour: number;
  lightsOffHour: number;
  backups: BackupInfo[];
  exports: number;
  restored: string[];
  deleted: boolean;
}

export interface PanelMockBridge extends PapaganBridge {
  readonly state: MockPanelState;
  readonly log: Array<{ call: string; arg: unknown }>;
  /** Advance the mock by one step (MOCK_STEP_MS real time times the speed, unless paused) and publish. */
  step(): void;
  snapshot(): Snapshot;
  stop(): void;
}

export interface PanelMockOptions {
  /** Start with the bird unnamed so the first-run naming step shows. Default false. */
  unnamed?: boolean;
  /** Publish a snapshot every MOCK_STEP_MS with a timer. Default false. */
  auto?: boolean;
}

const FOOD_CAPACITY_G = 60;
const WATER_CAPACITY_ML = 250;
const ACCEPTED_SPEEDS = new Set([1, 2, 5, 10, 30, 60]);

function vital(key: string, group: VitalRow['group'], labelTr: string, value: number | string, unit: string, meaningTr: string): VitalRow {
  return { key, group, labelTr, value, unit, meaningTr };
}

/** Illustrative values only (fixture data, not simulation output). Some drift with time so live updates can be seen. */
/**
 * Example readings of the senses for the dev harness's "İzle" tab: a bright patch drifting across
 * the camera's view, a tone sliding through the bands, the pointer passing round the head. Made
 * up (the harness has no brain); only for seeing how the tab draws.
 */
function mockPerception(t: number): Perception {
  const cols = 12;
  const rows = 9;
  const bands = 24;
  const dirs = 24;
  const px = 6 + 4 * Math.sin(t / 3);
  const py = 4 + 2 * Math.cos(t / 4);
  const light = Array.from({ length: cols * rows }, (_v, i) => {
    const d = Math.hypot((i % cols) - px, Math.floor(i / cols) - py);
    return Math.max(0.05, Math.min(1, 0.35 + 0.6 * Math.exp(-d * d / 4)));
  });
  const edge = (i: number): number => Math.max(0, 40 * Math.exp(-((Math.hypot((i % cols) - px, Math.floor(i / cols) - py) - 2) ** 2)));
  const tone = 12 + 8 * Math.sin(t / 5);
  const bandsDb = Array.from({ length: bands }, (_v, b) => -95 + 70 * Math.exp(-((b - tone) ** 2) / 3));
  const an = bandsDb.map((db) => Math.max(0, (db + 80) * 1.5));
  const near = (t * 2) % dirs;
  return {
    bandHz: Array.from({ length: bands }, (_v, b) => 150 * Math.pow(80, (b + 0.5) / bands)),
    bandsDb,
    an,
    l: an.map((v, b) => v * (0.4 + 0.3 * Math.sin(b + t))),
    eyeCols: cols,
    eyeRows: rows,
    light,
    brighter: light.map((_v, i) => edge(i) * (Math.sin(t) > 0 ? 1 : 0.2)),
    darker: light.map((_v, i) => edge(i) * (Math.sin(t) > 0 ? 0.2 : 1)),
    tectum: light.map((_v, i) => edge(i) * 0.8),
    nearLight: Array.from({ length: dirs }, (_v, s) => (Math.abs(s - near) < 1.5 ? 0.6 : 0)),
    nearBrighter: Array.from({ length: dirs }, (_v, s) => (Math.abs(s - near) < 1.5 ? 30 : 0)),
    nearDarker: Array.from({ length: dirs }, () => 0),
    nearTectum: Array.from({ length: dirs }, (_v, s) => (Math.abs(s - near) < 2.5 ? 25 : 0)),
    ...mockFiner(t),
  };
}

/** The finer eye of the mock: a face-like blob drifting across the fovea. */
function mockFiner(t: number): Pick<Perception, 'foveaCols' | 'foveaRows' | 'foveaLight' | 'foveaBrighter' | 'foveaDarker' | 'colourCols' | 'colourRows' | 'colourRgb' | 'colourCells' | 'edgeCols' | 'edgeRows' | 'edges' | 'motion' | 'memory' | 'shapeChange' | 'shapeArousalGain'> {
  const fc = 24;
  const fr = 18;
  const cx = 12 + 3 * Math.sin(t / 3);
  const cy = 9 + 2 * Math.cos(t / 4);
  const inFace = (x: number, y: number): boolean => Math.hypot((x - cx) / 0.75, y - cy) < 6;
  const foveaLight = Array.from({ length: fc * fr }, (_v, i) => {
    const x = i % fc;
    const y = Math.floor(i / fc);
    if (!inFace(x, y)) return 0.12;
    if (Math.hypot(x - cx + 2, y - cy + 1.5) < 1 || Math.hypot(x - cx - 2, y - cy + 1.5) < 1) return 0.02;
    return 0.45;
  });
  const colourRgb: number[] = [];
  for (let i = 0; i < 12 * 9; i++) {
    const on = inFace((i % 12) * 2 + 1, Math.floor(i / 12) * 2 + 1);
    colourRgb.push(on ? 0.6 : 0.1, on ? 0.4 : 0.11, on ? 0.3 : 0.14);
  }
  const edges = Array.from({ length: 8 * 6 * 8 }, (_v, j) => {
    const pos = Math.floor(j / 8);
    const x = (pos % 8) * 3 + 1.5;
    const y = Math.floor(pos / 8) * 3 + 1.5;
    const d = Math.hypot((x - cx) / 0.75, y - cy);
    const a = Math.atan2(y - cy, x - cx);
    const k = j % 4;
    return Math.abs(d - 6) < 1.5 ? Math.max(0, 60 * Math.cos(2 * (a - (k * Math.PI) / 4))) : 0;
  });
  const motion = Array.from({ length: 12 * 9 * 4 }, (_v, j) => (j % 4 === (Math.cos(t / 3) > 0 ? 0 : 1) && Math.abs((Math.floor(j / 4) % 12) - 6) < 3 ? 40 : 0));
  const memory = Array.from({ length: 300 }, (_v, i) => ((i * 7 + Math.floor(t)) % 23 === 0 ? 30 : 0));
  return {
    foveaCols: fc,
    foveaRows: fr,
    foveaLight,
    foveaBrighter: foveaLight.map((v) => (v > 0.3 ? 20 : 0)),
    foveaDarker: foveaLight.map((v) => (v < 0.05 ? 25 : 0)),
    colourCols: 12,
    colourRows: 9,
    colourRgb,
    colourCells: Array.from({ length: 12 * 9 * 4 }, (_v, j) => (j % 4 === 0 && (colourRgb[3 * Math.floor(j / 4)] ?? 0) > 0.3 ? 30 : 0)),
    edgeCols: 8,
    edgeRows: 6,
    edges,
    motion,
    memory,
    shapeChange: 0.031,
    shapeArousalGain: 0.94,
  };
}

function mockVitals(st: MockPanelState, hygiene: number): VitalRow[] {
  const t = st.simS;
  const wave = (period: number, amp: number) => amp * Math.sin((2 * Math.PI * t) / period);
  return [
    vital('identity.species', 'kimlik', 'Tür', 'Jako (Psittacus erithacus)', '', 'Kuşun türü.'),
    vital('identity.ageDays', 'kimlik', 'Yaş', 365 + t / 86400, 'gün', 'Yumurtadan çıkıştan bu yana geçen simülasyon süresi.'),
    vital('body.mass', 'beden', 'Vücut kütlesi', 452.3 + wave(3600, 1.2), 'g', 'Yağsız kütle, yağ, vücut suyu ve sindirim kanalı içeriğinin toplamı.'),
    vital('body.lean', 'beden', 'Yağsız kütle', 401.6, 'g', 'Yapısal doku (kas, kemik, organlar) referans su düzeyinde.'),
    vital('body.fat', 'beden', 'Depo yağı', 28.4 + wave(7200, 0.3), 'g', 'Uzun süreli enerji deposu.'),
    vital('body.water', 'beden', 'Vücut suyu', 268.2 + wave(1800, 0.8), 'mL', 'Sindirim kanalı dışındaki vücut suyu.'),
    vital('body.reserve', 'beden', 'Kısa süreli enerji rezervi', 41.7 + wave(900, 2), 'kJ', 'Glikojen ve dolaşımdaki yakıtlar; açlıkta önce bu harcanır.'),
    vital('body.bcs', 'beden', 'Kondisyon puanı', 3, '1–5', 'Göğüs kası dolgunluğu; 3 ideal.'),
    vital('gut.crop', 'sindirim', 'Kursak', 3.1 + wave(600, 0.4), 'g', 'Kursakta bekleyen besin ve su.'),
    vital('gut.gastric', 'sindirim', 'Mide (ön mide ve taşlık)', 1.4, 'g', 'Midede işlenen içerik.'),
    vital('gut.intestine', 'sindirim', 'Bağırsak', 2.2, 'g', 'Emilim süren içerik.'),
    vital('gut.cloaca', 'sindirim', 'Kloaka dolumu', 0.42 + wave(300, 0.05), 'eşiğe oran', '1’e ulaşınca dışkılama isteği doğar.'),
    vital('need.hunger', 'ihtiyac', 'Açlık', 0.31 + wave(1200, 0.02), '0–1', 'Enerji rezervinden ve kursak doluluğundan türetilir.'),
    vital('need.thirst', 'ihtiyac', 'Susuzluk', 0.24, '0–1', 'Vücut suyu açığından türetilir.'),
    vital('need.satiety', 'ihtiyac', 'Tokluk', 0.52, '0–1', 'Kursak dolumuna bağlı doygunluk.'),
    vital('need.sleepPressure', 'ihtiyac', 'Uyku baskısı', 0.36 + t / 200000, '0–1', 'Uyanık kalındıkça artar, uykuda azalır.'),
    vital('state.health', 'durum', 'Sağlık endeksi', 0.94, '0–1', 'Beslenme, su, temizlik, uyku ve stres alt endekslerinin birleşimi.'),
    vital('state.hygiene', 'durum', 'Ortam temizliği', hygiene, '0–1', 'Dışkı kütlesine göre; temizlik yalnızca sanal dışkıları kaldırır.'),
    vital('state.stress', 'durum', 'Stres', 0.12, '0–1', 'Hızlı değişen uyarılma düzeyi.'),
    vital('state.activity', 'durum', 'Etkinlik düzeyi', 'bakım davranışı', '', 'Enerji harcamasında kullanılan etkinlik sınıfı.'),
    vital(
      'options.offlinePolicy',
      'durum',
      'Kapalıyken politika',
      st.offlinePolicy,
      '',
      'Uygulama kapalıyken ne simüle edileceği (maintenance = bakım modu, nearReal = gerçeğe yakın).',
    ),
    vital('options.lightsOnHour', 'durum', 'Işık açılışı', st.lightsOnHour, 'saat', 'Gündüzün başladığı yerel saat.'),
    vital('options.lightsOffHour', 'durum', 'Işık kapanışı', st.lightsOffHour, 'saat', 'Gecenin başladığı yerel saat.'),
    vital('bond.trustSlow', 'bag', 'Uzun vadeli güven', 0.08, '0–1', 'Haftalar içinde yavaş birikir.'),
    vital('bond.trustSession', 'bag', 'Oturum güveni', 0.15, '0–1', 'Bu oturumdaki yakınlık.'),
    vital('ledger.foodInG', 'defter', 'Yenen besin', 24.6 + t / 3600, 'g', 'Yumurtadan çıkıştan beri yutulan besin (yaş ağırlık).'),
    vital('ledger.drinkInMl', 'defter', 'İçilen su', 31.2, 'mL', 'Kaptan içilen toplam su.'),
    vital('ledger.energyAbsorbedKJ', 'defter', 'Emilen enerji', 371.5, 'kJ', 'Bağırsaktan emilen metabolize edilebilir enerji.'),
    vital('ledger.energySpentKJ', 'defter', 'Harcanan enerji', 365.8 + t / 240, 'kJ', 'Bazal metabolizma ve etkinlik için harcanan enerji.'),
    vital('ledger.droppings', 'defter', 'Dışkı sayısı', 17, 'adet', 'Toplam dışkılama sayısı.'),
  ];
}

const MOCK_BACKUPS: BackupInfo[] = [
  { file: 'papagan-yedek-2026-12-09T08-00.json', savedAtRealMs: Date.UTC(2026, 11, 9, 8, 0), sizeBytes: 48_213 },
  { file: 'papagan-yedek-2026-12-08T20-00.json', savedAtRealMs: Date.UTC(2026, 11, 8, 20, 0), sizeBytes: 47_904 },
  { file: 'papagan-yedek-2026-12-08T08-00.json', savedAtRealMs: Date.UTC(2026, 11, 8, 8, 0), sizeBytes: 46_388 },
];

const MOCK_OFFLINE: OfflineReport = {
  policy: 'maintenance',
  elapsedRealS: 9.5 * 3600,
  advancedSimS: 9.5 * 3600,
  linesTr: [
    'Bakım modu: yaş takvimle 9 saat 30 dakika ilerledi.',
    'Kütle, sağlık ve kap seviyeleri korundu.',
    'Gece uykusu simüle edildi; uyanış sabah 07:12.',
  ],
};

function initialState(unnamed: boolean): MockPanelState {
  const base = mockTimeline(0);
  return {
    name: unnamed ? '' : 'Çakıl',
    named: !unnamed,
    simS: 0,
    speed: 1,
    paused: false,
    food: [
      { foodId: 'pellet', grams: 18 },
      { foodId: 'sunflower', grams: 4.5 },
      { foodId: 'carrot', grams: 7.5 },
    ],
    waterMl: 112.5,
    contaminated: false,
    droppings: base.droppings.map((d) => ({ ...d })),
    birdLengthDip: 140,
    offlinePolicy: 'maintenance',
    lightsOnHour: 7,
    lightsOffHour: 20,
    backups: MOCK_BACKUPS.map((b) => ({ ...b })),
    exports: 0,
    restored: [],
    deleted: false,
  };
}

function refuse(messageTr: string): CommandResult {
  return { ok: false, messageTr };
}

export function createPanelMockBridge(opts: PanelMockOptions = {}): PanelMockBridge {
  const st = initialState(opts.unnamed ?? false);
  const snapshotSubs = new Set<(s: Snapshot) => void>();
  const eventSubs = new Set<(e: SimEvent[]) => void>();
  const log: PanelMockBridge['log'] = [];
  const settings: UiSettings = { muted: false, droppingDetail: 'high', microphone: false, camera: false, cameraName: '' };
  const settingsSubs = new Set<(s: UiSettings) => void>();
  let timer: ReturnType<typeof setInterval> | null = null;

  const snapshot = (): Snapshot => {
    const base = mockTimeline(st.simS % 66);
    const hygiene = 1 - Math.min(1, st.droppings.reduce((a, d) => a + d.faecesG + d.uratesG + d.liquidMl, 0) / 30);
    const props: Prop[] = base.props.map((p) => {
      if (p.kind === 'foodCup') return { ...p, food: st.food.map((f) => ({ ...f })), foodCapacityG: FOOD_CAPACITY_G };
      if (p.kind === 'waterCup') return { ...p, waterMl: st.waterMl, waterCapacityMl: WATER_CAPACITY_ML, contaminated: st.contaminated };
      return p;
    });
    return {
      ...base,
      tick: Math.round(st.simS * 20),
      simTimeMs: MOCK_START_MS + Math.round(st.simS * 1000),
      speed: st.speed,
      paused: st.paused,
      name: st.name,
      named: st.named,
      props,
      droppings: st.droppings.map((d) => ({ ...d })),
      bird: { ...base.bird, lengthDip: st.birdLengthDip },
      signals: { ...base.signals, ageDays: 365 + st.simS / 86400, hourOfDay: (9 + st.simS / 3600) % 24 },
      hygiene,
      vitals: mockVitals(st, hygiene),
      perception: mockPerception(st.simS),
      // The example senses are open, so the "İzle" tab draws its example readings.
      senses: { camera: true, microphone: true },
    };
  };

  const publish = (): void => {
    const s = snapshot();
    for (const cb of snapshotSubs) cb(s);
  };

  const apply = (cmd: Command): CommandResult => {
    switch (cmd.type) {
      case 'setName': {
        const name = cmd.name.trim();
        const len = Array.from(name).length;
        if (len < 1 || len > 24) return refuse('İsim 1 ile 24 karakter arasında olmalı.');
        st.name = name;
        st.named = true;
        return { ok: true };
      }
      case 'addFood': {
        const food = FOODS.find((f) => f.id === cmd.foodId);
        if (!food) return refuse('Bu besin tanınmıyor.');
        if (!food.offerable) return refuse(food.toxicReasonTr ?? 'Bu besin verilemez.');
        if (!(cmd.grams > 0)) return refuse('Miktar sıfırdan büyük olmalı.');
        const total = st.food.reduce((a, f) => a + f.grams, 0);
        if (total + cmd.grams > FOOD_CAPACITY_G + 1e-9) return refuse(`Kap dolu: en fazla ${Math.max(0, Math.floor(FOOD_CAPACITY_G - total))} g daha sığar.`);
        const line = st.food.find((f) => f.foodId === cmd.foodId);
        if (line) line.grams += cmd.grams;
        else st.food.push({ foodId: cmd.foodId, grams: cmd.grams });
        return { ok: true };
      }
      case 'emptyFoodCup':
        st.food = [];
        return { ok: true };
      case 'refillWater':
        st.waterMl = Math.min(WATER_CAPACITY_ML, cmd.ml ?? WATER_CAPACITY_ML);
        st.contaminated = false;
        return { ok: true };
      case 'cleanDropping':
        st.droppings = st.droppings.filter((d) => d.id !== cmd.id);
        return { ok: true };
      case 'cleanAll':
        st.droppings = [];
        return { ok: true };
      case 'setSpeed':
        if (!ACCEPTED_SPEEDS.has(cmd.speed)) return refuse('Bu hız desteklenmiyor.');
        st.speed = cmd.speed;
        return { ok: true };
      case 'setPaused':
        st.paused = cmd.paused;
        return { ok: true };
      case 'setBirdSize':
        if (!(cmd.lengthDip >= 80 && cmd.lengthDip <= 260)) return refuse('Boy 80 ile 260 arasında olmalı.');
        st.birdLengthDip = cmd.lengthDip;
        return { ok: true };
      case 'setOfflinePolicy':
        st.offlinePolicy = cmd.policy;
        return { ok: true };
      case 'setLights':
        if (cmd.onHour === cmd.offHour) return refuse('Açılış ve kapanış saati aynı olamaz.');
        st.lightsOnHour = cmd.onHour;
        st.lightsOffHour = cmd.offHour;
        return { ok: true };
      case 'pointer':
      case 'hear':
      case 'see':
      case 'outside':
      case 'ventContact':
      case 'takenByOther':
      case 'setSenses':
      case 'live':
        return refuse('Bu sürümde desteklenmiyor.');
    }
  };

  const bridge: PanelMockBridge = {
    state: st,
    log,
    snapshot,
    step() {
      if (!st.paused) st.simS += (MOCK_STEP_MS / 1000) * st.speed;
      publish();
    },
    stop() {
      if (timer !== null) clearInterval(timer);
      timer = null;
    },
    onSnapshot(cb) {
      snapshotSubs.add(cb);
      cb(snapshot());
      return () => snapshotSubs.delete(cb);
    },
    onEvents(cb) {
      eventSubs.add(cb);
      return () => eventSubs.delete(cb);
    },
    command(cmd) {
      log.push({ call: 'command', arg: cmd });
      const r = apply(cmd);
      publish();
      return Promise.resolve(r);
    },
    getStatic(): Promise<StaticInfo> {
      return Promise.resolve({ version: '0.1.0-dev', foods: FOODS.map((f) => ({ ...f })), params: allParams(), placeholderModel: true, e2e: false, role: 'panel' });
    },
    setInteractive(on) {
      log.push({ call: 'setInteractive', arg: on });
    },
    ack(tick) {
      log.push({ call: 'ack', arg: tick });
    },
    openPanel(tab) {
      log.push({ call: 'openPanel', arg: tab });
    },
    exportSave() {
      st.exports++;
      return Promise.resolve({ ok: true, path: 'C:\\Users\\kullanici\\Belgeler\\papagan-disa-aktarim.json' });
    },
    deleteAllData() {
      st.deleted = true;
      return Promise.resolve({ ok: true, messageTr: 'Tüm veriler silindi (geliştirme sahnesi).' });
    },
    getOfflineReport: () => Promise.resolve({ ...MOCK_OFFLINE, linesTr: MOCK_OFFLINE.linesTr.slice() }),
    listBackups: () => Promise.resolve(st.backups.map((b) => ({ ...b }))),
    restoreBackup(file) {
      if (!st.backups.some((b) => b.file === file)) return Promise.resolve({ ok: false, messageTr: 'Yedek bulunamadı.' });
      st.restored.push(file);
      return Promise.resolve({ ok: true, messageTr: 'Yedek geri yüklendi (geliştirme sahnesi).' });
    },
    onSettings(cb) {
      settingsSubs.add(cb);
      queueMicrotask(() => cb({ ...settings }));
      return () => settingsSubs.delete(cb);
    },
    setSettings(patch) {
      log.push({ call: 'setSettings', arg: patch });
      if (typeof patch.muted === 'boolean') settings.muted = patch.muted;
      if (patch.droppingDetail === 'high' || patch.droppingDetail === 'low' || patch.droppingDetail === 'hidden') settings.droppingDetail = patch.droppingDetail;
      for (const cb of settingsSubs) cb({ ...settings });
      return Promise.resolve({ ...settings });
    },
    e2eReport(data) {
      log.push({ call: 'e2eReport', arg: data });
    },
  };

  if (opts.auto) timer = setInterval(() => bridge.step(), MOCK_STEP_MS);
  return bridge;
}
