/**
 * "İzle" tab: watching the bird, nothing else. Its age, health, hunger and state of mind, and
 * what reaches its senses this moment and how the first cells of each sense answer: the light
 * of every square of the camera's view and of its surroundings on the screen, the level of
 * every frequency band at the ear, and the firing of the retina, the tectum, the auditory nerve
 * and field L. Then what its circuits are busy with: where the head turned, which drive leads,
 * which place won.
 *
 * Read only: this tab sends no command and has no control. It reads the snapshot and draws.
 */
import { FOVEA_SPAN, foveaAim, foveaWindow, lit } from '../../../core/neuro/retina';
import type { NeighbourViewShown } from '../../../shared/ipc';
import type { Perception, Snapshot, VitalRow } from '../../../core/types';
import type { PanelContext, TabView } from '../context';
import { h, meter, section, setText, uid } from '../dom';
import { formatAge, stageLabel } from '../format';

/** Pixel size of one square of the camera grid as drawn. */
const SQUARE = 20;
/** A cell group firing at least this often (Hz) is drawn at full strength; higher rates raise the scale. */
const FULL_HZ_MIN = 20;
/** The quietest band level drawn (dB); the ear's levels lie below 0. */
const FLOOR_DB = -100;

function vital(s: Snapshot, key: string): VitalRow | undefined {
  return s.vitals.find((r) => r.key === key);
}

function num(s: Snapshot, key: string): number {
  const v = vital(s, key)?.value;
  return typeof v === 'number' && Number.isFinite(v) ? v : 0;
}

function text(s: Snapshot, key: string): string {
  const v = vital(s, key)?.value;
  return v === undefined ? '' : String(v);
}

/** A canvas drawn at the screen's pixel density, `w` × `h` CSS pixels. */
function canvas(w: number, hgt: number, label: string): { el: HTMLCanvasElement; g: CanvasRenderingContext2D | null } {
  const el = h('canvas', { width: w, height: hgt, role: 'img', 'aria-label': label, class: 'watch-canvas' });
  const ratio = Math.max(1, Math.round(window.devicePixelRatio || 1));
  el.width = w * ratio;
  el.height = hgt * ratio;
  el.style.width = `${w}px`;
  el.style.height = `${hgt}px`;
  const g = el.getContext('2d');
  g?.scale(ratio, ratio);
  return { el, g };
}

function cssVar(name: string, fallback: string): string {
  const v = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  return v || fallback;
}

/** The scale of a set of firing rates: the highest of them, never below FULL_HZ_MIN. */
function scaleOf(...sets: number[][]): number {
  let m = FULL_HZ_MIN;
  for (const a of sets) for (const v of a) if (v > m) m = v;
  return m;
}

function hz(v: number): string {
  return v >= 10 ? `${Math.round(v)}` : v.toFixed(1).replace('.', ',');
}

function freq(f: number): string {
  return f >= 1000 ? `${(f / 1000).toFixed(f >= 10000 ? 0 : 1).replace('.', ',')} kHz` : `${Math.round(f)} Hz`;
}

/** A labelled meter row: label, bar, value. */
function bar(label: string, hint: string): { el: HTMLElement; set(frac: number, value: string): void } {
  const id = uid('w');
  const m = meter(id);
  const value = h('span', { class: 'watch-value num' });
  const el = h('div', { class: 'watch-bar', title: hint }, h('span', { id, class: 'watch-label' }, label), m.el, value);
  return {
    el,
    set(frac, v) {
      m.set(frac, v);
      setText(value, v);
    },
  };
}

