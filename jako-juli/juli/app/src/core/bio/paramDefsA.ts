/**
 * Parameter definitions, part A: gut, cloaca, kidney, energy, body composition, water.
 * Pure data. Tags follow the brief: nothing here is `K` because every sourced number was seen
 * only through search summaries (primary pages were not read) or is downgraded by the brief.
 * A `V` parameter always has the source "simülasyon varsayımı"; when comparison data or a known
 * gap exist (second fact-check), they are stated in its Turkish meaning instead.
 */
import type { ParamDef } from '../types';

export const ASSUMPTION = 'simülasyon varsayımı';

/** Simulation assumption. */
export function v(key: string, value: number, unit: string, meaning: string): ParamDef {
  return { key, value, unit, meaning, status: 'V', source: ASSUMPTION };
}

/** Weak / secondary source. */
export function kz(key: string, value: number, unit: string, meaning: string, source: string): ParamDef {
  return { key, value, unit, meaning, status: 'K-zayif', source };
}

/** The ME factors are V (no psittacine validation); the honest note rides in the meaning. */
const ME_NOTE =
  'Kanatlı kaynaklı ME katsayıları; papağanda doğrulanmamış; ölçülen tek papağan değeriyle (Goffin kakadusu, ayçiçeği içi 25,5–26,0 kJ/g) %6 içinde. Pelet etiket ME değeri 13,2–13,8 kJ/g (üretici), Ghent analizi 15,6±1,4 kJ/g; formülün pelet için verdiği 14,9 kJ/g arada kalır.';
const SRC_BMR =
  'McKechnie & Wolf 2004 allometrik BMR denklemi (log10 BMR[W] = −1,461 + 0,669·log10 Mb[g]), genel kuş verisi; 450 g için ~178 kJ/gün. Dört bağımsız allometrik denklem (McKechnie & Wolf, Lasiewski & Dawson, Aschoff & Pohl, McNab) 450 g için 171–184 kJ/gün verir; jakoda ölçülmüş BMR yok. İkinci doğrulama, arama özetleri';
const SRC_FAT =
  'Kuş literatüründe depo lipidi için 37,6–39,8 kJ/g aralığı (Ricklefs 38, Kleiber 39,77); 39,3 bu aralıkta. Saf lipit değeridir, yağ dokusunun su ve protein payı ayrı varsayımdır; ikinci doğrulama, arama özetleri';
const SRC_FAST =
  'Uzun açlıkta enerjinin >%90’ı yağdan (penguen, peçeli baykuş, kaz gibi açlığa uyumlu türler; peçeli baykuşta protein payı %8,7). Papağanda açlık verisi yok, papağanlar açlığa uyumlu değil; protein payı daha yüksek olabilir. Eğrinin biçimi varsayım; arama özetleri';
const SRC_FLIGHT =
  'Sürekli kanat çırpan uçuş genel olarak 8–14×BMR (güvercinde dinlenmeye göre ~17×, kuzgunda 14×; muhabbet kuşunda en ucuz hızda 12,8× standart metabolizma, Tucker 1968). Kuşlar genelinden; ~450 g papağanda ölçüm yok. İkinci doğrulama, arama özetleri';
const SRC_UA =
  'Kuşlarda idrar azotunun ~%60–80’i ürik asittir, kalanı çoğunlukla amonyak ve üre (klinik patoloji kaynağı, kuşlar genelinde; papağan ölçümü yok). Aralığın ortası alındı; ikinci doğrulama, arama özetleri';
const SRC_EVAP =
  'Genel kuş allometrisi: 25 °C’de toplam buharlaşma kaybı = 0,28·M[g]^0,701 g/gün (450 g için ~20 mL/gün; diğer denklem −0,365 + 0,585·log M ile ~15 mL/gün). Aralığın üst ucu seçildi; jakoda ölçüm yok, denklemlerin hangi kaynağa ait olduğu belirsiz; ikinci doğrulama, arama özetleri';


