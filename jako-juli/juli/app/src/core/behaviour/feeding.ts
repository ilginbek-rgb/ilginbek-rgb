/**
 * Eat and Drink. The bird goes where its place circuit sends it (`feedingPlace`: what it sees of
 * food or water, what it remembers, its need), and takes from the bowl under its beak there,
 * whoever's bowl that is: one bite or sip at a time, the amount leaving that bowl at that moment;
 * ingestion happens at the swallow. After every bite and
 * every sip the decision circuit is asked whether the bird goes on: a meal or a drink ends when
 * its channel no longer holds (or the cup is empty). An EMPTY cup never feeds the bird: it
 * pecks at the bottom while its eating channel holds (each empty peck a disappointment the
 * decision circuit learns from), then calls, searches around and remembers the cup as empty.
 *
 * Which food it takes is the morsel circuit's (neuro/morsel.ts): learned by taste, not suitability.
 */
import { drinkWater, ingestBite } from '../bio/engine';
import { getFood } from '../food';
import { P } from '../params';
import type { BeakReach, FoodItem, FoodPortion } from '../types';
import { bump, ease } from '../world/pose';
import { bowlsSeen } from '../world/sight';
import { PROP, SURFACE } from '../world/types';
import { lethargy } from './illness';
import type { BehaviourDef, Ctx, Traits } from './types';
import { LABEL, RES, meta } from './types';

const MEAL_GAP_MS = P('eat.mealGapMin') * 60_000;
const SEARCH_LOOK_MIN_S = P('search.lookMinS');
const SEARCH_LOOK_MAX_S = P('search.lookMaxS');
const SEARCH_GROUND_PROB = P('search.groundProb');
const SEARCH_GROUND_LOOKS = P('search.groundLooks');
const RECHECK_MIN_MS = P('search.recheckMinMin') * 60_000;
const RECHECK_MAX_MS = P('search.recheckMaxMin') * 60_000;
const RECHECK_HUNGER_CUT = P('search.hungerRecheckCut');

const SIP_ML = P('drink.sipMl');
/** A phase that the motor circuit ends (neuro/motor.ts), not a timer. */
const MOTOR_S = 1e9;

const EPS = 1e-9;

function dropHeld(c: Ctx): void {
  const st = c.st;
  if (st.heldG > 0) {
    // The item falls: it already left the bowl it came from (`cur.site`; a bird saved with a morsel
    // before that was kept had it from its own), it is never ingested.
    c.world.state.totals.foodWasteG += st.heldG;
    c.world.dropBack(st.cur.site || PROP.foodCup, st.heldG);
  }
  st.heldG = 0;
  st.heldFoodId = '';
}

function rememberEmpty(c: Ctx, which: 'food' | 'water'): void {
  c.outcome(which === 'food' ? 'noFood' : 'noWater');
  const drive = which === 'food' ? c.sig.hunger : c.sig.thirst;
  const until = c.simTimeMs + c.rng.uniform(RECHECK_MIN_MS, RECHECK_MAX_MS) * (1 - RECHECK_HUNGER_CUT * drive);
  if (which === 'food') c.st.foodRecheckMs = until;
  else c.st.waterRecheckMs = until;
}

/** Take one bite out of the bowl `bowlId`: it loses the bite now (the crumbs fall), the bird holds the rest. */
function grasp(c: Ctx, food: FoodItem, bowlId: string): void {
  const got = c.world.takeFood(bowlId, food.id, food.biteG, food.wasteFrac);
  if (!(got.taken > 0)) return;
  const totals = c.world.state.totals;
  totals.foodTakenG += got.taken;
  totals.foodWasteG += got.crumbs;
  c.st.heldFoodId = food.id;
  c.st.heldG = got.held;
  c.st.cur.site = bowlId;
}

function swallow(c: Ctx): void {
  const st = c.st;
  const food = getFood(st.heldFoodId);
  if (food && st.heldG > 0) {
    c.outcome('food');
    c.morsel.tasted(food, c.simTimeMs);
    ingestBite(c.bio, food, st.heldG);
    c.emit({ type: 'bite', foodId: food.id, grams: st.heldG });
    st.stats.bites += 1;
    if (c.simTimeMs - st.lastBiteMs > MEAL_GAP_MS) st.stats.meals += 1;
    st.lastBiteMs = c.simTimeMs;
  }
  st.heldG = 0;
  st.heldFoodId = '';
}

