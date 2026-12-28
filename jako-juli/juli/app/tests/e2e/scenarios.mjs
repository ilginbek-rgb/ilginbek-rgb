// Scenario builders of the Electron end-to-end runs (used by scripts/e2e.mjs).
// Run 2 compares against numbers recorded by run 1, so it is built from run 1's result.

/** Run 1: fresh data dir, first run, naming, care, accelerated life, screenshots, save, quit. */
export function run1() {
  return {
    name: 'run1-ilk-calistirma',
    steps: [
      { waitMs: 1500 },
      { assert: { path: 'firstRun', op: '==', value: true } },
      { assert: { path: 'snapshot.named', op: '==', value: false } },
      { assert: { path: 'panel.open', op: '==', value: true } },
      { assert: { path: 'tray.labels', op: 'includes', value: 'Kamera: kapalı' } },
      { assert: { path: 'tray.labels', op: 'includes', value: 'Mikrofon: kapalı' } },
      { screenshot: 'r1-naming' },
      { command: { type: 'setName', name: 'Zeytin' } },
      { assert: { path: 'state.named', op: '==', value: true } },
      { command: { type: 'addFood', foodId: 'chocolate', grams: 5 }, expectOk: false },
      { command: { type: 'emptyFoodCup' } },
      { assert: { path: 'cup.foodG', op: '==', value: 0 } },
      { command: { type: 'addFood', foodId: 'pellet', grams: 50 } },
      { command: { type: 'addFood', foodId: 'apple', grams: 8 } },
      { assert: { path: 'cup.foodG', op: '==', value: 58 } },
      { command: { type: 'refillWater' } },
      { probe: 'after-care' },
      { setSpeed: 60 },
      { assert: { path: 'state.speed', op: '==', value: 60 } },
      { waitEvent: 'bite', timeoutSimS: 43200 },
      { screenshot: 'r1-eating' },
      { waitEvent: 'sip', timeoutSimS: 43200 },
      { waitEvent: 'dropping', timeoutSimS: 43200 },
      { assert: { path: 'droppings', op: '>=', value: 1 } },
      { assert: { path: 'cup.foodG', op: '<', value: 58 } },
      { waitBehaviour: 'rest', timeoutSimS: 86400 },
      { waitBehaviour: 'sleep', timeoutSimS: 129600 },
      { screenshot: 'r1-sleeping' },
      { openPanel: 'durum' },
      { screenshot: 'r1-durum' },
      { securityProbe: true },
      { assert: { path: 'overlays.stats.recreatedByWatchdog', op: '==', value: 0 } },
      { setSpeed: 1 },
      { save: true },
      { probe: 'final' },
      { quit: true },
    ],
  };
}

const near = (path, value, tol) => [
  { assert: { path, op: '>=', value: value - tol } },
  { assert: { path, op: '<=', value: value + tol } },
];

/** Run 2: same data dir; identity, age, ledger, cups and droppings must have survived. */
export function run2(final) {
  const l = final.state.ledger;
  return {
    name: 'run2-yeniden-baslatma',
    steps: [
      { waitMs: 1500 },
      { assert: { path: 'firstRun', op: '==', value: false } },
      { assert: { path: 'load.source', op: '==', value: 'main' } },
      { assert: { path: 'state.name', op: '==', value: final.state.name } },
      { assert: { path: 'state.named', op: '==', value: true } },
      { assert: { path: 'state.seed', op: '==', value: final.state.seed } },
      { assert: { path: 'state.ageDays', op: '>=', value: final.state.ageDays } },
      { assert: { path: 'state.ledger.foodInG', op: '>=', value: l.foodInG } },
      { assert: { path: 'state.ledger.drinkInMl', op: '>=', value: l.drinkInMl } },
      { assert: { path: 'state.ledger.energySpentKJ', op: '>=', value: l.energySpentKJ } },
      { assert: { path: 'state.ledger.droppings', op: '>=', value: l.droppings } },
      ...near('cup.foodG', final.cup.foodG, 1),
      ...near('cup.waterMl', final.cup.waterMl, 1),
      { assert: { path: 'droppings', op: '>=', value: final.droppings } },
      { assert: { path: 'offline', op: 'exists' } },
      { assert: { path: 'offline.policy', op: '==', value: 'maintenance' } },
      { assert: { path: 'offline.linesTr', op: 'turkish' } },
      { assert: { path: 'panel.open', op: '==', value: false } },
      { screenshot: 'r2-restart' },
      { openPanel: 'kayit' },
      { screenshot: 'r2-kayit' },
      { save: true },
      { probe: 'final' },
      { quit: true },
    ],
  };
}

/** Run 3: state.json was corrupted on disk; the app must recover from state.prev.json. */
export function run3(name) {
  return {
    name: 'run3-bozuk-kayit',
    steps: [
      { waitMs: 1500 },
      { assert: { path: 'load.source', op: '==', value: 'prev' } },
      { assert: { path: 'load.problemsTr', op: 'nonEmpty' } },
      { assert: { path: 'noticesTr', op: 'turkish' } },
      { assert: { path: 'state.name', op: '==', value: name } },
      { assert: { path: 'panel.open', op: '==', value: true } },
      { screenshot: 'r3-recovered' },
      { probe: 'final' },
      { quit: true },
    ],
  };
}

/** Run 4: simulated display changes (test-only hook) keep the bird inside a room. */
export function run4() {
  return {
    name: 'run4-ekran-degisimi',
    steps: [
      { waitMs: 1500 },
      { assert: { path: 'bird.insideRoom', op: '==', value: true } },
      {
        setDisplays: [
          { id: 901, workArea: { x: 0, y: 0, width: 1000, height: 640 }, scaleFactor: 1 },
          { id: 900, workArea: { x: -1280, y: -200, width: 1280, height: 984 }, scaleFactor: 1.5 },
        ],
        primaryId: 901,
      },
      { assert: { path: 'bird.room', op: '==', value: '901' } },
      { assert: { path: 'bird.insideRoom', op: '==', value: true } },
      { assert: { path: 'snapshot.rooms.length', op: '==', value: 2 } },
      { assert: { path: 'overlays.windows.length', op: '==', value: 1 } },
      { assert: { path: 'overlays.windows.0.bounds.width', op: '==', value: 1000 } },
      { assert: { path: 'overlays.stats.recreatedByDisplay', op: '>=', value: 1 } },
      { advanceSimS: 120 },
      { assert: { path: 'bird.insideRoom', op: '==', value: true } },
      { screenshot: 'r4-small-room' },
      { setDisplays: [{ id: 902, workArea: { x: 0, y: 0, width: 1600, height: 860 }, scaleFactor: 1.25 }], primaryId: 902 },
      { assert: { path: 'bird.room', op: '==', value: '902' } },
      { assert: { path: 'bird.insideRoom', op: '==', value: true } },
      { assert: { path: 'events.rehomed', op: '>=', value: 1 } },
      { assert: { path: 'overlays.windows.0.room', op: '==', value: '902' } },
      { advanceSimS: 120 },
      { assert: { path: 'bird.insideRoom', op: '==', value: true } },
      { screenshot: 'r4-new-primary' },
      { probe: 'final' },
      { quit: true },
    ],
  };
}
