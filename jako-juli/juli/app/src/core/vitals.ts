/**
 * Builds `Snapshot.vitals`: every state variable of the life engine with a Turkish label, its
 * value, unit and a one-line meaning, grouped for the panel. Read-only; nothing here feeds
 * back into the simulation.
 */
import { bmrKJPerDay } from './bio/engine';
import { e2Rise, eggBound, hypocalcaemia, ionisedCa, maturity } from './bio/repro';
import type { BioSignals, BioState, Egg, GutContent, SimState, VitalRow } from './types';

type Group = VitalRow['group'];

export interface VitalsExtra {
  behaviourLabelTr: string;
  hygiene: number;
  foodG: number;
  waterMl: number;
  droppings: number;
  /** The neural brain right now; absent when the caller has none. */
  brain?: {
    earOpen: boolean;
    /** The camera is switched on / the cells of seeing are awake right now. */
    eyeOpen: boolean;
    seeing: boolean;
    cells: number;
    synapses: number;
    livedS: number;
    arousal: number;
    significance: number;
    arousalGain: number;
    sightGain: number;
    /** Mean strength of the startle synapses from the ear and from the view of the surroundings, relative to how they were wired. */
    reflexGain: number;
    nearReflexGain: number;
    regions: Array<{ key: string; labelTr: string; rateHz: number }>;
    /** The place circuit: what it last chose and what it has learned. */
    place: {
      cells: number;
      synapses: number;
      leaderTr: string;
      firing: number;
      birdSeenTr: string;
      gainSee: number;
      gainBird: number;
      lastReward: number;
      outcomes: number;
      choices: number;
      /**
       * Where the escape race of the last startle that set the bird off to flee sent it ('' :
       * nowhere, or no such startle yet), and how many startles have sent it somewhere.
       */
      escapeTr: string;
      escapes: number;
    };
    /** The gaze circuit: where the head last turned. */
    gaze: {
      cells: number;
      synapses: number;
      /** The last look that came about ('' : none yet). */
      lastTr: string;
      looks: number;
    };
    /** The decision circuit in its last episode. */
    decision: {
      cells: number;
      synapses: number;
      leaderTr: string;
      channels: Array<{ key: string; labelTr: string; firing: number; tired: number }>;
      senses: Array<{ key: string; labelTr: string; firing: number }>;
      gain: number;
      gainEat: number;
      gainDrink: number;
      lastReward: number;
      outcomes: number;
    };
  };
}

/** Senses of the decision circuit that exist only at the moment of an outcome (not shown as rows). */
const OUTCOME_SENSE_KEYS: ReadonlySet<string> = new Set(['TF', 'TW', 'OF', 'OW']);

const STAGE_TR: Record<BioSignals['stage'], string> = {
  juvenile: 'genç',
  subadult: 'ergenlik öncesi',
  adult: 'yetişkin',
  senior: 'yaşlı',
};

const ACTIVITY_TR: Record<BioState['activity'], string> = {
  sleep: 'uyku',
  restQuiet: 'sakin tüneme',
  maintenance: 'bakım etkinliği',
  locomotion: 'yer değiştirme',
  flight: 'uçuş',
};

function round(x: number, digits: number): number {
  const f = Math.pow(10, digits);
  return Math.round(x * f) / f;
}

function gutTotal(g: GutContent): number {
  return g.w + g.d + g.r;
}

/** Same format as the panel header: whole months (365/12 days) and remaining days. */
function ageText(ageDays: number): string {
  const monthLen = 365 / 12;
  const d = Math.max(0, ageDays);
  const months = Math.floor(d / monthLen + 1e-9);
  const days = Math.max(0, Math.floor(d - months * monthLen + 1e-9));
  return `${months} ay ${days} gün`;
}

