/**
 * The bird's eye. The camera picture is reduced to the mean light level of a coarse grid of
 * squares, as few as the retina of the model has (see core/neuro/retina.ts); since 11 December
 * 2026 the middle of the picture (the fovea) also to a finer grid of light levels and a grid of
 * colours, and since 16 December 2026 the middle of the fovea (its centre) to a finer grid still.
 * Only those numbers are handed on (a `see` command, about ten times a second). Nothing is
 * recorded or stored: the picture lives in three small canvases that are overwritten with every
 * look. The fovea's grid is fine enough to show a face blurred; it goes to the bird's brain and
 * to the panel's "İzle" tab, and nowhere else. The centre's grid goes to the bird's brain only.
 *
 * Since 22 December 2026 (B1) the fovea goes wherever the eye looks, also where the camera does
 * not see: the squares of it the picture does not reach are handed on as `NO_LIGHT`.
 *
 * `lightLevels`, `foveaLevels`, `centreLevels`, `centreRegion`, `squaresInside` and `insidePart` are pure (testable); `Eye` owns the camera.
 */
import { CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN, NO_LIGHT, foveaWindow } from '../../core/neuro/retina';
import type { Command } from '../../core/types';

type SeeCommand = Extract<Command, { type: 'see' }>;

/** Each square of the grid is averaged from FINE x FINE samples of the picture. */
export const FINE = 4;
export const SAMPLE_W = EYE_COLS * FINE;
export const SAMPLE_H = EYE_ROWS * FINE;

/** sRGB value 0..255 to linear light 0..1. */
const LINEAR = new Float64Array(256);
for (let v = 0; v < 256; v++) {
  const c = v / 255;
  LINEAR[v] = c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
}

/**
 * Mean light level (linear, 0 dark .. 1 full) of every square of the grid, row by row, from the
 * RGBA samples of a picture `SAMPLE_W` wide and `SAMPLE_H` high. The picture is mirrored: the
 * camera looks out of the screen, so what it has on its left is in front of the right part of
 * the screen. Rounded to 0.001.
 */
export function lightLevels(rgba: ArrayLike<number>): number[] {
  const out: number[] = [];
  for (let row = 0; row < EYE_ROWS; row++) {
    for (let col = 0; col < EYE_COLS; col++) {
      const from = EYE_COLS - 1 - col;
      let sum = 0;
      for (let y = row * FINE; y < (row + 1) * FINE; y++) {
        for (let x = from * FINE; x < (from + 1) * FINE; x++) {
          const i = (y * SAMPLE_W + x) * 4;
          sum += 0.2126 * (LINEAR[rgba[i] as number] as number) + 0.7152 * (LINEAR[rgba[i + 1] as number] as number) + 0.0722 * (LINEAR[rgba[i + 2] as number] as number);
        }
      }
      out.push(Math.round((1000 * sum) / (FINE * FINE)) / 1000);
    }
  }
  return out;
}

/** Each fine square of the fovea is averaged from FOVEA_FINE x FOVEA_FINE samples. */
export const FOVEA_FINE = 2;
export const FOVEA_W = FOVEA_COLS * FOVEA_FINE;
export const FOVEA_H = FOVEA_ROWS * FOVEA_FINE;

/**
 * The fovea from the RGBA samples of the middle of the picture (`FOVEA_W` x `FOVEA_H`, the
 * middle `FOVEA_SPAN` of its width and height): the light level of every fine square, row by
 * row, and the linear red, green and blue of every colour square (three per square). Mirrored
 * like `lightLevels`. Rounded to 0.001. `inside` (B1): which fine squares and which colour squares
 * the camera's picture reaches, row by row and unmirrored (`squaresInside`); the others are
 * `NO_LIGHT`. Without it every square counts as reached.
 */
