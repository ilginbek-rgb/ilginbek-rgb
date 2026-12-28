/**
 * Food database. Composition is g per 100 g as fed and sums to exactly 100 for every item.
 *
 * Honesty tags: an item is `K-zayif` when at least its key values were found in the research
 * notes (label values, USDA mirrors, veterinary toxicity statements, all seen only as search
 * summaries); the remaining fields of such an item are assumptions, named in `source`.
 * Items with no sourced value at all are `V`, and so are the purely precautionary toxic items.
 * The ME factors 18/39/17 kJ/g have no psittacine validation (registry status `V`).
 *
 * Taste (`sensory`) and nutritional suitability (`maxShare`) are deliberately separate.
 */
import { P } from './params';
import type { FoodItem } from './types';

const ASSUMED = 'simülasyon varsayımı';
const REST = 'diğer alanlar simülasyon varsayımı';

type Composition = Pick<FoodItem, 'water' | 'protein' | 'fat' | 'nfe' | 'fibre' | 'ash'>;
type Handling = Pick<FoodItem, 'biteG' | 'handlingS' | 'wasteFrac' | 'needsFoot'>;

/** Default digestibility split (protein, fat, carbohydrate, ash); fibre is never absorbed. */
const DIGEST = { digestP: 0.85, digestF: 0.93, digestC: 0.9, digestAsh: 0.3 };
/** Fruit sugars are almost completely absorbed. */
const DIGEST_FRUIT = { ...DIGEST, digestC: 0.97 };

const TINT_PELLET: [number, number, number] = [122, 104, 62];
const TINT_SEED: [number, number, number] = [96, 108, 58];
const TINT_GREEN: [number, number, number] = [70, 112, 52];
const TINT_ORANGE: [number, number, number] = [176, 112, 48];
const TINT_RED: [number, number, number] = [168, 72, 52];
const TINT_FRUIT: [number, number, number] = [140, 120, 70];
const TINT_PURPLE: [number, number, number] = [104, 70, 96];
const TINT_NONE: [number, number, number] = [110, 100, 70];

function edible(
  id: string,
  nameTr: string,
  category: FoodItem['category'],
  comp: Composition,
  handling: Handling,
  sensory: FoodItem['sensory'],
  faecesTint: [number, number, number],
  maxShare: number,
  status: FoodItem['status'],
  source: string,
  digest: typeof DIGEST = DIGEST,
): FoodItem {
  return {
    id,
    nameTr,
    category,
    ...comp,
    ...digest,
    ...handling,
    sensory,
    faecesTint,
    maxShare,
    offerable: true,
    status,
    source,
  };
}

/**
 * Toxic items are listed for the panel only; they can never be offered, so their composition is
 * never used. `source` null marks a purely precautionary listing (no psittacine data): status `V`,
 * and the reason text itself says so.
 */
function toxic(id: string, nameTr: string, comp: Composition, toxicReasonTr: string, source: string | null): FoodItem {
  return {
    id,
    nameTr,
    category: 'toxic',
    ...comp,
    ...DIGEST,
    biteG: 0.3,
    handlingS: 10,
    wasteFrac: 0,
    needsFoot: false,
    sensory: { fat: 0, sugar: 0, crunch: 0, colour: 0 },
    faecesTint: TINT_NONE,
    maxShare: 0,
    offerable: false,
    toxicReasonTr,
    status: source === null ? 'V' : 'K-zayif',
    source:
      source === null
        ? ASSUMED
        : `Zehirlilik: ${source}; arama özetleri, papağanda doz-yanıt verisi yok. Bileşim alanları yaklaşık ${ASSUMED}, modelde kullanılmaz`,
  };
}

