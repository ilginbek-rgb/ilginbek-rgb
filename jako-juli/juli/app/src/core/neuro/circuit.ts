/**
 * The bird's neural brain, first part: hearing, arousal, the startle reflex and the contact call.
 *
 * What is written here is anatomy, not behaviour: which groups of cells exist, how they are
 * wired at hatching and how a synapse changes with use. What the bird then does with a sound
 * (ignore it, listen, flinch, call back, come to dread it) is whatever these cells do.
 *
 *   AN   auditory nerve: three fibres of rising threshold per frequency band
 *   L    auditory relay and field L in one tonotopic layer; its input synapses tire quickly,
 *        so it answers changes rather than steady sound
 *   NE   auditory association area (NCM-like), randomly wired to L: each sound drives its own
 *   NI   sparse set of cells, held sparse by the inhibitory cells
 *   LC   arousal nucleus (locus coeruleus-like); its output is a slowly decaying transmitter
 *        level, "arousal". The NE -> LC synapses are the plastic ones: used without anything
 *        important following, they weaken (that sound stops arousing); used just before
 *        something important, they strengthen
 *   ST   startle cells, driven straight from the high-threshold fibres of all bands. The
 *        synapses of those fibres tire within seconds (the reflex wears off while a sound is
 *        repeated) and, more slowly, they weaken a little every time they are used: a sound
 *        heard day after day startles less and less, in the bands it sounds in, and comes
 *        back over many days without it. Nothing strengthens them: what makes the reflex
 *        stronger is the state of the bird (arousal, the body's stress), not this path
 *   SAL  significance signal (amygdala-like), raised by a startle and (17 Dec 2026) by what is new
 *        in sight round the bird (the place circuit's amygdala-like cells, BodySignals.novelty);
 *        the third factor of learning
 *   SOC  social drive cells, fed by the body's social need
 *   DM   call generator: fires as a group when the drive, a heard sound and its own noise
 *        push it over; silenced by SAL
 *   CD   corollary discharge: while the bird itself calls, these cells silence L and ST
 *   HS   head-shake generator (added 11 Dec 2026): a small group of cells that fires as a group
 *        now and then from its own noise and then tires; the significance transmitter raises its
 *        excitability for as long as it lasts, so a startled bird shakes its head more in the
 *        seconds after (displacement behaviour in
 *        distress: Pepperberg 1999, ch. 10). Wiring and values are a model, not measured
 *   VW   generators of the bird's own whistles and chatter (added 12 Dec 2026), built like HS:
 *   VC   below threshold by themselves; each sound tires their cells for half a minute or so.
 *   VA   their waking cells: light drives them (in the dark they are silent, and so are VW and VC:
 *        Pepperberg 1999, ch. 12: Alex made no sound alone in the dark) and they excite VW and
 *        VC; their own adaptation builds over hours of light and wears off over the night, so
 *        rested waking cells drive the most sound in the first hour of light. Values are a model
 *   PG   practice generator (added 12 Dec 2026): built like HS. What the memory of heard sounds
 *        newly took in (neuro/voice.ts, `practiceDrive`) adds to its drive, the attention
 *        transmitter (something alive in sight) takes from it; when it fires as a group the bird
 *        whistles, and the vocal learning circuit shapes the whistle toward the memory. So a new
 *        sound is practised, and mostly alone (Pepperberg 1999, ch. 12). Values are a model
 *
 * Seeing (the camera; see retina.ts) is built the same way as hearing and ends in the same
 * nuclei:
 *
 *   RG   retina: per square of the view one cell that fires when the square gets brighter and
 *        one that fires when it gets darker (a view that stays as it is, is silent)
 *   TE   optic tectum, one layer laid out like the view; its input synapses tire, so a place
 *        that keeps flickering answers less and less
 *   VE   visual association area (entopallium-like), randomly wired to TE: each change in the
 *   VI   view drives its own sparse set of cells. VE -> LC are plastic like NE -> LC: a sight
 *        that nothing important follows stops arousing
 *   GZL  gaze cells of the left and of the right side, driven by the tectum of their half of
 *   GZR  the view and holding each other back: which of them wins is where the head turns
 *
 * The same eye sees the bird's own surroundings on the screen (near.ts), laid out by direction
 * round the head instead of by square of the camera's view. For now the one thing in them is
 * the pointer:
 *
 *   RN   retina: per direction one cell that fires when the slice gets brighter and one when it
 *        gets darker (the same cells and the same adaptation as RG)
 *   TN   tectum of those directions, built like TE. TN reaches the startle cells through
 *        synapses that learn like those of the auditory nerve: a thing that passes close and
 *        fast startles a bird that has not got used to it; seen again and again with nothing
 *        following, less and less; and it comes back over many days without it
 *
 * What came before (the order of sounds in time) is held by a second association area beside
 * the first:
 *
 *   SD   delay cells: slow cells fed by the auditory nerve of their own band. They begin to
 *        fire only when a sound has lasted a while, and their synapses are of the slow kind:
 *        the current they give outlasts the sound by a tenth of a second or more. What they
 *        hand on is therefore not what sounds now but what has just been sounding
 *   SQ   sequence cells (caudal mesopallium-like). Each gets the field L through fast synapses
 *   SQI  that tire at once (the beginning of what sounds now) and the delay cells through the
 *        slow ones (what sounded just before). Neither alone gets a cell over its threshold;
 *        together they do. So the same sound drives one sparse set of cells after one sound
 *        and another set after another: the cells answer to an order, not to a sound.
 *        Nothing reads these cells yet: joined to the arousal nucleus they raised the bird's
 *        arousal to every sound two- to fourfold (measured), so that synapse was not made.
 *        They are what a later part (producing sounds) will be built on
 *
 * TE also reaches the startle cells, weakly: only a large part of the view changing at once
 * gets them over their threshold. Nothing here knows what a person or a face is; the bird sees
 * light, dark and change, and where in its view they are.
 *
 * The seed decides the wiring, so every bird's brain is wired a little differently.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { BANDS } from './cochlea';
import { CENTRE_CELLS, CENTRE_COLS, CENTRE_ROWS, COLOUR_CELLS, COLOUR_COLS, COLOUR_ROWS, EYE_CELLS, EYE_COLS, EYE_ROWS, FOVEA_CELLS, FOVEA_COLS, FOVEA_ROWS, FIGURE_COLOUR_KINDS, FigureColourRetina, FoveaRetina, Retina, colourCurrents } from './retina';
import { NEAR_DIRS, nearEmpty } from './near';
import { Net } from './net';
import type { ModGate, PlasticSpec, PopSpec, ProjSpec } from './net';
import type { Perception } from '../types';

const FIBRES = P('an.fibres');
const L_PER_BAND = P('l.perBand');
const THR_LOW = P('an.thrLowDb');
const THR_STEP = P('an.thrStepDb');
const RANGE_DB = P('an.rangeDb');
const DRIVE_MAX = P('an.driveMax');
const SLEEP_INHIBITION = P('l.sleepInhibition');
const NA_PER_SPIKE = 1 / (P('lc.cells') * P('na.perBurst'));
const NA_DECAY = Math.exp(-1 / P('na.tauMs'));
const SAL_PER_SPIKE = 1 / (P('sal.cells') * P('sal.perBurst'));
const SAL_DECAY = Math.exp(-1 / P('sal.tauMs'));
const SAL_TAU_S = P('sal.tauMs') / 1000;
/** The stress axis answers to fear above this level only: it has a higher threshold than the startle. */
const AXIS_FROM = P('hpa.fearFrom');
/** Current a fully firing group of the place circuit's amygdala-like cells gives the significance cells (17 Dec 2026). */
const SAL_AMG_W = P('sal.amg.w');
/** Dopamine from the reward cells of the decision circuit: its level here and how it fades. */
const MOD_DA = 0;
/** Looking: 1 while the eye is open. The shape synapses learn while the bird looks. */
const MOD_LOOK = 1;
/**
 * Reply: a transmitter released by the auditory and visual association areas (NE, VE), so by
 * anything new heard or seen. It is the third factor of the synapses that make the contact call:
 * a call followed within seconds by a sound or a movement is made more readily, one followed by
 * nothing less readily (Pepperberg 1999, ch. 11 and 13).
 */
const MOD_REPLY = 2;
const REPLY_PER_SPIKE = P('reply.perSpike');
const REPLY_DECAY = Math.exp(-1 / P('reply.tauMs'));
const EXPECT_REPLY = P('soc.dm.expectReply');
/**
 * Change: a transmitter released while something in the fovea changes (by the gate cells FN, T3a). It
 * is the only third factor of the recognition memory's synapses: they learn what is seen while
 * something in the fovea moves, so an empty, still room does not fill them up, and a room the
 * head turns over does not either. A model assumption.
 */
const MOD_CHANGE = 3;
const CHANGE_PER_SPIKE = P('rm.gate.perSpike');
const CHANGE_DECAY = Math.exp(-1 / P('rm.gate.tauMs'));
/** Edge cells: a place every `ws.stride` fine squares of the fovea, eight cells per place (four orientations, two polarities). */
const WS_STRIDE = P('ws.stride');
export const EDGE_COLS = Math.floor(FOVEA_COLS / WS_STRIDE);
export const EDGE_ROWS = Math.floor(FOVEA_ROWS / WS_STRIDE);
export const EDGE_KINDS = 8;
/** Motion cells: per square of the coarse view one for each direction (right, left, down, up). */
export const MOTION_DIRS = 4;
/** Edge cells of the centre of the fovea: a place every `wc.stride` squares of the centre, eight cells per place. */
const WC_STRIDE = P('wc.stride');
export const CENTRE_EDGE_COLS = Math.floor(CENTRE_COLS / WC_STRIDE);
export const CENTRE_EDGE_ROWS = Math.floor(CENTRE_ROWS / WC_STRIDE);
/** Complex cells: one per orientation for every 2 x 2 neighbouring places of the centre's edge cells. */
export const COMPLEX_COLS = CENTRE_EDGE_COLS - 1;
export const COMPLEX_ROWS = CENTRE_EDGE_ROWS - 1;
export const COMPLEX_KINDS = 4;
/**
 * Large-field cells: each sums one kind of cell over a large part of the view, so what it answers
 * to hardly changes when the head in view moves, turns or comes nearer a little. Features: the
 * centre's complex cells per orientation over the whole centre; the fovea's edge cells per
 * orientation over blocks of `lf.ws.block` places; the fovea's light cells per kind over blocks of
 * `lf.fg.block` squares. Every feature has `lf.gains` cells of different gain, so a weak and a
 * strong feature are both told apart.
 */
const LF_WS_BLOCK = P('lf.ws.block');
const LF_FG_BLOCK = P('lf.fg.block');
const LF_WS_COLS = Math.ceil(EDGE_COLS / LF_WS_BLOCK);
const LF_WS_ROWS = Math.ceil(EDGE_ROWS / LF_WS_BLOCK);
const LF_FG_COLS = Math.ceil(FOVEA_COLS / LF_FG_BLOCK);
const LF_FG_ROWS = Math.ceil(FOVEA_ROWS / LF_FG_BLOCK);
const LF_CX_FEATURES = COMPLEX_KINDS;
const LF_WS_FEATURES = LF_WS_COLS * LF_WS_ROWS * 4;
const LF_FG_FEATURES = LF_FG_COLS * LF_FG_ROWS * 2;
const LF_GAINS = P('lf.gains');
export const LF_CELLS = (LF_CX_FEATURES + LF_WS_FEATURES + LF_FG_FEATURES) * LF_GAINS;
/**
 * The first large-field cell the figure's colour feeds (slice 5a with the figure's colour, 17 December
 * 2026). In a save of schema 13 or before, the fovea's light cells fed the cells from here on, so what
 * the recognition memory learned through them is about another input (`persist/migrate.ts`, `v13ToV14`).
 */
export const LF_COLOUR_FIRST = (LF_CX_FEATURES + LF_WS_FEATURES) * LF_GAINS;
const DA_DECAY = Math.exp(-1 / P('da.tauMs'));
const DA_MAX = P('da.max');
const ST_AROUSAL = P('st.arousalGain');
const ST_STRESS = P('st.stressGain');
const ST_DECAY = Math.exp(-1 / P('st.burstTauMs'));
const ST_AT = P('st.startleAt');
const ST_FLEE = P('st.fleeAt');
const ST_FULL = P('st.fullAt');
const IMPULSE_MIN = P('st.impulseMin');
const IMPULSE_MAX = P('st.impulseMax');
const SOC_BASE = P('soc.base');
const SOC_GAIN = P('soc.gain');
const DM_DECAY = Math.exp(-1 / P('dm.burstTauMs'));
const DM_AT = P('dm.callAt');
const HS_DECAY = Math.exp(-1 / P('hs.burstTauMs'));
const HS_AT = P('hs.shakeAt');
const HS_DRIVE = P('hs.drive');
const HS_SAL_GAIN = P('hs.salGain');
const PG_DECAY = Math.exp(-1 / P('pg.burstTauMs'));
const PG_AT = P('pg.whistleAt');
const PG_DRIVE = P('pg.drive');
const PG_URGE_GAIN = P('pg.urgeGain');
const PG_COMPANY_CUT = P('pg.companyCut');
const VP_DECAY = Math.exp(-1 / P('vp.burstTauMs'));
const VP_AT = P('vp.soundAt');
const VP_BASE = P('vp.base');
const VA_LIGHT = P('vp.wake.light');
const VA_SPREAD = P('vp.wake.spread');
const VA_NOISE = P('vp.wake.noise');
const VA_INC = P('vp.wake.adaptInc');
const VA_ADAPT_TAU_MS = P('vp.wake.adaptTauMs');
const VA_REST_STEP_MS = P('vp.wake.rest.stepS') * 1000;
const VA_REST_SPAN_MS = P('vp.wake.rest.spanTau') * VA_ADAPT_TAU_MS;
const VA_GAIN_STEP = P('vp.wake.rest.gainStep');
const VA_GAIN_MS = P('vp.wake.rest.gainMs');
/** How long, in adaptation time constants of each generator, the generators live through the end of a gap. */
const GEN_SPAN_TAU = P('rest.generatorSpanTau');
/** The generators of the bird's own acts, grouped with the cells that drive them, and the adaptation time constant of each group, ms. */
const GENERATORS: readonly { keys: readonly PopKey[]; tauMs: number }[] = [
  { keys: ['SOC', 'DM'], tauMs: P('dm.adaptTauMs') },
  { keys: ['HS'], tauMs: P('hs.adaptTauMs') },
  { keys: ['PG'], tauMs: P('pg.adaptTauMs') },
  { keys: ['VA', 'VW', 'VC'], tauMs: P('vp.adaptTauMs') },
];

/**
 * Firing of one waking cell (spikes per ms) at each mean input from 0 to the most it can get
 * (full light, highest excitability), in steps of `VA_GAIN_STEP`. Measured once by stepping the
 * cell's own equation (the same leak, threshold, refractory time and noise as in the net) with
 * its adaptation held: it is how the cell fires, not a rule. Used to carry the waking cells
 * through time in which the brain was not stepped (`NeuralBrain.wakeThrough`).
 */