export const BIO_PARAMS_A: ParamDef[] = [
  /* ---- gut ---- */
  v('gut.cropSolidsHalfLifeMin', 30, 'dk', 'Kursaktaki katı içeriğin mideye geçiş yarı ömrü (mide doluluğu ile yavaşlar). Karşılaştırma: papağanlarda kursağın 2–3 saatte boşaldığı klinik bir açlık kuralıdır, ölçüm değildir (K-zayif).'),
  v('gut.cropWaterHalfLifeMin', 8, 'dk', 'Kursaktaki serbest suyun mideye geçiş yarı ömrü.'),
  v('gut.cropCapacityG', 18, 'g', 'Kursağın alabileceği en fazla içerik kütlesi.'),
  v('gut.gastricCapacityG', 10, 'g', 'Midenin (ön mide + taşlık, tek bölme) kapasitesi; doldukça kursak boşalması yavaşlar.'),
  v('gut.gastricHalfLifeMin', 35, 'dk', 'Mide içeriğinin bağırsağa geçiş yarı ömrü.'),
  v('gut.gastricWaterFrac', 0.55, 'oran', 'Mide içeriğinin hedef su oranı; eksik su vücut suyundan salgılanır.'),
  v('gut.gastricFreeWaterHalfLifeMin', 8, 'dk', 'Midede hedef su oranının üstündeki serbest sıvının bağırsağa geçiş yarı ömrü (sıvılar katıdan hızlı geçer).'),
  v('gut.secretionHalfLifeMin', 5, 'dk', 'Mide salgısının hedef su oranına yaklaşma yarı ömrü.'),
  v('gut.absorptionHalfLifeMin', 25, 'dk', 'Bağırsakta sindirilebilir kuru maddenin emilim yarı ömrü.'),
  v('gut.waterAbsorptionHalfLifeMin', 15, 'dk', 'Bağırsaktaki serbest suyun emilim yarı ömrü.'),
  v('gut.transitHalfLifeMin', 65, 'dk', 'Sindirilmeyen kalıntının bağırsaktan kloakaya geçiş yarı ömrü. Hiçbir papağanda besin ortalama kalış süresi ölçümü bulunamadı; karşılaştırma değerleri: sultan papağanında kontrast madde geçişi medyan 60 dk (30–120, K-zayif), muhabbet kuşunda baryumlu pelet ve darının tam atılımı 24 ve 27 sa (Experimental Animals 1998;47(3):189–194).'),
  v('gut.residueWaterHoldMlPerG', 3, 'mL/g', 'Bağırsakta kalıntının tuttuğu, emilmeyen su miktarı (g kalıntı başına).'),
  v('gut.motilitySleep', 0.6, 'çarpan', 'Uykuda sindirim hareketliliği çarpanı.'),
  v('gut.motilityRest', 1.0, 'çarpan', 'Dinlenme ve bakım etkinliğinde sindirim hareketliliği çarpanı.'),
  v('gut.motilityActive', 1.15, 'çarpan', 'Yürüme ve uçuş sırasında sindirim hareketliliği çarpanı.'),
  v('gut.motilityStress', 1.2, 'çarpan', 'Akut streste sindirim hareketliliğine uygulanan ek çarpan.'),
  v('gut.motilityStressThreshold', 0.6, '0..1', 'Bu stres düzeyinin üstünde akut stres hareketlilik çarpanı devreye girer.'),

  /* ---- cloaca and defecation ---- */
  v('cloaca.waterHalfLifeMin', 20, 'dk', 'Kloakada dışkıya bağlı olmayan fazla suyun geri emilim yarı ömrü.'),
  v('cloaca.faecalWaterFrac', 0.72, 'oran', 'Normal su durumunda dışkı kısmının su oranı.'),
  v('cloaca.faecalWaterFracDry', 0.68, 'oran', 'Susuz kalmış kuşta dışkı kısmının su oranı (su tasarrufu). Susuzlukta kloaka ve kalın bağırsakta daha fazla su geri emildiği yönü desteklenir, büyüklüğü varsayımdır; geri akış hızının susuzlukla arttığı desteklenmez ve modellenmez.'),
  v('cloaca.faecalWaterFracWet', 0.82, 'oran', 'Fazla sulu veya stresli kuşta dışkı kısmının su oranı.'),
  v('void.thresholdG', 1.3, 'g', 'Uyanık ve sakin kuşta dışkılama isteğini başlatan kloaka doluluğu. Günlük dışkı sayısı buradan çıkar; hiçbir papağanda ölçülmüş sayı yok, evcil kuş kaynakları günde 10–50 der.'),
  v('void.sleepFactor', 9, 'çarpan', 'Uykuda dışkılama eşiğinin çarpanı (gece tutma, büyük sabah dışkısı).'),
  v('void.hardCapG', 12, 'g', 'Bu doluluğun üstünde uykuda bile dışkılama zorunlu olur.'),
  v('void.refractoryMin', 4, 'dk', 'Bir dışkılamadan sonra yenisinin istenmediği en kısa süre.'),
  v('void.stressGain', 0.4, 'oran', 'Tam streste dışkılama eşiğindeki oransal düşüş.'),
  v('void.locomotionFactor', 0.85, 'çarpan', 'Yürürken veya tırmanırken dışkılama eşiği çarpanı.'),
  v('void.jitterMin', 0.85, 'çarpan', 'Her dışkıdan sonra yeniden çekilen eşik çarpanının alt sınırı.'),
  v('void.jitterMax', 1.15, 'çarpan', 'Her dışkıdan sonra yeniden çekilen eşik çarpanının üst sınırı.'),
  v('void.minFillG', 0.02, 'g', 'Bundan az kloaka içeriği dışkı olarak atılmaz (boş sayılır).'),

  /* ---- kidney ---- */
  v('kidney.urateLagHalfLifeMin', 180, 'dk', 'Yıkılan protein azotunun ürata dönüşüp kloakaya ulaşma yarı ömrü.'),
  kz('kidney.uricAcidNFrac', 0.75, 'oran', 'Atılan azotun ürik asit (ürat) olarak çıkan payı; kalanı (amonyak, üre) idrarda çözünür.', SRC_UA),
  v('kidney.proteinNFrac', 0.16, 'g/g', 'Proteinin azot oranı (ders kitabı değeri, bu oturumda doğrulanmadı).'),
  v('kidney.uricAcidNMassFrac', 0.333, 'g/g', 'Ürik asidin azot kütle oranı (ders kitabı değeri, doğrulanmadı).'),
  v('kidney.soluteNMassFrac', 0.467, 'g/g', 'Ürat dışı azotlu atığın (üre eşdeğeri) azot kütle oranı (doğrulanmadı).'),
  v('kidney.urineMlPerGUrate', 5, 'mL/g', 'Su durumu normalken g ürat başına zorunlu sıvı idrar hacmi.'),
  v('kidney.urineMlPerGUrateDry', 3, 'mL/g', 'Susuz kalmış kuşta g ürat başına sıvı idrar hacmi (su tasarrufu; yalnız yönü desteklenir, büyüklüğü varsayımdır).'),
  v('kidney.diuresisHalfLifeMin', 20, 'dk', 'Fazla vücut suyunun idrarla atılma yarı ömrü (sulu yem sonrası poliüri).'),
  v('kidney.diuresisOnsetFrac', 0.001, 'oran', 'Vücut suyu referansın bu oranı kadar üstüne çıkınca fazlası idrarla atılır.'),
  v('kidney.mineralHalfLifeMin', 240, 'dk', 'Emilen minerallerin idrarda çözünen madde olarak atılma yarı ömrü.'),

  /* ---- energy ---- */
  v('energy.mePerGProteinKJ', 18, 'kJ/g', 'Yemdeki ham proteinin gramı başına metabolik enerji; yağsız doku kuru maddesi için de kullanılır. ' + ME_NOTE),
  v('energy.mePerGFatKJ', 39, 'kJ/g', 'Yemdeki ham yağın gramı başına metabolik enerji. ' + ME_NOTE),
  v('energy.mePerGNfeKJ', 17, 'kJ/g', 'Yemdeki azotsuz öz maddenin (nişasta, şeker) gramı başına metabolik enerji. ' + ME_NOTE),
  kz('energy.bmrLogCoef', -1.461, 'log10 W', 'Bazal metabolizma denkleminin sabiti: BMR[W] = 10^sabit × Mb[g]^üs.', SRC_BMR),
  kz('energy.bmrExponent', 0.669, 'üs', 'Bazal metabolizma denkleminin kütle üssü (Mb = yağsız doku + yağ dokusu).', SRC_BMR),
  v('energy.actSleep', 1.25, '×BMR', 'Uykuda enerji harcaması çarpanı.'),
  v('energy.actRestQuiet', 2.3, '×BMR', 'Sakin tünemede enerji harcaması çarpanı. Etkinlik çarpanları, kafeste günlük harcama ~2,0–2,3×BMR olacak biçimde ayarlandı (kafes bakım enerjisi ~2×BMR, kuşlar genelinde, K-zayif; veteriner K=175 formülü ~402 kJ/gün ile bakım düzeyidir, bazal değildir).'),
  v('energy.actMaintenance', 3.05, '×BMR', 'Bakım etkinliklerinde (yeme, içme, tüy bakımı) enerji harcaması çarpanı.'),
  v('energy.actLocomotion', 4.2, '×BMR', 'Yürüme, tırmanma ve oyunda enerji harcaması çarpanı.'),
  kz('energy.actFlight', 12, '×BMR', 'Uçuşta enerji harcaması çarpanı.', SRC_FLIGHT),
  v('energy.moultFactor', 1.08, 'çarpan', 'Tüy değişimi sürerken enerji harcamasına uygulanan çarpan.'),
  v('energy.starveFactorMin', 0.85, 'çarpan', 'Yağ deposu tükenirken enerji harcamasının inebileceği en düşük çarpan.'),
  v('energy.starveFatFrac', 0.5, 'oran', 'Yağ, referansın bu oranının altına inince harcama kısılmaya başlar.'),
  v('energy.reserveMaxKJ', 60, 'kJ', 'Kısa süreli enerji rezervinin (glikojen + dolaşımdaki yakıt) üst sınırı.'),
  v('energy.reserveHiKJ', 45, 'kJ', 'Rezerv bu düzeyi aşınca fazlası yağa çevrilir.'),
  v('energy.reserveSetKJ', 50, 'kJ', 'Açlık sinyalinin sıfıra indiği rezerv düzeyi.'),
  v('energy.reserveLoKJ', 25, 'kJ', 'Rezerv bu düzeye inince harcama vücut depolarından (yağ, az miktarda protein) karşılanır.'),
  v('energy.reserveFloorKJ', 5, 'kJ', 'Açlık sinyalinin enerji bileşeninin en yüksek olduğu rezerv düzeyi.'),
  v('energy.lipogenesisEff', 0.8, 'oran', 'Rezerv fazlası yağa çevrilirken yağda kalan enerji payı; kalanı dönüşüm ısısıdır.'),
  v('energy.lipogenesisHalfLifeMin', 30, 'dk', 'Rezerv fazlasının yağa çevrilme yarı ömrü.'),
  v('energy.hypoStartLeanFrac', 0.95, 'oran', 'Yağsız kütle hedefin bu oranının altına inince (uzun açlık) harcama kısılmaya başlar (hipometabolizma).'),
  v('energy.hypoExponent', 2, 'üs', 'Hipometabolizma çarpanı = (koruyucu tabana kalan pay)^üs; taban yaklaştıkça harcama ve yağsız doku kaybı yavaşlar.'),
  v('energy.mobilisationMaxBmr', 5, '×BMR', 'Vücut depolarının anlık olarak karşılayabileceği en yüksek güç.'),
  kz('energy.fatKJPerG', 39.3, 'kJ/g', 'Depo yağının enerji yoğunluğu.', SRC_FAT),
  kz('energy.proteinCatabFracMin', 0.05, 'oran', 'Yağ deposu yeterliyken depo harcamasında proteinin payı.', SRC_FAST),
  v('energy.proteinCatabFracMax', 0.5, 'oran', 'Yağ deposu tükendiğinde depo harcamasında proteinin payı.'),
  v('energy.proteinSparingFatG', 5, 'g', 'Yağ bu miktarın altına inince protein yıkımı artmaya başlar.'),
  v('energy.metabolicWaterMlPerKJ', 0.027, 'mL/kJ', 'Harcanan enerji başına oluşan metabolik su. Yükseltgenen besine göre ~0,022 (protein), ~0,027 (yağ: g yağ başına ~1,07 g su), ~0,033 (karbonhidrat) mL/kJ; karışık yükseltgenme için alt uçtaki 0,027 alındı. Yağ yükseltgenirken CO2 − O2 kütlesi eksi olabildiğinden solunum kapanış terimi kısa aralıklarda eksiye inebilir.'),
  v('energy.reserveGPerKJ', 0.0244, 'g/kJ', 'Kütle okumasında kısa süreli rezervin kJ başına kütle karşılığı.'),

  /* ---- body composition ---- */
  v('body.idealMassMeanG', 460, 'g', 'Bireysel ideal yapısal kütlenin (yağsız doku + yağ dokusu) ortalaması.'),
  v('body.idealMassSdG', 25, 'g', 'Bireysel ideal yapısal kütlenin standart sapması.'),
  v('body.idealMassMinG', 410, 'g', 'Bireysel ideal yapısal kütlenin alt sınırı.'),
  v('body.idealMassMaxG', 520, 'g', 'Bireysel ideal yapısal kütlenin üst sınırı.'),
  v('body.fatRefFrac', 0.07, 'oran', 'İdeal kondisyonda depo yağının ideal kütleye oranı.'),
  v('body.adiposeLipidFrac', 0.87, 'oran', 'Yağ dokusunun lipit oranı (kalanı su ve protein).'),
  v('body.leanWaterFrac', 0.68, 'oran', 'Yağsız dokunun referans su oranı; referans vücut suyu = oran × yağsız kütle.'),
  v('body.leanRepletionTauDays', 2, 'gün', 'Yağsız kütlenin hedefe doğru yeniden yapılanma zaman sabiti.'),
  v('body.proteinDepositMaxFrac', 0.5, 'oran', 'Emilen proteinin doku yapımına ayrılabilecek en büyük payı.'),
  v('body.leanFloorFrac', 0.82, 'oran', 'Koruyucu taban: yağsız kütle hedefin bu oranının altına indirilmez (v1’de ölüm yok). 450 g bir kuşta taban ~345 g vücut kütlesine denk gelir; türün erişkin alt sınırı 340 g’dır.'),
  kz('body.bcsGain', 10, 'puan', 'Yapısal kütlenin ideale göre oransal sapması başına kondisyon puanı (+%20 → 5).', 'MSD Veteriner El Kitabı: 1–5 göğüs kemiği ölçeği (3 ideal); obezite = ideal kilonun ≥ %20 üstü ve 5 üzerinden 4 kondisyon puanı. Modelin +%20 → 5 ve −%20 → 1 eşlemesi bundan daha sert bir varsayımdır; arama özeti'),
  v('dev.leanDeficitAt12mo', 0.025, 'oran', '12 aylık kuşta yağsız kütlenin erişkin değere göre eksiği.'),
  v('dev.leanGrowthTauDays', 60, 'gün', '12 aydan sonra yağsız kütle hedefinin erişkin değere yaklaşma zaman sabiti.'),
  v('dev.startAgeDays', 365, 'gün', 'Kuşun yaşama başladığı yaş (12 ay).'),

  /* ---- water ---- */
  kz('water.evapCoef', 0.28, 'g/gün', 'Buharlaşma su kaybı denkleminin sabiti: kayıp = sabit × M[g]^üs (etkinlik çarpanlarından önce).', SRC_EVAP),
  kz('water.evapExponent', 0.701, 'üs', 'Buharlaşma su kaybı denkleminin kütle üssü.', SRC_EVAP),
  v('water.evapSleep', 0.7, 'çarpan', 'Uykuda buharlaşma kaybı çarpanı.'),
  v('water.evapRestQuiet', 1.0, 'çarpan', 'Sakin tünemede buharlaşma kaybı çarpanı.'),
  v('water.evapMaintenance', 1.3, 'çarpan', 'Bakım etkinliklerinde buharlaşma kaybı çarpanı.'),
  v('water.evapLocomotion', 1.5, 'çarpan', 'Yürüme ve tırmanmada buharlaşma kaybı çarpanı.'),
  v('water.evapFlight', 4, 'çarpan', 'Uçuşta buharlaşma kaybı çarpanı.'),
  v('water.dehydrationSpanFrac', 0.05, 'oran', 'Su eksiği referansın bu oranına ulaştığında su tasarrufu tam devrededir.'),
  v('water.overhydrationSpanFrac', 0.02, 'oran', 'Vücut suyu fazlası referansın bu oranına ulaştığında dışkı en sulu halindedir.'),
  v('water.protectFloorFrac', 0.85, 'oran', 'Koruyucu taban: vücut suyu referansın bu oranına yaklaşırken kayıplar sıfıra iner (v1’de ölüm yok).'),
  v('water.protectSpanFrac', 0.05, 'oran', 'Koruyucu tabanın üstünde su kayıplarının kademeli kısıldığı aralık.'),
];
