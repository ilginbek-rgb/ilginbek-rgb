/**
 * Stand-in for `window.papagan` when the overlay page is opened outside Electron (dev harness,
 * screenshots). It replays the hand-authored fixture timeline; it is not a simulation.
 */
import type { Command, CommandResult, FoodCategory, FoodItem, SimEvent, Snapshot } from '../../core/types';
import type { PapaganBridge, StaticInfo, UiSettings } from '../../shared/ipc';
import { MOCK_LOOP_S, MOCK_ROOM, mockTimeline } from '../../../tests/fixtures/mockSnapshots';

/** Only id, name and category are read by the overlay; the numeric fields are zero on purpose. */
function mockFood(id: string, nameTr: string, category: FoodCategory): FoodItem {
  return {
    id,
    nameTr,
    category,
    water: 0,
    protein: 0,
    fat: 0,
    nfe: 0,
    fibre: 0,
    ash: 0,
    digestP: 0,
    digestF: 0,
    digestC: 0,
    digestAsh: 0,
    biteG: 0,
    handlingS: 0,
    wasteFrac: 0,
    needsFoot: false,
    sensory: { fat: 0, sugar: 0, crunch: 0, colour: 0 },
    faecesTint: [0, 0, 0],
    maxShare: 0,
    offerable: true,
    status: 'V',
    source: 'geliştirme sahnesi (veri değil)',
  };
}

export const MOCK_FOODS: FoodItem[] = [
  mockFood('pellet', 'Pelet', 'pellet'),
  mockFood('sunflower', 'Ayçekirdeği', 'seed'),
  mockFood('carrot', 'Havuç', 'vegetable'),
];

export interface MockBridge extends PapaganBridge {
  /** Calls recorded for the harness: what the overlay asked the shell to do. */
  readonly log: Array<{ call: string; arg: unknown }>;
  stop(): void;
}

/**
 * @param auto true = play the timeline in real time at 20 Hz; false = the harness drives the
 *             scene itself and the bridge only answers calls.
 */
export function createMockBridge(auto: boolean): MockBridge {
  const snapshotSubs = new Set<(s: Snapshot) => void>();
  const eventSubs = new Set<(e: SimEvent[]) => void>();
  const cleaned = new Set<number>();
  const log: MockBridge['log'] = [];
  let waterRefilled = false;
  let timer = 0;
  let lastT = -1;
  const t0 = performance.now();

  const decorate = (s: Snapshot): Snapshot => {
    if (cleaned.size === 0 && !waterRefilled) return s;
    return {
      ...s,
      droppings: s.droppings.filter((d) => !cleaned.has(d.id)),
      props: s.props.map((p) => (waterRefilled && p.kind === 'waterCup' ? { ...p, waterMl: p.waterCapacityMl ?? 0, contaminated: false } : p)),
    };
  };

  if (auto) {
    timer = window.setInterval(() => {
      const t = (performance.now() - t0) / 1000;
      const s = decorate(mockTimeline(t));
      for (const cb of snapshotSubs) cb(s);
      // One whistle per loop when the fixture bird calls from the wall perch.
      const loopT = t % MOCK_LOOP_S;
      if (lastT < 42.5 && loopT >= 42.5) {
        const e: SimEvent = { type: 'vocal', kind: 'whistle', durationS: 0.9, seed: Math.floor(t), loudness: 0.6 };
        for (const cb of eventSubs) cb([e]);
      }
      lastT = loopT;
    }, 50);
  }

  const settings: UiSettings = { muted: false, droppingDetail: 'high', microphone: false, camera: false, cameraName: '' };
  const settingsSubs = new Set<(s: UiSettings) => void>();

  return {
    log,
    stop: () => clearInterval(timer),
    onSnapshot(cb) {
      snapshotSubs.add(cb);
      return () => snapshotSubs.delete(cb);
    },
    onEvents(cb) {
      eventSubs.add(cb);
      return () => eventSubs.delete(cb);
    },
    command(cmd: Command): Promise<CommandResult> {
      log.push({ call: 'command', arg: cmd });
      if (cmd.type === 'cleanDropping') cleaned.add(cmd.id);
      if (cmd.type === 'refillWater') waterRefilled = true;
      return Promise.resolve({ ok: true });
    },
    getStatic(): Promise<StaticInfo> {
      return Promise.resolve({ version: 'dev', foods: MOCK_FOODS, params: [], placeholderModel: true, e2e: false, role: 'overlay', roomKey: MOCK_ROOM.key });
    },
    setInteractive(on) {
      log.push({ call: 'setInteractive', arg: on });
    },
    ack(tick) {
      log.push({ call: 'ack', arg: tick });
      if (log.length > 400) log.splice(0, 200);
    },
    openPanel(tab) {
      log.push({ call: 'openPanel', arg: tab });
    },
    exportSave: () => Promise.resolve({ ok: false, messageTr: 'Geliştirme sahnesinde kayıt yok.' }),
    deleteAllData: () => Promise.resolve({ ok: false, messageTr: 'Geliştirme sahnesinde kayıt yok.' }),
    getOfflineReport: () => Promise.resolve(null),
    listBackups: () => Promise.resolve([]),
    restoreBackup: () => Promise.resolve({ ok: false, messageTr: 'Geliştirme sahnesinde kayıt yok.' }),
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
}
