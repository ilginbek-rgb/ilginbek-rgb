/**
 * Entry point of the overlay window: one transparent, click-through window per room.
 * Consumes snapshots from `window.papagan`, draws them on demand and acknowledges each one.
 */
import { foveaAim } from '../../core/neuro/retina';
import type { SimEvent, Snapshot } from '../../core/types';
import type { PapaganBridge, UiSettings } from '../../shared/ipc';
import { MOCK_FLIGHT_SPAN, MOCK_STILL_TIMES, MOCK_STILLS, mockTimeline } from '../../../tests/fixtures/mockSnapshots';
import { VocalPlayer } from './audio';
import { loadBirdSkin, loadFurniturePhotos } from './birdModel';
import { Ear } from './ear';
import { Eye } from './eye';
import { FrameLoop } from './frameLoop';
import { Interaction } from './interaction';
import { desiredFps, FPS_ACTIVE } from './interp';
import { OverlayLabels } from './label';
import { badgeAnchor } from './layout';
import type { DroppingDetail } from './layout';
import { createMockBridge } from './mockBridge';
import { OverlayScene } from './scene';

/** After the last visible change keep drawing this long so the smoothing can settle. */
const SETTLE_MS = 600;
/** No snapshot for this long: stop drawing until one arrives. */
const STALE_MS = 1000;
/** How often an overlay reports where the parts of the drawn bird are, at most (ms). */
const BODY_REPORT_MS = 250;
const SCENE_REPORT_MS = 1000;

export interface OverlayControl {
  setMuted(muted: boolean): void;
  setDroppingDetail(level: DroppingDetail): void;
}

interface DevApi {
  stills: string[];
  flightSpan: [number, number];
  /** Run the fixture timeline up to `tSeconds` deterministically and draw that instant. */
  showTime(tSeconds: number): void;
  showStill(name: string): boolean;
  /** Circles the hit test uses for the bird right now (room DIP). */
  birdCircles(): Array<{ x: number; y: number; r: number }>;
  log(): Array<{ call: string; arg: unknown }>;
}

declare global {
  interface Window {
    papaganOverlay?: OverlayControl;
    __papaganDev?: DevApi;
  }
}

function isDetail(v: unknown): v is DroppingDetail {
  return v === 'high' || v === 'low' || v === 'hidden';
}