export function buildVitals(state: SimState, sig: BioSignals, extra: VitalsExtra): VitalRow[] {
  const bio = state.bio;
  const rows: VitalRow[] = [];
  const add = (group: Group, key: string, labelTr: string, value: number | string, unit: string, meaningTr: string): void => {
    rows.push({ key, group, labelTr, value, unit, meaningTr });
  };
  const num = (group: Group, key: string, labelTr: string, value: number, digits: number, unit: string, meaningTr: string): void => {
    add(group, key, labelTr, round(value, digits), unit, meaningTr);
  };

  /* ---- identity ---- */
  add('kimlik', 'name', 'Ad', state.identity.named ? state.identity.name : '(henüz öğrenmedi)', '', 'Kuşun kendi adı. Yazıyla verilmez: ona nasıl seslenildiğinden kendisi öğrenir (ses öğrenmesi henüz yapılmadı).');
  add('kimlik', 'species', 'Tür', 'Psittacus erithacus (jako)', '', 'Afrika gri papağanı.');
  add('kimlik', 'sex', 'Cinsiyet', state.identity.sex === 'male' ? 'erkek' : 'dişi', '', 'Kuşun cinsiyeti. Dişinin üreme bedeni (yumurtalık, yumurta kanalı, kalsiyum) ve hipotalamusu modellenir; bkz. Üreme.');
  add('kimlik', 'age', 'Yaş', ageText(sig.ageDays), '', 'Sim saatine göre yumurtadan çıkıştan beri geçen süre.');
  num('kimlik', 'ageDays', 'Yaş (gün)', sig.ageDays, 2, 'gün', 'Yaşın gün olarak değeri; tek saatten hesaplanır.');
  add('kimlik', 'stage', 'Yaşam evresi', STAGE_TR[sig.stage], '', 'Yaşa göre gelişim evresi.');
  num('kimlik', 'irisTone', 'İris rengi', bio.irisTone, 3, '0..1', '0 koyu gri (yavru), 1 soluk sarı (yetişkin); yaşla açılır.');
  num('kimlik', 'tailAdult', 'Yetişkin kuyruk tüyü', bio.plumage.tail.adultFrac, 3, 'oran', 'Kuyruk tüylerinin yetişkin kuşağıyla değişmiş oranı.');
  num('kimlik', 'wingAdult', 'Yetişkin kanat tüyü', bio.plumage.wings.adultFrac, 3, 'oran', 'Kanat tüylerinin yetişkin kuşağıyla değişmiş oranı.');
  num('kimlik', 'contourAdult', 'Yetişkin gövde tüyü', bio.plumage.contour.adultFrac, 3, 'oran', 'Gövde tüylerinin yetişkin kuşağıyla değişmiş oranı.');
  add('kimlik', 'moulting', 'Tüy değişimi', bio.plumage.moulting ? 'sürüyor' : 'yok', '', 'Şu anda bir tüy değişim dalgası olup olmadığı.');
  num('kimlik', 'idealMass', 'Bireysel ideal kütle', bio.idealMass, 1, 'g', 'Bu bireyin yetişkinlikteki ideal yapısal kütlesi.');

  /* ---- body ---- */
  num('beden', 'mass', 'Vücut kütlesi', sig.mass, 1, 'g', 'Yağsız doku, yağ, vücut suyu ve sindirim içeriğinin toplamı.');
  num('beden', 'bcs', 'Vücut kondisyonu', sig.bcs, 2, '1..5', 'Göğüs kemiği kondisyon puanı; 3 idealdir.');
  num('beden', 'lean', 'Yağsız doku', bio.lean, 1, 'g', 'Referans su oranındaki yağsız yapısal doku.');
  num('beden', 'fat', 'Yağ deposu', bio.fat, 2, 'g', 'Depolanmış yağ.');
  num('beden', 'reserve', 'Kısa süreli enerji deposu', bio.reserve, 1, 'kJ', 'Glikojen ve dolaşımdaki yakıt; açlık bundan türetilir.');
  num('beden', 'water', 'Vücut suyu', bio.water, 1, 'mL', 'Sindirim kanalı dışındaki vücut suyu; susuzluk bundan türetilir.');
  num('beden', 'bmr', 'Bazal metabolizma', bmrKJPerDay(bio), 1, 'kJ/gün', 'Allometrik denklemle hesaplanan bazal enerji harcaması.');
  num('beden', 'health', 'Sağlık göstergesi', bio.health, 3, '0..1', 'Alt göstergelerin birleşimi; 1 iyi. Tıbbi tanı değildir.');
  num('beden', 'healthNutrition', 'Sağlık: beslenme', bio.healthParts.nutrition, 3, '0..1', 'Vücut kondisyonunun ideale yakınlığı.');
  num('beden', 'healthHydration', 'Sağlık: su dengesi', bio.healthParts.hydration, 3, '0..1', 'Vücut suyu eksiğinin etkisi.');
  num('beden', 'healthHygiene', 'Sağlık: ortam temizliği', bio.healthParts.hygiene, 3, '0..1', 'Birikmiş dışkının etkisi.');
  num('beden', 'healthSleep', 'Sağlık: uyku', bio.healthParts.sleep, 3, '0..1', 'Son gündeki uyku süresinin yeterliliği.');
  num('beden', 'healthStress', 'Sağlık: stres', bio.healthParts.stress, 3, '0..1', 'Taban düzeyin üstündeki stresin etkisi.');
  num('beden', 'healthDiet', 'Sağlık: diyet bileşimi', bio.healthParts.dietQuality, 3, '0..1', 'Son 7 günde yenenlerin önerilen paylara uygunluğu.');
  num('beden', 'healthRepro', 'Sağlık: üreme', bio.healthParts.reproduction, 3, '0..1', 'Düşük kan kalsiyumu ya da çıkmayan bir yumurta (yumurta bağlanması) bunu düşürür.');
  num('beden', 'plumageCare', 'Tüy durumu', bio.plumage.care, 3, '0..1', 'Tüy bakımıyla korunan tüy düzeni; bakım yapılmazsa azalır.');
  num('beden', 'fatigue', 'Kas yorgunluğu', bio.fatigue, 3, '0..1', 'Uçuş ve yürüyüşle artar, dinlenince azalır.');
  num('beden', 'sleepPressure', 'Uyku baskısı', bio.sleepPressure, 3, '0..1', 'Uyanık kaldıkça artar, uykuda azalır.');
  num('beden', 'sleepToday', 'Son 24 saatte uyku', bio.sleepSecToday / 3600, 2, 'sa', 'Kayan pencerede uyunan süre.');

  /* ---- digestion ---- */
  const gut = (key: string, name: string, g: GutContent): void => {
    num('sindirim', `${key}Mass`, `${name} içeriği`, gutTotal(g), 2, 'g', `${name} içindeki su, sindirilebilir ve sindirilemez kuru madde toplamı.`);
    num('sindirim', `${key}Water`, `${name}: su`, g.w, 2, 'mL', `${name} içindeki serbest su.`);
    num('sindirim', `${key}Digestible`, `${name}: sindirilebilir`, g.d, 3, 'g', `${name} içindeki emilebilir kuru madde.`);
    num('sindirim', `${key}Residue`, `${name}: posa`, g.r, 3, 'g', `${name} içindeki sindirilemeyen kuru madde.`);
    num('sindirim', `${key}Energy`, `${name}: enerji`, g.e, 2, 'kJ', `${name} içeriğinin henüz emilmemiş metabolik enerjisi.`);
  };
  gut('crop', 'Kursak', bio.crop);
  gut('gastric', 'Mide', bio.gastric);
  gut('intestine', 'Bağırsak', bio.intestine);
  num('sindirim', 'cloacaResidue', 'Kloaka: dışkı posası', bio.cloaca.r, 3, 'g', 'Kloakada bekleyen dışkının kuru kısmı.');
  num('sindirim', 'cloacaFaecalWater', 'Kloaka: dışkı suyu', bio.cloaca.wFaecal, 3, 'mL', 'Dışkıya bağlı su.');
  num('sindirim', 'cloacaUrates', 'Kloaka: üratlar', bio.cloaca.urates, 3, 'g', 'Dışkının beyaz ürat kısmı.');
  num('sindirim', 'cloacaUrine', 'Kloaka: sıvı idrar', bio.cloaca.urine, 3, 'mL', 'Dışkının berrak sıvı kısmı.');
  num('sindirim', 'cloacaSolutes', 'Kloaka: çözünmüş maddeler', bio.cloaca.solutes, 4, 'g', 'İdrarda çözünmüş mineral ve ürat dışı azot.');
  num('sindirim', 'nPool', 'Atılmayı bekleyen azot', bio.nPool, 3, 'g protein', 'Yıkılmış proteinin henüz atılmamış kısmı.');
  num('sindirim', 'mineralPool', 'Atılmayı bekleyen mineral', bio.mineralPool, 4, 'g', 'Emilmiş minerallerin böbrekten atılmayı bekleyen kısmı.');
  num('sindirim', 'voidJitter', 'Dışkılama eşiği çarpanı', bio.voidJitter, 3, 'çarpan', 'Her dışkıdan sonra yeniden çekilen rastgele eşik çarpanı.');

  /* ---- needs ---- */
  num('ihtiyac', 'hunger', 'Açlık', sig.hunger, 3, '0..1', 'Enerji deposu, sindirim doluluğu ve yağ durumundan her an türetilir.');
  num('ihtiyac', 'thirst', 'Susuzluk', sig.thirst, 3, '0..1', 'Vücut suyu eksiğinden her an türetilir.');
  num('ihtiyac', 'satiety', 'Tokluk', sig.satiety, 3, '0..1', 'Kursak doluluğu; öğün bununla biter.');
  num('ihtiyac', 'voidUrge', 'Dışkılama isteği', sig.voidUrge, 3, 'oran', 'Kloaka doluluğunun eşiğe oranı; 1 ve üstünde dışkılar.');
  num('ihtiyac', 'sleepPropensity', 'Uyku eğilimi', sig.sleepPropensity, 3, 'eğilim', 'Uyku baskısı + karanlık − günlük uyanıklık ritmi.');
  num('ihtiyac', 'curiosity', 'Merak dürtüsü', bio.curiosity, 3, '0..1', 'Uyanıkken artar, keşifle azalır.');
  num('ihtiyac', 'socialNeed', 'Sosyal ihtiyaç', bio.socialNeed, 3, '0..1', 'Etkileşim olmadan zamanla artar.');
  num('ihtiyac', 'stress', 'Stres', bio.stress, 3, '0..1', 'Ani uyaranlarla artar, sakin ortamda taban düzeye döner.');

  /* ---- state ---- */
  add('durum', 'behaviour', 'Davranış', extra.behaviourLabelTr, '', 'Kuşun şu an yaptığı işin tarafsız etogram adı.');
  add('durum', 'activity', 'Etkinlik düzeyi', ACTIVITY_TR[bio.activity], '', 'Enerji harcamasının hesaplandığı etkinlik sınıfı.');
  add('durum', 'asleep', 'Uyku durumu', bio.asleep ? 'uyuyor' : 'uyanık', '', 'Kuşun uykuda olup olmadığı.');
  num('durum', 'hourOfDay', 'Kuşun saati', sig.hourOfDay, 2, 'sa', 'Kuşun günlük ritmine göre günün saati.');
  num('durum', 'darkness', 'Karanlık', sig.darkness, 2, '0..1', '0 gündüz, 1 gece; alacakaranlıkta ara değer.');
  num('durum', 'speed', 'Zaman hızı', state.speed, 0, '×', 'Sim saatinin gerçek zamana göre hızı.');
  num('durum', 'hygiene', 'Ortam temizliği', extra.hygiene, 3, '0..1', '1 temiz; birikmiş dışkının şimdiki kütlesi (sıvı kısım emilir, dışkı kurur) 30 g olunca 0.');
  num('durum', 'droppingCount', 'Temizlenmemiş dışkı', extra.droppings, 0, 'adet', 'Ortamdaki sanal dışkı izlerinin sayısı.');
  num('durum', 'foodInCup', 'Kaptaki yem', extra.foodG, 1, 'g', 'Yem kabında kalan toplam yem.');
  num('durum', 'waterInCup', 'Kaptaki su', extra.waterMl, 1, 'mL', 'Su kabında kalan su.');
  add('durum', 'options.offlinePolicy', 'Kapalıyken', state.options.offlinePolicy, '', 'Uygulama kapalıyken uygulanacak kural (bakım modu ya da gerçeğe yakın).');
  num('durum', 'options.lightsOnHour', 'Işıkların açılması', state.options.lightsOnHour, 2, 'sa', 'Kuşun gününün başladığı saat.');
  num('durum', 'options.lightsOffHour', 'Işıkların kapanması', state.options.lightsOffHour, 2, 'sa', 'Kuşun gecesinin başladığı saat.');

  /* ---- neural brain ---- */
  const br = extra.brain;
  if (br) {
    add('beyin', 'brain.ear', 'Kulak (mikrofon)', br.earOpen ? 'duyuyor' : 'duymuyor', '', 'Mikrofon açıkken ses, frekans bantlarındaki düzey olarak işitme sinirine verilir. Ses kaydedilmez. Kulak kapalıyken beynin bu kısmı çalışmaz.');
    add('beyin', 'brain.eye', 'Göz (kamera)', !br.eyeOpen ? 'görmüyor' : br.seeing ? 'görüyor' : 'açık, görüntü bekliyor', '', 'Kamera açıkken görüntü 12 × 9 karelik kaba bir ızgaranın ışık düzeylerine indirilir ve retinaya verilir; kuş aydınlığı, karanlığı ve değişimi görür, yüz ya da insan tanımaz. Görüntü kaydedilmez. Uyurken gözler kapalıdır.');
    num('beyin', 'brain.cells', 'Sinir hücresi', br.cells, 0, 'adet', 'Beynin şu an kurulu kısmındaki hücre sayısı (işitme, uyarılma, irkilme, çağrı). Gerçek bir papağan beyninin çok küçük bir modelidir.');
    num('beyin', 'brain.synapses', 'Sinaps', br.synapses, 0, 'adet', 'Hücreler arasındaki bağlantı sayısı. Bağlantı düzeni kuşun tohumundan gelir; her kuşta farklıdır.');
    num('beyin', 'brain.lived', 'Duyarak geçen süre', br.livedS / 60, 1, 'dk', 'Beynin kulak açıkken yaşadığı toplam süre.');
    num('beyin', 'brain.arousal', 'Uyarılma düzeyi', br.arousal, 3, '0..1', 'Uyarılma çekirdeğinin saldığı taşıyıcının düzeyi. Yükselince kuş durup dinler; sinirli kuşta irkilme kolaylaşır.');
    num('beyin', 'brain.significance', 'Önem sinyali', br.significance, 3, '0..1', 'İrkilmenin ardından yükselir. Yüksekken o sırada duyulan sesin uyarılma sinapsları güçlenir, düşükken zayıflar.');
    num('beyin', 'brain.arousalGain', 'Uyarılma sinapslarının gücü', br.arousalGain, 4, 'çarpan', 'Öğrenebilen sinapsların, doğuştan ağırlıklarına göre ortalaması. 1 = hiç değişmemiş; küçüldükçe kuş duyduğu seslere alışmış demektir.');
    num('beyin', 'brain.sightGain', 'Görsel uyarılma sinapslarının gücü', br.sightGain, 4, 'çarpan', 'Görsel bellekten uyarılma çekirdeğine giden, öğrenebilen sinapsların doğuştan ağırlıklarına göre ortalaması. 1 = hiç değişmemiş; küçüldükçe kuş gördüğü hareketlere alışmış demektir.');
    num('beyin', 'brain.reflexGain', 'Sese irkilme sinapslarının gücü', br.reflexGain, 4, 'çarpan', 'İşitme sinirinden irkilme hücrelerine giden sinapsların doğuştan ağırlıklarına göre ortalaması. Ardında bir şey olmayan ses tekrar tekrar irkiltince zayıflar (alışma), günler içinde geri gelir.');
    num('beyin', 'brain.nearReflexGain', 'Çevredeki şeye irkilme sinapslarının gücü', br.nearReflexGain, 4, 'çarpan', 'Kuşun ekrandaki çevresini (şimdilik fare imlecini) gören tektumdan irkilme hücrelerine giden sinapsların doğuştan ağırlıklarına göre ortalaması. İmleç yakınından geçip bir şey olmadıkça zayıflar (alışma), günler içinde geri gelir.');
    for (const r of br.regions) {
      num('beyin', `brain.rate.${r.key}`, r.labelTr, r.rateHz, 1, 'Hz', 'Bu bölgedeki hücrelerin son yarım saniyedeki ortalama ateşleme hızı.');
    }
    const dc = br.decision;
    num('beyin', 'decision.cells', 'Karar devresi: hücre', dc.cells, 0, 'adet', 'Ne yapacağını seçen devredeki hücre sayısı: beden sinyallerini algılayan gruplar, yarışan eylem kanalları, onları yarıştıran baskılayıcı hücreler ve ödül hücreleri.');
    num('beyin', 'decision.synapses', 'Karar devresi: sinaps', dc.synapses, 0, 'adet', 'Bu devredeki bağlantı sayısı. Hangi algının hangi eylemi ittiği doğuştan bağlıdır; ağırlıklar kuştan kuşa değişir ve deneyimle değişir.');
    add('beyin', 'decision.leader', 'Son karar anında öne geçen', dc.leaderTr || 'hiçbiri', '', 'Devre, bir eylem sürerken birkaç saniyede bir ve her eylem bittiğinde sorulur. En çok ateşleyen eylem kanalı budur; süren eylemi kesmesi için ikinciyi açık farkla geçmesi gerekir.');
    for (const c of dc.channels) {
      num('beyin', `decision.channel.${c.key}`, `Kanal: ${c.labelTr}`, c.firing, 2, '0..1', 'Bu eylem kanalının son karar anındaki ateşlemesi (tam ateşlemeye oranı).');
    }
    for (const sn of dc.senses) {
      if (OUTCOME_SENSE_KEYS.has(sn.key)) continue;
      num('beyin', `decision.sense.${sn.key}`, `Algı: ${sn.labelTr}`, sn.firing, 2, '0..1', 'Bu beden sinyalini algılayan hücre grubunun son karar anındaki ateşlemesi (tam ateşlemeye oranı).');
    }
    num('beyin', 'decision.gainEat', 'Açlık→yeme sinapslarının gücü', dc.gainEat, 4, 'çarpan', 'Doğuştan ağırlığa göre ortalama. Açken alınan her lokmada ödül hücreleri boşalır ve bu sinapslar güçlenir; kap boş bulununca boşalım durur ve zayıflarlar. Yenilenmezse günler içinde 1 değerine döner.');
    num('beyin', 'decision.gainDrink', 'Susuzluk→içme sinapslarının gücü', dc.gainDrink, 4, 'çarpan', 'Doğuştan ağırlığa göre ortalama; susuzken alınan her yudumda güçlenir, su kabı boş bulununca zayıflar.');
    num('beyin', 'decision.lastReward', 'Son ödül sinyali', dc.lastReward, 2, 'oran', 'Ödül hücrelerinin son sonuca yanıtı, dinlenim boşalımına göre: artı değer patlama (tat), eksi değer duraklama (beklenen tat gelmedi).');
    num('beyin', 'decision.outcomes', 'Ödül hücrelerine ulaşan sonuç', dc.outcomes, 0, 'adet', 'Bu kuşun ömründe ödül hücrelerinin yanıtladığı lokma, yudum ve boş kap sayısı.');
  }

  if (br) {
    const pc = br.place;
    num('beyin', 'place.cells', 'Yer devresi: hücre', pc.cells, 0, 'adet', 'Odayı gören ve nereye gidileceğini seçen devredeki hücre sayısı: her yer alanı için durma yeri gören grup, öbür kuşu gören gruplar, yarışan gitme grupları, baskılayıcı hücreler ve ödül hücreleri.');
    num('beyin', 'place.synapses', 'Yer devresi: sinaps', pc.synapses, 0, 'adet', 'Bu devredeki bağlantı sayısı. Her görme grubu kendi alanının gitme grubunu uyarır; öbür kuşu gören hücreler gitme hücrelerine seyrek ve çok zayıf bağlıdır. İkisi de öğrenir.');
    add('beyin', 'place.leader', 'Son yer seçiminde kazanan alan', pc.leaderTr || 'hiçbiri', '', 'Keşfe çıkarken kuş çevresine bakar ve yer alanlarının gitme grupları yarışır; belli sayıda ateşlemeye ilk ulaşan alan gidilecek yerdir. Hiçbiri ulaşamazsa kuş olduğu yerde kalır.');
    add('beyin', 'place.birdSeen', 'Öbür kuşun görüldüğü yer', pc.birdSeenTr || 'görüş alanında yok', '', 'Son bakışta öbür kuşu gören hücre grubunun odadaki yeri. Bu hücrelerden "ona git" ya da "ondan uzak dur" diyen bir bağ yoktur.');
    num('beyin', 'place.gainSee', 'Yer→gitme sinapslarının gücü', pc.gainSee, 4, 'çarpan', 'Doğuştan ağırlığa göre ortalama. Varılan yerde yakında başka bir kuş bulununca ödül hücreleri patlar ve o yerin sinapsları güçlenir; zamanla doğuştan değerine döner.');
    num('beyin', 'place.gainBird', 'Kuş görme→gitme sinapslarının gücü', pc.gainBird, 4, 'çarpan', 'Doğuştan ağırlığa göre ortalama. Doğuştan çok zayıftır; öbür kuş görülürken gidilen yerde ödül gelirse güçlenir.');
    num('beyin', 'place.lastReward', 'Yer devresi: son ödül sinyali', pc.lastReward, 2, 'oran', 'Son varışta ödül hücrelerinin yanıtı, dinlenim boşalımına göre. Yakında kuş yoksa sıfıra yakındır; sosyal ihtiyaç yüksekken yakınlık daha büyük patlama verir.');
    num('beyin', 'place.outcomes', 'Yer devresi: değerlendirilen varış', pc.outcomes, 0, 'adet', 'Bu kuşun ömründe yer devresinin gönderdiği yere varıp sonucunu ödül hücrelerine bildirdiği sefer sayısı.');
    num('beyin', 'place.choices', 'Yer devresi: seçim anı', pc.choices, 0, 'adet', 'Bu kuşun ömründe yer alanlarının yarıştığı an sayısı.');
    add('beyin', 'place.escape', 'Son kaçışta kazanan alan', pc.escapeTr || 'hiçbiri', '', 'Ürkme kuşu kaçmaya kalkıştırdığında yer alanlarının gitme grupları yeniden yarışır. Bu yarışta her alanın görme hücreleri, o alanda görülen durma yerlerinin yalnız kuşun bulunduğu yerden uçarak yolu açık olan payını taşır (gözün gördüğü: arada uçuşu kesen bir şey var mı); yolu hiç açık olmayan alan yarışı kazanamaz. Kuşun bulunduğu yerin çevresindeki alanların ve başının yakınında son kıpırtının görüldüğü yönde kalan alanların tehlike hücreleri o alanların gitme hücrelerini bastırır, alarm hücreleri hepsini biraz iter. Belli sayıda ateşlemeye açık farkla ilk ulaşan ve yolu açık durma yeri görünen alan kaçılacak yerdir; hiçbiri ulaşamazsa kuş uçmaz, çömelir, sonra donup bakar. Kaçmaya kalkışmadan donup kalınan bir ürkmede yarış olmaz, değer bir önceki kaçıştan kalır. Değer yarışın kazandığı alandır: çömelme bitince kuş o alana yeniden bakar ve yolu açık noktalardan hangisine uçacağını zar seçer; o anda yolu açık nokta kalmamışsa uçmaz, donar. Seçilen noktaya doğrudan uçar (yolda önüne bir şey çıkmazsa); zemine inerse çeyrek boy kadar ileri koşup durur.');
    num('beyin', 'place.escapes', 'Yer devresi: kaçış', pc.escapes, 0, 'adet', 'Bu kuşun ömründe ürkmenin ardından yer devresinin bir yere gönderdiği kaçış sayısı. Kaçışlar devreye bir şey öğretmez.');
    const gz = br.gaze;
    num('beyin', 'gaze.cells', 'Bakış devresi: hücre', gz.cells, 0, 'adet', 'Başın nereye döneceğini seçen devredeki hücre sayısı: gözün yakınındaki her yönü gören gruplar, kameranın gördüğü odanın iki yanını gören gruplar, başın her duruşu için yarışan birer grup ve onları yarıştıran baskılayıcı hücreler.');
    num('beyin', 'gaze.synapses', 'Bakış devresi: sinaps', gz.synapses, 0, 'adet', 'Bu devredeki bağlantı sayısı. Her yön grubu başı o yöne çeviren duruşları, kameranın her yanı odanın o yanına bakan duruşları uyarır; her duruş grubu kendini uyarır, hepsi baskılayıcı hücreler üzerinden birbirini bastırır. Bağlar doğuştandır, öğrenmez.');
    add('beyin', 'gaze.last', 'Son bakışta başın döndüğü yön', gz.lastTr || 'henüz yok', '', 'Kuş her bakışta başının duruşlarını yarıştırır; belli sayıda ateşlemeye açık farkla ilk ulaşan duruş yarışı kazanır, hiçbiri ulaşamazsa baş olduğu yerde kalır. Başın döndüğü yön kazananın ızgara noktası değildir: karar anında kazanan grubun ve komşularının ateşlemesinden ve eşik altı uyarılmasından okunur, bu yüzden kazananın noktasından yarım adımdan az sapar ve iki bakış aynı açıya pek düşmez. Değer: gaganın döndüğü ekran yanı, başın yandan ileri bakıştan izleyiciye doğru ne kadar döndüğü (0° yandan ileri, 90° tam izleyiciye, 180° geriye; öbür yana dönüş ekranın içine) ve eğimi. Dinlerken başın yalnız hangi yana eğileceği için yapılan yarış burada gösterilmez: baş o yöne dönmez.');
    num('beyin', 'gaze.looks', 'Bakış devresi: bakış', gz.looks, 0, 'adet', 'Bu kuşun ömründe bakış devresinde bir duruşun kazandığı ve başın o duruşa döndüğü bakış sayısı. Dinlerken yalnız yanı okunan yarışlar sayılmaz.');
  }

  /* ---- reproduction (read-only) ---- */
  if (state.identity.sex !== 'male') {
    const r = bio.repro;
    const ovi = r.oviduct;
    const OVI_TR: Record<string, string> = { infundibulum: 'huni (döllenme)', magnum: 'magnum (ak)', isthmus: 'isthmus (zarlar)', shell: 'kabuk bezi', ready: 'kabuk bitti, çıkmayı bekliyor' };
    num('ureme', 'repro.maturity', 'Üreme ekseninin olgunluğu', maturity(r, sig.ageDays), 3, '0..1', 'Hipotalamus–hipofiz–yumurtalık ekseninin olgunluğu. Jakoda cinsel olgunluk 3–5 yaştır; bu kuşun ergenlik yaşı kendi tohumundan bir kez çekildi.');
    num('ureme', 'repro.pubertyYears', 'Bu kuşun ergenlik yaşı', r.pubertyDays / 365.25, 2, 'yıl', 'Eksenin yarı yarıya olgunlaştığı yaş (3–5 yıl arasında, bireysel).');
    num('ureme', 'repro.t3', 'Uzun gün durumu', r.t3, 3, '0..1', 'Derin beyin ışık algılayıcılarının ve tiroit hormonu anahtarının gün uzunluğuna yanıtı (ışık takvimi 12 saatin altında 0, 15 saatte 1).');
    num('ureme', 'repro.gnrh', 'GnRH hücrelerinin ateşlemesi', r.gnrh, 3, '0..1', 'Hipotalamustaki GnRH-I hücrelerinin son bölümdeki ateşlemesi, tam hızın payı. Hipofiz LH ve FSH ile buna yanıt verir.');
    num('ureme', 'repro.vip', 'VIP hücrelerinin ateşlemesi', r.vip, 3, '0..1', 'Prolaktini süren hücrelerin ateşlemesi; kuluçka lekesine değen yumurtalar bunu artırır.');
    num('ureme', 'repro.pom', 'Medial preoptik hücrelerin ateşlemesi', r.pom, 3, '0..1', 'Oestradiolün uyarılabilir kıldığı hücreler: eşin yakınlığına, kovuğa ve temasa yanıt verirler.');
    num('ureme', 'repro.lh', 'LH', r.lh, 3, '0..1', 'Lüteinleştirici hormon, göreli düzey. Olgun folikülün progesteronu onu yükseltip dalga yaptığında 6,5 saat sonra yumurtlama olur.');
    num('ureme', 'repro.fsh', 'FSH', r.fsh, 3, '0..1', 'Folikül uyarıcı hormon, göreli düzey. 0,3 üstünde küçük sarı foliküller toplanır ve yumurta sarısı birikmeye başlar.');
    num('ureme', 'repro.prl', 'Prolaktin', r.prl, 3, '0..1', 'Kuluçka hormonu, göreli düzey. GnRH hücrelerini baskılar: yumurtaların üzerinde oturan dişide yumurtlama durur.');
    num('ureme', 'repro.e2', 'Oestradiol', r.e2, 0, 'pg/mL', 'Foliküllerin salgıladığı oestradiol (üreme dışı yaklaşık 55, tepe yaklaşık 200 pg/mL; sığırcık ölçümleri).');
    num('ureme', 'repro.e2Rise', 'Oestradiol yükselişi', e2Rise(r), 3, '0..1', 'Üreme dışı düzeyden tepeye doğru alınan yol.');
    num('ureme', 'repro.p4', 'Progesteron', r.p4, 3, '0..1', 'Sarısı tamamlanmış folikülün LH altında salgıladığı progesteron, göreli düzey.');
    num('ureme', 'repro.small', 'Küçük sarı foliküller', r.smallFollicles, 2, 'adet', 'FSH ile toplanan, sarı birikimine hazır küçük foliküller.');
    add('ureme', 'repro.follicles', 'Sarı biriktiren foliküller', r.follicles.length === 0 ? 'yok' : r.follicles.map((f) => `${f.yolkG.toFixed(2)} g${f.atretic ? ' (geri emiliyor)' : ''}`).join(', '), '', 'Hiyerarşideki her folikülün sarı kütlesi; tam sarı yaklaşık 4,6 g.');
    add('ureme', 'repro.oviduct', 'Yumurta kanalı', ovi ? `${OVI_TR[ovi.stage] ?? ovi.stage}, ${ovi.hours.toFixed(1)} sa` : 'boş', '', 'Yumurtlanan sarının yumurta kanalında bulunduğu yer.');
    if (ovi) num('ureme', 'repro.shell', 'Kabuk kalsiyumu', ovi.shellCaG, 3, 'g', 'Kanaldaki yumurtanın kabuğuna konan kalsiyum (tam kabuk 0,72 g).');
    num('ureme', 'repro.caIon', 'İyonize kalsiyum', ionisedCa(r), 2, 'mmol/L', 'Kandaki iyonize kalsiyum; jakoda normal aralık 0,96–1,22 mmol/L.');
    num('ureme', 'repro.hypoCa', 'Düşük kalsiyum zayıflığı', hypocalcaemia(r), 3, '0..1', 'Düşük iyonize kalsiyumun kaslardaki etkisi; yumurtayı itme gücünü de düşürür.');
    num('ureme', 'repro.medullary', 'Medüller kemik kalsiyumu', r.medullaryCaG, 3, 'g', 'Oestradiol yüksekken kemik iliği boşluğunda biriken, kabuk için çekilebilen kalsiyum.');
    num('ureme', 'repro.sperm', 'Saklanan sperm', r.sperm, 3, '0..1', 'Sperm depolama tüplerindeki sperm, göreli. Yalnız iki kuşun da gözlediği bir kloak temasıyla gelir.');
    num('ureme', 'repro.eggsLaid', 'Yumurtlanan yumurta', r.eggsLaid, 0, 'adet', 'Bu kuşun ömründe yumurtladığı yumurta sayısı.');
    add('ureme', 'repro.bound', 'Yumurta bağlanması', eggBound(r) ? 'var' : 'yok', '', 'Kabuğu bitmiş yumurta olağan süreden uzun içeride kaldı.');
    num('ureme', 'repro.brood', 'Kuluçka lekesinde yumurta', r.broodContact, 0, '0/1', 'Kuşun karnı şu anda bir yumurtanın üzerinde mi.');
    const eggs: readonly Egg[] = (state.world as { eggs?: Egg[] } | null)?.eggs ?? [];
    add('ureme', 'repro.eggsWorld', 'Ortamdaki yumurtalar', eggs.length === 0 ? 'yok' : eggs.map((e) => `#${e.id} ${e.broken ? 'kırık' : e.shellFrac < 0.5 ? 'yumuşak kabuklu' : 'sağlam'}${e.embryoDays > 0 ? `, ${e.embryoDays.toFixed(1)} gün ısıtıldı` : ''}`).join('; '), '', 'Yumurtlanmış yumurtalar ve durumları (döllü olup olmadıkları kuşların bilemeyeceği şeydir, gösterilmez).');
  }

  /* ---- bond ---- */
  num('bag', 'trustSlow', 'Kalıcı güven', bio.trustSlow, 3, '0..1', 'Günler içinde biriken güven; yeni kuşta düşüktür.');
  num('bag', 'trustSession', 'Oturum güveni', bio.trustSession, 3, '0..1', 'Tek bir oturum içinde oluşan geçici güven.');

  /* ---- ledger ---- */
  const l = bio.ledger;
  num('defter', 'foodIn', 'Yenen yem', l.foodInG, 1, 'g', 'Bu kayıt başından beri yutulan toplam yem.');
  num('defter', 'drinkIn', 'İçilen su', l.drinkInMl, 1, 'mL', 'İçilen toplam su.');
  num('defter', 'foodWaterIn', 'Yemle gelen su', l.foodWaterInMl, 1, 'mL', 'Yemin içindeki su.');
  num('defter', 'metabolicWater', 'Metabolik su', l.metabolicWaterMl, 1, 'mL', 'Besinlerin yakılmasıyla oluşan su.');
  num('defter', 'evapOut', 'Buharlaşan su', l.evapOutMl, 1, 'mL', 'Solunum ve deriden kaybedilen su.');
  num('defter', 'voidedWater', 'Dışkıyla atılan su', l.voidedWaterMl, 1, 'mL', 'Dışkılarla atılan toplam su.');
  num('defter', 'faecalDryOut', 'Atılan dışkı posası', l.faecalDryOutG, 2, 'g', 'Dışkıların kuru posa toplamı.');
  num('defter', 'uratesOut', 'Atılan ürat', l.uratesOutG, 2, 'g', 'Dışkıların ürat toplamı.');
  num('defter', 'solutesOut', 'Atılan çözünmüş madde', l.solutesOutG, 3, 'g', 'İdrarla atılan mineral ve ürat dışı azot.');
  num('defter', 'absorbedDry', 'Emilen kuru madde', l.absorbedDryG, 1, 'g', 'Bağırsaktan emilen toplam kuru madde.');
  num('defter', 'energyAbsorbed', 'Emilen enerji', l.energyAbsorbedKJ, 0, 'kJ', 'Emilen toplam metabolik enerji.');
  num('defter', 'energySpent', 'Harcanan enerji', l.energySpentKJ, 0, 'kJ', 'Harcanan toplam enerji.');
  num('defter', 'conversionHeat', 'Dönüşüm ısısı', l.conversionHeatKJ, 1, 'kJ', 'Yağ sentezi gibi dönüşümlerde ısıya giden enerji (kapanış terimi).');
  num('defter', 'respiratoryMass', 'Solunumla çıkan kütle', l.respiratoryMassOutG, 1, 'g', 'Hesaplanan kapanış terimi (CO2 − O2); ölçüm değildir.');
  num('defter', 'eggDryOut', 'Yumurtayla çıkan kuru madde', l.eggDryOutG, 2, 'g', 'Yumurtlanan yumurtaların sarı ve ak katısı ile kabuğu.');
  num('defter', 'eggWaterOut', 'Yumurtayla çıkan su', l.eggWaterOutMl, 2, 'mL', 'Yumurtlanan yumurtaların suyu.');
  num('defter', 'eggEnergyOut', 'Yumurtayla çıkan enerji', l.eggEnergyOutKJ, 1, 'kJ', 'Yumurtlanan yumurtaların sarısındaki ve akındaki enerji.');
  num('defter', 'skeletonCa', 'İskeletten borç kalsiyum', l.skeletonCaDrawnG - l.skeletonCaRestoredG, 3, 'g', 'Yapısal iskeletin kana verip henüz geri almadığı kalsiyum.');
  num('defter', 'droppings', 'Dışkı sayısı', l.droppings, 0, 'adet', 'Bu kayıt başından beri yapılan dışkı sayısı.');
  return rows;
}