function searchLook(c: Ctx): void {
  c.gazeAt();
  c.phase('searchLook', c.rng.uniform(SEARCH_LOOK_MIN_S, SEARCH_LOOK_MAX_S));
}

/** `cur.flag` while the bird looks about for a bowl where it came and found none under its beak. */
const LOOKING = 2;

/**
 * Where the bird came there is no bowl of this kind under its beak (or it was sent nowhere): it
 * looks about, the gaze circuit turning its head (no more looks in all than `search.groundLooks`).
 *
 * What the looks found is told to the decision circuit only when it is what an empty bowl shows:
 * the bare bottom of a bowl of this kind seen over its rim, as the beak or the tongue finds it
 * empty at the bowl itself. A bowl seen only from below or from the side, or not seen at all, is
 * not an empty one, and nothing is told (22 Dec 2026, §22.23: until then the end of the looks was
 * told as an empty bowl, and a bird that had flown to the floor, from where it could not see into
 * the full cup, learned it empty: 16 of 48 thirsty birds in the sentence of motor.test B2).
 */
function lookForBowl(c: Ctx): void {
  const cur = c.st.cur;
  cur.flag = LOOKING;
  if (cur.n >= SEARCH_GROUND_LOOKS) {
    const kind = cur.id === 'drink' ? 'water' : 'food';
    if (seesEmpty(c, kind)) rememberEmpty(c, kind);
    return c.finish();
  }
  searchLook(c);
}

/** The eyes see into an empty bowl of this kind now: its bare bottom over the rim (world/sight.ts `bottom`). Optics. */
function seesEmpty(c: Ctx, kind: 'food' | 'water'): boolean {
  return bowlsSeen(c.world).some((b) => b.bowl.kind === kind && (b.bottom ?? 0) > 0);
}

/**
 * After a look: the place circuit races again with what the eyes now see in it, and the bird goes
 * where it sends it; sent nowhere, it looks again (22 Dec 2026, §22.23k: until then it went only
 * where it saw a bowl of that kind).
 */
function afterLook(c: Ctx, kind: 'food' | 'water'): void {
  const cur = c.st.cur;
  cur.n += 1;
  const to = c.feedingPlace(kind);
  if (to) {
    cur.flag = 0;
    return c.goTo(to);
  }
  lookForBowl(c);
}

/**
 * The bowl gave nothing and the eating channel no longer holds: the bird calls and searches
 * around (the ground under the cup, or looking about), then remembers the bowl as empty.
 */
function searchAfterEmpty(c: Ctx): void {
  const world = c.world;
  const cur = c.st.cur;
  cur.flag = 1;
  c.vocal('contactCall');
  cur.n = 0;
  // A lethargic bird stays up on the stand instead of flying down to search the ground.
  if (c.rng.next() < SEARCH_GROUND_PROB * (1 - lethargy(c))) {
    // Look for dropped food on the ground under the bowl it pecked into.
    const bowl = world.beakBowl('food');
    const cupX = bowl ? bowl.x : world.point(SURFACE.rimFood, 0.5).x;
    return c.goTo({ surfaceId: SURFACE.ground, u: world.uAt(SURFACE.ground, cupX) });
  }
  searchLook(c);
}

/**
 * The beak no longer gets into the bowl from where the bird stands. Whether the meal (the drink) is
 * over is the decision circuit's to say, not the body's (24 Dec 2026, §315: until then it ended here
 * with the eating cells in full fire, 12 of 52 hungry meals after one to three bites): while its
 * channel holds, the place circuit races again and the feet go where it sends the bird; sent
 * nowhere, or to where it stands, there is nothing more to get.
 */
function elsewhere(c: Ctx, kind: 'food' | 'water'): void {
  if (!c.holds()) return c.finish();
  const to = c.feedingPlace(kind);
  const bird = c.world.state.bird;
  if (!to || (to.surfaceId === bird.surfaceId && Math.abs(to.u - bird.u) < 1e-6)) return c.finish();
  c.goTo(to);
}

