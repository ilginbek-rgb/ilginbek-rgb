/**
 * Parameters of the motor circuit (see motor.ts). All of them are V: no duration and no angle of
 * an African grey's drinking was found in a source (docs/TEST-SONUCLARI.md, motor circuit). The
 * sources support how the circuit is organised (a selected program, a command that drives it,
 * a pattern generator whose phases are ended by what the beak feels, motor pools), not these
 * numbers. Currents are in units of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { kz, v } from '../bio/paramDefsA';

export const MOTOR_PARAMS: ParamDef[] = [
  /* cells */
  v('mot.groupCells', 4, 'adet', 'Motor devrede her hücre grubundaki (komut, evre, duyu, kas havuzu) hücre sayısı.'),
  v('mot.cellTauMs', 10, 'ms', 'Evre ve kas havuzu hücrelerinin zar zaman sabiti.'),
  v('mot.cellSpread', 0.05, 'akım', 'Motor devre hücreleri arasındaki bireysel eşik farkı (±).'),
  v('mot.noise', 0.12, 'akım', 'Motor devre hücrelerinin milisaniyelik akım gürültüsü (standart sapma); aynı hareketin hiçbir zaman tıpatıp aynı olmamasının kaynağı.'),
  v('mot.phaseAdaptInc', 0.006, 'akım', 'Bir evre hücresinin her ateşlemesinde biriken uyum (yorulma) akımı; evre bu yüzden kendi kendine söner.'),
  v('mot.phaseAdaptTauMs', 1500, 'ms', 'Evre hücrelerinin uyum akımının sönme zaman sabiti.'),
  v('mot.jawAdaptInc', 0.08, 'akım', 'Çene açıcı ve kapayıcı havuz hücrelerinin ateşleme başına uyum akımı; iki havuzun sırayla çalışmasını (açma-kapama döngüsünü) bu verir.'),
  v('mot.jawAdaptTauMs', 120, 'ms', 'Çene havuzlarının uyum akımının sönme zaman sabiti.'),

  /* currents */
  v('mot.cmdCurrent', 1.6, 'akım', 'Seçilen eylemin komut hücrelerine verilen sürekli akım (beyin sapı komutu).'),
  v('mot.senseCurrent', 1.8, 'akım', 'Tam etkin bir duyu hücresine (gaga ucu değdi, ağız dolu) verilen akım.'),
  v('mot.w.cmd', 1.4, 'akım', 'Komut grubunun ilk evreye (daldırma) ilettiği akım (grup tam ateşlerken, hücre başına).'),
  v('mot.w.cmdOther', 0.55, 'akım', 'Komut grubunun öteki evrelere ilettiği akım.'),
  v('mot.w.self', 1, 'akım', 'Bir evre grubunun kendi hücrelerine ilettiği akım (evreyi sürdüren öz-uyarım).'),
  v('mot.w.chain', 0.6, 'akım', 'Bir evrenin sıradaki evreye ilettiği zayıf akım.'),
  v('mot.w.toInh', 0.6, 'akım', 'Evre gruplarının ortak baskılayıcı hücrelere ilettiği akım.'),
  v('mot.w.fromInh', 2, 'akım', 'Ortak baskılayıcı hücrelerin her evre grubuna ilettiği baskı.'),
  v('mot.w.touch', 1.5, 'akım', 'Gaga ucu suya değince dokunma hücrelerinin yalama evresine ilettiği akım.'),
  v('mot.w.mouth', 1.5, 'akım', 'Ağız dolunca ağız hücrelerinin kaldırma evresine ilettiği akım.'),
  v('mot.w.bolus', 3, 'akım', 'Ağızda işlenmiş lokma varken ağız hücrelerinin yutma evresine ilettiği akım (yutma refleksi lokmayla tetiklenir ve komuttan bağımsız sürer).'),
  v('mot.w.held', 1.5, 'akım', 'Gagada lokma tutulurken tutma hücrelerinin işleme evresine ilettiği akım (lokma işlenene kadar evreyi açık tutar).'),
  v('mot.w.ingestHold', 2, 'akım', 'Yutulan lokmanın yemek borusu ve kursak duyu hücrelerinin yeme komut hücrelerine verdiği baskı: uyarı yeterince sönene kadar yeni lokmaya uzanılmaz (lokmalar arası duraklama).'),
  v('mot.w.pool', 3, 'akım', 'Bir evre grubunun doğuştan bağlı olduğu kas havuzuna ilettiği akım (uzanma, geri çekme, baş kaldırma, çene sürücüsü).'),
  v('mot.w.jawDrive', 1.4, 'akım', 'Yalama evresinin çene açıcı ve kapayıcı havuzlara ilettiği sürekli akım (döngüyü süren).'),
  v('mot.w.jawInter', 2, 'akım', 'Bir çene havuzunun kendi ara (baskılayıcı) hücrelerine ilettiği akım.'),
  v('mot.w.jawCross', 3, 'akım', 'Çene açıcı ve kapayıcı havuzların ara hücreler üzerinden birbirine verdiği baskı.'),
  v('mot.wiringJitter', 0.25, 'oran', 'Motor devre sinapslarının doğuştan ağırlıklarının bireysel oransal dağılımı (±).'),

  /* the body the pools move */
  v('mot.fullRateHz', 100, 'Hz', 'Bir kas havuzu hücresinin tam kasılma sayılan ateşleme hızı.'),
  v('mot.muscleTauMs', 40, 'ms', 'Kas kasılmasının ateşlemeyi izleme zaman sabiti.'),
  kz('mot.activationMs', 10, 'ms', 'Kasın kuvvetinin kurulma zaman sabiti: ateşleme kasın kalsiyumunu bir anda değil bu sürede açar, kuvvet bir milisaniyede kurulmaz (gevşemesi mot.muscleTauMs). Boyun kaslarının çekişi önce bundan geçer (22 Aralık 2026, §195).', 'Zajac 1989; Winters 1990: etkinleşme 10 ms, sönme 40 ms (insan iskelet kası; OpenSim "First-Order Activation Dynamics" ve "Thelen 2003 Muscle Model" belgelerinde aktarılır). Kuşta ölçülmüş değer bulunmadı.'),
  v('mot.neckMassMs', 40, 'ms', 'Baş-boyun kütlesinin ilk gecikmesi: kasların çekişi bu zaman sabitiyle kurulur, baş da çekişi mot.neckTauMs ile izler; baş yola hızsız çıkar, hızlanır (17 Aralık 2026). Elle, kaynaksız (V).'),
  v('mot.neckTauMs', 100, 'ms', 'Baş ve boynun kasların istediği yere varma zaman sabiti (kütle ve sürtünme).'),
  v('mot.contactReach', 0.97, 'oran', 'Gaga ucunun kaptaki alma noktasına doğru yolunun bu payında gaga suya değer (alma noktası yüzeyin biraz altında).'),
  v('mot.lapFill', 1.2, '1/açıklık', 'Gaga suda iken çenenin her birim açılıp kapanma hareketinin ağzı doldurma payı.'),
  v('mot.quickMinSamples', 20, 'sayı', 'Kaba adımda (hızlı ileri, uygulama kapalıyken geçen zaman) devrenin hücreleri koşmak yerine kendi ölçtüğü ortalamalarla ilerlemesi için her ölçüden gereken en az örnek; daha azken hücreler koşar.'),
  v('mot.quickWindow', 50, 'sayı', 'Devrenin kendi sürelerini ortalarken baktığı son örnek sayısı (yürüyen ortalamanın penceresi).'),
  v('mot.graspFill', 3, '1/açıklık', 'Gaga ucu yemdeyken gaganın her birim kapanma hareketinin lokmayı kavrama payı (1: lokma tutuldu).'),
  v('mot.workPerS', 12, 'açıklık/s', 'Yemin işleme süresinin her saniyesine düşen gaga hareketi (açılıp kapanma yolu): lokma bu kadar hareketle işlenir. Gaganın olağan çalışma hızı ölçülerek ayarlanır.'),
  v('mot.ingestTauS', 33, 's', 'Yutulan lokmanın yemek borusu ve kursak duyu hücrelerindeki uyarısının sönme zaman sabiti (lokma aşağı indikçe). Ölçülmedi; lokmalar arası duraklamanın uzunluğunu bu ve komut akımı belirler.'),
  v('mot.morselTurnTauMs', 4000, 'ms', 'Gagada tutulan lokmanın dil ve gagayla döndürülürken oturuşunun yavaş değişiminin zaman sabiti (milisaniyelik adımla). Ölçülmedi.'),
  v('mot.morselTurnSd', 0.8, 'oran', 'Lokmanın oturuşundan sapmasının ölçeği (standart sapma). Dönmüş lokmada gaganın her hareketi işin 1/(1+|sapma|) payını yapar: aynı lokma hiçbir zaman tıpatıp aynı sürede işlenmez. Ölçülmedi.'),
  v('mot.gutWaveTauMs', 6000, 'ms', 'Yemek borusu ve kursağın yavaş kasılma dalgalarının (gerim duyu liflerinin ateşlemesini değiştiren) zaman sabiti. Ölçülmedi.'),
  v('mot.gutWaveSd', 0.3, 'log', 'O dalgaların duyu liflerinin kazancında yarattığı değişkenlik (logaritmik standart sapma): lokmalar arası duraklama her seferinde başka uzunlukta. Ölçülmedi.'),
  v('mot.swallowPerS', 8, '1/s', 'Dil ve yutak kasları tam kasılınca bir lokmanın saniyede yutulan payı (katı lokma suya benzemez, akıtılmaz, itilir). Ölçülmedi.'),
  v('mot.drainPerS', 2.5, '1/s', 'Baş tam yukarıdayken ağızdaki suyun saniyede boşalma payı (yerçekimi; baş eğimine göre azalır). Akan su yutulur: akış durduğunda (ağız boşaldı ya da baş indi) akmış olan su bir yudum olarak bedene geçer.'),
  v('mot.leadMin', 0.15, 'oran', 'Bir evre grubunun yürüyen evre sayılması için gereken en düşük etkinlik (tam ateşlemenin payı).'),

  /* learning (cerebellum-like correction of the reach) */
  v('mot.learnRate', 0.001, 'akım', 'Uzanma sinapslarının hata başına değişim hızı.'),
  v('mot.learnMaxGain', 3, 'çarpan', 'Uzanma sinapsının doğuştan ağırlığının en çok kaç katına çıkabileceği.'),
  v('mot.learnMinGain', 0.3, 'çarpan', 'Uzanma sinapsının doğuştan ağırlığının en az kaç katına inebileceği.'),
  v('mot.eligTauMs', 300, 'ms', 'Birlikte etkin olmuş bir evre ve kas havuzu sinapsının öğrenmeye açık kaldığı süre.'),
  v('mot.driftDays', 20, 'gün', 'Öğrenilmiş uzanma ağırlığının doğuştan değerine dönme zaman sabiti.'),
  v('mot.stallGap', 0.02, 'oran', 'Daldırmada gaga bir boyun zaman sabiti boyunca yolunun bu payından az ilerlemiş ve suya değmemişse uzanma kısa kalmış sayılır (hata hücreleri ateşler).'),
  v('mot.impactGain', 0.1, 's', 'Gaga suya değdiği andaki hızın hata sinyaline çevrilme katsayısı (sert değme uzanmayı zayıflatır).'),

  /* wiping the beak after a meal (slice 2c, 16 Dec 2026) */
  v('mot.residuePerMorsel', 0.25, 'oran', 'Yutulan her lokmadan sonra gaga kenarlarında kalan kalıntı payı (0..1; tam 1). Ölçülmedi; yemin yapışkanlığına göre değişmesi gerekir.'),
  v('mot.residueCurrent', 3.2, 'akım', 'Gaga kenarlarındaki kalıntı tamken kalıntı duyu hücrelerine giden akım; hücreler eşiği aşınca ateşler, kalıntı azalınca susar. Ölçülmedi.'),
  v('mot.wipePerTurn', 0.08, 'oran', 'Gaga katı bir yere değerken başın yana dönüşünün tam açıklığı başına silinen kalıntı payı. Ölçülmedi.'),
  v('mot.wipeYawShare', 0.4, 'oran', 'Sürtme hücreleri tam etkinken başın yana dönüşünün, baş dönüşü açıklığının payı. Ölçülmedi; video ile ayarlanacak.'),
  v('mot.w.spindle', 3, 'akım', 'Boyun kas iğciklerinin evrelere baskısı: baş kasların istediği yere varmadan sıradaki evre başlamaz (kalkarken dalma, yalama, uzanma, kavrama; inerken yalama, kaldırma, kavrama, yutma). Bir evre ötekine zamanla değil, duyu gelince geçer (17 Aralık 2026). Elle, kaynaksız (V).'),
  v('mot.w.touchEnd', 4, 'akım', 'Gaga ucunun dokunması, ara hücreler üzerinden süren dalmayı ya da uzanmayı söndürür: sıradaki evreyi açan duyu süreni de kapatır (17 Aralık 2026). Elle, kaynaksız (V).'),
  v('mot.spindleFull', 0.25, 'oran', 'Başın kasların istediği yerden bu kadar uzakta olduğu konum hatasında boyun kas iğcikleri tam ateşler (yolun payı). Gaga silmede de böyle: baş, sürtme kaslarının çektiği yana bu kadar varmamışken o yanın iğcikleri tam ateşler ve ara hücreleri üzerinden öbür yarım-merkezi tutar (24 Aralık 2026). Elle, kaynaksız (V).'),
  v('mot.w.wipeDrive', 1.4, 'akım', 'Kalıntı duyu hücrelerinin sol ve sağ sürtme havuzlarına verdiği akım.'),
  v('mot.w.wipeCross', 5, 'akım', 'Sol ve sağ sürtme havuzlarının ara hücreler üzerinden birbirine verdiği baskı.'),
  v('mot.wipeAdaptInc', 0.22, 'akım', 'Sürtme havuzu hücrelerinin ateşleme başına uyum akımı artışı (yorulan taraf öbürüne bırakır).'),
  v('mot.wipeAdaptTauMs', 150, 'ms', 'Sürtme havuzlarının uyum akımının sönme zaman sabiti (sağ-sol sürtmenin hızını belirler).'),
];