export function foveaLevels(rgba: ArrayLike<number>, inside?: { fine: readonly boolean[]; colour: readonly boolean[] }): { fovea: number[]; colour: number[] } {
  const fovea: number[] = [];
  for (let row = 0; row < FOVEA_ROWS; row++) {
    for (let col = 0; col < FOVEA_COLS; col++) {
      const from = FOVEA_COLS - 1 - col;
      if (inside && !inside.fine[row * FOVEA_COLS + from]) {
        fovea.push(NO_LIGHT);
        continue;
      }
      let sum = 0;
      for (let y = row * FOVEA_FINE; y < (row + 1) * FOVEA_FINE; y++) {
        for (let x = from * FOVEA_FINE; x < (from + 1) * FOVEA_FINE; x++) {
          const i = (y * FOVEA_W + x) * 4;
          sum += 0.2126 * (LINEAR[rgba[i] as number] as number) + 0.7152 * (LINEAR[rgba[i + 1] as number] as number) + 0.0722 * (LINEAR[rgba[i + 2] as number] as number);
        }
      }
      fovea.push(Math.round((1000 * sum) / (FOVEA_FINE * FOVEA_FINE)) / 1000);
    }
  }
  const cw = FOVEA_W / COLOUR_COLS;
  const ch = FOVEA_H / COLOUR_ROWS;
  const colour: number[] = [];
  for (let row = 0; row < COLOUR_ROWS; row++) {
    for (let col = 0; col < COLOUR_COLS; col++) {
      const from = COLOUR_COLS - 1 - col;
      if (inside && !inside.colour[row * COLOUR_COLS + from]) {
        colour.push(NO_LIGHT, NO_LIGHT, NO_LIGHT);
        continue;
      }
      const sum = [0, 0, 0];
      let n = 0;
      for (let y = Math.floor(row * ch); y < Math.floor((row + 1) * ch); y++) {
        for (let x = Math.floor(from * cw); x < Math.floor((from + 1) * cw); x++) {
          const i = (y * FOVEA_W + x) * 4;
          for (let k = 0; k < 3; k++) sum[k] = (sum[k] as number) + (LINEAR[rgba[i + k] as number] as number);
          n += 1;
        }
      }
      for (let k = 0; k < 3; k++) colour.push(Math.round((1000 * (sum[k] as number)) / Math.max(1, n)) / 1000);
    }
  }
  return { fovea, colour };
}

/** Each square of the centre of the fovea is averaged from CENTRE_FINE x CENTRE_FINE samples. */
export const CENTRE_FINE = 2;
export const CENTRE_W = CENTRE_COLS * CENTRE_FINE;
export const CENTRE_H = CENTRE_ROWS * CENTRE_FINE;

/**
 * The centre of the fovea from the RGBA samples of its part of the picture (`CENTRE_W` x
 * `CENTRE_H`): the light level of every square, row by row, mirrored like `lightLevels`. Rounded
 * to 0.001. `inside` (B1): which squares the picture reaches, row by row and unmirrored; the
 * others are `NO_LIGHT`.
 */
export function centreLevels(rgba: ArrayLike<number>, inside?: readonly boolean[]): number[] {
  const out: number[] = [];
  for (let row = 0; row < CENTRE_ROWS; row++) {
    for (let col = 0; col < CENTRE_COLS; col++) {
      const from = CENTRE_COLS - 1 - col;
      if (inside && !inside[row * CENTRE_COLS + from]) {
        out.push(NO_LIGHT);
        continue;
      }
      let sum = 0;
      for (let y = row * CENTRE_FINE; y < (row + 1) * CENTRE_FINE; y++) {
        for (let x = from * CENTRE_FINE; x < (from + 1) * CENTRE_FINE; x++) {
          const i = (y * CENTRE_W + x) * 4;
          sum += 0.2126 * (LINEAR[rgba[i] as number] as number) + 0.7152 * (LINEAR[rgba[i + 1] as number] as number) + 0.0722 * (LINEAR[rgba[i + 2] as number] as number);
        }
      }
      out.push(Math.round((1000 * sum) / (CENTRE_FINE * CENTRE_FINE)) / 1000);
    }
  }
  return out;
}

/**
 * Where the centre lies in a picture `w` x `h` whose fovea's top left corner is at (`fx`, `fy`):
 * `CENTRE_SPAN` of the width wide, its squares square, around the fovea's middle. Unmirrored
 * picture pixels, as `drawImage` takes them. Not moved into the picture (B1, 22 December 2026): it
 * goes where the fovea goes, and its squares the picture does not reach get no light.
 */
