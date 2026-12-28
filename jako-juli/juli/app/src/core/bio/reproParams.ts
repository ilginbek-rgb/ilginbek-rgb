/**
 * Parameter definitions of the female reproductive body (added 11 Dec 2026): the light the brain
 * measures, the pituitary, the ovary, the oviduct, calcium, sperm storage and the egg.
 *
 * Sources (full list with what was read in `docs/BIYOLOJIK-KAYNAKLAR.md`, reproduction section):
 * class (a) measured in the grey parrot, (b) in another parrot, (c) in hen, quail or starling and
 * used as general bird physiology. A (c) value carried over to a parrot is `K-zayif`; a number no
 * source gives is `V`.
 */
import type { ParamDef } from '../types';
import { kz, v } from './paramDefsA';

function k(key: string, value: number, unit: string, meaning: string, source: string): ParamDef {
  return { key, value, unit, meaning, status: 'K', source };
}

const ADW08 = 'Holman R (2008) Psittacus erithacus, Animal Diversity Web (ansiklopedi sayfası, okundu): olgunluk 3–5 yaş, 3–5 yumurta, 2–5 günde bir yumurta, kuluçka ~30 gün';
const NAK14 = 'Nakane & Yoshimura 2014, Front Neurosci 8:115 (tam metin): OPN5 → TSH → DIO2 → T3; uzun günde LH ilk uzun günün sonunda artar (bıldırcın, c)';
const HOP21 = 'Hoppes SM, Reproductive diseases of pet birds, Merck Veterinary Manual (2021/2026, tam metin): 12 saati aşan ışık süresi kronik yumurtlamayı tetikler (papağanlar, genel)';
const MIL90 = 'Millam JR 1990, AFA Watchbird 17(4) (tam metin): 9 → 15 saat gün + yuva kutusu ile sultan papağanı çiftlerinin ~%90\'ı 21 günde yumurtladı (b)';
const WIL04 = 'Williams, Kitaysky & Vezina 2004, Gen Comp Endocrinol 136:346 (tam metin): Avrupa sığırcığında E2 üreme dışı 55 pg/ml, 3–4 sarılı folikülde 201 pg/ml, yalnız kanalda yumurta kalınca 53 pg/ml (c)';
const WAL14 = 'Walzem & Chen 2014, Adv Nutr 5:199 (tam metin): sarılı folikül büyümesini 7–10 günde tamamlar; VLDLy sarı katısının %66\'sı, vitellogenin %23\'ü (tavuk, c)';
const SCA22 = 'Scanes 2022, Front Physiol 13:1023528 (tam metin): LH/progesteron dalgası önceki yumurtlamadan ~6 sa önce, ovulasyon yumurtlamadan ~0,5 sa sonra (tavuk, c)';
const GAU21 = 'Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40\'ı kemikten (tavuk, c)';
const STA06 = 'Stanford 2006, Clinical Avian Medicine bölüm 5 (tam metin): jakoda iyonize Ca 0,96–1,22 mmol/L (80 sağlıklı kuş); dişiler yumurtlamadan ~6 hafta önce medüller kemik biriktirir';
const SAS13 = 'Sasanami ve ark. 2013, J Reprod Dev 59:334 (tam metin): tek aşılamadan sonra doğurganlık evcil kuşlarda 2–15 hafta, tavukta 2–3 hafta (c)';
const BOW06 = 'Bowles 2006, Clinical Avian Medicine bölüm 18 (tam metin): papağanlarda yumurtalar arası süre 24 saatten uzun; yumurta bağlanmasının risk etkenleri kalsiyum bozukluğu, obezite, ilk yumurta';
const EGG = 'Yumurta 39,5 × 31,0 mm (World Parrot Trust ansiklopedisi, a). Kütle Hoyt 1979 (Auk 96:73) formülü W = 0,548·L·B² ile 20,8 g: formül bellekten, açılmadı; doğrulanmadı';