export const FOODS: readonly FoodItem[] = [
  edible(
    'pellet',
    'Bakım peleti',
    'pellet',
    { water: 10, protein: 14, fat: 5, nfe: 61.5, fibre: 4.5, ash: 5 },
    { biteG: 0.25, handlingS: 10, wasteFrac: 0.1, needsFoot: false },
    { fat: 0.15, sugar: 0.1, crunch: 0.7, colour: 0.2 },
    TINT_PELLET,
    1,
    'K-zayif',
    `Etiket değerleri (protein 14, yağ 5, lif 4,5, nem 10 g/100 g; tipik papağan peleti garantili analizi, satıcı sayfaları, arama özeti); kül ve NÖM farktan, ${REST}`,
  ),
  edible(
    'sunflower',
    'Ayçiçeği çekirdeği (kabuklu)',
    'seed',
    { water: 4.73, protein: 20.78, fat: 51.46, nfe: 11.4, fibre: 8.6, ash: 3.03 },
    { biteG: 0.1, handlingS: 11, wasteFrac: 0.4, needsFoot: false },
    { fat: 0.9, sugar: 0.1, crunch: 0.8, colour: 0.2 },
    TINT_SEED,
    0.1,
    'K-zayif',
    `USDA SR Legacy kurutulmuş ayçiçeği içi kaydı: 584 kcal, protein 20,8, yağ ~51 g/100 g (üçüncü taraf yansıları, ikinci doğrulama, arama özeti). Su 4,73, karbonhidrat 20,0, lif 8,6, kül 3,03 aynı kaydın bellekten alınmış değerleri, bu oturumda doğrulanmadı (NÖM = karbonhidrat − lif). Değerler iç (çekirdek) içindir; kabuk payı (atık) ve diğer alanlar ${ASSUMED}`,
  ),
  edible(
    'walnut',
    'Ceviz içi',
    'nut',
    { water: 4.1, protein: 15.23, fat: 65.21, nfe: 6.96, fibre: 6.7, ash: 1.8 },
    { biteG: 0.3, handlingS: 14, wasteFrac: 0.05, needsFoot: true },
    { fat: 1, sugar: 0.1, crunch: 0.7, colour: 0.2 },
    TINT_SEED,
    0.05,
    'K-zayif',
    `Protein 15,23 ve yağ 65,21 g/100 g (USDA FDC, California Walnut Commission bilgi notu üzerinden, arama özeti); ${REST}`,
  ),
  edible(
    'almond',
    'Badem içi',
    'nut',
    { water: 4.4, protein: 21.2, fat: 49.9, nfe: 9, fibre: 12.5, ash: 3 },
    { biteG: 0.3, handlingS: 15, wasteFrac: 0.05, needsFoot: true },
    { fat: 0.9, sugar: 0.1, crunch: 0.9, colour: 0.2 },
    TINT_SEED,
    0.05,
    'K-zayif',
    `Protein 21,2 g/100 g (USDA kökenli karşılaştırma sitesi, arama özeti); yağ değeri bulunamadı, yağ dahil ${REST}`,
  ),
  edible(
    'millet',
    'Darı',
    'seed',
    { water: 8.7, protein: 11, fat: 4.22, nfe: 64.28, fibre: 8.5, ash: 3.3 },
    { biteG: 0.05, handlingS: 6, wasteFrac: 0.2, needsFoot: false },
    { fat: 0.2, sugar: 0.2, crunch: 0.6, colour: 0.3 },
    TINT_SEED,
    0.1,
    'K-zayif',
    `Yağ 4,22 g/100 g (USDA FDC 169702, karşılaştırma sitesi üzerinden, arama özeti); protein dahil ${REST}`,
  ),
  edible(
    'carrot',
    'Havuç',
    'vegetable',
    { water: 88.28, protein: 0.93, fat: 0.24, nfe: 6.78, fibre: 2.8, ash: 0.97 },
    { biteG: 0.6, handlingS: 14, wasteFrac: 0.15, needsFoot: true },
    { fat: 0, sugar: 0.4, crunch: 0.9, colour: 0.9 },
    TINT_ORANGE,
    0.25,
    'K-zayif',
    `USDA SR Legacy çiğ havuç kaydı: 41 kcal, kalsiyum 33 mg/100 g (üçüncü taraf yansıları, ikinci doğrulama, arama özeti; kalsiyum modelde yok). Su 88,28 (toplam 100 olsun diye 88,29’dan), protein 0,93, yağ 0,24, karbonhidrat 9,58, lif 2,8, kül 0,97 aynı kaydın bellekten alınmış değerleri, doğrulanmadı (bir kayıtta su 87,7 görüldü). ${REST}`,
  ),
  edible(
    'broccoli',
    'Brokoli',
    'vegetable',
    { water: 89.3, protein: 2.82, fat: 0.4, nfe: 3.98, fibre: 2.6, ash: 0.9 },
    { biteG: 0.5, handlingS: 13, wasteFrac: 0.15, needsFoot: true },
    { fat: 0, sugar: 0.1, crunch: 0.5, colour: 0.6 },
    TINT_GREEN,
    0.25,
    'K-zayif',
    `Protein 2,82 g/100 g (USDA kökenli karşılaştırma sitesi, arama özeti); ${REST}`,
  ),
  edible(
    'red_pepper',
    'Kırmızı biber',
    'vegetable',
    { water: 92.2, protein: 1, fat: 0.3, nfe: 3.9, fibre: 2.1, ash: 0.5 },
    { biteG: 0.6, handlingS: 12, wasteFrac: 0.15, needsFoot: true },
    { fat: 0, sugar: 0.3, crunch: 0.6, colour: 1 },
    TINT_RED,
    0.25,
    'V',
    ASSUMED,
  ),
  edible(
    'apple',
    'Elma',
    'fruit',
    { water: 85.56, protein: 0.26, fat: 0.17, nfe: 11.41, fibre: 2.4, ash: 0.2 },
    { biteG: 0.6, handlingS: 15, wasteFrac: 0.1, needsFoot: true },
    { fat: 0, sugar: 0.8, crunch: 0.6, colour: 0.7 },
    TINT_FRUIT,
    0.1,
    'K-zayif',
    `USDA SR Legacy kabuklu çiğ elma kaydı: 52 kcal, su 85,56, karbonhidrat 13,81 g/100 g, kalsiyum 6 mg (üçüncü taraf yansıları, ikinci doğrulama, arama özeti). Protein 0,26, yağ 0,17, lif 2,4, kül ~0,2 aynı kaydın bellekten alınmış değerleri, doğrulanmadı (NÖM = karbonhidrat − lif). ${REST}`,
    DIGEST_FRUIT,
  ),
  edible(
    'banana',
    'Muz',
    'fruit',
    { water: 74.9, protein: 1.1, fat: 0.3, nfe: 20.3, fibre: 2.6, ash: 0.8 },
    { biteG: 0.7, handlingS: 11, wasteFrac: 0.05, needsFoot: true },
    { fat: 0.05, sugar: 0.9, crunch: 0.1, colour: 0.6 },
    TINT_FRUIT,
    0.1,
    'V',
    ASSUMED,
    DIGEST_FRUIT,
  ),
  edible(
    'grape',
    'Üzüm',
    'fruit',
    { water: 80.5, protein: 0.7, fat: 0.2, nfe: 17.2, fibre: 0.9, ash: 0.5 },
    { biteG: 0.8, handlingS: 12, wasteFrac: 0.1, needsFoot: true },
    { fat: 0, sugar: 1, crunch: 0.3, colour: 0.7 },
    TINT_PURPLE,
    0.1,
    'V',
    ASSUMED,
    DIGEST_FRUIT,
  ),
  edible(
    'chickpea_cooked',
    'Haşlanmış nohut',
    'legume',
    { water: 60.2, protein: 8.9, fat: 2.6, nfe: 19.8, fibre: 7.6, ash: 0.9 },
    { biteG: 0.5, handlingS: 12, wasteFrac: 0.1, needsFoot: true },
    { fat: 0.1, sugar: 0.1, crunch: 0.3, colour: 0.4 },
    TINT_PELLET,
    0.15,
    'K-zayif',
    `Protein 8,9 g/100 g (USDA kökenli karşılaştırma sitesi, arama özeti); ${REST}`,
  ),
  toxic(
    'avocado',
    'Avokado',
    { water: 73, protein: 2, fat: 15, nfe: 2, fibre: 7, ash: 1 },
    'Avokadodaki persin kuşlarda kalp kasına zarar verir; küçük miktarı bile öldürücü olabilir.',
    'MSD Veteriner El Kitabı, avokado zehirlenmesi (kafes kuşları tavuktan daha duyarlı; muhabbet kuşu ve kanaryada deneysel ölümler)',
  ),
  toxic(
    'chocolate',
    'Çikolata',
    { water: 1, protein: 8, fat: 43, nfe: 35, fibre: 11, ash: 2 },
    'Çikolatadaki teobromin ve kafein kuşlarda kalp ritmi bozukluğu, titreme, nöbet ve ölüme yol açabilir.',
    'Illinois Üniversitesi veteriner fakültesi evcil kuş zehirlenmeleri yazısı; tek doz tahmini bir kea otopsisinden (kursakta 20 g bitter çikolata, ~250 mg/kg teobromin)',
  ),
  toxic(
    'caffeine',
    'Kahve, çay ve kafeinli içecekler',
    { water: 99, protein: 0.1, fat: 0, nfe: 0.8, fibre: 0, ash: 0.1 },
    'Kafein kuşlarda ritim bozukluğu ve kalp durmasına yol açabilir.',
    'Illinois Üniversitesi veteriner fakültesi evcil kuş zehirlenmeleri yazısı; yalnız kafein için papağanda vaka bildirimi bulunamadı, çikolata vakalarından çıkarım',
  ),
  toxic(
    'alcohol',
    'Alkollü içecekler',
    { water: 92, protein: 0.4, fat: 0, nfe: 7.4, fibre: 0, ash: 0.2 },
    'Önlem amaçlı listelenir; papağanda veri bulunamadı. Alkolün kuşlarda organ sistemlerini baskılaması beklenir, bu yüzden hiç verilmez.',
    null,
  ),
  toxic(
    'onion_garlic',
    'Soğan ve sarımsak',
    { water: 86, protein: 2, fat: 0.2, nfe: 9.3, fibre: 1.9, ash: 0.6 },
    'Soğan ve sarımsak kuşlarda alyuvarları parçalayarak kansızlığa (hemolitik anemi) yol açabilir; papağanda denenmemiştir, önlem amaçlı kaçınılır.',
    'Illinois Üniversitesi veteriner fakültesi evcil kuş zehirlenmeleri yazısı; kuş kanıtı kazlarda taze soğan besleme denemesi (anemi ve karaciğer hasarı)',
  ),
  toxic(
    'salty_snack',
    'Tuzlu atıştırmalıklar (cips, kraker)',
    { water: 2, protein: 7, fat: 34, nfe: 49, fibre: 4, ash: 4 },
    'Önlem amaçlı listelenir; papağanda veri bulunamadı. Tuz zehirlenmesi tavuk ve yabani kuşlarda bilinir; taze su varken olası görülmez.',
    null,
  ),
  toxic(
    'xylitol',
    'Ksilitol (şekersiz sakız ve tatlılar)',
    { water: 2, protein: 0, fat: 0, nfe: 97.5, fibre: 0, ash: 0.5 },
    'Kuşlarda tek ve doğrulanmamış bir toplu ölüm bildirimi var (ksilitollü besleyiciden içen şeker kuşları); başka hayvanlarda da tehlikeli olduğu için önlem olarak hiç verilmez.',
    'kuş besin güvenliği listeleri; kuşlardaki tek kanıt ksilitollü besleyiciden içen 29 şeker kuşunun ölümü (tanı varsayımsal); bilinmeyen risk nedeniyle kaçınılır',
  ),
];

const BY_ID: ReadonlyMap<string, FoodItem> = new Map(FOODS.map((f) => [f.id, f]));

export function getFood(id: string): FoodItem | undefined {
  return BY_ID.get(id);
}

const ME_P = P('energy.mePerGProteinKJ');
const ME_F = P('energy.mePerGFatKJ');
const ME_C = P('energy.mePerGNfeKJ');

/**
 * Metabolisable energy of a food, kJ per g as fed: (18·protein + 39·fat + 17·NFE) / 100.
 * This is the only place where food energy is computed; digestibility is never applied to it.
 */
export function foodMEkJPerG(f: FoodItem): number {
  return (ME_P * f.protein + ME_F * f.fat + ME_C * f.nfe) / 100;
}
