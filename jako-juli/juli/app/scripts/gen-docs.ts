/**
 * gen-docs: writes docs/VARSAYIMLAR.md from the parameter registry and the food table.
 *
 *   npm run docs:params
 *
 * The output is deterministic: keys are sorted, no timestamps, no machine-specific paths.
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { allParams } from '../src/core/params';
import { FOODS, foodMEkJPerG } from '../src/core/food';
import type { FoodItem, ParamDef, ParamStatus } from '../src/core/types';

const OUT = path.resolve('docs', 'VARSAYIMLAR.md');

const STATUS_ORDER: ParamStatus[] = ['K', 'K-zayif', 'V'];
const STATUS_LABEL: Record<ParamStatus, string> = {
  K: 'K',
  'K-zayif': 'K-zayıf',
  V: 'V',
};

/** Turkish headings for the known key prefixes; an unknown prefix is shown as it is. */
const PREFIX_TITLE: Record<string, string> = {
  arb: 'Davranış seçici (utility puanlama)',
  body: 'Beden ve kondisyon',
  cloaca: 'Kloaka',
  curiosity: 'Merak dürtüsü',
  dev: 'Gelişim (12 aydan sonra)',
  diet: 'Diyet kalitesi',
  drink: 'İçme davranışı',
  eat: 'Yeme davranışı',
  energy: 'Enerji ve metabolizma',
  explore: 'Keşif davranışı',
  fatigue: 'Kas yorgunluğu',
  flight: 'Uçuş',
  gut: 'Sindirim kanalı',
  health: 'Sağlık',
  hop: 'Sıçrama (bacaklar)',
  hunger: 'Açlık ve tokluk',
  idle: 'Tünekte bekleme',
  ill: 'Halsizlik davranışı',
  iris: 'İris rengi',
  kidney: 'Böbrek ve idrar',
  lights: 'Işık saatleri',
  micro: 'Mikro hareketler',
  moult: 'Tüy dökümü',
  move: 'Hareket (yürüme, tırmanma, sıçrama)',
  offline: 'Kapalı zaman politikası',
  plumage: 'Tüy durumu',
  pointer: 'Fare imlecine tepki',
  pose: 'Duruş',
  preen: 'Tüy bakımı',
  rest: 'Dinlenme',
  route: 'Yol seçimi',
  search: 'Yem/su arama',
  sim: 'Simülasyon adımları',
  sleep: 'Uyku (fizyoloji)',
  sleepb: 'Uyku (davranış)',
  social: 'Sosyal ihtiyaç',
  stage: 'Yaşam evreleri',
  startle: 'İrkilme',
  stress: 'Stres',
  taste: 'Doğuştan tat tercihi',
  thirst: 'Susuzluk',
  trait: 'Kişilik özellikleri',
  trust: 'Güven',
  vocal: 'Doğal sesler',
  void: 'Dışkılama',
  water: 'Su dengesi',
  world: 'Dünya ve yerleşim',
};

function cell(v: string | number): string {
  return String(v).replace(/\r?\n/g, ' ').replace(/\|/g, '\\|').trim();
}

function fmtNum(v: number): string {
  if (Number.isInteger(v)) return String(v);
  return String(Number(v.toPrecision(6))).replace('.', ',');
}

function prefixOf(key: string): string {
  const i = key.indexOf('.');
  return i < 0 ? key : key.slice(0, i);
}

function countByStatus(items: readonly { status: ParamStatus }[]): Record<ParamStatus, number> {
  const c: Record<ParamStatus, number> = { K: 0, 'K-zayif': 0, V: 0 };
  for (const it of items) c[it.status] += 1;
  return c;
}

function paramSection(params: ParamDef[]): string[] {
  const groups = new Map<string, ParamDef[]>();
  for (const p of params) {
    const g = prefixOf(p.key);
    const list = groups.get(g);
    if (list) list.push(p);
    else groups.set(g, [p]);
  }
  const lines: string[] = [];
  lines.push('## Önek gruplarına göre sayılar', '');
  lines.push('| önek | grup | toplam | K | K-zayıf | V |', '|---|---|---|---|---|---|');
  const prefixes = Array.from(groups.keys()).sort();
  for (const g of prefixes) {
    const list = groups.get(g) ?? [];
    const c = countByStatus(list);
    lines.push(`| \`${g}\` | ${cell(PREFIX_TITLE[g] ?? g)} | ${list.length} | ${c.K} | ${c['K-zayif']} | ${c.V} |`);
  }
  lines.push('');
  for (const g of prefixes) {
    const list = (groups.get(g) ?? []).slice().sort((a, b) => (a.key < b.key ? -1 : a.key > b.key ? 1 : 0));
    lines.push(`## \`${g}\` — ${PREFIX_TITLE[g] ?? g}`, '');
    lines.push('| anahtar | değer | birim | anlam | durum | kaynak |', '|---|---|---|---|---|---|');
    for (const p of list) {
      lines.push(
        `| \`${cell(p.key)}\` | ${cell(fmtNum(p.value))} | ${cell(p.unit)} | ${cell(p.meaning)} | ${STATUS_LABEL[p.status]} | ${cell(p.source)} |`,
      );
    }
    lines.push('');
  }
  return lines;
}

