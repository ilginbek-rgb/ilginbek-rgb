/**
 * Developer preview (not shipped): the overlay scene drawn from the REAL simulation in a plain
 * browser page, so the look of the bird and its furniture can be judged without the desktop app.
 *
 *   node scripts/preview/build.mjs      -> .cache/preview/
 *   URL parameters: w, h (room in DIP), dpr (enlargement), bg (page colour), seed, hour (start);
 *                   still=<name or seconds> & len=<DIP> switches to the scripted pose tour
 *   window.pv: run(seconds), until(labelPart, maxSeconds), info(), pose(), play(on), cmd(command),
 *              seek(mode, maxSeconds): fine steps without drawing until the bird is in that mode,
 *              film(frames, everySteps, x, y, w, h): draws that many frames, keeps the cut-outs
 *              (x < 0: the cut-out follows the bird),
 *              sheet(from, cols, zoom) / show(index, zoom): puts kept cut-outs on the page,
 *              beak(): where the tip of the beak is drawn (room DIP) and where the core sends it
 */
import { FOODS } from '../../src/core/food';
import { Simulation } from '../../src/core/sim/simulation';
import type { Snapshot } from '../../src/core/types';
import { loadBirdSkin, loadFurniturePhotos } from '../../src/renderer/overlay/birdModel';
import { preen } from '../../src/core/behaviour/quiet';
import { interpolateBird } from '../../src/renderer/overlay/interp';
import { OverlayScene } from '../../src/renderer/overlay/scene';
import { DIM } from '../../src/renderer/rig/skeleton';
import { MOCK_ROOM, MOCK_STILL_TIMES, MOCK_STILLS, mockTimeline } from '../../tests/fixtures/mockSnapshots';

const EPOCH_MS = Date.UTC(2026, 11, 1, 0, 0, 0);

interface PreviewApi {
  run(seconds: number): string;
  until(labelPart: string, maxSeconds?: number): string;
  info(): string;
  /** How long each part of an overlay frame takes here (median of n, ms). */
  time?(n?: number): string;
  play(on: boolean): void;
  cmd(command: unknown): unknown;
  pose(): string;
  seek?(mode: string, maxSeconds?: number): string;
  /** Keeps a still pointer at this place of the room while seeking (re-sent each second), or none. */
  hold?(x: number | null, y?: number): string;
  film?(frames: number, everySteps: number, x: number, y: number, w: number, h: number): string;
  sheet?(from?: number, cols?: number, zoom?: number): string;
  show?(index: number, zoom?: number): string;
  beak?(): string;
  /** Pose mode (`?still=`): draw the scripted pose tour at a named still or at a time in seconds. */
  at?(when: string | number): string;
}

declare global {
  interface Window {
    pv?: PreviewApi;
  }
}

/**
 * Pose mode: the scripted pose tour of the test fixtures (every posture the rig has to draw),
 * with the bird enlarged to `len` DIP so that details can be judged. The furniture keeps the
 * fixture's size, so a large bird stands on a thin perch here.
 */
