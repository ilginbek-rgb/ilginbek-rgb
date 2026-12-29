# Varsayımlar ve parametreler

> Bu dosya `npm run docs:params` ile `scripts/gen-docs.ts` tarafından üretilir. Elle düzenlemeyin; değişiklik `src/core/**/paramDefs*.ts`, `src/core/bio/paramDefsA.ts`, `src/core/bio/paramDefsB.ts` ve `src/core/food.ts` içinde yapılır, sonra komut yeniden çalıştırılır.

## Bu belge ne anlatır

Simülasyonun kullandığı her sayısal sabit bir parametre kayıt defterinde (`src/core/params.ts`) tutulur. Her satırda değer, birim, Türkçe anlam, durum etiketi ve kaynak vardır. Bu belge o defterin ve besin tablosunun tam dökümüdür. Amaç, hangi sayının bir kaynağa dayandığını, hangisinin yalnızca simülasyonu çalıştırmak için seçilmiş bir varsayım olduğunu açıkça göstermektir.

## Durum etiketleri

| etiket | anlamı |
|---|---|
| K | Kaynaklı: değer bir kaynakta bulundu ve sonradan zayıflatılmadı. |
| K-zayıf | Zayıf ya da ikincil kaynak: bakım kılavuzu, genel kuş allometrisi, başka bir papağan türü, üretici etiketi ya da yalnızca arama özetinde görülen bir değer. |
| V | Simülasyon varsayımı: kaynak bulunamadı ya da kaynak desteklemedi; değer modelin tutarlı çalışması için seçildi veya ayarlandı. Kaynak sütununda "simülasyon varsayımı" yazar; varsa karşılaştırma verisi anlam sütunundadır. |

**Kaynakların nasıl kontrol edildiği:** kaynaklar yalnızca web araması sonuç özetleri (snippet) üzerinden kontrol edildi. Hiçbir birincil makalenin ya da kitabın tam metni okunmadı. Bu yüzden "K-zayıf" etiketi "kaynak okundu ve doğrulandı" anlamına gelmez; "bir kaynakta böyle bir değerin geçtiği arama özetinde görüldü" anlamına gelir. Ayrıntı: `docs/BIYOLOJIK-KAYNAKLAR.md` ve `docs/veri/kaynak-dogrulama-2.json`.

**Bu bir simülasyondur, veteriner rehberi değildir.** Buradaki sayılar gerçek bir kuşun bakımı, beslenmesi ya da sağlığı hakkında karar vermek için kullanılmamalıdır.

**Bilinen açık — su dengesi:** jakolarda ölçülen su kullanımı pelet diyetinde günde yaklaşık 52 mL (n=8, ~490 g). Model kapalı bir su dengesi tutar ve aynı diyette günde yaklaşık 25–28 mL içer. Farkın nedeni bilinmiyor. Açıklama: `docs/BIYOLOJIK-KAYNAKLAR.md`, "Su dengesi açığı".

**Bilinen açık — kayda girmeyen anlık beyin okumaları:** sinir beyninin önem sinyali (`brain.significance`) ve bölgelerin son yarım saniyedeki ateşleme hızları (`brain.rate.*`) kayda yazılmaz (ana ağaçta da böyle). Kayıttan açılan kuşta panel bu satırları beyin yeniden yaşayana (kulak açıkken ses duyana ya da imleci görene) kadar 0 gösterir. Ölçü: imleç geçişinden hemen sonra kesilen kayıtta 120 s sonra yalnız bu 7 satır farklıdır (ST, SAL, SOC, CD, RN, TN ve önem sinyali); kulak açılıp beyin yeniden yaşayınca yedisi de yeniden sıfırdan büyüktür (`tests/integration/simGazeSave.test.ts`). Önem sinyali öğrenmenin üçüncü etkenidir; kayıttan açılan kuşta 0'dan başlar. Beynin en son ne zaman yaşadığı da kayda girmez: kulağı kapalıyken yalnız imleci görmüş bir kuş kayıttan açılıp kulağı açılınca, dinlenme süresini kulağın son açık olduğu andan sayar. Ölçülen örnekte tektumdan irkilme hücrelerine giden sinapsların gücü kulak açılınca kayıttan açılan kuşta doğuştan değerine döndü (1; kesintisiz kuşta alışmış hâliyle 0,988 kaldı); aynı imleç geçişi kulak açıkken yinelenince kayıttan açılan kuş kaçtı, kesintisiz kuş kaçmadı (sonra 0,985 ve 0,974).

## Toplam sayılar

| durum | parametre sayısı |
|---|---|
| K | 3 |
| K-zayıf | 51 |
| V | 1381 |
| toplam | 1435 |

## Önek gruplarına göre sayılar

| önek | grup | toplam | K | K-zayıf | V |
|---|---|---|---|---|---|
| `an` | an | 15 | 0 | 0 | 15 |
| `arb` | Davranış seçici (utility puanlama) | 2 | 0 | 0 | 2 |
| `body` | Beden ve kondisyon | 75 | 0 | 7 | 68 |
| `cd` | cd | 6 | 0 | 0 | 6 |
| `cloaca` | Kloaka | 4 | 0 | 0 | 4 |
| `co` | co | 1 | 0 | 0 | 1 |
| `curiosity` | Merak dürtüsü | 1 | 0 | 0 | 1 |
| `cx` | cx | 2 | 0 | 0 | 2 |
| `da` | da | 3 | 0 | 0 | 3 |
| `dec` | dec | 102 | 0 | 0 | 102 |
| `dev` | Gelişim (12 aydan sonra) | 3 | 0 | 0 | 3 |
| `diet` | Diyet kalitesi | 6 | 0 | 3 | 3 |
| `dm` | dm | 8 | 0 | 0 | 8 |
| `drink` | İçme davranışı | 4 | 0 | 0 | 4 |
| `ear` | ear | 3 | 0 | 0 | 3 |
| `eat` | Yeme davranışı | 6 | 0 | 0 | 6 |
| `ek` | ek | 4 | 0 | 0 | 4 |
| `ekg` | ekg | 2 | 0 | 0 | 2 |
| `eki` | eki | 3 | 0 | 0 | 3 |
| `ekk` | ekk | 2 | 0 | 0 | 2 |
| `energy` | Enerji ve metabolizma | 29 | 0 | 5 | 24 |
| `escape` | escape | 7 | 0 | 0 | 7 |
| `explore` | Keşif davranışı | 14 | 0 | 0 | 14 |
| `eye` | eye | 16 | 0 | 0 | 16 |
| `fatigue` | Kas yorgunluğu | 4 | 0 | 0 | 4 |
| `fd` | fd | 2 | 0 | 0 | 2 |
| `fe` | fe | 1 | 0 | 0 | 1 |
| `feet` | feet | 19 | 0 | 0 | 19 |
| `fg` | fg | 6 | 0 | 0 | 6 |
| `fi` | fi | 4 | 0 | 0 | 4 |
| `fk` | fk | 3 | 0 | 0 | 3 |
| `flight` | Uçuş | 27 | 0 | 0 | 27 |
| `fm` | fm | 7 | 0 | 0 | 7 |
| `fmi` | fmi | 3 | 0 | 0 | 3 |
| `fn` | fn | 1 | 0 | 0 | 1 |
| `freeze` | freeze | 11 | 0 | 0 | 11 |
| `fx` | fx | 3 | 0 | 0 | 3 |
| `gait` | gait | 29 | 0 | 0 | 29 |
| `gaze` | gaze | 43 | 0 | 0 | 43 |
| `gut` | Sindirim kanalı | 17 | 0 | 0 | 17 |
| `gz` | gz | 5 | 0 | 0 | 5 |
| `hab` | hab | 5 | 0 | 0 | 5 |
| `health` | Sağlık | 17 | 0 | 2 | 15 |
| `hop` | Sıçrama (bacaklar) | 3 | 0 | 0 | 3 |
| `hpa` | hpa | 3 | 0 | 0 | 3 |
| `hs` | hs | 10 | 0 | 0 | 10 |
| `hunger` | Açlık ve tokluk | 12 | 0 | 0 | 12 |
| `hypo` | hypo | 31 | 0 | 0 | 31 |
| `idle` | Tünekte bekleme | 1 | 0 | 0 | 1 |
| `ill` | Halsizlik davranışı | 2 | 0 | 0 | 2 |
| `iris` | İris rengi | 3 | 0 | 0 | 3 |
| `kidney` | Böbrek ve idrar | 10 | 0 | 1 | 9 |
| `l` | l | 17 | 0 | 0 | 17 |
| `lc` | lc | 4 | 0 | 0 | 4 |
| `learn` | learn | 6 | 0 | 0 | 6 |
| `lf` | lf | 9 | 0 | 0 | 9 |
| `lights` | Işık saatleri | 2 | 0 | 0 | 2 |
| `md` | md | 4 | 0 | 0 | 4 |
| `micro` | Mikro hareketler | 7 | 0 | 1 | 6 |
| `mor` | mor | 20 | 0 | 0 | 20 |
| `mot` | mot | 63 | 0 | 1 | 62 |
| `moult` | Tüy dökümü | 7 | 0 | 0 | 7 |
| `move` | Hareket (yürüme, tırmanma, sıçrama) | 9 | 0 | 0 | 9 |
| `na` | na | 2 | 0 | 0 | 2 |
| `ncm` | ncm | 16 | 0 | 0 | 16 |
| `near` | near | 11 | 0 | 0 | 11 |
| `nx` | nx | 9 | 0 | 0 | 9 |
| `offline` | Kapalı zaman politikası | 10 | 0 | 0 | 10 |
| `orient` | orient | 5 | 0 | 0 | 5 |
| `pg` | pg | 11 | 0 | 0 | 11 |
| `place` | place | 67 | 0 | 0 | 67 |
| `plumage` | Tüy durumu | 8 | 0 | 0 | 8 |
| `pose` | Duruş | 6 | 0 | 0 | 6 |
| `preen` | Tüy bakımı | 5 | 0 | 0 | 5 |
| `reply` | reply | 2 | 0 | 0 | 2 |
| `repro` | repro | 69 | 3 | 23 | 43 |
| `rest` | Dinlenme | 4 | 0 | 0 | 4 |
| `rg` | rg | 9 | 0 | 0 | 9 |
| `rm` | rm | 33 | 0 | 0 | 33 |
| `rouse` | rouse | 16 | 0 | 0 | 16 |
| `sal` | sal | 5 | 0 | 0 | 5 |
| `sd` | sd | 2 | 0 | 0 | 2 |
| `search` | Yem/su arama | 7 | 0 | 0 | 7 |
| `seq` | seq | 11 | 0 | 0 | 11 |
| `sim` | Simülasyon adımları | 9 | 0 | 0 | 9 |
| `sleep` | Uyku (fizyoloji) | 12 | 0 | 0 | 12 |
| `sleepb` | Uyku (davranış) | 6 | 0 | 0 | 6 |
| `soc` | soc | 10 | 0 | 0 | 10 |
| `social` | Sosyal ihtiyaç | 2 | 0 | 0 | 2 |
| `spot` | spot | 18 | 0 | 0 | 18 |
| `st` | st | 12 | 0 | 0 | 12 |
| `stage` | Yaşam evreleri | 3 | 0 | 0 | 3 |
| `startle` | İrkilme | 1 | 0 | 0 | 1 |
| `stress` | Stres | 7 | 0 | 0 | 7 |
| `stretch` | stretch | 26 | 0 | 0 | 26 |
| `taste` | Doğuştan tat tercihi | 5 | 0 | 0 | 5 |
| `te` | te | 15 | 0 | 0 | 15 |
| `thirst` | Susuzluk | 2 | 0 | 0 | 2 |
| `tn` | tn | 3 | 0 | 0 | 3 |
| `trait` | Kişilik özellikleri | 2 | 0 | 0 | 2 |
| `trust` | Güven | 1 | 0 | 0 | 1 |
| `ve` | ve | 16 | 0 | 0 | 16 |
| `vm` | vm | 21 | 0 | 0 | 21 |
| `vocal` | Doğal sesler | 11 | 0 | 0 | 11 |
| `voice` | voice | 43 | 0 | 0 | 43 |
| `void` | Dışkılama | 11 | 0 | 0 | 11 |
| `vp` | vp | 20 | 0 | 0 | 20 |
| `water` | Su dengesi | 11 | 0 | 2 | 9 |
| `wc` | wc | 3 | 0 | 0 | 3 |
| `world` | Dünya ve yerleşim | 104 | 0 | 6 | 98 |
| `ws` | ws | 5 | 0 | 0 | 5 |

## `an` — an

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `an.driveMax` | 0,6 | akım | Doygunlukta bir life eşiğin üstünde verilen akım. | V | simülasyon varsayımı |
| `an.fibres` | 3 | adet | Her frekans bandındaki işitme siniri lifi sayısı (düşük, orta, yüksek eşikli). | V | simülasyon varsayımı |
| `an.l.recoverMs` | 250 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `an.l.sideGain` | 0,3 | oran | Komşu banda giden sinapsın, kendi bandına gidene oranı. | V | simülasyon varsayımı |
| `an.l.use` | 0,04 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı (kısa süreli çökme). | V | simülasyon varsayımı |
| `an.l.w` | 1,5 | akım | İşitme siniri lifinden kendi bandındaki ön işlem hücresine sinaps ağırlığı. | V | simülasyon varsayımı |
| `an.rangeDb` | 15 | dB | Bir lifin eşiğinden doygunluğuna kadar olan düzey aralığı. | V | simülasyon varsayımı |
| `an.sd.w` | 2,2 | akım | İşitme sinirinin düşük ve orta eşikli liflerinden kendi bandındaki gecikme hücresine sinaps ağırlığı. | V | simülasyon varsayımı |
| `an.st.p` | 0,6 | olasılık | Yüksek eşikli bir lifin bir irkilme hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `an.st.recoverMs` | 10000 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `an.st.use` | 0,15 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı (refleksin kısa süreli alışması). | V | simülasyon varsayımı |
| `an.st.w` | 0,33 | akım | Yüksek eşikli işitme siniri lifinden irkilme hücresine sinaps ağırlığı. | V | simülasyon varsayımı |
| `an.tauMs` | 8 | ms | İşitme siniri lifinin zar zaman sabiti. | V | simülasyon varsayımı |
| `an.thrLowDb` | -62 | dBFS | Düşük eşikli lifin ateşlemeye başladığı bant düzeyi. | V | simülasyon varsayımı |
| `an.thrStepDb` | 15 | dB | Ardışık liflerin eşikleri arasındaki fark. | V | simülasyon varsayımı |

## `arb` — Davranış seçici (utility puanlama)

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `arb.intervalS` | 0,5 | s | Davranış seçicisinin çalışma aralığı (2 Hz). | V | simülasyon varsayımı |
| `arb.traceTauMin` | 20 | dk | Yakın zamanda yapılmış olma izinin sönme zaman sabiti. | V | simülasyon varsayımı |

## `body` — Beden ve kondisyon

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `body.adiposeLipidFrac` | 0,87 | oran | Yağ dokusunun lipit oranı (kalanı su ve protein). | V | simülasyon varsayımı |
| `body.bcsGain` | 10 | puan | Yapısal kütlenin ideale göre oransal sapması başına kondisyon puanı (+%20 → 5). | K-zayıf | MSD Veteriner El Kitabı: 1–5 göğüs kemiği ölçeği (3 ideal); obezite = ideal kilonun ≥ %20 üstü ve 5 üzerinden 4 kondisyon puanı. Modelin +%20 → 5 ve −%20 → 1 eşlemesi bundan daha sert bir varsayımdır; arama özeti |
| `body.bowlTurnFrom` | 0,2 | oran | Gövde yana dönükken (dönüşün kosinüsünün mutlak değeri) yandan uzanmanın başladığı pay. | V | simülasyon varsayımı |
| `body.bowlTurnFull` | 0,95 | oran | Gövde yana dönükken (dönüşün kosinüsünün mutlak değeri) yandan uzanmanın tam yapıldığı pay. | V | simülasyon varsayımı |
| `body.centreOverFeet` | 0,8 | oran | Gövde merkezinin ayakların üstünde tutulma payı: gövde eğildikçe merkezin öne kayan yolunun bu kadarı kalçalar geri alınarak karşılanır (çizimin placeBody hesabı ve çekirdeğin gaga zinciri aynı sayıyı kullanır); gözle seçildi. | V | simülasyon varsayımı |
| `body.fatRefFrac` | 0,07 | oran | İdeal kondisyonda depo yağının ideal kütleye oranı. | V | simülasyon varsayımı |
| `body.flareAngle` | 1,5 | rad | Konma frenlemesinde (bodyPitch = +0,9) gövde ekseninin yataydan yüksekliği; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.groundExtraHeight` | 0,035 | boy | Düz zeminde yürürken bacaklar tünektekinden daha düz: kalçalar bu kadar yüksekte; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.hipHeightCrouch` | 0,085 | boy | Tam çömelmiş kuşta kalçaların ayak tabanlarından yüksekliği; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.hipHeightTall` | 0,14 | boy | Dik duran kuşta kalçaların ayak tabanlarından yüksekliği; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.idealMassMaxG` | 520 | g | Bireysel ideal yapısal kütlenin üst sınırı. | V | simülasyon varsayımı |
| `body.idealMassMeanG` | 460 | g | Bireysel ideal yapısal kütlenin (yağsız doku + yağ dokusu) ortalaması. | V | simülasyon varsayımı |
| `body.idealMassMinG` | 410 | g | Bireysel ideal yapısal kütlenin alt sınırı. | V | simülasyon varsayımı |
| `body.idealMassSdG` | 25 | g | Bireysel ideal yapısal kütlenin standart sapması. | V | simülasyon varsayımı |
| `body.leanFloorFrac` | 0,82 | oran | Koruyucu taban: yağsız kütle hedefin bu oranının altına indirilmez (v1’de ölüm yok). 450 g bir kuşta taban ~345 g vücut kütlesine denk gelir; türün erişkin alt sınırı 340 g’dır. | V | simülasyon varsayımı |
| `body.leanRepletionTauDays` | 2 | gün | Yağsız kütlenin hedefe doğru yeniden yapılanma zaman sabiti. | V | simülasyon varsayımı |
| `body.leanWaterFrac` | 0,68 | oran | Yağsız dokunun referans su oranı; referans vücut suyu = oran × yağsız kütle. | V | simülasyon varsayımı |
| `body.levelFlightAngle` | 0,05 | rad | Düz uçuşta (bodyPitch = -0,6) gövde ekseninin yataydan yüksekliği; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.nearSolidsLen` | 1,5 | boy | Ayaklardan bu kadar boy içindeki katı nesneler gaganın değebileceği şeyler sayılır (uzanma yolunun çarpışma denetimi). | V | simülasyon varsayımı |
| `body.omega.beakOpen` | 40 | rad/s | Poz kanalı "Gaganın açılması": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.bodyPitch` | 16 | rad/s | Poz kanalı "Gövdenin eğimi": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.crouch` | 18 | rad/s | Poz kanalı "Çömelme": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.eyeClosed` | 30 | rad/s | Poz kanalı "Göz kapağı": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.fluff` | 6 | rad/s | Poz kanalı "Tüy kabartma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.foot` | 24 | rad/s | Poz kanalı "Ayağın kavrama, kaldırma ve uzanma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.headPitch` | 22 | rad/s | Poz kanalı "Başın aşağı-yukarı eğimi": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.headReach` | 22 | rad/s | Poz kanalı "Başın kendi tüylerine uzanması": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.headRoll` | 22 | rad/s | Poz kanalı "Başın yana yatışı": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.headTuck` | 7 | rad/s | Poz kanalı "Başı sırta gömme": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.headYaw` | 22 | rad/s | Poz kanalı "Başın sağa-sola dönüşü": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.lean` | 12 | rad/s | Poz kanalı "Öne/yana eğilme": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.legBack` | 14 | rad/s | Poz kanalı "Bacağı geriye uzatma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.legsForward` | 18 | rad/s | Poz kanalı "Bacakları öne alma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.tailFan` | 14 | rad/s | Poz kanalı "Kuyruğu yelpaze gibi açma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.tailLift` | 14 | rad/s | Poz kanalı "Kuyruğu kaldırma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.wingFlap` | 90 | rad/s | Poz kanalı "Kanat çırpma (uçuş dışı)": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.wingSide` | 22 | rad/s | Poz kanalı "Hangi kanadın açıldığı": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.omega.wingSpread` | 22 | rad/s | Poz kanalı "Kanat açma": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi. | V | simülasyon varsayımı |
| `body.proteinDepositMaxFrac` | 0,5 | oran | Emilen proteinin doku yapımına ayrılabilecek en büyük payı. | V | simülasyon varsayımı |
| `body.reach.beakLineDeg` | -57 | derece | Gaga kaptayken gözden gaga ucuna çizginin ufka açısı; başka bir şey istemediğinde tutulan değer (videolarda ortanca). | K-zayıf | YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı. |
| `body.reach.beakLineMaxDeg` | -42 | derece | Gözden gaga ucuna çizginin ufka açısının yukarı sınırı (videolarda görülen en yatık değer). | K-zayıf | YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı. |
| `body.reach.beakLineMinDeg` | -81 | derece | Gözden gaga ucuna çizginin ufka açısının aşağı sınırı (videolarda görülen en dik değer). | K-zayıf | YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı. |
| `body.reach.bendMaxRad` | 1,2 | rad | Aşağı uzanmada boynun karın yönüne bükülmesinin iki yöndeki sınırı; pratikte katlanma bandı daha önce sınırlar. | V | simülasyon varsayımı |
| `body.reach.bendShare1` | 0,5 | oran | Aşağı uzanmada boynun karın yönüne bükülmesinin ilk (dipteki) ekleme düşen payı: S en çok tabanda açılır. | V | simülasyon varsayımı |
| `body.reach.bendShare2` | 0,3 | oran | Aşağı uzanmada boynun karın yönüne bükülmesinin ikinci ekleme düşen payı. | V | simülasyon varsayımı |
| `body.reach.bendShare3` | 0,2 | oran | Aşağı uzanmada boynun karın yönüne bükülmesinin üçüncü (başa yakın) ekleme düşen payı. | V | simülasyon varsayımı |
| `body.reach.bodyMaxRad` | 1,35 | rad | Gagayı bir noktaya götüren çözücüde (solveBeak) gövde ekseninin en dik duruşu; kaynaksız sınır. | V | simülasyon varsayımı |
| `body.reach.bodyMinRad` | -0,75 | rad | Gagayı bir noktaya götüren çözücüde (solveBeak) gövde ekseninin en aşağı eğimi; kaynaksız sınır. | V | simülasyon varsayımı |
| `body.reach.curlMaxRad` | 2,4 | rad | Aynı çözücüde boynun üç ekleminin toplam bükülmesinin öne en çok değeri; kaynaksız sınır. | V | simülasyon varsayımı |
| `body.reach.curlMinRad` | -2,4 | rad | Aynı çözücüde boynun üç ekleminin toplam bükülmesinin geriye en çok değeri; kaynaksız sınır. | V | simülasyon varsayımı |
| `body.reach.foldMaxDeg` | 15 | derece | Uzanırken boynun gövdeye doğru katlanabileceği en çok açı, kuşun kendi duruşuna göre. | K-zayıf | YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı. |
| `body.reach.foldMinDeg` | -20 | derece | Uzanırken boynun gövdeden açılabileceği en çok açı, kuşun kendi duruşuna göre (videolarda boyun göğse katlanmıyor). | K-zayıf | YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı. |
| `body.reach.headPitch` | -1,1 | rad | Gaga ucu kaptayken başın eğimi (gaga aşağı, kaba doğru); çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.reach.lean` | 0,04 | boy | Tam uzanmada gövdenin ayakların üstünde kaba doğru öne kayması; kaynaksız, çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.reach.leanBody` | 0,75 | rad | Uzanacak nokta yokken tam eğilmede gövdenin bıraktığı eğim (dikten yaklaşık yataya); çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.reach.leanHeadFollows` | 0,5 | oran | Tam eğilmede başın gövde eğimini izleyen payı (kalanını yatay tutar); çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.reach.neckLeanStretch` | 0,35 | oran | Uzanacak nokta yokken tam eğilmede (yeme ya da su için) boynun dinlenme uzunluğuna göre uzaması; ölçülmedi, çizilen modelde başın göğsü aşması için seçildi. | V | simülasyon varsayımı |
| `body.reach.pullBeak` | 0,0001 | ağırlık | Aynı çözücüde göz-gaga çizgisinin tutulan açısına geri çekilmesinin ağırlığı; seçilmiş oran, kaynaksız. | V | simülasyon varsayımı |
| `body.reach.pullBend` | 0,0001 | ağırlık | Aynı çözücüde boyun bükülmesinin kuşun kendi duruşuna geri çekilmesinin ağırlığı; seçilmiş oran, kaynaksız. | V | simülasyon varsayımı |
| `body.reach.pullBody` | 0,0004 | ağırlık | Aşağı uzanma çözücüsünde gövde eğiminin kuşun kendi duruşuna geri çekilmesinin ağırlığı (kaçırılan mesafenin karesine karşı); oranlar seçildi: gövde en az kıpırdar. | V | simülasyon varsayımı |
| `body.reach.pullStretch` | 0,0002 | ağırlık | Aynı çözücüde boyun uzamasının dinlenme uzunluğuna geri çekilmesinin ağırlığı; seçilmiş oran, kaynaksız. | V | simülasyon varsayımı |
| `body.reach.stretchMax` | 0,3 | oran | Uzanırken boynun en çok uzaması, dinlenme uzunluğunun payı olarak (videolarda boy 1,03–1,30 katına çıktı). | K-zayıf | YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı. |
| `body.reachShapeOmega` | 24 | rad/s | Gaga uzanmasının şeklinin (gövde eğimi, boyun bükümü ve uzaması, baş açısı) çözülen şekli kritik sönümlü izleme hızı: şekil sıçramaz, hızı süreklidir (18 Aralık 2026, §170; önceden çizimde REACH_SHAPE_OMEGA, gözle seçildi). Elle, kaynaksız (V). | V | simülasyon varsayımı |
| `body.reachTurnRad` | 0,12 | rad | Konmuş kuş tüneğin ucundaki kaptan yer ya da içerken gövdesinin profilden izleyiciye dönük açısı: kap tüneğin düzleminde, gaga da onunla aynı düzlemde olmalı. Değer çizimle ortak tek sabitten gelir (core/world/bodyTurn.ts); gözle seçildi. | V | simülasyon varsayımı |
| `body.rearedTurnMax` | 0,6 | rad | Havada gövde dikleşince (kalkış, konma frenlemesi) gövdenin izleyiciye fazladan dönüşünün en büyüğü: tam profilde açık kanatlar ve kuyruk kenardan okunmazdı; gözle seçildi. | V | simülasyon varsayımı |
| `body.restBodyAngle` | 0,85 | rad | Gevşek konmuş duruşta gövde ekseninin yataydan yüksekliği (papağan dik oturur); çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toe.fistDist` | 1,25 | rad | Havada yumruk gibi kapanmış parmağın ikinci ekleminin bükülmesi; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toe.fistProx` | 1,05 | rad | Havada yumruk gibi kapanmış parmağın ilk ekleminin bükülmesi; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toe.flatDist` | 0,2 | rad | Düz zemine basan parmağın ikinci ekleminin bükülmesi; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toe.flatProx` | 0,04 | rad | Düz zemine basan parmağın ilk ekleminin bükülmesi; çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toe.openDist` | 0,05 | rad | Gevşek açık bir parmağın ikinci ekleminin bükülmesi (ayak havadayken); çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toe.openProx` | -0,12 | rad | Gevşek açık bir parmağın ilk ekleminin bükülmesi (ayak havadayken); çizimde gözle seçildi. | V | simülasyon varsayımı |
| `body.toeRadius` | 0,013 | boy | Parmakların kavradıkları şeyin çevresindeki yarıçapı: kalçaların ortası bu kadar yukarıda durur. | V | simülasyon varsayımı |
| `body.turnRestRadS` | 0,001 | rad/s | Gövdenin yönünü değiştirirken bundan yavaş dönen gövde durmuş sayılır (dönüşün sönümü burada sıfıra çekilir); kaynaksız eşik. | V | simülasyon varsayımı |
| `body.wing.handLag` | 0,6 | rad | Uçuşta kanat çırpışında elin vuruşunun kolun vuruşunun ne kadar gerisinde kaldığı (vuruşun açısı olarak); çizimde gözle seçildi. | V | simülasyon varsayımı |

## `cd` — cd

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `cd.an.w` | 1 | akım | Bu hücrelerden işitme sinirinin yüksek eşikli liflerine (irkilme hücrelerine sesi taşıyanlar) baskılayıcı sinaps ağırlığı: kuş kendi sesine irkilmez. | V | simülasyon varsayımı |
| `cd.cells` | 6 | adet | Kuş ses çıkarırken kendi sesini bastıran hücre sayısı. | V | simülasyon varsayımı |
| `cd.drive` | 3 | akım | Kuş ses çıkarırken bu hücrelere verilen akım. | V | simülasyon varsayımı |
| `cd.l.w` | 1 | akım | Bu hücrelerden işitsel ön işlem hücrelerine baskılayıcı sinaps ağırlığı. | V | simülasyon varsayımı |
| `cd.st.w` | 0 | akım | Bu hücrelerden irkilme hücrelerine baskılayıcı sinaps ağırlığı. 0: kendi sesinin bildirimi irkilmeyi değil, işitme sinirinin irkilmeye ses taşıyan liflerini bastırır (cd.an.w); görülen bir şey kuş ötse de irkiltir. | V | simülasyon varsayımı |
| `cd.tailS` | 0,4 | s | Kendi sesi bittikten sonra bastırmanın sürdüğü süre (oda yankısı). | V | simülasyon varsayımı |

## `cloaca` — Kloaka

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `cloaca.faecalWaterFrac` | 0,72 | oran | Normal su durumunda dışkı kısmının su oranı. | V | simülasyon varsayımı |
| `cloaca.faecalWaterFracDry` | 0,68 | oran | Susuz kalmış kuşta dışkı kısmının su oranı (su tasarrufu). Susuzlukta kloaka ve kalın bağırsakta daha fazla su geri emildiği yönü desteklenir, büyüklüğü varsayımdır; geri akış hızının susuzlukla arttığı desteklenmez ve modellenmez. | V | simülasyon varsayımı |
| `cloaca.faecalWaterFracWet` | 0,82 | oran | Fazla sulu veya stresli kuşta dışkı kısmının su oranı. | V | simülasyon varsayımı |
| `cloaca.waterHalfLifeMin` | 20 | dk | Kloakada dışkıya bağlı olmayan fazla suyun geri emilim yarı ömrü. | V | simülasyon varsayımı |

## `co` — co

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `co.gain` | 2 | çarpan | Renk karşıtlığının retina akımına çevrilirken çarpıldığı değer: kamera renkleri soluk verir, bir yüzün kırmızı-yeşil farkı doğal logaritmada 0,1–0,3 dolayındadır. | V | simülasyon varsayımı |

## `curiosity` — Merak dürtüsü

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `curiosity.riseTauMin` | 90 | dk | Uyanıkken merak dürtüsünün 1’e yaklaşma zaman sabiti. | V | simülasyon varsayımı |

## `cx` — cx

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `cx.tauMs` | 15 | ms | Karmaşık (yer toleranslı) kenar hücresinin zar zaman sabiti. | V | simülasyon varsayımı |
| `cx.wc.w` | 3 | akım | Merkezdeki bir kenar hücresinden aynı yönelimli karmaşık hücreye sinaps ağırlığı. Her karmaşık hücre yan yana 2 x 2 yerin, iki kutbun da aynı yönelimli kenar hücrelerini toplar: kenar biraz kaysa ya da aydınlık ve karanlık yanı yer değiştirse de aynı hücre ateşler. Memelilerde karmaşık hücreler (Hubel ve Wiesel 1962); kuşun görme wulst'ünde yönelim seçici hücreler var (Pettigrew ve Konishi 1976). Bu hücrelerin hiçbiri kuşun davranışına giden bir hücreye bağlanmaz. | V | simülasyon varsayımı |

## `da` — da

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `da.learnRate` | 0,002 | 1/güncelleme | Dopamin düzeyinin birim değeri ve birlikte etkinlik izi başına uyarılma yolundaki sinapsların ağırlık değişimi: iyi bir sonuçtan (yem, su) hemen önce duyulan ses ya da görülen şey dikkat çekici olmayı öğrenir, beklenen bir şey gelmeyince zayıflar. | V | simülasyon varsayımı |
| `da.max` | 3 | oran | Duyu devresine ulaşan dopamin düzeyinin üst sınırı (ödül hücrelerinin dinlenme ateşlemesine göre en çok kaç kat fazla). | V | simülasyon varsayımı |
| `da.tauMs` | 1000 | ms | Karar devresinin ödül hücrelerinden duyu devresine ulaşan dopamin düzeyinin sönme zaman sabiti (bir sonucun ardından öğrenmenin sürdüğü süre). | V | simülasyon varsayımı |

## `dec` — dec

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `dec.arousalGain` | 2 | akım | Uyarılma hücrelerine, işitme devresinin uyarılma düzeyinin eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.arousedEveryS` | 1 | s | Uyuyan kuşta, uyarılma hücreleri ateşlerken devrenin sorulma aralığı (sayısal; uyarılma birkaç saniyede söner). | V | simülasyon varsayımı |
| `dec.asleepEveryS` | 60 | s | Uyuyan kuşta devrenin sorulma aralığı (uyanma kararı bu sıklıkta verilir). | V | simülasyon varsayımı |
| `dec.channelCells` | 6 | adet | Her eylem kanalındaki hücre sayısı. | V | simülasyon varsayımı |
| `dec.channelRestCurrent` | 0,6 | akım | Eylem kanalı hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `dec.channelSpread` | 0,04 | akım | Eylem kanalı hücreleri arasındaki bireysel eşik farkı (±). | V | simülasyon varsayımı |
| `dec.channelTauMs` | 12 | ms | Eylem kanalı hücresinin zar zaman sabiti. | V | simülasyon varsayımı |
| `dec.crossCurrent` | 0,05 | akım | Bu zayıf bağların, algı tam etkinken ilettiği akım. | V | simülasyon varsayımı |
| `dec.crossP` | 0,05 | olasılık | Bir algı hücresinin, doğuştan bağlı olmadığı bir eylem hücresine zayıf bağ kurma olasılığı. | V | simülasyon varsayımı |
| `dec.curiosityAt` | 0,15 | 0..1 | Merak hücrelerinin ateşlemeye başladığı merak düzeyi. | V | simülasyon varsayımı |
| `dec.curiosityGain` | 3 | akım | Merak hücrelerine, merakın eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.daCells` | 4 | adet | Ödül hücresi sayısı. | V | simülasyon varsayımı |
| `dec.daTonicCurrent` | 1,15 | akım | Ödül hücrelerinin dinlenim boşalımını veren akım. | V | simülasyon varsayımı |
| `dec.darkAt` | 0,25 | 0..1 | Karanlık hücrelerinin ateşlemeye başladığı karanlık düzeyi. | V | simülasyon varsayımı |
| `dec.darkGain` | 3 | akım | Karanlık hücrelerine, karanlığın eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.driftDays` | 10 | gün | Öğrenen sinapsın doğuştan ağırlığına geri dönme zaman sabiti. | V | simülasyon varsayımı |
| `dec.episodeMs` | 60 | ms | Bir karar anının süresi: devre her soruda bu kadar yaşar. | V | simülasyon varsayımı |
| `dec.everyS` | 6 | s | Bir eylem sürerken devrenin sorulma aralığı (eylem bittiğinde hemen sorulur). | V | simülasyon varsayımı |
| `dec.expect.driftDays` | 10 | gün | Öğrenilmiş ödül beklentisinin, ödül gelmedikçe sıfıra dönme zaman sabiti. | V | simülasyon varsayımı |
| `dec.expect.learnRate` | 0,0001 | 1/güncelleme | Beklenti öğrenme hızı: eylem kanalından sürpriz hücrelerine giden baskılayıcı temasların, sürpriz sinyalinin ve birlikte etkinlik izinin birim değeri başına değişimi. | V | simülasyon varsayımı |
| `dec.expect.max` | 3 | akım | Bir eylem kanalının öğrenilmiş beklentisinin sürpriz hücrelerinden en çok çekebileceği akımın ölçeği (tam etkin bir duyu grubu kadar akım biriminde, sinaps başına üst sınır). | V | simülasyon varsayımı |
| `dec.fatigueAt` | 0,5 | 0..1 | Yorgunluk hücrelerinin ateşlemeye başladığı kas yorgunluğu. | V | simülasyon varsayımı |
| `dec.fullAt` | 0,88 | 0..1 | Kursak gerginliği hücrelerinin ateşlemeye başladığı tokluk düzeyi (kursak dolmaya yaklaşmıştır). | V | simülasyon varsayımı |
| `dec.fullSpikes` | 30 | ateşleme | Bir kanalın tam ateşleme sayılan düzeyi (yalnız görünüm için ölçek). | V | simülasyon varsayımı |
| `dec.hungerGain` | 4 | akım | Açlık hücrelerine, açlığın eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.illAt` | 0,15 | 0..1 | Halsizlik hücrelerinin ateşlemeye başladığı halsizlik düzeyi. | V | simülasyon varsayımı |
| `dec.illGain` | 1 | akım | Halsizlik hücrelerine, halsizliğin eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.inhCells` | 6 | adet | Eylem kanallarını yarıştıran baskılayıcı hücre sayısı. | V | simülasyon varsayımı |
| `dec.learnMaxGain` | 1,3 | çarpan | Bir sinapsın doğuştan ağırlığının en fazla kaç katına çıkabileceği. | V | simülasyon varsayımı |
| `dec.learnMinGain` | 0,85 | çarpan | Bir sinapsın doğuştan ağırlığının en az kaç katına inebileceği (doğuştan dürtü tümüyle sönmez). | V | simülasyon varsayımı |
| `dec.learnRate` | 0,00002 | akım | Öğrenme hızı: ödül sinyalinin ve birlikte etkinlik izinin birim değeri başına ağırlık değişimi. | V | simülasyon varsayımı |
| `dec.marginSpikes` | 4 | ateşleme | Süren eylemi kesmek için kazanan kanalın ikinciden en az bu kadar fazla ateşlemesi gerekir. | V | simülasyon varsayımı |
| `dec.minSpikes` | 6 | ateşleme | Bir kanalın seçilmiş sayılması için gereken en az ateşleme. | V | simülasyon varsayımı |
| `dec.need.cellGain` | 0,5 | akım | Açlık nöronlarına (arkuat, ARC) ve susuzluk nöronlarına (subfornikal organ, SFO) ihtiyacın kuşun ayar noktasını (eat.startHunger, drink.startThirst) aşan birimi başına verilen akım; ayar noktasında en uyarılabilir hücre tam eşikte, altında hepsi sessiz (17 Aralık; önce ihtiyaç 0 iken eşikteydi ve suyu gören kuş susuzluk 0,06–0,22 iken içiyordu). Bu nöronların kararlı ateşleme oranı (tam ateşlemenin payı) "yem (su) görülüyor" hücrelerinin kazancıdır. Değer 16 Aralık akşamı oranın 0–0,5 ihtiyaç aralığında ihtiyacın kendisine yakın çıkacağı biçimde seçildi; ayar noktası eklenince değişmedi; varsayım. SFO susuzluk hücreleri hipertonik tuzla doza bağlı etkinleşir (Zimmerman ve ark. 2016, Nature 537:680); ayar noktasının altında sessizlikleri varsayım. Kalıp kaynaklı: farede açlık, AgRP nöronları üzerinden insular korteksin besin ipucu yanıtlarını açar (Livneh ve ark. 2017, Nature 546:611); kuşta aynısı varsayım. | V | simülasyon varsayımı |
| `dec.nogo.learnRate` | 0,01 | 1/güncelleme | Boş kabı hatırlayan hücrelerden yeme (içme) kanalına giden baskılayıcı sinapsların öğrenme hızı: kuş kabı boş hatırlarken orada bir şey bulamayınca sürpriz hücreleri susar ve bu sinapslar büyür; yem (su) bulununca doğuştan ağırlıklarına döner (17 Aralık). Değer, kuşun kuru kaba bir iki kez dalıp bırakacağı biçimde seçildi; gerçek jakoda ölçülmüş bir oran değil, varsayım. | V | simülasyon varsayımı |
| `dec.noise` | 0,07 | akım | Orta dürtüsellikteki bir kuşta her kanala gelen yavaş arka plan girdisinin standart sapması (seçimin kendiliğindenliği). | V | simülasyon varsayımı |
| `dec.noiseCalm` | 0,5 | oran | En az dürtüsel kuşta bu arka plan dalgalanmasının orta değere oranı (en dürtüselde 2 eksi bu). | V | simülasyon varsayımı |
| `dec.noiseTauS` | 20 | s | Arka plan girdisinin dalgalanma zaman sabiti. | V | simülasyon varsayımı |
| `dec.ongoing.explore` | 0,5 | akım | Sürmekte olan keşfin kendi kanalına verdiği akım. | V | simülasyon varsayımı |
| `dec.ongoing.need` | 1 | akım | Sürmekte olan yeme ya da içmenin (kaba gidiş dahil) kendi kanalına verdiği akım. | V | simülasyon varsayımı |
| `dec.ongoing.other` | 0,3 | akım | Sürmekte olan izleme, dinlenme ya da tüy bakımının kendi kanalına verdiği akım. | V | simülasyon varsayımı |
| `dec.ongoing.sleep` | 2 | akım | Sürmekte olan uykunun kendi kanalına verdiği akım (uyku kendini sürdürür; halsiz bir kuşun dinlenme isteği karanlıkta uykuyu bölemeyecek kadar güçlüdür). | V | simülasyon varsayımı |
| `dec.plumageAt` | 0,1 | 0..1 | Tüy rahatsızlığı hücrelerinin ateşlemeye başladığı düzey (1 eksi tüy bakımı). | V | simülasyon varsayımı |
| `dec.plumageGain` | 2 | akım | Tüy rahatsızlığı hücrelerine, rahatsızlığın eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.quenchFrom` | 0,035 | 0..1 | Susuzluk bu düzeyin altına inince "susuzluk dindi" hücreleri ateşlemeye başlar (yeterince su yutulmuştur). | V | simülasyon varsayımı |
| `dec.readFromMs` | 10 | ms | Karar anının başında sayılmayan süre. | V | simülasyon varsayımı |
| `dec.satietyGain` | 5 | akım | Tokluk hücrelerine, tokluğun eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.senseCells` | 6 | adet | Her beden sinyalini algılayan hücre grubundaki hücre sayısı. | V | simülasyon varsayımı |
| `dec.senseMaxCurrent` | 1,8 | akım | Bir algı hücresine verilebilecek en yüksek akım (alıcının doygunluğu). | V | simülasyon varsayımı |
| `dec.senseSpread` | 0,1 | akım | Algı hücreleri arasındaki bireysel eşik farkı (±); grubun ateşlemesini sinyalle kademeli yapar. | V | simülasyon varsayımı |
| `dec.senseTauMs` | 10 | ms | Algı hücresinin zar zaman sabiti. | V | simülasyon varsayımı |
| `dec.sightGain` | 2 | akım | "Yem (su) görülüyor" hücrelerine, kapta tam görülen yem (su) için verilen akım, ihtiyaç nöronları (ARC, SFO) tam ateşlerken (world/sight.ts bowlsSeen). Bu nöronların salgıladığı düzenleyici hücrelerin kazancını ayarlar (16 Aralık akşamdan beri; önce kod görmeyi açlıkla çarpıyordu): ihtiyaç kuşun ayar noktasının altındayken görmek onlara hiç akım vermez, ihtiyaç arttıkça görülen yemin etkisi düzgünce artar. Neden: tok hayvanda yiyecek ipucunun etkisi bastırılır, ipucunun gücü iç duruma bağlıdır (hipotalamusun duyusal yanıtı kazançla ayarlaması). Değer, bu hücrelerin 16 Aralık sabahki (çarpımsız) kazancıyla aynı; varsayım. | V | simülasyon varsayımı |
| `dec.sleepGain` | 8 | akım | Uyku baskısı hücrelerine, uyku eğiliminin eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.stressAt` | 0,3 | 0..1 | Stres hücrelerinin ateşlemeye başladığı stres düzeyi. | V | simülasyon varsayımı |
| `dec.stressGain` | 2 | akım | Stres hücrelerine, stresin eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.thirstGain` | 12 | akım | Susuzluk hücrelerine, susuzluğun eşiği aştığı birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.tirePerS` | 0,0004 | akım/s | Eylemi süren kanalın hücrelerinde saniyede biriken yavaş uyum akımı (hep aynı işi yapmaktan bıkma). | V | simülasyon varsayımı |
| `dec.tireTauMin` | 20 | dk | Bu yavaş uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `dec.tonic.idle` | 0,53 | akım | Çevreyi izleme kanalının sürekli akımı (yapacak başka şey yokken kuş etrafına bakar). | V | simülasyon varsayımı |
| `dec.tonic.preen` | 0,33 | akım | Tüy bakımı kanalının sürekli akımı. | V | simülasyon varsayımı |
| `dec.tonic.rest` | 0,41 | akım | Dinlenme kanalının sürekli akımı. | V | simülasyon varsayımı |
| `dec.w.arousal.idle` | 0,6 | akım | Uyarılma tam etkinken çevreyi izleme kanalına ilettiği akım (tetikte kalma). | V | simülasyon varsayımı |
| `dec.w.arousal.sleep` | 6,5 | akım | Uyarılma tam etkinken uyku kanalından çektiği akım: sesin uyandırdığı uyarılma çekirdeği uykuyu tutan hücreleri susturur. Memelide locus coeruleus uyarılınca hayvan saniyeler içinde uyanır ve sesle uyanma olasılığı artar (Carter ve ark. 2010, Hayat ve ark. 2020: yalnız arama özetinde görüldü, okunmadı). Kuşta okunmuş sayı yok; değer varsayım (V). | V | simülasyon varsayımı |
| `dec.w.curiosity.explore` | 0,9 | akım | Merak tam etkinken keşif kanalına ilettiği akım (keşfetme ve cesaret özellikleriyle çarpılır). | V | simülasyon varsayımı |
| `dec.w.dark.drink` | 2,5 | akım | Karanlık tam etkinken içme kanalından çektiği akım. | V | simülasyon varsayımı |
| `dec.w.dark.eat` | 2,5 | akım | Karanlık tam etkinken yeme kanalından çektiği akım (kuş karanlıkta yem aramaz). | V | simülasyon varsayımı |
| `dec.w.dark.explore` | 2 | akım | Karanlık tam etkinken keşif kanalından çektiği akım. | V | simülasyon varsayımı |
| `dec.w.dark.rest` | 0,5 | akım | Karanlık tam etkinken dinlenme kanalına ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.dark.sleep` | 1 | akım | Karanlık tam etkinken uyku kanalına ilettiği akım (karanlık uykuyu sürdürür). | V | simülasyon varsayımı |
| `dec.w.fatigue.explore` | 2 | akım | Kas yorgunluğu tam etkinken keşif kanalından çektiği akım. | V | simülasyon varsayımı |
| `dec.w.fatigue.rest` | 0,8 | akım | Kas yorgunluğu tam etkinken dinlenme kanalına ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.fromInh` | 0,15 | akım | Baskılayıcı hücreden eylem hücresine sinaps ağırlığı (kanallar arası yarış). | V | simülasyon varsayımı |
| `dec.w.full.eat` | 4 | akım | Kursak gerginliği tam etkinken yeme kanalından çektiği akım: öğünü bitiren sinyal. | V | simülasyon varsayımı |
| `dec.w.hunger.eat` | 2,4 | akım | Açlık tam etkinken yeme kanalına ilettiği akım (yem isteği özelliğiyle çarpılır). | V | simülasyon varsayımı |
| `dec.w.ill.explore` | 0,5 | akım | Halsizlik tam etkinken keşif kanalından çektiği akım. | V | simülasyon varsayımı |
| `dec.w.ill.preen` | 0,6 | akım | Halsizlik tam etkinken tüy bakımı kanalından çektiği akım. | V | simülasyon varsayımı |
| `dec.w.ill.rest` | 1,1 | akım | Halsizlik tam etkinken dinlenme kanalına ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.ill.sleep` | 1,1 | akım | Halsizlik tam etkinken uyku kanalına ilettiği akım (sonradan eklendi, öğrenmez): hasta hayvan daha çok uyur. Memelide IL-1 ve TNF NREM uykusunu artırır (Imeri ve Opp 2009); LPS verilen karatavuk akşam etkinliği erken bırakır (Lennon ve ark. 2023); iltihaplı tavukta gündüz yavaş dalga uykusu artar (Putyora ve ark. 2023). Değer kaynakta yok, varsayım (V). | V | simülasyon varsayımı |
| `dec.w.missing` | 4 | akım | Kabı boş bulmuş olmanın ilgili kanaldan çektiği akım. | V | simülasyon varsayımı |
| `dec.w.need.da` | 1,2 | akım | Tam açlık (susuzluk), tat sırasında ödül hücrelerine eklenen akım: ihtiyaç ne kadar büyükse tat o kadar değerlidir. | V | simülasyon varsayımı |
| `dec.w.omission.da` | 3 | akım | Beklenen tadın gelmemesinin ödül hücrelerinden çektiği akım (boşalım durur). | V | simülasyon varsayımı |
| `dec.w.place.explore` | 0,1 | akım | Yer devresinin, kuşun bulunduğu alanın hücreleri tam ateşlerken keşif kanalına ilettiği akım: gidilecek yer hala cevap veriyorsa kanal bu akımı alır, yıpranmış bir yerde yitirir. Varsayım (V), ölçümdeki (bölüm 208) değer ile aynı; K3 için yeniden aranmadı (23 Aralık 2026). | V | simülasyon varsayımı |
| `dec.w.plumage.preen` | 0,32 | akım | Tüy rahatsızlığı tam etkinken tüy bakımı kanalına ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.quench.drink` | 3 | akım | "Susuzluk dindi" hücreleri tam etkinken içme kanalından çektiği akım: içmeyi bitiren sinyal. | V | simülasyon varsayımı |
| `dec.w.satiety.eat` | 3 | akım | Tokluk tam etkinken yeme kanalından çektiği akım (baskılama). | V | simülasyon varsayımı |
| `dec.w.satiety.preen` | 0,15 | akım | Tokluk tam etkinken tüy bakımı kanalına ilettiği akım (yemekten sonra bakım). | V | simülasyon varsayımı |
| `dec.w.self` | 0,1 | akım | Aynı kanalın hücreleri arasındaki sinaps ağırlığı (kanal kendini güçlendirir). | V | simülasyon varsayımı |
| `dec.w.sight.drink` | 0,35 | akım | Kapta görülen su tam görülürken "su görülüyor" hücrelerinin içme kanalına ilettiği akım. Bu hücrelerin görmeye duyarlılığını susuzluk nöronları (SFO) ayarlar. Öğrenen bir bağ. Yeme bağıyla aynı değer (dec.w.sight.eat). Varsayım, kaynak yok. | V | simülasyon varsayımı |
| `dec.w.sight.eat` | 0,35 | akım | Kapta görülen yem tam görülürken "yem görülüyor" hücrelerinin yeme kanalına ilettiği akım (kabın kimin olduğuna bakılmaz). Bu hücrelerin görmeye duyarlılığını açlık nöronları (ARC) ayarlar (dec.sightGain, dec.need.cellGain): görülen yemin etkisi ihtiyaçla sürekli ölçeklenir. Öğrenen bir bağ: tat ödülüyle büyür (yaşayan kuşta ilk günde doğuştanın yaklaşık 1,28 katına), boşa çıkınca küçülür. Doğuştan bağın gücü varsayım: papağanlarda yeme yönelik doğuştan bir yönelimin ölçüsünü bulamadım. Ölçüldü (16 Aralık 2026 akşam, 12 beyin x 25 an, tokluk 0,2; yem görülmüyor / görülüyor): açlık 0,1–0,18'de 0 / 0; 0,2'de %0,7 / %12; 0,22'de %40 / %82; 0,25'te %99,7 / %100; 0,3'te %100 / %100. Eğri dik: dikliği yeme kanalının kendi kararından (açlık hücreleri) gelir; görme hücrelerinin ateşi açlıkla düzgün artar ama 0,18'in altında kanalı tek başına kazandıramaz. Görme tek başına ateşletirken (çarpım yokken) tok kuş günde 9–14 kez eşiğin altında yemeye başlıyor, 14 günde 12–16 g alıyordu; çarpımla günde 29,5 g, 14 günde +2,8 g. | V | simülasyon varsayımı |
| `dec.w.sleep.sleep` | 3,6 | akım | Uyku baskısı tam etkinken uyku kanalına ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.stress.explore` | 1 | akım | Stres tam etkinken keşif kanalından çektiği akım. | V | simülasyon varsayımı |
| `dec.w.stress.idle` | 2 | akım | Gerilim hücreleri tam etkinken çevreyi izleme kanalına ilettiği akım: korkmuş kuş çevresini kollar (sonradan eklendi, öğrenmez). | V | simülasyon varsayımı |
| `dec.w.stress.sleep` | 5 | akım | Gerilim hücreleri tam etkinken uyku kanalından çektiği akım: korkmuş kuş, gerilimi inene dek uyuyamaz. | V | simülasyon varsayımı |
| `dec.w.taste.da` | 0,5 | akım | Tat, tam etkinken ödül hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.taste.eat` | 3,3 | akım | Az önce yutulan lokmanın tadının yeme kanalına ilettiği akım (iştah yedikçe açılır): öğünü sürdüren sinyal. | V | simülasyon varsayımı |
| `dec.w.thirst.drink` | 2,8 | akım | Susuzluk tam etkinken içme kanalına ilettiği akım. | V | simülasyon varsayımı |
| `dec.w.toInh` | 0,4 | akım | Eylem hücresinden baskılayıcı hücreye sinaps ağırlığı. | V | simülasyon varsayımı |
| `dec.w.wake.sleep` | 3 | akım | Uyanıklık hücreleri tam etkinken uyku kanalından çektiği akım: kuşu uyandıran sinyal. | V | simülasyon varsayımı |
| `dec.w.wary` | 0,6 | akım | Tam ateşleyen çekinme hücrelerinin yeme ve içme kanallarına verdiği baskılayıcı akım: yanında yeni bir şey olan kaba gelen kuş hemen yemez. Varsayım (V); yön ölçütüyle denetlenir (BIYOLOJIK-KAYNAKLAR §15.2). | V | simülasyon varsayımı |
| `dec.wakeGain` | 3 | akım | Uyanıklık hücrelerine, uyku eğiliminin uyanma düzeyinin altına indiği birim başına verilen akım. | V | simülasyon varsayımı |
| `dec.waryGain` | 2 | akım | Çekinme hücrelerine (YNK, 16 Aralık 2026) yer devresinin amigdala benzeri hücrelerinin kuşun çevresindeki ateşleme payının birimi başına giden akım; tam ateşlemede hücreler tam akım alır. Varsayım (V). | V | simülasyon varsayımı |
| `dec.wiringJitter` | 0,2 | oran | Doğuştan sinaps ağırlıklarının sinapstan sinapsa rastgele yayılımı (±). | V | simülasyon varsayımı |

## `dev` — Gelişim (12 aydan sonra)

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `dev.leanDeficitAt12mo` | 0,025 | oran | 12 aylık kuşta yağsız kütlenin erişkin değere göre eksiği. | V | simülasyon varsayımı |
| `dev.leanGrowthTauDays` | 60 | gün | 12 aydan sonra yağsız kütle hedefinin erişkin değere yaklaşma zaman sabiti. | V | simülasyon varsayımı |
| `dev.startAgeDays` | 365 | gün | Kuşun yaşama başladığı yaş (12 ay). | V | simülasyon varsayımı |

## `diet` — Diyet kalitesi

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `diet.fattyMaxShare` | 0,15 | oran | 7 günlük alımda tohum + kuruyemiş + ödül payının üst sınırı. | K-zayıf | VCA jako besleme rehberi: pelet %75–80, sebze %20–25, meyve ≤ %10, tohum çok az; kaynakların çoğu %60–80 pelet der. Hepsi uzman önerisidir, besleme denemesi yoktur; payların ağırlık mı hacim mi olduğu belirtilmez (model ağırlık kullanır). Arama özetleri |
| `diet.fruitMaxShare` | 0,15 | oran | 7 günlük alımda meyve payının üst sınırı. | K-zayıf | VCA jako besleme rehberi: pelet %75–80, sebze %20–25, meyve ≤ %10, tohum çok az; kaynakların çoğu %60–80 pelet der. Hepsi uzman önerisidir, besleme denemesi yoktur; payların ağırlık mı hacim mi olduğu belirtilmez (model ağırlık kullanır). Arama özetleri |
| `diet.historyDays` | 7 | gün | Diyet kalitesi için tutulan günlük alım geçmişinin uzunluğu. | V | simülasyon varsayımı |
| `diet.minWindowG` | 20 | g | 7 günlük alım bundan azsa diyet kalitesi değerlendirilmez (beslenme göstergesi devrededir). | V | simülasyon varsayımı |
| `diet.pelletMinShare` | 0,5 | oran | 7 günlük alımda peletin bu oranın altında kalması diyet kalitesini düşürür. | K-zayıf | VCA jako besleme rehberi: pelet %75–80, sebze %20–25, meyve ≤ %10, tohum çok az; kaynakların çoğu %60–80 pelet der. Hepsi uzman önerisidir, besleme denemesi yoktur; payların ağırlık mı hacim mi olduğu belirtilmez (model ağırlık kullanır). Arama özetleri |
| `diet.penaltyGain` | 2 | çarpan | Pay sınırlarının aşılmasının diyet kalitesine etkisinin eğimi. | V | simülasyon varsayımı |

## `dm` — dm

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `dm.adaptInc` | 0,15 | akım | Çağrı üreteci hücresinin her ateşlemede biriken uyum akımı (çağrıdan sonra susma). | V | simülasyon varsayımı |
| `dm.adaptTauMs` | 10000 | ms | Çağrı üretecinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `dm.burstTauMs` | 100 | ms | Çağrı patlamasının ölçüldüğü pencere. | V | simülasyon varsayımı |
| `dm.callAt` | 6 | ateşleme | Pencere içinde bu kadar ateşleme iletişim çağrısını başlatır. | V | simülasyon varsayımı |
| `dm.cells` | 12 | adet | Çağrı üreteci hücre sayısı. | V | simülasyon varsayımı |
| `dm.dm.p` | 0,5 | olasılık | Çağrı üreteci hücrelerinin birbirine bağlanma olasılığı. | V | simülasyon varsayımı |
| `dm.dm.w` | 0,8 | akım | Çağrı üreteci hücreleri arasındaki sinaps ağırlığı (patlamayı eşzamanlar). | V | simülasyon varsayımı |
| `dm.noise` | 0,45 | akım | Çağrı üreteci hücrelerindeki akım gürültüsünün standart sapması (kendiliğindenlik). | V | simülasyon varsayımı |

## `drink` — İçme davranışı

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `drink.sipMl` | 0,15 | mL | Bir yudumda alınan su. | V | simülasyon varsayımı |
| `drink.sipPeriodS` | 1,5 | s | Test yardımcısındaki (tests/helpers/scriptedBird.ts) elle yürütülen kuşun bir yudumunun süresi. Simüle edilen kuşun yudumu bu sayıdan değil, motor devreden çıkar (neuro/motor.ts). | V | simülasyon varsayımı |
| `drink.startThirst` | 0,3 | 0..1 | Susuzluk bu düzeyi aşınca susuzluk hücreleri ateşlemeye başlar: kuş su içmeye gitmek ister. | V | simülasyon varsayımı |
| `drink.stopThirst` | 0,02 | 0..1 | "Susuzluk dindi" hücrelerinin tam ateşlediği düzey; içme buraya varmadan ya da varınca, içme kanalı susunca biter. | V | simülasyon varsayımı |

## `ear` — ear

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ear.bands` | 24 | adet | Kulağın sesi ayırdığı frekans bandı sayısı (logaritmik aralıklı). | V | simülasyon varsayımı |
| `ear.highHz` | 8000 | Hz | En tiz bandın üst sınırı. | V | simülasyon varsayımı |
| `ear.lowHz` | 100 | Hz | En pes bandın alt sınırı. | V | simülasyon varsayımı |

## `eat` — Yeme davranışı

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `eat.interBitePauseS` | 18 | s | Test yardımcısındaki (tests/helpers/scriptedBird.ts) elle yürütülen kuşun lokmalar arası duraklaması. Simüle edilen kuşun duraklaması bu sayıdan değil, motor devreden çıkar (neuro/motor.ts: yutulan lokmanın duyu hücreleri komutu baskılar; ortalaması bu sayıya göre ayarlandı). | V | simülasyon varsayımı |
| `eat.mealGapMin` | 5 | dk | Lokmalar arasında bu süreden uzun ara yeni öğün sayılır. | V | simülasyon varsayımı |
| `eat.resumeSatiety` | 0,4 | 0..1 | Tokluk bu düzeyin üstündeyken yeni öğüne başlanmaz. | V | simülasyon varsayımı |
| `eat.satietyCropFrac` | 0,22 | oran | Tokluğun 1 olduğu kursak doluluğu (kursak kapasitesine oranla). | V | simülasyon varsayımı |
| `eat.startHunger` | 0,19 | 0..1 | Açlık bu düzeyi aşınca kuş yemeye gitmek ister. | V | simülasyon varsayımı |
| `eat.stopSatiety` | 0,95 | 0..1 | Kursak gerginliği hücrelerinin tam ateşlediği tokluk düzeyi; öğün bu düzeye varmadan ya da varınca, yeme kanalı susunca biter. | V | simülasyon varsayımı |

## `ek` — ek

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ek.cells` | 8 | adet | Baş hareketinin kopyası hücrelerinin sayısı (EK). Model varsayımı. | V | simülasyon varsayımı |
| `ek.drive` | 3 | akım | Baş hareket ederken kopya hücrelerine giden akım (eşik 1). Model varsayımı. | V | simülasyon varsayımı |
| `ek.eki.w` | 0,133 | akım | Kopya hücresinden tutan hücreye yavaş sinaps ağırlığı (nx.slowTauMs ile söner). Tutan hücreler başın durmasından sonra da ateşler. Değer, tek görüntülük (0,1 s) bir sıçramadan sonra yaklaşık 340 ms ateşlemeleri içindir: güvercinde göz sakkadının kopyasıyla gelen ketlenme 348 ± 50 ms sürüyor (Yang, Cao, Yang ve Wang 2008, Nat Neurosci 11:595). Değer bu kaynaktan ayarlandı; düzenek varsayım. | V | simülasyon varsayımı |
| `ek.thr` | 0,417 | nişan/s | Foveanın bundan hızlı kaydığı görüntülerde kopya hücreleri akım alır. Nişan birimi görüntünün yarısıdır: göz ekseni görüntüyü -1 ve 1'de kenarından keser. Değer, foveanın bir ince karesinin (0,0417 birim) bir görüntü süresinde (0,1 s) kaymasıdır: bundan yavaşı foveada bir kare bile kaydırmaz. Model varsayımı. | V | simülasyon varsayımı |

## `ekg` — ekg

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ekg.cells` | 8 | adet | Baş hareketinin kopyasını öğrenme kapısı için tutan baskılayıcı hücrelerin sayısı (EKG, T3a). Model varsayımı. | V | simülasyon varsayımı |
| `ekg.fn.w` | 2 | akım | Kapıyı tutan hücrelerden kapı hücrelerine baskılayıcı sinaps ağırlığı: başın kendi dönüşünün foveada yaptığı değişim öğrenme kapısını açmasın. Ketlenmenin tam olması kaynaksız; değer Juli'nin yolunun bantta kullanılmayan bir kesitinde (60.–70. dakika) kapı hücrelerinin en az ateşlediği değer. Model varsayımı. | V | simülasyon varsayımı |

## `eki` — eki

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `eki.cells` | 8 | adet | Kopyayı tutan baskılayıcı hücrelerin sayısı (EKI). Model varsayımı. | V | simülasyon varsayımı |
| `eki.fm.w` | 0,25 | akım | Tutan hücreden foveanın hareket hücrelerine (FM) baskılayıcı sinaps ağırlığı; amacı ve kaynağı eki.fx.w gibi. Değer bu kaynaktan ayarlandı; düzenek varsayım. | V | simülasyon varsayımı |
| `eki.fx.w` | 0,03 | akım | Tutan hücreden renk karelerinin değişim hücrelerine (FX) baskılayıcı sinaps ağırlığı. Değer, hareketten sonraki 0–340 ms'de foveaya verilen bir sınama uyaranına bu hücrelerin yanıtının yaklaşık yarıya inmesi içindir: güvercinde ketlenme %52 ± 15 (Yang ve ark. 2008). Değişim hücreleri hareket hücrelerinden çok daha az ketlemeyle susar; ağırlıklar bu yüzden ayrı. Değer bu kaynaktan ayarlandı; düzenek varsayım. | V | simülasyon varsayımı |

## `ekk` — ekk

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ekk.cells` | 8 | adet | Foveanın her kımıldamasının kopyası hücrelerinin sayısı (EKK, T3a): ek.thr'den yavaşı dahil, akımı ek.drive. Model varsayımı. | V | simülasyon varsayımı |
| `ekk.ekg.w` | 200 | akım | Her kımıldamanın kopyası hücresinden (EKK) kapıyı tutan hücreye yavaş sinaps ağırlığı (nx.slowTauMs ile söner). Değer, tek görüntülük bir sıçramadan sonra figürün iç hücreleri dokulu odada sustuğu sürece (ölçüldü: 1,4 s; renk retinasının uyumu) ateşlemeleri içindir (T3a ayarı, tohum 7, 12 sıçrama). Model varsayımı; kaynak yok. | V | simülasyon varsayımı |

## `energy` — Enerji ve metabolizma

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `energy.actFlight` | 12 | ×BMR | Uçuşta enerji harcaması çarpanı. | K-zayıf | Sürekli kanat çırpan uçuş genel olarak 8–14×BMR (güvercinde dinlenmeye göre ~17×, kuzgunda 14×; muhabbet kuşunda en ucuz hızda 12,8× standart metabolizma, Tucker 1968). Kuşlar genelinden; ~450 g papağanda ölçüm yok. İkinci doğrulama, arama özetleri |
| `energy.actLocomotion` | 4,2 | ×BMR | Yürüme, tırmanma ve oyunda enerji harcaması çarpanı. | V | simülasyon varsayımı |
| `energy.actMaintenance` | 3,05 | ×BMR | Bakım etkinliklerinde (yeme, içme, tüy bakımı) enerji harcaması çarpanı. | V | simülasyon varsayımı |
| `energy.actRestQuiet` | 2,3 | ×BMR | Sakin tünemede enerji harcaması çarpanı. Etkinlik çarpanları, kafeste günlük harcama ~2,0–2,3×BMR olacak biçimde ayarlandı (kafes bakım enerjisi ~2×BMR, kuşlar genelinde, K-zayif; veteriner K=175 formülü ~402 kJ/gün ile bakım düzeyidir, bazal değildir). | V | simülasyon varsayımı |
| `energy.actSleep` | 1,25 | ×BMR | Uykuda enerji harcaması çarpanı. | V | simülasyon varsayımı |
| `energy.bmrExponent` | 0,669 | üs | Bazal metabolizma denkleminin kütle üssü (Mb = yağsız doku + yağ dokusu). | K-zayıf | McKechnie & Wolf 2004 allometrik BMR denklemi (log10 BMR[W] = −1,461 + 0,669·log10 Mb[g]), genel kuş verisi; 450 g için ~178 kJ/gün. Dört bağımsız allometrik denklem (McKechnie & Wolf, Lasiewski & Dawson, Aschoff & Pohl, McNab) 450 g için 171–184 kJ/gün verir; jakoda ölçülmüş BMR yok. İkinci doğrulama, arama özetleri |
| `energy.bmrLogCoef` | -1,461 | log10 W | Bazal metabolizma denkleminin sabiti: BMR[W] = 10^sabit × Mb[g]^üs. | K-zayıf | McKechnie & Wolf 2004 allometrik BMR denklemi (log10 BMR[W] = −1,461 + 0,669·log10 Mb[g]), genel kuş verisi; 450 g için ~178 kJ/gün. Dört bağımsız allometrik denklem (McKechnie & Wolf, Lasiewski & Dawson, Aschoff & Pohl, McNab) 450 g için 171–184 kJ/gün verir; jakoda ölçülmüş BMR yok. İkinci doğrulama, arama özetleri |
| `energy.fatKJPerG` | 39,3 | kJ/g | Depo yağının enerji yoğunluğu. | K-zayıf | Kuş literatüründe depo lipidi için 37,6–39,8 kJ/g aralığı (Ricklefs 38, Kleiber 39,77); 39,3 bu aralıkta. Saf lipit değeridir, yağ dokusunun su ve protein payı ayrı varsayımdır; ikinci doğrulama, arama özetleri |
| `energy.hypoExponent` | 2 | üs | Hipometabolizma çarpanı = (koruyucu tabana kalan pay)^üs; taban yaklaştıkça harcama ve yağsız doku kaybı yavaşlar. | V | simülasyon varsayımı |
| `energy.hypoStartLeanFrac` | 0,95 | oran | Yağsız kütle hedefin bu oranının altına inince (uzun açlık) harcama kısılmaya başlar (hipometabolizma). | V | simülasyon varsayımı |
| `energy.lipogenesisEff` | 0,8 | oran | Rezerv fazlası yağa çevrilirken yağda kalan enerji payı; kalanı dönüşüm ısısıdır. | V | simülasyon varsayımı |
| `energy.lipogenesisHalfLifeMin` | 30 | dk | Rezerv fazlasının yağa çevrilme yarı ömrü. | V | simülasyon varsayımı |
| `energy.mePerGFatKJ` | 39 | kJ/g | Yemdeki ham yağın gramı başına metabolik enerji. Kanatlı kaynaklı ME katsayıları; papağanda doğrulanmamış; ölçülen tek papağan değeriyle (Goffin kakadusu, ayçiçeği içi 25,5–26,0 kJ/g) %6 içinde. Pelet etiket ME değeri 13,2–13,8 kJ/g (üretici), Ghent analizi 15,6±1,4 kJ/g; formülün pelet için verdiği 14,9 kJ/g arada kalır. | V | simülasyon varsayımı |
| `energy.mePerGNfeKJ` | 17 | kJ/g | Yemdeki azotsuz öz maddenin (nişasta, şeker) gramı başına metabolik enerji. Kanatlı kaynaklı ME katsayıları; papağanda doğrulanmamış; ölçülen tek papağan değeriyle (Goffin kakadusu, ayçiçeği içi 25,5–26,0 kJ/g) %6 içinde. Pelet etiket ME değeri 13,2–13,8 kJ/g (üretici), Ghent analizi 15,6±1,4 kJ/g; formülün pelet için verdiği 14,9 kJ/g arada kalır. | V | simülasyon varsayımı |
| `energy.mePerGProteinKJ` | 18 | kJ/g | Yemdeki ham proteinin gramı başına metabolik enerji; yağsız doku kuru maddesi için de kullanılır. Kanatlı kaynaklı ME katsayıları; papağanda doğrulanmamış; ölçülen tek papağan değeriyle (Goffin kakadusu, ayçiçeği içi 25,5–26,0 kJ/g) %6 içinde. Pelet etiket ME değeri 13,2–13,8 kJ/g (üretici), Ghent analizi 15,6±1,4 kJ/g; formülün pelet için verdiği 14,9 kJ/g arada kalır. | V | simülasyon varsayımı |
| `energy.metabolicWaterMlPerKJ` | 0,027 | mL/kJ | Harcanan enerji başına oluşan metabolik su. Yükseltgenen besine göre ~0,022 (protein), ~0,027 (yağ: g yağ başına ~1,07 g su), ~0,033 (karbonhidrat) mL/kJ; karışık yükseltgenme için alt uçtaki 0,027 alındı. Yağ yükseltgenirken CO2 − O2 kütlesi eksi olabildiğinden solunum kapanış terimi kısa aralıklarda eksiye inebilir. | V | simülasyon varsayımı |
| `energy.mobilisationMaxBmr` | 5 | ×BMR | Vücut depolarının anlık olarak karşılayabileceği en yüksek güç. | V | simülasyon varsayımı |
| `energy.moultFactor` | 1,08 | çarpan | Tüy değişimi sürerken enerji harcamasına uygulanan çarpan. | V | simülasyon varsayımı |
| `energy.proteinCatabFracMax` | 0,5 | oran | Yağ deposu tükendiğinde depo harcamasında proteinin payı. | V | simülasyon varsayımı |
| `energy.proteinCatabFracMin` | 0,05 | oran | Yağ deposu yeterliyken depo harcamasında proteinin payı. | K-zayıf | Uzun açlıkta enerjinin >%90’ı yağdan (penguen, peçeli baykuş, kaz gibi açlığa uyumlu türler; peçeli baykuşta protein payı %8,7). Papağanda açlık verisi yok, papağanlar açlığa uyumlu değil; protein payı daha yüksek olabilir. Eğrinin biçimi varsayım; arama özetleri |
| `energy.proteinSparingFatG` | 5 | g | Yağ bu miktarın altına inince protein yıkımı artmaya başlar. | V | simülasyon varsayımı |
| `energy.reserveFloorKJ` | 5 | kJ | Açlık sinyalinin enerji bileşeninin en yüksek olduğu rezerv düzeyi. | V | simülasyon varsayımı |
| `energy.reserveGPerKJ` | 0,0244 | g/kJ | Kütle okumasında kısa süreli rezervin kJ başına kütle karşılığı. | V | simülasyon varsayımı |
| `energy.reserveHiKJ` | 45 | kJ | Rezerv bu düzeyi aşınca fazlası yağa çevrilir. | V | simülasyon varsayımı |
| `energy.reserveLoKJ` | 25 | kJ | Rezerv bu düzeye inince harcama vücut depolarından (yağ, az miktarda protein) karşılanır. | V | simülasyon varsayımı |
| `energy.reserveMaxKJ` | 60 | kJ | Kısa süreli enerji rezervinin (glikojen + dolaşımdaki yakıt) üst sınırı. | V | simülasyon varsayımı |
| `energy.reserveSetKJ` | 50 | kJ | Açlık sinyalinin sıfıra indiği rezerv düzeyi. | V | simülasyon varsayımı |
| `energy.starveFactorMin` | 0,85 | çarpan | Yağ deposu tükenirken enerji harcamasının inebileceği en düşük çarpan. | V | simülasyon varsayımı |
| `energy.starveFatFrac` | 0,5 | oran | Yağ, referansın bu oranının altına inince harcama kısılmaya başlar. | V | simülasyon varsayımı |

## `escape` — escape

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `escape.surroundCols` | 1 | sütun | Tehlike hücrelerinin alıcı alanının yarı genişliği: irkilmede kuşun sütunu ve iki yanındaki bu kadar sütun, üç yükseklikte de, tehlikeli sayılır; kaçış bir sütunluk sıçrama olmaz. Varsayım. | V | simülasyon varsayımı |
| `escape.threatAt` | 0,4 | 0..1 | Bir yer alanının tehlike hücrelerinden en kolay ateşleyeninin ateşlemeye başladığı, o alanın yönünde görülen değişim düzeyi: her şey kıpırdayınca her yönde birden görülen soluk değişim bunun altında kalır ve hiçbir alanı baskılamaz. Ölçümle ayarlandı (10 Aralık 2026, harness/escapeTrace.ts ve escapeAngles.ts): başın üstünden geçen imleç gözün altındaki dilimlerde hiç iz bırakmadı (0). 0,4 ile tam iz gören bir dilim yönünden en çok 101,5° ayrı alanlara ulaşır: başın tam üstünde dolu bir iz varsayılan odada yalnız gözün yatayından 19°'den az aşağıdaki uzak zemin alanlarını baskılar ve yarışların %95,5'i karar verir (izsiz %96,8); 0,2 ile bütün aday alanlara ulaşıyordu ve ancak %20'si karar veriyordu. Kuşu kaçıran ölçülmüş geçişlerin iziyle yarışların %97,4-100'ü karar verdi, hiçbiri imlecin geldiği yana değil. Kuşun kendi iziyle yeniden ölçüldü (10 Aralık 2026): iz taklitle aynıydı, gözün altındaki dilimler yine 0; 0,5 ve 0,6 da kaçışları tümüyle uzak tuttu; 0,8 ile kaçış hedeflerinin %2,6-28'i, 0,9 ile yarıya yakını imlecin geldiği yandaydı (iz neredeyse yok sayılır); 0,2 ile başın üstünden geçişlerde yarışların ancak %60-87'si karar verdi. Varsayım. | V | simülasyon varsayımı |
| `escape.threatFull` | 12 | ateşleme | Kuşun çevresini gören tektumun bir yöndeki (sönen) ateşleme izinin tam tehlike sayıldığı düzey. Ölçümle ayarlandı (10 Aralık 2026, harness/escapeTrace.ts): imleç başın üstünden 900 DIP/s ile geçip kuşu kaçırdığında, kaçış anında en güçlü dilimin izinin ortancası 11,2 (0,15 boy yukarıdan) ve 13,4 ateşlemeydi (0,1 boy); yandan gelip gözün önünde duran imleçte 11,7. Kuşun kendi bakış devresinin iziyle (gaze.nearNow) yeniden ölçüldü (10 Aralık 2026, entegre kuş, varsayılan oda ve escapeFlight odası): 138 kaçış anında iz taklitle bire bir aynıydı (en büyük fark 0); 12 ile bu izlerde yarışların %98-99,8'i karar verdi ve hiçbir kaçış hedefi imlecin geldiği yanda değildi; 8 ile başın üstünden geçişlerde ancak %62-82'si, 16 ile %98-100'ü. Değer bu yüzden değişmedi. İz, bakış devresinin izidir (gaze.traceTauS ile söner); o değişirse yeniden ölçülmeli. | V | simülasyon varsayımı |
| `escape.threatKappa` | 1 | üs | Bir yer alanının tehlike hücrelerinin tektumdan aldığı alıcı alanın genişliği: alanın gözden görüldüğü yön ile tektum diliminin yönü arasındaki açıya göre ağırlık, (1 + cos açı) / 2 değerinin bu üssüdür; 1 geniş (kardioid), büyüdükçe dar. Ölçümle denendi (10 Aralık 2026, harness/escapeTrace.ts): başın üstünden geçip kuşu kaçıran imleçlerin iziyle 1 de 2 de kaçışları imlecin geldiği yandan tümüyle uzak tuttu; 2 ile gözün sol üstünde görülen tam bir değişim gözün sol altındaki dik alanlara ancak 0,18 ile ulaşıyordu (escape.test optik testi; 1 ile 0,43). Kuşun kendi iziyle yeniden ölçüldü (10 Aralık 2026): 2 ve 3 de kaçışları tümüyle uzak tuttu; 4 ile kaçış hedeflerinin %0,5-7,9'u, 6 ile %10-36'sı imlecin geldiği yandaydı. Varsayım. | V | simülasyon varsayımı |
| `escape.w.alarm` | 0,2 | akım | Tam ateşleyen alarm hücrelerinin (güçlü irkilmenin yer devresine ulaşan izi) her gitme hücresine verdiği akım: kaçışta yer yarışı daha hızlı karar kılar. Durulacak yer görünmeyen alanların gitme hücreleri bununla eşiği geçmesin diye küçük tutuldu. Bu yalnız uyumlanmamış devrede tutuyor (ölçüldü, sentetik oda: 600 yeni devrenin ilk kaçışında böyle bir alan yarışı hiç önde bitirmedi; aynı yerden 10 s arayla 300 irkilmede, kaçılan alanlar uyumlanınca 900 yarışın 36'sını önde bitirdi ve kuş kaçmadı). Varsayım; 0-0,5 arası denendi, art arda irkilmelerde hiçbiri kararı %97'ye çıkarmadı. Entegre kuşta yeniden ölçüldü (10 Aralık 2026): escapeFlight odasında 0, 0,1, 0,2 ve 0,3 ile kuş 51, 7 ve 1'in 684 kaçış irkilmesinin %99,6-99,9'u karar verdi; varsayılan odada gerçek cesaret aralığında (0,64-1,36) 0 ile irkilmelerin %90,3'ü, 0,2 ile %97,3'ü karar verdi; cesareti 0,64 olan ürkek kuş 0 ile irkilmelerin %26'sında, 0,2 ile %4,1'inde dondu. Hiçbir kaçış yan yürüyüşe dönmedi. | V | simülasyon varsayımı |
| `escape.w.here` | 2 | akım | Kuşun bulunduğu sütunun "buradayım" hücreleri tam ateşlerken alıcı alanındaki tehlike hücrelerine verdiği akım; tek başına onları ateşletir. Varsayım; ölçümle ayarlandı (10 Aralık 2026, sentetik oda, 9 birey x 300 kaçış): 1,3 ile 2700 kaçışın 35'inde kuş kendi sütununa ya da yanındakine kaçtı; 2 ile hiçbirinde. | V | simülasyon varsayımı |
| `escape.w.threat` | 0,9 | akım | Tam ateşleyen bir tehlike grubunun kendi alanının gitme hücrelerine verdiği baskılayıcı akım: o alan yarışı kazanamaz. "Karşı yöne kaç" diye bir bağlantı yoktur. Varsayım. | V | simülasyon varsayımı |

## `explore` — Keşif davranışı

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `explore.curiosityUse` | 0,45 | oran | Yeni bir yere gitmenin merak dürtüsünü azaltma oranı. | V | simülasyon varsayımı |
| `explore.groundMarginFrac` | 0,06 | oran | Zemindeki hedeflerin oda kenarlarından en az uzaklığı (oda genişliğine oranla). | V | simülasyon varsayımı |
| `explore.groundStrollLen` | 2 | boy | Zemindeki kısa yürüyüşün en fazla uzunluğu. | V | simülasyon varsayımı |
| `explore.groundStrollProb` | 0,35 | olasılık | Zemindeki inceleme hareketinin kısa bir yürüyüş olma olasılığı. | V | simülasyon varsayımı |
| `explore.inspectMaxS` | 6 | s | İncelemede bir bakışın en uzun süresi. | V | simülasyon varsayımı |
| `explore.inspectMinS` | 2 | s | İncelemede bir bakışın en kısa süresi. | V | simülasyon varsayımı |
| `explore.maxDarkness` | 0,3 | 0..1 | Karanlık bu düzeyi aşınca kuş keşfe çıkmaz. | V | simülasyon varsayımı |
| `explore.maxLooks` | 22 | adet | Bir yerde yapılan en fazla inceleme hareketi sayısı. | V | simülasyon varsayımı |
| `explore.minDwellS` | 3 | s | Keşfin başka davranışa bırakılmadan önceki en kısa süresi. | V | simülasyon varsayımı |
| `explore.minLooks` | 10 | adet | Bir yerde yapılan en az inceleme hareketi sayısı. | V | simülasyon varsayımı |
| `explore.touchFallS` | 0,35 | s | Gagayla dokunmanın sonunda gaganın ve başın dokunulan yerden geri çekilme süresi (yumuşak iniş); kaynağı yok. | V | simülasyon varsayımı |
| `explore.touchProb` | 0,2 | olasılık | İnceleme hareketinin gagayla dokunma olma olasılığı. | V | simülasyon varsayımı |
| `explore.touchRiseS` | 0,35 | s | Gagayla dokunmada gaganın ve başın dokunulan yere varma süresi (yumuşak çıkış); kaynağı yok. | V | simülasyon varsayımı |
| `explore.touchS` | 2,5 | s | Gagayla dokunma hareketinin süresi. | V | simülasyon varsayımı |

## `eye` — eye

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `eye.camera.hfovDeg` | 65 | derece | Kameranın yatay görüş açısı: foveanın kamera görüntüsünde nereye düşeceği (başın baktığı yön) bununla hesaplanır. Sıradan dizüstü kameraları 60-80 derece arasındadır; bu kameranın gerçek açısı ölçülmedi. | V | simülasyon varsayımı |
| `eye.camera.minDepth` | 0,2 | oran | Baş odaya ne kadar az dönükse foveanın kamera görüntüsünün kenarına o kadar kaydığı hesapta, başın odaya doğru bileşeninin alt sınırı: baş ekran boyunca ya da ekranın içine baktığında fovea görüntünün o yandaki kenarında durur. | V | simülasyon varsayımı |
| `eye.camera.vfovDeg` | 40 | derece | Kameranın dikey görüş açısı (16:9 bir görüntüde yatay 65 dereceye karşılık gelen yaklaşık değer); bu kameranın gerçek açısı ölçülmedi. | V | simülasyon varsayımı |
| `eye.centre.cols` | 32 | adet | Foveanın ortasındaki daha ince ızgaranın (merkez) sütun sayısı. Papağanın en keskin gören bölgesi (area centralis) çevresinden ince çözer; bu ızgara bir yüzün iç ayrıntısını (gözler, kaşlar, ağız, gözlük) ayıracak kadar ince olsun diye seçildi. Gerçek keskinliğin çok altında: muhabbet kuşunda yaklaşık 6,9 devir/derece ölçülmüş (Mitkus ve ark. 2014), bu ızgara yaklaşık 1 devir/derece verir; sınır kamera ve hesap yükü. | V | simülasyon varsayımı |
| `eye.centre.rows` | 24 | adet | Merkez ızgarasının satır sayısı; kareler kamera görüntüsünde kare kalır. | V | simülasyon varsayımı |
| `eye.centre.span` | 0,25 | oran | Merkezin kamera görüntüsünün genişliğinden kapladığı pay. Foveanın ortasına oturur ve başla birlikte döner; 65 derecelik bir kamerada yaklaşık 16 derece. Merkezin retinası foveanınki gibi çalışır (aynı eşik, uyum ve sürekli yanıt payı). | V | simülasyon varsayımı |
| `eye.colour.cols` | 12 | adet | Foveada rengi ayıran karelerin sütun sayısı (renk hücreleri ışık hücrelerinden daha kaba bir ızgaradadır). | V | simülasyon varsayımı |
| `eye.colour.rows` | 9 | adet | Foveada rengi ayıran karelerin satır sayısı. | V | simülasyon varsayımı |
| `eye.cols` | 12 | adet | Gözün görüş alanını böldüğü sütun sayısı (kameranın görüntüsü bu kadar kaba bir ızgaraya indirilir). | V | simülasyon varsayımı |
| `eye.darkFloor` | 0,03 | 0..1 | Her ızgara gözünün ışık düzeyine eklenen taban (karanlıkta kamera gürültüsü kontrast sayılmasın). | V | simülasyon varsayımı |
| `eye.fovea.cols` | 24 | adet | Gözün keskin gören ortasının (fovea) sütun sayısı: görüntünün ortası bu kadar ince bir ızgarayla görülür. | V | simülasyon varsayımı |
| `eye.fovea.rows` | 18 | adet | Gözün keskin gören ortasının satır sayısı. | V | simülasyon varsayımı |
| `eye.fovea.span` | 0,5 | oran | Foveanın kapladığı pay: görüntünün ortasındaki, genişliğin ve yüksekliğin bu kadarı. Kenarları kaba ızgara (12 x 9) görür. | V | simülasyon varsayımı |
| `eye.gapS` | 1,5 | s | Gözden bu kadar süre görüntü gelmezse beynin görme kısmı dinlenmeye geçer. | V | simülasyon varsayımı |
| `eye.lateralDeg` | 60 | derece | Gözün bakış ekseninin gagaya göre yana açısı: papağanın gözleri başının yanlarındadır ve uzaktaki bir şeye çoğu zaman tek gözle bakar. Fovea, izleyiciye dönük gözün ekseni boyunca bakar. Afrika grisi için ölçülmüş değer doğrulanmadı (kuşlarda göz eksenleri gagadan yaklaşık bu kadar yana açılır; varsayım). | V | simülasyon varsayımı |
| `eye.rows` | 9 | adet | Gözün görüş alanını böldüğü satır sayısı. | V | simülasyon varsayımı |

## `fatigue` — Kas yorgunluğu

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fatigue.flightPerMin` | 0,25 | 1/dk | Uçuşta kas yorgunluğunun dakikadaki artışı. | V | simülasyon varsayımı |
| `fatigue.locomotionPerMin` | 0,017 | 1/dk | Yürüme ve tırmanmada kas yorgunluğunun dakikadaki artışı. | V | simülasyon varsayımı |
| `fatigue.recoveryTauMin` | 10 | dk | Dinlenirken kas yorgunluğunun azalma zaman sabiti. | V | simülasyon varsayımı |
| `fatigue.restThreshold` | 0,8 | 0..1 | Yorgunluk bu düzeye varınca yorgunluk hücreleri tam ateşler: keşif kanalı bütünüyle baskılanır, kuş konup dinlenir. | V | simülasyon varsayımı |

## `fd` — fd

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fd.fi.w` | 0,43 | akım | Yan hücresinden aynı karenin iç hücresine yavaş sinaps ağırlığı, aynı tükenmeyle: sürekli ateşleyen bir yan en çok ağırlık x nx.slowTauMs / fm.fig.recoverMs (0,29) verir, üç yan eşiğe (1) varmaz, dört yan varır. | V | simülasyon varsayımı |
| `fd.tauMs` | 10 | ms | Figürün yan hücresinin zar zaman sabiti (hareket hücresininki gibi). Her renk karesinin dört yan hücresi var: solu, sağı, üstü, altı. | V | simülasyon varsayımı |

## `fe` — fe

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fe.tauMs` | 12 | ms | Şekil kenar hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `feet` — feet

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `feet.alarm` | 2 | akım | Tam uyarılmışken kaldırma hücrelerini baskılayan akım (irkilen kuş iki ayağının üstündedir). | V | simülasyon varsayımı |
| `feet.askS` | 15 | s | Kuş dururken ayak hücrelerinin yarışına kaç saniyede bir bakıldığı (yorulma dakikalar sürer). | V | simülasyon varsayımı |
| `feet.bearAt` | 0,15 | 0..1 | İnen ayağın ağırlık almaya başladığı kalkma payı: bundan yüksekteyken öbür bacak tünekten ayrılıp gerilemez. | V | simülasyon varsayımı |
| `feet.boundSpikes` | 6 | ateşleme | Bir ayağın kalkması için kaldırma hücrelerinin bir yarışta ulaşması gereken ateşleme sayısı. | V | simülasyon varsayımı |
| `feet.calm` | 0,5 | akım | Dinlenirken ve uyurken kaldırma hücrelerine eklenen akım (gevşeyen kuş tek ayakta durur). | V | simülasyon varsayımı |
| `feet.cellNoise` | 0,05 | akım | Kaldırma hücrelerinin zar gürültüsü (milisaniye başına sapma). | V | simülasyon varsayımı |
| `feet.cells` | 6 | adet | Her ayağın duyu hücresi ve kaldırma hücresi sayısı. | V | simülasyon varsayımı |
| `feet.easeTauMin` | 5 | dk | Yükü kalkan ayağın dinlenme zaman sabiti. | V | simülasyon varsayımı |
| `feet.episodeMs` | 100 | ms | Ayak hücrelerinin bir yarışının süresi. | V | simülasyon varsayımı |
| `feet.keep` | 0,4 | akım | Karnına çekilmiş ayağın kendi duyusunun kendi kaldırma hücrelerine verdiği akım (ayak yukarıda kalır). | V | simülasyon varsayımı |
| `feet.liftRest` | 0,5 | akım | Kaldırma hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `feet.moveS` | 1,2 | s | Ayağın karna çekilme ya da tüneğe inme süresi. | V | simülasyon varsayımı |
| `feet.newsAt` | 0,1 | 0..1 | Uyarılma bu kadar değişince yarışa beklemeden yeniden bakılır (girdisi değişmiş yarışın sonucu eskimiştir). | V | simülasyon varsayımı |
| `feet.senseGain` | 0,8 | akım | Bütünüyle yorulmuş ayağın duyu hücrelerine eşiğin üstünde verdiği akım. | V | simülasyon varsayımı |
| `feet.sway` | 0,18 | 0..1 | Ayak kalkar ya da inerken gövdenin ağırlığı aktarmak için çöktüğü pay. | V | simülasyon varsayımı |
| `feet.tireTauMin` | 60 | dk | Yük altındaki ayağın yorulma zaman sabiti (ulaştığı düzey taşıdığı ağırlık payıdır). | V | simülasyon varsayımı |
| `feet.w.sense` | 0,5 | akım | Bir ayağın duyu hücreleri tam etkinken kendi kaldırma hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `feet.wander` | 0,06 | akım | Her ayağın kaldırma hücrelerine düşen, yavaşça gezinen arka plan akımının sapması. | V | simülasyon varsayımı |
| `feet.wanderTauS` | 60 | s | Bu arka plan akımının gezinme zaman sabiti. | V | simülasyon varsayımı |

## `fg` — fg

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fg.fm.recoverMs` | 300 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti (tektumda rg.te.recoverMs 1500 ms): durmadan kıpırdayan bir yer daha az yanıt alır. Model varsayımı. | V | simülasyon varsayımı |
| `fg.fm.use` | 0,5 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı: ışık hücresi durgun bir karşıtlıkta da durmadan ateşler; sinaps çabuk yorulduğu için hareket hücresine yalnız değişen ışık ulaşır. Tektumdaki rg.te.use (0,1) gibi bir kısa süreli çökme, daha derin. Model varsayımı. | V | simülasyon varsayımı |
| `fg.fm.w` | 3 | akım | Fovea ışık hücresinden bulunduğu yerin hareket hücresine sinaps ağırlığı (her yer 3 x 3 kare, iki tür ışık hücresi). Masadaki kişiye bakarken hareket hücrelerinin ortancası 5,8 Hz; durgun odada biri dışında hepsi 0 (tohum 7, ölçüldü). Model varsayımı. | V | simülasyon varsayımı |
| `fg.sustain` | 0,6 | oran | Fovea retina hücresinin akımında, karenin o anki kontrastının (foveanın ortalamasına göre) payı. Kalanı değişime yanıt verir. Böylece kıpırdamayan bir yüz de görülür; sürekli yanıt veren retina hücreleri kuşlarda da vardır. | V | simülasyon varsayımı |
| `fg.ws.inh` | 0,3 | akım | Alıcı alanının yanlış yanındaki retina hücresinden kenar hücresine baskılayıcı ağırlık (aynı uzaklık kuralıyla): uyarıcıya eşit olunca düz bir alan kenar sayılmaz. Aradaki baskılayıcı ara hücreler bu sinapsa katlandı (sadeleştirme). | V | simülasyon varsayımı |
| `fg.ws.w` | 0,3 | akım | Fovea retina hücresinden, alıcı alanının doğru yanındaki kenar hücresine sinaps ağırlığı, kenar çizgisinden bir fovea karesi uzaklıkta (aydınlık yanda aydınlanma, karanlık yanda kararma hücreleri). Uzaklıkla doğru orantılı büyür, merkezden uzaklaştıkça söner. | V | simülasyon varsayımı |

## `fi` — fi

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fi.fk.w` | 0,95 | akım | İç hücresinden aynı renk karesinin altı figür renk hücresine yavaş sinaps ağırlığı, aynı tükenmeyle: ilk ateşlemede 0,95, sürekli ateşlemede tavanı ağırlık x nx.slowTauMs / fm.fig.recoverMs (0,63); ikisi de eşiğin (1) altında. Karenin rengi (fk.drive'a kadar) üstüne eklenince eşiği geçer: yalnız kıpırdayan şeyin içindeki karenin rengi geçer. | V | simülasyon varsayımı |
| `fi.fn.w` | 1,6 | akım | Figürün her iç hücresinden (FI: dört yanında da değişim olan renk karesi, kıpırdayan bir şeyin içi) her kapı hücresine sinaps ağırlığı. Masada foveadaki kıpırdayan bir kişiyle kapı hücreleri doymadan ateşlesin diye (5–50 Hz) ayarlandı: 0,1 / 0,2 / 0,4 / 0,8 / 1,6 denendi, bu aralığa ilk giren değer (11 Hz; figureGate düzeni, tohum 7). Model varsayımı. | V | simülasyon varsayımı |
| `fi.reach` | 3 | kare | İç hücresinin her yanda değişim aradığı uzaklık, renk karesi cinsinden (bir renk karesi 2 x 2 ince kare). Masadaki bir yüz yaklaşık 4 renk karesi geniş, 6 yüksek: yüzün ortasındaki bir kare iki yanda da, üstte ve altta da yüzün kıpırdayan sınırına ulaşır. | V | simülasyon varsayımı |
| `fi.tauMs` | 10 | ms | Figürün iç hücresinin zar zaman sabiti (hareket hücresininki gibi). | V | simülasyon varsayımı |

## `fk` — fk

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fk.drive` | 0,9 | akım | Figür renk hücresine gözün verdiği en büyük akım: eşiğin (1) altında, renk tek başına hiçbir figür renk hücresini ateşletmez. | V | simülasyon varsayımı |
| `fk.range` | 0,4 | ln | Figür renk hücresinin akımının en büyüğe vardığı renk ya da parlaklık farkı (doğal logaritma; retina hücresinin aralığı rg.range de 0,6). Ölçüldü: testlerin uydurma yüzlerinde ten kırmızı-yeşilde 0,2–0,4, sarı saç mavi-sarıda 0,6. | V | simülasyon varsayımı |
| `fk.tauMs` | 10 | ms | Figür renk hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `flight` — Uçuş

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `flight.anaerobicHoverS` | 1 | s | Göğüs kasındaki anaerobik deponun (glikolitik lifler, Butler 2016) dolu iken havada durarak taşıyabildiği süre; tam hızın üstündeki güç bu depodan ödenir, depo boşken kanatlar gövdeyi taşıyamaz ve kuş alçalır. Yalnız sinekkuşları sürekli asılı kalabilir (Tobalske 2022). Değer seçim kuralıyla (§15) seçilir. Kaynakta okunmuş sayı yok; okunamayan kaynaklar: Hedrick, Tobalske ve Biewener 2003; Bundle, Hansen ve Dial 2007; Morris, Nelson ve Askew 2010; Hambly ve ark. 2004. | V | simülasyon varsayımı |
| `flight.anaerobicRefillMin` | 2 | dk | Konmuş (uçmayan) kuşta göğüs kasının anaerobik deposunun dolma zaman sabiti. Kaynakta okunmuş sayı yok; okunamayan kaynaklar: Hedrick, Tobalske ve Biewener 2003; Bundle, Hansen ve Dial 2007; Morris, Nelson ve Askew 2010; Hambly ve ark. 2004. | V | simülasyon varsayımı |
| `flight.arcFrac` | 0,12 | oran | Uçuş yayının yüksekliğinin uçuş mesafesine oranı. | V | simülasyon varsayımı |
| `flight.arcMaxM` | 0,5 | m | Uçuş yayının en fazla yüksekliği. | V | simülasyon varsayımı |
| `flight.arcMinM` | 0,05 | m | Uçuş yayının en az yüksekliği. | V | simülasyon varsayımı |
| `flight.brakeS` | 0,25 | s | Uçarken önü kapanan kuşun hızını sıfıra indirme süresi (fren: gövde dikleşir, kuyruk açılır, bacaklar iner, tam kanat vuruşu); yol açılınca aynı sürede yeniden hızlanır. | V | simülasyon varsayımı |
| `flight.brakeSampleS` | 0,02 | s | Uçuştaki gövdenin o anki yavaşlamasının ölçüldüğü zaman aralığı (§206): hızı bu kadar önce ve sonra yoldan okunur, farkı bu süreye bölünür; sayısal çözünürlük, kuşun davranışı değil. İniş yaklaşmasında burnun kalkışı bu yavaşlamaya bağlıdır. | V | simülasyon varsayımı |
| `flight.flareDecelMps2` | 3,2 | m/s² | Konuşa yaklaşırken kanatların, açılan kuyruğun ve dikleşen gövdenin verdiği eşit yavaşlama; gövde konacağı yerde durur. | V | simülasyon varsayımı |
| `flight.flareS` | 0,5 | s | İniş yaklaşmasının (gövde dikleşir, kuyruk açılır, bacaklar öne) süresi. | V | simülasyon varsayımı |
| `flight.groundRunoutLen` | 0,25 | boy | Zemine konuşta birkaç adımlık koşu mesafesi. | V | simülasyon varsayımı |
| `flight.hoverPowerRatio` | 2 | × | Havada dururken (hızı 0) kanatların harcadığı gücün tam hızda uçarkenkine oranı; arada (1 − hız payı)² ile artar: güç–hız eğrisinin düşük hız kolu (Tobalske 2022: asılı ve yavaş uçuşta güce ağırlığı taşımak hâkim). Kaynakta okunmuş sayı yok; okunamayan kaynaklar: Hedrick, Tobalske ve Biewener 2003; Bundle, Hansen ve Dial 2007; Morris, Nelson ve Askew 2010; Hambly ve ark. 2004. | V | simülasyon varsayımı |
| `flight.legPushMps` | 0,8 | m/s | Bacak itişinin sonunda gövdenin yol boyunca hızı. | V | simülasyon varsayımı |
| `flight.legPushS` | 0,08 | s | Kalkışta bacakların daldan itme süresi; bu sürede gövde eşit ivmeyle hızlanır. | V | simülasyon varsayımı |
| `flight.preflightMaxS` | 0,8 | s | Kalkış öncesi çömelmenin en uzun süresi. | V | simülasyon varsayımı |
| `flight.preflightMinS` | 0,4 | s | Kalkış öncesi çömelmenin en kısa süresi. | V | simülasyon varsayımı |
| `flight.riseMaxLen` | 0,5 | boy | Yanındaki cisim en dik tırmanışa yer bırakmıyorsa uçuşun başında kuşun düz yukarı en çok ne kadar yükselebileceği; yalnız başka yol yokken, yetecek en az yükseklik kadar. Kuşların dik yükseldiği okundu (Jackson ve Dial 2011, kargagiller, dik uçuş odası); en çok yükseklik için okunmuş sayı yok. | V | simülasyon varsayımı |
| `flight.riseMps` | 1 | m/s | Uçuşun başındaki düz yükselmede gövdenin en çok hızı. Dik uçuş ölçülmüş (Jackson ve Dial 2011) ama okunan bölümde mutlak hız yok; Berg ve Biewener 2008 (güvercin) açılamadı. | V | simülasyon varsayımı |
| `flight.runoutS` | 0,5 | s | Zemine konuştan sonraki birkaç adımlık koşunun süresi. | V | simülasyon varsayımı |
| `flight.sinkMps` | 1 | m/s | Hızını yitirip alçalan kuşun kanat çırparak dikey iniş hızı, ayakları altındaki ilk desteğe değene dek. Kaynakta sayı yok; aranan dört kaynak okunamadı (Chin ve Lentink 2017, papağancık uçuşu; Tobalske ve Dial 1994, muhabbet kuşu kesintili uçuşu; Tobalske ve Dial 1996, güvercin ve saksağan; PubMed 9317204). | V | simülasyon varsayımı |
| `flight.speedSamples` | 1024 | nokta | Uçuş yolunun hızının yolun kıvrımlarından hesaplandığı nokta sayısı (§198): en dar kıvrımı da yakalayacak sıklıkta; sayısal çözünürlük, kuşun davranışı değil. Kıvrımda gövdeyi yana çeken ivme (v²·κ) ile yol boyunca hızlanma ya da frenleme birlikte kanatların en büyük ivmesini aşmaz. | V | simülasyon varsayımı |
| `flight.stretchLooks` | 16 | adet | Uçan kuşun duruncaya kadar gideceği yolun kaç eşit noktasında önünün açık olup olmadığına bakıldığı: eğri yolda köşe, yolun ucunda değil arasında kalır. Sayısal çözünürlük, davranış değil. Ölçüm (23 Aralık 2026, yürüyen komşu yanında 40.000 uçuş): 10,08 m/s²yi aşan 4 noktada 18, 8 noktada 9, 16 noktada 4. | V | simülasyon varsayımı |
| `flight.takeoffS` | 0,25 | s | Kalkış (bacak itişi ve ilk kanat vuruşları) süresi. | V | simülasyon varsayımı |
| `flight.topMarginLen` | 0,35 | boy | Uçuş yayının odanın üst kenarına en fazla yaklaşabileceği mesafe. | V | simülasyon varsayımı |
| `flight.touchdownS` | 0,5 | s | Konma (parmak sarma, sönümlü oturma) süresi. | V | simülasyon varsayımı |
| `flight.wingThrustMps2` | 6 | m/s² | Kanat itkisinin durgun havada verdiği ivme; hızın karesiyle artan sürtünmeye karşı seyir hızında sıfıra iner. | V | simülasyon varsayımı |
| `flight.wingbeatHz` | 6 | Hz | Kanat çırpma sıklığı. | V | simülasyon varsayımı |
| `flight.wrapS` | 0,12 | s | Konma anında açık parmakların yüzeyi sarmasının süresi. | V | simülasyon varsayımı |

## `fm` — fm

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fm.fe.w` | 0,15 | akım | Hareket hücresinden kendi yeri ve sekiz komşusundaki şekil kenar hücrelerine yavaş sinaps ağırlığı: tek başına eşiğe seyrek vardırır (fm.fig.use), kenar gelince vardırır; durgun odada ve fovea atlarken şekil kenar hücreleri 0–0,01 Hz (tohum 7, ölçüldü). Model varsayımı. | V | simülasyon varsayımı |
| `fm.fig.recoverMs` | 225 | ms | Bu sinapsların kaynaklarının geri dolma zaman sabiti. Tavan: komşu dokuz yerden gelen iz en çok 9 x ağırlık x nx.slowTauMs / bu süre. | V | simülasyon varsayımı |
| `fm.fig.use` | 1 | oran | Hareket hücresinin şekil kenar hücrelerine ve geniş alanlı hücrelere giden yavaş sinapslarının her ateşlemede tükettiği kaynak oranı: hareket izinin bir tavanı olur, tek başına eşiğe seyrek vardırır (kenar ve merkez kesilince masadaki kişide şekil kenar hücreleri 0 Hz, kişi belirdikten sonraki 5 s'de 0,12 Hz, merkezin geniş alanlı hücreleri 0,1 Hz; tohum 7, ölçüldü). | V | simülasyon varsayımı |
| `fm.fmi.slowW` | 0,002 | akım | Aynı yolun yavaş sinapsları: baskı, şekil hücrelerindeki yavaş hareket izi kadar sürer. | V | simülasyon varsayımı |
| `fm.fmi.w` | 0,04 | akım | Her hareket hücresinden geniş baskılayıcı hücrelere hızlı sinaps ağırlığı: tek tük yer değil, yerlerin çoğu birden değişince ateşler (masadaki kişiye bakarken 0,07 Hz; tohum 7, ölçüldü). | V | simülasyon varsayımı |
| `fm.lf.w` | 0,08 | akım | Merkezin altındaki yerlerin hareket hücrelerinden, merkezin karmaşık hücrelerini toplayan geniş alanlı hücrelere yavaş sinaps ağırlığı: merkez de ancak az önce kıpırdamış bir şeye bakarken tanıma belleğine ulaşır. Model varsayımı. | V | simülasyon varsayımı |
| `fm.tauMs` | 10 | ms | Foveanın hareket hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `fmi` — fmi

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fmi.cells` | 8 | adet | Foveanın geniş baskılayıcı havuzundaki hücre sayısı. Kuş tektumunda bütün görme alanında aynı yönde kayan hareket, alıcı alanın içindeki hareketin yanıtını bastırır (Frost ve Nakayama 1983, Science 220: 744–745); sayı model varsayımı. | V | simülasyon varsayımı |
| `fmi.fig.w` | 1 | akım | Geniş baskılayıcı hücreden her şekil kenar hücresine ve figürün her yan hücresine baskılayıcı ağırlık: foveanın çoğu birden değişince (göz sıçradı) ikisi de susar. | V | simülasyon varsayımı |
| `fmi.fm.w` | 1 | akım | Geniş baskılayıcı hücreden her hareket hücresine baskılayıcı ağırlık. | V | simülasyon varsayımı |

## `fn` — fn

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fn.cells` | 8 | adet | Öğrenme kapısı hücrelerinin sayısı (FN, T3a). Model varsayımı. | V | simülasyon varsayımı |

## `freeze` — freeze

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `freeze.askS` | 0,25 | s | Donmuş kuşta donmayı tutan hücrelerin hâlâ ateşleyip ateşlemediğine kaç saniyede bir bakıldığı (sayısal). | V | simülasyon varsayımı |
| `freeze.boundSpikes` | 5 | ateşleme | Donmanın sürmesi için hücrelerin bir bakışın ikinci yarısında ulaşması gereken ateşleme sayısı. | V | simülasyon varsayımı |
| `freeze.cells` | 10 | adet | Donma devresinde korkuyu duyan grubun ve donmayı tutan grubun hücre sayısı. | V | simülasyon varsayımı |
| `freeze.episodeMs` | 100 | ms | Donmayı tutan hücrelerin her bakışta kaç milisaniye çalıştırıldığı. | V | simülasyon varsayımı |
| `freeze.rest` | 0,65 | akım | Donmayı tutan hücrelerin dinlenim akımı (eşiğin altında: korku yoksa susarlar). | V | simülasyon varsayımı |
| `freeze.senseBase` | 0,8 | akım | Korku yokken korkuyu duyan hücrelere gelen taban akım (eşiğin altında). | V | simülasyon varsayımı |
| `freeze.senseGain` | 2 | akım | Korku tamken korkuyu duyan hücrelere tabanın üstüne eklenen akım. | V | simülasyon varsayımı |
| `freeze.w.fear` | 0,6 | akım | Korkuyu duyan hücreler tam etkinken donmayı tutan hücrelere ilettiği akım. | V | simülasyon varsayımı |
| `freeze.w.stress` | 0,1 | akım | Beden gerilimi tamken donmayı tutan hücrelere eklenen akım: gergin kuş daha uzun donar. | V | simülasyon varsayımı |
| `freeze.wander` | 0,08 | akım | Donmayı tutan hücrelere düşen, yavaşça gezinen arka plan akımının sapması. | V | simülasyon varsayımı |
| `freeze.wanderTauS` | 3 | s | Donmayı tutan hücrelerin arka plan akımının gezinme süresi. | V | simülasyon varsayımı |

## `fx` — fx

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `fx.fd.w` | 3 | akım | Renk karesinin değişim hücresinden (karenin kendi tonu ya da parlaklığı uyum sağladığı değerden rg.thr kadar uzaklaşınca ateşler; rg.range, rg.adaptTauMs retina hücresininki), satırında ya da sütununda fi.reach kadar uzaktaki karelerin o yandaki yan hücresine yavaş sinaps ağırlığı: tek bir karenin değişimi yan hücresini ateşletir. Sinaps her ateşlemede tükenir (fm.fig.use, fm.fig.recoverMs). Model varsayımı. | V | simülasyon varsayımı |
| `fx.poolLn` | 0,12 | ln | Renk karelerinin değişim hücrelerinin bölücü havuzunun yarı doyum değeri (17 Aralık; kamera gürültüsü). Her karenin uyum sağladığı değerden uzaklaşması, karşılığı sqrt(1 + havuz / bu değerin karesi) ile bölünür. Havuz, foveanın bütün renk karelerinin bu uzaklaşmasının karelerinin ortalamasıdır, her ölçü (kırmızı-yeşil, mavi-sarı, parlaklık) için ayrı. Değer hücrelerin eşiği rg.thr ile aynıdır: bütün karelerin birden aynı kadar değişmesi (kameranın beyaz dengesi ya da pozlaması oynadı), ne kadar büyük olursa olsun eşiği geçmez. Birkaç karenin değişmesi (duvarın önünde dönen bir baş) geçer. Bölücü biçim, baykuş optik tektumundaki bütüncül bölücü baskıya dayanır (Mysore, Asadollahi ve Knudsen 2010, J Neurosci 30:1727; alanın dışındaki uyaran yanıtı böler, eğim 0,50). Değer varsayımdır. | V | simülasyon varsayımı |
| `fx.poolTauMs` | 100 | ms | Bu havuzun yakın geçmişi unutma zaman sabiti: havuz bir artışı hemen izler, düşüşü bu süreyle izler. Gerçek retinada kontrast uyumunun hızlı bölümüne karşılık gelir. Baccus ve Meister 2002 (Neuron 36:909–919; makalenin tamamı okundu; kaplan semenderi ve tavşan retinası, kuş değil; kontrast W/M 0,05 ile 0,35 arasında, her 30 saniyede değişiyor) şunu buldu: kontrast arttıktan sonra gangliyon hücrelerinin duyarlılığı 0,1 saniyeden kısa sürede düşüyor, yavaş bölümü yaklaşık 10 saniye sürüyor. Uyum konilerde yok; bipolar, amakrin ve gangliyon hücrelerinde. Kontrastın artışına uyum, azalışına uyumdan hızlı. 100 ms o "0,1 saniyeden kısa" sınırının kendisidir. Papağanın retinasına aktarılması varsayımdır; yavaş bölüm burada yok. | V | simülasyon varsayımı |

## `gait` — gait

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `gait.bias.hop` | -0,27 | akım | Sıçrama hücrelerini sürekli tutan akım: adım hücrelerinden zor ateşlerler. | V | simülasyon varsayımı |
| `gait.bias.wing` | -1,79 | akım | Kanat hücrelerini sürekli tutan akım: en zor onlar ateşler. | V | simülasyon varsayımı |
| `gait.boundSpikes` | 12 | ateşleme | Yarışı, bu kadar ateşlemeye ilk ulaşan havuz kazanır; süre içinde hiçbiri ulaşamazsa ya da ikisi aynı anda ulaşırsa kuş yola çıkmaz (yer devresindeki kural). | V | simülasyon varsayımı |
| `gait.cannot` | 3 | akım | Gövdenin o an yapamadığı biçimin hücrelerini tutan akım (bacağın yetmediği sıçrama, ayakla yolu olmayan hedef). | V | simülasyon varsayımı |
| `gait.cellNoise` | 0,05 | akım | Sürüş, adım, sıçrama ve kanat hücrelerinin zar gürültüsü (milisaniye başına sapma); hücreleri eşzamanlı ateşlemekten çıkarır. | V | simülasyon varsayımı |
| `gait.cellSpread` | 0,04 | akım | Sürüş, adım, sıçrama ve kanat hücreleri arasındaki bireysel eşik farkı (±). | V | simülasyon varsayımı |
| `gait.cells` | 6 | adet | Gidiş devresinde komut, uyarılmışlık, sürüş, adım, sıçrama ve kanat gruplarının her birindeki hücre sayısı. | V | simülasyon varsayımı |
| `gait.driveCells` | 24 | adet | İnen sürüş hücrelerinin sayısı. Az hücre hep birlikte ateşler: sürüş havuzlara kesik kesik ulaşır, hangi biçimin çıkacağı sürüşün gücüne değil vuruların denk geldiği ana bağlı kalır. | V | simülasyon varsayımı |
| `gait.driveRest` | 0,85 | akım | İnen sürüş hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `gait.episodeMs` | 100 | ms | Adım, sıçrama ve kanat hücrelerinin bir yarışının en uzun süresi. | V | simülasyon varsayımı |
| `gait.farFieldLen` | 4 | beden boyu | Büyük alanlı yer hücrelerinin alan genişliği: birkaç adımlık yolu odanın öbür ucundaki hedeften ayırır. Varsayım (V): mesafeye bağımlılığın uzak ölçeği budur, ölçüm yok. | V | simülasyon varsayımı |
| `gait.fieldLen` | 0,4 | beden boyu | Gidiş devresindeki küçük alanlı yer hücrelerinin alan genişliği (çan eğrisinin sapması), ayakla gidilen yol boyunca. Hedef bundan çok yakınsa hedefin kodu bedenin kendi yerinin koduyla örtüşür ve sürüşe bir şey katmaz; birkaç katı uzaktaysa hiç örtüşmez. Varsayım (V): mesafeye bağımlılığın yakın ölçeği budur, ölçüm yok. | V | simülasyon varsayımı |
| `gait.go` | 1,15 | akım | Yola çıkma komutunun adım, sıçrama ve kanat hücrelerinin üçüne de verdiği akım (eşiğin üstünde: sürüş olmadan da adım hücreleri ateşler, kuş yürür). | V | simülasyon varsayımı |
| `gait.mapBase` | 0,8 | akım | Alanının dışındaki bir yer hücresine gelen taban akım (eşiğin altında). | V | simülasyon varsayımı |
| `gait.mapBehindFields` | 2 | alan genişliği | Yer hücresi dizisinin bedenin arkasına ve en uzak hedefin ötesine taşan kısmı, alan genişliği biriminde. Dizinin ucundan bu kadar içeride kalan yerden uzaktaki her hedef aynı yerde görülür (ayakla gidilemeyen yer de). | V | simülasyon varsayımı |
| `gait.mapCells` | 33 | adet | Ayakla gidilen yol boyunca dizili yer hücresi sayısı (bedenin yeri ve hedefin yeri için ayrı ayrı). | V | simülasyon varsayımı |
| `gait.mapGain` | 1 | akım | Alanının tam ortasındaki bir yer hücresine tabanın üstüne eklenen akım. | V | simülasyon varsayımı |
| `gait.mapStepFields` | 0,25 | alan genişliği | Komşu iki yer hücresinin alan merkezleri arasındaki uzaklık, alan genişliği biriminde. | V | simülasyon varsayımı |
| `gait.settleMs` | 40 | ms | Hedef seçildikten sonra, üç havuz serbest bırakılmadan önce sürüş hücrelerinin duyulardan gelenle yerine oturduğu süre. | V | simülasyon varsayımı |
| `gait.w.arousal` | 0,6 | akım | Tam uyarılmışken uyarılmışlık hücrelerinin sürüş hücrelerine verdiği akım; bu hücreler uyarılmışlık oranında ateşler. | V | simülasyon varsayımı |
| `gait.w.command` | 0,14 | akım | Karar devresinin süren kanalı tam ateşlemişken komut hücrelerinin sürüş hücrelerine verdiği akım; komut hücreleri kanalın ateşlediği oranda ateşler. | V | simülasyon varsayımı |
| `gait.w.farPlace` | 0,6 | akım | Hedefin yeri bedenin yeriyle hiç örtüşmezken hedefin büyük alanlı yer hücrelerinin sürüş hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `gait.w.hold` | 2 | akım | Bedenin yerini taşıyan hücre tam ateşlerken aynı noktanın hedef hücresini baskıladığı akım: hedef bedenin olduğu yerdeyse hedef hücresi susar. | V | simülasyon varsayımı |
| `gait.w.hop` | 0,8 | akım | Sürüş hücreleri tam ateşlerken sıçrama hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `gait.w.place` | 0,33 | akım | Hedefin yeri bedenin yeriyle hiç örtüşmezken hedefin küçük alanlı yer hücrelerinin sürüş hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `gait.w.step` | 0,1 | akım | Sürüş hücreleri tam ateşlerken adım hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `gait.w.wing` | 2,18 | akım | Sürüş hücreleri tam ateşlerken kanat hücrelerine verdiği akım. Sıra (adım en az, kanat en çok) Steeves ve ark. 1987 özetindeki eşik sırasından; sayılar varsayım. | V | simülasyon varsayımı |
| `gait.wander` | 0,08 | akım | Adım, sıçrama ve kanat hücrelerine düşen, her yarışta yeniden çekilen arka plan akımının sapması. | V | simülasyon varsayımı |
| `gait.warmMs` | 40 | ms | Bir gidiş yarışından önce bedenin kendi yerini taşıyan hücrelerin tek başına ateşlediği süre: kuş zaten orada duruyordu, hedef yeni seçildi. | V | simülasyon varsayımı |

## `gaze` — gaze

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `gaze.adaptMax` | 0,3 | akım | Kazanan duruş grubunda biriken uyumun en yüksek akım kaybı: kuş az önce baktığı yere hemen yeniden bakmaz. Varsayım. | V | simülasyon varsayımı |
| `gaze.adaptTauS` | 4 | s | Kazanan duruş grubundaki uyumun sönme zaman sabiti. Varsayım. | V | simülasyon varsayımı |
| `gaze.adaptVisit` | 0,6 | oran | Bir bakışta kazanan grubun uyumunun en yüksek değere yaklaştığı pay. | V | simülasyon varsayımı |
| `gaze.bodyTurn.climbing` | 0,12 | rad | Tırmanan kuşun gövdesinin profilden izleyiciye dönük açısı (çizimle ortak tek sabit, core/world/bodyTurn.ts). Bakış yürütülürken baş bu açıya göre çevrilir. | V | simülasyon varsayımı |
| `gaze.bodyTurn.flying` | 0,6 | rad | Uçan kuşun gövdesinin profilden izleyiciye dönük açısı (çizimle ortak tek sabit, core/world/bodyTurn.ts). Bakış yürütülürken baş bu açıya göre çevrilir. | V | simülasyon varsayımı |
| `gaze.bodyTurn.ground` | 0,3 | rad | Yerdeki kuşun gövdesinin profilden izleyiciye dönük açısı (çizimle ortak tek sabit, core/world/bodyTurn.ts). Bakış yürütülürken baş bu açıya göre çevrilir; harita yine konmuş kuşun açısıyla bağlıdır. | V | simülasyon varsayımı |
| `gaze.bodyTurnRad` | 0,65 | rad | Konmuş kuşun gövdesinin profilden izleyiciye dönük açısı; duruşların ekranda nereye baktığı buna göre bağlanır. Değer çizimle ortak tek sabitten gelir (core/world/bodyTurn.ts). Kuş yerdeyken, uçarken ya da tırmanırken gövdesi başka açıda çizilir; bakış yürütülürken baş o kipin açısına göre çevrilir (gaze.bodyTurn.ground, .flying, .climbing), böylece çizilen baş her kipte haritanın seçtiği yöne bakar. Kalan tek yanılgı: kabının başında yiyen konmuş kuşun gövdesi kaba dönüktür (0,12 rad); iki lokma arasındaki bakışta baş haritanın seçtiğinden 30° daha az izleyiciye döner. Duruşlar başın ileri eksenine göre bağlıdır; çizilen gaganın ucu bu eksenin 21° altındadır. | V | simülasyon varsayımı |
| `gaze.boundSpikes` | 2 | ateşleme | Bir duruş grubunun yarışı kazanması için bu kadar ateşlemeye tek başına önde ulaşması gerekir (iki hücreli grupta: ikisi de ateşlemiş olmalı). Varsayım; tasarımdaki 3 ile hiçbir şey görmeyen kuşun bakış sorularının yalnız %90'ı karara varıyordu, 2 ile %96–98. Bedeli: 2 ile bakışların çoğu haritanın ilk ateşleme dalgasında, ortak baskılayıcı hücreler daha ateşlemeden belirlenir (hiçbir şey görmeyen kuşta baskılayıcılar karardan önce, karara varan bakışların yalnız %26'sında ateşledi). | V | simülasyon varsayımı |
| `gaze.cam.full` | 20 | ateşleme | Kameranın bakış hücrelerinin bir yandaki ateşleme izinin tam sayıldığı düzey. Ölçüldü (10 Aralık 2026, entegre kuş, 6 kuş, eye.test'in odanın bir kenarında kıpırdayan lekesi ve aynası, 12'şer döngü): kıpırdayan yandaki izin ortancası 23,7 (%10'u 8,2'nin altında, en çok 82,6), durgun odada en çok 4,1. 20 ile, eşik 0,35 iken, durgun odada kamera hücreleri hiç ateşlemedi, kıpırdayan karelerin %95,8'inde ateşledi ve beynin bakış yanı (out.gaze) gösterdiği karelerin %97,2'sinde aynı yanı verdi; değer bu yüzden değişmedi. | V | simülasyon varsayımı |
| `gaze.cam.w` | 0,35 | akım | Tam ateşleyen kamera-yanı grubunun, o yanda izleyiciye (odaya) dönük duruşlara verdiği akım. Varsayım. | V | simülasyon varsayımı |
| `gaze.camCells` | 3 | adet | Kameranın her yanı (kuşun baktığı yan ve arkası) için bakış haritasına girdi veren hücre sayısı. | V | simülasyon varsayımı |
| `gaze.cells` | 2 | adet | Her baş duruşu grubundaki hücre sayısı (bakış çok sık sorulduğu için maliyet yüzünden az tutuldu). | V | simülasyon varsayımı |
| `gaze.edgeFall` | 0,1 | akım | En uç iki sütundaki (baş 1,8 rad dönük) hücrelerin eksik uyarılabilirliği: boynun uç dönüşü çoğunlukla bir şey görünce kazanır. Varsayım. | V | simülasyon varsayımı |
| `gaze.episodeMs` | 60 | ms | Bir bakış sorusunun en uzun süresi; bir duruş kazanınca hemen biter. | V | simülasyon varsayımı |
| `gaze.eyeMovedLen` | 0,05 | boy | Göz, yakın çevrenin yön izinin bırakıldığı yerden bu kadar uzaklaştıysa iz silinir: kuş kendisi hareket ettikten sonra eski yönler artık doğru değildir. | V | simülasyon varsayımı |
| `gaze.far.at` | 0,025 | ışık değişimi | Işık değişimi izinin yakın-yön hücrelerini sürmeye başladığı düzey; altında iz bakışı hiç çekmez. Duran imleç ışığı değiştirmez, iz bırakmaz: ölçümde 6 s önce konmuş duran imleç bakışı geçiş yokkenkinden fazla çekmedi. Varsayım; değer ölçümle seçildi. | V | simülasyon varsayımı |
| `gaze.far.full` | 1 | ışık değişimi | Bir yöndeki ışık değişimi izinin (o yönün ışığındaki değişimlerin toplamı, ışık 0..1) sürüşü tam yaptığı düzey. Eşikle tam arasında sürüş izin logaritmasıyla büyür: iki kat uzaktaki imlecin yarı büyüklükteki değişimi sürüşten her yerde aynı adımı düşer. Varsayım. | V | simülasyon varsayımı |
| `gaze.far.w` | 0,55 | oran | Gözün çevresindeki görüntüde ışığın değişiminden kalan iz tamken yakın-yön hücrelerine verdiği sürüş, tektum izinin tam sürüşünün payı olarak. Bu yol gözden uzakta kıpırdayan imleci taşır: çevreyi gören retina (RN) ve tektum (TN) hücreleri 2 boy ve daha uzakta hiç ateşlemez (ölçüldü 11 Aralık 2026). Değer ölçümle seçildi (6 kuş, her hücrede yaklaşık 50 bakış): imleç kuşun arkasından 900 DIP/s ile geçince sonraki bakış o yana yarım boyda %79, 1 boyda %62, 2 boyda %47 gider (geçiş yokken %17); 4 boyda %20, yani bu sayıda denemeyle geçiş yokkenkinden ayırt edilemez (bir standart hata yaklaşık 5 puan). 300 DIP/s ile arkadan %51, %44, %40, %29 (geçiş yokken %27). Kuşun önünden geçen imleçte çekim ölçülemez: kuş zaten bakışlarının yaklaşık %83'ünde önüne bakar (yarım boyda %100, 1 boyda %96, 2 boyda %85, 4 boyda %82). Bakış imlecin yanına gider, imlecin tam yönüne değil (arkadan geçişte imlecin durduğu yerin 45° yakınına giden bakışlar 900 ve 300 DIP/s ile %2-29). Arkadan geçişte pay %80'i aşmaz. Varsayım. | V | simülasyon varsayımı |
| `gaze.holdGain` | 0,4 | akım | Bakışı süren duruş grubunun kendi kendini uyarmasının öteki gruplara karşı verdiği üstünlük: uyum bunu yiyince ya da başka yönde bir şey kıpırdayınca bakış biter. Varsayım. | V | simülasyon varsayımı |
| `gaze.holdTauS` | 2,5 | s | Bakış sürerken o duruş grubunda uyumun birikme zaman sabiti. Varsayım. | V | simülasyon varsayımı |
| `gaze.horizonFall` | 0,05 | akım | Ufuk satırının altındaki ve üstündeki satırların hücrelerinin kaybettiği akım: kendiliğinden bakışlar çoğunlukla ufka yakındır. Varsayım. | V | simülasyon varsayımı |
| `gaze.inhCells` | 4 | adet | Duruş haritasının ortak baskılayıcı hücre sayısı: aynı anda yalnız bir duruş kazanır. | V | simülasyon varsayımı |
| `gaze.near.full` | 6 | ateşleme | Kuşun çevresini gören tektumun bir yöndeki ateşleme izinin tam sayıldığı düzey. Ölçümle ayarlandı (10 Aralık 2026, entegre kuş, 1440 imleç geçişi: gözden 0,1/0,25/0,5/1/2 boy, 300/900/4000 DIP/s, 8 yön, iki yüz, 6 kuş): gözün 0,25-0,5 boy yanından geçen imleçlerde izin en güçlü yöndeki tepe değerinin ortancası 5,93 (0,25 boyda 900 DIP/s ile 6,0, 300 DIP/s ile 10,7; 0,5 boyda 900 DIP/s ile 3,9). Önceki 12 ile böyle bir geçiş yakın-yön hücrelerine tamın ancak yarısı kadar ulaşıyor, bakışı geçişten 0,2 s sonra yalnız 4 puan çekiyordu; 6 ile önündeki imlece %87 (izsiz %71), arkasındakine %49 (izsiz %17). | V | simülasyon varsayımı |
| `gaze.near.kappa` | 6 | üs | Yakın-yön hücrelerinden duruşlara giden bağlantının yön keskinliği: yön farkının kosinüsünün kuvveti (yarı genişlik yaklaşık 27°). | V | simülasyon varsayımı |
| `gaze.near.prune` | 0,01 | oran | Yakın-yön hücrelerinden duruşlara giden bağlardan en güçlüsünün bu payından zayıf olanlar hiç kurulmaz (etkisi olmayan bağlar maliyet yüzünden yok). | V | simülasyon varsayımı |
| `gaze.near.w` | 0,45 | akım | Tam ateşleyen bir yakın-yön grubunun, o yöne en iyi bakan duruş grubuna verdiği akım. Ölçüldü (10 Aralık 2026, entegre kuş, gözün 0,25 boy yanından 900 DIP/s ile geçen imleç, 20 kuş, yakın iz tamı 6 ve eşik 0,35 ile): geçişten 0,2 s sonra kuşun arkasında kalan imlece bakışların payı 0,3 ile %40, 0,45 ile %49, 0,6 ile %58 (izsiz %16-19); önündekine %82, %87, %90 (izsiz %71-73); her üçünde de çekim 1 s içinde söner. Hedef verilmediği için değer değişmedi. Varsayım. | V | simülasyon varsayımı |
| `gaze.nearCells` | 2 | adet | Kuşun kendi çerçevesindeki her yakın yön için bakış haritasına girdi veren hücre sayısı (tektumdaki gibi yön başına iki hücre). | V | simülasyon varsayımı |
| `gaze.noise` | 0,08 | akım | Her duruş grubunun yavaş arka plan girdisinin standart sapması. Kendiliğinden bakışların rastlantısı zar değil, bu girdidir. Varsayım. | V | simülasyon varsayımı |
| `gaze.noiseTauS` | 1 | s | Bu arka plan girdisinin zaman sabiti: iki bakış sorusu arasında ne kadarının unutulduğu. Varsayım. | V | simülasyon varsayımı |
| `gaze.pitchLowest` | -0,35 | rad | En alt satırın baş eğimi (eksi: aşağı). Eski elle yazılmış rastgele bakışın aralığı −0,25..0,3 rad idi. Varsayım. | V | simülasyon varsayımı |
| `gaze.pitchRows` | 3 | adet | Baş duruşu haritasının satır sayısı: aşağı, ufuk, yukarı. | V | simülasyon varsayımı |
| `gaze.pitchStep` | 0,4 | rad | Komşu iki satır arasındaki eğim farkı; satırlar −0,35, 0,05 ve 0,45 rad olur. Varsayım. | V | simülasyon varsayımı |
| `gaze.readLevels` | 64 | basamak | Başın hedefi okunurken bir duruş grubunun hücrelerinin eşiğe ortalama ne kadar yaklaştığının ayırt edildiği basamak sayısı. Hedef, yarışı kazanan grubun ve komşularının ateşlemesinden ve eşik altı uyarılmasından okunur (kazananın sırasından yatay, sütunundan dikey açı); basamak, okumanın hücre potansiyelinin son hanelerindeki yuvarlama farklarına takılmaması içindir ve başın açısında en çok 0,3°lik bir fark yapar. Varsayım. | V | simülasyon varsayımı |
| `gaze.restCurrent` | 1,25 | akım | Duruş hücrelerinin dinlenme akımı: eşiğin üstündedir, hücreler hep etkindir; soru anında hangisinin önde olduğuna bakılır. Varsayım. | V | simülasyon varsayımı |
| `gaze.senseAt` | 0,35 | oran | Giriş hücrelerinin (yakın yön, kamera yanı) ateşlemeye başladığı iz düzeyi, tamın payı olarak. Ölçümle ayarlandı (10 Aralık 2026, gaze.near.full ile aynı 1440 geçiş): imlecin geçmediği yönlerde (geçişin en yakın noktasından 112,5°'den çok ayrı) iz en çok 1,87 (yalnız 0,1 boydan 300 DIP/s ile geçişlerde), 1 boy uzaktan geçişlerde en güçlü yönde en çok 2,0. 0,35 × 6 = 2,1 ile o yönlerin hücreleri geçişlerin %100'ünde susar (0,3 ile %93,3) ve 1-2 boy uzaktaki imleç bakışı hiç çekmez; kamerada eşik 0,35 × 20 = 7, durgun odanın izi en çok 4,1. | V | simülasyon varsayımı |
| `gaze.start` | 0,6 | eşiğin payı | Soru anında duruş hücrelerinin zar potansiyellerinin dağıldığı üst sınır: her hücre ateşleme döngüsünün bir yerindedir. Varsayım. | V | simülasyon varsayımı |
| `gaze.tiltRad` | 0,22 | rad | Harita ufkun bir satır üstünü ya da altını gösterdiğinde başın yana yatışı: gözleri yanda olan kuş yukarı ya da aşağı o yandaki gözünü çevirerek bakar. Varsayım. | V | simülasyon varsayımı |
| `gaze.traceTauS` | 1,5 | s | Görülen bir hareketin bakışı çekebildiği izin sönme zaman sabiti (elle yazılmış 3 saniyelik imleç belleğinin yerine gelir). Varsayım. | V | simülasyon varsayımı |
| `gaze.w.fromInh` | 0,3 | akım | Ortak baskılayıcı hücreden duruş hücrelerine giden baskılayıcı sinapsın ağırlığı. | V | simülasyon varsayımı |
| `gaze.w.self` | 0,25 | akım | Aynı duruş grubundaki hücreler arasındaki uyarıcı sinaps ağırlığı. | V | simülasyon varsayımı |
| `gaze.w.toInh` | 0,4 | akım | Duruş hücresinden ortak baskılayıcı hücreye giden sinapsın ağırlığı. | V | simülasyon varsayımı |
| `gaze.yawStep` | 0,6 | rad | Komşu iki duruş sütunu arasındaki baş dönüşü (34°). İki ve dört sütunluk sıçramalar videodaki 60–70° ve 120–150° baş sıçramalarına denk gelir (BIYOLOJIK-KAYNAKLAR 13. bölüm, "Baş"); değerin kendisi varsayımdır. | V | simülasyon varsayımı |
| `gaze.yawSteps` | 3 | adet | Baş duruşu haritasının öne bakıştan her iki yana uzandığı sütun sayısı (toplam 7 sütun; en uçta baş 1,8 rad döner). | V | simülasyon varsayımı |

## `gut` — Sindirim kanalı

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `gut.absorptionHalfLifeMin` | 25 | dk | Bağırsakta sindirilebilir kuru maddenin emilim yarı ömrü. | V | simülasyon varsayımı |
| `gut.cropCapacityG` | 18 | g | Kursağın alabileceği en fazla içerik kütlesi. | V | simülasyon varsayımı |
| `gut.cropSolidsHalfLifeMin` | 30 | dk | Kursaktaki katı içeriğin mideye geçiş yarı ömrü (mide doluluğu ile yavaşlar). Karşılaştırma: papağanlarda kursağın 2–3 saatte boşaldığı klinik bir açlık kuralıdır, ölçüm değildir (K-zayif). | V | simülasyon varsayımı |
| `gut.cropWaterHalfLifeMin` | 8 | dk | Kursaktaki serbest suyun mideye geçiş yarı ömrü. | V | simülasyon varsayımı |
| `gut.gastricCapacityG` | 10 | g | Midenin (ön mide + taşlık, tek bölme) kapasitesi; doldukça kursak boşalması yavaşlar. | V | simülasyon varsayımı |
| `gut.gastricFreeWaterHalfLifeMin` | 8 | dk | Midede hedef su oranının üstündeki serbest sıvının bağırsağa geçiş yarı ömrü (sıvılar katıdan hızlı geçer). | V | simülasyon varsayımı |
| `gut.gastricHalfLifeMin` | 35 | dk | Mide içeriğinin bağırsağa geçiş yarı ömrü. | V | simülasyon varsayımı |
| `gut.gastricWaterFrac` | 0,55 | oran | Mide içeriğinin hedef su oranı; eksik su vücut suyundan salgılanır. | V | simülasyon varsayımı |
| `gut.motilityActive` | 1,15 | çarpan | Yürüme ve uçuş sırasında sindirim hareketliliği çarpanı. | V | simülasyon varsayımı |
| `gut.motilityRest` | 1 | çarpan | Dinlenme ve bakım etkinliğinde sindirim hareketliliği çarpanı. | V | simülasyon varsayımı |
| `gut.motilitySleep` | 0,6 | çarpan | Uykuda sindirim hareketliliği çarpanı. | V | simülasyon varsayımı |
| `gut.motilityStress` | 1,2 | çarpan | Akut streste sindirim hareketliliğine uygulanan ek çarpan. | V | simülasyon varsayımı |
| `gut.motilityStressThreshold` | 0,6 | 0..1 | Bu stres düzeyinin üstünde akut stres hareketlilik çarpanı devreye girer. | V | simülasyon varsayımı |
| `gut.residueWaterHoldMlPerG` | 3 | mL/g | Bağırsakta kalıntının tuttuğu, emilmeyen su miktarı (g kalıntı başına). | V | simülasyon varsayımı |
| `gut.secretionHalfLifeMin` | 5 | dk | Mide salgısının hedef su oranına yaklaşma yarı ömrü. | V | simülasyon varsayımı |
| `gut.transitHalfLifeMin` | 65 | dk | Sindirilmeyen kalıntının bağırsaktan kloakaya geçiş yarı ömrü. Hiçbir papağanda besin ortalama kalış süresi ölçümü bulunamadı; karşılaştırma değerleri: sultan papağanında kontrast madde geçişi medyan 60 dk (30–120, K-zayif), muhabbet kuşunda baryumlu pelet ve darının tam atılımı 24 ve 27 sa (Experimental Animals 1998;47(3):189–194). | V | simülasyon varsayımı |
| `gut.waterAbsorptionHalfLifeMin` | 15 | dk | Bağırsaktaki serbest suyun emilim yarı ömrü. | V | simülasyon varsayımı |

## `gz` — gz

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `gz.burstTauMs` | 3000 | ms | Bakış yönü hücrelerinin ateşlemesinin bıraktığı izin sönme süresi: kuş başını birkaç saniye sonra kaldırsa da değişimin hangi yanda olduğu okunabilir. Ölçüm: 1200 ms iken tüy bakımını bitirip 3,4 s sonra bakan kuşta iz eşiğin altına düşmüştü (6 kuştan 1). | V | simülasyon varsayımı |
| `gz.cells` | 8 | adet | Her yan için bakış yönü hücresi sayısı. | V | simülasyon varsayımı |
| `gz.gz.w` | 0,6 | akım | İki yanın bakış hücreleri arasındaki baskılayıcı sinaps ağırlığı (yalnızca bir yan kazanır). | V | simülasyon varsayımı |
| `gz.tauMs` | 15 | ms | Bakış yönü hücresinin zar zaman sabiti. | V | simülasyon varsayımı |
| `gz.turnAt` | 8 | ateşleme | Pencere içinde bir yanın öbüründen bu kadar fazla ateşlemesi, başın o yana dönmesi demektir. | V | simülasyon varsayımı |

## `hab` — hab

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `hab.baseline` | 1,2 | 0..1+ | Önem sinyali bu düzeyin altındayken kullanılan refleks sinapsı zayıflar; 1 üstünde olduğu için her kullanım zayıflatır, önemli bulunan (güçlü) irkilme daha az. | V | simülasyon varsayımı |
| `hab.eligTauMs` | 200 | ms | Refleks sinapsında birlikte etkinlik izinin sönme zaman sabiti (alışma, uyaranın hemen ardında olur). | V | simülasyon varsayımı |
| `hab.minGain` | 0,3 | çarpan | Alışmış bir refleks sinapsının doğuştan ağırlığına göre inebileceği en düşük değer (refleks tümüyle kaybolmaz). | V | simülasyon varsayımı |
| `hab.rate` | 0,0002 | 1/güncelleme | Refleksin uzun süreli alışma hızı: lif ile irkilme hücresi birlikte etkin olduğunda sinapsın, birlikte etkinlik izinin birim değeri başına zayıflaması. | V | simülasyon varsayımı |
| `hab.recoverDays` | 10 | gün | Alışmış refleks sinapsının doğuştan ağırlığına geri dönme zaman sabiti (kendiliğinden geri gelme). | V | simülasyon varsayımı |

## `health` — Sağlık

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `health.bcsFreeBand` | 0,5 | puan | Kondisyon puanının 3’ten bu kadar sapması sağlığı etkilemez. | V | simülasyon varsayımı |
| `health.bcsFullBand` | 2 | puan | Kondisyon puanının 3’ten bu kadar sapması beslenme göstergesini sıfırlar. | V | simülasyon varsayımı |
| `health.declineTauDays` | 2 | gün | Sağlığın kötüleşme zaman sabiti. | V | simülasyon varsayımı |
| `health.floor` | 0,15 | 0..1 | Sağlık göstergesinin koruyucu tabanı (v1’de ölüm yok; hastalık davranışı görünür). | V | simülasyon varsayımı |
| `health.hydrationDeficitFull` | 0,1 | oran | Su eksiği bu orana ulaşınca su durumu göstergesi sıfırdır. | K-zayıf | Kuş yoğun bakım kaynağı (VIN): %5 su eksiği kısa deri kıvrımı ve kuru göz, %10 kalıcı deri kıvrımı ve hafif hipotermi, %15 derin halsizlik ve çöküş. Klinik tahminlerdir, deney eşiği değildir; eşik olarak kullanımı varsayım. Arama özetleri |
| `health.hydrationDeficitStart` | 0,05 | oran | Su eksiği bu oranı aşınca su durumu göstergesi düşmeye başlar. | K-zayıf | Kuş yoğun bakım kaynağı (VIN): %5 su eksiği kısa deri kıvrımı ve kuru göz, %10 kalıcı deri kıvrımı ve hafif hipotermi, %15 derin halsizlik ve çöküş. Klinik tahminlerdir, deney eşiği değildir; eşik olarak kullanımı varsayım. Arama özetleri |
| `health.hygieneFreeLevel` | 0,5 | 0..1 | Ortam temizliği bu düzeyin üstündeyken sağlığı etkilemez (günlük temizlenen bir ortamda bir günlük, kurumakta olan dışkı); altında doğrusal olarak 0’a iner. | V | simülasyon varsayımı |
| `health.partTauDays` | 1,5 | gün | Temizlik ve stres göstergelerinin maruziyete yaklaşma zaman sabiti. | V | simülasyon varsayımı |
| `health.recoveryTauDays` | 5 | gün | Sağlığın iyileşme zaman sabiti. | V | simülasyon varsayımı |
| `health.sleepNeedH` | 9 | sa | Kayan günlük uyku bu sürenin altına inerse uyku göstergesi düşer. Papağanda uyku süresi ile sağlık arasında ölçülmüş bir ilişki bulunamadı. | V | simülasyon varsayımı |
| `health.sleepWindowH` | 24 | sa | Kayan uyku toplamının üstel pencere uzunluğu. | V | simülasyon varsayımı |
| `health.wDietQuality` | 0,1 | ağırlık | Genel sağlıkta 7 günlük diyet kalitesinin ağırlığı. | V | simülasyon varsayımı |
| `health.wHydration` | 0,35 | ağırlık | Genel sağlıkta su durumunun ağırlığı. | V | simülasyon varsayımı |
| `health.wHygiene` | 0,1 | ağırlık | Genel sağlıkta ortam temizliğinin ağırlığı. | V | simülasyon varsayımı |
| `health.wNutrition` | 0,45 | ağırlık | Genel sağlıkta beslenme durumunun ağırlığı. | V | simülasyon varsayımı |
| `health.wSleep` | 0,1 | ağırlık | Genel sağlıkta uyku yeterliliğinin ağırlığı. | V | simülasyon varsayımı |
| `health.wStress` | 0,1 | ağırlık | Genel sağlıkta süregen stresin ağırlığı. | V | simülasyon varsayımı |

## `hop` — Sıçrama (bacaklar)

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `hop.crouchS` | 0,1 | s | Sıçramadan önce çömelmenin, konduktan sonra doğrulmanın süresi. Ölçülen en yakın kuş kaya tavuğu: kalkıştan önce 0,10–0,16 s. Jako için ölçülmüş değer bulunamadı. | V | simülasyon varsayımı |
| `hop.legPeakBw` | 4,2 | vücut ağırlığı | Bacakların sıçrarken ve konarken verebildiği en büyük kuvvet; bunu aşan geçiş sıçranmaz. En yakın kütledeki kuşun ölçüsü: 551 g kaya tavuğu 4,21 (Biology Open 2014). Jako için ölçülmüş sıçrama kuvveti bulunamadı. | V | simülasyon varsayımı |
| `hop.legReachLen` | 0,26 | boy | Ayak yerden kesilirken kalçanın ayaktan uzaklığı: bacağın itişteki yolu, çömelmiş boydan buraya kadardır. Çizimdeki bacağın açılabildiği boydan (0,281) alındı; jakoda ölçülmedi. | V | simülasyon varsayımı |

## `hpa` — hpa

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `hpa.fearFrom` | 0,2 | 0..1 | Korku (önem vericisi) ancak bu düzeyin üstündeyken bedenin gerilimini yükseltir: stres ekseninin eşiği irkilmeninkinden yüksektir. | V | simülasyon varsayımı |
| `hpa.fearGain` | 0,5 | 1/s | Korkunun eşiği (hpa.fearFrom) aşan her birimi için bedenin stres düzeyinin saniyede artma miktarı: gerilimi, irkilmenin kendisi değil, ardından kalan korku sürdükçe yükseltir. | V | simülasyon varsayımı |
| `hpa.gain` | 0,02 | 1/s | Uyarılma düzeyi tamken bedenin stres düzeyinin saniyede artma miktarı. | V | simülasyon varsayımı |

## `hs` — hs

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `hs.adaptInc` | 0,3 | akım | Baş silkme üreteci hücresinin her ateşlemede biriken uyum akımı (silkmeden sonra bir süre susma). | V | simülasyon varsayımı |
| `hs.adaptTauMs` | 20000 | ms | Baş silkme üretecinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `hs.burstTauMs` | 100 | ms | Baş silkme üretecinin ateşlemesinin ölçüldüğü pencere. | V | simülasyon varsayımı |
| `hs.cells` | 8 | adet | Baş silkme üreteci hücre sayısı (yer değiştirme davranışı; Pepperberg 1999, 10. bölüm). | V | simülasyon varsayımı |
| `hs.drive` | 0,8 | akım | Baş silkme üreteci hücrelerinin dinlenmedeki sürekli girdisi (uyarılabilirlik); gürültüyle birlikte ara sıra eşiği aşar. | V | simülasyon varsayımı |
| `hs.hs.p` | 0,5 | olasılık | Baş silkme üreteci hücrelerinin birbirine bağlanma olasılığı. | V | simülasyon varsayımı |
| `hs.hs.w` | 0,8 | akım | Baş silkme üreteci hücreleri arasındaki sinaps ağırlığı (ateşlemeyi bir silkmede eşzamanlar). | V | simülasyon varsayımı |
| `hs.noise` | 0,45 | akım | Baş silkme üreteci hücrelerindeki akım gürültüsünün standart sapması (ara sıra kendiliğinden silkme). | V | simülasyon varsayımı |
| `hs.salGain` | 0,4 | akım | Önem vericisi (ürkmeyle yükselen) tamken baş silkme üreteci hücrelerinin girdisine eklenen akım: verici sürdükçe hücreler daha kolay ateşler, ürken kuş ardından başını daha sık silker. Pepperberg 1999, 10. bölüm (davranış); bağlantı ve değer model. | V | simülasyon varsayımı |
| `hs.shakeAt` | 5 | ateşleme | Pencere içinde bu kadar ateşleme bir baş silkmeyi başlatır. | V | simülasyon varsayımı |

## `hunger` — Açlık ve tokluk

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `hunger.circMax` | 1,25 | çarpan | Gün içi beslenme ritminin zirve çarpanı (sabah ve ikindi sonu). Yabani jakolarda sayısal sabah/akşam beslenme zirvesi bulunamadı; yalnız şafak ve alacakaranlıkta toplu tüneme ve ötme nitel olarak bilinir. İki zirveli eğri Meyer papağanına benzetmeyle varsayımdır. | V | simülasyon varsayımı |
| `hunger.circMin` | 0,8 | çarpan | Gün içi beslenme ritminin en düşük çarpanı. | V | simülasyon varsayımı |
| `hunger.circPeak1AfterOnH` | 0,75 | sa | Sabah beslenme zirvesinin ışıklar açıldıktan sonraki zamanı. | V | simülasyon varsayımı |
| `hunger.circPeak2BeforeOffH` | 3 | sa | İkindi beslenme zirvesinin ışıklar kapanmadan önceki zamanı. | V | simülasyon varsayımı |
| `hunger.circWidthH` | 1,5 | sa | Beslenme zirvelerinin genişliği (Gauss standart sapması). | V | simülasyon varsayımı |
| `hunger.fatDefMax` | 0,5 | oran | Yağ eksiği bileşeninin üst sınırı. | V | simülasyon varsayımı |
| `hunger.fatDefMin` | -0,5 | oran | Yağ fazlası bileşeninin alt sınırı (iştahı azaltır). | V | simülasyon varsayımı |
| `hunger.gutFullG` | 6 | g | Kursak + mide içeriği bu kütleye ulaşınca boşluk bileşeni sıfır olur. | V | simülasyon varsayımı |
| `hunger.illAppetiteMin` | 0,6 | çarpan | Sağlık koruyucu tabandayken iştah çarpanı (hastalıkta iştahsızlık). | V | simülasyon varsayımı |
| `hunger.wEnergy` | 0,55 | ağırlık | Açlık sinyalinde kısa süreli enerji rezervi eksiğinin ağırlığı. | V | simülasyon varsayımı |
| `hunger.wFat` | 0,6 | ağırlık | Açlık sinyalinde yağ deposu eksiğinin (veya fazlasının) ağırlığı; uzun dönem kilo dengesini sağlar. | V | simülasyon varsayımı |
| `hunger.wGut` | 0,3 | ağırlık | Açlık sinyalinde kursak ve mide boşluğunun ağırlığı. | V | simülasyon varsayımı |

## `hypo` — hypo

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `hypo.cellNoise` | 0,08 | akım | GnRH, VIP ve POM hücrelerinin akım gürültüsü (aynı girdiye her seferinde aynı yanıt olmasın). | V | simülasyon varsayımı |
| `hypo.cells` | 12 | adet | Hipotalamus devresinde her hücre grubunun hücre sayısı. | V | simülasyon varsayımı |
| `hypo.episodeMs` | 150 | ms | Her yavaş adımda hipotalamus hücrelerinin ateşlemesinin sayıldığı süre. | V | simülasyon varsayımı |
| `hypo.everyS` | 300 | s | Hipotalamus hücrelerinin bir bölümünün aralığı (hormonların zaman sabitleri bir saat ve üstü; arada son ateşleme geçerli kalır). | V | simülasyon varsayımı |
| `hypo.fullCurrent` | 3 | akım | GnRH ve VIP hücrelerinin çıktısının tam (1) sayıldığı sabit akımdaki ateşleme hızı bu akıma göre ölçülür. | V | simülasyon varsayımı |
| `hypo.gnihBase` | 0,6 | akım | GnIH hücrelerinin kendi uyarılabilirliği (gündüz, sakin kuşta eşiğin altında). | V | simülasyon varsayımı |
| `hypo.gnihDark` | 0,6 | akım | Karanlığın (melatonin) GnIH hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.gnihStress` | 0,8 | akım | Stresin (kortikosteron) GnIH hücrelerine verdiği akım (stres 1 iken). | V | simülasyon varsayımı |
| `hypo.gnrhMatureDrive` | 0,85 | akım | Ergen GnRH-I hücresinin kendi uyarılabilirliği (olgunluk 1 iken); tek başına eşiğin altında. | V | simülasyon varsayımı |
| `hypo.pomBase` | 0,55 | akım | POM hücrelerinin oestradiolsüz kendi uyarılabilirliği. | V | simülasyon varsayımı |
| `hypo.pomE2` | 0,5 | akım | Oestradiolün tepe düzeyinde POM hücrelerine eklediği uyarılabilirlik (steroid duyarlı hücreler). | V | simülasyon varsayımı |
| `hypo.skin.adaptInc` | 0,25 | akım | Mekanoreseptör her ateşlediğinde biriken uyum akımı: süren dokunmada ateşleme kendiliğinden azalır (kuşlarda hızlı uyumlu deri reseptörleri; kaynak açılmadı). | V | simülasyon varsayımı |
| `hypo.skin.adaptTauMs` | 800 | ms | Mekanoreseptörlerin uyum akımının sönme zaman sabiti; dokunma bitince duyarlılığın geri gelişi. | V | simülasyon varsayımı |
| `hypo.skin.feelMaxS` | 2 | s | Bir seferde hissedilen en uzun basınç: ana süreç temas büyüdükçe çeyrek saniyede bir bildirir; daha uzun bir bildirim (takılan program) bu kadar hissedilir, dakikalarca koşulmaz. | V | simülasyon varsayımı |
| `hypo.skin.pressCurrent` | 2,5 | akım | Kloaka derisine değen temasın mekanoreseptörlerde oluşturduğu uyarı akımı (sabit basınç; varsayım). | V | simülasyon varsayımı |
| `hypo.skin.recoverMs` | 3000 | ms | Yorulan reseptör sinapsının kaynaklarını geri kazanma zaman sabiti. | V | simülasyon varsayımı |
| `hypo.skin.use` | 0,3 | oran | Reseptörden aktarım hücresine sinapsın her ateşlemede tükettiği kaynak payı (sinaps yorgunluğu). | V | simülasyon varsayımı |
| `hypo.vipBase` | 0,55 | akım | VIP hücrelerinin kendi uyarılabilirliği. | V | simülasyon varsayımı |
| `hypo.w.brood` | 1,2 | akım | Kuluçka lekesine değen yumurtaları taşıyan dokunma hücrelerinin VIP hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.w.cavity` | 0,5 | akım | Kovuğun içinde olmayı taşıyan hücrelerin POM hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.w.gnih` | 0,6 | akım | GnIH hücrelerinin tam etkinliğinin GnRH hücrelerini baskılayan akımı. | V | simülasyon varsayımı |
| `hypo.w.mate` | 0,6 | akım | Yakındaki eşin görüntüsünü taşıyan hücrelerin POM hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.w.p4` | 1,6 | akım | Progesteron duyarlı hücrelerin tam etkinliğinin GnRH hücrelerine verdiği akım (olgun folikülün olumlu geri beslemesi, LH dalgası). | V | simülasyon varsayımı |
| `hypo.w.photo` | 0,2 | akım | Uzun gün (derin beyin fotoreseptörleri, T3) hücrelerinin tam etkinliğinin GnRH hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.w.photoVip` | 0,3 | akım | Uzun gün hücrelerinin VIP hücrelerine verdiği akım (uzun günde prolaktin biraz artar). | V | simülasyon varsayımı |
| `hypo.w.pomGnrh` | 0,85 | akım | POM (medial preoptik) hücrelerinin tam etkinliğinin GnRH hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.w.pomVip` | 0,2 | akım | POM hücrelerinin VIP hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.w.prl` | 1,1 | akım | Prolaktin duyarlı baskılayıcı hücrelerin tam etkinliğinin GnRH hücrelerini baskılayan akımı (kuluçkada yumurtlama durur). | V | simülasyon varsayımı |
| `hypo.w.skin` | 4 | akım | Kloaka derisi mekanoreseptörlerinin aktarım hücrelerine (TCH) verdiği akım, sinaps yorulmadan önce. | V | simülasyon varsayımı |
| `hypo.w.touch` | 0,45 | akım | Kloaka derisinden gelen aktarım hücrelerinin (TCH) POM hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `hypo.warmMs` | 50 | ms | Sayımdan önce hücrelerin o anki girdilerle ısındığı süre (sayılmaz). | V | simülasyon varsayımı |

## `idle` — Tünekte bekleme

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `idle.minDwellS` | 2 | s | Çevreyi izlemenin başka davranışa bırakılmadan önceki en kısa süresi. | V | simülasyon varsayımı |

## `ill` — Halsizlik davranışı

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ill.healthStart` | 0,85 | 0..1 | Sağlık bu düzeyin altına inince halsizlik davranışı başlar; koruyucu tabanda en güçlüdür. | V | simülasyon varsayımı |
| `ill.sickRestFrom` | 0,35 | 0..1 | Halsizlik bu düzeyi aşınca dinlenme kabarık tüylü, çökük, gözleri yarı kapalı duruşla geçer. | V | simülasyon varsayımı |

## `iris` — İris rengi

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `iris.adultMonths` | 42 | ay | İris tonunun erişkin soluk sarıya (1,0) ulaştığı yaş. | V | simülasyon varsayımı |
| `iris.tone12mo` | 0,35 | 0..1 | 12 aylık kuşta iris tonu (açık gri). | V | simülasyon varsayımı |
| `iris.tone24mo` | 0,65 | 0..1 | 24 aylık kuşta iris tonu (saman rengi). | V | simülasyon varsayımı |

## `kidney` — Böbrek ve idrar

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `kidney.diuresisHalfLifeMin` | 20 | dk | Fazla vücut suyunun idrarla atılma yarı ömrü (sulu yem sonrası poliüri). | V | simülasyon varsayımı |
| `kidney.diuresisOnsetFrac` | 0,001 | oran | Vücut suyu referansın bu oranı kadar üstüne çıkınca fazlası idrarla atılır. | V | simülasyon varsayımı |
| `kidney.mineralHalfLifeMin` | 240 | dk | Emilen minerallerin idrarda çözünen madde olarak atılma yarı ömrü. | V | simülasyon varsayımı |
| `kidney.proteinNFrac` | 0,16 | g/g | Proteinin azot oranı (ders kitabı değeri, bu oturumda doğrulanmadı). | V | simülasyon varsayımı |
| `kidney.soluteNMassFrac` | 0,467 | g/g | Ürat dışı azotlu atığın (üre eşdeğeri) azot kütle oranı (doğrulanmadı). | V | simülasyon varsayımı |
| `kidney.urateLagHalfLifeMin` | 180 | dk | Yıkılan protein azotunun ürata dönüşüp kloakaya ulaşma yarı ömrü. | V | simülasyon varsayımı |
| `kidney.uricAcidNFrac` | 0,75 | oran | Atılan azotun ürik asit (ürat) olarak çıkan payı; kalanı (amonyak, üre) idrarda çözünür. | K-zayıf | Kuşlarda idrar azotunun ~%60–80’i ürik asittir, kalanı çoğunlukla amonyak ve üre (klinik patoloji kaynağı, kuşlar genelinde; papağan ölçümü yok). Aralığın ortası alındı; ikinci doğrulama, arama özetleri |
| `kidney.uricAcidNMassFrac` | 0,333 | g/g | Ürik asidin azot kütle oranı (ders kitabı değeri, doğrulanmadı). | V | simülasyon varsayımı |
| `kidney.urineMlPerGUrate` | 5 | mL/g | Su durumu normalken g ürat başına zorunlu sıvı idrar hacmi. | V | simülasyon varsayımı |
| `kidney.urineMlPerGUrateDry` | 3 | mL/g | Susuz kalmış kuşta g ürat başına sıvı idrar hacmi (su tasarrufu; yalnız yönü desteklenir, büyüklüğü varsayımdır). | V | simülasyon varsayımı |

## `l` — l

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `l.adaptInc` | 0,01 | akım | İşitsel ön işlem hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `l.adaptTauMs` | 600 | ms | İşitsel ön işlem hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `l.ncm.p` | 0,12 | olasılık | Bir ön işlem hücresinin bir bellek hücresine bağlanma olasılığı (rastgele; ses örüntüsü kodunu bu verir). | V | simülasyon varsayımı |
| `l.ncm.recoverMs` | 1000 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `l.ncm.sigma` | 1 | ln | Bu log-normal dağılımın genişliği. | V | simülasyon varsayımı |
| `l.ncm.use` | 0,02 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı. | V | simülasyon varsayımı |
| `l.ncm.w` | 0,25 | akım | Bu bağlantıdaki sinaps ağırlıklarının ortancası (ağırlıklar log-normal dağılır: çoğu zayıf, birkaçı çok güçlü). | V | simülasyon varsayımı |
| `l.ncm.wMax` | 2 | akım | Bu bağlantıda bir sinapsın alabileceği en büyük ağırlık. | V | simülasyon varsayımı |
| `l.perBand` | 4 | adet | Her frekans bandındaki işitsel ön işlem hücresi sayısı. | V | simülasyon varsayımı |
| `l.seq.p` | 0,12 | olasılık | Bir ön işlem hücresinin bir sıra hücresine hızlı sinapsla bağlanma olasılığı (şu an duyulan ses). | V | simülasyon varsayımı |
| `l.seq.recoverMs` | 400 | ms | Hızlı sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `l.seq.sigma` | 0,7 | ln | Sıra hücresine giden sinaps ağırlıklarının log-normal dağılımının genişliği. | V | simülasyon varsayımı |
| `l.seq.use` | 0,4 | oran | Hızlı sinapsın her ateşlemede tükettiği kaynak oranı. | V | simülasyon varsayımı |
| `l.seq.w` | 0,25 | akım | Bu hızlı bağlantıdaki sinaps ağırlıklarının ortancası (log-normal); tek başına hücreyi eşiğin üstünde tutmaz. | V | simülasyon varsayımı |
| `l.seq.wMax` | 1 | akım | Hızlı bağlantıda bir sinapsın alabileceği en büyük ağırlık. | V | simülasyon varsayımı |
| `l.sleepInhibition` | 0,6 | akım | Uykuda işitsel ön işlem hücrelerine verilen baskılayıcı akım (talamik kapı). | V | simülasyon varsayımı |
| `l.tauMs` | 12 | ms | İşitsel ön işlem hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `lc` — lc

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `lc.adaptInc` | 0,25 | akım | Uyarılma hücresinin her ateşlemede biriken uyum akımı (kısa patlama, sonra susma). | V | simülasyon varsayımı |
| `lc.adaptTauMs` | 1500 | ms | Uyarılma hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `lc.cells` | 20 | adet | Uyarılma çekirdeğindeki hücre sayısı. | V | simülasyon varsayımı |
| `lc.tauMs` | 15 | ms | Uyarılma hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `learn` — learn

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `learn.baseline` | 0,1 | 0..1 | Önem sinyalinin bu düzeyin altında kaldığı durumda birlikte etkin sinapslar zayıflar (sonuçsuz sese alışma), üstünde güçlenir. | V | simülasyon varsayımı |
| `learn.consolidateDays` | 30 | gün | Pekişme: sinapsın geri döndüğü değer, bu zaman sabitiyle sinapsın o anki ağırlığına yaklaşır. Uzun süre tutulan bir değişikliğin bir kısmı böylece kalıcı olur; unutma tek bir sabit süre değildir. | V | simülasyon varsayımı |
| `learn.driftDays` | 5 | gün | Bir sinapsın döndüğü değere (doğuştan ya da pekişmiş ağırlığına) geri dönme zaman sabiti (öğrenilenin taze kısmının unutulması). | V | simülasyon varsayımı |
| `learn.eligTauMs` | 3000 | ms | Birlikte etkinlik izinin sönme zaman sabiti (bir sesin ardından gelen olayla ilişkilendirilebildiği süre). | V | simülasyon varsayımı |
| `learn.maxGain` | 2 | çarpan | Bir sinapsın doğuştan ağırlığının en fazla kaç katına çıkabileceği. | V | simülasyon varsayımı |
| `learn.rate` | 0,003 | 1/güncelleme | Öğrenme hızı: birlikte etkinlik izi ve önem sinyalinin birim değeri başına ağırlık değişimi. | V | simülasyon varsayımı |

## `lf` — lf

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `lf.cx.w` | 0,07 | akım | Karmaşık kenar hücresinden geniş alanlı hücreye sinaps ağırlığı (orta kazançta). Dilim 5a'dan beri tek başına zayıf; ikinci girdi merkezin altındaki yerlerin hareket izi (fm.lf.w). Masadaki kişiye bakarken bu hücrelerin kazanca göre hızı: hareket izi olmadan 0 / 0 / 0,5 / 4,1 Hz, izle 0,1 / 0,4 / 2,3 / 8,7 Hz (tohum 7, ölçüldü). Değer bu ayarla bantlar geçtiği için; kaynaktan değil. | V | simülasyon varsayımı |
| `lf.fe.w` | 10 | akım | Şekil kenar hücresinden geniş alanlı hücreye sinaps ağırlığı (orta kazançta). Foveanın kenar hücreleri geniş alanlı hücrelere artık yalnız şekil kenar hücreleri üzerinden, az önce kıpırdamış yerden ulaşır (dilim 5a). Masadaki kişiye bakarken bu geniş alanlı hücreler ortalama 15 Hz, hareket izi kesilince 1 Hz (tohum 7, ölçüldü). | V | simülasyon varsayımı |
| `lf.fg.block` | 6 | adet | Foveanın ışık hücrelerinin bir geniş alanlı hücrede toplandığı blok (bu kadar kare x bu kadar kare). Dilim 5a'dan beri bu geniş alanlı hücrelere ışık hücreleri girmiyor: ışığı bütün foveanın ortalamasına göre ölçtükleri için yüzün ardındaki duvar onların söylediğini değiştiriyordu. Hücreler kaldı (tanıma belleğinin sinapsları ve kayıt değişmesin diye); artık onları figürün renk hücreleri besliyor (lf.fk.w): blok sayısı kadar özellik, altı tür x foveanın dört satır bandı. | V | simülasyon varsayımı |
| `lf.fk.w` | 1,5 | akım | Figür renk hücresinden geniş alanlı hücreye sinaps ağırlığı (orta kazançta): foveanın dört satır bandından (yukarıdan aşağı) birindeki bir renk türü bir geniş alanlı hücre özelliği. Bu hücreler dilim 5a'dan önce foveanın ışığını topluyordu. Değer ölçümle: 2'de koyu tenli C foveanın kenarında A kadar tanıdık okundu, 1,25'te B'yi görmüş kuş B'nin her görünüşünü C'ninkilerden önde tutmadı; 1,5 ve 1,75 iki tanıma testinin bütün bantlarını üç tohumda geçti (TEST-SONUCLARI). Kaynaktan değil. | V | simülasyon varsayımı |
| `lf.gainStep` | 2 | çarpan | Bir özelliğin geniş alanlı hücreleri arasında kazanç oranı (her hücre bir öncekinin bu kadar katı). | V | simülasyon varsayımı |
| `lf.gains` | 4 | adet | Geniş alanlı hücrelerde her özellik için farklı kazançlı hücre sayısı: zayıf bir özelliği yüksek kazançlı, güçlü bir özelliği düşük kazançlı hücre ayırt eder. | V | simülasyon varsayımı |
| `lf.norm` | 0,8 | oran | Geniş alanlı hücrelerde bölücü düzgeleme (normalization): bir kaynağın (karmaşık kenar ya da şekil kenar hücreleri) her hücresi, o kaynağın bütün özelliklerinin geniş alanlı hücrelerini ortalama özelliğin bu katı kadar baskılar. Hücre böylece kendi özelliğinin ötekilere göre gücüne yanıt verir (bir yüzün düzeni), bütün görüntünün parlaklığına ya da keskinliğine az (Carandini ve Heeger 2012, Nat. Rev. Neurosci. 13: 51–62). Kat model varsayımı. | V | simülasyon varsayımı |
| `lf.tauMs` | 15 | ms | Geniş alanlı hücrenin zar zaman sabiti. | V | simülasyon varsayımı |
| `lf.ws.block` | 4 | adet | Foveanın kenar hücrelerinin bir geniş alanlı hücrede toplandığı blok (bu kadar yer x bu kadar yer). | V | simülasyon varsayımı |

## `lights` — Işık saatleri

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `lights.maxNightH` | 14 | sa | Kullanıcının ayarlayabileceği en uzun karanlık süre. | V | simülasyon varsayımı |
| `lights.minNightH` | 8 | sa | Kullanıcının ayarlayabileceği en kısa karanlık süre. | V | simülasyon varsayımı |

## `md` — md

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `md.fast.w` | 0,8 | akım | Kendi karesinin retina hücresinden hareket yönü hücresine hızlı sinaps ağırlığı; tek başına eşiğe varmaz. | V | simülasyon varsayımı |
| `md.gz.w` | 0,1 | akım | Sola (sağa) hareket hücresinden sol (sağ) bakış hücresine sinaps ağırlığı: baş kayan şeyin peşinden döner. | V | simülasyon varsayımı |
| `md.slow.w` | 0,045 | akım | Hareketin geldiği komşu karenin retina hücresinden yavaş (NMDA tipi) sinaps ağırlığı; tek başına eşiğe varmaz. Az önce komşuda olan şey şimdi bu karedeyse ikisi birlikte hücreyi ateşler. | V | simülasyon varsayımı |
| `md.tauMs` | 10 | ms | Hareket yönü hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `micro` — Mikro hareketler

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `micro.bothWingsS` | 3 | s | İki kanadı birden sırtın üstüne kaldırmanın süresi (keada birkaç saniye). | V | simülasyon varsayımı |
| `micro.headShakePerMin` | 0,3 | 1/dk | Uyanık kuşta dakikadaki ortalama baş silkme sayısı. | V | simülasyon varsayımı |
| `micro.headShakeS` | 0,6 | s | Baş silkmenin süresi. | V | simülasyon varsayımı |
| `micro.rouseS` | 1,2 | s | Tüyleri kabartıp silkelemenin süresi. | V | simülasyon varsayımı |
| `micro.tailWagS` | 0,8 | s | Kuyruk sallamanın süresi. | V | simülasyon varsayımı |
| `micro.wingStretchS` | 5 | s | Bir yandaki kanadı ve bacağı germenin süresi (keada yaklaşık 5 s; jakoda ölçüm bulunmadı). | K-zayıf | Potts 1976, Notornis 23:303 (kafeste kea; okundu 23 Aralık 2026) |
| `micro.yawnS` | 1,2 | s | Esnemenin süresi. | V | simülasyon varsayımı |

## `mor` — mor

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `mor.cellNoise` | 0,12 | akım | İsteme hücrelerinin milisaniyelik akım gürültüsü (aynı kaba her bakışta aynı lokmayı seçmesin). | V | simülasyon varsayımı |
| `mor.cells` | 10 | adet | Lokma devresinde her yem türü için görme hücresi ve isteme hücresi sayısı. | V | simülasyon varsayımı |
| `mor.driftDays` | 60 | gün | Uzun süre görülmeyen bir yemin öğrenilmiş değerinin doğuştaki değere dönme zaman sabiti. | V | simülasyon varsayımı |
| `mor.episodeMs` | 200 | ms | Bir lokmaya bakışta görülen yemlerin hücrelerinin yarıştığı süre. | V | simülasyon varsayımı |
| `mor.expectMax` | 3 | akım | Bir yemin öğrenilmiş beklentisinin sürpriz hücrelerinden en çok çekebileceği akımın ölçeği. | V | simülasyon varsayımı |
| `mor.expectRate` | 0,0001 | 1/güncelleme | Görülen yemin sürpriz hücrelerini baskılayan beklenti temaslarının öğrenme hızı. | V | simülasyon varsayımı |
| `mor.learnMaxGain` | 3 | kat | Bu bağların doğuştaki ağırlığının en çok kaç katına çıkabileceği. | V | simülasyon varsayımı |
| `mor.learnMinGain` | 0,4 | kat | Bu bağların doğuştaki ağırlığının en az kaç katına inebileceği. | V | simülasyon varsayımı |
| `mor.learnRate` | 0,00012 | 1/güncelleme | Görülen yemden isteme hücrelerine giden bağların, sürpriz sinyaliyle öğrenme hızı. | V | simülasyon varsayımı |
| `mor.optionRest` | 0,6 | akım | İsteme hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `mor.readFromMs` | 60 | ms | Yarışta ateşlemelerin sayılmaya başlandığı an (öncesi devrenin oturması). | V | simülasyon varsayımı |
| `mor.seeBase` | 0,5 | akım | Kapta az da olsa görülen bir yemin görme hücrelerine eşiğin üstünde verdiği akım. | V | simülasyon varsayımı |
| `mor.seeGain` | 0,3 | akım | Kabın görülen yüzünü bütünüyle kaplayan bir yemin görme hücrelerine buna eklediği akım. | V | simülasyon varsayımı |
| `mor.tasteCells` | 8 | adet | Lokma devresinde her tat özelliğinin (yağ, şeker, çıtırlık) hücre sayısı. | V | simülasyon varsayımı |
| `mor.tirePerBite` | 0,012 | akım | Yutulan her lokmanın o yemin isteme hücrelerini yorduğu akım (çok yenen yem bir süre daha az istenir). | V | simülasyon varsayımı |
| `mor.tireTauMin` | 40 | dk | O yorgunluğun geçme zaman sabiti. | V | simülasyon varsayımı |
| `mor.w.colour` | 0,2 | akım | Canlı rengin doğuştan çekiciliği: renk canlılığı 1 olan yemin isteme hücrelerine eklenen akım. | V | simülasyon varsayımı |
| `mor.w.see` | 0,5 | akım | Görülen yemin, hiç tadılmamışken, kendi isteme hücrelerine verdiği akım (renk çekiciliği ayrı). | V | simülasyon varsayımı |
| `mor.w.taste` | 0,6 | akım | Bir tat özelliği tam uyarılmışken sürpriz hücrelerine ilettiği akım; bireyin doğuştan tat duyarlılığıyla çarpılır. | V | simülasyon varsayımı |
| `mor.wander` | 0,03 | akım | Her bakışta her yemin isteme hücrelerine düşen ortak, rastgele arka plan akımının sapması (beynin sürüp giden etkinliği; bakıştan bakışa değişir). | V | simülasyon varsayımı |

## `mot` — mot

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `mot.activationMs` | 10 | ms | Kasın kuvvetinin kurulma zaman sabiti: ateşleme kasın kalsiyumunu bir anda değil bu sürede açar, kuvvet bir milisaniyede kurulmaz (gevşemesi mot.muscleTauMs). Boyun kaslarının çekişi önce bundan geçer (22 Aralık 2026, §195). | K-zayıf | Zajac 1989; Winters 1990: etkinleşme 10 ms, sönme 40 ms (insan iskelet kası; OpenSim "First-Order Activation Dynamics" ve "Thelen 2003 Muscle Model" belgelerinde aktarılır). Kuşta ölçülmüş değer bulunmadı. |
| `mot.cellSpread` | 0,05 | akım | Motor devre hücreleri arasındaki bireysel eşik farkı (±). | V | simülasyon varsayımı |
| `mot.cellTauMs` | 10 | ms | Evre ve kas havuzu hücrelerinin zar zaman sabiti. | V | simülasyon varsayımı |
| `mot.cmdCurrent` | 1,6 | akım | Seçilen eylemin komut hücrelerine verilen sürekli akım (beyin sapı komutu). | V | simülasyon varsayımı |
| `mot.contactReach` | 0,97 | oran | Gaga ucunun kaptaki alma noktasına doğru yolunun bu payında gaga suya değer (alma noktası yüzeyin biraz altında). | V | simülasyon varsayımı |
| `mot.drainPerS` | 2,5 | 1/s | Baş tam yukarıdayken ağızdaki suyun saniyede boşalma payı (yerçekimi; baş eğimine göre azalır). Akan su yutulur: akış durduğunda (ağız boşaldı ya da baş indi) akmış olan su bir yudum olarak bedene geçer. | V | simülasyon varsayımı |
| `mot.driftDays` | 20 | gün | Öğrenilmiş uzanma ağırlığının doğuştan değerine dönme zaman sabiti. | V | simülasyon varsayımı |
| `mot.eligTauMs` | 300 | ms | Birlikte etkin olmuş bir evre ve kas havuzu sinapsının öğrenmeye açık kaldığı süre. | V | simülasyon varsayımı |
| `mot.fullRateHz` | 100 | Hz | Bir kas havuzu hücresinin tam kasılma sayılan ateşleme hızı. | V | simülasyon varsayımı |
| `mot.graspFill` | 3 | 1/açıklık | Gaga ucu yemdeyken gaganın her birim kapanma hareketinin lokmayı kavrama payı (1: lokma tutuldu). | V | simülasyon varsayımı |
| `mot.groupCells` | 4 | adet | Motor devrede her hücre grubundaki (komut, evre, duyu, kas havuzu) hücre sayısı. | V | simülasyon varsayımı |
| `mot.gutWaveSd` | 0,3 | log | O dalgaların duyu liflerinin kazancında yarattığı değişkenlik (logaritmik standart sapma): lokmalar arası duraklama her seferinde başka uzunlukta. Ölçülmedi. | V | simülasyon varsayımı |
| `mot.gutWaveTauMs` | 6000 | ms | Yemek borusu ve kursağın yavaş kasılma dalgalarının (gerim duyu liflerinin ateşlemesini değiştiren) zaman sabiti. Ölçülmedi. | V | simülasyon varsayımı |
| `mot.impactGain` | 0,1 | s | Gaga suya değdiği andaki hızın hata sinyaline çevrilme katsayısı (sert değme uzanmayı zayıflatır). | V | simülasyon varsayımı |
| `mot.ingestTauS` | 33 | s | Yutulan lokmanın yemek borusu ve kursak duyu hücrelerindeki uyarısının sönme zaman sabiti (lokma aşağı indikçe). Ölçülmedi; lokmalar arası duraklamanın uzunluğunu bu ve komut akımı belirler. | V | simülasyon varsayımı |
| `mot.jawAdaptInc` | 0,08 | akım | Çene açıcı ve kapayıcı havuz hücrelerinin ateşleme başına uyum akımı; iki havuzun sırayla çalışmasını (açma-kapama döngüsünü) bu verir. | V | simülasyon varsayımı |
| `mot.jawAdaptTauMs` | 120 | ms | Çene havuzlarının uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `mot.lapFill` | 1,2 | 1/açıklık | Gaga suda iken çenenin her birim açılıp kapanma hareketinin ağzı doldurma payı. | V | simülasyon varsayımı |
| `mot.leadMin` | 0,15 | oran | Bir evre grubunun yürüyen evre sayılması için gereken en düşük etkinlik (tam ateşlemenin payı). | V | simülasyon varsayımı |
| `mot.learnMaxGain` | 3 | çarpan | Uzanma sinapsının doğuştan ağırlığının en çok kaç katına çıkabileceği. | V | simülasyon varsayımı |
| `mot.learnMinGain` | 0,3 | çarpan | Uzanma sinapsının doğuştan ağırlığının en az kaç katına inebileceği. | V | simülasyon varsayımı |
| `mot.learnRate` | 0,001 | akım | Uzanma sinapslarının hata başına değişim hızı. | V | simülasyon varsayımı |
| `mot.morselTurnSd` | 0,8 | oran | Lokmanın oturuşundan sapmasının ölçeği (standart sapma). Dönmüş lokmada gaganın her hareketi işin 1/(1+\|sapma\|) payını yapar: aynı lokma hiçbir zaman tıpatıp aynı sürede işlenmez. Ölçülmedi. | V | simülasyon varsayımı |
| `mot.morselTurnTauMs` | 4000 | ms | Gagada tutulan lokmanın dil ve gagayla döndürülürken oturuşunun yavaş değişiminin zaman sabiti (milisaniyelik adımla). Ölçülmedi. | V | simülasyon varsayımı |
| `mot.muscleTauMs` | 40 | ms | Kas kasılmasının ateşlemeyi izleme zaman sabiti. | V | simülasyon varsayımı |
| `mot.neckMassMs` | 40 | ms | Baş-boyun kütlesinin ilk gecikmesi: kasların çekişi bu zaman sabitiyle kurulur, baş da çekişi mot.neckTauMs ile izler; baş yola hızsız çıkar, hızlanır (17 Aralık 2026). Elle, kaynaksız (V). | V | simülasyon varsayımı |
| `mot.neckTauMs` | 100 | ms | Baş ve boynun kasların istediği yere varma zaman sabiti (kütle ve sürtünme). | V | simülasyon varsayımı |
| `mot.noise` | 0,12 | akım | Motor devre hücrelerinin milisaniyelik akım gürültüsü (standart sapma); aynı hareketin hiçbir zaman tıpatıp aynı olmamasının kaynağı. | V | simülasyon varsayımı |
| `mot.phaseAdaptInc` | 0,006 | akım | Bir evre hücresinin her ateşlemesinde biriken uyum (yorulma) akımı; evre bu yüzden kendi kendine söner. | V | simülasyon varsayımı |
| `mot.phaseAdaptTauMs` | 1500 | ms | Evre hücrelerinin uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `mot.quickMinSamples` | 20 | sayı | Kaba adımda (hızlı ileri, uygulama kapalıyken geçen zaman) devrenin hücreleri koşmak yerine kendi ölçtüğü ortalamalarla ilerlemesi için her ölçüden gereken en az örnek; daha azken hücreler koşar. | V | simülasyon varsayımı |
| `mot.quickWindow` | 50 | sayı | Devrenin kendi sürelerini ortalarken baktığı son örnek sayısı (yürüyen ortalamanın penceresi). | V | simülasyon varsayımı |
| `mot.residueCurrent` | 3,2 | akım | Gaga kenarlarındaki kalıntı tamken kalıntı duyu hücrelerine giden akım; hücreler eşiği aşınca ateşler, kalıntı azalınca susar. Ölçülmedi. | V | simülasyon varsayımı |
| `mot.residuePerMorsel` | 0,25 | oran | Yutulan her lokmadan sonra gaga kenarlarında kalan kalıntı payı (0..1; tam 1). Ölçülmedi; yemin yapışkanlığına göre değişmesi gerekir. | V | simülasyon varsayımı |
| `mot.senseCurrent` | 1,8 | akım | Tam etkin bir duyu hücresine (gaga ucu değdi, ağız dolu) verilen akım. | V | simülasyon varsayımı |
| `mot.spindleFull` | 0,25 | oran | Başın kasların istediği yerden bu kadar uzakta olduğu konum hatasında boyun kas iğcikleri tam ateşler (yolun payı). Gaga silmede de böyle: baş, sürtme kaslarının çektiği yana bu kadar varmamışken o yanın iğcikleri tam ateşler ve ara hücreleri üzerinden öbür yarım-merkezi tutar (24 Aralık 2026). Elle, kaynaksız (V). | V | simülasyon varsayımı |
| `mot.stallGap` | 0,02 | oran | Daldırmada gaga bir boyun zaman sabiti boyunca yolunun bu payından az ilerlemiş ve suya değmemişse uzanma kısa kalmış sayılır (hata hücreleri ateşler). | V | simülasyon varsayımı |
| `mot.swallowPerS` | 8 | 1/s | Dil ve yutak kasları tam kasılınca bir lokmanın saniyede yutulan payı (katı lokma suya benzemez, akıtılmaz, itilir). Ölçülmedi. | V | simülasyon varsayımı |
| `mot.w.bolus` | 3 | akım | Ağızda işlenmiş lokma varken ağız hücrelerinin yutma evresine ilettiği akım (yutma refleksi lokmayla tetiklenir ve komuttan bağımsız sürer). | V | simülasyon varsayımı |
| `mot.w.chain` | 0,6 | akım | Bir evrenin sıradaki evreye ilettiği zayıf akım. | V | simülasyon varsayımı |
| `mot.w.cmd` | 1,4 | akım | Komut grubunun ilk evreye (daldırma) ilettiği akım (grup tam ateşlerken, hücre başına). | V | simülasyon varsayımı |
| `mot.w.cmdOther` | 0,55 | akım | Komut grubunun öteki evrelere ilettiği akım. | V | simülasyon varsayımı |
| `mot.w.fromInh` | 2 | akım | Ortak baskılayıcı hücrelerin her evre grubuna ilettiği baskı. | V | simülasyon varsayımı |
| `mot.w.held` | 1,5 | akım | Gagada lokma tutulurken tutma hücrelerinin işleme evresine ilettiği akım (lokma işlenene kadar evreyi açık tutar). | V | simülasyon varsayımı |
| `mot.w.ingestHold` | 2 | akım | Yutulan lokmanın yemek borusu ve kursak duyu hücrelerinin yeme komut hücrelerine verdiği baskı: uyarı yeterince sönene kadar yeni lokmaya uzanılmaz (lokmalar arası duraklama). | V | simülasyon varsayımı |
| `mot.w.jawCross` | 3 | akım | Çene açıcı ve kapayıcı havuzların ara hücreler üzerinden birbirine verdiği baskı. | V | simülasyon varsayımı |
| `mot.w.jawDrive` | 1,4 | akım | Yalama evresinin çene açıcı ve kapayıcı havuzlara ilettiği sürekli akım (döngüyü süren). | V | simülasyon varsayımı |
| `mot.w.jawInter` | 2 | akım | Bir çene havuzunun kendi ara (baskılayıcı) hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `mot.w.mouth` | 1,5 | akım | Ağız dolunca ağız hücrelerinin kaldırma evresine ilettiği akım. | V | simülasyon varsayımı |
| `mot.w.pool` | 3 | akım | Bir evre grubunun doğuştan bağlı olduğu kas havuzuna ilettiği akım (uzanma, geri çekme, baş kaldırma, çene sürücüsü). | V | simülasyon varsayımı |
| `mot.w.self` | 1 | akım | Bir evre grubunun kendi hücrelerine ilettiği akım (evreyi sürdüren öz-uyarım). | V | simülasyon varsayımı |
| `mot.w.spindle` | 3 | akım | Boyun kas iğciklerinin evrelere baskısı: baş kasların istediği yere varmadan sıradaki evre başlamaz (kalkarken dalma, yalama, uzanma, kavrama; inerken yalama, kaldırma, kavrama, yutma). Bir evre ötekine zamanla değil, duyu gelince geçer (17 Aralık 2026). Elle, kaynaksız (V). | V | simülasyon varsayımı |
| `mot.w.toInh` | 0,6 | akım | Evre gruplarının ortak baskılayıcı hücrelere ilettiği akım. | V | simülasyon varsayımı |
| `mot.w.touch` | 1,5 | akım | Gaga ucu suya değince dokunma hücrelerinin yalama evresine ilettiği akım. | V | simülasyon varsayımı |
| `mot.w.touchEnd` | 4 | akım | Gaga ucunun dokunması, ara hücreler üzerinden süren dalmayı ya da uzanmayı söndürür: sıradaki evreyi açan duyu süreni de kapatır (17 Aralık 2026). Elle, kaynaksız (V). | V | simülasyon varsayımı |
| `mot.w.wipeCross` | 5 | akım | Sol ve sağ sürtme havuzlarının ara hücreler üzerinden birbirine verdiği baskı. | V | simülasyon varsayımı |
| `mot.w.wipeDrive` | 1,4 | akım | Kalıntı duyu hücrelerinin sol ve sağ sürtme havuzlarına verdiği akım. | V | simülasyon varsayımı |
| `mot.wipeAdaptInc` | 0,22 | akım | Sürtme havuzu hücrelerinin ateşleme başına uyum akımı artışı (yorulan taraf öbürüne bırakır). | V | simülasyon varsayımı |
| `mot.wipeAdaptTauMs` | 150 | ms | Sürtme havuzlarının uyum akımının sönme zaman sabiti (sağ-sol sürtmenin hızını belirler). | V | simülasyon varsayımı |
| `mot.wipePerTurn` | 0,08 | oran | Gaga katı bir yere değerken başın yana dönüşünün tam açıklığı başına silinen kalıntı payı. Ölçülmedi. | V | simülasyon varsayımı |
| `mot.wipeYawShare` | 0,4 | oran | Sürtme hücreleri tam etkinken başın yana dönüşünün, baş dönüşü açıklığının payı. Ölçülmedi; video ile ayarlanacak. | V | simülasyon varsayımı |
| `mot.wiringJitter` | 0,25 | oran | Motor devre sinapslarının doğuştan ağırlıklarının bireysel oransal dağılımı (±). | V | simülasyon varsayımı |
| `mot.workPerS` | 12 | açıklık/s | Yemin işleme süresinin her saniyesine düşen gaga hareketi (açılıp kapanma yolu): lokma bu kadar hareketle işlenir. Gaganın olağan çalışma hızı ölçülerek ayarlanır. | V | simülasyon varsayımı |

## `moult` — Tüy dökümü

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `moult.annualDurationDays` | 120 | gün | Sonraki yıllık tüy değişimlerinin süresi. | V | simülasyon varsayımı |
| `moult.annualStartDay` | 150 | gün | Sonraki yıllık tüy değişimlerinin yaş yılı içindeki başlangıç günü. | V | simülasyon varsayımı |
| `moult.firstDurationDays` | 270 | gün | İlk tüy değişiminde bir tüy bölgesinin tamamen yenilenme süresi. | V | simülasyon varsayımı |
| `moult.firstStartMaxMonths` | 24 | ay | İlk tüy değişiminin başlayacağı en geç yaş (bireysel, tohumlu rastgele). | V | simülasyon varsayımı |
| `moult.firstStartMinMonths` | 11 | ay | İlk tüy değişiminin başlayabileceği en erken yaş. | V | simülasyon varsayımı |
| `moult.growingFrac` | 0,12 | oran | Tüy değişimi sürerken bir bölgede eksik veya büyüyen tüylerin payı. | V | simülasyon varsayımı |
| `moult.wingStartTailFrac` | 0,15 | oran | Kuyruk yenilenmesi bu orana ulaşınca kanat tüyleri de değişmeye başlar. | V | simülasyon varsayımı |

## `move` — Hareket (yürüme, tırmanma, sıçrama)

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `move.arriveEpsLen` | 0,02 | boy | Hedefe bu kadar yakınsa kuş yer değiştirmez. | V | simülasyon varsayımı |
| `move.climbCadenceHz` | 1,2 | Hz | Tırmanmada adım döngüsü sıklığı. | V | simülasyon varsayımı |
| `move.climbMps` | 0,06 | m/s | Direkte tırmanma hızı. | V | simülasyon varsayımı |
| `move.flightMps` | 1,6 | m/s | Uçuşta seyir hızı. | V | simülasyon varsayımı |
| `move.sidestepCadenceHz` | 1,6 | Hz | Yan adımda adım döngüsü sıklığı. | V | simülasyon varsayımı |
| `move.sidestepMps` | 0,05 | m/s | Tünekte yan adım hızı. | V | simülasyon varsayımı |
| `move.turnLen` | 0,5 | boy | Tünekte bu mesafeden uzun yan adımda kuş gidiş yönüne döner. | V | simülasyon varsayımı |
| `move.walkCadenceHz` | 1,5 | Hz | Yürümede adım döngüsü sıklığı. | V | simülasyon varsayımı |
| `move.walkMps` | 0,12 | m/s | Zeminde yürüme hızı. | V | simülasyon varsayımı |

## `na` — na

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `na.perBurst` | 4 | ateşleme | Hücre başına bu kadar ateşleme, uyarılma düzeyini (noradrenalin benzeri) 1 artırır. | V | simülasyon varsayımı |
| `na.tauMs` | 3000 | ms | Uyarılma düzeyinin sönme zaman sabiti. | V | simülasyon varsayımı |

## `ncm` — ncm

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ncm.adaptInc` | 0,05 | akım | İşitsel bellek hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `ncm.adaptTauMs` | 400 | ms | İşitsel bellek hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `ncm.dm.p` | 0,15 | olasılık | Bellek hücresinin çağrı üretecine bağlanma olasılığı (duyulan ses çağrıyı kolaylaştırır). | V | simülasyon varsayımı |
| `ncm.dm.w` | 0,18 | akım | Bu bağlantının ağırlığı. | V | simülasyon varsayımı |
| `ncm.ei.p` | 0,3 | olasılık | Uyarıcı bellek hücresinin baskılayıcı hücreye bağlanma olasılığı. | V | simülasyon varsayımı |
| `ncm.ei.w` | 1 | akım | Uyarıcıdan baskılayıcıya sinaps ağırlığı. | V | simülasyon varsayımı |
| `ncm.exc` | 300 | adet | İşitsel bellek alanındaki uyarıcı hücre sayısı. | V | simülasyon varsayımı |
| `ncm.ie.p` | 0,5 | olasılık | Baskılayıcı hücrenin uyarıcı bellek hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `ncm.ie.w` | 0,04 | akım | Baskılayıcıdan uyarıcıya sinaps ağırlığı (geri besleme baskısı). | V | simülasyon varsayımı |
| `ncm.inh` | 60 | adet | İşitsel bellek alanındaki baskılayıcı hücre sayısı. | V | simülasyon varsayımı |
| `ncm.lc.p` | 0,3 | olasılık | Bellek hücresinin uyarılma hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `ncm.lc.recoverMs` | 120000 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `ncm.lc.silentP` | 0,15 | olasılık | Doğuştan bağlı olmayan bir bellek hücresi–uyarılma hücresi çiftinde sessiz temas (akım taşımayan, öğrenmeyle güçlenebilen sinaps) bulunma olasılığı; yeni bir sesin uyarıcı olmayı öğrenebilmesi için. Böyle bir temas en çok doğuştan bir sinaps kadar güçlenir. | V | simülasyon varsayımı |
| `ncm.lc.use` | 0,06 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı (aynı sesin dakikalar içinde yinelenmesine kısa süreli alışma). | V | simülasyon varsayımı |
| `ncm.lc.w` | 1,3 | akım | Bu bağlantının doğuştan ağırlığı (yeni her ses uyarıcıdır). | V | simülasyon varsayımı |
| `ncm.tauMs` | 15 | ms | İşitsel bellek alanı uyarıcı hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `near` — near

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `near.birdContrast` | 0,6 | 0..1 | Öbür kuşun ana hattının kapladığı yönün ışığındaki değişim oranı (16 Aralık 2026). Gri bir kuş masaüstünün çoğu zemininde imleç kadar keskin değil, ama büyük; değer varsayım (V). | V | simülasyon varsayımı |
| `near.dirs` | 24 | adet | Gözün, kuşun ekrandaki çevresini gördüğü yön dilimi sayısı: gözün çevresindeki düzlem bu kadar eşit açılı dilime bölünür; bir dilimin ışığı, o yönde bir şeyin ne kadar yer kapladığıdır. | V | simülasyon varsayımı |
| `near.eyeForwardFlyLen` | 0,17 | boy | Uçan kuşta gözün gövde merkezinin önündeki uzaklığı (aynı iskelet, uçuşta, kanatlar kapalı: 0,168). | V | simülasyon varsayımı |
| `near.eyeForwardLen` | 0,23 | boy | Konmuş ya da yerde duran kuşta gözün ayak noktasının önündeki uzaklığı. Masaüstünün çizdiği deri altı iskeletin dinlenme duruşunda ölçüldü (10 Aralık 2026: 0,228). | V | simülasyon varsayımı |
| `near.eyeUpFlyLen` | 0,3 | boy | Uçan kuşta gözün gövde merkezinin üstündeki yüksekliği (aynı ölçüm: 0,298). | V | simülasyon varsayımı |
| `near.eyeUpLen` | 0,54 | boy | Konmuş ya da yerde duran kuşta gözün ayak noktasının üstündeki yüksekliği (aynı ölçüm: 0,540). | V | simülasyon varsayımı |
| `near.frameMs` | 10 | ms | Gözün ışığı topladığı süre: imlecin bu süredeki yolu tek görüntüde birleşir, hızlı geçen şey bulanık görünür. Varsayım (kuşların titreşimi ayırt etme sıklığının insandan yüksek olduğu bilinir; değer doğrulanmadı). | V | simülasyon varsayımı |
| `near.pointerContrast` | 0,8 | 0..1 | İmlecin kapladığı yönün ışığındaki değişim oranı (siyah kenarlı beyaz ok her zeminde belirgin sayıldı). | V | simülasyon varsayımı |
| `near.pointerRadiusLen` | 0,04 | boy | Fare imlecinin göze göre büyüklüğü: aynı alanı kaplayan dairenin yarıçapı (205 DIP boyundaki kuşta 8 DIP). Windows oku yaklaşık 12 x 19 piksel görünür (doğrulanmadı); kullanıcının imleç boyu okunmuyor. | V | simülasyon varsayımı |
| `near.stillS` | 1 | s | İmlecin bir önceki örneği bundan eskiyse imleç arada durmuş sayılır ve yeni yerinde belirir (çizim tarafı da bu sürede hızı sıfır gönderir). | V | simülasyon varsayımı |
| `near.thingContrast` | 0,4 | 0..1 | Öbür kuşun kaplarının kapladığı yönün ışığındaki değişim oranı (16 Aralık 2026). Varsayım (V). | V | simülasyon varsayımı |

## `nx` — nx

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `nx.cellTauMs` | 15 | ms | Ayrıca belirtilmeyen hücrelerin zar zaman sabiti. | V | simülasyon varsayımı |
| `nx.excTauMs` | 5 | ms | Uyarıcı sinaps akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `nx.fastCellTauMs` | 8 | ms | Baskılayıcı (hızlı) hücrelerin zar zaman sabiti. | V | simülasyon varsayımı |
| `nx.inhTauMs` | 8 | ms | Baskılayıcı sinaps akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `nx.plasticEveryMs` | 50 | ms | Öğrenebilen sinapsların ağırlıklarının güncellenme aralığı. | V | simülasyon varsayımı |
| `nx.refMs` | 2 | ms | Bir hücrenin ateşledikten sonra yeniden ateşleyemediği süre. | V | simülasyon varsayımı |
| `nx.slowTauMs` | 150 | ms | Yavaş uyarıcı sinapsların (NMDA tipi alıcılardaki gibi) akımının sönme zaman sabiti; bir sesin izi bu kadar sürer. | V | simülasyon varsayımı |
| `nx.startRamp` | 0,9 | eşiğin payı | Sürekli uyarılan bir girdi grubunun hücreleri bir karar sorusunun başında zar potansiyellerine eşit aralıklarla dağıtılır: i. hücre (i + 0,5) / n çarpı bu değer. Her hücre ateşleme döngüsünün başka bir yerindedir, hiçbiri eşikte başlamaz. Karar, yer ve bakış devrelerinin hücrelerinin soru başındaki ortak başlangıç düzenidir; kuşun ne yapacağını seçmez, yalnız benzetimin bir soruyu nereden başlattığıdır. Varsayım (eskiden kodda 0,9 olarak yazılıydı; değer değişmedi). | V | simülasyon varsayımı |
| `nx.traceTauMs` | 20 | ms | İki hücrenin "birlikte etkin" sayılması için kullanılan etkinlik izinin sönme zaman sabiti. | V | simülasyon varsayımı |

## `offline` — Kapalı zaman politikası

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `offline.caretakerCleanHygiene` | 0,6 | 0..1 | Simüle edilen bakıcı temizlik göstergesi bu düzeyin altına inince dışkıları temizler. | V | simülasyon varsayımı |
| `offline.caretakerFoodG` | 40 | g | Simüle edilen bakıcının kabı tamamladığı pelet miktarı. | V | simülasyon varsayımı |
| `offline.caretakerMinFoodG` | 10 | g | Simüle edilen bakıcı yem bu miktarın altına inince kabı tamamlar. | V | simülasyon varsayımı |
| `offline.caretakerMinWaterMl` | 60 | mL | Simüle edilen bakıcı su bu miktarın altına inince kabı tazeler. | V | simülasyon varsayımı |
| `offline.chunkS` | 3600 | s | Gerçeğe yakın modda simüle edilen bakıcının kapları denetleme aralığı. | V | simülasyon varsayımı |
| `offline.fatFloorFrac` | 0,5 | oran | Kapalı kalınan süre yağ deposunu referansın bu oranının altına düşüremez. | V | simülasyon varsayımı |
| `offline.healthFloor` | 0,5 | 0..1 | Kapalı kalınan süre sağlığı bu düzeyin altına düşüremez. | V | simülasyon varsayımı |
| `offline.nearRealMaxDays` | 14 | gün | Gerçeğe yakın modda kapalı kalınan sürenin simüle edilen en fazla kısmı. | V | simülasyon varsayımı |
| `offline.trustDecayMax` | 0,02 | 0..1 | Bakım modunda kalıcı güvenin toplam azalmasının üst sınırı. | V | simülasyon varsayımı |
| `offline.trustDecayPerDay` | 0,002 | 1/gün | Bakım modunda kalıcı güvenin günlük azalması. | V | simülasyon varsayımı |

## `orient` — orient

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `orient.arousalAt` | 0,25 | 0..1 | Uyarılma düzeyi bunu aşınca kuş durup dinler. | V | simülasyon varsayımı |
| `orient.gapS` | 3 | s | Kulaktan bu kadar süre ses bilgisi gelmezse beynin işitme kısmı dinlenmeye geçer. | V | simülasyon varsayımı |
| `orient.holdS` | 1 | s | Dinleme duruşunun, uyarılma düzeyine yeniden bakılana kadar sürdüğü süre. | V | simülasyon varsayımı |
| `orient.pitchRad` | 0,18 | rad | Dinlerken başın yukarı kalkma açısı. | V | simülasyon varsayımı |
| `orient.tiltRad` | 0,32 | rad | Dinlerken başın yana eğilme açısı (tek gözle bakış). | V | simülasyon varsayımı |

## `pg` — pg

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `pg.adaptInc` | 0,3 | akım | Alıştırma üreteci hücresinin her ateşlemede biriken uyum akımı (bir ıslıktan sonra bir süre susma). | V | simülasyon varsayımı |
| `pg.adaptTauMs` | 60000 | ms | Alıştırma üretecinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `pg.burstTauMs` | 100 | ms | Alıştırma üretecinin ateşlemesinin ölçüldüğü pencere. | V | simülasyon varsayımı |
| `pg.cells` | 8 | adet | Alıştırma üreteci hücre sayısı: yeni öğrenilen sesi, çoğunlukla yalnızken, ıslıkla alıştırma (Pepperberg 1999, 12. bölüm). | V | simülasyon varsayımı |
| `pg.companyCut` | 0,3 | akım | Dikkat vericisi (canlı biri görülüyor) tamken alıştırma üreteci hücrelerinin girdisinden düşülen akım: alıştırma çoğunlukla yalnızken. Pepperberg 1999, 12. bölüm (davranış); değer model. | V | simülasyon varsayımı |
| `pg.drive` | 0,6 | akım | Alıştırma üreteci hücrelerinin, yeni bir şey öğrenilmemişken sürekli girdisi (eşiğin epey altında: alıştırılacak bir şey yoksa ıslık çıkmaz). | V | simülasyon varsayımı |
| `pg.noise` | 0,45 | akım | Alıştırma üreteci hücrelerindeki akım gürültüsünün standart sapması. | V | simülasyon varsayımı |
| `pg.pg.p` | 0,5 | olasılık | Alıştırma üreteci hücrelerinin birbirine bağlanma olasılığı. | V | simülasyon varsayımı |
| `pg.pg.w` | 0,8 | akım | Alıştırma üreteci hücreleri arasındaki sinaps ağırlığı (ateşlemeyi bir ıslıkta eşzamanlar). | V | simülasyon varsayımı |
| `pg.urgeGain` | 0,27 | akım | Ses belleğinin yeni aldığı şey (alıştırma isteği) tamken alıştırma üreteci hücrelerine eklenen girdi. | V | simülasyon varsayımı |
| `pg.whistleAt` | 5 | ateşleme | Pencere içinde bu kadar ateşleme bir alıştırma ıslığını başlatır. | V | simülasyon varsayımı |

## `place` — place

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `place.birdCurrent` | 0,05 | akım | Tam uyarılmış bir kuş görme grubunun bu seyrek bağlarla bir gitme grubuna verdiği ortalama akım. | V | simülasyon varsayımı |
| `place.birdMaxGain` | 6 | çarpan | Kuş görme hücrelerinden gelen sinapsların doğuştan ağırlığına göre üst sınırı (doğuştan çok zayıf oldukları için geniş). | V | simülasyon varsayımı |
| `place.birdMinGain` | 0,5 | çarpan | Kuş görme hücrelerinden gelen sinapsların doğuştan ağırlığına göre alt sınırı. | V | simülasyon varsayımı |
| `place.birdP` | 0,06 | olasılık | Bir kuş görme hücresinin bir gitme hücresine doğuştan bağlı olma olasılığı (yerden bağımsız, seyrek). | V | simülasyon varsayımı |
| `place.boundSpikes` | 12 | adet | Yarışı, bu kadar ateşlemeye ilk ulaşan gitme grubu kazanır; süre içinde hiçbiri ulaşamazsa ya da ikisi aynı anda ulaşırsa kuş bir yere gitmez. | V | simülasyon varsayımı |
| `place.bowlSamples` | 8 | adet | Bir kabın içindekinin (yem, su) yüzeyine gözden bakılırken yüzey boyunca alınan örnek sayısı (optik). | V | simülasyon varsayımı |
| `place.cellNoise` | 0,05 | akım | Her gitme hücresinin adım başına hızlı akım gürültüsü (standart sapma); hücreleri eşzamanlı ateşlemekten çıkarır. | V | simülasyon varsayımı |
| `place.columns` | 12 | adet | Oda genişliği boyunca yer alanı sayısı (her yükseklik katında bu kadar hücre grubu). | V | simülasyon varsayımı |
| `place.companyFarLen` | 6 | boy | Öbür kuş bu uzaklığın dışındaysa yakınlık yoktur (0); arada doğrusal. | V | simülasyon varsayımı |
| `place.companyNearLen` | 1,5 | boy | Öbür kuş bu uzaklığın içindeyse yakınlık tamdır (1). | V | simülasyon varsayımı |
| `place.daCells` | 4 | adet | Yer devresinin ödül hücresi sayısı. | V | simülasyon varsayımı |
| `place.daTonicCurrent` | 1,15 | akım | Ödül hücrelerinin dinlenim akımı. | V | simülasyon varsayımı |
| `place.driftDays` | 10 | gün | Öğrenilen ağırlıkların doğuştan değerine dönme zaman sabiti. | V | simülasyon varsayımı |
| `place.episodeMs` | 120 | ms | Bir yer seçimi anının süresi. | V | simülasyon varsayımı |
| `place.fieldCells` | 6 | adet | Her yer alanı için görme, kuş görme, gitme, "buradayım" ve tehlike gruplarının her birindeki hücre sayısı; yakınlık ve alarm hücreleri de bu kadardır. | V | simülasyon varsayımı |
| `place.food.driftDays` | 10 | gün | Yem (su) belleğinin, bir daha yem bulunmazsa sessizliğe dönme zaman sabiti. Varsayım. | V | simülasyon varsayımı |
| `place.food.learnRate` | 0,0001 | oran | Yem (su) belleğinin temaslarının, karar devresinin ödül sinyali başına değişim hızı. Varsayım. | V | simülasyon varsayımı |
| `place.food.memoryMax` | 0,5 | akım | Açlık (susuzluk) hücrelerinden gitme gruplarına giden, başta sessiz öğrenen temasların açlık tamken bir alana verebileceği en çok akım: yem bulunan yerin belleği. Varsayım. | V | simülasyon varsayımı |
| `place.food.seeCurrent` | 0,85 | akım | Bir alanın YEM (SU) hücrelerine, o alandan gaganın ulaştığı bir kapta yem (su) tam görülürken gözden gelen akım. Tek başına eşiğin altında kalır (en kolay ateşleyen hücrenin payıyla birlikte 1'in altında): görmek tek başına onları ateşletmez. Varsayım. | V | simülasyon varsayımı |
| `place.food.w.go` | 0,6 | akım | Tam ateşleyen bir YEM (SU) grubunun kendi alanının gitme grubuna verdiği akım; görülen durma yerinin verdiği akımla (place.w.see.*) aynı büyüklükte. Doğuştan bağ: kaynak yok, varsayım. | V | simülasyon varsayımı |
| `place.food.w.need` | 0,85 | akım | Açlık (susuzluk) hücreleri tam ateşlerken her YEM (SU) hücresine verdiği akım. Tek başına eşiğin altında kalır: ihtiyaç tek başına onları ateşletmez; görmeyle birlikte ateşletir (çakışma). Varsayım. | V | simülasyon varsayımı |
| `place.food.w.seek` | 5 | akım | Karar devresinin yeme (içme) kanalı tam ateşlerken yer devresinin açlık (susuzluk) hücrelerine verdiği akım: kuşun peşine düştüğü şey, onu arayan hücreleri yukarıdan aşağı sürer; bedenin ihtiyacından gelen akıma eklenir. Büyüklüğü: kararı kazanan bir kanalın okunan en küçük ateşlemesi (~0,2) hücreleri tek başına eşiğe getirir; kuş yemeye (içmeye) karar verdiyse, gördüğü kap yarışta onu çeker. Doğuştan bağ: kaynak yok, varsayım. | V | simülasyon varsayımı |
| `place.foodFullDeg` | 6 | derece | Bir kabın içinde görülen yem ya da su yüzeyi gözde bu kadar açı kaplayınca görme tamdır (1); küçüğü oranla. Varsayım: kendi tüneğinden kendi kabına bakan gözde dolu kabın yüzeyi yaklaşık bu kadar açı kaplar. | V | simülasyon varsayımı |
| `place.fullLen` | 0,1 | boy | Bir yer alanında bu kadar boş durma yeri görülünce o alanın görme hücreleri tam uyarılır. | V | simülasyon varsayımı |
| `place.goStart` | 0,6 | eşik | Bir seçim anının başında her gitme hücresinin zar potansiyeli 0 ile bu değer arasında rastgeledir (hücreler aynı anda başlamaz). | V | simülasyon varsayımı |
| `place.groundLen` | 0,12 | boy | Ayak noktası zeminden en çok bu kadar yukarıdaysa yer, zemin katındadır. | V | simülasyon varsayımı |
| `place.inhCells` | 8 | adet | Gitme gruplarını yarıştıran baskılayıcı hücre sayısı. | V | simülasyon varsayımı |
| `place.learnMaxGain` | 1,4 | çarpan | Öğrenen bir sinapsın doğuştan ağırlığına göre üst sınırı. | V | simülasyon varsayımı |
| `place.learnMinGain` | 0,8 | çarpan | Öğrenen bir sinapsın doğuştan ağırlığına göre alt sınırı. | V | simülasyon varsayımı |
| `place.learnRate` | 0,0001 | oran | Ödül sinyali başına öğrenen sinapsların değişim hızı. | V | simülasyon varsayımı |
| `place.lowLen` | 1,2 | boy | Ayak noktası zeminden bu kadar yukarıya kadar olan yer alçak kattadır; üstü yüksek kat. | V | simülasyon varsayımı |
| `place.mem.forgetDays` | 7 | gün | Kap yeri belleğinin, orada bir daha su (yem) görülmezse sessizliğe dönme zaman sabiti. Kaynak bulunamadı; varsayım (V). | V | simülasyon varsayımı |
| `place.mem.learnRate` | 0,08 | oran | Yer hücrelerinden SUB (YEB) hücrelerine giden temasların, o hücreye gelen öğretici sinyal (+1 o alandan ulaşılan bir kapta su görülüyor, -1 o alandan bir kabın ulaşılacağı her yer görülüyor ve orada kap yok) ve Hebb izi başına değişim hızı. Ölçümle ayarlandı (22 Aralık 2026, tohum 7, tek devre): bir yarışta tam görülen su, o alanın belleğine tavanın yaklaşık yarısını yazar (0,001 ile 0,0064'ünü); tek bakışta öğrenme. Varsayım (V). | V | simülasyon varsayımı |
| `place.mem.mapCurrent` | 1,2 | akım | Yer hücrelerinin (YER, alan başına grup; hipokampus benzeri) her yarışta aldığı akım: yarış her alanı düşünür, her alanın yer hücreleri orta hızla ateşler. Yer hücrelerinin kuşun baktığı uzak yer için de ateşlediği bildiriliyor (Payne ve Aronov 2025, Nature; makale okunmadı, ikincil haber okundu). Varsayım (V). | V | simülasyon varsayımı |
| `place.mem.recallMax` | 1,6 | akım | Yer hücrelerinden SUB (YEB) hücrelerine giden öğrenen temasların tavanı, o alanın yer hücreleri harita akımıyla ateşlerken verdikleri akım olarak: dolu bellek SUB hücrelerini tek başına ateşletir. Ölçümle ayarlandı (22 Aralık 2026, placeMemory testi, place.mem.w.go 0,4 ile): 1,4 ile susamış kuş suyu görmeden belleğindeki alana yarışların 0,267'sinde gitti (belleksiz 0,133; bant iki katından çok), 1,6 ile 0,300; tok kuşun yarışları ikisinde de belleksizinkiyle bit bit aynı. Varsayım (V). | V | simülasyon varsayımı |
| `place.mem.seeCurrent` | 1,6 | akım | Bir alandan gaganın ulaştığı bir kapta su (yem) görülürken o alanın SUB (YEB) hücrelerine gözden gelen öğretici akım; tek başına onları ateşletir (tok kuş da görerek öğrenir). Tek denemede yer alanı kuran öğretici giriş (plato) gibi: Bittner ve ark. 2017, Science 357:1033 (yalnız özet okundu). Varsayım (V). | V | simülasyon varsayımı |
| `place.mem.w.go` | 0,4 | akım | Tam ateşleyen bir SUA (YEA) grubunun kendi alanının gitme grubuna verdiği akım: görülmeyen kabın yeri yarışa bellekten, görülen kaptan (place.food.w.go 0,6) zayıf girer. Ölçümle ayarlandı (22 Aralık 2026, placeMemory testi, 12 beyin x 25 yarış): 0,3 ile susamış kuş suyu görmeden belleğindeki alana yarışların 0,250'sinde gitti, belleksiz 0,133 (bant: iki katından çok). Varsayım (V). | V | simülasyon varsayımı |
| `place.mem.w.recall` | 0,45 | akım | Tam ateşleyen bir SUB (YEB) grubunun kendi alanının SUA (YEA) hücrelerine verdiği akım; tek başına eşiğin altında: bellek ancak susuzlukla (açlıkla) birlikte, place.food.w.need ile çakışınca ateşletir. Büyüklüğü: görme ve dolu bellek birlikteyken SUB grubu tam ateşlemenin 1,7 katına çıkar; o zaman da çakışma hücresine giden ortalama akım eşiğin 0,77'si kalır (0,9 ile tok kuşun yarışı görülen yeme kayıyordu, foreignBowl testi, 22 Aralık 2026). Varsayım (V). | V | simülasyon varsayımı |
| `place.noise` | 0,12 | akım | Her gitme grubunun yavaş dolaşan arka plan girdisinin standart sapması (dürtüsellikle ölçeklenir). | V | simülasyon varsayımı |
| `place.noiseTauS` | 120 | s | Arka plan girdisinin dolaşma zaman sabiti. | V | simülasyon varsayımı |
| `place.novelty.gain` | 1 | kat | Bir alanda görülen durma yerinin alışılmış düzeyini aşan kısmının, görme hücrelerine giden düzeye bu katla eklenmesi (yeni yerin çekimi). | V | simülasyon varsayımı |
| `place.novelty.tauH` | 24 | sa | Yer alanlarının görme hücrelerinin, bir alanda görülen durma yerine yavaş alışma zaman sabiti: yeni beliren bir dal ya da yuva bu süre boyunca alışılmış olandan daha çok uyarır. Pepperberg 1999, 5. bölüm: yenilik Alex'te korkudan çok ilgi uyandırdı; değer kitaptan değil. | V | simülasyon varsayımı |
| `place.ongoing` | 0,6 | akım | Varılan yerin gitme grubunu, sonucu değerlendirilirken uyarık tutan akım. | V | simülasyon varsayımı |
| `place.readFromMs` | 15 | ms | Yarış bu süreden sonra sayılır. | V | simülasyon varsayımı |
| `place.rearBlindDeg` | 40 | derece | Gözlerin başın arkasında göremediği açı (toplam). Papağanların gözleri başın yanlarında; görüş alanı çok geniş, yalnız arkada dar bir kör bölge kalır. Değer varsayım: Afrika grisi için ölçüm bulamadım. | V | simülasyon varsayımı |
| `place.restCurrent` | 0,55 | akım | Gitme hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `place.sampleLen` | 0,1 | boy | Durulabilir yüzeylere bakılırken yüzey boyunca örnek aralığı. | V | simülasyon varsayımı |
| `place.seeAt` | 0,05 | 0..1 | Bir yer alanının görme hücrelerinden ilkinin ateşlemeye başladığı görülen durma yeri düzeyi. | V | simülasyon varsayımı |
| `place.seeGain` | 0,85 | akım | Görülen durma yeri düzeyinin birimi başına görme hücresine giden akım. | V | simülasyon varsayımı |
| `place.thing.forgetDays` | 14 | gün | Aynı sinapsın, o alanda hiçbir şey görülmezken toparlanma zaman sabiti: uzun süre görülmeyen şey yeniden yeni olur. Varsayım (V); ManyBirds deneyleri turları yaklaşık iki hafta arayla yineledi. | V | simülasyon varsayımı |
| `place.thing.knowTauH` | 24 | sa | Yeni şey hücrelerine (YNS) bir alanda görülen bir şeyden giden sinapsın, o şey orada görüldükçe yorulma zaman sabiti (16 Aralık 2026): bu kadar saat görülen bir kap ya da kuş yeniliğinin yaklaşık üçte ikisini yitirir. Varsayım (V); yeniye çekinme tekrarla azalır (Miller ve ark. 2025, Fox ve Millam 2004), jako için süre bulunamadı. | V | simülasyon varsayımı |
| `place.thing.w.amg` | 2 | akım | Tam ateşleyen bir YNS grubunun kendi alanının amigdala benzeri hücrelerine (AMG) verdiği akım; tek başına onları ateşletir. Varsayım (V). | V | simülasyon varsayımı |
| `place.thing.w.thr` | 1,2 | akım | Tam ateşleyen bir AMG grubunun kendi sütunu ve iki yanındaki sütunların (escape.surroundCols) her yükseklikteki tehlike hücrelerine verdiği akım (tehlike hücreleri o alanın gitme grubunu escape.w.threat ile baskılar). Varsayım (V); yön ölçütüyle denetlenir (BIYOLOJIK-KAYNAKLAR §15.2). | V | simülasyon varsayımı |
| `place.tireMax` | 0,5 | akım | Kuşun bulunduğu yerin gitme grubunda biriken uyum akımının üst sınırı. | V | simülasyon varsayımı |
| `place.tireTauMin` | 25 | dk | Uyum akımının birikme ve sönme zaman sabiti. | V | simülasyon varsayımı |
| `place.tireVisit` | 0,6 | oran | Bir yer seçildiğinde o grubun uyum akımı üst sınıra bu oranda yaklaşır (yarışı kazanan patlamanın uyumu). | V | simülasyon varsayımı |
| `place.w.company.da` | 0,5 | akım | Yakındaki kuşu algılayan grubun tam uyarıldığında ödül hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `place.w.fromInh` | 0,25 | ağırlık | Baskılayıcı hücreden gitme hücresine ağırlık. | V | simülasyon varsayımı |
| `place.w.here.go` | 1,4 | akım | Kabuğun bildirdiği "buradayım" hücreleri (BUR) tam ateşlerken kendi alanının gitme hücrelerine verdiği akım: kuş bir alandayken o alanın hücreleri ateşler. Tek başına onları ateşletir (eşik 1); o alanın yorgunluğu aynı akımdan düşüldüğü için aynı yere tekrar tekrar varan kuşta ateşleme kendiliğinden zayıflar. Her yarışta (choose, reconsider, escape) grup uykudadır: hedefi seçen yarışa da, ürkmüş kuşun kaçış yarışına da "bulunduğun yerde kal" yanlılığı girmez (kaçışta uyanıkken, üç bireyin 900 ürkmesinin 598-i kendi sütununda bitti; orada hiçbiri bitmemeli). Varsayım (V), okunmuş bir kaynağa dayanmıyor; bant: altın kayıt son bitine kadar aynı kalmalı (23 Aralık 2026). | V | simülasyon varsayımı |
| `place.w.ill` | 0,6 | akım | Halsizlik (hastalık, tükenme) tamken bütün gitme gruplarının dinlenim akımından eksilen akım: hasta kuş bir yere gitmeye daha az sürülür ve yarış çoğu kez kimseyi göndermeden biter (hastalık davranışı). Karar devresinin halsizlik hücreleri gibi dec.illAt düzeyinden sonra artar. Sağlıklı kuşta etkisi yok. Ölçüldü (16 Aralık 2026, tohum 51): 0,3 ile 10 gün susuz kalan kuş 580 dk kabarık dinlenirken günde ~96 kez uçuyordu (su araması ve dönüşü); 0,6 ile 8.–10. günlerde 40, 34, 16; 1,0 ile aç kalan kuş yem geri gelince toparlanamıyordu. Kaynak yok, varsayım. | V | simülasyon varsayımı |
| `place.w.need.da` | 1,2 | akım | Sosyal ihtiyacın, yakınında kuş varken ödül hücrelerine verdiği akım (ihtiyaç 1 iken). | V | simülasyon varsayımı |
| `place.w.see.ground` | 0,36 | akım | Tam uyarılmış zemin görme grubunun kendi gitme grubuna verdiği akım (cesaretle ölçeklenir). | V | simülasyon varsayımı |
| `place.w.see.high` | 0,7 | akım | Tam uyarılmış yüksek dal görme grubunun kendi gitme grubuna verdiği akım. | V | simülasyon varsayımı |
| `place.w.see.low` | 0,62 | akım | Tam uyarılmış alçak dal görme grubunun kendi gitme grubuna verdiği akım. | V | simülasyon varsayımı |
| `place.w.self` | 0,2 | ağırlık | Bir gitme grubunun hücrelerinin birbirini uyarma ağırlığı. | V | simülasyon varsayımı |
| `place.w.toInh` | 0,4 | ağırlık | Gitme hücresinden baskılayıcı hücreye ağırlık. | V | simülasyon varsayımı |
| `place.wiringJitter` | 0,2 | oran | Doğuştan ağırlıkların hücreden hücreye rastgele farkı (±). | V | simülasyon varsayımı |

## `plumage` — Tüy durumu

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `plumage.careTauDays` | 2 | gün | Tüy bakımı yapılmazsa tüy durumunun bozulma zaman sabiti. | V | simülasyon varsayımı |
| `plumage.flapDishevelPerS` | 0,1 | 1/s | Uçulan (kanat çırpılan) her saniyede kanat ve böğür tüylerinin yerinde kalan payından yerinden oynayan oran; üç saniyelik bir uçuş yaklaşık dörtte birini oynatır. Kaynağı yok. | V | simülasyon varsayımı |
| `plumage.rouseSettlePerS` | 1 | 1/s | Kuş bütün tüylerini silkelerken (kabartıp sallarken) her bölgede ve kuyrukta yerinden oynamış tüylerin saniyede yerine oturan oranı. Kaynağı yok. | V | simülasyon varsayımı |
| `plumage.stretchDishevel` | 0,3 | pay | Bir kanat gerinmesinin o kanadın yerinde kalan tüylerinden yerinden oynattığı pay (iki kanat gerilince ikisinde de). Kaynağı yok. | V | simülasyon varsayımı |
| `plumage.strokeSettlePerS` | 0,5 | 1/s | Gaganın çalıştığı bölge-yanda yerinden oynamış tüylerin saniyede yerine oturan oranı; iki buçuk saniyelik bir vuruş üçte ikisini oturtur. Kaynağı yok. | V | simülasyon varsayımı |
| `plumage.tailFlapDishevelPerS` | 0,1 | 1/s | Uçulan her saniyede kuyruk tüylerinin yerinde kalan payından yerinden oynayan oran (kuyruk uçuşta dümen ve frendir). Kaynağı yok; yeşilbaşta uçuştan sonra kuyruk sallandığı yalnız arama özetinden bilinir. | V | simülasyon varsayımı |
| `plumage.tuckDishevelPerS` | 0,00002 | 1/s | Baş sırta sokulu uyunan her saniyede sırt tüylerinin yerinde kalan payından yerinden oynayan oran; on saatlik bir gece yaklaşık yarısını oynatır. Kaynağı yok. | V | simülasyon varsayımı |
| `plumage.wagSettlePerS` | 2 | 1/s | Kuyruk sallanırken yerinden oynamış kuyruk tüylerinin saniyede yerine oturan oranı; bir sallama beşte dördünü oturtur. Kaynağı yok. | V | simülasyon varsayımı |

## `pose` — Duruş

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `pose.baseFluff` | 0,08 | 0..1 | Rahat duran kuşun tüy kabarıklığı. | V | simülasyon varsayımı |
| `pose.blinkPeriodS` | 3,7 | s | Ortalama göz kırpma aralığı. | V | simülasyon varsayımı |
| `pose.blinkS` | 0,15 | s | Bir göz kırpmanın süresi. | V | simülasyon varsayımı |
| `pose.groundBodyPitch` | -0,1 | rad | Zeminde duran kuşun gövde eğimi (hafif öne). | V | simülasyon varsayımı |
| `pose.groundGrip` | 0,2 | 0..1 | Zeminde duran kuşun parmak kavrama değeri (düz basış). | V | simülasyon varsayımı |
| `pose.smoothTauS` | 0,09 | s | Duruş kanallarının hedefe yaklaşma zaman sabiti (evre geçişlerinde sıçrama olmasın diye). | V | simülasyon varsayımı |

## `preen` — Tüy bakımı

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `preen.carePerStroke` | 0,0006 | oran | Bir tarama hareketinin tüy durumundaki eksiği kapatma oranı. | V | simülasyon varsayımı |
| `preen.minDwellS` | 5 | s | Tüy bakımının başka davranışa bırakılmadan önceki en kısa süresi. | V | simülasyon varsayımı |
| `preen.selectS` | 0,8 | s | Başın taranacak tüy bölgesine götürülme süresi. | V | simülasyon varsayımı |
| `preen.strokeMaxS` | 3,5 | s | Bir tüy tarama hareketinin en uzun süresi. | V | simülasyon varsayımı |
| `preen.strokeMinS` | 1,5 | s | Bir tüy tarama hareketinin en kısa süresi. | V | simülasyon varsayımı |

## `reply` — reply

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `reply.perSpike` | 0,02 | oran | İşitme ve görme çağrışım alanlarının (NE, VE) her ateşlemesinin, çağrıya karşılık vericisine kattığı pay (dolu düzeye yaklaştıkça daha az). | V | simülasyon varsayımı |
| `reply.tauMs` | 1500 | ms | Karşılık vericisinin sönme zaman sabiti: bir çağrının ardından duyulan ya da görülen şey bu kadar süre iz bırakır. | V | simülasyon varsayımı |

## `repro` — repro

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `repro.albumenWaterFrac` | 0,88 | oran | Akın su payı (geri kalanı protein; tavuk akına benzetme, açılmış kaynak yok). | V | simülasyon varsayımı |
| `repro.atresiaStallDays` | 2 | gün | Sarı birikimi durmuş bir folikülün geriye emilmeye başladığı süre. | V | simülasyon varsayımı |
| `repro.atresiaTauDays` | 3 | gün | Geriye emilen folikülün sarısının emilme zaman sabiti. | V | simülasyon varsayımı |
| `repro.bindingAfterH` | 6 | sa | Kabuğu bitmiş yumurtanın çıkmadan kaldığı, ıkınmanın yumurta bağlanması sayıldığı süre (risk etkenleri Bowles 2006'da, süre varsayım). | V | simülasyon varsayımı |
| `repro.broodPatchLen` | 0,25 | boy | Kuluçka lekesinin yumurtayı örtebildiği yatay uzaklık, kuş boyu cinsinden (varsayım). | V | simülasyon varsayımı |
| `repro.caAbsorbFrac` | 0,5 | oran | Yemdeki kalsiyumun emilen payı (kanatlılarda ölçülen değer açılmadı). | V | simülasyon varsayımı |
| `repro.caBasalLossMgDay` | 10 | mg/gün | Yumurtlamayan erişkinin dışkı ve idrarla zorunlu kalsiyum kaybı. | V | simülasyon varsayımı |
| `repro.caBufferG` | 0,2 | g | Kan ve kemik yüzeyinin hemen değişebilen kalsiyum tamponu (dolu olduğunda iyonize Ca normal aralığın ortasındadır). | V | simülasyon varsayımı |
| `repro.caIonEmpty` | 0,5 | mmol/L | Değişebilir kalsiyum tamponu tümüyle boşaldığında iyonize kalsiyum. | V | simülasyon varsayımı |
| `repro.caIonHigh` | 1,22 | mmol/L | Jakoda iyonize kalsiyumun normal aralığının üst sınırı. | K | Stanford 2006, Clinical Avian Medicine bölüm 5 (tam metin): jakoda iyonize Ca 0,96–1,22 mmol/L (80 sağlıklı kuş); dişiler yumurtlamadan ~6 hafta önce medüller kemik biriktirir |
| `repro.caIonLow` | 0,96 | mmol/L | Jakoda iyonize kalsiyumun normal aralığının alt sınırı. | K | Stanford 2006, Clinical Avian Medicine bölüm 5 (tam metin): jakoda iyonize Ca 0,96–1,22 mmol/L (80 sağlıklı kuş); dişiler yumurtlamadan ~6 hafta önce medüller kemik biriktirir |
| `repro.caIonSevere` | 0,75 | mmol/L | Kas zayıflığının ve nöbet eğiliminin ağırlaştığı iyonize kalsiyum (jakoda hipokalsemik nöbet bilinir, eşik değeri bulunamadı). | V | simülasyon varsayımı |
| `repro.caRegTauH` | 1 | sa | Kalsiyum tamponunun (paratiroid hormonu ve kalsitoninle) normal dolulığa döndürülme zaman sabiti. | V | simülasyon varsayımı |
| `repro.e2BasePgMl` | 55 | pg/ml | Üreme dışında plazma östradiolü. | K-zayıf | Williams, Kitaysky & Vezina 2004, Gen Comp Endocrinol 136:346 (tam metin): Avrupa sığırcığında E2 üreme dışı 55 pg/ml, 3–4 sarılı folikülde 201 pg/ml, yalnız kanalda yumurta kalınca 53 pg/ml (c) |
| `repro.e2FullFollicles` | 4 | adet | Östradiolün tepe düzeyine çıktığı sarılı (küçük + sıradaki) folikül sayısı. | K-zayıf | Williams, Kitaysky & Vezina 2004, Gen Comp Endocrinol 136:346 (tam metin): Avrupa sığırcığında E2 üreme dışı 55 pg/ml, 3–4 sarılı folikülde 201 pg/ml, yalnız kanalda yumurta kalınca 53 pg/ml (c) |
| `repro.e2PeakPgMl` | 201 | pg/ml | Sarılı foliküller dolarken plazma östradiolü. | K-zayıf | Williams, Kitaysky & Vezina 2004, Gen Comp Endocrinol 136:346 (tam metin): Avrupa sığırcığında E2 üreme dışı 55 pg/ml, 3–4 sarılı folikülde 201 pg/ml, yalnız kanalda yumurta kalınca 53 pg/ml (c) |
| `repro.e2TauH` | 12 | sa | Plazma östradiolünün foliküllerin salgısını izleme zaman sabiti. | V | simülasyon varsayımı |
| `repro.eggLengthOfBird` | 0,12 | boy | Yumurtanın uzun ekseni, kuş boyu cinsinden (39,5 mm yumurta, yaklaşık 33 cm kuş). | K-zayıf | Yumurta 39,5 × 31,0 mm (World Parrot Trust ansiklopedisi, a); kuş boyu 0,33 m, projenin dünya ölçeğindeki boy (Snapshot.bird.lengthDip) |
| `repro.eggMassG` | 20,8 | g | Taze yumurtanın kütlesi (boyutlardan türetildi). | K-zayıf | Yumurta 39,5 × 31,0 mm (World Parrot Trust ansiklopedisi, a). Kütle Hoyt 1979 (Auk 96:73) formülü W = 0,548·L·B² ile 20,8 g: formül bellekten, açılmadı; doğrulanmadı |
| `repro.eggSafeDropLen` | 0,3 | boy | Tam kabuklu yumurtanın kırılmadan düşebildiği yükseklik, kuş boyu cinsinden (yaklaşık 10 cm; varsayım). | V | simülasyon varsayımı |
| `repro.eggWidthOfLength` | 0,785 | oran | Yumurtanın kısa ekseninin uzun eksenine oranı (31 / 39,5 mm). | K-zayıf | Yumurta 39,5 × 31,0 mm (World Parrot Trust ansiklopedisi, a) |
| `repro.embryoColdLimitH` | 12 | sa | Gelişmeye başlamış embriyonun ısıtılmadan dayanabildiği süre (muhabbet kuşu yumurtası 10 °C'de günde 6 saat beklemeye dayandı, Zhao ve ark. 2017; jako değeri yok, varsayım). | V | simülasyon varsayımı |
| `repro.firstEggForce` | 0,7 | çarpan | İlk yumurtada kasılmaların görece gücü (ilk yumurta, Bowles 2006'ya göre yumurta bağlanmasının risk etkeni; sayı varsayım). | V | simülasyon varsayımı |
| `repro.fshTauH` | 6 | sa | FSH salgısının GnRH hücrelerinin ateşlemesini izleme zaman sabiti. | V | simülasyon varsayımı |
| `repro.healthWeight` | 0,3 | ağırlık | Sağlık hedefinde üreme bozukluğunun (yumurta bağlanması, düşük kalsiyum) ağırlığı. | V | simülasyon varsayımı |
| `repro.hierarchyMax` | 5 | adet | Aynı anda hızlı sarı birikimindeki en çok folikül sayısı. | V | simülasyon varsayımı |
| `repro.incubationDays` | 29 | gün | Isıtılan döllü yumurtada embriyonun gelişip yumurtadan çıkma süresi. | K | Holman R (2008) Psittacus erithacus, Animal Diversity Web (ansiklopedi sayfası, okundu): olgunluk 3–5 yaş, 3–5 yumurta, 2–5 günde bir yumurta, kuluçka ~30 gün; Bockheim 2000, AFA Watchbird 27(1): 29 gün (a) |
| `repro.infundibulumH` | 0,25 | sa | Yumurtanın infundibulumda (döllenme yeri) kaldığı süre. | K-zayıf | Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40'ı kemikten (tavuk, c) |
| `repro.isthmusH` | 1 | sa | Yumurtanın isthmusta (kabuk zarları) kaldığı süre. | K-zayıf | Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40'ı kemikten (tavuk, c) |
| `repro.layTauH` | 0,5 | sa | Kabuk bitince rahim kasılmalarının yumurtayı tam güçle çıkarma zaman sabiti. | V | simülasyon varsayımı |
| `repro.lhTauH` | 1 | sa | Hipofizden LH salgısının GnRH hücrelerinin ateşlemesini izleme zaman sabiti. | V | simülasyon varsayımı |
| `repro.magnumH` | 3,5 | sa | Yumurtanın magnumda (ak) kaldığı süre. | K-zayıf | Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40'ı kemikten (tavuk, c) |
| `repro.medullaryLeadDays` | 42 | gün | Medüller kemiğin yumurtlamadan önce birikmeye başladığı süre (östradiol yükselince). | K-zayıf | Stanford 2006, Clinical Avian Medicine bölüm 5 (tam metin): jakoda iyonize Ca 0,96–1,22 mmol/L (80 sağlıklı kuş); dişiler yumurtlamadan ~6 hafta önce medüller kemik biriktirir |
| `repro.medullaryMaxG` | 1,5 | g | Medüller kemikte en çok depolanan kalsiyum (yaklaşık iki kabuk). | V | simülasyon varsayımı |
| `repro.medullaryMobileFrac` | 0,4 | oran | Kabuk bezinin kalsiyumunun kemikten gelebilen en büyük payı. | K-zayıf | Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40'ı kemikten (tavuk, c) |
| `repro.obeseBcs` | 4 | puan | Kasılmaları zayıflatan şişmanlığın başladığı beden kondisyon puanı (obezite Bowles 2006'da risk etkeni; eşik varsayım). | V | simülasyon varsayımı |
| `repro.obeseForce` | 0,7 | çarpan | Şişman kuşta kasılmaların görece gücü (sayı varsayım). | V | simülasyon varsayımı |
| `repro.p4TauH` | 1 | sa | Olgun folikülün progesteron salgısının LH ile yükselme zaman sabiti. | V | simülasyon varsayımı |
| `repro.photoCritH` | 12 | sa | Işık süresinin hipotalamusta "uzun gün" sayılmaya başladığı uzunluk. | K-zayıf | Hoppes SM, Reproductive diseases of pet birds, Merck Veterinary Manual (2021/2026, tam metin): 12 saati aşan ışık süresi kronik yumurtlamayı tetikler (papağanlar, genel) |
| `repro.photoFullH` | 15 | sa | Işık süresinin tam uyarıcı olduğu uzunluk (sultan papağanında kullanılan uzun gün). | K-zayıf | Millam JR 1990, AFA Watchbird 17(4) (tam metin): 9 → 15 saat gün + yuva kutusu ile sultan papağanı çiftlerinin ~%90'ı 21 günde yumurtladı (b) |
| `repro.prlTauDays` | 1 | gün | Prolaktinin VIP hücrelerinin ateşlemesini izleme zaman sabiti (yuva kaybından ~24 sa sonra ebeveynler yuvayı bırakır, güvercin, AUS21). | V | simülasyon varsayımı |
| `repro.pubertyMaxYears` | 5 | yıl | Bireyin üreme ekseninin olgunlaşma yaşının çekildiği aralığın üst ucu. | K-zayıf | Holman R (2008) Psittacus erithacus, Animal Diversity Web (ansiklopedi sayfası, okundu): olgunluk 3–5 yaş, 3–5 yumurta, 2–5 günde bir yumurta, kuluçka ~30 gün |
| `repro.pubertyMinYears` | 3 | yıl | Bireyin üreme ekseninin olgunlaşma yaşının çekildiği aralığın alt ucu. | K-zayıf | Holman R (2008) Psittacus erithacus, Animal Diversity Web (ansiklopedi sayfası, okundu): olgunluk 3–5 yaş, 3–5 yumurta, 2–5 günde bir yumurta, kuluçka ~30 gün |
| `repro.pubertyWidthDays` | 90 | gün | Hipotalamus–hipofiz ekseninin olgunlaşmasının yayıldığı süre (lojistik eğrinin genişliği). | V | simülasyon varsayımı |
| `repro.selectDays` | 3 | gün | FSH tamken bir küçük folikülün sıraya (hızlı sarı birikimine) seçilme aralığı; yumurtalar arası süreyi belirler. | K-zayıf | Holman R (2008) Psittacus erithacus, Animal Diversity Web (ansiklopedi sayfası, okundu): olgunluk 3–5 yaş, 3–5 yumurta, 2–5 günde bir yumurta, kuluçka ~30 gün |
| `repro.selectFshAt` | 0,3 | 0..1 | Folikül seçiminin başladığı FSH düzeyi. | V | simülasyon varsayımı |
| `repro.selectFshFull` | 0,4 | göreli | Küçük foliküllerin toplanmasının ve hiyerarşiye seçilmenin tam hıza ulaştığı FSH düzeyi (varsayım). | V | simülasyon varsayımı |
| `repro.shellCaCO3PerCa` | 2,5 | g/g | Kalsiyum başına kabuk kütlesi (CaCO3 molar kütle oranı 100/40). | V | simülasyon varsayımı |
| `repro.shellCaG` | 0,72 | g | Bir yumurta kabuğundaki kalsiyum (tavuğun yumurta başına ~2 g kabuk kalsiyumu kütleyle ölçeklendi; türetildi, doğrulanmadı). | K-zayıf | Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40'ı kemikten (tavuk, c) |
| `repro.shellH` | 19 | sa | Yumurtanın kabuk bezinde kaldığı süre; yumurtlama saati bu süreyle gelir, kalsiyum yetmezse kabuk ince kalır. | K-zayıf | Gautron ve ark. 2021, BMC Mol Cell Biol 22:11 (tam metin): infundibulum ~15 dk, magnum ~3,5 sa, isthmus ~1 sa, kabuk bezi ~19 sa; günde 2 g kabuk kalsiyumu, %40'ı kemikten (tavuk, c) |
| `repro.shellUptakeFloorFill` | 0,3 | oran | Kabuk bezinin kandan kalsiyum almayı bıraktığı tampon doluluğu (kanın kalsiyumunu korur; eşik varsayım). | V | simülasyon varsayımı |
| `repro.smallFollicleMax` | 6 | adet | FSH tamken devşirilmiş küçük sarı folikül sayısı. | V | simülasyon varsayımı |
| `repro.smallFollicleTauDays` | 4 | gün | Küçük folikül havuzunun FSH düzeyini izleme (devşirilme ve gerileme) zaman sabiti. | V | simülasyon varsayımı |
| `repro.softShellFrac` | 0,5 | oran | Kabuğun tam kalsiyumunun bu payından azını alan yumurta yumuşak kabukludur (eşik varsayım). | V | simülasyon varsayımı |
| `repro.spermFertileAt` | 0,05 | 0..1 | Yumurtanın döllendiği en düşük depo doluluğu. | V | simülasyon varsayımı |
| `repro.spermPerContact` | 0,4 | 0..1 | İki tarafın da gözlediği bir kloaka temasının depoya kattığı pay. | V | simülasyon varsayımı |
| `repro.spermTauDays` | 14 | gün | Sperm depolama tüpçüklerinin boşalma zaman sabiti (papağanda ölçüm yok; evcil kuş aralığının alt ucu). | K-zayıf | Sasanami ve ark. 2013, J Reprod Dev 59:334 (tam metin): tek aşılamadan sonra doğurganlık evcil kuşlarda 2–15 hafta, tavukta 2–3 hafta (c) |
| `repro.structuralMobileMgH` | 2 | mg/sa | Yapısal kemikten (medüller değil) en çok çekilebilen kalsiyum. | V | simülasyon varsayımı |
| `repro.surgeLh` | 0,75 | 0..1 | LH dalgası sayılan LH düzeyi. | V | simülasyon varsayımı |
| `repro.surgeToOvulationH` | 6,5 | sa | LH dalgasının başından ovulasyona geçen süre (tavukta dalga yumurtlamadan ~6 sa önce, ovulasyon ~0,5 sa sonra). | K-zayıf | Scanes 2022, Front Physiol 13:1023528 (tam metin): LH/progesteron dalgası önceki yumurtlamadan ~6 sa önce, ovulasyon yumurtlamadan ~0,5 sa sonra (tavuk, c) |
| `repro.t3TauDays` | 1 | gün | Hipotalamustaki T3 durumunun gün uzunluğunu izleme zaman sabiti (ilk uzun günün sonunda LH artar). | K-zayıf | Nakane & Yoshimura 2014, Front Neurosci 8:115 (tam metin): OPN5 → TSH → DIO2 → T3; uzun günde LH ilk uzun günün sonunda artar (bıldırcın, c) |
| `repro.unincubatedViableDays` | 7 | gün | Döllü yumurtanın hiç ısıtılmadan canlı kaldığı süre (tavukta 7 günden uzun saklama çıkışı düşürür, Pennings ve ark. 2025; papağan değeri yok). | V | simülasyon varsayımı |
| `repro.ventMidlineHalf` | 0,02 | model birimi | Kloakayı çizilen deride ararken orta hat sayılan şeridin yarı genişliği (yaklaşık 0,9 cm; ağın ölçüm çözünürlüğü). | V | simülasyon varsayımı |
| `repro.ventSliceLen` | 0,04 | model birimi | Karın çizgisini çıkarırken boyuna dilim adımı: her dilimin en alttaki orta hat köşesi karın çizgisidir (yaklaşık 1,8 cm). | V | simülasyon varsayımı |
| `repro.yolkDays` | 8,5 | gün | Bir folikülün hızlı sarı birikimini tamamlama süresi. | K-zayıf | Walzem & Chen 2014, Adv Nutr 5:199 (tam metin): sarılı folikül büyümesini 7–10 günde tamamlar; VLDLy sarı katısının %66'sı, vitellogenin %23'ü (tavuk, c) |
| `repro.yolkFrac` | 0,22 | oran | Yumurtada sarının payı (yuvada beslenen yavruların yumurtalarında sarı payı küçüktür; Sotherland & Rahn 1987 bellekten, açılmadı). | V | simülasyon varsayımı |
| `repro.yolkLipidFrac` | 0,66 | oran | Sarı katısında lipidin payı (VLDLy payı; geri kalanı protein sayılır). | K-zayıf | Walzem & Chen 2014, Adv Nutr 5:199 (tam metin): sarılı folikül büyümesini 7–10 günde tamamlar; VLDLy sarı katısının %66'sı, vitellogenin %23'ü (tavuk, c) |
| `repro.yolkSupplyE2At` | 120 | pg/ml | Karaciğerin sarı öncülü (VLDLy, vitellogenin) yapımının tam hıza ulaştığı östradiol. | V | simülasyon varsayımı |
| `repro.yolkWaterFrac` | 0,5 | oran | Sarının su payı (tavuk sarısına benzetme, açılmış kaynak yok). | V | simülasyon varsayımı |

## `rest` — Dinlenme

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `rest.fluffS` | 3 | s | Dinlenmeye geçerken tüyleri kabartma süresi. | V | simülasyon varsayımı |
| `rest.generatorSpanTau` | 3 | kat | Beyin adım adım yaşanmadığı sürenin sonunda, kuşun kendi davranış üreteçlerinin (çağrı, baş silkme, alıştırma, ıslık, gevezelik) hücre hücre yaşatıldığı süre, her üretecin uyum zaman sabitinin bu katı: uyanınca döngülerinin bir yerinde olsunlar, dinlenmiş değil. | V | simülasyon varsayımı |
| `rest.minDwellS` | 20 | s | Dinlenmenin başka davranışa bırakılmadan önceki en kısa süresi. | V | simülasyon varsayımı |
| `rest.stirS` | 1,5 | s | Dinlenmeden çıkarken gözlerin açılıp ayağın inme süresi. | V | simülasyon varsayımı |

## `rg` — rg

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `rg.adaptTauMs` | 400 | ms | Bir ızgara gözünün gösterdiği kontrasta uyum sağlama zaman sabiti (kontrast: gözün ışığının, bütün alanın ortalamasından farkı, doğal logaritma; ortalama çıkarıldığı için kameranın pozlama değişimi görülmez). | V | simülasyon varsayımı |
| `rg.driveMax` | 1 | akım | Doygunlukta bir retina hücresine eşiğin üstünde verilen akım. | V | simülasyon varsayımı |
| `rg.range` | 0,6 | ln | Bir retina hücresinin eşiğinden doygunluğuna kadar olan değişim aralığı. | V | simülasyon varsayımı |
| `rg.tauMs` | 8 | ms | Retina hücresinin zar zaman sabiti. | V | simülasyon varsayımı |
| `rg.te.recoverMs` | 1500 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `rg.te.sideGain` | 0,25 | oran | Komşu ızgara gözüne giden sinapsın, kendi gözüne gidene oranı. | V | simülasyon varsayımı |
| `rg.te.use` | 0,1 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı (kısa süreli çökme: aynı yerde durmadan yinelenen değişim, örneğin titreyen bir ışık, giderek daha az yanıt alır). | V | simülasyon varsayımı |
| `rg.te.w` | 3 | akım | Retina hücresinden kendi gözündeki tektum hücresine sinaps ağırlığı. | V | simülasyon varsayımı |
| `rg.thr` | 0,12 | ln | Bir retina hücresinin ateşlemeye başladığı kontrast değişimi (uyum sağlanan düzeye göre). Her gözde iki hücre vardır: biri aydınlanınca, öbürü kararınca ateşler. | V | simülasyon varsayımı |

## `rm` — rm

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `rm.adaptInc` | 0,05 | akım | Tanıma belleği hücresinin her ateşlemede biriken uyum akımı (vm.adaptInc gibi). | V | simülasyon varsayımı |
| `rm.adaptTauMs` | 600 | ms | Tanıma belleği hücresinde uyum akımının sönme zaman sabiti (vm.adaptTauMs gibi). | V | simülasyon varsayımı |
| `rm.ei.p` | 0,3 | olasılık | Uyarıcı tanıma belleği hücresinin baskılayıcı hücreye bağlanma olasılığı (vm.ei.p gibi). | V | simülasyon varsayımı |
| `rm.ei.w` | 1 | akım | Uyarıcıdan baskılayıcıya sinaps ağırlığı. | V | simülasyon varsayımı |
| `rm.exc` | 200 | adet | Tanıma belleğindeki (IMM ve mesopallium benzeri, görsel çağrışım alanı) uyarıcı hücre sayısı. Girdisi geniş alanlı hücreler; çıkışı yalnız kendi içine. Hiçbir davranış hücresine bağlanmaz (kullanıcının kuralı, 16 Aralık 2026). Sayı model varsayımı. | V | simülasyon varsayımı |
| `rm.gate.perSpike` | 0,006 | oran | Tanıma belleğinin öğrenme kapısı: kapı hücrelerinin (FN, foveadaki değişim; T3a, 17 Aralık) her ateşlemesinin değişim vericisine kattığı pay (dolu düzeye yaklaştıkça daha az). Foveada bir şey kıpırdarken öğrenilir; durgun bir oda da, başın kendi dönüşü de sinapsları doldurmaz. Değer, masada foveadaki kıpırdayan bir kişiyle kapı ortalaması tektumlu kapınınkine (0,209) %5 içinde eşit olsun diye ayarlandı (figureGate düzeni, tohum 7, 3 dk). Model varsayımı: kaynağı ölçülmüş bir kuş verisi değil. | V | simülasyon varsayımı |
| `rm.gate.tauMs` | 1000 | ms | Değişim vericisinin sönme zaman sabiti. | V | simülasyon varsayımı |
| `rm.ie.p` | 0,5 | olasılık | Baskılayıcı hücrenin uyarıcı tanıma belleği hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `rm.ie.w` | 1 | akım | Baskılayıcıdan uyarıcıya sinaps ağırlığı. Güçlü bir görüntü baskılayıcıları daha çok sürer: güçlü ve zayıf görüntü benzer sayıda hücre ateşletir (ölçüldü: güçlü kenarlı yüz 44, soluk yüz 49 hücre). | V | simülasyon varsayımı |
| `rm.in.p` | 0,3 | olasılık | Bir geniş alanlı hücrenin bir tanıma belleği hücresine bağlanma olasılığı (rastgele). | V | simülasyon varsayımı |
| `rm.in.sigma` | 0,8 | ln | Bu log-normal dağılımın genişliği (vm.in.sigma gibi). | V | simülasyon varsayımı |
| `rm.in.w` | 0,15 | akım | Bu bağlantının sinaps ağırlıklarının ortancası (log-normal dağılır). Bu değerde bir yüz 200 hücrenin yaklaşık 35–50 tanesini ateşletir; boş oda hiçbirini (ölçüldü). | V | simülasyon varsayımı |
| `rm.in.wMax` | 0,6 | akım | Bu bağlantıda doğuştan bir sinapsın alabileceği en büyük ağırlık (vm.in.wMax gibi). | V | simülasyon varsayımı |
| `rm.inh` | 40 | adet | Tanıma belleğindeki baskılayıcı hücre sayısı (etkin kümeyi seyrek tutar). | V | simülasyon varsayımı |
| `rm.lc.cap` | 0,6 | akım | Bu sessiz temasların büyüyebileceği en yüksek ağırlık: şekil belleğinin yeni bir şekli uyaran doğuştan ağırlığı kadar (vm.lc.w). Şekil belleğinin sinapsları gibi öğrenir: önem sinyali ve dopamin. | V | simülasyon varsayımı |
| `rm.lc.silentP` | 0,15 | olasılık | Tanıma belleği hücresi ile uyarılma hücresi arasında sessiz temas (akım taşımayan, yalnız deneyimle güçlenen sinaps) bulunma olasılığı; görsel bellekteki gibi (ve.lc.silentP). Başta hiçbir tanıma belleği hücresi uyarılma çekirdeğine akım taşımaz. | V | simülasyon varsayımı |
| `rm.learn.consolidateDays` | 30 | gün | Tanıma sinapsında pekişme zaman sabiti: uzun süre tutulan öğrenme kalıcılaşır (vm.learn.consolidateDays gibi). | V | simülasyon varsayımı |
| `rm.learn.driftDays` | 5 | gün | Tanıma sinapsının pekişmiş ağırlığına geri dönme zaman sabiti (vm.learn.driftDays gibi). | V | simülasyon varsayımı |
| `rm.learn.eligTauMs` | 200 | ms | Tanıma sinapsında birlikte etkinlik izinin sönme zaman sabiti (vm.learn.eligTauMs gibi). | V | simülasyon varsayımı |
| `rm.learn.maxGain` | 3 | çarpan | Bir tanıma sinapsının doğuştan ağırlığının en fazla kaç katına çıkabileceği (vm.learn.maxGain gibi). | V | simülasyon varsayımı |
| `rm.learn.rate` | 0,0003 | 1/güncelleme | Tanıma belleğinin öğrenme hızı: değişim vericisi doluyken birlikte ateşleyen girdi hücresi ile tanıma hücresi arasındaki sinaps her güncellemede birlikte etkinlik izi başına bu kadar güçlenir. Ödül, korku, uyarılma bu öğrenmeye girmez; yalnız ne sık ve art arda görüldüğü. | V | simülasyon varsayımı |
| `rm.learn.scaleEveryMs` | 1000 | ms | Tanıma sinapslarının bir hücreye gelen toplamının doğuştan toplamına geri ölçeklendiği aralık: bir hücre bir şeye daha güçlü yanıt vermeyi ötekilerin pahasına öğrenir. | V | simülasyon varsayımı |
| `rm.rec.learnRate` | 0,0003 | 1/güncelleme | Tanıma belleğinin yinelemeli sinapslarının öğrenme hızı (girdi sinapslarındaki rm.learn.rate gibi): birlikte ateşleyen iki tanıma hücresi arasındaki bağ değişim vericisi doluyken güçlenir. | V | simülasyon varsayımı |
| `rm.rec.p` | 0,1 | olasılık | Tanıma belleğinde iki uyarıcı hücre arasında yinelemeli (kendi içine) sinaps olasılığı. | V | simülasyon varsayımı |
| `rm.rec.w` | 0,005 | akım | Bu yinelemeli sinapsların doğuştan ağırlığı. Yavaş türden (NMDA tipi alıcılardaki gibi): bir görüntünün çağırdığı küme, görüntü değişince bir süre daha ateşler; art arda görülen iki görüntü (dönen bir baş) böylece aynı hücrelere bağlanır (Földiák 1991, iz kuralı). Kısmi bir görüntü, öğrenilmiş kümenin tümünü çağırabilir. | V | simülasyon varsayımı |
| `rm.soc.cap` | 0,28 | akım | Bu sessiz temasların büyüyebileceği en yüksek ağırlık: sosyal devrenin kendi sinapsı kadar (soc.dm.w), öteki sessiz temaslar da kardeş sinapslarının doğuştan ağırlığıyla sınırlı. Ölçülen (TEST-SONUCLARI): tam büyüdüklerinde en tanıdık yüz sosyal dürtüyü, sosyal ihtiyacın yaklaşık 0,2 artışı kadar yükseltir; 0,5 ve üstünde tanınmayan yüz de çağrı getiriyordu. | V | simülasyon varsayımı |
| `rm.soc.consolidateDays` | 30 | gün | Pekişme: bu temasların döndüğü değer, bu zaman sabitiyle o anki ağırlığa yaklaşır (learn.consolidateDays). | V | simülasyon varsayımı |
| `rm.soc.driftDays` | 5 | gün | Bu temasların döndüğü değere geri dönme zaman sabiti (öğrenilenin taze kısmının unutulması); öğrenen öteki sinapslar gibi (learn.driftDays). | V | simülasyon varsayımı |
| `rm.soc.eligTauMs` | 3000 | ms | Bu temasların uygunluk izinin sönmesi: çağrı sinapslarıyla aynı (soc.dm.eligTauMs). | V | simülasyon varsayımı |
| `rm.soc.learnRate` | 0,0001 | akım | Karşılık vericisinin tabanından birim sapma ve birim uygunluk başına bu temasların değişimi: çağrı sinapslarıyla aynı (soc.dm.learnRate). | V | simülasyon varsayımı |
| `rm.soc.replyBaseline` | 0,05 | 0..1 | Karşılık vericisi bu düzeyin üstündeyken (bir ses duyulup canlı bir şey görülürken) birlikte etkin temaslar güçlenir; altındayken zayıflar (sıfırın altına inmez). Çağrı sinapslarıyla aynı (soc.dm.replyBaseline). | V | simülasyon varsayımı |
| `rm.soc.silentP` | 0,15 | olasılık | Tanıma belleği hücresi ile sosyal dürtü hücresi arasında sessiz temas bulunma olasılığı. Başta hiçbiri akım taşımaz. | V | simülasyon varsayımı |
| `rm.tauMs` | 15 | ms | Tanıma belleği uyarıcı hücresinin zar zaman sabiti (vm.tauMs gibi). | V | simülasyon varsayımı |

## `rouse` — rouse

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `rouse.alarm` | 2 | akım | Tam uyarılmışken silkinme ve kuyruk sallama hücrelerini baskılayan akım. | V | simülasyon varsayımı |
| `rouse.askS` | 10 | s | Kuş serbestken silkinme ve kuyruk sallama hücrelerinin yarışına kaç saniyede bir bakıldığı. | V | simülasyon varsayımı |
| `rouse.boundSpikes` | 6 | ateşleme | Silkinmenin ya da kuyruk sallamanın başlaması için hücrelerinin bir yarışta ulaşması gereken ateşleme sayısı. | V | simülasyon varsayımı |
| `rouse.busy` | 2 | akım | Kuş yerken, içerken, yoldayken ya da irkilmişken silkinme ve kuyruk sallama hücrelerini baskılayan akım. | V | simülasyon varsayımı |
| `rouse.cells` | 6 | adet | Silkinme ve kuyruk sallama devresinde her duyu ve her hareket grubunun hücre sayısı. | V | simülasyon varsayımı |
| `rouse.episodeMs` | 100 | ms | Silkinme ve kuyruk sallama hücrelerinin bir yarışının süresi. | V | simülasyon varsayımı |
| `rouse.rest` | 0,55 | akım | Silkinme ve kuyruk sallama hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `rouse.runFrom` | 0,75 | akım | İki hareket grubunun da toplam girdisi bunun altındaysa yarış hesaplanmaz (sayısal; germe devresindeki değer, burada ölçülmedi). | V | simülasyon varsayımı |
| `rouse.senseBase` | 0,8 | akım | Tüyleri yerinde bir kuşta tüy duyu hücrelerine gelen taban akım (eşiğin altında): az oynamış tüy duyulmaz. | V | simülasyon varsayımı |
| `rouse.senseGain` | 2 | akım | Beden tüyleri tamamen yerinden oynamışken beden duyu hücrelerine tabanın üstüne eklenen akım. 0,8'den 2'ye, 23 Aralık'ta ayar tohumlarına (971–973) ve tek başına devrenin taramasına bakılarak ayarlandı: ortalama 0,3 dağınıklık bir yarışta çoğunlukla silkinme başlatır. | V | simülasyon varsayımı |
| `rouse.tailSenseGain` | 3 | akım | Kuyruk tüyleri tamamen yerinden oynamışken kuyruk duyu hücrelerine tabanın üstüne eklenen akım. 0,8'den 3'e, 23 Aralık'ta ayar tohumlarına (971–973) ve tek başına devrenin taramasına bakılarak ayarlandı: iki saniyelik bir uçuşun bıraktığı 0,2 dağınıklık bir yarışta çoğunlukla kuyruk sallatır. | V | simülasyon varsayımı |
| `rouse.w.body` | 0,6 | akım | Beden tüylerinin dağınıklığını duyan hücreler tam etkinken silkinme hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `rouse.w.tail` | 0,6 | akım | Kuyruk tüylerinin dağınıklığını duyan hücreler tam etkinken kuyruk sallama hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `rouse.w.tailBody` | 0,15 | akım | Kuyruk tüylerinin dağınıklığını duyan hücreler tam etkinken silkinme hücrelerine ilettiği akım (silkinme kuyruğu da sallar). | V | simülasyon varsayımı |
| `rouse.wander` | 0,06 | akım | Silkinme ve kuyruk sallama hücrelerine düşen, yavaşça gezinen arka plan akımının sapması. | V | simülasyon varsayımı |
| `rouse.wanderTauS` | 60 | s | Silkinme ve kuyruk sallama hücrelerinin arka plan akımının gezinme zaman sabiti. | V | simülasyon varsayımı |

## `sal` — sal

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `sal.amg.w` | 0 | akım | Yer devresinin amigdala benzeri hücreleri (AMG) kuşun çevresinde tam ateşlerken önem hücrelerine verilen akım. 0: bağlantı kapalı (17 Aralık 2026). Yeni şeyi ilk bakışta gören dilimle birlikte 1,5 olarak denendi; dilimin B3 ve B5 bantları tutmadığı için dilim girmeden kapatıldı (TEST-SONUCLARI §89). Kod yolu bir sonraki dilim için duruyor; 0 iken önem hücrelerine hiçbir şey ulaşmaz. Bağlantının anatomik dayanağı arkopallium/TnA (Saint-Dizier ve ark. 2009). | V | simülasyon varsayımı |
| `sal.cells` | 10 | adet | Önem sinyali üreten hücre sayısı. | V | simülasyon varsayımı |
| `sal.dm.w` | 1 | akım | Önem hücresinden çağrı üretecine baskılayıcı sinaps ağırlığı (korkan kuş susar). | V | simülasyon varsayımı |
| `sal.perBurst` | 5 | ateşleme | Hücre başına bu kadar ateşleme önem sinyalini 1 artırır. | V | simülasyon varsayımı |
| `sal.tauMs` | 4000 | ms | Önem sinyalinin sönme zaman sabiti. | V | simülasyon varsayımı |

## `sd` — sd

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `sd.seq.p` | 0,3 | olasılık | Bir gecikme hücresinin bir sıra hücresine yavaş sinapsla bağlanma olasılığı (az önce duyulan ses). | V | simülasyon varsayımı |
| `sd.seq.w` | 0,12 | akım | Bu yavaş bağlantıdaki sinaps ağırlıklarının ortancası (log-normal); tek başına hücreyi eşiğin üstüne çıkarmaz. | V | simülasyon varsayımı |

## `search` — Yem/su arama

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `search.groundLooks` | 3 | adet | Bir aramadaki bakınma sayısı. | V | simülasyon varsayımı |
| `search.groundProb` | 0,5 | olasılık | Kap boşsa kabın altındaki zemine inip arama olasılığı. | V | simülasyon varsayımı |
| `search.hungerRecheckCut` | 0,6 | oran | Tam açlıkta boş yem kabının yeniden yoklanma aralığının kısalma oranı (aç kuş daha sık arar). | V | simülasyon varsayımı |
| `search.lookMaxS` | 5 | s | Ararken bir yöne bakmanın en uzun süresi. | V | simülasyon varsayımı |
| `search.lookMinS` | 2 | s | Ararken bir yöne bakmanın en kısa süresi. | V | simülasyon varsayımı |
| `search.recheckMaxMin` | 20 | dk | Boş bulunan kabın yeniden yoklanmasına kadar geçen en uzun süre. | V | simülasyon varsayımı |
| `search.recheckMinMin` | 8 | dk | Boş bulunan kabın yeniden yoklanmasına kadar geçen en kısa süre. | V | simülasyon varsayımı |

## `seq` — seq

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `seq.adaptInc` | 0,05 | akım | Ses sırası hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `seq.adaptTauMs` | 400 | ms | Ses sırası hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `seq.delay.perBand` | 2 | adet | Her frekans bandındaki gecikme hücresi sayısı. | V | simülasyon varsayımı |
| `seq.delay.tauMs` | 100 | ms | Gecikme hücresinin zar zaman sabiti (yavaş hücre: ses bir süre sürdükten sonra ateşlemeye başlar). | V | simülasyon varsayımı |
| `seq.ei.p` | 0,3 | olasılık | Uyarıcı sıra hücresinin baskılayıcı hücreye bağlanma olasılığı. | V | simülasyon varsayımı |
| `seq.ei.w` | 1 | akım | Uyarıcıdan baskılayıcıya sinaps ağırlığı. | V | simülasyon varsayımı |
| `seq.exc` | 240 | adet | Ses sırası alanındaki uyarıcı hücre sayısı. | V | simülasyon varsayımı |
| `seq.ie.p` | 0,5 | olasılık | Baskılayıcı hücrenin uyarıcı sıra hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `seq.ie.w` | 0,04 | akım | Baskılayıcıdan uyarıcıya sinaps ağırlığı (geri besleme baskısı; etkin hücre kümesini seyrek tutar). | V | simülasyon varsayımı |
| `seq.inh` | 48 | adet | Ses sırası alanındaki baskılayıcı hücre sayısı. | V | simülasyon varsayımı |
| `seq.tauMs` | 15 | ms | Ses sırası hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `sim` — Simülasyon adımları

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `sim.bioTickS` | 1 | s | Yaşam motorunun ince adımı. | V | simülasyon varsayımı |
| `sim.coarseBioS` | 60 | s | Kaba modda yaşam motoru adımı. | V | simülasyon varsayımı |
| `sim.coarseSpeedMin` | 30 | × | Bu hızdan itibaren kaba adımlar kullanılır. | V | simülasyon varsayımı |
| `sim.coarseStepS` | 2 | s | Kaba modda davranış ve hareket adımı. | V | simülasyon varsayımı |
| `sim.entrainHPerDay` | 1,5 | sa/gün | Günlük ritmin duvar saatine yeniden uyumlanmasının en yüksek hızı (yalnız ×1 hızda). | V | simülasyon varsayımı |
| `sim.maxAdvanceRealMs` | 5000 | ms | Tek çağrıda ilerletilen en fazla gerçek süre (daha uzun boşluklar kapalı kalma sayılır). | V | simülasyon varsayımı |
| `sim.motionTickMs` | 50 | ms | Hareket adımının sim süresi (20 Hz). | V | simülasyon varsayımı |
| `sim.nameMaxLen` | 24 | karakter | Kuşa verilebilecek adın en fazla uzunluğu. | V | simülasyon varsayımı |
| `sim.slowTickS` | 60 | s | Yavaş değişkenlerin (sağlık, duygu durumu, tüy) güncellenme aralığı. | V | simülasyon varsayımı |

## `sleep` — Uyku (fizyoloji)

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `sleep.circadianPeakOffsetH` | 0,5 | sa | Uyanıklık zirvesinin aydınlık dönemin ortasına göre gecikmesi. | V | simülasyon varsayımı |
| `sleep.circadianWeight` | 0,15 | ağırlık | Uyku eğiliminde günlük uyanıklık ritminin ağırlığı. | V | simülasyon varsayımı |
| `sleep.darknessWeight` | 0,5 | ağırlık | Uyku eğiliminde karanlığın ağırlığı. | V | simülasyon varsayımı |
| `sleep.defaultLightsOffH` | 20 | sa | Varsayılan ışık kapanma saati (11 saat karanlık). Papağanların 10–12 saat karanlığa ihtiyaç duyduğu yalnız bakım önerisidir; kontrollü çalışma bulunamadı. | V | simülasyon varsayımı |
| `sleep.defaultLightsOnH` | 7 | sa | Varsayılan ışık açılma saati. | V | simülasyon varsayımı |
| `sleep.lightWakeBonus` | 0,12 | eğilim | Tam aydınlıkta bu düzeye eklenen pay: ışık açılınca, kısa bir geceden sonra da uyanıklık hücreleri ateşler. | V | simülasyon varsayımı |
| `sleep.onsetPropensity` | 0,85 | eğilim | Uyku eğilimi bu düzeyi aşınca kuş tünekte uykuya geçer. | V | simülasyon varsayımı |
| `sleep.rampMin` | 30 | dk | Alacakaranlık ve şafak geçişlerinin süresi. | V | simülasyon varsayımı |
| `sleep.sicknessGain` | 2 | kat | Hastalık tam iken uyanıkken uyku baskısının birikme hızına eklenen kat (yalnız hastalık; bitkinlik ve kalsiyum düşüklüğü değil): hasta beden uyku baskısını daha hızlı toplar, gündüz de kısa uykular gelir. Memelide IL-1 ve TNF NREM uykusunu artırır (Imeri ve Opp 2009), etkin evrede verilen LPS NREM uykusunu ~12 sa artırır (Kapás ve ark. 1998, özet); ayak tabanı iltihabı olan tavukta gündüz yavaş dalga uykusu artar (Putyora ve ark. 2023). Kuşta sayı yok; değer varsayım (V), tohum 3/4’te seçildi. | V | simülasyon varsayımı |
| `sleep.tauSleepH` | 8,6 | sa | Uykuda uyku baskısının sıfıra inme zaman sabiti. | V | simülasyon varsayımı |
| `sleep.tauWakeH` | 13,5 | sa | Uyanıkken uyku baskısının 1’e yaklaşma zaman sabiti. | V | simülasyon varsayımı |
| `sleep.wakePropensity` | 0,33 | eğilim | Uyku eğilimi bu düzeyin altına inince uyanıklık hücreleri ateşlemeye başlar. | V | simülasyon varsayımı |

## `sleepb` — Uyku (davranış)

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `sleepb.grindMaxS` | 20 | s | Uyku öncesi gaga gıcırdatmanın en uzun süresi. | V | simülasyon varsayımı |
| `sleepb.grindMinS` | 8 | s | Uyku öncesi gaga gıcırdatmanın en kısa süresi. | V | simülasyon varsayımı |
| `sleepb.settleMaxS` | 40 | s | Uyku öncesi tünekte yerleşmenin en uzun süresi. | V | simülasyon varsayımı |
| `sleepb.settleMinS` | 20 | s | Uyku öncesi tünekte yerleşmenin en kısa süresi. | V | simülasyon varsayımı |
| `sleepb.tuckS` | 3 | s | Başı sırt tüylerine sokma ve bir ayağı çekme süresi. | V | simülasyon varsayımı |
| `sleepb.wakeS` | 2,5 | s | Uyanırken başı çıkarma ve gözleri açma süresi. | V | simülasyon varsayımı |

## `soc` — soc

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `soc.base` | 0,85 | akım | Sosyal ihtiyaç sıfırken sosyal dürtü hücrelerine verilen akım. | V | simülasyon varsayımı |
| `soc.cells` | 12 | adet | Sosyal dürtü hücresi sayısı. | V | simülasyon varsayımı |
| `soc.dm.eligTauMs` | 3000 | ms | Sosyal dürtüden çağrı üretecine sinapsların uygunluk izinin sönmesi: çağrıdan sonra karşılığın beklendiği pencere. | V | simülasyon varsayımı |
| `soc.dm.expectReply` | 0,05 | 0..1 | Görülen bir canlıdan (dikkat düzeyi 1) bir çağrının ardından beklenen karşılık vericisi düzeyi. Gelen karşılık bundan azsa çağrı sinapsları zayıflar (negatif tahmin hatası), çoksa güçlenir; görülen canlı yokken beklenti de yoktur, sessizlik sinapsları değiştirmez. Colbert-White ve ark. 2011 (J Comp Psychol 125:175): tek kuş yalnızken 180 dk boyunca susmadı, odadaki sahibi onu görmezden gelince ses zamanla kesildi; değer eski sabit tabandan (0,05), kaynaktan değil. | V | simülasyon varsayımı |
| `soc.dm.learnRate` | 0,0001 | akım | Karşılık vericisi tabanından birim sapma ve birim uygunluk başına bu sinapsların değişimi (her öğrenme adımında). | V | simülasyon varsayımı |
| `soc.dm.maxGain` | 1,06 | kat | Karşılık gören çağrılarla bu sinapsların çıkabileceği en yüksek ağırlık, bağlandığı değerin katı olarak. | V | simülasyon varsayımı |
| `soc.dm.recoverDays` | 3 | gün | Sosyal dürtü-çağrı sinapslarının, karşılıklı ya da karşılıksız çağrılardan sonra bağlandıkları ağırlığa geri dönme zaman sabiti. | V | simülasyon varsayımı |
| `soc.dm.w` | 0,28 | akım | Sosyal dürtü hücresinden çağrı üretecine sinaps ağırlığı. | V | simülasyon varsayımı |
| `soc.gain` | 0,55 | akım | Sosyal ihtiyaç tamken bu akıma eklenen miktar. | V | simülasyon varsayımı |
| `soc.spread` | 0,15 | akım | Sosyal dürtü hücreleri arasındaki bireysel eşik farkı (±). | V | simülasyon varsayımı |

## `social` — Sosyal ihtiyaç

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `social.companyTauMin` | 30 | dk | Yakınında başka bir kuş varken sosyal ihtiyacın sönme zaman sabiti (tam yakınlıkta). | V | simülasyon varsayımı |
| `social.riseTauH` | 4 | sa | Uyanıkken etkileşim olmadan sosyal ihtiyacın 1’e yaklaşma zaman sabiti. | V | simülasyon varsayımı |

## `spot` — spot

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `spot.boundSpikes` | 8 | ateşleme | Yarışı, bu kadar ateşlemeye ilk ulaşan ve o an tek başına önde olan yerin hücreleri kazanır; süre içinde öne geçen olmazsa yer seçilmez, kuş o an gitmez. | V | simülasyon varsayımı |
| `spot.cellNoise` | 0,05 | akım | İniş hücrelerinin zar gürültüsü (milisaniye başına sapma). | V | simülasyon varsayımı |
| `spot.cells` | 4 | adet | Bir durma yerinin iniş hücresi sayısı (yarışan grup). | V | simülasyon varsayımı |
| `spot.episodeMs` | 120 | ms | İniş hücrelerinin bir yarışının en uzun süresi. | V | simülasyon varsayımı |
| `spot.go` | 1,15 | akım | Gitme komutunun her yerin iniş hücrelerine verdiği akım (eşiğin üstünde: duyular olmadan da her yerin hücreleri ateşler; duyular yalnız hangisinin önce varacağını değiştirir). | V | simülasyon varsayımı |
| `spot.hold` | 3 | akım | Gitme komutuna dek iniş hücrelerini tutan akım; yer görülmeyen yuvaları hep tutar. | V | simülasyon varsayımı |
| `spot.nearLen` | 2 | beden boyu | Yakınlık hücreleri bu uzaklıktaki bir yer için yarı hızda ateşler: yer göze 1 / (1 + uzaklık / bu) kadar büyük görünür. | V | simülasyon varsayımı |
| `spot.roomLen` | 0,3 | beden boyu | Bir yerin çevresindeki boş durma yerini taşıyan hücrelerin alıcı alanının genişliği (çan eğrisinin sapması), yüzey boyunca. Dalın ucundaki ya da bir bedenin yanındaki yerin alanının bir kısmı boş kalır: hücreleri daha az ateşler. | V | simülasyon varsayımı |
| `spot.senseCells` | 2 | adet | Bir durma yerinin üç duyusunun (çevresindeki boş yer, yakınlık, yolun açıklığı) her birini taşıyan hücre sayısı. | V | simülasyon varsayımı |
| `spot.settleMs` | 30 | ms | Duyu hücrelerinin, iniş hücreleri serbest bırakılmadan önce ateşlediği süre. | V | simülasyon varsayımı |
| `spot.slots` | 32 | adet | İniş devresinin bir bakışta taşıdığı durma yeri sayısı. Seçilen alanda bundan çok yer görülürse eşit aralıkla seyreltilir (elle: gözün bir bakışta aldığı yer sayısı). | V | simülasyon varsayımı |
| `spot.w.fromInh` | 0,05 | akım | Ortak baskılayıcı hücreden iniş hücresine sinaps ağırlığı (yerler birbirini tutar). | V | simülasyon varsayımı |
| `spot.w.near` | 0,2 | akım | Kuşun tam dibindeki bir yerin yakınlık hücrelerinin o yerin iniş hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `spot.w.open` | 0,15 | akım | Yolu açık görülen bir yerin hücrelerinin o yerin iniş hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `spot.w.room` | 0,2 | akım | Çevresi tümüyle boş görülen bir yerin boş yer hücrelerinin o yerin iniş hücrelerine verdiği akım. | V | simülasyon varsayımı |
| `spot.w.self` | 0,05 | akım | Aynı yerin iniş hücreleri arasındaki sinaps ağırlığı. | V | simülasyon varsayımı |
| `spot.w.toInh` | 0,05 | akım | İniş hücresinden ortak baskılayıcı hücreye sinaps ağırlığı. | V | simülasyon varsayımı |
| `spot.wander` | 0,06 | akım | Her yerin iniş hücrelerine düşen, her yarışta yeniden çekilen arka plan akımının sapması. | V | simülasyon varsayımı |

## `st` — st

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `st.arousalGain` | 0,3 | akım | Uyarılma düzeyi tamken irkilme hücrelerine eklenen akım (duyarlılaşma). | V | simülasyon varsayımı |
| `st.burstTauMs` | 50 | ms | İrkilme patlamasının ölçüldüğü pencere. | V | simülasyon varsayımı |
| `st.cells` | 12 | adet | İrkilme devresindeki hücre sayısı. | V | simülasyon varsayımı |
| `st.fleeAt` | 30 | ateşleme | Pencere içinde bu kadar ateşleme kaçma hareketini başlatır. | V | simülasyon varsayımı |
| `st.fullAt` | 45 | ateşleme | Bu kadar ateşleme en güçlü irkilme sayılır. | V | simülasyon varsayımı |
| `st.impulseMax` | 0,55 | 0..1 | En güçlü irkilmenin okunan gücü (kaçış yarışının alarm hücrelerine ve uykudan uyanmaya gider). | V | simülasyon varsayımı |
| `st.impulseMin` | 0,2 | 0..1 | En zayıf irkilmenin okunan gücü (kaçış yarışının alarm hücrelerine ve uykudan uyanmaya gider). | V | simülasyon varsayımı |
| `st.sal.w` | 0,6 | akım | İrkilme hücresinden önem hücresine sinaps ağırlığı. 2 iken tek bir irkilme hücresinin tek ateşlemesi bütün önem hücrelerini ateşletiyordu; 0,6 iken birkaçının birlikte ateşlemesi gerekir (24 Aralık 2026, tohum 971 ve 972 ile seçildi). | V | simülasyon varsayımı |
| `st.spread` | 0,1 | akım | İrkilme hücreleri arasındaki bireysel eşik farkı (±). | V | simülasyon varsayımı |
| `st.startleAt` | 8 | ateşleme | Pencere içinde bu kadar ateşleme irkilme hareketini başlatır. | V | simülasyon varsayımı |
| `st.stressGain` | 0,4 | akım | Bedenin stres düzeyi tamken irkilme hücrelerine eklenen akım. | V | simülasyon varsayımı |
| `st.tauMs` | 5 | ms | İrkilme hücresinin zar zaman sabiti (kısa: yalnız ani seslere yanıt verir). | V | simülasyon varsayımı |

## `stage` — Yaşam evreleri

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `stage.adultYears` | 4 | yıl | Erişkin evresinin başladığı yaş. | V | simülasyon varsayımı |
| `stage.seniorYears` | 30 | yıl | Yaşlılık evresinin başladığı yaş. | V | simülasyon varsayımı |
| `stage.subadultMonths` | 18 | ay | Yavruluk evresinin bittiği yaş. | V | simülasyon varsayımı |

## `startle` — İrkilme

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `startle.flinchS` | 0,35 | s | İrkilme anındaki ani çömelme süresi. | V | simülasyon varsayımı |

## `stress` — Stres

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `stress.baseline` | 0,1 | 0..1 | Sakin ortamda stresin döndüğü taban düzey. | V | simülasyon varsayımı |
| `stress.decayTauMin` | 20 | dk | Stresin taban düzeye dönme zaman sabiti. | V | simülasyon varsayımı |
| `stress.feedbackGain` | 1 | çarpan | Stres ekseninin kendini frenlemesi: yeni bir dürtüden alınan pay (1 − bu çarpan × o anki stres) kadardır. 1 = stres tamken yeni dürtü hiçbir şey eklemez; 0 = dürtüler düz toplanır. | V | simülasyon varsayımı |
| `stress.hungerThreshold` | 0,8 | 0..1 | Bu açlık düzeyinin üstünde açlık stresi eklenir. | V | simülasyon varsayımı |
| `stress.hungerTonic` | 0,2 | 0..1 | Şiddetli açlıkta stres tabanına eklenen pay. | V | simülasyon varsayımı |
| `stress.hygieneThreshold` | 0,4 | 0..1 | Temizlik bu düzeyin altına inince kirlilik stresi eklenir. | V | simülasyon varsayımı |
| `stress.hygieneTonic` | 0,1 | 0..1 | Kirli ortamda stres tabanına eklenen pay. | V | simülasyon varsayımı |

## `stretch` — stretch

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `stretch.alarm` | 2 | akım | Tam uyarılmışken germe ve esneme hücrelerini baskılayan akım. | V | simülasyon varsayımı |
| `stretch.askS` | 20 | s | Kuş serbestken germe ve esneme hücrelerinin yarışına kaç saniyede bir bakıldığı. | V | simülasyon varsayımı |
| `stretch.bothLeftOver` | 0,4 | pay | İki kanadın birlikte kalkmasından sonra her kanatta kalan tutukluk payı (bacak ve yan kaslar gerilmez). | V | simülasyon varsayımı |
| `stretch.boundSpikes` | 6 | ateşleme | Bir hareketin başlaması için hücrelerinin bir yarışta ulaşması gereken ateşleme sayısı. | V | simülasyon varsayımı |
| `stretch.busy` | 2 | akım | Kuş yerken, içerken ya da irkilmişken germe ve esneme hücrelerini baskılayan akım. | V | simülasyon varsayımı |
| `stretch.calm` | 0,1 | akım | Dinlenirken bu hücrelere eklenen akım. | V | simülasyon varsayımı |
| `stretch.cells` | 6 | adet | Germe ve esneme devresinde her duyu ve her hareket grubunun hücre sayısı. | V | simülasyon varsayımı |
| `stretch.easeTauS` | 3 | s | Kullanılan kasın (uçarken kanat, yerken çene) çözülme zaman sabiti. | V | simülasyon varsayımı |
| `stretch.episodeMs` | 100 | ms | Germe ve esneme hücrelerinin bir yarışının süresi. | V | simülasyon varsayımı |
| `stretch.jawTauMin` | 30 | dk | Kullanılmayan çenenin kaslarının tutulma zaman sabiti (1'e yaklaşır). | V | simülasyon varsayımı |
| `stretch.leftOver` | 0,1 | pay | Bir yanın gerilmesinden ya da esnemeden sonra o kasta kalan tutukluk payı. | V | simülasyon varsayımı |
| `stretch.rest` | 0,55 | akım | Germe ve esneme hücrelerinin dinlenim akımı (eşiğin altında). | V | simülasyon varsayımı |
| `stretch.runFrom` | 0,75 | akım | Bütün hareket gruplarının toplam girdisi bunun altındaysa yarış hesaplanmaz (sayısal: ölçümde bu girdilerde binde birden az kazanan çıktı). | V | simülasyon varsayımı |
| `stretch.senseBase` | 0,8 | akım | Gevşek bir kasın duyu hücrelerine gelen taban akım (eşiğin altında): az tutuk kas duyulmaz. | V | simülasyon varsayımı |
| `stretch.senseGain` | 0,8 | akım | Tam tutuk bir kasın duyu hücrelerine tabanın üstüne eklenen akım. | V | simülasyon varsayımı |
| `stretch.stiffTauMin` | 60 | dk | Kullanılmayan kanadın kaslarının tutulma zaman sabiti (1'e yaklaşır). | V | simülasyon varsayımı |
| `stretch.w.both` | 0,3 | akım | Bir kanadın tutukluğunu duyan hücrelerin iki kanadı birden geren hücrelere ilettiği akım (iki yandan birden gelir). | V | simülasyon varsayımı |
| `stretch.w.jaw` | 0,9 | akım | Çenenin tutukluğunu duyan hücrelerin esneme hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `stretch.w.one` | 0,6 | akım | Bir kanadın tutukluğunu duyan hücreler tam etkinken o yanı geren hücrelere ilettiği akım. | V | simülasyon varsayımı |
| `stretch.w.wake` | 1,2 | akım | Uyanıklığın değiştiğini duyan hücrelerin esneme hücrelerine ilettiği akım. | V | simülasyon varsayımı |
| `stretch.wakeLeft` | 0,5 | pay | Bir esnemeden sonra duyulan uyanıklık değişiminden kalan pay. | V | simülasyon varsayımı |
| `stretch.wakeTauMin` | 15 | dk | Uyanıklığın son zamanlardaki ortalamasının zaman sabiti; hücreler yalnız ortalamadan sapmayı duyar. | V | simülasyon varsayımı |
| `stretch.wander` | 0,06 | akım | Bu hücrelere düşen, yavaşça gezinen arka plan akımının sapması. | V | simülasyon varsayımı |
| `stretch.wanderTauS` | 60 | s | Bu arka plan akımının gezinme zaman sabiti. | V | simülasyon varsayımı |
| `stretch.warm` | 0,15 | akım | Bir germenin hemen ardından germe hücrelerinde kalan uyarılma akımı (tutuk kalan yan da gerilir). | V | simülasyon varsayımı |
| `stretch.warmTauS` | 40 | s | Bir germeden kalan bu uyarılmanın sönme zaman sabiti. | V | simülasyon varsayımı |

## `taste` — Doğuştan tat tercihi

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `taste.colourW` | 0,3 | ağırlık | Canlı rengin, tadılmadan önce de, yeme çekme gücünün doğuştan ölçeği. | V | simülasyon varsayımı |
| `taste.crunchW` | 0,4 | ağırlık | Çıtırlığın (gagada duyulan) sürpriz hücrelerini uyarma gücünün doğuştan ölçeği. | V | simülasyon varsayımı |
| `taste.fatW` | 1 | ağırlık | Yağ tadının sürpriz hücrelerini uyarma gücünün doğuştan ölçeği (besleyicilik değil, hoşa gitme). | V | simülasyon varsayımı |
| `taste.individualSpread` | 0,4 | oran | Tat ağırlıklarının bireyden bireye oransal farkı (±). | V | simülasyon varsayımı |
| `taste.sugarW` | 0,8 | ağırlık | Tatlılığın sürpriz hücrelerini uyarma gücünün doğuştan ölçeği. | V | simülasyon varsayımı |

## `te` — te

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `te.adaptInc` | 0,02 | akım | Tektum hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `te.adaptTauMs` | 800 | ms | Tektum hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `te.gz.w` | 0,2 | akım | Görüş alanının en kenarındaki tektum hücresinden o yanın bakış hücresine sinaps ağırlığı (ortaya doğru sıfıra iner). | V | simülasyon varsayımı |
| `te.perCell` | 2 | adet | Her ızgara gözündeki tektum hücresi sayısı. | V | simülasyon varsayımı |
| `te.st.p` | 0,3 | olasılık | Bir tektum hücresinin bir irkilme hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `te.st.recoverMs` | 10000 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `te.st.use` | 0,15 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı (refleksin kısa süreli alışması). | V | simülasyon varsayımı |
| `te.st.w` | 0,022 | akım | Bu bağlantının ağırlığı (zayıf: yalnızca görüş alanının büyük bölümü aynı anda değişirse irkilme hücreleri eşiği aşar). | V | simülasyon varsayımı |
| `te.tauMs` | 12 | ms | Tektum hücresinin zar zaman sabiti. | V | simülasyon varsayımı |
| `te.ve.p` | 0,12 | olasılık | Bir tektum hücresinin bir görsel bellek hücresine bağlanma olasılığı (rastgele; görüntü örüntüsü kodunu bu verir). | V | simülasyon varsayımı |
| `te.ve.recoverMs` | 1000 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `te.ve.sigma` | 1 | ln | Bu log-normal dağılımın genişliği. | V | simülasyon varsayımı |
| `te.ve.use` | 0,02 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı. | V | simülasyon varsayımı |
| `te.ve.w` | 0,25 | akım | Bu bağlantıdaki sinaps ağırlıklarının ortancası (log-normal dağılır). | V | simülasyon varsayımı |
| `te.ve.wMax` | 2 | akım | Bu bağlantıda bir sinapsın alabileceği en büyük ağırlık. | V | simülasyon varsayımı |

## `thirst` — Susuzluk

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `thirst.spanFrac` | 0,02 | oran | Susuzluğun 0’dan 1’e çıktığı su eksiği aralığı. | V | simülasyon varsayımı |
| `thirst.zeroDeficitFrac` | 0,002 | oran | Susuzluğun sıfır olduğu su eksiği (referans vücut suyuna oranla). | V | simülasyon varsayımı |

## `tn` — tn

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `tn.st.habRate` | 0,004 | 1/güncelleme | Bu bağlantının uzun süreli alışma hızı (ses refleksindekiyle aynı kural, kendi hızıyla: çevredeki şeyi gören hücreler sesteki liflerden çok daha az ve kısa ateşler; ses refleksinin hızı burada yüzlerce geçişte bile alıştırmıyordu). Ayar (varsayım, 10 Aralık 2026): imleç 30 saniyede bir başının çeyrek boy yakınından geçerse hiç görmemiş kuş 15-40 dakika irkilir, sonra irkilmez; birkaç gün görmeyince yeniden irkilir. Gerçek jako için ölçülmüş bir değer bilmiyorum. | V | simülasyon varsayımı |
| `tn.st.p` | 0,3 | olasılık | Kuşun çevresini gören bir tektum hücresinin bir irkilme hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `tn.st.w` | 1,6 | akım | Bu bağlantının doğuştan ağırlığı. Ayar (varsayım, 10 Aralık 2026, altı kuşta ölçüldü): imleci hiç görmemiş kuş, imleç gözünün çeyrek boy yakınından geçerse irkilir, yalnız başının üstünden geçerse kaçar; yarım boy ve ötesinden geçen imleç irkiltmez. Eski elle yazılmış kural 2 boya kadar irkiltiyordu. | V | simülasyon varsayımı |

## `trait` — Kişilik özellikleri

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `trait.sd` | 0,15 | 0..1 | Kişilik özelliklerinin bireyler arası standart sapması (ortalama 0,5). | V | simülasyon varsayımı |
| `trait.weightGain` | 0,8 | çarpan | Bir özelliğin fayda ağırlığına etkisi: ağırlık = 1 + bu değer × (özellik − 0,5). | V | simülasyon varsayımı |

## `trust` — Güven

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `trust.initialSlow` | 0,08 | 0..1 | Yeni kuşun sahibine başlangıçtaki kalıcı güveni (çekingen). | V | simülasyon varsayımı |

## `ve` — ve

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ve.adaptInc` | 0,05 | akım | Görsel bellek hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `ve.adaptTauMs` | 400 | ms | Görsel bellek hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `ve.dm.p` | 0,15 | olasılık | Görsel bellek hücresinin çağrı üretecine bağlanma olasılığı (görülen hareket çağrıyı kolaylaştırır). | V | simülasyon varsayımı |
| `ve.dm.w` | 0,18 | akım | Bu bağlantının ağırlığı. | V | simülasyon varsayımı |
| `ve.ei.p` | 0,3 | olasılık | Uyarıcı görsel bellek hücresinin baskılayıcı hücreye bağlanma olasılığı. | V | simülasyon varsayımı |
| `ve.ei.w` | 1 | akım | Uyarıcıdan baskılayıcıya sinaps ağırlığı. | V | simülasyon varsayımı |
| `ve.exc` | 200 | adet | Görsel bellek alanındaki uyarıcı hücre sayısı. | V | simülasyon varsayımı |
| `ve.ie.p` | 0,5 | olasılık | Baskılayıcı hücrenin uyarıcı görsel bellek hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `ve.ie.w` | 0,04 | akım | Baskılayıcıdan uyarıcıya sinaps ağırlığı. | V | simülasyon varsayımı |
| `ve.inh` | 40 | adet | Görsel bellek alanındaki baskılayıcı hücre sayısı. | V | simülasyon varsayımı |
| `ve.lc.p` | 0,3 | olasılık | Görsel bellek hücresinin uyarılma hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `ve.lc.recoverMs` | 120000 | ms | Bu sinapsın kaynaklarının geri dolma zaman sabiti. | V | simülasyon varsayımı |
| `ve.lc.silentP` | 0,15 | olasılık | Doğuştan bağlı olmayan bir görsel bellek hücresi–uyarılma hücresi çiftinde sessiz temas bulunma olasılığı; yeni bir görüntünün uyarıcı olmayı öğrenebilmesi için. Böyle bir temas en çok doğuştan bir sinaps kadar güçlenir. | V | simülasyon varsayımı |
| `ve.lc.use` | 0,06 | oran | Bu sinapsın her ateşlemede tükettiği kaynak oranı (aynı görüntünün dakikalar içinde yinelenmesine kısa süreli alışma). | V | simülasyon varsayımı |
| `ve.lc.w` | 1,3 | akım | Bu bağlantının doğuştan ağırlığı (yeni her görüntü değişimi uyarıcıdır). Bu sinapslar öğrenir: ardından önemli bir şey gelmeyen görüntü zamanla uyarmaz olur. | V | simülasyon varsayımı |
| `ve.tauMs` | 15 | ms | Görsel bellek alanı uyarıcı hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `vm` — vm

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `vm.adaptInc` | 0,05 | akım | Şekil belleği hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `vm.adaptTauMs` | 600 | ms | Şekil belleği hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `vm.ei.p` | 0,3 | olasılık | Uyarıcı şekil belleği hücresinin baskılayıcı hücreye bağlanma olasılığı. | V | simülasyon varsayımı |
| `vm.ei.w` | 1 | akım | Uyarıcıdan baskılayıcıya sinaps ağırlığı. | V | simülasyon varsayımı |
| `vm.exc` | 300 | adet | Şekil belleği alanındaki (görsel pallium) uyarıcı hücre sayısı. | V | simülasyon varsayımı |
| `vm.ie.p` | 0,5 | olasılık | Baskılayıcı hücrenin uyarıcı şekil belleği hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `vm.ie.w` | 0,15 | akım | Baskılayıcıdan uyarıcıya sinaps ağırlığı (etkin kümeyi seyrek tutar: her şekil az sayıda hücreyle temsil edilir). | V | simülasyon varsayımı |
| `vm.in.p` | 0,15 | olasılık | Bir kenar ya da renk hücresinin bir şekil belleği hücresine bağlanma olasılığı (rastgele; her şekil kendi hücre kümesini sürer). | V | simülasyon varsayımı |
| `vm.in.sigma` | 0,8 | ln | Bu log-normal dağılımın genişliği. | V | simülasyon varsayımı |
| `vm.in.w` | 0,12 | akım | Bu bağlantının sinaps ağırlıklarının ortancası (log-normal dağılır). | V | simülasyon varsayımı |
| `vm.in.wMax` | 0,6 | akım | Bu bağlantıda doğuştan bir sinapsın alabileceği en büyük ağırlık. | V | simülasyon varsayımı |
| `vm.inh` | 60 | adet | Şekil belleği alanındaki baskılayıcı hücre sayısı. | V | simülasyon varsayımı |
| `vm.lc.p` | 0,2 | olasılık | Şekil belleği hücresinin uyarılma hücresine bağlanma olasılığı. | V | simülasyon varsayımı |
| `vm.lc.w` | 0,6 | akım | Bu bağlantının doğuştan ağırlığı: yeni bir şekil uyarır. Görsel bellekteki gibi öğrenir: ardından önemli bir şey gelmeyen tanıdık şekil zamanla uyarmaz olur, yabancı şekil uyarmaya devam eder. | V | simülasyon varsayımı |
| `vm.learn.consolidateDays` | 30 | gün | Şekil sinapsında pekişme zaman sabiti: uzun süre tutulan öğrenme kalıcılaşır. | V | simülasyon varsayımı |
| `vm.learn.driftDays` | 5 | gün | Şekil sinapsının pekişmiş ağırlığına geri dönme zaman sabiti (uzun süre görülmeyen şeklin taze kısmı unutulur). | V | simülasyon varsayımı |
| `vm.learn.eligTauMs` | 200 | ms | Şekil sinapsında birlikte etkinlik izinin sönme zaman sabiti (yalnız aynı anda görülen şeyler birbirine bağlanır). | V | simülasyon varsayımı |
| `vm.learn.maxGain` | 3 | çarpan | Bir şekil sinapsının doğuştan ağırlığının en fazla kaç katına çıkabileceği. | V | simülasyon varsayımı |
| `vm.learn.rate` | 0,0008 | 1/güncelleme | Şekil öğrenme hızı: bakarken birlikte ateşleyen kenar/renk hücresi ile bellek hücresi arasındaki sinaps her güncellemede birlikte etkinlik izi başına bu kadar güçlenir. Yinelenen şekil (bir yüz) kendi hücre kümesini böyle bağlar. | V | simülasyon varsayımı |
| `vm.learn.scaleEveryMs` | 1000 | ms | Şekil sinapslarının bir hücreye gelen toplamının doğuştan toplamına geri ölçeklendiği aralık (sinaptik ölçekleme yavaş bir süreçtir; her güncellemede yapmak pahalı). | V | simülasyon varsayımı |
| `vm.tauMs` | 15 | ms | Şekil belleği uyarıcı hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## `vocal` — Doğal sesler

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `vocal.alarmLoud` | 1 | 0..1 | Alarm çığlığının göreli ses düzeyi. | V | simülasyon varsayımı |
| `vocal.alarmS` | 0,4 | s | Alarm çığlığının ortalama süresi. | V | simülasyon varsayımı |
| `vocal.chatterLoud` | 0,35 | 0..1 | Mırıldanmanın göreli ses düzeyi. | V | simülasyon varsayımı |
| `vocal.chatterS` | 2,5 | s | Mırıldanmanın ortalama süresi. | V | simülasyon varsayımı |
| `vocal.contactLoud` | 0,8 | 0..1 | İletişim çağrısının göreli ses düzeyi. | V | simülasyon varsayımı |
| `vocal.contactS` | 0,6 | s | İletişim çağrısının ortalama süresi. | V | simülasyon varsayımı |
| `vocal.durJitter` | 0,3 | oran | Ses sürelerinin oransal değişkenliği (±). | V | simülasyon varsayımı |
| `vocal.grindLoud` | 0,1 | 0..1 | Gaga gıcırdatmanın göreli ses düzeyi. | V | simülasyon varsayımı |
| `vocal.grindS` | 8 | s | Uyku öncesi gaga gıcırdatma sesinin ortalama süresi. | V | simülasyon varsayımı |
| `vocal.whistleLoud` | 0,6 | 0..1 | Islığın göreli ses düzeyi. | V | simülasyon varsayımı |
| `vocal.whistleS` | 1 | s | Islığın ortalama süresi. | V | simülasyon varsayımı |

## `voice` — voice

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `voice.attn.arousalGain` | 1 | kat | Uyarılma (uyarılma çekirdeğinin vericisi) tamken ses belleğinin dikkat vericisine eklenen pay: heyecan veren bir karşılaşmada duyulan daha çabuk öğrenilir. Pepperberg 1999, 2. bölüm (yazarın çerçevesi): etkileşim ne kadar uyarıyorsa öğrenme o kadar etkili; değer kitaptan değil. | V | simülasyon varsayımı |
| `voice.attn.fearCut` | 1 | oran | Önem sinyali (ürkmeyle yükselen, korku benzeri) tamken ses belleğinin dikkat vericisinden düşülen pay. Pepperberg 1999, 2. bölüm (yazarın çerçevesi): aşırı saldırgan bir model korkuyla girdinin işlenmesini engelliyor; değer kitaptan değil. | V | simülasyon varsayımı |
| `voice.attn.tauS` | 10 | s | Ses belleğinin dikkat vericisinin, canlı bir şey (hareket ya da öbür kuş) görülmez olduktan sonra sönme zaman sabiti: bakan kişi bir an başka yere dönse de konuşması öğrenilir. | V | simülasyon varsayımı |
| `voice.attn.teHz` | 1 | Hz | Ses belleğinin öğrenmesini açan dikkat vericisi, kameranın tektum hücrelerinin ortalama ateşlemesi bu değere ulaşınca tamdır (ölçüm: hareketsiz oda 0 Hz, önünden geçen bir insan 1,3–3 Hz). Pepperberg 1999, 14. bölüm: yalnız ses kaydından gri papağanlar hiçbir şey öğrenmedi; değer kitaptan değil. | V | simülasyon varsayımı |
| `voice.au.tm.eligMs` | 50 | ms | İşitme–ses belleği sinapsındaki birlikte etkinlik izinin sönme zaman sabiti. | V | simülasyon varsayımı |
| `voice.au.tm.inh` | 0,17 | eşik | Her etkin işitme hücresinin her ses belleği hücresine yerel ara hücreler üzerinden verdiği sabit baskı (bir bant belleği ancak öğrenilmiş sinapsı bundan güçlüyse uyarır). | V | simülasyon varsayımı |
| `voice.au.tm.maxGain` | 4 | kat | İşitme–ses belleği sinapsının duyulan seslerle büyüyebileceği en büyük kat (doğuştan ağırlığına göre). | V | simülasyon varsayımı |
| `voice.au.tm.minGain` | 0,25 | kat | İşitme–ses belleği sinapsının küçülebileceği en düşük kat (doğuştan ağırlığına göre). | V | simülasyon varsayımı |
| `voice.au.tm.rate` | 0,0002 | 1/iz | Başkasının sesi duyulurken işitme–ses belleği sinapsının birlikte etkinlik izi başına büyüme hızı (kendi sesi duyulurken büyümez). | V | simülasyon varsayımı |
| `voice.au.tm.w` | 0,2 | eşik | İşitme hücresinden ses belleği hücresine giden sinapsın doğuştan ortalama ağırlığı (her sinaps 0,25 ile 1,75 katı arasında rastgele). | V | simülasyon varsayımı |
| `voice.auCells` | 3 | adet | Ses öğrenme devresinde her frekans bandından girdi alan işitme hücresi sayısı. | V | simülasyon varsayımı |
| `voice.auMax` | 3 | eşik | İşitme hücresine bir bandın verebileceği en büyük akım (çok yüksek seste hücreler doyar). | V | simülasyon varsayımı |
| `voice.auPerDb` | 0,05 | 1/dB | İşitme hücresine bandın işitme eşiğinin üstündeki her desibel için verilen akım (eşiğin 20 dB üstü tam ateşleme eşiğine getirir). | V | simülasyon varsayımı |
| `voice.avgCalls` | 20 | ötüş | Kendi sesinin belleğe benzerliğinin beklenen değerini izleyen ortalamanın kaç ötüşü kapsadığı (pekiştirme bu beklentiye göre ölçülür). | V | simülasyon varsayımı |
| `voice.callMs` | 300 | ms | Ses devresinin bir ötüşün sesini kurmak için yaşadığı süre. | V | simülasyon varsayımı |
| `voice.ck.vm.maxGain` | 6 | kat | Ses öncesi–ses kası sinapsının pekiştirmeyle büyüyebileceği en büyük kat (doğuştan ağırlığına göre). | V | simülasyon varsayımı |
| `voice.ck.vm.minGain` | 0,1 | kat | Ses öncesi–ses kası sinapsının küçülebileceği en düşük kat (doğuştan ağırlığına göre). | V | simülasyon varsayımı |
| `voice.ck.vm.rate` | 0,0002 | 1/ateşleme² | Bir ötüşten sonra ses öncesi–ses kası sinapsının değişim hızı: pekiştirme × ses öncesi hücrenin ateşlemesi × ses kası hücresinin her zamankinden fazla ya da az ateşlemesi başına. | V | simülasyon varsayımı |
| `voice.ck.vm.top` | 0,3 | eşik | Ses öncesi–ses kası sinapsının mutlak üst sınırı (doğuştan zayıf bantlar da bu kadar güçlenebilir). | V | simülasyon varsayımı |
| `voice.ck.vm.w` | 0,12 | eşik | Ses öncesi hücreden doğuştan ıslığın en güçlü bandındaki ses kası hücresine giden sinapsın ağırlığı. | V | simülasyon varsayımı |
| `voice.ckCells` | 8 | adet | Bir ötüşü başlatan ses öncesi (premotor) hücre sayısı. | V | simülasyon varsayımı |
| `voice.ckDrive` | 1,4 | eşik | Ötüş boyunca ses öncesi hücrelere verilen akım. | V | simülasyon varsayımı |
| `voice.consolidateDays` | 30 | gün | Ses belleğinde uzun süre tutulan izin kalıcı hale gelme (pekişme) zaman sabiti. | V | simülasyon varsayımı |
| `voice.daMax` | 2 | oran | Bir ötüşten sonraki pekiştirme sinyalinin iki yöndeki en büyük değeri. | V | simülasyon varsayımı |
| `voice.exploreSd` | 0,2 | eşik | Her ötüşte her bandın ses kası hücrelerine gelen değişkenlik akımının standart sapması (ses her seferinde biraz farklı çıkar; öğrenme bu farklardan olur). | V | simülasyon varsayımı |
| `voice.innateFloor` | 0,15 | oran | Doğuştan ıslıkta en zayıf bantlara giden sinapsın en güçlü banda göre oranı (her bant biraz ses verebilir). | V | simülasyon varsayımı |
| `voice.innateHz` | 1800 | Hz | Doğuştan ıslığın en güçlü olduğu frekans (öğrenmeden önceki ses). | V | simülasyon varsayımı |
| `voice.innateWidth` | 3 | bant | Doğuştan ıslığın en güçlü bandın iki yanına yayıldığı band sayısı (Gauss genişliği). | V | simülasyon varsayımı |
| `voice.loudDb` | -24 | dBFS | Kuşun kendi sesini kendi kulağında duyduğu toplam düzey (ses enerjisi bantlara paylaştırılır). | V | simülasyon varsayımı |
| `voice.matchFloor` | 10 | ateşleme | Pekiştirme, kendi sesine bellek yanıtının beklenenden farkının beklenene oranıdır; beklenen bundan azsa bu değere bölünür (birkaç ateşlemelik fark haber sayılmaz). | V | simülasyon varsayımı |
| `voice.memoryDays` | 20 | gün | Ses belleğinin duyulmayan seslerin izini doğuştan haline doğru unutma zaman sabiti. | V | simülasyon varsayımı |
| `voice.motorDays` | 60 | gün | Öğrenilmiş sesin doğuştan ıslığa doğru unutulma zaman sabiti. | V | simülasyon varsayımı |
| `voice.practiceFull` | 0,02 | oran | Ses belleği sinapslarının yavaş kopyadan toplam uzaklığı, kopyanın toplamının bu payına ulaşınca alıştırma isteği tamdır (ölçüm: biri görülürken 10 s duyulan yeni bir ton yaklaşık 0,012 uzaklık bırakır). | V | simülasyon varsayımı |
| `voice.practiceTauH` | 24 | sa | Ses belleğinin izini geriden izleyen yavaş kopyanın zaman sabiti: bellek bu kopyadan ne kadar uzaksa son bir günde o kadar yeni şey öğrenilmiştir (alıştırma isteği). Pepperberg 1999, 12. bölüm: "none" eğitiminin ilk akşamı Alex yalnızken ona yakın sesi en çok alıştırdı; değer kitaptan değil. | V | simülasyon varsayımı |
| `voice.ti.tm.w` | 0,12 | eşik | Baskılayıcı ara hücreden ses belleği hücresine giden sinapsın ağırlığı. | V | simülasyon varsayımı |
| `voice.tiCells` | 4 | adet | Ses belleği hücrelerini ortaklaşa baskılayan ara hücre sayısı (bellek hücreleri birbiriyle yarışır). | V | simülasyon varsayımı |
| `voice.tm.ti.w` | 0,04 | eşik | Bir ses belleği hücresinden baskılayıcı ara hücreye giden sinapsın ağırlığı. | V | simülasyon varsayımı |
| `voice.tmAdapt` | 0,08 | eşik | Ses belleği hücresinin her ateşlemede kazandığı uyum akımı (uzun seste yanıt biraz azalır). | V | simülasyon varsayımı |
| `voice.tmAdaptMs` | 300 | ms | Ses belleği hücrelerindeki uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `voice.tmCells` | 32 | adet | Duyulan seslerin izini tutan ses belleği (şablon) hücresi sayısı. | V | simülasyon varsayımı |
| `voice.tmRest` | 0,98 | eşik | Ses belleği hücrelerinin dinlenme akımı (eşiğin altında: ses gelmeden ateşlemezler). | V | simülasyon varsayımı |
| `voice.vmCells` | 2 | adet | Her frekans bandının ses kası (motor) hücre sayısı; bandın sesteki payı bu hücrelerin ateşlemesinden okunur. | V | simülasyon varsayımı |
| `voice.vmRest` | 0,7 | eşik | Ses kası hücrelerinin dinlenme akımı (eşiğin altında: ses öncesi hücreler sürmeden ateşlemezler). | V | simülasyon varsayımı |

## `void` — Dışkılama

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `void.hardCapG` | 12 | g | Bu doluluğun üstünde uykuda bile dışkılama zorunlu olur. | V | simülasyon varsayımı |
| `void.jitterMax` | 1,15 | çarpan | Her dışkıdan sonra yeniden çekilen eşik çarpanının üst sınırı. | V | simülasyon varsayımı |
| `void.jitterMin` | 0,85 | çarpan | Her dışkıdan sonra yeniden çekilen eşik çarpanının alt sınırı. | V | simülasyon varsayımı |
| `void.locomotionFactor` | 0,85 | çarpan | Yürürken veya tırmanırken dışkılama eşiği çarpanı. | V | simülasyon varsayımı |
| `void.minFillG` | 0,02 | g | Bundan az kloaka içeriği dışkı olarak atılmaz (boş sayılır). | V | simülasyon varsayımı |
| `void.reflexS` | 1,2 | s | Dışkılama hareketinin toplam süresi (çömelme, kuyruk kaldırma, bırakma, küçük adım). | V | simülasyon varsayımı |
| `void.reflexVoidAtS` | 0,6 | s | Dışkılama hareketinin başından dışkının bırakıldığı ana kadar geçen süre. | V | simülasyon varsayımı |
| `void.refractoryMin` | 4 | dk | Bir dışkılamadan sonra yenisinin istenmediği en kısa süre. | V | simülasyon varsayımı |
| `void.sleepFactor` | 9 | çarpan | Uykuda dışkılama eşiğinin çarpanı (gece tutma, büyük sabah dışkısı). | V | simülasyon varsayımı |
| `void.stressGain` | 0,4 | oran | Tam streste dışkılama eşiğindeki oransal düşüş. | V | simülasyon varsayımı |
| `void.thresholdG` | 1,3 | g | Uyanık ve sakin kuşta dışkılama isteğini başlatan kloaka doluluğu. Günlük dışkı sayısı buradan çıkar; hiçbir papağanda ölçülmüş sayı yok, evcil kuş kaynakları günde 10–50 der. | V | simülasyon varsayımı |

## `vp` — vp

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `vp.adaptInc` | 0,3 | akım | Islık ve gevezelik üreteci hücresinin her ateşlemede biriken uyum akımı: bir sesten sonra hücreler bir süre yorgun. | V | simülasyon varsayımı |
| `vp.adaptTauMs` | 20000 | ms | Islık ve gevezelik üreteçlerinde uyum akımının sönme zaman sabiti (yirmi saniye kadar). | V | simülasyon varsayımı |
| `vp.base` | 0,6 | akım | Islık ve gevezelik üreteci hücrelerinin sürekli girdisi (tek başına eşiğin altında: ses ancak uyanıklık hücreleri onları uyarınca çıkar). | V | simülasyon varsayımı |
| `vp.burstTauMs` | 100 | ms | Islık ve gevezelik üreteçlerinin ateşlemesinin ölçüldüğü pencere. | V | simülasyon varsayımı |
| `vp.cells` | 8 | adet | Islık ve gevezelik üreteçlerinin her birinin hücre sayısı (kuşun kendiliğinden sesleri). | V | simülasyon varsayımı |
| `vp.noise` | 0,45 | akım | Islık ve gevezelik üreteci hücrelerindeki akım gürültüsünün standart sapması. | V | simülasyon varsayımı |
| `vp.p` | 0,5 | olasılık | Islık ve gevezelik üreteci hücrelerinin birbirine bağlanma olasılığı. | V | simülasyon varsayımı |
| `vp.soundAt` | 5 | ateşleme | Pencere içinde bu kadar ateşleme bir ıslık ya da gevezelik başlatır. | V | simülasyon varsayımı |
| `vp.w` | 0,8 | akım | Islık ve gevezelik üreteci hücreleri arasındaki sinaps ağırlığı (ateşlemeyi bir seste eşzamanlar). | V | simülasyon varsayımı |
| `vp.wake.adaptInc` | 0,00001 | akım | Uyanıklık hücresinin her ateşlemede biriken çok yavaş uyum akımı: ışıklı saatlerde birikir, gece söner; sabahın ilk saati en sesli. | V | simülasyon varsayımı |
| `vp.wake.adaptTauMs` | 3600000 | ms | Uyanıklık hücrelerinde yavaş uyum akımının sönme zaman sabiti (bir saat kadar). | V | simülasyon varsayımı |
| `vp.wake.cells` | 8 | adet | Islık ve gevezelik üreteçlerini uyaran uyanıklık hücrelerinin sayısı. | V | simülasyon varsayımı |
| `vp.wake.light` | 1,2 | akım | Tam ışıkta uyanıklık hücrelerine giren akım (karanlıkta sıfır: karanlıkta kendiliğinden ses yok; Pepperberg 1999, 12. bölüm). | V | simülasyon varsayımı |
| `vp.wake.noise` | 0,2 | akım | Uyanıklık hücrelerindeki akım gürültüsünün standart sapması. | V | simülasyon varsayımı |
| `vp.wake.rest.gainMs` | 20000 | ms | Uyanıklık hücresinin ateşleme eğrisinde her girdi düzeyinin ölçüldüğü süre (aynı hücre denklemiyle adım adım). | V | simülasyon varsayımı |
| `vp.wake.rest.gainStep` | 0,01 | akım | Uyanıklık hücresinin ateşleme eğrisinin ölçüldüğü girdi aralığı (aynı hücre denklemi ve gürültüsüyle bir kez ölçülür). | V | simülasyon varsayımı |
| `vp.wake.rest.spanTau` | 12 | kat | Yaşanmayan sürenin, uyanıklık hücreleri için hesaplanan son kısmı (uyum zaman sabitinin bu katı); daha öncesinin izi çoktan sönmüş sayılır. | V | simülasyon varsayımı |
| `vp.wake.rest.stepS` | 10 | s | Beyin adım adım yaşanmadığı (kulak ve kamera kapalı) sürede, uyanıklık hücrelerinin ışıkla süren yavaş uyumunun hesaplandığı adım; hesap yöntemi, davranış değil. | V | simülasyon varsayımı |
| `vp.wake.spread` | 0,3 | akım | Uyanıklık hücrelerinin uyarılabilirliğindeki hücreden hücreye fark (yarı genişlik): ışık yanınca hepsi birden ateşlemez. | V | simülasyon varsayımı |
| `vp.wake.w` | 0,1 | akım | Her uyanıklık hücresinden her ıslık ve gevezelik üreteci hücresine giden sinapsın ağırlığı. | V | simülasyon varsayımı |

## `water` — Su dengesi

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `water.dehydrationSpanFrac` | 0,05 | oran | Su eksiği referansın bu oranına ulaştığında su tasarrufu tam devrededir. | V | simülasyon varsayımı |
| `water.evapCoef` | 0,28 | g/gün | Buharlaşma su kaybı denkleminin sabiti: kayıp = sabit × M[g]^üs (etkinlik çarpanlarından önce). | K-zayıf | Genel kuş allometrisi: 25 °C’de toplam buharlaşma kaybı = 0,28·M[g]^0,701 g/gün (450 g için ~20 mL/gün; diğer denklem −0,365 + 0,585·log M ile ~15 mL/gün). Aralığın üst ucu seçildi; jakoda ölçüm yok, denklemlerin hangi kaynağa ait olduğu belirsiz; ikinci doğrulama, arama özetleri |
| `water.evapExponent` | 0,701 | üs | Buharlaşma su kaybı denkleminin kütle üssü. | K-zayıf | Genel kuş allometrisi: 25 °C’de toplam buharlaşma kaybı = 0,28·M[g]^0,701 g/gün (450 g için ~20 mL/gün; diğer denklem −0,365 + 0,585·log M ile ~15 mL/gün). Aralığın üst ucu seçildi; jakoda ölçüm yok, denklemlerin hangi kaynağa ait olduğu belirsiz; ikinci doğrulama, arama özetleri |
| `water.evapFlight` | 4 | çarpan | Uçuşta buharlaşma kaybı çarpanı. | V | simülasyon varsayımı |
| `water.evapLocomotion` | 1,5 | çarpan | Yürüme ve tırmanmada buharlaşma kaybı çarpanı. | V | simülasyon varsayımı |
| `water.evapMaintenance` | 1,3 | çarpan | Bakım etkinliklerinde buharlaşma kaybı çarpanı. | V | simülasyon varsayımı |
| `water.evapRestQuiet` | 1 | çarpan | Sakin tünemede buharlaşma kaybı çarpanı. | V | simülasyon varsayımı |
| `water.evapSleep` | 0,7 | çarpan | Uykuda buharlaşma kaybı çarpanı. | V | simülasyon varsayımı |
| `water.overhydrationSpanFrac` | 0,02 | oran | Vücut suyu fazlası referansın bu oranına ulaştığında dışkı en sulu halindedir. | V | simülasyon varsayımı |
| `water.protectFloorFrac` | 0,85 | oran | Koruyucu taban: vücut suyu referansın bu oranına yaklaşırken kayıplar sıfıra iner (v1’de ölüm yok). | V | simülasyon varsayımı |
| `water.protectSpanFrac` | 0,05 | oran | Koruyucu tabanın üstünde su kayıplarının kademeli kısıldığı aralık. | V | simülasyon varsayımı |

## `wc` — wc

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `wc.inh` | 0,45 | akım | Alıcı alanının yanlış yanındaki merkez retina hücresinden kenar hücresine baskılayıcı ağırlık (fg.ws.inh gibi; uyarıcıya eşit: düz bir alan kenar sayılmaz). | V | simülasyon varsayımı |
| `wc.stride` | 2 | kare | Merkezdeki kenar hücrelerinin aralığı: her iki merkez karesinde bir yer, her yerde dört yönelim ve iki kutupta sekiz hücre. Sinapsları foveadaki kenar hücreleriyle aynı kuraldandır: kenar çizgisinden uzaklıkla büyür, merkezden uzaklaştıkça söner, düz bir yüzeyde uyarı ve baskı eşittir. | V | simülasyon varsayımı |
| `wc.w` | 0,45 | akım | Merkezin retina hücresinden, alıcı alanının doğru yanındaki kenar hücresine sinaps ağırlığı, kenar çizgisinden bir merkez karesi uzaklıkta (fg.ws.w gibi). Merkezdeki bir kenar hücresi 4 x 4 kareye bakar, foveadaki 5 x 5 kareye; bu değerle ikisinin keskin bir kenardan aldığı toplam akım aynıdır (0,3 x 8,34 = 0,45 x 5,58). | V | simülasyon varsayımı |

## `world` — Dünya ve yerleşim

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `world.beakDipLen` | 0,012 | boy | Su içerken gaga ucunun su yüzeyinin altına girdiği derinlik. | V | simülasyon varsayımı |
| `world.beakDownAheadLen` | 0,47 | boy | Başını eğip boynunu göğsüne geri katlamadan aşağı uzatan kuşun gaga ucunun ayak noktasının ne kadar önüne indiği. Gaga kabın içinde, iç genişliği boyunca buraya en yakın içerik noktasına gider (kabın ortasına değil). Çekirdeğin kararı değil, beden geometrisi. | K-zayıf | Çizilen bedenin kendi ölçüsü: geometri taraması (motor oturumu, 18 Ara 2026; boyun geriye katlanmadan, gövde -25..+5 derece, boyun uzaması en çok 0,30) gaganın 0,42-0,52 L önüne inebildiğini buldu, bu bandın ortası. Denetim: YouTube yYO1nBesLeY (tek kuş, kaptan yerken gaga ayakların yaklaşık 0,5 L önünde). |
| `world.beakReachDownLen` | 0,35 | boy | Kuşun durduğu daldan gagasıyla uzanabildiği kap ağzının ayak noktasının en çok ne kadar altında olabileceği (eğilip boynunu uzatarak). Kap ağzı başın üstünde de olamaz (world.headUpLen). Kendi kabı da başkasının kabı da aynı ölçüyle. Varsayım: ölçülmedi; Jako'nun kap ağzı kendi dalının yaklaşık 0,14 boy altında. | V | simülasyon varsayımı |
| `world.beakReachMaxLen` | 0,62 | boy | Kuşun durduğu yerden gagasıyla uzanabildiği en uzak kap ortası (yatay). Daha uzaktaki kaba uzanma hedefi verilmez. | V | simülasyon varsayımı |
| `world.beakSideReachLen` | 0,4 | boy | Gagasını yandan (başka bir kuşun başına, gövdesine) uzatan kuşun ayaklarının önünde varabildiği en uzak yer; çizimdeki iskeletle 11 Aralık 2026 ölçüldü. | V | simülasyon varsayımı |
| `world.beakSideUpMaxLen` | 0,6 | boy | Yandan uzanan gaganın varabildiği en yüksek yer (ayak noktasından yukarı); çizimdeki iskeletle ölçüldü. | V | simülasyon varsayımı |
| `world.beakSideUpMinLen` | 0,5 | boy | Yandan uzanan gaganın varabildiği en alçak yer (ayak noktasından yukarı); daha alçağa gaga yukarıdan iner. Çizimdeki iskeletle ölçüldü. | V | simülasyon varsayımı |
| `world.bellyDownLen` | 0,19 | boy | Uçan kuşun karnının gövde ortasından aşağı uzanışı (eşyaya karşı; çizimdeki gövde dairesinden). | V | simülasyon varsayımı |
| `world.bellyHalfLen` | 0,2 | boy | Uçan kuşun karnının, gövde ortasından öne ve arkaya yarı uzunluğu (eşyaya karşı; çizimdeki gövde dairesinin yarıçapı). | V | simülasyon varsayımı |
| `world.bodyDownLen` | 0,22 | boy | Duran kuşun beden kutusunun ayak noktasından aşağı uzanışı (kuyruk ucu tüneğin altına sarkar). | V | simülasyon varsayımı |
| `world.bodyEndsDownLen` | 0,14 | boy | Uçan kuşun başının ve kuyruğunun gövde ortasından aşağı uzanışı (eşyaya karşı; çizimdeki baş ve kuyruk dairelerinden). | V | simülasyon varsayımı |
| `world.bodyFlightDownLen` | 0,35 | boy | Uçan kuşun beden kutusunun gövde ortasından aşağı uzanışı (başka bir kuşa karşı; kanat vuruşuna da yer bırakır). | V | simülasyon varsayımı |
| `world.bodyFlightHalfLen` | 0,45 | boy | Uçan kuşun beden kutusunun gövde ortasından öne ve arkaya yarı uzunluğu. | V | simülasyon varsayımı |
| `world.bodyFlightUpLen` | 0,4 | boy | Uçan kuşun beden kutusunun gövde ortasından yukarı uzanışı. | V | simülasyon varsayımı |
| `world.bodyFrontLen` | 0,25 | boy | Duran kuşun beden kutusunun ayak noktasından öne uzanışı (göğüs, baş, gaga ucu). Çizilen kuşta 11 Aralık 2026 ölçüldü: gaga ucu 0,20, baş 0,23 boy önde. | V | simülasyon varsayımı |
| `world.bodyHalfLen` | 0,45 | boy | Duran kuşun beden kutusunun ayak noktasından arkaya uzanışı (kuyruk ucuna ve kanatlara yer). Kuş ancak kuyruğunun süpüreceği yer boşsa döner. | V | simülasyon varsayımı |
| `world.bodyLengthM` | 0,33 | m | Kuşun gaga ucundan kuyruk ucuna boyu; ekran ölçeği = boy (DIP) / bu değer. | V | simülasyon varsayımı |
| `world.bodyUpLen` | 0,68 | boy | Duran kuşun beden kutusunun ayak noktasından yukarı, başın tepesine uzanışı. | V | simülasyon varsayımı |
| `world.centreHeightLen` | 0,24 | boy | Ayakta duran kuşta gövde merkezinin ayak temas noktasından yüksekliği. | V | simülasyon varsayımı |
| `world.clearLen` | 0,12 | boy | Bir cismin üstünden uçan kuşun, cisimle arasında bırakmaya çalıştığı boşluk (yer yoksa yarısıyla, o da olmazsa boşluksuz geçer). | V | simülasyon varsayımı |
| `world.cupBottomFrac` | 0,5 | oran | Çelik kabın düz tabanının yarıçapı, ağız yarıçapına oranla. Çizim (props.ts bowlShape) aynı sayıyı kullanır; gaganın kabın içinde gidebildiği genişlik bundan çıkar. | V | simülasyon varsayımı |
| `world.cupContentInsetDip` | 0,25 | DIP | Kabın içindekinin (su yüzeyi, yem yatağı) iç duvardan geri çekildiği pay (çizimdeki kap). | V | simülasyon varsayımı |
| `world.cupHeightLen` | 0,12 | boy | Kabın yüksekliği (ağız çapının onda dördü: sığ çelik kap). | V | simülasyon varsayımı |
| `world.cupOffsetLen` | 1,17 | boy | Yem ve su kaplarının tünek ortasından yatay uzaklığı (tüneğin iki ucunun hemen ötesi; arada kabı tutan halkaya yer kalır). | V | simülasyon varsayımı |
| `world.cupRimHalfLen` | 0,15 | boy | Kap ağzının yarı genişliği (33 cm boyundaki kuş için yaklaşık 10 cm çapında kap). | V | simülasyon varsayımı |
| `world.cupRimRiseLen` | 0,043 | boy | Kap ağzının tünek üst yüzeyinden yüksekliği. | V | simülasyon varsayımı |
| `world.cupSurfaceEmptyFrac` | 0,85 | oran | Boş kabın içindeki düzlemin (tabanın hemen üstü) ağızdan derinliği, kap yüksekliğine oranla. Çizim ve gaganın uzandığı yer aynı sayıyı kullanır. | V | simülasyon varsayımı |
| `world.cupSurfaceRiseFrac` | 0,736 | oran | Tam dolu kapta içindekinin yüzeyinin boş kaba göre yükselmesi, kap yüksekliğine oranla (dolulukla doğrusal). | V | simülasyon varsayımı |
| `world.cupWallFrac` | 0,045 | oran | Çelik kabın et kalınlığı, ağız yarıçapına oranla (çizimdeki kap). | V | simülasyon varsayımı |
| `world.cupWallMinDip` | 0,8 | DIP | Çelik kabın en ince et kalınlığı (çizimdeki kap). | V | simülasyon varsayımı |
| `world.defaultLengthDip` | 140 | DIP | Kuşun ekrandaki varsayılan boyu. | V | simülasyon varsayımı |
| `world.dropFallStepS` | 0,005 | s | Düşen dışkının yolunun önündeki katılara karşı sınandığı en uzun zaman parçası; parçanın içinde yol yerçekiminin tam çözümüdür. Sayısal çözünürlük, kuşun davranışı değil. | V | simülasyon varsayımı |
| `world.droppingFaecesDryHalfLifeH` | 6 | sa | Islak dışkı kısmının kuru maddesine doğru kuruma yarı ömrü (temizlik göstergesinde). | V | simülasyon varsayımı |
| `world.droppingLiquidHalfLifeMin` | 60 | dk | Dışkının berrak sıvı kısmının zemine/kâğıda emilip buharlaşma yarı ömrü (temizlik göstergesinde). | V | simülasyon varsayımı |
| `world.eatSpotLen` | 0,8 | boy | Kuşun kaba uzanırken tünekte durduğu noktanın tünek ortasından uzaklığı. | V | simülasyon varsayımı |
| `world.featherCoatLen` | 0,03 | boy | Tüy örtüsünün kalınlığı: başka bir kuşun bedenine bu kadar kala tüyler değer ve adım yavaşlar (sert duruş yok). | V | simülasyon varsayımı |
| `world.featherYield` | 0,25 | oran | Tüyler değerken atılan adımın serbest adıma oranı (tüy esner, beden ağır ağır yaslanır). | V | simülasyon varsayımı |
| `world.feetHalfLen` | 0,1 | boy | Duran kuşun ayaklarının ve bacaklarının, ayak noktasından iki yana kapladığı yer (eşyaya karşı; çizimdeki ayak dairesinin yarıçapı). | V | simülasyon varsayımı |
| `world.fitHeightLen` | 3,3 | boy | Eşya ölçeği en fazla oda yüksekliği / bu değer kadar olabilir. | V | simülasyon varsayımı |
| `world.fitWidthLen` | 4,2 | boy | Eşya ölçeği en fazla oda genişliği / bu değer kadar olabilir (küçük ekranda tünek küçülür). | V | simülasyon varsayımı |
| `world.flightMaxSlopeDeg` | 60 | derece | Bir cismin üstünden aşan uçuşta tırmanışın ve inişin ortalama eğiminin üst sınırı; daha dik gerektiren yol, yol sayılmaz. | V | simülasyon varsayımı |
| `world.foodCapacityG` | 60 | g | Yem kabının alabileceği en fazla yem kütlesi. | V | simülasyon varsayımı |
| `world.foodHeapEmptyShare` | 0,35 | oran | Kap boşalırken yem tümseğinin kalan payı (doluluk 0 iken tam tümseğin bu kadarı). | V | simülasyon varsayımı |
| `world.foodHeapFrac` | 0,2 | oran | Tam dolu yem kabında yemin ortada yaptığı tümseğin yüksekliği, kap yüksekliğine oranla. | V | simülasyon varsayımı |
| `world.freeSpotSteps` | 48 | adet | Dolu bir yerin yanında boş yer aranırken yüzey boyunca denenen adım sayısı. | V | simülasyon varsayımı |
| `world.gravityMps2` | 9,80665 | m/s² | Yerçekimi ivmesi: standart değer (CGPM 1901 tanımı). Konuşa yaklaşan kuşun kanatları ağırlığı taşır ve gövdeyi yavaşlatır; kanadın kuvvetinin yönü bu ikisinin bileşkesi, burnun kalkışı da ona göre. | V | simülasyon varsayımı |
| `world.groundInsetDip` | 4 | DIP | Zeminin çalışma alanının alt kenarından yüksekliği. | V | simülasyon varsayımı |
| `world.headAheadLen` | 0,15 | boy | Duran kuşta başın (gaga kökünün) ayak noktasının ne kadar önünde durduğu; gagayla dokunulacak en yakın şey buradan aranır. | V | simülasyon varsayımı |
| `world.headUpLen` | 0,55 | boy | Duran kuşta başın (gaga kökünün) ayak noktasından yüksekliği; gagayla dokunulacak en yakın şey buradan aranır. | V | simülasyon varsayımı |
| `world.hipBackHalfLen` | 0,137 | boy | Kalçanın en geniş yerindeki yarı genişliği (yukarıdan bakış; aynı ölçüm). | V | simülasyon varsayımı |
| `world.hipBackLen` | 0,146 | boy | Kalçanın en geniş yerinin ayakların ne kadar arkasında durduğu (yukarıdan bakış; aynı ölçüm). | V | simülasyon varsayımı |
| `world.hipDownLen` | 0,035 | boy | Duran kuşun kalçasının ayak noktasından aşağı sarkışı (çizilen deride 240 duruşta en çok 0,031 boy ölçüldü). | V | simülasyon varsayımı |
| `world.hipEndHalfLen` | 0,029 | boy | Kalçanın kuyruk dibindeki yarı genişliği (yukarıdan bakış; aynı ölçüm). | V | simülasyon varsayımı |
| `world.hipEndLen` | 0,463 | boy | Kalçanın kuyruk dibinde bittiği yerin ayaklardan arkaya uzaklığı (yukarıdan bakış; aynı ölçüm). Bundan ötesi esneyen kuyruk tüyüdür. | V | simülasyon varsayımı |
| `world.hipHalfLen` | 0,132 | boy | Tünekte duran kuşun kalçasının, ayakların üstünde, yukarıdan bakışta yarı genişliği (kaplara karşı). Çizilen derinin 37 kayıtlı duruşta, 13 dönüş açısında ölçülen dış çizgisinden (defter §278). | V | simülasyon varsayımı |
| `world.homeSpotLen` | 0,3 | boy | Kuşun tünekteki olağan durma ve uyuma noktasının tünek ortasından uzaklığı. | V | simülasyon varsayımı |
| `world.hygieneFullG` | 30 | g | Ortamdaki toplam dışkı kütlesi bu değere ulaşınca temizlik göstergesi sıfır olur. | V | simülasyon varsayımı |
| `world.landTries` | 12 | adet | İstenen yere doğrudan varılamadığında, yakınında inilebilecek yer olarak denenen en çok yer sayısı (en yakından başlayarak). | V | simülasyon varsayımı |
| `world.maxDroppings` | 150 | adet | Ayrı ayrı tutulan en fazla dışkı izi; fazlası en eskilerle birleştirilir (kütle korunur). | V | simülasyon varsayımı |
| `world.maxLengthDip` | 260 | DIP | Kullanıcının seçebileceği en büyük kuş boyu. | V | simülasyon varsayımı |
| `world.minLengthDip` | 80 | DIP | Kullanıcının seçebileceği en küçük kuş boyu. | V | simülasyon varsayımı |
| `world.minRoomDip` | 240 | DIP | Bir odanın (ekran çalışma alanının) kabul edilen en küçük kenar uzunluğu. | V | simülasyon varsayımı |
| `world.outsideGlideS` | 0,25 | s | Komşu kuşun gövdesinin, son görüldüğü yerden şimdi görüldüğü yere kayma süresinin üst sınırı: uygulama komşuya bu aralıkla bakar (HABITAT_READ_MS, 250 ms); gövde iki bakış arasında yürüdü, yeni yerine sıçramadı. Kuşun davranışı değil, çarpışma cisminin zaman çözünürlüğü. | V | simülasyon varsayımı |
| `world.outsideMax` | 20 | adet | Aynı anda dikkate alınan başka beden ve başka dal sayısının üst sınırı (komşu kuşun ana hattı, en çok 10 parçası, kapları ve yuva kovuğunun dört duvarı sığsın diye 20). | V | simülasyon varsayımı |
| `world.outsidePerchMinLen` | 0,15 | boy | Başka bir programın çizdiği dalın, kuşun üzerinde durabilmesi için en az uzunluğu. | V | simülasyon varsayımı |
| `world.pathSamples` | 48 | adet | Bir uçuş yolunun bir cismin altından geçip geçmediği sınanırken yol üzerinde bakılan nokta sayısı. | V | simülasyon varsayımı |
| `world.perchHalfLen` | 1 | boy | Tüneğin yarı uzunluğu. | V | simülasyon varsayımı |
| `world.perchHeightLen` | 2,26 | boy | Oyun standı kuruluysa ana tüneğin zeminden yüksekliği. | V | simülasyon varsayımı |
| `world.perchMinHeightLen` | 0,42 | boy | Tek tüneğin zeminden en az yüksekliği (kaplar ve kuşun kuyruğu yere değmesin). | V | simülasyon varsayımı |
| `world.perchRadiusLen` | 0,045 | boy | Ana tüneğin kesit yarıçapı (çapı kuş boyunun yaklaşık yüzde 9 kadarı: ayak dalı sarar, parmak uçları buluşmaz). | V | simülasyon varsayımı |
| `world.perchU` | 0,527 | oran | Tek tüneğin oda genişliğine göre yatay konumu (alt kenarda, ortanın hemen sağı). | V | simülasyon varsayımı |
| `world.perchV` | 0,935 | oran | Tek tüneğin üst yüzeyinin oda yüksekliğine göre dikey konumu (üstten; çalışma alanının alt kenarının hemen üstü). | V | simülasyon varsayımı |
| `world.poleRadiusLen` | 0,05 | boy | Stant direğinin kesit yarıçapı. | V | simülasyon varsayımı |
| `world.poleSideLen` | 0,2 | boy | Direkten tüneğe sıçrayan kuşun tünekte konduğu noktanın direk eksenine uzaklığı. | V | simülasyon varsayımı |
| `world.poleTopGapLen` | 0,13 | boy | Oyuncağın asıldığı noktanın (stant kuruluysa direğin tırmanılabilir üst ucunun) tünek üst yüzeyinin altındaki mesafesi. | V | simülasyon varsayımı |
| `world.rodPieceLen` | 0,25 | boy | Eğik bir dalın katı cisim olarak bölündüğü parçaların uzunluğu. | V | simülasyon varsayımı |
| `world.standU` | 0,74 | oran | Oyun standı kuruluysa standın oda genişliğine göre yatay konumu (sağ alt). Şu an kurulu değil. | V | simülasyon varsayımı |
| `world.startFoodG` | 40 | g | Yeni kuşun yem kabında başlangıçta bulunan pelet miktarı. | V | simülasyon varsayımı |
| `world.startWaterMl` | 200 | mL | Yeni kuşun su kabında başlangıçta bulunan su miktarı. | V | simülasyon varsayımı |
| `world.toyHeightLen` | 0,6 | boy | Asılı oyuncağın boyu. | V | simülasyon varsayımı |
| `world.toySpotLen` | 0,55 | boy | Asılı oyuncağın tünek ortasından yatay uzaklığı. | V | simülasyon varsayımı |
| `world.toyWidthLen` | 0,2 | boy | Asılı oyuncağın genişliği. | V | simülasyon varsayımı |
| `world.trayBaseDropLen` | 0,06 | boy | Tepsinin tabanının, tepsi üst yüzeyinin ne kadar altında çizildiği. | V | simülasyon varsayımı |
| `world.trayDropLen` | 1,186 | boy | Dışkı tepsisinin tünekten aşağı mesafesi. | V | simülasyon varsayımı |
| `world.trayHalfLen` | 1,536 | boy | Oyun standı kuruluysa dışkı tepsisinin yarı genişliği. | V | simülasyon varsayımı |
| `world.trayThickLen` | 0,14 | boy | Dışkı tepsisinin çizimdeki kalınlığı. | V | simülasyon varsayımı |
| `world.turnInertiaMs` | 80 | ms | Gövdenin dönüşteki eylemsizliği ve ayakların tutuşunun frenlemesi: dönüş hızı ayak basışının itişini bu zaman sabitiyle izler. | V | simülasyon varsayımı |
| `world.turnRateFlyDegS` | 360 | derece/s | Uçan kuşun gövdesinin dönüş hızı (havada ayak basışı yok; hızlı). | V | simülasyon varsayımı |
| `world.turnRateGroundDegS` | 120 | derece/s | Yerde küçük adımlarla dönen kuşun gövdesinin ortalama dönüş hızı. | K-zayıf | BIYOLOJIK-KAYNAKLAR §13, YouTube I41BQWWxBM8 (V29): yerde 90 derece 0,5-1 s; bunun ortası (0,75 s). |
| `world.turnRateThickDegS` | 225 | derece/s | Kalın dalda dönen kuşun gövdesinin ortalama dönüş hızı (90 derece yaklaşık 0,4 s). Tünek kalınlığına bağımlılık: iki uç arasında doğrusal; yalnız iki uç ölçüldü. | K-zayıf | BIYOLOJIK-KAYNAKLAR §13 (V25, V19, V12): kalın dalda 90 derece yaklaşık 0,4 s; hangi videodan olduğu orada ayrıca yazılı değil. |
| `world.turnRateThinDegS` | 100 | derece/s | İnce tünekte ayaklarını basarak dönen kuşun gövdesinin ortalama dönüş hızı (90 derece yaklaşık 0,9 s). Tünek kalınlığına bağımlılık: iki uç arasında doğrusal; yalnız iki uç ölçüldü. | K-zayıf | YouTube ZyFlMy1wCyg (V25, ince tünekte 360 derece dönüş; BIYOLOJIK-KAYNAKLAR §13, kare kare denetlendi): çeyrek dönüşler 0,7-1,1 s (80-130 derece/s), bunun ortası. |
| `world.turnSettleDeg` | 2 | derece | Gövde istediği yöne bu kadar yaklaştığında yeni bir ayak basışı atmaz; kalan küçük fark kalır. | V | simülasyon varsayımı |
| `world.turnStepDeg` | 45 | derece | Dönerken bir ayak basışının gövdeyi döndürdüğü açı. | K-zayıf | YouTube ZyFlMy1wCyg (V25, ince tünekte 360 derece dönüş; BIYOLOJIK-KAYNAKLAR §13, kare kare denetlendi): 90 derece başına yaklaşık iki ayak basışı, 0,35-0,45 s'de bir. |
| `world.turnThickRadiusLen` | 0,1 | boy | turnRateThickDegS için kalın dalın kesit yarıçapı. Ölçülmedi: kaynaktaki kalın dalın hangi videoda olduğu belli değil; bundan kalın dalda dönüş bu hızda kalır. | V | simülasyon varsayımı |
| `world.turnThinRadiusLen` | 0,039 | boy | turnRateThinDegS ölçülen ince tüneğin kesit yarıçapı. Bundan ince tünekte dönüş bu hızda kalır. | K-zayıf | YouTube ZyFlMy1wCyg (V25, ince tünekte 360 derece dönüş; BIYOLOJIK-KAYNAKLAR §13, kare kare denetlendi), 11,5. saniyedeki kare (18 Ara 2026, motor oturumu): tünek çapı yaklaşık 27 piksel, kuşun gaga ucu-kuyruk ucu boyu yaklaşık 346 piksel; çap 0,078 boy. |
| `world.ventBackLen` | 0,22 | boy | Yumurtanın çıktığı yerin ayak temas noktasının gerisindeki yatay uzaklığı. Dışkı buradan değil, gövdenin o anki duruşundan bulunan kloaka açıklığından çıkar. | V | simülasyon varsayımı |
| `world.wallLeftU` | 0,172 | oran | Sol duvar tüneğinin oda genişliğine göre yatay konumu. | V | simülasyon varsayımı |
| `world.wallLeftV` | 0,517 | oran | Sol duvar tüneğinin oda yüksekliğine göre dikey konumu (üstten). | V | simülasyon varsayımı |
| `world.wallPerchHalfLen` | 0,786 | boy | Duvar tüneklerinin yarı uzunluğu. | V | simülasyon varsayımı |
| `world.wallPerchRadiusLen` | 0,057 | boy | Duvar tüneklerinin kesit yarıçapı. | V | simülasyon varsayımı |
| `world.wallTopMarginLen` | 0,9 | boy | Tüneklerin odanın üst kenarından en az uzaklığı (kuş sığsın diye). | V | simülasyon varsayımı |
| `world.wallTopU` | 0,477 | oran | Üst duvar tüneğinin oda genişliğine göre yatay konumu. | V | simülasyon varsayımı |
| `world.wallTopV` | 0,236 | oran | Üst duvar tüneğinin oda yüksekliğine göre dikey konumu (üstten). | V | simülasyon varsayımı |
| `world.waterCapacityMl` | 250 | mL | Su kabının hacmi. | V | simülasyon varsayımı |

## `ws` — ws

| anahtar | değer | birim | anlam | durum | kaynak |
|---|---|---|---|---|---|
| `ws.adaptInc` | 0,03 | akım | Kenar hücresinin her ateşlemede biriken uyum akımı. | V | simülasyon varsayımı |
| `ws.adaptTauMs` | 1000 | ms | Kenar hücresinde uyum akımının sönme zaman sabiti. | V | simülasyon varsayımı |
| `ws.fe.w` | 3 | akım | Kenar hücresinden aynı yer ve türdeki şekil kenar hücresine sinaps ağırlığı: tek başına eşiğe pek vardırmaz (masadaki kişiye bakarken hareket izi kesilince şekil kenar hücreleri ortalama 0,03 Hz, izle 0,51 Hz; tohum 7, ölçüldü). Kuşta bu birleşmenin yeri okuduğum kaynaklarda yok; model varsayımı. | V | simülasyon varsayımı |
| `ws.stride` | 3 | kare | Kenar hücrelerinin foveada aralığı: her bu kadar fovea karesinde bir yer, her yerde dört yönelimde ve iki kutupta sekiz hücre. | V | simülasyon varsayımı |
| `ws.tauMs` | 12 | ms | Kenar (yönelim) hücresinin zar zaman sabiti. | V | simülasyon varsayımı |

## Besin tablosu (`src/core/food.ts`)

Bileşim, verildiği hâliyle 100 g başına gramdır (su + protein + yağ + NFE + lif + kül = 100). NFE (azotsuz öz madde, nitrogen-free extract) sindirilebilir karbonhidrattır. ME (metabolize olabilir enerji, metabolisable energy) tabloda kayıt defterindeki katsayılarla hesaplanır: (18·protein + 39·yağ + 17·NFE) / 100 kJ/g. Bu katsayıların papağanda doğrulanmadığını `energy.mePerG*` satırları belirtir. "en çok pay", günlük yenen miktarın bu besinden gelmesi önerilen en yüksek oranıdır (besinsel uygunluk; tat tercihinden ayrıdır).

Toplam 19 kalem: 12 verilebilir, 7 asla verilmeyecek. Durum dağılımı: K 0, K-zayıf 14, V 5.

### Verilebilir besinler

| kimlik | ad | grup | su | protein | yağ | NFE | lif | kül | ME kJ/g | lokma g | işleme s/lokma | en çok pay | durum | kaynak |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `almond` | Badem içi | kuruyemiş | 4,4 | 21,2 | 49,9 | 9 | 12,5 | 3 | 24,81 | 0,3 | 15 | 0,05 | K-zayıf | Protein 21,2 g/100 g (USDA kökenli karşılaştırma sitesi, arama özeti); yağ değeri bulunamadı, yağ dahil diğer alanlar simülasyon varsayımı |
| `apple` | Elma | meyve | 85,56 | 0,26 | 0,17 | 11,41 | 2,4 | 0,2 | 2,05 | 0,6 | 15 | 0,1 | K-zayıf | USDA SR Legacy kabuklu çiğ elma kaydı: 52 kcal, su 85,56, karbonhidrat 13,81 g/100 g, kalsiyum 6 mg (üçüncü taraf yansıları, ikinci doğrulama, arama özeti). Protein 0,26, yağ 0,17, lif 2,4, kül ~0,2 aynı kaydın bellekten alınmış değerleri, doğrulanmadı (NÖM = karbonhidrat − lif). diğer alanlar simülasyon varsayımı |
| `banana` | Muz | meyve | 74,9 | 1,1 | 0,3 | 20,3 | 2,6 | 0,8 | 3,77 | 0,7 | 11 | 0,1 | V | simülasyon varsayımı |
| `broccoli` | Brokoli | sebze | 89,3 | 2,82 | 0,4 | 3,98 | 2,6 | 0,9 | 1,34 | 0,5 | 13 | 0,25 | K-zayıf | Protein 2,82 g/100 g (USDA kökenli karşılaştırma sitesi, arama özeti); diğer alanlar simülasyon varsayımı |
| `carrot` | Havuç | sebze | 88,28 | 0,93 | 0,24 | 6,78 | 2,8 | 0,97 | 1,41 | 0,6 | 14 | 0,25 | K-zayıf | USDA SR Legacy çiğ havuç kaydı: 41 kcal, kalsiyum 33 mg/100 g (üçüncü taraf yansıları, ikinci doğrulama, arama özeti; kalsiyum modelde yok). Su 88,28 (toplam 100 olsun diye 88,29’dan), protein 0,93, yağ 0,24, karbonhidrat 9,58, lif 2,8, kül 0,97 aynı kaydın bellekten alınmış değerleri, doğrulanmadı (bir kayıtta su 87,7 görüldü). diğer alanlar simülasyon varsayımı |
| `chickpea_cooked` | Haşlanmış nohut | baklagil | 60,2 | 8,9 | 2,6 | 19,8 | 7,6 | 0,9 | 5,98 | 0,5 | 12 | 0,15 | K-zayıf | Protein 8,9 g/100 g (USDA kökenli karşılaştırma sitesi, arama özeti); diğer alanlar simülasyon varsayımı |
| `grape` | Üzüm | meyve | 80,5 | 0,7 | 0,2 | 17,2 | 0,9 | 0,5 | 3,13 | 0,8 | 12 | 0,1 | V | simülasyon varsayımı |
| `millet` | Darı | tohum | 8,7 | 11 | 4,22 | 64,28 | 8,5 | 3,3 | 14,55 | 0,05 | 6 | 0,1 | K-zayıf | Yağ 4,22 g/100 g (USDA FDC 169702, karşılaştırma sitesi üzerinden, arama özeti); protein dahil diğer alanlar simülasyon varsayımı |
| `pellet` | Bakım peleti | pelet | 10 | 14 | 5 | 61,5 | 4,5 | 5 | 14,93 | 0,25 | 10 | 1 | K-zayıf | Etiket değerleri (protein 14, yağ 5, lif 4,5, nem 10 g/100 g; tipik papağan peleti garantili analizi, satıcı sayfaları, arama özeti); kül ve NÖM farktan, diğer alanlar simülasyon varsayımı |
| `red_pepper` | Kırmızı biber | sebze | 92,2 | 1 | 0,3 | 3,9 | 2,1 | 0,5 | 0,96 | 0,6 | 12 | 0,25 | V | simülasyon varsayımı |
| `sunflower` | Ayçiçeği çekirdeği (kabuklu) | tohum | 4,73 | 20,78 | 51,46 | 11,4 | 8,6 | 3,03 | 25,75 | 0,1 | 11 | 0,1 | K-zayıf | USDA SR Legacy kurutulmuş ayçiçeği içi kaydı: 584 kcal, protein 20,8, yağ ~51 g/100 g (üçüncü taraf yansıları, ikinci doğrulama, arama özeti). Su 4,73, karbonhidrat 20,0, lif 8,6, kül 3,03 aynı kaydın bellekten alınmış değerleri, bu oturumda doğrulanmadı (NÖM = karbonhidrat − lif). Değerler iç (çekirdek) içindir; kabuk payı (atık) ve diğer alanlar simülasyon varsayımı |
| `walnut` | Ceviz içi | kuruyemiş | 4,1 | 15,23 | 65,21 | 6,96 | 6,7 | 1,8 | 29,36 | 0,3 | 14 | 0,05 | K-zayıf | Protein 15,23 ve yağ 65,21 g/100 g (USDA FDC, California Walnut Commission bilgi notu üzerinden, arama özeti); diğer alanlar simülasyon varsayımı |

### Asla verilmeyecekler

Bu kalemler panelde yalnızca uyarı olarak listelenir; yem kabına konamaz (çekirdek reddeder). Bileşimleri hiçbir hesapta kullanılmaz.

| kimlik | ad | neden | durum | kaynak |
|---|---|---|---|---|
| `alcohol` | Alkollü içecekler | Önlem amaçlı listelenir; papağanda veri bulunamadı. Alkolün kuşlarda organ sistemlerini baskılaması beklenir, bu yüzden hiç verilmez. | V | simülasyon varsayımı |
| `avocado` | Avokado | Avokadodaki persin kuşlarda kalp kasına zarar verir; küçük miktarı bile öldürücü olabilir. | K-zayıf | Zehirlilik: MSD Veteriner El Kitabı, avokado zehirlenmesi (kafes kuşları tavuktan daha duyarlı; muhabbet kuşu ve kanaryada deneysel ölümler); arama özetleri, papağanda doz-yanıt verisi yok. Bileşim alanları yaklaşık simülasyon varsayımı, modelde kullanılmaz |
| `caffeine` | Kahve, çay ve kafeinli içecekler | Kafein kuşlarda ritim bozukluğu ve kalp durmasına yol açabilir. | K-zayıf | Zehirlilik: Illinois Üniversitesi veteriner fakültesi evcil kuş zehirlenmeleri yazısı; yalnız kafein için papağanda vaka bildirimi bulunamadı, çikolata vakalarından çıkarım; arama özetleri, papağanda doz-yanıt verisi yok. Bileşim alanları yaklaşık simülasyon varsayımı, modelde kullanılmaz |
| `chocolate` | Çikolata | Çikolatadaki teobromin ve kafein kuşlarda kalp ritmi bozukluğu, titreme, nöbet ve ölüme yol açabilir. | K-zayıf | Zehirlilik: Illinois Üniversitesi veteriner fakültesi evcil kuş zehirlenmeleri yazısı; tek doz tahmini bir kea otopsisinden (kursakta 20 g bitter çikolata, ~250 mg/kg teobromin); arama özetleri, papağanda doz-yanıt verisi yok. Bileşim alanları yaklaşık simülasyon varsayımı, modelde kullanılmaz |
| `onion_garlic` | Soğan ve sarımsak | Soğan ve sarımsak kuşlarda alyuvarları parçalayarak kansızlığa (hemolitik anemi) yol açabilir; papağanda denenmemiştir, önlem amaçlı kaçınılır. | K-zayıf | Zehirlilik: Illinois Üniversitesi veteriner fakültesi evcil kuş zehirlenmeleri yazısı; kuş kanıtı kazlarda taze soğan besleme denemesi (anemi ve karaciğer hasarı); arama özetleri, papağanda doz-yanıt verisi yok. Bileşim alanları yaklaşık simülasyon varsayımı, modelde kullanılmaz |
| `salty_snack` | Tuzlu atıştırmalıklar (cips, kraker) | Önlem amaçlı listelenir; papağanda veri bulunamadı. Tuz zehirlenmesi tavuk ve yabani kuşlarda bilinir; taze su varken olası görülmez. | V | simülasyon varsayımı |
| `xylitol` | Ksilitol (şekersiz sakız ve tatlılar) | Kuşlarda tek ve doğrulanmamış bir toplu ölüm bildirimi var (ksilitollü besleyiciden içen şeker kuşları); başka hayvanlarda da tehlikeli olduğu için önlem olarak hiç verilmez. | K-zayıf | Zehirlilik: kuş besin güvenliği listeleri; kuşlardaki tek kanıt ksilitollü besleyiciden içen 29 şeker kuşunun ölümü (tanı varsayımsal); bilinmeyen risk nedeniyle kaçınılır; arama özetleri, papağanda doz-yanıt verisi yok. Bileşim alanları yaklaşık simülasyon varsayımı, modelde kullanılmaz |