const CATEGORY_TITLE: Record<FoodItem['category'], string> = {
  pellet: 'pelet',
  seed: 'tohum',
  nut: 'kuruyemiş',
  vegetable: 'sebze',
  fruit: 'meyve',
  legume: 'baklagil',
  treat: 'ödül',
  toxic: 'zehirli',
};

function foodSection(foods: readonly FoodItem[]): string[] {
  const lines: string[] = [];
  const sorted = foods.slice().sort((a, b) => (a.id < b.id ? -1 : a.id > b.id ? 1 : 0));
  const offerable = sorted.filter((f) => f.offerable);
  const toxic = sorted.filter((f) => !f.offerable);
  const c = countByStatus(foods);
  lines.push('## Besin tablosu (`src/core/food.ts`)', '');
  lines.push(
    'Bileşim, verildiği hâliyle 100 g başına gramdır (su + protein + yağ + NFE + lif + kül = 100). ' +
      'NFE (azotsuz öz madde, nitrogen-free extract) sindirilebilir karbonhidrattır. ' +
      'ME (metabolize olabilir enerji, metabolisable energy) tabloda kayıt defterindeki katsayılarla ' +
      'hesaplanır: (18·protein + 39·yağ + 17·NFE) / 100 kJ/g. Bu katsayıların papağanda doğrulanmadığını ' +
      '`energy.mePerG*` satırları belirtir. "en çok pay", günlük yenen miktarın bu besinden gelmesi önerilen ' +
      'en yüksek oranıdır (besinsel uygunluk; tat tercihinden ayrıdır).',
    '',
  );
  lines.push(
    `Toplam ${foods.length} kalem: ${offerable.length} verilebilir, ${toxic.length} asla verilmeyecek. ` +
      `Durum dağılımı: K ${c.K}, K-zayıf ${c['K-zayif']}, V ${c.V}.`,
    '',
  );
  lines.push('### Verilebilir besinler', '');
  lines.push(
    '| kimlik | ad | grup | su | protein | yağ | NFE | lif | kül | ME kJ/g | lokma g | işleme s/lokma | en çok pay | durum | kaynak |',
    '|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|',
  );
  for (const f of offerable) {
    lines.push(
      `| \`${f.id}\` | ${cell(f.nameTr)} | ${CATEGORY_TITLE[f.category]} | ${fmtNum(f.water)} | ${fmtNum(f.protein)} | ` +
        `${fmtNum(f.fat)} | ${fmtNum(f.nfe)} | ${fmtNum(f.fibre)} | ${fmtNum(f.ash)} | ${fmtNum(Number(foodMEkJPerG(f).toFixed(2)))} | ` +
        `${fmtNum(f.biteG)} | ${fmtNum(f.handlingS)} | ${fmtNum(f.maxShare)} | ${STATUS_LABEL[f.status]} | ${cell(f.source)} |`,
    );
  }
  lines.push('');
  lines.push('### Asla verilmeyecekler', '');
  lines.push(
    'Bu kalemler panelde yalnızca uyarı olarak listelenir; yem kabına konamaz (çekirdek reddeder). Bileşimleri hiçbir hesapta kullanılmaz.',
    '',
  );
  lines.push('| kimlik | ad | neden | durum | kaynak |', '|---|---|---|---|---|');
  for (const f of toxic) {
    lines.push(
      `| \`${f.id}\` | ${cell(f.nameTr)} | ${cell(f.toxicReasonTr ?? '')} | ${STATUS_LABEL[f.status]} | ${cell(f.source)} |`,
    );
  }
  lines.push('');
  return lines;
}

