/**
 * Owner commands on the containers and the virtual droppings. They change only the world: a
 * refill never touches the bird's reserve, water or hunger. Refusals carry a Turkish message.
 */
import { getFood } from '../food';
import { P } from '../params';
import type { CommandResult } from '../types';
import { SURFACE } from './types';
import type { World } from './world';

const FOOD_CAPACITY = P('world.foodCapacityG');
const WATER_CAPACITY = P('world.waterCapacityMl');

const EPS = 1e-9;
const OK: CommandResult = { ok: true };

function refuse(messageTr: string): CommandResult {
  return { ok: false, messageTr };
}

function fmt(x: number): string {
  return (Math.round(x * 10) / 10).toString().replace('.', ',');
}

/** Puts food in the cup. Unknown or toxic items and overfilling are refused. */
export function addFood(world: World, foodId: string, grams: number): CommandResult {
  const food = typeof foodId === 'string' ? getFood(foodId) : undefined;
  if (!food) return refuse('Bu yem listede yok.');
  if (!food.offerable) {
    return refuse(`${food.nameTr} yem kabına konamaz: ${food.toxicReasonTr ?? 'papağanlar için zararlıdır.'}`);
  }
  if (!Number.isFinite(grams) || grams <= 0) return refuse('Yem miktarı sıfırdan büyük bir sayı olmalı.');
  const cup = world.state.foodCup;
  const present = world.foodTotalG();
  if (present + grams > FOOD_CAPACITY + EPS) {
    return refuse(
      `Yem kabı bu kadarını almaz: en fazla ${fmt(FOOD_CAPACITY)} g alır, şu an ${fmt(present)} g var. ` +
        `En çok ${fmt(Math.max(0, FOOD_CAPACITY - present))} g eklenebilir.`,
    );
  }
  const portion = cup.food.find((p) => p.foodId === food.id);
  if (portion) portion.grams += grams;
  else cup.food.push({ foodId: food.id, grams });
  return OK;
}

/** Empties and rinses the food cup: food, husks and any dropping in it are gone. */
export function emptyFoodCup(world: World): CommandResult {
  const cup = world.state.foodCup;
  cup.food = [];
  cup.debrisG = 0;
  cup.contaminated = false;
  world.removeDroppingsOn(SURFACE.rimFood);
  return OK;
}

/** Replaces the water with fresh water (full cup unless an amount is given). */
export function refillWater(world: World, ml: number | undefined): CommandResult {
  if (ml !== undefined && (!Number.isFinite(ml) || ml < 0)) return refuse('Su miktarı sıfır veya daha büyük bir sayı olmalı.');
  if (ml !== undefined && ml > WATER_CAPACITY + EPS) {
    return refuse(`Su kabı en fazla ${fmt(WATER_CAPACITY)} mL alır.`);
  }
  const cup = world.state.waterCup;
  cup.waterMl = ml ?? WATER_CAPACITY;
  cup.contaminated = false;
  world.removeDroppingsOn(SURFACE.rimWater);
  return OK;
}

export function cleanDropping(world: World, id: number): CommandResult {
  // A cup that caught the dropping stays contaminated until it is emptied or refilled.
  return world.removeDropping(id) ? OK : refuse('Bu iz zaten temizlenmiş.');
}

/** Removes every virtual dropping, the cup contamination and the husk debris. Food and water stay. */
export function cleanAll(world: World): CommandResult {
  world.clearDroppings();
  world.state.foodCup.contaminated = false;
  world.state.foodCup.debrisG = 0;
  world.state.waterCup.contaminated = false;
  return OK;
}