function poseTour(canvas: HTMLCanvasElement, first: string, dpr: number, len: number): void {
  canvas.style.width = `${MOCK_ROOM.widthDip * dpr}px`;
  canvas.style.height = `${MOCK_ROOM.heightDip * dpr}px`;
  const scene = new OverlayScene(canvas);
  scene.setFoods(FOODS);
  scene.resize(MOCK_ROOM.widthDip, MOCK_ROOM.heightDip, dpr);
  const sized = (s: ReturnType<typeof mockTimeline>): ReturnType<typeof mockTimeline> => ({ ...s, bird: { ...s.bird, lengthDip: len } });
  const at = (when: string | number): string => {
    const t = typeof when === 'number' ? when : (MOCK_STILL_TIMES[when] ?? Number(when));
    let shown = sized(MOCK_STILLS[String(when)] ?? mockTimeline(0));
    if (typeof when === 'string' && when.startsWith('{')) {
      // A pose written out ('{"headYaw":-0.5,"headRoll":0.3}'): the perched bird with those parts changed.
      const idle = sized(MOCK_STILLS.perchedIdle ?? mockTimeline(0));
      shown = { ...idle, bird: { ...idle.bird, pose: { ...idle.bird.pose, ...(JSON.parse(when) as object) } } };
      for (let i = 0; i < 90; i++) scene.stepDirect(shown, 1 / 60);
    } else if (Number.isFinite(t)) {
      // Lead in over the last second and a half so that the rig's smoothing is in a true state.
      for (let u = t - 1.5; u < t - 1e-9; u += 1 / 60) scene.stepDirect(sized(mockTimeline(u)), 1 / 60);
      shown = sized(mockTimeline(t));
    }
    scene.stepDirect(shown, 1 / 60);
    window.scrollTo(shown.bird.x * dpr - window.innerWidth / 2, shown.bird.y * dpr - window.innerHeight * 0.62);
    return `${shown.behaviour.labelTr} | ${shown.bird.mode} facing ${shown.bird.facing} | ${JSON.stringify(shown.bird.pose, (_k, v: unknown) => (typeof v === 'number' ? Math.round(v * 100) / 100 : v))}`;
  };
  /** The perched bird preening one part of its plumage, `t` seconds into a stroke: a cut-out of the picture as a data URL each. */
  const preenAt = (tract: number, side: 1 | -1, facing: 1 | -1, times: number[], w: number, h: number): string[] => {
    const idle = sized(MOCK_STILLS.perchedIdle ?? mockTimeline(0));
    const out: string[] = [];
    let now = -0.8;
    const show = (t: number, dt: number): void => {
      const cur = { phase: t < 0 ? 'select' : 'stroke', t: t < 0 ? t + 0.8 : t, dur: t < 0 ? 0.8 : 3, a: tract, b: side, n: 0 };
      const pose = { ...idle.bird.pose };
      const c = { st: { cur } } as unknown as Parameters<typeof preen.pose>[0];
      preen.pose(c, pose);
      const p = preen.preening?.(c) ?? null;
      scene.stepDirect({ ...idle, bird: { ...idle.bird, facing, pose, ...(p ? { preen: p } : {}) } }, dt);
    };
    for (let i = 0; i < 90; i++) scene.stepDirect({ ...idle, bird: { ...idle.bird, facing } }, 1 / 60);
    for (const t of times) {
      while (now < t - 1e-9) {
        now += 1 / 60;
        show(now, 1 / 60);
      }
      const cut = document.createElement('canvas');
      cut.width = w * dpr;
      cut.height = h * dpr;
      const g = cut.getContext('2d') as CanvasRenderingContext2D;
      g.fillStyle = '#c9b79c';
      g.fillRect(0, 0, cut.width, cut.height);
      g.drawImage(canvas, (idle.bird.x - w / 2) * dpr, (idle.bird.y - h * 0.84) * dpr, cut.width, cut.height, 0, 0, cut.width, cut.height);
      out.push(cut.toDataURL('image/png'));
    }
    return out;
  };
  Object.assign(window, { preenAt });
  window.pv = { run: () => '', until: () => '', info: () => '', play: () => undefined, cmd: () => undefined, pose: () => '', at };
  void loadFurniturePhotos().then((photos) => scene.setPhotos(photos));
  void loadBirdSkin().then((skin) => {
    Object.assign(window, { skin });
    scene.attachSkin(skin);
    document.title = at(first);
  });
}

