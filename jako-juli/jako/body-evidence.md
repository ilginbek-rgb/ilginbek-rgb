# Shared measurements · Messwerte · Ortak ölçümler

[English](biology.md) · [Deutsch](biology.de.md) · [Türkçe](biology.tr.md) · [CSV](body-evidence.csv)

## Beak · Schnabel · Gaga

[Lessner et al. 2023, pp. 1–2 and Fig. 2](https://doi.org/10.2460/ajvr.23.03.0059) · [Abstract](https://pubmed.ncbi.nlm.nih.gov/37253450/) · [Data](body-evidence.csv) · [Model](src/BillSense.cs)

**EN** · Two grey parrots were examined after death. The 1–4 mm range describes dermal papilla length along the cutting edges in the imaged specimen. Lower beak histology came from the other specimen. The authors observed Herbst corpuscles. The study supplies no force threshold, processing delay or radius for our point probe.

**DE** · Zwei Graupapageien wurden nach ihrem Tod untersucht. Die 1–4 mm bezeichnen die Länge der dermalen Papillen entlang der Schneidkanten beim bildgebend untersuchten Tier. Die Gewebeschnitte des Unterschnabels stammen vom zweiten Tier. Das Team fand Herbst-Körperchen. Kraftschwelle, Verarbeitungszeit und Radius unseres Messpunkts lassen sich daraus nicht ableiten.

**TR** · Ölümden sonra iki Afrika grisi incelendi. Görüntülenen örnekte gaganın kesici kenarları boyunca deri papillalarının uzunluğu 1–4 mm arasındaydı. Alt gaga doku kesitleri ikinci örneğe aitti. Araştırmacılar Herbst cisimcikleri gözledi. Bu bulgular modeldeki ölçüm noktası için kuvvet eşiği, işlem süresi ya da yarıçap vermiyor.

## African grey parrots · Graupapageien · Afrika gri papağanları

[Kalmar, Werquin & Janssens, Methods and Table 2](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) · [CSV](body-evidence.csv) · [Heat limits](tests/Measure-HeatWater.ps1)

| Diet · Futter · Yem | mL/d | % |
|---|---:|---:|
| P15 | 52 | 74.3 |
| P19 | 51 | 74.4 |
| Seeds · Saaten · Tohum | 31 | 71.6 |

**EN** · The same eight adult greys (mean 490 g) received each diet. Daily drinking and moisture in collected droppings were measured over four days per diet at 19.5–21.1 °C and 53.8–62.2% relative humidity. Table 2 gives one SEM per row, 3 mL/d and 0.5 percentage points. The moisture fraction alone cannot give daily excreted water mass. The study does not separate evaporation from the bird and drying after excretion.

**DE** · Dieselben acht erwachsenen Graupapageien (im Mittel 490 g) erhielten alle drei Futtersorten. Die tägliche Trinkmenge und der Wasseranteil im gesammelten Kot wurden je Futter an vier Tagen bei 19,5–21,1 °C und 53,8–62,2 % relativer Feuchte bestimmt. Tabelle 2 nennt je Zeile einen Standardfehler von 3 mL/Tag bzw. 0,5 Prozentpunkten. Aus dem Anteil allein folgt keine tägliche Wassermasse. Die Studie trennt die Verdunstung am Vogel und die Trocknung nach der Ausscheidung nicht.

**TR** · Aynı sekiz yetişkin Afrika grisi (ortalama 490 g) her üç yemi de aldı. Günlük içme miktarı ve toplanan dışkıdaki su oranı her yem için dört gün boyunca 19,5–21,1 °C ve %53,8–62,2 bağıl nemde ölçüldü. Tablo 2 her satır için tek standart hata veriyor. Bunlar sırasıyla 3 mL/gün ve 0,5 yüzde puanı. Oran tek başına günlük dışkı suyunun kütlesini vermez. Çalışma kuştan buharlaşan su ile dışkının sonradan kurumasını ayırmıyor.

## Comparative estimates · Vergleichswerte · Karşılaştırmalı tahminler

[Cooper et al., methods and results, pp. 3–5](https://www.une.edu.au/staff-profiles/ers/fgeiser/Cooper-Withers-Koertner-Geiser_Water-loss-parrots_jeb229930_JEB2020.pdf#page=3) · [Juli’s question](../juli/diary.md) · [Heat balance](biology.md#where-the-water-went)

| Species · Art · Tür | Air °C | Birds | Skin % ± SEM | Exhaled °C ± SEM |
|---|---:|---:|---:|---:|
| *Psephotus haematonotus* | 20 | 8 | 41 ± 4.5 | 29.5 ± 1.20 |
| *Platycercus eximius* | 20 | 6 | 42 ± 3.9 | 28.5 ± 1.29 |

**EN** · Skin share of total evaporation and exhaled air temperature are model estimates pooled across five humidities. Neither sets a limit for greys. At the paper’s assumed 2.4 J/mg, Juli’s example of 21 g/day implies 0.583 W of cooling averaged over the day (21,000 × 2.4 / 86,400). Changing the split at fixed total leaves that power unchanged.

**DE** · Der Anteil der Haut an der Verdunstung und die Temperatur der ausgeatmeten Luft sind Modellwerte über fünf Luftfeuchten. Sie setzen Graupapageien keine Grenzen. Mit den angenommenen 2,4 J/mg der Studie entsprechen Julis 21 g/Tag einer Kühlleistung von 0,583 W im Tagesmittel. Bei gleicher Gesamtmasse ändert die Aufteilung daran nichts.

**TR** · Derinin toplam buharlaşmadaki payı ve verilen havanın sıcaklığı, beş nem koşulu için modelden elde edilen ortalamalar. Afrika grileri için sınır oluşturmuyorlar. Çalışmadaki 2,4 J/mg varsayımıyla Juli’nin 21 g/gün örneği günde ortalama 0,583 W soğutma sağlıyor. Toplam su miktarı sabitken dağılım değişse de bu güç değişmiyor.

## Oxygen and evaporation

[Main text, §3a–b](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/) · [Supplementary Table 1](https://doi.org/10.6084/m9.figshare.5576827.v1) · [Calculation](tests/Measure-Evaporation.ps1)

| Air °C | Oxygen mL/(g h) ± SEM | Evaporation mg/(g h) ± SEM | Ratio mg/mL |
|---:|---:|---:|---:|
| 20 | 2.58 ± 0.050 | 1.28 ± 0.067 | 0.4961 |
| 30 | 2.29 ± 0.013 | 2.25 ± 0.086 | 0.9825 |

**EN** · Seven male budgerigars, 28 repeated measurements per temperature. The ratio divides the two pooled means in the main text. At 30 °C the four rounded humidity means in the supplement average 2.20 mL/(g h) for oxygen. We retain the reported 2.29 separately. The discrepancy is unresolved. These ratios cannot establish metabolic water production, individual uncertainty or a grey parrot’s water needs.

**DE** · Sieben männliche Wellensittiche, je Temperatur 28 wiederholte Messungen. Der Quotient verwendet die beiden Gesamtmittel des Haupttexts. Bei 30 °C ergeben die vier gerundeten Sauerstoffwerte nach Luftfeuchtigkeit im Anhang im Mittel 2,20 mL/(g h). Wir behalten die publizierten 2,29 getrennt bei. Die Abweichung bleibt ungeklärt. Der Quotient bestimmt weder die Stoffwechselwasserbildung noch die individuelle Unsicherheit oder den Wasserbedarf eines Graupapageis.

**TR** · Yedi erkek muhabbet kuşunda sıcaklık başına 28 tekrarlı ölçüm var. Oran ana metindeki iki toplu ortalamadan hesaplanıyor. 30 °C’de ek tablodaki dört nem grubunun yuvarlanmış oksijen değerleri ortalama 2,20 mL/(g saat) ediyor. Ana metindeki 2,29 değerini ayrı koruduk. Farkın nedeni belirsiz. Bu oran metabolik su üretimini, bireysel belirsizliği veya Afrika grisinin su ihtiyacını vermiyor.

## Evidence table

Each row separates the study sample, the contributors to that result and the structures measured. NA means the source we read did not establish the number. The table records the part we checked. These are comparison data for both projects. Neither program imports them as settings.

Jede Zeile trennt Versuchstiere, Teilstichprobe und gemessene Strukturen. NA bedeutet, dass die geprüfte Quelle die Zahl offenließ. Die Tabelle nennt den gelesenen Abschnitt. Beide Projekte können diese Daten vergleichen. Kein Programm übernimmt sie als Einstellungen.

Her satırda çalışma grubunu, o sonuca katkı veren hayvan sayısını ve ölçülen yapıları ayırdık. NA, incelediğimiz bölümde sayıyı doğrulayamadığımızı gösterir. Okunan bölüm ayrıca belirtilir. İki proje de bu tabloyu karşılaştırma için kullanabilir. Değerler uygulama ayarlarına aktarılmaz.

| Species | Measurement and scope | Source |
|---|---|---|
| *Psittacus erithacus* | Two whole brains averaged 1,565.93 million neurons. A count leaves wiring undetermined. | [Olkowicz et al., S1](https://doi.org/10.1073/pnas.1517131113) |
| *Gallus gallus domesticus* | Group IV ankle joint units had mechanical thresholds spanning 0.6–60 g as reported. The abstract does not state the number of chickens. A probe on a joint capsule gives no pressure calibration for toe pads. | [Ankle joint receptors, abstract](https://pubmed.ncbi.nlm.nih.gov/1436491/) |
| *Columba livia* | Study of 22 pigeons. Five sciatic fibres responding to sole vibration with the shank intact had a mean displacement threshold of 0.08 µm at 500 Hz. The number of birds contributing those five fibres is unclear. | [Shen and Xu, Fig. 7 and text](https://doi.org/10.1007/BF00199487) |
| *Nymphicus hollandicus* | Flight metabolism per kg of body mass at 6 and 10 m/s. Respectively three and five birds from a group of five. SE denotes standard error. | [Morris et al., Fig. 2D](https://doi.org/10.1242/jeb.035717) |
| *Nymphicus hollandicus* | Mechanical output per kg of pectoralis at 5 and 13 m/s, five birds per speed. SD denotes standard deviation. | [Hedrick et al., Table 2](https://doi.org/10.1242/jeb.00272) |
| *Melopsittacus undulatus* | Two birds. At 35 km/h and 18–20 °C measured evaporative loss and calculated net loss were 20.4 and 11 mg per gram of body mass per hour. | [Tucker, abstract](https://doi.org/10.1242/jeb.48.1.67) |
| *Melopsittacus undulatus* | Seven males at rest overnight, 28 repeated measurements per temperature across four humidity conditions. The study measured total evaporation. An iterative model estimated a 30% cutaneous share at 20 °C and 53% at 30 °C, assuming saturated exhaled air. | [Eto et al., methods and §3a](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/) |
| *Zenaida asiatica mearnsii* | Fourteen doves, seven per acclimation group and five from each group at each temperature. The nominal 45 °C air temperature averaged 45.9 °C. The table keeps each mean and its published 95% confidence interval half-width separate. | [McKechnie & Wolf, methods and Fig. 1A–C](https://doi.org/10.1242/jeb.00757) |
| *Psephotellus varius*, *Eolophus roseicapilla* | The study included 17 mulga parrots and 7 galahs. The before/after comparison at stable air temperature reports metabolic and evaporative powers for 10 and 4 birds respectively. Each power is a whole-bird mean ± SD. | [McWhorter et al. 2018, methods and Table 2, note c](https://doi.org/10.1242/jeb.168930) |
| *Columba livia* | Eight tactile units from a trigeminal recording study in 13 pigeons. The minimum latency averaged 0.6 ms under electrical stimulation. The number of birds contributing those eight units is unspecified. | [Zeigler & Miller 1975, p. 848](https://doi.org/10.1037/h0077169) |
| *Galerida cristata* | Six crested larks, mean mass 33 ± 1.3 g. At 45 °C, the authors reported a rise of 0.5 ± 0.18 K/h and estimated 59 ± 19.9 J/h stored per bird. Here ± denotes SD. These are the authors’ own observations within a review. | [Tieleman & Williams 1999, p. 89](https://pure.rug.nl/ws/files/62402849/The_Role_of_Hyperthermia_in_the_Water_Economy_of_Desert_Birds.pdf#page=4) |
| *Pezoporus occidentalis* | The water budget model assumes 0.40, 1.07 and 0.56 g of water per g of protein, lipid and carbohydrate oxidised, respectively. These coefficients were inputs to a model. | [Night parrot study, water budget methods](https://doi.org/10.1186/s40665-016-0027-y) |
| Dune Lark | Williams studied 12 birds at nocturnal rest. Conversion factors used in the paper are model inputs. | [Methods, pp. 433–434](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3) |
| *Gallus gallus domesticus* | In selected auditory recordings from the chick nucleus angularis, recovery after a 200 Hz train had fitted components of 43.5 ms and 4.7 s. The two values belong to the same fit. | [MacLeod & Horiuchi, §3.1 and Fig. 2](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) |

## Synaptic recovery · Synaptische Erholung · Sinaptik toparlanma

[Model](src/PlantarAfferents.cs) · [Checks](tests/ReleaseChecks.cs) · [Export](tests/Measure-Release.ps1) · [Study](https://doi.org/10.1007/s00422-011-0428-8)

After ten inputs at 200 Hz the measured responses initially lagged those at 50 Hz, then overtook them between 50 and 100 ms of recovery. The selected recordings were from the auditory brainstem. They supply no timing calibration for the sole of a grey parrot. Our parallel comparison assumes 25% use and one recovery time of 80 ms. Both are engineering choices. The two model curves cannot cross.

Nach zehn Impulsen bei 200 Hz lagen die gemessenen Antworten zunächst unter denen bei 50 Hz. Zwischen 50 und 100 ms Erholung kehrte sich die Reihenfolge um. Aus den ausgewählten Messungen im auditorischen Hirnstamm lässt sich keine Zeitkonstante für die Fußsohle eines Graupapageis ableiten. Im Vergleichsmodell setzen wir 25 % Verbrauch und eine einzige Erholungszeit von 80 ms an. Damit können sich die beiden Kurven nicht kreuzen.

200 Hz’de on atımdan sonra ölçülen yanıtlar başlangıçta 50 Hz’dekilerin altında kaldı. Toparlanmanın 50 ile 100. milisaniyeleri arasında sıralama tersine döndü. Beyin sapının işitme bölgesinden seçilen bu ölçümler Afrika grisinin ayak tabanındaki süreleri vermiyor. Karşılaştırma modelinde her atımda kalan miktarın %25’inin kullanıldığını ve tek bir 80 ms zaman sabitini varsaydık. Bu hesapta iki eğri kesişemiyor.

## Oxygen · Sauerstoff · Oksijen

[Equations](src/HeatWaterBalance.cs) · [Examples](tests/MetabolicWaterChecks.cs) · [Export](tests/Measure-Oxygen.ps1) · [Williams 1999](https://doi.org/10.2307/1370011)

| Quantity | Factor | Basis |
|---|---:|---|
| Energy | 20.08 J | 1 mL O₂ |
| Metabolic water | 0.528 mg | 1 mL O₂, fat oxidation |
| Cooling | 2.427 J | 1 mg water evaporated |

The coefficients come from the same study. The example uses synthetic rates per kg of body mass for 12.5 s. Oxygen consumption is 0.8 mL/s, evaporative loss 0.8 mg/s and dry heat loss 12 W, each per kg. Work, drinking, food moisture and other water losses are explicitly zero. Sharing a source for the two production terms still leaves evaporation independent.

Die Faktoren stammen aus derselben Studie. Das künstliche Beispiel dauert 12,5 s. Pro kg Körpermasse rechnen wir mit 0,8 mL Sauerstoff pro Sekunde, 0,8 mg verdunstetem Wasser pro Sekunde und 12 W trockener Wärmeabgabe. Arbeit, Trinken, Wasser aus Futter und sonstige Wasserverluste sind ausdrücklich null. Die Verdunstung wird getrennt von der Produktion berechnet.

Katsayılar aynı çalışmadan geliyor. Yapay örnek 12,5 saniye sürüyor. Vücut ağırlığının kilogramı başına saniyede 0,8 mL oksijen tüketimi, saniyede 0,8 mg buharlaşma ve 12 W kuru ısı kaybı varsaydık. Dışarıya yapılan işi, içilen suyu, yemin nemini ve diğer su kayıplarını sıfır aldık. Buharlaşmayı üretimden bağımsız hesapladık.

## Water sources · Wasserquellen · Su kaynakları

[Balance](src/HeatWaterBalance.cs) · [Examples](tests/MetabolicWaterChecks.cs) · [Export](tests/Measure-WaterSources.ps1)

The five examples share a synthetic 12.5 s interval. Oxidation rates in mg/(kg s) are 0.10 for protein, 0.20 for lipid and 0.50 for carbohydrate. Multiplying each rate by the corresponding yield and adding gives 0.534 mg/(kg s). We specify energy separately. The calculation cannot infer these rates from a food portion.

Die fünf Beispiele nutzen dasselbe künstliche Zeitfenster von 12,5 s. Pro kg Körpermasse und Sekunde werden im Rechenbeispiel 0,10 mg Protein, 0,20 mg Fett und 0,50 mg Kohlenhydrate oxidiert. Mit den jeweiligen Faktoren ergibt das 0,534 mg Wasser pro kg und Sekunde. Die Energie wird separat vorgegeben. Aus einer Futterportion lassen sich diese Raten nicht ableiten.

Beş örnekte de aynı yapay 12,5 saniyelik aralığı kullandık. Modelde vücut ağırlığının kilogramı başına saniyede 0,10 mg protein, 0,20 mg yağ ve 0,50 mg karbonhidrat oksitleniyor. Her hızı ilgili katsayıyla çarpıp toplayınca saniyede 0,534 mg/kg su elde ediliyor. Enerji girdisi ayrı veriliyor. Bu hızları yem porsiyonundan çıkaramayız.

## Heat storage · Wärmespeicherung · Isı depolama

[Equations](src/HeatWaterBalance.cs) · [Checks](tests/HeatStorageChecks.cs) · [Export](tests/Measure-HeatStorage.ps1) · [CSV](body-evidence.csv)

**EN** · At fixed specific heat, the equivalent mean temperature change is stored heat per kg divided by specific heat. The [lark calculation](https://pubmed.ncbi.nlm.nih.gov/9882607/) assumed 3.35 J/(g K) and used core temperature as a proxy for the whole animal. Multiplying the rounded means gives 33 × 3.35 × 0.5 = 55.275 J/h. The authors report 59 J/h. We preserve both numbers. Individual data would be needed to resolve the difference. The export takes an explicit `-CapacityJPerKgK` parameter. Use 3350 for the comparison below.

**DE** · Bei konstanter spezifischer Wärmekapazität ergibt die gespeicherte Wärme pro kg geteilt durch diese Kapazität die rechnerische mittlere Temperaturänderung. Die [Lerchenstudie](https://pubmed.ncbi.nlm.nih.gov/9882607/) nahm 3,35 J/(g K) an und verwendete die Kerntemperatur als Näherung für den ganzen Körper. Aus den gerundeten Mittelwerten folgen 33 × 3,35 × 0,5 = 55,275 J/h. Die Autoren nennen 59 J/h. Ohne Einzeldaten bleibt die Ursache der Abweichung offen. Für die Beispiele unten erhält der Export den Parameter `-CapacityJPerKgK 3350`.

**TR** · Özgül ısı sabitse kilogram başına depolanan ısıyı özgül ısıya bölerek eşdeğer ortalama sıcaklık değişimini buluruz. [Tepeli toygar hesabında](https://pubmed.ncbi.nlm.nih.gov/9882607/) araştırmacılar 3,35 J/(g K) varsaydı ve iç sıcaklığı tüm vücudun ortalaması için kullandı. Yuvarlanmış ortalamaların çarpımı 33 × 3,35 × 0,5 = 55,275 J/saat veriyor. Yazarların bildirdiği değer 59 J/saat. Bireysel veriler olmadan farkın nedenini belirleyemiyoruz. Aşağıdaki örnekler için hesap betiğine `-CapacityJPerKgK 3350` veriliyor.

| Synthetic interval | Stored J/kg | Equivalent change K | Net water mg/kg |
|---|---:|---:|---:|
| A | 262.5 | +0.07836 | −56.25 |
| B | −21 | −0.00627 | +40.50 |
| A followed by B | 241.5 | +0.07209 | −15.75 |
| A with lower dry heat loss and higher evaporation | 262.5 | +0.07836 | −118.75 |
| Last example with unknown dry heat loss | — | — | −118.75 |

## Whole birds · Ganze Vögel · Kuş başına değerler

[Source values and SD](body-evidence.csv) · [Calculation](src/RestingExchange.cs) · [Checks](tests/RestingExchangeChecks.cs) · [Export](tests/Measure-RestingExchange.ps1)

| Species | Panting onset | Resting W | Evaporative W | Metabolic J | Cooling J | Evaporated mg |
|---|---|---:|---:|---:|---:|---:|
| *P. varius* | Before | 0.65 | 0.32 | 39.0 | 19.2 | 7.98 |
| *P. varius* | After | 0.73 | 0.55 | 43.8 | 33.0 | 13.72 |
| *E. roseicapilla* | Before | 2.32 | 1.26 | 139.2 | 75.6 | 31.42 |
| *E. roseicapilla* | After | 2.50 | 2.51 | 150.0 | 150.6 | 62.59 |

**EN** · We multiply each rounded mean power by an illustrative 60 seconds. Dividing cooling by 2.406 J/mg reverses the [authors’ conversion](https://doi.org/10.1242/jeb.168930). This recovers approximate water loss from the same observation. It gives no independent measurement. The last row gives 2.51 ÷ 2.50 = 1.004. The published mean of individual ratios is 0.98. Averaging before division can change the result. Dry heat exchange, other water losses and gains remain open.

**DE** · Wir multiplizieren die gerundeten mittleren Leistungen mit beispielhaften 60 Sekunden. Die Division der Verdunstungswärme durch 2,406 J/mg kehrt die [Umrechnung der Autoren](https://doi.org/10.1242/jeb.168930) um. Die so geschätzte Wassermenge stammt aus derselben Messung. In der letzten Zeile ergibt 2,51 ÷ 2,50 den Wert 1,004. Das publizierte Mittel der Einzelquotienten beträgt 0,98. Die Reihenfolge von Mittelwertbildung und Division ist wichtig. Trockener Wärmeaustausch, weitere Wasserverluste und Wasserzufuhr bleiben offen.

**TR** · Yuvarlanmış ortalama güçleri örnek olarak 60 saniye ile çarptık. Buharlaşmayla taşınan ısıyı 2,406 J/mg değerine bölerek [makaledeki dönüşümü](https://doi.org/10.1242/jeb.168930) tersine çevirdik. Yaklaşık su kaybı aynı ölçümden türedi. Son satırda 2,51 ÷ 2,50 işlemi 1,004 veriyor. Araştırmacıların kuş başına hesaplanan oranlar için bildirdiği ortalama 0,98. Önce ortalama almak sonucu değiştirebiliyor. Buharlaşma dışındaki ısı alışverişi, diğer su kayıpları ve su alımı belirsiz.

## Skin and breathing · Haut und Atmung · Deri ve solunum

[Route calculation](src/HeatWaterBalance.cs) · [Checks](tests/EvaporationChecks.cs) · [Reproduce these rows](tests/Measure-Evaporation.ps1) · [Source values](body-evidence.csv)

| Species and condition | Comparison window | Skin (mg/kg) | Respiratory (mg/kg) | Total (mg/kg) | Cooling at 2.4 J/mg (J/kg) |
|---|---:|---:|---:|---:|---:|
| *M. undulatus* 20 °C | 1,200 s | 128 | 298.67 | 426.67 | 1,024 |
| *M. undulatus* 30 °C | 1,200 s | 397.5 | 352.5 | 750 | 1,800 |
| *Z. a. mearnsii* cool-acclimated | 3,600 s | 7,800 | 8,300 | 16,100 | 38,640 |
| *Z. a. mearnsii* heat-acclimated | 3,600 s | 15,000 | 4,300 | 19,300 | 46,320 |

**EN** · The budgerigar split uses [modelled skin fractions](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/). The [dove study](https://doi.org/10.1242/jeb.00757) measured vapour in two compartments and corrected for estimated evaporation from the skin of the head and neck. Route means reproduce the rounded totals. The authors found no significant group difference in total evaporation at this temperature. We keep confidence intervals separate. We chose the durations and latent heat for arithmetic comparisons.

**DE** · Für die Wellensittiche verwenden wir [modellierte Hautanteile](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/). Bei den [Tauben](https://doi.org/10.1242/jeb.00757) wurde der Wasserdampf in zwei Kammern gemessen und der geschätzte Beitrag der Haut an Kopf und Hals berücksichtigt. Die Mittelwerte ergeben zusammen die gerundeten Gesamtwerte. Bei dieser Temperatur war der Gruppenunterschied in der Gesamtverdunstung statistisch nicht signifikant. Die Konfidenzintervalle bleiben getrennt. Zeiträume und Verdampfungswärme sind Rechenannahmen.

**TR** · Muhabbet kuşları için [modelin tahmin ettiği deri payını](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/) kullandık. [Güvercin çalışmasında](https://doi.org/10.1242/jeb.00757) iki bölmede su buharı ölçüldü. Araştırmacılar baş ve boyun derisinden buharlaşan suyun tahmini katkısını hesaba kattı. İki yolun ortalamaları toplandığında yayımlanan yuvarlatılmış toplamlar elde ediliyor. Bu sıcaklıkta grupların toplam buharlaşma miktarları arasındaki fark istatistiksel olarak anlamlı bulunmadı. Güven aralıklarını ayrı tuttuk. Süreleri ve buharlaşma ısısını karşılaştırma için seçtik.

## Energy, heat and water

Take the 20-minute budgerigar example. Over that interval 6.80 g of water evaporated per kg of body mass, while net loss was about 3.67 g/kg. For an illustrative latent heat of 2.4 kJ/g, evaporation would remove 16.32 kJ/kg. Substituting net loss would give only 8.80 kJ/kg. The assumed coefficient is a modelling choice. Neither this calculation nor the source isolates loss through feathers.

Keep three accounts for a single bird and interval. Evaporated mass times latent heat gives evaporative cooling. Heat storage also needs metabolic input, external work and dry heat exchange. Net water change needs all gains and losses. Dividing the two cockatiel power columns directly would mix different mass denominators, flight speeds and studies. A grey parrot flight budget needs its own measurements.

## Energie, Wärme und Wasser

Für die 20 Minuten beim Wellensittich ergeben sich je kg Körpermasse 6,80 g Verdunstung und etwa 3,67 g Nettoverlust. Mit angenommenen 2,4 kJ/g entzieht die Verdunstung 16,32 kJ/kg. Wer mit dem Nettoverlust rechnet, kommt nur auf 8,80 kJ/kg. Der Anteil des Gefieders bleibt offen. Für die Wärmebilanz fehlen Stoffwechsel, äußere Arbeit und trockener Wärmeaustausch im selben Versuch. Die beiden Leistungswerte der Nymphensittiche beziehen sich auf verschiedene Massen und Geschwindigkeiten.

## Enerji, ısı ve su

Muhabbet kuşunun 20 dakikalık uçuşunda vücut kütlesinin kilogramı başına 6,80 g su buharlaşırken net kayıp yaklaşık 3,67 g. Örnek hesapta buharlaşma ısısını 2,4 kJ/g varsayarsak taşınan ısı 16,32 kJ/kg olur. Net kaybı kullansaydık 8,80 kJ/kg bulurduk. Tüylerin payını bilmiyoruz. Isı dengesi için aynı deneyde metabolik güç, dışarıya yapılan iş ve buharlaşma dışındaki ısı alışverişi de gerekli. Sultan papağanındaki iki güç ölçümünün kütle paydaları ve uçuş hızları farklı.

## Reproduce the calculation · Nachrechnen · Hesabı tekrarla

[Equations in C#](src/HeatWaterBalance.cs) · [Checks](tests/HeatWaterChecks.cs) · [Read the CSV](tests/Measure-HeatWater.ps1)

| Interval | Seconds | Metabolism | Work out | Dry heat out | Evaporative heat | Heat stored | Water evaporated | Water change | Reported net loss |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| A | 12.5 | 1000 | 175 | 412.5 | 150 | +262.5 | 62.5 | −56.25 | — |
| B | 7.5 | 120 | 0 | −30 | 171 | −21 | 71.25 | +40.5 | — |
| A + B | 20 | 1120 | 175 | 382.5 | 321 | +241.5 | 133.75 | −15.75 | — |
| Tucker · flight | 1200 | — | — | — | 16320 | — | 6800 | — | 3666.67 |
| Eto · rest 20 °C | 1200 | — | — | — | 1024 | — | 426.67 | — | — |
| Eto · rest 30 °C | 1200 | — | — | — | 1800 | — | 750 | — | — |

**EN** · Energy in J/kg and water in mg/kg of body mass. A and B are synthetic. Each animal study row stands alone. The dash marks unknown or unreported terms. A published net loss sits in its own column so it cannot masquerade as an independently predicted change. For the two resting rates we chose a 20-minute comparison window. The experiment ran overnight. The illustrative 2.4 J/mg applies only to evaporative cooling. The cutaneous fractions provide no separate measurement of feathers.

**DE** · Energie in J/kg und Wasser in mg/kg Körpermasse. A und B sind künstliche Beispiele. Die drei Zeilen zu Tierstudien gelten getrennt. Ein Strich bedeutet unbekannt oder nicht berichtet. Der publizierte Nettoverlust steht getrennt von der errechneten Änderung. Wir rechnen die nächtlichen Ruheraten zum Vergleich auf 20 Minuten um. Die angenommenen 2,4 J/mg gelten nur für die Verdunstungskälte. Der modellierte Hautanteil misst das Gefieder nicht gesondert.

**TR** · Enerji J/kg, su mg/kg cinsinden ve ikisi de vücut kütlesine göre. A ve B yapay örnekler. Hayvan çalışmalarının üç satırı birbirinden bağımsız. Çizgi, bilinmeyen veya bildirilmeyen değeri gösterir. Makaledeki net kayıp, hesaplanan değişimden ayrı tutuldu. Gece boyunca ölçülen dinlenme hızlarını karşılaştırma için 20 dakikaya çevirdik. Örnek 2,4 J/mg katsayısı yalnızca buharlaşmayla taşınan ısıya uygulanıyor. Derinin hesaplanan payından tüylerin payını çıkaramayız.