/**
 * True when a bowl of this kind lies under the bird's beak where it stands (perched on a branch,
 * its own or another's, the bowl ahead within reach; `world.beakBowl`), whoever's bowl it is.
 * Food and water are taken only with the beak in them: a bird that has not come to stand at a
 * bowl (the way there was taken, it was pushed off) takes nothing.
 */
function atBowl(c: Ctx, kind: 'food' | 'water'): boolean {
  return c.world.beakPoint(kind, 'look') !== null;
}

/**
 * At the cup: reach for a morsel (into an empty bowl too: the beak finds nothing there). Away from
 * it, the eating ends.
 */
function reachOrPeer(c: Ctx): void {
  if (!atBowl(c, 'food')) c.finish();
  // From here the motor circuit carries the morsel out: reach, grasp, work it, swallow.
  else c.phase('reach', MOTOR_S);
}

/**
 * Grams of food left in the bowl under the beak; when it no longer stands at one, in the bowl its
 * last morsel came from (0 when there is none).
 */
function foodUnderBeak(c: Ctx): number {
  const bowl = c.world.beakBowl('food') ?? c.world.bowls().find((w) => w.id === c.st.cur.site);
  return bowl?.amount ?? 0;
}

/** The phase name of working a morsel: a big one is held in the foot (the bird's own foot side). */
function processPhase(c: Ctx): string {
  const food = getFood(c.st.heldFoodId);
  if (!food || !food.needsFoot) return 'process';
  return c.st.traits.footedness > 0 ? 'processFootL' : 'processFootR';
}

/** The beak on its way (share `k`) to the bowl under it; null when the bird does not stand at one. */
function beakTo(c: Ctx, kind: 'food' | 'water', what: 'take' | 'look', k: number, v = 0): BeakReach | null {
  const at = c.world.beakPoint(kind, what);
  return at ? { x: at.x, y: at.y, k: k < 0 ? 0 : k > 1 ? 1 : k, v } : null;
}