function start(): void {
  const q = new URLSearchParams(window.location.search);
  const num = (key: string, fallback: number): number => {
    const v = Number(q.get(key));
    return q.has(key) && Number.isFinite(v) ? v : fallback;
  };
  const W = num('w', 700);
  const H = num('h', 420);
  const dpr = num('dpr', 2);
  document.body.style.background = q.get('bg') ?? '#1b2a36';

  const canvas = document.getElementById('scene');
  if (!(canvas instanceof HTMLCanvasElement)) throw new Error('canvas missing');
  if (q.has('still')) {
    poseTour(canvas, q.get('still') ?? '', dpr, num('len', 140));
    return;
  }
  canvas.style.width = `${W * dpr}px`;
  canvas.style.height = `${H * dpr}px`;

  const sim = Simulation.createNew({
    seed: num('seed', 51),
    nowRealMs: EPOCH_MS,
    rooms: [{ key: 'main', widthDip: W, heightDip: H, primary: true }],
    tzOffsetMin: 0,
    name: 'Deneme',
  });
  sim.command({ type: 'emptyFoodCup' });
  sim.command({ type: 'addFood', foodId: 'pellet', grams: 30 });
  sim.command({ type: 'addFood', foodId: 'sunflower', grams: 8 });
  sim.command({ type: 'refillWater' });

  const scene = new OverlayScene(canvas);
  scene.setFoods(FOODS);
  scene.resize(W, H, dpr);
  void loadFurniturePhotos().then((photos) => {
    scene.setPhotos(photos);
    scene.stepDirect(sim.snapshot(), 0);
  });
  if (new URLSearchParams(location.search).get('skin') !== '0') {
    void loadBirdSkin().then((skin) => {
      scene.attachSkin(skin);
      scene.stepDirect(sim.snapshot(), 0);
    });
  }

  const STEP = 1 / 60;
  // The simulation moves in steps of its own (20 a second); the app draws the bird between the
  // last two of them, and so does this page, or a film would show a wing beat in three jumps.
  let before = sim.snapshot();
  let latest = before;
  let since = 0;
  /** One fine step on; gives what the app would draw now. */
  const step = (): Snapshot => {
    sim.advanceSim(STEP);
    const s = sim.snapshot();
    if (s.tick !== latest.tick) {
      before = latest;
      latest = s;
      since = 0;
    } else since += 1;
    const perTick = Math.max(1, Math.round((latest.simTimeMs - before.simTimeMs) / (STEP * 1000)));
    return { ...latest, bird: interpolateBird(before.bird, latest.bird, Math.min(1, since / perTick)) };
  };
  /** Advances in fine steps for the last two seconds so the rig's smoothing is in a true state. */
  const run = (seconds: number): void => {
    const coarse = Math.max(0, seconds - 2);
    if (coarse > 0) sim.advanceSim(coarse, { coarse: true });
    for (let t = 0; t < Math.min(2, seconds) - 1e-9; t += STEP) scene.stepDirect(step(), STEP);
    scene.stepDirect(step(), STEP);
  };
  const info = (): string => {
    const s = sim.snapshot();
    const hour = ((s.simTimeMs - EPOCH_MS) / 3_600_000) % 24;
    return `${hour.toFixed(2)}h ${s.behaviour.labelTr} | ${s.bird.mode} x ${s.bird.x.toFixed(0)} y ${s.bird.y.toFixed(0)} facing ${s.bird.facing}`;
  };

  const kept: HTMLCanvasElement[] = [];
  const board = document.createElement('div');
  board.style.cssText = 'position:fixed;left:0;top:0;z-index:10;gap:2px;background:#000';
  document.body.append(board);

  let playing = false;
  let last = 0;
  const frame = (now: number): void => {
    if (!playing) return;
    const dt = last > 0 ? Math.min(0.1, (now - last) / 1000) : STEP;
    last = now;
    sim.advanceSim(dt);
    scene.stepDirect(sim.snapshot(), dt);
    requestAnimationFrame(frame);
  };

  /** The drawn body and tail against the horizon (deg, + above it), and how far the beak's reach is. */
  const boneLine = (s: Snapshot): string => {
    const rig = scene.rig as unknown as { bone(n: string): import('three').Object3D | undefined; tailTipLocal?: import('three').Vector3 };
    const tail = rig.bone('tailBase');
    const body = rig.bone('pelvis');
    if (!tail || !body || !rig.tailTipLocal) return '';
    const m = tail.matrixWorld.elements;
    const t = rig.tailTipLocal.clone().applyMatrix4(tail.matrixWorld);
    const e = body.matrixWorld.elements;
    const deg = 180 / Math.PI;
    const dx = t.x - (m[12] as number);
    const dy = t.y - (m[13] as number);
    const dz = t.z - (m[14] as number);
    const bodyDeg = Math.atan2(e[1] as number, Math.hypot(e[0] as number, e[2] as number)) * deg;
    return ` | gövde ${bodyDeg.toFixed(1)} kuyruk ${(Math.atan2(dy, Math.hypot(dx, dz)) * deg).toFixed(1)} asılı ${((scene.rig as unknown as { tailHang?: number }).tailHang ?? 0).toFixed(3)} k ${(s.bird.reachPose?.k ?? 0).toFixed(2)}`;
  };

  let held: { x: number; y: number } | null = null;
  window.pv = {
    run: (seconds) => {
      run(seconds);
      return info();
    },
    until: (labelPart, maxSeconds = 6 * 3600) => {
      for (let t = 0; t < maxSeconds; t += 1) {
        if (sim.snapshot().behaviour.labelTr.includes(labelPart)) break;
        sim.advanceSim(1, { coarse: true });
      }
      run(2);
      return info();
    },
    info,
    // How long each part of an overlay frame takes here (median of n, ms): the exported surfaces, the parts of the body, a drawn frame.
    time: (n = 40) => {
      const med = (f: () => void): string => {
        const a: number[] = [];
        for (let i = 0; i < n; i++) {
          const t = performance.now();
          f();
          a.push(performance.now() - t);
        }
        a.sort((x, y) => x - y);
        return (a[n >> 1] as number).toFixed(2);
      };
      const still = step();
      const px = new Uint8Array(4);
      const gl = canvas.getContext('webgl2');
      return `yuzeyler ${med(() => void scene.sceneTriangles())} ms, parcalar ${med(() => void scene.birdParts())} ms, kare ${med(() => scene.stepDirect(still, STEP))} ms, kare + bitis ${med(() => {
        scene.stepDirect(still, STEP);
        gl?.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, px);
      })} ms`;
    },
    play: (on) => {
      playing = on;
      last = 0;
      if (on) requestAnimationFrame(frame);
    },
    cmd: (command) => {
      const r = sim.command(command as Parameters<typeof sim.command>[0]);
      run(0.1);
      return r;
    },
    pose: () => JSON.stringify(sim.snapshot().bird.pose, (_k, v: unknown) => (typeof v === 'number' ? Math.round(v * 1000) / 1000 : v)),
    hold: (x, y = 0) => {
      held = x === null ? null : { x, y };
      return held ? `pointer held at ${x}, ${y}` : 'pointer let go';
    },
    seek: (mode, maxSeconds = 6 * 3600) => {
      let n = 0;
      let facingBefore = 0;
      let modeBefore = '';
      for (; n < maxSeconds * 60; n++) {
        const s = sim.snapshot();
        if (held && n % 60 === 0) sim.command({ type: 'pointer', room: s.bird.room, x: held.x, y: held.y, speedDipS: 0 });
        // '^mode': until the bird, in that mode, turns round (its facing changes).
        if (mode.startsWith('^')) {
          const turned = s.bird.mode === mode.slice(1) && modeBefore === s.bird.mode && facingBefore !== 0 && s.bird.facing !== facingBefore;
          facingBefore = s.bird.facing;
          modeBefore = s.bird.mode;
          if (turned) break;
        }
        // '#field>x': until that part of the perched bird's pose is at least x to either side ('#headRoll>0.25');
        // '#field>x&field2<-y': several parts at once, 'field>+x' at least x and 'field<-x' at most -x (one side only);
        // '#...@text': the same, while the label of what it does has that text in it.
        else if (mode.startsWith('#')) {
          const [ask, label = ''] = mode.slice(1).split('@');
          // 'reach' is how far the beak is on its way to a point (`bird.reach.k`, 0 without one).
          const pose: Record<string, unknown> = { ...(s.bird.pose as unknown as Record<string, unknown>), reach: s.bird.reach ? s.bird.reach.k : 0 };
          const holds = (ask ?? '').split('&').every((one) => {
            const down = one.includes('<');
            const [field, least = ''] = one.split(down ? '<' : '>');
            const value = Number(pose[field ?? '']);
            if (down) return value <= Number(least);
            return least.startsWith('+') ? value >= Number(least) : Math.abs(value) >= Number(least);
          });
          if (s.bird.mode === 'perched' && holds && s.behaviour.labelTr.includes(label)) break;
        }
        // '%cup': until the bird stands on a perch next to a bowl (feet within 0.4 body lengths of
        // its rim) with its back to it, i.e. with its tail over the bowl.
        // '%cupD': the same within D body lengths ('%cup0.2').
        else if (mode.startsWith('%cup')) {
          const b = s.bird;
          const len = 205; // the length shots-preview gives the bird
          const backToBowl = s.props.some((p) => {
            if (p.room !== b.room || (p.kind !== 'foodCup' && p.kind !== 'waterCup')) return false;
            const edge = p.x > b.x ? p.x - p.widthDip / 2 : p.x + p.widthDip / 2;
            return Math.abs(edge - b.x) < (Number(mode.slice(4)) || 0.4) * len && Math.sign(p.x - b.x) === -b.facing;
          });
          if (b.mode === 'perched' && backToBowl) break;
        }
        // '~text': until the label of what it does has that text in it (a hop is over in a third of a second).
        else if (mode.startsWith('~') ? (s.behaviour.labelTr.includes(mode.slice(1).split('@')[0] ?? '') && (!mode.includes('@') || s.bird.mode === mode.split('@')[1])) : s.bird.mode === mode) break;
        // The rig's smoothing goes on unseen, so the first drawn frame is in a true state.
        const shown = step();
        scene.rig.update(shown.bird, shown.appearance, STEP);
      }
      scene.stepDirect(step(), STEP);
      return `${(n / 60).toFixed(1)} s later: ${info()}`;
    },
    film: (frames, everySteps, x, y, w, h) => {
      const px = canvas.width / W;
      const lines: string[] = [];
      kept.length = 0;
      let shown: Snapshot = { ...latest, bird: interpolateBird(before.bird, latest.bird, 1) };
      for (let f = 0; f < frames; f++) {
        if (f > 0) {
          for (let k = 0; k < everySteps; k++) {
            shown = step();
            scene.stepDirect(shown, STEP);
          }
        } else scene.stepDirect(shown, 0);
        const cut = document.createElement('canvas');
        cut.width = Math.round(w * px);
        cut.height = Math.round(h * px);
        const g = cut.getContext('2d');
        if (!g) throw new Error('2d context missing');
        // A chequered ground, so that anything see-through shows.
        for (let cy = 0; cy < cut.height; cy += 16) {
          for (let cx = 0; cx < cut.width; cx += 16) {
            g.fillStyle = ((cx + cy) / 16) % 2 === 0 ? '#27506b' : '#3a6f8f';
            g.fillRect(cx, cy, 16, 16);
          }
        }
        const s = shown;
        // A negative x: the cut-out follows the bird (it is kept in the middle, a little below it).
        const cx = x < 0 ? Math.min(W - w, Math.max(0, s.bird.x - w / 2)) : x;
        const cy = x < 0 ? Math.min(H - h, Math.max(0, s.bird.y - h * 0.6)) : y;
        g.drawImage(canvas, Math.round(cx * px), Math.round(cy * px), cut.width, cut.height, 0, 0, cut.width, cut.height);
        kept.push(cut);
        lines.push(`${f}: ${s.behaviour.labelTr} ${s.bird.mode} x ${s.bird.x.toFixed(0)} y ${s.bird.y.toFixed(0)} f ${s.bird.facing} tail rest ${((scene.rig as { tailRestLift?: number }).tailRestLift ?? 0).toFixed(3)}${boneLine(s)}`);
      }
      return lines.join('\n');
    },
    sheet: (from = 0, cols = 4, zoom = 0.45) => {
      board.replaceChildren();
      board.style.display = 'grid';
      board.style.gridTemplateColumns = `repeat(${cols}, max-content)`;
      for (let i = from; i < kept.length; i++) {
        const c = kept[i] as HTMLCanvasElement;
        const img = document.createElement('canvas');
        img.width = Math.round(c.width * zoom);
        img.height = Math.round(c.height * zoom);
        const g = img.getContext('2d');
        if (!g) continue;
        g.drawImage(c, 0, 0, img.width, img.height);
        g.fillStyle = '#fff';
        g.font = '14px sans-serif';
        g.fillText(String(i), 4, 15);
        board.append(img);
      }
      window.scrollTo(0, 0);
      return `${kept.length - from} cut-outs shown`;
    },
    beak: () => {
      const b = sim.snapshot().bird;
      const head = scene.rig.object3d.getObjectByName('head');
      if (!head) return 'no head bone';
      scene.rig.object3d.updateWorldMatrix(true, true);
      const tip = DIM.beakTip.clone().applyMatrix4(head.matrixWorld);
      const r = b.reach;
      const f = (v: number): string => v.toFixed(1);
      return `tip x ${f(tip.x)} y ${f(-tip.y)} z ${f(tip.z)} | reach ${r ? `x ${f(r.x)} y ${f(r.y)} k ${r.k.toFixed(2)} | off ${f(Math.hypot(tip.x - r.x, -tip.y - r.y))}` : 'none'}`;
    },
    show: (index, zoom = 1) => {
      const c = kept[index];
      if (!c) return 'no such cut-out';
      board.replaceChildren();
      board.style.display = 'block';
      const img = document.createElement('canvas');
      img.width = Math.round(c.width * zoom);
      img.height = Math.round(c.height * zoom);
      img.getContext('2d')?.drawImage(c, 0, 0, img.width, img.height);
      board.append(img);
      window.scrollTo(0, 0);
      return `cut-out ${index}`;
    },
  };
  run(num('hour', 10) * 3600);
}

start();