export function centreRegion(w: number, h: number, fx: number, fy: number): { x: number; y: number; w: number; h: number } {
  const cw = w * CENTRE_SPAN;
  const ch = (cw * CENTRE_ROWS) / CENTRE_COLS;
  const mx = fx + (w * FOVEA_SPAN) / 2;
  const my = fy + (h * FOVEA_SPAN) / 2;
  return { x: mx - cw / 2, y: my - ch / 2, w: cw, h: ch };
}

/**
 * Which squares of a grid `cols` x `rows` laid over the part (`x`, `y`, `pw`, `ph`) of a picture
 * `w` x `h` lie wholly inside the picture (B1): row by row, unmirrored, as the picture's pixels. A
 * square only partly inside counts as outside: what it would average is part picture, part nothing.
 */
export function squaresInside(w: number, h: number, x: number, y: number, pw: number, ph: number, cols: number, rows: number): boolean[] {
  const eps = 1e-9 * Math.max(w, h);
  const out: boolean[] = [];
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const x0 = x + (pw * c) / cols;
      const x1 = x + (pw * (c + 1)) / cols;
      const y0 = y + (ph * r) / rows;
      const y1 = y + (ph * (r + 1)) / rows;
      out.push(x0 >= -eps && y0 >= -eps && x1 <= w + eps && y1 <= h + eps);
    }
  }
  return out;
}

/**
 * The part of (`x`, `y`, `pw`, `ph`) that lies inside a picture `w` x `h`, and where it lands on a
 * canvas `dw` x `dh` the whole part is drawn onto: `whole` when all of it is inside, null when none
 * is (B1).
 */
export function insidePart(w: number, h: number, x: number, y: number, pw: number, ph: number, dw: number, dh: number): { whole: boolean; sx: number; sy: number; sw: number; sh: number; dx: number; dy: number; dw: number; dh: number } | null {
  const sx = Math.max(0, x);
  const sy = Math.max(0, y);
  const ex = Math.min(w, x + pw);
  const ey = Math.min(h, y + ph);
  if (ex <= sx || ey <= sy) return null;
  const whole = sx === x && sy === y && ex === x + pw && ey === y + ph;
  return { whole, sx, sy, sw: ex - sx, sh: ey - sy, dx: ((sx - x) / pw) * dw, dy: ((sy - y) / ph) * dh, dw: ((ex - sx) / pw) * dw, dh: ((ey - sy) / ph) * dh };
}

/**
 * The part of a camera picture `w` x `h` the eye uses: the whole of a 4:3 picture, the middle 4:3
 * of a wider one (GÖZ-2a, 22 December 2026). The camera is asked for 640 x 480; should it deliver a
 * wider picture, the eye keeps to the middle 4:3, so every grid's geometry (retina.ts) stays that of a
 * 4:3 picture. A taller picture keeps its middle 4:3 rows. Picture pixels, unmirrored.
 */
export function pictureFrame(w: number, h: number): { x: number; y: number; w: number; h: number } {
  if (!(w > 0) || !(h > 0)) return { x: 0, y: 0, w: Math.max(0, w), h: Math.max(0, h) };
  if (w * 3 > h * 4) {
    const fw = (h * 4) / 3;
    return { x: (w - fw) / 2, y: 0, w: fw, h };
  }
  const fh = (w * 3) / 4;
  return { x: 0, y: (h - fh) / 2, w, h: fh };
}

/**
 * One line of what the camera says it delivers and what it could (GÖZ-2a): its settings (size,
 * aspect, frames per second, whether the browser cropped and scaled) and its capabilities (largest
 * size, aspect range, frames per second, resize modes). Numbers only; pure. It tells whether the
 * 640 x 480 picture is a 4:3 sensor's or the cropped middle of a 16:9 one, which decides whether
 * `eye.camera.hfovDeg` or `eye.camera.vfovDeg` is wrong (vision note §18.5).
 */