export const eat: BehaviourDef = {
  id: 'eat',
  labelTr: LABEL.eat,
  minDwellS: 0,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, true, true),
    reach: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.eat, false, false),
    grasp: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.eat, false, false),
    process: meta(RES.BEAK | RES.HEAD, 'maintenance', LABEL.eat, false, false),
    processFootL: meta(RES.BEAK | RES.HEAD | RES.FOOT_L, 'maintenance', LABEL.eat, false, false),
    processFootR: meta(RES.BEAK | RES.HEAD | RES.FOOT_R, 'maintenance', LABEL.eat, false, false),
    swallow: meta(RES.BEAK | RES.HEAD, 'maintenance', LABEL.eat, false, false),
    pause: meta(RES.HEAD, 'maintenance', LABEL.eat, false, true),
    wipe: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.wipe, false, false),
    toRub: meta(0, 'locomotion', LABEL.walk, true, true),
    peer: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.searchFood, true, false),
    peck: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.searchFood, true, false),
    searchLook: meta(RES.HEAD, 'maintenance', LABEL.searchFood, true, true),
  },
  start(c) {
    // Where to look for food is the place circuit's choice; sent nowhere, the bird looks about.
    const to = c.feedingPlace('food');
    if (to) return c.goTo(to);
    lookForBowl(c);
  },
  label(c) {
    // An onlooker sees the beak go into a bowl with nothing in it and nothing in the beak: that
    // is searching for food, not eating (only the name; the movement is the same).
    const p = c.st.cur.phase;
    if (p !== 'reach' && p !== 'grasp') return null;
    const bowl = c.world.beakBowl('food');
    return c.st.heldG <= 0 && (bowl === null || bowl.amount <= EPS) ? LABEL.searchFood : null;
  },
  next(c) {
    const cur = c.st.cur;
    const world = c.world;
    switch (cur.phase) {
      case 'go':
        if (cur.flag === 1) return searchLook(c);
        // No bowl under the beak where it came: it looks about.
        if (!atBowl(c, 'food')) return lookForBowl(c);
        // The last leg of the way: the body turns to the bowl, then the beak goes down.
        if (c.turnToBowl()) return;
        return reachOrPeer(c);
      case 'reach':
      case 'grasp':
      case 'process':
      case 'processFootL':
      case 'processFootR':
      case 'swallow':
      case 'pause': {
        // The beak gets to nothing from where the bird stands (§172).
        if (c.motor.nothingThere() && c.st.heldG <= 0) {
          c.motor.stop();
          return elsewhere(c, 'food');
        }
        // The beak has closed on a morsel at the food: which one is the morsel circuit's choice; it leaves the bowl now.
        if (c.motor.takeGrasp()) {
          const bowl = world.beakBowl('food');
          const food = bowl ? c.morsel.choose(world.bowlFood(bowl.id), c.simTimeMs) : null;
          if (food && bowl) {
            cur.foodId = food.id;
            grasp(c, food, bowl.id);
            c.motor.setMorsel(food.handlingS);
          }
        }
        if (c.motor.takeSwallow() <= 0) {
          const p = c.motor.phase() ?? 'reach';
          if (c.st.heldG <= 0) {
            // Nothing in the beak: not at the bowl any more, or the beak closed on nothing; then it reaches again.
            if (!atBowl(c, 'food')) {
              c.motor.stop();
              return elsewhere(c, 'food');
            }
            if (cur.phase === 'pause') {
              // Between morsels the circuit starts the next reach once the swallowed morsel's
              // afferents have faded (neuro/motor.ts); an empty bowl is looked into instead.
              if (p === 'reach' || p === 'grasp') return reachOrPeer(c);
              return c.phase('pause', MOTOR_S);
            }
            // The beak has closed and the cycle went on without a morsel in it.
            if (p === 'process' || p === 'swallow' || (p === 'reach' && cur.phase !== 'reach')) {
              c.motor.stop();
              if (foodUnderBeak(c) <= EPS) {
                // The beak closed on the bottom of an empty bowl: a disappointment the decision
                // circuit learns from, and the bird now knows the bowl is empty (its memory cells hold
                // the eating channel back). It pecks again while its eating channel still holds.
                rememberEmpty(c, 'food');
                if (!c.holds()) return searchAfterEmpty(c);
              }
              return reachOrPeer(c);
            }
          }
          return c.phase(p === 'process' ? processPhase(c) : p, MOTOR_S);
        }
        swallow(c);
        cur.n += 1;
        cur.foodId = '';
        // The taste is still in the beak: does the eating channel hold against the filling crop?
        if (!c.holds('food') || foodUnderBeak(c) <= EPS) {
          // The meal is over: the command to eat falls silent, and what sticks to the beak is
          // wiped off for as long as its afferents feel it (the motor circuit's rubbing cells).
          c.motor.command(false);
          // By a bowl on the end of its perch the wood is behind it: it turns round to it.
          c.st.lastMealEndMs = c.simTimeMs;
          if (c.turnToRub()) return;
          return c.phase('wipe', MOTOR_S);
        }
        // It looks about while the morsel goes down; the motor circuit ends the pause.
        c.gazeAt();
        return c.phase('pause', MOTOR_S);
      }
      case 'toRub':
        return c.phase('wipe', MOTOR_S);
      case 'wipe': {
        c.motor.command(false);
        // The rubbing runs while its cells lead; once they fall quiet (nothing more is felt on
        // the beak) the meal is over.
        const p = c.motor.isRunning() ? c.motor.phase() : null;
        // Nothing the beak gets to to rub it on (§170): what sticks to it stays there.
        if (p !== null && p !== 'pause' && !c.motor.nothingThere()) return c.phase('wipe', MOTOR_S);
        c.st.lastMealEndMs = c.simTimeMs;
        c.motor.stop();
        return c.finish();
      }
      // (Peering and timed pecking: only a bird saved in them before the motor circuit pecked.)
      case 'peer':
      case 'peck':
        return searchAfterEmpty(c);
      case 'searchLook':
        if (cur.flag === LOOKING) return afterLook(c, 'food');
        cur.n += 1;
        if (cur.n < SEARCH_GROUND_LOOKS) return searchLook(c);
        rememberEmpty(c, 'food');
        return c.finish();
      default:
        return c.finish();
    }
  },
  abort: dropHeld,
  pose(c, p) {
    const cur = c.st.cur;
    switch (cur.phase) {
      case 'reach':
      case 'grasp':
      case 'process':
      case 'processFootL':
      case 'processFootR':
      case 'swallow': {
        // The motor circuit's beak and head; a morsel worked in the foot is held up to the beak.
        // A circuit not yet running moves nothing: the head and the beak stay where they are. (Its output
        // is where the last action left them; read in the tick a phase came in at the very end of, before
        // the circuit started, the head went up 30° and down again within 130 ms: vision note §18.44a, 24 Dec 2026.)
        const o = motorOrHere(c);
        p.beakOpen = o.beakOpen;
        p.headPitch = o.headPitch;
        if (cur.phase === 'processFootL') p.footL.reach = 1;
        else if (cur.phase === 'processFootR') p.footR.reach = 1;
        break;
      }
      case 'wipe': {
        // The beak goes down onto what is before it (the reach below) and is rubbed to one side,
        // then the other, as the rubbing cells turn the head.
        // A circuit not yet running moves nothing: the head and the beak stay where they are. (Its output
        // is where the last action left them; read in the tick a phase came in at the very end of, before
        // the circuit started, the head went up 30° and down again within 130 ms: vision note §18.44a, 24 Dec 2026.)
        const o = motorOrHere(c);
        p.beakOpen = o.beakOpen;
        p.headYaw = o.headYaw;
        break;
      }
      default:
        p.headYaw = cur.a;
        p.headPitch = cur.b;
        break;
    }
  },
  reach(c) {
    const cur = c.st.cur;
    // The reach is the motor circuit's (§198, 22 Dec 2026): with the circuit not running its output
    // is where the last action left it, and a reach read from it went out and back in one snapshot.
    if (!c.motor.isRunning()) return cur.phase === 'pause' ? beakTo(c, 'food', 'take', 0) : null;
    switch (cur.phase) {
      case 'wipe': {
        // The beak is wiped on what is before it: the branch, or the bowl's rim.
        const at = c.world.touchPoint();
        return at && !at.bird ? { x: at.x, y: at.y, k: c.motor.out().reach, v: c.motor.out().reachV } : null;
      }
      case 'reach':
      case 'grasp':
      case 'process':
      case 'processFootL':
      case 'processFootR':
      case 'swallow':
        return beakTo(c, 'food', 'take', c.motor.out().reach, c.motor.out().reachV);
      case 'pause':
        // Head up, still turned to the bowl; the motor circuit's draw-back.
        return beakTo(c, 'food', 'take', c.motor.out().reach, c.motor.out().reachV);
      default:
        return null;
    }
  },
};

