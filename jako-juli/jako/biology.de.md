# Vom Gewebe zum Nervensignal

[English](biology.md) · **Deutsch** · [Türkçe](biology.tr.md)

[← Jako](README.de.md) · [Tagebuch](diary.de.md) · [Rechenprüfung](research.de.md#last-und-lastwechsel) · [Jupyter](plantar.ipynb) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**Was verrät der Fuß über den Ast?** Eine Zehe trägt weiterhin Gewicht, auch wenn ihre Belastung nicht mehr steigt. Wir berechnen jetzt beide Signale aus der Kontaktgeometrie und ein drittes für die Entlastung. Sie enden in einer reinen Anzeige. Dieser erste kleine Schaltkreis verbindet die Mechanik des Gewebes mit sensorischen Zellen.

[Gemeinsame Messwerte](body-evidence.md) · [Vergleich](research.de.md#drei-schwellen)

Zu steigender und fallender Last treten drei dauerhafte Antworten pro Polster. Grafik und Notizbuch zeigen die ursprünglichen drei Kanäle. Ein Zeitschritt von einer Millisekunde erfasst eine Schwingung von 500 Hz nicht zuverlässig. Trifft die Abtastung immer den Nulldurchgang, kann ein Sinus verschwinden. Zwischen den Bildern gibt es keine Vibrationsmessung.

## Wenn beide Reserven wieder voll sind

Im simulierten Paar 202 blieben bei 17 ms späterem Kontakt des zweiten Fußes nach 250 ms **42,85 ng/kg mehr Wasser** im Modell. Nach 340 ms waren es **32,22 ng/kg weniger**. Der erste negative Wert erschien bei 307 ms. Zu diesem Zeitpunkt war in beiden Verläufen noch Energie nachzuliefern.

![Die Differenz der Wasserbilanzen wechselt bei 307 ms das Vorzeichen und trifft bei 340 ms auf die Differenz der ausstehenden Verdunstung.](quiet-exchange.svg)

**ΔW** bezeichnet die Wasserbilanz bei späterem zweitem Kontakt abzüglich der Bilanz bei gleichzeitigem Kontakt. **ΔP** vergleicht die noch ausstehende Verdunstung auf dieselbe Weise. Beide Kurven stammen aus einer [Wiederholung der Sinnesimpulse](tests/TwoFootSupplyStudy.cs). Die Impulse des zweiten Fußes verschoben sich zeitlich. Zahl und Stärke blieben gleich. Ab 250 ms nahmen wir keinen neuen Energiebedarf an.

Die [Berechnung der Erholung](src/QuietExchange.cs) verfolgt gleichzeitig das Energiedefizit beider Seiten und den verzögerten Wasserverlust. Bei nachlassender Aktivität sinkt die verfügbare Leistung auf einen Grundwert. Der zuerst versorgte Fuß kann schon im letzten Teilschritt die Hälfte seiner ungenutzten Kapazität abgeben. Bei Paar 202 waren beide Speicher mit Verzögerung bei 337 ms voll, bei gleichzeitigem Kontakt erst bei 340 ms. Zum gemeinsamen Vergleichszeitpunkt war der Energieaufwand gleich. Nur die ausstehende Verdunstung unterschied sich noch. 40 ms später blieben **−11,85 ng/kg**.

**Wie oft änderte sich die Reihenfolge?** Jede Zeile verwendet dieselben 256 Paare. Bei 250 ms war die Differenz für jede Verzögerung positiv. Die letzte Spalte erfasst auch vorübergehende Wechsel, die am Ende nicht mehr zu sehen waren.

| Verzögerung | Mittleres ΔW bei 250 ms in ng/kg | Mittleres ΔW bei vollen Speichern in ng/kg | Umgekehrtes Vorzeichen am Ende | Mehr als ein Wechsel |
|---|---:|---:|---:|---:|
| 1 ms | 4,78 | 7,41 | 0 | 0 |
| 3 ms | 12,17 | 17,42 | 0 | 3 |
| 6 ms | 21,98 | 29,44 | 4 | 7 |
| 17 ms | 54,33 | 62,03 | 36 | 19 |
| 41 ms | 130,30 | 140,89 | 27 | 9 |

Bei 17 ms ergab die Erhöhung von 64 auf 256 Abtastpunkte je Kontaktfläche **dieselben 36 Umkehrungen**. Die Zahl der Fälle mit mehreren Wechseln fiel von 19 auf 17. [Eine unabhängige Rechnung](tests/QuietExchangeStudy.cs) summierte die Beiträge jeder vorangegangenen Millisekunde für alle 512 Verläufe bei 17 ms in der ersten Auflösung. [Weitere 32.203 Messpunkte](tests/QuietExchangeChecks.cs) deckten drei zeitliche Verteilungen der zusätzlichen Atemlast innerhalb einer Millisekunde ab.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß zum Paarvergleich. [Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) setzten beide Füße innerhalb weniger Millisekunden auf. [Lokale ATP-Bildung an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei Rosakakadus und Vielfarbensittichen](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden auf verschiedenen Ebenen untersucht. Verzögerungen, Leistungsteilung und Zeitkonstanten von 32 ms für die Leistung und 40 ms für die Atmung sind Modellannahmen. Mit diesen Werten beträgt die Wärmedifferenz in J/kg das Doppelte von ΔW in mg/kg. Beide Vorzeichen hängen damit rechnerisch zusammen. Die getrennte Rechnung misst keinen Durst eines Graupapageis und verändert Jakos Griff nicht.

## Ein zweiter Übergang beim Haften

Eine äußere Kraft zieht den Ast seitwärts. Bei **A** endet der Zug, sobald die Zehe aufhört zu gleiten. Bei **B** dauert er bis zum Ende der Haftphase. Beide Zehen gleiten insgesamt **74,6 µm**. Bei B kehrt die Kontaktfläche nach 10 ms um und überquert dieselbe Strukturgrenze ein zweites Mal.

![A und B zeigen die Position auf der Rinde. Die gestrichelte Horizontale markiert die Grenze bei 90 µm. S ist der gemeinsame Gleitweg. Der Zug unterscheidet sich nur im schattierten Zeitabschnitt.](driven-pad.svg)

[In diesem Beispiel](tests/DrivenPadChecks.cs) sind beide Oberflächen drehbar. Die Beschleunigung von 4 m/s² wirkt bei B 16,32 ms länger. In dieser Zeit beschleunigt die Kontaktfläche relativ zu A mit −0,8 m/s². Danach bleibt der Geschwindigkeitsunterschied bis zum Ablösen erhalten. Am Ende liegen die Kontaktstellen **115 µm auseinander**. Die [Berechnung](src/DrivenFootprint.cs) findet Umkehrpunkte der Kontaktfläche unabhängig von der Gleitrichtung. Das [Druckmodell](src/SurfaceBands.cs) erfasst jeden Übergang.

**[Was kommt bei der Signalweiterleitung an?](tests/DrivenPadStudy.cs)**

Wir verglichen [128 Anflugpaare](tests/ToeApproachChecks.cs) mit konstanter oder veränderlicher Zehengeschwindigkeit vor dem Aufsetzen. Danach wirkte derselbe tangentiale Antrieb. Innerhalb jedes Anflugs änderten wir nur den Zeitpunkt, zu dem der Zug endete. Normalkraft, Gleitverlauf und Reibungsverlust blieben gleich. In jeder Reihe gab es 123 Anflüge mit Haftphase. Die fünf unveränderten Fälle gingen in die Mittelwerte ein.

| Zehengeschwindigkeit | Mittlerer absoluter Versatz | Andere Signaleingänge | Anderes Ergebnis | Energiezufuhr für Signale | Gespeicherte Wärme | Wasserbilanz |
|---|---:|---:|---:|---:|---:|---:|
| Konstant | 24,68 µm | 472 | 65 | 0,2084 | 0,1302 | 13,02 |
| Veränderlich | 24,64 µm | 477 | 77 | 0,1971 | 0,1232 | 12,32 |

Jede Zeile umfasst 1.024 Vergleiche bei 256 Abtastpunkten je Kontaktfläche und acht Zeitversätzen je Anflug. Die letzten drei Spalten zeigen die mittleren absoluten Differenzen nach Auffüllen der Reserven und Verdunstung in mJ/kg, mJ/kg und ng/kg. Bei allen Zeitversätzen und bei 64 sowie 256 Abtastpunkten unterschieden sich die Ergebnisse nur bei **drei** konstanten und **fünf** veränderlichen Anflügen. In keinem Fall waren die Vorzeichen durchgehend entgegengesetzt. Bei 11 von 1.024 Vergleichen kehrte die veränderte Annäherung den Effekt auf den Energiebedarf der Signale um. Dabei musste der Betrag beider Differenzen mindestens 0,1 mJ/kg erreichen.

In 512 unabhängigen numerischen Prüfungen kehrten 207 Kontaktflächen um, drei davon mehrmals. Die größte Abweichung der gesamten Weglänge lag unter 7 × 10⁻¹² m. Die Bilanz aus äußerer Arbeit, beiden Translationen, beiden Rotationen und Gleitverlust schloss bis auf 4 × 10⁻¹⁶ J/kg. Die Energie der Signalübertragung wird getrennt berechnet.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten die paarweisen Kontrollen an. [Landungen von Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415), [ATP an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern Kontext. Antrieb, Trägheit und Signalaufwand sind Annahmen eines getrennten Modells in der Tangentialebene. Wir verwendeten künstliche Eingaben, beobachteten keine reale Landung und änderten kein Verhalten.

## Wenn die Zehe ohne Gleiten abrollt

Zwei Zehenballen hören **7,553 ms** nach dem Aufsetzen gleichzeitig auf zu gleiten. Die Mitte der Kontaktfläche A bleibt auf derselben Stelle der Rinde. Bei B überquert sie nach **9,267 ms** eine Strukturgrenze. Der Ballen rollt noch ab. Beide Kontakte verlieren gleich viel Energie durch Reibung.

![Weg über die Rinde. A bleibt bei 614 µm. B erreicht 929 µm. Die Schattierung beginnt am Ende des Gleitens.](pad-roll.svg)

[Das Beispiel](tests/RollingPadChecks.cs) verwendet 10 ms Kompression, eine Stoßzahl von 0,5, einen Reibungskoeffizienten von 0,4 sowie 0,25 m/s Annäherungsgeschwindigkeit und 0,125 m/s Tangentialgeschwindigkeit. Beide Körper haben dieselbe Masse und drehen sich anfangs nicht. Der Drehfaktor jeder Achse ist Masse × Radius² / Trägheitsmoment. Bei A sind die Faktoren für Ast und Zehe 2 und 0, die Zehenachse ist gesperrt. Bei B sind beide 1. [Gleitgeschwindigkeit und Scherkraft](src/ObliqueContact.cs) stimmen während des gesamten Kontakts überein.

Der [Weg über die Rinde](src/RollingPad.cs) ist der Gleitweg abzüglich des von der Ballenoberfläche zurückgelegten Bogens, jeweils mit Vorzeichen. Die Kontaktfläche kann umkehren, während das Gleiten in derselben Richtung weitergeht. Die [Druckberechnung](src/SurfaceBands.cs) erfasst die Grenzübertritte auf beiden Teilstrecken. Eine unabhängige Integration von 512 Stößen ergab 121 Umkehrungen. Der größte Ortsfehler an den Messzeitpunkten lag unter 1,4 × 10⁻¹¹ m.

**[Folgen für die Signalübertragung](tests/PadTurnStudy.cs)**

Wir untersuchten erneut [128 Anflüge auf einen bewegten Ast](tests/ToeApproachChecks.cs). Bei gleichem Gleitverlauf lagen die Kontaktflächen beim Ablösen im Mittel **339 µm** entlang der Rinde auseinander. In 118 Fällen bewegte sich B nach dem Ende des Gleitens weiter über die Rinde.

| Vergleich | Anderes Ergebnis der Signalweiterleitung | Entgegengesetzte Vorzeichen | Energiezufuhr für Signale | Gespeicherte Wärme | Wasserbilanz |
|---|---:|---:|---:|---:|---:|
| A und B bei gleichem Gleitverlauf | 34 | 12 | 1,898 | 1,186 | 118,6 |
| Zehe freigegeben, Drehfaktor des Astes weiter 2 | 26 | 12 | 1,361 | 0,850 | 85,0 |
| Beide Achsen frei, konstante und veränderliche Zehengeschwindigkeit vor dem Aufsetzen | 14 | 3 | 0,808 | 0,505 | 50,5 |

Die Anzahlen erfordern Übereinstimmung bei acht Zeitversätzen und bei 64 sowie 256 Abtastpunkten je Kontaktfläche. Bei entgegengesetzten Vorzeichen muss die Richtung der Umkehr gleich bleiben. Gleichstände zählen dafür nicht. Die letzten drei Spalten zeigen die mittleren absoluten Differenzen aus 1.024 Paaren mit 256 Abtastpunkten in mJ/kg, mJ/kg und ng/kg. Sie umfassen Nervensignale, Auffüllen der Reserven und Verdunstung. Der getrennt berechnete Reibungsverlust sank in Zeile zwei im Mittel um 0,559 mJ/kg.

[Versuche mit Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) stützen ein Reibungsmodell für Zehenballen. [Anatomie der Fußsohle bei Vögeln](https://pubmed.ncbi.nlm.nih.gov/33098345/), [Energie an Synapsen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) und [Kühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern Kontext auf verschiedenen Ebenen. Die Drehfaktoren und Kosten beruhen auf Modellannahmen. Messungen an Graupapageien liegen ihnen nicht zugrunde. Die Rechnung verwendet eine feste Tangentialebene und Druckzonen unter der Ballenmitte. Der erste Vergleich verfolgte keine einzelnen Hautrezeptoren. Die Astachse bewegte sich nach dem Aufsetzen frei. Das getrennte Modell beeinflusst weder Flug noch Verhalten.

## Welcher Teil der Zehe zuerst aufsetzt

Eine Zehe beginnt **0,5 mm** vor einem Ast mit 14 mm Radius. Der dem Holz anfangs nächste Punkt verfehlt es um 33,4 µm. Eine andere Stelle eines runden Zehenballens mit 2,5 mm Radius berührt es nach **9,785 ms**. Beide bewegen sich mit 78 mm/s entlang der anfänglichen Normalen nach innen und mit 300 mm/s seitwärts.

![Abstand über 24 ms. Der blaue Punkt verfehlt den Ast. Der braune Ballen berührt ihn nach 9,785 ms. Die gestrichelte Linie zeigt die freie Bahn ohne Kollision.](pad-entry.svg)

Die [Anflugrechnung](src/RoundEntry.cs) bestimmt den ersten Kontakt mit der **Summe der Radien**. Für den Weg auf der Rinde zählt **allein der Astradius**. Der Ballen dreht sich nicht. Ab dem Kontakt verwendet das bisherige Modell eine feste Tangentialebene. [Unabhängige Geometrieprüfungen](tests/PadEntryChecks.cs) umfassten 1.964 Treffer und 84 Fehlschläge bei gerader Relativbewegung sowie [2.048 rekonstruierte Kontakte bei wechselnder Geschwindigkeit](tests/ToeApproachChecks.cs).

**Spürt das sensorische Modell diese kleine Verschiebung?** Bei 128 Anflügen auf einen bewegten Ast hielten wir den Anfangsabstand gleich. Bei wechselnder Zehengeschwindigkeit berührte der Ballen das Holz im Mittel **11,1 µs früher** als der Punkt. Der mittlere Betrag des Versatzes auf der Rinde war **105,4 µm**. Die anfängliche Gleitrichtung blieb stets gleich.

| Paarvergleich | Unterschied am Relais | Strikte Umkehr | Mittlere absolute Differenz der Stoffwechselenergie |
|---|---:|---:|---:|
| Punkt und Ballen, gleicher Geschwindigkeitsverlauf | 52 | 15 | 2,610 mJ/kg |
| Gleicher Vergleich, Oberflächenmuster beim Aufsetzen angeglichen | 7 | 1 | 0,474 mJ/kg |
| Ballen, konstante und wechselnde Geschwindigkeit | 23 | 8 | 1,371 mJ/kg |

Die ersten beiden Messspalten zählen Anflüge von 128. Das [Relais](src/RelayOrder.cs) liefert ein positives oder negatives Ergebnis oder einen Gleichstand. Der Unterschied musste bei acht Zeitversätzen und jeweils 64 und 256 Abtastpunkten pro Kontaktfläche bestehen. Eine strikte Umkehr verlangte durchgehend dieselben entgegengesetzten Vorzeichen. In der zweiten Zeile verschoben wir nur das anfängliche Muster, damit beim Kontakt unter dem Ballen dieselbe Struktur lag wie unter dem Punkt.

Die letzte Spalte mittelt 1.024 Messpaare mit 256 Abtastpunkten. In der ersten Zeile betrugen die zugehörigen mittleren absoluten Differenzen nach Auffüllen der Speicher und Verdunstung **1,631 mJ/kg gespeicherte Wärme** und **163,1 ng/kg Wasserbilanz**. Die Kosten umfassen die Signalübertragung. Eine Änderung der Anfluggeschwindigkeit wirkte sich bei Punkt und Ballen in 272 Messpaaren entgegengesetzt auf die Energiezufuhr aus. Dabei mussten beide Änderungen mindestens 0,1 mJ/kg betragen.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten die Paarbildung an. [Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/), [Energiebedarf an Synapsen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Größenordnungen. Radius, Bewegung und Kosten sind Modellannahmen. Die getrennte Rechnung erfasst keine Landung im laufenden Programm und beeinflusst keine Flugentscheidung.

## Wann die Verdunstung beginnt

Nach welchem Kontakt bleibt im Modell mehr Wasser übrig? Bei [Paar 341](tests/BreathInputChecks.cs) hängt die Antwort nach 250 ms von einem Bruchteil einer Millisekunde ab. Wir verglichen [zwei Kontakte](#wenn-der-ast-aufhört-sich-zu-drehen), bei denen sich der Ast beim Aufsetzen nicht mehr drehte. In B hatte die Rinde zuvor 180 µm zurückgelegt. Für jeden Kontakt blieben Nervenimpulse und Stoffwechselenergie bei allen Wiederholungen gleich.

| Anregung der Atemreaktion pro Millisekunde | Wasserbilanz B minus A nach 250 ms |
|---|---:|
| Alles am Anfang | −2,155 ng/kg |
| Gleichmäßig verteilt | +1,152 ng/kg |
| Alles am Ende | +4,486 ng/kg |

Nach Auffüllen der Speicher und vollständiger zusätzlicher Verdunstung ergaben alle drei Rechnungen **−264,486 ng/kg**. Die Tabelle zeigt sehr kleine Abweichungen zwischen zwei Simulationen. Ein positiver Wert bedeutet, dass in B zu diesem Zeitpunkt mehr Wasser verblieb als in A.

Bisher setzte die [Berechnung der Atemreaktion](src/HeatWaterBalance.cs) die gesamte neue Anregung an den Anfang des Zeitschritts. Damit hatte sie eine volle Millisekunde Zeit zu wirken. Bei gleichmäßiger Zufuhr integriert das Modell nun die exponentielle Antwort über die verschiedenen Einwirkzeiten. Der noch ausstehende Anteil beträgt `(1 − exp(−x)) / x`. Dabei ist `x` die Schrittdauer geteilt durch die Zeitkonstante. Frühere Anregungen wirken über den ganzen Schritt weiter. Wärme geht erst verloren, wenn Wasser verdunstet.

**Wie oft wechselte das Vorzeichen?** Wir verwendeten [96 Bahnen bei je acht zeitlichen Versätzen](tests/RimMotionStudy.cs) und 256 Abtastpunkten pro Kontaktfläche. Bei den 768 Messpaaren kehrte sich der Wasservergleich **4 Mal** um, wenn beide Kontakte von einem Impuls zu Beginn auf gleichmäßige Zufuhr wechselten. Beim Verschieben beider Impulse vom Anfang ans Ende waren es **7 Fälle**. Beim Wärmevergleich gab es in beiden Fällen keine Umkehr. Dürfen die Zeitpunkte unabhängig voneinander variieren, lassen die Grenzen bei **63 Wasservergleichen** und **20 Wärmevergleichen** beide Vorzeichen zu. Das sind mögliche Umkehrungen. Jede Bahn ist mehrfach vertreten.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten die Paarbildung an. [Versuche zum ATP-Bedarf an Synapsen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen unterschiedliche Größenordnungen. Die Zeitkonstante von 40 ms, der Zusatzverlust von 0,1875 mg/J und die Kühlung von 2 J/mg sind Annahmen. Die getrennte Rechnung zur Signalübertragung liefert weder Messwerte für Graupapageien noch eine Einschätzung von Jakos Durst.

## Wenn der Ast aufhört sich zu drehen

Nach 6 ms berührt eine Zehe einen runden Ast. In **A** drehte er sich nie. In **B** drehte er sich kurz und kam beim Kontakt zum Stillstand. Zeitpunkt, Normalgeschwindigkeit und anfängliche Gleitgeschwindigkeit sind gleich. In B liegt ein anderes Stück Rinde unter der Zehe.

![Links der zurückgelegte Bogen, rechts die Umfangsgeschwindigkeit. B endet nach 180 µm in Ruhe. C erreicht die ursprüngliche Stelle mit 60 mm/s. D endet nach 180 µm bei 60 mm/s.](rim-motion.svg)

Das [Kontaktmodell](src/RoundEntry.cs) integriert die Drehung bis zum ersten Eintritt in den Kreis. Der Bogen bestimmt die Stelle auf der Rinde. Die momentane Umfangsgeschwindigkeit geht in die Reibungsrechnung ein. Beim Kontakt endet der vorgegebene Antrieb. Dann bestimmt die Reibung die weitere Drehung. [Unabhängige Rechnungen](tests/RimMotionChecks.cs) prüften Position, Geschwindigkeit, Arbeit und Impuls für 2.048 Anflüge.

**[Was die zwei Messstellen erfassen](tests/RimMotionStudy.cs)**

In jeder der 96 Gruppen blieben die Bahnen von Zehe und Astmitte gleich. Die Grafik zeigt eine Drehrichtung, die Hälfte der Gruppen verwendete die Gegenrichtung. Für jeden Vergleich mit A nutzten wir acht Zeitversätze eines Takts von 1 ms und jeweils 64 und 256 Abtastpunkte je Kontaktfläche.

| Zustand beim Kontakt | Gleitrichtung anfangs umgekehrt | Anderes Relaissignal | Durchgehend entgegengesetzte Vorzeichen |
|---|---:|---:|---:|
| B · 180 µm, in Ruhe | 0 | 46 | 11 |
| C · Ursprüngliche Stelle, 60 mm/s | 48 | 49 | 4 |
| D · 180 µm, 60 mm/s | 48 | 41 | 3 |

Die Zahlen beziehen sich jeweils auf 96 Gruppen. Der [Relaiswert](src/RelayOrder.cs) gewichtet Impulspaare nach Polarität und zeitlichem Abstand. Ein Wechsel zwischen positiv, negativ und null musste in allen 16 Messungen auftreten. Für die letzte Spalte musste die Richtung der Umkehr gleich bleiben und beide Werte mussten von null verschieden sein. In B kehrte sich das Signal elfmal durchgehend um, **ohne dass die Gleitrichtung wechselte**. In C fiel das nur in drei von vier Fällen mit einer Umkehr der Gleitrichtung zusammen.

Bei 256 Abtastpunkten betrug die mittlere absolute Änderung von A nach B nach Auffüllen der Reserven und Verdunstung **3,979 mJ/kg** für die Signalenergie, **2,487 mJ/kg** für die gespeicherte Wärme und **249 ng/kg** für die Wasserbilanz. In 428 von 768 Vergleichen änderte sich der Energiebedarf von C nach D in die entgegengesetzte Richtung wie von A nach B. Beide Differenzen betrugen dann mindestens 0,1 mJ/kg. Mechanische Arbeit und Stoßverluste werden getrennt bilanziert.

[Alex’ Vergleichsaufgaben](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten die Paarvergleiche an. [Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) passten den Fußkontakt der Oberfläche an. [Energiebedarf von Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern weitere Vergleichsdaten. Die Bahnen, Nervensignale und Kosten sind Modellannahmen. Die Rechnung läuft getrennt vom Flug und misst nichts in der laufenden Sitzung.

## Ein veränderliches Signal bei gleichem Winkel

Auch bei festem Gelenkwinkel kann die Antwort auf die letzte Bewegung abklingen. Bisher setzte das [Modell](src/HockAfferents.cs) für eine ganze Millisekunde die Antwort am Ende dieses Zeitraums an. Im [neuen Quellcode](src/Cognition.cs) passt sich der Referenzwert mit einer Zeitkonstante von 60 ms an, während sich die Membran mit 10 ms auflädt. Wird eine Richtung erst im Verlauf des Intervalls aktiv, zählt nur die restliche Zeit. Die Auflösung für Impulse bleibt bei einer Millisekunde. Bei 202 Nulldurchgängen und zwei Verläufen von je 500 ms blieb die absolute Abweichung des normierten Eingangssignals gegenüber einer unabhängigen numerischen Integration unter 1,3 × 10⁻⁹.

**Was änderte sich bei der Landung?** Beide Rechnungen erhielten in [20 simulierten Flügen](tests/HockIntegrationChecks.cs) dieselben Gelenkwinkel und Sohlenmessungen. Bei 40 Bildern pro Sekunde änderte sich in allen 20 Flügen die Impulsfolge der Relaiszellen und in 14 die Gesamtzahl. Viermal änderte sich die Differenz zwischen den Beinen, aus der das Modell die erste Lastverteilung schätzt. **Alle Vorhersagen blieben gleich.** Bei der ersten gemessenen Belastung trug immer nur der linke Fuß Gewicht. Für Landungen mit dem rechten Fuß lässt sich daraus kein Vorteil ableiten.

| Beide Beine über 20 Flüge | Bisherige Rechnung | Kontinuierliche Anpassung |
|---|---:|---:|
| Sensorische Impulse | 20.504 | 20.537 |
| Impulse der Relaiszellen | 2.515 | 2.532 |

Die Hautsignale blieben gleich. Wir [bilanzierten jeden Lauf getrennt](tests/SkinBalanceChecks.cs). Der Energiebedarf zum Auffüllen der Reserven stieg in 16 Flügen und sank in vier. Im Mittel ergaben sich +5,53 mJ/kg bis zum vollständigen Ausgleich. Nach zwei Sekunden lagen die Unterschiede bei +3,66 mJ/kg gespeicherter Wärme und −0,242 µg/kg in der Wasserbilanz. Die angenommenen Signalkosten ändern weder Flug noch Griff oder Wasservorrat.

[Alex’ Vergleichsaufgaben](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten an, Signal und Ergebnis getrennt zu vergleichen. [Muskelmessungen bei Enten](https://pubmed.ncbi.nlm.nih.gov/5500993/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen andere Arten. Der Winkel dient als Näherung für Dehnung. Für Graupapageien fehlen uns Messwerte für diese Zeitkonstanten und Kosten. Die älteren Vergleiche weiter unten behalten ihre ursprüngliche Rechnung.

## Eine Berührung zwischen zwei Bildern

Ein Punkt an der Zehe ruht **150 µm über einem festen Ast**. Ändert sich seine Geschwindigkeit kurzzeitig, trifft er nach **6,46 ms** auf die Oberfläche. Ohne Kollision hätte der Punkt nach 20 ms wieder dieselbe Position und Geschwindigkeit. Wer nur Anfang und Ende der freien Bahn betrachtet, übersieht den Aufprall.

![Abstand zur Oberfläche über 20 ms. Blau zeigt den ruhenden Punkt. Grün endet bei der ersten Berührung. Die gestrichelte Kurve zeigt die freie Bahn ohne Ast.](toe-entry.svg)

Die Beschleunigung zum Ast beträgt nacheinander +8, −8 und +8 m/s² für 5, 10 und 5 ms. Aus 200 µm Abstand würde der Punkt die Oberfläche gerade mit Geschwindigkeit null berühren. In der [Kontaktrechnung](src/RoundEntry.cs) können Zehe und Ast ihre Geschwindigkeit jetzt unabhängig voneinander ändern. Beide Geschwindigkeiten beim ersten Kontakt gehen in die Stoßrechnung ein. Von [2.048 bekannten Kontakten](tests/ToeApproachChecks.cs) aus rechneten wir zurück und prüften Zeitpunkt, Richtung, Impuls und Energie.

**Was erreicht die sensorische Schaltstelle?** In einem zweiten Vergleich dauerten die freien Bahnen 10 ms. Die Beschleunigung des Astes von 4 m/s² wechselte nach 3 ms die Richtung. Innerhalb jedes der 128 Paare bewegte sich der Ast gleich. Eine Zehe behielt ihre Geschwindigkeit bei, die andere änderte sie wie oben für 2,5, 5 und 2,5 ms. Der erste Kontakt verschob sich im Mittel um 122 µs im Betrag. Die anfängliche Gleitrichtung blieb in jedem Paar gleich.

Wir verschoben den 1-ms-Takt auf acht verschiedene Startzeiten und verwendeten 64 oder 256 Messpunkte pro Kontaktfläche. Der [Vergleich](src/RelayOrder.cs) der weitergeleiteten Impulse zweier Stellen gewichtet Vorzeichen und Zeitabstand mit einer Zeitkonstante von 3 ms. Bei **22 von 128 Paaren** änderte sich bei jeder Verschiebung auf beiden Rastern die Einstufung der Reihenfolge. Dabei zählt auch Gleichstand als eigene Kategorie. Nur **zwei** Paare zeigten durchgehend dieselbe eindeutige Umkehr. Aus der Signalfolge allein lässt sich daher kein Wechsel der Gleitrichtung ableiten.

Bei 256 Messpunkten betrug der mittlere absolute Unterschied über 1.024 Vergleichspaare **1,106 mJ/kg** beim Stoffwechselaufwand, **0,691 mJ/kg** bei der gespeicherten Wärme und **69,1 ng/kg** in der Wasserbilanz. Die [Rechnung](tests/RoundEntryStudy.cs) berücksichtigt das spätere Auffüllen der Speicher und die Verdunstung. Die gewählten Umrechnungsfaktoren verknüpfen die drei Werte. Sie umfassen nur die Signalübertragung, ohne Muskelarbeit und Stoßverluste.

[Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415#fig3) begannen schon vor dem Aufsetzen, die Zehen zu schließen. [Alex’ Vergleichsaufgaben](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben die Idee für die Vergleichspaare. Bahnen, Nervensignale und Kosten sind Modellannahmen und Rechenergebnisse. Die separate Rechnung steuert Jakos Füße nicht und erfasst keine Landung im laufenden Programm.

## Drei Polster einer Zehe

Die Summe der Drücke an einer Zehe kann einen Unterschied verdecken. In **120 von 144** simulierten Paaren änderte sich der Energiebedarf zum Auffüllen der sensorischen Reserve um mindestens 0,01 mJ/kg. In **52 dieser 120** stimmten die Zahlen der ausgesandten, angekommenen und weitergeleiteten Impulse überein. Die Nervenendigungen setzten jedoch unterschiedliche Mengen frei. Die Schwelle dient der Einordnung der Größenordnung.

![Über 64 ms tauschen die äußeren Polster einen gleichmäßigen und einen verzögerten Abfall. Das mittlere Polster und die Summe bleiben gleich.](pad-release.svg)

**Was blieb gleich?** Alle Kurven beginnen auf gleicher Höhe. Bei A und B ist die Summe in jeder Millisekunde gleich. Auch die Fläche unter der Kurve jedes Polsters bleibt erhalten. Vor der Entlastung hatte sich der Druck einen Zyklus lang zwischen den Polstern 1 und 3 verlagert. Ohne diese Verlagerung stimmten alle 48 symmetrischen Kontrollen überein.

[Vier Bewegungen des Astes](tests/PadRollStudy.cs) · Drei Zykluslängen (12, 24 und 48 ms), drei Amplituden und vier Abfallzeiten (8, 16, 32 und 64 ms). Die Tabelle zeigt unter den Paaren mit gleichen Impulszahlen das mit dem größten absoluten Unterschied. Beide Varianten erzeugten 646 neue sensorische Impulse und 195 Relaisimpulse. Die gesamte Freisetzung stieg von 363,768 auf 363,863 Modelleinheiten.

| Zeit seit Beginn der Entlastung | Zusätzliche Zufuhr B − A (mJ/kg) | Gespeicherte Wärme B − A (mJ/kg) | Wasser B − A (µg/kg) |
|---|---:|---:|---:|
| 64 ms | 0 | +0,0529 | 0 |
| 223 ms | 0 | +0,0942 | 0 |
| Reserven voll nach 44,094 s | +0,1257 | +0,1245 | +0,0151 |
| 1,2 s später | +0,1257 | +0,0785 | −0,0079 |

Anfangs konnten beide Füße gespeicherte Energie nutzen. Als die Reserven voll waren, stand noch zusätzliche Verdunstung aus. [Die Bilanz](src/HeatWaterBalance.cs) setzt für die Atmung eine Zeitkonstante von 40 ms, je Fuß höchstens 1 W/kg Zufuhr und 75 % Wirkungsgrad an. Diese Annahmen bestimmen Zeiten und Größenordnungen.

**Eine Millisekunde kann die Reihenfolge umkehren.** Nach weiteren 1.024 ms bei festem Druck unterschied sich die Gewebeverformung der äußeren Polster um weniger als 10⁻¹⁰. In 32 von 36 Verläufen unterschied sich die Leitfähigkeit eines dauerhaft aktiven Kanals noch um mehr als 10⁻⁶. Eine Millisekunde später kehrte sich die Reihenfolge beim Energiebedarf in 30 von 144 Paaren um. Beide Differenzen erreichten mindestens 0,01 mJ/kg. Diese Empfindlichkeit begrenzt die Aussagekraft des deterministischen Modells.

[48 direkte Wiederholungen](tests/PadRollChecks.cs) bestätigten 336 Zwischenbilanzen und alle Endwerte. Die [24 Druckkurven](src/PlantarAfferents.cs) laufen auf einer Kopie ohne Einfluss auf die Füße. [Alex’ Vergleichsaufgaben](https://pubmed.ncbi.nlm.nih.gov/16812572/) regten die Kontrollen an. [Fußkontakt bei Sperlingspapageien](https://elifesciences.org/articles/46415), [synaptischer Energiebedarf](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern artübergreifende Vergleiche. Keine dieser Studien misst diese Kosten beim Graupapagei.

## Eine weitere Messung vor der Lastverlagerung

Die [erste Schätzung](#vier-impulse-unter-einer-zehe) legte in allen vier Fällen 59,22 % der Last auf den ersten Fuß. Dann bewegte sich der Ast. 25 ms vor dem Zielzeitpunkt unterschied sich die Gewebeverformung bereits. Die zweite Schätzung lag dreimal näher am Ergebnis. Bei der schnellen positiven Bewegung war die erste um 0,28 Prozentpunkte genauer.

![Lastanteil des ersten Fußes bei vier simulierten Kontakten. Rauten zeigen die erste Schätzung, Ringe die spätere und dunkle Punkte die Messung.](grip-revision.svg)

[Vier Bahnen mit Messungen im Millisekundentakt](tests/GripHistoryBranch.cs) · Das Vorzeichen zeigt die Richtung der Lastverlagerung. Der schnellere Ast erreichte den Kontakt mit fünffacher Geschwindigkeit. Die Raute steht vor der Bewegungsänderung fest. Der Ring nutzt 225 ms zusätzliche Beobachtung. Die Eingaben für Energie, Wärme und Wasser blieben beim Auslesen unverändert.

**Was bringt eine einzige zusätzliche Messung?** Wir spielten [128 Astbahnen](tests/GripRevisionStudy.cs) mit Messungen alle 25 ms durch und ließen dann nur die Messung bei 3.225 ms aus. Die gemessene Endlast bei 3.250 ms blieb gleich. Jede Zeile enthält 32 Paare. Der Fehler entspricht der halben Summe der absoluten Abweichungen aller acht Lastanteile in Prozentpunkten.

| Kontaktbeginn vor dem Endpunkt | Fehler bei 50 ms Vorlauf | Fehler bei 25 ms Vorlauf | Verbesserte Paare |
|---|---:|---:|---:|
| 18 ms | 2,39 | 2,39 | 16 |
| 34 ms | 4,78 | 3,10 | 32 |
| 58 ms | 6,82 | 2,10 | 32 |
| 77 ms | 4,73 | 1,35 | 28 |

In der ersten Zeile lagen beide Schätzungen vor dem Kontakt. Jeder Gewinn in einer Richtung ging in der anderen wieder verloren. Begann der Kontakt vor der zusätzlichen Messung bei 3.225 ms, verbesserten sich **92 von 96** Schätzungen und vier verschlechterten sich.

**Was die [Auswertung](src/GripRevision.cs) lernt** · Sie nutzt die Differenz zwischen schneller und langsamer Gewebereaktion sowie die Änderung der schnellen Reaktion in der letzten Millisekunde. Dieser Schritt kann aus der Interpolation zwischen eingetroffenen Messwerten stammen. Die zweite Schätzung erfordert einen Messwert 25–50 ms vor dem Zielzeitpunkt. Der erste tatsächlich gelieferte Wert zum Zielzeitpunkt oder danach prüft beide Schätzungen und liefert ein Lernbeispiel. Verspätete Daten erzeugen keine rückwirkende Vorhersage. Eine Kontaktunterbrechung löscht die Anpassung.

[Bei gleicher Vorlaufzeit](tests/GripHistoryStudy.cs) senkte die letzte Änderung den mittleren Fehler bei 45 simulierten Griffen mit Schwingungen von 15,67 auf 2,14 Punkte. Bei unabhängigen Lasten stieg er von 13,46 auf 13,61. Bei einer [extremen Umkehr](tests/GripRevisionChecks.cs) erreichte die Schätzung die physikalische Grenze und verfehlte den Wert um 98 Punkte. Die Anzeige kennzeichnet die Begrenzung. Keine der Schätzungen steuert die Füße.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben den Anstoß, jeweils nur eine Eingabe zu ändern. [Fußkontakt bei Sperlingspapageien](https://elifesciences.org/articles/46415), [Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) und [Dehnungsempfindlichkeit menschlicher Haut](https://pubmed.ncbi.nlm.nih.gov/15548636/) liefern Vergleichsdaten anderer Arten. Zeitfenster und Gleichungen sind Modellannahmen. Alle Prüfungen liefen mit getrennter Geometrie.

## Vier Impulse unter einer Zehe

Beide Zehen meldeten vier Impulse. Der mittlere Zeitpunkt, die Streuung und die Anzahl in jeder Hälfte der Viertelsekunde waren gleich. Verrät der zeitliche Verlauf trotzdem, welche Zehe als Nächstes mehr Last trägt?

![A meldet Impulse bei 20, 110, 170 und 200. B bei 50, 80, 140 und 230. Gestrichelte Linien markieren fünf Bezugszeiten.](grip-pulse-profile.svg)

Im [konstruierten Beispiel](tests/GripPulseProfileChecks.cs) folgten auf zwei Muster über 32 Zeitfenster unterschiedliche Lasten. Dann verlagerten wir den Unterschied von den beiden Füßen auf Zehen innerhalb jedes Fußes. Der Fehler sank von 10,00 Punkten bei reiner Zählung auf **0,98** mit Zeitangaben. Als sich der Zusammenhang im nächsten Versuch umkehrte, stieg er auf **19,02**. Eine Unterbrechung des Kontakts löschte die Zuordnung.

**Wo gelang die Übertragung?** Im [Versuch mit der Fußgeometrie](tests/GripHistoryStudy.cs) erzeugt der Druck die Impulse. Die Tabelle zeigt den mittleren Fehler aller Vorhersagen ab der ersten. Er entspricht der halben Summe der absoluten Abweichungen aller acht Lastanteile in Prozentpunkten. Die erste Zeile umfasst 45 Griffe und 1.305 Vorhersagen, jede weitere 32 Griffe und 1.888 Vorhersagen. Die letzten beiden Bedingungen kamen nach der Filterwahl mit einem neuen Zufallsstartwert hinzu.

| Last | Bisherige Vorhersage | Mit Impulszahl | Mit Zeitverlauf |
|---|---:|---:|---:|
| Ursprüngliche Schwingungen | 6,63 | 6,11 | 4,70 |
| Andere Perioden | 2,99 | 2,48 | 2,12 |
| Periodenwechsel zur Hälfte | 6,77 | 5,89 | 4,00 |
| Zwei Wellen | 7,74 | 7,62 | 7,10 |
| Unabhängige Werte | 12,28 | 12,39 | 12,40 |
| Zufällige Drift | 6,68 | 6,80 | 6,78 |
| Schwingung endet | 3,45 | 3,02 | 2,71 |
| Welle mit Rauschen | 7,13 | 6,97 | 6,91 |
| Plötzliche Phasenwechsel | 11,64 | 10,80 | 10,27 |

Bei Phasenwechseln verbesserte der Zeitverlauf 30 von 32 Griffen gegenüber der bisherigen Vorhersage. Bei zufälliger Drift verschlechterte er 29 von 32. Auf den [vier Bahnen des bewegten Astes](tests/GripHistoryBranch.cs) lag die Prognose für den ersten Fuß vor der Aufteilung bei **59,22 %** statt 58,28 %. Das lag über allen vier Ergebnissen und erhöhte jeden Fehler. Die Eingaben für Energie, Wärme und Wasser blieben beim Auslesen in jeder Millisekunde gleich. Für die Berechnung der Vorhersage selbst fehlt ein gemessener Stoffwechselaufwand.

**Was ändert sich während des Griffs?** Der [Filter](src/GripPulseProfile.cs) verteilt jeden Impuls des anhaltenden Drucksignals anteilig auf die beiden nächsten gestrichelten Linien. Fünf gemeinsame Gewichte für alle Zehen lernen aus späteren Fehlern. Gleiche Gewichte ergeben den Vergleich nach Anzahl. Pro aussagekräftigem Schritt bleiben 50 % der früheren Evidenz erhalten. Eine zweite Schätzung behält 95 % und lernt die Stärke der Korrektur. Die [Anzeige](src/CareReading.cs) meldet bestätigte Fehler. Beide Schätzungen bleiben ohne Einfluss auf die Bewegung.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) gaben die Idee für die aufeinander abgestimmten Beispiele. Studien an [menschlichen Fingerkuppen](https://pubmed.ncbi.nlm.nih.gov/14730306/), [Tastrezeptoren im Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) und [Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) liefern Vergleichsdaten anderer Arten. Die fünf Zeitpunkte und Lernraten sind Modellannahmen. Die Prüfungen liefen in einer getrennten Kopie.

## Welcher Fuß wird zuerst entlastet

Beim [Vergleich am bewegten Ast](#zwei-laständerungen) waren in einer Richtung nach dem schnelleren Kontakt noch zwölf Impulse unterwegs. Mit den ausstehenden Ankünften und der verbleibenden Relaisaktivität stieg der zusätzliche Energiebedarf dieser Variante von 15,64 auf **42,23 mJ/kg**, sofern keine neuen Impulse entstehen. Beim Entlasten können die Rezeptoren erneut feuern. Dann kann sogar das **Vorzeichen** des Unterschieds wechseln.

**[Zwei Kurven mit gleicher Fläche](tests/PressureBranchStudy.cs)** · Bei A fällt der Druck sofort. Bei B beginnt der Abfall später und endet früher. Der offene Kreis markiert die letzte Messung. Die Fläche entspricht jeweils 8 ms bei Ausgangsdruck. Auch die 16 folgenden Messwerte ergeben dieselbe Summe von 7,5 Ausgangswerten.

![Bei A fällt der Druck über 16 ms. Bei B bleibt er 4 ms konstant und fällt dann über 8 ms. Nach 8 ms sind beide bei 50 Prozent.](pressure-fall.svg)

Für dieses Beispiel wählten wir die entgegengesetzte Richtung bei gleichmäßigem Druck innerhalb jedes Fußes. Bei 3.250 ms bekam der stärker belastete Fuß A und der andere B. Dann tauschten wir die Kurven. Die Tabelle zeigt jeweils den schnelleren minus den langsameren Kontakt nach Auffüllen der Speicher und Verdunstung. Ein positiver Wasserwert bedeutet weniger Verlust.

| Stärker belasteter Fuß | Energiezufuhr (mJ/kg) | Gespeicherte Wärme (mJ/kg) | Wasserbilanz (µg/kg) |
|---|---:|---:|---:|
| A | +44,96 | +28,10 | −2,81 |
| B | −3,62 | −2,26 | +0,23 |

**Wie oft wechselte das Vorzeichen?** Wir prüften 4, 16, 32 und 64 ms. Blieb die Last *h* ganze Millisekunden konstant, verkürzte sich die Abfallzeit um *2h*. Mindestens ein Schritt blieb übrig. Über beide Richtungen und zwei Druckverteilungen pro Zehe kehrte sich die Reihenfolge des Energiebedarfs in **41 von 216** Vergleichen um. In 31 davon lagen beide Beträge bei mindestens 1 mJ/kg. In der gezeigten Richtung sank die Zahl der Umkehrungen von 22/54 auf 2/54, wenn wir dieselbe Zehenlast ungleich auf drei Kontaktpunkte verteilten. Die Zahlen gelten für dieses Prüfraster.

Die [Kopie des Fußmodells](src/PlantarAfferents.cs) braucht einen gemessenen Endwert an einer vollständigen Zeitschrittgrenze. Sie führt Gewebeverformung, laufende Impulse und lokale Erholung der Synapsen fort. In der [Energiebilanz](src/HeatWaterBalance.cs) zählt die Aktivität nach vollständiger Entlastung beider Füße einmal zur Gesamtsumme. [72 direkte Vergleichsläufe](tests/PressureFallChecks.cs) prüften Signalzeiten, Energie, Wärme und Wasser. Keine Projektion verändert das Griffgedächtnis oder die Bewegung.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) aus der Forschung zu *The Alex Studies* regten an, eine Eigenschaft konstant zu halten. Für [Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) liegen Tageswerte zur Aufnahme vor. Vergleichsdaten betreffen [Landungen von Sperlingspapageien](https://elifesciences.org/articles/46415), [Messungen am Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/), [synaptischen Energiebedarf](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/). Druckverläufe und Stoffwechselkosten sind Annahmen. Die Tabelle erfasst nur den Aufwand für die Sensorik.

## Zwei Laständerungen

Im letzten [Zeitvergleich](#wenn-der-zweite-impuls-eintrifft) gab es bei 45 simulierten Griffen insgesamt keinen Vorteil. Fußgeometrie und Lasten blieben gleich. Nun kann die Auswertung zusätzlich berücksichtigen, wie sich der Lastanteil jeder Zehe in den beiden vorherigen Intervallen änderte. **Bei 40 Griffen sank der Fehler, bei fünf blieb er gleich.** Über alle 1.305 Vorhersagen sank der Mittelwert von 20,00 auf 6,63 Prozentpunkte.

Ein [Kurzzeitgedächtnis](src/GripHistory.cs) schätzt die nächste Änderung aus den letzten beiden. Zwei gelernte Koeffizienten gelten für alle acht Zehen. Eine zweite Schätzung gewichtet diesen Wert, den gleitenden Mittelwert und die bisherige Prognose aus den Nervensignalen. Erst nach Abgabe einer Prognose fließt ihr Fehler ins Lernen ein. Bei Kontaktverlust verfällt dieser Verlauf. Vorhersagen gelangen weder in die Messwerte noch in die Bewegungssteuerung.

**[Wie weit reichte die Übertragung?](tests/GripHistoryStudy.cs)** Jede neue Reihe umfasst 32 Griffe und 1.888 Vorhersagen ab dem ersten Versuch. Der Fehler in Prozentpunkten entspricht der halben Summe der absoluten Abweichungen aller Zehenanteile.

| Simulierte Last | Signale | Mittelwert | Nur Änderungen | Kombiniert |
|---|---:|---:|---:|---:|
| Ursprüngliche 45 Griffe | 20,00 | 18,47 | 4,07 | 6,63 |
| Neue Perioden und Phasen | 23,20 | 15,44 | 1,84 | 2,99 |
| Periodenwechsel zur Halbzeit | 23,65 | 15,47 | 5,93 | 6,77 |
| Zwei Wellen zusammen | 15,23 | 9,76 | 8,77 | 7,74 |
| Unabhängige Messwerte | 15,51 | 11,97 | 14,09 | 12,28 |
| Zufällige Drift mit Rückkehr zur Mitte | 6,78 | 7,93 | 7,29 | 6,68 |
| Schwingung endet zur Halbzeit | 11,59 | 7,94 | 2,44 | 3,45 |

Bei unabhängigen Werten war der Mittelwert genauer als die Kombination. Bei Drift verlor die Kombination in 12 von 32 Griffen gegen die bisherige Prognose. [Unabhängige Prüfungen](tests/GripHistoryChecks.cs) rekonstruierten 120 Schätzungen. Pro aussagekräftigem Schritt bleiben 95 % des vorherigen Gewichts erhalten. Der Ridge-Parameter beträgt 0,0001. Das Modell kennt die Periodendauer nicht.

**[Vier mögliche Verläufe](tests/GripHistoryBranch.cs)** · Nach 3.000 ms erwartete das Modell für den ersten Fuß bei 3.250 ms einen Anteil von 58,28 %. Bei 3.200 ms kam ein simulierter Ast in Kontakt. Die Grafik zeigt die letzten 50 ms. Als sich die schnellere Lastverschiebung umkehrte, stieg der Fehler von 0,35 auf 16,20 Punkte.

![Eine Prognose von 58,28 % und vier Ergebnisse zwischen 42,07 % und 57,93 %.](grip-history.svg)

Bei den beiden ansteigenden Kurven ergab der schnellere Kontakt zusätzlich 15,64 mJ/kg Energiezufuhr, 9,78 mJ/kg gespeicherte Wärme und 0,98 µg/kg Wasserverlust im sensorischen Modell. Die Bilanz gleicht die bis 3.250 ms entstandenen Kosten aus. Zwölf noch laufende Signale können beim schnelleren Kontakt später weitere Kosten verursachen. Dreifaches Lesen der langsameren Kurve änderte die Bilanz nicht.

[Alex’ Vergleichsaufgaben](https://pubmed.ncbi.nlm.nih.gov/16812572/) aus den Arbeiten zu *The Alex Studies* regten den Wechsel der Anordnung an. [Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) landeten auf schwingenden Stangen. [Menschen](https://pubmed.ncbi.nlm.nih.gov/17989964/) hielten periodisch belastete Gegenstände. Gleichungen und Kosten sind Modellannahmen. Die Prüfungen liefen getrennt von der aktiven Sitzung.

## Wenn der zweite Impuls eintrifft

Jede Zehe lieferte auf zwei Kanälen je zwei Impulse. Alle begannen in derselben Millisekunde. Beim Subtrahieren der Signale für fallenden und steigenden Druck verschwanden beide Folgen. **Der zweite Impuls kam in einer Gruppe 28 ms später.**

![A und B beginnen gleichzeitig. Der zweite Impuls verschiebt den Mittelwert von 108,5 auf 122,5 ms.](grip-centre.svg)

Die [Sensorik](src/PlantarAfferents.cs) mittelt die Zeiten für jeden Kanal getrennt und gewichtet beide Mittelwerte gleich. Die [Auswertung](src/GripOpposition.cs) vergleicht nur Zehen mit beiden Signalen. Eine gemeinsame Verzögerung fällt heraus. Alle anderen Zehen behalten ihren Lastanteil. Zwei Lernverläufe nutzen die verbleibenden Fehler der Zählmethode. Erst eine spätere gültige Beobachtung bestätigt das Ergebnis.

**[Übertragung auf einen bewegten Ast](tests/GripCentreStudy.cs)** · Nach 32 simulierten Griffen verlegten wir den Zeitunterschied zwischen den Füßen auf Zehen desselben Fußes. Zwei Druckänderungen ersetzten eine. Nach 250 ms sagte das Modell eine Verschiebung um 2,30 Prozentpunkte zur späteren Gruppe voraus. Bei 450 ms erreichte ein neuer Astabschnitt die Ballen. Die Tabelle zeigt den Fehler nach 500 ms in Prozentpunkten, die halbe Summe der absoluten Abweichungen aller Zehenanteile.

| Eintrittsgeschwindigkeit | Ohne mittlere Zeit | Gleicher Zusammenhang | Umgekehrter Zusammenhang |
|---|---:|---:|---:|
| 1× | 4,77 | 2,46 | 7,07 |
| 5× | 7,93 | 5,63 | 10,23 |

**Insgesamt kein Vorteil bei [45 schwingenden Lastverläufen](tests/GripCentreChecks.cs).** Mit der Fußgeometrie der Anwendung unterschieden sich die Zeiten in 258 von 1.305 Fenstern. Vier Verläufe wurden besser, sechs schlechter. Der mittlere Fehler stieg von 20,0039 auf 20,0046 Punkte. Die [Anzeige](src/CareReading.cs) vergleicht die Fehler ohne den Griff zu steuern.

**Energie, Wärme und Wasser.** Bei gleichbleibendem Zusammenhang waren bei beiden Geschwindigkeiten die Impulszahlen und die Wasserbilanz nach 500 ms gleich. Wenn die an den Synapsen freigesetzte Menge in die Kosten einging, ergaben sich beim langsameren Kontakt nach Ausgleich der offenen Kosten zusätzlich 0,595 mJ/kg Energiezufuhr, 0,372 mJ/kg gespeicherte Wärme und 0,037 µg/kg Wasserverlust. Die künftige Ankunft von zwölf Impulsen bleibt offen. Bei festen Kosten je Ereignis verschwand der Energieunterschied.

[Alex’ Vergleiche](https://pubmed.ncbi.nlm.nih.gov/16812572/) aus den Studien zu *The Alex Studies* regten den Wechsel der Anordnung an. [Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) bewegten beim Kontakt ihre Zehen je nach Oberfläche. [Messungen an menschlichen Fingerkuppen](https://pubmed.ncbi.nlm.nih.gov/14730306/) untersuchten erste Impulse. Die Zeitmittelung und die Kosten sind Modellannahmen. Wir prüften den öffentlichen Quellcode getrennt vom laufenden System.

## Wenn der letzte Impuls ankommt

Die Zehe hat den Ast verlassen. Alle ihre Signale sind angekommen. **Kann eine weitere Zelle noch feuern?** Bei 122 von 512 simulierten Kontakten feuerte später eine Schaltzelle. Bei 11 stieg die erforderliche Anfangsreserve. Der Strom an einer Schaltzelle kann über die letzte Ankunft hinaus anhalten.

Wir [berechneten 128 Anflüge](tests/ContactLimitStudy.cs), jeweils 64 bei 4 und 16 m/s² Astbeschleunigung. Für jeden Anflug gab es vier Varianten. Bei gleichem Kontaktzeitpunkt und gleicher Holzstelle änderten wir die geschätzte Geschwindigkeit entlang der Oberfläche, senkrecht darauf oder beides. Den gemeinsamen Nullpunkt bestimmten wir im Rückblick, als alle vier Kontakte und alle Signalankünfte beendet waren.

**Die Wasserbilanz kann die Reihenfolge umkehren.** Nach Korrektur beider Geschwindigkeiten hatte die Differenz nach 32 ms in **82 von 128** Vergleichen das entgegengesetzte Vorzeichen zum Endwert. Bei gleicher Energiezufuhr und sofortiger Verdunstung waren es **15**. In 79 Paaren stimmte nur der Wert bei sofortiger Verdunstung mit der endgültigen Richtung überein.

![Wasserbilanz im Vergleich zur vollständigen Erholung. Umgekehrte Reihenfolge bei 67, 82, 8 und 0 Paaren. Bei sofortiger Verdunstung sind es nach 32 ms 15.](contact-limit.svg)

Ein Gleichstand liegt vor, wenn mindestens eine Differenz im Betrag höchstens 10⁻¹⁰ mg/kg erreicht. Für den Wasserverlust über die Atmung gilt in den ersten vier Zeilen eine Zeitkonstante von 40 ms. Für die Normalkomponente allein fiel die Zahl der Umkehrungen nach 32 ms bei sofortiger Verdunstung von 57 auf 8, für die Tangentialkomponente von 74 auf 9. Bei Änderung beider Komponenten und 64 statt 256 Abtastpunkten auf der Oberfläche wechselten nach 32 ms drei Zuordnungen.

Die [neue Rechnung](src/ContactLimit.cs) lässt das Ergebnis offen, bis alle Impulse angekommen sind, beim nächsten Schritt alle Schaltzellen unter der Reizschwelle bleiben und die Reserve die restliche Arbeit deckt. Der Bedarf jeder Freisetzungsstelle nimmt dann mit jedem Schritt ab. Die erste ausstehende Entnahme und die gesicherte Mindestleistung begrenzen die erforderliche Reserve. Am Nullpunkt ließen sich 26 Verläufe abschließen, 32 ms später alle 512. So ergibt sich der Grenzwert der Zusatzkosten ohne festen Zeitpunkt für das Ende der Erholung.

[Drei Sekunden direkte Rechnung](tests/ContactLimitChecks.cs) bestätigten 36 Grenzwerte. Im Modell entstehen pro zusätzlichem Joule 0,125 mg Wasser, 0,1875 mg verdunsten und entziehen dabei 2 J je mg. Diese Zahlen und Verzögerungen sind Annahmen. [Daten zu Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=2) erfassen die tägliche Aufnahme. [Landungen von Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415), [präsynaptischer ATP-Verbrauch](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen andere Arten und Maßstäbe. Die getrennte Rechnung steuert weder Flug noch Trinken.

## Zwei Signale unter einer Zehe

Der Druck verlagert sich zwischen zwei Ballen derselben Zehe. Beim [simulierten Griff](tests/GripOppositionStudy.cs) feuerten die Kanäle für Be- und Entlastung je zweimal. Selbst die Zeitpunkte stimmten überein. Nach der Subtraktion sah die Zehe genauso aus wie eine Zehe ohne Impulse.

Der [Drucksensor](src/PlantarAfferents.cs) behält jetzt auch die kleinere der beiden Impulszahlen über 250 ms. So lässt sich Aktivität in beiden Richtungen erfassen, auch wenn die Impulse zeitlich versetzt sind. Der [Beobachter](src/GripOpposition.cs) vergleicht jede Zehe mit dem Mittelwert aller acht Zehen und lernt, ob die Abweichung Fehler der [bisherigen Prognose](src/GripRelay.cs) erklärt. Gleiche Werte an allen Zehen liefern keine zusätzliche Information.

**Übertragung und Umkehr.** Bei 32 simulierten Griffen verlagerte sich die Last zwischen den Füßen. Dann wechselte das Muster auf zwei Zehen jedes Fußes. Ein gesonderter Astabschnitt berührte den Fuß bei 450 ms, nach der Prognose bei 250 ms. Bei beiden Geschwindigkeiten verschob die erste Prognose 7,87 Prozentpunkte der Last zu den aktiveren Zehen. Als sich der Zusammenhang umkehrte, vergrößerte das den ersten Fehler.

![Nach der Umkehr unterschreitet die Mischung bei beiden Geschwindigkeiten den Fehler der Differenzprognose früher als die lange Vorgeschichte allein.](grip-opposition.svg)

Der Fehler bei 500 ms ist die halbe Summe der absoluten Abweichungen aller Lastanteile in Prozentpunkten. **n** zählt die bestätigten Griffe seit der Umkehr. **S** nutzt die vorzeichenbehafteten Signale, **L** zusätzlich die längere Vorgeschichte der Aktivität in beiden Richtungen. **M** lernt eine Mischung aus S, L und einer kürzeren Vorgeschichte.

| Geschwindigkeit | S | Erstes M nach Umkehr | M unter S nach | L unter S nach |
|---|---:|---:|---:|---:|
| 1× | 4,77 | 12,63 | 4 Griffen | 17 Griffen |
| 5× | 7,93 | 15,79 | 3 Griffen | 12 Griffen |

**Ein irreführendes Signal.** Bei [48 neuen Folgen](tests/GripOppositionChecks.cs) mit unabhängigen Druckänderungen schnitt M nur sechsmal besser ab als S. Der mittlere Fehler stieg von 2,485 auf 2,505 Punkte. Bei stabilem Zusammenhang sank er von 6,171 auf 2,546. Auf 48 erste Beobachtungen folgten jeweils 96 bewertete Prognosen.

Bei jeder informativen Beobachtung bleiben 95 % oder 75 % des bisherigen Gewichts erhalten. Die Ridge-Strafe beträgt 1. Wir begrenzen die Anteile auf positive Werte oder null und normieren sie. Die Mischung lernt aus früheren Prognosen mit 95 % Erhaltung und einer Strafe von 0,0001 für die beiden Korrekturen. Erst eine spätere gültige Beobachtung bestätigt das Ergebnis. Die [Anzeige](src/CareReading.cs) vergleicht die Fehler beim aktuellen Griff. Die Schätzungen gelten nur für die Sitzung und steuern keine Bewegung.

[Alex’ Vergleiche](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) aus der Forschung zu *The Alex Studies* regten den Test mit neuer Anordnung an. [Sperlingspapageien](https://elifesciences.org/articles/46415) passten beim Landen ihre Fußbewegung der Oberfläche an. Impulszahlen, Zeiten und Lernraten sind Simulationsergebnisse oder Annahmen. Wir haben keine Landung in der laufenden Sitzung beobachtet.

## Nach dem letzten Impuls aus der Zehe

Der letzte Rezeptor feuert. Wie viel Arbeit bleibt übrig? Bei 233 von 256 simulierten Kontakten waren noch Impulse zu den Nervenendigungen unterwegs. Bei **111 Kontakten** erhöhte die weitere Rechnung die erforderliche Anfangsreserve an Energie. In 167 Fällen feuerte noch eine nachgeschaltete Zelle.

Die [Fortsetzung](src/ContactTail.cs) kopiert alle 24 Nervenendigungen. Jede behält ihre unterwegs befindlichen Impulse, ihren Transmittermangel und ihre jüngste Aktivität. Auch ohne weiteren Rezeptorstrom oder mechanische Wärme können noch Impulse eintreffen und nachgeschaltete Zellen anregen. Die [Körperbilanz](src/ContactTrace.cs) führt die bisherige Energieversorgung und die verzögerte Verdunstung fort. Die Kosten einer Freisetzung fallen beim Wiederauffüllen an. Die noch ausstehenden Kosten früherer Freisetzungen enthalten keine Impulse, die erst eintreffen werden.

**Ändert eine spätere Ablesung den Vergleich?** Für 4 und 16 m/s² verglichen wir je 64 [Paare von Anflügen](tests/OnsetStudy.cs) auf einen bewegten Ast. Die Korrektur betrifft beide Eintrittsgeschwindigkeiten, den Kontaktzeitpunkt und die berührte Stelle am Holz. Für jedes Paar bestimmten wir im Rückblick die erste Millisekunde, in der beide Kontakte beendet waren und alle Rezeptoren zum letzten Mal gefeuert hatten.

![Bei 128 Paaren wechselte die Korrektur der Wasserbilanz nach 32, 128 und 512 ms in 29, 95 und 81 Fällen das Vorzeichen.](contact-tail.svg)

Die Balken zählen Paare, bei denen die Korrektur gegenüber dem Schnittzeitpunkt das Vorzeichen wechselte. **R** steht für die minimale Anfangsreserve, **M** für Stoffwechselenergie, **H** für gespeicherte Wärme und **W** für die Wasserbilanz. Beide Beträge mussten über 10⁻¹⁰ J/kg oder mg/kg liegen. Ein Wechsel bei W zeigt, welcher Anflug mehr Wasser übrig ließ. Daraus lässt sich kein Flüssigkeitsmangel ableiten.

Bei Paar 134 mit 4 m/s² wechselte die Korrektur der Reserve innerhalb von 32 ms von +152 auf −399 µJ/kg. Das Ergebnis hängt vom Abtastzeitpunkt ab. [Bei acht gemeinsamen Zeitversätzen](tests/ContactTailStudy.cs) zeigten 18 Paare nach 512 ms mindestens einmal eine solche Umkehr und kein Paar bei jedem Versatz. Beim Wasser waren es 123 und 24.

**Prüfung und Grenzen.** Wir verschoben die Aufzeichnungen an den Rand des 250-ms-Fensters und rechneten von dort weiter. Nach Abzug der zusätzlichen Ruhezeit stimmten die Ergebnisse mit der ununterbrochenen Rechnung überein. [Weitere Prüfungen](tests/ContactTailChecks.cs) decken Laufzeiten bis 30 ms, beide Füße, drei Zeitpläne für die Kosten der Freisetzung und eine zu kleine Reserve für die Fortsetzung ab.

[Messungen an Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=2) betreffen die tägliche Wasseraufnahme. Andere Studien untersuchten [Verdunstung bei australischen Papageien unter Hitze](https://pubmed.ncbi.nlm.nih.gov/29440360/), [den Griff kleiner Papageien bei der Landung](https://elifesciences.org/articles/46415) und [den Energiebedarf beim Recycling synaptischer Vesikel im Hippocampus](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/). Die Laufzeiten von 2–4 ms, die Verzögerung von 40 ms bei der Verdunstung über die Atmung und die Energiekosten sind Modellannahmen. Die Rechnung beeinflusst weder Flug noch Griff.

## Eine Landung mit verschiedenen Abtastzeiten

Die Zehe trifft zwischen zwei Messungen auf den Ast. In Beispiel **119** bei 4 m/s² lag der Kontakt 115 µs früher als erwartet. Allein diese Zeitkorrektur veränderte die geschätzte Mindestreserve im Mittel um −2 µJ/kg. Je nach Lage des Abtastrasters reichte die Änderung von −1.214 bis +1.177 µJ/kg.

**[Drei Rechnungen für denselben Anflug](tests/OnsetStudy.cs)**

- **A** sagt den ersten Kontakt bei gleichbleibender Geschwindigkeit der Astmitte voraus.
- **B** übernimmt beide Eintrittsgeschwindigkeiten und die Kontaktstelle am [beschleunigten Ast](src/RoundEntry.cs). Der Zeitpunkt bleibt wie in A.
- **C** aktualisiert auch den Zeitpunkt. **C − B** erfasst den Zeiteffekt allein. **C − A** enthält alle drei Korrekturen.

![Änderung der Mindestreserve für denselben Anflug bei zwei Beschleunigungen. Die Linie verbindet die beobachteten Extremwerte, der Punkt zeigt das Mittel.](contact-clock.svg)

Jede Zeile umfasst 128 Zeitversätze innerhalb einer Millisekunde. Der Punkt zeigt den Mittelwert. Beispiel 119 hatte in beiden Reihen die größte Spannweite beim Zeiteffekt. Der [Vergleich](src/ContactClock.cs) verschiebt A, B und C jeweils um denselben Betrag. Für jeden Versatz berechnen wir alle 24 Nervenendigungen, die Erholung der Synapsen und die Körperbilanz getrennt. Würden wir die Impulse vorher mitteln, ginge ihre Reihenfolge verloren. Scheitert ein Durchlauf, entfällt der Vergleich. Fehlt nur der Wärmewert, bleiben andere Größen auswertbar.

**[Welche Richtung blieb bestehen](tests/DrivenSlipStudy.cs)**

Für jede Beschleunigung nahmen wir aus acht Vorgeschichten jeden achten Anflug. Ein wechselnder Startindex verteilte beide Drehrichtungen gleichmäßig. Pro Druckstelle gab es 64 räumliche Abtastpunkte. Nach der ersten Berührung entfiel der weitere Antrieb. Die gesamte Energie für die Freisetzung wurde während der Erholung fällig. Nach 250 ms erfassten wir Energie, gespeicherte Wärme und Wasserbilanz.

| Beschleunigung | C − A Reserve eindeutig | C − B Reserve ± | Eingehende Impulse ± | Wärme ± | Wasser ± |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 30 | 64 | 44 | 64 | 64 |
| 16 m/s² | 41 | 64 | 43 | 64 | 63 |

Jede Zeile enthält 64 Anflüge. Die erste Zahl zählt Anflüge mit **demselben strikten Vorzeichen** der Reserveänderung C − A bei allen Versätzen. Die übrigen Spalten zählen für C − B je Größe die Fälle, in denen beide Vorzeichen auftraten. Beträge bis 10⁻¹⁰ in J/kg oder mg/kg blieben unberücksichtigt. Bei 32 Versätzen lag die erste Zahl bei 31 bzw. 43. Das feinere Raster nutzt `FineCount=128`. Zwischen den Messpunkten bleibt die Richtung offen. In 14 von 128 Anflügen hatten Einzelmessung und Mittelwert über 128 Versätze bei der gesamten Reservekorrektur entgegengesetzte Vorzeichen.

[Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) passten die Bewegung von Zehen und Krallen beim Kontakt an die Oberfläche an. [Synapsenversuche](https://pubmed.ncbi.nlm.nih.gov/26126824/) untersuchten den ATP-Bedarf beim Recycling von Vesikeln. [Messungen an Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) erfassen die tägliche Trinkmenge. Millisekundentakt und Energiekosten sind Modellannahmen. Diese getrennte Rechnung kann weder eine konkrete Landung erklären noch den Griff steuern.

## Nach der letzten Freisetzung

Der **Zeitpunkt** des Energieverbrauchs an einer Synapse verändert die geschätzte Mindestreserve für dieselbe Landung. In Paar 10 sank sie nach Korrektur beider Geschwindigkeiten um 111 µJ/kg, wenn der Aufwand für die Freisetzung sofort anfiel. Verteilten wir ihn über die Erholung der Nervenendigungen, stieg sie um 90 µJ/kg. Als wir beide Anflüge um eine Viertelmillisekunde verschoben, verschwand die Umkehr.

![Änderung der Mindestreserve nach Korrektur beider Geschwindigkeiten. Der Anteil während der Erholung steigt von 0 auf 100 Prozent. In den Beispielen 10 und 42 wechselt die Differenz von negativ zu positiv.](terminal-cost.svg)

**[Wann der Aufwand anfällt](src/ContactTrace.cs)**

Zwei Druckstellen und zwei Bahnen für Scherkräfte liefern 24 Endigungen. Jede [Endigung](src/ShearTrace.cs) erholt sich abhängig von ihren eigenen früheren Impulsen. Pro Millisekunde ergibt sich die wieder aufgefüllte Menge aus dem anfänglichen Fehlbestand plus neuer Freisetzung abzüglich des abschließenden Fehlbestands. Das Modell kann jetzt einen Anteil des Energieaufwands dieser Auffüllung zuordnen. Ein neuer Impuls kann die spätere Erholung beschleunigen. Die bereits vergangene Zeit im selben Intervall bleibt davon unberührt.

Nach 250 ms unterscheiden wir zwischen noch ausstehender Arbeit an den Endigungen und bereits verbrauchter Energie aus der Reserve des Fußes. Nur die bereits verbrauchte Energie hat zur Wärme beigetragen. Die [Körperbilanz](src/HeatWaterBalance.cs) erfasst gemeinsam Sauerstoffverbrauch, gespeicherte Wärme und verzögerte Verdunstung. Bei 4 m/s² standen im Mittel noch 0,713 mJ/kg aus, wenn der gesamte Aufwand für die Freisetzung während der Erholung anfiel. Nach Einrechnung dieser Arbeit, der Wiederauffüllung der Reserve und der Verdunstung stimmten die drei Bilanzen über alle Zeitpläne bis auf 10⁻¹⁰ in J/kg und mg/kg überein.

**[Wie oft das Vorzeichen wechselte](tests/ContactRefillStudy.cs)**

Wir wiederholten den [Vergleich am bewegten Ast](#zwei-geschwindigkeiten-beim-ersten-kontakt) für je 512 Paare aus Prognose und korrigiertem Anflug. Die Impulse, Freisetzungsmengen und mechanischen Wärmebeiträge jedes Anflugs blieben gleich. Die Tabelle zählt, wie oft sich die Wirkung der Korrektur gegenüber der sofortigen Anrechnung umkehrte. Beide Beträge mussten 10⁻¹⁰ in J/kg oder mg/kg überschreiten. Die Grafik zeigt pro Serie die stärkste Umkehr der Mindestreserve, gemessen am kleineren der beiden absoluten Beträge.

| Beschleunigung | Anteil während der Erholung | Mindestreserve | Stoffwechselenergie | Gespeicherte Wärme | Wasserbilanz |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 50 % | 12 | 29 | 12 | 47 |
| 4 m/s² | 100 % | 17 | 62 | 15 | 101 |
| 16 m/s² | 50 % | 5 | 32 | 1 | 81 |
| 16 m/s² | 100 % | 12 | 63 | 4 | 165 |

Bei vollständiger Verlagerung traten 27 der 29 Umkehrungen der Mindestreserve auch bei 64 statt 256 räumlichen Messpunkten je Stelle auf. **Keine** blieb bei allen vier Zeitverschiebungen (0, 0,25, 0,50 und 0,75 ms) in derselben Richtung erhalten. Der Abtastzeitpunkt beeinflusst den Vergleich. Eine [unabhängige Berechnung](tests/ContactRefillChecks.cs) aus den Ankunftszeiten prüfte 16.000 Schritte pro Zeitplan.

[Messungen an Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) erfassen die tägliche Trinkmenge. [Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) liefern Vergleichsdaten zum Kontakt mit dem Ast. An [Hippocampusneuronen](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) wurde der Energiebedarf beim Vesikelrecycling untersucht, an [Kleinhirnsynapsen](https://www.jneurosci.org/content/jneuro/18/16/6147.full.pdf) die Erholung der Signalübertragung. Die Kopplung beider Vorgänge ist eine Modellannahme. Zeitverlauf und Energieanteile im Fuß eines Graupapageis sind unbekannt. Die getrennte Rechnung lässt Flug, Griff und Verhalten unverändert.

## Zwei Geschwindigkeiten beim ersten Kontakt

Nach 250 ms ergab die Summe zweier einzeln berechneter Geschwindigkeitsänderungen **791 µJ/kg mehr** gespeicherte Wärme. Bei gemeinsamer Aktualisierung waren es **838 µJ/kg weniger**. Das war bei 4 m/s² die stärkste Umkehr, gemessen am kleineren Betrag der beiden Änderungen. Sie blieb bei allen vier zeitlichen Verschiebungen erhalten.

![Beispiel 313. Die einzelnen Änderungen betragen −59,14 und +850,20 µJ/kg. Zusammen ergeben sie −837,91.](entry-heat.svg)

**[Vier Varianten desselben Anflugs](tests/DrivenSlipStudy.cs)**

Zunächst berechneten wir den Kontakt mit einem runden Ast bei konstanter Geschwindigkeit. Dann beschleunigten wir den Ast und kehrten die Beschleunigung nach 3 ms um. Aus der neuen Berechnung übernahmen wir die Relativgeschwindigkeit senkrecht zur Oberfläche (N), entlang der Oberfläche (T) oder beide zusammen (N, T). Bezugspunkt war jedes Mal die ursprüngliche Prognose. N + T addiert die beiden einzeln ermittelten Änderungen. Kontaktzeit, Holzstelle und bisherige sensorische Verstärkung bleiben gleich. Nach dem Kontakt bewegt sich der Ast frei.

**[Woher der Unterschied kommt](tests/ImpactHeatStudy.cs)**

In Beispiel 313 ergab die Summe selbst nach dem Auffüllen der Reserven und der verzögerten Verdunstung +686 µJ/kg, die gemeinsame Rechnung −738 µJ/kg. Die Druckbahnen verbrauchten 2,279 mJ/kg weniger Stoffwechselenergie als aus den Einzeländerungen berechnet. Das erklärt bei den angenommenen Kosten die Abweichung der gespeicherten Wärme und das Plus von 142,4 ng/kg in der Wasserbilanz. Zugbahnen und Gleiten trugen hier nichts zur Abweichung bei. Die Wärme aus dem senkrechten Aufprall hängt nur von N ab und fällt beim Vergleich heraus.

| Beschleunigung | Gegenläufige Vorzeichen nach 250 ms | Gleiche Umkehr bei beiden Auflösungen | Gleiche Umkehr bei allen vier Zeitlagen | Gegenläufig nach Auffüllen und Verdunstung |
|---|---:|---:|---:|---:|
| 4 m/s² | 25 / 512 | 21 | 3 | 21 / 512 |
| 16 m/s² | 43 / 512 | 39 | 16 | 41 / 512 |

Die Hauptrechnung verwendet 256 Abtastpunkte je Druckstelle. Ein Vergleich nutzte 64 Punkte. In einem weiteren verschoben wir bei 256 Punkten alle vier Varianten gemeinsam um 0, 0,25, 0,5 und 0,75 ms. Die meisten Umkehrungen hingen vom Zeitpunkt ab. Die letzte Spalte zählt unabhängig davon alle 512 Fälle neu aus.

**[Energie am Fuß](src/ContactTrace.cs)**

Der optionale Wärmeeintrag erfasst die irreversible Verformungsarbeit bis zur aktuellen Millisekunde. Beim Rückfedern wird elastische Energie frei. Dem Fuß ordneten wir jeweils ein Viertel der Verluste durch Aufprall und Gleiten zu. Gegenüber der Rechnung mit Signalen und Gleiten allein änderte die Aufprallwärme das Vorzeichen der gemeinsamen Änderung in 85 bzw. 50 Fällen. Sie löste weder weitere Impulse noch zusätzliche Verdunstung aus. Eine [Gegenrechnung](tests/ImpactHeatChecks.cs) aus der relativen Bewegungsenergie wich an 32.000 Zeitgrenzen um weniger als 3 × 10⁻¹⁷ J/kg ab. Darunter waren 43 während der Kompression abgeschnittene Kontakte.

[Messungen an Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) betreffen die tägliche Wasseraufnahme. [Landungen von Sperlingspapageien](https://elifesciences.org/articles/46415) liefern Hinweise zur Reibung. [Zwei australische Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) bieten Vergleichsdaten zur Verdunstung. Wärmeanteile und Signalkosten sind Modellannahmen. Die isolierten Rechnungen können keine Störung der laufenden Landung erklären. Flug- und Greifentscheidungen blieben unverändert.

## Wärme beim Gleiten einer Zehe

Bei zwei Landungen kann das Fußmodell in jeder Millisekunde gleich viele Nervenimpulse zählen und die Wärmebilanz des ganzen Körpers kann dennoch unterschiedlich ausfallen. In **181 von 512 Paaren** bei 4 m/s² stimmten die Summen der ausgesandten und angekommenen Impulse, der Relaisimpulse und der Freisetzungsgewichte in jedem Schritt überein. Die Wärmebilanz unterschied sich, wenn ein Viertel der Gleitverluste in den Fuß gelangte.

![Paar 14. Waagerecht steht der Anteil der Gleitverluste, der in den Fuß gelangt. Senkrecht steht die Änderung der gespeicherten Wärme. Der Nulldurchgang liegt bei rund 13,30 %.](sliding-heat.svg)

**Paar 14.** Nach 250 ms ergab die aktualisierte Annäherung allein durch die Signalverarbeitung 28,95 µJ/kg weniger gespeicherte Wärme. Die Wasserbilanz war um 14,48 ng/kg niedriger. Die insgesamt zugeführte Stoffwechselenergie war gleich. Ein Viertel des zusätzlichen Reibungsverlusts brachte 54,44 µJ/kg hinzu. Die Differenz stieg damit auf **+25,49 µJ/kg**. Die Wasserdifferenz blieb gleich. Für die Abbildung wählten wir die Umkehrung, bei der der kleinere der beiden Beträge am größten war. Der Nulldurchgang gilt für dieses Paar.

**[Was beim Kontakt geschieht](src/DrivenSlip.cs)**

Für jede Gleitrichtung integrieren wir Reibungskraft mal relative Gleitgeschwindigkeit. Haftreibung kann die Nervenendigungen reizen, ohne Gleitwärme zu erzeugen. [Die Kontaktrechnung](src/ContactTrace.cs) zieht die einströmende Wärme im Millisekundentakt der sensorischen Reserve vom trockenen Wärmeverlust ab. Nur die bereits verstrichene Kontaktzeit zählt. Die Wärmezufuhr allein verändert weder Sauerstoffbedarf noch Wasserverlust oder Impulsfolge. Verluste beim senkrechten Aufprall bleiben separat.

**[Eine Änderung der Eintrittsgeschwindigkeit](tests/SlidingHeatStudy.cs)**

Wir ersetzten nur die vorhergesagte tangentiale Geschwindigkeit durch den Wert für einen [beschleunigten runden Ast](tests/DrivenSlipStudy.cs). Bewegung senkrecht zur Oberfläche, Kontaktzeit, Holzstelle und zuvor gelernte Verstärkung blieben gleich. Nach dem Aufsetzen bewegte sich der Ast frei. Die Tabelle zählt Vorzeichenwechsel der Wärmedifferenz nach 250 ms gegenüber der Rechnung ohne Wärmeübertragung. Wir nutzten 256 Punkte pro Druckmessstelle. Die letzte Spalte verlangt dieselbe Umkehrung auch bei 64 Punkten.

| Beschleunigung beim Anflug | 10 % Übertragung | 25 % | 50 % | 100 % | 25 % bei beiden Auflösungen |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 12 / 512 | 20 | 29 | 37 | 18 |
| 16 m/s² | 20 / 512 | 25 | 31 | 42 | 25 |

Der Anteil ist unbekannt. Für 25 % berechneten wir beide Bilanzen erneut. Die übrigen Anteile folgen aus dem linearen Beitrag der Gleitwärme. Bei 4 m/s² erreichten nur 7 der 20 Umkehrungen auf beiden Seiten mindestens 10 µJ/kg. Nur 4 behielten dieselben entgegengesetzten Vorzeichen nach Einrechnung der ausstehenden Auffüllung und Verdunstung. [Mechanische Arbeit und Wärmeverlauf](tests/SlidingHeatChecks.cs) stimmten in 24.000 Zeitschritten mit unabhängigen Summen überein, darunter 30 nur teilweise erfasste Gleitvorgänge.

[Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) gaben den Anstoß zur Reibungsfrage. [Daten von Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) betreffen die tägliche Wasseraufnahme. Bei [zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurde die Verdunstungskühlung bei Hitze untersucht. Keine dieser Arbeiten liefert den Wärmeanteil im Fuß oder die Signalkosten für Jako. Der getrennte Vergleich schätzt Energie pro Körpermasse. Er liefert weder eine Temperatur noch einen Flugbefehl.

## Zwei Sinne und eine gemeinsame Reserve

Wenn die Zehe ruht und der Zug am Ast anhält, kann die benötigte Anfangsreserve im Modell steigen oder fallen. Bei **58 von 459 Haltephasen** kehrte sich die Richtung der Änderung um, sobald in beiden Varianten dieselben Drucksignale hinzukamen. Bei 44 dieser Umkehrungen betrugen **beide** Änderungen mindestens 0,01 mJ/kg. Diese Schwelle dient der Einordnung der Größenordnung.

![Die Scherbahnen allein ergeben eine Abnahme, mit den Druckbahnen ergibt sich eine Zunahme.](contact-reserve.svg)

Bei Paar 384 und 4 m/s² sank der Bedarf für die Scherbahnen allein (T) von 2,617 auf 2,403 mJ/kg. Mit den Druckbahnen (P + T) stieg er von 8,683 auf 9,192 mJ/kg. Zur Veranschaulichung wählten wir die Umkehr, bei der die kleinere der beiden Änderungen am größten war.

**[Was das Modell zusammenführt](src/ContactTrace.cs)**

Zwei Stellen reagieren auf Änderungen des Druckkontrasts. Zwei weitere Bahnen reagieren auf die tangentiale Dehnung und deren Änderungsrate. Die 24 simulierten Nervenendigungen behalten jeweils einen eigenen Membranzustand, eine Leitungsverzögerung und einen Freisetzungsverlauf. Jede Millisekunde summiert das Modell die Kosten für ausgesandte und eintreffende Impulse, Transmitterfreisetzung und Relaisimpulse. Dann prüft es den Vorrat. Frühere Aktivität kann die Leistung zum Nachfüllen erhöhen. Im laufenden Schritt lässt sich nur ein früheres Defizit ausgleichen. Jakos Flug und Griff bleiben davon unabhängig.

**[Zwei Vergleiche](tests/ContactSupplyStudy.cs)**

Im ersten ändern sich nur die normale und tangentiale Auftreffgeschwindigkeit am bewegten Ast. Kontaktzeit, Holzstelle und das Gesetz der anschließenden freien Bewegung bleiben gleich. Wir vergleichen die Druckbahnen allein mit allen vier Bahnen. Im zweiten bleiben Druckverlauf und Gleitstrecke identisch. Der Zug endet zu Beginn oder am Ende der Haltephase. Hier vergleichen wir die beiden Scherbahnen allein mit allen vier Bahnen. Gezählt werden entgegengesetzte Vorzeichen der Änderung des benötigten Anfangsvorrats.

| Vergleich | Beschleunigung im Anflug | Gegenläufig bei 256 Punkten je Stelle | Gleiche Umkehr bei 64 und 256 | Beide Änderungen ≥ 0,01 mJ/kg bei 256 |
|---|---:|---:|---:|---:|
| Auftreffgeschwindigkeit | 4 m/s² | 21 / 512 | 19 | 13 |
| Halten | 4 m/s² | 58 / 459 | 58 | 44 |
| Auftreffgeschwindigkeit | 16 m/s² | 31 / 512 | 29 | 25 |
| Halten | 16 m/s² | 26 / 393 | 26 | 21 |

**Der Zeitpunkt zählt.** Bei durchgehend voller Leistung zum Nachfüllen gab es 2 Umkehrungen in 459 Haltephasen bei 4 m/s² und 16 in 393 bei 16 m/s². Bei 64 Punkten je Stelle traten eine der beiden und alle 16 erneut auf. Das aktivitätsabhängige Modell startet mit 25 % der maximalen Leistung und einer Zeitkonstante von 32 ms. Bei 4 m/s² unterschieden sich nach 250 ms die beiden Schätzungen für die Wirkung des Zugs im Mittel um 0,0914 mJ/kg Energiezufuhr, 0,0208 mJ/kg gespeicherte Wärme und 10,41 ng/kg Wasser, jeweils als Betrag. Nach vollständigem Auffüllen und Verdunsten ergaben beide Verfahren dieselbe **Differenz** zwischen den Haltephasen. Wenn die Druckbahnen feuerten, war der Gesamtaufwand für alle vier Bahnen dennoch höher.

[Unabhängige Summen](tests/ContactSupplyChecks.cs) prüften 16.000 Millisekunden. In 65 fielen Kosten in beiden Gruppen an. In 16 Durchläufen waren am Ende noch Impulse unterwegs. [Landungen von Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) lieferten Anhaltspunkte für die Kontaktgeometrie. [An Nervenendigungen von Mäusen](https://pmc.ncbi.nlm.nih.gov/articles/PMC12415541/) änderte sich der ATP-Gehalt mit der Aktivität. [Messwerte von Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) betreffen die tägliche Trinkmenge, [Daten zweier australischer Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) die Kühlung des ganzen Körpers. Die gemeinsame Reserve, Verstärkung, Kosten und Zeitskalen sind Modellannahmen.

## Haftkraft ohne Gleiten

Die Zehe kam in zwei Simulationen auf derselben Stelle des Asts zum Halt. Die Druckverteilung lieferte dasselbe Signal. Die auf Gewebedehnung empfindlichen Nervenendigungen sendeten in einem Fall dennoch **drei zusätzliche Impulse**. Der letzte traf 8 ms nach dem Kontaktende ein.

![Beide Zehen gleiten 0,315 mm. Nur B überträgt während der Haftung weiterhin 3 N/kg Tangentialkraft. Die Impulse der Dehnungsbahn treffen nach 16, 20 und 28 ms ein.](hold-shear.svg)

**[Ein Beispielpaar](tests/HoldWaveStudy.cs).** In A endet der äußere Zug nach 7,88 ms, sobald die Zehe aufhört zu gleiten. In B bleibt er bis 17,50 ms bestehen. Bis dahin reicht die Haftreibung aus. Beide Kontakte enden nach 20 ms. Die beiden Impulse der getrennten Bahn für die Dehnungsrate treffen in beiden Fällen nach 10 ms ein. Weiß markiert gleiche Kräfte. Die Pfeile zeigen nur die Ankünfte aus der Dehnungsbahn.

**[Wie die Kraft die Nervenendigungen erreicht](src/ShearWave.cs).** Beim Gleiten folgt die Tangentialkraft der Normalkraft mit dem Vorzeichen der Gleitbewegung. Beim Haften gleicht sie die äußere Beschleunigung unter Berücksichtigung von Verschiebung und Drehung aus. [Beide Abschaltzeitpunkte](src/DrivenSlip.cs) ergeben denselben Gleitweg und Reibungsverlust. Wir integrieren beide Richtungen der Gewebereaktion innerhalb jeder Millisekunde. Die Nervenendigungen erhalten weder die Geschwindigkeit noch die Zeitpunkte der Übergänge.

**[Dieselben Anflüge erneut berechnet](tests/DrivenSlipStudy.cs).** Die Tabelle zählt Kontakte, bei denen andere Impulse eintrafen oder sich ihre Ankunftszeit änderte. Wir verschoben die Abtastung um 0, 0,25, 0,5 und 0,75 ms. Die Spalten beziehen sich auf dieselben simulierten Kontakte. Die letzte Spalte vergleicht B mit weiter anhaltendem Zug, um das [späte Rutschen](#wenn-der-ast-weiter-beschleunigt) getrennt zu erfassen.

| Beschleunigung beim Anflug | Haftphasen | A und B bei ursprünglicher Abtastung verschieden | Bei allen vier Abtastungen verschieden | Spätes Rutschen bei allen vier Abtastungen erkennbar |
|---|---:|---:|---:|---:|
| 4 m/s² | 459 | 163 | 145 | 1 |
| 16 m/s² | 393 | 297 | 287 | 90 |

Bei 4 m/s² unterschieden sich die Ankünfte in 680 von 1.836 Wiederholungen. Nur in 96 Fällen änderten sich die Impulse der Relaiszellen. Nach Auffüllen der Reserven und Verdunstung betrugen die mittleren absoluten Unterschiede über alle Wiederholungen 0,146 mJ/kg Energiezufuhr, 0,091 mJ/kg gespeicherte Wärme und 9,12 ng/kg Wasser. Die beiden Bahnen für Tangentialkraft werden getrennt vom Druckversuch abgerechnet.

[Eine unabhängige Rechnung aus der Impulsänderung](tests/HoldWaveChecks.cs) ergab bei 768 Membranvergleichen Abweichungen unter 6 × 10⁻⁸ im normierten Eingang. [Landungen von Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) gaben den Anstoß zur Reibungsfrage. [Messungen an menschlichen Fingerkuppen](https://pmc.ncbi.nlm.nih.gov/articles/PMC6763843/) liefern Vergleichsdaten zur Richtungsempfindlichkeit. [Messungen an Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) betreffen die tägliche Wasseraufnahme. Verstärkung, Verzögerungen und Kosten sind Annahmen. Die Rechnung läuft getrennt von Flug und Griffsteuerung.

## Wenn der Ast weiter beschleunigt

Die Zehe kam auf dem Ast zum Halt und rutschte beim Nachlassen der Normalkraft erneut. **In 459 simulierten Kontakten änderte diese letzte Bewegung keine einzige Impulsankunft.** Wirkte der Antrieb hingegen ab der ersten Berührung weiter, änderten sich die Ankünfte in 435 von 512 Vergleichen. Der Zeitpunkt der Beschleunigung spielt also eine Rolle.

**[Nach der ersten Berührung](src/DrivenSlip.cs).** In der [Geometrie des runden Asts](src/RoundEntry.cs) kehrt sich die Beschleunigung des Mittelpunkts nach 3 ms um. Ab dem Kontakt vergleichen wir einen frei beweglichen Ast mit einem, an dem die äußere Kraft entlang der Tangente weiterzieht. Geschwindigkeit, Kontaktstelle und Drehung stimmen anfangs überein, der Verlauf der Normalkraft bleibt gleich. Die Reibungsgrenze ist das Produkt aus Reibungskoeffizient und Normalkraft. Bei Relativgeschwindigkeit null haftet die Zehe, solange diese Kraft für die aufgeprägte Beschleunigung ausreicht. Die [Druckberechnung](src/SurfaceBands.cs) verfolgt jeden Wegabschnitt, auch den Rückweg über denselben Holzstreifen. Die Tangentialebene bleibt fest. Aktives Beugen der Zehen ist ausgeklammert.

**[Zwei Vergleiche](tests/DrivenSlipStudy.cs).** Jede Zeile umfasst 512 Anflüge mit 256 Punkten je Druckstelle. Die zuvor gelernte Verstärkung der Relaiszellen bleibt innerhalb eines Paars gleich. Die erste Spalte gibt den Betrag der Beschleunigung vor der Projektion auf die Tangente an. Die nächsten drei vergleichen anhaltenden Antrieb und freie Bewegung. Für die letzte Spalte schalten wir den Antrieb erst zu Beginn der Haftung ab, um das späte Rutschen zu isolieren.

| Beschleunigung | Andere Impulsankünfte | Vorzeichenwechsel im zeitlichen Relaissignal | Mittlere absolute Änderung der Energiezufuhr für Signale | Andere Ankünfte durch spätes Rutschen |
|---|---:|---:|---:|---:|
| 4 m/s² | 435 | 79 | 1,436 mJ/kg | 0 von 459 |
| 16 m/s² | 483 | 90 | 2,361 mJ/kg | 3 von 393 |

Der späte Gleitweg betrug bei 4 m/s² im Mittel 0,127 µm und bei 16 m/s² 6,35 µm. Nur zwei der drei geänderten Ankunftsfolgen änderten sich auch bei 64 Punkten je Stelle. Das späte Rutschen allein kehrte bei keiner Auflösung das Vorzeichen des Relaissignals um. Im Vergleich ab der ersten Berührung bei 4 m/s² betrugen die mittleren absoluten Unterschiede nach Auffüllen der Reserven und Verdunstung 0,898 mJ/kg gespeicherte Wärme und 89,8 ng/kg Wasser. Diese Größen folgen aus den angenommenen Signalkosten. Reibungsverluste zählen getrennt.

[Eine unabhängige Rechnung](tests/DrivenSlipChecks.cs) verwendete 32.768 Zeitschritte je Kontakt. Bei 256 Kontakten blieb die größte gemessene Ortsabweichung unter 8 × 10⁻¹² m. Das prüft die Rechnung. [Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) passten Zehen und Krallen der Landefläche an. [Daten zu Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) betreffen die tägliche Wasseraufnahme. Beide Studien lassen die hier eingesetzten Beschleunigungen, Reizschwellen und Kosten offen. Die Rechnung läuft getrennt von Flug und Griffsteuerung.

## Wenn der zweite Fuß aufsetzt

Wir verschoben die gesamte Signalfolge des zweiten Fußes um drei Millisekunden. Impulse, Freisetzung und nachgeschaltete Signale blieben gleich. Trotzdem **sank die größere der beiden erforderlichen Anfangsreserven in 130 Paaren, stieg in 54 und blieb in 72 gleich**. Bei getrennter Versorgung blieben beide Reserven in allen 256 Paaren unverändert.

**[Wie sich die Leistung verteilt](src/RefillPower.cs).** Jeder Fuß hat im Modell einen eigenen Energiespeicher. Die verfügbare Ladeleistung wird anfangs gleich aufgeteilt. Jede Millisekunde reserviert jeder Fuß bei seinem aktuellen Aktivitätsgrad so viel Kapazität für sein bestehendes Defizit, wie sein Anteil zulässt. Die Hälfte der freien Kapazität steht dem anderen Fuß zur Verfügung, der sie nach seinem eigenen Aktivitätsgrad nutzt. Für beide gilt derselbe Anfangszustand des Zeitschritts. Ein neuer Impuls kann die verfügbare Leistung frühestens im nächsten Schritt erhöhen.

**[Gleitkontakte](tests/TwoFootSupplyStudy.cs).** Zwei unabhängige lokale Lasten wirken auf bewegte runde Äste. Die aus früheren Kontakten gelernte Verstärkung blieb konstant. Die Tabelle vergleicht jeden Versatz mit gleichzeitigem Kontakt bei 64 räumlichen Messpunkten je Stelle. Die ersten drei Zahlen betreffen die größere Reserve. Die letzten drei Spalten zeigen mittlere Differenzen nach 250 ms.

| Versatz | Kleiner | Gleich | Größer | Zufuhr (mJ/kg) | Gespeicherte Wärme (mJ/kg) | Wasser (ng/kg) |
|---|---:|---:|---:|---:|---:|---:|
| 1 ms | 119 | 83 | 54 | −0,0346 | +0,0096 | +4,78 |
| 3 ms | 130 | 72 | 54 | −0,0811 | +0,0243 | +12,17 |
| 6 ms | 131 | 71 | 54 | −0,1371 | +0,0440 | +21,98 |
| 17 ms | 133 | 69 | 54 | −0,2818 | +0,1087 | +54,33 |
| 41 ms | 185 | 48 | 23 | −0,6701 | +0,2606 | +130,30 |

Bei 3 ms fehlte am Ende noch Energie in 205 Paaren. Mit dem späteren Nachladen verzögerte sich auch die Verdunstung. So blieben am Stichtag mehr Wärme und Wasser im Modell. Bei diesen Koeffizienten entspricht die Differenz in J/kg dem Doppelten der Differenz in mg/kg. Nach vollständigem Nachladen und Verdunsten verschwinden beide Differenzen. Bei 256 räumlichen Messpunkten blieben die drei Anzahlen für 3 ms gleich, obwohl zwei einzelne Paare die Kategorie wechselten.

**Ein zweiter Vergleich.** Ausgehend von der Prognose mit 3 ms Versatz änderten wir während des Anflugs die Geschwindigkeit des zweiten Astes. Die Signale des ersten Fußes blieben gleich. Seine erforderliche Reserve änderte sich bei gemeinsamer Versorgung in 41 von 256 Paaren, bei getrennter in keinem. Die Aktualisierung der Geschwindigkeiten allein ergab 13 Änderungen, die des Kontaktzeitpunkts 26 und die der Holzstelle 23. Die Effekte überschneiden sich. Eine [unabhängige Rechnung](tests/TwoFootSupplyChecks.cs) prüfte 12.000 Schritte und 816 Prognosen zur Dauer des Nachladens beider Füße ohne weitere Signale.

[Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) setzten die Füße im Abstand weniger Millisekunden auf. [Bei Mäusen](https://pmc.ncbi.nlm.nih.gov/articles/PMC12415541/) wurde ATP während der Aktivität an Nervenendigungen gemessen. [Daten von Graupapageien](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) betreffen die tägliche Trinkmenge, [Daten zweier australischer Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) die Verdunstung des ganzen Körpers. Zeitabstände, Aufteilung und Kosten sind Modellannahmen. Diese [separate Rechnung](src/ShearTrace.cs) lässt Jakos Landung und Griff unverändert.

## Wo die Zehe den Ast berührt

Der Fuß glitt gleich weit in dieselbe Richtung. Nur die Stelle auf dem Holz, die zu Beginn unter der Zehe lag, änderte sich. Bei **43 von 512** simulierten Kontakten kehrte sich das [Signal für die Reihenfolge der Nervenimpulse](src/RelayOrder.cs) um. Bei der Aktualisierung einer Landeprognose lohnt es sich also, auch die Kontaktstelle zu bestimmen. Eine Umkehr des Signals allein belegt keinen Richtungswechsel des Fußes.

**[Erster Kontakt](src/RoundEntry.cs).** Im Querschnitt eines runden Astes bewegt sich die Zehe mit konstanter Geschwindigkeit. Die Beschleunigung der Astmitte wechselt nach 3 ms ihr Vorzeichen. Durch die Drehung bewegt sich die Oberfläche relativ zur Mitte mit +0,06 oder −0,06 m/s. Wir teilen die 10 ms der Annäherung an den Extremstellen des Abstands auf und suchen den ersten Eintritt. So erkennen wir einen Kontakt auch zwischen zwei Messungen außerhalb des Astes. Wir zerlegen die Relativgeschwindigkeit in Normal- und Tangentialrichtung. Die Verschiebung auf dem Material ergibt sich aus dem Radius mal Winkeländerung abzüglich des Drehwegs. Das [Stoßmodell](src/ObliqueContact.cs) verwendet danach die Tangentialebene beim ersten Kontakt. Weitere Krümmung und aktives Greifen bleiben unberücksichtigt.

**[Abweichung von der Prognose](tests/RoundEntryStudy.cs).** Die Prognose setzte eine konstante Geschwindigkeit der Astmitte voraus. Den aktualisierten Stoß berechneten wir einmal mit der vorhergesagten und einmal mit der aktualisierten Stelle auf dem Holz. Zeitpunkt, Geschwindigkeiten und Kräfte waren gleich. Das Muster wiederholt sich 64 Mal am Umfang, alle 1,35 mm. Zwei Druckstellen im Abstand von 0,25 mm speisen zwölf simulierte Nervenenden. Die [Verstärkung der Weiterleitung](tests/SiteGainStudy.cs) stammte aus früheren Kontakten und blieb innerhalb jedes Vergleichs konstant.

| Betrag der Beschleunigung | Mittlere absolute Zeitabweichung | Mittlere absolute Ortsabweichung | Anderes Ankunftsmuster | Anderes Reihenfolgesignal | Vorzeichen umgekehrt |
|---|---:|---:|---:|---:|---:|
| 0,4 m/s² | 9,16 μs | 2,49 μm | 170 | 17 | 9 |
| 4 m/s² | 91,63 μs | 24,90 μm | 420 | 113 | 43 |

Jede Zeile umfasst 512 Paare mit 256 räumlichen Abtastpunkten je Druckstelle. Bei 4 m/s² betrug die mittlere absolute Geschwindigkeitsänderung in Normalrichtung 2,14 mm/s und in Tangentialrichtung 2,29 mm/s. Die Zeitabweichung vergleicht die beiden Bahnen. Die letzten drei Spalten isolieren den Einfluss des Ortes auf dem Holz. Auch das Auftauchen oder Verschwinden eines Signals zählt als Änderung. Bei 4 m/s² verdeckte die alte Stelle 76 Abweichungen von der Prognose, erzeugte 23 und ergab in 14 Fällen einen dritten Wert.

Bei 64 Punkten und 4 m/s² änderten wir auch jede Größe einzeln gegenüber der ursprünglichen Prognose. Allein durch die Geschwindigkeiten änderten sich 89 Reihenfolgesignale, durch den Zeitpunkt 30 und durch den Ort auf dem Holz 115. Zusammen änderten sie 151 Signale. Die Effekte überschneiden sich.

**[Auflösung](src/SurfaceBands.cs).** In der zweiten Zeile ergaben 8, 64 und 256 Abtastpunkte je Druckstelle 123, 118 und 113 Änderungen. Bei **allen 43 Umkehrungen** mit 256 Punkten stimmten beide Vorzeichen schon bei 64 Punkten überein. In der ersten Zeile galt das für 7 von 9. [Unabhängige Rechnungen](tests/RoundEntryChecks.cs) rekonstruierten 4.096 bekannte Kontakte und bestätigten den stetigen Übergang der Relativgeschwindigkeit zum Gleiten.

**[Energie der Signale](src/RefillPower.cs).** In der zweiten Zeile unterschied sich der nötige Anfangsvorrat bei 318 Paaren um mindestens 0,1 mJ/kg. Nach Auffüllen und Verdunstung betrugen die mittleren absoluten Unterschiede 0,809 mJ/kg bei der Energiezufuhr, 0,506 mJ/kg bei der gespeicherten Wärme und 50,55 ng/kg beim Wasser. Alle drei Werte folgen aus denselben Modellkoeffizienten. Die mechanischen Verluste waren innerhalb jedes Paares gleich.

[Aufnahmen von Rosenköpfchen auf einer schwingenden Stange](https://pubmed.ncbi.nlm.nih.gov/40260591/) und [Blaugenick-Sperlingspapageien auf unterschiedlichen Oberflächen](https://elifesciences.org/articles/46415) motivieren die getrennte Betrachtung von Anflug und Kontakt. [Alex’ Transferaufgaben](https://pubmed.ncbi.nlm.nih.gov/1935007/) regten uns an, frühere Erfahrung auf neue Beispiele anzuwenden. Muster, Beschleunigungen und Nervensignale sind Modellannahmen ohne Kalibrierung an Graupapageien. Die synthetischen Bahnen bleiben von der Flugsteuerung getrennt.

## Wann sich die Reserve im Fuß wieder füllt

Bei gleicher mittlerer Leistung kann ein Fuß unterschiedlich große Energiereserven brauchen. In [1.534 von 1.536 Vergleichen](tests/RefillPowerStudy.cs) genügte ein kleinerer Anfangsvorrat, wenn die Leistung der bisherigen Nervenaktivität mit einer Zeitkonstante von 32 ms folgte, als bei einem konstanten Angebot mit demselben Mittelwert. In **allen 1.536 Fällen** brauchte die Reaktion im nächsten Schritt weniger Vorrat als die Variante mit 32 ms.

Für jeden Anflugabstand wiederholten wir [512 Paare gleitender Kontakte](tests/RecontactChecks.cs) an einem simulierten beweglichen Ast. Zwei Stellen eines Fußes teilten sich einen Vorrat. Für jedes Paar blieben die Impulse und Freisetzungsmengen in allen Rechnungen gleich. Die Tabelle zeigt den mittleren erforderlichen Mindestvorrat zu Beginn in mJ/kg. Die letzte Spalte zählt die Fälle mit einem Restdefizit nach 250 ms.

| Abstand | Stets volle Leistung | Nächster Schritt | Reaktion mit 32 ms | Konstant beim Mittel des 32-ms-Angebots | Restdefizit bei nächstem Schritt / 32 ms |
|---|---:|---:|---:|---:|---:|
| 32 ms | 4,510 | 7,342 | 10,011 | 11,580 | 58 / 58 |
| 64 ms | 3,633 | 5,011 | 6,861 | 8,056 | 41 / 45 |
| 128 ms | 3,597 | 4,156 | 5,789 | 6,096 | 187 / 214 |

**[Schritte von einer Millisekunde](src/RefillPower.cs).** Jede Entnahme braucht vorhandenen Vorrat. Nur ein früheres Defizit kann ausgeglichen werden. Die Leistung beginnt bei 25 %. Ab einer Entnahme von 0,275 mJ/kg liegt der Zielwert bei 100 %, darunter steigt er anteilig. Die Anpassung für den nächsten Schritt erfolgt sofort oder mit einer Zeitkonstante von 32 ms. Nur die genutzte Leistung geht in die Energiebilanz ein. Der konstante Vergleich benötigt alle 250 ms. [Unabhängige Summen](tests/RefillPowerChecks.cs) prüften 10.500 Schritte und 672 Schätzungen der Zeit bis zum vollen Vorrat ohne weitere Entnahmen.

**Eine Änderung nach der Prognose.** Bei 32 ms Anflugabstand und 32 ms Zeitkonstante veränderte ein geänderter zweiter Anflug den Mindestvorrat in 31 von 512 Paaren um mindestens 0,1 mJ/kg. Bei getrennter Auswertung erreichte in zwölf dieser Fälle nur die Geschwindigkeit diese Schwelle, in zwölf weiteren nur der Zeitpunkt. Dreimal genügte jede Änderung für sich, viermal erst die Kombination. In sieben weiteren Fällen schwächten sich die Effekte zusammen bis unter die Schwelle ab. Bei 128 ms Abstand hätte das Auffüllen ohne weitere Entnahmen nach Messende im Mittel noch 6,74 ms gedauert, einschließlich bereits voller Vorräte.

Bei 128 ms Abstand hatte die langsamere Variante bis zum Messende im Mittel 0,165 mJ/kg weniger verbraucht, aber 0,252 mJ/kg mehr Wärme und 126 ng/kg mehr Wasser gespeichert. Ohne die zusätzliche Verdunstung kehrten sich beide Vorzeichen um (−0,041 mJ/kg und −21 ng/kg). Mit unseren Koeffizienten ist die Wärmedifferenz in J/kg doppelt so groß wie die Wasserdifferenz in mg/kg. Beide bilden eine einzige Konsistenzprüfung. Nach vollständigem Auffüllen und Abklingen der Verdunstungsantwort stimmen die Gesamtkosten überein.

An [Synapsen der Maus](https://pubmed.ncbi.nlm.nih.gov/40916622/) kann das präsynaptische ATP bei Aktivität sinken. Für [Vielfarbensittiche und Rosakakadus](https://pubmed.ncbi.nlm.nih.gov/29440360/) liegen Messungen zu Stoffwechsel und Verdunstung bei Hitze vor. Leistungsgrenzen, Kosten pro Signal und Zeitkonstanten sind Modellannahmen. Entsprechende Messwerte an Zehen von Graupapageien fehlen uns. Die Rechnung läuft getrennt von Flug und Greifen.

## Was von der ersten Berührung bleibt

Bei **508 von 512** simulierten Gleitkontakten trafen während der zweiten Messung an allen zwölf Nervenendigungen dieselben Impulse zu denselben Zeiten ein wie bei einem einzelnen Kontakt. In **222** dieser Fälle änderte sich das Reihenfolgesignal der Relaiszellen. Es verschwand 150-mal, trat 30-mal neu auf und kehrte sich 42-mal um. Der erste Kontakt allein erzeugte in diesen 222 Messfenstern keinen Relaisimpuls.

**[Wie wir die Berührungen getrennt haben](tests/RecontactChecks.cs).** Beide Druckverläufe begannen an derselben Stelle des Oberflächenmusters auf einer bewegten Stütze. Die [zuvor gelernte Verstärkung](tests/SiteGainStudy.cs) blieb konstant. Geschwindigkeit und Kontaktzeit konnten sich nach der Prognose für den zweiten Anflug ändern. Zu dessen Beginn startete nur der [Reihenfolgevergleich](src/RelayOrder.cs) neu. Wir verglichen jede Endigung in jeder Millisekunde bis zum Ende der 250 ms langen Aufzeichnung. Der erste Absatz beschreibt die Zeile für 128 ms. Die Lasten stammen aus einer separaten Geometrie ohne Flug- oder Greifbefehle.

| Abstand der Anflüge | Gleiche Ankünfte | Signal geändert | Durch Freisetzung allein reproduziert | Gleiche Ankünfte beim Rollen ohne Gleiten | Signal beim Rollen geändert |
|---|---:|---:|---:|---:|---:|
| 32 ms | 0 | — | — | 0 | — |
| 64 ms | 143 | 77 | 75 | 177 | 20 |
| 128 ms | 508 | 222 | 222 | 509 | 74 |

**[Wo die Vorgeschichte wirkt](src/ShearTrace.cs).** Jede Endigung setzt ein Viertel ihres verfügbaren Vorrats frei. In der neuen Vergleichsrechnung beschleunigen frühere Ankünfte an derselben Endigung die Erholung. Die lokale Aktivität klingt mit einer Zeitkonstante von 40 ms ab. Jede Einheit erhöht die Grundrate (1/80 ms⁻¹) um 25 %. Wir spielten die Freisetzungsmengen des zweiten Zeitfensters in frische Relaiszellen ein. Bei 128 ms ließen sich alle Änderungen einschließlich der Übergänge zu oder von null reproduzieren. Beim Rollen verschwand in allen 74 Fällen ein Signal trotz identischer Ankünfte. Bei 32 ms lieferte schon der erste Gleitkontakt allein in 60 Fällen ein Reihenfolgesignal. Es gab keine passenden Paare.

**Zwei verschiedene Vergleiche.** Die 222 Änderungen ergeben sich beim Vergleich beider Kontakte mit dem zweiten Kontakt allein, jeweils mit aktivitätsabhängiger Erholung. Bei gleicher Kontaktfolge kehrte der Wechsel von fester zu aktivitätsabhängiger Erholung bei 128 ms nur 14 der 512 Gleitsignale um. Keines der beiden Vorzeichen belegt zuverlässig ein Gleiten. Der Vergleich läuft getrennt von Jakos regulärer Wahrnehmung.

**Geschwindigkeit und Kosten.** Bei 128 ms Abstand und gleicher erster Last erklärte die Geschwindigkeit allein drei Abweichungen von der Prognose, der Zeitpunkt allein eine und beide gemeinsam eine weitere. Über 512 Gleitpaare erhöhte die neue Erholung den mittleren Energiebedarf zum Auffüllen der Reserve von 20,983 auf 21,036 mJ/kg. Nach der verzögerten Verdunstung blieben zusätzlich 0,033 mJ/kg Wärme gespeichert und 3,31 ng/kg mehr Wasser gingen verloren. Jede Rechnung erfasst einen Signalweg einmal. [Unabhängige Summen](tests/SiteDiversityChecks.cs) bestätigten 36.000 Kanalschritte mit aktivitätsabhängiger Erholung.

[Alex’ Übertragung von Größenurteilen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte die Prüfung einer gelernten Größe unter veränderten Bedingungen an. [Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415) passten den Fußkontakt an die Oberfläche an. [Kleinhirnsynapsen von Ratten](https://pmc.ncbi.nlm.nih.gov/articles/PMC6793194/) zeigten eine calciumabhängige Komponente der Erholung. [Energieverbrauch an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern getrennte Vergleiche. Aktivitätsspur, Zeiten und Kosten sind Modellannahmen. Für die Zehen von Graupapageien fehlen uns Kalibrierdaten.

## Drei Fasern mit gleicher mittlerer Laufzeit

Der Fuß glitt zweimal in dieselbe Richtung. Das Zeitsignal wechselte das Vorzeichen. Bei Laufzeiten von 4, 2 und 3 ms blieb in **41 von 71 Umkehrungen** sogar der gesamte Energiebedarf gleich. Allein an der Impulszahl oder den Gesamtkosten wären diese Wechsel nicht zu erkennen.

**[Was sich ändert](src/ShearTrace.cs).** Drei Nervenendigungen mit den Empfindlichkeiten 12, 24 und 36 können jetzt unterschiedliche [Leitungszeiten](src/PlantarAfferents.cs) haben. Jede hat eine eigene Warteschlange und Freisetzungsgeschichte. Für beide Messstellen und beide Polaritäten gilt dieselbe Zuordnung. Der normale Beobachtungspfad behält durchgehend 3 ms. Nur die getrennte Rechnung variiert die Laufzeiten.

**[Bewegter Ast](tests/FibreDelayStudy.cs).** In 16 Durchläufen hielten wir die [zuvor gelernte Verstärkung](tests/SiteGainStudy.cs) jeweils konstant. Jede Zeile wiederholt dieselben 1.024 Gleitkontakte und 1.024 Rollkontakte ohne Gleiten auf einem Muster mit 1,35 mm Periode. Wir bestimmten die Reihenfolge der Relaisimpulse nach 250 ms. Passend und entgegengesetzt beziehen sich auf die Gleitrichtung. Der Rest ergab null. Umkehrungen zählen nur Wechsel zwischen zwei entgegengesetzten Vorzeichen gegenüber 3 / 3 / 3. Beim Rollen zählt jedes von null verschiedene Signal. Die Spitze bezeichnet den Mittelwert der jeweils kleinsten nötigen lokalen Energiereserve beim Gleiten.

| Laufzeiten nach Empfindlichkeit (ms) | Passend | Entgegengesetzt | Umkehrungen | Davon kostengleich | Signal ohne Gleiten | Spitze (mJ/kg) |
|---|---:|---:|---:|---:|---:|---:|
| 3 / 3 / 3 | 476 | 231 | 0 | 0 | 249 | 3,552 |
| 4 / 4 / 4 | 476 | 231 | 0 | 0 | 249 | 3,371 |
| 2 / 3 / 4 | 519 | 261 | 47 | 38 | 252 | 3,610 |
| 2 / 4 / 3 | 509 | 201 | 32 | 28 | 222 | 3,470 |
| 3 / 2 / 4 | 478 | 227 | 27 | 16 | 277 | 3,563 |
| 3 / 4 / 2 | 461 | 213 | 52 | 22 | 193 | 3,489 |
| 4 / 2 / 3 | 453 | 331 | 71 | 41 | 252 | 3,635 |
| 4 / 3 / 2 | 443 | 268 | 62 | 33 | 222 | 3,550 |

**Wann die Energie gebraucht wird.** Mit 1 ms mehr für alle drei Fasern blieb jedes endgültige Vorzeichen erhalten. Vor Kontaktende sank die Zahl passender Signale von 249 auf 184. Die Kosten der Aussendung fielen weiter zur selben Zeit an, die der Ankunft später. Bei 888 Gleitkontakten sank die nötige Reserve, bei 35 stieg sie. Zur Gegenprobe summierten wir alle Intervalle zwischen Entnahmen und ließen Nachschub nur in den Zwischenschritten zu. Nach Auffüllung und Verdunstung ergaben beide einheitlichen Varianten im Mittel 10,740 mJ/kg zusätzliche Energiezufuhr, 6,713 mJ/kg gespeicherte Wärme und 671 ng/kg Netto-Wasserverlust. Das Modell berechnet Kosten für Ereignisse und Freisetzungsmenge. Die Axonlänge geht nicht in die Kosten ein.

**Nach der Prognose.** Bei 2 / 3 / 4 änderte sich das endgültige Vorzeichen in 22 Anflügen einschließlich der Wechsel zu oder von null. In vier Fällen genügte allein die geänderte Auftreffgeschwindigkeit, in elf allein der geänderte Kontaktzeitpunkt. In fünf Fällen reichte jede Änderung für sich. Zwei brauchten beide zusammen. In drei weiteren Anflügen verdeckte die Kombination einen einzeln sichtbaren Unterschied. Flugbahn und Griff bleiben unberührt.

[Unabhängige Berechnungen](tests/FibreDelayChecks.cs) bestätigten 72.000 Kanalschritte. [Alex übertrug Größenurteile auf neue Situationen](https://pubmed.ncbi.nlm.nih.gov/1935007/). Das regte den Wechsel der Bedingungen an. [Landungen von Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415), [Gelenkafferenzen beim Huhn](https://pubmed.ncbi.nlm.nih.gov/1436491/), [Energiebedarf von Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung australischer Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern getrennte Vergleiche. Laufzeiten, Zuordnung zur Empfindlichkeit und Kosten sind Modellannahmen ohne Kalibrierung für die Zehen von Graupapageien.

## Wenn ein stilles Relais einen Fehler verdeckt

Beim [rollenden Ast](#welche-stelle-der-zehe-zuerst-feuerte) sah das Ergebnis zunächst besser aus. Mit drei gleich empfindlichen Endigungen ergaben 5.712 Kontakte ohne Gleiten ein Richtungssignal. Bei breiter Streuung waren es nur 432. Bei allen **6.912** übrigen Rollkontakten blieb jedoch das Relais an mindestens einer der beiden Stellen stumm.

**[Wo sich das Signal änderte](tests/SiteDiversityStudy.cs).** Pro Stelle und Polarität haben drei Endigungen dieselbe Gesamtverstärkung. Jede hat eine eigene Spannung, Verzögerungsleitung und Freisetzungsgeschichte. Sie [laufen auf einem Relais zusammen](src/ShearTrace.cs). Bei 1 mm Musterperiode umfasst jede Zeile 7.344 Gleitkontakte und 7.344 Rollkontrollen. Die ersten vier Anzahlen betreffen das Gleiten. Wir verglichen über 250 ms die [Reihenfolge](src/RelayOrder.cs) der freigesetzten Mengen und der Relaisimpulse. Auch zwei aktive Stellen können einen Gleichstand ergeben.

| Verstärkung | Freisetzung passend | Relais passend | Relais gegenläufig | Eine Stelle stumm | Ausschlag beim Rollen |
|---|---:|---:|---:|---:|---:|
| 24 / 24 / 24 | 7216 | 7216 | 124 | 4 | 5712 |
| 18 / 24 / 30 | 7344 | 5780 | 108 | 1408 | 3024 |
| 12 / 24 / 36 | 7344 | 2492 | 176 | 4624 | 432 |

**[Lernen aus der Aktivität](src/RelayGain.cs).** In 16 Läufen bestimmten wir die Relaisimpulse pro Freisetzungseinheit über 64 Kontakte mit gleicher Empfindlichkeit. Dann wiederholten wir die Belastungen viermal mit der breitesten Streuung. Alle 16 abgeschlossenen Kontakte multiplizierten wir die Verstärkung mit exp(0,25 × (E − A)/(E + A)) und begrenzten sie auf 0,5–2. E und A stehen für erwartete und tatsächliche Impulszahlen. Die Bewegungsrichtung blieb unbekannt. Die mittlere Verstärkung erreichte 1,202. Bei unveränderten Empfindlichkeiten wich der Endwert höchstens 0,002 von eins ab.

**[Neue Oberfläche und Anfluggeschwindigkeiten](tests/SiteGainStudy.cs).** Wir verglichen die zuletzt gelernte Verstärkung mit dem festen Wert eins bei denselben neuen Kontakten. Für beide galt die breiteste Streuung bei 1,35 mm Musterperiode und neuen Startpositionen. Bei 1.024 Gleitkontakten stieg die Zahl passender Werte von 458 auf 476, die gegenläufiger Werte aber von **34 auf 231**. In 1.024 Rollkontrollen nahmen die Fehlsignale von 137 auf 249 zu. Wiederhergestellte Aktivität allein belegt keinen zuverlässigeren Griff. Der Vergleich bleibt von Flug und Handlungen getrennt.

Nach Auffüllen und Verdunstung stieg der mittlere Zusatzbedarf pro Gleitkontakt von 10,524 auf 10,740 mJ/kg, die gespeicherte Wärme von 6,577 auf 6,713 mJ/kg und der Wasserverlust von 658 auf 671 ng/kg. Das Modell berechnet Impulse und Freisetzung, für die Verstärkung selbst fehlt ein eigener Kostenansatz. Eine [unabhängige Rechnung](tests/SiteDiversityChecks.cs) bestätigte 24.000 Kanalschritte. [Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Wechsel an. [Nervenfasern im Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/29109250/), [synaptische Skalierung in Zellkulturen](https://pubmed.ncbi.nlm.nih.gov/9495341/), [synaptische Energie](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Kühlung bei Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen getrennte Fragen. Verstärkung, Kosten und Lernintervalle sind Modellannahmen ohne Kalibrierung am Graupapagei.

## Welche Stelle der Zehe zuerst feuerte

**Ein Zeitversatz kann auch ohne Gleiten entstehen.** Bei einem Oberflächenmuster von 1 mm meldeten zwei Stellen der simulierten Zehe in 5.712 von 7.344 Rollkontakten ohne Schlupf nacheinander Impulse. Die Druckdifferenzen hatten den gleichen zeitlichen Verlauf mit unterschiedlichen Amplituden. Vor der Impulsschwelle war das Maß für die Reihenfolge null. Die beiden Stellen konnten die Schwelle zu verschiedenen Zeiten überschreiten.

Der [neue Beobachter](src/RelayOrder.cs) vergleicht zwei [Druckdifferenzen](src/SurfaceBands.cs) im Abstand von 0,25 mm. Pro Stelle zieht er die Impulse der negativen von denen der positiven Richtung ab. Für jedes Zeitpaar gewichtet er das Produkt mit exp(−Zeitabstand / 3 ms). Führt die Stelle mit der höheren Koordinate, addiert er das Ergebnis, andernfalls zieht er es ab. Gleichzeitige Impulse tragen nichts bei. Die Abweichung zur [direkten Summe](tests/RelayOrderChecks.cs) blieb in 960 Vergleichen unter 10⁻¹⁰. Die Bewegungsrichtung erhält der Beobachter nicht.

**[Getrennte Geometrie am bewegten Ast](tests/RelayOrderStudy.cs).** Jede Zeile umfasst 918 Gleitkontakte an acht Startpositionen und ebenso viele Rollkontrollen. Die Tabelle gilt für Bewegung in positiver Richtung. Die Gegenrichtung wurde getrennt geprüft. Die erste Anzahl berücksichtigt nur volle Zeitschritte vor der Trennung. Die nächsten beiden umfassen 250 ms samt verzögerten Impulsen. Die letzte zählt beide Vorzeichen bei reinem Rollen. Beträge unter 10⁻¹⁰ zählen als null.

| Periode (mm) | Passend vor Trennung | Passend bei 250 ms | Gegenläufig bei 250 ms | Ausschlag ohne Gleiten |
|---:|---:|---:|---:|---:|
| 0,50 | 0 | 0 | 0 | 0 |
| 0,75 | 2508 | 6946 | 62 | 3264 |
| 1,00 | 3108 | 7216 | 124 | 5712 |
| 2,00 | 3088 | 6406 | 542 | 0 |

Bei 1 mm passten nur **1.080** Werte schon während des Gleitens. Ohne Unterscheidung der Polarität ergaben sich bei 250 ms je 3.526 Werte pro Vorzeichen. Bei 0,5 mm waren die Druckänderungen genau entgegengesetzt und der Wert blieb null. In 4.896 Vergleichen bei 1 mm veränderte eine spätere Änderung des Anflugs das endgültige Vorzeichen einschließlich null 24 Mal. Bei getrennter Variation änderte sich das Vorzeichen in zwölf dieser Fälle nur mit der Geschwindigkeit und in vier nur mit dem Kontaktzeitpunkt. In vier Fällen genügte jede Änderung für sich, in vier weiteren brauchte es beide zusammen.

**Kosten und Grenzen.** Bei 1 mm brauchten Gleiten und Rollen zusätzlich 10,852 bzw. 9,984 mJ/kg. Nach der Erholung blieben 6,783 bzw. 6,240 mJ/kg Wärme und ein Wasserverlust von 678 bzw. 624 ng/kg. Der [gemeinsame Vorrat](src/ShearTrace.cs) wird je Ereignis einmal belastet. Die Berechnung der Reihenfolge hat keinen eigenen Kostenansatz. [Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Maßstabswechsel an. [Landungen von Blaugenick-Sperlingspapageien](https://elifesciences.org/articles/46415), [Tastsinn bei Makaken](https://pmc.ncbi.nlm.nih.gov/articles/PMC2814823/), [Energie an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Kühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen getrennte Fragen. Abstände, Verzögerungen und Kosten sind Modellannahmen ohne Kalibrierung am Graupapagei. Der Wert steuert weder Flug noch Griff.

## Zwei Impulse mit kleinem oder großem Abstand

Impulse bei 61 und 190 ms haben dieselbe Anzahl, dieselbe Verteilung auf beide Hälften und dieselbe Zeitsumme wie Impulse bei 100 und 151 ms. Die [bisherige Schätzung](#eine-millisekunde-in-der-mitte-des-griffs) behandelt diese Paare gleich. Jakos [Druckprognose](src/GripRelay.cs) lernt jetzt auch, ob der zeitliche Abstand zur Fenstermitte hilft, den Lastanteil jeder Zehe 250 ms später vorherzusagen.

**Wenn sich der Zusammenhang ändert.** In 32 simulierten Beispielen trugen die Zehen mit den weiter auseinanderliegenden Impulsen mehr Last. Dann kehrten wir die Lastverteilung bei unveränderten Impulsen um. Der Fehler stieg zunächst auf 15,89 Prozentpunkte. Nach **12 bestätigten Aktualisierungen** fiel er unter die 8 Punkte der einfacheren Schätzung. Nach 32 lag er bei 2,66 Punkten. Dieser Verlauf ergibt sich aus der Gewichtung bisheriger Beobachtungen mit 95 % pro aussagekräftiger Aktualisierung. Eine biologische Lerndauer lässt sich daraus nicht ableiten.

**[Übertragung auf eine bewegte Stange](tests/GripQuadraticStudy.cs).** In einer getrennten Rechnung erhielt die [Zehenschaltung](src/PlantarAfferents.cs) zwei Druckänderungen von je 30 ms. Bei 32 Lastwechseln zwischen den Füßen lagen die Anfänge 86 oder 146 ms auseinander. Beim ersten neuen Griff wechselte die Last innerhalb jedes Fußes, mit Abständen von 80 oder 140 ms. Vorzeichenbehaftete Anzahl, Differenz der Hälften und lineare Zeitsumme stimmten überein. Nach der Prognose erreichte ein beweglicher Abschnitt den Fuß bei 450 ms mit zwei möglichen Geschwindigkeiten im Verhältnis 1:5. Der Fehler bei 500 ms entspricht der halben Summe der absoluten Abweichungen über acht Zehen, gemittelt über beide Abstände, in Prozentpunkten.

| Zusammenhang | Kontakt | Anzahl und lineare Zeit | Mit quadratischer Zeit |
|---|---|---:|---:|
| Erhalten | Langsam | 4,77 | 2,78 |
| Erhalten | Schnell | 7,93 | 1,64 |
| Umgekehrt | Langsam | 4,77 | 12,31 |
| Umgekehrt | Schnell | 7,93 | 15,48 |

**[Kontrollen](tests/GripQuadraticChecks.cs).** Für den Zeitschritt *t* von 1 bis 250 ist das neue Gewicht proportional zu `3(2t − 251)² − 62499`. Das mittlere Quadrat beträgt nach Normierung eins. Steigende und fallende Signale gehen mit umgekehrten Vorzeichen ein. Beide Schätzungen nutzen dieselbe Vorgeschichte und Regularisierung. In 101 Anpassungen betrug die Abweichung von unabhängigen QR-Lösungen weniger als 10⁻¹⁰. Die [Anzeige](src/CareReading.cs) vergleicht die Fehler, wenn sich das neue Signal zwischen Zehen unterscheidet. Der Speicher gilt für die Sitzung. Wiederholtes Auslesen fügt keine Beobachtungen hinzu. Die Prognosen steuern keine Bewegung.

**Energie und Befunde.** Bei erhaltenem Zusammenhang benötigten die drei ursprünglichen Kanäle pro Fuß für die 500-ms-Aufzeichnungen einschließlich Auffüllen im Modell insgesamt 6,221 und 6,229 J/kg bei langsamem und schnellem Kontakt. Nach verzögerter Verdunstung blieben zusätzlich 3,888 und 3,893 J/kg Wärme und 0,3888 und 0,3893 mg/kg Wasserverlust. Getrennte Modelle für feste und aktivitätsabhängige Erholung ergaben 4,843/4,851 und 5,247/5,255 J/kg. Die Alternativen bleiben getrennt. Dieselben Impulse werden nur einmal berechnet. Die Kosten der Auswertung bleiben offen.

[Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte die neue Aufgabe an. [Landungen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) und [zeitliche Signale menschlicher Fingerkuppen](https://pubmed.ncbi.nlm.nih.gov/14730306/) betreffen andere Arten. Zeitskala, Anpassung und Energiebilanzen sind Modellannahmen. Messwerte für diese Koeffizienten bei Graupapageien fehlen.

## Was sich unter der Zehe ändert

Beim [Vergleich mit drehbarer Stange](#wenn-sich-die-oberfläche-dreht) ergaben 918 Paare trotz doppeltem Gleitweg dieselbe Scherkraft. Verrät der Druck an zwei Stellen der Zehe mehr als die gesamte Kraft?

**[Ein eigenes Drucksignal](src/SurfaceBands.cs).** In einem simulierten Kontakt teilen sich zwei Flächen die Normalkraft. Wechselnde Streifen verschieben den Anteil zwischen 80/20 und 20/80 bei gleicher Summe. Wir mitteln acht Punkte über 0,25 mm eines Musters, das sich jeden Millimeter wiederholt. Aus dem Gleitweg auf dem Material ergibt sich der Zeitpunkt jedes Übergangs. Wir integrieren Gewebedehnung und Membranladung auf beiden Seiten des Übergangs. Das Nervenmodell erhält die Druckdifferenz und prüft die Schwellen jede Millisekunde. Beide Kanäle reagieren auf entgegengesetzte Änderungen der Dehnungsdifferenz (Verstärkung 24, Kraftskala 40 N/kg). Ein Vorzeichenwechsel kann auch bei unveränderter Gleitrichtung auftreten.

**[Was der Zeitpunkt verrät](tests/SurfaceBandStudy.cs).** Wir untersuchten acht Startpositionen pro Paar. Bei gleicher Startposition unterschieden sich die Impulsfolgen in 7.212 von 7.344 Vergleichen, darunter **3.666 mit gleicher Impulszahl in jedem Kanal**. Der erste Unterschied trat in 1.346 Vergleichen vor Ende des Gleitens auf und in 3.906 vor dem Ablösen, einschließlich dieser 1.346. Der Vergleich zweier vollständiger Aufzeichnungen belegt keine Vorwarnung bei einer einzelnen Landung.

Bei gleicher Startposition unterschieden sich 862 von 918 Paaren an jeder untersuchten Stelle. Bei unabhängig gewählten Startpositionen blieben nur **520 Paare** ohne gemeinsame Impulsfolge über alle 64 Kombinationen. In einer Kontrolle verdoppelten wir mit dem Gleitweg den Streifenabstand und die Länge der Kontaktfläche. Bei einer Startposition pro Paar stimmten alle 918 neuronalen Aufzeichnungen wieder überein. Der Schaltung fehlt ein absoluter Längenmaßstab.

**Kosten des zusätzlichen Signals.** Für den kürzeren und längeren Weg ergab das [Erholungsmodell](#ein-impuls-nach-dem-abheben) im Mittel 5,426 und 5,876 mJ/kg Energiezufuhr, 3,391 und 3,672 mJ/kg gespeicherte Wärme und 339,1 und 367,2 ng/kg Wasserverlust. Das gilt allein für dieses Kanalpaar. Bei [192 numerischen Prüfungen](tests/SurfaceBandChecks.cs) lag die größte absolute Abweichung vom direkten räumlichen Abtasten beim normierten Membranstrom unter 0,00001.

**Befunde und Grenzen.** [Landungen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) motivieren die Trennung von Ballen und Krallen. [Messungen an Fingerkuppen von Rhesusaffen](https://pubmed.ncbi.nlm.nih.gov/24082087/) verbinden Textur und Geschwindigkeit mit der zeitlichen Impulsfolge. [Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte die Kontrolle des Maßstabs an. Streifen, Zeitkonstanten und Kosten sind Modellannahmen. Eine Kalibrierung an Graupapageienzehen fehlt. Die Rechnung beeinflusst weder Flug noch Entscheidungen.

## Wenn sich die Oberfläche dreht

**Wie weit rutschte der Fuß?** In [918 simulierten Kontaktpaaren](tests/RollingContactStudy.cs) passte zu denselben Kräften und Endgeschwindigkeiten von Fuß und Achse auch der **doppelte Rutschweg**. Über 250 ms stimmten alle sensorischen Impulse, synaptischen Freisetzungen und Impulse der nachgeschalteten Zellen überein. Auch ein empfindlicherer Kraftsensor allein könnte diese Paare nicht unterscheiden.

**[Versuchsaufbau](src/ObliqueContact.cs).** In einer festen Tangentialebene kann sich die Achse verschieben und die Oberfläche um sie drehen. Von der Fußgeschwindigkeit ziehen wir die Achsengeschwindigkeit und die Umfangsgeschwindigkeit ab. Zuerst war die Drehung gesperrt. Dann drehte sich ein Vollzylinder mit derselben Masse wie der Körper anfangs mit 0,13 m/s gegen den Fuß. Die anfängliche Gleitgeschwindigkeit stieg von 0,13 auf 0,26 m/s. Auch die Abnahme pro Kraftstoß verdoppelte sich. Die Scherkraft endete zum gleichen Zeitpunkt. Der Reibungsverlust verdoppelte sich.

**Ohne anfängliche Drehung.** Wenn allein die Reibung den Zylinder in Drehung versetzte, endete das Gleiten spätestens beim Ablösen in 832 von 918 Fällen. Bei gesperrter Drehung waren es 526. Zwei der 306 zusätzlichen Stopps fielen genau auf die Ablösung. In 250 der übrigen 304 Fälle änderte sich der Kraftstoß, doch schon die Nervenendigungen sendeten identische Impulse. Bei 612 Änderungen des Anflugs nach gemeinsamer Vorhersage änderten sich neun Impulsfolgen der nachgeschalteten Zellen. Beide Wechsel der Stoppkategorie betrafen den Grenzfall beim Ablösen.

| Mittelwert pro Kontakt | Drehung gesperrt | Frei aus der Ruhe | Anfangs gegenläufig |
|---|---:|---:|---:|
| Gleitweg (mm) | 1,098 | 0,747 | 2,196 |
| Reibungsverlust (mJ/kg) | 3,954 | 2,105 | 7,909 |
| Energiezufuhr für Signale (mJ/kg) | 2,816 | 2,072 | 2,816 |
| Gespeicherte Wärme aus Signalen (mJ/kg) | 1,760 | 1,295 | 1,760 |
| Wasserverlust durch Signale (ng/kg) | 176,0 | 129,5 | 176,0 |

Die letzten drei Zeilen folgen den [bisherigen Annahmen](#ein-impuls-nach-dem-abheben) nach Auffüllen der Reserve und verzögerter Verdunstung. Reibungsverluste bleiben getrennt. Eine [unabhängige Integration](tests/RollingContactChecks.cs) prüfte 729 Kombinationen von Masse, Trägheit, Reibung, Rückprall und Anfangsgeschwindigkeiten. Aktives Greifen und Krümmung fehlen. Die Rechnung beeinflusst keine Flugentscheidung.

**Befunde.** [Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Wechsel der Bedingungen an. [Landungen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) zeigen unterschiedliche Beiträge von Zehenballen und Krallen. [Menschliche Fingerkuppen](https://pubmed.ncbi.nlm.nih.gov/33884951/) liefern Vergleichsdaten zu lokalen Dehnraten. Keine dieser Studien misst diese Schaltung bei Graupapageien. Die drehbare Unterlage und alle Kosten sind Modellannahmen.

## Ein Impuls nach dem Abheben

Bei **162 von 918 simulierten Kontakten** feuerte eine Relaiszelle für die Gegenrichtung zur wirkenden Kraft. Jeder dieser Impulse kam frühestens beim Abheben. Der Fuß wechselte nie die Richtung. Das Gewebe entspannte sich mit nachlassender Scherkraft. Wer das Signal als Aufforderung versteht, ein Zurückrutschen zu korrigieren, würde es falsch deuten.

**[Innerhalb einer Millisekunde](src/ShearWave.cs).** In der [früheren Rechnung](#wie-früh-meldet-ein-zeh-das-rutschen) ergab die je Millisekunde gemittelte Kraft 72 solche Impulse. Nun verfolgen wir zusätzlich den Verlauf der [Kontaktkraft](src/ObliqueContact.cs) bis zum Ende der Gleitreibung. Wir integrieren Dehnung und Membranladung abschnittsweise und trennen die Ströme beim Vorzeichenwechsel. Das [Relais](src/ShearTrace.cs) prüft seine Schwelle weiterhin einmal pro Millisekunde. Bei 1.280 [unabhängigen numerischen Vergleichen](tests/ShearWaveChecks.cs) blieb die maximale absolute Abweichung im normierten Eingang unter 10⁻⁸.

**[Bewegter Ast](tests/ShearWaveStudy.cs).** Bei Verstärkung 24 änderte der Kraftverlauf in 157 Kontakten die Zeiten oder Anzahl der Relaisimpulse für die Dehnungsrate. In 147 davon änderte sich nur die Gegenrichtung. Beim ursprünglichen Messtakt lieferten dieselben 20 Kontakte einen frühen Impuls. Bei acht Verschiebungen des Takts gelang das in 16 Fällen jedes Mal. Bei der Dehnung allein änderten sich neun Folgen. Frühe Impulse blieben aus.

Nach einer gemeinsamen Prognose variierten wir die Beschleunigung. In 15 von 612 Vergleichen änderte sich die Impulsfolge für die Dehnungsrate. Wir variierten Auftreffgeschwindigkeit und Kontaktzeitpunkt auch einzeln. In fünf Fällen wirkte nur die Geschwindigkeit, in drei nur der Zeitpunkt und in sieben jeder Faktor für sich. Zweimal änderte sich, ob der Fuß zu rutschen aufhörte. Beide Relaismodelle verfehlten diese Unterschiede.

**Wiederholte Last.** Zwei identische Kraftverläufe folgten aufeinander. Gewebe und Synapsen behielten ihren Zustand. Jede Zeile umfasst 306 Paarvergleiche. Die Kosten sind Mittelwerte pro kg nach Auffüllen der Reserven und verzögerter Verdunstung. Zusätzliche gespeicherte Wärme und Wasserverluste beziehen sich auf die Rechnung mit gemittelter Kraft. Die letzte Spalte zählt Kostenunterschiede, die bei einem Festpreis pro Ankunft unabhängig von der freigesetzten Menge verschwinden.

| Abstand der Anfänge (ms) | Geänderte Impulsfolgen | Kosten bei mittlerer Kraft (mJ) | Kosten mit Kraftverlauf (mJ) | Zusätzliche Wärme (mJ) | Mehrverlust an Wasser (ng) | Verdeckte Unterschiede |
|---:|---:|---:|---:|---:|---:|---:|
| 32 | 131 | 6,0042 | 6,3024 | 0,1864 | 18,64 | 19 |
| 64 | 70 | 5,1355 | 5,6108 | 0,2971 | 29,71 | 19 |
| 128 | 48 | 5,0127 | 5,5541 | 0,3384 | 33,84 | 0 |

Aussenden, Ankunft und volle Freisetzung kosten jeweils 1/4096 J/kg. Ein Relaisimpuls kostet die Hälfte. Der Wirkungsgrad beim Auffüllen beträgt 75 %. Das sind Modellannahmen. [Alex’ Übertragung von Größenverhältnissen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regt den Wechsel der Bedingungen an. [Fußmechanik bei Sperlingspapageien](https://elifesciences.org/articles/46415), [Signale aus menschlichen Fingerkuppen](https://elifesciences.org/articles/64679), [Energieverbrauch an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Ebenen. Keine dieser Arbeiten liefert eine Kalibrierung für Graupapageienzehen. Die Rechnung beeinflusst weder Flug noch Entscheidungen.

## Wie früh meldet ein Zeh das Rutschen

In der [vorigen Rechnung](#wenn-der-fuß-am-ast-entlangrutscht) kamen alle Relaisimpulse zu spät. Zwei [Richtungsschaltungen](src/ShearTrace.cs) erhielten dieselbe vorzeichenbehaftete Tangentialkraft aus 918 simulierten Kontakten. Eine reagiert auf die Verformung, die andere auf deren Änderungsrate. Bei höchster Verstärkung lieferte die zweite Schaltung in **20 Fällen** schon während des Rutschens einen Impuls. Der größte Vorsprung betrug **1,51 ms**. Nur zwölfmal blieb eine volle Millisekunde. In zwei der 20 Fälle endete das Gleiten spätestens beim Ablösen. In den übrigen 18 rutschte der Fuß beim Ablösen noch. Ein früher Impuls allein belegt keinen sicheren Griff.

**[Vergleich unter gleichen Bedingungen](tests/ShearStudy.cs).** Die mittleren Spalten zählen Kontakte mit Impuls in Belastungsrichtung und davon die Fälle mit Impuls vor Ende des Gleitens. Die Energiekosten umfassen beide Richtungen und das Auffüllen des Speichers. Jede Zeile enthält alle 918 Kontakte. Hier integrieren beide Schaltungen den Strom innerhalb jedes Zeitschritts. Der frühere Vergleich mit fünf Kanälen erfasste den Strom am Ende jedes Schritts und berechnete Kosten für weitere Kanäle. Die Kosten sind daher gesondert ausgewiesen.

| Verstärkung | Dehnung, gesamt / früh | Änderungsrate, gesamt / früh | Mittel in mJ/kg, Dehnung / Änderungsrate |
| ---: | ---: | ---: | ---: |
| 6 | 0 / 0 | 0 / 0 | 0 / 0 |
| 12 | 0 / 0 | 186 / 0 | 0 / 0,627 |
| 24 | 622 / 0 | 673 / 20 | 2,095 / 2,510 |

**Zeitauflösung.** Wir verschoben den Messtakt in Schritten von einer Achtelmillisekunde. Bei acht Versätzen kam der Impuls in 26 Fällen mindestens einmal früh, nur in 15 jedes Mal. Beim ursprünglichen Takt und Verstärkung 24 lieferte die Ratenschaltung in 72 Fällen beim Entspannen des Gewebes auch einen Impuls in Gegenrichtung. Der Fuß kehrte seine Richtung nie um. Bei 612 Vergleichen mit veränderter Beschleunigung nach der Prognose änderte sich die Zahl der Vorwärtsimpulse fünfmal. Keiner dieser Fälle betraf die beiden Wechsel beim Gleitstopp.

**[Wiederholte Last](tests/ShearChecks.cs).** Bei zwei Kraftimpulsen blieben Aussendung und Ankunft in beiden Synapsenrechnungen identisch. Bei 25 % Verbrauch und 80 ms Erholungszeit verschob sich die zweite Relaisantwort nach hinten. Bei 32 ms Abstand geschah das in 112 von 306 Paaren, bei 64 ms in 123 und bei 128 ms in keinem. Die größte Verzögerung betrug 2 ms. Bei 128 ms war die Freisetzung noch in 123 Paaren vermindert. Impulszahl, Energie, gespeicherte Wärme und Wasserbilanz stimmten nach Auffüllen der Reserve und verzögerter Verdunstung bei jedem Abstand überein. Das Modell berechnet Kosten pro Ereignis. Die freigesetzte Menge hat keinen eigenen Preis.

**Annahmen.** Die gerichtete Kraft je kg geteilt durch 40 N/kg ergibt den Eingang *u*. Für die Dehnung *s* gilt 12 ms × *ds/dt* = *u* − *s*. Die Schaltungen trennen die Vorzeichen von *s* oder *u* − *s* vor der Integration an einer Membran mit 10 ms Zeitkonstante. Drei gleiche Endigungen je Richtung speisen nach 3 ms ein Relais. Die Rechnung läuft getrennt und steuert keine Bewegung. [Landungen von Sperlingspapageien](https://elifesciences.org/articles/46415), [rasch adaptierende Rezeptoren im Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC1350217/), [Dehnungsraten an menschlichen Fingerkuppen](https://elifesciences.org/articles/64679) und [synaptische Erholung in der Hörbahn der Ratte](https://pmc.ncbi.nlm.nih.gov/articles/PMC2278747/) liefern Vergleichsdaten. Keine dieser Arbeiten misst die verwendeten Parameter im Zeh eines Graupapageis.

## Wenn der Fuß am Ast entlangrutscht

**Verrät allein der Druck, wann der Fuß zum Stillstand kommt?** Bei [306 simulierten Anflügen](tests/SlipSignals.cs) blieb der Verlauf der Normalkraft innerhalb jedes Vergleichs gleich. Ein Wechsel des Reibungskoeffizienten von 0,2 auf 0,6 änderte bei **294 Paaren**, ob der Fuß spätestens beim Ablösen aufhörte zu rutschen. Auch nach einem Gleitstopp kann der Fuß noch abprallen.

| Reibung | Gleitstopps bis zum Ablösen von 306 | Mittlerer Gleitweg (mm) | Fälle mit zusätzlichem Relaisimpuls | Mittlerer Energiebedarf der zusätzlichen Signale (mJ/kg) |
| ---: | ---: | ---: | ---: | ---: |
| 0,2 | 6 | 1,482 | 40 | 0,404 |
| 0,4 | 220 | 1,014 | 276 | 2,789 |
| 0,6 | 300 | 0,798 | 306 | 3,092 |

**Was der Schaltung entging.** Eine zweite Gruppe von fünf [Ballenkanälen](src/PlantarAfferents.cs) erhielt den Betrag der Tangentialkraft, über 1 ms gemittelt und durch 40 N/kg geteilt. Bei 34 der 294 Paare waren die Impulszahlen in allen Kanälen gleich. Der Zeitpunkt des ersten Impulses unterschied im Rückblick alle 34 Paare. Bei 296 der 918 Kontakte blieb das zusätzliche Relais stumm. Alle 622 ersten Impulse kamen frühestens am Ende des Gleitkontakts, 514 frühestens beim Ablösen. Damit fehlte eine rechtzeitige Warnung während dieses Gleitens.

**Eine Änderung nach der Prognose.** Die [Rechnung](tests/ReturnedRailChecks.cs) kombiniert 17 Normalgeschwindigkeiten (0,17–0,33 m/s), zwei nominelle Kontaktzeiten (4 und 7 ms) und drei Stoßzahlen (0,25, 0,5 und 1). Zu den 102 Anflügen mit konstanter Geschwindigkeit kamen je zwei Varianten mit entgegengesetzten Anfangsbeschleunigungen von je 0,4 m/s². Nach 3 ms wechselte das Vorzeichen. Über alle drei Oberflächen änderte sich bei zwei von 612 Vergleichen, ob das Gleiten zum Stillstand kam. Bei zwei anderen änderte sich die Impulszahl der zweiten Gruppe. Die Reihe enthält einen Grenzfall mit Gleitstopp genau beim Ablösen.

**[Mechanik](src/ObliqueContact.cs).** Zwei gleich schwere Körper bewegen sich frei. Ihre anfängliche tangentiale Geschwindigkeitsdifferenz beträgt 0,13 m/s. Reibung bremst das Gleiten, bis die Relativgeschwindigkeit oder die Normalkraft null wird. Eine [unabhängige Integration](tests/SlipChecks.cs) variierte auch Massenverhältnis und Richtung. In 252 Fällen blieben die Abweichungen unter 7 × 10⁻⁹ m/s und 3 × 10⁻¹¹ m. Reibungsverluste werden getrennt erfasst. Aussendung, Ankunft und Relaisimpuls kosten 1, 2 und 0,5 Einheiten zu je 1/4096 J/kg. Beim Auffüllen der Reserve beträgt der Wirkungsgrad 75 %. Nach Auffüllen der Reserve und verzögerter Verdunstung bleiben hier pro zusätzlichem Joule Stoffwechselenergie 0,625 J Wärme gespeichert. Der Wasserverlust beträgt 0,0625 mg.

**Grenzen.** [Blaugenicksperlingspapageien](https://elifesciences.org/articles/46415) nutzen Ballen und Krallen. [Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) landeten im Versuch auf schwingenden Stangen. [Messungen an menschlichen Fingerkuppen](https://elifesciences.org/articles/64679) gaben den Anstoß, den zeitlichen Verlauf der Verformung zu prüfen. [Wärme und Verdunstung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen den ganzen Körper. Sensorzuordnung und Zahlen sind Modellannahmen. Die getrennte Rechnung lässt Krallen, Drehung und aktives Greifen aus. Sie steuert weder Flug noch Griff und liefert keine gemessene Reaktionszeit für Graupapageien.

## Das erste Signal vor der gemessenen Last

**Wann feuerte die Relaiszelle?** Bei [20 simulierten Landungen](tests/PadDoseStudy.cs) verfolgten wir jeden Fuß von der ersten beobachteten Überlappung mit dem Ast bis zur ersten gemessenen Last. Bei 15 von 40 Füßen blieb das Relais in beiden Rechnungen still. Bei den übrigen 25 registrierten beide einen Impuls. Bei zehn Füßen blieb der erste Impuls im selben Zeitschritt, bei **15 kam er eine Millisekunde später**. Die Landeposen und Druckwerte blieben gleich. Der Kontakt kann zwischen zwei Beobachtungen begonnen haben.

**Innerhalb eines Zeitschritts.** Früher galt im [Hautmodell](src/PadOnset.cs) der letzte Stromwert für die ganze Millisekunde. Jetzt integriert der [Schaltkreis](src/Cognition.cs) den positiven Strom während der Verformung. Bei einem späten Anstieg bleibt weniger Zeit, die Membran aufzuladen. Auch ein kurzer Strom trägt bei, wenn er am Ende schon abgeklungen ist. Die Schwellenprüfung erfolgt weiterhin einmal pro Millisekunde.

Für eine konstante Eindrücktiefe *h* seien *s* die anfängliche Verformung, *r* ihr gleitender Referenzwert und *a* = 1,25(*s* − *h*). Nach *t* Millisekunden beträgt die Differenz *a* exp(−*t*/12) + (*s* − *r* − *a*) exp(−*t*/60). Die [Berechnung](src/PlantarAfferents.cs) teilt das Intervall am Vorzeichenwechsel und berücksichtigt, wie weit frühere Beiträge mit einer Zeitkonstante von 10 ms abklingen. Bei 4.096 Teilintervallen wich die normierte Ladung um weniger als 4 × 10⁻¹² von einer unabhängigen [Runge-Kutta-Rechnung](tests/PadDoseChecks.cs) ab.

**Ein bewegter Ast im separaten Modell.** Nach derselben Prognose erreichten zwei Bewegungen bei 100 ms den Berührpunkt. Eine war dabei fünfmal so schnell wie die andere. Wir kombinierten zehn Bewegungsdauern mit zwanzig Tiefen. Während der Bewegung traf jede Millisekunde ein Messwert mit der angegebenen Verzögerung ein. Bei 200,25 ms wurde der Ast in beiden Fällen entfernt. Jede Zeile umfasst 400 Verläufe von je 250 ms. Die Zahlen zeigen erst den Endwertansatz, dann die Integration.

| Verzögerung | Sensorische Impulse | Relaisimpulse | Verläufe mit anderer zeitlicher Folge oder Anzahl am Relais | Verläufe mit anderer Anzahl am Relais |
|---|---:|---:|---:|---:|
| 0 ms | 10.252 → 10.248 | 2.165 → 2.167 | 275 | 38 |
| 0,75 ms | 10.196 → 10.194 | 2.161 → 2.167 | 280 | 26 |

**Energie, Wärme und Wasser.** In der ersten Zeile stieg der geschätzte Energiebedarf für das Auffüllen der Reserven in 155 Fällen und sank in 138. Bei den 20 vollständigen Flügen sank er jedes Mal, im Mittel um 0,00830 J/kg. Nach zwei Sekunden war die gespeicherte Wärme im Mittel um 0,00622 J/kg geringer und die Wasserbilanz um 0,00000207 mg/kg höher. Jede [Bilanz](tests/SkinSeriesChecks.cs) enthält ein Hautmodell und dieselben beiden Gelenksignale. Der Energiebedarf umfasst noch ausstehende Kosten. Wärme und Wasser beziehen sich auf das Beobachtungsende. Bewegung und Reserven bleiben unverändert.

[Alex übertrug Größenvergleiche auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/). Das regte die Prüfung mit einer zweiten Geometrie an. Zum Gewebe gibt es [Messungen am Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/36607222/). [Rosenköpfchen auf pendelnden Stangen](https://pubmed.ncbi.nlm.nih.gov/40260591/), [Energie an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen getrennte Fragen. Zeitkonstanten, Schwellen und Kosten sind Modellannahmen. Für diese Signale im Fuß eines Graupapageis fehlen uns Messwerte.

## Eine Millisekunde in der Mitte des Griffs

Vier Impulse verschieben sich um eine Millisekunde. Einer überschreitet die Grenze zwischen den beiden 125-ms-Hälften des bisherigen [Beobachters](src/GripRelay.cs). In einer kontrollierten Rechnung änderte sich der vorhergesagte Druckanteil einer Zehengruppe um **3,998 Prozentpunkte**. Mit der neuen Zeitauswertung waren es **0,091 Punkte**. Das betrifft die Prognose.

**[Wie das Modell lernt](src/GripForecast.cs).** Jede Schätzung lernt zwei Koeffizienten für alle acht Zehen. Der erste Eingang zählt Impulse bei zunehmendem Druck abzüglich der Impulse bei abnehmendem Druck. Der zweite gewichtet die Zeit bisher mit −1 oder +1. Die Alternative gewichtet die Millisekunde *t* von 1 bis 250 mit (2 × *t* − 251) × √(3 / 62499). Für einen gleichverteilten Einzelimpuls haben beide Skalen den Mittelwert null und das mittlere Quadrat eins. Wir ziehen den Mittelwert über die Zehen ab. Die [Fußsohlensensorik](src/PlantarAfferents.cs) liefert simulierte Impulszeiten, auch wenn Druckwerte zwischen Bildern interpoliert sind.

Jede Rechnung schätzt die Änderung der Druckanteile nach 250 ms. Sie behält pro informativem Beispiel 95 % des vorherigen Gewichts und verwendet eine Ridge-Strafe von eins. Erst eine spätere Messung bestätigt das Ergebnis. Das [Fenster](src/CareReading.cs) meldet fehlende Unterschiede zwischen den Zehen. Bei der simulierten Zehengeometrie und einer sinusförmigen Lastverteilung mit 500 ms Periode ergab eine Amplitude von 0,22 um die Gleichverteilung keine Zeitbeispiele. Bei 0,45 waren es fünf. Für die letzte Prognose ergab die unveränderte Verteilung 35,03 Prozentpunkte Fehler, die beiden Hälften 17,29 und die lineare Gewichtung 17,42.

**[Bewegte Unterlage](tests/GripMomentChecks.cs).** Nach 32 simulierten Griffen mit Lastwechsel zwischen den Füßen verlagerten wir das Signal auf zwei Zehen pro Fuß. Die möglichen Impulsfolgen begannen bei 35 oder 95 ms. Alle vier Impulse lagen in der ersten Hälfte. Nach der Prognose bei 250 ms bewegte sich ein separater Astquerschnitt und erreichte bei 450 ms den Kontaktpunkt. Ein Zehntel der normierten Eindringtiefe bestimmte die Änderung des Druckanteils. Die Eintrittsgeschwindigkeiten standen im Verhältnis 1 zu 5. Die Tabelle zeigt den mittleren Fehler beider Zeitlagen bei 500 ms als halbe Summe der absoluten Abweichungen aller acht Anteile in Prozentpunkten.

| Zusammenhang beim neuen Griff | Eintritt | Letzter Wert | Zwei Hälften | Linear |
|---|---|---:|---:|---:|
| Erhalten | Langsam | 4,766 | 4,766 | 3,202 |
| Erhalten | Schnell | 7,930 | 7,930 | 0,038 |
| Umgekehrt | Langsam | 4,766 | 4,766 | 12,733 |
| Umgekehrt | Schnell | 7,930 | 7,930 | 15,897 |

**Bei umgekehrtem Zusammenhang stieg der Fehler.** Der Vergleich am Anfang nutzte ein eigenes Training mit Beginn bei 35 und 210 ms und prüfte anschließend 125 und 126 ms. Eine gleichmäßigere Reaktion an der Grenze garantiert keine bessere Prognose.

**Energie und Grenzen.** Wir [berechneten die Kosten derselben Impulse einmal](tests/PadConductionChecks.cs) für die drei ursprünglichen Kanäle. In allen vier Zeilen kostete die Wiederauffüllung im Mittel 6 J/kg. Nach Auffüllung und verzögerter Verdunstung lagen die Modellbeiträge gegenüber dem Grundumsatz bei +3,75 J/kg gespeicherter Wärme und −0,375 mg/kg Wasser. Für die konkurrierenden Rechnungen selbst wurde kein Energieverbrauch angesetzt.

[Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) passen Zehen und Krallen der Oberfläche an. [Unzertrennliche](https://pubmed.ncbi.nlm.nih.gov/40260591/) landeten auf schwingenden Stangen. [Messungen an menschlichen Fingerspitzen](https://pubmed.ncbi.nlm.nih.gov/14730306/) zeigen Information im Zeitpunkt der ersten Impulse. [Kühlungsmessungen](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen zwei australische Papageienarten. [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) regten die Übertragungsprüfung an. Zeitregel und Kosten sind Rechenannahmen ohne Kalibrierung für Graupapageienfüße. Der Beobachter bewegt keine Zehe und ändert keinen Flug.

## Wenn der Hals zwischen zwei Messungen nachgibt

Der Schnabel berührt eine Kante, der Hals gibt nach. Entfernt sich die Kante, kehrt der Hals zur Ruhelage zurück. Noch bevor er die Neutralstellung erreicht, kann das sensorische Signal die Richtung wechseln. Auch die Referenz, mit der wir die Verschiebung vergleichen, bewegt sich.

Der [Beobachter](src/NeckAfferents.cs) verwendete bisher den Endwert für die ganze Millisekunde. Jetzt integriert er über jeden gemessenen Abschnitt. Bleibt die Verschiebung konstant, klingt die Differenz zur Referenz mit einer Zeitkonstante von 60 ms ab. Bei freier Rückkehr gilt für die anfängliche Verschiebung *x*, die Referenz *r* und die Zeit *t* in ms die Differenz 6 × *x* exp(−*t*/50) − (5 × *x* + *r*) exp(−*t*/60). Sie kann einmal das Vorzeichen wechseln. An diesem Punkt teilen wir das Intervall und integrieren beide Richtungen getrennt mit einer Membranzeitkonstante von 10 ms. Impulse und Synapsen bleiben im Millisekundentakt.

**[Unabhängige Kontrolle](tests/NeckDoseChecks.cs).** Bei 62 Nulldurchgängen bestätigte eine numerische Lösung mit 1.024 Schritten pro Millisekunde den Beitrag beider Richtungen. Eine zweite Rechnung verfolgte beide Achsen eine halbe Sekunde lang. Wiederholungen und Korrekturen zum selben Zeitpunkt ließen alle Impulse und Freisetzungen unverändert. Das [Fenster](src/CareReading.cs) wechselt von den Summen seit Beobachtungsbeginn zu den letzten 250 vollständigen Millisekunden, sobald sie vorliegen.

**Bewegte Unterlage.** In einer separaten Geometrie verschob die Unterlage den Schnabel gegen eine feste Kante. Die [Kontaktberechnung](src/HeadContact.cs) lieferte die passive Verschiebung des Halses. Nach derselben Vorhersage erreichten zwei Annäherungen denselben Berührpunkt mit Geschwindigkeiten im Verhältnis 1 zu 5. Wir kombinierten zehn Bewegungsdauern mit zwanzig Tiefen und zogen die Unterlage anschließend zurück. Jede Zeile vergleicht beide Rechnungen über dieselben 400 Verläufe von je 250 ms.

| Messabstand | Versatz | Geänderte Impulsfolgen nach Weiterleitung | Geänderte Anzahl | Weitergeleitete Impulse insgesamt |
|---|---:|---:|---:|---:|
| 1 ms | 0 ms | 81 | 25 | 508 → 529 |
| 1 ms | 0,75 ms | 161 | 26 | 512 → 526 |
| 5 ms | 0,75 ms | 153 | 27 | 499 → 512 |
| 25 ms | 0,75 ms | 178 | 22 | 400 → 420 |

Auch bei exakt ausgerichteten Messzeiten unterscheiden sich Integral und Endwert. Bei 1 ms Abstand und 0,75 ms Versatz stieg der mittlere Energiebedarf zum Auffüllen der Speicher um 0,283 mJ/kg. Nach 250 ms lag die gespeicherte Wärme im Mittel um 0,193 mJ/kg höher und die Wasserbilanz um 9,55 ng/kg niedriger. Bei 40 ms Atemverzögerung wechselte die Differenz der Wasserbilanz in 60 Verläufen nach vollständiger Auffüllung und Verdunstung das Vorzeichen. Bei 20 von 200 Paaren kehrte sich die Reihenfolge der Energiekosten beider Geschwindigkeiten um. Nur einmal betrug der Abstand in beiden Rechnungen mindestens 0,1 mJ/kg.

**Grenzen.** [Anatomische Untersuchungen an Graupapageien](https://pubmed.ncbi.nlm.nih.gov/37253450/) beschreiben Nerven und Papillen am Schnabel. [Versuche mit Tauben](https://pmc.ncbi.nlm.nih.gov/articles/PMC5633612/) unterscheiden Verschiebung und Drehung des Kopfes. [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) regten den Vergleich über mehrere Beispiele an. [Synaptische Energie](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivieren die Kostenrechnung. Keine dieser Studien liefert die hier verwendeten Halsparameter oder Umrechnungsfaktoren. Der Beobachter erfasst projizierte Verschiebungen. Er misst keinen Druck, deutet keine Absicht und ändert keine Haltung.

## Zwei Richtungen in einer Millisekunde

Bei 10,99 ms öffnete sich das Modellgelenk von 90° auf 180°. Die alte Rechnung setzte den neuen Winkel schon bei 10 ms an und erzeugte bei 11 ms zwei zusätzliche sensorische Impulse. Mit dem tatsächlichen Zeitstempel kamen die ersten neuen Impulse bei 12 ms. Der große Winkelsprung dient der Rechenkontrolle.

**Zwei Zeitkonstanten.** Der [Beobachter](src/HockAfferents.cs) hält jeden gemessenen Winkel bis zum nächsten Messwert. Für jeden Abschnitt einer Millisekunde berechnet er Öffnung und Schließung mit der Referenz vom Beginn dieser Millisekunde. Vor der Summierung zählt für jede Richtung nur der positive Anteil. Bei einer Änderung nach dem Anteil *p* der Millisekunde erhält der vorige Winkel das Gewicht (exp(*p*/10) − 1) / (exp(1/10) − 1) am Membraneingang. Die langsamere Referenz folgt den Winkeln mit einer Zeitkonstante von 60 ms. Impulse und Übertragung laufen weiter im Millisekundentakt. Eine Korrektur zum selben Zeitpunkt verlängert die Einwirkung nicht.

**[Bewegter Ast](tests/AngularExposureChecks.cs).** In einer separaten Geometrie verteilten wir die radiale Verschiebung nach dem Kontakt zu gleichen Teilen auf die Kompression des Ballens und die Verkürzung des Abstands zwischen Hüfte und Fuß. Beide Beinsegmente blieben gleich lang. Nach derselben Vorhersage erreichten zwei Annäherungen denselben Berührpunkt mit Geschwindigkeiten im Verhältnis 1 zu 5. Bei 200 Paaren blieb die Zeit der Hautmessung gleich. Nur die Gelenkmessung wurde entweder dem vorigen Takt oder ihrem tatsächlichen Zeitpunkt zugeordnet.

| Messabstand | Versatz | Geänderte Impulsfolgen nach Weiterleitung / 400 | Geänderte Anzahl / 400 | Umkehr der Energierangfolge / 200 bei drei Grenzen |
|---|---|---:|---:|---:|
| 1 ms | 0,25 ms | 34 | 2 | 23 / 11 / 2 |
| 1 ms | 0,75 ms | 117 | 8 | 51 / 21 / 13 |
| 5 ms | 0,75 ms | 116 | 8 | 35 / 9 / 5 |
| 25 ms | 0,75 ms | 102 | 0 | 16 / 3 / 1 |

Die letzte Spalte zählt Umkehrungen zuerst mit einer Toleranz von 10⁻¹⁰ J/kg, dann mit Mindestabständen von 0,1 und 1 mJ/kg in **beiden** Rechnungen. Bei 1 ms Messabstand und 0,75 ms Versatz blieb die Impulszahl bei 498. Der mittlere absolute Unterschied der Auffüllkosten betrug 0,515 mJ/kg. Mit Versatz lagen bei 250 ms die gespeicherte Wärme im Mittel um 0,0236 mJ/kg und die Wasserbilanz um 2,32 ng/kg niedriger. Bei 130 Annäherungen wechselte die Differenz der Wasserbilanz nach vollständiger Auffüllung und Verdunstung das Vorzeichen. Die [separate Bilanz](src/SkinSeries.cs) verwendet 40 ms Atemverzögerung.

**[Zwanzig simulierte Flüge](tests/HockReturnChecks.cs).** Beide Beobachter erhielten dieselben Druckwerte und gaben ihre Prognosen zur selben Zeit ab. Bei 0,75 ms Versatz und 25 ms Messabstand änderten sich acht Differenzen der Gelenksignale und keine Prognose. Im [lokalen Flugmodell](src/BirdMotion.cs) hat der linke Fuß bei zwei Sekunden Flugdauer bereits [44 ms Vorsprung](src/FlightMotor.cs). Bei allen zwanzig Flügen lag die erste gemessene Last vollständig auf dem linken Fuß. Damit fehlte die Variation zum Lernen. Bei 100 ms änderten sich neun Differenzen und achtzehn Prognosen. Der mittlere quadratische Fehler stieg leicht von 0,011329244 auf 0,011329319. Der Beobachter verändert weder Flugbahn noch Griff. Die Ursache eines sichtbaren Sprungs bleibt offen.

**Belege.** [Gelenkmessungen beim Huhn](https://pubmed.ncbi.nlm.nih.gov/1436491/) und [Landungen von Rosenköpfchen auf bewegten Stangen](https://pubmed.ncbi.nlm.nih.gov/40260591/) betreffen verschiedene Aspekte. [Synaptische Energie](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivieren getrennte Bilanzen. [Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Vergleich in einer zweiten Situation an. Aufteilung, Verstärkung, Verzögerungen und Kosten sind Modellannahmen. Eine entsprechende Kalibrierung am Bein eines Graupapageis fehlt.

## Der erste Kontakt mit dem Ast

Berührt eine Zehe den Ast bei **10,99 ms**, bleiben dem Gewebe bis zur nächsten Millisekunde 0,01 ms. Der [Beobachter](src/PadOnset.cs) rechnete bisher eine volle Millisekunde an. Ein kurzer Kontakt zwischen zwei Takten konnte ganz verschwinden. Bei einem Sprung der Kontakttiefe von null auf eins liegt der erste sensorische Impuls jetzt bei 15 ms. Bei Beginn um 10,00 ms bleibt es bei 14 ms.

Das [Gewebemodell](src/PlantarAfferents.cs) hält jede gemessene Tiefe bis zum nächsten Messwert. Die Verformung und ihre langsamere Referenz folgen der jeweiligen Dauer. Das gilt auch für den Vergleich ohne neuen Kontakt. Nervenimpulse, Weiterleitung und Kosten folgen weiterhin dem Millisekundentakt mit 0,5 µs Toleranz. Eine Korrektur zum selben Zeitpunkt verlängert den Kontakt nicht. Eine Lücke von mehr als 125 ms beendet die Messreihe.

**Unabhängige Kontrolle.** Jede Tiefenänderung Δ trägt nach *a* ms den Wert 15 Δ (exp(−*a*/60) − exp(−*a*/12)) zur Anregung bei. Die [Summe der Beiträge](tests/PadExposureChecks.cs) ergab in jedem Takt dieselben Signale je Fuß. Geprüft wurden auch 60 Kontakte von jeweils 0,8 ms bei kontaktlosen Taktgrenzen, zusätzliche Messwerte, Korrekturen und die Restaktivität eines früheren Kontakts.

**Bewegter Ast.** Nach derselben Vorhersage erreichte der Ast den Zehenballen bei 100 ms mit zwei Geschwindigkeiten im Verhältnis 1 zu 5. Wir kombinierten 10 Bewegungsdauern mit 20 Tiefen. Bei identischen Messwerten im Abstand von 1 ms verglichen wir die Zuordnung zum vorigen Takt mit dem tatsächlichen Versatz von 0,75 ms.

| 400 Verläufe bis 250 ms | Voriger Takt | Mit Versatz | Andere Zeiten oder Anzahl | Andere Anzahl |
|---|---:|---:|---:|---:|
| Sensorische Impulse | 12.691 | 12.674 | 379 | 75 |
| Weitergeleitete Impulse | 2.289 | 2.289 | 340 | 28 |

**Energie, Wärme und Wasser.** Wir veranschlagten je 1 mJ/kg für Aussendung, Ankunft und jede freigesetzte Einheit, dazu 0,5 mJ/kg je weitergeleitetem Impuls und 75 % Wirkungsgrad beim Auffüllen. Bei 34 von 200 Paaren kehrte sich die Reihenfolge der Energiekosten beider Geschwindigkeiten um. Mit dem Versatz sank der mittlere Energiebedarf zum Auffüllen der Speicher um 0,167 mJ/kg. Bei 250 ms lag die gespeicherte Wärme im Mittel um 0,036 mJ/kg niedriger und die Wasserbilanz um 44,7 ng/kg höher. Mit 40 ms Atemverzögerung wechselte die Differenz der Wasserbilanz in 144 Verläufen das Vorzeichen, bis Nachschub und Verdunstung abgeschlossen waren. Die Rechnung umfasst nur erfasste Impulse.

Bei [20 simulierten Landungen](tests/ConductionLandingChecks.cs) blieb die Ausgangshaltung gleich. Alle weiteren Messwerte erhielten denselben Versatz. Bei 1 ms Abtastabstand unterschieden sich bis 450 ms alle 20 Impulsfolgen nach der Weiterleitung. Nur drei Summen änderten sich. Der Beobachter beeinflusst weder Griff, Flug und Entscheidungen noch die Versorgung. Er erklärt keinen Sprung auf dem Bildschirm.

**Belege.** [Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) passen den Fußkontakt schnell an. [Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/40260591/) landeten auf schwingenden Stangen. [Energie an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Kühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) begründen getrennte Bilanzen. [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) regten an, denselben Zusammenhang in einer zweiten Situation zu prüfen. Die Konstanten sind Modellannahmen. Keine dieser Studien hat sie am Fuß eines Graupapageis gemessen.

## Was der dritte Impuls verrät

Eine schwächere Antwort auf den zweiten Impuls kann mindestens zwei Gründe haben. Das Nervenende setzt weniger Botenstoff frei oder die empfangende Zelle ist noch weniger empfindlich. Im [isolierten Fußmodell](src/PadSensitivity.cs) erfassen wir beides für jedes der drei Nervenenden getrennt. Für die Kosten des Botenstoffs zählt die Freisetzung. Die [Schaltzelle](src/PadConduction.cs) empfängt das abgeschwächte Signal.

**Zwei gleiche Antworten.** Vorrat und Empfindlichkeit beginnen bei eins. Ein Impuls setzt den verfügbaren Anteil *r* frei. Bei einer Empfindlichkeit *s* erhält die Schaltzelle *r × s*. Der Vorrat sinkt um 0,25 × *r*, die Empfindlichkeit um 0,25 × *r × s*. Beide Defizite klingen exponentiell ab. Wir gaben dem Vorrat eine Zeitkonstante von 80 ms und der Empfindlichkeit 20 ms, dann vertauschten wir die Zeiten. Bei jedem Abstand *d* in Millisekunden beträgt die zweite Antwort in beiden Fällen (1 − 0,25 exp(−*d*/80)) × (1 − 0,25 exp(−*d*/20)). Die freigesetzte Menge unterscheidet sich bereits.

**[Der dritte Impuls](tests/PadSensitivityChecks.cs)** trennt beide Modelle im untersuchten Bereich. Bei Abständen von 10 und dann 50 ms ergab langsames Auffüllen eine Antwort von 0,7574 gegenüber 0,7697. In umgekehrter Reihenfolge waren es 0,5933 gegenüber 0,5829. Unter allen 9.216 Paaren ganzzahliger Abstände von 5 bis 100 ms ergab langsames Auffüllen 4.445 Mal eine stärkere und 4.771 Mal eine schwächere dritte Antwort. Die gleichen Verlustanteile sind entscheidend. Mit 0,125 oder 0,375 für die Empfindlichkeit unterschied sich schon die zweite Antwort bei jedem geprüften Abstand.

**[Bewegter Ast](tests/SkinBalanceChecks.cs).** In 200 Anflugpaaren variierten wir die Geschwindigkeit bei Kontakt um den Faktor fünf. Kontaktzeit und endgültige Eindrücktiefe blieben gleich. Alle drei Leitungswege dauerten 3 ms. Nach 50 ms endeten neue Aussendungen. Wir verfolgten die restliche Aktivität bis 100 ms. Die ersten beiden Ergebnisspalten zählen die Impulse der Schaltzelle. Die letzte zählt Anflüge unter den 400 Beispielen.

| Empfindlichkeitsverlust pro Antworteinheit | Langsames Auffüllen | Schnelles Auffüllen | Gleiche Zahl, andere Zeitpunkte |
|---|---:|---:|---:|
| 0,125 | 999 | 1117 | 202 |
| 0,250 | 910 | 924 | 55 |
| 0,375 | 805 | 723 | 218 |

**Energie, Wärme und Wasser.** In der mittleren Zeile änderte das Tempo den Energieunterschied in 157 von 200 Paaren. Bei 361 Anflügen stimmten die Impulszahlen überein, während die Kosten der Freisetzung verschieden waren. Bei 0,001 J/kg pro freigesetzter Einheit und 75 % Wirkungsgrad brauchte das schnelle Auffüllen im Mittel 1,995 mJ/kg mehr. Bei einem festen Preis pro Ankunft sank der Unterschied auf 0,023 mJ/kg. Die Erholung der Rezeptoren selbst erhielt keinen eigenen Energiepreis.

Nach 100 ms blieben beim schnellen Auffüllen im Mittel 1,642 mJ/kg mehr Wärme und 72,9 ng/kg mehr Wasser im Modell. Nach vollständiger Verdunstung des noch ausstehenden Anteils waren es +1,247 mJ/kg und **−124,7 ng/kg**. In 273 Anflügen wechselte die Wasserdifferenz das Vorzeichen. Die Rechnung setzt für die Atmung 40 ms Verzögerung als Zeitkonstante an. Aus diesen winzigen simulierten Differenzen lässt sich kein Trinkbedarf ableiten.

**[Zwanzig simulierte Landungen](tests/ConductionLandingChecks.cs).** Wir verfolgten beide Füße über 400 ms. Die letzte Haltung trifft genau am Ende ein. Dort stoppten wir die Aussendung oder hielten die vorletzte oder letzte Haltung weitere 50 ms fest. In allen drei Fällen ließen wir anschließend noch 50 ms für ausstehende Signale. Die Zellen geben die Summen bei langsamem / schnellem Auffüllen für den Verlustanteil 0,25 an.

| Abtastabstand | Stopp am Ende | Vorletzte Haltung | Letzte Haltung |
|---|---:|---:|---:|
| 1 ms | 101 / 105 | 101 / 105 | 101 / 105 |
| 25 ms | 97 / 100 | 100 / 103 | 100 / 107 |
| 100 ms | 0 / 0 | 0 / 0 | 203 / 203 |

Beide Fortsetzungen dauerten gleich lang. Bei der gröbsten Abtastung löste der Sprung zur letzten Haltung eine Impulsfolge aus. Die Summen beider Modelle stimmten dabei überein. Auf 12 der 20 Wege unterschieden sich die Zeitpunkte. Wie sich der Fuß zwischen den Messungen bewegte, bleibt offen.

**Belege und Grenzen.** [Messungen im Hörsystem von Küken](https://pmc.ncbi.nlm.nih.gov/articles/PMC6579098/) zeigen eine postsynaptische Desensibilisierung. [Präsynaptische ATP-Messungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) verbinden den Energiebedarf mit dem Vesikelkreislauf. [Rosenköpfchen landeten auf schwingenden Stangen](https://pubmed.ncbi.nlm.nih.gov/40260591/). Daten zur Kühlung des gesamten Körpers stammen von [zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/). [Alex’ Übertragung auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/) regte den Vergleich verschiedener Geometrien an. Keine dieser Studien misst die Parameter am Fuß eines Graupapageis. Die Berechnung hat keinen Einfluss auf Bewegung, Entscheidungen oder Versorgung.

## Drei Signale an einem Fuß

Ein Fuß berührt einen bewegten Ast. Spielt es eine Rolle, welche Impulse gemeinsam eine Nervenzelle erreichen? Über zwei Gruppen von Simulationen hinweg hielten wir **in jeder Millisekunde** die Zahl der ankommenden Impulse und die Summe der synaptischen Freisetzung gleich. Nur die Verteilung innerhalb der Gruppen änderte sich.

**[Versuchsaufbau](src/PadConduction.cs).** Drei unterschiedlich empfindliche Nervenendigungen senden ihre [ursprünglichen Impulse](src/NeckAfferents.cs) an Kopien der Schaltzelle. In einer Gruppe brauchen alle drei Signale gleich lang, jeweils 3, 4 oder 5 ms. Jede Variante zählt doppelt. In der zweiten Gruppe verteilen wir die drei Laufzeiten auf alle sechs möglichen Arten. So kommt jede Laufzeit an jeder Endigung zweimal vor. Wir vergleichen die Summen der Ausgangsimpulse über jeweils sechs Durchläufe. Die Berechnung greift nicht in die Flugsteuerung ein.

**[Ein bewegter Ast](tests/PadConductionChecks.cs).** In 200 simulierten Anflugpaaren erreichte der Ast den Zehenballen zur gleichen Zeit und am Ende dieselbe Eindrücktiefe. Die Geschwindigkeiten beim Kontakt unterschieden sich aus gleicher Ausgangslage um den Faktor fünf. Wir erfassten die Tiefe jede Millisekunde. Nach 50 ms sperrten wir neue Impulse an den Endigungen und verfolgten die verbleibende Aktivität weitere 50 ms. Im Hauptvergleich war die Schwelle spannungsabhängig mit dem Faktor 0,25. Die Erholung folgte einer festen Zeitkonstante.

| Wirkung unterschiedlicher Laufzeiten | Anflüge von 400 |
|---|---:|
| Weniger Ausgangsimpulse | 37 |
| Mehr Ausgangsimpulse | 32 |
| Gleiche Anzahl, andere Zeitpunkte | 259 |
| Gleiche Anzahl und Zeitpunkte | 72 |

Insgesamt waren es 6.696 und 6.694 Impulse. Nach 50 ms unterschieden sich die Anzahlen bei 62 Anflügen. Nach Abklingen der Aktivität waren es 69. Nur 14 Anflüge gehörten zu beiden Gruppen. Bei aktivitätsabhängiger Erholung ergaben sich 6.936 und 6.986 Impulse. Selbst die Richtung des Unterschieds hängt vom Erholungsmodell ab.

**Was verpasst die Abtastung?** Wir begrenzten die Geschwindigkeitsänderung auf ein kurzes Intervall um den Kontakt. Innerhalb von ±*w* folgt die langsamere Bahn der schnelleren zum Zeitpunkt *t × [1 − 0,8 × (1 − (t/w)²)³]*. An beiden Grenzen treffen die Bahnen exakt zusammen. Wir begrenzen *w* auf die halbe Anflugdauer. Beim ersten Kontakt bleibt das Geschwindigkeitsverhältnis 1 zu 5. Wie oft ändert die Geschwindigkeit den Unterschied in der Impulszahl zwischen den beiden Laufzeitgruppen?

| Halbe Intervallbreite *w* | Abtastintervall | Paare mit veränderter Differenz von 200 |
|---|---:|---:|
| 1 ms | 1 ms | 0 |
| 5 ms | 1 ms | 21 |
| 10 ms | 1 ms | 38 |
| 20 ms | 1 ms | 45 |
| 5 ms | 5 ms | 0 |

In der letzten Zeile fällt der erste Messpunkt nach dem Kontakt genau auf das Ende der Abweichung. Verschieben wir die Abtastung um 1, 2, 3 oder 4 ms, erhalten wir **32, 31, 26 oder 7** Paare. Eine Null kann bedeuten, dass die gesamte Änderung zwischen zwei Messungen lag.

**[Zwanzig Landegeometrien](tests/ConductionLandingChecks.cs).** Für jeden Fuß erfassten wir die Zeit von der ersten Überlappung eines Ballens mit dem Ast bis zur ersten gemessenen Belastung. Bei einem Abtastintervall von 1 ms ergaben beide Gruppen jeweils 184 Ausgangsimpulse über 40 Fußintervalle. In einem Intervall stieg die Zahl, in einem sank sie. In elf weiteren Intervallen änderten sich bei gleicher Anzahl die Zeitpunkte. Bei 25 ms waren es noch sieben. Bei 100 ms enthielten nur sieben Intervalle einen vollständigen Rechenschritt.

**[Energie, Wärme und Wasser](src/HeatWaterBalance.cs).** Bei 331 Anflügen mit gleicher Impulszahl im Hauptvergleich unterschied sich der maximale Reservebedarf in 281 Fällen und die Wasserbilanz nach 100 ms in 188 Fällen. Wir verglichen Summen über je sechs Durchläufe mit einer Toleranz von 10⁻¹⁰ J/kg bzw. mg/kg. Bei 0,0005 J/kg je Ausgangsimpuls und 75 % Wirkungsgrad beim Auffüllen sparten die zwei Impulse über 2.400 Durchläufe im Mittel 0,56 µJ/kg zugeführte Energie. Nach 100 ms speicherte das Modell im Mittel noch 9,64 µJ/kg mehr Wärme. Nach Auffüllen der Reserve und Verdunstung blieben 0,35 µJ/kg weniger Wärme und 0,035 ng/kg mehr Wasser. Für eine längere Laufzeit setzen wir keine zusätzlichen Kosten an.

**Forschungsstand und Grenzen.** [Messungen am Sprunggelenk von Hühnern](https://www.sciencedirect.com/science/article/pii/030645229290374B) zeigen unterschiedliche Leitungsgeschwindigkeiten sensorischer Nervenfasern. [Rosenköpfchen landeten auf schwingenden Stangen](https://pubmed.ncbi.nlm.nih.gov/40260591/). Die [Kühlungsmessungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) beziehen sich auf den ganzen Körper. [Wie Alex Gelerntes auf neue Beispiele übertrug](https://pubmed.ncbi.nlm.nih.gov/1935007/), gab die Idee für den separaten Vergleich an Landegeometrien. Keine dieser Studien misst Laufzeiten oder Energiekosten im Fuß eines Graupapageis. Die Zahlenwerte sind Modellannahmen.

**Nachrechnen.** In einer separaten Arbeitskopie `./build.ps1 -Test` ausführen und nach `Window`, `Transit` und `Transit feet` suchen. Die [Geometrie](tests/SkinBalanceChecks.cs) umfasst zehn Dauern von 10 bis 100 ms und zwanzig Tiefen von 5 bis 100 % eines Ballenradius. `Window 0` steht für Änderungen über den gesamten Anflug. Im zusätzlichen Durchgang (`new True`) reichen die Dauern von 9 bis 99 ms und die Tiefen von 2,5 bis 97,5 %. Hier ergaben die beiden Gruppen 6.498 und 6.493 Impulse. Die kürzeren Änderungen folgen der oben beschriebenen Zeitanpassung auf der schnellen Bahn. Beim Geschwindigkeitswechsel bleiben die Laufzeiten, die Erholungsregel und der Abtasttakt innerhalb eines Vergleichs gleich.

## Eine Schwelle mit kurzem Gedächtnis

Können zwei Nervenzellen bei gleichem Eingang gleich oft und doch zu anderen Zeiten feuern? In einem [separaten Modell](src/RelayThreshold.cs) steigt die Schwelle mit der jüngsten Membranspannung. Ein Impuls setzt die Spannung zurück. Die Spannungsspur klingt auch während der vier folgenden stummen Schritte ab. Der ursprüngliche Schaltkreis behält seine feste Schwelle. Der Vergleich steuert keine Fußbewegung.

**Der bewegte Ast.** Die Geschwindigkeit änderte sich nach einer gemeinsamen Ausgangslage. In jedem der 200 Paare berührte die Haut das Holz zum selben Zeitpunkt und erreichte dieselbe Endtiefe. Die Geschwindigkeiten beim Kontakt standen im Verhältnis eins zu fünf. Wir erfassten den ersten Impuls in den folgenden 50 ms. Danach ließen wir in separaten Kopien noch unterwegs befindliche Impulse ankommen und stoppten neue Aussendungen. Nur die Schwelle der nachgeschalteten Zelle änderte sich. Alle drei Modelle erhielten dieselben synaptischen Signale.

| Schwelle | Annäherungen mit Impuls binnen 50 ms von 400 | Paare mit Antwort bei beiden Geschwindigkeiten | Davon erster Impuls bei der schnelleren Annäherung früher |
|---|---:|---:|---:|
| Ursprünglich, 1 | 352 | 174 | 171 |
| Spannungsabhängig, 1 + 0,25 A | 346 | 170 | 168 |
| Fest an der stationären Grenze, 4/3 | 327 | 160 | 157 |

Die Spur *A* folgt der Spannung mit der gleichen angenommenen Zeitkonstante von 10 ms wie die Membran. Bei konstantem Eingang *I* streben vor dem Zurücksetzen beide gegen *I*. An der Grenze gilt *I* = 1 + 0,25 *I*. Bei einer Geometriemessung alle 5 ms statt jeder Millisekunde sanken die letzten beiden Werte der mittleren Zeile auf 167 und 149.

**Kann eine feste Schwelle das nachbilden?** Anhand der Impulssumme aus 200 Annäherungen [wählten wir eine von 501 Konstanten](tests/AccommodationChecks.cs). Der nächste Wert ergab 571 Impulse gegenüber 570. Für 360 neue Annäherungen mit anderen Zeitspannen und Tiefen blieb die Schwelle bei rund 1,133. Die Summen lagen bei 984 und 981. In 289 Fällen feuerten beide Modelle innerhalb des Zeitfensters und erreichten insgesamt dieselbe Impulszahl. In 78 davon fiel der erste Impuls in unterschiedliche Millisekunden. Das betraf 36 langsame und 42 schnelle Annäherungen.

**Zeitauflösung.** Alle 78 Abweichungen betrugen einen Rechenschritt. Eine Berechnung des ersten Schwellenübertritts innerhalb jedes Schritts ergab für die variable Schwelle eine Spanne von 0,35 ms früher bis 1,08 ms später. Bei 156 der übrigen 211 Übereinstimmungen lagen die berechneten Zeitpunkte im selben Schritt mehr als 0,1 ms auseinander. Die Rechnung hält den Eingang pro Schritt konstant. Fehlende Messungen kann sie nicht rekonstruieren.

**[Zwanzig simulierte Flüge](tests/SkinRoute.cs).** Wir verwendeten dieselben Körperhaltungen und Beinsignale. Nach dem Abklingen der Restaktivität ergab die variable Schwelle pro Flug 3–11 Impulse weniger als die angepasste Konstante. Bei angenommenen 0,0005 J/kg je Impuls und 75 % Wirkungsgrad beim Auffüllen brauchte das Modell 0,0020–0,0073 J/kg weniger Energie. Nach Auffüllen und Verdunstung speicherte es 0,00125–0,00458 J/kg weniger Wärme und behielt 0,000125–0,000458 mg/kg mehr Wasser. Für die Schwellenanpassung selbst setzten wir keine zusätzlichen Kosten an.

**[Vor der Belastung](tests/PadOnsetChecks.cs).** Bei denselben 20 simulierten Landungen lieferten das angepasste feste und das variable Modell in jeweils sechs Fällen bei 1 ms und vier Fällen bei 25 ms an beiden Füßen Impulse vor der Lastmessung. Die Summen verdecken lokale Unterschiede. Bei 1 ms antworteten beide Modelle in 20 einzelnen Fußintervallen. In vier davon verzögerte die variable Schwelle den ersten Impuls. An einem weiteren Fuß trat nur bei der festen Vergleichsschwelle ein Impuls auf. Bei 100 ms war das Intervall bei keiner der 20 Landungen auf beiden Seiten auflösbar. Fehlende Intervalle gelten nicht als Stille.

**Befunde.** In [Hörneuronen von Küken](https://pmc.ncbi.nlm.nih.gov/articles/PMC3390778/) erhöhte Depolarisation die Schwelle. [Messungen am Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/36607222/) zeigen schnelle Antworten auf mechanische Veränderungen. Für [zwei australische Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) liegen Daten zur Kühlung des gesamten Körpers vor. Daraus ergeben sich keine Parameter für Graupapageienfüße. Die Prüfung an neuen Beispielen lehnt sich methodisch an [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) an. Sie untersucht die Modelle und lässt die Entscheidungen der Vögel unberührt.

## Ein Impuls in beiden Fällen

Ein Zehenpolster berührt den Ast erneut. Eine Schaltzelle feuert. Hätte sie das auch ohne den neuen Kontakt getan? Die [Hautschaltung](src/PadOnset.cs) verfolgt für jeden Fuß eine Kopie von der ersten Überlappung bis zur ersten gemessenen Belastung. Gewebeverformung, laufende Impulse, Synapsenzustand und Membranspannungen bleiben erhalten. Nur die neue Überlappung fehlt. Die [Anzeige](src/CareReading.cs) kann Restaktivität und den Zeitunterschied der ersten Impulse zeigen. Als Übereinstimmung zählt nur derselbe Ort in derselben Millisekunde. Die Ursache eines einzelnen Impulses bleibt offen.

**[Zwei Geschwindigkeiten am bewegten Ast](tests/PadResidualChecks.cs).** Eine erste Eindrückung um 65 % des Polsterradius dauerte 16 ms und endete 8 ms vor dem nächsten Berührpunkt. Wir kombinierten zehn Bewegungsdauern mit zwanzig Endtiefen und jeweils zwei Geschwindigkeiten. Wir verglichen die ersten 16 Modellschritte nach sichtbarer Überlappung. In den letzten beiden Zeilen variierten wir bei 200 neuen Paaren Tiefe und Dauer des ersten Kontakts, die Pause und die Annäherungswege.

| Erster Kontakt und Erholung | Beide stumm | Identische Impulse | Gleiche Zahl, andere Zeit | Mehr mit Kontakt |
|---|---:|---:|---:|---:|
| Gleichbleibender Kontakt, feste Erholung | 213 | 0 | 0 | 187 |
| Gleichbleibender Kontakt, Aktivität beschleunigt Erholung | 0 | 292 | 108 | 0 |
| Wechselnder Kontakt, feste Erholung | 182 | 163 | 9 | 46 |
| Wechselnder Kontakt, Aktivität beschleunigt Erholung | 179 | 162 | 9 | 50 |

In der zweiten Zeile feuerten beide Varianten in jedem Versuch genau einmal. Mit Kontakt kam der Impuls bei 31 langsamen und 77 schnellen Annäherungen **1–4 ms früher**. Bei 46 Paaren änderte sich der Zeitpunkt nur bei einer Geschwindigkeit. Wir wählten Zeitfenster und ersten Kontakt nach Vorversuchen. Die letzten beiden Zeilen zeigen, wie stark das Ergebnis vom Versuchsaufbau abhängt.

**Wärme und Wasser.** Bei diesen 108 Fällen hielt das Modell beim ersten Lastwert 0,00328–0,01560 J/kg mehr Wärme und 0,000380–0,000401 mg/kg mehr Wasser zurück. In getrennten Kopien stoppten wir die Erzeugung neuer Impulse. Laufende Impulse kamen noch an, die Reserven füllten sich wieder und die verzögerte Verdunstung klang ab. Der zusätzliche Energiebedarf betrug 0,00336–0,02450 J/kg. Der Wasserunterschied wechselte in allen Fällen das Vorzeichen. In die laufende Bilanz geht nur das Original ein.

**Grenzen.** Bei [20 simulierten Flügen](tests/HockReturnChecks.cs) kamen in der Kopie ohne neuen Kontakt bei 1 oder 25 ms Abtastabstand keine Impulse an und keine Schaltzelle feuerte im Messfenster. Bei 100 ms ließen sich auf keiner Strecke beide Zeitfenster bestimmen. Fehlende Intervalle bleiben unbekannt. Die Standardschaltung nutzt feste Erholung. Bewegung und Entscheidungen bleiben unverändert. [Messungen am Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/36607222/), [Versuche an Hörsynapsen](https://pubmed.ncbi.nlm.nih.gov/21409439/) und [Kühlung bei zwei Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Vorgänge. Für die Zeitkonstanten und Kosten fehlen uns Messwerte an Graupapageienfüßen.

## Wann die Erholung Energie kostet

Bei einem [bewegten Ast](tests/RefillChecks.cs) brauchte der Fuß beim schnelleren Anflug **weniger** Reserve, wenn die Kosten sofort bei der Freisetzung anfielen. Derselbe Anflug brauchte **mehr**, wenn die Kosten beim Wiederauffüllen anfielen. Für jede Geschwindigkeit erhielten beide Rechnungen dieselben Nervenimpulse.

| Nötige Anfangsreserve eines Fußes (J/kg) | Langsamer Anflug | Schneller Anflug |
|---|---:|---:|
| Bei der Freisetzung | 0,012301 | 0,012021 |
| Je zur Hälfte | 0,008906 | 0,009408 |
| Beim Wiederauffüllen | 0,006285 | 0,006818 |

Der Ast bewegte sich 100 ms lang. Beide Bahnen erreichten die Tangente zur Halbzeit und endeten mit einer Überlappung von 45 % des Ballenradius. Die Tabelle gilt für eine feste Erholungsrate. Von 200 Geschwindigkeitspaaren kehrte sich die Reihenfolge bei hälftiger Aufteilung 9 Mal und bei vollständiger Verlagerung 20 Mal um. Bei aktivitätsabhängiger Erholung waren es 11 und 21 Fälle. Viele Unterschiede waren klein. Sollten beide Abstände mindestens 0,0001 J/kg betragen, blieben bei vollständiger Verlagerung nur 3 beziehungsweise 4 Fälle.

**[Zwanzig simulierte Flüge](tests/SkinRoute.cs).** Nach zwei Sekunden lag die größere der beiden nötigen Fußreserven bei voller Verlagerung auf denselben Bahnen um 0,0629–0,0667 J/kg niedriger. Das Modell speicherte 0,0965–0,1015 J/kg weniger Wärme und 0,00126–0,00140 mg/kg mehr Wasser. Lokal standen noch 0,0992–0,1042 J/kg Arbeit aus. Nach 48 ms ohne neue Impulse an den Rezeptoren, aber mit den noch eintreffenden Signalen, waren es 0,0556–0,0579 J/kg. Nach vollständiger Erholung, Auffüllung der Reserven und Verdunstung stimmen die Gesamtsummen konstruktionsbedingt überein.

**[Rechnung](src/RefillTrial.cs).** Bei jeder Ankunft sinkt der Vorrat um ein Viertel des Freisetzungsgewichts. Die Erholung pro Millisekunde in Freisetzungseinheiten ergibt sich aus dem neuen Gewicht plus der vierfachen Abnahme des gesamten Defizits. Nur die 0,001 J/kg je Freisetzungseinheit verschieben sich zeitlich. Die Kosten von Aussendung, Ankunft und Weiterleitung behalten ihren Zeitpunkt. Die Fußreserven bleiben getrennt. Die getrennte Auswertung beginnt mit erholten Endigungen, verwirft Lücken und beeinflusst weder Bewegung noch Lernen.

**Belege.** [Messungen an Hippocampusneuronen von Nagern](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) zeigen einen erheblichen ATP-Bedarf der Endozytose. [Messungen im Hörsystem von Vögeln](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) betreffen die Erholung der Synapsen. Bei [zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurde die Kühlung des ganzen Körpers untersucht. Keine dieser Arbeiten misst die hier verwendeten Kosten oder Zeitverläufe am Fuß eines Graupapageis. Die Aufteilung und die Kopplung an den Vorrat sind Annahmen.

## Früher erholt und später wieder aufgefüllt

Beim ersten simulierten Flug erreichten alle 84 Nervenendigungen die Erholungsmarke **56 ms früher**, wenn die jüngste Aktivität ihre Erholung beschleunigte. Beide Energiespeicher waren aber erst **108 ms später** wieder voll. Im zweiten Modell setzten die Endigungen insgesamt mehr frei und die nachgeschalteten Zellen erzeugten 186 zusätzliche Impulse. Jedes Modell erhielt eine eigene Energiebilanz.

**[Zwanzig Flugpaare](tests/ActivityTerminalChecks.cs).** Über zwei Sekunden bei 40 Bildern pro Sekunde verwendeten beide Rechnungen dieselben Eindringtiefen der Zehenballen, Gelenkwinkel und ankommenden Impulse. Nach dem letzten Bild ließen wir in getrennten Kopien nur noch die bereits ausgesandten Impulse ankommen. Ab diesem Bild läuft die Zeit in der Tabelle. Eine Endigung erreicht die Marke, sobald mindestens 95 % ihres Vorrats verfügbar sind. Die Auswertung beginnt bei 48 ms.

| Messgröße | Feste Erholungsrate | Durch Aktivität beschleunigt |
|---|---:|---:|
| Alle Endigungen an der Marke | 221–224 ms | 163–171 ms |
| Beide Energiespeicher voll | 907–1.084 ms | 983–1.191 ms |

Auf jeweils derselben Route erholte sich die letzte Endigung 53–61 ms früher. Der letzte Speicher füllte sich 66–108 ms später. Die 159–187 zusätzlichen Impulse der nachgeschalteten Zellen und die größere Freisetzung erforderten 0,346–0,405 J/kg mehr Energie. Nach dem Auffüllen und der verzögerten Verdunstung blieben 0,216–0,253 J/kg mehr Wärme und 0,0216–0,0253 mg/kg weniger Wasser. Die Rechnung umfasst nur die modellierten Signale. In die Bilanz fließt der Energiebedarf der Freisetzung ein. Für die schnellere Erholung selbst setzen wir keine zusätzlichen Kosten an.

**Welche Endigungen sind entscheidend?** Allein die Umstellung der 12 Gelenkendigungen erklärte auf jeder Route 74–81 % der zusätzlichen Energie. Der Zeitpunkt, zu dem alle Endigungen die Marke erreichten, blieb dabei auf sämtlichen Routen gleich. Nur die 72 Hautendigungen umzustellen brachte 1–7 ms. Die Energiekosten addieren sich. Für die Zeit zählt die letzte Endigung.

**[Bewegter Ast](tests/SkinBalanceChecks.cs).** Bei 200 Paaren mit zwei Geschwindigkeiten traf ein einzelner Ballen jeweils zum gleichen Zeitpunkt auf den Ast. Die Eindringtiefe am Ende war gleich. In 64 Paaren kehrte sich mit dem Modellwechsel die Reihenfolge der Erholungszeiten um. Beim gesamten Energiebedarf geschah das nur einmal. Bei einer Bewegung von 10 ms und einer Eindringtiefe von einem halben Ballenradius lagen die Zeiten für die langsame und die schnelle Annäherung bei 218 und 224 ms mit fester Rate sowie 167 und 166 ms mit Aktivität. Eine Millisekunde entspricht einem Rechenschritt.

**Rechenweg.** Die [Vergleichsrechnung](src/NeckAfferents.cs) führt für jede Endigung einen eigenen Aktivitätswert. Jeder eintreffende Impuls erhöht ihn nach der Berechnung des vorangegangenen Intervalls um eins. Dazwischen klingt er mit einer Zeitkonstante von 40 ms ab. Nach *t* Millisekunden ohne weitere Impulse bleibt vom anfänglichen Defizit der Anteil `exp(−[t + 0,25 × 40 × A × (1 − exp(−t/40))]/80)`. *A* ist die Aktivität zu Beginn. Jede Ankunft verbraucht weiterhin ein Viertel des verfügbaren Vorrats. Wir verglichen die [Einzelschritte](src/PlantarAfferents.cs) mit einer Summe über alle Ankunftszeiten und die [spätere Erholung](src/SkinSeries.cs) mit 400 aufeinanderfolgenden Millisekunden. Bei sieben Routen wechselte das größte Defizit zwischen Haut und Gelenk, gemessen bei der letzten möglichen Ankunft und einen Schritt vor Erreichen der Marke.

**Befunde und Grenzen.** [Im Hörsystem von Hühnerembryonen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) kreuzten sich Erholungskurven nach unterschiedlicher Reizung. Die Antworten konnten während der Erholung auch steigen und wieder sinken. Unser Defizit sinkt ohne neue Impulse monoton. [Präsynaptische ATP-Messungen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) betreffen den Vesikelzyklus, [Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) die Kühlung des gesamten Körpers. Keine dieser Arbeiten liefert Parameter für Graupapageienfüße. Alle Zahlen im Modell beruhen auf Annahmen. Die Rechnung greift weder in Bewegung und Versorgung noch in Entscheidungen ein.

## Voller Energiespeicher und eine erschöpfte Endigung

In einem [Vergleich am bewegten Ast](tests/SkinRecoveryChecks.cs) traf dieselbe Hautstelle mit zwei Geschwindigkeiten auf das Holz. Beide Male kostete das Auffüllen der Speicher 0,0113133 J/kg. Die letzte Nervenendigung erreichte denselben Erholungswert nach 168 ms beim langsameren und nach 158 ms beim schnelleren Kontakt. Die Zeit beginnt, sobald in einer Kopie der Simulation keine neuen Rezeptorimpulse mehr entstehen.

**Was messen wir?** Bei jedem eintreffenden Impuls entspricht das Freisetzungsgewicht dem verfügbaren Anteil der [Endigung](src/PlantarAfferents.cs). Ein Viertel dieses Anteils wird anschließend verbraucht. Wir lesen das Defizit an jeder der [drei Endigungen pro Kanal](src/NeckAfferents.cs) ab. Bei 5 % Defizit sind in diesem Augenblick 95 % verfügbar. Wir senden keinen Testimpuls.

Die [getrennte Rechnung](src/SkinSeries.cs) wartet die 3 ms Leitungsverzögerung ab. Pro Fuß erfasst sie Mittelwert und größtes Defizit getrennt für 36 Hautendigungen und, sofern beobachtet, sechs Gelenkendigungen. Ohne weitere Impulse klingt jedes Defizit mit derselben angenommenen Zeitkonstante von 80 ms ab. Wir bestimmen die erste volle Millisekunde ab 48 ms, in der alle beobachteten Endigungen innerhalb einer gewählten Toleranz liegen. Ab 48 ms kann die nachgeschaltete Zelle in dieser Rechnung keinen weiteren Impuls mehr auslösen.

**Ein Ballen.** Wir verglichen 200 Paare mit gleichem Zeitpunkt des Erstkontakts und gleicher Überlappung am Ende. Nur ein Ballen wurde belastet. Nach 49 ms waren beide Energiespeicher in allen 400 Verläufen voll. In den 380 Verläufen mit Freisetzung erreichte das größte Defizit 46,7 %, während der Mittelwert des betroffenen Fußes unter 3,65 % blieb. In jedem dieser 380 Fälle lag mindestens eine Endigung noch über 5 %. In den übrigen 20 kam es zu keiner Freisetzung.

Bei höherer Kontaktgeschwindigkeit erreichte die letzte Endigung die 5 % in 94 Paaren früher, in 75 später und in 31 im gleichen Zeitschritt. In 32 Paaren unterschieden sich die Zeiten trotz gleichem Energieaufwand bis auf 10⁻¹⁰ J/kg. Im Eingangsbeispiel dauerte die Bewegung 100 ms. Die Überlappung erreichte 10 % des Ballenradius.

**[Zwanzig simulierte Flüge](tests/TerminalRecoveryChecks.cs).** Hier kehrte sich die Reihenfolge um. Alle 84 Endigungen lagen schon innerhalb der 5 %, als beide Speicher noch Energie benötigten. Auf jeder Strecke lag die letzte Endigung in der Haut.

| Maß der Erholung | Zeit seit dem letzten Bild |
|---|---:|
| Alle Endigungen bei höchstens 10 % Defizit | 165–169 ms |
| Alle Endigungen bei höchstens 5 % Defizit | 221–224 ms |
| Alle Endigungen bei höchstens 1 % Defizit | 350–353 ms |
| Beide Energiespeicher voll | 907–1.084 ms |

Ab der 5-%-Marke benötigte das Modell noch 1,066–1,469 J/kg. Nach Abzug des gemeinsamen Hintergrunds ergaben Stoffwechselwasser und verzögerte Verdunstung einen weiteren Nettoverlust von 0,0815–0,1067 mg/kg Wasser. Die gespeicherte Wärme sank um 0,163–0,213 J/kg. Wir prüften diese Änderungen mit [einzelnen Millisekundenschritten](tests/SkinRecoveryChecks.cs).

[Hörsynapsen von Küken](https://pubmed.ncbi.nlm.nih.gov/21409439/) erholten sich mit mehreren Geschwindigkeiten und abhängig von der vorherigen Aktivität. [Präsynaptische Messungen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) zeigten einen Zusammenhang zwischen ATP-Verbrauch und Vesikelzyklus. [Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) untersuchten die Kühlung des ganzen Körpers. Daraus ergeben sich keine Messwerte für Graupapageienfüße. Die Toleranzen dienen nur dem Vergleich. Bewegung und Versorgung bleiben unverändert.

## Zwei Füße mit unterschiedlicher Erholungszeit

In den [ersten 48 ms](#impulse-auf-dem-weg-zur-synapse) nach einem simulierten Flug kosteten die letzten Nervensignale Energie. Die Wasserbilanz blieb in beiden Kopien gleich, weil beide Füße die verfügbare Leistung zum Auffüllen der Speicher voll ausschöpften. Was passiert, wenn ein Speicher zuerst voll ist?

Wir verfolgten [zwei Kopien jeder der 20 Flugbahnen](tests/SkinRecoveryChecks.cs). Am Flugende erhielten beide keine neuen Rezeptorimpulse mehr. Die erste verarbeitete ausstehende Signale, die Kontrollkopie verwarf sie. Wir verglichen die Änderungen der Wasserbilanz ohne den gemeinsamen Grundumsatz. Ein positiver Wert bedeutet, dass die erste Kopie etwas mehr Wasser behielt.

| Zeit nach Flugende auf der ersten Strecke | Differenz der Wasserbilanz |
|---|---|
| 0–829 ms | Unter der Rechenschwelle von 10⁻¹⁰ mg/kg |
| 830–874 ms | Positiv |
| 875–1.060 ms | Negativ |
| 1.061–1.092 ms | Wieder positiv |
| 1.093 ms bis zum Ende des Vergleichs bei 2.448 ms | Negativ |

**Warum zweimal?** Wenn die Kontrollkopie den ersten Speicher gefüllt hat, kann die andere Kopie noch Energie für diesen Fuß aufwenden. Stoffwechselwasser entsteht sofort, die Verdunstung folgt verzögert. Am zweiten Fuß kann sich der Ablauf wiederholen. Auf den 20 Strecken trat der erste Unterschied nach 604–1.077 ms auf. Zehn Strecken zeigten zwei positive Zeiträume. In einer gesonderten Rechnung verteilten wir nach 48 ms das verbleibende Energiedefizit jeder Kopie gleichmäßig auf beide Füße. Alle 20 Strecken zeigten dann nur einen positiven Zeitraum. Der Endwert der Wasserdifferenz blieb bis auf 10⁻¹⁰ mg/kg gleich.

**Einfluss der Verzögerung.** Bei gleichem Ausgangszustand nach 48 ms änderten wir die Reaktionszeit für die nächsten sechs Sekunden. Bei sofortiger Verdunstung blieb die Differenz stets null oder negativ. Bei Zeitkonstanten von 10, 40 und 160 ms kam es jeweils auf zehn Strecken zu einem zweiten Anstieg, bei 320 ms nur noch auf drei.

**Separater Versuch am [bewegten Ast](#ein-bewegter-ast-zwischen-zwei-messungen).** Nach der gemeinsamen Anfangsbeobachtung änderten wir die Geschwindigkeit. Bei 34 von 200 Paaren ergab die Wasserbilanz nach 298 ms die umgekehrte Rangfolge der beiden Geschwindigkeiten wie nach der Erholung. Bei 299 ms waren in allen Fällen beide Speicher voll. Bei 314 ms war die Reihenfolge noch in 15 Paaren umgekehrt. Gleichstände zählten nicht als Umkehr. Den Messpunkt bei 2.298 ms prüften wir gegen die Grenzwerte für Energie, Wärme und Wasser.

Die [separate Rechnung](src/SkinSeries.cs) fasst [Millisekunden mit gleicher Zufuhr](src/HeatWaterBalance.cs) zusammen. Für beide Kopien prüften wir 2.401 Zeitpunkte pro Strecke anhand einzelner Schritte. Pro Fuß stehen bis zu 1 W/kg bei 75 % Wirkungsgrad zur Verfügung. Je zugeführtem Joule entstehen 0,125 mg Wasser, 0,1875 mg verdunsten mit einer Zeitkonstante von 40 ms. Erst die Verdunstung führt 2 J/mg Wärme ab. Das sind Modellannahmen. [Präsynaptischer ATP-Verbrauch](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden auf verschiedenen Ebenen untersucht. Die Zeitwerte sind für Graupapageien nicht belegt. Durst, Fressen und Bewegungen bleiben unverändert.

## Impulse auf dem Weg zur Synapse

Angenommen, die Rezeptoren der Haut und der Beingelenke senden keine neuen Impulse mehr. Ein Impuls auf dem Weg zur Synapse kann noch ankommen. Selbst ohne weitere Ankünfte kann der verbleibende synaptische Strom eine Schaltzelle über die Schwelle bringen. Wir [kopierten die Kanäle](src/SkinSeries.cs) an 71 Zeitpunkten auf jedem von 20 simulierten Flügen. Bewegung und Messverlauf blieben unverändert.

**Die ersten 3 ms.** Mit der festen Verzögerung im Modell kann der nächste neue Impuls frühestens im vierten Schritt eintreffen. Für 1.400 Zeitpunkte ließen sich die Kopien mit den [nachfolgenden Messungen](tests/SkinContinuationChecks.cs) vergleichen. Ankünfte, Freisetzungsgewichte und Impulse der Schaltzellen stimmten in allen 8.400 Vergleichen über zwei Füße und drei Zeitschritte überein. In 1.217 Zeitfenstern sendeten die Rezeptoren bereits neue Impulse. In einem gesonderten Paar von Messreihen führte ein geänderter Beinwinkel im vierten Schritt zu zwei zusätzlichen Ankünften. Die ersten drei Schritte blieben gleich.

**Nach 3 ms.** Die Kopien liefen ohne neue Rezeptorimpulse weiter. Bei 213 von 1.420 Ausgangszuständen feuerte eine Schaltzelle nach Ablauf der Verzögerung, zuletzt nach 13 ms. In fünf davon kam während der gesamten Fortsetzung kein Impuls mehr an. Die Zeitfenster überlappen sich. Diese Rechnung beschreibt den Schaltkreis unter einer Annahme. Spätere Bewegungen lassen sich daraus nicht vorhersagen.

**Energie, Wärme und Wasser.** Eine zweite Kopie verwarf die verbleibenden Signale, behielt aber beide Energiedefizite und die ausstehende Verdunstung bei. Die Tabelle zeigt mittlere Unterschiede über 20 Strecken. Die Energiezufuhr umfasst das vollständige Auffüllen der Speicher. Die Wärme- und Wasserbilanz endet nach 48 ms. Dann reicht der verbleibende Strom im Modell für keinen weiteren Impuls aus.

| Flugzeit | Strecken mit Impuls der Schaltzelle nach 3 ms | Zusätzliche Zufuhr (J/kg) | Zusätzlich gespeicherte Wärme (J/kg) | Wasserdifferenz (mg/kg) |
|---|---:|---:|---:|---:|
| 0,25 s | 3 | 0,004000 | 0,003492 | +0,000246 |
| 1,00 s | 0 | 0,003452 | 0,002566 | −0,000012 |
| 1,75 s | 18 | 0,007905 | 0,006119 | +0,000095 |
| 2,00 s | 1 | 0,010221 | 0,007666 | 0 |

Bei der Zwei-Sekunden-Marke brauchten beide Füße auf allen Strecken bereits die volle Nachlieferung für die folgenden 48 ms. Die zusätzlichen Impulse verbrauchten Reserven. Wasserbildung und Verdunstung blieben in beiden Kopien gleich. Mit den angenommenen 75 % Wirkungsgrad, 0,125 mg/J Stoffwechselwasser und 0,1875 mg/J verzögertem Verlust ergäbe sich nach vollständiger Erholung und Verdunstung eine mittlere Wasserdifferenz von −0,000639 mg/kg.

In dieser [Rechnung](tests/SkinContinuationChecks.cs) beginnt jeder Fuß mit 4 J/kg und kann zum Auffüllen 1 W/kg aufnehmen. Die angenommenen Kosten in J/kg betragen 0,001 pro ausgesendetem Impuls, 0,001 × (1 + Freisetzungsgewicht) pro Ankunft und 0,0005 pro Impuls der Schaltzelle. Die Zeitkonstante der Atemreaktion beträgt 40 ms. Pro mg verdunstetes Wasser rechnen wir mit 2 J.

[Hörneuronen von Küken](https://pubmed.ncbi.nlm.nih.gov/20826669/) zeigen veränderliche Schwellen und nichtlineare Summation. Hier ist die Schwelle fest. [ATP-Verbrauch an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen andere Systeme. Verzögerungen und Kosten sind Modellannahmen. Die Rechnung läuft offline und ist für Graupapageien nicht kalibriert.

## Was ein Impuls freisetzt

Gleiche Impulszahlen können unterschiedliche Mengen an synaptischer Freisetzung verbergen. In [200 Paaren mit bewegtem Ast](tests/SkinReleaseChecks.cs) berührte das Zehenpolster das Holz jeweils zum gleichen Zeitpunkt mit zwei unterschiedlichen Geschwindigkeiten. Bei 38 Paaren stimmten nach 250 ms die Zahlen der ausgesandten, eingetroffenen und weitergeleiteten Impulse überein. **Bei zehn dieser Paare unterschied sich die Freisetzung.** Wir hielten die letzte Überlappung eine weitere halbe Sekunde konstant. Die drei Anzahlen stimmten innerhalb aller 38 Paare weiterhin überein. Die Freisetzung unterschied sich jetzt bei 17 Paaren.

Bei einem Paar kehrte sich die Reihenfolge um. Die Bewegung dauerte 10 ms, die Überlappung erreichte 40 % des Polsterradius. Nach 250 ms zählten wir auf beiden Bahnen 16 ausgesandte, 15 eingetroffene und vier weitergeleitete Impulse. Beim schnelleren Kontakt kostete das vollständige Auffüllen für die bis dahin gezählten Signale 0,000478 J/kg weniger. Nach 750 ms lagen die Zahlen jeweils bei 28, 28 und fünf. Jetzt kostete der schnellere Kontakt 0,000026 J/kg mehr.

Der [Sinneskanal](src/NeckAfferents.cs) leitet jeden Impuls mit 3 ms Verzögerung weiter. Das Gewicht *w* einer Freisetzung entspricht dem verfügbaren Anteil. Die Ankunft verbraucht ein Viertel dieses Anteils. Das Defizit klingt mit einer Zeitkonstante von 80 ms ab. Wir zählen jedes neue Gewicht einmal. Die verbleibende Leitfähigkeit wirkt weiter auf die Relaiszelle. Die [Offline-Rechnung](src/SkinSeries.cs) erfasst diese Gewichte für jeden Fuß getrennt und kann auch die Gelenksignale einbeziehen.

| [20 simulierte Flüge](tests/HockReturnChecks.cs) von je zwei Sekunden | Feste Kosten je Ankunft | Anteil abhängig von der Freisetzung |
|---|---:|---:|
| Kosten je Ankunft (J/kg) | 0,002 | 0,001 + 0,001 × *w* |
| Höchste erforderliche Anfangsreserve eines Fußes (J/kg) | 1,19825 | 0,81176 |
| Strecken über angenommenen 1 J/kg je Fuß | 10 | 0 |

**Welchen Anteil hat der zeitliche Verlauf?** Die zweite Formel senkt die Gesamtkosten, sobald *w* unter eins fällt. In einer [Kontrollrechnung](tests/SkinRoute.cs) blieben ihre Gesamtkosten je Fuß und Signalquelle gleich. Wir ersetzten jedes Gewicht durch den Mittelwert seiner Quelle über die gesamte Strecke. Gegenüber diesen gleichmäßigen Kosten erhöhten die einzelnen Gewichte den Reservebedarf auf drei Strecken und senkten ihn auf 17. Gespeicherte Wärme und Nettowasserbilanz lagen nach zwei Sekunden auf allen 20 Strecken niedriger. Nur die Kontrollrechnung nutzt den Mittelwert, der spätere Beobachtungen voraussetzt.

[Versuche an kultivierten Rattenneuronen](https://pubmed.ncbi.nlm.nih.gov/24529383/) verknüpften einen großen Teil des aktivitätsabhängigen ATP-Bedarfs mit dem synaptischen Vesikelzyklus. [Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen die Verdunstungskühlung. Freisetzungsregel, Kosten und Atemverzögerung sind Modellannahmen. Beide Rechnungen lassen die gesamte Flugmuskelarbeit offen und beeinflussen keine Bewegung. Eine Kalibrierung für Graupapageien fehlt.

## Sichtbare Zehen bei unbekannter Last

Nach einer [seitlichen Verschiebung](research.de.md#kürzeres-rutschen-auf-dem-eigenen-ast) kann das Modell die Zehen am Ast verorten, auch wenn sich die Kraft nicht bestimmen lässt. Bisher löschte diese Lücke die Hautsignale. Der [Hautschaltkreis](src/PadOnset.cs) erhält nun die Gewebereaktion und bereits unterwegs befindliche Impulse, solange sich die endgültige Haltung überprüfen lässt. Eine fehlende Druckmessung unterbricht weiterhin die Lernfolge für die Rückkehr der Last. Die [visuelle Zuordnung](src/FeatherRenderer.cs) nutzt die angepassten Fußpositionen zum Aufnahmezeitpunkt.

Wir simulierten [dieselbe Flügelbewegung](tests/ShiftedSoleChecks.cs) mit zwei Verfahren. Beide passten die Füße an den Ast an. Nur eines prüfte die Reichweite der Beine vor der Wahl des Versatzes. Aus den sichtbaren Endpunkten der Glieder rekonstruierten wir alle 24 Ballenmitten in 14 Bildern im Abstand von 25 ms. Die Zählung umfasst die letzten 250 ms ab der ersten Korrektur. Jede Zeile steht für eine Simulation.

| Platzierung und Skalierung | Hautimpulse gesendet / angekommen / weitergeleitet | Haut und Gelenke zusammen | Energie für vollständige Erholung (J/kg) | Gespeicherte Wärme am Ende (J/kg) | Wasseränderung am Ende (mg/kg) |
|---|---:|---:|---:|---:|---:|
| Langer Versatz, 1× | 125 / 125 / 21 | 248 / 248 / 32 | 1,01333 | 0,91486 | −0,01632 |
| Langer Versatz, 2× | 124 / 124 / 20 | 256 / 254 / 33 | 1,04067 | 0,93536 | −0,01632 |
| Kurze Verschiebungen, 1× | 4 / 4 / 0 | 156 / 156 / 20 | 0,63733 | 0,63372 | −0,01589 |
| Kurze Verschiebungen, 2× | 4 / 4 / 0 | 156 / 156 / 20 | 0,63733 | 0,63372 | −0,01589 |

Bei den kürzeren Verschiebungen erreichten alle vier Hautimpulse die Synapsen, ohne eine Schaltzelle zum Feuern zu bringen. Die Gelenksignale lösten 20 Impulse in den Schaltzellen aus. Die Bewegung zwischen den Bildern bleibt unbekannt. Schon eine Korrektur innerhalb eines Bildes kann das Signal verändern.

Die [separate Rechnung](tests/SkinBalanceChecks.cs) beginnt mit vollen Vorräten. Die Energie umfasst das vollständige Auffüllen für die gezählten Haut- und Gelenksignale. Wärme und Wasser enthalten den Grundumsatz einmal bis zum letzten Zeitschritt. Spätere Ankünfte und Muskelarbeit bleiben außen vor. [Landungen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/), [Energie an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen unterschiedliche Messgrößen. Die [angenommenen Kosten und Verzögerungen](#ein-vorrat-für-den-gesamten-flug) sind für Graupapageien nicht kalibriert.

## Ein Vorrat für den gesamten Flug

Ein einzelnes Fenster von 250 ms zeigt, was dieser Abschnitt bei vollen Speichern kosten würde. Bei acht solchen Rechnungen starten die Füße achtmal mit vollen Speichern. Die [fortlaufende Rechnung](src/SkinSeries.cs) übernimmt jetzt das Energiedefizit jedes Fußes und die noch ausstehende Verdunstung des Körpers. Überlappende Abfragen ergänzen nur neue Millisekunden. Bei einer Lücke, einem Sensorneustart oder unzureichendem Vorrat kann die Reihe nicht fortgesetzt werden. Die Rechnung läuft offline und kann keinen Flug stoppen.

**[Zwanzig simulierte Flüge](tests/HockReturnChecks.cs).** Für jede zwei Sekunden lange Strecke erfassten wir die Signale der Haut und der Beingelenke. Bei angenommenen 1 J/kg pro Fuß reichte der Vorrat für jedes einzelne Fenster. Bei durchgehender Erholung über die Fenstergrenzen hinweg **überschritten zehn der zwanzig Strecken diesen Vorrat**. Zur Auswertung aller Strecken wiederholten wir die Rechnung mit 4 J/kg pro Fuß. Alle Werte beziehen sich auf dieselbe Körpermasse.

| Messgröße | Acht Neustarts | Fortlaufende Rechnung |
|---|---:|---:|
| Größter benötigter Anfangsvorrat eines Fußes über alle Strecken | 0,982 J/kg | 1,19825 J/kg |
| Netto-Wasserverlust nach zwei Sekunden | Auf allen 20 Strecken geringer | 0,1041 bis 0,1161 mg/kg mehr |
| Energiezufuhr für die gezählten Signale nach vollständiger Erholung | Gleich | Gleich |

Eine [unabhängige Rechnung](tests/SkinRoute.cs) prüfte alle zusammenhängenden Abschnitte in ganzzahligen Einheiten von 1/4000 J/kg. Jeder Fuß konnte pro Millisekunde drei Einheiten zurückgewinnen. Die Entnahme setzt voraus, dass die Energie vor der Auffüllung dieses Schritts vorhanden ist. Die ausstehende Verdunstung summierten wir getrennt für jede frühere Energiezufuhr. Abfragen alle 25 ms nach dem ersten Fenster und alle 250 ms ergaben identische Werte.

**[Bewegter Ast](tests/SkinSeriesChecks.cs).** Nach jeder der unten beschriebenen 400 Annäherungen hielten wir die Endgeometrie weitere 250 ms konstant. In 355 Fällen sendeten die Hautrezeptoren weitere Impulse. In 229 Fällen lag der durchgehend benötigte Vorrat über beiden Einzelschätzungen. Bei einem Polster ergaben sich getrennt 0,03975 und 0,02875 J/kg, fortlaufend 0,067 J/kg. In 380 Fällen waren nach 500 ms sowohl die gespeicherte Wärme als auch die Netto-Wasserbilanz bei fortlaufender Rechnung niedriger.

Wir verwendeten 75 % Wirkungsgrad, eine Atemzeitkonstante von 40 ms und Kosten von 0,001, 0,002 und 0,0005 J/kg für Aussendung, Ankunft und Weiterleitung eines Impulses. [Messungen von ATP an Synapsen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) und [Wärme- und Wassermessungen bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Größenordnungen. Die Zahlen sind für Graupapageien nicht kalibriert. Die Rechnung erfasst ausgewählte sensorische Signale. Die Arbeit der Flugmuskeln bleibt außen vor.

## Ein bewegter Ast zwischen zwei Messungen

Zehenballen und Ast können sich zur gleichen Zeit am gleichen Ort mit unterschiedlicher Geschwindigkeit berühren. In [200 simulierten Paaren](tests/SkinBalanceChecks.cs) startete der Ast aus der Ruhe, erreichte den Ballen nach der halben Zeit und hielt bei derselben Endtiefe an. Beim ersten Kontakt war er auf einer Bahn fünfmal so schnell wie auf der anderen. Wir änderten die Bewegung nach dem gemeinsamen Ausgangswert in einem getrennten radialen Querschnitt. Kein Vogel wählte oder flog diese Bahnen.

Jeder Tiefenwert galt bis zur nächsten Abtastung. Die Referenz erfasste jede Millisekunde. Drei Messungen während der Bewegung ergaben für beide Bahnen die gleiche Eingabe. In **186 von 200 Paaren** unterschätzten sie bei beiden die Energiekosten. Eine zusätzliche Messung nahe dem Beginn des letzten Viertels senkte den mittleren absoluten Fehler von 0,01945 auf 0,00749 J/kg. Bei 400 Bahnen half sie 355 Mal, änderte 44 Mal nichts und erhöhte einmal den Fehler.

| Vergleich beider Messreihen im Millisekundentakt | Paare |
|---|---:|
| Schnellerer Kontakt kostete mehr Energie | 159 |
| Gleiche Kosten | 38 |
| Schnellerer Kontakt kostete weniger | 3 |

**Die Reihenfolge der Wasserbilanzen kann sich umkehren.** Wir erfassten gesendete, eingetroffene und weitergegebene Impulse in einem Zeitfenster von 250 ms. Beide Seiten begannen mit vollem Speicher. Bei sieben Paaren wechselte die Differenz der Wasserbilanzen ihr Vorzeichen, als wir die ausstehende Auffüllung und Verdunstung einrechneten. Die Rechnung berücksichtigt nur bereits erfasste Ereignisse. Pro zusätzlichem J/kg Stoffwechselenergie stieg die gespeicherte Wärme unter den gewählten Annahmen um 0,625 J/kg und die Wasserbilanz sank um 0,0625 mg/kg.

Im Kontrolllauf verdunstete das zusätzliche Wasser sofort. Die Speicher füllten sich im gleichen Tempo wie zuvor. Eine der sieben Umkehrungen blieb bestehen. Am Ende des Messfensters konnten die Speicher noch teilweise entleert sein.

Die [getrennte Rechnung](src/HeatWaterBalance.cs) nimmt einen Wirkungsgrad von 75 % beim Auffüllen und eine Zeitkonstante von 40 ms für die Atmung an. [Untersuchungen zur lokalen Energieversorgung an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [zur Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen andere Systeme und Größenordnungen. Die Kosten und Verzögerungen hier sind Modellannahmen. Messwerte vom Graupapagei liegen uns dafür nicht vor.

**Kontaktprüfung.** Durch Rundung lagen 1.641 von 5.043 exakten Berührpunkten knapp im Holz. Der [Hautsensor](src/PadOnset.cs) verwirft nun Überlappungen bis zu 10⁻¹⁴ eines Ballenradius. Verschiebungen um 10⁻¹² Radien erkannte er im gesamten Raster. In [20 getrennten Flugsimulationen](tests/HockReturnChecks.cs) sendeten die Hautkanäle zwischen 1,55 und 1,80 s jeweils 34 bis 77 Impulse. Beim Zusammenführen mit den Beinsignalen fiel der Grundumsatz nur einmal an. Druck und Bewegung blieben unverändert.

## Bevor der Fuß Gewicht trägt

Im [Flugmodell](research.de.md#welcher-fuß-trägt-zuerst-gewicht) beginnt die Belastung der beiden Füße bei einem Flug von zwei Sekunden mit 44 ms Abstand. Wann erreichen die weichen Zehenballen im Modell das Holz? Auf [20 simulierten lokalen Strecken](tests/PadOnsetChecks.cs) lagen die ersten gemessenen Überschneidungen der Füße bei 1 ms Auflösung **17 bis 41 ms auseinander**. Bei beiden Füßen trat die Überschneidung vor dem ersten positiven Lastwert auf.

Der [neue Schaltkreis](src/PadOnset.cs) erfasst an jeder der acht Zehen die Mittelpunkte dreier weicher Glieder in der [endgültigen Haltung](src/Plumage.cs). Wir berechnen, welcher Anteil des jeweiligen Ballenradius in den radialen Querschnitt des Astes hineinragt. Am Astende zählt auch der Abstand zur Schnittfläche. Diese Näherung erfasst weder die gesamte Hautoberfläche noch Kräfte oder den genauen Kontaktzeitpunkt. Die Krallen liefern hier kein Signal.

Jeder Messwert gilt ab seiner Erfassung. Eine Gewebereaktion mit 12 ms Zeitkonstante und ein Referenzwert mit 60 ms Zeitkonstante treiben drei sensorische Endigungen pro Ballen an. Ihr Eingang beträgt das Zwölffache der positiven Differenz. Jeder Ballen besitzt eigene verzögerte Synapsen und eine Schaltzelle. Das sind Modellannahmen. [Hochgeschwindigkeitsaufnahmen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) unterscheiden Fuß- und Krallenbewegungen beim Kontakt. Sie liefern keine Kalibrierung dieser simulierten Rezeptoren für Graupapageien.

| Messabstand | Reihenfolge erkennbar | Überschneidung an beiden Füßen vor der Last | Davon mit Schaltimpuls auf beiden Seiten bis zur ersten gemessenen Last |
|---|---:|---:|---:|
| 1 ms | 20 / 20 | 20 / 20 | 12 / 20 |
| 25 ms | 19 / 20 | 20 / 20 | 9 / 20 |
| 100 ms | 7 / 20 | 0 / 20 | Kein auswertbares Paar |

Wir behielten jede 25. oder 100. Messung desselben Anflugs. Bei 25 ms verglichen wir die Gelenkgeometrie zusätzlich mit den unabhängig berechneten Zehenpositionen. Für jeden Fuß zählen wir vom ersten erkannten Überlappen bis einschließlich der ersten gemessenen Last. Ein in dieser Zeit eintreffender Impuls kann auf ein früheres Signal zurückgehen.

Die [Anzeige](src/CareReading.cs) grenzt den Beginn zwischen der letzten freien und der ersten überlappenden Messung ein. Im selben Intervall bleibt die Reihenfolge unklar. Erscheinen Überschneidung und Belastung erstmals zusammen, bleibt auch das Signal dazwischen unbekannt. Der Schaltkreis erfasst nur den eigenen Ast. Drucksignale, festgelegte Landereihenfolge und Bewegungsentscheidungen bleiben unverändert.

## Ein Beinsignal im Flug

Liefert ein Bein noch Signale, wenn keine Zehe Gewicht trägt? Bei [zwei simulierten Flügen](tests/HockAfferentChecks.cs) in entgegengesetzte Richtungen erfassten wir alle 25 ms die Haltung. Pro Flug gab es 52 überlappende Zeitfenster von je 250 ms, in denen bei keiner der elf Messungen eine Zehe erkennbar belastet war. In allen 52 Fenstern kamen sensorische Impulse aus beiden Beinen an. In 38 Fenstern pro Flug feuerte in jedem Bein mindestens eine Schaltzelle. Kontakte zwischen den Messungen bleiben unbekannt.

Die [neue Messung](src/HockAfferents.cs) erfasst den Winkel zwischen den beiden Beingliedern in der [endgültigen Haltung](src/FeatherRenderer.cs). Bei [72 Korrekturen am Ast](tests/ShiftedSoleChecks.cs) stimmte der Winkel mit einer unabhängigen Rechnung aus dem Abstand zwischen Hüfte und Fuß überein. Bei einem getrennten oder überdehnten Glied entfällt die Messung dieses Beins. Eine Lücke von mehr als 125 ms löscht seine Signalspur.

[Messungen an Hausenten](https://pubmed.ncbi.nlm.nih.gov/5500993/) unterschieden die Antworten von Muskelspindeln und Sehnenorganen. Im Modell dient der Gelenkwinkel als Näherung für Dehnung. Es misst weder Muskellänge noch Sehnenkraft. Für Graupapageien fehlt uns eine Kalibrierung dieser Parameter.

* x steht für den Öffnungswinkel geteilt durch 180°. Jede Millisekunde folgt ein Referenzwert r dem Wert x mit einer Zeitkonstante von 60 ms. Die Kanäle für Öffnen und Schließen erhalten die positiven Anteile von 2x + 32(x − r) und 2(1 − x) − 32(x − r).
* Jeder Kanal hat [drei Endigungen und eine Schaltzelle](src/NeckAfferents.cs). Die Übertragung dauert 3 ms. Ein Sprung von 90° auf 110° und sein Spiegelbild ergaben bei vertauschten Richtungen dieselben Impulszeiten. Vier Abtastfolgen enthielten jeweils den Zeitpunkt des Sprungs. Die [Anzeige](src/CareReading.cs) bewertet die letzten 250 ms mit 1 pro Aussendung, 2 pro Ankunft und 0,5 pro Impuls der Schaltzelle.

**Zeitverlauf und Wärme.** In einer [separaten Rechnung](src/HeatWaterBalance.cs) starteten beide Gelenke bei 90°. Nach 250 ms öffnete sich das erste auf 110°. Das zweite folgte mit einer Verzögerung von 0 bis 249 ms in Schritten von 1 ms. Für die nächsten 250 ms ergaben sich 39 Gruppen mit mindestens zwei Versuchen, in denen die Ereigniszahlen und die Impulse über die Fenstergrenzen hinweg übereinstimmten. In 33 Gruppen unterschied sich der Höchstwert der gespeicherten Wärme. Zwei Beispiele stammen aus derselben Gruppe.

| Verzögerung | Wärme am Ende (J/kg) | Höchstwert (J/kg) | Wasseränderung am Ende (mg/kg) |
|---|---:|---:|---:|
| 95 ms | 0,06450 | 0,06975 | −0,015375 |
| 170 ms | 0,06450 | 0,06450 | −0,015375 |

Das Rechenbeispiel verwendet 0,001 J/kg pro Kosteneinheit, keinen Grundverbrauch an Sauerstoff, 4 J und 0,5 mg Stoffwechselwasser pro ml Sauerstoff, 0,25 W/kg mechanische Leistung, 0,5 W/kg trockene Wärmeabgabe und 0,25 mg/kg/s Verdunstung bei 2 J/mg. Sonstige Wasserflüsse sind null. Diese Annahmen verändern weder Reserven noch Entscheidungen oder Bewegungen.

## Ein Signal aus dem Hals

Wie weit gibt der Hals bei einem simulierten Kontakt auf dem Ast nach? Die [Darstellung](src/FeatherRenderer.cs) übergibt die passive Verschiebung des Kopfes in Modelleinheiten an [vier Richtungskanäle](src/NeckAfferents.cs). Eine aktive Kopfdrehung und hypothetische Wege liefern dafür keine Eingabe.

Jede Richtung hat drei simulierte sensorische Endigungen mit Verstärkungen von 32, 64 und 128 pro Modelleinheit. Sie vergleichen die Verschiebung mit einem Referenzwert, der sich mit einer Zeitkonstante von 60 ms anpasst. Beim Nachlassen der Belastung verwendet das Modell seine bisherige Zeitkonstante von 50 ms. Getrennte [Synapsen mit Leitungsverzögerung](src/PlantarAfferents.cs) übertragen Impulse an eine Schaltzelle. Ein Messwert wirkt erst auf die folgenden Schritte. Nach mehr als 125 ms Unterbrechung, einem Wechsel der Kamerarichtung oder einer neuen Sitzung des anderen Vogels beginnt die Messung von vorn.

Im [Rechentest](tests/NeckAfferentChecks.cs) blieb der Kopf 350 ms um 0,05 Modelleinheiten verschoben. Der zugehörige Kanal sendete 17 Impulse, die Schaltzelle feuerte viermal. In 300 ms Entlastung sendete der Gegenkanal 15 Impulse, seine Schaltzelle feuerte zweimal. In allen vier Richtungen stimmten die Zahlen bei Messabständen von 1, 20 und 100 ms sowie bei unregelmäßiger Abtastung überein. Alle Reihen erfassten Beginn und Ende der Belastung. Änderungen dazwischen können unbemerkt bleiben.

[Versuche mit Tauben auf einer bewegten Sitzstange](https://pmc.ncbi.nlm.nih.gov/articles/PMC5633612/) erfassten Kopf, Körper und Stange getrennt. Die Tiere stabilisierten den Kopf bei Drehungen besser als bei Verschiebungen. Hier erfassen wir nur die projizierte Verschiebung durch die Kontaktberechnung. Zeitkonstanten, Verstärkungen und Zellzahlen sind Modellannahmen. Die Anzeige steuert keine Bewegung.

## Vier frühe oder vier späte Impulse

Zum Zeitpunkt der Prognose trugen alle acht Zehen gleiche Anteile der Last. Pro Zehe hatte es vier Impulse der Schaltzellen gegeben. Hilft ihr Zeitpunkt vorherzusagen, welche Zehen 250 ms später mehr Last tragen?

Der [sensorische Schaltkreis](src/PlantarAfferents.cs) erfasst die Kanäle für steigenden und sinkenden Druck, bevor der nächste Zeitschritt ihre Daten überschreibt. Die [neuen Verbindungen](src/GripRelay.cs) nutzen die Differenz der Impulszahlen pro Zehe. Eine zweite Schätzung berücksichtigt zusätzlich, wie sich diese Differenz zwischen den ersten und letzten 125 ms ändert. Beide beginnen mit Gewicht null und lernen aus der anschließenden Lastverteilung. Gleiche Signale an allen Zehen heben sich auf.

Bei [64 simulierten Griffen](tests/GripRelayChecks.cs) verlagerte sich die Last zwischen den Füßen. Beim ersten neuen Griff verschob sie sich **innerhalb jedes Fußes**. Stärke und Dauer der anfänglichen Druckänderung waren ebenfalls neu. In getrennten Durchläufen lernten die Verbindungen entgegengesetzte Zuordnungen. Jede Zahl mittelt vier erste Prognosen über beide Zuordnungen und beide Zeitlagen. Der Fehler ist die halbe Summe der absoluten Abweichungen aller acht Anteile in Prozent.

| Impulse pro Zehe beim neuen Griff | Nur Zähldifferenz | Mit Zeitpunkt, gleiche Zuordnung | Mit Zeitpunkt, umgekehrte Zuordnung |
|---|---:|---:|---:|
| 0 | 10 % | 10 % | 10 % |
| 2 | 10 % | 5,002 % | 14,998 % |
| 4 | 10 % | 0,004 % | 19,996 % |

Die letzte Verteilung zu wiederholen ergab 10 % Fehler. Das [bisherige Gewebemodell](src/GripForecast.cs) erreichte bei vier Impulsen 8,924 % und 11,076 %. Bei gleicher Zuordnung half der Zeitpunkt. Bei umgekehrter Zuordnung verdoppelte sich der Fehler gegenüber einer Wiederholung der letzten Verteilung fast. Wir haben die Impulszahlen gezielt aufeinander abgestimmt. Die Werte gelten nur für diese Rechnung.

Die [Anzeige](src/CareReading.cs) vergleicht alle vier Prognosen auf der Ebene der acht Zehen. Eine Bildkorrektur kann einen noch unbestätigten Lernschritt verwerfen. Die Gewichte bleiben im Sitzungsspeicher und steuern keine Bewegung. Die Aufteilung bei 125 ms, der Faktor 0,95 je informativem Zeitfenster und die Ridge-Strafe von 1 sind Modellannahmen. [Pepperberg prüfte Alex mit Objektpaaren außerhalb des Trainings.](https://pubmed.ncbi.nlm.nih.gov/16812572/) Wir übernahmen die Frage der Übertragung. Die Studie liefert keine Zeitparameter für die Füße.

## Signale nach dem Abheben

Ein Impuls aus dem Kanal für steigenden Druck kann ankommen, wenn die Zehe den Ast schon verlassen hat. Bei **14 von 72 simulierten Kontakten** erzeugte dieser Kanal sogar nach dem letzten belasteten Intervall einen neuen Impuls. Der [Sensor](src/PlantarAfferents.cs) vergleicht die Gewebeverformung mit einem langsameren Referenzwert. Die Differenz kann positiv bleiben, während beide Werte abklingen. Ein Impuls allein belegt keinen fortbestehenden Kontakt.

Wir [wiederholten jeden Anflug](tests/UnloadedTransmissionChecks.cs) mit einer früheren Belastung derselben Zehe über 20 ms. Nun feuerte der Kanal für sinkenden Druck nach allen 72 Kontakten. Auch die frühere Belastung allein löste in allen 72 entsprechenden Zeitfenstern Impulse dieses Kanals aus. Der Astkontakt erhöhte ihre Zahl in 51 Fällen. In 21 Fällen blieb sie gleich. Eine Änderung der Anfluggeschwindigkeit nach der Prognose änderte bei vorheriger Belastung in 2 von 48 Vergleichen die Gesamtzahl der späteren sensorischen Impulse.

Die [Bilanz](src/HeatWaterBalance.cs) vergleicht nun zwei Fälle ab derselben Millisekundengrenze. In einem fällt der Druck auf null, im anderen enden die neuen sensorischen Impulse. Beide Kopien behalten die Impulse auf der Leitungsbahn und den Zustand der Schaltzellen. Liegen beide Gewebewerte an allen Polstern unter 1/32, beträgt die stärkste Anregung höchstens 24/32. Ohne Druck kann sie die Schwelle nicht mehr erreichen. Die Rechnung wartet die letzten Ankünfte ab und prüft die Eingänge der Schaltzellen. Reicht die Reserve eines Fußes nicht aus, bleibt das Ergebnis offen.

| Erholung an der Synapse | Größter zusätzlicher Energiebedarf (J/kg) | Zusätzlich gespeicherte Wärme (J/kg) | Differenz der Wasserbilanz (mg/kg) |
|---|---:|---:|---:|
| Fest | 0,05128 | 0,03205 | −0,003205 |
| Aktivitätsabhängig | 0,05703 | 0,03564 | −0,003564 |

Jede Zeile zeigt den Fall mit dem größten Mehrbedarf nach beiden Belastungen. Wir behielten die [bisherigen Kostenannahmen](#was-von-einer-berührung-bleibt) bei. In beiden Modellen lag der Mehrbedarf in 29 Fällen über der Summe der beiden Einzeleffekte und in 43 darunter. Wir prüften jede Prognose mit 400 ms ohne Druck und berücksichtigten auch ausstehende Auffüllung und Verdunstung.

[Messungen in der Schnabelhaut von Enten](https://pubmed.ncbi.nlm.nih.gov/36607222/) zeigen eine rasch adaptierende Impulsantwort bei Änderungen des mechanischen Reizes. Daraus lassen sich keine Zeiten oder Kosten für den Fuß eines Graupapageis ableiten. Die Rechnung läuft separat und lässt Flug und Griff unverändert.

## Welche Druckspur bekommt mehr Gewicht?

[Die neue Verbindung](src/GripForecast.cs) lernt, drei Verteilungen über 24 Druckpunkte zu kombinieren. Die Eingänge sind das letzte Druckmuster, die schnellere Gewebereaktion und die langsamere Anpassung. Ihre Gewichte sind anfangs gleich, bleiben nichtnegativ und ergeben zusammen eins. Jede Vorhersage wird mit den ursprünglich verwendeten Gewichten bewertet. Erst danach kann das Ergebnis die nächste Vorhersage beeinflussen.

Der [sensorische Schaltkreis](src/PlantarAfferents.cs) liefert alle 250 ms seiner internen Uhr eine Stichprobe. Ein Zwischenwert steht erst beim Eintreffen der zweiten Messung zur Verfügung. Die Anzeige kennzeichnet die Interpolation. Eine Unterbrechung verwirft ausstehende Beobachtungen. Wiederholte Bilder liefern keine zusätzliche Evidenz. Pro aussagekräftigem Beispiel erhalten ältere quadratische Fehler den Faktor 0,95. Die quadratische Abweichung von gleichen Gewichten geht mit 0,0001 ein. Das sind Modellannahmen. Die Gewichte bleiben im Arbeitsspeicher und haben keinen Einfluss auf Bewegungsentscheidungen.

### Erste Vorhersage bei einem anderen Griff

Im [separaten Versuch](tests/GripForecastChecks.cs) verlagerte sich der Druck bei 96 Vorhersagen zwischen den Füßen. Dann löschten wir den bisherigen Gewebeverlauf und behielten die Gewichte. Diesmal verlagerte sich der Druck **innerhalb jedes Fußes** zwischen gegenüberliegenden Zehen. Beide Füße trugen durchgehend gleich viel. Auch die Stärke der Druckschwankung änderte sich. Die Tabelle zeigt den ersten Fehler je neuem Muster in Prozent der normierten Verteilung.

| Richtung im Intervall | Gelernte Gewichte | Gleiche Gewichte | Letztes Muster wiederholen |
|---|---:|---:|---:|
| Beibehalten | 1,65 % | 5,22 % | 9,00 % |
| Umgekehrt | 15,25 % | 12,31 % | 9,00 % |

Die gleiche Erfahrung half im ersten Fall und schadete im zweiten. In einer eigenen Reihe mit Richtungswechsel erreichte der Fehler bei Vorhersage 49 einen Wert von 16,36 %. Bei Vorhersage 96 lag das gesamte Gewicht auf dem letzten Druckmuster. Der Fehler betrug immer noch 12 %.

## Wenn die Füße vom Gedächtnis abweichen

Ein Fuß trug vor und nach einer Messlücke 75 % zum gesamten Drucksignal bei. Die Vorhersage aus dem jüngsten Verlauf lag noch bei 50 %. Die [Anzeige](src/CareReading.cs) trennt jetzt die gemessene Änderung der Verteilung vom Vorhersagefehler.

Das [Griffgedächtnis](src/GripContinuity.cs) speichert eine Kopie der Gewebeverformung und der langsameren Referenz, die in die [Sinneszellen](src/PlantarAfferents.cs) eingehen. Jede Spur liefert eine Schätzung für die nächste Verteilung über 24 Punkte. Wir teilen jedes Muster durch seine Summe und halbieren die Summe der absoluten Differenzen. Halbieren sich alle Signale, bleibt die Verteilung gleich. Das Maß sagt daher nichts über die Stärke des Griffs aus.

In der [separaten Rechnung](tests/GripComparisonChecks.cs) stieg der Anteil eines Fußes in 100 ms von 50 auf 75 %. Wir erfassten Anfang und Ende des Anstiegs und maßen nach einer Lücke von 100 ms erneut. Alle Werte sind Prozentangaben. Die letzten drei Spalten zeigen Vorhersagefehler.

| Nächster Anteil | Gemessene Änderung | Jüngster Verlauf | Gewebe | Langsame Referenz |
|---:|---:|---:|---:|---:|
| 75 | 0 | 25 | 2,88 | 14,27 |
| 50 | 25 | 0 | 22,12 | 10,73 |
| 60 | 15 | 10 | 12,12 | 0,73 |
| 87,5 | 12,5 | 37,5 | 15,38 | 26,77 |

Welche Schätzung am nächsten lag, hing vom nächsten Messwert ab. In 64 Fällen stimmten beide Gewebespuren bei vier Abtastfolgen mit einer unabhängigen Rechnung für denselben linearen Anstieg überein. Eine Folge hatte unregelmäßige Abstände. Der jüngste Verlauf hält den letzten Wert zwischen zwei Messungen fest und kann sich mit der Abtastfolge ändern. In der Lücke entstehen keine zusätzlichen Impulse oder Schritte. Der Vergleich bleibt im Arbeitsspeicher und hat keinen Einfluss auf Bewegungsentscheidungen.

[Blaugenick-Sperlingspapageien passten ihre Zehen und Krallen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Messungen am Sprunggelenk von Hühnern zeigten rasch adaptierende Nervenfasern](https://pubmed.ncbi.nlm.nih.gov/1436491/). Die Studien betreffen andere Arten und Gewebe. Die Zeitkonstanten von 12, 60 und 250 ms sind Modellannahmen. Für die Zehenballen von Graupapageien fehlt uns eine Kalibrierung.

## Nach dem letzten eintreffenden Impuls

In einer Simulation war eine Zehe seit 5 ms belastet. In einer Kopie stoppten wir die Erzeugung neuer Impulse. Keiner war mehr unterwegs. Trotzdem feuerten Relaiszellen nach Ablauf von 3 ms noch zweimal, zuletzt nach 5 ms. Bei einem Verbrauch von 12/4096 J/kg pro Impuls und 75 % Wirkungsgrad erforderten diese beiden Impulse weitere 0,0078125 J/kg zur Auffüllung der Speicher.

[Die neue Rechnung](src/HeatWaterBalance.cs) beginnt bei der letzten vollständigen Millisekunde. Sie verfolgt in beiden Füßen eintreffende Impulse, synaptische Freisetzung und Relaisaktivität. Nach der Laufzeit von 3 ms kann der Antrieb jeder Relaiszelle nur noch abklingen. Sobald alle Antriebe unter der Schwelle liegen, kann das [Membranmodell](src/PlantarAfferents.cs) diese Schwelle nicht mehr erreichen. Die Rechnung prüft die örtlichen Reserven jede Millisekunde. Reichen sie nicht aus, entfällt die Schätzung. Eine Entlastung könnte neue Impulse auslösen und wird separat betrachtet.

Wir [wiederholten 216 Anflüge auf einen bewegten Ast](tests/QuietTransmissionChecks.cs) mit und ohne vorherige Belastung derselben Zehe für 20 ms. Nach 9, 15 oder 22 ms ab Anflugbeginn stoppten wir die Impulserzeugung. Jede Zeile zählt Fälle mit mindestens einem Relaisimpuls **mehr als 3 ms nach dem Schnitt**.

| Vorbelastung | Feste Erholung | Aktivitätsabhängige Erholung | Unterschiedliche Zahl später Impulse |
|---|---:|---:|---:|
| Ohne | 104 | 104 | 0 |
| Mit | 32 | 123 | 122 |

In allen 122 Fällen mit abweichender Anzahl war der Wert bei aktivitätsabhängiger Erholung höher. Die Vorbelastung allein ergab bei allen drei Zeitpunkten die gleiche Anzahl später Impulse in beiden Modellen. Eine nachträgliche Änderung der Anfluggeschwindigkeit änderte die Anzahl bei aktivitätsabhängiger Erholung in nur einem von 144 Vergleichen je Zeile. Für alle 864 Durchläufe berechneten wir die Membranspannungen zusätzlich direkt aus den Sendezeiten.

Bei vier von 24 gesonderten Durchläufen mit beiden Füßen fehlte nach zwei Sekunden noch Energie. Nach sechs Sekunden stimmten die schrittweise berechneten Energie-, Wärme- und Wasserbilanzen in allen 24 Fällen mit der Prognose überein. Bei konstanter Verdampfungswärme entspricht die verbleibende Änderung der gespeicherten Wärme der Energiezufuhr abzüglich Anfangsdefizit und Verdunstungskühlung. Nur das Anfangsdefizit hat bereits Wärme freigesetzt.

Arbeiten über [Hörsynapsen bei Küken](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/), [ATP-Verbrauch an Nervenendigungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Teile des Modells. Die Zeiten und Kosten sind Modellannahmen. Vergleichbare Messungen am Fuß eines Graupapageis fehlen uns. Die Rechnung läuft getrennt und steuert weder Bewegung noch Entscheidungen.

## Was von einer Berührung bleibt

Eine kurze Belastung endete, bevor der Fuß den bewegten Ast erreichte. Kann der erste Kontakt den Energiebedarf des nächsten verändern? Wir verglichen zwei Modelle für die [Energiereserve jedes Fußes](src/HeatWaterBalance.cs). Im ersten erholt sich die Synapse mit fester Rate. Im zweiten beschleunigen kürzlich eingetroffene Impulse die Erholung vorübergehend. Beide erhalten [dieselben fünf Drucksignale](src/PlantarAfferents.cs). Wir rechnen die Varianten getrennt ab.

[Der Vergleich](tests/FootTransmissionChecks.cs) umfasst 126 simulierte Anflüge. Jeder lief einmal allein und einmal nach 20 ms Druck auf dieselbe Zehe. Wir berechneten auch die erste Belastung allein. Bei allen 252 Verläufen mit Landung stieg mit schnellerer Erholung die Summe der Freisetzungsgewichte. In 126 Verläufen blieb die Zahl der Impulse der nachgeschalteten Zellen gleich. Auch ein stärkeres Signal kann unter der nächsten Schwelle bleiben.

Für jeden Verlauf zogen wir das Ergebnis bei fester Erholung von dem bei aktivitätsabhängiger Erholung ab. Dann zogen wir vom gemeinsamen Effekt beide Einzeleffekte ab. **In 84 von 126 Paaren blieben zusätzliche Impulse der nachgeschalteten Zellen übrig.** In den übrigen 42 änderte sich nur die Freisetzung. Eine Änderung der Anfluggeschwindigkeit beeinflusste den Kostenunterschied in 14 von 168 Vergleichen mit einem Anflug bei konstanter Geschwindigkeit.

| Wechselwirkung nach Abzug beider Kontrollen | Kleinster Mehrbedarf | Größter Mehrbedarf |
|---|---:|---:|
| Energie zum Auffüllen (J/kg) | 0,00179 | 0,01150 |
| Gespeicherte Wärme (J/kg) | 0,00112 | 0,00719 |
| Nettoänderung des Wassers (mg/kg) | −0,000112 | −0,000719 |

Die Rechnung enthält die ausstehende Auffüllung und die verzögerte Verdunstung nach dem 144-ms-Verlauf. Für Aussendung, Ankunft, Freisetzungsgewicht und nachgeschalteten Impuls setzten wir 1, 2, 4 und 12 Einheiten an. Eine Einheit entspricht 1/4096 J/kg, der Wirkungsgrad beträgt 75 %. Aufprallwärme bleibt außen vor.

Bei 64 separaten Lastwechseln stimmten die vorhergesagten Reserven und Körperbilanzen mit der passenden Eingabe überein. In 32 Fällen hatte das 250-ms-Fenster bereits ältere Werte überschrieben. Ein Intervallmittel liefert keinen Anfangswert für einen Druckverlauf. Bereits unterwegs befindliche Impulse können weiterhin eintreffen.

[Hörsynapsen beim Küken](https://pubmed.ncbi.nlm.nih.gov/21409439/), [präsynaptischer ATP-Verbrauch](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern Anhaltspunkte für unterschiedliche Modellteile. Die Zahlen stammen aus der Simulation. Entsprechende Messungen am Fuß eines Graupapageis fehlen uns. Die Rechnung läuft offline und greift nicht in Flug oder Griff ein.

## Zwei weitere Signale im Fuß

Bei einem simulierten Kontakt kosteten die drei ursprünglichen Druckkanäle vor und nach einer kleinen Änderung der Anfluggeschwindigkeit je 9,5 Einheiten. Mit zwei zusätzlichen Zellgruppen stieg der Wert im selben Vergleich von 28,5 auf 38,5 Einheiten. Beide reagieren auf anhaltenden Druck, erreichen ihre Schwelle aber bei unterschiedlicher Belastung.

Die [optionale Berechnung für jeden Fuß](src/HeatWaterBalance.cs) erfasst das Aussenden, die Ankunft und die Weiterleitung der [Impulse](src/PlantarAfferents.cs). Bei Entlastung und beim Lastwechsel auf den anderen Fuß stimmten alle 16 Vorhersagen mit dem anschließend fortgeführten Signalverlauf überein. Gesonderte Prüfungen erfassten die Ankunft bereits unterwegs befindlicher Impulse, nachdem keine neuen mehr ausgesendet wurden.

Für die [bewegliche Auflage](tests/FullPadChecks.cs) verglichen wir 102 Referenzkontakte mit 204 Varianten, bei denen sich die Geschwindigkeit nach der ersten Vorhersage änderte. Die zusätzlichen Gruppen erhöhten den Aufwand in allen 306 Durchläufen. Der **Unterschied zur Referenz** änderte sich nur in zwei Vergleichen. Beide begannen mit 190 Pixeln/s und einer Stoßzahl von 0,5. Kein Unterschied wechselte das Vorzeichen.

Der größte Zuschlag betrug 48 Einheiten. Wir gewichten Aussenden, Ankunft und Weiterleitung mit 1, 2 und 0,5. Bei 1/4096 J/kg je Einheit und 75 % Wirkungsgrad erfordert das Auffüllen zusätzlich 0,015625 J/kg. Nach Erholung und verzögerter Verdunstung bleiben im Modell etwa 0,00977 J/kg mehr Wärme gespeichert und 0,000977 mg/kg mehr Wasser gehen verloren. Wärme aus dem Aufprall ist ausgeklammert.

Studien zum [Energieumsatz an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und zur [Kühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivieren einzelne Teile der Rechnung. Schwellen, Kosten und Atemverzögerung sind Modellannahmen. Uns fehlen dafür Messwerte vom Graupapagei. Die Rechnung steuert weder Flug noch Griff.

## Nach dem Ende des Drucks

Bei [Kontakt 569 auf dem bewegten Ast](tests/ReturnedRailChecks.cs), Versatz 0,375 ms, Reihenfolge 0, Zyklus 0, war der Druck nach 19 ms verschwunden. Beim [Fortrechnen der Gewebe- und Membranzustände](src/PlantarAfferents.cs) ohne weitere Last entstanden noch drei Aussendungen, drei Ankünfte und zwei Impulse der Schaltzellen. Zusammen sind das zehn Signaleinheiten. Die bisherige Prognose betrug 0,33. Mit dem gelernten Anteil ergaben sich 9,61.

Die [Bilanz](src/HeatWaterBalance.cs) berücksichtigt die zehn tatsächlich beobachteten Einheiten. Nach den Modellannahmen benötigt die Erholung 0,003255 J/kg und erzeugt 0,002035 J/kg Wärme. Der Nettowasserverlust beträgt 0,000203 mg/kg. Die Prognose selbst verbraucht keine Energiereserven.

Eine zweite Last kann die Schätzung verfälschen. Oben sind zwei Druckimpulse beim höchsten Rückkehrtempo zu sehen. Bei 24 ms ist nur der erste bekannt. Unten zeigen gestrichelte Linien die bis 56 ms beobachteten Kosten, Punkte die Prognosen vor dem möglichen zweiten Impuls. Im schattierten Teil bleibt die zweite Last aus.

![Die Prognosen beginnen gemeinsam, gehen über 16 Kontakte auseinander und bleiben acht weitere Kontakte nach Wegfall der zweiten Last über null.](return-pressure.svg)

[Nervenendigungen im Entenschnabel reagierten bei Beginn und Ende des mechanischen Reizes](https://elifesciences.org/articles/84179). [Blaugenick-Sperlingspapageien passten den Griff beim Aufsetzen an](https://pubmed.ncbi.nlm.nih.gov/31385573/). Andere Versuche untersuchten [den ATP-Verbrauch an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Wasserverlust durch Verdunstung bei australischen Papageien unter Hitze](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Reaktion eines Graupapageis auf diese Lasten wurde damit nicht gemessen.

## Eine Millisekunde später

![Der Kanal für Druckanstieg feuert in den ersten beiden Fällen nach 16 ms, in den anderen beiden nach 17 ms. Die Streifen zeigen, bei welchem Versatz sich die Kosten ändern.](entry-phase.svg)

In [Fall 89](tests/ReturnedRailChecks.cs) nähert sich ein Punkt einer bewegten Stütze. Nach der letzten Beobachtung wechselt eine zusätzliche Relativbeschleunigung bei 3 ms das Vorzeichen. Der Kontakt verschiebt sich von 4 auf 4,011706 ms, das Tempo sinkt von 240 auf 239,205 mm/s. Hier entsprechen 1000 Pixel einem Meter. Die vier Zeilen zeigen den Ausgangsfall, die Zeitänderung allein, die Tempoänderung allein und beide zusammen.

Oben steht V für die Spannung des Druckanstiegssensors vor dem Zurücksetzen, geteilt durch seine Schwelle V*. Bei 16 ms senkt allein die Tempoänderung diesen Wert von 1,00298 auf 0,99965. Der erste Impuls t1 verschiebt sich um einen Schritt. Die spätere Aussendung bei 26 ms entfällt. Drei Aussendungen, drei Ankünfte und zwei Impulse der Schaltzellen weniger senken die Kosten Σ über 96 ms von 29 auf 19. Die Streifen zeigen für jeden Versatz φ die Differenz zum Ausgangsfall. Grau bedeutet Gleichstand. Bei einer gemeinsamen Verschiebung um eine halbe Millisekunde kosten beide Kontakte 28,5 Einheiten.

Unter den [Modellannahmen](src/HeatWaterBalance.cs) senken zehn Einheiten weniger den Energiebedarf zum Ausgleich um 0,003255 J/kg, die Wärme um 0,002035 J/kg und den Nettowasserverlust nach der Erholung um 0,000203 mg/kg. Nur eingetretene Ereignisse gehen in die Bilanz ein.

[Blaugenick-Sperlingspapageien passen ihre Fußbewegung beim Aufsetzen an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Rezeptoren im Sprunggelenk von Hühnern können bei Reizbeginn kurz reagieren](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Synaptische Aktivität benötigt lokale ATP-Produktion](https://pubmed.ncbi.nlm.nih.gov/24529383/). [Zwei australische Papageienarten verloren bei Hitze mehr Wasser durch Verdunstung](https://pubmed.ncbi.nlm.nih.gov/29440360/). Diese Vergleiche liefern keine Schwellenwerte, Zeitschritte oder Umrechnungsfaktoren für den Fuß eines Graupapageis.

## Drei Signale und zwei spätere Impulse

![Aufgelaufene Kosten von 21 bis 32 ms. Das Aussenden dreier Signale kostet drei Einheiten, ihre Ankunft weitere sechs. Zwei spätere Impulse bringen die Summe auf zehn.](bounded-cost.svg)

Bei [Kontakt 801](tests/Measure-SupportEdge.ps1) mit 0,875 ms Versatz, Reihenfolge 2 und Zyklus 2 erreichen drei Zellen selbst beim kleinsten möglichen Folgedruck nach 22 ms die Schwelle. Die türkisen Stufen zeigen, was bei 21 ms bereits feststand. Noch war kein Signal unterwegs, doch die drei neuen Signale würden bei 25 ms eintreffen. Orange markiert die beiden Impulse der Schaltzellen bei 26 und 29 ms in diesem Durchlauf.

[Das Fußmodell](src/PlantarAfferents.cs) prüft für jeden Zehenballen null und maximalen Druck. Mit steigendem Druck nehmen die Antworten der Kanäle für anhaltenden und zunehmenden Druck zu. Die Antwort des Kanals für nachlassenden Druck nimmt ab. Die einzelnen Grenzen ergeben zusammen einen konservativen Bereich für die nächsten Signale. Frühere Eingänge bestimmen den Zustand der Schaltzelle bis zu deren Ankunft. Danach können unterschiedliche Zeitpunkte der Rücksetzung den Verlauf ändern.

In die [Energie-, Wärme- und Wasserbilanz](src/HeatWaterBalance.cs) gehen nur eingetretene Ereignisse ein. Der Ausgleich von zehn Einheiten erfordert hier 0,003255 J/kg. Nach der Erholung beträgt die Wärmeänderung +0,002035 J/kg und die Wasseränderung −0,000203 mg/kg. Zeitkonstanten und Umrechnungen sind Modellannahmen.

[Blaugenick-Sperlingspapageien passten beim Aufsetzen die Bewegung von Zehen und Krallen an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). Weitere Arbeiten untersuchten [durch Berührung ausgelöste Ströme im Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/36607222/), [die Summation in Hörneuronen von Küken](https://pubmed.ncbi.nlm.nih.gov/7983529/) und [Verdunstung und Stoffwechsel zweier australischer Papageienarten bei Hitze](https://pubmed.ncbi.nlm.nih.gov/29440360/). Keine dieser Studien liefert Zeitverlauf oder Kosten eines sensorischen Impulses im Fuß eines Graupapageis.

## Ein Impuls nach dem Kontakt

![Bei 18 ms ist der Druck null. Bei 19 ms kommen drei Signale an. Während der synaptische Einfluss abklingt, überschreitet die Relaiszelle bei 24 ms die Schwelle.](relay-window.svg)

Die Grafik zeigt Kontakt 827 in der [Berechnung am bewegten Ast](tests/Measure-SupportEdge.ps1) mit 0,875 ms Versatz, Reihenfolge 2 und Zyklus 2. P zeigt den mittleren Druck je Millisekunde. Im Kanal für anhaltenden Druck kommen bei 19 ms drei Signale an. Ihre gemeinsame Leitfähigkeit g sinkt, während die Membranspannung V der Relaiszelle weiter steigt. Die Grafik zeigt V in Einheiten der Schwelle unmittelbar vor einem möglichen Zurücksetzen.

Beim Dateneingang nach 21 ms ist kein Signal mehr unterwegs. V liegt bei 0,713. Ein neuer Impuls von 22 ms kann frühestens bei 25 ms ankommen. Deshalb reicht die Information für [die Berechnung von Synapsen und Membran](src/PlantarAfferents.cs) drei Schritte weit. Bei 24 ms erreicht V den Wert 1,084. Die Zelle feuert und V fällt auf null. In 600 synthetischen Fortsetzungen mit unterschiedlicher Folgebelastung trat derselbe Impuls auf.

Dieser Relaisimpuls verursachte als einziges Ereignis Kosten im verbleibenden Zeitfenster. Laut Modell erfordert der Ersatz der halben Einheit 0,000163 J/kg. Nach der Erholung beträgt die Wärmeänderung +0,000102 J/kg und die Wasseränderung −0,000010 mg/kg. Vorhersagen gehen nie in diese Bilanz ein.

[In Hörneuronen von Küken summierten sich langsame Antworten](https://pubmed.ncbi.nlm.nih.gov/7983529/). [Blaugenick-Sperlingspapageien passten Zehen und Krallen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Synaptische Aktivität benötigt ATP](https://pubmed.ncbi.nlm.nih.gov/24529383/). [Bei zwei australischen Papageienarten wurden Verdunstung und Stoffwechsel bei Hitze gemessen](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Studien betreffen unterschiedliche Gewebe oder Arten. Verzögerung, Spannungsschwelle und Kostenumrechnung sind hier numerische Modellannahmen.

## Wenn der Druck länger anhält als die Impulse

Betrachten wir Kontakt 380 in der [Messreihe](tests/Measure-PressurePoints.ps1) mit 4 ms Abstand. Der erste Impuls für steigenden Druck kam bei 71 ms. Bei 72 ms schätzte das Fußmodell den Wert für anhaltenden Druck auf 0,926. Bei 76 ms trug die Zehe noch Gewicht. Vom Zeitpunkt unmittelbar nach 72 ms bis einschließlich 103 ms blieb es in den drei erfassten Kanälen still.

[Die neue Verbindung](src/HeatWaterBalance.cs) verwendet die **Vorhersage** des Anteils weiterhin belasteter Zehen zum Zeitpunkt des Dateneingangs. Spätere Messungen können das Druckmodell weiter trainieren. Die frühere Vorhersage bleibt dabei unverändert. Jeder Fuß lernt den Zusammenhang mit den Signalkosten erst, wenn die 32 ms nach dem ersten Impuls vollständig verstrichen sind.

Im [Beispiel am bewegten Ast](tests/Measure-SupportEdge.ps1) mit 0,375 ms Versatz, Reihenfolge 2, Zyklus 0 und Kontakt 156 entfielen bereits sechs Einheiten auf drei unterwegs befindliche Signale. Selbst bei geringer Druckerwartung konnte die Schätzung nur bis auf sechs sinken. Tatsächlich fielen sieben Einheiten an. In diesem Beispiel erfordert das Auffüllen des Speichers 0,002279 J/kg. Nach Abschluss des Vorgangs nehmen die Wärme um 0,001424 J/kg zu und der Wasservorrat um 0,000142 mg/kg ab. In diese Bilanz gehen nur gemessene Ereignisse ein.

[Messungen an Nervenendigungen zeigten den Zusammenhang zwischen Aktivität und lokalem ATP-Bedarf](https://pubmed.ncbi.nlm.nih.gov/24529383/). [Blaugenick-Sperlingspapageien passten Zehen und Krallen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Bei zwei australischen Papageienarten wurden Stoffwechsel und Verdunstung bei Hitze untersucht](https://pubmed.ncbi.nlm.nih.gov/29440360/). Das Zeitfenster von 32 ms, die Signalgewichte und die Umrechnungen sind Modellannahmen. Uns fehlen entsprechende Messungen am Fuß des Graupapageis.

## Wie lange dauerte der Druckabfall?

[Jeder Fuß](src/PlantarAfferents.cs) erfasst beim Eintreffen der Druckdaten zwei Zeitspannen. Wie lange liegt der erste ansteigende Impuls zurück? Wie weit lagen die letzten beiden Messungen auseinander? Die Summe liefert eine ungefähre Zeitskala für die Vorhersage. Wert und Zeitpunkt der nächsten Messung bleiben unbekannt.

Das Modell schätzt, welcher Anteil [derselben Zehen](#was-verrät-die-nächste-messung) weiterhin Druck meldet. Erst eine neue Messung schließt ein Beispiel ab. Jeder Fuß lernt die Gewichte während der Sitzung aus abgeschlossenen Beispielen. Ein fehlender Messwert liefert keinen Beleg dafür, dass der Druck auf null fiel.

![Bei wechselnden Messabständen sinkt der kumulierte mittlere quadratische Fehler in beiden Reihen unter den der bisherigen Schätzung.](pressure-clock.svg)

[Der Vergleich der Einzelmessungen](tests/Measure-PressurePoints.ps1) verwendet mit `-Cadence` 384 dreieckige Lastverläufe. Links geht jeder Verlauf bei vier Abtastraten in dieselbe Lernfolge ein. Rechts wechseln die Abstände während jedes Kontakts. Orange berücksichtigt nur den Druckabfall, Grün zusätzlich die Zeit. Die waagerechte Achse zählt bewertete Vorhersagen. Die Kurven beginnen bei zehn und enthalten auch die ersten neun Fehler.

[Blaugenick-Sperlingspapageien passen beim Landen Zehen und Krallen an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Eine Studie an zwei australischen Papageienarten erfasste Verdunstung und Stoffwechsel bei Hitze](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Zeitgewichte und der Energiebedarf eines einzelnen Sinnesimpulses beim Graupapagei sind in beiden Studien ungemessen. Hier verwenden wir Modellannahmen.

## Was verrät die nächste Messung?

[Das Fußmodell](src/PlantarAfferents.cs) verfolgt eine Impulsfolge, wenn dieser Fuß länger als 32 ms kein Signal für Druckanstieg weitergeleitet hat. Es wählt die Zehen aus, die zu Beginn gleichzeitig gefeuert haben und bei Ankunft des Datenpakets noch einen positiven Druckwert liefern. Erfüllen drei Zehen diese Bedingung und melden zwei bei der nächsten Messung noch Druck, beträgt das Ergebnis 2/3. Der Fuß lernt aus einem einzigen Beispiel.

Eine fehlende Messung liefert kein Ergebnis. Eine gemessene Null zählt. Zwischenwerte, andere Zehen und wiederholte Abfragen zum selben Zeitpunkt liefern keine zusätzlichen Beispiele. Jeder Fuß führt getrennte Schätzungen für Punktmessungen und für jede Dauer eines Intervallmittels. Eine Unterbrechung verwirft offene Vorhersagen. Das Gelernte bleibt für die Sitzung erhalten.

![Fehler bei vier Messabständen. Der Druckabfall hilft bei 1, 4 und 8 ms. Bei 16 ms steigt der Fehler leicht.](pressure-persistence.svg)

[Der Vergleich mit Punktmessungen](tests/Measure-PressurePoints.ps1) erfasst bei jedem Messabstand dieselben 384 dreieckigen Belastungen. Orange A verwendet den bisherigen Mittelwert, Grün B zusätzlich den Druckabfall. Die Balken zeigen den mittleren quadratischen Fehler von n Vorhersagen mit Vorerfahrung. Bei 4 ms fiel der Fehler von **0,2078 auf 0,0609**. Bei 16 ms stieg er von **0,0262 auf 0,0275**. Nur in drei der 122 geeigneten Fälle bei 16 ms blieb Druck bestehen. Ein längeres Intervall verändert sowohl den Vorhersagezeitraum als auch die Auswahl der Kontakte.

[Blaugenick-Sperlingspapageien passen ihre Zehenbewegungen der Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Im Entenschnabel wurden schnell adaptierende sensorische Fasern gemessen](https://pubmed.ncbi.nlm.nih.gov/29109250/). Diese Befunde betreffen unterschiedliche Arten und Gewebe. Verfahren, Zeitfenster und Gewichte sind Modellannahmen. Ein positiver Messwert allein belegt keinen sicheren Griff.

## Wohin geht die Energie beim Kontakt?

[Das Kontaktmodell](src/HeatWaterBalance.cs) trennt jetzt die Energie der Relativbewegung, die elastisch gespeicherte Energie und den Verlust durch bleibende Verformung. Ihre Summe entspricht jederzeit der anfänglichen kinetischen Energie der Relativbewegung. Beim Entlasten steckt die zurückgegebene Energie bereits in der Bewegung. Eine erneute Addition würde sie doppelt zählen.

![Zwei Kraftkurven. Nach 21 ms liegt die obere Kurve bei null und die untere noch darüber.](contact-energy.svg)

Ast und Körper haben hier die gleiche Masse. Ihre relative Annäherungsgeschwindigkeit beträgt 0,245833 m/s. In diesem elastischen Kontrollfall dauert die Belastung 20,5 ms. Orange markiert ihr Ende. Die schattierte Fläche zeigt den übertragenen Impuls in der letzten Millisekunde vor dem gelben Signal. Rechts stehen die mittlere Kraft und die Kraft am Ende des Intervalls pro kg Körpermasse.

- **Oben** begann der Kontakt bei 0,375 ms. Beim Signal betrug der Abstand 30,73 µm. Die mittlere Kraft in der letzten Millisekunde lag noch bei 1,103 N/kg.
- **Unten** begann der Kontakt bei 0,875 ms. Beim Signal betrug die Last 1,082 N/kg und es waren noch 49,84 µJ/kg gespeichert.

Bis dahin kosteten die Signale in beiden Fällen 12,5 Einheiten. Gegenüber dem Grundumsatz hatte das Modell zusätzlich 0,003645 J/kg Wärme aus der Signalübertragung gespeichert und 0,000054 mg/kg Wasser verdunstet. Weitere 0,000472 mg/kg standen noch aus und zählen erst beim Verdunsten als Verlust.

[Blaugenick-Sperlingspapageien passen ihre Füße beim Aufsetzen der Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Bei landenden Truthühnern speichert die Sehne vorübergehend Energie, bevor der Muskel sie aufnimmt](https://pubmed.ncbi.nlm.nih.gov/21957134/). [Bei zwei australischen Papageienarten stiegen in der Hitze Stoffwechselrate und Wasserverlust durch Verdunstung](https://pubmed.ncbi.nlm.nih.gov/29440360/). Daraus lassen sich Zeitverlauf, Steifigkeit oder Stoffwechselkosten im Fuß eines Graupapageis nicht bestimmen.

## Wie viel Gewicht bekommt die Verzögerung?

Ein früher Impuls kann bei kurzer, steiler oder bei längerer Belastung auftreten. [Das Modell](src/HeatWaterBalance.cs) vergleicht vier Schätzungen der verbleibenden Signalkosten bis zum gleichen Zeitpunkt. A berücksichtigt, ob beim ersten ansteigenden Impuls noch Druck an der Zehe anliegt. B nutzt zusätzlich die Zeit seit Druckbeginn. C ist der Mittelwert aus A und B. D lernt aus abgeschlossenen Impulsfolgen für jeden Fuß und jeden Druckzustand ein eigenes Gewicht.

![Mittlerer quadratischer Fehler von vier Schätzungen. B schneidet in der ersten und dritten Zeile am besten ab, C in der zweiten.](signal-calibration.svg)

Von oben nach unten stehen die Kurven für eine Sinushalbwelle von 20 ms, Dreiecke von 9–42 ms und Dreiecke mit einem Wechsel von 13 auf 33 ms. Die horizontale Achse zeigt den mittleren quadratischen Fehler der ausgewerteten Kontakte. In der Mitte senkte D den Fehler von B von **77,782 auf 75,349**. C erreichte **74,499**. In den beiden anderen Zeilen lag D etwas über B.

Für den [Druckvergleich](tests/Measure-PressureTransfer.ps1) mit `-Calibrated -Details` die Startwerte 732 bis 747 verwenden und die gewerteten Vorhersagen nach Kurvenform zusammenfassen. Jede Folge beginnt mit leerem Gedächtnis und umfasst 384 Eingaben. Der frühere Startwert 731 bleibt außen vor. Beim [bewegten Ast](tests/Measure-SupportEdge.ps1) mit `-LagCalibration` stieg der Fehler bei 0,375 ms von 2,667 auf 2,678 und bei 0,875 ms von 0,992 auf 1,002. In allen 55.242 Zeilen blieben die Impulse und die Werte für Energie, Wärme und Wasser gleich. Kosten entstehen nur für tatsächlich ausgelöste Signale.

[Blaugenick-Sperlingspapageien passen ihre Zehen und Krallen beim Kontakt an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Eine Studie an zwei australischen Papageienarten erfasste bei Hitze die Stoffwechselrate und den Wasserverlust durch Verdunstung](https://pubmed.ncbi.nlm.nih.gov/29440360/). Beide Studien lassen die Kosten eines einzelnen Signals im Fuß eines Graupapageis offen. Lasten, Kosten und Lernregel sind Modellannahmen.

## Der erste Druckwert

Bei einem Anstiegsimpuls prüft [der Fußsensor](src/PlantarAfferents.cs) die letzten 32 Zeitschritte einschließlich des Impulses. Er sucht an der meldenden Zehe einen einzigen Wechsel von null zu positivem Druck. Melden sich mehrere Zehen gleichzeitig, müssen alle denselben eindeutigen Beginn haben. Andernfalls gilt die bisherige Gruppierung nach Druckstatus. Beginnt der Druck im selben Intervall wie der Impuls, beträgt die Zeitspanne null. Bei unklarem Beginn bleibt sie unbekannt.

![Bei den Beispielen 804, 819 und 831 betragen die Zeitspannen 18, 17 und 18 ms. Mit dieser Information verbessern sich die letzten beiden Schätzungen. Bei der ersten fällt die Schätzung noch zu niedrig aus.](pressure-lag.svg)

Die horizontale Skala zeigt die verbleibenden Signalkosten. Orange Kreise stehen für die bisherige Schätzung, grüne Quadrate für die Schätzung mit Zeitspanne. Gelbe Striche markieren die tatsächlich angefallenen Kosten. Alle drei Beispiele stammen aus der gemischten Folge mit Erstkontakt bei 0,375 ms und einer um 20 ms verschobenen Paketgrenze.

Bei den Beispielen 804 und 831 betrug die Zeitspanne jeweils 18 ms und drei Impulse waren unterwegs. Die Restkosten lagen bei **16,5 und 7 Einheiten**. In Beispiel 804 sank die Schätzung von 11,13 auf 7,92 und der Fehler stieg. Für den Ausgleich des tatsächlichen Verbrauchs waren im [Modell](src/HeatWaterBalance.cs) 0,005371 J/kg nötig. Am Ende ergaben sich +0,003357 J/kg Wärme und −0,000336 mg/kg Wasser. Schätzfehler belasten die Energiereserve nicht.

[Blaugenick-Sperlingspapageien passen ihre Zehen und Krallen nach dem Aufsetzen an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). Unsere Zeitangaben stammen aus simulierten Druckwerten einschließlich der Zwischenwerte, wenn der Sensor interpoliert. Für den Fuß eines Graupapageis liegen uns keine gemessenen Verzögerungen oder Kosten pro Nervenimpuls vor. Zeitintervalle, Energieumrechnung und Mittelwertbildung sind Modellannahmen.

## Zwei Impulsfolgen auf derselben Zeitachse

In beiden Beispielen feuert die Relaiszelle für Druckanstieg erstmals bei 18 ms. Bei 20 ms sind im fünften Fall bereits drei Impulse unterwegs. Im neunten Fall entstehen die drei Impulse erst bei 21 ms. Zum Zeitpunkt der Vorhersage weiß das Modell, wann die erste Gruppe ankommt. Die zweite Gruppe kann es nur anhand früherer Erfahrungen schätzen.

![Bei 20 ms stehen in Fall 5 und 9 noch 7 und 10 Kosteneinheiten aus. Nach 24 ms bleiben in beiden Fällen 0,5 Einheiten. Nach 28 ms sind es null.](pulse-deadline.svg)

Die orangefarbene Raute markiert die Aussendung, grüne Quadrate die Ankunft und violette Punkte die Relaisimpulse. Die Zahlen über den Linien geben die Kosten zum jeweiligen Zeitpunkt an. Die gelben Felder summieren die Kosten **nach** dem markierten Zeitpunkt bis einschließlich 50 ms. Die Uhr startet 0,375 ms vor dem Kontakt. Beide Beispiele stammen aus der absteigenden Geschwindigkeitsfolge.

In Fall 5 erfordert der Ausgleich der bei 20 ms noch ausstehenden sieben Einheiten 0,002279 J/kg. Mit [denselben Annahmen wie zuvor](#drei-impulse-sind-schon-unterwegs) ergeben sich am Ende +0,001424 J/kg Wärme und −0,000142 mg/kg Wasser. Nach 24 ms bleibt noch eine halbe Einheit. Beide Schätzungen dienen der Anzeige und belasten die Energiereserve nicht.

[Messungen am Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) zeigen rasch adaptierende Antworten auf mechanische Veränderungen. [Blaugenick-Sperlingspapageien passen ihre Zehen und Krallen beim Aufsetzen an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). Diese Befunde motivieren die zeitliche Analyse. Die Übertragungsdauer von 3 ms, das Intervall von 32 ms und die Kostenfaktoren im [Modell](src/HeatWaterBalance.cs) sind Rechenannahmen. Für den Fuß eines Graupapageis fehlt uns eine entsprechende Kalibrierung.

## Drei Impulse sind schon unterwegs

Beim 150. Kontakt der aufsteigenden Geschwindigkeitsfolge ohne Zeitversatz löst sich der Fuß nach 20,5 ms von der Oberfläche. Die Relaiszelle für Druckanstieg feuert erstmals nach 21 ms. In der ersten Hälfte [des letzten Messintervalls](#die-letzte-millisekunde-unter-druck) bestand noch Kontakt.

Drei Impulse sind schon zu den Nervenendigungen unterwegs. Ihre Ankunft kostet sechs Einheiten. Die restlichen Kosten lernt das Modell aus abgeschlossenen Beobachtungen. Für die nächsten 32 ms ergab sich mit allen bisherigen Beispielen eine Prognose von 6,012 Einheiten. Mit den vier früheren Beispielen mit positivem Druckwert waren es 6,375. Insgesamt fielen 6,5 Einheiten an. Die halbe Einheit entfiel auf einen weiteren Relaisimpuls.

Bei dem angenommenen Wirkungsgrad erfordert der Ausgleich von 6,5 Einheiten in der [Energiebilanz](src/HeatWaterBalance.cs) 0,002116 J/kg. Nach dem Auffüllen der Reserve und dem Abklingen der verzögerten Atemwirkung entfallen auf dieselben Signale **+0,001322 J/kg Wärme und −0,000132 mg/kg Wasser**. Die Prognosen belasten die Energiereserve nicht.

[Blaugenick-Sperlingspapageien passen nach dem Aufsetzen Zehen und Krallen an die Oberfläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Eine Studie an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) erfasste bei Hitze den Stoffwechsel und den Wasserverlust durch Verdunstung. Aus beiden Studien lassen sich weder das Lernfenster von 32 ms noch die Kosten pro Impuls für Graupapageien ableiten. Beides sind Modellannahmen.

## Die letzte Millisekunde unter Druck

Bei Anflug 1 in der Simulation sinkt die Kraft nach 20,5 ms auf null. Der Rahmen zeigt jeweils die Millisekunde, über die der Druck gemittelt wurde. Der orange Punkt markiert den ersten Impuls der Schaltzelle für steigenden Druck. Das grüne Band endet mit der Entlastung. Links stehen die Annäherungsgeschwindigkeit und die Zeit vom Start der Sensoruhr bis zur ersten Berührung.

![Nach 19,750 ms kommt der Impuls unter Last. Nach 20,625 ms enthält das Messintervall noch Druck. Nach 22,000 ms ist das gesamte Intervall unbelastet.](support-window.svg)

Der mittlere Fall ist aufschlussreich. Der mittlere Druck kann positiv sein, obwohl die Kraft im Augenblick des Impulses bereits null ist. Wir wiederholten die [gekoppelte Geweberechnung](#was-ändert-sich-innerhalb-einer-millisekunde) bei 4.770 Anflügen an beiden Geschwindigkeitsgrenzen und acht Abtastzeitpunkten. Jede Zeile erfasst alle 76.320 Fälle.

| Stoßzahl | Erster Impuls unter Last | Entlastung im Intervall oder genau an dessen Ende | Ganzes Intervall unbelastet | Kein Anstiegsimpuls |
|---|---:|---:|---:|---:|
| 0,25 | 0 | 0 | 71.940 | 4.380 |
| 0,50 | 0 | 0 | 76.320 | 0 |
| 1,00 | 58.560 | 9.030 | 8.730 | 0 |

Beim elastischen Stoß lag bei 83.780 von insgesamt 151.370 Anstiegsimpulsen an derselben Zehe kein Drucksignal mehr an. Hier zählen auch spätere Impulse. Mit `-RelaySupport` summiert das [Messskript](tests/Measure-SupportEdge.ps1) pro Geschwindigkeit die Signalkosten der drei Kanäle sowie die Wärme- und Wasseränderungen aus acht getrennten Rechnungen von je 128 ms. Auch Impulse nach der Entlastung gehen in die Energiebilanz ein.

Im [Quellcode der Anzeige](src/CareReading.cs) erfasst der Hinweis zur Fußbelastung die letzten 250 ms. Er ordnet jeden Anstiegsimpuls den drei Ballen derselben Zehe zu und unterscheidet Messzeitpunkte, interpolierte Werte und Intervallmittel. Bei unvollständiger Vorgeschichte erscheint keine Zahl. Aus einem Mittelwert lässt sich der genaue Zeitpunkt der Entlastung nicht ablesen. [Sperlingspapageien nutzen Zehenballen und Krallen gemeinsam](https://pubmed.ncbi.nlm.nih.gov/31385573/). Die Simulation liefert keine Erfolgsquote für den Griff von Graupapageien.

## Was ändert sich innerhalb einer Millisekunde?

Ein Drucksensor vergleicht die aktuelle Verformung eines Zehenballens mit einem langsamer veränderlichen Referenzwert. Bisher ging die Verformung am Ende jeder Millisekunde für das gesamte Intervall in die Referenz ein. Eine [zweite Rechnung](src/PlantarAfferents.cs) berücksichtigt den Verlauf der Verformung innerhalb des Intervalls. Beide halten denselben mittleren Druck während jedes Messtakts konstant. Die Zeitkonstanten für Gewebe und Referenz betragen 12 und 60 ms.

![Nach 17 ms erreicht die orange Kurve das 0,99792-Fache der Schwelle, die grüne das 1,00617-Fache. Die grüne Kurve endet beim Auslösen des Impulses.](threshold.svg)

Bei Anflug 51 an der unteren Geschwindigkeitsgrenze endete die Belastung nach 12,8125 ms. Die Grafik zeigt die Spannung geteilt durch den Schwellenwert unmittelbar vor der Prüfung auf einen Impuls. Nach 17 ms erreichte die orange Kurve 0,99792 und die grüne 1,00617. Im grünen Fall kam der Impuls nach 20 ms an der Schaltzelle an. Sie feuerte nach 25 ms. Bei diesem Abtastzeitpunkt stiegen die Signalkosten über 128 ms von null auf 9,5 Einheiten. Nach dem Auffüllen der Reserven und der Verdunstung blieben 0,00193 J/kg zusätzliche Wärme und ein Wasserverlust von 0,000193 mg/kg.

| Stoßzahl | Erstmals ein Ausgangsimpuls | Erster Impuls früher | Höhere Signalkosten | Niedrigere Signalkosten |
|---|---:|---:|---:|---:|
| 0,25 | 340 | 4.210 | 1.020 | 0 |
| 0,50 | 0 | 3.900 | 2.740 | 0 |
| 1,00 | 0 | 3.570 | 2.300 | 1.250 |

Jede Zeile umfasst 4.770 simulierte Anflüge an beiden Geschwindigkeitsgrenzen und [acht Abtastzeitpunkten](#eine-landung-mit-acht-abtastzeitpunkten). Die ersten beiden Ergebnisspalten beziehen sich auf die Schaltzelle für steigenden Druck. Ein Zeitvergleich setzt einen Impuls in beiden Rechnungen voraus. Die Kosten umfassen alle drei Druckkanäle. Die [Messung](tests/Measure-SupportEdge.ps1) mit `-TissueLag` aufrufen.

[Messungen am Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) zeigen die Bedeutung der Phasen, in denen sich ein mechanischer Reiz verändert. Für die Füße von Graupapageien liegen uns keine entsprechenden Messwerte vor. Beide Zeitkonstanten, Schwelle und Stoffwechselfaktoren sind Modellannahmen. Hier untersuchen wir den Einfluss der Rechenmethode. Die Landungsphysik blieb unverändert.

## Eine Landung mit acht Abtastzeitpunkten

Wann berührt der Fuß den Ast zum ersten Mal im Verhältnis zum Takt des Sensors? In der [vorigen Rechnung](#wo-ist-der-fuß-wenn-das-signal-ankommt) begannen beide Uhren gleichzeitig. Jetzt verschieben wir den Kontaktbeginn in Schritten von 0,125 ms von 0 bis 0,875 ms. In jeden mittleren Druckwert geht auch der unbelastete Teil der Millisekunde ein. Der gesamte Kraftstoß bleibt gleich.

![Bei acht verschiedenen Startzeiten liegen sechs Ausgangsimpulse vor der Entlastung, einer genau darauf und einer danach.](contact-phase.svg)

Die waagerechte Achse zeigt die Verzögerung bis zur ersten Berührung. Die senkrechte Achse misst die Zeit **ab der Berührung** bis zum ersten Ausgangsimpuls der Schaltzelle für steigenden Druck. Bei Anflug 1 mit 0,251 m/s endet die Belastung nach 20,5 ms. Verschiebt sich der Kontaktbeginn von 0,250 auf 0,375 ms, verschiebt sich der Impuls von 19,750 auf 20,625 ms. Im zweiten Fall beträgt der Abstand bereits 0,0314 mm.

| Stoßzahl | Wechsel der Kontaktphase beim Impuls | Impulse sowohl unter Last als auch nach Trennung | Signalkosten verändert |
|---|---:|---:|---:|
| 0,25 | 0 | 0 | 840 |
| 0,50 | 0 | 0 | 1.920 |
| 1,00 | 2.590 | 2.010 | 2.980 |

Jede Zeile umfasst beide Geschwindigkeitsgrenzen von 4.770 simulierten Anflügen. Wir unterscheiden Belastung, den exakten Zeitpunkt der Entlastung, Trennung und das Ausbleiben des Impulses. Die acht Zeitpunkte sind eine Stichprobe möglicher Lagen im Sensortakt. Die Zahlen sagen nichts über die Häufigkeit bei lebenden Vögeln aus.

Bei Anflug 1.514 an der oberen Geschwindigkeitsgrenze fiel der erste Impuls beim elastischen Stoß jedes Mal in die Belastungsphase. Die drei Druckkanäle verbrauchten über 128 ms zwischen 38 und 48,5 Einheiten. Nach dem Auffüllen der Reserven und der Verdunstung lag die zusätzliche Wärme bei 0,00773 bis 0,00987 J/kg und der Wasserverlust bei 0,000773 bis 0,000987 mg/kg. Die Streuung zeigt die Empfindlichkeit gegenüber dem Messtakt.

Das [Messskript](tests/Measure-SupportEdge.ps1) mit `-ContactPhase` aufrufen. [Roderick und Kollegen](https://pubmed.ncbi.nlm.nih.gov/31385573/) beobachteten bei Sperlingspapageien Krallenbewegungen von 1–2 ms Dauer. Das gibt Anlass, die Zeitauflösung zu prüfen. Messtakt, Signalkosten und Kühlfaktoren bleiben Modellannahmen ohne Kalibrierung an Graupapageien.

## Wo ist der Fuß, wenn das Signal ankommt?

Das [Kontaktmodell](src/HeatWaterBalance.cs) verfolgt ab der ersten Berührung die Positionen von Fuß und beweglichem Ast. Die Grafik beginnt bei 10 ms. Grün markiert die Zeit unter Last. **E** bezeichnet den ersten Impuls des Kanals für steigenden Druck, **A** seine Ankunft an der Schaltzelle und **R** den ersten Impuls, den die Schaltzelle selbst abgibt. Die Zeit zählt ab der ersten Berührung.

![Bei 0,190 m/s feuert die Schaltzelle nach 22 ms bei 0,285 mm Abstand. Bei 0,251 m/s feuert sie nach 20 ms unter 1,473 N/kg Last. Die Last endet nach 20,5 ms.](signal-time.svg)

Bei 1.810 von 4.770 simulierten Anflügen mit elastischem Stoß lag R an einer Geschwindigkeitsgrenze vor und an der anderen nach dem Ende der Belastung. Die Grenzen berücksichtigen mögliche Geschwindigkeitsänderungen nach der ersten Vorhersage. Ob beide Werte in einem bestimmten Anflug erreichbar sind, bleibt offen.

| Stoßzahl | Ende der Last | R unter Last | R nach Entlastung | Kein R | Kostenanteil nach Entlastung |
|---|---:|---:|---:|---:|---:|
| 0,25 | 12,8125 ms | 0 | 8.950 | 590 | 78,70 % |
| 0,50 | 15,375 ms | 0 | 9.540 | 0 | 48,32 % |
| 1,00 | 20,5 ms | 7.650 | 1.890 | 0 | 31,16 % |

Jede Zeile umfasst 9.540 Grenzwerte. Für die letzte Spalte teilen wir die gesamten Signalkosten nach der Entlastung durch die Kosten über 128 ms für alle drei Druckkanäle. Die Sensoren integrieren den Druck jeweils über eine Millisekunde. Last und Abstand messen wir am Ende dieses Intervalls. Ein Impuls kann eintreffen, wenn der Druck bereits verschwunden ist. Auch ohne Impuls kann es eine Berührung gegeben haben.

Das [Messskript](tests/Measure-SupportEdge.ps1) gibt mit `-SignalTime` auch an, wie sich das Auffüllen der verbrauchten Signalenergie auf Wärme und Wasser auswirkt. Das eindimensionale Modell hält die verbleibende Verformung beim Auseinandergehen der Flächen konstant. Ob der Fuß den Ast umgreift, bleibt offen. [Landungen von Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) und [Nervenbahnen im Bein von Tauben](https://pubmed.ncbi.nlm.nih.gov/7496821/) dienen zum Vergleich. Massen, Signalverzögerungen und Energiekosten sind Modellannahmen. Für diese Werte liegen uns keine Messungen an Graupapageien vor.

## Wenn die Last ihr Maximum später erreicht

Beim simulierten Anflug 77 konnte sich die Geschwindigkeit, mit der der Fuß auf den beweglichen Ast traf, nach der ersten Vorhersage ändern. An der oberen Grenze von 0,31910 m/s verglichen wir zwei Normalkräfte. Beide wirkten 15,375 ms lang, erreichten 24,45 N/kg und übertrugen einen Impuls von 0,23932 N·s/kg.

![Die türkise Kurve erreicht ihr Maximum nach 7,688 ms, die orange nach 10,250 ms. Die ersten Relaisimpulse für steigenden Druck folgen nach 18 und 19 ms.](contact-load.svg)

Die türkise Kurve ist eine symmetrische Sinushalbwelle. Die orange Kurve folgt [einem Kontaktmodell](src/HeatWaterBalance.cs) mit 10,25 ms Kompression und einer kürzeren Entlastung. Die unteren Spuren zeigen nur den ersten Relaisimpuls für steigenden Druck. In 128 ms kosteten die beiden Verläufe über alle drei Druckkanäle **28,5 und 19 Einheiten**. Nach Auffüllung und Verdunstung betrug die zusätzliche Wärme 0,00580 und 0,00387 J/kg, die Änderung der Wasserbilanz −0,000580 und −0,000387 mg/kg. Die getrennt erfasste Aufprallwärme betrug in beiden Fällen 0,00477 J/kg.

| Rückprallzahl e | Erster Impuls später | Signalkosten höher | Signalkosten niedriger |
|---|---:|---:|---:|
| 0,25 | 8.950 | 20 | 0 |
| 0,50 | 8.240 | 0 | 1.160 |
| 1,00 | 0 | 0 | 0 |

Jede Zeile enthält 9.540 Vergleiche an beiden Geschwindigkeitsgrenzen von 4.770 simulierten Anflügen. Ob der erste Impuls überhaupt auftrat, änderte sich in keinem Fall. Bei vollkommen elastischem Kontakt deckten sich die beiden Kurven. [Den Export](tests/Measure-SupportEdge.ps1) mit `-Yielding` in einer separaten Testversion ausführen.

Bei *e* = 0,50 trat der erste Impuls bei der höheren Geschwindigkeit für beide Kurven in allen 4.770 Paaren früher auf. Bei 1.220 Paaren hing die Größe des Zeitunterschieds von der Kurve ab. In Anflug 75 trat der erste Impuls bei niedrigerer Geschwindigkeit in beiden Modellen nach 20 ms auf. Bei höherer Geschwindigkeit waren es 18 ms für die symmetrische und 19 ms für die orange Kurve.

Bei einer Kompressionsdauer *C* dauert die Entlastung *eC*. Jede Phase entspricht einer Viertelwelle. Die Kraft sinkt auf null, sobald der Anteil *e²* der größten Kompression zurückgegangen ist. Die Fläche zwischen Belastungs- und Entlastungsgerade im Kraft-Weg-Diagramm entspricht dem mechanischen Energieverlust. Der Weg beschreibt die Annäherung beider Oberflächen während des Kontakts. Daraus lassen sich weder Gewebeschäden noch eine bleibende Verformung oder ein sicherer Griff ableiten.

[Blaugenick-Sperlingspapageien passten die Fußbewegungen an die Landefläche an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Kühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurde getrennt untersucht. Gleiche effektive Massen, die Kraftverläufe, der Wärmeanteil von 25 % und die [Faktoren für Energie und Wasser](#nach-dem-auffüllen-der-energiespeicher) sind Modellannahmen. Dafür liegen uns keine Messungen an Graupapageien vor.

## Wann wird die Wasserbilanz negativ?

In der [vorigen Rechnung](#nach-dem-auffüllen-der-energiespeicher) verwendeten wir eine Zeitkonstante von 40 ms für die zusätzliche Verdunstung beim Auffüllen der sensorischen Energiespeicher. Bei jeder Anfluggeschwindigkeit hielten wir die Druckfolge fest und änderten nur die Zeitkonstante. Die Tabelle zeigt für Anflug 75 bei 16 ms Lastdauer die erste Millisekunde, in der die zusätzliche Wasserbilanz unter −10⁻¹² mg/kg fiel.

| Zeitkonstante | Untere Geschwindigkeitsgrenze | Obere Geschwindigkeitsgrenze |
|---|---:|---:|
| Sofort | 18 | 14 |
| 10 ms | 33 | 29 |
| 40 ms | 65 | 61 |
| 160 ms | Nach der Beobachtung | Nach der Beobachtung |

Bei einer Zeitkonstante von 160 ms war die Bilanz am Ende der Beobachtung nach 128 ms noch positiv. Ohne weitere Signalkosten erreichte sie schließlich bei beiden Geschwindigkeiten **−0,00019328 mg/kg**. Die zusätzliche Wärme betrug am Ende in beiden Fällen etwa **0,001933 J/kg**. Die Zeitkonstante verschob den Zeitpunkt des Verlusts. Die Gesamtwerte blieben gleich.

Für den [Vergleich beider Geschwindigkeitsgrenzen](tests/Measure-RecoveryLag.ps1) mit `-ChecksFolder` das Verzeichnis einer separaten Testversion angeben. Die 48 Fälle umfassen Anflüge 75 und 79, drei Lastdauern und vier Zeitkonstanten. Eine leere Zeitangabe bedeutet, dass die Schwelle bis 128 ms nicht unterschritten wurde. Bei einigen Kontakten entstanden im Modell überhaupt keine Signalkosten.

[Landungen von Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) und [Verdunstungskühlung bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden getrennt untersucht. Die Zeiten hier sind Annahmen für eine Sensitivitätsanalyse. Sie liefern keine Messwerte zur Atmung von Graupapageien.

## Nach dem Auffüllen der Energiespeicher

Nach 20 ms fehlte bei 7.850 simulierten Kontakten noch Energie in den Speichern. Nach 128 ms waren beide Speicher in allen Fällen wieder voll. Bei **20.520** der 28.620 untersuchten Grenzgeschwindigkeiten stand aber noch zusätzliche Verdunstung über die Atmung aus. Dieses Wasser hatte den Körper im Modell noch nicht verlassen.

| Lastdauer | Energiedefizit bei 20 ms | Weitere Signalkosten nach 20 ms | Ausstehende Verdunstung bei 128 ms |
|---|---:|---:|---:|
| 8 ms | 370 | 160 | 8.130 |
| 16 ms | 7.440 | 5.760 | 7.500 |
| 32 ms | 40 | 4.890 | 4.890 |

Jede Zeile umfasst beide Grenzgeschwindigkeiten von 4.770 simulierten Anflügen auf einen beweglichen Ast. Für die [bisherige Teilzählung](#zwei-anfluggeschwindigkeiten-am-selben-ast) und das [ganze Intervall](tests/Measure-SupportEdge.ps1) getrennt `-Fourth` und `-RecoveryCost` ausführen. Die Zeilen nach Anflugnummer, Dauer und Geschwindigkeitsgrenze zuordnen. Bei Paar 75 mit 16 ms Lastdauer lagen die Teilkosten beispielsweise bei 9 und 0 Einheiten. Nach 128 ms erreichten beide 9,5 Einheiten. Die noch ausstehenden Wasserverluste unterschieden sich dabei um etwa 0,00000381 mg/kg.

Die [neue Rechnung](src/HeatWaterBalance.cs) ermittelt, welcher zusätzliche Aufwand gegenüber dem Grundumsatz bleibt, wenn ab dem Messzeitpunkt alle weiteren Signalkosten entfallen. Auch die Ankunft bereits unterwegs befindlicher Signale ist dabei ausgeschlossen. In einer getrennten Rechnung setzten wir die Druckfolge fort. Aufprallwärme und Kühläquivalent bleiben getrennt.

Bei einem Energiedefizit *D* und ausstehender Verdunstung *P* erfordert die Auffüllung *I = D / 0,75*. Der künftige Verdunstungsverlust beträgt *E = P + 0,1875 I*. Die Wasserbilanz ändert sich zusätzlich um *0,125 I − E* mg/kg und die gespeicherte Wärme um *I − D − 2 E* J/kg. Die Entnahme *D* war bereits in der Wärme enthalten. Wir verglichen beide Bilanzen mit 2.000 einzelnen Schritten bei sofortiger und verzögerter Verdunstung.

Die Faktoren, die Zeitkonstante von 40 ms und die Signalkosten von 1, 2 und 0,5 Einheiten zu je 1/4096 J/kg sind Modellannahmen. [Fußkontakt bei Blaugenick-Sperlingspapageien](https://pubmed.ncbi.nlm.nih.gov/31385573/) und [Kühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern getrennte Vergleiche. Keine der Studien hat diese Werte an Graupapageien gemessen.

## Zwei Anfluggeschwindigkeiten am selben Ast

Für jede simulierte Landung verglichen wir die untere und die obere Grenze der Relativgeschwindigkeit, wenn sich diese nach der ersten Vorhersage ändern konnte. Hatte die Relaiszelle für steigenden Druck bis einschließlich 20 ms ihren ersten Impuls abgegeben? Manche Grenzwerte sind möglicherweise unerreichbar.

| Lastdauer | Beide | Nur schneller | Nur langsamer | Keiner | Beim schnelleren Anflug mehr Wärme und geringere Teilkosten der Signale |
|---|---:|---:|---:|---:|---:|
| 8 ms | 3.220 | 1.550 | 0 | 0 | 190 |
| 16 ms | 0 | 1.740 | 0 | 3.030 | 350 |
| 32 ms | 0 | 0 | 0 | 4.770 | 0 |

Für den [Paarvergleich](tests/Measure-PerchEndpoints.ps1) mit `-ChecksFolder` das Verzeichnis einer separaten Testversion angeben. Jede Zeile umfasst 4.770 Paare. Die letzte Spalte zählt getrennt. Bei schnellerem Kontakt kann ein Impuls außerhalb der für die Teilkosten erfassten Zeitpunkte liegen. Daraus lässt sich keine Energieersparnis für die gesamte Landung ableiten.

Für die Relativgeschwindigkeit *v* in m/s nimmt das Modell *v²/16* J/kg Wärme und *v²/32* mg/kg Wasser als Kühläquivalent an. Der Wasserverbrauch wurde nicht gemessen. [Roderick und Kollegen](https://pubmed.ncbi.nlm.nih.gov/31385573/) beobachteten bei Blaugenick-Sperlingspapageien, wie sich Fuß- und Krallenbewegungen je nach Oberfläche änderten. Die Impulszeiten und Energiefaktoren hier wurden nicht an Graupapageien gemessen.

## Wann macht der nächste Druckwert einen Unterschied?

Ein Signal, das in der nächsten Millisekunde entsteht, kann die Relaiszelle drei Millisekunden später erreichen. Vor der nächsten Messung prüft das [Sinnesmodell](src/PlantarAfferents.cs) die kleinste und größte zulässige Last an einer Kopie jedes Drucksensors. Die Signale durchlaufen die vorhandenen Synapsen. Bis zum vierten Schritt bleibt der Zustand der Relaiszelle in beiden Kopien gleich.

[Die Anzeige](src/CareReading.cs) unterscheidet, ob ein Impuls im vierten Schritt sicher, ausgeschlossen oder vom neuen Druck abhängig ist. Steht fest, dass die Zelle still bleibt, kann das [Gedächtnis](src/ToeSequence.cs) die Vergleichsfälle um eine weitere Millisekunde eingrenzen. Sind beide Ergebnisse möglich, gelten nur die ersten drei Schritte als bekannt. Vorhersagen werden nicht als Beobachtungen gespeichert. Nach dem vierten Schritt können die Zellen zu unterschiedlichen Zeiten zurückgesetzt werden. Dann gilt diese Rechnung nicht mehr.

![Bei 464 Lastwerten an zwei Kontaktstellen kam der erste Impuls bei 22 ms, bei 537 Werten schon bei 21 ms.](pressure-step.svg)

[Zur Berechnung der Grafik](tests/Measure-FourthPressure.ps1) den Ordner der separaten Testversion mit `-ChecksFolder` angeben. Zwei Kontaktstellen starten unbelastet, tragen in den Schritten 1–17 jeweils 0,4 und im Schritt 18 einen von 1.001 gleichmäßig verteilten Werten. Danach sinkt die Last auf null. Die waagerechte Achse zeigt die normierte Last, die senkrechte den Zeitpunkt des ersten Relaisimpulses. Beide Gruppen reagierten.

In [Pepperbergs Versuch](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) konnte Alex angeben, dass zwei Gegenstände in keinem der verglichenen Merkmale übereinstimmten. Wir übertragen eine Unterscheidung aus *The Alex Studies* auf die Auswertung. Eine noch ausstehende Antwort unterscheidet sich von einer vollständigen Beobachtung ohne Antwort. [Messungen am Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/36607222/) dokumentieren Nervenimpulse bei mechanischen Veränderungen in einem anderen Gewebe und einer anderen Art. Die Verzögerung von drei Millisekunden und die Lastskala sind Modellannahmen.

## Wie weit kann man die Antwort der Zelle vorausberechnen?

Ein Impuls braucht in diesem Modell drei Schritte bis zur nächsten Zelle. Am Ende von Schritt 14 kann ein neuer Impuls frühestens bei Schritt 15 entstehen und bei Schritt 18 eintreffen. Für die Schritte 15–17 genügen einer [Kopie der Relaiszelle](src/PlantarAfferents.cs) die bereits unterwegs befindlichen Impulse, die verbliebene Leitfähigkeit, die Membranspannung und die Erholungszeit. Die Berechnung setzt voraus, dass die Messung weiterläuft.

![Vor dem Zurücksetzen steigt die Spannung in beiden Fällen von 0,361 bei 14 ms auf 0,823 bei 17 ms. Bei 18 ms bleibt Blau unter 1 und Orange überschreitet die Schwelle.](relay-delay.svg)

Die Grafik zeigt die Spannung relativ zur Schwelle unmittelbar vor einem möglichen Zurücksetzen. Im [Rechenbeispiel](tests/ReturnedRailChecks.cs) starten drei Kontaktstellen bei 0,420, 0,245 und 0,235. Bei 15 ms bleibt die erste Last in Blau bei 0,420. In Orange steigt sie auf 1. Nur im orangefarbenen Fall feuert die Zelle des Kanals für anhaltenden Druck bei 18 ms.

[Die Anzeige](src/CareReading.cs) trennt die Schätzung aus früheren Kontakten von dem Anteil, der sich aus dem aktuellen Zustand berechnen lässt. Bleibt die Kopie still, zieht das [Gedächtnis](src/ToeSequence.cs) für die verbleibende Zeit frühere Kontakte heran, die bis dahin ebenfalls still waren. Ohne Vergleichsfälle entfällt die Prozentangabe. Wir greifen hier die Unterscheidung zwischen fehlender Beobachtung und beobachteter Abwesenheit aus *The Alex Studies* auf. [Alex’ Versuch](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) betraf gemeinsame Eigenschaften von Objekten. Er liefert keine Nervenleitzeiten.

[Messungen an Entenschnäbeln](https://pubmed.ncbi.nlm.nih.gov/36607222/) zeigten elektrische Ströme und Nervenimpulse während der Veränderung mechanischer Reize. Art, Gewebe und Messung unterscheiden sich hier. Verzögerung und Spannungsschwelle sind Modellannahmen.

## Was lässt sich vor dem nächsten Messwert vorhersagen?

Solange die Relaiszelle für steigenden Druck am zweiten Fuß noch still ist, zeigt das [Fenster](src/CareReading.cs) zwei Wahrscheinlichkeiten an. Kommt der erste Impuls in den nächsten 3 ms? Kommt er bis zum Ende der ursprünglichen 125 ms? Bleibt nur 1 ms, beziehen sich beide Fragen auf dieselbe Zeitspanne.

[Das Gedächtnis](src/ToeSequence.cs) berücksichtigt den zuerst aktiven Fuß, die beteiligten Zehen und ob vom anderen Fuß bereits ein Signal für steigenden Druck unterwegs war. Nach 6 ms scheiden frühere Fälle aus, bei denen die Antwort bis dahin schon eingetroffen war. Vollständige Beobachtungen ohne Antwort zählen weiter. Fehlen Vergleichsfälle, entfällt die Prozentangabe. Beim ersten Impuls, einer Messlücke oder am Ende des Zeitfensters erlischt die Anzeige. Ablesen fügt keine Beobachtung hinzu.

In [Pepperbergs Untersuchung](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) konnte Alex angeben, dass zwei Gegenstände in keinem der betrachteten Merkmale übereinstimmten. Wir übertragen eine Unterscheidung aus *The Alex Studies* auf die Messung. Eine Beobachtungslücke belegt keine Abwesenheit. Die Rechnung für den Fuß prüft allein die zeitliche Vorhersage.

| Vergangen | Bewertet | Kurz, alle | Kurz, noch still | Bis 125 ms, alle | Bis 125 ms, noch still |
|---:|---:|---:|---:|---:|---:|
| 0 ms | 126 | 0,00601 | 0,00601 | 0,10930 | 0,10930 |
| 4 ms | 94 | 0,12168 | 0,12363 | 0,15123 | 0,12363 |
| 6 ms | 62 | 0,11061 | 0,01149 | 0,33076 | 0,18684 |
| 8 ms | 47 | 0,00407 | 0,00797 | 0,29448 | 0,23929 |
| 19 ms | 47 | 0,29448 | 0,23929 | 0,29448 | 0,23929 |
| 20 ms | 15 | 0,00180 | 0,02252 | 0,00180 | 0,02252 |
| 124 ms | 15 | 0,00180 | 0,02252 | 0,00180 | 0,02252 |

[Zum Nachrechnen](tests/Compare-Upcoming.ps1) den Ordner der separaten Testversion mit `-ChecksFolder` angeben. Wir lasen dieselben 128 künstlichen Ereignisse zu sieben Zeitpunkten ab und vertauschten danach die Füße. Die mittleren quadratischen Fehler waren in beiden Richtungen gleich. Kleinere Werte sind besser. Beide Schätzungen zählen erste Antworten im selben künftigen Intervall. Die eine teilt durch die Anzahl aller früheren Vergleichsfälle, die andere nur durch die Anzahl der bis dahin stillen Fälle. Beide addieren eins zum Zähler und zwei zum Nenner.

Bei **20 ms** erhöhte die kleinere Vergleichsgruppe den Fehler. Es blieben nur Versuche ohne Antwort übrig, sodass der Zusatz im Zähler stärker ins Gewicht fiel. Die Testfolge wiederholt sich und die sieben Messungen pro Ereignis hängen zusammen. Daraus lässt sich keine Leistung bei einer echten Landung ableiten.

## Welche Antwort steht noch aus?

[Schloegl und Kollegen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3441070/) zeigten, dass Graupapageien das Ausbleiben eines Geräuschs beim Schütteln eines Behälters als Hinweis nutzen konnten. Der Erfolg hing von der Art der Bewegung ab. Dazu passt die Unterscheidung in *The Alex Studies* zwischen [nachgewiesener Abwesenheit](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) und einer lückenhaften Beobachtung. Hier prüfen wir eine Zeitrechnung. Sie belegt kein Schlussfolgern durch Ausschluss bei Jako.

![Je 128 Versuche pro Zeile. Orange zeigt bereits eingetroffene Antworten, Grün bewertete Vorhersagen und Grau die ersten Beispiele.](packet-window.svg)

Jede Zeile enthält dieselben 128 künstlichen Kontakte. Orange markiert Antworten, die schon im ersten Paket enthalten sind. Grün zeigt die noch bewertbaren Vorhersagen. Grau steht für zwei erste Beispiele ohne Vorgeschichte. Die Reihenfolge der 1-ms-Messwerte bleibt gleich.

[Der neue Vergleich](src/ToeSequence.cs) berücksichtigt, wie lange die Relaiszelle des zweiten Fußes schon still geblieben ist. Nach 7 ms kommt eine frühere Antwort bei 6 ms als nächstes Ereignis nicht mehr infrage. Wir vergleichen die ursprüngliche Vorhersage mit einer Schätzung aus früheren Fenstern, die bei 7 ms noch still waren. Vollständige Fenster ohne Antwort zählen mit. Bei einer Messlücke entfällt die Beobachtung. Die ursprüngliche Frist von 125 ms bleibt bestehen.

Bei 16 ms sank der mittlere quadratische Fehler in den **66** bewertbaren Versuchen **von 0,02579 auf 0,02032**. In der ersten Hälfte der 32-ms-Reihe stieg er leicht von 0,06574 auf 0,06596. Vergleiche sind innerhalb einer Zeile sinnvoll, da sich die verbleibende Zeit und die bewerteten Versuche ändern. Die [Anzeige](src/CareReading.cs) trennt bereits gelieferte von späteren Antworten. Hier messen wir nur die Wartezeit innerhalb eines Pakets. Die Desktopversion liefert weiterhin einzelne Körperhaltungen.

## Wenn beide Füße ein Paket senden

Alle 16 ms kommt eine Messung an. Sie kann einen einzelnen Druckwert, den Mittelwert über das Intervall oder sechzehn getrennte Mittelwerte über jeweils 1 ms enthalten. Nur die letzte Variante bewahrt die Reihenfolge der gemessenen Veränderungen innerhalb des Intervalls.

[Der neue Eingang](src/PlantarAfferents.cs) prüft das ganze Paket, bevor er die erste Zeile verarbeitet. Bei einer Wiederholung, einer Lücke in der Reihenfolge oder einer fehlerhaften letzten Zeile verwirft er das gesamte Paket. Die Quelle kann fehlende Daten nachreichen oder einen neuen Datenstrom beginnen. Jede gültige Zeile geht genau einmal in zeitlicher Reihenfolge in den Speicher ein. Die [Anzeige](src/CareReading.cs) nennt den größten Messabstand und zählt interpolierte Schritte und Schritte aus Intervallmitteln getrennt.

| 128 künstliche Kontaktpaare mit Lieferung alle 16 ms | Kein Beginn | Gemeinsamer Beginn | Ein Fuß zuerst | Danach Antwort des zweiten Fußes |
|---|---:|---:|---:|---:|
| Ein Momentanwert | 56 | 20 | 52 | 0 |
| Ein Intervallmittel | 16 | 32 | 80 | 0 |
| Sechzehn Einzelmittel | 0 | 0 | 128 | 128 |

Die letzte Spalte ist eine Teilmenge der vorigen. Sie zählt eine Relaisantwort innerhalb von 125 ms nach dem ersten Messintervall. Daraus lässt sich die Reihenfolge der Berührungen nicht sicher ableiten. In einem getrennten Vergleich über 256 Fenster lieferten dieselben 1-ms-Daten einzeln, in Gruppen von 16 und in wechselnden Paketgrößen identische Relaisverläufe und Zeitfehler. Die Übertragung dauert weiterhin ihre Zeit.

[Ableitungen am Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) zeigen kurze Antworten auf sich verändernde Reize. Daraus ergeben sich keine Parameter für Graupapageienfüße. Aus [der Arbeit mit Alex zur Abwesenheit](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) übernehmen wir einen methodischen Vorbehalt. Ein verpasstes Ereignis belegt keine Abwesenheit.

## Welches Signal ist noch unterwegs?

Wenn die Relaiszelle des ersten Fußes feuert, kann ein Signal des zweiten schon unterwegs sein. [Das Sinnesmodell](src/PlantarAfferents.cs) prüft am Ende des ersten Druckmessintervalls die in den letzten drei Millisekunden ausgesandten Signale. Ein genau dann eingetroffener Impuls zählt bereits als angekommen. Feuern die Relais beider Füße im selben Messintervall, bekommt keiner den Vorrang.

[Der neue Speicher](src/ToeSequence.cs) lernt, wann das Relais für steigende Last am anderen Fuß erstmals feuert. Für jede der nächsten 125 Millisekunden sagt er voraus, ob das bis dahin geschehen sein wird. Ein vollständig beobachtetes stilles Intervall zählt. Eine Messlücke verwirft die Beobachtung. Der Vergleich beginnt erst, wenn derselbe Fuß und dieselbe Zehengruppe schon unter beiden Bedingungen den Anfang gemacht haben. Aus *The Alex Studies* und [Pepperbergs Untersuchung zur Abwesenheit](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) übernehmen wir eine methodische Unterscheidung. Fehlende Beobachtungen belegen keine Abwesenheit. Diese Messung erlaubt keinen Schluss auf Begriffslernen.

![Mittlerer quadratischer Zeitfehler für Versuchspaare. Das Signal unterwegs hilft vor Versuch 33 und schadet unmittelbar nach dem Wechsel.](relay-timing.svg)

**A** fasst beide Bedingungen zusammen. **B** unterscheidet, ob ein Signal unterwegs ist. **C** unterscheidet sie ebenfalls und halbiert das Gewicht älterer Beobachtungen alle vier passenden Ereignisse. Jeder Punkt mittelt zwei Versuche. Kleinere Werte sind besser.

| Versuche | A | B | C |
|---|---:|---:|---:|
| 3–32 | 0,03761 | 0,02252 | 0,03312 |
| 33–64 nach dem Wechsel | 0,02307 | 0,03706 | 0,02822 |
| 33–64 in der getrennten Kontrollreihe ohne Wechsel | 0,02899 | 0,00170 | 0,01510 |

[Mit `-Transit` nachrechnen](tests/Measure-SupportEdge.ps1). Anfangs setzten beide Lasten gleichzeitig ein. Ab Versuch 33 begann die 16-ms-Last 2 ms und die 32-ms-Last 12 ms vor der 8-ms-Last. Vertauschte Füße ergaben dieselben Fehlerwerte. Die [Anzeige](src/CareReading.cs) zeigt A und B. Die Leitungszeit von 3 ms ist eine Modellannahme. [Messungen am Entenschnabel](https://pmc.ncbi.nlm.nih.gov/articles/PMC1350217/) zeigen rasch adaptierende Sinneseinheiten in einer anderen Art und einem anderen Gewebe. Sie liefern keine Leitungszeit für Graupapageienzehen.

## Kann eine Überraschung sich selbst bestätigen?

Nach einem Laut erscheinen meist zwei Formen zusammen. Diesmal fehlt eine. Wie stark sollte diese einzelne Erfahrung die nächste Vorhersage für die fehlende Form senken? In [Pepperbergs Studie](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) konnte Alex mitteilen, dass zwei sichtbare Gegenstände keines der untersuchten Merkmale gemeinsam hatten. Diese Unterscheidung aus *The Alex Studies* ist hier wichtig. Bei unvollständiger Sicht bleibt das Ergebnis offen. Dann fällt der gesamte Lernschritt aus. Der Vorhersagefehler der Software erlaubt keinen Schluss auf Begriffsverständnis.

[Die neue Berechnung](src/SightForecast.cs) trennt jede Kombination aus Laut und Ziel. Bei geklärtem Ausgang multiplizieren wir die Änderung der Vorhersage durch den Laut mit dem Fehler der rein visuellen Vorhersage. Die mit der Zeit abklingenden Beiträge ergeben die Summe `S`. Die Summe ihrer einzelnen Quadrate ist `Q`. Von einem negativen Gewicht behalten wir den Anteil `max(0, 1 − Q/S²)`. Damit entfällt das Produkt jeder Beobachtung mit sich selbst. Eine Beobachtung allein kann den gegenläufigen Zusammenhang nicht stützen. Zwei übereinstimmende können es. Getrennte Beobachtungsfenster können weiterhin voneinander abhängen.

| Mittlerer quadratischer Fehler über 200 Durchläufe | Ohne negative Gewichte | Mit Vorzeichen | Mit zusätzlicher Bestätigung |
|---|---:|---:|---:|
| Stabile Beziehungen | 0,194828 | 0,172726 | 0,175174 |
| Zufällige Ziele | 0,255153 | 0,255203 | 0,255182 |

Gegenüber der Variante mit Vorzeichen sank der Fehler mit zusätzlicher Bestätigung in **129 von 200** Zufallsfolgen und stieg in allen 200 stabilen Folgen. Das [Anzeigefenster](src/CareReading.cs) weist den Fehler getrennt aus. Zum Nachrechnen dienen das [Zufallsskript](tests/Measure-TargetNoise.ps1) mit `-CoherentTarget -FirstSeed 477000` und der [Paarvergleich](tests/Measure-SightForecast.ps1) mit `-CoherentTarget`. Eine getrennte Rechnung wich in allen 8.192 Zeilen um weniger als 10⁻¹² ab.

## Wenn ein Hinweis in die andere Richtung weist

Angenommen, die Szene allein ergibt eine Wahrscheinlichkeit von 0,50 für ein Ziel. Mit Laut liegt die erste Schätzung bei 0,75. [Das bisherige Modell](#wie-viel-gewicht-bekommt-das-einzelne-ziel) konnte diese Schätzung auf 0,50 senken. Der neue Vergleich lässt auch niedrigere Werte zu. Ein gelerntes Gewicht von −0,4 ergäbe `0,50 − 0,4 × (0,75 − 0,50) = 0,40`.

[Beide Schätzungen](src/SightForecast.cs) verwenden dieselben Beobachtungen und dasselbe nichtnegative Anfangsgewicht. Bei der zweiten haben wir die Untergrenze des Gewichts von 0 auf −1 gesenkt. Nur Erfahrungen mit diesem Wort und diesem Ziel können das Vorzeichen umkehren. Die Wahrscheinlichkeit bleibt zwischen null und eins. Eine unklare Sichtung setzt die gesamte Aktualisierung aus. [Die Anzeige](src/CareReading.cs) nennt die Fehler und zählt die Durchgänge, in denen sich beide Vorhersagen unterschieden.

[Beim einmaligen Wechsel mit `-SignedTarget`](tests/Measure-SightForecast.ps1) gab es den ersten Unterschied in Durchgang 9. Als die Zuordnung in Durchgang 65 wechselte, **stieg der quadratische Fehler von 0,3663 auf 0,4133**. Im Mittel über 128 Durchgänge sank er von 0,1909 auf 0,1659. Bei einem Wechsel alle acht Durchgänge verschwand der Vorteil.

![Bei zufälligen Zielen sank der Fehler in 54 Läufen und stieg in 146. Die Balken sind nach der Differenz sortiert.](opposing-cues.svg)

Jeder Balken steht für einen von 200 Läufen mit **zufällig gewählten Zielen**. Die Reihenfolge folgt der Änderung des mittleren quadratischen Fehlers. Unter null half der mögliche Vorzeichenwechsel. Im Mittel erhöhte er den Fehler in dieser Kontrolle um etwa 0,000083.

| Zweite Gruppe, 256 Zeitfenster je Lauf | Bisheriges Gewicht | Mit Vorzeichenwechsel | Läufe mit kleinerem Fehler |
|---|---:|---:|---:|
| Stabile Zuordnungen | 0,19493 | 0,17296 | 200/200 |
| Zufällige Ziele | 0,25521 | 0,25529 | 54/200 |
| Beide Zuordnungen können wechseln | 0,24288 | 0,24083 | 194/200 |
| Nur das Ziel von B ist zufällig | 0,22508 | 0,21415 | 200/200 |

[Wiederholen mit `-SignedTarget -FirstSeed 877000`](tests/Measure-TargetNoise.ps1). Beide Schätzungen erhalten jeweils dieselbe Zufallsfolge. Die künstlichen Daten prüfen die Vorhersage visueller Klassen. [Pepperbergs Studie mit Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) und [Kapitel 6](https://ereader.perlego.com/1/book/1812692/12) gaben den Anstoß, beobachtete Abwesenheit und fehlende Beobachtungen zu trennen. Der Test belegt weder Begriffsverständnis noch einen biologischen Hemmungsmechanismus.

## Wie viel Gewicht bekommt das einzelne Ziel?

[Beim letzten Vergleich](#wenn-zwei-ziele-sich-trennen) hatten wir zwei Vorhersagen für jede visuelle Klasse. Eine nutzt ein gemeinsames Gewicht für alle Klassen. Die andere verwendet für jede Klasse ein eigenes Gewicht. [Das neue Modell](src/SightForecast.cs) lernt für jedes Wort, in welchem Verhältnis es die beiden Wahrscheinlichkeiten mischen soll. Es bewertet zuerst die Vorhersage und lernt erst danach aus dem Ergebnis.

![Bei Laut A bleibt das Gewicht für das einzelne Ziel auf eins. Bei B sinkt es mit Schwankungen auf 0,116.](target-share.svg)

Die waagerechte Achse zählt die Wiederkehr der Szene. Die senkrechte Achse zeigt den Anteil der klassenspezifischen Vorhersage **beim nächsten Auftreten des Lautes**. In den schattierten Abschnitten sagte B dasselbe Ziel wie A voraus. Im Durchgang 128 betrug der verwendete Anteil für B null. Durch die Beobachtung stieg der nächste Anteil auf 0,116. Dieser Wert gibt keine Wahrscheinlichkeit für das Wiedererkennen von B an.

| Mittlerer quadratischer Fehler über 128 künstliche Durchgänge | Gemeinsam | Je Ziel | Gelernte Mischung |
|---|---:|---:|---:|
| Nur B wechselt das Ziel | 0,25634 | 0,21779 | 0,21750 |
| Nur B wechselt und tritt jeden vierten Durchgang auf | 0,25703 | 0,19592 | 0,19424 |
| Beide wechseln alle acht Durchgänge | 0,25634 | 0,25970 | 0,25869 |
| Beide wechseln einmal nach Durchgang 64 | 0,25634 | 0,19089 | 0,19132 |

Bei jedem Laut beginnen beide Vorhersagen mit gleichen Anteilen. Wir schätzen den Anteil anhand des quadratischen Fehlers und begrenzen ihn auf 0 bis 1. Das Anfangsgewicht beträgt 1/16. Nach 16 vollständigen, aussagekräftigen Wiederholungen desselben Lautes halbiert sich der Einfluss älterer Beobachtungen. Ein Zeitfenster zählt unabhängig von der Zielzahl einmal. Unvollständige Beobachtungen und identische Vorhersagen lassen diese Zeitrechnung ruhen. Die Werte sind Modellannahmen. [Berechnung mit `-AdaptiveTarget`](tests/Measure-SightForecast.ps1).

[Alex’ Vergleiche relativer Größen](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Kapitel 9](https://ereader.perlego.com/1/book/1812692/15) gaben den Anstoß, eine Beziehung zu ändern und eine zweite konstant zu halten. Hier erfassen wir die Vorhersage visueller Klassen. Die Aufgabe prüft kein Verständnis von Größen, Wörtern oder Beziehungen.

**Eine Gegenprobe mit Störungen.** Bei [einer zweiten Berechnung](tests/Measure-TargetNoise.ps1) wechselte die Reihenfolge der Laute. Für vier Bedingungen nutzten wir dieselben 200 Startwerte mit jeweils 256 Zeitfenstern. Die Ausgangswahrscheinlichkeiten lagen mit Laut bei 0,75 und ohne Laut bei 0,50. Mit Wahrscheinlichkeit 0,08 vertauschten wir das gewählte Ziel. Mit Wahrscheinlichkeit 0,15 ließen wir das zweite Ergebnis offen. Die Mischung hatte **in allen vier Bedingungen einen höheren mittleren Fehler als die Vorhersage je Ziel**. War nur das Ziel von B zufällig, schnitt die Mischung in lediglich 32 von 200 Läufen besser ab. Beide Fehler bleiben in der Anzeige sichtbar.

## Wenn zwei Ziele sich trennen

[Jedes Wort](#jedes-wort-einzeln-betrachten) hat bereits eine eigene Vorgeschichte. Jetzt lernt das [Modell](src/SightForecast.cs) zusätzlich für jede visuelle Klasse, wie sehr es sich auf dieses Wort verlassen kann. Eine neue Kombination beginnt mit der gemeinsamen Vorhersage. Wenn das Wort eine Klasse wiederholt besser vorhersagt als die Szene allein, kann sein Gewicht für diese Klasse steigen. Für die andere Klasse kann es sinken.

![Die durchgezogene Kurve steigt beim Wechsel in Durchgang 65 über die gestrichelte Linie und fällt in Durchgang 73 wieder darunter.](target-reversal.svg)

Jeder Punkt zeigt den mittleren quadratischen Fehler für beide Ziele bei **einer einzigen Rückkehr**. Die gestrichelte Linie verwendet das gemeinsame Gewicht. Die roten Punkte markieren die acht Rückkehrereignisse, bei denen getrennte Gewichte schlechter abschnitten. Die beiden Laute wechselten sich ab, jeder kam in dieser Zeit viermal vor.

| 128 künstliche Durchgänge | Gemeinsames Gewicht | Gewicht je Ziel |
|---|---:|---:|
| Jeder Laut sagt sein eigenes Ziel voraus | 0,2563 | 0,1759 |
| Beide Ziele kehren gemeinsam zurück | 0,0654 | 0,0644 |
| Wechsel nach Durchgang 64 | 0,2563 | 0,1909 |
| Wechsel alle acht Durchgänge | 0,2563 | 0,2597 |

Für jedes Ziel ziehen wir die Vorhersage aus der Szene allein von zwei Werten ab. Aus der Vorhersage mit Wort ergibt sich so `x`, aus dem beobachteten Ergebnis `r`. Das Gewicht berechnen wir als `(gemeinsames Gewicht + Σxr) / (1 + Σx²)`, begrenzt auf 0 bis 1. Im Modell halbiert sich der Einfluss alter Daten nach vier weiteren aussagekräftigen Beobachtungen derselben Kombination. Bei identischen Vorhersagen bleibt die lokale Vorgeschichte unverändert. Schon ein einziges ungewisses Ziel setzt die Aktualisierung für diesen Vergleich aus. [Die Anzeige](src/CareReading.cs) vergleicht beide Fehler für dieselben vollständig beobachteten Durchgänge.

[Kapitel 8 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/14) und [Pepperbergs Experiment](https://pubmed.ncbi.nlm.nih.gov/1395498/) unterscheiden die Auswahl des passenden Gegenstands von seiner Beschreibung. [Der Test mit `-TargetGain`](tests/Measure-SightForecast.ps1) prüft die Vorhersage visueller Klassen. Er belegt weder Wortverständnis noch individuelles Wiedererkennen.

## Jedes Wort einzeln betrachten

In [Pepperbergs Studie mit Alex](https://pubmed.ncbi.nlm.nih.gov/1395498/) beschrieb eine Frage den gesuchten Gegenstand anhand zweier Merkmale und fragte nach einem dritten. Aus [Kapitel 8 von The Alex Studies](https://ereader.perlego.com/1/book/1812692/14) haben wir eine engere Frage abgeleitet. Verbessert ein bestimmtes Wort die Vorhersage eines visuellen Ziels, wenn eine vertraute Szene wiederkehrt?

![Im künstlichen Beispiel bleibt die Fehlerdifferenz für A negativ. Für B ist sie erst positiv, dann unbestimmt und ab Rückkehr 146 negativ.](cue-evidence.svg)

Die waagerechte Achse zählt die Rückkehr beider Laute zusammen. Senkrecht steht je Laut der **mittlere quadratische Fehler mit Wort abzüglich des Fehlers für die Szene allein**. Unter null war die Vorhersage mit Wort besser. Das orange Band umfasst beide möglichen Ergebnisse für nur einmal gesichtete Ziele. Seine Breite folgt aus fehlenden Beobachtungen. Ein statistisches Konfidenzniveau hat es nicht.

Im Beispiel mit einem Ziel erscheint dieses nach Fenster 64 auch bei B. Zwischen 65 und 128 gibt es in jedem vierten Fenster nur eine Sichtung. Bei Rückkehr 128 liegt die Differenz für B zwischen −0,05678 und +0,02607. Bei 146 liegt selbst die Obergrenze unter null. Das Ergebnis für A kann die Unsicherheit für B nicht auflösen.

[Das Modell](src/SightForecast.cs) legt beide Vorhersagen vor dem Ergebnis fest. Es bewertet sie am selben möglichen Ausgang, mittelt zuerst über Ziele und zählt jedes geeignete Fenster einmal pro Vergleich. Bei lückenhaften Beobachtungen bleiben die gelernten Gewichte erhalten. [Die Anzeige](src/CareReading.cs) zählt Fälle mit einer und mit mehreren Zwischenszenen getrennt. Der Vergleich belegt kein Wortverständnis und löst keine Reaktion aus.

[Export mit `-CueBounds`](tests/Measure-SightForecast.ps1). Die 12.800 Zeilen enthalten Wiederholungen mit unterschiedlichem Szenenbeginn, anderen vorausgehenden Szenen und verschiedener Zielzahl.

## Wie weit kann die Kostenschätzung danebenliegen?

[Die Vorhersage](#welche-impulse-waren-schon-unterwegs) gibt die Kosten für jeden Fuß getrennt an. Nach 125 ms verwenden wir die größere der beiden Unterschätzungen. Wurde keine Seite unterschätzt, zählt null. Das [Modell](src/HeatWaterBalance.cs) rundet den Betrag auf die nächste halbe Einheit auf. Jedes abgeschlossene Paar zählt einmal.

![Beim Wechsel bei Ereignis 17 standen 111,3 Einheiten Unterschätzung einem Spielraum von 25 gegenüber. Vier Punkte lagen über der Linie.](demand-errors.svg)

Die grüne Linie zeigt den Spielraum **vor** jedem Ereignis. Die Punkte zeigen die anschließend gemessene Unterschätzung in relativen Einheiten. Rot markiert Überschreitungen. Beim 17. Ereignis kehrte sich das Verhältnis der beiden Lasten um. Erst nach diesem Ergebnis stieg der Spielraum.

| Ereignisse 17–32, Abtastabstand 1 ms | Mittlerer Spielraum | Überschreitungen |
|---|---:|---:|
| Stabile Beziehung | 20,09 | 1 von 16 |
| Ein Wechsel | 50,44 | 4 von 16 |
| Wechsel alle vier Ereignisse | 79,63 | 0 von 16 |
| Nur der Fuß mit wechselnder Last liefert den Hinweis | 3,50 | 0 von 16 |

Die beiden Folgen ohne Überschreitung hatten sehr unterschiedliche Spielräume. Die [Anzeige](src/CareReading.cs) wartet auf vier ausgewertete Ereignisse mit gleichem Druckmuster. Aus *n* aufsteigend geordneten Werten nimmt sie den Rang `ceil(0,8 × (n + 1))`, beginnend bei eins. Bei wechselnden Bedingungen ist eine Abdeckung von 80 % nicht garantiert. [Mit `-MarginDemand` reproduzieren](tests/Measure-ToeSequence.ps1). Gespiegelte und wiederholte Folgen prüfen die Konsistenz.

[Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Kapitel 9](https://ereader.perlego.com/1/book/1812692/15) gaben den Anstoß, vertraute und veränderte Beziehungen zu vergleichen. [Messungen an Axonen von Ratten](https://pubmed.ncbi.nlm.nih.gov/19745156/) untersuchten Ionenströme. Keine dieser Quellen liefert unsere Kostenwerte. Der Spielraum ändert weder die Reserven noch die [Wärme- und Wasserbilanz](research.de.md#wenn-beide-speicher-wieder-voll-sind).

## Welche Impulse waren schon unterwegs?

Am Ende einer Druckmessung zählt das [Sinnesmodell](src/PlantarAfferents.cs) die in den letzten drei Millisekunden ausgesandten Impulse. Bei lückenloser Messung kommen sie in den nächsten 125 ms an. Eine Lücke beendet den Vergleich. Die [Anzeige](src/CareReading.cs) stellt die ursprüngliche Schätzung erst nach Ablauf des Intervalls den erfassten Kosten gegenüber.

Das [Kostenmodell](src/HeatWaterBalance.cs) veranschlagt je 1 Einheit pro Aussendung, 2 pro Ankunft und 0,5 pro Impuls eines nachgeschalteten Neurons. Es beginnt mit dem Dreifachen der [erwarteten Aussendungen](#wann-zählen-jüngere-erfahrungen-mehr) und addiert zweimal die Zahl der bereits ankommenden Impulse. Die mittlere Korrektur lernt es aus früheren Ereignissen mit gleichem Druckmuster. Sie berücksichtigt nachgeschaltete Neuronen und zieht die Ankunftskosten der am Ende noch unterwegs befindlichen Impulse ab. Die Schätzung verbraucht keine Reserven.

| Mittlerer absoluter Fehler in relativen Einheiten | Bisherige mittlere Kosten | Nur Aussendungen | Mit ankommenden Impulsen | Mit gelernter Korrektur |
|---|---:|---:|---:|---:|
| Stabile Beziehung zwischen den Füßen | 58,66 | 16,01 | 14,24 | 14,29 |
| Ein Wechsel | 58,66 | 51,12 | 51,12 | 49,82 |
| Wechsel alle vier Ereignisse | 58,66 | 60,98 | 60,98 | 61,00 |
| Nur der Fuß mit wechselnder Last liefert den Hinweis | 65,90 | 12,50 | 9,50 | 0,17 |

[Mit `-ExpectedDemand`](tests/Measure-ToeSequence.ps1) für den Fuß mit wechselnder Last bei Ereignis 17–32 und 25 ms Abtastabstand reproduzierbar. In der letzten Zeile kostete Ereignis 17 bei 39 Aussendungen, 42 Ankünften und 19 nachgeschalteten Impulsen 132,5 Einheiten. Die Schätzung lag bei 132,69. Bei 1 ms Abtastabstand war an diesem Fuß zu Beginn kein Impuls mehr unterwegs. Die Lage des Messfensters spielt eine Rolle.

[Experimente an Axonen im Hippocampus von Ratten](https://pubmed.ncbi.nlm.nih.gov/19745156/) untersuchten Ionenströme während eines Aktionspotenzials. Die Kosten pro Impuls sind Modellannahmen. [Wärme und Wasser](research.de.md#wenn-beide-speicher-wieder-voll-sind) berechnen wir weiterhin aus den tatsächlich aufgetretenen Modellereignissen. [Alex’ Größenvergleiche](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Kapitel 9](https://ereader.perlego.com/1/book/1812692/15) gaben Anregungen zur Variation der Beziehungen zwischen Hinweisen. Sie liefern keine physiologischen Konstanten.

## Wann zählen jüngere Erfahrungen mehr?

Beim [Vergleich zweier Auswertungen](#wie-lange-zählt-ein-früheres-druckmuster) halfen jüngere Erfahrungen nach einem Wechsel. Bei häufigen Wechseln stieg der Fehler. Die [neue Schätzung](src/ToeSequence.cs) lernt, wie sie beide Vorhersagen für die nächsten 125 ms gewichten soll.

![Die Beziehung kehrt sich bei Ereignis 17 um. Erst bei Ereignis 19 steigt das Gewicht für jüngere Erfahrungen, und die Schätzung fällt zu hoch aus.](combined-demand.svg)

**I** zeigt das Gewicht der jüngeren Erfahrung vor jedem Ergebnis. **II** zeigt die vorhergesagte Impulszahl abzüglich der gemessenen Zahl am Fuß mit wechselnder Last. Beim 17. Ereignis kehrte sich der Zusammenhang um. Das Gewicht erreichte beim 19. Ereignis 0,71 und beim 21. Ereignis 1. Auch bei einem Gewicht von 1 zählen ältere Beispiele noch mit vermindertem Einfluss.

Bei jedem neuen Druckmuster beginnen beide Vorhersagen mit gleichem Gewicht. Für beide Füße gemeinsam wählen wir ein Gewicht zwischen 0 und 1. Wir minimieren die Summe früherer quadratischer Fehler zuzüglich des quadrierten Abstands des Gewichts von 0,5. Erst nach der Bewertung wird das Gewicht angepasst. Stimmen beide Vorhersagen überein, bleibt das Gewicht gleich.

| Mittlerer absoluter Fehler je Fuß, Ereignisse 17–32 | Alle Ereignisse gleich gewichtet | Jüngere Ereignisse stärker gewichtet | Gelernte Mischung |
|---|---:|---:|---:|
| Stabile Beziehung | 2,00 | 2,34 | 2,00 |
| Ein Wechsel | 11,69 | 6,78 | 6,86 |
| Wechsel alle vier Ereignisse | 8,37 | 9,67 | 8,37 |

[Mit `-CombinedDemand`](tests/Measure-ToeSequence.ps1) bei 1 ms Abtastabstand reproduzierbar. Die [Anzeige](src/CareReading.cs) zeigt den laufenden Fehler. Die Mischung kann hinter der besseren Schätzung bleiben. [Alex’ Übertragung von Größenvergleichen](https://pubmed.ncbi.nlm.nih.gov/1935007/) und [Kapitel 9](https://ereader.perlego.com/1/book/1812692/15) gaben den Anstoß, erste und spätere Ergebnisse getrennt zu betrachten. [Messungen am Sprunggelenk von Hühnern](https://pubmed.ncbi.nlm.nih.gov/1436491/) beschreiben Reaktionen auf mechanische Reize. Keine dieser Studien belegt eine Lernregel für die Füße von Graupapageien.

## Wie lange zählt ein früheres Druckmuster?

[Alex übertrug Größenvergleiche auf neue Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/). Nach dem Vorbild von [Kapitel 9 in *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) betrachten wir die erste Begegnung mit einer veränderten Beziehung getrennt vom späteren Abschneiden. Die Druckaufgabe und die Zeitkonstanten haben wir selbst gewählt.

[Beide Schätzungen](src/ToeSequence.cs) nutzen die Signale beider Füße. **B** gewichtet alle abgeschlossenen Beispiele mit dem gleichen Muster aus Zu- und Abnahmen gleich. Bei **C** halbiert sich das Gewicht eines Beispiels nach vier weiteren passenden Beobachtungen. Abbrüche, doppelte Messungen und andere Muster ändern die Gewichte nicht. Die [Anzeige](src/CareReading.cs) nennt den mittleren absoluten Fehler für die Zahl neuer Sinnesimpulse in den nächsten 125 ms.

![Fehler je Fuß über acht Blöcke. Nach einem Wechsel in I erholt sich C schneller. Bei wiederholtem Wechsel in II liegt B oft vorn.](recent-demand.svg)

Jeder Block umfasst vier Ereignisse bei 1 ms Abtastabstand. Das erste Ereignis schafft die Ausgangsbasis. Schattierte Flächen kennzeichnen die umgekehrte Beziehung. Beim 17. Ereignis in **I** lagen die Fehler bei 17,61 und 17,84 Impulsen je Fuß. Erst danach verbesserte sich die Schätzung.

| Mittlerer Fehler bei den Ereignissen 17–32 | B | C |
|---|---:|---:|
| Stabile Beziehung | 2,00 | 2,34 |
| I · Ein Wechsel | 11,69 | 6,78 |
| II · Wechsel alle vier Ereignisse | 8,37 | 9,67 |

[`-RecentDemand`](tests/Measure-ToeSequence.ps1) erzeugt 1.024 Ereignisse einschließlich vertauschter Füße, wiederholter Messungen und einer Abtastung alle 25 ms. Die Tabelle verwendet einzelne Vorhersagen. Die Fehlerspalten im Export enthalten fortlaufende Mittelwerte.

Beide Schätzungen verwenden einen festen Strafterm von einem Impuls zum Quadrat. Bei C erhalten frühere Beispiele zusammen weniger Gewicht. Der Strafterm wirkt daher stärker. Zur Kontrolle skalierten wir die Gewichte vor jeder Schätzung so, dass ihre Summe der Anzahl früherer Beispiele entsprach. Die mittleren Fehler für I und II lagen dann bei 6,77 und 9,67. Der Zielkonflikt blieb bestehen.

## Was verrät ein Fuß über den anderen?

[Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) und [die Studie zur relativen Größe mit Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) gaben uns eine Idee für den Kontextwechsel. Wir halten das erste Signal konstant und variieren das zweite. Hier prüfen wir, ob das zweite Signal eine numerische Vorhersage verbessert. Alex verglich in seinem Versuch Gegenstände. Dieser Versuch liefert keine Messwerte für Fußreflexe.

In unseren [künstlichen Druckfolgen](tests/Measure-ToeSequence.ps1) bleibt die Last eines Fußes bei 0,50 oder 0,75. Die Last des anderen beginnt bei 0,25 oder 0,40 und steigt immer um 0,25. Bevor sie sich erneut ändert, geben wir eine Vorhersage ab. **A** nutzt die vorangegangene Daueraktivität des jeweiligen Fußes. **B** berücksichtigt zusätzlich den Teil des anderen Signals, den eine lineare Anpassung an das erste Signal nicht erklärt. Ein konstanter oder doppelter Eingang lässt die Schätzung A unverändert. Beide Verfahren lernen nur aus früheren abgeschlossenen Ereignissen mit demselben Muster von Druckanstieg und Druckabfall.

![Mittlerer absoluter Fehler in Impulsen pro Fuß. In II kehrt sich der Zusammenhang in Block 5 um und B verliert seinen Vorteil.](paired-demand.svg)

In **I** folgt auf die höhere Last am unverändert belasteten Fuß ein Anstieg am anderen. In **II** kehrt sich diese Zuordnung nach Ereignis 16 um. Die horizontale Achse zeigt acht Blöcke mit je vier Ereignissen bei einem Messabstand von 1 ms. Das erste Ereignis liefert den Ausgangswert. Jeder Punkt zeigt den mittleren absoluten Fehler bei der Vorhersage neuer Sinnesimpulse pro Fuß in den folgenden 125 ms.

| Ereignisse 17–32 | A | B |
|---|---:|---:|
| Stabiler Zusammenhang | 8,22 | 2,00 |
| Umgekehrter Zusammenhang | 8,22 | 11,69 |
| Umkehr nach jeweils vier Ereignissen | 8,22 | 8,37 |
| Das eigene Signal genügt | 0,02 | 0,02 |

Mit `-PairedDemand` lassen sich 1.024 Ereignisse ausgeben, einschließlich vertauschter Seiten, doppelter Messungen und eines zweiten Messabstands. [Das Lernverfahren](src/ToeSequence.cs) führt Mittelwerte und Kovarianzen für eine Sitzung fort. Das lineare Modell und die Regularisierung haben wir gewählt. Die größeren Fehler nach einer Umkehr zeigen die Grenzen einer Bewertung anhand wiederholter Beispiele.

## Vor der Druckänderung

In [Pepperbergs Studie zur relativen Größe](https://pubmed.ncbi.nlm.nih.gov/1935007/) konnte Alex einen Gegenstand mit einem zweiten vergleichen. [Kapitel 9 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) gab den Anstoß, ein Signal konstant zu halten und seinen Kontext zu verändern. Hier geht es um die Vorhersage von Fußsignalen. Daraus lässt sich kein Verständnis relativer Größe ableiten.

[Messungen am Sprunggelenk von Hühnern](https://pubmed.ncbi.nlm.nih.gov/1436491/) zeigten schnell und langsam adaptierende Sinnesantworten. Das [Fußmodell](src/PlantarAfferents.cs) verarbeitet anhaltenden Druck, Zunahme und Abnahme getrennt. Zeitverlauf und Impulsraten beruhen auf Modellannahmen. Vergleichbare Messungen am Graupapagei liegen uns nicht vor.

Nach 250 ms ohne Änderungssignale fasst das [Lernverfahren](src/ToeSequence.cs) alle Zu- und Abnahmen der ersten aktiven Messung zusammen. **A** sagt aus früheren Begegnungen mit diesem Muster die Zahl neuer Sinnesimpulse pro Fuß in den folgenden 125 ms voraus. **B** lernt zusätzlich, wie die anhaltenden Signale jedes Fußes in den vorigen 125 ms mit seiner nächsten Impulszahl zusammenhängen. Dieser Rückblick endet vor der ersten aktiven Messung. Bei einer Unterbrechung lernen beide Verfahren nichts aus dem Ereignis.

![Fehler in Impulsen pro Fuß. B liegt bei Wiederholung näher am Ergebnis als A, direkt nach der unerwarteten Verlagerung aber weiter davon entfernt.](signed-demand.svg)

**I** wiederholt vier Druckmuster auf beiden Seiten. **II** verändert in Block 3 und 4 die Last bei 375 ms erneut, nachdem beide Vorhersagen vorliegen. Die Balken zeigen den mittleren absoluten Fehler pro Fuß bei einer Messung pro Millisekunde. Nur wiederkehrende Muster zählen. Das ergibt 3 Vergleiche in Block 1 und jeweils 8 in den späteren Blöcken. In Block 3 verringerte B den Fehler in I von 1,65 auf 0,01. In II stieg er von 4,65 auf 4,95.

Jeder Fuß lernt pro Muster eine eigene Steigung. Zur Stabilisierung addieren wir 1 zur Quadratsumme im Nenner. Die Vorhersage hat eine Untergrenze von null. Die [reine Beobachtungsanzeige](src/CareReading.cs) vergleicht auch die Gruppierung nach aktiven Füßen oder nur nach Druckanstiegen. Das Gedächtnis bleibt eine Sitzung lang erhalten. [384 künstliche Ereignisse mit `-SignedDemand` ausgeben.](tests/Measure-ToeSequence.ps1)

## Wann können fehlende Bilder das Ergebnis ändern?

[Alex konnte angeben, dass zwei Gegenstände kein Merkmal gemeinsam hatten.](https://pubmed.ncbi.nlm.nih.gov/16812572/) [Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) führte uns bei Jako zu einer engeren Frage. Wie stark beeinflusst eine unsichere Sichtung den Vergleich zweier Verfahren, die sich die Bedeutung eines Lautes aus früheren Beobachtungen erschließen? Die Rechnung belegt kein Verständnis von Abwesenheit.

In der [vorigen Folge](#welche-rückkehren-lassen-belege-altern) kündigten beide Laute ab Rückkehr 65 dasselbe Ergebnis an. Von Rückkehr 65 bis 128 zeigen wir das Ziel jetzt bei jeder vierten Rückkehr nur einmal. Die [Auswertung](src/SightForecast.cs) lässt bei einem unklaren Ziel die Gewichte für die gesamte Rückkehr unverändert. Die [Anzeige](src/CareReading.cs) gibt auch den möglichen Bereich der Fehlerdifferenz an.

![Bei Rückkehr 128 umfasst der Bereich die Null. Von 142 bis 320 liegt er unter null.](clock-bounds.svg)

**A** zeigt die möglichen mittleren Differenzen über alle Rückkehren. **B** berücksichtigt nur vollständige Rückkehren. Die horizontale Achse zählt die Rückkehren von 64 bis 320. Negative Werte sprechen für die jüngere Erfahrung. Bei 128 liegt B bei −0,00285. A reicht von −0,00402 bis +0,00140. Die Rangfolge bleibt offen. Bei zwei Zielen, von denen nur eines unklar ist, reicht A von −0,00402 bis −0,00131.

Für die jüngere Vorhersage *p*, die kumulative Vorhersage *q* und das Ergebnis *y* beträgt die Differenz der quadratischen Fehler `(p−q)(p+q−2y)`. Beide Vorhersagen beziehen sich auf dasselbe Ergebnis. Für ein ungewisses Ziel nehmen wir die kleinere und die größere Differenz bei 0 und 1. Wir mitteln erst innerhalb jeder Rückkehr, dann über alle Rückkehren. Gleiche Vorhersagen erzeugen keine zusätzliche Unsicherheit. Die Grenzen gelten für bereits abgegebene Vorhersagen. Hätte das Modell aus allen fehlenden Ergebnissen gelernt, hätten spätere Vorhersagen anders ausfallen können.

[12.800 künstliche Rückkehren mit `-ClockBounds` nachrechnen.](tests/Measure-SightForecast.ps1) Der Vergleich umfasst direkte und spätere Rückkehren, zwei Zeitpunkte für die erste Ansicht, ein oder zwei Ziele und fünf Sichtbarkeitsmuster.

## Welche Rückkehren lassen Belege altern?

[Alex konnte angeben, ob zwei Gegenstände eine Eigenschaft teilten oder sich unterschieden](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) gab den Anstoß zu einer Unterscheidung im Modell. Bei freier Sicht kann ein fehlendes Ziel als Ergebnis gelten. Bei fehlender Sicht bleibt das Ergebnis offen. Selbst ein klares Ergebnis verrät bei zwei identischen Vorhersagen nichts darüber, welcher man mehr vertrauen sollte. Unser Vergleich misst Vorhersagefehler. Ein Verständnis von Abwesenheit lässt sich daraus nicht ableiten.

[Die erste Vorhersage](src/SightForecast.cs) nutzt nur den Verlauf eines Wortes, die zweite bezieht weitere Wörter ein. Wir beobachten den Anteil der zweiten Vorhersage. **A** behält die [bisherige kumulative Schätzung](#kann-ein-wort-sich-selbst-bestätigen) bei. **B** halbiert den Einfluss älterer Belege nach 16 vollständigen Rückkehren mit unterschiedlichen Vorhersagen. Die Halbwertszeit und die numerische Toleranz von 10⁻¹² haben wir gewählt. Jede Rückkehr zählt unabhängig von der Zielzahl einmal. Auch bei gleichen Vorhersagen fließt ein vollständiges Ergebnis in den mittleren Fehler ein. Die [Beobachtungsansicht](src/CareReading.cs) zeigt, wie oft sich die Vorhersagen unterschieden.

![Ab Rückkehr 65 stimmen die Laute wieder überein. B überschreitet die Hälfte bei 92, A bei 244.](transfer-clock.svg)

Die Grafik zeigt die Rückkehren 60–320. Nach einem Laut erschien das Ziel immer. Nach dem zweiten fehlte es zunächst und erschien ab Rückkehr 65 ebenfalls. Die Schätzungen standen vor jedem Ergebnis fest. Oberhalb von 50 % erhält die Vorhersage mit weiteren Wörtern mehr Gewicht. Daraus lässt sich keine Erkennungsschwelle ableiten.

[Mit `-TransferClock` lassen sich 17.920 künstliche Rückkehren ausgeben](tests/Measure-SightForecast.ps1). Die Tabelle zeigt den mittleren quadratischen Fehler bei Rückkehr 65–128. Kleinere Werte sind besser.

| Beziehung ab Rückkehr 65 | A · Kumulativ | B · Jüngere Belege |
|---|---:|---:|
| Übereinstimmung endet | 0,19368 | 0,18191 |
| Übereinstimmung beginnt | 0,09063 | 0,08338 |
| Wechsel alle 16 Rückkehren | 0,16262 | 0,16329 |

Als die Übereinstimmung bei 65 begann und bei 129 endete, schnitt B bei den Rückkehren 129–192 mit 0,18130 gegenüber 0,17811 schlechter ab. Beide Schätzungen bleiben zum Vergleich verfügbar. Keine bestimmt Sprache oder Bewegung.

## Kann ein Wort sich selbst bestätigen?

[Alex wählte anhand zweier Merkmale einen Gegenstand aus und nannte ein weiteres Merkmal](https://pubmed.ncbi.nlm.nih.gov/1395498/). Angeregt durch die neuen Kombinationen in [Kapitel 4 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10) trennten wir den eigenen Vorhersagewert eines Lautes vom Beitrag anderer Laute. Das Modell sagt voraus, ob ein Ziel erscheint. Daraus lassen sich die bei Alex untersuchten Fähigkeiten im Umgang mit Kategorien nicht ableiten.

Im [bisherigen Vergleich](#wie-viel-lässt-sich-von-einem-wort-auf-ein-anderes-übertragen) ging das aktuelle Wort sowohl in den gemeinsamen als auch in den eigenen Verlauf ein. [Die neue Rechnung](src/SightForecast.cs) entfernt seinen Beitrag aus der gemeinsamen Schätzung, bevor sie diese als Ausgangswert verwendet. Jedes Wort behält seinen eigenen Verlauf. Die Belege anderer Wörter altern auf der gemeinsamen Zeitachse auch bei Beobachtungen des aktuellen Wortes. Eine unvollständige Beobachtung lässt beide Zeitachsen unverändert.

Das Modell kombiniert zwei Vorhersagen. Die erste nutzt allein das Wort, die zweite berücksichtigt auch andere Wörter. Der Anteil der zweiten ergibt sich aus früheren Fehlern. Für jedes Ziel sei *x* die zweite Vorhersage abzüglich der ersten und *e* das Ergebnis abzüglich der ersten. Pro Rückkehr summieren wir die Mittelwerte von *xe* und *x²* getrennt auf. Der nächste Anteil beträgt (0,03125 + Σxe) / (0,0625 + Σx²), begrenzt auf [0, 1]. Die Konstanten für den neutralen Anfangswert von ½ haben wir selbst gewählt. Die [Beobachtungsansicht](src/CareReading.cs) zeigt den Anteil und die Fehler mit und ohne Übertragung.

![Anteil vor jeder Rückkehr. Bei Übereinstimmung steigt er, bei Widerspruch sinkt er. Bei nur einem Laut bleibt er bei der Hälfte.](separate-cues.svg)

**+** steht für ein sichtbares Ziel, **−** für bestätigte Abwesenheit. Vor der dritten Rückkehr lag der Anteil nach A+ B+ bei 62,7 % und nach A+ B− bei 27,7 %. Mit A allein stimmen beide Vorhersagen konstruktionsbedingt überein. 50 % sagen dann nichts über den Nutzen einer Übertragung aus.

[Mit `-SplitCue` lassen sich 7.168 künstliche Rückkehren ausgeben](tests/Measure-SightForecast.ps1). Die Tabelle zeigt den mittleren quadratischen Fehler bei Rückkehr 65–128. Kleinere Werte sind besser.

| Zielmuster | Wort allein | Andere stets einbezogen | Gelernter Anteil | Bisherige Überschneidung |
|---|---:|---:|---:|---:|
| A+ B+ | 0,07252 | 0,06250 | 0,06250 | 0,06250 |
| A+ B− | 0,16126 | 0,18563 | 0,16126 | 0,17101 |
| A+ B− dann A− B+ | 0,19630 | 0,22381 | 0,19630 | 0,20293 |
| A+ B+ dann A− B− | 0,28387 | 0,27461 | 0,27461 | 0,27299 |
| Dreimal A+ pro B− | 0,11687 | 0,14000 | 0,11687 | 0,11036 |
| Nur A+ | 0,07249 | 0,07249 | 0,07249 | 0,06250 |
| Viermal A+, viermal B− im Wechsel | 0,16126 | 0,18504 | 0,16126 | 0,17004 |

In der zweiten Hälfte erreichte die Mischung jeweils den Fehler der besseren ihrer beiden Vorhersagen. In drei Zeilen schnitt die ältere Schätzung besser ab. Bei beiden Umkehrungen blieb erhalten, ob die Laute übereinstimmten.

**Was passiert, wenn sich die Übereinstimmung selbst ändert?** In einer getrennten Rechnung wechselten sich A und B über 320 Rückkehren ab. Nach A erschien das Ziel immer. Ab Rückkehr 65 wechselte B von Anwesenheit zu Abwesenheit oder umgekehrt. Die beiden Grundvorhersagen blieben bei 0,75 und 0,50. Als die Übereinstimmung endete, sank der gelernte Anteil bei Rückkehr 90 erstmals unter die Hälfte. Als die Übereinstimmung begann, überstieg er die Hälfte erst bei Rückkehr 244. Die gesammelten Fehler können die erneute Nutzung anderer Wörter verzögern. Keine Schätzung steuert das Sprechen.

## Wie viel lässt sich von einem Wort auf ein anderes übertragen?

[Ein trainierter Graupapagei unterschied das Benennen eines Gegenstands von der Bitte darum](https://doi.org/10.1017/S014271640000045X). [Kapitel 3 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/9) gab uns den Anstoß, die Vorgeschichte jedes Lautes einzeln zu berücksichtigen. Hier fragen wir, ob ein bestimmtes Wort die Vorhersage verbessert, was gleich zu sehen sein wird. Daraus lassen sich weder Absicht noch Wortverständnis ableiten.

Die [visuelle Vorhersage](src/SightForecast.cs) gibt einem neuen Wort zunächst das gemeinsame Gewicht aus den jüngsten Rückkehren zu einer Szene. Mit eigenen Belegen kann das Gewicht davon abweichen. Wir setzen in die [bisherige Berechnung](#was-trägt-das-wort-zur-vorhersage-bei) statt ½ das aktuelle gemeinsame Gewicht ein und führen für jedes Wort getrennte Summen. Andere Wörter können den gemeinsamen Ausgangswert verändern. Da dieselbe Rückkehr in beide Schätzungen eingehen kann, liefert ihre Übereinstimmung keine unabhängige Bestätigung. Die eigenen Belege eines Wortes verlieren erst nach vier vollständigen Rückkehren mit diesem Wort die Hälfte ihres Einflusses. Die Gewichte stehen vor dem Ergebnis fest. Beim Löschen des Sitzungsverlaufs werden sie zurückgesetzt.

[Mit `-CueReturn` lassen sich 5.120 künstliche Beobachtungen ausgeben](tests/Measure-SightForecast.ps1). Zwei Laute wechselten sich ab. Die Vorhersage mit Wort blieb bei 0,75, die allein aus der Szene bei 0,50. In der letzten Bedingung kam A dreimal so oft vor wie B. Die Tabelle zeigt den mittleren quadratischen Fehler bei Rückkehr 65–128. Kleinere Werte sind besser.

| Wann erschien das Ziel? | Gemeinsamer Verlauf | Gemeinsamer und eigener Verlauf |
|---|---:|---:|
| Nach beiden Lauten | 0,07249 | 0,06250 |
| Nur nach A | 0,27039 | 0,17101 |
| Erst nur nach A, dann nur nach B | 0,26978 | 0,20293 |
| Erst nach beiden, dann nach keinem | 0,26697 | 0,27299 |
| Nur nach dem häufigeren A | 0,20431 | 0,11036 |

![Gewichte für A und B vor jeder Beobachtung. Bei Rückkehr 65 kehrt sich die Beziehung um. Im sechsten Paar danach überholt B den Laut A.](cue-return.svg)

Die Grafik zeigt die dritte Zeile. Bei Rückkehr 65 hatte A noch 78,5 % Gewicht. Bei Rückkehr 75 lag A bei 19,0 %, bei Rückkehr 76 lag B bei 30,3 %. Bei Gewicht null zählt allein die Szene. Das Wort bleibt erhalten. Die [Beobachtungsansicht](src/CareReading.cs) zeigt das letzte Gewicht und den mittleren Fehler. Keine dieser Schätzungen bestimmt, was Jako sagt.

## Was trägt das Wort zur Vorhersage bei?

[Bei zwei Graupapageien spielte gemeinsame Aufmerksamkeit beim Lernen von Bezeichnungen eine Rolle](https://pubmed.ncbi.nlm.nih.gov/8858848/). [Kapitel 2 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/8) brachte uns auf die Frage, was sich schon aus der Szene vorhersagen lässt. Das Modell misst den zusätzlichen Vorhersagewert eines gehörten Wortes. Für Wortverständnis oder gemeinsame Aufmerksamkeit mit einem Menschen bräuchten wir weitere Belege.

[Bei der Rückkehr zu einer Szene](src/SightForecast.cs) nutzt eine Vorhersage frühere Beispiele desselben Wortes. Die andere fasst Beispiele über alle Wörter hinweg zusammen. Beide berücksichtigen die ursprüngliche Szene und die dazwischenliegende. Das Modell lernt nun, wie stark es die erste Vorhersage gewichten soll. Für direkte Rückkehr und Rückkehr über eine weitere Szene führt es getrennte Schätzungen. **A** behält alle vollständigen Beobachtungen dieser Sitzung. **B** halbiert das Gewicht früherer Belege nach jeweils vier vollständigen Rückkehren. Dieses Intervall haben wir gewählt.

Beide Gewichte beginnen bei ½. Vor der Beobachtung der Ziele legen wir sie für das gesamte Fenster fest. Für jedes Ziel sei *d* die Differenz der Vorhersagen und *e* das Ergebnis abzüglich der wortübergreifenden Vorhersage. Wir addieren die Mittelwerte von *de* und *d²* pro Fenster zu getrennten Summen. Bei B vermindern wir vorher die alten Summen. Das nächste Gewicht ergibt sich aus (½ + Σde) / (1 + Σd²), begrenzt auf [0, 1]. Zwei Ziele in einem Fenster zählen zusammen so viel wie eines. Unvollständige Fenster liefern keine neuen Belege und lassen ältere unverändert.

[Mit `-ReturnSound` lassen sich 2.048 künstliche Rückkehren ausgeben](tests/Measure-SightForecast.ps1). Die beiden Vorhersagen blieben bei 0,75 und 0,50. Die Grafik zeigt das Gewicht der ersten Vorhersage **vor** jeder Rückkehr. Ab Rückkehr 33 fehlt das Ziel. Bei Rückkehr 43 gibt A der ersten Vorhersage noch 89,7 % und B null.

![A behält alle Belege. B gewichtet jüngere Belege stärker und sinkt bei Rückkehr 36 unter die Hälfte.](return-sound.svg)

| Ziel nach dem Wort | A · Mittlerer quadratischer Fehler bei Rückkehr 33–64 | B · Gleiches Maß |
|---|---:|---:|
| Immer vorhanden | 0,06250 | 0,07252 |
| Fehlt ab 33 | 0,44045 | 0,28387 |
| Erscheint ab 33 | 0,24882 | 0,10873 |
| Abwechselnd vorhanden und abwesend | 0,25508 | 0,27040 |

Kleinere Fehler sind besser. Die stärkere Gewichtung jüngerer Beobachtungen half bei einem einmaligen Wechsel und schadete bei ständigem Wechsel. Die [Beobachtungsansicht](src/CareReading.cs) zeigt beide Gewichte und Fehler. Keine der Schätzungen bestimmt, was Jako sagt.

## Welcher Hinweis sagt das nächste Signal voraus?

[Alex konnte eine Eigenschaft eines Gegenstands benennen, der durch zwei andere Eigenschaften bestimmt war](https://pubmed.ncbi.nlm.nih.gov/1395498/). Angeregt durch [das Kapitel über Kategorien in *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10) variierten wir, welches Merkmal Information trägt. Eine erfolgreiche Druckvorhersage belegt kein Kategorienverständnis.

[Vier Schätzungen](src/ToeSequence.cs) sagen einen Druckanstieg am anderen Fuß innerhalb von 125 ms voraus. **A** nutzt das anfängliche Zehenmuster. **B** berücksichtigt das Muster und die vorherige Last gemeinsam. **C** verwendet alle früheren Beobachtungen mit derselben Last. **D** verwendet dieselbe Last mit einer Halbwertszeit von vier Beobachtungen. Für jeden Ausgangsfuß gibt es einen eigenen Verlauf.

Jede Schätzung beginnt mit einem Viertel des Gewichts. Vor der Beobachtung kombinieren wir die Wahrscheinlichkeiten. Nach einem gültigen Fenster multiplizieren wir jedes Gewicht mit der Wahrscheinlichkeit, die seine Schätzung dem beobachteten Ergebnis gab. Dann normieren wir die Gewichte und verteilen 1/64 der Gesamtmasse gleichmäßig neu. Diese Variante des [Fixed-Share-Verfahrens von Herbster und Warmuth](https://doi.org/10.1023/A:1007424614876) hält alle vier Schätzungen verfügbar. Den Anteil haben wir für das Modell gewählt. Fehlende Beobachtungen ändern die Gewichte nicht.

[7.200 Fenster mit `-CueHistory` ausgeben](tests/Measure-ToeSequence.ps1). Die Grafik zeigt die Gewichte vor den ersten 61 Beobachtungen nach Umkehr des Lastzusammenhangs. C führt zwei Beobachtungen lang, A von 3 bis 33 und D ab 34. Ein zeitweiliger Vorsprung kann einfach bedeuten, dass die anderen Vorhersagen schlechter waren.

![Anfangs hat die gesamte Lastgeschichte fast 93 Prozent Gewicht. Bei Beobachtung 34 überholt die jüngste Lastgeschichte das Zehenmuster.](cue-history.svg)

| Mittlerer quadratischer Fehler, Runden 7–12 | Bisherige Lastkombination | Vier Schätzungen | Rückblickend beste Einzelschätzung |
|---|---:|---:|---:|
| Immer eine Antwort | 0,00348 | 0,00032 | C · 0,00006 |
| Dieselben zwei Lastzustände | 0,00348 | 0,00036 | C · 0,00006 |
| Umkehr des Lastzusammenhangs | 0,05558 | 0,04809 | D · 0,04919 |
| Nur Zehe 0 entscheidet | 0,26318 | 0,00153 | A · 0,00079 |
| Wechsel von Last zu Zehe 0 | 0,31005 | 0,14266 | A · 0,13386 |

Kleinere Werte sind besser. Die vier Schätzungen zusammen schnitten in allen fünf Reihen besser ab als die bisherige Kombination. In vier Fällen war eine einzelne Schätzung noch besser. In der letzten Reihe folgte bis Runde 6 eine Antwort, wenn zuvor beide Füße oder keiner belastet waren. Danach hing die Antwort davon ab, ob Zehe 0 zur Ausgangsgruppe gehörte. Die [Anzeige](src/CareReading.cs) meldet die Fehler. Keine Vorhersage wählt einen Griff.

**Die Reihenfolge zählt.** In einer getrennten Prüfung mischten wir pro Runde die 60 Muster-Last-Paare. Nach der Umkehr lag der Fehler der Kombination zwischen 0,04781 und 0,04992. Sie schlug D allein in 36 von 40 Durchläufen. Zur Wiederholung mit .NET Framework einen einzigen `Random(73112)` in Tabellenreihenfolge verwenden und das Lernmodell vor jedem Durchlauf zurücksetzen. Pro Runde die Indizes 0–59 nach fortlaufenden `Next()`-Werten sortieren. Index i entspricht Muster 1 + floor(i/4) und Last i modulo 4.

## Was lässt sich auf einen anderen Griff übertragen?

[Alex konnte relative Größen auch bei unbekannten Objekten beurteilen](https://pubmed.ncbi.nlm.nih.gov/1935007/). Die Unterscheidung zwischen erster Antwort und späterem Lernen in [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) wirft eine Frage für das Modell auf. Was verrät ein Anfangsmuster über ein anderes? Hier messen wir, ob innerhalb eines Zeitfensters ein Drucksignal eintrifft. Ein kleiner Fehler belegt kein Begriffslernen.

Der [neue Vergleich](src/ToeSequence.cs) verwendet über verschiedene anfängliche Zehengruppen hinweg eine gemeinsame Wahrscheinlichkeit für **einen Druckanstieg am anderen Fuß innerhalb von 125 ms**. Ausgangsseite und vorherige Last müssen übereinstimmen. Die Vorhersage einzelner Zehen bleibt an das jeweilige Muster gebunden. Lücken und unvollständige Messungen liefern keine neue Evidenz.

- **A** führt für jede Kombination aus Muster und Last einen eigenen Verlauf.
- **B** nutzt bei gleicher Last die gesamte Vorgeschichte aller Muster.
- **C** kombiniert B mit einem kürzeren Gedächtnis. Darin halbiert sich das Gewicht einer Beobachtung nach vier passenden Fenstern. Die jüngsten quadratischen Fehler bestimmen das Gewicht beider Schätzungen. Vor dem Eintragen des neuen Ergebnisses normieren wir exp(−2 × gewichtete Fehlersumme) über beide Schätzungen. Für die Fehlersummen gilt dieselbe Halbwertszeit.

[5.760 Fenster mit `-SharedLoad` ausgeben](tests/Measure-ToeSequence.ps1). Die Grafik beginnt mit der Umkehr in Runde 7. Jeder Punkt steht für 20 aufeinanderfolgende Vorhersagen für einen Ausgangsfuß. Die waagerechte Achse zählt die Fenster, die senkrechte zeigt den mittleren quadratischen Fehler der Wahrscheinlichkeit. Kleinere Werte sind besser.

![Nach dem Wechsel fällt C von 0,566 im ersten Block auf 0,048 im dritten. A und B liegen dort noch über 0,75.](shared-load.svg)

| Runden 7–12 | A | B | Nur kurzes Gedächtnis | C |
|---|---:|---:|---:|---:|
| Immer eine Antwort | 0,00985 | 0,00006 | 0,01457 | 0,00348 |
| Immer dieselben zwei Lastzustände | 0,00985 | 0,00006 | 0,01457 | 0,00348 |
| Umkehr des Zusammenhangs mit der Last | 0,48262 | 0,49863 | 0,04919 | 0,05558 |
| Nur Zehe 0 entscheidet über die Antwort | 0,00985 | 0,25078 | 0,28206 | 0,26318 |

In der letzten Reihe folgt genau dann eine Antwort, wenn Zehe 0 zur Ausgangsgruppe gehört. Sie entspricht dem niedrigsten Bit der Maske. Die gemeinsame Auswertung der Gruppen verwischt diesen Unterschied. Selbst bei der Umkehr schneidet das kurze Gedächtnis allein besser ab als C. Die [Anzeige](src/CareReading.cs) meldet die Fehler für B, das kurze Gedächtnis und C, ohne eine Bewegung auszuwählen.

## Wenn der Druck am zweiten Fuß nicht steigt

[Alex konnte angeben, dass zwei Objekte keines der geprüften Merkmale gemeinsam hatten](https://pubmed.ncbi.nlm.nih.gov/16812572/). Aus [Kapitel 6 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) leiten wir eine engere Messfrage ab. Wann darf ein ausgebliebenes Signal als Beobachtung zählen? Ein ruhiges Messfenster beschreibt nur die Aktivität dieses Kanals. Es belegt kein Verständnis von Abwesenheit bei Jako.

Nach einem Druckanstieg an einem Fuß vergleicht [das sensorische Modell](src/ToeSequence.cs) zwei Vorhersagen für 125 ms. **A** fasst frühere Belastungen für denselben Fuß und dasselbe anfängliche Zehenmuster zusammen. **B** berücksichtigt zusätzlich, welche Füße zuvor dauerhaft belastet waren. Beide verwenden dieselben abgeschlossenen Beispiele mit bekannter Last.

Für beide gilt eine Antwortwahrscheinlichkeit von (Antworten + 1) / (Fenster + 2). Bei einer Antwort beträgt die Wahrscheinlichkeit einer bestimmten Zehe in der ersten Gruppe (Beteiligungen + 1) / (Antworten + 2). Das Produkt ergibt ihre Wahrscheinlichkeit, in der ersten Gruppe aufzutreten. Mehrere Zehen können gleichzeitig beteiligt sein. Ein vollständiges ruhiges Intervall erhöht nur die Fensterzahl. Lücken, unbekannte Last und eine unvollständige erste Gruppe bleiben außerhalb dieses Vergleichs. Die [Anzeige](src/CareReading.cs) trennt die Fehler für das Auftreten einer Antwort und die Beteiligung einzelner Zehen.

[4.320 künstliche Fenster mit `-Response` ausgeben](tests/Measure-ToeSequence.ps1). Jede Runde umfasst 15 Anfangsmuster und vier Lastzustände in wechselnder Reihenfolge. Die Grafik zeigt den mittleren quadratischen Fehler für **das Auftreten einer Antwort**. In I folgt eine Antwort, wenn vorher beide Füße oder keiner belastet waren. In II folgt sie nur nach einseitiger Belastung. Kleinere Werte sind besser.

![B fällt bis Runde 6 auf 0,020 und steigt beim Wechsel auf 0,766. A bleibt nahe 0,26.](quiet-response.svg)

| Runden 7–12 | Antwort A | Antwort B | Je Zehe A | Je Zehe B |
|---|---:|---:|---:|---:|
| Immer eine Antwort | 0,0008 | 0,0098 | 0,1926 | 0,0148 |
| Durchgehend dieselben zwei Lastzustände | 0,2569 | 0,0098 | 0,0966 | 0,0086 |
| Umkehr des Zusammenhangs in Runde 7 | 0,2569 | 0,4826 | 0,1262 | 0,1238 |

In allen drei Reihen nummerierten wir die Zehen von 0 bis 3. Im Test ergab sich die antwortende Zehe aus der Summe von Anfangsmaske und Lastcode modulo 4. Wir bewerteten jede Vorhersage vor dem Lernen, auch beim ersten Auftreten. Nach der Umkehr verdeckten ähnliche Fehler pro Zehe eine deutlich schlechtere Vorhersage, ob überhaupt eine Antwort folgen würde. Beide Vorhersagen bleiben ohne Einfluss auf die Fußbewegungen.

## Welche Fehler zählen stärker?

[Alex konnte relative Größen auch bei unbekannten Objekten beurteilen](https://pubmed.ncbi.nlm.nih.gov/1935007/). Wie in [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) werten wir den ersten Versuch getrennt von Wiederholungen aus. Ein neues Druckmuster bewerten wir vor dem Lernen. Die Übertragung auf Zehen ist eine Modellannahme.

[Beide Verfahren](src/ToeSequence.cs) verwenden drei Vorhersagen. Sie beruhen auf den bisherigen Antworten der Ausgangsseite, dem Spiegelbild des anderen Fußes und der gelernten Zuordnung der Zehen. **A** gewichtet alle früheren Fehler gleich. Bei **B** halbiert sich der Beitrag eines Fehlers nach vier weiteren gewerteten Erstversuchen in derselben Richtung. Vor jedem neuen Fehler multiplizieren wir die alte Summe mit 2⁻¹ᐟ⁴. Beide Verfahren normieren exp(−2 × Fehlersumme) über alle drei Vorhersagen. Wiederholungen und fehlende Messungen lassen die Gewichte unverändert. Die [Anzeige](src/CareReading.cs) zeigt beide mittleren Fehler nebeneinander.

[480 Vergleiche mit `-RecentTransfer` ausgeben](tests/Measure-ToeSequence.ps1). Die Kurven zeigen das **Gewicht der Spiegelvorhersage vor jedem Erstversuch**. In I antwortet dieselbe Zehe. In II verschiebt sich die Antwort um eine Zehe. Das Spiegelbild hat bei A zum letzten Mal in Versuch 52 das höchste Gewicht, bei B in Versuch 37. Schon vor dem Wechsel gewichtet B das Spiegelbild schwächer.

![Bei Versuch 33 hat das Spiegelbild mit A ein Gewicht von 92,7 Prozent und mit B von 44,6 Prozent.](recent-errors.svg)

| Mittlerer quadratischer Fehler in Versuch 33–60 | A | B |
|---|---:|---:|
| Immer dieselbe Zehe | 0,0241 | 0,0175 |
| Von Anfang an um eine Zehe verschoben | 0,0064 | 0,0129 |
| Verschiebung je nach Anfangsmuster | 0,1925 | 0,2042 |
| Verschiebung ab Versuch 33 | 0,3067 | 0,2261 |

Kleinere Werte sind besser. Die stärkere Gewichtung neuer Fehler hilft in zwei von vier Fällen. Keines der Verfahren wählt einen Griff.

**Was kostet das Nachlassen des Drucks?** [Im Sprunggelenk von Hühnern fanden sich schnell und langsam adaptierende Rezeptoren](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Blaugenicksperlingspapageien passten den Griff bei Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Bei zwei australischen Papageienarten wurden Stoffwechsel und Wasserverlust durch Verdunstung gemessen](https://pubmed.ncbi.nlm.nih.gov/29440360/). Druckkanäle, Zeitkonstanten und Kosten sind eigene Modellannahmen. Die Vergleiche liefern keine Kalibrierung für Graupapageien.

Die [Energiebilanz](src/HeatWaterBalance.cs) berücksichtigt neben gleichbleibendem und steigendem Druck auch Signale bei fallendem Druck. Alle drei Kanäle greifen pro Fuß auf einen gemeinsamen lokalen Vorrat zu. In [1.000 Messpunkten mit `-Unloading`](tests/Measure-ToeSequence.ps1) kamen pro 1,25 Sekunden 117 gesendete, 117 eingetroffene und 45 weitergeleitete Impulse hinzu. Mit Kosten von 1, 2 und 0,5 Einheiten steigt der Aufwand um 373,5 auf 2.263 Einheiten zu je 1/4096 J/kg.

Kann der andere Fuß die Hälfte der ungenutzten Nachfüllrate übernehmen, genügen insgesamt 1.626,125 gleich aufgeteilte Einheiten für beide Lastverteilungen. Wir verwendeten 2.048. Bei gleichen Signalkosten bleiben unterschiedliche Defizite, weil sich die Vorräte zu unterschiedlichen Zeiten erholen.

| Dauerhaft belasteter Fuß | Fehlende Einheiten | Stoffwechselenergie J/kg | Gespeicherte Wärme J/kg | Nettowassergewinn mg/kg |
|---|---:|---:|---:|---:|
| Ausgangsseite | 569 | 3,05143 | 1,62785 | 0,06893 |
| Antwortseite | 736,3125 | 2,99697 | 1,61423 | 0,06212 |

## Wie lange wirkt ein altes Muster nach?

[Alex übertrug Größenvergleiche auf unbekannte Objekte](https://pubmed.ncbi.nlm.nih.gov/1935007/). Aus [Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) übernehmen wir die getrennte Auswertung des ersten Versuchs. Unser [Druckmodell](src/ToeSequence.cs) gewichtet jetzt auch die [drei Schätzungen](#der-erste-seitenwechsel), bevor das Ergebnis vorliegt.

**A** nutzt bisherige Erstreaktionen für den Startfuß. **B** spiegelt die Gegenseite. **C** lernt, welche Zehen einander entsprechen. Alle drei beginnen mit gleichem Gewicht. Nach einem neuen Vergleich multiplizieren wir jedes Gewicht mit exp(−2 × mittlerer quadratischer Wahrscheinlichkeitsfehler über vier Zehen) und normieren die Summe auf eins. Wiederholungen, weitere Einzelbilder und fehlende Antworten führen zu keiner Anpassung der Gewichte. Beide Richtungen lernen getrennt. Die [Anzeige](src/CareReading.cs) zeigt auch den Fehler der kombinierten Vorhersage.

[480 Erstversuche mit `-TransferWeights` exportieren](tests/Measure-ToeSequence.ps1). Die Grafik zeigt die Gewichte **vor** jedem Versuch in einer Richtung. In **I** reagiert dieselbe Zehe. In **II** verschiebt sich die Zuordnung um eine Stelle, nach Zehe vier folgt die erste.

![Beim Wechsel in Versuch 33 hat das Spiegelbild noch 92,7 % Gewicht. Die gelernte Zuordnung überholt es bei Versuch 53.](transfer-weight.svg)

| Versuche | A | B | C | Kombiniert |
|---|---:|---:|---:|---:|
| 1–32 | 0,210 | 0,028 | 0,067 | 0,041 |
| 33–60 | 0,192 | 0,361 | 0,261 | 0,307 |

Kleinere Fehler sind besser. Die lange erfolgreiche Schätzung verlor nach dem Wechsel nur langsam an Gewicht. Galt die Verschiebung von Anfang an, betrug der kombinierte Fehler über die letzten 28 Versuche 0,006. Der Unterschied liegt in der Vorgeschichte.

**Was passiert bei anhaltender Belastung?** Die [vorige Rechnung](#der-erste-seitenwechsel) setzte nach 500 ms keine weiteren Signalkosten an. Die [neue Rechnung](src/HeatWaterBalance.cs) beginnt bei der ersten Millisekunde, führt beide lokalen Defizite über Abfragen hinweg fort und erfasst eine dauerhafte Last bis 1.250 ms. Eine doppelte Abfrage kostet nichts. Fehlen Druckdaten, bleibt die Rechnung bis zum Beginn einer neuen lückenlosen Messreihe ungültig.

[1.000 Beobachtungen mit `-SteadyFoot` exportieren](tests/Measure-ToeSequence.ps1). Jeder Fuß konnte die Hälfte der freien Ladeleistung des anderen nutzen. Zwischen 500 und 1.250 ms wurden in keiner Anordnung beide Speicher gleichzeitig voll. Beide Fälle verbrauchten 1.889,5 Signaleinheiten zu je 1/4096 J/kg. Am Ende war unterschiedlich viel davon nachgeladen.

| Zuvor belasteter Fuß | Fehlende Einheiten | Stoffwechselenergie J/kg | Gespeicherte Wärme J/kg | Wasserzuwachs mg/kg |
|---|---:|---:|---:|---:|
| Auslösender Fuß | 310,375 | 3,01404 | 1,52731 | 0,06425 |
| Reagierender Fuß | 425,0625 | 2,97670 | 1,51798 | 0,05959 |

[Gelenkrezeptoren von Hühnern zeigen anhaltende Antworten](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Blaugenick-Sperlingspapageien passten die Zehen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Bei zwei australischen Papageienarten wurden Stoffwechsel und Wasserverlust durch Verdunstung untersucht](https://pubmed.ncbi.nlm.nih.gov/29440360/). Last, Lernrate und Energiekosten sind Modellannahmen. Daraus lassen sich keine physiologischen Messwerte für Graupapageien ableiten. Die Berechnungen steuern keine Bewegung.

## Der erste Seitenwechsel

[Alex übertrug einen Größenvergleich auf unbekannte Beispiele](https://pubmed.ncbi.nlm.nih.gov/1935007/). Aus [Kapitel 1 von *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) übernehmen wir eine Frage. Wie gut gelingt der erste Versuch, bevor das neue Beispiel zum Lernen beiträgt? Hier untersuchen wir Druckfolgen. Alex löste eine andere Aufgabe.

Nach [einem Druckanstieg an einem Fuß](#was-die-füße-vor-dem-druckanstieg-spürten) ermittelt die [Auswertung](src/ToeSequence.cs), welche Zehen am anderen Fuß zuerst reagieren. War die Kombination aus auslösenden Zehen und vorheriger Last bisher nur auf der Gegenseite zu beobachten, spiegeln wir die Lastverteilung. Wir suchen die am häufigsten beteiligte Zehe. Sie muss bei mehr als der Hälfte der ersten Reaktionen dabei gewesen sein. Gleichstand, fehlende Vorgeschichte und unvollständige Antworten liefern keinen Vergleich. Nur die erste vollständige Antwort auf der neuen Seite zählt für diese Auswertung.

[360 Erstversuche mit `-AcrossTransfer` exportieren](tests/Measure-ToeSequence.ps1). Pro Richtung gibt es 15 Anfangsgruppen × vier Lastverteilungen. Jede Ausgangskombination tritt viermal auf. **A** nutzt bisherige Erstreaktionen für den neuen Startfuß. **B** übernimmt die Wahrscheinlichkeiten der entsprechenden Situation auf der Gegenseite. **C** lernt aus früheren Vergleichen, welche Zehen zur führenden Zehe der Gegenseite passen. Jede Richtung lernt getrennt. Die [Anzeige](src/CareReading.cs) zeigt den mittleren quadratischen Fehler der Wahrscheinlichkeit je Zehe. Kleinere Werte sind besser.

![Fehler für jeweils 20 neue Situationen. Die gelernte Zuordnung erreicht bei beiden stabilen Regeln 0,005. Bei wechselnder Regel endet sie bei 0,204 gegenüber 0,191 für die Seite allein.](side-transfer.svg)

**I** behält die Zehennummer bei. **II** verschiebt sie um eine Stelle, nach Zehe vier folgt wieder die erste. **III** ändert die Verschiebung mit jeder Anfangsgruppe. Das Ergebnis in III zeigt die Grenze der Übertragung. Ein Zusammenhang, der bei stabilen Beispielen hilft, kann bei einem neuen Beispiel schaden.

**Was kostete die vorherige Last?** Die [beiden Speicher](src/HeatWaterBalance.cs) tragen nun gemeinsam die Kosten für Daueraktivität und Druckanstiege. In 250 ms kamen im Dauerkanal 183 ausgesandte und 183 angekommene Impulse sowie 70 Relaisimpulse hinzu. Ihre 584 Einheiten erhöhen die Gesamtkosten auf 927,5 Einheiten zu je 1/4096 J/kg. [20 Vergleiche mit `-LoadedReserve` exportieren](tests/Measure-ToeSequence.ps1).

| Bereits belasteter Fuß | Mindestkapazität beider gleich großer Speicher zusammen | Weitere Erholung in ms | Zeitintegral der gespeicherten Wärme in J·s/kg |
|---|---:|---:|---:|
| Auslösender Fuß | 695,5 | 413,89 | 0,62075 |
| Reagierender Fuß | 1.008 | 486,06 | 0,61959 |

Hier kann jeder Fuß die Hälfte der freien Ladeleistung des anderen nutzen. Jeder Speicher fasst im Versuch 600 Einheiten. Wir rechnen 750 ms ohne weitere Signalkosten. Nach einer Sekunde ergeben sich in beiden Fällen 2,30192 J/kg Verbrauch einschließlich Grundumsatz, 1,05192 J/kg gespeicherte Wärme und 0,03774 mg/kg Wasserzuwachs. Anhaltender Druck würde weitere Kosten verursachen.

[Gelenkrezeptoren von Hühnern passen sich unterschiedlich schnell an](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Blaugenick-Sperlingspapageien passten die Zehen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Bei zwei australischen Papageienarten wurden Stoffwechsel und Wasserverlust gemessen](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die künstlichen Lasten, die Zuordnungsregel und die Energieannahmen sind für Graupapageien nicht kalibriert. Die Berechnungen geben keinen Bewegungsbefehl.

## Was die Füße vor dem Druckanstieg spürten

Nach 250 ms ohne Anstieg registriert ein Fuß mehr Druck. Welche Zehen des anderen Fußes reagieren innerhalb von 125 ms zuerst? Die [Drucksensoren](src/PlantarAfferents.cs) erfassen jetzt auch, an welchen Füßen zuvor anhaltende Aktivität auftrat. Das Zeitfenster von 50 ms endet 75 ms vor der letzten abgeschlossenen Messung vor dem Anstieg. Die auslösende Messung kann ihre eigene Vorgeschichte nicht liefern. Fehlende Daten bleiben unbekannt.

Die [Schätzung](src/ToeSequence.cs) lernt aus abgeschlossenen Beobachtungen. Jede Vorhersage nutzt nur frühere Beispiele. Die [Anzeige](src/CareReading.cs) vergleicht dieselben wiederkehrenden Situationen mit vollständig erfasster erster Reaktion. Ohne Reaktion gibt es keinen Hinweis auf eine Reihenfolge.

[480 künstliche Folgen mit `-SupportContext` exportieren](tests/Measure-ToeSequence.ps1). Dieselben zwei Zehen reagieren nach 20 und 80 ms. Ihre Reihenfolge hängt vom ersten Anstieg und der vorherigen Dauerlast ab. Die Grafik zeigt den mittleren quadratischen Fehler der Wahrscheinlichkeit je Zehe für die Ereignisse 81–160. Kleinere Werte sind besser.

![Mit vorheriger Last sinkt der Fehler bei stabiler Zuordnung von 0,130 auf 0,004. Nach einer Umkehr steigt er auf 0,246.](prior-pressure.svg)

Bei **I** bleibt die Zuordnung stabil, bei **II** kehrt sie sich nach Ereignis 80 um, bei **III** alle acht Ereignisse. **A** kennt den auslösenden Fuß und die beteiligten Zehen. **B** berücksichtigt zusätzlich die frühere Daueraktivität. **C** halbiert außerdem das Gewicht alter Beispiele alle vier passenden Ereignisse. Bei II sank der Fehler dadurch von 0,246 auf 0,144. Bei III stieg er von 0,135 auf 0,152.

Im [Energiemodell](src/HeatWaterBalance.cs) kann jeder Fuß einen Teil der ungenutzten Ladeleistung des anderen Fußes nutzen. Gespeicherte Energie bleibt vor Ort. Die drei Anstiege kosten 343,5 Einheiten zu je 1/4096 J/kg. Daueraktivität und Lernen sind hier ausgeklammert. Zwei gleich große Speicher fassen insgesamt 512 Einheiten. Bei 75 % Wirkungsgrad laden sie zusammen höchstens 1,5 Einheiten/ms nach.

| Nutzbarer Anteil der freien Leistung | Mindestkapazität am reagierenden Fuß | Fehlende Einheiten nach 250 ms | Weitere Erholung in ms |
|---|---:|---:|---:|
| 0 % | 127,50 | 103,75 | 138,33 |
| 25 % | 126,31 | 96,38 | 102,80 |
| 50 % | 123,44 | 87,31 | 77,61 |
| 75 % | 120,02 | 76,70 | 58,44 |
| 100 % | 117,50 | 65,50 | 43,67 |

Bei voller Nutzung der freien Leistung entspricht die Erholungszeit der [eines gemeinsamen Speichers](#welche-zehen-reagierten-zuerst). Zwei gleich große lokale Speicher brauchen zusammen immer noch mindestens 235 Einheiten, ein gemeinsamer Speicher 119. Wir rechneten 150 ms ohne weitere Signalkosten. Nach 400 ms ergaben sich stets 0,91182 J/kg Energieverbrauch einschließlich Grundumsatz, 0,41182 J/kg gespeicherte Wärme und 0,01398 mg/kg Wasserzuwachs. Das Zeitintegral der gespeicherten Wärme stieg über die fünf Stufen von 0,08786 auf 0,08854 J·s/kg.

[Blaugenick-Sperlingspapageien passten die Zehen beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Rezeptoren im Sprunggelenk von Hühnern reagierten kurz oder anhaltend](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Bei australischen Papageien wurden Stoffwechsel und Wasserverlust durch Verdunstung gemessen](https://pubmed.ncbi.nlm.nih.gov/29440360/). Zeiten, Lernregeln und Speichergrößen sind Modellannahmen. Vergleichbare Messwerte für Graupapageien liegen hier nicht vor. Die Schätzungen steuern keine Bewegung.

## Welche Zehen reagierten zuerst?

Das [bisherige Modell](#welche-zehen-reagierten) lernte, welche Zehen am anderen Fuß innerhalb von 125 ms reagierten. Die [neue Schätzung](src/ToeSequence.cs) erfasst zusätzlich, welche Zehen in der ersten Druckmessung mit einer Antwort aktiv waren. Zehen derselben Messung teilen sich den ersten Platz, auch wenn ihre interpolierten Impulse einige Millisekunden auseinanderliegen. Stille zählt weiterhin für die Frage, ob eine Antwort eintrat. Für die Reihenfolge liefert sie keinen Hinweis. Das gilt auch, wenn die erste Messung am Ende der Frist noch nicht abgeschlossen ist. Die [Anzeige](src/CareReading.cs) weist den Fehler und die Anzahl der Bewertungen getrennt aus.

[480 Ereignisse mit `-AcrossOrder` exportieren](tests/Measure-ToeSequence.ps1). Die dritte und vierte Zehe reagierten nach 20 und 80 ms, in der einen oder der anderen Reihenfolge. Die bisherigen Werte für die Beteiligung und den Zeitpunkt waren in allen Reihen identisch. Die Tabelle zeigt den mittleren quadratischen Fehler der Vorhersage, welche Zehen zuerst beteiligt waren, gemittelt über vier Zehen. Jede Schätzung nutzt ausschließlich frühere abgeschlossene Beobachtungen. Kleinere Werte sind besser.

| Ereignisse 81–160 | Nur erster Fuß | Erster Fuß und erste aktive Zehen | Mehr Gewicht auf jüngeren Erfahrungen |
|---|---:|---:|---:|
| Feste Reihenfolge je Ausgangsgruppe | 0,127 | 0,001 | 0,015 |
| Umkehr nach Ereignis 80 | 0,127 | 0,248 | 0,090 |
| Umkehr alle vier Ereignisse | 0,127 | 0,130 | 0,149 |

Die [Energiebilanz](src/HeatWaterBalance.cs) verfolgt die Erholung jetzt über die 250 ms der Beobachtung hinaus. Die drei Druckimpulse kosteten zusammen 343,5 Einheiten. Eine Einheit steht für 1/4096 J/kg. Die Kapazität beträgt 512 Einheiten, die maximale Wiederauffüllung 1,5 Einheiten pro Millisekunde bei 75 % Wirkungsgrad. Für die anschließenden 150 ms nehmen wir keine weiteren Signalkosten an. Grundumsatz und Verdunstung laufen weiter.

![Der gemeinsame Speicher braucht weitere 43,67 ms, die getrennten Speicher 138,33 ms.](foot-recovery.svg)

Die senkrechte Achse zeigt die fehlenden Einheiten. Die schattierte Fläche kennzeichnet die Modellprojektion. Nach 250 ms fehlten im gemeinsamen Speicher A noch 65,5 Einheiten. Bei den gleich aufgeteilten Speichern B fehlten 103,75 Einheiten, alle am zweiten Fuß. A war nach weiteren **43,67 ms** voll, B nach **138,33 ms**. Nach 400 ms hatten beide Modelle einschließlich Grundumsatz 0,91182 J/kg verbraucht, 0,41182 J/kg Wärme gespeichert und 0,01398 mg/kg Wasser gewonnen. Die Zeitintegrale der gespeicherten Wärme unterschieden sich mit 0,08854 und 0,08786 J·s/kg. Die Rechnung wechselt die Ladeleistung genau dann, wenn der jeweilige Speicher voll ist.

[Blaugenick-Sperlingspapageien passten die Zehenbewegung beim Kontakt an](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Am Sprunggelenk von Hühnern wurden kurze und anhaltende Antworten gemessen](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Bei australischen Papageien untersuchten Forschende Stoffwechsel und Wasserverlust durch Verdunstung](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Studien betreffen unterschiedliche Arten und Gewebe. Lernregel, Zeiten und Energiewerte sind Modellannahmen. Sie bestimmen keine Bewegung.

## Welche Zehen reagierten?

Das [Modell für beide Füße](src/ToeSequence.cs) berechnet jetzt für jede Zehe am anderen Fuß eine eigene Antwortwahrscheinlichkeit. Innerhalb von 125 ms können mehrere Zehen reagieren. Jede zählt einmal. Bleibt ein vollständig beobachtetes Zeitfenster still, gehen vier negative Beobachtungen ein. Eine Messlücke verwirft den gesamten Versuch. Die [Anzeige](src/CareReading.cs) zeigt den mittleren quadratischen Fehler der vier Wahrscheinlichkeiten. Jede Vorhersage wird vor dem Lernen bewertet. Die Bewertung steuert keine Bewegung.

In [480 künstlichen Versuchen mit `-AcrossDigits`](tests/Measure-ToeSequence.ps1) reagierte der andere Fuß immer nach 60 ms. Den Druck nahm die dritte oder vierte Zehe auf. Die bisherigen Fehlerwerte für das Auftreten und den Zeitpunkt der Antwort waren in allen drei Reihen identisch. Kleinere Werte in der Tabelle bedeuten bessere Vorhersagen darüber, **welche Zehen** reagierten. Die ersten vier Ereignisse jeder Reihe liefern die ersten Erfahrungswerte.

| Ereignisse 81–160 | Nur erster Fuß | Erster Fuß und erste aktive Zehen | Mehr Gewicht auf jüngeren Erfahrungen |
|---|---:|---:|---:|
| Durchgehend gleich | 0,127 | 0,001 | 0,015 |
| Umkehr nach Ereignis 80 | 0,127 | 0,248 | 0,090 |
| Umkehr alle vier Ereignisse | 0,127 | 0,130 | 0,149 |

Die [Energiebilanz](src/HeatWaterBalance.cs) verwendet dieselben Drucksignale. Pro Fuß entstanden 13 Impulse im Relais. Die Gesamtkapazität betrug 512 Einheiten. Pro Millisekunde konnten höchstens 1,5 Einheiten bei 75 % Wirkungsgrad ersetzt werden. Eine Einheit entspricht hier 1/4096 J/kg.

![Nach 250 ms ist der gemeinsame Speicher voll. Den beiden getrennten Speichern fehlen zusammen noch 19,25 Einheiten.](foot-reserves.svg)

Die Kurven zeigen, wie viel Energie nach jeder Millisekunde noch fehlt. Die senkrechten Linien markieren die ersten Impulse im Relais. Bei A greifen beide Füße auf denselben Speicher zu. Bei B erhält jeder Fuß die Hälfte der Kapazität und der Ladeleistung. Der andere Fuß kann einen ungenutzten Anteil dann nicht übernehmen.

| Nach 250 ms | A · Gemeinsam | B · Getrennt |
|---|---:|---:|
| Signalkosten in Einheiten | 229 | 229 |
| Energiezufuhr über dem Grundbedarf in Einheiten | 305,33 | 279,67 |
| Restdefizit in Einheiten | 0 | 19,25 |
| Gespeicherte Wärme in J/kg | 0,26204 | 0,26048 |
| Nettowassergewinn in mg/kg | 0,00932 | 0,00853 |

Dem zweiten Fuß fehlten noch 19,25 Einheiten. Bei 75 % Wirkungsgrad wären dafür weitere 25,67 Einheiten nötig. Die scheinbare Ersparnis entsteht, weil die Rechnung vor der vollständigen Erholung endet. Grundumsatz und Verdunstung gehen jeweils einmal für den ganzen Körper ein. Der Lernaufwand bleibt ausgeklammert.

[Blaugenick-Sperlingspapageien passten ihren Griff an unterschiedliche Oberflächen an](https://elifesciences.org/articles/46415). [Bei zwei australischen Papageienarten wurden Stoffwechsel und Wasserverlust durch Verdunstung gemessen](https://pubmed.ncbi.nlm.nih.gov/29440360/). Wie sich die Energieversorgung bei Graupapageien auf beide Füße verteilt, bleibt offen. Beide Anordnungen und ihre Parameter sind Modellannahmen.

## Wann der andere Fuß antwortet

Die [bisherige Berechnung](src/ToeSequence.cs) fragte, ob der andere Fuß innerhalb von 125 ms reagiert. Jetzt schätzt das Modell für jede Millisekunde von 1 bis 125, wie wahrscheinlich bis dahin eine Antwort ist. Es zählt nur das erste Signal für steigenden Druck nach der anfänglichen Druckprobe. Eine Messlücke verwirft den laufenden Versuch. Jede Vorhersage beruht ausschließlich auf früheren, abgeschlossenen Ereignissen. Die [Anzeige](src/CareReading.cs) zeigt die Mittelwerte der Sitzung. Die Bewegungswahl hat keinen Zugriff auf die Fehlerwerte.

![Nach Ereignis 80 steigt der Fehler. Die Kurve für jüngere Erfahrungen fällt früher unter die Kurve für den ersten Fuß allein.](response-time.svg)

Jeder Punkt markiert das Ende eines Blocks von vier Ereignissen. Die Höhe zeigt den mittleren quadratischen Fehler der Wahrscheinlichkeiten über 125 Zeitpunkte. Kleinere Werte sind besser. A kennt nur den ersten Fuß, B zudem die erste aktive Zehengruppe. C halbiert das Gewicht älterer Erfahrungen nach je vier Begegnungen mit derselben Gruppe auf derselben Seite. Die erste Begegnung jeder Gruppe bleibt ohne Wertung. Nur 60 Zeitpunkte unterscheiden die beiden Verzögerungen.

| Künstliche Reihenfolge | Ereignisse | A | B | C |
|---|---:|---:|---:|---:|
| Vor dem Wechsel | 5–80 | 0,131 | 0,018 | 0,029 |
| Nach dem Wechsel | 81–100 | 0,123 | 0,372 | 0,231 |
| Nach dem Wechsel | 141–160 | 0,122 | 0,140 | 0,020 |
| Durchgehend gleich | 81–160 | 0,122 | 0,001 | 0,015 |
| Wechsel alle vier Ereignisse | 81–160 | 0,122 | 0,125 | 0,144 |

[480 Ereignisse mit `-AcrossTiming` exportieren](tests/Measure-ToeSequence.ps1). Die stärkere Gewichtung neuer Erfahrungen half nach einem einzelnen Wechsel. Bei ständigem Wechsel stieg der Fehler. Die Vorhersagen für das bloße Auftreten einer Antwort erhielten in allen drei Reihen identische Werte.

Die [separate Energiebilanz](src/HeatWaterBalance.cs) beginnt jedes Fenster von 250 ms mit vollem Speicher. Pro Fuß treten 13 Impulse im Relais auf. Beide Füße zusammen verbrauchen 229 Einheiten zu je 1/4096 J/kg. Jede Millisekunde können bis zu 1,5 zuvor verbrauchte Einheiten bei 75 % Wirkungsgrad ersetzt werden. Bei 80 ms Abstand betrug die kleinste nötige Anfangsreserve **10,5 Einheiten**, bei 20 ms **92 Einheiten**. Beide Speicher füllten sich wieder vollständig. Bei konstanter Verdunstung blieben am Ende jeweils 0,26204 J/kg gespeicherte Wärme und 0,00932 mg/kg Wassergewinn. Der Energieaufwand für das Lernen ist ausgeklammert.

Untersucht wurden [Landungen von Blaugenick-Sperlingspapageien auf unterschiedlichen Oberflächen](https://elifesciences.org/articles/46415) sowie [Stoffwechsel und Wasserverlust durch Verdunstung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Studien begründen die Auswahl der Messgrößen. Zeitabstände, Kosten, Erholung und Lernregeln sind Modellannahmen. Entsprechende Messwerte für Graupapageien liegen uns hier nicht vor.

## Lernen über beide Füße hinweg

Nach 250 ms ohne Signal für steigenden Druck an beiden Füßen wartet die [neue Vorhersage](src/ToeSequence.cs) auf die erste aktive Zehengruppe. Antwortet bei dieser Druckmessung nur ein Fuß, schätzt sie die Wahrscheinlichkeit einer Antwort des anderen innerhalb der nächsten 125 ms. Dafür dienen die ursprünglichen Impulse der nachgeschalteten Zellen im Kanal für Druckanstieg, getrennt von den [beiden Erholungsmodellen](#eine-millisekunde-abstand).

Die erste Beobachtung jeder Gruppe liefert Erfahrungswerte. Ab der zweiten wird die Vorhersage **vor dem Lernen des Ergebnisses** bewertet. Wiederholte Impulse zählen einmal. Eine Unterbrechung verwirft die unvollständige Beobachtung auch nach einer frühen Antwort. Antworten beide Füße innerhalb der ersten Messung, erhält keiner den Vorrang. Langsameres Abtasten kann deshalb mehr Ereignisse ausschließen. Die [Anzeige](src/CareReading.cs) zeigt Fehler und Anzahlen der laufenden Sitzung. Die Vorhersagen beeinflussen keine Bewegungsentscheidung.

![Nach Ereignis 80 kehrt sich das Muster um. Die jüngere Erfahrung passt sich schneller an als die gesamte Gruppengeschichte.](opposite-foot.svg)

Die waagerechte Achse nennt das letzte Ereignis jedes Viererblocks. Senkrecht steht der mittlere quadratische Fehler der Wahrscheinlichkeit. Kleinere Werte sind besser. A verwendet nur den ersten Fuß, B zusätzlich die erste Zehengruppe. C halbiert das Gewicht früherer Erfahrungen nach jeweils vier abgeschlossenen Beobachtungen derselben Gruppe auf derselben Seite.

| Künstliche Folge | Ereignisse | A | B | C |
|---|---:|---:|---:|---:|
| Vor der Umkehr | 5–80 | 0,266 | 0,018 | 0,029 |
| Nach der Umkehr | 81–100 | 0,255 | 0,774 | 0,465 |
| Nach der Umkehr | 141–160 | 0,253 | 0,291 | 0,026 |
| Durchgehend dasselbe Muster | 81–160 | 0,254 | 0,001 | 0,015 |
| Wechsel nach jeweils vier Ereignissen | 81–160 | 0,254 | 0,258 | 0,284 |

[480 Ereignisse mit `-AcrossFeet` ausgeben](tests/Measure-ToeSequence.ps1). Die ersten vier Bewertungen jeder Folge bleiben leer. Ein Druckimpuls auf drei Ballen einer Zehe führte zu 36 gesendeten und 36 angekommenen Signalen sowie 13 Impulsen der nachgeschalteten Zelle. Ein zweiter Druckimpuls am anderen Fuß 60 ms später verdoppelte die [geschätzten Signalkosten](src/HeatWaterBalance.cs) von 114,5 auf 229 Einheiten. Bei konstanter Verdunstung stieg im selben Zeitfenster von 250 ms die gespeicherte Wärme von 0,21545 auf 0,24341 J/kg und der Nettowassergewinn von 0,00349 auf 0,00699 mg/kg. Der Lernaufwand selbst bleibt unberücksichtigt.

[Blaugenicksperlingspapageien passten nach dem Kontakt Zehen und Krallen an die Unterlage an](https://elifesciences.org/articles/46415). [Bei zwei australischen Papageienarten wurden Wärme- und Wasserhaushalt untersucht](https://pubmed.ncbi.nlm.nih.gov/29440360/). Keine dieser Studien belegt die Zeitfenster, Kosten oder diese Lernregel bei Graupapageien. Die Werte beruhen auf Modellannahmen und künstlichen Eingaben.

## Eine Millisekunde Abstand

[Die Zahl gemeinsamer Millisekunden](#gleich-viele-impulse-an-jedem-fuß) kann sowohl bei einer Millisekunde Abstand als auch bei weit auseinanderliegenden Impulsen null sein. Die [Fußanzeige](src/CareReading.cs) vergleicht jetzt zusätzlich den zeitlichen Verlauf der letzten 250 ms.

![Vier Impulse pro Seite, keiner gleichzeitig. Ähnlichkeit 0,387 bei 99 ms Versatz und 0,925 bei 127 ms.](foot-traces.svg)

Punkte markieren Impulse. Grün steht für den linken, die gestrichelte orangefarbene Linie für den rechten Fuß. Bei einem Druckzyklus von 128 ms liegen die rechten Impulse in diesem Beispiel mit 127 ms Versatz eine Millisekunde vorn. **S** vergleicht die abklingenden Spuren. Jeder Impuls im Zeitfenster geht mit seinem gesamten Abklingen ein. Bei einer stillen Seite bleibt S leer.

Anregungen lieferten [van Rossums Abstandsmaß](https://pubmed.ncbi.nlm.nih.gov/11255567/) und [das Zeitmaß von Schreiber und Kollegen](https://pubmed.ncbi.nlm.nih.gov/20740049/). Für alle Impulspaare von links und rechts summieren wir exp(−|Δt|/12 ms). Wir teilen durch das geometrische Mittel der beiden Summen innerhalb der jeweiligen Seite, einschließlich der Paarung jedes Impulses mit sich selbst. Die 12 ms sind eine Annahme. Die Impulsrate beeinflusst S. Das Maß kann keine Verbindung zwischen den Seiten belegen.

| Versatz rechts, feste Erholung | S | Mindestreserve, Modelleinheiten | Gespeicherte Wärme, J/kg | Wasserbilanz, mg/kg |
|---|---:|---:|---:|---:|
| 0 ms | 1,000 | 23,34 | 0,890310 | +0,040470 |
| 99 ms | 0,387 | 17,99 | 0,893730 | +0,041182 |
| 127 ms | 0,925 | 21,84 | 0,890677 | +0,040531 |

[480 Zeilen mit `-FootTrace` ausgeben](tests/Measure-Release.ps1). In beiden Erholungsmodellen zusammen zeigten 432 Zeilen Aktivität auf beiden Seiten. Von 325 Zeilen ohne zeitgleiche Impulse erreichten neun mindestens 0,9. Wir prüften jeden Wert unabhängig durch Summieren der einzelnen Impulspaare.

Die [Energiebilanz](src/HeatWaterBalance.cs) umfasst alle 750 ms. Frühere Ausgaben werden bei 75 % Wirkungsgrad mit bis zu 1,5 Einheiten pro Millisekunde ausgeglichen. Die Verdunstung blieb konstant. [Wärme- und Wassermessungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) dienen der Einordnung. Die simulierten Werte sind nicht an Füßen von Graupapageien kalibriert.

## Gleich viele Impulse an jedem Fuß

Beim [vorigen Druckvergleich](#zwei-ballen-unter-gleicher-gesamtlast) erhielten beide Füße dieselben Signale. Diesmal steigt und fällt der Druck an zwei Ballen pro Fuß gleichzeitig. Nur am rechten Fuß verschieben wir den Verlauf zeitlich. Die [Fußanzeige](src/CareReading.cs) zählt eine gemeinsame Millisekunde, wenn auf jeder Seite mindestens eine nachgeschaltete Zelle feuert. Mehrere Impulse an einem Fuß reichen dafür nicht aus.

![Pro Fuß vier Impulse bei A und vierzehn bei B. Ohne Versatz fallen alle zusammen, mit 99 ms Versatz keine.](foot-overlap.svg)

Grüne Punkte oben stehen für den linken, orangefarbene unten für den rechten Fuß. Senkrechte Linien verbinden zeitgleiche Impulse. Rechts steht die Zahl gemeinsamer Millisekunden. A nimmt eine feste, B eine aktivitätsabhängige Erholung an. Wir berechnen beide Varianten getrennt. Gezeigt sind die letzten 250 von 750 ms bei einer Periode von 128 ms.

| Versatz rechts, Modell B | Aktive ms | Gemeinsame ms | Höchste Kosten in einer ms | Gespeicherte Wärme, J/kg | Wasserbilanz, mg/kg |
|---|---:|---:|---:|---:|---:|
| 0 ms | 14 | 14 | 9,564 | 0,275494 | +0,010999 |
| 99 ms | 28 | 0 | 8,996 | 0,275501 | +0,011000 |

In beiden Fällen wurden 108 Impulse gesendet und 112 empfangen. Die nachgeschalteten Zellen feuerten erstmals bei 13 und zuletzt bei 250 ms. Die Spitzenkosten sanken, während der Gesamtaufwand leicht stieg. Auch die Freisetzungsgewichte änderten sich. Pro Millisekunde und für das gesamte Fenster gelten [dieselben angenommenen Kosten](src/HeatWaterBalance.cs) in Modelleinheiten.

[240 Verläufe mit `-FootPhase` ausgeben](tests/Measure-Release.ps1). Bei 49 Paaren stimmten Periode, Drucksumme und Zahl der Eingangsimpulse überein. Bei 29 davon stimmten auch die Impulssummen beider Modelle überein. Von diesen 29 unterschieden sich 16 in mindestens einem Modell bei den gemeinsamen Millisekunden. [Griffkräfte von Rosenköpfchen](https://pubmed.ncbi.nlm.nih.gov/36106504/) und [Wärme- und Wasserhaushalt zweier australischer Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden an anderen Arten gemessen. Sie liefern keine Parameter für diese simulierten Nervenzellen beim Graupapagei.

## Zwei Ballen unter gleicher Gesamtlast

An jedem Fuß verschoben wir den Druckverlauf an einem von zwei Ballen zeitlich. Beide Verläufe waren dreieckig und reichten von 0,1 bis 0,9. In den letzten 250 ms eines 750 ms langen Durchlaufs ergaben beide Beispiele eine Drucksumme von 499,4. Es wurden 112 Impulse gesendet und 116 empfangen. Einige konnten bereits vor dem Zeitfenster unterwegs sein.

![Bei 5 und 30 ms Versatz lieferte Modell A 8 und 0 Impulse, Modell B 30 und 32.](pad-timing.svg)

Die durchgezogene und die gestrichelte Linie zeigen den Druck mit einer Periode von 64 ms. Punktpaare markieren gleichzeitige Impulse der beiden nachgeschalteten Zellen. Σ zählt beide Füße. A rechnet mit fester, B mit aktivitätsabhängiger Erholung. Die Varianten werden getrennt ausgewertet.

| Versatz und Modell | Impulse | Aktive ms | Erster bis letzter Impuls, ms | Energie über Grundwert, Modelleinheiten | Gespeicherte Wärme, J/kg | Wasserbilanz, mg/kg |
|---|---:|---:|---:|---:|---:|---:|
| 5 ms A | 8 | 4 | 3–197 | 357,212 | 0,274710 | +0,010901 |
| 30 ms A | 0 | 0 | — | 353,212 | 0,273733 | +0,010779 |
| 5 ms B | 30 | 15 | 9–245 | 373,888 | 0,278781 | +0,011410 |
| 30 ms B | 32 | 16 | 4–244 | 374,888 | 0,279025 | +0,011441 |

[240 Druckverläufe mit `-PressurePhase` ausgeben](tests/Measure-Release.ps1). Bei Perioden von 16, 32, 64 und 128 ms erfassten wir jede Millisekunde. 49 Paare hatten dieselbe Periode, Drucksumme und Zahl gesendeter und eingetroffener Impulse. Bei 39 unterschied sich die Antwort in mindestens einem Modell. Die [Energiebilanz](src/HeatWaterBalance.cs) hält die Verdunstung konstant. Sie veranschlagt 1 pro Sendung, 2 pro Ankunft, 0,25 pro Freisetzungseinheit und 0,5 pro nachgeschaltetem Impuls.

Die [schreibgeschützte Fußanzeige](src/CareReading.cs) zählt Impulse und aktive Millisekunden für beide Füße zusammen. Die Zeiten laufen im jüngsten Fenster von 1 bis 250. „Atım yok“ bedeutet, dass im gemessenen Intervall kein Impuls auftrat. Bei veralteten Daten fehlen die Zeitangaben.

[Messungen am Entenschnabel](https://pubmed.ncbi.nlm.nih.gov/36607222/) und [Wärme- und Wasserbilanzen zweier australischer Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) dienen zum Vergleich. Keine der Arbeiten liefert diese Parameter für die Füße von Graupapageien.

## Eine Millisekunde Unterschied

Vier simulierte Zehenballen sendeten zusammen 100 Impulse. Pro Fuß versorgten zwei aktive Ballen eine gemeinsame Schaltzelle. Die Signale wiederholten sich alle 16 ms. Wir verschoben die zweite Impulsfolge jedes Fußes bei gleichbleibender Impulszahl und gleicher Summe der Freisetzungsgewichte.

![Bei 5 und 6 ms Versatz feuerten die Schaltzellen 12 und 4 Impulse. Die letzten Impulse lagen bei 396 und 55 ms.](relay-phase.svg)

**Δt** steht für den Versatz. Die Balken zählen die Impulse beider Schaltzellen. Offene und gefüllte Kreise markieren den ersten und letzten Impuls. Die Linien dazwischen umfassen auch Ruhezeiten. Die Grafik zeigt die aktivitätsabhängige Erholung.

| Versatz | Impulse | Letzter Impuls | Energie über dem Grundbedarf in Modelleinheiten | Gespeicherte Wärme, J/kg | Nettowasser, mg/kg |
|---|---:|---:|---:|---:|---:|
| 0 ms | 18 | 360 ms | 324,84 | 0,64181 | +0,009913 |
| 5 ms | 12 | 396 ms | 321,84 | 0,64107 | +0,009822 |
| 6 ms | 4 | 55 ms | 317,84 | 0,64010 | +0,009700 |
| 15 ms | 18 | 375 ms | 324,84 | 0,64181 | +0,009913 |

[1.620 Fälle mit `-DigitPhase` ausgeben](tests/Measure-Release.ps1). Die Verschiebung konnte die Antwort verstärken oder abschwächen. Die Impulszahl variierte bei 10 von 36 Perioden mit fester Erholung und bei 17 mit aktivitätsabhängiger Erholung. Der letzte Impuls jeder verschobenen Folge blieb erhalten. Die [neue Auswertung](src/HeatWaterBalance.cs) erfasst Zeit und Energie im selben Durchlauf. Für stumme Schaltzellen gibt es keinen ersten oder letzten Zeitpunkt. Reicht die Reserve nicht aus, wird keine Summe ausgegeben.

[Versuche am somatosensorischen Kortex von Ratten](https://pubmed.ncbi.nlm.nih.gov/16778049/) untersuchten das Zusammenwirken synchroner Eingänge. [Bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden Stoffwechselwärme und Verdunstung bei Hitze untersucht. Wir hielten die Verdunstung konstant und verwendeten [dieselben Kostenannahmen](#wo-die-impulse-zusammentreffen) wie zuvor. Der Sprung zwischen 5 und 6 ms hängt von den Schwellen und Zeitschritten des Modells ab. Eine entsprechende Messung an den Füßen von Graupapageien liegt uns nicht vor.

## Wo die Impulse zusammentreffen

Können dieselben sensorischen Eingänge unterschiedlich viel Energie kosten? Vier simulierte Zehenballen erhielten identische Impulse. Pro Fuß liefen die Signale zweier Ballen entweder in einer Schaltzelle zusammen oder verteilten sich auf zwei Zehen. In der [separaten Berechnung](src/PlantarAfferents.cs) bleiben Membranspannung, Refraktärzeit und nachwirkende Eingangssignale erhalten. Letztere können auch nach dem letzten eintreffenden Impuls noch wirken.

![Bei einem Abstand von 6 ms lösten 268 Impulse je nach Verschaltung 20 oder 4 Impulse bei fester Erholung und 68 oder 4 bei aktivitätsabhängiger Erholung aus. Das letzte Paar trat bei 407 ms auf.](digit-relay.svg)

Jeder Punkt steht für einen Impuls. Die oberste Reihe zeigt die Eingänge. **A** steht für feste Erholung und **B** für aktivitätsabhängige Erholung. Bei **1** teilen sich die Ballen jedes Fußes eine Schaltzelle, bei **2** sind sie getrennt. Bei B1 kamen die letzten Signale nach 400 ms an. Die Schaltzellen feuerten nach 407 ms erneut.

| Bei 6 ms Abstand | Impulse der Schaltzellen | Energie über dem Grundbedarf in Modelleinheiten | Gespeicherte Wärme, J/kg | Nettowasser, mg/kg |
|---|---:|---:|---:|---:|
| A1 | 20 | 832,42 | 0,76573 | +0,025403 |
| A2 | 4 | 824,42 | 0,76377 | +0,025159 |
| B1 | 68 | 869,90 | 0,77488 | +0,026547 |
| B2 | 4 | 837,90 | 0,76706 | +0,025571 |

[144 Fälle mit `-DigitCost` ausgeben](tests/Measure-Release.ps1). Das Zusammenführen erhöhte die Impulszahl bei 20 von 36 Abständen in A und bei 21 in B. In den übrigen Fällen war sie gleich. Wir verglichen auch Kopien aktiver Schaltzellen mit einem ununterbrochenen simulierten Druckverlauf. Energie, Wärme und Wasser stimmten in allen 980 einzelnen Millisekunden überein.

[Messungen an Katzen](https://pubmed.ncbi.nlm.nih.gov/23409195/) zeigen, dass einige wenige Tastsignale die Antwort einer Schaltzelle dominieren können. [Bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden Stoffwechsel und Verdunstungskühlung bei Hitze untersucht. Daraus lassen sich weder die Verschaltung der Zehen noch die Energiekosten bei Graupapageien ableiten. Für die [Energierechnung](src/HeatWaterBalance.cs) nahmen wir 0,5 Einheiten pro Impuls einer Schaltzelle und eine sofortige Energieversorgung an. Die Bilanz umfasst 250 ms Ruhe und 500 ms Vergleich. Bei konstanter Verdunstung entsteht der Wasserunterschied durch die modellierte Stoffwechselproduktion.

## Die Kosten einer stärkeren Antwort

Der [vorige Vergleich](#zwei-impulsfolgen-und-eine-reserve) berücksichtigte die Kosten für das Senden und die Ankunft jedes Impulses. Was ändert sich, wenn auch die am Nervenende freigesetzte Menge Energie kostet?

Die neue [Rechnung](src/HeatWaterBalance.cs) verwendet [eine Kopie jedes Nervenendes](src/PlantarAfferents.cs). Sie enthält auch die noch unterwegs befindlichen Impulse und die verbleibende Refraktärzeit. Bei der Ankunft fallen pro Einheit des Freisetzungsgewichts 0,25 relative Einheiten an. Die Impulszahl allein verrät nicht, welches Nervenende aktiv war. Die Kopien gaben die nächsten 70 ms einer durchgehenden künstlichen Druckfolge wieder, ohne die ursprünglichen Signale zu verändern.

Wir verglichen zwei Impulsfolgen von jeweils 500 ms mit Pausen zwischen 2 und 100 ms. Die Tabelle zeigt die kürzeste geprüfte Pause, bei der 150 Einheiten reichten, und jene, bei der die Reserve zu Beginn der zweiten Folge wieder voll war.

| Erholungsmodell | Versatz der Füße | Spitzenbedarf höchstens 150 | Reserve zu Beginn voll |
|---|---:|---:|---:|
| Konstant | 0 ms | 80 ms | 94 ms |
| Konstant | 1 ms | 74 ms | 90 ms |
| Aktivitätsabhängig | 0 ms | 99 ms | Keine bis 100 ms |
| Aktivitätsabhängig | 1 ms | 93 ms | 99 ms |

Bei synchronen Signalen und aktivitätsabhängiger Erholung sank der Spitzenbedarf von 294,57 auf 148,59 Einheiten, als die Pause von 2 auf 100 ms stieg. Nach der längeren Pause fiel die Antwort auf die zweite Folge stärker aus. Die gesamte Energiezufuhr über dem Grundbedarf **stieg** dadurch von 2.398,10 auf 2.398,67 Einheiten. Nach 1,5 s stieg die gespeicherte Wärme von 1,71047 auf 1,71061 J/kg und die Nettowassermenge von +0,073184 auf +0,073202 mg/kg.

[396 Fälle mit `-WeightedBurst` ausgeben](tests/Measure-Release.ps1). Wir rechneten mit einer Reserve von 300 Einheiten. Die 150 Einheiten dienen dem Vergleich. Der Versatz verändert die Zahl der Impulse innerhalb jeder Aufzeichnung.

[Versuche an Ratten](https://pubmed.ncbi.nlm.nih.gov/9698309/) zeigen an einer bestimmten Synapse einen Zusammenhang zwischen vorheriger Aktivität und Erholung. [Präsynaptische ATP-Messungen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) belegen den Energiebedarf des Vesikelzyklus. [Wärme und Verdunstungskühlung wurden bei zwei australischen Papageienarten untersucht](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die hier verwendeten Zeit- und Umrechnungswerte sind Modellannahmen und messen keine Ermüdung bei Graupapageien.

## Zwei Impulsfolgen und eine Reserve

Welche Pause zwischen zwei Impulsfolgen reicht aus, damit dieselbe Energiereserve beide abdeckt? Wir wiederholten eine 500 ms lange Impulsfolge von zwei aktiven Ballen je Fuß. Die [Rechnung](src/HeatWaterBalance.cs) übernahm noch unterwegs befindliche Impulse, zeitlich verteilte Kosten und das verbleibende Energiedefizit.

![Bei synchronen Signalen sinkt der Reservebedarf bei 76 ms Pause auf 113 Einheiten. Beide Freisetzungsgewichte steigen weiter.](burst-gap.svg)

Für synchrone Signale zeigt **A** den Spitzenbedarf in relativen Einheiten. **B** und **C** zeigen das erste Freisetzungsgewicht der zweiten Folge an einem Nervenende des rechten Fußes. Bei B ist die Erholungsrate konstant, bei C hängt sie von der vorherigen Aktivität ab. Die waagerechte Achse zeigt die Pause zwischen den Folgen. Die beiden Gewichte werden separat verglichen und bestimmen den Energieverbrauch nicht.

Bei 75 ms Pause lag der Spitzenbedarf bei 114,5 Einheiten. Bei 76 ms reichten 113 Einheiten, obwohl zu Beginn der zweiten Folge noch fünf Einheiten fehlten. Ihr erster Impuls kam in der dritten Millisekunde. Nach 80 ms war die Energiereserve wieder voll. Die beiden Gewichte lagen dann bei 0,717 und 0,886 gegenüber dem Ausgangswert 1.

| Versatz zwischen den Füßen | Kürzeste geprüfte Pause für 113 Einheiten | Gespeicherte Wärme bei 1,18 s (J/kg) | Nettowasser bei 1,18 s (mg/kg) |
|---|---:|---:|---:|
| 0 ms | 76 ms | 1,44750 | +0,07031 |
| 1 ms | 71 ms | 1,44359 | +0,06982 |

[198 Fälle mit `-BurstGap` ausgeben](tests/Measure-Release.ps1). Bei Pausen von 2 bis 100 ms bleiben die vier Refraktärschritte des Modells gewahrt. Mit einer separaten Reserve von 300 Einheiten konnten wir auch Fälle zu Ende rechnen, in denen 113 nicht ausreichten. Durch den Versatz fielen einige Impulse hinter die Zeitgrenze. Die beiden Zeilen enthalten deshalb unterschiedlich viele Impulse.

[Versuche an Synapsen von Ratten](https://pubmed.ncbi.nlm.nih.gov/9698309/) zeigen, dass vorherige Aktivität die Erholung beschleunigen kann. Bei [zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden Stoffwechselwärme und Verdunstungskühlung gemeinsam untersucht. Unsere Kapazitäten, Zeiten und Energieumrechnungen sind Modellannahmen. Daraus lässt sich keine Ruhezeit für Graupapageien ableiten.

## Nach dem letzten Impuls

Angenommen, die simulierten Sensoren an den Füßen senden nach 500 ms keine neuen Impulse. Im Beispiel ist an jedem Fuß ein Ballen aktiv. Bei 502 ms ist die Reserve voll, aber zwei Impulse sind noch unterwegs. Beide treffen bei 503 ms ein. Bei 506 ms gehen sowohl die ausstehenden Kosten als auch die noch zu ersetzende Energie auf null zurück.

![Bei 502 ms ist die Reserve voll und vier Einheiten stehen noch aus. Bei 503 ms sind zwei Einheiten verbraucht.](in-transit.svg)

**A** zeigt die künftigen Kosten bereits gesendeter Signale. **B** zeigt die verbrauchte und noch nicht ersetzte Energie. Beide verwenden dieselbe relative Einheit. In einer aus diesem Quellcode erstellten Version zeigt ein Mauszeiger über der [Zeile zum Fußkontakt](src/CareWindow.cs#L200-L201) die Zahl der noch unterwegs befindlichen Impulse und die [ausstehenden Gesamtkosten](src/CareReading.cs). Die [separate Vorausberechnung](src/HeatWaterBalance.cs) setzt voraus, dass keine weiteren Impulse entstehen. Eine Messlücke belegt das nicht.

Für jedes der vier Muster endete die Impulsbildung rechnerisch an sieben möglichen Zeitpunkten von 494 bis 500 ms. Die Tabelle zeigt den letzten dieser Fälle. Alle Bilanzen beginnen bei 0 ms. Eine relative Einheit entspricht 1/4096 J/kg. Pro Millisekunde stehen zusätzlich zum Grundbedarf bis zu zwei Einheiten zur Verfügung, um frühere Ausgaben mit 75 % Wirkungsgrad zu ersetzen.

| Aktive Ballen je Fuß | Versatz | Letzte Auffüllung | Gespeicherte Wärme bei 580 ms (J/kg) | Nettowasser bei 580 ms (mg/kg) |
|---|---:|---:|---:|---:|
| 1 | 0 ms | 506 ms | 0,57563 | +0,01758 |
| 1 | 1 ms | 506 ms | 0,57465 | +0,01746 |
| 2 | 0 ms | 580 ms | 0,71625 | +0,03516 |
| 2 | 1 ms | 576 ms | 0,71430 | +0,03491 |

Bei zwei synchron aktiven Ballen je Fuß stieg der Spitzenbedarf erst **nach** dem letzten Impuls von 112,5 auf 113 Einheiten. Ein Versatz um 1 ms verschob an einem Fuß je einen Impuls pro aktivem Ballen über die Zeitgrenze hinaus. Die gesamte Arbeit unterschied sich dadurch. [2.548 Messwerte für 28 Fälle mit `-InFlight` ausgeben](tests/Measure-Release.ps1).

[Präsynaptische ATP-Messungen](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) zeigen einen Zusammenhang zwischen Aktivität und lokaler Energieversorgung. Bei [zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden Stoffwechselwärme und Verdunstungskühlung gemeinsam untersucht. Unsere Annahmen zu 3 ms Laufzeit, Kosten, Nachschub sowie Wärme und Wasser dienen der Rechnung. Sie erlauben keine Aussage über die Erholungsdauer eines Graupapageis.

## Wie lange dauert das Auffüllen?

Im [Fußdruckmodell](src/PlantarAfferents.cs) sank der höchste Reservebedarf von 3 auf 2,5 relative Einheiten, als wir die Signale eines Fußes um 1 ms versetzten. Gleichzeitig verdoppelte sich die längste Folge von Zeitschritten mit ausstehendem Ausgleich von 3 auf 6. Die [Anzeige](src/CareReading.cs) zeigt diese Dauer innerhalb der letzten 250 ms.

Pro Millisekunde stehen im Modell zwei Einheiten zusätzlich zum Grundbedarf bereit. Davon können 75 % frühere Ausgaben ausgleichen. Neue Kosten belasten die Reserve vor dem Ausgleich. Deshalb ist der Anfangsstand wichtig. Hier betrachten wir zwei aktive Ballen pro Fuß in den 250 ms bis zum Zeitpunkt 500 ms.

| Signale | Anfangsdefizit | Spitzenbedarf | Bei fälschlich voller Reserve | Gespeicherte Wärme (J/kg) | Nettowasser (mg/kg) |
|---|---:|---:|---:|---:|---:|
| Gleichzeitig | 54 | 112,5 | 60 | 0,32349 | +0,01526 |
| Um 1 ms versetzt | 54 | 110,5 | 58 | 0,32300 | +0,01526 |

Die [durchgehende Rechnung](src/HeatWaterBalance.cs) verwendet einen Speicher mit 300 Einheiten zu je 1/4096 J/kg. Die Stoffwechselenergie war in beiden Beispielen gleich. Die Änderung der Reserve unterschied sich um zwei Einheiten. Das erklärt den Unterschied in der Wärmespeicherung.

[1.004 überlappende Fenster mit `-Supply` ausgeben](tests/Measure-Release.ps1). Bei einem aktiven Ballen pro Fuß änderte ein Neustart mit voller Reserve in 394 von 502 Fenstern die nachgefüllte Menge. Bei zwei Ballen pro Fuß fiel der Spitzenbedarf in allen 502 Fenstern zu niedrig aus. Die Zufuhr blieb beim Verdoppeln der Ballenzahl konstant.

[Nervenenden verbrauchen auch in Ruhe Energie](https://pubmed.ncbi.nlm.nih.gov/34860552/). Bei [zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) wurden Stoffwechsel und Verdunstung gemessen. Die Kosten und die Nachfüllrate sind Modellannahmen. Ein ausstehender Ausgleich erlaubt keine Aussage über Müdigkeit und beeinflusst Jakos Verhalten nicht.

## Der Beginn einer Viertelsekunde

[Die Anzeige für den Fußdruck](src/CareReading.cs) erfasst jetzt den modellierten Energiebedarf der letzten 250 ms. Ein kurz zuvor eingetroffenes Signal kann innerhalb des Zeitfensters noch Energie kosten. Jeder ausgesandte Impuls kostet eine Einheit. Für seine Ankunft fallen zwei Einheiten über drei Millisekunden verteilt an. Der [sensorische Schaltkreis](src/PlantarAfferents.cs) behält den Rest aus den beiden vorangegangenen Millisekunden auch bei geschlossener Anzeige.

| Fensterende | Neue Kosten | Übernommene Kosten | Noch fällig | Verbrauch im Fenster |
|---|---:|---:|---:|---:|
| 500 ms | 216 | 0 | 0 | 216 |
| 501 ms | 212 | 2 | 0 | 214 |
| 502 ms | 212 | 1 | 0 | 213 |
| 503 ms | 216 | 0 | 2 | 214 |

Die Tabelle zeigt gleichzeitige Signale von zwei simulierten Ballen. Über beide Zeitmuster hinweg wich der Verbrauch in 324 von [502 überlappenden Fenstern](tests/Measure-Release.ps1) von den Kosten neuer Ereignisse ab. Die Daten lassen sich mit `-RollingDemand` ausgeben.

**Wärme und Wasser.** Die [separate Rechnung](src/HeatWaterBalance.cs) bildet die Differenz zweier Messwerte aus einer durchgehenden Bilanz. Die Reserve kann zu Beginn eines Fensters bereits teilweise verbraucht sein. Im Fenster bis 500 ms ergaben beide Muster einen Nettowassergewinn von 0,008708 mg/kg. Die gespeicherte Wärme nahm bei gleichzeitigen Signalen um 0,257650 J/kg zu, bei 1 ms Versatz um 0,257406 J/kg. Beim ersten Muster wurde eine Einheit mehr aus der Reserve entnommen.

Die Anzeige verwendet relative Einheiten. Die separate Rechnung setzt 1/4096 J/kg pro Einheit an. [Präsynaptische ATP-Messungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Messungen des Wärme- und Wasserhaushalts bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen unterschiedliche Größenordnungen. Für den Fuß eines Graupapageis fehlt uns ein gemessener Umrechnungsfaktor.

## Wann kostet ein Signal Energie?

Ein Signal erreicht im Modell ein Nervenende. Was ändert sich, wenn sich der Energiebedarf über mehrere Millisekunden verteilt? Die [separate Bilanz](src/HeatWaterBalance.cs) kann jetzt die Hälfte bei Ankunft und je ein Viertel in den nächsten beiden Millisekunden ansetzen. Zum Vergleich buchen wir den ganzen Betrag sofort. Beide Rechnungen verwenden dieselben ausgesandten und angekommenen Signale und dieselben Gesamtkosten.

[Messungen von ATP an Nervenenden](https://www.sciencedirect.com/science/article/pii/S0092867414000130) verknüpfen die neuronale Aktivität mit dem Energiebedarf. [Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen den Stoffwechsel und die Verdunstungskühlung des ganzen Körpers. Keine der Studien liefert diese Zeitverteilung oder Kosten pro Signal beim Graupapagei. Die Anteile sind Modellannahmen.

| Mindestreserve für zwei aktive Ballen | Gleichzeitig | Ein Fuß 1 ms später |
|---|---:|---:|
| Sofortige Kosten | 4 | 4 |
| Auf drei Schritte verteilt | 3 | 2,5 |

Eine Einheit entspricht 1/4096 J/kg. Nach 250 ms verbrauchten alle vier Varianten 212 Einheiten für die Signale. Bei 75 % Wirkungsgrad erforderte die Nachfüllung 282⅔ Einheiten Stoffwechselenergie zusätzlich zum Grundbedarf. Die gespeicherte Wärme betrug jeweils 0,25651 J/kg, der Nettowassergewinn 0,00863 mg/kg.

Bei 251 ms treffen zwei Signale gleichzeitig ein. Von den vier Einheiten sind bei verteilter Belastung zwei verbraucht und zwei noch fällig. Der ausstehende Anteil erzeugt noch keine Wärme und kein Stoffwechselwasser. Bei Lücken im Verlauf bleibt die Bilanz offen. [1.004 Messungen mit `-ArrivalCost` ausgeben](tests/Measure-Release.ps1).

## Wenn beide Füße gleichzeitig Signale senden

Die [Fußanzeige](src/CareReading.cs) zählt Impulse, die bei anhaltendem Druck die simulierten Synapsen erreichen. Sie addiert die Ankünfte beider Füße für jede Millisekunde und sucht dann den Spitzenwert. Das Verhältnis vergleicht ihn mit dem Mittelwert je Millisekunde in den letzten 250 ms. Ohne Impulse gibt es keinen Quotienten. Bei fehlenden Messungen entfällt die Anzeige.

![Kreise und Quadrate stehen für die beiden Füße. Dieselben 70 Ankünfte ergeben je nach Zeitpunkt einen Spitzenwert von zwei oder einem Impuls pro Millisekunde.](arrival-peaks.svg)

Die Grafik zeigt die ersten 35 ms. Die Balken addieren beide Füße. Die Werte rechts gelten für die gesamte Viertelsekunde. Oben beginnt je ein Ballen pro Fuß mit einer Last von 0,8. Unten beginnt ein Ballen bei 0,6 und erreicht nach 5 ms den Wert 0,8. Sein erster Impuls kommt in der siebten statt in der sechsten Millisekunde an. Das [Sinnesmodell](src/PlantarAfferents.cs) ergibt in beiden Fällen 35 Ankünfte je Fuß.

**Bedeutet ein doppelter Spitzenwert auch doppelten Energiebedarf?** Hier brauchen beide Folgen einen Speicher mit vier Einheiten. Das Senden kostet eine Einheit von 1/4096 J/kg, die Ankunft zwei. Für den Nachschub stehen höchstens zwei Einheiten je Millisekunde zusätzlich zum Grundbedarf bereit. Bei 75 % Wirkungsgrad ergeben sich in beiden Fällen 0,25651 J/kg gespeicherte Wärme und 0,00863 mg/kg Wasserzuwachs. Bei gleichzeitigen Impulsen baut sich die Wärme etwas früher auf. Diese Werte liefert eine [separate Energiebilanz](src/HeatWaterBalance.cs). Die Anzeige zeigt neben Anzahl und Zeitpunkt der Impulse auch die [auf drei Schritte verteilten relativen Kosten](#der-beginn-einer-viertelsekunde). Die vier Einheiten in diesem Beispiel setzen eine sofortige Abbuchung voraus.

[372 Zeitfenster mit `-TonicTiming` ausgeben](tests/Measure-Release.ps1). Die Impulszahlen gelten für das gleitende Fenster, die Energiewerte ab Beginn. [Messungen am Sprunggelenk des Huhns](https://pubmed.ncbi.nlm.nih.gov/1436491/) unterscheiden schnelle und langsame Anpassung. [Präsynaptische Messungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) verknüpfen Aktivität und ATP-Versorgung. [Zwei australische Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) liefern Vergleichswerte für Wärme und Wasser im ganzen Körper. Zeitabstände und Kosten sind Modellannahmen. Eine Kalibrierung für den Fuß eines Graupapageis fehlt.

## Gleiche Energie zu verschiedenen Zeiten

Im [Druckmodell](src/PlantarAfferents.cs) beginnen zwei Ballen bei 0,8 auf einer Skala von 0 bis 1. Im zweiten Durchlauf beginnt einer bei 0,4 und erreicht nach 2 ms den Wert 0,8. Die zugehörige Sinneszelle sendet ihren ersten Impuls eine Millisekunde später. Bei unterschiedlichen Druckverläufen halten wir die Ereigniszahlen im empfindlichen Kanal gleich.

In 250 ms ergeben sich je Durchlauf 100 gesendete Impulse zu je einer Energieeinheit und 100 Ankünfte zu je zwei Einheiten. Eine Einheit entspricht 1/4096 J/kg. Die folgenden fünf Werte wiederholen sich insgesamt 50 Mal.

| Signalzeiten | Kosten je Millisekunde | Mindestkapazität bei 75 % Wirkungsgrad | Erste Spitze |
|---|---|---:|---:|
| Gleichzeitig | 2, 0, 0, 4, 0 | 4,5 | 6 ms |
| Um 1 ms versetzt | 1, 1, 0, 2, 2 | 4 | 5 ms |

Die [Bilanz](src/HeatWaterBalance.cs) erfasst jetzt die größte Summe aus bisherigem Defizit und neuem Bedarf **vor** dem Nachfüllen. Oberhalb des Grundbedarfs stehen höchstens zwei Einheiten je Millisekunde zur Verfügung. Bei ausreichender Kapazität enden beide Beispiele mit 0,284953 J/kg gespeicherter Wärme und einem Wasserzuwachs von 0,012105 mg/kg. Die Wärme baut sich zeitlich unterschiedlich auf.

Von 448 Kombinationen aus Kapazität und Wirkungsgrad reichten sechs nur für die versetzten Impulse, 311 für beide Folgen und 131 für keine. [Mit `-PadPhase` ausgeben](tests/Measure-Release.ps1). Die Spalten für den vollständigen Verlauf verwenden einen eigenen Speicher mit 300 Einheiten. [Messungen von ATP an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [von Stoffwechsel und Verdunstung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Ebenen. Die Kosten, Wirkungsgrade und Zeiten hier sind Modellannahmen.

## Was das Auffüllen des Speichers kostet

[Aktivität an Nervenendigungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) kann die lokale ATP-Produktion erhöhen. [Auch in Ruhe benötigen sie Energie](https://pubmed.ncbi.nlm.nih.gov/34860552/). Bei zwei australischen Papageienarten wurden [Stoffwechsel und Verdunstungskühlung des gesamten Körpers](https://pubmed.ncbi.nlm.nih.gov/29440360/) gemessen. Diese Arbeiten legen nahe, die Kosten auf verschiedenen Ebenen getrennt zu betrachten. Die Zahlen im Modell sind technische Annahmen.

Im [optionalen Modell](src/HeatWaterBalance.cs) stehen für den Nachschub höchstens zwei Einheiten Stoffwechselenergie je Millisekunde **zusätzlich zum Grundbedarf** zur Verfügung. Bei 75 % Wirkungsgrad gelangen höchstens 1,5 Einheiten in den Speicher. Der Rest wird zu Wärme. Für Sauerstoff und Stoffwechselwasser zählt der gesamte Einsatz. Wir ziehen die gespeicherte Energie von der Wärmebilanz ab. So geht der Verlust nur einmal ein.

Die Signale zweier Ballen verbrauchen in 250 ms insgesamt 300 Einheiten zu je 1/4096 J/kg. Die Mindestkapazität gilt für diese Signalfolge. Die drei rechten Spalten gehen von einem vollen Speicher mit 54 Einheiten aus.

| Wirkungsgrad | Mindestkapazität | Nach 250 ms noch offen | Gespeicherte Wärme (J/kg) | Wasserbilanz (mg/kg) |
|---:|---:|---:|---:|---:|
| 50 % | 54 | 52 | 0,321289 | 0,015137 |
| 60 % | 5,2 | 2,8 | 0,309115 | 0,015116 |
| 75 % | 4,5 | 2,5 | 0,284953 | 0,012105 |
| 100 % | 4 | 2 | 0,260742 | 0,009094 |

Bei 75 % übersteigt der mögliche Nachschub den mittleren Bedarf. Dennoch reicht ein Speicher mit vier Einheiten in der sechsten Millisekunde nicht aus. Ein Impuls benötigt zwei Einheiten, aber nur 1,5 sind verfügbar. [448 Fälle mit `-Efficiency` ausgeben](tests/Measure-Release.ps1). [Die Gegenrechnung](tests/ReleaseChecks.cs) zählt Zehntel als ganze Zahlen. Der Vergleich beeinflusst weder Hunger und Durst noch die Nervenaktivität.

## Wenn Sinnessignale eine Energiereserve nutzen

Ein kurzer Aktivitätsschub kann Energie verbrauchen, bevor sich der Speicher wieder füllt. [Präsynaptische Messungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) zeigen den Zusammenhang zwischen Aktivität und lokaler ATP-Produktion. [Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen den Stoffwechsel und die Verdunstungskühlung des gesamten Körpers. Die folgenden Werte für das Modell lassen sich daraus für Graupapageien nicht ableiten.

Die [optionale Berechnung](src/HeatWaterBalance.cs) beginnt mit einem vollen, idealisierten Speicher. In jeder Millisekunde steht nur die Energie vom Beginn dieses Schritts zur Verfügung. Der Sauerstoffverbrauch deckt den Nachschub für frühere Entnahmen. Die Wärme des Impulses geht einmal beim Verbrauch in die Bilanz ein. Die Bildung von Stoffwechselwasser folgt dem Sauerstoffverbrauch. Bei einer Messlücke bleibt die Bilanz offen.

Im [Rechenbeispiel](tests/ReleaseChecks.cs) kosten Signale von zwei Ballen in fünf aufeinanderfolgenden Millisekunden 2, 0, 0, 4 und 0 Einheiten. Die Folge wiederholt sich insgesamt 50 Mal. Der Speicher fasst vier Einheiten zu je 1/4096 J/kg.

| Maximaler Nachschub je ms | Erster Engpass | Bis 250 ms nachgefüllt | Noch offen |
|---:|---|---:|---:|
| 1 | 6 ms | — | — |
| 2 | Keiner | 298 | 2 |
| 4 | Keiner | 300 | 0 |

In beiden vollständigen Durchläufen speichert der Körper 0,1875 + 300/4096 J/kg Wärme. Bei 4 J und 0,5 mg Stoffwechselwasser je mL Sauerstoff ergibt jede nachgefüllte Einheit 1/32768 mg/kg Wasser. Das Modell nimmt verlustfreien Nachschub an. [Alle 1.505 Kombinationen mit `-Reserve` ausgeben](tests/Measure-Release.ps1). Ein Engpass bedeutet nur, dass der angenommene Vorrat und Nachschub für diese Signalfolge nicht reichen.

## Ein Körper, mehrere Sinneskanäle

Zwei simulierte Gruppen von Sinneszellen können auf denselben Druck reagieren. Addiert man zwei vollständige Energiebilanzen, zählt man den Grundbedarf des Körpers doppelt. Die [neue Rechnung](src/HeatWaterBalance.cs) fasst zuerst die Signale zusammen und bilanziert dann Sauerstoffverbrauch, gespeicherte Wärme und Wasser einmal pro Millisekunde. Jeder Fuß hat fünf Kanäle. Eine wiederholte Auswahl desselben Kanals hat keinen Einfluss.

Für zwei gleichmäßig belastete Zehenballen ergibt das [Modell](src/PlantarAfferents.cs) in den ersten 250 ms folgende Werte.

| Zellgruppe | Gesendete Impulse | Ankünfte | Zusatzenergie (J/kg) |
|---|---:|---:|---:|
| Tonisch | 72 | 70 | 0,0517578125 |
| Empfindlicher | 100 | 100 | 0,0732421875 |
| Zusammen | 172 | 170 | 0,125 |

Im Beispiel kostet jeder gesendete Impuls 1/4096 J/kg und jede Ankunft das Doppelte. Die Kosten der Freisetzung und der nächsten Zelle sind null. Ohne die Signale würden 0,1875 J/kg Wärme gespeichert. Addiert man beide Einzelbilanzen, erhält man 0,5 J/kg. Mit nur einem Grundbedarf sind es **0,3125 J/kg**. Ohne die Signale beträgt das Wasserdefizit 0,25 mg/kg. Bei 4 J und 0,5 mg Stoffwechselwasser je mL Sauerstoff sinkt das Defizit durch die zusätzlichen 0,125 J/kg auf 0,234375 mg/kg.

[168 Messwerte mit `-Populations` ausgeben](tests/Measure-Release.ps1). Die [Prüfungen](tests/ReleaseChecks.cs) umfassen auch alle zehn Kanäle gemeinsam, mit Kosten der Freisetzung und Weiterleitung bei zwei alternativen Erholungsmodellen. [Präsynaptische ATP-Messungen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Messungen von Stoffwechsel und Verdunstung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) beziehen sich auf verschiedene Größenordnungen. Aus den Beispielwerten lässt sich der Energie- oder Wasserhaushalt eines einzelnen Graupapageis nicht ableiten.

## Dasselbe Signal in zwei Zeitfenstern

Nach 250 ms meldet das Modell 72 gesendete und 70 angekommene Impulse. Nach 375 ms meldet es dieselben Zahlen. **Dazwischen wurden 36 neue Impulse gesendet und 36 kamen an.** In der Differenz verschwinden sie. Die Summe zählt den goldenen Abschnitt doppelt.

![Jedes Zahlenpaar zeigt gesendete und angekommene Impulse. Beide Fenster enthalten gemeinsam 36 gesendete und 34 angekommene Impulse. Insgesamt sind es 108 und 106.](signal-overlap.svg)

Jedes Zahlenpaar nennt zuerst die gesendeten, dann die angekommenen Impulse. Zwei belastete Zehenballen senden je einen Impuls nach 3 ms und danach alle 7 ms. Er kommt 3 ms später an. Der [sensorische Speicher](src/PlantarAfferents.cs) enthält die letzten 250 abgeschlossenen Millisekunden. Die [separate Bilanz](src/HeatWaterBalance.cs) verarbeitet jede neue Millisekunde einmal in zeitlicher Reihenfolge. Fehlt auch nur eine Millisekunde oder beginnt die Messung erneut, startet eine neue Bilanz mit dem verfügbaren Fenster. Wiederholtes Ablesen ändert nichts.

Als Beispiel kostet ein gesendeter Impuls 1/4096 J/kg und eine Ankunft 2/4096 J/kg. Die Kosten der Freisetzung und der nächsten Zelle setzen wir auf null. Nach 375 ms beträgt der Zusatzaufwand (108 + 2 × 106) / 4096 = 0,078125 J/kg. Die Summe der Fenster ergäbe 0,103515625 J/kg. Mit den [gleichen Beispielraten](tests/ReleaseChecks.cs) ergeben sich 0,828125 J/kg Stoffwechselenergie, 0,359375 J/kg gespeicherte Wärme und 0,009765625 mg/kg Nettowassergewinn.

[168 Messwerte mit `-Overlap` ausgeben](tests/Measure-Release.ps1). Bei Abfragen alle 25, 125 oder 250 ms stimmten die Ergebnisse zu gemeinsamen Zeitpunkten überein, einschließlich des Zeitintegrals der gespeicherten Wärme. [ATP-Messungen an Synapsen](https://pubmed.ncbi.nlm.nih.gov/24529383/) und [Stoffwechsel und Wasserverlust bei australischen Papageien](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivieren die getrennte Bilanzierung. Kosten und Verzögerungen sind Modellannahmen. Daraus lässt sich der Stoffwechsel eines Graupapageis nicht bestimmen.

## Die Kosten eines verzögerten Signals

Ein Signal vom Ende eines Zeitfensters kann erst im nächsten ankommen. Bei 3 ms Modellverzögerung senden zwei belastete Zehenballen in den ersten 250 ms insgesamt 72 Impulse. Davon kommen 70 an. Im dritten Fenster kehren sich die Zahlen um. Das [sensorische Modell](src/PlantarAfferents.cs) zählt nun beides.

Die [separate Rechnung](src/HeatWaterBalance.cs) betrachtet einen Fuß, einen Kanal und ein abgeschlossenes Zeitfenster. E zählt gesendete Impulse, A die Ankünfte, S summiert die Freisetzungsgewichte und R zählt die Impulse der nachgeschalteten Zellen. Zum Grundumsatz ohne diese Kosten kommt im Beispiel Q = (E + 2A + 4S + 12R) / 4096 J/kg hinzu. Die Rechnung verwendet jeweils eine der beiden Erholungsvarianten. Weder die Varianten noch überlappende Fenster dürfen addiert werden.

| Letzte 250 ms einer Sekunde | Ankünfte | Ausgangsimpulse | Gespeicherte Wärme (J/kg) | Nettowassergewinn (mg/kg) |
|---|---:|---:|---:|---:|
| Feste Erholung, beide Anordnungen | 72 | 0 | 0,259065 | 0,008946 |
| Aktivitätsabhängig, Ballen an einer Zehe | 72 | 18 | 0,327169 | 0,017459 |
| Aktivitätsabhängig, Ballen an zwei Zehen | 72 | 0 | 0,274435 | 0,010867 |

Ohne Zusatzkosten bleiben pro Fenster 0,1875 J/kg Wärme und eine ausgeglichene Wasserbilanz. Wir nehmen eine sofortige aerobe Versorgung mit 4 J und 0,5 mg Stoffwechselwasser je mL Sauerstoff an. Bei gleicher Arbeit und unveränderten Verlusten kommen Q J/kg und Q/8 mg/kg hinzu. [16 Fälle mit `-Budget` ausgeben](tests/Measure-Release.ps1). Fehlende Messwerte bleiben von gemessener Stille getrennt.

[Präsynaptische ATP-Messungen](https://pubmed.ncbi.nlm.nih.gov/24529383/), [Erholung in der Hörbahn von Küken](https://pubmed.ncbi.nlm.nih.gov/21409439/) und [Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) betreffen verschiedene Systeme. Die Beispielwerte erlauben keine Aussage über den Energiebedarf beim Greifen eines Graupapageis. Jakos Durst bleibt unverändert.

## Das Defizit vor der letzten Messung

Wie viel Wasser könnte das Modell verloren haben, bevor die Bilanz wieder ausgeglichen war? Die [Berechnung für zwei Abschnitte](src/FlightWork.cs) zieht das Stoffwechselwasser von der Verdunstung ab. Bei den Verlusten W₁ und W₂ ist das größte Defizit an den drei Messpunkten max(0, W₁, W₁ + W₂). Bei konstanten Raten innerhalb jedes Abschnitts liegt auch das Gesamtmaximum an einem Messpunkt. Andernfalls kann eine höhere Spitze unbemerkt bleiben.

Die mechanische Energie steigt im Beispiel von 0 auf 2 J/kg. Beide Abschnitte liefern 4 J pro mL Sauerstoff. Insgesamt werden 1,5 mL/kg verbraucht. Die Verdunstung kostet 2 J/mg. Im ersten und zweiten Abschnitt verdunsten 0,5 bzw. 0,75 mg/kg Wasser. Pro mL Sauerstoff entstehen 0,5 bzw. 1 mg Wasser. Trockener Wärmeaustausch und Wärmespeicherung ergeben zusammen 1 bzw. 0,5 J/kg.

| Energie am Übergang (J/kg) | Erster Verlust (mg/kg) | Nettoverlust am Ende (mg/kg) | Spitze (mg/kg) |
|---:|---:|---:|---:|
| 0 | 0,25 | 0 | 0,25 |
| 1 | 0,125 | 0,125 | 0,125 |
| 2 | 0 | 0,25 | 0,25 |

Wer nur die beiden äußeren Energiewerte prüft, übersieht die kleinste mögliche Spitze. Sie liegt dort, wo der zweite Abschnitt von einem Nettogewinn zu einem Nettoverlust wechselt. Von [51.840 künstlichen Fällen](tests/CoolingPairChecks.cs) ließen 1.381 ein anfängliches Defizit bei ausgeglichener oder positiver Wasserbilanz am Ende desselben Fluges zu. In 65 Fällen blieben zwei getrennte Bereiche für die Spitze. [Beispiel mit `-Peak` exportieren](tests/Measure-Oxygen.ps1).

Als Vergleich dienen [Windkanalmessungen an Wellensittichen](https://doi.org/10.1242/jeb.48.1.67) und [Untersuchungen zur Kühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Koeffizienten dienen dem Rechenbeispiel. Aus dieser Teilbilanz lassen sich Wasserhaushalt und Durst eines Graupapageis nicht bestimmen.

## Zwei mögliche Geschwindigkeitsbereiche

Könnte der Vogel zwischen zwei Flugabschnitten mit 1,1 m/s unterwegs sein? Die Antwort hängt davon ab, wie genau wir seine Höhe kennen.

Wir übernehmen die Grenzen für Wärme, Sauerstoff und Wasser aus dem [vorigen Beispiel](#ein-flug-muss-zu-beiden-summen-passen). Zusätzlich soll die Verdunstung abzüglich des Stoffwechselwassers im ersten Abschnitt zwischen −0,375 und −0,125 mg/kg liegen. Für die mechanische Energie bleiben 1,5–1,75 und 2,25–2,5 J/kg. Die [Berechnung](src/FlightWork.cs) zieht von jedem Bereich die mögliche Lageenergie ab und behält die nichtnegativen Werte der Bewegungsenergie K in J/kg. Daraus folgt v = √(2K).

| Lageenergie in J/kg | Mögliche Geschwindigkeit in m/s | Sind 1,1 m/s möglich? |
|---|---|---|
| 1,25–1,50 | 0–1 oder √1,5–√2,5 | Nein |
| 1,25–1,75 | 0–√2,5 | Ja |
| 2,50 | Nur 0 | Nein |
| 2,75 | Keine Lösung | Nein |

Von [28 Höhenintervallen](tests/CoolingPairChecks.cs) ergaben sechs eine Lücke, zwei ließen nur null zu und eines hatte keine Lösung. Eine Verschiebung der Bezugshöhe änderte kein Ergebnis. [Export mit `-Speed`](tests/Measure-Oxygen.ps1).

[Bei Tauben](https://pubmed.ncbi.nlm.nih.gov/9817828/) wurden Bewegungsenergie und Landekräfte untersucht, [bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) Stoffwechsel und Verdunstungskühlung bei Hitze. Das Rechenbeispiel verwendet künstliche Werte und eine Punktmasse. Es lässt den aerodynamischen Aufwand offen und gibt keine Fluggeschwindigkeit vor.

## Ein Flug muss zu beiden Summen passen

Der Sauerstoffverbrauch kann zu einem Flugweg passen, der Wasserverlust zu einem anderen. Die [Berechnung](src/FlightWork.cs) ermittelt jetzt, welche Energiewerte zwischen zwei Abschnitten beide Beobachtungen zugleich erklären. Lücken zwischen möglichen Werten bleiben erhalten.

Im Beispiel steigt die Energie von 1 auf 2 J/kg. Trockener Wärmeaustausch und Wärmespeicherung ergeben zusammen in jedem Abschnitt 1 J/kg. Jeweils 0,5 mg/kg Wasser verdunsten bei 2 J/mg. Pro mL Sauerstoff setzen die beiden Abschnitte 4 bzw. 2 J frei und liefern 1 bzw. 0,25 mg Stoffwechselwasser. Als Nettoverlust zählt hier die Verdunstung abzüglich dieser Produktion.

| Beobachtungen über beide Abschnitte | Mögliche Energie am Übergang in J/kg |
|---|---|
| Sauerstoff 1,8125–2,5 mL/kg | 0–1,75 oder 2,25–3 |
| Nettoverlust −0,25 bis 0,0625 mg/kg | 0–0,5 oder 1,5–3 |
| Beide zusammen | 0–0,5, 1,5–1,75 oder 2,25–3 |

Ein [unabhängiger Vergleich](tests/CoolingPairChecks.cs) ergab in 51.840 künstlichen Fällen dieselben Bereiche. Getrennt geprüft erschienen 8.808 Kombinationen möglich. In 7.784 Fällen gab es einen gemeinsamen Flugweg. Damit schieden 1.024 Kombinationen aus. In 230 Fällen blieben mehrere Energiebereiche übrig. Bei weiteren 6.000 Prüfungen blieben die bekannten Energiewerte trotz gerundeter Summen erhalten. [Export mit `-Middle`](tests/Measure-Oxygen.ps1).

Als Vergleich dienen [Flugmessungen an Wellensittichen](https://doi.org/10.1242/jeb.48.1.67) und [Untersuchungen zur Hitzebelastung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/). Die Koeffizienten dienen nur dem Rechenbeispiel. Aus dieser Teilbilanz lässt sich der Durst eines Graupapageis nicht ablesen.

## Zwei mögliche Wasserbereiche

Angenommen, wir kennen den Sauerstoffverbrauch über zwei Flugabschnitte. Wie viel Wasser verdunstete über die Stoffwechselproduktion hinaus? Die [Berechnung](src/FlightWork.cs) kann jetzt zwei getrennte Bereiche liefern. Ein Wert dazwischen kann unmöglich sein.

Im [vorigen Beispiel](#eine-summe-für-zwei-schritte) setzen wir pro Abschnitt 0,5 mg/kg Verdunstung an. Je mL Sauerstoff entstehen im ersten Abschnitt 0,5 mg und im zweiten 1 mg Wasser. Bei insgesamt genau 2 mL/kg Sauerstoff ergeben sich zwei Möglichkeiten.

| Zwischenenergie in J/kg | Sauerstoff je Abschnitt in mL/kg | Verdunstung minus Produktion in mg/kg |
|---:|:---:|---:|
| 1 | 0,5 + 1,5 | −0,5 |
| 3 | 1 + 1 | −0,75 |

Ein negativer Wert bedeutet, dass mehr Wasser entstand als verdunstete. Andere Zu- und Abflüsse bleiben unberücksichtigt. Bei einem Sauerstoffbereich von 1,875 bis 2 mL/kg liegen die Ergebnisse zwischen −0,75 und −0,5625 sowie zwischen −0,5 und −0,4375 mg/kg. Die [Wärme- und Wasserbilanz](src/HeatWaterBalance.cs) erhält diese Lücke.

Eine [unabhängige Auswertung](tests/CoolingPairChecks.cs) stimmte in 17.280 künstlichen Fällen überein. Unter 7.020 Fällen mit einer Lösung gab es 168 mit zwei getrennten Bereichen. [Ausgabe mit `-WaterGap`](tests/Measure-Oxygen.ps1). [Tucker untersuchte Atmung und Verdunstung bei fliegenden Wellensittichen](https://doi.org/10.1242/jeb.48.1.67). Unsere vereinfachten Rechenwerte erlauben keine Aussage über den Wasserhaushalt eines Graupapageis.

## Eine Summe für zwei Schritte

Im vorigen Beispiel blieb der Energieertrag je Milliliter Sauerstoff konstant. Jetzt kann er sich von einem Abschnitt zum nächsten ändern. Selbst bei gleichem Anfang und Ende hängt die Summe davon ab, **wann der Anstieg stattfindet**.

| Zwischenenergie in J/kg | Erster Schritt in mL/kg | Zweiter Schritt in mL/kg | Summe in mL/kg |
|---:|---:|---:|---:|
| 0 | 0,50 | 2 | 2,50 |
| 1 | 0,50 | 1,5 | 2 |
| 2 | 0,75 | 1 | 1,75 |
| 3 | 1 | 1 | 2 |

Die mechanische Energie steigt insgesamt von 1 auf 2 J/kg. Pro Schritt entfallen 2 J/kg auf Wärmeaustausch und Speicherung einschließlich Verdunstung. Für ein einfaches Rechenbeispiel wählten wir 4 und 2 J/mL. Addiert man die einzelnen Sauerstoffbereiche, ergibt sich ein Bereich von 1,5 bis 3 mL/kg. Mit einer gemeinsamen Zwischenenergie bleiben **1,75 bis 2,5**. Das Minimum liegt im Inneren.

Die [Berechnung](src/FlightWork.cs) prüft beide erreichbaren Grenzen und die zwei möglichen Übergänge zwischen Anstieg und Abfall. In der [Wärme- und Wasserbilanz](src/HeatWaterBalance.cs) sind Verdunstung sowie die Summe aus trockenem Wärmeaustausch und Speicherung pro Schritt fest. Die [vollständige Auswertung](tests/CoolingPairChecks.cs) stimmte in 144.000 künstlichen Fällen überein, darunter 29.650 mit einer Lösung. [Ausgabe mit `-TotalAir`](tests/Measure-Oxygen.ps1).

[Windkanalversuche mit Wellensittichen](https://pubmed.ncbi.nlm.nih.gov/17740104/) zeigten, dass ein Teil des Sauerstoffbedarfs erst nach dem Flug gedeckt wurde. [Zwei australische Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) veränderten bei Hitze ihre Wasserverdunstung. Hier bleiben die Verluste vorgegeben, und die Sauerstoffaufnahme erfolgt ohne Verzögerung. Daraus ergibt sich kein artspezifischer Wert für Jako.

## Sauerstoff in zwei Schritten

Am einen Ende des Beispiels verbraucht der erste Schritt 1,875 mL Sauerstoff pro kg und der zweite 2. Am anderen Ende vertauschen sich die Werte. Beide Schritte lassen für sich genommen beide Werte zu. Zweimal 2 würde aber zur selben Zeit zwei unterschiedliche mechanische Energien voraussetzen.

| Gemeinsame Energie in J/kg | Erster Schritt in mL/kg | Zweiter Schritt in mL/kg |
|---:|---:|---:|
| 1,50 | 1,875 | 2 |
| 1,75 | 1,9375 | 1,9375 |
| 2,00 | 2 | 1,875 |

Die [Bahnberechnung](src/FlightWork.cs) ermittelt für jeden Schritt, welche Arbeit mit dem gesamten Verlauf vereinbar ist. Die [Wärme- und Wasserbilanz](src/HeatWaterBalance.cs) liefert daraus den möglichen Sauerstoffbereich. Die Grenzen für Arbeit und für die Summe aus trockenem Wärmeaustausch und Speicherung gelten unabhängig voneinander. Nur in diesem Beispiel beträgt die Summe beider Sauerstoffwerte stets 3,875 mL/kg. [Neun Beispielpaare mit `-LinkedAir` ausgeben](tests/Measure-Oxygen.ps1).

Die [vollständige Auswertung](tests/CoolingPairChecks.cs) ergab in 31.577 von 40.096 möglichen Fällen mindestens ein engeres Arbeitsintervall und in 11.283 Fällen zwei. Eine unabhängige Rechnung mit ganzen Zahlen prüfte die Sauerstoffgrenzen in 99.476 Fällen. Alle Werte sind synthetisch. [Eine Studie an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) untersuchte den Ruhestoffwechsel und die Wasserverdunstung bei Hitze. Daraus lassen sich die Werte für fliegende Graupapageien nicht ableiten.

## Ein Weg durch mehrere Energiebilanzen

Die [Wärme- und Wasserbilanz](src/HeatWaterBalance.cs) kann eine Unter- und Obergrenze für die Arbeit ergeben. Die [Bahnberechnung](src/FlightWork.cs) berücksichtigt beide Grenzen über mehrere Messungen. Als Arbeit zählt hier der positive Anteil der Änderung der mechanischen Energie. Bei einer Untergrenze von null darf die Energie ohne Rückgewinnung abnehmen. Eine positive Untergrenze verlangt einen Anstieg.

Die Energie beginnt bei 0 und liegt bei beiden folgenden Messungen jeweils zwischen 0 und 1 J/kg. Jeder Schritt erfordert genau 1 J/kg Arbeit. Beide Schritte scheinen einzeln möglich. Der erste braucht jedoch den Zwischenwert 1, der zweite den Zwischenwert 0. Es gibt keinen gemeinsamen Weg.

Die Berechnung ermittelt zunächst die erreichbaren Energien und prüft dann rückwärts, welche davon bis zum Ende führen. Eine [unabhängige Aufzählung](tests/CoolingPairChecks.cs) umfasste 100.000 synthetische Fälle mit drei Messwerten und zwei Arbeitsbereichen. In 17.839 der 40.096 möglichen Fälle wurde der mittlere Bereich enger. 12.456 erforderten mindestens einen Energieabfall. Die berechneten Wege erreichten jeweils die kleinste Gesamtarbeit. [Die Ausgabe mit `-HeatWork`](tests/Measure-Oxygen.ps1) enthält jetzt für jedes mögliche Wärmepaar des vorigen Beispiels einen passenden Zwischenwert.

[Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) verknüpfen Wasserverlust und Stoffwechsel bei Hitze. Die Arbeitsbereiche sind Modellannahmen. Die Rechnung lässt aerodynamische und muskuläre Verluste offen und entscheidet über keinen Flug.

## Wenn Arbeit eine Untergrenze hat

Wir nehmen an, dass in zwei Abschnitten jeweils 2 mL/kg Sauerstoff verbraucht werden. Sind die Verdunstung und die mögliche Abgabe oder Speicherung von Wärme bekannt, kann auch **zu wenig Arbeit** Energie in der Bilanz offenlassen. Die [Berechnung](src/HeatWaterBalance.cs) liefert jetzt beide Grenzen des möglichen Arbeitsbereichs.

| Modellwerte pro kg | Erster Abschnitt | Zweiter Abschnitt |
|---|---:|---:|
| Bereitgestellte Energie, J | 8 | 8 |
| Verdunstung, mg | 0,25 | 2 |
| Verdunstungskühlung, J | 0,5 | 4 |
| Trockene Wärmeabgabe + Speicherung, J | 6–6,25 | 1–1,25 |
| Arbeit, J | 1,25–1,5 | 2,75–3 |

Hier fließt die gesamte Arbeit in einen Anstieg der mechanischen Energie von 0,5 auf 4,5 J/kg. Die beiden Mindestwerte ergeben zusammen bereits 4. In der Mitte passt nur **1,75 J/kg**. Weitere Flugkosten könnten das Ergebnis verändern.

Eine [unabhängige Rechnung](tests/CoolingPairChecks.cs) ergab in 41.041 von 99.476 möglichen Modellfällen eine positive Untergrenze. Bei 81 Kombinationen der beiden Wärmeobergrenzen im Beispiel erlaubten 45 eine gemeinsame Zwischenenergie. In neun Fällen war sie eindeutig. [Ausgabe mit `-HeatWork`](tests/Measure-Oxygen.ps1).

[Messungen der Verdunstungskühlung bei Vielfarbensittichen und Rosakakadus](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivieren die gemeinsame Betrachtung von Wasser und Energie. Die Zahlen im Beispiel sind Modellannahmen. Daraus entsteht kein Flugzwang.

## Wohin die überschüssige Energie geht

Im ersten Abschnitt des [bisherigen Beispiels](#ein-flug-mehrere-sauerstoffwerte) waren 1 J/kg Arbeit und 0,25 mg/kg Verdunstung vorgegeben. Mehrere Sauerstoffmengen passten dazu, weil die Summe aus trockener Wärmeabgabe und Wärmespeicherung steigen durfte. Jetzt lässt sich bei gleicher Arbeit eine Obergrenze für diese Summe angeben.

| Erster Abschnitt | Nur Untergrenze | Beide Grenzen |
|---|---:|---:|
| Wärmeabgabe ohne Verdunstung + Speicherung, J/kg | ≥6 | 6–6,25 |
| Mögliche Sauerstoffmenge, mL/kg | 1,875–2 | 1,875–1,9375 |
| Wärmesumme bei 2 mL/kg, J/kg | 6,5 | über der Grenze |

Die [Berechnung](src/HeatWaterBalance.cs) prüft, ob die zusätzlich nötige Verdunstung zum gemessenen Verlust und zum verfügbaren Wasser passt. Bei fester Sauerstoffaufnahme kann sogar **null Arbeit** unmöglich sein, wenn sich die restliche Energie weder abgeben noch speichern lässt.

Eine [unabhängige Prüfung mit ganzen Zahlen](tests/CoolingPairChecks.cs) setzte die Arbeit in 99.476 synthetischen Fällen auf die Hälfte des bisherigen Maximums. Mit einer Obergrenze von 1 J/kg über der Untergrenze blieben 76.584 Fälle möglich. Davon ließen 27.183 genau eine Sauerstoffmenge zu. [Beispiel mit zwei Abschnitten über `-Pair` ausgeben](tests/Measure-Oxygen.ps1).

[Messungen an Vielfarbensittichen und Rosakakadus](https://pubmed.ncbi.nlm.nih.gov/29440360/) dienen dem Vergleich der Verdunstungskühlung bei Hitze. Die Zahlen im Modell sind Annahmen. Daraus folgen weder eine Körpertemperatur noch eine Flugbeschränkung für Jako.

## Ein Flug, mehrere Sauerstoffwerte

In [denselben beiden Abschnitten](#wo-das-halbe-joule-bleibt) sind im ersten **1,875 bis 2 mL/kg** Sauerstoff möglich. Im zweiten müssen es 2 sein. Welche Größen ändern sich zwischen den beiden Extremen im ersten Abschnitt?

| Erster Abschnitt, pro kg | Weniger Sauerstoff | Mehr Sauerstoff |
|---|---:|---:|
| Sauerstoff, mL | 1,875 | 2 |
| Verdunstung, mg | 0,25 | 0,25 |
| Wasserterm mit Vorzeichen, mg | −1,625 | −1,75 |
| Positive Arbeit, J | 1 | 1 |
| Trockene Wärmeabgabe plus Speicherung, J | 6 | 6,5 |

Die Werte jeder Spalte gehören zusammen. Würde man die Wasserterme vertauschen, ginge die Bilanz nicht mehr auf. Die [Rechnung](src/HeatWaterBalance.cs) bestimmt zuerst die Sauerstoffmengen, die beide Wassergrenzen zulassen. Dann muss die kleinste mögliche Verdunstung bei jeder Menge in die verbleibende Energiebilanz passen. Wenn die Verdunstung des zusätzlichen Stoffwechselwassers mehr Energie kostet, als der zusätzliche Sauerstoff liefert, kann so auch eine Obergrenze entstehen. Dieser Fall dient der Rechenprüfung.

Im Raster von 11 × 11 Paaren ließen 55 der 66 möglichen Paare im ersten Abschnitt mehrere Werte zu, 11 genau einen. Eine [unabhängige Suche mit ganzen Zahlen](tests/CoolingPairChecks.cs) prüfte beide Grenzen in 99.476 möglichen Fällen bei halber maximaler Arbeit. [Export mit `-Pair`](tests/Measure-Oxygen.ps1).

[Messungen an zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) untersuchen Verdunstung und Stoffwechsel bei Hitze. Die Tabelle verwendet künstliche Koeffizienten für eine vorgegebene Flugbahn. Sie liefert keinen gemessenen Sauerstoffbedarf für Jako.

## Wo das halbe Joule bleibt

Für einen möglichen Flug lässt sich jetzt [eine passende Kombination aus Sauerstoff, Wasser und Wärme](src/HeatWaterBalance.cs) angeben. Im ersten Abschnitt sind bis zu 1,5 J/kg positive Arbeit möglich. Der Flug braucht 1 J/kg. Wo bleiben die übrigen 0,5 J/kg?

| Größe pro kg | Erster Abschnitt | Zweiter Abschnitt |
|---|---:|---:|
| Sauerstoffvolumen, mL | 2 | 2 |
| Verdunstung, mg | 0,25 | 2 |
| Wasserbilanz ohne Stoffwechselwasser, mg | −1,75 | 0 |
| Positive mechanische Arbeit, J | 1 | 3 |
| Verdunstungskühlung, J | 0,5 | 4 |
| Trockene Wärmeabgabe plus Wärmespeicherung, J | 6,5 | 1 |

Das Rechenbeispiel verwendet 4 J und 1 mg Stoffwechselwasser je mL Sauerstoff sowie 2 J Kühlung je mg verdunsteten Wassers. In jedem Abschnitt sind somit 8 J/kg zu verteilen. Im ersten kann die Summe aus trockener Wärmeabgabe und Speicherung von der Untergrenze 6 auf 6,5 steigen. Die beiden Anteile bleiben unbekannt. Der Wasserterm entspricht der Verdunstung abzüglich des Stoffwechselwassers. Daraus allein lässt sich der Flüssigkeitshaushalt des Vogels nicht ablesen.

Bei 55 von [66 möglichen Paaren](tests/CoolingPairChecks.cs) im Raster blieb im ersten Abschnitt Spielraum über der unteren Wärmegrenze. Es gibt mehrere Lösungen. Im ersten Abschnitt oben wären bei einer anderen Wasserbilanz auch 1,875 mL/kg Sauerstoff möglich. [Export mit `-Pair`](tests/Measure-Oxygen.ps1).

Die [Kühlung bei Vielfarbsittichen und Rosakakadus](https://pubmed.ncbi.nlm.nih.gov/29440360/) und die [Flugmechanik bei Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) wurden in verschiedenen Experimenten gemessen. Die Koeffizienten dienen der Rechenprüfung. Sie erlauben keine Schätzung für einen Graupapagei.

## Ein Flug durch alle Abschnitte

Im [Beispiel mit zwei Kühlungsabschnitten](#passen-zwei-schätzungen-der-kühlung-zusammen) braucht der erste Abschnitt mindestens 1 J/kg und der zweite mindestens 2 J/kg. Jedes Minimum setzt eine andere Geschwindigkeit zum selben Zeitpunkt voraus. Welche Folge verbindet die beiden Endpunkte?

Die [neue Rechnung](src/FlightWork.cs) grenzt die Energie an jedem Zeitpunkt von beiden Seiten ein und bestimmt dann einen durchgehenden Verlauf. Bei endlicher Obergrenze beginnt sie mit der höchstmöglichen Energie. Sie behält das Niveau bei, bis eine Grenze eine Änderung erzwingt. Die Rückwärtsrechnung sichert den nötigen Anstieg bis zum Ziel. Ohne Energierückgewinnung kann zusätzliche Arbeit später höchstens ihren eigenen Betrag einsparen.

| Verdunstungsverluste der beiden Abschnitte, mg/kg | Eine mögliche Energiefolge, J/kg | Positive Arbeit, J/kg |
|---|---|---|
| 0–0,5 und 1,5–2 | 0,5 → 1,5 → 4,5 | 1 + 3 |
| 0,25–0,5 und 1,5–1,75 | 0,5 → 2 → 4,5 | 1,5 + 2,5 |

Die Summe bleibt bei 4 J/kg. Die engeren Grenzen für den Wasserverlust verlagern 0,5 J/kg Arbeit in den ersten Abschnitt. Eine [unabhängige vollständige Suche](tests/FlightEnvelopeChecks.cs) prüfte in 34.992 Fällen, ob ein Flug möglich war und wie viel Arbeit bis zu jedem Punkt mindestens nötig war, um das Ziel noch erreichen zu können. [Export der Kühlungspaare mit `-Pair`](tests/Measure-Oxygen.ps1).

[Verdunstungskühlung bei zwei australischen Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) und [mechanische Messungen bei Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) geben Anlass, die Grenzen getrennt zu betrachten. Die Werte stammen aus einem separaten Punktmassenmodell. Bildschirmabstände und Live-Messungen gehen nicht in die Rechnung ein.

## Wenn sich zwei Fehler aufheben

In einer simulierten Mahlzeit stieg der Schnabel fast genauso weit wie im Mittel der beiden vorherigen Durchgänge. Zur Höhe trug die Rumpfdrehung mehr bei und die Bewegung relativ zum Rumpf weniger. Das [Körpergedächtnis](src/BillLift.cs) vergleicht jeden Anteil mit seinem bisherigen Mittel, bevor sich alle drei Mittelwerte gemeinsam ändern. Jede Rückkehr zählt einmal. Die [Anzeige](src/CareReading.cs) zeigt, wie weit sich gegenläufige Abweichungen aufheben.

| Abweichung vom bisherigen Mittel | Prozentpunkte des Napfdurchmessers |
|---|---:|
| Becken | +0,0001 |
| Rumpfdrehung | +2,4654 |
| Hals einschließlich Kopfkorrekturen | −2,4882 |
| Gesamt | −0,0227 |

Dieser Ausgleich war der größte von 72 Vergleichen. Er trat bei 100 Hz, Füllstand 1 und Start 1193 bei der dritten Rückkehr auf. Die betragsmäßig kleinere Summe der positiven und negativen Abweichungen lag bei 2,4655 Punkten. [Export mit `-Lift`](tests/Measure-MealWindow.ps1). [Getrennte Messungen von Kopf und Rumpf bei Tauben](https://www.frontiersin.org/journals/neuroscience/articles/10.3389/fnins.2017.00551/full) gaben den Anstoß zur Unterscheidung. Die Mittelwertbildung ist eine Modellannahme. Sie misst keine Muskelkräfte und gibt keine Bewegung vor.

### Passen zwei Schätzungen der Kühlung zusammen?

Im [vorigen Beispiel](#wenn-die-kühlung-vom-nächsten-abschnitt-abhängt) hatten zwei Flugabschnitte jeweils einen möglichen Verdunstungsbereich. Jetzt lässt sich die Verdunstung [für jeden Abschnitt](src/HeatWaterBalance.cs) zusätzlich eingrenzen. Der Sauerstoffverbrauch muss zum gemessenen Verlust und zur Wasserbilanz passen. Die Energiebilanz muss Verdunstungskühlung, trockenen Wärmeaustausch, Wärmespeicherung und mechanische Arbeit gemeinsam erfassen.

Bei Verlusten X und Y in mg/kg liegen die Arbeitsgrenzen im Beispiel bei 2 − 2X und 2Y − 1 J/kg. Die gemeinsame Energie am Übergang muss zwischen 5,5 − 2Y und 2,5 − 2X J/kg liegen. Y − X muss also mindestens 1,5 mg/kg betragen. Von 121 Paaren in Schritten von 0,05 mg/kg erfüllen 66 diese Bedingung. Bei X von 0,25 bis 0,50 und Y von 1,50 bis 1,75 bleibt nur das Paar (0,25 und 1,75) übrig. Damit liegt die Energie am Übergang bei 2 J/kg.

Eine [unabhängige Rastersuche](tests/CoolingPairChecks.cs) ergab in allen 226.800 Kombinationen aus Grenzen und Koeffizienten dasselbe Ergebnis. [Export mit `-Pair`](tests/Measure-Oxygen.ps1). Gemessen wurden [Kühlung bei zwei australischen Papageienarten in Ruhe](https://pubmed.ncbi.nlm.nih.gov/29440360/) und [Flugmechanik bei vier Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/). Alle Zahlen in dieser getrennten Rechnung sind Beispielwerte. Hier wurde kein Flug eines Graupapageis vermessen.

## Drei Anteile am Anheben

**Befunde.** [Lessner und Kollegen](https://pubmed.ncbi.nlm.nih.gov/37253450/) untersuchten Papillen und Nerven in den Schnäbeln zweier Graupapageien. Eine [Studie mit Tauben auf einer bewegten Plattform](https://www.frontiersin.org/journals/neuroscience/articles/10.3389/fnins.2017.00551/full) erfasste Kopf und Rumpf getrennt. Beide Studien lassen den Winkel beim Fressen und den Anteil des Halses am Anheben offen.

**Modell.** Die [neue Messung](src/BillLift.cs) verwendet die [endgültige Haltung](src/Plumage.cs) einschließlich etwaiger Kopfkorrekturen. Sie vergleicht den tiefsten Messpunkt der Oberschnabelspitze während der Überschneidung mit dem Futter mit dem höchsten Punkt in der anschließenden Pause. Die nächste Überschneidung schließt eine Beobachtung ab. Die [Anzeige](src/CareReading.cs) meldet die Höhenänderung und ihre Abweichung vom bisherigen Mittel. Erst nach diesem Vergleich ändert sich das Mittel. Beim ersten Anheben gibt es noch keinen Vorhersagefehler. Dieser Sitzungsspeicher steuert kein Gelenk.

Die Spitzenhöhe ist die Beckenhöhe plus u · r. Dabei ist u die Vertikale in Rumpfkoordinaten und r der Vektor vom Becken zur Spitze. Die Höhenänderung ist genau die Summe aus Beckenverschiebung, Δu · Mittel(r) und Mittel(u) · Δr. Damit gehen beide Reihenfolgen der Rumpf- und Halsbewegung gleich ein. Der letzte Term enthält Kopfkorrekturen relativ zum Rumpf. Aus diesen vorzeichenbehafteten Weganteilen lässt sich keine Muskelkraft ablesen.

Bei [90 simulierten Rückkehrbewegungen](tests/BillLiftChecks.cs) mit 25 und 100 Hz trugen Becken und Rumpfdrehung zusammen 51,0–58,9 % zum Anstieg bei. Die Längsachse des Modells änderte ihre Neigung zwischen den beiden Extrempunkten um rund 30°. Der [Medianvergleich](research.de.md#vier-besuche-und-drei-pausen) verwendet andere Zeitpunkte. [Export mit `-Lift`](tests/Measure-MealWindow.ps1).

### Wenn die Kühlung vom nächsten Abschnitt abhängt

Im [zweiten synthetischen Flugbeispiel](#kann-energie-zu-spät-verfügbar-sein) erreicht der erste Abschnitt am Übergang höchstens 2,5 J/kg. Für die Endgeschwindigkeit braucht der zweite dort mindestens 1,5 J/kg. Die [Rückwärtsrechnung](src/FlightWork.cs) behält nur Energien, die zum gesamten Weg passen. Die Rechnung läuft separat mit unabhängigen Budgets ohne Energierückgewinnung. Die [Studie an Blaugenick-Sperlingspapageien](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) gab den Anstoß zum mechanischen Vergleich. Die Umrechnungsfaktoren sind Beispielwerte.

| Abschnitt | Mindestarbeit in diesem Abschnitt, J/kg | Mögliche Verdunstung, mg/kg |
|---|---:|---:|
| Erster | 1 | 0–0,5 |
| Zweiter | 2 | 1,5–2 |

Die Summe 1 + 2 unterschätzt die nötigen 4 J/kg. Die beiden Minima setzen unterschiedliche Zwischengeschwindigkeiten voraus. Ebenso wenig können 0,5 und anschließend 1,5 mg/kg zusammen auftreten. [Unabhängige Prüfung von 34.992 Folgen](tests/FlightEnvelopeChecks.cs) · [Export mit `-Envelope`](tests/Measure-Oxygen.ps1).

## Was beim Wechsel der Oberfläche erhalten bleibt

[Lessner und Kollegen](https://pubmed.ncbi.nlm.nih.gov/37253450/) untersuchten Papillen und Nerven in den Schnäbeln zweier Graupapageien. Diese anatomische Studie liefert keine Adaptationszeit. Die Zeitkonstante von 40 ms im [sensorischen Modell](src/BillAdaptation.cs) ist eine Annahme.

Bisher löschte der Neuaufbau der Futteroberfläche die gesamte Reaktion. Jetzt verfällt die Zuordnung zum alten Futterstück, während ein Teil des sensorischen Bezugswerts erhalten bleibt. Für Δt gilt q = exp(−Δt / 40 ms). Wenn der unbekannte Eingang zwischen null und eins liegt, liegt der neue Bezugswert zwischen qA und qA + 1 − q. A ist der frühere Wert. Auch eine Unterbrechung mit erneutem Kontakt zwischen zwei positiven Messungen ist damit abgedeckt.

Nach 160 ms beobachteter Überschneidung liegt die Obergrenze des Signals in [einem Beispiel](tests/BillChangeChecks.cs) nach weiteren 10 ms mit Oberflächenwechsel bei etwa 0,235. Beim vollständigen Zurücksetzen war 1 möglich. Beide Werte sind dimensionslos. Fehlende Messungen und Szenenwechsel unterbrechen die Spur weiterhin.

### Kann Energie zu spät verfügbar sein?

[Chin und Lentink](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) untersuchten Kräfte und Bewegungen bei Blaugenick-Sperlingspapageien. Die folgende **synthetische aerobe Rechnung** ist auf keine Art geeicht. Sie lässt Energiereserven, anaerobe Beiträge und die Rückgewinnung mechanischer Energie außer Acht.

Im Horizontalflug beträgt die Geschwindigkeit 1 → [1, 3] → 3 m/s. Alle Angaben gelten pro Kilogramm. In jedem Abschnitt liefern V = 1–2 ml Sauerstoff im Modell 4V J und V mg Stoffwechselwasser. Die Verdunstung E = V + N muss mindestens null betragen und entzieht 2E J. N ist die übrige Nettowasserzufuhr nach Abzug der Änderung des Körperwassers. Die Summe aus trockener Wärmeabgabe und Wärmespeicherung beträgt mindestens 6 J, dann 1 J.

| N in beiden Abschnitten, mg | Höchstmögliche Arbeit, J | Höchste erreichbare Energie am Übergang, J | Mindestens nötige Energie am Übergang, J |
|---|---|---:|---:|
| [−3, 0] dann 1 | 2 dann 1 | 2,5 | 3,5 |
| [−2, 1] dann 0 | 2 dann 3 | 2,5 | 1,5 |

Zusammengefasst erlauben beide Fälle 5 J. Die Beschleunigung braucht 4 J. Nur in der zweiten Zeile ist eine gemeinsame Zwischengeschwindigkeit möglich. [Die Rechnung](src/HeatWaterBalance.cs) verwendet je Abschnitt dieselbe Sauerstoffmenge für Wärme und Wasser. In den [nächsten Schritt](src/FlightWork.cs) geht nur erreichbare mechanische Energie ein. [Export mit `-Budget`](tests/Measure-Oxygen.ps1) · [Unabhängige Prüfung](tests/FlightBudgetChecks.cs).

## Eine Geschwindigkeit am Zwischenpunkt

[Chin und Lentink](https://pubmed.ncbi.nlm.nih.gov/28560342/) kombinierten Kraft- und Bewegungsmessungen an vier Sperlingspapageien der Art *Forpus coelestis*. Ihr [Modell des Abflugs](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/pdf/#page=7) berücksichtigt Änderungen der kinetischen und der potenziellen Energie. Diese Studie liefert keine Kalibrierung für Graupapageien.

Unser [separates Modell](src/FlightWork.cs) verwendet Geschwindigkeits- und Höhenintervalle in SI-Einheiten. Die Energie einer Punktmasse pro Kilogramm beträgt E = v²/2 + 9,81h. Wir addieren nur positive Änderungen von E. Dabei nehmen wir an, dass keine Energie von außen zugeführt wird und verlorene Energie später nicht wieder zur Verfügung steht. Aerodynamische Kosten, Flügelbewegungen und Muskelwirkungsgrad bleiben unberücksichtigt. Fehlende Spitzen können den tatsächlichen Bedarf erhöhen. Bildschirmpixel werden nicht in Watt umgerechnet.

Für die kleinste Arbeit beginnen wir mit der höchsten zulässigen Anfangsenergie. Bei jedem Schritt halten wir dieses Niveau, falls möglich. Sonst wählen wir die nächste Grenze des neuen Intervalls. Ein früherer Anstieg könnte später höchstens denselben Betrag einsparen. Bei gleicher Höhe könnten zwei getrennte Rechnungen für 1 → [1, 3] → 3 m/s jeweils null Arbeit ergeben, wenn sie am Zwischenpunkt verschiedene Geschwindigkeiten ansetzen. Eine gemeinsame Geschwindigkeit erfordert mindestens 4 J/kg. [Eine vollständige Suche](tests/FlightWorkChecks.cs) bestätigte das Verfahren für 1.296 Folgen aus je vier Geschwindigkeitsintervallen.

**Rechenbeispiel zu Wärme und Wasser.** Pro Kilogramm liefern V = 9–11 mL Sauerstoff 4V J und V mg Stoffwechselwasser. Wir setzen die Summe der übrigen Wasserterme einschließlich der Speicherung auf null. So verdunsten V mg Wasser und führen 2V J ab. Für trockenen Wärmeaustausch und gespeicherte Wärme zusammen veranschlagen wir mindestens 15 J. Die [gemeinsame Bilanz](src/HeatWaterBalance.cs) lässt höchstens 2V − 15 J für Arbeit übrig.

| Von 1 auf 3 m/s | Untergrenze der Arbeit in J/kg | Vereinbare Verdunstung in mg/kg |
|---|---:|---:|
| 0,5 m sinken | 0 | 9–11 |
| Gleiche Höhe | 4 | 9,5–11 |
| 0,5 m steigen | 8,905 | Keine Lösung |

Bei einer Untergrenze von null bleibt der tatsächliche Aufwand offen. [Die sechs Beispiele mit `-Work` exportieren](tests/Measure-Oxygen.ps1).

## Anpassung an Berührung

**Graupapagei.** [Lessner und Kollegen](https://pubmed.ncbi.nlm.nih.gov/37253450/) beschrieben Papillen und zugehörige Nerven im Schnabel zweier Graupapageien. [Diese anatomischen Befunde](body-evidence.md) lassen die Reaktionszeit offen.

**Vergleich mit einer anderen Art.** In einem isolierten Präparat von Entenembryonen zeigten alle zehn Nervenzellen, die auf ein plötzliches Eindrücken des Schnabels reagierten, eine schnelle Anpassung. [Schneider und Kollegen, Abb. 1F–G](https://bpb-us-w2.wpmucdn.com/campuspress.yale.edu/dist/1/443/files/2017/12/Schneider-Anderson-et-al-PNAS-2017-1bnyk78.pdf#page=2). Das regt dazu an, Kontaktänderungen getrennt vom anhaltenden Kontakt zu untersuchen. Tierart und Untersuchungsmethode unterscheiden sich.

**Modell.** Die [beiden Kanäle](src/BillAdaptation.cs) folgen dem festen und dem beweglichen Bereich des 3D-Modells. Diese Bereiche entsprechen nur teilweise dem Ober- und Unterschnabel. Der Eingang c ist eins, wenn der jeweilige Bereich eine Futteroberfläche schneidet, sonst null. Ein Bezugswert A nähert sich c mit einer für diesen Vergleich gewählten Zeitkonstante von 40 ms. Das Signal R = c − A steigt bei Berührung und wird beim Ablösen negativ. Bei gleichbleibendem Zustand klingt es ab. Ein Wechsel des Futterstücks innerhalb desselben Bereichs kann den Eingang unverändert lassen.

Der [Hinweis zur aktuellen Tätigkeit](src/CareReading.cs) zeigt nach einer beobachteten Änderung die geschätzten Wertebereiche. Ein Strich bedeutet, dass in diesem Kanal noch keine Änderung beobachtet wurde. Die Werte sind dimensionslos. Druck und Impulsfrequenz lassen sich daraus nicht ableiten. Die [Messung](src/BillSense.cs) bleibt auf die Sitzung beschränkt.

## Sechzig Sekunden im Gleichgewicht

Im [Rechenbeispiel](tests/BalancedExposureChecks.cs) liefert der Sauerstoffumsatz bei einem Kilogramm Bezugsmasse 4 W. Auf Arbeit, trockenen Wärmeverlust und Verdunstung entfallen 0,5, 1,5 und 2 W. Trinken und Stoffwechsel liefern 0,25 und 1 mg Wasser pro Sekunde. Sonstige Verluste und Verdunstung entziehen 0,25 und 1 mg pro Sekunde. Beide Nettoraten sind genau null. Wir wählten binär exakt darstellbare Werte für die Rechenprüfung. Sie sind für keine Tierart kalibriert.

Die [frühere Rechnung](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/616b5ce1e1571370178ebff1e0c6256c694847a3/jako-juli/jako/src/HeatWaterBalance.cs) subtrahierte die aufgelaufenen Summen. Bei 10 Hz wich jede Bilanz in ihrer jeweiligen Einheit um weniger als 10⁻¹² ab. Trotzdem zeigten die Vorzeichen in 43,7 von 60 Sekunden gleichzeitig Wärmespeicherung und Wasserdefizit an. Die längste zusammenhängende Phase dauerte 40,9 Sekunden. Acht von zehn Abtastraten ergaben solche falschen Überlappungen.

Die [neue Rechnung](src/HeatWaterBalance.cs) summiert die Raten mit ihren Vorzeichen pro Intervall, multipliziert die Summe mit der Dauer und führt Rundungsreste mit. [Die Prüfung mit `-Balanced`](tests/Measure-Oxygen.ps1) ergibt bei 1, 4, 10, 20, 25, 30, 50, 60, 100 und 120 Hz jeweils null Sekunden. Bei 10 Hz und Nettoraten von +2⁻³⁵ W und −2⁻³⁵ mg/s bleiben alle 60 Sekunden erhalten. Kleine Änderungen haben keine Mindestschwelle. Die Eingaben selbst können gerundet sein. Diese Rechnung läuft außerhalb der Sitzung.

## Ein Stück oder mehrere

[Lessner und Kollegen](https://pubmed.ncbi.nlm.nih.gov/37253450/) untersuchten Papillen und zugehörige Nerven im Ober- und Unterschnabel von zwei Graupapageien. Dieser anatomische Befund lässt offen, wie der Vogel ein bestimmtes Futterstück erkennt.

Das [Modell](src/Plumage.cs) teilt die Dreiecke am Schnabel in eine feste und eine bei [Kieferbewegung](src/GreyMesh.cs) verformbare Gruppe. Beide berühren sich an einer Naht. Dort kann ein Stück beide Gruppen schneiden, ohne zwischen den Kiefern zu liegen. Der [Sensor](src/BillPatch.cs) zählt die Überschneidungen für jedes sichtbare Stück getrennt. Die zusammenhängende Pelletschicht erhält ein eigenes Signal. Kopien desselben Netzes an verschiedenen Positionen gelten als unterschiedliche Stücke.

Das [Kurzzeitgedächtnis](src/BillSense.cs) behält die Stücke, die in jeder Aufnahme der laufenden Reihe mindestens eine Gruppe schneiden. Eine zweite Messung zum selben Zeitpunkt ersetzt die erste. Eine Trennung, ein geänderter Füllstand, fehlende Details oder eine Lücke über 100 ms unterbrechen den Vergleich. Die [Anzeige](src/CareReading.cs) nennt die Zeitspanne und die Zahl der verbliebenen Stücke. Ein einzelnes Stück lässt sich noch nicht vom Napf bis zum Kropf verfolgen.

## Sechs Sekunden in zwei Mustern

In der [Bilanz](src/HeatWaterBalance.cs) verfolgen wir zwei Änderungen gegenüber dem Anfangswert. Wie lange liegen gleichzeitig die gespeicherte Wärme über und das Körperwasser unter dem jeweiligen Ausgangswert? Die Gesamtdauer kann eine Unterbrechung verbergen. Wir erfassen jetzt auch die Dauer des laufenden Abschnitts und die des bisher längsten.

| Sieben Schritte zu je einer Sekunde | Gesamtdauer | Längster Abschnitt | Wärmeintegral während der Überlappung | Integral des Wasserdefizits während der Überlappung |
|---|---:|---:|---:|---:|
| `+00-0+-` | 6 s | 4 s | 4 J·s/kg | 4 mg·s/kg |
| `+0-0+0-` | 6 s | 3 s | 4 J·s/kg | 4 mg·s/kg |

Im [Rechenbeispiel](tests/JointRunChecks.cs) setzen +, 0 und − den Wert r auf 1, 0 und −1. Pro Kilogramm und Sekunde liefert 1 mL Sauerstoff 4 J und 1 mg Wasser. Die Verdunstung von 1 mg Wasser führt 2 J ab. Der trockene Wärmeverlust beträgt 2 − r J, die Trinkmenge 1 − r mg, der sonstige Wasserverlust 1 mg. Äußere Arbeit und Wasser aus der Nahrung sind null. Damit ändert sich die gespeicherte Wärme um r J und der Wasserbestand um −r mg.

Die Zahlen dienen allein zur Kontrolle der Rechnung. [Williams’ Studie an Dünenlerchen](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3) verwendet andere Umrechnungsfaktoren. Für Graupapageien gibt es in diesem Vergleich keine gemessene Schwelle.

Innerhalb jedes Schritts mit konstanten Raten interpolieren wir beide Bilanzen linear. Schon die kurze Rückkehr eines Wertes zum Ausgangsniveau beendet einen Abschnitt. Fehlende Daten können die Dauer unbestimmt lassen. Bei allen 2.187 möglichen Folgen aus sieben Schritten stimmten die Berechnungen in ganzen und viertel Sekunden mit einer unabhängigen Vorzeichenprüfung überein. Der [Export mit `-Runs`](tests/Measure-Oxygen.ps1) zeigt die beiden Tabellenbeispiele. Diese separate Rechnung löst weder Trinken noch Ruhe aus.

## Ein Sauerstoffvolumen für beide Bilanzen

Für ein künstliches Intervall nehmen wir einen Sauerstoffverbrauch V von 10 bis 12 mL/kg an. Äußere Arbeit, Wärmespeicherung, Trinkwasser, Futterfeuchte, sonstige Wasserverluste und die Änderung des Körperwassers setzen wir auf null. Nur die trockene Wärmeabgabe Q variiert. Wir verwenden [Umrechnungen aus Williams’ Studie an Dünenlerchen](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3). Die Wasserausbeute beruht auf Fettabbau. Messwerte für Graupapageien lassen sich daraus nicht ableiten.

Für die Verdunstung E in mg/kg gelten 20,08 V = 2,427 E + Q und E = 0,528 V. Wenn jede Gleichung ein eigenes Volumen verwenden darf, können die Bereiche einander überschneiden, obwohl die [gemeinsame Rechnung](src/HeatWaterBalance.cs) keine Lösung hat.

| Q in J/kg | Schnittmenge der Einzelbereiche in mg/kg | Verdunstung bei gemeinsamem V in mg/kg |
|---|---:|---:|
| 186,238 | 6,000–6,336 | Keine Lösung |
| 200,8 | 5,280–6,336 | 5,640 |
| 198–202 | 5,280–6,336 | 5,561–5,674 |

In der ersten Zeile stimmen beide Gleichungen nur bei rund 9,91 mL/kg überein. Das liegt außerhalb des angenommenen Bereichs. Eine [unabhängige Prüfung](tests/SharedOxygenChecks.cs) verwendet für 4.000 konstruierte Fälle ein ganzzahliges Raster. [Export mit `-Shared`](tests/Measure-Oxygen.ps1). Fehlende Grenzen bleiben offen. Die Rechnung läuft getrennt vom Vogel und löst keinen Durst aus.

## Ein Höchstwert je Kontaktfolge

[Die anatomische Untersuchung am Graupapagei](https://doi.org/10.2460/ajvr.23.03.0059) beschreibt Papillen unter den Schneidkanten beider Schnabelhälften. Aus den [gemessenen Längen](body-evidence.md) lässt sich eine Überschneidung im Modell weder in Druck noch in eine Nervenreaktion umrechnen.

Bei jeder erfassten Überschneidung im eigenen Napf behält der [Sensor](src/BillSense.cs) den bisher größten [senkrechten Abstand](src/BillClearance.cs) dieser Folge. Ein wiederholtes Bild erhöht ihn nicht. Eine Korrektur zum gleichen Zeitpunkt ersetzt den Messwert. Nach Trennung, verändertem Füllstand oder einer Unterbrechung beginnt mit der nächsten Überschneidung ein neuer Vergleich. Die [Pflegeansicht](src/CareReading.cs) bezieht den Höchstwert auf den Außendurchmesser des Napfrands.

Der Wert hängt von der Haltung und den dargestellten Futterflächen ab. Die Übertragung in den Kropf läuft unabhängig davon. Auch ein Stück zwischen den Schnabelhälften kann zum Messwert beitragen. Der Sensor steuert den Kopf nicht.

## Wo der Schnabel das Futter berührt

[Lessner und Kollegen](https://doi.org/10.2460/ajvr.23.03.0059) beschrieben Papillen entlang der Schneidkanten des Graupapageienschnabels. Ein einziger Punkt erfasst nur einen kleinen Teil dieses Bereichs. Im [Modell](src/BillPatch.cs) verfolgen wir 144 starre und 437 bewegliche Dreiecke. In Ruhe müssen alle drei Ecken innerhalb der [Schnabelgrenze](src/HeadContact.cs) liegen. Dieselben Dreiecke folgen dann dem Kiefer, dem korrigierten Hals und dem Rumpf. Diese Zahlen beschreiben das Modellgitter. Zahl und Empfindlichkeit der Rezeptoren bleiben offen.

Der [Sensor](src/BillSense.cs) trennt den Durchtritt der Spitze zwischen zwei Messungen von der Überschneidung der Flächen in einem Einzelbild. Auf die letzte Beobachtung ohne Überschneidung folgt die erste mit Überschneidung. Der Beginn liegt dazwischen. Weitere Treffer lassen dieses Zeitfenster unverändert. Bei neuem Füllstand, fehlender Beobachtung oder einer Lücke von über 100 ms bleibt der Beginn über diese Unterbrechung hinweg unbekannt.

Die [Pflegeansicht](src/CareReading.cs) zeigt beide Messungen getrennt vom Futterübertritt in den Kropf. Dafür zählen nur bereits vorliegende Beobachtungen. Der Sensor steuert weder Futteraufnahme noch Bewegung. Aus den Flächen lassen sich weder Druck noch Schlucken ableiten.

## Ein Punkt am Oberschnabel

[Lessner und Kollegen](https://doi.org/10.2460/ajvr.23.03.0059) beschrieben bei Graupapageien innervierte Papillen entlang der Schneidkanten von Ober- und Unterschnabel. Diese [anatomischen Befunde](body-evidence.md) begründen die Beobachtung am Schnabel. Wie der Vogel reagieren würde, bleibt offen.

Der [Sensor](src/BillSense.cs) verfolgt einen einzigen [Messpunkt](src/Plumage.cs) nach den Korrekturen von Hals, Rumpf und Position. Er prüft die gerade Strecke zwischen zwei Haltungen an den Dreiecken des Futters im eigenen Napf. Eine gemeinsame Kante zählt einmal. Gleiten entlang der Fläche erzeugt keinen weiteren Schnitt. Der Stahlnapf und das am Schnabel gezeichnete Korn bleiben außen vor. Mit einer neuen Füllung beginnt eine neue Strecke. Eine Lücke von mehr als 100 ms unterbricht die Messreihe. Das sind Modellannahmen.

In dieser Version zeigt das Pflegefenster beim Überfahren der aktuellen Tätigkeit den [letzten Schnitt und den Messabstand](src/CareReading.cs). Steigt die insgesamt in den Kropf übertragene Menge, prüft der Sensor, ob während der gerade abgeschlossenen Sekunde bereits ein Schnitt erfasst wurde. Spätere Beobachtungen zählen nicht rückwirkend. Das belegt weder Greifen noch Schlucken, Nährstoffaufnahme oder eine bestimmte Kraft. [Bewegungszyklus](src/FeedingPose.cs) und [Futterübertragung](src/Life.cs) laufen unabhängig von diesem Signal.

## Der erste Impuls jeder Zehe

[Johansson und Birznieks](https://doi.org/10.1038/nn1177) fanden in menschlichen Fingerkuppen einen Zusammenhang zwischen der zeitlichen Abfolge der ersten Nervenimpulse, der Kraftrichtung und der Form der Kontaktfläche. Unser Beispiel verwendet simulierte Impulse von Schaltzellen im Fuß. Für Graupapageien fehlen uns entsprechende Zeitmessungen. Die Schritte von 1 ms und das Zeitfenster von 125 ms sind Modellannahmen.

Nach 250 ms ohne Impuls für steigenden Druck bilden die Zehen mit einem solchen Impuls in der ersten aktiven Messung eine Gruppe. Für jede andere Zehe schätzt das [Gedächtnis](src/ToeSequence.cs) für jede Millisekunde von 1 bis 125, wie wahrscheinlich der erste Impuls bis dahin ist. Erst nach der Mittelung der quadratischen Fehler über Zehen und Zeitpunkte wird der Verlauf einmal aktualisiert. Wiederholungen zählen nicht erneut. Ein vollständiges Fenster ohne Impuls zählt. Eine Lücke verwirft den angefangenen Versuch. Die [Anzeige](src/CareReading.cs) trennt den Zeitfehler vom Fehler am Ende des Fensters. Die rekonstruierten Zeiten hängen vom Messabstand ab. [Zum Zeitvergleich](research.de.md#nur-die-verzögerung-ändert-sich).

## Zwei Grenzen für denselben Verlust

[Mit `-Coupled` nachrechnen](tests/Measure-HeatWater.ps1). Die [Rechnung](src/HeatWaterBalance.cs) bildet die Schnittmenge der Verdunstungsmengen, die Energie und Wasser am selben Tag zulassen. Die [Bezugsmasse von 490 g](body-evidence.md) dient nur der Umrechnung. Den [Faktor von 2,4 J/mg](https://doi.org/10.1242/jeb.229930) verwendete eine Studie an anderen Papageienarten. Alle folgenden Flüsse sind künstlich vorgegeben.

Wir nehmen im Mittel 2 W an, ohne äußere Arbeit oder Änderung der gespeicherten Wärme. Täglich kommen 50–55 g Wasser hinzu, 20–25 g gehen auf anderen Wegen verloren. Das Körperwasser ändert sich um −2 bis +1 g. Die Wasserbilanz erlaubt 24–37 g Verdunstung. Bei 1–1,5 W trockenem Wärmeverlust erlaubt die Wärmebilanz 18–36 g. Die Schnittmenge beträgt **24–36 g**. Ändern wir allein den trockenen Verlust auf 1,5–1,75 W, ergeben sich thermisch 9–18 g. Die Bereiche überschneiden sich nicht mehr. Der Widerspruch zeigt, dass die Annahmen nicht zusammenpassen. Wo Wasser fehlt, bleibt offen. Leere Felder stehen für unbekannte Grenzen. Eine Überlappung allein beweist keine gemeinsame Realisierbarkeit aller Eingaben.

## Wo das Wasser bleibt

[Acht Graupapageien](body-evidence.md) tranken bei P15 im Mittel 52 mL pro Tag. Der Wassergehalt der gesammelten Ausscheidungen betrug 74,3 %. Aus diesen beiden Größen lässt sich die Verdunstung über Haut und Atmung nicht bestimmen. Wasser, das erst auf der Auffangschale verdunstet, entzieht dem Körper dabei keine Verdunstungswärme.

Die [Wärmebilanz](src/HeatWaterBalance.cs) zieht von einer Obergrenze für die Stoffwechselenergie die Untergrenzen für äußere Arbeit, trockenen Wärmeverlust und Änderung der gespeicherten Wärme ab. Teilen durch eine positive Untergrenze der Verdampfungswärme pro Masse ergibt eine Obergrenze für die verdunstete Masse. Fehlt eine Grenze, bleibt das Ergebnis offen. Widersprüche lösen einen Fehler aus.

[Mit `-Bounds` nachrechnen](tests/Measure-HeatWater.ps1). Als Bezugsmasse dienen 490 g. Den Faktor von 2,4 J/mg verwendeten [Cooper und Kollegen bei zwei anderen Papageienarten](https://doi.org/10.1242/jeb.229930). Wir nehmen für den ganzen Vogel im Tagesmittel 2 W an, ohne äußere Arbeit oder Nettoänderung des Wärmespeichers. Die Leistung ist hypothetisch. Geht mindestens 1 W trocken verloren, können höchstens 36 g am Tag verdunsten. Bei einer Untergrenze von null steigt das Maximum auf 72 g. Für 20 und 40 g am Tag wären 1,444 bzw. 0,889 W trockener Wärmeverlust nötig. Beide Rechnungen gehen auf. Um sie zu unterscheiden, bräuchten wir unabhängige Angaben zum trockenen Wärmeaustausch und zur Stoffwechselleistung am selben Tag. Eine kurze Ruhemessung steht nicht für einen ganzen Tag.

[Mit `-Overlap` die Zeitverläufe vergleichen](tests/Measure-Oxygen.ps1). In zwei künstlichen Verläufen von acht Sekunden steigt die gespeicherte Wärme drei Sekunden lang um 2 J/kg pro Sekunde, dann fällt sie ebenso schnell. Das Wasserdefizit steigt zwei Sekunden lang um 2 mg/kg pro Sekunde und sinkt ebenso schnell. Beginnt das Defizit eine Sekunde später, bleiben beide Gesamtflächen (18 J·s/kg und 8 mg·s/kg) und die vier Sekunden Überlappung gleich. Die Wärmefläche während dieser vier Sekunden steigt von 14 auf 16 J·s/kg. Wir integrieren nur den Abschnitt, in dem beide Bedingungen gelten. Diese Rechnungen beeinflussen weder Durst noch Futterwahl.

## Zwei Eingänge an einer Zehe

[Alex verglich Merkmale von Objektpaaren](https://doi.org/10.1901/jeab.1988.50-553). Aus [Kapitel 5](https://ereader.perlego.com/1/book/1812692/11) übernehmen wir die Idee, einige Merkmale konstant zu halten und ein anderes zu verändern. Hier untersuchen wir, wie simulierte Berührungssignale zusammenwirken.

Im [Versuch](tests/ReleaseChecks.cs) bleibt die Last an zwei Kontaktflächen eine Sekunde lang bei 0,8 Modelleinheiten. In den letzten 250 ms kommen in beiden Anordnungen 72 Impulse mit gleichen Zeiten und Gewichten an. Bei aktivitätsabhängiger Erholung überschreiten beide Eingänge zusammen an einer Zehe 18 Mal die Schwelle der nachgeschalteten Zelle. Auf zwei Zehen verteilt bleiben beide Zellen unter der Schwelle. Bei fester Erholungsrate lösen beide Anordnungen keinen Impuls aus. Das Ergebnis an einer Zehe bleibt bei 10 und 40 Messungen pro Sekunde gleich. Beide Ausgangszahlen sind getrennt ablesbar und steuern keine Handlung. Sie hängen von [gewählten Schwellen und Zeitkonstanten](src/PlantarAfferents.cs) ab. Die Empfindlichkeit eines Papageis lässt sich daraus nicht ableiten.

## Dauer und Verlauf

Die [separate Rechnung](src/HeatWaterBalance.cs) erfasst die Fläche der gespeicherten Wärme oberhalb des Anfangswerts, das Wasserdefizit unterhalb des Anfangswerts und die Dauer, während der beides zutrifft. Sie teilt lineare Abschnitte an den Nulldurchgängen. Fehlt die Wärmebilanz, bleibt die Wasserfläche messbar und die gemeinsame Dauer unbekannt.

[Aufruf mit `-Area`](tests/Measure-Oxygen.ps1). Positive Zeitangaben stehen für +3 W/kg gespeicherte Wärme und −2 mg/(s kg) Wasser. Negative Angaben kehren beide Raten um. Beide künstlichen Verläufe enden bei null, erreichen +12 J/kg und −8 mg/kg und erfüllen beide Bedingungen für 12 Sekunden.

| Zeitabschnitte in Sekunden mit Vorzeichen | Wärmefläche (J·s/kg) | Wasserdefizitfläche (mg·s/kg) |
|---|---:|---:|
| +4 −2 +2 −4 | 84 | 56 |
| +4 −1 +1 −1 +1 −4 | 90 | 60 |

Der zweite Verlauf bleibt länger in der Nähe des Maximums. Die Flächen beschreiben den Verlauf ohne medizinische Bewertung. Die [Messungen an Wellensittichen](body-evidence.md#oxygen-and-evaporation) bleiben von den gewählten Raten getrennt.

## Erholung nach einer Impulsfolge

Können kurz zuvor eingetroffene Impulse die Erholung einer Verbindung beschleunigen? [MacLeod und Horiuchi](https://pubmed.ncbi.nlm.nih.gov/21409439/) beobachteten sich kreuzende Erholungskurven im Hörsystem von Hühnerembryonen. Das gab den Anstoß für eine Frage zum simulierten Drucksensor. Messwerte vom Fuß eines Graupapageis fehlen hier.

In der [zweiten Rechnung](src/PlantarAfferents.cs) erhöht jeder Impuls die Aktivität an seiner eigenen Endigung erst **nach** der Übertragung um eins. Sie klingt mit einer Zeitkonstante von 40 ms ab und beschleunigt dabei die Erholung. Beide Modelle erhalten dieselben Impulse. Benachbarte Endigungen erholen sich unabhängig voneinander. Die Anzeige nennt für beide Modelle das mittlere Gewicht und die Zahl der Ausgangsimpulse in den letzten 250 ms.

## Was die Endbilanz verbirgt

Die [Bilanz](src/HeatWaterBalance.cs) hält jetzt den höchsten Stand der gespeicherten Wärme und den niedrigsten Stand der Wasserbilanz relativ zum Anfang fest. Sie erfasst jeweils den ersten Zeitpunkt. Der Startwert null zählt mit. Innerhalb jedes Abschnitts gelten konstante Raten. Bei fehlenden Wärmedaten kann der tiefste Wasserstand weiterhin bestimmbar sein.

Die [Umrechnungsfaktoren für Dünenlerchen](body-evidence.md) stammen aus [Williams 1999](https://doi.org/10.2307/1370011). Die beiden künstlichen Abschnitte dauern je 12,5 s. A verbraucht 10 mL O₂/kg ohne Trinkwasser. B verbraucht 5 mL O₂/kg und erhält 10 mg/kg Trinkwasser. Jeder Abschnitt verliert 10 mg/kg durch Verdunstung und 150 J/kg durch trockene Wärmeabgabe.

| Reihenfolge | Höchste Wärmespeicherung | Niedrigste Wasserbilanz |
|---|---:|---:|
| A vor B | +26,53 J/kg bei 12,5 s | −4,72 mg/kg bei 12,5 s |
| B vor A | 0 J/kg zu Beginn | −2,08 mg/kg bei 25 s |

Beide enden bei 301,2 J/kg Stoffwechselenergie, −47,34 J/kg gespeicherter Wärme und −2,08 mg/kg Wasseränderung. Der [Export](tests/Measure-Oxygen.ps1) mit `-Order` zeigt alle Abschnittsgrenzen. Zeiten und Raten sind frei gewählt. Durst und Futteraufnahme bleiben unverändert.

## Energie und Wasser aus Sauerstoff

Die [Bilanz](src/HeatWaterBalance.cs) kann Energie und Stoffwechselwasser aus demselben Sauerstoffverbrauch ableiten. Doppelte Angaben zur Produktion weist sie zurück. Fehlt der Faktor für Wasser, bleibt die Wärmerechnung möglich. Fehlt die Verdunstung, bleiben beide Nettowerte offen.

[Williams untersuchte Dünenlerchen](https://doi.org/10.2307/1370011) in Ruhe und nahm für die Wasserproduktion Fettabbau an. Im [künstlichen Beispiel](body-evidence.md) ergeben 10 mL O₂/kg insgesamt 200,8 J/kg und 5,28 mg/kg Wasser. Die trockene Wärmeabgabe beträgt 150 J/kg, die Verdunstung entzieht weitere 24,27 J/kg. Der Körper speichert **26,53 J/kg** und verliert dabei **4,72 mg/kg** Wasser. Bei halbem Sauerstoffverbrauch und unveränderten Verlusten ergeben sich −73,87 J/kg und −7,36 mg/kg. Daraus lässt sich kein Bedarf für Graupapageien ableiten. Die [sieben Fälle](tests/Measure-Oxygen.ps1) laufen getrennt von der Verhaltenssteuerung.

## Woher das Wasser kommt

In einem künstlichen Zeitfenster stammen 3,75 mg/kg aus Trinkwasser, 1,25 mg/kg aus der Feuchtigkeit des Futters und 6,675 mg/kg aus der Oxidation. Bei 70 mg/kg Verlust ergibt sich ein Saldo von −58,325 mg/kg. Ohne Trinken sinkt er auf −62,075 mg/kg. Fehlt die Messung der Trinkmenge, bleibt der Saldo offen. Bei unveränderten Energieflüssen und gleicher Verdunstung speichert der Körper in allen drei Rechnungen 262,5 J/kg Wärme.

Das [Modell für den Nachtsittich](https://doi.org/10.1186/s40665-016-0027-y) liefert Annahmen zur Wasserausbeute je Gramm oxidierter Substanz. Die Raten in den [fünf Beispielen](body-evidence.md) sind frei gewählt. Für Graupapageien fehlt hier eine Kalibrierung. Die Rechnung akzeptiert entweder die Gesamtmenge oder die einzelnen Quellen und verhindert Doppelzählung. Trinken, Futterwahl und Durst bleiben unverändert.

## Gleiche Erwärmung, unterschiedlicher Wasserverlust

In zwei künstlichen Zeiträumen von je 12,5 s speichert das Modell 262,5 J/kg. Im zweiten sinkt die trockene Wärmeabgabe um 12 W/kg und die Verdunstung steigt um 5 mg/(kg s). Bei 2,4 J/mg gleichen sich beide Änderungen in der Wärmebilanz aus. Der Körper verliert dennoch 62,5 mg/kg mehr Wasser. Fehlt der trockene Wärmeaustausch, bleibt die Wasserbilanz erhalten und die Wärmespeicherung offen. Die [Rechnung](body-evidence.md) trennt die für Haubenlerchen angenommene Wärmekapazität von den künstlichen Flüssen. Daraus leiten wir keine Temperatur für Graupapageien ab.

**Zeitmessung.** [Zeigler und Miller](https://doi.org/10.1037/h0077169) fanden bei acht elektrisch gereizten taktilen Einheiten im Trigeminussystem von Tauben eine mittlere minimale Latenz von 0,6 ms. Messort und Art der Reizung begrenzen die Übertragbarkeit. Für Papageienzehen ergibt sich daraus kein Zeitparameter. Entscheidend für die [Vorhersage](src/ToeSequence.cs#L53-L82) ist der Eingang der Messung im Programm. Das Raster von 1 ms kann 0,6 ms nicht auflösen.

## Wie viel Wasser die Wärme abführt

[McWhorter und Kollegen](https://doi.org/10.1242/jeb.168930) untersuchten Ruhestoffwechsel und Verdunstung bei *Psephotellus varius* und Rosakakadus vor und nach Beginn des Hechelns. Die [Rechnung](body-evidence.md#whole-birds--ganze-vögel--kuş-başına-değerler) verwendet ihre Umrechnung von 2,406 J pro mg Wasser und unser Beispielintervall von 60 Sekunden. Beim Rosakakadu entsprechen durchschnittlich 2,51 W Kühlleistung etwa 62,59 mg Wasser in diesem Zeitraum. Das mittlere Körpergewicht bezieht sich auf sieben Tiere, der Leistungsvergleich auf vier. Wir blieben bei Werten pro Vogel. Gespeicherte Wärme und Nettowasseränderung bleiben offen. Mit einer passenden Masse kann das [Modell](src/RestingExchange.cs) die Leistungen auf ein Kilogramm umrechnen.

**Zeitliche Abfolge.** In [Ableitungen bei Japanischen Mövchen](https://pmc.ncbi.nlm.nih.gov/articles/PMC5003256/) hing das Maximum der Hörantwort vom zeitlichen Abstand zwischen Silben ab. Abbildung 3 umfasst sechs Übergänge an 27 Messstellen in drei Vögeln. Die zeitliche Ordnung in unserem [Zehenmodell](src/ToeSequence.cs) ist eine Analogie zwischen Sinnen. Die Studie liefert keine Zeitparameter für den Tastsinn von Graupapageien. Ruhezeit, Vorhersagefenster und Gewichtung haben wir für das Modell gewählt.

## Wo das Wasser bleibt

Bei gleicher Gesamtverdunstung können die Anteile von Haut und Atmung verschieden sein. In der [Rechnung](src/HeatWaterBalance.cs) genügt eine gemessene Gesamtrate. Bei positivem Wert bleiben beide Anteile unbekannt. Liegt allein die Messung der Haut vor, bleibt sie erhalten und die Summe offen. Wer den Gesamtwert und zugleich eine Teilrate einträgt, erhält eine Fehlermeldung. So geht derselbe Verlust nur einmal in die Wärmebilanz und die Wasserbilanz ein.

Die [Tabelle](body-evidence.md) unterscheidet modellierte Anteile bei Wellensittichen und korrigierte Kammermessungen bei Weißflügeltauben. Bei der höchsten Lufttemperatur verdunsteten die an Wärme gewöhnten Tauben im Mittel mehr über die Haut und weniger über die Atmung. In der Summe fanden die [Autoren](https://doi.org/10.1242/jeb.00757) dort keinen statistisch signifikanten Gruppenunterschied. Daraus lassen sich weder Kennwerte für Graupapageien noch Verluste über einzelne Federn oder Jakos Durst ableiten.

**Tastsinn.** Bei [Ableitungen im Thalamus von Tauben](https://pubmed.ncbi.nlm.nih.gov/8817267/) reagierten 429 von 459 Einheiten auf somatosensorische Reize. Die kleinsten rezeptiven Felder lagen an den Zehen. Das Abstract nennt keine Anzahl für die Zehen. Die räumliche Ordnung war schwach ausgeprägt. Die [Zeitmessung je Zehe](research.de.md#zwei-zehen-eine-summe), die Zahl der Relaiszellen und die Verzögerungen sind Entscheidungen für das Modell.

## Ein Wasserstrom, zwei Bilanzen

Die [getrennte Rechnung](src/HeatWaterBalance.cs) erfasst Energie und Wasser je Kilogramm Körpermasse. Für jedes Intervall multiplizieren wir die verdunstete Wassermasse mit der jeweiligen spezifischen Verdampfungswärme. Von der Stoffwechselenergie ziehen wir die nach außen abgegebene Arbeit, die trockene Wärmeabgabe und die Verdunstungswärme ab. Übrig bleibt die gespeicherte Wärme. Trockene Wärme kann auch von außen zufließen. Die Wasserbilanz enthält alle Zugänge einschließlich Stoffwechselwasser abzüglich Verdunstung und sonstiger Verluste. Fehlt ein Wert, bleiben nur die davon abhängigen Ergebnisse offen. Eine gemessene Null zählt.

Die [zwei künstlichen Intervalle](body-evidence.md) ergeben +241,5 J/kg gespeicherte Wärme und −15,75 mg/kg Wasseränderung. Bei Aufteilung in 2.000 Schritte blieben beide Summen erhalten. Als wir nur im zweiten Intervall den Koeffizienten von 2,4 auf 2,0 J/mg senkten, stieg die gespeicherte Wärme auf +270 J/kg. Die Wasserbilanz blieb gleich.

**Vergleichsdaten.** [Eto und Kollegen](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/) maßen bei sieben ruhenden Wellensittichen bei 20 und 30 °C im Mittel 1,28 ± 0,067 bzw. 2,25 ± 0,086 mg/g/h Verdunstung. Angegeben ist der Standardfehler. [Tucker](https://doi.org/10.1242/jeb.48.1.67) maß die Verdunstung bei zwei anderen Wellensittichen im Flug. Sein Nettoverlust berücksichtigt weitere Wasserflüsse. Wir halten die Gruppen getrennt und übertragen keine Rate auf Graupapageien. Gespeicherte Wärme allein ergibt keine Körpertemperatur.

## Messungen an Graupapageien

| Quelle | Befund | Offene Frage |
|---|---|---|
| [Olkowicz et al. · S1, S4](https://doi.org/10.1073/pnas.1517131113) | Zwei Gehirne von *Psittacus erithacus* wogen im Mittel 8,827 g und enthielten rund 1,566 Milliarden Neuronen. Davon entfielen etwa 1,148 Milliarden auf das Endhirn und 387 Millionen auf das Kleinhirn. | Die Größenordnung gibt weder einzelne Synapsen noch Zelltypen oder erlernte Verbindungen vor. |
| [Chakraborty et al. · 15–17](https://doi.org/10.1371/journal.pone.0118496) | Beim untersuchten Graupapagei zeigten unter anderem die an der Lautbildung beteiligten Regionen NLC und AAC einen Kern und eine umgebende Schale. | Daraus folgen keine synaptischen Gewichte. [Messungen während der Lautbildung bei Wellensittichen](https://doi.org/10.1038/s41586-025-08695-8) betreffen eine andere Art. |
| [Nap et al.](https://pubmed.ncbi.nlm.nih.gov/18670914/) | Von 45 Graupapageien in der EKG-Studie waren 31 unter Narkose. Der Median der Herzfrequenz hing von den Messbedingungen ab. | Für ungestörte Ruhe oder Schlaf lässt sich daraus kein fester Puls für Jako ableiten. |
| [Beekmans et al.](https://doi.org/10.1016/j.applanim.2023.105986) | Bei zehn ausgewerteten Tieren stieg die mittlere tägliche Zeit für Nahrungssuche und Bearbeitung von 121 Minuten in der Kontrollbedingung auf 234 Minuten bei kombinierten Aufgaben. | Die Dauer gibt die aufgenommene Energie nicht an. Diese Werte legen keinen Fütterungsplan fest. |

## Vergleiche mit anderen Vögeln

- **Fuß.** [Ein Vergleich von 21 Arten](https://pubmed.ncbi.nlm.nih.gov/33098345/) beschreibt, wie Haut und Skelett beim Greifen zusammenwirken. Die 24 Messstellen in [Jakos Modell](src/PerchContact.cs#L128-L153) folgen der Zehengeometrie. Die Rezeptordichte beim Graupapagei bleibt offen.
- **Berührung.** [Am Sprunggelenk des Huhns](https://pubmed.ncbi.nlm.nih.gov/1436491/) kommen schnell und langsam adaptierende Antworten vor. [Nervenendigungen im Entenschnabel](https://doi.org/10.7554/eLife.84179) reagieren auf die dynamischen Phasen einer Berührung. [Messungen von Zellströmen](https://doi.org/10.1073/pnas.1708793114) zeigen unterschiedliche Zeitverläufe. Wir übernehmen die qualitative Unterscheidung. Gewebe, Tierart und Messgröße unterscheiden sich, deshalb bleiben die Zeitkonstanten Modellannahmen.
- **Gleichgewicht.** [Tauben auf einer bewegten Unterlage](https://doi.org/10.3389/fnins.2017.00551) glichen Drehungen und Verschiebungen unterschiedlich aus. Beide Fälle sollten wir getrennt prüfen, einschließlich der Verzögerung bis zur Haltungsänderung.
- **Flug und Wärme.** Der [Energieumsatz fliegender Nymphensittiche](https://pubmed.ncbi.nlm.nih.gov/20675549/) hing nichtlinear vom Tempo ab. [Zwei australische Papageienarten](https://pubmed.ncbi.nlm.nih.gov/29440360/) zeigen den Zusammenhang zwischen Verdunstungskühlung, Wasserverlust und Wärme. Für eine Leistung in Watt fehlen bei Bildschirmbewegungen der physikalische Maßstab und ein passendes Modell.
- **Schlaf.** [Schlafmessungen bei Wellensittichen](https://doi.org/10.1371/journal.pbio.3000929) unterscheiden mehrere Hirnzustände. Augenlider und Bewegungspausen reichen für diese Zuordnung allein nicht aus.

## Stand im Quellcode

![Die Last bleibt konstant, während der Anstiegskanal verstummt. Beim Entlasten reagiert der dritte Kanal.](plantar.svg)

Oben verläuft eine künstliche normierte Last an drei Polstern einer Zehe. In jeder 250-ms-Spalte stehen die Impulse dreier nachgeschalteter Zellen. Die Werte stammen aus dem [C#-Vergleich](tests/PlantarAfferentFixture.cs). Die Grafik enthält keine Live-Aufnahme.

1. Die [Geometrie der Zehe](src/BirdMotion.cs#L160-L185) liefert für jede der 24 Stellen eine Last zwischen null und eins. Am Astende zählt nur der Teil über dem Holz. Eine fehlende Messung unterbricht das Signal. Eine gemessene Null entlastet das Polster.
2. Die simulierte Verformung des Gewebes folgt der Last. Eine langsamere Referenz folgt dieser Verformung. Das Vorzeichen der Differenz trennt Belastung und Entlastung. Der dauerhafte Kanal erhält die Verformung selbst.
3. [120 sensorische Zellen](src/PlantarAfferents.cs) integrieren ihre Eingänge und feuern an einer Schwelle. Auf eine Verzögerung folgt eine abklingende synaptische Leitfähigkeit. Jede der 40 nachgeschalteten Zellen erhält Signale von drei Polstern derselben Zehe und desselben Kanals.
4. Der Hinweistext beim Fußkontakt zeigt für jeden Fuß die Impulse der letzten vollständig gemessenen 250 ms. Erneutes Lesen lässt keine Zeit verstreichen. Nach einer Lücke von mehr als 125 ms beginnt ein neues Messfenster.

**Annahmen.** Der Zeitschritt beträgt 1 ms. Die Zeitkonstanten für Gewebe und Referenz liegen bei 12 und 60 ms, für die Membran bei 10 ms. Nach einem Impuls folgen vier refraktäre Schritte. Die Übertragung dauert 3 ms. Die synaptische Leitfähigkeit klingt mit einer Zeitkonstante von 12 ms ab. Die Verstärkungen betragen 24, 6 und 2,25 für Dauerlast und 12 für beide Änderungsrichtungen. Alle Werte sind Modellannahmen. Dieser Schaltkreis hat keinen direkten Ausgang zu Verhalten, Lernen, Fressen, Schlaf oder Fortpflanzung.

**Was fehlt?** Zur Kalibrierung benötigen wir unabhängige Messungen von Gewebeverformung und Nervenaktivität bei bekannten Lasten und Abtastraten. Zuerst muss dasselbe Modell einen neuen Lastverlauf vorhersagen. Wir brauchen weiterhin Messungen am selben Tier im selben Intervall. Die getrennte Rechnung hat keine Verbindung zum [bestehenden Körperzustand](src/VitalState.cs). Die Studien liefern keine vollständige Zellkarte, kein vollständiges Konnektom und keine individuellen Erinnerungen.