async function start(): Promise<void> {
  const canvas = document.getElementById('scene');
  if (!(canvas instanceof HTMLCanvasElement)) throw new Error('overlay canvas missing');
  const query = new URLSearchParams(window.location.search);
  const real: PapaganBridge | undefined = window.papagan;
  const mock = real ? null : createMockBridge(query.get('mock') !== 'manual');
  const bridge: PapaganBridge = real ?? (mock as PapaganBridge);
  if (mock && query.get('bg') === 'grey') document.documentElement.classList.add('bg-grey');

  const scene = new OverlayScene(canvas);
  // The bird starts as the code-built stand-in and gets its model as soon as it is decoded.
  void loadBirdSkin().then(
    (skin) => scene.attachSkin(skin),
    (err: unknown) => console.error('bird model failed to load', err),
  );
  void loadFurniturePhotos().then(
    (photos) => scene.setPhotos(photos),
    (err: unknown) => console.error('furniture photographs failed to load', err),
  );
  const labels = new OverlayLabels(document.body);
  const voice = new VocalPlayer();

  // Display settings belong to the main process (tray "Sessiz", panel); a URL parameter wins in
  // the screenshot harness.
  const forcedDetail = query.get('droppings');
  const applySettings = (u: UiSettings): void => {
    const detail = isDetail(forcedDetail) ? forcedDetail : u.droppingDetail;
    if (detail !== scene.droppingDetail) {
      scene.setDroppingDetail(detail);
      const s = scene.latest();
      if (s) scene.push(s, performance.now());
    }
    voice.setMuted(u.muted);
    // The real app only: the screenshot harness has no bird to hear with.
    if (real) void ear.set(u.microphone);
    if (real) void eye.set(u.camera, u.cameraName);
  };
  const ear = new Ear({
    hear: (cmd) => void bridge.command(cmd),
    live: (on) => void bridge.command({ type: 'setSenses', microphone: on }),
    log: (msg) => console.warn(`[overlay] ${msg}`),
  });
  const eye = new Eye({
    see: (cmd) => void bridge.command(cmd),
    live: (on) => void bridge.command({ type: 'setSenses', camera: on }),
    log: (msg) => console.warn(`[overlay] ${msg}`),
  });
  applySettings({ muted: false, droppingDetail: 'high', microphone: false, camera: false, cameraName: '' });

  const fit = (): void => scene.resize(window.innerWidth, window.innerHeight, window.devicePixelRatio);
  fit();

  const info = await bridge.getStatic();
  if (info.roomKey) scene.setRoomKey(info.roomKey);
  scene.setFoods(info.foods);

  let lastAck = -1;
  let hotUntil = 0;
  let lastSnapshotMs = 0;
  let lastBodyMs = -Infinity;
  // Where the parts of the drawn bird are, for the neighbouring bird's program (main writes it
  // into the habitat file). Sent with the acks, at most every BODY_REPORT_MS: also while the
  // window draws nothing new because the bird is still.
  const reportBody = (): void => {
    const nowMs = performance.now();
    if (!bridge.reportBody || nowMs - lastBodyMs < BODY_REPORT_MS) return;
    const room = scene.room;
    const parts = scene.birdParts();
    if (room === null || !parts || parts.length === 0) return;
    lastBodyMs = nowMs;
    const vent = scene.birdVent();
    const depth = scene.birdDepth();
    const place = scene.birdPlace();
    bridge.reportBody({ room, parts, ...(vent ? { vent } : {}), ...(depth ? { depth } : {}), ...(place === undefined ? {} : { place }) });
  };
  // The surfaces it draws, as triangles, for the shared P3D1 file (main writes it). Once a
  // second: the neighbour drops a file older than 3 s, and the bird moves.
  let lastSceneMs = -Infinity;
  const reportScene = (): void => {
    const nowMs = performance.now();
    if (!bridge.reportScene || nowMs - lastSceneMs < SCENE_REPORT_MS) return;
    lastSceneMs = nowMs;
    const room = scene.room;
    const tri = scene.sceneTriangles();
    if (room === null || !tri) return;
    const place = scene.birdPlace();
    bridge.reportScene({ room, ...tri, ...(place === undefined ? {} : { place }) });
  };
  const ack = (tick: number): void => {
    if (tick === lastAck) return;
    lastAck = tick;
    bridge.ack(tick);
    reportBody();
    reportScene();
  };

  const updateBadge = (s: Snapshot): void => {
    const room = scene.room;
    if (room === null) return;
    const at = badgeAnchor(s, room, scene.size.width, scene.size.height);
    labels.setBadge(scene.placeholder, s.senses, at.x, at.y);
  };

  // In the app the overlay is passive: it never takes a click (see interaction.ts).
  const interaction = new Interaction({
    setInteractive: (on) => bridge.setInteractive(on),
    command: (cmd) => bridge.command(cmd),
    openPanel: (tab) => bridge.openPanel(tab),
    latest: () => scene.latest(),
    roomKey: () => scene.room,
    birdCircles: () => scene.birdCircles(),
    droppingsHidden: () => scene.droppingDetail === 'hidden',
    showHover: (title, sub, x, y) => labels.showHover(title, sub, x, y),
    hideHover: () => labels.hideHover(),
    setCursor: (pointer) => document.documentElement.classList.toggle('pointer', pointer),
  }, !mock);

  const loop = new FrameLoop((nowMs) => {
    const tick = scene.frame(nowMs);
    if (tick !== null) ack(tick);
    interaction.refresh();
    const s = scene.latest();
    const room = scene.room;
    // Once the last change has settled drop back to the resting rate, and stop altogether when
    // snapshots have stopped coming: there is nothing new to draw.
    if (s && room !== null && nowMs > hotUntil) {
      loop.setFps(nowMs - lastSnapshotMs > STALE_MS ? 0 : desiredFps(null, s, room));
    }
  });

  const onSnapshot = (s: Snapshot): void => {
    const nowMs = performance.now();
    lastSnapshotMs = nowMs;
    eye.aim(foveaAim(s.bird.pose.headYaw, s.bird.pose.headPitch, s.bird.facing, s.bird.mode));
    const dirty = scene.push(s, nowMs);
    const room = scene.room;
    if (room === null) return;
    updateBadge(s);
    const fps = desiredFps(scene.previous(), s, room);
    if (fps >= FPS_ACTIVE) hotUntil = nowMs + SETTLE_MS;
    const settling = nowMs <= hotUntil && s.bird.room === room && !s.paused;
    loop.setFps(settling ? FPS_ACTIVE : fps);
    if (document.hidden) {
      // A hidden window gets no animation frames; it is still alive and up to date.
      ack(s.tick);
    } else if (loop.currentFps === 0) {
      if (dirty) loop.requestOnce();
      else ack(s.tick);
    }
  };

  const onEvents = (events: SimEvent[]): void => {
    for (const e of events) if (e.type === 'vocal') voice.play(e);
  };

  if (!mock || query.get('mock') !== 'manual') {
    bridge.onSnapshot(onSnapshot);
    bridge.onEvents(onEvents);
    interaction.attach(window);
  }

  const redraw = (): void => {
    fit();
    const s = scene.latest();
    if (s) updateBadge(s);
    loop.requestOnce();
  };
  window.addEventListener('resize', redraw);
  // devicePixelRatio changes when the window moves to another display or the scaling changes.
  const watchDpr = (): void => {
    const mq = window.matchMedia(`(resolution: ${window.devicePixelRatio}dppx)`);
    mq.addEventListener('change', () => { redraw(); watchDpr(); }, { once: true });
  };
  watchDpr();
  canvas.addEventListener('webglcontextlost', (e) => e.preventDefault());
  canvas.addEventListener('webglcontextrestored', () => loop.requestOnce());
  bridge.onSettings((u) => { applySettings(u); loop.requestOnce(); });

  window.papaganOverlay = {
    setMuted: (muted) => voice.setMuted(muted),
    setDroppingDetail: (level) => {
      if (!isDetail(level)) return;
      scene.setDroppingDetail(level);
      const s = scene.latest();
      if (s) scene.push(s, performance.now());
      loop.requestOnce();
    },
  };

  if (mock) {
    const stepS = 1 / 60;
    const showTime = (tSeconds: number): void => {
      // Run up over the preceding two seconds so smoothing and step cycles are in a true state.
      for (let t = tSeconds - 2; t < tSeconds - 1e-9; t += stepS) scene.stepDirect(mockTimeline(t), stepS);
      const s = mockTimeline(tSeconds);
      scene.stepDirect(s, stepS);
      updateBadge(s);
    };
    window.__papaganDev = {
      stills: Object.keys(MOCK_STILLS),
      flightSpan: MOCK_FLIGHT_SPAN,
      showTime,
      showStill: (name) => {
        const t = MOCK_STILL_TIMES[name];
        if (t !== undefined) {
          showTime(t);
          return true;
        }
        const s = MOCK_STILLS[name];
        if (!s) return false;
        for (let i = 0; i < 120; i++) scene.stepDirect(s, stepS);
        updateBadge(s);
        return true;
      },
      birdCircles: () => scene.birdCircles() ?? [],
      log: () => mock.log,
    };
    if (query.get('mock') === 'manual') {
      interaction.attach(window);
      showTime(1.2);
    }
  }
}

start().catch((err: unknown) => {
  console.error('[overlay] failed to start', err);
  // Typically no WebGL context (blocklisted GPU, VM, remote desktop). Main stops recreating
  // the window and tells the user in the panel.
  window.papagan?.reportFailure?.(err instanceof Error ? err.message : String(err));
});