export function createIzleTab(ctx: PanelContext): TabView {
  /* ---- who it is, how it is ---- */
  const who = {
    age: h('dd', { class: 'num' }),
    stage: h('dd', {}),
    doing: h('dd', {}),
    awake: h('dd', {}),
  };
  const summary = h(
    'dl',
    { class: 'summary' },
    h('div', {}, h('dt', {}, 'Yaş'), who.age),
    h('div', {}, h('dt', {}, 'Yaşam evresi'), who.stage),
    h('div', {}, h('dt', {}, 'Şu an yaptığı'), who.doing),
    h('div', {}, h('dt', {}, 'Uyku'), who.awake),
  );

  const rows = {
    health: bar('Sağlık', 'Beden modelinin genel sağlık göstergesi: beslenme, su dengesi, ortam temizliği, uyku, stres ve diyetin en zayıfı belirler.'),
    nutrition: bar('Beslenme', 'Sağlığın beslenme payı.'),
    hydration: bar('Su dengesi', 'Sağlığın su dengesi payı.'),
    sleepH: bar('Uyku düzeni', 'Sağlığın uyku payı.'),
    hygiene: bar('Ortam temizliği', 'Sağlığın ortam temizliği payı.'),
    condition: bar('Vücut kondisyonu', 'Vücut kondisyon puanı (1 çok zayıf, 3 ideal, 5 şişman).'),
    hunger: bar('Açlık', 'Beden modelinin açlık düzeyi (0 tok, 1 çok aç).'),
    thirst: bar('Susuzluk', 'Beden modelinin susuzluk düzeyi.'),
    satiety: bar('Tokluk', 'Kursak ve midenin doluluğundan gelen tokluk.'),
    stress: bar('Stres', 'Beden modelinin stres düzeyi.'),
    arousal: bar('Uyarılma', 'Uyarılma çekirdeğinin (sinir hücreleri) saldığı taşıyıcının düzeyi: yükselince kuş durup dinler.'),
    curiosity: bar('Merak', 'Merak dürtüsü.'),
    social: bar('Yalnızlık', 'Sosyal ihtiyaç: arkadaşlık arayışı.'),
    sleepy: bar('Uyku eğilimi', 'Uykuya ne kadar yakın olduğu.'),
    fatigue: bar('Kas yorgunluğu', 'Uçuş ve hareketten kalan yorgunluk.'),
    trust: bar('Güven', 'Kalıcı güven: insanlara zamanla alışması.'),
  };
  const body = h(
    'div',
    { class: 'watch-cols' },
    h('div', {}, h('h3', { class: 'watch-h' }, 'Sağlık'), rows.health.el, rows.nutrition.el, rows.hydration.el, rows.sleepH.el, rows.hygiene.el, rows.condition.el),
    h('div', {}, h('h3', { class: 'watch-h' }, 'Açlık ve susuzluk'), rows.hunger.el, rows.thirst.el, rows.satiety.el),
    h('div', {}, h('h3', { class: 'watch-h' }, 'Ruh hali'), rows.stress.el, rows.arousal.el, rows.curiosity.el, rows.social.el, rows.sleepy.el, rows.fatigue.el, rows.trust.el),
  );

  /* ---- sight ---- */
  let eye: { cols: number; rows: number } = { cols: 12, rows: 9 };
  const W = eye.cols * SQUARE;
  const H = eye.rows * SQUARE;
  const light = canvas(W, H, 'Gözüne gelen ışık, kare kare');
  const change = canvas(W, H, 'Retinanın ateşlemesi: aydınlanan ve kararan kareler');
  const tectum = canvas(W, H, 'Tektumun ateşlemesi: görüntüde dikkati çeken yer');
  const near = canvas(170, 170, 'Ekrandaki çevresi, başının çevresindeki yönlere göre');
  const eyeState = h('p', { class: 'hint' });
  const sightScale = h('p', { class: 'hint num' });
  /* the finer eye: fovea, colour, edges, motion, shape memory (11 December 2026) */
  const FW = 240;
  const FH = 180;
  const foveaC = canvas(FW, FH, 'Foveaya gelen ışık: görüntünün ortası, ince ızgara');
  const colourC = canvas(FW, FH, 'Foveadaki renkler');
  const edgeC = canvas(FW, FH, 'Kenar hücreleri: foveada hangi yönde kenar görüyor');
  const motionC = canvas(W, H, 'Hareket yönü hücreleri: görüntüde ne hangi yöne kayıyor');
  const memoryC = canvas(FW, FH, 'Şekil belleği hücreleri');
  const memoryText = h('p', { class: 'hint num' });
  const finer = h(
    'div',
    { class: 'watch-figs' },
    h('figure', {}, foveaC.el, h('figcaption', {}, 'Fovea: başının baktığı yer, keskin (24 × 18; soldaki ışık resminde turuncu çerçeve)')),
    h('figure', {}, colourC.el, h('figcaption', {}, 'Renk hücrelerinin gördüğü renkler (morötesi yok: kamera görmez)')),
    h('figure', {}, edgeC.el, h('figcaption', {}, 'Kenar hücreleri: çizgiler, ateşleyen yönelimler')),
    h('figure', {}, motionC.el, h('figcaption', {}, 'Hareket hücreleri: oklar, kayma yönü')),
    h('figure', {}, memoryC.el, h('figcaption', {}, 'Şekil belleği: 300 hücre, ateşleyenler parlak')),
  );
  /* the neighbour's drawn surfaces as its eye sees them (P3D1, 11 December 2026) */
  const NV_PX = 6;
  const neighbourC = canvas(72 * NV_PX, 24 * NV_PX, 'Komşu kuşun gerçek 3B yüzeyleri, bu kuşun başından bakınca');
  const neighbourText = h('p', { class: 'hint' }, 'Komşu kuşun 3B yüzeyleri henüz gelmedi.');
  const drawNeighbour = (v: NeighbourViewShown | null): void => {
    const g = neighbourC.g;
    if (!g) return;
    g.fillStyle = '#101418';
    g.fillRect(0, 0, 72 * NV_PX, 24 * NV_PX);
    if (!v) {
      setText(neighbourText, 'Komşu kuşun 3B yüzeyleri şu an gelmiyor (program kapalı, kamera izni kapalı ya da dosya eski).');
      return;
    }
    for (let q = 0; q < v.cols * v.rows; q++) {
      const grp = v.group[q] ?? 0;
      if (grp === 0) continue;
      const own = grp > 8;
      const r = v.rgb[3 * q] ?? 0;
      const gg = v.rgb[3 * q + 1] ?? 0;
      const b = v.rgb[3 * q + 2] ?? 0;
      // Its own branch and bowls are drawn dimmer: they only hide what is behind them.
      g.fillStyle = own ? `rgb(${r >> 1},${gg >> 1},${b >> 1})` : `rgb(${r},${gg},${b})`;
      g.fillRect((q % v.cols) * NV_PX, Math.floor(q / v.cols) * NV_PX, NV_PX, NV_PX);
    }
    setText(neighbourText, v.pixels > 0 ? `Komşu kuşun bedeni ${v.pixels} kare kaplıyor (bir kare 5° × 5°). Soldan sağa başının çevresinde bütün yönler, ortadaki satırlar ekranın düzlemi.` : 'Komşu kuşun bedeni şu an görünmüyor: başka bir yüzeyin arkasında.');
  };
  ctx.bridge.onNeighbourView?.(drawNeighbour);
  const neighbourFig = h('figure', { class: 'watch-wide' }, neighbourC.el, h('figcaption', {}, 'Komşu kuşun gerçek 3B yüzeyleri, bu kuşun başından bakınca. Önde olan arkadakini gizler; kendi dalı ve kapları soluk.'));
  const birdSeen = h('p', {});
  const sight = h(
    'div',
    { class: 'watch-figs' },
    h('figure', {}, light.el, h('figcaption', {}, 'Gözüne gelen ışık')),
    h('figure', {}, change.el, h('figcaption', {}, 'Retina: aydınlanan (sarı), kararan (mavi)')),
    h('figure', {}, tectum.el, h('figcaption', {}, 'Tektum: görüntüde değişen yer')),
    h('figure', {}, near.el, h('figcaption', {}, 'Ekrandaki çevresi (başının çevresi)')),
  );

  /* ---- hearing ---- */
  const SW = 4 * SQUARE * 6;
  const SH = 150;
  const spectrum = canvas(SW, SH, 'Kulağa gelen ses, frekans bandı bandı, ve işitme hücrelerinin ateşlemesi');
  const earState = h('p', { class: 'hint' });
  const loudest = h('p', { class: 'hint num' });

  /* ---- what it is busy with ---- */
  const gaze = h('dd', {});
  const leader = h('dd', {});
  const place = h('dd', {});
  const attention = h(
    'dl',
    { class: 'summary' },
    h('div', {}, h('dt', {}, 'Başını son çevirdiği yön'), gaze),
    h('div', {}, h('dt', {}, 'Karar devresinde öne geçen'), leader),
    h('div', {}, h('dt', {}, 'Yer devresinin son seçtiği yer'), place),
  );
  const channelBox = h('div', {});
  const channelBars = new Map<string, ReturnType<typeof bar>>();

  const el = h(
    'div',
    { class: 'tab-body' },
    h(
      'p',
      { class: 'notice' },
      'Bu sekme yalnızca izler: hiçbir düğmesi yoktur, kuşa hiçbir şey göndermez. Işık ve ses, beynin aldığı kaba girdidir (kamera 12 × 9 kare, kulak 24 frekans bandı); kuşun zihnindeki resim değil, gözüne ve kulağına ulaşanın ızgarasıdır. Renkli kareler ve çizgiler o anda ateşleyen sinir hücreleridir. Sağlık, açlık ve stres beden modelinin hesabıdır, sinir hücresi değildir.',
    ),
    section('Nasıl', summary, body),
    section('Ne görüyor', eyeState, sight, birdSeen, sightScale, h('h3', { class: 'watch-h' }, 'Keskin görme, renk, kenar, hareket ve şekil belleği'), finer, memoryText, h('h3', { class: 'watch-h' }, 'Komşu kuşu nasıl görüyor'), neighbourFig, neighbourText),
    section('Ne duyuyor', earState, h('figure', { class: 'watch-wide' }, spectrum.el, h('figcaption', {}, 'Gri: kulağa gelen sesin düzeyi. Turuncu: işitme siniri. Yeşil: L alanı (sesteki değişime en çok o yanıt verir).')), loudest),
    section('Neyle ilgileniyor', attention, h('h3', { class: 'watch-h' }, 'Karar devresinin kanalları: son karar anında hangisi ne kadar ateşledi'), channelBox),
  );

  /* ---- drawing ---- */
  const drawGrid = (g: CanvasRenderingContext2D | null, values: (i: number) => string): void => {
    if (!g) return;
    for (let r = 0; r < eye.rows; r++) {
      for (let c = 0; c < eye.cols; c++) {
        g.fillStyle = values(r * eye.cols + c);
        g.fillRect(c * SQUARE, r * SQUARE, SQUARE, SQUARE);
      }
    }
  };
  const blank = (g: CanvasRenderingContext2D | null, w: number, hgt: number): void => {
    if (!g) return;
    g.fillStyle = cssVar('--surface-2', '#ddd');
    g.fillRect(0, 0, w, hgt);
  };

  const drawSight = (p: Perception, open: boolean): void => {
    eye = { cols: p.eyeCols, rows: p.eyeRows };
    if (p.light && open) {
      const lt = p.light;
      drawGrid(light.g, (i) => {
        const v = Math.round(255 * Math.max(0, Math.min(1, lt[i] ?? 0)));
        return `rgb(${v},${v},${v})`;
      });
    } else blank(light.g, W, H);
    const top = scaleOf(p.brighter, p.darker);
    drawGrid(change.g, (i) => {
      const b = Math.min(1, (p.brighter[i] ?? 0) / top);
      const d = Math.min(1, (p.darker[i] ?? 0) / top);
      const r = Math.round(20 + 235 * b);
      const gr = Math.round(20 + 160 * b + 90 * d);
      const bl = Math.round(20 + 235 * d);
      return `rgb(${r},${gr},${bl})`;
    });
    const tt = scaleOf(p.tectum);
    drawGrid(tectum.g, (i) => {
      const t = Math.min(1, (p.tectum[i] ?? 0) / tt);
      return `rgb(${Math.round(20 + 40 * t)},${Math.round(20 + 200 * t)},${Math.round(20 + 150 * t)})`;
    });
    // The surroundings: slice s spans the angles round the head from s/n of a turn (0 to the right, turning downwards on the screen).
    const g = near.g;
    if (g) {
      g.clearRect(0, 0, 170, 170);
      const n = p.nearLight.length;
      const nt = scaleOf(p.nearTectum, p.nearBrighter, p.nearDarker);
      const cx = 85;
      const cy = 85;
      for (let s = 0; s < n; s++) {
        const a0 = (s / n) * 2 * Math.PI;
        const a1 = ((s + 1) / n) * 2 * Math.PI;
        const lv = Math.max(0, Math.min(1, p.nearLight[s] ?? 0));
        const fire = Math.min(1, ((p.nearTectum[s] ?? 0) + (p.nearBrighter[s] ?? 0) + (p.nearDarker[s] ?? 0)) / nt);
        g.beginPath();
        g.moveTo(cx, cy);
        g.arc(cx, cy, 80, a0, a1);
        g.closePath();
        const v = Math.round(60 + 160 * lv);
        g.fillStyle = `rgb(${v},${v},${v})`;
        g.fill();
        if (fire > 0.02) {
          g.beginPath();
          g.arc(cx, cy, 80, a0, a1);
          g.arc(cx, cy, 58, a1, a0, true);
          g.closePath();
          g.fillStyle = `rgba(40,200,150,${fire.toFixed(2)})`;
          g.fill();
        }
      }
      g.beginPath();
      g.arc(cx, cy, 6, 0, 2 * Math.PI);
      g.fillStyle = cssVar('--text', '#222');
      g.fill();
    }
    setText(sightScale, `Renk ölçeği: en parlak renk retinada ${hz(top)} Hz, tektumda ${hz(tt)} Hz ateşleme.`);
    drawFiner(p, open);
  };

  const drawFiner = (p: Perception, open: boolean): void => {
    if (p.foveaCols === undefined) return;
    // Fovea light, fine.
    const fc = p.foveaCols;
    const fr = p.foveaRows;
    if (foveaC.g) {
      if (p.foveaLight && open) {
        const sw = FW / fc;
        const sh = FH / fr;
        for (let i = 0; i < fc * fr; i++) {
          // A square the camera's picture does not reach (B1: the eye looks where the camera does not see) is shown as the empty panel.
          if (!lit(p.foveaLight[i])) {
            foveaC.g.fillStyle = cssVar('--surface-2', '#ddd');
            foveaC.g.fillRect((i % fc) * sw, Math.floor(i / fc) * sh, sw + 0.5, sh + 0.5);
            continue;
          }
          // Linear light shown with the screen's gamma, so it looks as a picture does.
          const v = Math.round(255 * Math.pow(Math.max(0, Math.min(1, p.foveaLight[i] ?? 0)), 1 / 2.2));
          foveaC.g.fillStyle = `rgb(${v},${v},${v})`;
          foveaC.g.fillRect((i % fc) * sw, Math.floor(i / fc) * sh, sw + 0.5, sh + 0.5);
        }
      } else blank(foveaC.g, FW, FH);
    }
    // Colours, brightened to the brightest of them.
    if (colourC.g) {
      if (p.colourRgb && open) {
        const cc = p.colourCols;
        const cr = p.colourRows;
        let m = 0.02;
        for (const v of p.colourRgb) if (v > m) m = v;
        for (let i = 0; i < cc * cr; i++) {
          if (!lit(p.colourRgb[3 * i])) {
            colourC.g.fillStyle = cssVar('--surface-2', '#ddd');
            colourC.g.fillRect(((i % cc) * FW) / cc, (Math.floor(i / cc) * FH) / cr, FW / cc + 0.5, FH / cr + 0.5);
            continue;
          }
          const ch = [0, 1, 2].map((k) => Math.round(255 * Math.pow(Math.min(1, (p.colourRgb?.[3 * i + k] ?? 0) / m), 1 / 2.2)));
          colourC.g.fillStyle = `rgb(${ch[0]},${ch[1]},${ch[2]})`;
          colourC.g.fillRect(((i % cc) * FW) / cc, (Math.floor(i / cc) * FH) / cr, FW / cc + 0.5, FH / cr + 0.5);
        }
      } else blank(colourC.g, FW, FH);
    }
    // Edges: at every place a line along each orientation whose cells fire, as bright as they fire.
    const eg = edgeC.g;
    if (eg) {
      eg.fillStyle = 'rgb(20,20,20)';
      eg.fillRect(0, 0, FW, FH);
      const ec = p.edgeCols;
      const er = p.edgeRows;
      const top = scaleOf(p.edges);
      const cw = FW / ec;
      const chh = FH / er;
      eg.lineWidth = 2;
      for (let pos = 0; pos < ec * er; pos++) {
        const cx = (pos % ec) * cw + cw / 2;
        const cy = Math.floor(pos / ec) * chh + chh / 2;
        for (let k = 0; k < 4; k++) {
          const v = Math.max(p.edges[pos * 8 + k] ?? 0, p.edges[pos * 8 + 4 + k] ?? 0) / top;
          if (v < 0.05) continue;
          // The cell's angle is the normal of its edge: the edge runs at right angles to it.
          const a = (k * Math.PI) / 4 + Math.PI / 2;
          const len = 0.45 * Math.min(cw, chh);
          eg.strokeStyle = `rgba(255,220,120,${Math.min(1, v).toFixed(2)})`;
          eg.beginPath();
          eg.moveTo(cx - len * Math.cos(a), cy - len * Math.sin(a));
          eg.lineTo(cx + len * Math.cos(a), cy + len * Math.sin(a));
          eg.stroke();
        }
      }
    }
    // Motion: per square of the coarse view an arrow, right minus left, down minus up.
    const mg = motionC.g;
    if (mg) {
      mg.fillStyle = 'rgb(20,20,20)';
      mg.fillRect(0, 0, W, H);
      const top = scaleOf(p.motion);
      mg.strokeStyle = 'rgb(120,200,255)';
      mg.lineWidth = 2;
      for (let sq = 0; sq < eye.cols * eye.rows; sq++) {
        const vx = ((p.motion[sq * 4] ?? 0) - (p.motion[sq * 4 + 1] ?? 0)) / top;
        const vy = ((p.motion[sq * 4 + 2] ?? 0) - (p.motion[sq * 4 + 3] ?? 0)) / top;
        const len = Math.hypot(vx, vy);
        if (len < 0.08) continue;
        const cx = (sq % eye.cols) * SQUARE + SQUARE / 2;
        const cy = Math.floor(sq / eye.cols) * SQUARE + SQUARE / 2;
        const ex = cx + (vx / len) * SQUARE * 0.45 * Math.min(1, len);
        const ey = cy + (vy / len) * SQUARE * 0.45 * Math.min(1, len);
        mg.beginPath();
        mg.moveTo(cx - (ex - cx), cy - (ey - cy));
        mg.lineTo(ex, ey);
        mg.stroke();
        mg.fillStyle = 'rgb(120,200,255)';
        mg.beginPath();
        mg.arc(ex, ey, 2.5, 0, 2 * Math.PI);
        mg.fill();
      }
    }
    // Shape memory: its cells as a grid, bright where they fire.
    const vg = memoryC.g;
    if (vg) {
      const n = p.memory.length;
      const cols = 20;
      const rows = Math.ceil(n / cols);
      const top = scaleOf(p.memory);
      for (let i = 0; i < n; i++) {
        const t = Math.min(1, (p.memory[i] ?? 0) / top);
        vg.fillStyle = `rgb(${Math.round(25 + 200 * t)},${Math.round(25 + 90 * t)},${Math.round(40 + 180 * t)})`;
        vg.fillRect(((i % cols) * FW) / cols, (Math.floor(i / cols) * FH) / rows, FW / cols - 1, FH / rows - 1);
      }
      const active = p.memory.filter((v) => v > 5).length;
      setText(
        memoryText,
        `Şekil belleğinde şu an ateşleyen hücre: ${active} / ${n}. Gördüklerinden öğrendikçe şekil sinapsları doğuştan düzenlerinden ayrılır: şu an %${(100 * p.shapeChange).toFixed(1).replace('.', ',')}. Tanıdık şekillerin uyarılmaya giden sinapsları: doğuştanın ×${p.shapeArousalGain.toFixed(2).replace('.', ',')} (1'in altı: tanıdık şekle alışmış).` +
          (p.recognitionGain !== undefined ? ` Tanıma belleği: şu an gördüğünü öğrenilmiş sinapslarla doğuştanın ×${p.recognitionGain.toFixed(2).replace('.', ',')} gücünde sürüyor (1'in üstü: tanıdık); sinapsları doğuştandan %${(100 * (p.recognitionChange ?? 0)).toFixed(1).replace('.', ',')} ayrıldı.` : ''),
      );
    }
  };

  const drawSpectrum = (p: Perception): void => {
    const g = spectrum.g;
    if (!g) return;
    g.clearRect(0, 0, SW, SH);
    const n = p.bandsDb.length;
    const bw = SW / n;
    const baseY = SH - 18;
    const plotH = baseY - 6;
    g.fillStyle = cssVar('--surface-2', '#eee');
    g.fillRect(0, 0, SW, baseY);
    for (let b = 0; b < n; b++) {
      const db = p.bandsDb[b] ?? -200;
      const k = Math.max(0, Math.min(1, (db - FLOOR_DB) / -FLOOR_DB));
      g.fillStyle = 'rgb(140,144,152)';
      g.fillRect(b * bw + 2, baseY - k * plotH, bw - 4, k * plotH);
    }
    const top = scaleOf(p.an, p.l);
    const line = (vals: number[], colour: string): void => {
      g.beginPath();
      for (let b = 0; b < n; b++) {
        const x = b * bw + bw / 2;
        const y = baseY - Math.min(1, (vals[b] ?? 0) / top) * plotH;
        if (b === 0) g.moveTo(x, y);
        else g.lineTo(x, y);
      }
      g.strokeStyle = colour;
      g.lineWidth = 2;
      g.stroke();
    };
    line(p.an, 'rgb(230,140,40)');
    line(p.l, 'rgb(40,170,120)');
    g.fillStyle = cssVar('--muted', '#666');
    g.font = '11px Segoe UI, sans-serif';
    for (let b = 0; b < n; b += 4) g.fillText(freq(p.bandHz[b] ?? 0), b * bw + 2, SH - 4);
    let loud = -200;
    let at = 0;
    for (let b = 0; b < n; b++) if ((p.bandsDb[b] ?? -200) > loud) [loud, at] = [p.bandsDb[b] ?? -200, b];
    setText(loudest, loud > FLOOR_DB ? `En yüksek bant: ${freq(p.bandHz[at] ?? 0)} çevresi, ${loud.toFixed(0)} dB. Çizgilerin ölçeği: en üst ${hz(top)} Hz ateşleme.` : 'Kulağa şu an seçilebilir bir ses gelmiyor.');
  };

  return {
    id: 'izle',
    el,
    update(s: Snapshot) {
      setText(who.age, formatAge(s.signals.ageDays));
      setText(who.stage, stageLabel(s.signals.stage));
      setText(who.doing, s.behaviour.labelTr || '—');
      const asleep = text(s, 'asleep');
      setText(who.awake, asleep || '—');

      const frac = (k: string): number => num(s, k);
      const pct = (v: number): string => `%${Math.round(v * 100)}`;
      rows.health.set(frac('health'), pct(frac('health')));
      rows.nutrition.set(frac('healthNutrition'), pct(frac('healthNutrition')));
      rows.hydration.set(frac('healthHydration'), pct(frac('healthHydration')));
      rows.sleepH.set(frac('healthSleep'), pct(frac('healthSleep')));
      rows.hygiene.set(frac('healthHygiene'), pct(frac('healthHygiene')));
      const bcs = num(s, 'bcs');
      rows.condition.set((bcs - 1) / 4, `${bcs.toFixed(1).replace('.', ',')} / 5`);
      rows.hunger.set(frac('hunger'), pct(frac('hunger')));
      rows.thirst.set(frac('thirst'), pct(frac('thirst')));
      rows.satiety.set(frac('satiety'), pct(frac('satiety')));
      rows.stress.set(frac('stress'), pct(frac('stress')));
      rows.arousal.set(frac('brain.arousal'), pct(frac('brain.arousal')));
      rows.curiosity.set(frac('curiosity'), pct(frac('curiosity')));
      rows.social.set(frac('socialNeed'), pct(frac('socialNeed')));
      rows.sleepy.set(frac('sleepPropensity'), pct(frac('sleepPropensity')));
      rows.fatigue.set(frac('fatigue'), pct(frac('fatigue')));
      rows.trust.set(frac('trustSlow'), pct(frac('trustSlow')));

      const sleeping = asleep !== '' && asleep !== 'uyanık';
      const p = s.perception;
      setText(eyeState, !s.senses.camera ? 'Kamera kapalı: gözüne bu yoldan ışık gelmiyor. Ekrandaki çevresini (fare imleci) yine görür.' : sleeping ? 'Uyuyor: gözleri kapalı, retinası ışık almıyor.' : p?.light ? 'Kamera açık: görüntünün tamamını 12 × 9 karelik kaba ışık ızgarası olarak, ortasını (fovea) 24 × 18 kare keskinlikte ve renkli görür. Yüzleri ve şekilleri adla tanımaz; şekil belleği sık gördüğü şekillere ayrı hücrelerle yanıt vermeyi öğrenir. Morötesini görmez (kamera görmez).' : 'Kamera açık, ilk görüntü bekleniyor.');
      setText(earState, !s.senses.microphone ? 'Mikrofon kapalı: kuş şu an duymuyor.' : sleeping ? 'Uyuyor: kulak duyar, ama L alanı uykuda baskılanır.' : 'Mikrofon açık: kulağa gelen ses 24 frekans bandına ayrılır.');
      if (p) {
        drawSight(p, s.senses.camera && !sleeping);
        if (s.senses.camera && !sleeping && light.g) {
          // Where the fovea lies now: where the head points (retina.ts foveaAim), also outside the picture (B1).
          const at = foveaAim(s.bird.pose.headYaw, s.bird.pose.headPitch, s.bird.facing, s.bird.mode);
          light.g.strokeStyle = '#e8a33d';
          light.g.lineWidth = 2;
          // The picture shown is mirrored as the screen: the window's left edge there is 1 - its left edge in the camera's picture - its width.
          const win = foveaWindow(at);
          const left = 1 - win.x - win.span;
          light.g.strokeRect(W * left + 1, H * win.y + 1, W * FOVEA_SPAN - 2, H * FOVEA_SPAN - 2);
          const outside = left >= 1 || left + win.span <= 0 || win.y >= 1 || win.y + win.span <= 0;
          const partly = !outside && (left < 0 || left + win.span > 1 || win.y < 0 || win.y + win.span > 1);
          if (outside || partly) {
            setText(eyeState, `${eyeState.textContent ?? ''} ${outside ? 'Gözü şu an kameranın görmediği bir yere bakıyor (tüyleri, ekranın içi): foveası kameradan ışık almıyor.' : 'Gözünün baktığı yerin bir kısmı kameranın dışında: foveanın o kareleri ışık almıyor.'}`);
          }
        }
        if (s.senses.microphone) drawSpectrum(p);
        else blank(spectrum.g, SW, SH);
      }
      const seen = text(s, 'place.birdSeen');
      setText(birdSeen, seen ? `Öbür kuşu gördüğü yer (yer devresi): ${seen}.` : '');

      setText(gaze, text(s, 'gaze.last') || 'henüz yok');
      setText(leader, text(s, 'decision.leader') || '—');
      setText(place, text(s, 'place.leader') || '—');
      const channels = s.vitals.filter((r) => r.key.startsWith('decision.channel.'));
      if (channelBars.size !== channels.length) {
        channelBars.clear();
        channelBox.replaceChildren();
        for (const r of channels) {
          const b = bar(r.labelTr.replace(/^Kanal: /, ''), r.meaningTr);
          channelBars.set(r.key, b);
          channelBox.appendChild(b.el);
        }
      }
      // Each value is the channel's firing at the last decision, as a share of full firing.
      for (const r of channels) {
        const v = typeof r.value === 'number' ? r.value : 0;
        channelBars.get(r.key)?.set(v, `%${Math.round(v * 100)}`);
      }
    },
  };
}
