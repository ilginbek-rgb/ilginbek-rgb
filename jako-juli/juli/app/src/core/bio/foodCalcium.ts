/**
 * Calcium content of the foods, mg per 100 g as fed (edible part). Added 11 Dec 2026 for the
 * reproductive body: the shell of an egg is made from blood calcium, and the blood gets it from
 * the food (and from bone). Kept apart from the food table so that the panel's composition stays
 * untouched; the food id is the key.
 *
 * Sources (opened and read on 11 Dec 2026, notes `yem-kalsiyum.md`): USDA FoodData Central,
 * SR Legacy records (nutrient 301), FDC id given per item. The pellet has no verified calcium
 * value on any label that could be opened; its number is a simulation assumption (status V).
 * Seeds and nuts carry far more phosphorus than calcium (Ca:P 0.03–0.56), which is the numerical
 * ground of the link between seed diets and calcium deficiency.
 */
import type { ParamStatus } from '../types';

export interface FoodCalcium {
  mgPer100G: number;
  status: ParamStatus;
  source: string;
}

const FDC = (id: number, name: string) => `USDA FoodData Central SR Legacy "${name}", FDC ${id}, Ca (nutrient 301)`;

export const FOOD_CALCIUM: Readonly<Record<string, FoodCalcium>> = {
  pellet: {
    mgPer100G: 440,
    status: 'V',
    source:
      'Simülasyon varsayımı: açılabilen hiçbir pelet etiketinde Ca değeri yok; 0,44 % yalnızca bir arama özetinde (Roudybush Low Fat Maintenance) göründü, doğrulanmadı',
  },
  sunflower: {
    mgPer100G: 78,
    status: 'K',
    source: `${FDC(170562, 'Seeds, sunflower seed kernels, dried')}; iç (kabuksuz) değeri, yem tablosundaki bileşimle aynı kayıt`,
  },
  walnut: { mgPer100G: 98, status: 'K', source: FDC(170187, 'Nuts, walnuts, english') },
  almond: { mgPer100G: 269, status: 'K', source: FDC(170567, 'Nuts, almonds') },
  millet: { mgPer100G: 8, status: 'K', source: `${FDC(169702, 'Millet, raw')}; türü belirtilmemiş` },
  carrot: { mgPer100G: 33, status: 'K', source: FDC(170393, 'Carrots, raw') },
  broccoli: { mgPer100G: 47, status: 'K', source: FDC(170379, 'Broccoli, raw') },
  red_pepper: { mgPer100G: 7, status: 'K', source: FDC(170108, 'Peppers, sweet, red, raw') },
  apple: { mgPer100G: 6, status: 'K', source: FDC(171688, 'Apples, raw, with skin') },
  banana: { mgPer100G: 5, status: 'K', source: FDC(173944, 'Bananas, raw') },
  grape: { mgPer100G: 10, status: 'K', source: FDC(174683, 'Grapes, red or green (European type), raw') },
  chickpea_cooked: {
    mgPer100G: 49,
    status: 'K',
    source: FDC(173757, 'Chickpeas (garbanzo beans, bengal gram), mature seeds, cooked, boiled, without salt'),
  },
};

/** Calcium of a food, mg per 100 g as fed; 0 for a food with no entry (the toxic items, never eaten). */
export function foodCaMgPer100G(foodId: string): number {
  return FOOD_CALCIUM[foodId]?.mgPer100G ?? 0;
}