export const REPRO_PARAMS: ParamDef[] = [
  /* ---- development ---- */
  kz('repro.pubertyMinYears', 3, 'yıl', 'Bireyin üreme ekseninin olgunlaşma yaşının çekildiği aralığın alt ucu.', ADW08),
  kz('repro.pubertyMaxYears', 5, 'yıl', 'Bireyin üreme ekseninin olgunlaşma yaşının çekildiği aralığın üst ucu.', ADW08),
  v('repro.pubertyWidthDays', 90, 'gün', 'Hipotalamus–hipofiz ekseninin olgunlaşmasının yayıldığı süre (lojistik eğrinin genişliği).'),

  /* ---- light measured by the brain (deep-brain photoreceptors, TSH, DIO2, T3) ---- */
  kz('repro.photoCritH', 12, 'sa', 'Işık süresinin hipotalamusta "uzun gün" sayılmaya başladığı uzunluk.', HOP21),
  kz('repro.photoFullH', 15, 'sa', 'Işık süresinin tam uyarıcı olduğu uzunluk (sultan papağanında kullanılan uzun gün).', MIL90),
  kz('repro.t3TauDays', 1, 'gün', 'Hipotalamustaki T3 durumunun gün uzunluğunu izleme zaman sabiti (ilk uzun günün sonunda LH artar).', NAK14),

  /* ---- pituitary ---- */
  v('repro.lhTauH', 1, 'sa', 'Hipofizden LH salgısının GnRH hücrelerinin ateşlemesini izleme zaman sabiti.'),
  v('repro.fshTauH', 6, 'sa', 'FSH salgısının GnRH hücrelerinin ateşlemesini izleme zaman sabiti.'),
  v('repro.prlTauDays', 1, 'gün', 'Prolaktinin VIP hücrelerinin ateşlemesini izleme zaman sabiti (yuva kaybından ~24 sa sonra ebeveynler yuvayı bırakır, güvercin, AUS21).'),

  /* ---- ovary ---- */
  v('repro.smallFollicleMax', 6, 'adet', 'FSH tamken devşirilmiş küçük sarı folikül sayısı.'),
  v('repro.smallFollicleTauDays', 4, 'gün', 'Küçük folikül havuzunun FSH düzeyini izleme (devşirilme ve gerileme) zaman sabiti.'),
  kz('repro.e2BasePgMl', 55, 'pg/ml', 'Üreme dışında plazma östradiolü.', WIL04),
  kz('repro.e2PeakPgMl', 201, 'pg/ml', 'Sarılı foliküller dolarken plazma östradiolü.', WIL04),
  kz('repro.e2FullFollicles', 4, 'adet', 'Östradiolün tepe düzeyine çıktığı sarılı (küçük + sıradaki) folikül sayısı.', WIL04),
  v('repro.e2TauH', 12, 'sa', 'Plazma östradiolünün foliküllerin salgısını izleme zaman sabiti.'),
  kz('repro.selectDays', 3, 'gün', 'FSH tamken bir küçük folikülün sıraya (hızlı sarı birikimine) seçilme aralığı; yumurtalar arası süreyi belirler.', ADW08),
  v('repro.selectFshAt', 0.3, '0..1', 'Folikül seçiminin başladığı FSH düzeyi.'),
  v('repro.selectFshFull', 0.4, 'göreli', 'Küçük foliküllerin toplanmasının ve hiyerarşiye seçilmenin tam hıza ulaştığı FSH düzeyi (varsayım).'),
  kz('repro.yolkDays', 8.5, 'gün', 'Bir folikülün hızlı sarı birikimini tamamlama süresi.', WAL14),
  v('repro.yolkSupplyE2At', 120, 'pg/ml', 'Karaciğerin sarı öncülü (VLDLy, vitellogenin) yapımının tam hıza ulaştığı östradiol.'),
  v('repro.atresiaStallDays', 2, 'gün', 'Sarı birikimi durmuş bir folikülün geriye emilmeye başladığı süre.'),
  v('repro.atresiaTauDays', 3, 'gün', 'Geriye emilen folikülün sarısının emilme zaman sabiti.'),
  v('repro.hierarchyMax', 5, 'adet', 'Aynı anda hızlı sarı birikimindeki en çok folikül sayısı.'),
  v('repro.p4TauH', 1, 'sa', 'Olgun folikülün progesteron salgısının LH ile yükselme zaman sabiti.'),
  v('repro.surgeLh', 0.75, '0..1', 'LH dalgası sayılan LH düzeyi.'),
  kz('repro.surgeToOvulationH', 6.5, 'sa', 'LH dalgasının başından ovulasyona geçen süre (tavukta dalga yumurtlamadan ~6 sa önce, ovulasyon ~0,5 sa sonra).', SCA22),

  /* ---- the egg ---- */
  kz('repro.eggMassG', 20.8, 'g', 'Taze yumurtanın kütlesi (boyutlardan türetildi).', EGG),
  v('repro.yolkFrac', 0.22, 'oran', 'Yumurtada sarının payı (yuvada beslenen yavruların yumurtalarında sarı payı küçüktür; Sotherland & Rahn 1987 bellekten, açılmadı).'),
  v('repro.yolkWaterFrac', 0.5, 'oran', 'Sarının su payı (tavuk sarısına benzetme, açılmış kaynak yok).'),
  kz('repro.yolkLipidFrac', 0.66, 'oran', 'Sarı katısında lipidin payı (VLDLy payı; geri kalanı protein sayılır).', WAL14),
  v('repro.albumenWaterFrac', 0.88, 'oran', 'Akın su payı (geri kalanı protein; tavuk akına benzetme, açılmış kaynak yok).'),
  kz('repro.shellCaG', 0.72, 'g', 'Bir yumurta kabuğundaki kalsiyum (tavuğun yumurta başına ~2 g kabuk kalsiyumu kütleyle ölçeklendi; türetildi, doğrulanmadı).', GAU21),
  v('repro.shellCaCO3PerCa', 2.5, 'g/g', 'Kalsiyum başına kabuk kütlesi (CaCO3 molar kütle oranı 100/40).'),

  /* ---- oviduct ---- */
  kz('repro.infundibulumH', 0.25, 'sa', 'Yumurtanın infundibulumda (döllenme yeri) kaldığı süre.', GAU21),
  kz('repro.magnumH', 3.5, 'sa', 'Yumurtanın magnumda (ak) kaldığı süre.', GAU21),
  kz('repro.isthmusH', 1, 'sa', 'Yumurtanın isthmusta (kabuk zarları) kaldığı süre.', GAU21),
  kz('repro.shellH', 19, 'sa', 'Yumurtanın kabuk bezinde kaldığı süre; yumurtlama saati bu süreyle gelir, kalsiyum yetmezse kabuk ince kalır.', GAU21),
  v('repro.shellUptakeFloorFill', 0.3, 'oran', 'Kabuk bezinin kandan kalsiyum almayı bıraktığı tampon doluluğu (kanın kalsiyumunu korur; eşik varsayım).'),
  v('repro.ventMidlineHalf', 0.02, 'model birimi', 'Kloakayı çizilen deride ararken orta hat sayılan şeridin yarı genişliği (yaklaşık 0,9 cm; ağın ölçüm çözünürlüğü).'),
  v('repro.ventSliceLen', 0.04, 'model birimi', 'Karın çizgisini çıkarırken boyuna dilim adımı: her dilimin en alttaki orta hat köşesi karın çizgisidir (yaklaşık 1,8 cm).'),
  kz('repro.eggLengthOfBird', 0.12, 'boy', 'Yumurtanın uzun ekseni, kuş boyu cinsinden (39,5 mm yumurta, yaklaşık 33 cm kuş).', 'Yumurta 39,5 × 31,0 mm (World Parrot Trust ansiklopedisi, a); kuş boyu 0,33 m, projenin dünya ölçeğindeki boy (Snapshot.bird.lengthDip)'),
  kz('repro.eggWidthOfLength', 0.785, 'oran', 'Yumurtanın kısa ekseninin uzun eksenine oranı (31 / 39,5 mm).', 'Yumurta 39,5 × 31,0 mm (World Parrot Trust ansiklopedisi, a)'),
  v('repro.eggSafeDropLen', 0.3, 'boy', 'Tam kabuklu yumurtanın kırılmadan düşebildiği yükseklik, kuş boyu cinsinden (yaklaşık 10 cm; varsayım).'),
  v('repro.softShellFrac', 0.5, 'oran', 'Kabuğun tam kalsiyumunun bu payından azını alan yumurta yumuşak kabukludur (eşik varsayım).'),
  v('repro.layTauH', 0.5, 'sa', 'Kabuk bitince rahim kasılmalarının yumurtayı tam güçle çıkarma zaman sabiti.'),
  v('repro.firstEggForce', 0.7, 'çarpan', 'İlk yumurtada kasılmaların görece gücü (ilk yumurta, Bowles 2006\'ya göre yumurta bağlanmasının risk etkeni; sayı varsayım).'),
  v('repro.obeseBcs', 4, 'puan', 'Kasılmaları zayıflatan şişmanlığın başladığı beden kondisyon puanı (obezite Bowles 2006\'da risk etkeni; eşik varsayım).'),
  v('repro.obeseForce', 0.7, 'çarpan', 'Şişman kuşta kasılmaların görece gücü (sayı varsayım).'),
  v('repro.bindingAfterH', 6, 'sa', 'Kabuğu bitmiş yumurtanın çıkmadan kaldığı, ıkınmanın yumurta bağlanması sayıldığı süre (risk etkenleri Bowles 2006\'da, süre varsayım).'),

  /* ---- calcium ---- */
  k('repro.caIonLow', 0.96, 'mmol/L', 'Jakoda iyonize kalsiyumun normal aralığının alt sınırı.', STA06),
  k('repro.caIonHigh', 1.22, 'mmol/L', 'Jakoda iyonize kalsiyumun normal aralığının üst sınırı.', STA06),
  v('repro.caBufferG', 0.2, 'g', 'Kan ve kemik yüzeyinin hemen değişebilen kalsiyum tamponu (dolu olduğunda iyonize Ca normal aralığın ortasındadır).'),
  v('repro.caIonEmpty', 0.5, 'mmol/L', 'Değişebilir kalsiyum tamponu tümüyle boşaldığında iyonize kalsiyum.'),
  v('repro.caRegTauH', 1, 'sa', 'Kalsiyum tamponunun (paratiroid hormonu ve kalsitoninle) normal dolulığa döndürülme zaman sabiti.'),
  v('repro.caAbsorbFrac', 0.5, 'oran', 'Yemdeki kalsiyumun emilen payı (kanatlılarda ölçülen değer açılmadı).'),
  v('repro.caBasalLossMgDay', 10, 'mg/gün', 'Yumurtlamayan erişkinin dışkı ve idrarla zorunlu kalsiyum kaybı.'),
  kz('repro.medullaryLeadDays', 42, 'gün', 'Medüller kemiğin yumurtlamadan önce birikmeye başladığı süre (östradiol yükselince).', STA06),
  v('repro.medullaryMaxG', 1.5, 'g', 'Medüller kemikte en çok depolanan kalsiyum (yaklaşık iki kabuk).'),
  kz('repro.medullaryMobileFrac', 0.4, 'oran', 'Kabuk bezinin kalsiyumunun kemikten gelebilen en büyük payı.', GAU21),
  v('repro.structuralMobileMgH', 2, 'mg/sa', 'Yapısal kemikten (medüller değil) en çok çekilebilen kalsiyum.'),
  v('repro.caIonSevere', 0.75, 'mmol/L', 'Kas zayıflığının ve nöbet eğiliminin ağırlaştığı iyonize kalsiyum (jakoda hipokalsemik nöbet bilinir, eşik değeri bulunamadı).'),

  /* ---- sperm storage ---- */
  kz('repro.spermTauDays', 14, 'gün', 'Sperm depolama tüpçüklerinin boşalma zaman sabiti (papağanda ölçüm yok; evcil kuş aralığının alt ucu).', SAS13),
  v('repro.spermPerContact', 0.4, '0..1', 'İki tarafın da gözlediği bir kloaka temasının depoya kattığı pay.'),
  v('repro.spermFertileAt', 0.05, '0..1', 'Yumurtanın döllendiği en düşük depo doluluğu.'),

  /* ---- embryo ---- */
  k('repro.incubationDays', 29, 'gün', 'Isıtılan döllü yumurtada embriyonun gelişip yumurtadan çıkma süresi.', ADW08 + '; Bockheim 2000, AFA Watchbird 27(1): 29 gün (a)'),
  v('repro.embryoColdLimitH', 12, 'sa', 'Gelişmeye başlamış embriyonun ısıtılmadan dayanabildiği süre (muhabbet kuşu yumurtası 10 °C\'de günde 6 saat beklemeye dayandı, Zhao ve ark. 2017; jako değeri yok, varsayım).'),
  v('repro.unincubatedViableDays', 7, 'gün', 'Döllü yumurtanın hiç ısıtılmadan canlı kaldığı süre (tavukta 7 günden uzun saklama çıkışı düşürür, Pennings ve ark. 2025; papağan değeri yok).'),
  v('repro.broodPatchLen', 0.25, 'boy', 'Kuluçka lekesinin yumurtayı örtebildiği yatay uzaklık, kuş boyu cinsinden (varsayım).'),

  /* ---- illness ---- */
  v('repro.healthWeight', 0.3, 'ağırlık', 'Sağlık hedefinde üreme bozukluğunun (yumurta bağlanması, düşük kalsiyum) ağırlığı.'),
];