function render(): string {
  const params = allParams();
  const c = countByStatus(params);
  const lines: string[] = [];
  lines.push('# Varsayımlar ve parametreler', '');
  lines.push(
    '> Bu dosya `npm run docs:params` ile `scripts/gen-docs.ts` tarafından üretilir. Elle düzenlemeyin; ' +
      'değişiklik `src/core/**/paramDefs*.ts`, `src/core/bio/paramDefsA.ts`, `src/core/bio/paramDefsB.ts` ve ' +
      '`src/core/food.ts` içinde yapılır, sonra komut yeniden çalıştırılır.',
    '',
  );
  lines.push('## Bu belge ne anlatır', '');
  lines.push(
    'Simülasyonun kullandığı her sayısal sabit bir parametre kayıt defterinde (`src/core/params.ts`) tutulur. ' +
      'Her satırda değer, birim, Türkçe anlam, durum etiketi ve kaynak vardır. Bu belge o defterin ve besin ' +
      'tablosunun tam dökümüdür. Amaç, hangi sayının bir kaynağa dayandığını, hangisinin yalnızca simülasyonu ' +
      'çalıştırmak için seçilmiş bir varsayım olduğunu açıkça göstermektir.',
    '',
  );
  lines.push('## Durum etiketleri', '');
  lines.push('| etiket | anlamı |', '|---|---|');
  lines.push('| K | Kaynaklı: değer bir kaynakta bulundu ve sonradan zayıflatılmadı. |');
  lines.push(
    '| K-zayıf | Zayıf ya da ikincil kaynak: bakım kılavuzu, genel kuş allometrisi, başka bir papağan türü, ' +
      'üretici etiketi ya da yalnızca arama özetinde görülen bir değer. |',
  );
  lines.push(
    '| V | Simülasyon varsayımı: kaynak bulunamadı ya da kaynak desteklemedi; değer modelin tutarlı çalışması ' +
      'için seçildi veya ayarlandı. Kaynak sütununda "simülasyon varsayımı" yazar; varsa karşılaştırma ' +
      'verisi anlam sütunundadır. |',
  );
  lines.push('');
  lines.push(
    '**Kaynakların nasıl kontrol edildiği:** kaynaklar yalnızca web araması sonuç özetleri (snippet) üzerinden ' +
      'kontrol edildi. Hiçbir birincil makalenin ya da kitabın tam metni okunmadı. Bu yüzden "K-zayıf" ' +
      'etiketi "kaynak okundu ve doğrulandı" anlamına gelmez; "bir kaynakta böyle bir değerin geçtiği arama ' +
      'özetinde görüldü" anlamına gelir. Ayrıntı: `docs/BIYOLOJIK-KAYNAKLAR.md` ve `docs/veri/kaynak-dogrulama-2.json`.',
    '',
  );
  lines.push(
    '**Bu bir simülasyondur, veteriner rehberi değildir.** Buradaki sayılar gerçek bir kuşun bakımı, beslenmesi ' +
      'ya da sağlığı hakkında karar vermek için kullanılmamalıdır.',
    '',
  );
  lines.push(
    '**Bilinen açık — su dengesi:** jakolarda ölçülen su kullanımı pelet diyetinde günde yaklaşık 52 mL ' +
      '(n=8, ~490 g). Model kapalı bir su dengesi tutar ve aynı diyette günde yaklaşık 25–28 mL içer. ' +
      'Farkın nedeni bilinmiyor. Açıklama: `docs/BIYOLOJIK-KAYNAKLAR.md`, "Su dengesi açığı".',
    '',
  );
  lines.push(
    '**Bilinen açık — kayda girmeyen anlık beyin okumaları:** sinir beyninin önem sinyali ' +
      '(`brain.significance`) ve bölgelerin son yarım saniyedeki ateşleme hızları (`brain.rate.*`) kayda ' +
      'yazılmaz (ana ağaçta da böyle). Kayıttan açılan kuşta panel bu satırları beyin yeniden yaşayana ' +
      '(kulak açıkken ses duyana ya da imleci görene) kadar 0 gösterir. Ölçü: imleç geçişinden hemen sonra ' +
      'kesilen kayıtta 120 s sonra yalnız bu 7 satır farklıdır (ST, SAL, SOC, CD, RN, TN ve önem sinyali); ' +
      'kulak açılıp beyin yeniden yaşayınca yedisi de yeniden sıfırdan büyüktür ' +
      '(`tests/integration/simGazeSave.test.ts`). Önem sinyali öğrenmenin üçüncü etkenidir; kayıttan açılan ' +
      'kuşta 0\'dan başlar. Beynin en son ne zaman yaşadığı da kayda girmez: kulağı kapalıyken yalnız imleci ' +
      'görmüş bir kuş kayıttan açılıp kulağı açılınca, dinlenme süresini kulağın son açık olduğu andan sayar. ' +
      'Ölçülen örnekte tektumdan irkilme hücrelerine giden sinapsların gücü kulak açılınca kayıttan açılan ' +
      'kuşta doğuştan değerine döndü (1; kesintisiz kuşta alışmış hâliyle 0,988 kaldı); aynı imleç geçişi ' +
      'kulak açıkken yinelenince kayıttan açılan kuş kaçtı, kesintisiz kuş kaçmadı (sonra 0,985 ve 0,974).',
    '',
  );
  lines.push('## Toplam sayılar', '');
  lines.push('| durum | parametre sayısı |', '|---|---|');
  for (const s of STATUS_ORDER) lines.push(`| ${STATUS_LABEL[s]} | ${c[s]} |`);
  lines.push(`| toplam | ${params.length} |`, '');
  lines.push(...paramSection(params));
  lines.push(...foodSection(FOODS));
  return lines.join('\n').replace(/\n+$/, '') + '\n';
}

mkdirSync(path.dirname(OUT), { recursive: true });
const text = render();
writeFileSync(OUT, text, 'utf8');
const params = allParams();
console.log(`docs/VARSAYIMLAR.md yazıldı: ${params.length} parametre, ${FOODS.length} besin, ${text.split('\n').length - 1} satır.`);