/** The cup was dry: the bird calls and looks about for water. */
function searchAfterNoWater(c: Ctx): void {
  c.vocal('contactCall');
  c.st.cur.n = 0;
  searchWaterLook(c);
}
function searchWaterLook(c: Ctx): void {
  c.gazeAt();
  c.phase('searchLook', c.rng.uniform(SEARCH_LOOK_MIN_S, SEARCH_LOOK_MAX_S));
}

/** What the motor circuit has moved the beak and the head to, or, with it not running, where they are now. */
function motorOrHere(c: Ctx): { beakOpen: number; headPitch: number; headYaw: number } {
  if (c.motor.isRunning()) return c.motor.out();
  const now = c.world.state.pose;
  return { beakOpen: now.beakOpen, headPitch: now.headPitch, headYaw: now.headYaw };
}

export const drink: BehaviourDef = {
  id: 'drink',
  labelTr: LABEL.drink,
  minDwellS: 0,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, true, true),
    dip: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.drink, false, false),
    lap: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.drink, false, false),
    raise: meta(RES.BEAK | RES.HEAD, 'maintenance', LABEL.drink, false, false),
    peer: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.searchWater, true, false),
    searchLook: meta(RES.HEAD, 'maintenance', LABEL.searchWater, true, true),
  },
  start(c) {
    // Where to look for water is the place circuit's choice; sent nowhere, the bird looks about.
    const to = c.feedingPlace('water');
    if (to) return c.goTo(to);
    lookForBowl(c);
  },
  label(c) {
    // An onlooker sees the beak go into a cup with no water in it: that is searching for water,
    // not drinking (only the name; the movement is the same).
    const p = c.st.cur.phase;
    if (p !== 'dip' && p !== 'lap' && p !== 'raise') return null;
    const bowl = c.world.beakBowl('water');
    return bowl === null || bowl.amount <= EPS ? LABEL.searchWater : null;
  },
  next(c) {
    const cur = c.st.cur;
    // The bowl of water under the beak where the bird stands, whoever's it is.
    const bowl = c.world.beakBowl('water');
    switch (cur.phase) {
      case 'go':
        // Not standing at a bowl: its beak cannot get into water there; it looks about.
        if (!bowl) return lookForBowl(c);
        // The last leg of the way: the body turns to the bowl, then the beak goes down.
        if (c.turnToBowl()) return;
        // Full or empty, the beak goes into it: whether there is water is what the tongue finds.
        cur.site = bowl.id;
        // From here the motor circuit carries the drinking out: which phase comes after which and
        // how long each lasts is what its cells and the beak's touch of the water make of it.
        return c.phase('dip', MOTOR_S);
      case 'dip':
      case 'lap':
      case 'raise': {
        // What ran down the throat with the head raised is swallowed: it leaves the bowl it was
        // taken from now (the one under the beak; pushed off it, the one it drank from).
        const swallowed = c.motor.takeSwallow();
        const from = bowl ?? c.world.bowls().find((w) => w.id === cur.site) ?? null;
        const want = from ? Math.min(swallowed * SIP_ML, from.amount) : 0;
        const ml = from && want > EPS ? c.world.takeWater(from.id, want) : 0;
        if (ml > EPS) {
          c.outcome('water');
          c.world.state.totals.waterTakenMl += ml;
          drinkWater(c.bio, ml);
          c.emit({ type: 'sip', ml });
          c.st.stats.sips += 1;
          cur.n += 1;
          // Another sip unless the quench cells have silenced the drinking channel.
          if (!c.holds('water')) return c.finish();
        }
        const left = c.world.beakBowl('water');
        // The beak gets to no water from where the bird stands (§172).
        if (!left || c.motor.nothingThere()) {
          c.motor.stop();
          return elsewhere(c, 'water');
        }
        const next = c.motor.phase() ?? cur.phase;
        if (cur.phase === 'lap' && next !== 'lap' && ml <= EPS && left.amount <= EPS) {
          // The tongue lapped the bottom and the mouth came away dry: a disappointment the decision
          // circuit learns from, and the bird now knows the bowl is empty. It dips again while
          // its drinking channel still holds.
          rememberEmpty(c, 'water');
          if (!c.holds()) {
            c.motor.stop();
            return searchAfterNoWater(c);
          }
        }
        return c.phase(next, MOTOR_S);
      }
      // (Timed peering into an empty cup: only a bird saved in it before the circuit drank from it.)
      case 'peer':
        return searchAfterNoWater(c);
      case 'searchLook':
        if (cur.flag === LOOKING) return afterLook(c, 'water');
        cur.n += 1;
        if (cur.n < SEARCH_GROUND_LOOKS) return searchWaterLook(c);
        rememberEmpty(c, 'water');
        return c.finish();
      default:
        return c.finish();
    }
  },
  pose(c, p) {
    const cur = c.st.cur;
    switch (cur.phase) {
      case 'dip':
      case 'lap':
      case 'raise': {
        // The beak and the raised head are where the motor pools have moved them (the reach below
        // bends the body to the cup).
        // A circuit not yet running moves nothing: the head and the beak stay where they are. (Its output
        // is where the last action left them; read in the tick a phase came in at the very end of, before
        // the circuit started, the head went up 30° and down again within 130 ms: vision note §18.44a, 24 Dec 2026.)
        const o = motorOrHere(c);
        p.beakOpen = o.beakOpen;
        p.headPitch = o.headPitch;
        break;
      }
      default:
        p.headYaw = cur.a;
        p.headPitch = cur.b;
        break;
    }
  },
  reach(c) {
    const cur = c.st.cur;
    // The reach is the motor circuit's (§198, 22 Dec 2026; motion film of 22 Dec 2026, seed 7: at the
    // start of a dip, before the circuit ran, the output the last action left put the beak out 44 DIP
    // and back within one snapshot).
    if (!c.motor.isRunning()) return null;
    switch (cur.phase) {
      case 'dip':
      case 'lap':
      case 'raise':
        return beakTo(c, 'water', 'take', c.motor.out().reach, c.motor.out().reachV);
      default:
        return null;
    }
  },
};