export function cameraReport(settings: Record<string, unknown> | undefined, caps: Record<string, unknown> | undefined): string {
  const num = (v: unknown): string => (typeof v === 'number' && Number.isFinite(v) ? String(Math.round(v * 1000) / 1000) : '?');
  const range = (v: unknown): string => (v && typeof v === 'object' ? `${num((v as { min?: unknown }).min)}-${num((v as { max?: unknown }).max)}` : '?');
  const list = (v: unknown): string => (Array.isArray(v) ? v.map(String).join('/') : typeof v === 'string' ? v : '?');
  const st = settings ?? {};
  const cp = caps ?? {};
  return `settings ${num(st.width)}x${num(st.height)}, aspect ${num(st.aspectRatio)}, ${num(st.frameRate)} frames/s, resize ${list(st.resizeMode)}; capabilities width ${range(cp.width)}, height ${range(cp.height)}, aspect ${range(cp.aspectRatio)}, frames/s ${range(cp.frameRate)}, resize ${list(cp.resizeMode)}`;
}

/** The eye looks this often. */
const LOOK_MS = 100;
const LOOK_MIN_S = 0.02;
const LOOK_MAX_S = 0.5;
/** A camera that has shown no new picture for this long counts as lost. */
const STALL_MS = 4000;
/** After losing the camera (or finding none that works) the eye tries again this much later. */
const RETRY_MS = 15000;

type PictureReader = ReadableStreamDefaultReader<VideoFrame>;
/** Chromium's reader of a camera track's pictures (not in the TypeScript DOM library). */
type TrackProcessor = new (init: { track: MediaStreamTrack; maxBufferSize?: number }) => { readable: ReadableStream<VideoFrame> };

/** The next picture of the camera, or null if none comes within `ms` (or the camera ended). */
async function pictureWithin(reader: PictureReader, ms: number): Promise<VideoFrame | null> {
  let timer = 0;
  const late = new Promise<null>((resolve) => {
    timer = window.setTimeout(() => resolve(null), ms);
  });
  const next = reader.read().then((r) => (r.done ? null : r.value));
  const got = await Promise.race([next, late]).catch(() => null);
  window.clearTimeout(timer);
  // A picture that arrives after the wait was given up must still be released.
  if (got === null) void next.then((f) => f?.close()).catch(() => undefined);
  return got;
}

/**
 * The cameras whose name contains `name` (case does not matter), in the order the system lists
 * them: their device ids. Pure.
 */
export function camerasNamed(devices: ReadonlyArray<{ kind: string; label: string; deviceId: string }>, name: string): string[] {
  const want = name.trim().toLowerCase();
  if (want === '') return [];
  return devices.filter((d) => d.kind === 'videoinput' && d.deviceId !== '' && d.label.toLowerCase().includes(want)).map((d) => d.deviceId);
}

export interface EyeHost {
  see(cmd: SeeCommand): void;
  /** The camera started or stopped delivering pictures. */
  live(on: boolean): void;
  log(msg: string): void;
}

export class Eye {
  /** Where the fovea lies in the picture (retina.ts `foveaAim`): from the middle, x + toward the screen's right, y + up; beyond -1..1 its window leaves the picture (B1). */
  private aimAt = { x: 0, y: 0 };

  /** The fovea goes where the head points (set with every snapshot), also where the camera does not see (B1: not clamped). */
  aim(at: { x: number; y: number }): void {
    if (Number.isFinite(at.x) && Number.isFinite(at.y)) this.aimAt = { x: at.x, y: at.y };
  }

  private stream: MediaStream | null = null;
  private reader: PictureReader | null = null;
  private retry: number | null = null;
  private wanted = false;
  /** Part of the name of the one camera that may be the eye; '' = no choice was made. */
  private name = '';
  /** Bumped with every open and close, so a slow open that was overtaken gives up. */
  private attempt = 0;

  constructor(private readonly host: EyeHost) {}

  /**
   * Opens or closes the eye; `name` chooses the camera (see `UiSettings.cameraName`). Opening can
   * fail (no camera, access denied, camera taken): the bird then does not see.
   */
  async set(on: boolean, name = ''): Promise<void> {
    const chosen = name.trim();
    if (on === this.wanted && chosen === this.name) return;
    const reopen = on && this.wanted;
    this.wanted = on;
    this.name = chosen;
    if (!on) {
      this.close();
      return;
    }
    // Another camera was chosen while the eye was open: let go of the one in use first.
    if (reopen) this.close();
    await this.open();
  }