let vaGain: Float64Array | null = null;
function vaFiring(input: number): number {
  if (vaGain === null) {
    const leak = 1 / P('nx.cellTauMs');
    const refSteps = Math.max(0, Math.round(P('nx.refMs')));
    const levels = Math.ceil((VA_LIGHT + VA_SPREAD) / VA_GAIN_STEP) + 1;
    const rng = new Rng(deriveSeed(0, 'neuro-wake-gain'));
    vaGain = new Float64Array(levels);
    for (let k = 0; k < levels; k++) {
      const drive = k * VA_GAIN_STEP;
      let v = 0;
      let ref = 0;
      let spikes = 0;
      for (let t = 0; t < VA_GAIN_MS; t++) {
        if (ref > 0) {
          ref -= 1;
          continue;
        }
        const next = v + (drive + VA_NOISE * rng.normal(0, 1) - v) * leak;
        if (next >= 1) {
          v = 0;
          ref = refSteps;
          spikes += 1;
        } else {
          v = next;
        }
      }
      vaGain[k] = spikes / VA_GAIN_MS;
    }
  }
  if (!(input > 0)) return 0;
  const x = input / VA_GAIN_STEP;
  const k = Math.floor(x);
  if (k >= vaGain.length - 1) return vaGain[vaGain.length - 1] as number;
  const lo = vaGain[k] as number;
  return lo + ((vaGain[k + 1] as number) - lo) * (x - k);
}
const CD_DRIVE = P('cd.drive');
const TE_PER = P('te.perCell');
const SD_PER_BAND = P('seq.delay.perBand');
const EYE_GAP_MS = P('eye.gapS') * 1000;
const GZ_DECAY = Math.exp(-1 / P('gz.burstTauMs'));
const GZ_TURN_AT = P('gz.turnAt');
/** The most of the eye's view that waits to be lived through, ms; older frames are dropped. */
const SIGHT_QUEUE_MAX_MS = 3000;
/** The same for the view of the bird's own surroundings. */
const NEAR_QUEUE_MAX_MS = 3000;
const NEAR_FRAME_MS = P('near.frameMs');

/** Longest stretch stepped in one go, ms; anything longer is treated as a gap. */
const MAX_STEPS = 1000;
/** A startle is judged at the peak of its burst, at the latest this long after it began, ms. */
const PEAK_WAIT_MS = 80;

export const POPULATIONS = ['AN', 'L', 'NE', 'NI', 'LC', 'ST', 'SAL', 'SOC', 'DM', 'CD', 'RG', 'TE', 'VE', 'VI', 'GZL', 'GZR', 'SD', 'SQ', 'SQI', 'RN', 'TN', 'FG', 'CO', 'WS', 'MD', 'VM', 'VMI', 'HS', 'PG', 'VW', 'VC', 'VA', 'FC', 'WC', 'CX', 'LF', 'RM', 'RMI', 'FM', 'FMI', 'FE', 'FX', 'FD', 'FI', 'FK', 'EK', 'EKI', 'EKK', 'EKG', 'FN'] as const;
/** The cells of seeing: asleep (not stepped) while the eye is closed. */
const VISUAL: readonly PopKey[] = ['RG', 'TE', 'VE', 'VI', 'GZL', 'GZR', 'FG', 'CO', 'WS', 'MD', 'VM', 'VMI'];
/** The cells of the centre of the fovea and the recognition memory it feeds: asleep unless the eye is open and sends the centre. */
const CENTRE_POPS: readonly PopKey[] = ['FC', 'WC', 'CX', 'LF', 'RM', 'RMI', 'FM', 'FMI', 'FE', 'FX', 'FD', 'FI', 'FK', 'EK', 'EKI', 'EKK', 'EKG', 'FN'];
/**
 * Plastic projections a brain saved earlier does not know: seeing came later, and the startle
 * reflex learned to wear off for good later still, and the bird began to see its own
 * surroundings on the screen later again (both 10 December 2026), and the recognition memory
 * later again (16 December 2026).
 */
const GROWN_LATER: readonly string[] = ['VE>LC', 'AN>ST', 'TN>ST', 'WS>VM', 'CO>VM', 'VM>LC', 'SOC>DM', 'LF>RM', 'RM>RM', 'RM>LC', 'RM>SOC'];
export type PopKey = (typeof POPULATIONS)[number];

export const POPULATION_TR: Record<PopKey, string> = {
  AN: 'İşitme siniri',
  L: 'İşitsel ön işlem (L alanı)',
  NE: 'İşitsel bellek (NCM), uyarıcı',
  NI: 'İşitsel bellek (NCM), baskılayıcı',
  LC: 'Uyarılma çekirdeği',
  ST: 'İrkilme devresi',
  SAL: 'Önem sinyali',
  SOC: 'Sosyal dürtü',
  DM: 'Çağrı üreteci',
  CD: 'Kendi sesini bastırma',
  RG: 'Retina',
  TE: 'Optik tektum (görüntüdeki değişim)',
  VE: 'Görsel bellek, uyarıcı',
  VI: 'Görsel bellek, baskılayıcı',
  GZL: 'Bakış yönü, sol',
  GZR: 'Bakış yönü, sağ',
  SD: 'Gecikme hücreleri (az önceki ses)',
  SQ: 'Ses sırası hücreleri, uyarıcı',
  SQI: 'Ses sırası hücreleri, baskılayıcı',
  RN: 'Retina (kuşun ekrandaki çevresi)',
  TN: 'Optik tektum (kuşun ekrandaki çevresi)',
  FG: 'Fovea retinası (keskin gören orta)',
  CO: 'Renk hücreleri (fovea)',
  WS: 'Kenar hücreleri (görme kabuğu)',
  MD: 'Hareket yönü hücreleri',
  VM: 'Şekil belleği, uyarıcı',
  VMI: 'Şekil belleği, baskılayıcı',
  HS: 'Baş silkme üreteci',
  PG: 'Alıştırma üreteci',
  VW: 'Islık üreteci',
  VC: 'Gevezelik üreteci',
  VA: 'Ses uyanıklık hücreleri',
  FC: 'Merkez retinası (foveanın en ince ortası)',
  WC: 'Merkezin kenar hücreleri',
  CX: 'Karmaşık kenar hücreleri (yer toleranslı)',
  LF: 'Geniş alanlı hücreler (kenar ve ışığın büyük bölgelerdeki toplamı)',
  RM: 'Tanıma belleği (ne sık ve art arda görüldü)',
  RMI: 'Tanıma belleğinin baskılayıcı hücreleri',
  FM: 'Foveanın hareket hücreleri (yer başına)',
  FMI: 'Foveanın geniş baskılayıcı hücreleri (her yer birden değişince)',
  FE: 'Şekil kenar hücreleri (az önce kıpırdamış yerdeki kenar)',
  FX: 'Renk karesinin değişim hücreleri (rengi ya da parlaklığı değişince)',
  FD: 'Figürün yan hücreleri (renk karesinin bir yanında az önce hareket)',
  FI: 'Figürün iç hücreleri (dört yanında da hareket olan renk karesi)',
  FK: 'Figürün renk ve parlaklık hücreleri (kıpırdayan şeyin içinden)',
  EK: 'Baş hareketinin kopyası (efferans kopyası)',
  EKI: 'Baş hareketinin kopyasını tutan baskılayıcı hücreler (figür hücrelerini yarıya ketler)',
  EKK: 'Baş hareketinin kopyası, foveanın her kımıldamasında (yalnız öğrenme kapısı için)',
  EKG: 'Baş hareketinin kopyasını öğrenme kapısı için tutan baskılayıcı hücreler',
  FN: 'Foveadaki değişimin öğrenme kapısı hücreleri (tanıma belleğinin değişim vericisini doldurur)',
};

/** What the body tells the brain. */
export interface BodySignals {
  stress: number;
  socialNeed: number;
  asleep: boolean;
  /** The bird is making a sound itself right now. */
  vocalising: boolean;
  /** What the memory of heard sounds newly took in, 0..1 (neuro/voice.ts, `practiceDrive`). */
  practiceUrge?: number;
  /** The attention transmitter of the memory of heard sounds, 0..1 (something alive in sight). */
  company?: number;
  /** Light of the room, 0 (dark) .. 1; absent counts as full light. */
  light?: number;
  /**
   * How strongly the place circuit's amygdala-like cells round the bird fired at its last look or
   * choice, 0..1 (neuro/place.ts waryNear; 17 Dec 2026): what is new in sight. Absent: 0.
   */
  novelty?: number;
}

/** What the brain tells the body after a stretch of listening. */
export interface NeuralOutput {
  /** > 0: the startle cells fired as a group; the value is how strongly (0..1). */
  startle: number;
  flee: boolean;
  /** The call generator fired as a group. */
  call: boolean;
  /** The head-shake generator fired as a group. */
  shake: boolean;
  /** The practice generator fired as a group: a whistle. */
  practice: boolean;
  /** The whistle generator fired as a group. */
  whistle: boolean;
  /** The chatter generator fired as a group. */
  chatter: boolean;
  /** Arousal transmitter level, 0..1. */
  arousal: number;
  /** The side whose gaze cells won while something in the view changed: -1 left, 1 right, 0 neither. */
  gaze: -1 | 0 | 1;
}

/**
 * What is kept of a brain between runs: what it has learned. Momentary activity is not kept; a
 * brain that is loaded starts quiet, as if it had just woken up.
 */
export interface NeuroState {
  /** Seconds of sound-time lived. */
  livedS: number;
  rng: number[];
  /** Weights of the synapses that learn, by projection. */
  weights: Record<string, number[]>;
  /**
   * The head-shake generator's cells (it fires by itself, so a restored bird must go on where it
   * was) and its burst readout. Absent in a save written before 11 December 2026: then it starts rested.
   */
  hs?: { cells: number[][]; burst: number; high: boolean };
  /** The practice generator's cells, the same way (absent before 12 December 2026). */
  pg?: { cells: number[][]; burst: number; high: boolean };
  /** The whistle and chatter generators' cells, the same way (absent before 12 December 2026). */
  vw?: { cells: number[][]; burst: number; high: boolean };
  vc?: { cells: number[][]; burst: number; high: boolean };
  /** The waking cells of the whistle and chatter generators (absent before 16 December 2026: then rested). */
  va?: { cells: number[][] };
  /** The levels of the significance and the arousal transmitter, 0..1 (schema 29; absent before: none left). */
  levels?: { fear: number; arousal: number };
}

function populations(): PopSpec[] {
  const ref = P('nx.refMs');
  const tau = P('nx.cellTauMs');
  const fast = P('nx.fastCellTauMs');
  const plain = (key: PopKey, n: number, tauMs: number): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
  return [
    { ...plain('AN', BANDS * FIBRES, P('an.tauMs')) },
    { ...plain('L', BANDS * L_PER_BAND, P('l.tauMs')), adaptInc: P('l.adaptInc'), adaptTauMs: P('l.adaptTauMs') },
    { ...plain('NE', P('ncm.exc'), P('ncm.tauMs')), adaptInc: P('ncm.adaptInc'), adaptTauMs: P('ncm.adaptTauMs') },
    { ...plain('NI', P('ncm.inh'), fast) },
    { ...plain('LC', P('lc.cells'), P('lc.tauMs')), adaptInc: P('lc.adaptInc'), adaptTauMs: P('lc.adaptTauMs') },
    { ...plain('ST', P('st.cells'), P('st.tauMs')), biasSpread: P('st.spread') },
    { ...plain('SAL', P('sal.cells'), tau) },
    { ...plain('SOC', P('soc.cells'), tau), biasSpread: P('soc.spread') },
    { ...plain('DM', P('dm.cells'), tau), adaptInc: P('dm.adaptInc'), adaptTauMs: P('dm.adaptTauMs'), noise: P('dm.noise') },
    { ...plain('CD', P('cd.cells'), fast) },
    // Seeing. Declared last and without individual thresholds, so a brain wired before it
    // could see keeps every synapse it had.
    { ...plain('RG', EYE_CELLS * 2, P('rg.tauMs')), sparse: true },
    { ...plain('TE', EYE_CELLS * TE_PER, P('te.tauMs')), adaptInc: P('te.adaptInc'), adaptTauMs: P('te.adaptTauMs'), sparse: true },
    { ...plain('VE', P('ve.exc'), P('ve.tauMs')), adaptInc: P('ve.adaptInc'), adaptTauMs: P('ve.adaptTauMs') },
    { ...plain('VI', P('ve.inh'), fast) },
    { ...plain('GZL', P('gz.cells'), P('gz.tauMs')) },
    { ...plain('GZR', P('gz.cells'), P('gz.tauMs')) },
    // The order of sounds. Declared after everything else, for the same reason.
    { ...plain('SD', BANDS * SD_PER_BAND, P('seq.delay.tauMs')) },
    { ...plain('SQ', P('seq.exc'), P('seq.tauMs')), adaptInc: P('seq.adaptInc'), adaptTauMs: P('seq.adaptTauMs') },
    { ...plain('SQI', P('seq.inh'), fast) },
    // The bird's own surroundings on the screen. Declared last, for the same reason.
    { ...plain('RN', NEAR_DIRS * 2, P('rg.tauMs')) },
    { ...plain('TN', NEAR_DIRS * TE_PER, P('te.tauMs')), adaptInc: P('te.adaptInc'), adaptTauMs: P('te.adaptTauMs') },
    // The finer eye (11 December 2026). Declared last, for the same reason.
    { ...plain('FG', FOVEA_CELLS * 2, P('rg.tauMs')) },
    { ...plain('CO', COLOUR_CELLS * 4, P('rg.tauMs')) },
    { ...plain('WS', EDGE_COLS * EDGE_ROWS * EDGE_KINDS, P('ws.tauMs')), adaptInc: P('ws.adaptInc'), adaptTauMs: P('ws.adaptTauMs') },
    { ...plain('MD', EYE_CELLS * MOTION_DIRS, P('md.tauMs')), sparse: true },
    { ...plain('VM', P('vm.exc'), P('vm.tauMs')), adaptInc: P('vm.adaptInc'), adaptTauMs: P('vm.adaptTauMs') },
    { ...plain('VMI', P('vm.inh'), fast) },
    // Declared after every other population, so the cells and synapses of a brain wired before it
    // keep their places.
    { ...plain('HS', P('hs.cells'), tau), adaptInc: P('hs.adaptInc'), adaptTauMs: P('hs.adaptTauMs'), noise: P('hs.noise') },
    { ...plain('PG', P('pg.cells'), tau), adaptInc: P('pg.adaptInc'), adaptTauMs: P('pg.adaptTauMs'), noise: P('pg.noise') },
    { ...plain('VW', P('vp.cells'), tau), adaptInc: P('vp.adaptInc'), adaptTauMs: P('vp.adaptTauMs'), noise: P('vp.noise') },
    { ...plain('VC', P('vp.cells'), tau), adaptInc: P('vp.adaptInc'), adaptTauMs: P('vp.adaptTauMs'), noise: P('vp.noise') },
    { ...plain('VA', P('vp.wake.cells'), tau), adaptInc: P('vp.wake.adaptInc'), adaptTauMs: P('vp.wake.adaptTauMs'), noise: P('vp.wake.noise') },
    // The centre of the fovea (16 December 2026). Declared last, without noise or individual
    // thresholds: nothing drawn for them comes before the wiring of what existed before.
    { ...plain('FC', CENTRE_CELLS * 2, P('rg.tauMs')) },
    { ...plain('WC', CENTRE_EDGE_COLS * CENTRE_EDGE_ROWS * EDGE_KINDS, P('ws.tauMs')), adaptInc: P('ws.adaptInc'), adaptTauMs: P('ws.adaptTauMs') },
    { ...plain('CX', COMPLEX_COLS * COMPLEX_ROWS * COMPLEX_KINDS, P('cx.tauMs')) },
    // The large-field cells and the recognition memory (16 December 2026). Declared last, for the same reason.
    { ...plain('LF', LF_CELLS, P('lf.tauMs')) },
    { ...plain('RM', P('rm.exc'), P('rm.tauMs')), adaptInc: P('rm.adaptInc'), adaptTauMs: P('rm.adaptTauMs') },
    { ...plain('RMI', P('rm.inh'), fast) },
    // The figure in the fovea (slice 5a, 16 December 2026). Declared last, for the same reason.
    { ...plain('FM', EDGE_COLS * EDGE_ROWS, P('fm.tauMs')) },
    { ...plain('FMI', P('fmi.cells'), fast) },
    { ...plain('FE', EDGE_COLS * EDGE_ROWS * EDGE_KINDS, P('fe.tauMs')) },
    // The figure's colour (slice 5a, 17 December 2026). Declared last, for the same reason.
    { ...plain('FX', COLOUR_CELLS, P('rg.tauMs')) },
    { ...plain('FD', COLOUR_CELLS * 4, P('fd.tauMs')) },
    { ...plain('FI', COLOUR_CELLS, P('fi.tauMs')) },
    { ...plain('FK', COLOUR_CELLS * FIGURE_COLOUR_KINDS, P('fk.tauMs')) },
    // The copy of the head's own movement (T1, 17 December 2026). Declared last, without noise or individual thresholds.
    { ...plain('EK', P('ek.cells'), tau) },
    { ...plain('EKI', P('eki.cells'), tau) },
    // The learning gate (T3a, 17 December 2026). Declared last, without noise or individual thresholds.
    { ...plain('EKK', P('ekk.cells'), tau) },
    { ...plain('EKG', P('ekg.cells'), tau) },
    { ...plain('FN', P('fn.cells'), P('fi.tauMs')) },
  ];
}

