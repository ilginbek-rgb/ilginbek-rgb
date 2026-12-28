/**
 * Parameters of the place circuit (see place.ts) and of what the eyes deliver to it (see
 * world/sight.ts). All of them are V: chosen so that the circuit behaves like a bird in the
 * measurements of tests/unit/place.test.ts, not taken from a recording. Currents are in units
 * of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const PLACE_PARAMS: ParamDef[] = [
  /* what the eyes deliver */
  v('place.columns', 12, 'adet', 'Oda genişliği boyunca yer alanı sayısı (her yükseklik katında bu kadar hücre grubu).'),
  v('place.groundLen', 0.12, 'boy', 'Ayak noktası zeminden en çok bu kadar yukarıdaysa yer, zemin katındadır.'),
  v('place.lowLen', 1.2, 'boy', 'Ayak noktası zeminden bu kadar yukarıya kadar olan yer alçak kattadır; üstü yüksek kat.'),
  v('place.sampleLen', 0.1, 'boy', 'Durulabilir yüzeylere bakılırken yüzey boyunca örnek aralığı.'),
  v('place.fullLen', 0.1, 'boy', 'Bir yer alanında bu kadar boş durma yeri görülünce o alanın görme hücreleri tam uyarılır.'),
  v('place.companyNearLen', 1.5, 'boy', 'Öbür kuş bu uzaklığın içindeyse yakınlık tamdır (1).'),
  v('place.bowlSamples', 8, 'adet', 'Bir kabın içindekinin (yem, su) yüzeyine gözden bakılırken yüzey boyunca alınan örnek sayısı (optik).'),
  v('place.foodFullDeg', 6, 'derece', 'Bir kabın içinde görülen yem ya da su yüzeyi gözde bu kadar açı kaplayınca görme tamdır (1); küçüğü oranla. Varsayım: kendi tüneğinden kendi kabına bakan gözde dolu kabın yüzeyi yaklaşık bu kadar açı kaplar.'),
  v('place.rearBlindDeg', 40, 'derece', 'Gözlerin başın arkasında göremediği açı (toplam). Papağanların gözleri başın yanlarında; görüş alanı çok geniş, yalnız arkada dar bir kör bölge kalır. Değer varsayım: Afrika grisi için ölçüm bulamadım.'),
  v('place.companyFarLen', 6, 'boy', 'Öbür kuş bu uzaklığın dışındaysa yakınlık yoktur (0); arada doğrusal.'),
  v('social.companyTauMin', 30, 'dk', 'Yakınında başka bir kuş varken sosyal ihtiyacın sönme zaman sabiti (tam yakınlıkta).'),

  /* cells */
  v('place.fieldCells', 6, 'adet', 'Her yer alanı için görme, kuş görme, gitme, "buradayım" ve tehlike gruplarının her birindeki hücre sayısı; yakınlık ve alarm hücreleri de bu kadardır.'),
  v('place.inhCells', 8, 'adet', 'Gitme gruplarını yarıştıran baskılayıcı hücre sayısı.'),
  v('place.daCells', 4, 'adet', 'Yer devresinin ödül hücresi sayısı.'),
  v('place.seeAt', 0.05, '0..1', 'Bir yer alanının görme hücrelerinden ilkinin ateşlemeye başladığı görülen durma yeri düzeyi.'),
  v('place.seeGain', 0.85, 'akım', 'Görülen durma yeri düzeyinin birimi başına görme hücresine giden akım.'),
  v('place.restCurrent', 0.55, 'akım', 'Gitme hücrelerinin dinlenim akımı (eşiğin altında).'),
  v('place.goStart', 0.6, 'eşik', 'Bir seçim anının başında her gitme hücresinin zar potansiyeli 0 ile bu değer arasında rastgeledir (hücreler aynı anda başlamaz).'),
  v('place.cellNoise', 0.05, 'akım', 'Her gitme hücresinin adım başına hızlı akım gürültüsü (standart sapma); hücreleri eşzamanlı ateşlemekten çıkarır.'),

  /* one episode */
  v('place.episodeMs', 120, 'ms', 'Bir yer seçimi anının süresi.'),
  v('place.readFromMs', 15, 'ms', 'Yarış bu süreden sonra sayılır.'),
  v('place.boundSpikes', 12, 'adet', 'Yarışı, bu kadar ateşlemeye ilk ulaşan gitme grubu kazanır; süre içinde hiçbiri ulaşamazsa ya da ikisi aynı anda ulaşırsa kuş bir yere gitmez.'),
  v('place.noise', 0.12, 'akım', 'Her gitme grubunun yavaş dolaşan arka plan girdisinin standart sapması (dürtüsellikle ölçeklenir).'),
  v('place.noiseTauS', 120, 's', 'Arka plan girdisinin dolaşma zaman sabiti.'),
  v('place.tireMax', 0.5, 'akım', 'Kuşun bulunduğu yerin gitme grubunda biriken uyum akımının üst sınırı.'),
  v('place.tireTauMin', 25, 'dk', 'Uyum akımının birikme ve sönme zaman sabiti.'),
  v('place.novelty.tauH', 24, 'sa', 'Yer alanlarının görme hücrelerinin, bir alanda görülen durma yerine yavaş alışma zaman sabiti: yeni beliren bir dal ya da yuva bu süre boyunca alışılmış olandan daha çok uyarır. Pepperberg 1999, 5. bölüm: yenilik Alex\'te korkudan çok ilgi uyandırdı; değer kitaptan değil.'),
  v('place.novelty.gain', 1, 'kat', 'Bir alanda görülen durma yerinin alışılmış düzeyini aşan kısmının, görme hücrelerine giden düzeye bu katla eklenmesi (yeni yerin çekimi).'),
  v('place.tireVisit', 0.6, 'oran', 'Bir yer seçildiğinde o grubun uyum akımı üst sınıra bu oranda yaklaşır (yarışı kazanan patlamanın uyumu).'),

  /* wiring */
  v('place.w.see.ground', 0.36, 'akım', 'Tam uyarılmış zemin görme grubunun kendi gitme grubuna verdiği akım (cesaretle ölçeklenir).'),
  v('place.w.see.low', 0.62, 'akım', 'Tam uyarılmış alçak dal görme grubunun kendi gitme grubuna verdiği akım.'),
  v('place.w.see.high', 0.7, 'akım', 'Tam uyarılmış yüksek dal görme grubunun kendi gitme grubuna verdiği akım.'),
  v('place.birdP', 0.06, 'olasılık', 'Bir kuş görme hücresinin bir gitme hücresine doğuştan bağlı olma olasılığı (yerden bağımsız, seyrek).'),
  v('place.birdCurrent', 0.05, 'akım', 'Tam uyarılmış bir kuş görme grubunun bu seyrek bağlarla bir gitme grubuna verdiği ortalama akım.'),
  v('place.w.self', 0.2, 'ağırlık', 'Bir gitme grubunun hücrelerinin birbirini uyarma ağırlığı.'),
  v('place.w.toInh', 0.4, 'ağırlık', 'Gitme hücresinden baskılayıcı hücreye ağırlık.'),
  v('place.w.fromInh', 0.25, 'ağırlık', 'Baskılayıcı hücreden gitme hücresine ağırlık.'),
  v('place.w.ill', 0.6, 'akım', 'Halsizlik (hastalık, tükenme) tamken bütün gitme gruplarının dinlenim akımından eksilen akım: hasta kuş bir yere gitmeye daha az sürülür ve yarış çoğu kez kimseyi göndermeden biter (hastalık davranışı). Karar devresinin halsizlik hücreleri gibi dec.illAt düzeyinden sonra artar. Sağlıklı kuşta etkisi yok. Ölçüldü (16 Aralık 2026, tohum 51): 0,3 ile 10 gün susuz kalan kuş 580 dk kabarık dinlenirken günde ~96 kez uçuyordu (su araması ve dönüşü); 0,6 ile 8.–10. günlerde 40, 34, 16; 1,0 ile aç kalan kuş yem geri gelince toparlanamıyordu. Kaynak yok, varsayım.'),
  v('place.ongoing', 0.6, 'akım', 'Varılan yerin gitme grubunu, sonucu değerlendirilirken uyarık tutan akım.'),
  v('place.wiringJitter', 0.2, 'oran', 'Doğuştan ağırlıkların hücreden hücreye rastgele farkı (±).'),

  /* reward and learning */
  v('place.daTonicCurrent', 1.15, 'akım', 'Ödül hücrelerinin dinlenim akımı.'),
  v('place.w.company.da', 0.5, 'akım', 'Yakındaki kuşu algılayan grubun tam uyarıldığında ödül hücrelerine verdiği akım.'),
  v('place.w.need.da', 1.2, 'akım', 'Sosyal ihtiyacın, yakınında kuş varken ödül hücrelerine verdiği akım (ihtiyaç 1 iken).'),
  v('place.learnRate', 0.0001, 'oran', 'Ödül sinyali başına öğrenen sinapsların değişim hızı.'),
  v('place.learnMaxGain', 1.4, 'çarpan', 'Öğrenen bir sinapsın doğuştan ağırlığına göre üst sınırı.'),
  v('place.learnMinGain', 0.8, 'çarpan', 'Öğrenen bir sinapsın doğuştan ağırlığına göre alt sınırı.'),
  v('place.birdMaxGain', 6, 'çarpan', 'Kuş görme hücrelerinden gelen sinapsların doğuştan ağırlığına göre üst sınırı (doğuştan çok zayıf oldukları için geniş).'),
  v('place.birdMinGain', 0.5, 'çarpan', 'Kuş görme hücrelerinden gelen sinapsların doğuştan ağırlığına göre alt sınırı.'),
  /* food and water (16 Dec 2026) */
  v('place.food.seeCurrent', 0.85, 'akım', 'Bir alanın YEM (SU) hücrelerine, o alandan gaganın ulaştığı bir kapta yem (su) tam görülürken gözden gelen akım. Tek başına eşiğin altında kalır (en kolay ateşleyen hücrenin payıyla birlikte 1\'in altında): görmek tek başına onları ateşletmez. Varsayım.'),
  v('place.food.w.need', 0.85, 'akım', 'Açlık (susuzluk) hücreleri tam ateşlerken her YEM (SU) hücresine verdiği akım. Tek başına eşiğin altında kalır: ihtiyaç tek başına onları ateşletmez; görmeyle birlikte ateşletir (çakışma). Varsayım.'),
  v('place.food.w.go', 0.6, 'akım', 'Tam ateşleyen bir YEM (SU) grubunun kendi alanının gitme grubuna verdiği akım; görülen durma yerinin verdiği akımla (place.w.see.*) aynı büyüklükte. Doğuştan bağ: kaynak yok, varsayım.'),
  v('place.food.w.seek', 5, 'akım', 'Karar devresinin yeme (içme) kanalı tam ateşlerken yer devresinin açlık (susuzluk) hücrelerine verdiği akım: kuşun peşine düştüğü şey, onu arayan hücreleri yukarıdan aşağı sürer; bedenin ihtiyacından gelen akıma eklenir. Büyüklüğü: kararı kazanan bir kanalın okunan en küçük ateşlemesi (~0,2) hücreleri tek başına eşiğe getirir; kuş yemeye (içmeye) karar verdiyse, gördüğü kap yarışta onu çeker. Doğuştan bağ: kaynak yok, varsayım.'),
  v('place.food.memoryMax', 0.5, 'akım', 'Açlık (susuzluk) hücrelerinden gitme gruplarına giden, başta sessiz öğrenen temasların açlık tamken bir alana verebileceği en çok akım: yem bulunan yerin belleği. Varsayım.'),
  v('place.food.learnRate', 0.0001, 'oran', 'Yem (su) belleğinin temaslarının, karar devresinin ödül sinyali başına değişim hızı. Varsayım.'),
  v('place.food.driftDays', 10, 'gün', 'Yem (su) belleğinin, bir daha yem bulunmazsa sessizliğe dönme zaman sabiti. Varsayım.'),
  v('place.driftDays', 10, 'gün', 'Öğrenilen ağırlıkların doğuştan değerine dönme zaman sabiti.'),

  /* where a bowl was (22 Dec 2026, §22.23): place cells and the memory of water and food seen there */
  v('place.mem.mapCurrent', 1.2, 'akım', 'Yer hücrelerinin (YER, alan başına grup; hipokampus benzeri) her yarışta aldığı akım: yarış her alanı düşünür, her alanın yer hücreleri orta hızla ateşler. Yer hücrelerinin kuşun baktığı uzak yer için de ateşlediği bildiriliyor (Payne ve Aronov 2025, Nature; makale okunmadı, ikincil haber okundu). Varsayım (V).'),
  v('place.mem.seeCurrent', 1.6, 'akım', 'Bir alandan gaganın ulaştığı bir kapta su (yem) görülürken o alanın SUB (YEB) hücrelerine gözden gelen öğretici akım; tek başına onları ateşletir (tok kuş da görerek öğrenir). Tek denemede yer alanı kuran öğretici giriş (plato) gibi: Bittner ve ark. 2017, Science 357:1033 (yalnız özet okundu). Varsayım (V).'),
  v('place.mem.recallMax', 1.6, 'akım', 'Yer hücrelerinden SUB (YEB) hücrelerine giden öğrenen temasların tavanı, o alanın yer hücreleri harita akımıyla ateşlerken verdikleri akım olarak: dolu bellek SUB hücrelerini tek başına ateşletir. Ölçümle ayarlandı (22 Aralık 2026, placeMemory testi, place.mem.w.go 0,4 ile): 1,4 ile susamış kuş suyu görmeden belleğindeki alana yarışların 0,267\'sinde gitti (belleksiz 0,133; bant iki katından çok), 1,6 ile 0,300; tok kuşun yarışları ikisinde de belleksizinkiyle bit bit aynı. Varsayım (V).'),
  v('place.mem.w.recall', 0.45, 'akım', 'Tam ateşleyen bir SUB (YEB) grubunun kendi alanının SUA (YEA) hücrelerine verdiği akım; tek başına eşiğin altında: bellek ancak susuzlukla (açlıkla) birlikte, place.food.w.need ile çakışınca ateşletir. Büyüklüğü: görme ve dolu bellek birlikteyken SUB grubu tam ateşlemenin 1,7 katına çıkar; o zaman da çakışma hücresine giden ortalama akım eşiğin 0,77\'si kalır (0,9 ile tok kuşun yarışı görülen yeme kayıyordu, foreignBowl testi, 22 Aralık 2026). Varsayım (V).'),
  v('place.mem.w.go', 0.4, 'akım', 'Tam ateşleyen bir SUA (YEA) grubunun kendi alanının gitme grubuna verdiği akım: görülmeyen kabın yeri yarışa bellekten, görülen kaptan (place.food.w.go 0,6) zayıf girer. Ölçümle ayarlandı (22 Aralık 2026, placeMemory testi, 12 beyin x 25 yarış): 0,3 ile susamış kuş suyu görmeden belleğindeki alana yarışların 0,250\'sinde gitti, belleksiz 0,133 (bant: iki katından çok). Varsayım (V).'),
  v('place.mem.learnRate', 0.08, 'oran', 'Yer hücrelerinden SUB (YEB) hücrelerine giden temasların, o hücreye gelen öğretici sinyal (+1 o alandan ulaşılan bir kapta su görülüyor, -1 o alandan bir kabın ulaşılacağı her yer görülüyor ve orada kap yok) ve Hebb izi başına değişim hızı. Ölçümle ayarlandı (22 Aralık 2026, tohum 7, tek devre): bir yarışta tam görülen su, o alanın belleğine tavanın yaklaşık yarısını yazar (0,001 ile 0,0064\'ünü); tek bakışta öğrenme. Varsayım (V).'),
  v('place.mem.forgetDays', 7, 'gün', 'Kap yeri belleğinin, orada bir daha su (yem) görülmezse sessizliğe dönme zaman sabiti. Kaynak bulunamadı; varsayım (V).'),

  /* the moment of a startle: where the bird is, danger and alarm cells (awake only then; fixed wiring) */
  v('escape.w.here', 2, 'akım', 'Kuşun bulunduğu sütunun "buradayım" hücreleri tam ateşlerken alıcı alanındaki tehlike hücrelerine verdiği akım; tek başına onları ateşletir. Varsayım; ölçümle ayarlandı (10 Aralık 2026, sentetik oda, 9 birey x 300 kaçış): 1,3 ile 2700 kaçışın 35\'inde kuş kendi sütununa ya da yanındakine kaçtı; 2 ile hiçbirinde.'),
  v('escape.surroundCols', 1, 'sütun', 'Tehlike hücrelerinin alıcı alanının yarı genişliği: irkilmede kuşun sütunu ve iki yanındaki bu kadar sütun, üç yükseklikte de, tehlikeli sayılır; kaçış bir sütunluk sıçrama olmaz. Varsayım.'),
  v('escape.w.threat', 0.9, 'akım', 'Tam ateşleyen bir tehlike grubunun kendi alanının gitme hücrelerine verdiği baskılayıcı akım: o alan yarışı kazanamaz. "Karşı yöne kaç" diye bir bağlantı yoktur. Varsayım.'),
  v('escape.w.alarm', 0.2, 'akım', 'Tam ateşleyen alarm hücrelerinin (güçlü irkilmenin yer devresine ulaşan izi) her gitme hücresine verdiği akım: kaçışta yer yarışı daha hızlı karar kılar. Durulacak yer görünmeyen alanların gitme hücreleri bununla eşiği geçmesin diye küçük tutuldu. Bu yalnız uyumlanmamış devrede tutuyor (ölçüldü, sentetik oda: 600 yeni devrenin ilk kaçışında böyle bir alan yarışı hiç önde bitirmedi; aynı yerden 10 s arayla 300 irkilmede, kaçılan alanlar uyumlanınca 900 yarışın 36\'sını önde bitirdi ve kuş kaçmadı). Varsayım; 0-0,5 arası denendi, art arda irkilmelerde hiçbiri kararı %97\'ye çıkarmadı. Entegre kuşta yeniden ölçüldü (10 Aralık 2026): escapeFlight odasında 0, 0,1, 0,2 ve 0,3 ile kuş 51, 7 ve 1\'in 684 kaçış irkilmesinin %99,6-99,9\'u karar verdi; varsayılan odada gerçek cesaret aralığında (0,64-1,36) 0 ile irkilmelerin %90,3\'ü, 0,2 ile %97,3\'ü karar verdi; cesareti 0,64 olan ürkek kuş 0 ile irkilmelerin %26\'sında, 0,2 ile %4,1\'inde dondu. Hiçbir kaçış yan yürüyüşe dönmedi.'),
  v('place.thing.knowTauH', 24, 'sa', 'Yeni şey hücrelerine (YNS) bir alanda görülen bir şeyden giden sinapsın, o şey orada görüldükçe yorulma zaman sabiti (16 Aralık 2026): bu kadar saat görülen bir kap ya da kuş yeniliğinin yaklaşık üçte ikisini yitirir. Varsayım (V); yeniye çekinme tekrarla azalır (Miller ve ark. 2025, Fox ve Millam 2004), jako için süre bulunamadı.'),
  v('place.thing.forgetDays', 14, 'gün', 'Aynı sinapsın, o alanda hiçbir şey görülmezken toparlanma zaman sabiti: uzun süre görülmeyen şey yeniden yeni olur. Varsayım (V); ManyBirds deneyleri turları yaklaşık iki hafta arayla yineledi.'),
  v('place.thing.w.amg', 2, 'akım', 'Tam ateşleyen bir YNS grubunun kendi alanının amigdala benzeri hücrelerine (AMG) verdiği akım; tek başına onları ateşletir. Varsayım (V).'),
  v('place.thing.w.thr', 1.2, 'akım', 'Tam ateşleyen bir AMG grubunun kendi sütunu ve iki yanındaki sütunların (escape.surroundCols) her yükseklikteki tehlike hücrelerine verdiği akım (tehlike hücreleri o alanın gitme grubunu escape.w.threat ile baskılar). Varsayım (V); yön ölçütüyle denetlenir (BIYOLOJIK-KAYNAKLAR §15.2).'),
  v('escape.threatFull', 12, 'ateşleme', 'Kuşun çevresini gören tektumun bir yöndeki (sönen) ateşleme izinin tam tehlike sayıldığı düzey. Ölçümle ayarlandı (10 Aralık 2026, harness/escapeTrace.ts): imleç başın üstünden 900 DIP/s ile geçip kuşu kaçırdığında, kaçış anında en güçlü dilimin izinin ortancası 11,2 (0,15 boy yukarıdan) ve 13,4 ateşlemeydi (0,1 boy); yandan gelip gözün önünde duran imleçte 11,7. Kuşun kendi bakış devresinin iziyle (gaze.nearNow) yeniden ölçüldü (10 Aralık 2026, entegre kuş, varsayılan oda ve escapeFlight odası): 138 kaçış anında iz taklitle bire bir aynıydı (en büyük fark 0); 12 ile bu izlerde yarışların %98-99,8\'i karar verdi ve hiçbir kaçış hedefi imlecin geldiği yanda değildi; 8 ile başın üstünden geçişlerde ancak %62-82\'si, 16 ile %98-100\'ü. Değer bu yüzden değişmedi. İz, bakış devresinin izidir (gaze.traceTauS ile söner); o değişirse yeniden ölçülmeli.'),
  v('escape.threatKappa', 1, 'üs', 'Bir yer alanının tehlike hücrelerinin tektumdan aldığı alıcı alanın genişliği: alanın gözden görüldüğü yön ile tektum diliminin yönü arasındaki açıya göre ağırlık, (1 + cos açı) / 2 değerinin bu üssüdür; 1 geniş (kardioid), büyüdükçe dar. Ölçümle denendi (10 Aralık 2026, harness/escapeTrace.ts): başın üstünden geçip kuşu kaçıran imleçlerin iziyle 1 de 2 de kaçışları imlecin geldiği yandan tümüyle uzak tuttu; 2 ile gözün sol üstünde görülen tam bir değişim gözün sol altındaki dik alanlara ancak 0,18 ile ulaşıyordu (escape.test optik testi; 1 ile 0,43). Kuşun kendi iziyle yeniden ölçüldü (10 Aralık 2026): 2 ve 3 de kaçışları tümüyle uzak tuttu; 4 ile kaçış hedeflerinin %0,5-7,9\'u, 6 ile %10-36\'sı imlecin geldiği yandaydı. Varsayım.'),
  v('escape.threatAt', 0.4, '0..1', 'Bir yer alanının tehlike hücrelerinden en kolay ateşleyeninin ateşlemeye başladığı, o alanın yönünde görülen değişim düzeyi: her şey kıpırdayınca her yönde birden görülen soluk değişim bunun altında kalır ve hiçbir alanı baskılamaz. Ölçümle ayarlandı (10 Aralık 2026, harness/escapeTrace.ts ve escapeAngles.ts): başın üstünden geçen imleç gözün altındaki dilimlerde hiç iz bırakmadı (0). 0,4 ile tam iz gören bir dilim yönünden en çok 101,5° ayrı alanlara ulaşır: başın tam üstünde dolu bir iz varsayılan odada yalnız gözün yatayından 19°\'den az aşağıdaki uzak zemin alanlarını baskılar ve yarışların %95,5\'i karar verir (izsiz %96,8); 0,2 ile bütün aday alanlara ulaşıyordu ve ancak %20\'si karar veriyordu. Kuşu kaçıran ölçülmüş geçişlerin iziyle yarışların %97,4-100\'ü karar verdi, hiçbiri imlecin geldiği yana değil. Kuşun kendi iziyle yeniden ölçüldü (10 Aralık 2026): iz taklitle aynıydı, gözün altındaki dilimler yine 0; 0,5 ve 0,6 da kaçışları tümüyle uzak tuttu; 0,8 ile kaçış hedeflerinin %2,6-28\'i, 0,9 ile yarıya yakını imlecin geldiği yandaydı (iz neredeyse yok sayılır); 0,2 ile başın üstünden geçişlerde yarışların ancak %60-87\'si karar verdi. Varsayım.'),
  /* the place cells of where the bird is (23 Dec 2026): a place cell fires while the animal is in its field */
  v('place.w.here.go', 1.4, 'akım', 'Kabuğun bildirdiği "buradayım" hücreleri (BUR) tam ateşlerken kendi alanının gitme hücrelerine verdiği akım: kuş bir alandayken o alanın hücreleri ateşler. Tek başına onları ateşletir (eşik 1); o alanın yorgunluğu aynı akımdan düşüldüğü için aynı yere tekrar tekrar varan kuşta ateşleme kendiliğinden zayıflar. Her yarışta (choose, reconsider, escape) grup uykudadır: hedefi seçen yarışa da, ürkmüş kuşun kaçış yarışına da "bulunduğun yerde kal" yanlılığı girmez (kaçışta uyanıkken, üç bireyin 900 ürkmesinin 598-i kendi sütununda bitti; orada hiçbiri bitmemeli). Varsayım (V), okunmuş bir kaynağa dayanmıyor; bant: altın kayıt son bitine kadar aynı kalmalı (23 Aralık 2026).'),
];