  /**
   * With a chosen camera: that one and no other, so the eye stays on the same device however
   * the system orders its cameras, and never wanders to another one by itself. Without a
   * choice: the system's own camera first, then every other camera in turn.
   */
  private async open(): Promise<void> {
    const attempt = ++this.attempt;
    const tried: string[] = [];
    const used = new Set<string>();
    let result: 'ok' | 'failed' | 'gone' = 'failed';
    if (this.name !== '') {
      const ids = await this.chosenCameras();
      if (attempt !== this.attempt || !this.wanted) return;
      if (ids.length === 0) tried.push(`the system lists no camera named "${this.name}"`);
      for (const id of ids) {
        result = await this.tryCamera(id, attempt, tried, used);
        if (result !== 'failed') break;
      }
    } else {
      result = await this.tryCamera(null, attempt, tried, used);
      if (result === 'failed') {
        // The other cameras, in the order the system lists them.
        for (const d of await this.cameras()) {
          if (used.has(d.deviceId) || d.deviceId === 'default' || d.deviceId === '') continue;
          result = await this.tryCamera(d.deviceId, attempt, tried, used);
          if (result !== 'failed') break;
        }
      }
    }
    if (result !== 'failed' || attempt !== this.attempt || !this.wanted) return;
    const which = this.name !== '' ? `the chosen camera "${this.name}" delivers no pictures; no other camera is used` : 'no camera delivers pictures';
    this.host.log(`eye: ${which} (${tried.join('; ') || 'none found'}); trying again in ${RETRY_MS / 1000} s`);
    this.host.live(false);
    this.retry = window.setTimeout(() => {
      this.retry = null;
      if (this.wanted) void this.open();
    }, RETRY_MS);
  }

  /** The cameras the system lists (empty if it gives no list). */
  private async cameras(): Promise<MediaDeviceInfo[]> {
    try {
      return (await navigator.mediaDevices.enumerateDevices()).filter((d) => d.kind === 'videoinput');
    } catch {
      return [];
    }
  }

  /** The device ids of the chosen camera. */
  private async chosenCameras(): Promise<string[]> {
    const all = await this.cameras();
    if (all.length > 0 && all.every((d) => d.label === '')) this.host.log('eye: the system hides the names of its cameras; the chosen camera cannot be found');
    return camerasNamed(all, this.name);
  }

  /** One camera (`null`: the system's own). 'gone': the eye was closed or reopened meanwhile. */
  private async tryCamera(id: string | null, attempt: number, tried: string[], used: Set<string>): Promise<'ok' | 'failed' | 'gone'> {
    let stream: MediaStream;
    try {
      stream = await navigator.mediaDevices.getUserMedia({
        audio: false,
        // 640 x 480: the centre of the fovea (a quarter of the width) then still has more than two camera pixels per sample.
        // A wider picture than 4:3 is used by its middle 4:3 (`pictureFrame`, GÖZ-2a).
        video: { ...(id === null ? {} : { deviceId: { exact: id } }), width: { ideal: 640 }, height: { ideal: 480 }, frameRate: { ideal: 15 } },
      });
    } catch (err) {
      tried.push(`${id === null ? 'the default camera' : this.name !== '' ? 'the chosen camera' : 'another camera'}: ${err instanceof Error ? err.name : String(err)}`);
      return attempt === this.attempt && this.wanted ? 'failed' : 'gone';
    }
    const track = stream.getVideoTracks()[0];
    const label = track?.label ?? '?';
    const usedId = track?.getSettings().deviceId;
    if (usedId) used.add(usedId);
    if (attempt !== this.attempt || !this.wanted) {
      for (const t of stream.getTracks()) t.stop();
      return 'gone';
    }
    if (await this.watch(stream, attempt)) {
      // What the camera actually gives (it may differ from what was asked for).
      const got = track?.getSettings();
      const size = got && got.width && got.height ? `, ${got.width}x${got.height}${got.frameRate ? ` at ${Math.round(got.frameRate)} frames/s` : ''}` : '';
      this.host.log(`eye: camera delivering pictures: "${label}"${size}${this.name !== '' ? ` (chosen by name "${this.name}")` : ''}${tried.length > 0 ? ` (after ${tried.join('; ')})` : ''}`);
      let caps: Record<string, unknown> | undefined;
      try {
        caps = track?.getCapabilities?.() as Record<string, unknown> | undefined;
      } catch {
        caps = undefined;
      }
      this.host.log(`eye: camera ${cameraReport(got as Record<string, unknown> | undefined, caps)}`);
      return 'ok';
    }
    if (attempt !== this.attempt || !this.wanted) return 'gone';
    tried.push(`"${label}": no picture arrived`);
    return 'failed';
  }