function projections(): ProjSpec[] {
  const fixed = (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({
    key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight,
  });
  const all = (w: number): ProjSpec['weight'] => () => w;
  const random = (p: number, w: number): ProjSpec['weight'] => (_i, _j, rng) => (rng.next() < p ? w : 0);
  const wAL = P('an.l.w');
  const side = P('an.l.sideGain');
  const pLN = P('l.ncm.p');
  const wLN = P('l.ncm.w');
  const sigma = P('l.ncm.sigma');
  const wMaxLN = P('l.ncm.wMax');
  const wAS = P('an.st.w');
  const pAS = P('an.st.p');
  const pVV = P('vp.p');
  const wVV = P('vp.w');
  const wAV = P('vp.wake.w');
  const pPP = P('pg.pg.p');
  const wPP = P('pg.pg.w');
  const pHH = P('hs.hs.p');
  const wHH = P('hs.hs.w');
  const pDD = P('dm.dm.p');
  const wDD = P('dm.dm.w');
  const wRT = P('rg.te.w');
  const sideRT = P('rg.te.sideGain');
  const pTV = P('te.ve.p');
  const wTV = P('te.ve.w');
  const sigmaTV = P('te.ve.sigma');
  const wMaxTV = P('te.ve.wMax');
  const wTG = P('te.gz.w');
  const pLS = P('l.seq.p');
  const wLS = P('l.seq.w');
  const sigmaLS = P('l.seq.sigma');
  const wMaxLS = P('l.seq.wMax');
  const wAD = P('an.sd.w');
  const pDS = P('sd.seq.p');
  const wDS = P('sd.seq.w');
  /** Where in the view a tectum cell looks: -1 at the left edge .. 1 at the right edge. */
  const viewSide = (i: number): number => (((Math.floor(i / TE_PER) % EYE_COLS) + 0.5) / EYE_COLS) * 2 - 1;
  const learning: PlasticSpec = {
    rate: P('learn.rate'),
    baseline: P('learn.baseline'),
    maxGain: P('learn.maxGain'),
    eligTauMs: P('learn.eligTauMs'),
    driftTauMs: P('learn.driftDays') * 86_400_000,
    consolidateTauMs: P('learn.consolidateDays') * 86_400_000,
    // The same synapses also learn from dopamine: what came just before a good outcome comes
    // to arouse more, what came before a disappointed expectation less.
    mods: [{ slot: MOD_DA, rate: P('da.learnRate'), baseline: 0 }],
  };
  // The reflex path only ever weakens with use (the baseline lies above the top of the third
  // signal) and never grows past what it was wired with.
  const habituation: PlasticSpec = {
    rate: P('hab.rate'),
    baseline: P('hab.baseline'),
    maxGain: 1,
    minGain: P('hab.minGain'),
    eligTauMs: P('hab.eligTauMs'),
    driftTauMs: P('hab.recoverDays') * 86_400_000,
  };
  return [
    {
      ...fixed('AN>L', 'AN', 'L', false, (i, j) => {
        const d = Math.abs(Math.floor(i / FIBRES) - Math.floor(j / L_PER_BAND));
        return d === 0 ? wAL : d === 1 ? wAL * side : 0;
      }),
      use: P('an.l.use'),
      recoverMs: P('an.l.recoverMs'),
    },
    {
      ...fixed('L>NE', 'L', 'NE', false, (_i, _j, rng) => (rng.next() < pLN ? Math.min(wMaxLN, wLN * Math.exp(sigma * rng.normal(0, 1))) : 0)),
      use: P('l.ncm.use'),
      recoverMs: P('l.ncm.recoverMs'),
    },
    fixed('NE>NI', 'NE', 'NI', false, random(P('ncm.ei.p'), P('ncm.ei.w'))),
    fixed('NI>NE', 'NI', 'NE', true, random(P('ncm.ie.p'), P('ncm.ie.w'))),
    {
      ...fixed('NE>LC', 'NE', 'LC', false, random(P('ncm.lc.p'), P('ncm.lc.w'))),
      use: P('ncm.lc.use'),
      recoverMs: P('ncm.lc.recoverMs'),
      plastic: learning,
      // A memory cell not wired to the arousal cells can still become linked to them, if what
      // it stands for keeps coming before something that matters: a new sound can be learned.
      silent: { p: P('ncm.lc.silentP'), cap: P('ncm.lc.w') },
    },
    {
      ...fixed('AN>ST', 'AN', 'ST', false, (i, _j, rng) => (i % FIBRES === FIBRES - 1 && rng.next() < pAS ? wAS : 0)),
      use: P('an.st.use'),
      recoverMs: P('an.st.recoverMs'),
      plastic: habituation,
    },
    fixed('ST>SAL', 'ST', 'SAL', false, all(P('st.sal.w'))),
    {
      ...fixed('SOC>DM', 'SOC', 'DM', false, all(P('soc.dm.w'))),
      plastic: {
        rate: 0,
        baseline: 0,
        maxGain: P('soc.dm.maxGain'),
        eligTauMs: P('soc.dm.eligTauMs'),
        driftTauMs: P('soc.dm.recoverDays') * 86_400_000,
        // The baseline is the answer expected right now (set by `listen`): a reward prediction
        // error, not a fixed level (16 Dec 2026). No floor but zero: unanswered calls to someone
        // who is expected to answer can fade out altogether.
        mods: [{ slot: MOD_REPLY, rate: P('soc.dm.learnRate'), baseline: 0 }],
      },
    },
    fixed('DM>DM', 'DM', 'DM', false, (i, j, rng) => (i !== j && rng.next() < pDD ? wDD : 0)),
    fixed('NE>DM', 'NE', 'DM', false, random(P('ncm.dm.p'), P('ncm.dm.w'))),
    fixed('SAL>DM', 'SAL', 'DM', true, all(P('sal.dm.w'))),
    fixed('CD>L', 'CD', 'L', true, all(P('cd.l.w'))),
    fixed('CD>ST', 'CD', 'ST', true, all(P('cd.st.w'))),
    {
      ...fixed('RG>TE', 'RG', 'TE', false, (i, j) => {
        const a = Math.floor(i / 2);
        const b = Math.floor(j / TE_PER);
        const d = Math.abs((a % EYE_COLS) - (b % EYE_COLS)) + Math.abs(Math.floor(a / EYE_COLS) - Math.floor(b / EYE_COLS));
        return d === 0 ? wRT : d === 1 ? wRT * sideRT : 0;
      }),
      use: P('rg.te.use'),
      recoverMs: P('rg.te.recoverMs'),
    },
    {
      ...fixed('TE>VE', 'TE', 'VE', false, (_i, _j, rng) => (rng.next() < pTV ? Math.min(wMaxTV, wTV * Math.exp(sigmaTV * rng.normal(0, 1))) : 0)),
      use: P('te.ve.use'),
      recoverMs: P('te.ve.recoverMs'),
    },
    fixed('VE>VI', 'VE', 'VI', false, random(P('ve.ei.p'), P('ve.ei.w'))),
    fixed('VI>VE', 'VI', 'VE', true, random(P('ve.ie.p'), P('ve.ie.w'))),
    {
      ...fixed('VE>LC', 'VE', 'LC', false, random(P('ve.lc.p'), P('ve.lc.w'))),
      use: P('ve.lc.use'),
      recoverMs: P('ve.lc.recoverMs'),
      plastic: learning,
      silent: { p: P('ve.lc.silentP'), cap: P('ve.lc.w') },
    },
    fixed('VE>DM', 'VE', 'DM', false, random(P('ve.dm.p'), P('ve.dm.w'))),
    {
      ...fixed('TE>ST', 'TE', 'ST', false, random(P('te.st.p'), P('te.st.w'))),
      use: P('te.st.use'),
      recoverMs: P('te.st.recoverMs'),
    },
    // The further out in the view, the harder a tectum cell pulls the gaze to its side.
    fixed('TE>GZL', 'TE', 'GZL', false, (i) => wTG * Math.max(0, -viewSide(i))),
    fixed('TE>GZR', 'TE', 'GZR', false, (i) => wTG * Math.max(0, viewSide(i))),
    fixed('GZL>GZR', 'GZL', 'GZR', true, all(P('gz.gz.w'))),
    fixed('GZR>GZL', 'GZR', 'GZL', true, all(P('gz.gz.w'))),
    // The order of sounds: what sounds now (fast) meets what sounded just before (slow).
    {
      ...fixed('L>SQ', 'L', 'SQ', false, (_i, _j, rng) => (rng.next() < pLS ? Math.min(wMaxLS, wLS * Math.exp(sigmaLS * rng.normal(0, 1))) : 0)),
      use: P('l.seq.use'),
      recoverMs: P('l.seq.recoverMs'),
    },
    // The two more sensitive fibres of a band feed its delay cells: they fire for as long as the sound lasts.
    fixed('AN>SD', 'AN', 'SD', false, (i, j) => (Math.floor(i / FIBRES) === Math.floor(j / SD_PER_BAND) && i % FIBRES < FIBRES - 1 ? wAD : 0)),
    { ...fixed('SD>SQ', 'SD', 'SQ', false, (_i, _j, rng) => (rng.next() < pDS ? wDS * Math.exp(sigmaLS * rng.normal(0, 1)) : 0)), slow: true },
    fixed('SQ>SQI', 'SQ', 'SQI', false, random(P('seq.ei.p'), P('seq.ei.w'))),
    fixed('SQI>SQ', 'SQI', 'SQ', true, random(P('seq.ie.p'), P('seq.ie.w'))),
    // The bird's own surroundings: retina to tectum as for the camera's view, by direction (the
    // directions go round, so the last one is beside the first).
    {
      ...fixed('RN>TN', 'RN', 'TN', false, (i, j) => {
        const a = Math.floor(i / 2);
        const b = Math.floor(j / TE_PER);
        const d = Math.min(Math.abs(a - b), NEAR_DIRS - Math.abs(a - b));
        return d === 0 ? wRT : d === 1 ? wRT * sideRT : 0;
      }),
      use: P('rg.te.use'),
      recoverMs: P('rg.te.recoverMs'),
    },
    {
      ...fixed('TN>ST', 'TN', 'ST', false, random(P('tn.st.p'), P('tn.st.w'))),
      use: P('te.st.use'),
      recoverMs: P('te.st.recoverMs'),
      plastic: { ...habituation, rate: P('tn.st.habRate') },
    },
    ...finerEye(fixed, learning),
    fixed('HS>HS', 'HS', 'HS', false, (i, j, rng) => (i !== j && rng.next() < pHH ? wHH : 0)),
    fixed('PG>PG', 'PG', 'PG', false, (i, j, rng) => (i !== j && rng.next() < pPP ? wPP : 0)),
    fixed('VW>VW', 'VW', 'VW', false, (i, j, rng) => (i !== j && rng.next() < pVV ? wVV : 0)),
    fixed('VC>VC', 'VC', 'VC', false, (i, j, rng) => (i !== j && rng.next() < pVV ? wVV : 0)),
    fixed('VA>VW', 'VA', 'VW', false, () => wAV),
    fixed('VA>VC', 'VA', 'VC', false, () => wAV),
    ...centreEye(fixed),
    ...recognition(fixed, learning),
    // While the bird makes a sound, the cells that know it (corollary discharge) hold back the loud-sound
    // fibres of the auditory nerve, the ones that carry sound to the startle cells (16 December 2026). Its own
    // voice is no news to the ear; what it sees meanwhile still startles it. Declared last, after every
    // wired projection, so the wiring of the rest stays as it was (CD>ST, whose weight is now 0, replaced).
    fixed('CD>AN', 'CD', 'AN', true, (_i, j) => (j % FIBRES === FIBRES - 1 ? P('cd.an.w') : 0)),
    // The figure in the fovea (slice 5a): declared after everything else; nothing in it is drawn from the wiring generator.
    ...figure(fixed),
    // The figure's colour (slice 5a, 17 December 2026): after everything else; nothing in it is drawn from the wiring generator.
    ...figureColour(fixed),
    // The copy of the head's own movement (T1): after everything else; nothing in it is drawn from the wiring generator.
    ...efference(fixed),
    // The learning gate (T3a): after everything else; nothing in it is drawn from the wiring generator.
    ...fovealGate(fixed),
  ];
}

/**
 * The recognition memory's learning gate (T3a, 17 December 2026). The change transmitter (`MOD_CHANGE`)
 * is filled by the gate cells (FN) alone, no longer by the tectum's cells of the whole view: what
 * changes in the fovea opens the learning, what changes only round it does not, and the still
 * background in the fovea is written only while something in the fovea changes. Grounds: in people,
 * qualitatively, an unattended still background is not encoded, or less while something arousing
 * happens (Leclercq and Seitz 2012; Kensinger, Garoff-Eaton and Schacter 2007; from the abstracts
 * Rock and Gutman 1981, Rees et al. 1999, Mather et al. 2009; against it, from the abstract, Dewald et
 * al. 2013). In the bird nothing read says it (V). The gate cells take every inside cell of the
 * figure (FI: a colour square with change on all four sides, the inside of something moving; deep
 * tectal cells answer to such an "object", Frost, Cavanagh and Morgan 1988, from the abstract): the
 * gate still comes from the tectum, from its part that sees what the fovea sees, and only from
 * something moving in it. Not from the fovea's motion cells: over a still textured room they go on
 * firing, the camera's noise or none (measured, T3a calibration, seed 7: 23 spikes a view three
 * seconds after the fovea last moved; the inside cells 0).
 *
 * The head's own movement: a copy of every move of the fovea (EKK; T1's copy cells EK stand for
 * the fast moves only, as the saccades the source measured) drives gate-holding cells (EKG) through
 * slow synapses strong enough that they fire on for as long as the figure cells answer the head's
 * own jump over a textured room (measured, T3a calibration: the colour change cells rise again when
 * the holding cells of T1 stop and the inside cells answer until about 1.4 s after the jump; the
 * colour retina's adaptation). Slow moves too: half of the fovea's steps on Juli's path move it less
 * than a fine square in a view, and they drive the figure cells (measured: with the copy of the fast
 * moves only, the gate opened on them and the memory moved 6.7 % in ten minutes). The gate-holding
 * cells inhibit only the gate cells: what the head's own turn changes in the fovea is no news for
 * the memory, while the figure cells still see it (T1). That this inhibition is whole and lasts this
 * long is a model assumption (V); nothing read measured it.
 */
function fovealGate(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec): ProjSpec[] {
  return [
    fixed('FI>FN', 'FI', 'FN', false, () => P('fi.fn.w')),
    { ...fixed('EKK>EKG', 'EKK', 'EKG', false, () => P('ekk.ekg.w')), slow: true },
    fixed('EKG>FN', 'EKG', 'FN', true, () => P('ekg.fn.w')),
  ];
}

/**
 * The copy of the head's own movement (T1, 17 December 2026). In the pigeon, a copy of the eye's own
 * saccade inhibits the thalamofugal relay (nucleus opticus principalis thalami) and the visual wulst:
 * from 73 +- 44 ms before the saccade, for 348 +- 50 ms, by 52 +- 15 %, the same in the dark; the same
 * image motion made without the eye moving inhibits nothing (Yang, Cao, Yang and Wang 2008, Nat
 * Neurosci 11:595). In the zebrafish, an inhibitory copy of swimming reaches the tectum (Ali et al. 2023,
 * Nat Commun 14:7592). The eye tells, with every view, where the head pointed the fovea (the input
 * path; hand-written, like the eye itself): the copy cells (EK) get a current while the fovea moved
 * faster than `ek.thr`. They reach holding cells (EKI) through slow synapses: the holding cells go on
 * firing for a while after the head has stopped (the slow current decays with nx.slowTauMs). The holding
 * cells inhibit the first figure cells of the fovea, the change cells of the colour squares (FX) and the
 * motion cells (FM): what follows them (side, inside, figure colour, shape edge cells, and through them
 * the large-field cells) gets less. Only the first cells: the source measured the first relay, and an
 * inhibition at every stage would multiply through the thresholds into blindness, which the bird does
 * not show (pigeons tell shapes apart during the thrust of the head-bob as during its hold; Necker
 * 2007). The enhancement after the inhibition in the pigeon (385 ms) is not taken: it was measured in the
 * thalamofugal path, and nothing read says it for the tectum. Nothing here reaches a cell outside the
 * figure layer of the fovea; with the fovea still, or no aim in the view, the copy cells are silent and
 * every other cell spikes as without them.
 */
function efference(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec): ProjSpec[] {
  return [
    { ...fixed('EK>EKI', 'EK', 'EKI', false, () => P('ek.eki.w')), slow: true },
    fixed('EKI>FX', 'EKI', 'FX', true, () => P('eki.fx.w')),
    fixed('EKI>FM', 'EKI', 'FM', true, () => P('eki.fm.w')),
  ];
}

/**
 * The centre of the fovea (16 December 2026): its retina feeds edge cells by the rule of the
 * fovea's edge cells (`finerEye`), on a finer grid, and every complex cell takes the edge cells of
 * one orientation, both polarities, at 2 x 2 neighbouring places: an edge that shifts a little, or
 * a light side that turns dark, still drives the same complex cell. Perception only: none of these
 * synapses reaches a cell that existed before them, so nothing the bird does comes from them.
 */
function centreEye(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec): ProjSpec[] {
  const wFW = P('wc.w');
  const wFWi = P('wc.inh');
  const wWX = P('cx.wc.w');
  // Where a square of the centre lies against an edge cell's place, and on which side of its edge.
  const edgeSide = (i: number, j: number): { on: boolean; s: number; fall: number } | null => {
    const sq = Math.floor(i / 2);
    const pos = Math.floor(j / EDGE_KINDS);
    const kind = j % EDGE_KINDS;
    const dx = (sq % CENTRE_COLS) + 0.5 - ((pos % CENTRE_EDGE_COLS) * WC_STRIDE + WC_STRIDE / 2);
    const dy = Math.floor(sq / CENTRE_COLS) + 0.5 - (Math.floor(pos / CENTRE_EDGE_COLS) * WC_STRIDE + WC_STRIDE / 2);
    if (Math.abs(dx) > 2 || Math.abs(dy) > 2) return null;
    const theta = ((kind % 4) * Math.PI) / 4;
    const pol = kind < 4 ? 1 : -1;
    return { on: i % 2 === 0, s: pol * (dx * Math.cos(theta) + dy * Math.sin(theta)), fall: Math.exp(-(dx * dx + dy * dy) / 8) };
  };
  return [
    fixed('FC>WC', 'FC', 'WC', false, (i, j) => {
      const e = edgeSide(i, j);
      if (!e) return 0;
      return (e.s > 0) === e.on ? wFW * Math.abs(e.s) * e.fall : 0;
    }),
    fixed('FC>WCi', 'FC', 'WC', true, (i, j) => {
      const e = edgeSide(i, j);
      if (!e) return 0;
      return (e.s > 0) !== e.on && e.s !== 0 ? wFWi * Math.abs(e.s) * e.fall : 0;
    }),
    fixed('WC>CX', 'WC', 'CX', false, (i, j) => {
      const pos = Math.floor(i / EDGE_KINDS);
      const px = pos % CENTRE_EDGE_COLS;
      const py = Math.floor(pos / CENTRE_EDGE_COLS);
      const at = Math.floor(j / COMPLEX_KINDS);
      const cx = at % COMPLEX_COLS;
      const cy = Math.floor(at / COMPLEX_COLS);
      const same = (i % EDGE_KINDS) % COMPLEX_KINDS === j % COMPLEX_KINDS;
      return same && px - cx >= 0 && px - cx <= 1 && py - cy >= 0 && py - cy <= 1 ? wWX : 0;
    }),
  ];
}

/**
 * The recognition memory (16 December 2026), as the intermediate medial mesopallium and the
 * visual association areas of the bird's pallium. Large-field cells sum the centre's complex cells,
 * the fovea's edge cells and its light cells over large parts of the view (measured: point-like
 * cells change more between two poses of one head than between two people; sums over large fields
 * keep a person's layout). They reach the memory's cells through synapses that learn what is seen
 * often and in a row, while something in the view changes (the change transmitter, nothing else: no
 * reward, no fright, no arousal). Its slow recurrent synapses keep a group firing a moment after the view
 * changes, so successive views of one thing (a turning head) come to drive the same cells
 * (Földiák 1991), and a part of a learned view calls up the rest. Its synapses go only into
 * itself: nothing the bird does comes from it. Who is familiar, the code does not know; only the
 * synapses do.
 */
function recognition(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec, learning: PlasticSpec): ProjSpec[] {
  // Large-field cell j: feature floor(j / LF_GAINS), gain step^(m - (LF_GAINS - 1) / 2) for m = j % LF_GAINS.
  const step = P('lf.gainStep');
  const gain = (j: number): number => step ** ((j % LF_GAINS) - (LF_GAINS - 1) / 2);
  const feature = (j: number): number => Math.floor(j / LF_GAINS);
  const wCX = P('lf.cx.w');
  // Normalization: every cell of a source also inhibits the large-field cells of all that source's
  // features by `lf.norm` times the mean feature, so a large-field cell answers to how strong its
  // feature is against the others (the layout of a face), hardly to how bright or sharp the whole
  // view is (Carandini and Heeger 2012). Inhibitory currents outlast excitatory ones (`nx.inhTauMs`).
  const norm = (P('lf.norm') * P('nx.excTauMs')) / P('nx.inhTauMs');
  const isCX = (j: number): boolean => feature(j) < LF_CX_FEATURES;
  const pIn = P('rm.in.p');
  const wIn = P('rm.in.w');
  const sigmaIn = P('rm.in.sigma');
  const wMaxIn = P('rm.in.wMax');
  const input: ProjSpec['weight'] = (_i, _j, rng) => (rng.next() < pIn ? Math.min(wMaxIn, wIn * Math.exp(sigmaIn * rng.normal(0, 1))) : 0);
  const pRec = P('rm.rec.p');
  const wRec = P('rm.rec.w');
  const pEI = P('rm.ei.p');
  const wEI = P('rm.ei.w');
  const pIE = P('rm.ie.p');
  const wIE = P('rm.ie.w');
  const learn: PlasticSpec = {
    rate: 0,
    baseline: 0,
    maxGain: P('rm.learn.maxGain'),
    eligTauMs: P('rm.learn.eligTauMs'),
    driftTauMs: P('rm.learn.driftDays') * 86_400_000,
    consolidateTauMs: P('rm.learn.consolidateDays') * 86_400_000,
    mods: [{ slot: MOD_CHANGE, rate: P('rm.learn.rate'), baseline: 0 }],
    scaleTotal: P('rm.learn.scaleEveryMs'),
  };
  return [
    // Every complex cell of one orientation, wherever it lies in the centre.
    fixed('CX>LF', 'CX', 'LF', false, (i, j) => (feature(j) === i % COMPLEX_KINDS ? wCX * gain(j) : 0)),
    // The fovea's edge and light cells reach the large-field cells only through the figure's cells,
    // which pass them only where something just moved (slice 5a, `figure`).
    fixed('CX>LFi', 'CX', 'LF', true, (_i, j) => (isCX(j) ? (norm * wCX * gain(j)) / LF_CX_FEATURES : 0)),
    { ...fixed('LF>RM', 'LF', 'RM', false, input), plastic: learn },
    { ...fixed('RM>RM', 'RM', 'RM', false, (i, j, rng) => (i !== j && rng.next() < pRec ? wRec : 0)), slow: true, plastic: { ...learn, mods: [{ slot: MOD_CHANGE, rate: P('rm.rec.learnRate'), baseline: 0 }] } },
    fixed('RM>RMI', 'RM', 'RMI', false, (_i, _j, rng) => (rng.next() < pEI ? wEI : 0)),
    fixed('RMI>RM', 'RMI', 'RM', true, (_i, _j, rng) => (rng.next() < pIE ? wIE : 0)),
    // From the recognition memory into the bird's own regions (slice 4, 16 December 2026): only
    // silent contacts at first (no synapse carries current), so a familiar sight changes nothing
    // until experience has grown them. They grow by the rules those regions already learn by:
    // onto the arousal nucleus like the shape memory's synapses (what came before something that
    // mattered, or before a good outcome, comes to arouse); onto the social drive like the
    // contact call's synapses (a voice answering while this sight was there). Nothing names a
    // person or says what to do on seeing one.
    { ...fixed('RM>LC', 'RM', 'LC', false, () => 0), plastic: learning, silent: { p: P('rm.lc.silentP'), cap: P('rm.lc.cap') } },
    {
      ...fixed('RM>SOC', 'RM', 'SOC', false, () => 0),
      plastic: {
        rate: 0,
        baseline: 0,
        maxGain: 1,
        eligTauMs: P('rm.soc.eligTauMs'),
        driftTauMs: P('rm.soc.driftDays') * 86_400_000,
        consolidateTauMs: P('rm.soc.consolidateDays') * 86_400_000,
        mods: [{ slot: MOD_REPLY, rate: P('rm.soc.learnRate'), baseline: P('rm.soc.replyBaseline') }],
      },
      silent: { p: P('rm.soc.silentP'), cap: P('rm.soc.cap') },
    },
  ];
}

/**
 * The figure in the fovea (slice 5a, 16 December 2026). Every place of the fovea's edge cells has
 * a motion cell (FM), as the motion cells of the optic tectum's middle and deep layers: it takes
 * the light cells of its 3 x 3 squares through synapses that tire at once and recover slowly, so it
 * answers to light that changes, not to light that stays, and a place that changes again and
 * again (a curtain, a screen) tires it (Frost and Nakayama 1983; stimulus-specific adaptation in the
 * tectum, Dutta and Gutfreund 2014). A pool of fast inhibitory cells (FMI) is driven by all of
 * them and holds the motion cells and the shape cells back when most of the fovea changes at once
 * (the eye moved, the picture jumped): what moves with everything else is no news (the inhibitory
 * surround of the tectum's motion cells). Shape edge cells (FE, one per edge cell) take their edge
 * cell and, through slow synapses, the motion cells of the place and its eight neighbours; neither
 * alone brings them to fire (as the cells of the order of sounds): an edge where something just
 * moved. Only through them does the fovea reach the large-field cells of the recognition memory, so
 * a still room is not learned and the one moving in front of it is. The fovea's light cells no
 * longer reach the large-field cells at all: their light is measured against the mean of the whole
 * fovea, so the wall behind a face changes what they say of the face (measured, slice 5a, seed 7:
 * the familiarity a face drew through them fell by about 0.08 in front of another wall, through
 * the shape edge cells by at most 0.01); the large-field cells that summed them stay, silent. The
 * centre's complex cells still reach the large-field cells, but too weakly alone; the slow synapses
 * of the motion cells under the centre bring those over threshold. The motion cells' slow synapses
 * tire at once, so their trace has a ceiling: alone it seldom brings a cell to fire (measured, seed
 * 7, edges and centre cut off: shape edge cells 0 Hz with a person at the desk, 0.12 Hz in the five
 * seconds after one appears; the centre's large-field cells 0.1 Hz). Which cells
 * together stand for a figure is a model assumption (V): the sources read do not say where in the
 * bird's brain this meeting happens. The recognition memory's learning gate is opened by the
 * figure's inside cells (`fovealGate`, T3a), no longer by the tectum's spikes of the whole view.
 * Perception only: nothing here reaches a cell that existed before the recognition memory.
 */
function figure(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec): ProjSpec[] {
  const step = P('lf.gainStep');
  const gain = (j: number): number => step ** ((j % LF_GAINS) - (LF_GAINS - 1) / 2);
  const feature = (j: number): number => Math.floor(j / LF_GAINS);
  const isCX = (j: number): boolean => feature(j) < LF_CX_FEATURES;
  const isFE = (j: number): boolean => feature(j) >= LF_CX_FEATURES && feature(j) < LF_CX_FEATURES + LF_WS_FEATURES;
  const norm = (P('lf.norm') * P('nx.excTauMs')) / P('nx.inhTauMs');
  // The place (of the edge cells' grid) a fine square of the fovea lies in; whether two places are the same or neighbours.
  const placeOf = (sq: number): number => Math.floor(Math.floor(sq / FOVEA_COLS) / WS_STRIDE) * EDGE_COLS + Math.floor((sq % FOVEA_COLS) / WS_STRIDE);
  const near = (a: number, b: number): boolean => Math.abs((a % EDGE_COLS) - (b % EDGE_COLS)) <= 1 && Math.abs(Math.floor(a / EDGE_COLS) - Math.floor(b / EDGE_COLS)) <= 1;
  // The places whose middle lies in the centre of the fovea (the centre is the middle `eye.centre.span / eye.fovea.span` of it, both ways).
  const share = P('eye.centre.span') / P('eye.fovea.span');
  const inCentre = (pos: number): boolean => {
    const x = ((pos % EDGE_COLS) * WS_STRIDE + WS_STRIDE / 2) / FOVEA_COLS;
    const y = (Math.floor(pos / EDGE_COLS) * WS_STRIDE + WS_STRIDE / 2) / FOVEA_ROWS;
    return Math.abs(x - 0.5) <= share / 2 && Math.abs(y - 0.5) <= share / 2;
  };
  const wFE = P('lf.fe.w');
  const wIF = P('fmi.fig.w');
  // The motion cells' slow synapses onto the shape cells and the large-field cells (see above).
  const trace = { use: P('fm.fig.use'), recoverMs: P('fm.fig.recoverMs'), slow: true };
  return [
    { ...fixed('FG>FM', 'FG', 'FM', false, (i, j) => (placeOf(Math.floor(i / 2)) === j ? P('fg.fm.w') : 0)), use: P('fg.fm.use'), recoverMs: P('fg.fm.recoverMs') },
    fixed('FM>FMI', 'FM', 'FMI', false, () => P('fm.fmi.w')),
    { ...fixed('FM>FMIs', 'FM', 'FMI', false, () => P('fm.fmi.slowW')), slow: true },
    fixed('FMI>FM', 'FMI', 'FM', true, () => P('fmi.fm.w')),
    fixed('WS>FE', 'WS', 'FE', false, (i, j) => (i === j ? P('ws.fe.w') : 0)),
    { ...fixed('FM>FE', 'FM', 'FE', false, (i, j) => (near(i, Math.floor(j / EDGE_KINDS)) ? P('fm.fe.w') : 0)), ...trace },
    fixed('FMI>FE', 'FMI', 'FE', true, () => wIF),
    // Onto the large-field cells as the fovea's edge and light cells reached them before: one
    // orientation (both polarities) per block of places; one kind of light per block of squares.
    fixed('FE>LF', 'FE', 'LF', false, (i, j) => {
      const pos = Math.floor(i / EDGE_KINDS);
      const block = Math.floor(Math.floor(pos / EDGE_COLS) / LF_WS_BLOCK) * LF_WS_COLS + Math.floor((pos % EDGE_COLS) / LF_WS_BLOCK);
      return feature(j) === LF_CX_FEATURES + block * 4 + ((i % EDGE_KINDS) % 4) ? wFE * gain(j) : 0;
    }),
    fixed('FE>LFi', 'FE', 'LF', true, (_i, j) => (isFE(j) ? (norm * wFE * gain(j)) / LF_WS_FEATURES : 0)),
    { ...fixed('FM>LF', 'FM', 'LF', false, (i, j) => (isCX(j) && inCentre(i) ? P('fm.lf.w') : 0)), ...trace },
  ];
}

/** The bands of rows the figure colour cells' large-field cells sum over. */
const FK_BANDS = 4;

/**
 * The figure's colour (slice 5a, 17 December 2026). A face with few edges (light skin, fair hair)
 * gives the shape edge cells little to pass; what tells it from another face is its colour and
 * lightness. Colour and luminance cells are their own group in the tectofugal path: in the front
 * of the nucleus rotundus, apart from the motion cells (Wang, Jiang and Frost 1993, as cited by
 * Cook, Patton and Shimizu 2013), and lesions of the front of the entopallium take colour
 * discrimination, of its back hardly (Cook, Patton and Shimizu 2013). Every colour square of the
 * fovea has six figure colour cells (FK; redder, greener, bluer, yellower, lighter, darker): the
 * eye gives each a current below its threshold (retina.ts, FigureColourRetina), so colour alone
 * fires none of them, and the wall behind a face does not change it. What brings them over is the
 * square's inside cell (FI): it fires when something changed on all four of the square's sides
 * (left, right, above, below): a side cell (FD) for each, taking the change cells (FX) of the
 * squares within `fi.reach` along the square's row or column. That is the inside of a moving
 * thing, not the wall round it: a wall square beside a face has change toward the face, below it
 * (the shoulders) and maybe beside it, not above (measured with three sides of four: the wall
 * between a head and its shoulders counted as inside). The change cells measure hue and lightness
 * as the figure colour cells do, not light against the mean of the fovea: with the fovea's motion
 * cells as the source of the sides, a dark head moving in front of a light wall made the whole wall
 * seem to move (measured, seed 7: motion cells over the wall at 14 Hz) and the wall counted as
 * inside as often as the face. Deep tectal cells answer to a figure made only by motion, an
 * "object", and not to the same motion as a "hole" (Frost, Cavanagh and Morgan 1988, from the
 * abstract): the side the motion surrounds is the figure. Which cells count the sides is a model
 * assumption (V). The side and inside cells' slow synapses tire at once (as the figure's other
 * slow synapses), so a side gives at most a ceiling, however much changed on it, and the inside
 * cell counts sides. The wide inhibitory cells hold the side cells back when most of the fovea
 * changes at once. The figure colour cells reach the large-field cells that summed the fovea's
 * light before (silent since the shape edge cells replaced them): one feature per kind in each of
 * four bands of rows of the fovea, from the top (`lf.gains` gains each). Bands of rows, not
 * quarters: a face is much the same left and right, not top and bottom, and a face at the side of
 * the fovea gives the same features as in its middle (measured with quarters: a dark-skinned face
 * at the edge of the fovea read as familiar as the one seen for days). The large-field cells and
 * the save stay as they were.
 */
function figureColour(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec): ProjSpec[] {
  const step = P('lf.gainStep');
  const gain = (j: number): number => step ** ((j % LF_GAINS) - (LF_GAINS - 1) / 2);
  const feature = (j: number): number => Math.floor(j / LF_GAINS);
  const first = LF_CX_FEATURES + LF_WS_FEATURES;
  // The large-field cells that summed the fovea's light: as many features as six kinds in four bands of rows.
  if (LF_FG_FEATURES !== FK_BANDS * FIGURE_COLOUR_KINDS) throw new Error('figure colour: the large-field cells no longer fit six kinds in four bands of rows');
  const isFK = (j: number): boolean => feature(j) >= first;
  const norm = (P('lf.norm') * P('nx.excTauMs')) / P('nx.inhTauMs');
  const reach = P('fi.reach');
  // Whether colour square p lies on side s (0 left, 1 right, 2 above, 3 below) of colour square c, within reach, in its row or column.
  const onSide = (p: number, c: number, s: number): boolean => {
    const dx = (p % COLOUR_COLS) - (c % COLOUR_COLS);
    const dy = Math.floor(p / COLOUR_COLS) - Math.floor(c / COLOUR_COLS);
    if (s < 2) return dy === 0 && (s === 0 ? dx < 0 : dx > 0) && Math.abs(dx) <= reach;
    return dx === 0 && (s === 2 ? dy < 0 : dy > 0) && Math.abs(dy) <= reach;
  };
  // One band of rows of the fovea per block of kinds, from the top: a face is much the same left and right, not top and bottom (hair, eyes, mouth, chin).
  const band = (c: number): number => Math.floor((FK_BANDS * Math.floor(c / COLOUR_COLS)) / COLOUR_ROWS);
  const wFK = P('lf.fk.w');
  const trace = { use: P('fm.fig.use'), recoverMs: P('fm.fig.recoverMs'), slow: true };
  return [
    { ...fixed('FX>FD', 'FX', 'FD', false, (i, j) => (onSide(i, Math.floor(j / 4), j % 4) ? P('fx.fd.w') : 0)), ...trace },
    fixed('FMI>FD', 'FMI', 'FD', true, () => P('fmi.fig.w')),
    { ...fixed('FD>FI', 'FD', 'FI', false, (i, j) => (Math.floor(i / 4) === j ? P('fd.fi.w') : 0)), ...trace },
    { ...fixed('FI>FK', 'FI', 'FK', false, (i, j) => (Math.floor(j / FIGURE_COLOUR_KINDS) === i ? P('fi.fk.w') : 0)), ...trace },
    fixed('FK>LF', 'FK', 'LF', false, (i, j) => (feature(j) === first + band(Math.floor(i / FIGURE_COLOUR_KINDS)) * FIGURE_COLOUR_KINDS + (i % FIGURE_COLOUR_KINDS) ? wFK * gain(j) : 0)),
    fixed('FK>LFi', 'FK', 'LF', true, (_i, j) => (isFK(j) ? (norm * wFK * gain(j)) / LF_FG_FEATURES : 0)),
  ];
}

/**
 * The finer eye (11 December 2026): the fovea's retina feeds edge cells of the visual wulst
 * (thalamofugal path; the relay of the dorsal thalamus is folded into these synapses), the coarse
 * retina feeds motion cells, edges and colour feed a shape memory whose synapses learn what is
 * seen often, and the shape memory reaches the arousal nucleus through synapses that learn like
 * those of the visual memory (a familiar shape stops arousing, a strange one does not).
 */
function finerEye(fixed: (key: string, pre: PopKey, post: PopKey, inhibitory: boolean, weight: ProjSpec['weight']) => ProjSpec, learning: PlasticSpec): ProjSpec[] {
  const random = (p: number, w: number): ProjSpec['weight'] => (_i, _j, rng) => (rng.next() < p ? w : 0);
  const wFW = P('fg.ws.w');
  const wFWi = P('fg.ws.inh');
  // Where a fine square lies against an edge cell's place, and on which side of its edge.
  const edgeSide = (i: number, j: number): { on: boolean; s: number; fall: number } | null => {
    const sq = Math.floor(i / 2);
    const pos = Math.floor(j / EDGE_KINDS);
    const kind = j % EDGE_KINDS;
    const dx = (sq % FOVEA_COLS) + 0.5 - ((pos % EDGE_COLS) * WS_STRIDE + WS_STRIDE / 2);
    const dy = Math.floor(sq / FOVEA_COLS) + 0.5 - (Math.floor(pos / EDGE_COLS) * WS_STRIDE + WS_STRIDE / 2);
    if (Math.abs(dx) > 2 || Math.abs(dy) > 2) return null;
    const theta = ((kind % 4) * Math.PI) / 4;
    const pol = kind < 4 ? 1 : -1;
    return { on: i % 2 === 0, s: pol * (dx * Math.cos(theta) + dy * Math.sin(theta)), fall: Math.exp(-(dx * dx + dy * dy) / 8) };
  };
  const wFast = P('md.fast.w');
  const wSlow = P('md.slow.w');
  const wMG = P('md.gz.w');
  // The square a thing moving in direction d (0 right, 1 left, 2 down, 3 up) comes from; -1 at the edge.
  const upstream = (sq: number, d: number): number => {
    const c = sq % EYE_COLS;
    const r = Math.floor(sq / EYE_COLS);
    const [uc, ur] = d === 0 ? [c - 1, r] : d === 1 ? [c + 1, r] : d === 2 ? [c, r - 1] : [c, r + 1];
    return uc < 0 || uc >= EYE_COLS || ur < 0 || ur >= EYE_ROWS ? -1 : ur * EYE_COLS + uc;
  };
  const pIn = P('vm.in.p');
  const wIn = P('vm.in.w');
  const sigmaIn = P('vm.in.sigma');
  const wMaxIn = P('vm.in.wMax');
  const shapeIn: ProjSpec['weight'] = (_i, _j, rng) => (rng.next() < pIn ? Math.min(wMaxIn, wIn * Math.exp(sigmaIn * rng.normal(0, 1))) : 0);
  // Seen together, linked: while the bird looks, an edge or colour cell and a shape cell that
  // fire together strengthen their synapse (Hebb). No reward or fright is needed for it.
  const shape: PlasticSpec = {
    rate: 0,
    baseline: 0,
    maxGain: P('vm.learn.maxGain'),
    eligTauMs: P('vm.learn.eligTauMs'),
    driftTauMs: P('vm.learn.driftDays') * 86_400_000,
    consolidateTauMs: P('vm.learn.consolidateDays') * 86_400_000,
    mods: [{ slot: MOD_LOOK, rate: P('vm.learn.rate'), baseline: 0 }],
    scaleTotal: P('vm.learn.scaleEveryMs'),
  };
  return [
    // The farther a square lies from the edge line, the stronger its synapse (an odd, balanced
    // receptive field: an even surface excites and inhibits the cell equally).
    fixed('FG>WS', 'FG', 'WS', false, (i, j) => {
      const e = edgeSide(i, j);
      if (!e) return 0;
      return (e.s > 0) === e.on ? wFW * Math.abs(e.s) * e.fall : 0;
    }),
    fixed('FG>WSi', 'FG', 'WS', true, (i, j) => {
      const e = edgeSide(i, j);
      if (!e) return 0;
      return (e.s > 0) !== e.on && e.s !== 0 ? wFWi * Math.abs(e.s) * e.fall : 0;
    }),
    // Motion: what is in this square now (fast) meets what was in the square it came from (slow).
    fixed('RG>MD', 'RG', 'MD', false, (i, j) => (Math.floor(i / 2) === Math.floor(j / MOTION_DIRS) ? wFast : 0)),
    { ...fixed('RG>MDs', 'RG', 'MD', false, (i, j) => (Math.floor(i / 2) === upstream(Math.floor(j / MOTION_DIRS), j % MOTION_DIRS) ? wSlow : 0)), slow: true },
    fixed('MD>GZL', 'MD', 'GZL', false, (i) => (i % MOTION_DIRS === 1 ? wMG : 0)),
    fixed('MD>GZR', 'MD', 'GZR', false, (i) => (i % MOTION_DIRS === 0 ? wMG : 0)),
    { ...fixed('WS>VM', 'WS', 'VM', false, shapeIn), plastic: shape },
    { ...fixed('CO>VM', 'CO', 'VM', false, shapeIn), plastic: shape },
    fixed('VM>VMI', 'VM', 'VMI', false, random(P('vm.ei.p'), P('vm.ei.w'))),
    fixed('VMI>VM', 'VMI', 'VM', true, random(P('vm.ie.p'), P('vm.ie.w'))),
    {
      ...fixed('VM>LC', 'VM', 'LC', false, random(P('vm.lc.p'), P('vm.lc.w'))),
      use: P('ve.lc.use'),
      recoverMs: P('ve.lc.recoverMs'),
      plastic: learning,
      silent: { p: P('ve.lc.silentP'), cap: P('vm.lc.w') },
    },
  ];
}

const clamp01 = (x: number): number => (x < 0 ? 0 : x > 1 ? 1 : x);

export class NeuralBrain {
  readonly net: Net;
  private readonly rng: Rng;
  private arousal = 0;
  private significance = 0;
  /** Fear above the threshold of the stress axis lived through since it was last taken (`takeFear`): level times seconds. */
  private fearS = 0;
  /** Dopamine reaching this circuit (relative to rest: > 0 a burst, < 0 a pause). */
  private dopamine = 0;
  /** Level of the reply transmitter (0..1); momentary, not saved. */
  private reply = 0;
  /** Level of the change transmitter (0..1), the recognition memory's third factor; momentary, not saved. */
  private change = 0;
  /** Familiarity of what is seen now (see `recognitionGain`), blended as the regions' rates are. */
  private familiar = 1;
  private lfSenders: Int32Array | null = null;
  private stBurst = 0;
  private stHigh = false;
  private stPeak = 0;
  private stWaitMs = 0;
  private dmBurst = 0;
  private dmHigh = false;
  private hsBurst = 0;
  private hsHigh = false;
  private pgBurst = 0;
  private pgHigh = false;
  /** Burst readouts of the whistle and chatter generators. */
  private readonly play = { VW: { burst: 0, high: false }, VC: { burst: 0, high: false } };
  private livedS = 0;
  private readonly rates: Record<string, number> = {};
  private readonly slot: Record<PopKey, number>;
  private readonly an: { start: number; n: number };
  private readonly l: { start: number; n: number };
  private readonly st: { start: number; n: number };
  private readonly soc: { start: number; n: number };
  private readonly hs: { start: number; n: number };
  private readonly sal: { start: number; n: number };
  private readonly pg: { start: number; n: number };
  private readonly vw: { start: number; n: number };
  private readonly vc: { start: number; n: number };
  private readonly va: { start: number; n: number };
  /**
   * How much more or less excitable each waking cell is than the others (current). Drawn from its
   * own stream: the brain's wiring stream is not touched, so every synapse wired before these cells
   * keeps its place (a saved brain loads).
   */
  private readonly vaBias: number[];
  private readonly cd: { start: number; n: number };
  private readonly rg: { start: number; n: number };
  private readonly sd: { start: number; n: number };
  private readonly rn: { start: number; n: number };
  private readonly tn: { start: number; n: number };
  private readonly fg: { start: number; n: number };
  private readonly co: { start: number; n: number };
  private readonly fc: { start: number; n: number };
  private readonly fk: { start: number; n: number };
  private readonly fx: { start: number; n: number };
  private readonly ek: { start: number; n: number };
  private readonly ekk: { start: number; n: number };
  /** Where the fovea pointed in the last view handed over (aim units, -1..1), null when that view had no aim. */
  private lastAim: [number, number] | null = null;
  private readonly figureRetina = new FigureColourRetina();
  private readonly foveaRetina = new FoveaRetina();
  private readonly centreRetina = new FoveaRetina(CENTRE_CELLS);
  /**
   * The eye's view that waits to be lived through: retina currents and how long they hold, ms;
   * the currents of the fovea's retina and of the colour cells when the eye sent the finer view,
   * and of the centre's retina when it sent the centre.
   */
  private sight: { ms: number; cur: Float64Array; fg: Float64Array | null; co: Float64Array | null; fc: Float64Array | null; fk: Float64Array | null; fx: Float64Array | null; ek: number; ekk: number }[] = [];
  private eyeOpen = false;
  /** The cells of the centre of the fovea are awake (the eye is open and sends the centre). */
  private centreAwake = false;
  /** ms left of the view the retina shows now; ms since the last one ran out. */
  private sightMs = 0;
  private blindMs = 0;
  private gzL = 0;
  private gzR = 0;
  private readonly retina = new Retina();
  /** The view of the bird's own surroundings that waits to be lived through: light of every direction and how long it holds, ms. */
  private near: { ms: number; cells: number[] }[] = [];
  private readonly nearRetina = new Retina(NEAR_DIRS);
  private readonly nearCur = new Float64Array(NEAR_DIRS * 2);
  /** What the eye shows of the surroundings now, ms it still holds, and whether the retina has got used to it (silent). */
  private nearLast: number[] = nearEmpty();
  private nearMs = 0;
  private nearQuiet = true;
  /**
   * What the senses handed over last and how the first cells of each sense answer, per band,
   * square or direction: firing in Hz, averaged like the region rates. Only for the panel to
   * show; nothing in the brain reads it back.
   */
  private readonly sensed = {
    bandsDb: new Float64Array(BANDS).fill(-200),
    light: new Float64Array(EYE_CELLS),
    foveaLight: new Float64Array(FOVEA_CELLS),
    rgb: new Float64Array(COLOUR_CELLS * 3),
    fg: new Float64Array(FOVEA_CELLS * 2),
    colour: new Float64Array(COLOUR_CELLS * 4),
    ws: new Float64Array(EDGE_COLS * EDGE_ROWS * EDGE_KINDS),
    md: new Float64Array(EYE_CELLS * MOTION_DIRS),
    vm: new Float64Array(P('vm.exc')),
    an: new Float64Array(BANDS),
    l: new Float64Array(BANDS),
    rg: new Float64Array(EYE_CELLS * 2),
    te: new Float64Array(EYE_CELLS),
    rn: new Float64Array(NEAR_DIRS * 2),
    tn: new Float64Array(NEAR_DIRS),
  };
  private lightSeen = false;
  private foveaSeen = false;

  /**
   * The gate of the contact call's synapses (SOC > DM): its baseline is the answer the bird
   * expects after a call, from what it sees alive right now (`listen`).
   */
  private readonly callGate: ModGate;

  /**
   * The synapses of a learning projection as a newly wired brain of `seed` has them: the sending cell
   * of each (within its population) and its wired weight, in the order a save holds them. For the save
   * migration that puts some of them back as they were wired (`persist/migrate.ts`). Wires a whole brain.
   */
  static wired(seed: number, key: string): { senders: Int32Array; w0: Float64Array } {
    const net = new NeuralBrain(seed, null).net;
    return { senders: net.senders(key), w0: Float64Array.from(net.wiredWeights(key)) };
  }
  /** `seed` is the bird's own seed: it fixes the wiring. `saved` continues an earlier life. */
  constructor(seed: number, saved: NeuroState | null) {
    const projs = projections();
    this.callGate = projs.find((p) => p.key === 'SOC>DM')?.plastic?.mods?.[0] as ModGate;
    this.net = new Net(populations(), projs, new Rng(deriveSeed(seed, 'neuro-wiring')), {
      excTauMs: P('nx.excTauMs'),
      inhTauMs: P('nx.inhTauMs'),
      slowTauMs: P('nx.slowTauMs'),
      traceTauMs: P('nx.traceTauMs'),
      plasticEveryMs: P('nx.plasticEveryMs'),
      // This net saves its weights and some cells (`exportState`), never its whole momentary state.
      learnerTracesOnly: true,
    });
    this.slot = Object.fromEntries(POPULATIONS.map((k) => [k, this.net.popSlot(k)])) as Record<PopKey, number>;
    this.an = this.net.range('AN');
    this.l = this.net.range('L');
    this.st = this.net.range('ST');
    this.soc = this.net.range('SOC');
    this.hs = this.net.range('HS');
    this.sal = this.net.range('SAL');
    this.pg = this.net.range('PG');
    this.vw = this.net.range('VW');
    this.vc = this.net.range('VC');
    this.va = this.net.range('VA');
    const vaRng = new Rng(deriveSeed(seed, 'neuro-wake-bias'));
    this.vaBias = Array.from({ length: this.va.n }, () => vaRng.uniform(-VA_SPREAD, VA_SPREAD));
    this.cd = this.net.range('CD');
    this.rg = this.net.range('RG');
    this.sd = this.net.range('SD');
    this.rn = this.net.range('RN');
    this.tn = this.net.range('TN');
    this.fg = this.net.range('FG');
    this.co = this.net.range('CO');
    this.fc = this.net.range('FC');
    this.fk = this.net.range('FK');
    this.fx = this.net.range('FX');
    this.ek = this.net.range('EK');
    this.ekk = this.net.range('EKK');
    this.nearRetina.adaptTo(this.nearLast);
    for (const k of VISUAL) this.net.setDormant(this.slot[k], true);
    for (const k of CENTRE_POPS) this.net.setDormant(this.slot[k], true);
    for (const k of POPULATIONS) this.rates[k] = 0;
    let rng = new Rng(deriveSeed(seed, 'neuro'));
    if (saved && Array.isArray(saved.rng) && saved.livedS > 0 && this.net.importWeights(saved.weights, GROWN_LATER)) {
      rng = new Rng(saved.rng);
      this.livedS = saved.livedS;
      const hs = saved.hs;
      if (hs && typeof hs.burst === 'number' && Number.isFinite(hs.burst) && typeof hs.high === 'boolean' && this.net.importCells('HS', hs.cells)) {
        this.hsBurst = hs.burst;
        this.hsHigh = hs.high;
      }
      const pg = saved.pg;
      if (pg && typeof pg.burst === 'number' && Number.isFinite(pg.burst) && typeof pg.high === 'boolean' && this.net.importCells('PG', pg.cells)) {
        this.pgBurst = pg.burst;
        this.pgHigh = pg.high;
      }
      for (const k of ['VW', 'VC'] as const) {
        const g = k === 'VW' ? saved.vw : saved.vc;
        if (g && typeof g.burst === 'number' && Number.isFinite(g.burst) && typeof g.high === 'boolean' && this.net.importCells(k, g.cells)) this.play[k] = { burst: g.burst, high: g.high };
      }
      if (saved.va) this.net.importCells('VA', saved.va.cells);
      const level = (x: unknown): number => (typeof x === 'number' && Number.isFinite(x) ? clamp01(x) : 0);
      this.significance = level(saved.levels?.fear);
      this.arousal = level(saved.levels?.arousal);
    }
    this.rng = rng;
  }

  /** Current of an auditory nerve fibre for a band level: nothing below its threshold. */
  static fibreCurrent(levelDb: number, fibre: number): number {
    const over = levelDb - (THR_LOW + THR_STEP * fibre);
    return over <= 0 ? 0 : 1 + DRIVE_MAX * Math.min(1, over / RANGE_DB);
  }

  /**
   * Hands over what the eye shows for the next `dtS` seconds: the light level of every square
   * of the view (see retina.ts). It is lived through, together with the sound of the same time,
   * in `listen`.
   */
  see(cells: readonly number[], dtS: number, fovea?: readonly number[], colour?: readonly number[], centre?: readonly number[], aim?: readonly number[]): void {
    const cur = this.retina.currents(cells, dtS, new Float64Array(EYE_CELLS * 2));
    for (let i = 0; i < EYE_CELLS; i++) this.sensed.light[i] = cells[i] ?? 0;
    this.lightSeen = true;
    let fg: Float64Array | null = null;
    let co: Float64Array | null = null;
    let fk: Float64Array | null = null;
    let fx: Float64Array | null = null;
    if (fovea && fovea.length === FOVEA_CELLS) {
      fg = this.foveaRetina.currents(fovea, dtS, new Float64Array(FOVEA_CELLS * 2));
      this.sensed.foveaLight.set(fovea);
      this.foveaSeen = true;
    }
    if (colour && colour.length === COLOUR_CELLS * 3) {
      co = colourCurrents(colour, new Float64Array(COLOUR_CELLS * 4));
      fk = new Float64Array(COLOUR_CELLS * FIGURE_COLOUR_KINDS);
      fx = new Float64Array(COLOUR_CELLS);
      this.figureRetina.currents(colour, cells, dtS, fk, fx);
      this.sensed.rgb.set(colour);
    }
    const fc = centre && centre.length === CENTRE_CELLS ? this.centreRetina.currents(centre, dtS, new Float64Array(CENTRE_CELLS * 2)) : null;
    // The copy of the head's movement: how fast the fovea moved since the last view (aim units per second).
    let ek = 0;
    // And of every move of it, however slow (T3a): it holds only the learning gate.
    let ekk = 0;
    if (aim && aim.length === 2 && Number.isFinite(aim[0]) && Number.isFinite(aim[1])) {
      const now: [number, number] = [aim[0] as number, aim[1] as number];
      if (this.lastAim && dtS > 0) {
        const speed = Math.hypot(now[0] - this.lastAim[0], now[1] - this.lastAim[1]) / dtS;
        if (speed > P('ek.thr')) ek = P('ek.drive');
        if (speed > 0) ekk = P('ek.drive');
      }
      this.lastAim = now;
    } else {
      this.lastAim = null;
    }
    this.sight.push({ ms: Math.max(1, Math.min(MAX_STEPS, Math.round(dtS * 1000))), cur, fg, co, fc, fk, fx, ek, ekk });
    // Nobody lived through what was handed over (the brain was not stepped): keep the newest.
    let queued = 0;
    for (const f of this.sight) queued += f.ms;
    while (this.sight.length > 1 && queued > SIGHT_QUEUE_MAX_MS) queued -= (this.sight.shift() as { ms: number }).ms;
  }

  /**
   * Hands over what the eye shows of the bird's own surroundings for the next `dtS` seconds: the
   * light of every direction round the head (see near.ts). It is lived through in `listen`, in
   * the order handed over, after whatever was handed over before it.
   */
  seeNear(cells: readonly number[], dtS: number): void {
    this.near.push({ ms: Math.max(1, Math.min(MAX_STEPS, Math.round(dtS * 1000))), cells: cells.slice(0, NEAR_DIRS) });
    let queued = 0;
    for (const f of this.near) queued += f.ms;
    while (this.near.length > 1 && queued > NEAR_QUEUE_MAX_MS) queued -= (this.near.shift() as { ms: number }).ms;
  }

  /** true while the eye has something of the surroundings still to live through (a view waiting, or one the retina has not got used to yet). */
  nearBusy(): boolean {
    return this.near.length > 0 || this.nearMs > 0 || !this.nearQuiet;
  }

  /**
   * The bird itself moved, and with it where things round it lie: the retina takes the view from
   * the new place as it is, without seeing it as a change (what the bird's own movement does to
   * the view is expected, as the efference copy does in a real brain). Only while nothing waits.
   */
  settleNear(cells: readonly number[]): void {
    if (this.nearBusy()) return;
    this.nearLast = cells.slice(0, NEAR_DIRS);
    this.nearRetina.adaptTo(this.nearLast);
    this.net.ext.fill(0, this.rn.start, this.rn.start + this.rn.n);
  }

  /** One millisecond of the view of the surroundings: the next view when the current one has run out. */
  private lookNear(): void {
    if (this.nearMs <= 0) {
      const next = this.near.shift();
      if (next) {
        this.nearLast = next.cells;
        this.nearShow(next.ms);
      } else if (!this.nearQuiet) {
        // Nothing new: the eye goes on looking at what is there, and gets used to it.
        this.nearShow(NEAR_FRAME_MS);
      }
    }
    if (this.nearMs > 0) this.nearMs -= 1;
  }

  /** The retina of the surroundings looks at the last view for `ms`: its currents, until it has got used to it. */
  private nearShow(ms: number): void {
    const cur = this.nearRetina.currents(this.nearLast, ms / 1000, this.nearCur);
    let any = false;
    for (let i = 0; i < cur.length; i++) {
      if ((cur[i] as number) > 0) {
        any = true;
        break;
      }
    }
    this.net.ext.set(cur, this.rn.start);
    this.nearQuiet = !any;
    this.nearMs = ms;
  }

  /** true while the cells of seeing are awake (the eye delivered a view not long ago). */
  get seeing(): boolean {
    return this.eyeOpen;
  }

  /** One millisecond of the eye: the next view when the current one has run out. */
  private look(): void {
    if (this.sightMs <= 0) {
      const next = this.sight.shift();
      if (next) {
        if (!this.eyeOpen) this.openEye();
        this.net.ext.set(next.cur, this.rg.start);
        // RG is stepped sparsely (`PopSpec.sparse`): its cells are woken for the new currents.
        this.net.wake(this.rg.start, this.rg.n);
        if (next.fg) this.net.ext.set(next.fg, this.fg.start);
        else this.net.ext.fill(0, this.fg.start, this.fg.start + this.fg.n);
        if (next.co) this.net.ext.set(next.co, this.co.start);
        else this.net.ext.fill(0, this.co.start, this.co.start + this.co.n);
        if (next.fc) {
          if (!this.centreAwake) this.wakeCentre();
          this.net.ext.set(next.fc, this.fc.start);
          if (next.fk) this.net.ext.set(next.fk, this.fk.start);
          else this.net.ext.fill(0, this.fk.start, this.fk.start + this.fk.n);
          if (next.fx) this.net.ext.set(next.fx, this.fx.start);
          else this.net.ext.fill(0, this.fx.start, this.fx.start + this.fx.n);
          this.net.ext.fill(next.ek, this.ek.start, this.ek.start + this.ek.n);
          this.net.ext.fill(next.ekk, this.ekk.start, this.ekk.start + this.ekk.n);
        } else if (this.centreAwake) {
          this.sleepCentre();
        }
        this.sightMs = next.ms;
        this.blindMs = 0;
      } else if (this.eyeOpen) {
        // The retina holds the last view for a while (frames arrive in batches), then the eye counts as closed.
        this.blindMs += 1;
        if (this.blindMs > EYE_GAP_MS) this.closeEye();
      }
    }
    if (this.sightMs > 0) this.sightMs -= 1;
  }

  /** The eye opens: the cells of seeing wake up (the retina takes the first view as it is). */
  private openEye(): void {
    this.eyeOpen = true;
    for (const k of VISUAL) {
      this.net.resetPop(this.slot[k]);
      this.net.setDormant(this.slot[k], false);
    }
    this.gzL = 0;
    this.gzR = 0;
  }

  /** The eye sends the centre of the fovea: its cells wake up (its retina takes the first view as it is). */
  private wakeCentre(): void {
    this.centreAwake = true;
    for (const k of CENTRE_POPS) {
      this.net.resetPop(this.slot[k]);
      this.net.setDormant(this.slot[k], false);
    }
  }

  /** The eye closed or sends no centre: the centre's cells sleep, as the rest of seeing does while the eye is closed. */
  private sleepCentre(): void {
    this.centreAwake = false;
    for (const k of CENTRE_POPS) this.net.setDormant(this.slot[k], true);
    this.net.ext.fill(0, this.fc.start, this.fc.start + this.fc.n);
    this.net.ext.fill(0, this.fk.start, this.fk.start + this.fk.n);
    this.net.ext.fill(0, this.fx.start, this.fx.start + this.fx.n);
    this.net.ext.fill(0, this.ek.start, this.ek.start + this.ek.n);
    this.net.ext.fill(0, this.ekk.start, this.ekk.start + this.ekk.n);
    this.centreRetina.reset();
    this.figureRetina.reset();
  }

  private closeEye(): void {
    this.eyeOpen = false;
    this.lastAim = null;
    for (const k of VISUAL) this.net.setDormant(this.slot[k], true);
    this.net.ext.fill(0, this.rg.start, this.rg.start + this.rg.n);
    this.net.ext.fill(0, this.fg.start, this.fg.start + this.fg.n);
    this.net.ext.fill(0, this.co.start, this.co.start + this.co.n);
    this.sleepCentre();
    this.retina.reset();
    this.foveaRetina.reset();
    this.sightMs = 0;
    this.blindMs = 0;
    this.gzL = 0;
    this.gzR = 0;
  }

  /**
   * Lives through `dtS` seconds in which the ear delivered the band levels `bands` (dBFS, one
   * per band) and the eye what was handed to `see`. Returns what the motor side of the brain
   * asked of the body in that time.
   */
  listen(bands: readonly number[], dtS: number, body: BodySignals): NeuralOutput {
    const net = this.net;
    const ext = net.ext;
    const steps = Math.max(1, Math.min(MAX_STEPS, Math.round(dtS * 1000)));
    for (let b = 0; b < BANDS; b++) {
      const level = bands[b] ?? -200;
      this.sensed.bandsDb[b] = level;
      for (let k = 0; k < FIBRES; k++) ext[this.an.start + b * FIBRES + k] = NeuralBrain.fibreCurrent(level, k);
    }
    const gate = body.asleep ? -SLEEP_INHIBITION : 0;
    for (let i = 0; i < this.l.n; i++) ext[this.l.start + i] = gate;
    // The same gate holds back the delay cells: asleep, the order of sounds is heard less too.
    for (let i = 0; i < this.sd.n; i++) ext[this.sd.start + i] = gate;
    const drive = SOC_BASE + SOC_GAIN * clamp01(body.socialNeed);
    for (let i = 0; i < this.soc.n; i++) ext[this.soc.start + i] = drive;
    const own = body.vocalising ? CD_DRIVE : 0;
    for (let i = 0; i < this.cd.n; i++) ext[this.cd.start + i] = own;
    const tension = ST_STRESS * clamp01(body.stress);
    // What is new in sight reaches the significance cells from the amygdala-like cells of the
    // place circuit (the arcopallium; Saint-Dizier et al. 2009), as the startle cells do through
    // their synapses. Only while the brain is lived through: a resting brain (`rest`) lives through
    // its generators alone.
    const novel = SAL_AMG_W * clamp01(Number.isFinite(body.novelty) ? (body.novelty as number) : 0);
    for (let i = 0; i < this.sal.n; i++) ext[this.sal.start + i] = novel;

    const { LC, ST, SAL, DM, GZL, GZR, NE, VE, HS, PG, VW, VC, FN } = this.slot;
    // Light drives the waking cells of the generators of the bird's own sounds.
    const lit = body.light === undefined || !Number.isFinite(body.light) ? 1 : clamp01(body.light);
    for (let i = 0; i < this.vw.n; i++) ext[this.vw.start + i] = VP_BASE;
    for (let i = 0; i < this.vc.n; i++) ext[this.vc.start + i] = VP_BASE;
    for (let i = 0; i < this.va.n; i++) ext[this.va.start + i] = VA_LIGHT * lit + (this.vaBias[i] as number);
    // What was newly learned drives the practice cells; something alive in sight holds them back.
    const urge = clamp01(Number.isFinite(body.practiceUrge) ? (body.practiceUrge as number) : 0);
    const seen = clamp01(Number.isFinite(body.company) ? (body.company as number) : 0);
    const pgDrive = PG_DRIVE + PG_URGE_GAIN * urge - PG_COMPANY_CUT * seen;
    for (let i = 0; i < this.pg.n; i++) ext[this.pg.start + i] = pgDrive;
    // The answer expected after a call comes from something alive in sight (the attention level):
    // alone, nothing is expected, and silence after a call teaches nothing; with someone there who
    // does not answer, the shortfall weakens the call synapses (Colbert-White et al. 2011).
    this.callGate.baseline = EXPECT_REPLY * seen;
    let startle = 0;
    let flee = false;
    let call = false;
    let shake = false;
    let practice = false;
    let whistle = false;
    let chatter = false;
    let lead = 0;
    net.clearCounts();
    for (let s = 0; s < steps; s++) {
      this.lookNear();
      if (this.eyeOpen || this.sight.length > 0) {
        this.look();
        this.gzL = this.gzL * GZ_DECAY + (net.now[GZL] as number);
        this.gzR = this.gzR * GZ_DECAY + (net.now[GZR] as number);
        if (Math.abs(this.gzR - this.gzL) > Math.abs(lead)) lead = this.gzR - this.gzL;
      }
      const bias = tension + ST_AROUSAL * Math.min(1, this.arousal);
      for (let i = 0; i < this.st.n; i++) ext[this.st.start + i] = bias;
      // The significance transmitter raises the excitability of the head-shake cells for as long as it lasts.
      const hsDrive = HS_DRIVE + HS_SAL_GAIN * this.significance;
      for (let i = 0; i < this.hs.n; i++) ext[this.hs.start + i] = hsDrive;
      net.mod[MOD_DA] = this.dopamine;
      net.mod[MOD_LOOK] = this.eyeOpen ? 1 : 0;
      net.mod[MOD_REPLY] = this.reply;
      net.mod[MOD_CHANGE] = this.change;
      net.step(this.rng, this.significance);
      this.reply = this.reply * REPLY_DECAY + ((net.now[NE] as number) + (net.now[VE] as number)) * REPLY_PER_SPIKE * (1 - this.reply);
      this.change = this.change * CHANGE_DECAY + (net.now[FN] as number) * CHANGE_PER_SPIKE * (1 - this.change);
      this.dopamine *= DA_DECAY;
      // A finite store of transmitter: the fuller the level, the less a further spike adds.
      this.arousal = this.arousal * NA_DECAY + (net.now[LC] as number) * NA_PER_SPIKE * (1 - this.arousal);
      // The same finite store for the significance transmitter (24 Dec 2026). Added up without it, the level was full
      // after 50 spikes: a faint startle frightened as much as the loudest.
      this.significance = this.significance * SAL_DECAY + (net.now[SAL] as number) * SAL_PER_SPIKE * (1 - this.significance);
      if (this.significance > AXIS_FROM) this.fearS += (this.significance - AXIS_FROM) / 1000;
      this.stBurst = this.stBurst * ST_DECAY + (net.now[ST] as number);
      this.dmBurst = this.dmBurst * DM_DECAY + (net.now[DM] as number);
      this.hsBurst = this.hsBurst * HS_DECAY + (net.now[HS] as number);
      if (!this.hsHigh && this.hsBurst >= HS_AT) {
        this.hsHigh = true;
        shake = true;
      } else if (this.hsHigh && this.hsBurst < HS_AT / 2) {
        this.hsHigh = false;
      }
      this.pgBurst = this.pgBurst * PG_DECAY + (net.now[PG] as number);
      if (!this.pgHigh && this.pgBurst >= PG_AT) {
        this.pgHigh = true;
        practice = true;
      } else if (this.pgHigh && this.pgBurst < PG_AT / 2) {
        this.pgHigh = false;
      }
      for (const [k, slot] of [['VW', VW], ['VC', VC]] as const) {
        const g = this.play[k];
        g.burst = g.burst * VP_DECAY + (net.now[slot] as number);
        if (!g.high && g.burst >= VP_AT) {
          g.high = true;
          if (k === 'VW') whistle = true;
          else chatter = true;
        } else if (g.high && g.burst < VP_AT / 2) {
          g.high = false;
        }
      }

      if (!this.stHigh && this.stBurst >= ST_AT) {
        this.stHigh = true;
        this.stPeak = this.stBurst;
        this.stWaitMs = 0;
      } else if (this.stHigh && this.stWaitMs >= 0) {
        // Judged at the top of the burst, so a growing one is not taken for a weak one.
        this.stWaitMs += 1;
        if (this.stBurst > this.stPeak) this.stPeak = this.stBurst;
        else if (this.stBurst < this.stPeak * 0.8 || this.stWaitMs >= PEAK_WAIT_MS) {
          const k = clamp01((this.stPeak - ST_AT) / (ST_FULL - ST_AT));
          startle = Math.max(startle, IMPULSE_MIN + (IMPULSE_MAX - IMPULSE_MIN) * k);
          flee = flee || this.stPeak >= ST_FLEE;
          this.stWaitMs = -1;
        }
      } else if (this.stHigh && this.stBurst < ST_AT / 2) {
        this.stHigh = false;
      }

      if (!this.dmHigh && this.dmBurst >= DM_AT) {
        this.dmHigh = true;
        call = true;
      } else if (this.dmHigh && this.dmBurst < DM_AT / 2) {
        this.dmHigh = false;
      }
    }
    const seconds = steps / 1000;
    this.livedS += seconds;
    const blend = Math.min(1, seconds / 0.5);
    for (const k of POPULATIONS) {
      const rate = (net.count[this.slot[k]] as number) / (net.range(k).n * seconds);
      this.rates[k] = (this.rates[k] as number) * (1 - blend) + rate * blend;
    }
    if (this.centreAwake) this.familiar = this.familiar * (1 - blend) + this.recognitionGain() * blend;
    const sd = this.sensed;
    this.unitRates(this.an, FIBRES, sd.an, seconds, blend);
    this.unitRates(this.l, L_PER_BAND, sd.l, seconds, blend);
    this.unitRates(this.rg, 1, sd.rg, seconds, blend);
    this.unitRates(this.net.range('TE'), TE_PER, sd.te, seconds, blend);
    this.unitRates(this.rn, 1, sd.rn, seconds, blend);
    this.unitRates(this.tn, TE_PER, sd.tn, seconds, blend);
    if (this.eyeOpen || sd.vm.some((v) => v > 0)) {
      this.unitRates(this.fg, 1, sd.fg, seconds, blend);
      this.unitRates(this.co, 1, sd.colour, seconds, blend);
      this.unitRates(this.net.range('WS'), 1, sd.ws, seconds, blend);
      this.unitRates(this.net.range('MD'), 1, sd.md, seconds, blend);
      this.unitRates(this.net.range('VM'), 1, sd.vm, seconds, blend);
    }
    return { startle, flee, call, shake, practice, whistle, chatter, arousal: this.arousal, gaze: lead >= GZ_TURN_AT ? 1 : lead <= -GZ_TURN_AT ? -1 : 0 };
  }

  /**
   * Spikes of the tectum of the surroundings (TN) in the last `listen` call, per direction of the
   * near view (screen axes, slice 0 at +x, y down, as near.ts hands the view over): slice s is the
   * sum over the `te.perCell` cells of direction s. A reading for the gaze circuit's traces;
   * nothing changes. Read it right after `listen`: the next call starts counting afresh.
   */
  nearSpikes(): number[] {
    const out = new Array<number>(NEAR_DIRS).fill(0);
    const cellCount = this.net.cellCount;
    for (let j = 0; j < this.tn.n; j++) {
      const s = Math.floor(j / TE_PER);
      out[s] = (out[s] as number) + (cellCount[this.tn.start + j] as number);
    }
    return out;
  }

  /**
   * The view of the surroundings the eye shows now: the light of every direction round the head
   * (screen axes, as near.ts hands the view over), the view the retina of the surroundings was
   * last shown. A reading (a copy) for the gaze circuit, which takes the change of light per
   * direction from it; nothing changes.
   */
  nearLight(): number[] {
    return this.nearLast.slice();
  }

  /**
   * How far the shape synapses (edges and colour onto the shape memory) have moved from their
   * wiring: the mean absolute change against the mean wired weight. 0: nothing learned. The
   * shape synapses share a fixed total per cell, so their mean weight does not show it.
   */
  private shapeChange(): number {
    let moved = 0;
    let wired = 0;
    for (const key of ['WS>VM', 'CO>VM']) {
      const w = this.net.weights(key);
      const w0 = this.net.wiredWeights(key);
      for (let s = 0; s < w.length; s++) {
        moved += Math.abs((w[s] as number) - (w0[s] as number));
        wired += w0[s] as number;
      }
    }
    return wired > 0 ? moved / wired : 0;
  }

  /**
   * How strongly what the large-field cells saw in the last `listen` drives the recognition memory
   * through its synapses as they are, against as they were wired: 1 as innate, above 1 familiar
   * (seen often and in a row), below 1 what the learning of other things pushed aside. A reading
   * for the log and the panel; nothing in the brain reads it.
   */
  private recognitionGain(): number {
    const lf = this.net.range('LF');
    const senders = (this.lfSenders ??= this.net.senders('LF>RM'));
    const w = this.net.weights('LF>RM');
    const w0 = this.net.wiredWeights('LF>RM');
    const count = this.net.cellCount;
    let now = 0;
    let wired = 0;
    for (let s = 0; s < w.length; s++) {
      const n = count[lf.start + (senders[s] as number)] as number;
      if (n === 0) continue;
      now += n * (w[s] as number);
      wired += n * (w0[s] as number);
    }
    return wired > 0 ? now / wired : 1;
  }

  /** How far the recognition memory's input synapses have moved from their wiring (as `shapeChange`). */
  private recognitionChange(): number {
    const w = this.net.weights('LF>RM');
    const w0 = this.net.wiredWeights('LF>RM');
    let moved = 0;
    let wired = 0;
    for (let s = 0; s < w.length; s++) {
      moved += Math.abs((w[s] as number) - (w0[s] as number));
      wired += w0[s] as number;
    }
    return wired > 0 ? moved / wired : 0;
  }

  /** How far the silent contacts of a projection have grown: their summed weight against all of them at `cap` (0 to 1). */
  private contactsGrown(key: string, cap: number): number {
    const w = this.net.weights(key);
    let sum = 0;
    for (let s = 0; s < w.length; s++) sum += w[s] as number;
    return w.length > 0 && cap > 0 ? sum / (w.length * cap) : 0;
  }

  /** Firing (Hz) of the cells of a region, per run of `per` cells (a band, a square, a direction), blended into `out`. */
  private unitRates(r: { start: number; n: number }, per: number, out: Float64Array, seconds: number, blend: number): void {
    const count = this.net.cellCount;
    for (let u = 0; u < out.length; u++) {
      let spikes = 0;
      for (let k = 0; k < per; k++) spikes += count[r.start + u * per + k] as number;
      out[u] = (out[u] as number) * (1 - blend) + (spikes / (per * seconds)) * blend;
    }
  }

  /**
   * What the senses hand over and how the first cells of each sense answer, as copies for the
   * panel; nothing changes. Hearing per frequency band: the level that reached the ear (dB),
   * the firing of the auditory nerve and of field L. Sight per square of the camera's view (row
   * by row, from the top left as the bird sees it): the light that reached the eye (null before
   * any), the retina's cells that fire when the square gets brighter and darker, the tectum.
   * Its own surroundings on the screen per direction round the head: the light, the retina's
   * two kinds of cell, the tectum.
   */
  perception(): Omit<Perception, 'bandHz' | 'eyeCols' | 'eyeRows'> {
    const sd = this.sensed;
    const pick = (a: Float64Array, odd: number): number[] => Array.from(a).filter((_v, i) => i % 2 === odd);
    return {
      foveaCols: FOVEA_COLS,
      foveaRows: FOVEA_ROWS,
      foveaLight: this.foveaSeen ? Array.from(sd.foveaLight) : null,
      foveaBrighter: pick(sd.fg, 0),
      foveaDarker: pick(sd.fg, 1),
      colourCols: COLOUR_COLS,
      colourRows: COLOUR_ROWS,
      colourRgb: this.foveaSeen ? Array.from(sd.rgb) : null,
      colourCells: Array.from(sd.colour),
      edgeCols: EDGE_COLS,
      edgeRows: EDGE_ROWS,
      edges: Array.from(sd.ws),
      motion: Array.from(sd.md),
      memory: Array.from(sd.vm),
      shapeChange: this.shapeChange(),
      shapeArousalGain: this.net.meanGain('VM>LC'),
      recognitionGain: this.familiar,
      recognitionChange: this.recognitionChange(),
      recognitionContacts: { social: this.contactsGrown('RM>SOC+', P('rm.soc.cap')), arousal: this.contactsGrown('RM>LC+', P('rm.lc.cap')) },
      recognitionGate: this.change,
      bandsDb: Array.from(sd.bandsDb),
      an: Array.from(sd.an),
      l: Array.from(sd.l),
      light: this.lightSeen ? Array.from(sd.light) : null,
      brighter: pick(sd.rg, 0),
      darker: pick(sd.rg, 1),
      tectum: Array.from(sd.te),
      nearLight: this.nearLast.slice(0, NEAR_DIRS),
      nearBrighter: pick(sd.rn, 0),
      nearDarker: pick(sd.rn, 1),
      nearTectum: Array.from(sd.tn),
    };
  }

  /** Spikes of the left and of the right gaze cells (GZL, GZR) in the last `listen` call. A reading; nothing changes. */
  gazeSpikes(): { left: number; right: number } {
    return { left: this.net.count[this.slot.GZL] as number, right: this.net.count[this.slot.GZR] as number };
  }

  /**
   * The reward cells of the decision circuit answered an outcome (`r`: their discharge relative
   * to rest, > 0 a burst, < 0 a pause). Their dopamine reaches this circuit too.
   */
  reward(r: number): void {
    if (!Number.isFinite(r)) return;
    this.dopamine = Math.max(-1, Math.min(DA_MAX, this.dopamine + r));
  }

  /**
   * The waking cells live through `dtS` seconds in which the brain was not stepped. Nothing but
   * the light reaches them, and the light did not stop when the ear and camera closed: so their
   * slow adaptation goes on following it, as it would have in those hours (`lightAt`: light 0..1
   * at so many ms into that time). Their firing is taken from `vaFiring`, the same cell's own
   * response; the adaptation follows from it exactly over each step of `VA_REST_STEP_MS`. Only
   * the last `VA_REST_SPAN_MS` are lived; what was before that has long worn off. Without a light
   * the waking cells rest like every other cell.
   */
  wakeThrough(dtS: number, lightAt: (msInto: number) => number): void {
    if (!(dtS > 0)) return;
    const ms = dtS * 1000;
    const cells = this.net.exportCells('VA');
    const adapt = cells[1] as number[];
    const from = Math.max(0, ms - VA_REST_SPAN_MS);
    const worn = Math.exp(-from / VA_ADAPT_TAU_MS);
    for (let i = 0; i < adapt.length; i++) adapt[i] = (adapt[i] as number) * worn;
    for (let t = from; t < ms; t += VA_REST_STEP_MS) {
      const h = Math.min(VA_REST_STEP_MS, ms - t);
      const raw = lightAt(t + h / 2);
      const lit = Number.isFinite(raw) ? clamp01(raw) : 1;
      const keep = Math.exp(-h / VA_ADAPT_TAU_MS);
      for (let i = 0; i < adapt.length; i++) {
        const a = adapt[i] as number;
        const r = vaFiring(VA_LIGHT * lit + (this.vaBias[i] as number) - a);
        adapt[i] = a * keep + VA_INC * r * VA_ADAPT_TAU_MS * (1 - keep);
      }
    }
    this.net.importCells('VA', cells);
  }

  /**
   * The generators of the bird's own acts (calls, head shakes, practice whistles, whistles and
   * chatter) live through the end of `gapMs` in which the brain was not stepped. What drives them
   * does not come from the senses (the social need, the significance left, what was newly learned,
   * the light: `body` as it is now), so it did not stop when the ear and camera closed. Each group
   * is stepped cell by cell as in `listen`, for the last `GEN_SPAN_TAU` of its adaptation time
   * constants of the gap, and so arrives at the moment of waking somewhere in its own cycle rather
   * than rested as if nothing had driven it. Every other population sleeps and keeps its state;
   * nothing learns; what the generators did then is not given out (it is past).
   */
  private liveGenerators(gapMs: number, body: BodySignals): void {
    const net = this.net;
    const groups = GENERATORS.map((g) => ({ keys: g.keys, ms: Math.round(Math.min(gapMs, GEN_SPAN_TAU * g.tauMs)) })).filter((g) => g.ms > 0);
    if (groups.length === 0) return;
    const span = Math.max(...groups.map((g) => g.ms));
    const live = new Set<string>(groups.flatMap((g) => [...g.keys]));
    const others = POPULATIONS.filter((k) => !live.has(k));
    const kept = others.map((k) => net.exportCells(k));
    const wasDormant = POPULATIONS.map((k) => net.isDormant(this.slot[k]));
    for (const k of POPULATIONS) net.setDormant(this.slot[k], true);
    const tagging = net.tagging;
    net.tagging = false;
    net.learning = false;
    // Their drives, as `listen` gives them.
    const ext = net.ext;
    const drive = SOC_BASE + SOC_GAIN * clamp01(body.socialNeed);
    for (let i = 0; i < this.soc.n; i++) ext[this.soc.start + i] = drive;
    const lit = body.light === undefined || !Number.isFinite(body.light) ? 1 : clamp01(body.light);
    for (let i = 0; i < this.vw.n; i++) ext[this.vw.start + i] = VP_BASE;
    for (let i = 0; i < this.vc.n; i++) ext[this.vc.start + i] = VP_BASE;
    for (let i = 0; i < this.va.n; i++) ext[this.va.start + i] = VA_LIGHT * lit + (this.vaBias[i] as number);
    const urge = clamp01(Number.isFinite(body.practiceUrge) ? (body.practiceUrge as number) : 0);
    const seen = clamp01(Number.isFinite(body.company) ? (body.company as number) : 0);
    const pgDrive = PG_DRIVE + PG_URGE_GAIN * urge - PG_COMPANY_CUT * seen;
    for (let i = 0; i < this.pg.n; i++) ext[this.pg.start + i] = pgDrive;
    const hsDrive = HS_DRIVE + HS_SAL_GAIN * this.significance;
    for (let i = 0; i < this.hs.n; i++) ext[this.hs.start + i] = hsDrive;
    const { DM, HS, PG, VW, VC } = this.slot;
    const latch = (burst: number, high: boolean, at: number): boolean => (!high && burst >= at ? true : high && burst < at / 2 ? false : high);
    for (let t = 0; t < span; t++) {
      for (const g of groups) if (t === span - g.ms) for (const k of g.keys) net.setDormant(this.slot[k], false);
      net.step(this.rng, 0);
      this.dmBurst = this.dmBurst * DM_DECAY + (net.now[DM] as number);
      this.dmHigh = latch(this.dmBurst, this.dmHigh, DM_AT);
      this.hsBurst = this.hsBurst * HS_DECAY + (net.now[HS] as number);
      this.hsHigh = latch(this.hsBurst, this.hsHigh, HS_AT);
      this.pgBurst = this.pgBurst * PG_DECAY + (net.now[PG] as number);
      this.pgHigh = latch(this.pgBurst, this.pgHigh, PG_AT);
      for (const [k, slot] of [['VW', VW], ['VC', VC]] as const) {
        const p = this.play[k];
        p.burst = p.burst * VP_DECAY + (net.now[slot] as number);
        p.high = latch(p.burst, p.high, VP_AT);
      }
    }
    POPULATIONS.forEach((k, i) => net.setDormant(this.slot[k], wasDormant[i] as boolean));
    net.tagging = tagging;
    net.learning = true;
    others.forEach((k, i) => net.importCells(k, kept[i]));
  }

  /** A brain that has never lived wakes after `dtS` seconds of the bird's life: its waking cells and generators have lived through them (`wakeThrough`, `liveGenerators`). */
  wakeUp(dtS: number, lightAt: (msInto: number) => number, body: BodySignals): void {
    if (!(dtS > 0)) return;
    this.wakeThrough(dtS, lightAt);
    this.liveGenerators(dtS * 1000, body);
  }

  /** Time in which the ear was closed: activity dies down, tired synapses recover; the waking cells go on living by the light (`lightAt`, see `wakeThrough`) and the generators of the bird's own acts by `body` (see `liveGenerators`). */
  rest(dtS: number, lightAt?: (msInto: number) => number, body?: BodySignals): void {
    if (!(dtS > 0)) return;
    const ms = dtS * 1000;
    const vaBefore = lightAt ? this.net.exportCells('VA') : null;
    this.net.relax(ms);
    if (lightAt && vaBefore) {
      // The waking cells: their potential rests like the rest, their adaptation lives on by the light.
      const cells = this.net.exportCells('VA');
      cells[1] = vaBefore[1] as number[];
      this.net.importCells('VA', cells);
      this.wakeThrough(dtS, lightAt);
    }
    this.arousal *= Math.pow(NA_DECAY, ms);
    const faded = this.significance * Math.pow(SAL_DECAY, ms);
    const end = Math.max(faded, AXIS_FROM);
    if (this.significance > end) this.fearS += SAL_TAU_S * (this.significance - end - AXIS_FROM * Math.log(this.significance / end));
    this.significance = faded;
    this.dopamine *= Math.pow(DA_DECAY, ms);
    this.stBurst = 0;
    this.stHigh = false;
    this.stWaitMs = 0;
    this.dmBurst = 0;
    this.dmHigh = false;
    this.hsBurst = 0;
    this.hsHigh = false;
    this.pgBurst = 0;
    this.pgHigh = false;
    this.play.VW = { burst: 0, high: false };
    this.play.VC = { burst: 0, high: false };
    this.sight = [];
    this.closeEye();
    // The surroundings were there all the while: what was last seen of them is no change.
    this.near = [];
    this.nearRetina.adaptTo(this.nearLast);
    this.net.ext.fill(0, this.rn.start, this.rn.start + this.rn.n);
    this.nearMs = 0;
    this.nearQuiet = true;
    for (const k of POPULATIONS) this.rates[k] = 0;
    for (const a of [this.sensed.an, this.sensed.l, this.sensed.rg, this.sensed.te, this.sensed.rn, this.sensed.tn, this.sensed.fg, this.sensed.colour, this.sensed.ws, this.sensed.md, this.sensed.vm]) a.fill(0);
    this.sensed.bandsDb.fill(-200);
    if (body) this.liveGenerators(ms, body);
  }

  /** true once the brain has lived through anything at all. */
  get awake(): boolean {
    return this.livedS > 0;
  }

  /** Mean firing of the cells of region `key` over about the last half second, Hz (0 for an unknown region). */
  regionRate(key: string): number {
    return this.rates[key] ?? 0;
  }

  /** Level of the arousal transmitter now, 0..1. */
  get arousalLevel(): number {
    return this.arousal;
  }

  /** Level of the significance signal (raised by a startle) now, 0..1. */
  get fearLevel(): number {
    return this.significance;
  }

  /** The same, `ms` after the brain last lived through anything: fear fades also while no sense delivers. */
  fearAfter(ms: number): number {
    return this.significance * Math.pow(SAL_DECAY, Math.max(0, ms));
  }

  /** The fear above the threshold of the stress axis lived through since the last call, level times seconds: it drives the body's stress. */
  takeFear(): number {
    const x = this.fearS;
    this.fearS = 0;
    return x;
  }

  readout(): { arousal: number; significance: number; arousalGain: number; sightGain: number; reflexGain: number; nearReflexGain: number; seeing: boolean; rates: Record<string, number>; cells: number; synapses: number; livedS: number } {
    let synapses = 0;
    for (const p of projections()) synapses += this.net.synapses(p.key);
    return {
      arousal: this.arousal,
      significance: this.significance,
      arousalGain: this.net.meanGain('NE>LC'),
      sightGain: this.net.meanGain('VE>LC'),
      reflexGain: this.net.meanGain('AN>ST'),
      nearReflexGain: this.net.meanGain('TN>ST'),
      seeing: this.eyeOpen,
      rates: { ...this.rates },
      cells: this.net.size,
      synapses,
      livedS: this.livedS,
    };
  }

  /** null for a brain that has not lived yet (it is fully implied by the seed). */
  exportState(): NeuroState | null {
    if (!this.awake) return null;
    return { livedS: this.livedS, rng: this.rng.getState(), weights: this.net.exportWeights(), hs: { cells: this.net.exportCells('HS'), burst: this.hsBurst, high: this.hsHigh }, pg: { cells: this.net.exportCells('PG'), burst: this.pgBurst, high: this.pgHigh }, vw: { cells: this.net.exportCells('VW'), ...this.play.VW }, vc: { cells: this.net.exportCells('VC'), ...this.play.VC }, va: { cells: this.net.exportCells('VA') }, levels: { fear: this.significance, arousal: this.arousal } };
  }
}