  /** Starts looking through `stream`; false (and the stream is closed) if no picture arrives. */
  private async watch(stream: MediaStream, attempt: number): Promise<boolean> {
    const stop = (): void => {
      for (const t of stream.getTracks()) t.stop();
    };
    const track = stream.getVideoTracks()[0];
    const Processor = (globalThis as { MediaStreamTrackProcessor?: TrackProcessor }).MediaStreamTrackProcessor;
    // One small canvas, never attached to the page and overwritten with every look: the picture is shown nowhere.
    const canvas = document.createElement('canvas');
    canvas.width = SAMPLE_W;
    canvas.height = SAMPLE_H;
    const ctx = canvas.getContext('2d', { willReadFrequently: true });
    // The middle of the picture, finer and in colour (the fovea): a second canvas of the same kind.
    const fineCanvas = document.createElement('canvas');
    fineCanvas.width = FOVEA_W;
    fineCanvas.height = FOVEA_H;
    const fine = fineCanvas.getContext('2d', { willReadFrequently: true });
    if (fine) {
      fine.imageSmoothingEnabled = true;
      fine.imageSmoothingQuality = 'medium';
    }
    // The centre of the fovea, finer still: a third canvas of the same kind.
    const centreCanvas = document.createElement('canvas');
    centreCanvas.width = CENTRE_W;
    centreCanvas.height = CENTRE_H;
    const centre = centreCanvas.getContext('2d', { willReadFrequently: true });
    if (centre) {
      centre.imageSmoothingEnabled = true;
      centre.imageSmoothingQuality = 'medium';
    }
    if (!track || !Processor || !ctx) {
      stop();
      return false;
    }
    ctx.imageSmoothingEnabled = true;
    ctx.imageSmoothingQuality = 'medium';
    // The pictures are read straight from the camera's track, newest first; older ones are dropped.
    const reader = new Processor({ track, maxBufferSize: 1 }).readable.getReader();
    // A camera that opens but shows nothing (taken by another program) is no eye.
    const first = await pictureWithin(reader, STALL_MS);
    if (attempt !== this.attempt || !this.wanted || !first) {
      first?.close();
      void reader.cancel().catch(() => undefined);
      stop();
      return false;
    }
    this.stream = stream;
    this.reader = reader;
    track.addEventListener('ended', () => {
      if (attempt === this.attempt) this.lost('camera track ended');
    });
    this.host.live(true);
    void this.look(reader, first, ctx, fine, centre, attempt);
    return true;
  }

  /** Looks at the newest picture every `LOOK_MS` for as long as this camera delivers. */
  private async look(reader: PictureReader, first: VideoFrame, ctx: CanvasRenderingContext2D, fine: CanvasRenderingContext2D | null, centre: CanvasRenderingContext2D | null, attempt: number): Promise<void> {
    let picture: VideoFrame | null = first;
    let last = performance.now() - LOOK_MS;
    while (picture) {
      const now = performance.now();
      if (now - last >= LOOK_MS - 8) {
        const dtS = Math.min(LOOK_MAX_S, Math.max(LOOK_MIN_S, (now - last) / 1000));
        last = now;
        try {
          // The whole picture, squeezed onto the few samples the grid is averaged from.
          const frame = pictureFrame(picture.displayWidth, picture.displayHeight);
          ctx.drawImage(picture, frame.x, frame.y, frame.w, frame.h, 0, 0, SAMPLE_W, SAMPLE_H);
          const cells = lightLevels(ctx.getImageData(0, 0, SAMPLE_W, SAMPLE_H).data);
          let middle: { fovea: number[]; colour: number[] } | null = null;
          let mid: number[] | null = null;
          let aim: number[] | null = null;
          if (fine) {
            // The 4:3 part: its own width and height, and where it lies in the picture.
            const w = frame.w;
            const h = frame.h;
            const ox = frame.x;
            const oy = frame.y;
            // Where the head points (`aim`); the picture is not yet mirrored here, so right on the screen is left in it.
            const win = foveaWindow(this.aimAt);
            const fx = w * win.x;
            const fy = h * win.y;
            // The brain is told where the fovea was (the copy of the head's movement, T1).
            aim = [this.aimAt.x, this.aimAt.y];
            // B1: the window is where the eye looks; only the squares the picture reaches get light.
            const part = insidePart(w, h, fx, fy, w * FOVEA_SPAN, h * FOVEA_SPAN, FOVEA_W, FOVEA_H);
            if (part?.whole) {
              fine.drawImage(picture, ox + fx, oy + fy, w * FOVEA_SPAN, h * FOVEA_SPAN, 0, 0, FOVEA_W, FOVEA_H);
              middle = foveaLevels(fine.getImageData(0, 0, FOVEA_W, FOVEA_H).data);
            } else {
              fine.clearRect(0, 0, FOVEA_W, FOVEA_H);
              if (part) fine.drawImage(picture, ox + part.sx, oy + part.sy, part.sw, part.sh, part.dx, part.dy, part.dw, part.dh);
              middle = foveaLevels(fine.getImageData(0, 0, FOVEA_W, FOVEA_H).data, {
                fine: squaresInside(w, h, fx, fy, w * FOVEA_SPAN, h * FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS),
                colour: squaresInside(w, h, fx, fy, w * FOVEA_SPAN, h * FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS),
              });
            }
            if (centre) {
              const r = centreRegion(w, h, fx, fy);
              const cpart = insidePart(w, h, r.x, r.y, r.w, r.h, CENTRE_W, CENTRE_H);
              if (cpart?.whole) {
                centre.drawImage(picture, ox + r.x, oy + r.y, r.w, r.h, 0, 0, CENTRE_W, CENTRE_H);
                mid = centreLevels(centre.getImageData(0, 0, CENTRE_W, CENTRE_H).data);
              } else {
                centre.clearRect(0, 0, CENTRE_W, CENTRE_H);
                if (cpart) centre.drawImage(picture, ox + cpart.sx, oy + cpart.sy, cpart.sw, cpart.sh, cpart.dx, cpart.dy, cpart.dw, cpart.dh);
                mid = centreLevels(centre.getImageData(0, 0, CENTRE_W, CENTRE_H).data, squaresInside(w, h, r.x, r.y, r.w, r.h, CENTRE_COLS, CENTRE_ROWS));
              }
            }
          }
          this.host.see({ type: 'see', frames: [{ dtS, cells, ...(middle ?? {}), ...(mid ? { centre: mid } : {}), ...(aim ? { aim } : {}) }] });
        } catch {
          // a picture that cannot be drawn is skipped
        }
      }
      picture.close();
      picture = await pictureWithin(reader, STALL_MS);
      if (attempt !== this.attempt) {
        picture?.close();
        return;
      }
    }
    this.lost('camera stopped delivering pictures');
  }

  /** The camera went away while the bird should see: close, and look for a camera again later. */
  private lost(reason: string): void {
    if (!this.wanted) return;
    this.host.log(`eye: ${reason}; trying again in ${RETRY_MS / 1000} s`);
    this.shut();
    this.host.live(false);
    this.retry = window.setTimeout(() => {
      this.retry = null;
      if (this.wanted) void this.open();
    }, RETRY_MS);
  }

  private shut(): void {
    this.attempt += 1;
    if (this.retry !== null) window.clearTimeout(this.retry);
    this.retry = null;
    // Ends a read that is still waiting, too.
    if (this.reader) void this.reader.cancel().catch(() => undefined);
    this.reader = null;
    if (this.stream) for (const t of this.stream.getTracks()) t.stop();
    this.stream = null;
  }

  private close(): void {
    this.shut();
    this.host.live(false);
  }
}
